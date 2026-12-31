using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Uso de ítems en partida. El cooldown corre desde el uso, en paralelo con el efecto.
    /// Excepción: Estado en caída empieza su cooldown cuando termina su ventana.
    /// Bonus de caída se consulta por equipo (Us = jugador+compañero).
    /// </summary>
    public sealed class MatchItemRuntime
    {
        private struct EffectSlot
        {
            public bool Active;
            public int RemainingTurns;
            public int ExtraCaidaDamage;
            public int CaidaMultiplier;
            public SeatId ActivatingSeat;
            public ItemEffectKind Kind;
            public ItemEffectDurationUnit DurationUnit;
            public SeatId TargetSeat;
            /// <summary>Un bit por personaje alcanzado.</summary>
            public int AffectedSeats;
            public TeamStatusKind Status;
            public int PoisonAmount;
            public int PoisonDamagePerTurn;
            public int PoisonDurationRounds;
            // Cooldown que arranca al cerrar la ventana de Estado en caída.
            public bool HasCooldown;
            public ItemCooldownKind CooldownKind;
            public int CooldownCount;
        }

        private readonly ItemCooldownBoard cooldown = new ItemCooldownBoard();
        private readonly EffectSlot[] effects = new EffectSlot[ItemMath.SlotsPerTeam * 2];
        // Ítems usados en el turno en curso. Solo informa al HUD; no cambia el cooldown.
        private readonly bool[] usedThisTurn = new bool[ItemMath.SlotsPerTeam * 2];
        // Cartas de la mesa boca abajo para cada equipo. Viven aparte del slot:
        // el ítem solo tiene cooldown y la carta sigue volteada hasta que la capturan.
        private readonly HashSet<Guid>[] faceDown =
            { new HashSet<Guid>(), new HashSet<Guid>() };
        private bool nextThrowFaceDown;
        private int nextThrowSlot;
        private bool playerFlippedThisRound;
        // Asientos que aún deben jugar un turno con los ítems bloqueados.
        // El cooldown del ítem que bloquea corre desde su uso.
        private readonly bool[] blockedSeats = new bool[4];
        private readonly int[] blockSource = { -1, -1 };
        // Cartas bloqueadas en la mano de cada asiento hasta que termina su turno.
        private readonly HashSet<Guid>[] blockedCards =
            { new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>() };
        private readonly int[] cardBlockSource = { -1, -1 };
        private bool awaitingTarget;
        private TeamId pendingTeam;
        private int pendingSlot;
        private int pendingDuration;
        private ItemEffectDurationUnit pendingDurationUnit;
        private bool pendingHasCooldown;
        private ItemCooldownKind pendingCooldownKind;
        private int pendingCooldownCount;
        private SeatId pendingActivatingSeat;
        private bool awaitingHandCard;
        private Guid pendingTableCardId;
        private bool hasPendingTableCard;
        private bool awaitingSeat;

        public bool IsAwaitingTarget
        {
            get { return awaitingTarget; }
        }

        public bool IsAwaitingTableCard
        {
            get { return awaitingTarget && !awaitingHandCard && PendingKind == ItemEffectKind.CardSwap; }
        }

        public bool IsAwaitingHandCard
        {
            get { return awaitingTarget && awaitingHandCard; }
        }

        public bool IsAwaitingSeat
        {
            get { return awaitingTarget && awaitingSeat; }
        }

        public bool IsAwaitingCardBlockTarget
        {
            get { return awaitingTarget && PendingKind == ItemEffectKind.CardBlock; }
        }

        public TeamId PendingTeam
        {
            get { return pendingTeam; }
        }

        public int PendingSlot
        {
            get { return pendingSlot; }
        }

        public SeatId PendingActivatingSeat
        {
            get { return pendingActivatingSeat; }
        }

        public ItemEffectKind PendingKind { get; private set; }

        public bool TryGetPendingTableCard(out Guid cardId)
        {
            cardId = pendingTableCardId;
            return hasPendingTableCard;
        }

        /// <summary>DEBUG Play: deja libres los dos slots de un equipo.</summary>
        public void ResetTeamSlots(TeamId team)
        {
            if (awaitingTarget && pendingTeam == team)
            {
                awaitingTarget = false;
                awaitingHandCard = false;
                hasPendingTableCard = false;
                PendingKind = ItemEffectKind.None;
            }

            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                int i = Index(team, slot);
                effects[i] = default(EffectSlot);
                usedThisTurn[i] = false;
                cooldown.ClearSlot(ItemEffectMath.TeamKey(team), slot);
            }
            blockSource[(int)(team == TeamId.Us ? TeamId.Them : TeamId.Us)] = -1;
            cardBlockSource[(int)team] = -1;
        }

        public void ResetAll()
        {
            cooldown.ResetAll();
            EndUseTurn();
            ClearFaceDown();
            ClearBlocks();
            awaitingTarget = false;
            awaitingHandCard = false;
            hasPendingTableCard = false;
            PendingKind = ItemEffectKind.None;
            for (int i = 0; i < effects.Length; i++)
                effects[i] = default(EffectSlot);
        }

        public bool TryGetRevealedSeat(out SeatId seat)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                EffectSlot e = effects[i];
                if (!e.Active || e.Kind != ItemEffectKind.CardReveal) continue;
                seat = e.TargetSeat;
                return true;
            }

            seat = SeatId.Player;
            return false;
        }

        /// <summary>True si alguna revelación activa muestra la mano de ese asiento.</summary>
        public bool IsSeatRevealed(SeatId seat)
        {
            return IsSeatAffected(ItemEffectKind.CardReveal, seat);
        }

        /// <summary>True si un efecto con duración de ese tipo alcanza a ese asiento.</summary>
        public bool IsSeatAffected(ItemEffectKind kind, SeatId seat)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                EffectSlot e = effects[i];
                if (e.Active && e.Kind == kind && (e.AffectedSeats & (1 << (int)seat)) != 0) return true;
            }
            return false;
        }

        public bool IsAvailable(TeamId team, int slotIndex)
        {
            int i = Index(team, slotIndex);
            if (IsTeamBlocked(team)) return false;
            if (effects[i].Active) return false;
            return cooldown.IsAvailable(ItemEffectMath.TeamKey(team), slotIndex);
        }

        /// <summary>
        /// True desde que el ítem se usa hasta que vuelve a estar disponible, también mientras dura su efecto.
        /// Si el efecto dura más que la espera, sigue en true hasta que ese efecto termina.
        /// Estado en caída no cuenta mientras su ventana sigue abierta.
        /// No cuenta el bloqueo del equipo ni un uso que todavía deja usos libres.
        /// </summary>
        public bool IsOnCooldown(TeamId team, int slotIndex)
        {
            if (IsStatusWindowOpen(team, slotIndex)) return false;
            string key = ItemEffectMath.TeamKey(team);
            if (cooldown.IsOnCooldown(key, slotIndex)) return true;
            return effects[Index(team, slotIndex)].Active && cooldown.HasTimedCooldown(key, slotIndex);
        }

        /// <summary>True desde que el ítem se usa hasta que termina ese turno.</summary>
        public bool WasUsedThisTurn(TeamId team, int slotIndex)
        {
            return usedThisTurn[Index(team, slotIndex)];
        }

        /// <summary>Cierra el turno en que se usaron los ítems.</summary>
        public void EndUseTurn()
        {
            Array.Clear(usedThisTurn, 0, usedThisTurn.Length);
        }

        /// <summary>Un uso hecho después de lanzar pertenece al turno que ya terminó.</summary>
        public void EndUseTurn(TeamId team, int slotIndex)
        {
            usedThisTurn[Index(team, slotIndex)] = false;
        }

        public bool IsEffectActive(TeamId team, int slotIndex)
        {
            return effects[Index(team, slotIndex)].Active;
        }

        public int GetEffectRemainingTurns(TeamId team, int slotIndex)
        {
            EffectSlot e = effects[Index(team, slotIndex)];
            return e.Active ? e.RemainingTurns : 0;
        }

        public int GetCooldownRemaining(TeamId team, int slotIndex)
        {
            return cooldown.GetRemaining(ItemEffectMath.TeamKey(team), slotIndex);
        }

        /// <summary>True mientras la ventana de Estado en caída de ese slot sigue abierta.</summary>
        public bool IsStatusWindowOpen(TeamId team, int slotIndex)
        {
            EffectSlot e = effects[Index(team, slotIndex)];
            return e.Active && e.Kind == ItemEffectKind.StatusOnCaida;
        }

        public SeatId GetEffectActivator(TeamId team, int slotIndex)
        {
            return effects[Index(team, slotIndex)].ActivatingSeat;
        }

        /// <summary>Guarda el Estado que la próxima caída de ese slot aplica.</summary>
        public void ArmStatusOnCaida(TeamId team, int slotIndex, TeamStatusKind status, int amount, int damagePerTurn,
            int durationRounds = TeamStatusMath.DefaultPoisonDurationRounds)
        {
            int i = Index(team, slotIndex);
            EffectSlot e = effects[i];
            if (!e.Active || e.Kind != ItemEffectKind.StatusOnCaida) return;
            e.Status = TeamStatusMath.Clamp(status);
            e.PoisonAmount = TeamStatusMath.ClampPoisonAmount(amount);
            e.PoisonDamagePerTurn = TeamStatusMath.ClampPoisonDamagePerTurn(damagePerTurn);
            e.PoisonDurationRounds = TeamStatusMath.ClampPoisonDurationRounds(durationRounds);
            effects[i] = e;
        }

        /// <summary>Aplica al equipo rival cada Estado en caída que ese equipo tiene activo.</summary>
        public void ApplyArmedStatuses(TeamId source, TeamStatusRuntime statuses, TeamId target)
        {
            if (statuses == null) return;
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                EffectSlot e = effects[Index(source, slot)];
                if (!e.Active || e.Kind != ItemEffectKind.StatusOnCaida) continue;
                if (e.Status == TeamStatusKind.Poison)
                    statuses.ApplyPoison(target, e.PoisonAmount, e.PoisonDamagePerTurn, e.PoisonDurationRounds);
            }
        }

        public bool HasArmedStatus(TeamId team)
        {
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                EffectSlot e = effects[Index(team, slot)];
                if (e.Active && e.Kind == ItemEffectKind.StatusOnCaida && e.Status != TeamStatusKind.None)
                    return true;
            }

            return false;
        }

        /// <summary>Suma Y de todos los efectos CaidaBonus activos del equipo.</summary>
        public int CaidaBonusForTeam(TeamId team)
        {
            int sum = 0;
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                EffectSlot e = effects[Index(team, slot)];
                if (!e.Active || e.Kind != ItemEffectKind.CaidaBonus) continue;
                sum += ItemEffectMath.ClampExtraCaidaDamage(e.ExtraCaidaDamage);
            }

            return sum;
        }

        /// <summary>
        /// Bonos planos primero, luego cada multiplicador activo (≥2) en orden de slot.
        /// El orden de activación no cambia el resultado.
        /// </summary>
        public int ApplyCaidaItemModifiers(TeamId team, int knockdownDamage)
        {
            int damage = knockdownDamage + CaidaBonusForTeam(team);
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                EffectSlot e = effects[Index(team, slot)];
                if (!e.Active || e.Kind != ItemEffectKind.CaidaBonus) continue;
                if (!ItemEffectMath.IsCaidaMultiplierActive(e.CaidaMultiplier)) continue;
                damage *= ItemEffectMath.ClampCaidaMultiplier(e.CaidaMultiplier);
            }

            return damage;
        }

        /// <summary>Producto de multiplicadores activos del equipo. 1 si ninguno.</summary>
        public int CaidaMultiplierProductForTeam(TeamId team)
        {
            int product = 1;
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                EffectSlot e = effects[Index(team, slot)];
                if (!e.Active || e.Kind != ItemEffectKind.CaidaBonus) continue;
                if (!ItemEffectMath.IsCaidaMultiplierActive(e.CaidaMultiplier)) continue;
                product *= ItemEffectMath.ClampCaidaMultiplier(e.CaidaMultiplier);
            }

            return product;
        }

        public bool TryUse(
            TeamId team,
            int slotIndex,
            ItemEffectKind effectKind,
            int durationTurns,
            int extraCaidaDamage,
            bool hasCooldown,
            ItemCooldownKind cooldownKind,
            int cooldownCount,
            SeatId activatingSeat,
            int caidaMultiplier = 0,
            ItemEffectDurationUnit durationUnit = ItemEffectDurationUnit.Turns)
        {
            if (!BeginUse(team, slotIndex, effectKind, durationTurns, extraCaidaDamage, hasCooldown,
                    cooldownKind, cooldownCount, activatingSeat, caidaMultiplier, durationUnit))
                return false;
            // El intercambio se gasta al confirmarlo.
            if (!awaitingTarget) usedThisTurn[Index(team, slotIndex)] = true;
            return true;
        }

        private bool BeginUse(
            TeamId team,
            int slotIndex,
            ItemEffectKind effectKind,
            int durationTurns,
            int extraCaidaDamage,
            bool hasCooldown,
            ItemCooldownKind cooldownKind,
            int cooldownCount,
            SeatId activatingSeat,
            int caidaMultiplier,
            ItemEffectDurationUnit durationUnit)
        {
            if (!ItemMath.IsValidSlotIndex(slotIndex)) return false;
            if (awaitingTarget) return false;
            if (!IsAvailable(team, slotIndex)) return false;

            ItemEffectKind kind = ItemEffectMath.ClampKind(effectKind);
            if (kind == ItemEffectKind.CardSwap)
            {
                awaitingTarget = true;
                awaitingSeat = false;
                awaitingHandCard = false;
                hasPendingTableCard = false;
                PendingKind = kind;
                pendingTeam = team;
                pendingSlot = slotIndex;
                pendingDuration = ItemEffectMath.ClampDurationTurns(durationTurns);
                pendingDurationUnit = ItemEffectMath.ClampDurationUnit(durationUnit);
                pendingHasCooldown = hasCooldown;
                pendingCooldownKind = cooldownKind;
                pendingCooldownCount = cooldownCount;
                pendingActivatingSeat = activatingSeat;
                return true;
            }

            // Los ítems arrancan su cooldown al usarse, tengan o no efecto con duración.
            // Estado en caída lo arranca al cerrar su ventana.
            if (kind != ItemEffectKind.StatusOnCaida && !cooldown.TryBeginUse(
                    ItemEffectMath.TeamKey(team),
                    slotIndex,
                    hasCooldown,
                    cooldownKind,
                    cooldownCount))
                return false;

            if (kind == ItemEffectKind.CaidaBonus || kind == ItemEffectKind.StatusOnCaida)
            {
                var e = new EffectSlot();
                e.Active = true;
                e.RemainingTurns = ItemEffectMath.ClampDurationTurns(durationTurns);
                e.ExtraCaidaDamage = kind == ItemEffectKind.CaidaBonus
                    ? ItemEffectMath.ClampExtraCaidaDamage(extraCaidaDamage)
                    : 0;
                e.CaidaMultiplier = kind == ItemEffectKind.CaidaBonus
                    ? ItemEffectMath.ClampCaidaMultiplier(caidaMultiplier)
                    : 0;
                e.ActivatingSeat = activatingSeat;
                e.Kind = kind;
                e.DurationUnit = ItemEffectDurationUnit.Turns;
                e.TargetSeat = SeatId.Player;
                e.Status = TeamStatusKind.None;
                e.HasCooldown = hasCooldown;
                e.CooldownKind = cooldownKind;
                e.CooldownCount = cooldownCount;
                effects[Index(team, slotIndex)] = e;
            }

            return true;
        }

        /// <summary>True mientras ese equipo no puede usar ninguno de sus ítems.</summary>
        public bool IsTeamBlocked(TeamId team)
        {
            for (int i = 0; i < blockedSeats.Length; i++)
                if (blockedSeats[i] && SeatUsesTeamItems((SeatId)i, team)) return true;
            return false;
        }

        /// <summary>Bloquea al equipo hasta que termine el siguiente turno de cada asiento que usa sus ítems.</summary>
        public void BlockTeam(TeamId team, int sourceSlot = -1)
        {
            for (int i = 0; i < blockedSeats.Length; i++)
                if (SeatUsesTeamItems((SeatId)i, team)) blockedSeats[i] = true;
            blockSource[(int)team] = sourceSlot;
        }

        /// <summary>Slot de ese equipo que mantiene bloqueado al contrario. -1 = ninguno.</summary>
        public int BlockingSlot(TeamId team)
        {
            TeamId target = team == TeamId.Us ? TeamId.Them : TeamId.Us;
            return IsTeamBlocked(target) ? blockSource[(int)target] : -1;
        }

        /// <summary>Asiento que usa los ítems del equipo. Su turno cierra el bloqueo.</summary>
        public static bool SeatUsesTeamItems(SeatId seat, TeamId team)
        {
            return team == TeamId.Us
                ? ItemCooldownMath.SeatTicksPorTurnoForUsTeam(seat)
                : ItemCooldownMath.SeatTicksPorTurnoForThemTeam(seat);
        }

        public void OnSeatTurnEnded(SeatId seat, TeamId team)
        {
            if (SeatUsesTeamItems(seat, team))
                blockedSeats[(int)seat] = false;
            blockedCards[(int)seat].Clear();
        }

        public void BlockCards(SeatId target, IEnumerable<Guid> cards, TeamId source, int sourceSlot)
        {
            HashSet<Guid> set = blockedCards[(int)target];
            set.Clear();
            set.UnionWith(cards);
            cardBlockSource[(int)source] = sourceSlot;
        }

        public void ReplaceBlockedCards(SeatId target, IEnumerable<Guid> cards)
        {
            blockedCards[(int)target].Clear();
            blockedCards[(int)target].UnionWith(cards);
        }

        public void MoveBlockedCard(SeatId target, Guid from, Guid to)
        {
            if (blockedCards[(int)target].Remove(from)) blockedCards[(int)target].Add(to);
        }

        public void UnblockCard(SeatId target, Guid card)
        {
            blockedCards[(int)target].Remove(card);
        }

        public bool IsCardBlocked(SeatId seat, Guid card)
        {
            return blockedCards[(int)seat].Contains(card);
        }

        public int BlockedCardCount(SeatId seat)
        {
            return blockedCards[(int)seat].Count;
        }

        /// <summary>Slot de ese equipo que mantiene cartas bloqueadas. -1 = ninguno.</summary>
        public int CardBlockingSlot(TeamId team)
        {
            for (int i = 0; i < blockedCards.Length; i++)
            {
                TeamId owner = ItemCooldownMath.SeatTicksPorTurnoForThemTeam((SeatId)i) ? TeamId.Them : TeamId.Us;
                if (owner != team && blockedCards[i].Count > 0) return cardBlockSource[(int)team];
            }
            return -1;
        }

        private void ClearBlocks()
        {
            for (int i = 0; i < blockedCards.Length; i++) blockedCards[i].Clear();
            cardBlockSource[0] = cardBlockSource[1] = -1;
            for (int i = 0; i < blockedSeats.Length; i++) blockedSeats[i] = false;
            blockSource[0] = blockSource[1] = -1;
        }

        /// <summary>Voltea una carta de la mesa para el equipo indicado.</summary>
        public void SetFaceDown(Guid cardId, TeamId hiddenFrom)
        {
            faceDown[(int)hiddenFrom].Add(cardId);
        }

        public bool IsFaceDownFor(Guid cardId, TeamId team)
        {
            return faceDown[(int)team].Contains(cardId);
        }

        public bool HasFaceDownFor(TeamId team)
        {
            return faceDown[(int)team].Count > 0;
        }

        /// <summary>La carta fue capturada (o ya no está en la mesa).</summary>
        public void ForgetFaceDown(Guid cardId)
        {
            faceDown[0].Remove(cardId);
            faceDown[1].Remove(cardId);
        }

        public void ClearFaceDown()
        {
            faceDown[0].Clear();
            faceDown[1].Clear();
            nextThrowFaceDown = false;
            playerFlippedThisRound = false;
        }

        /// <summary>True si la próxima carta que lance el jugador va boca abajo.</summary>
        public bool NextThrowFaceDown
        {
            get { return nextThrowFaceDown; }
        }

        /// <summary>True si ese slot preparó la próxima carta boca abajo.</summary>
        public bool AwaitsFaceDownThrow(int slotIndex)
        {
            return nextThrowFaceDown && nextThrowSlot == slotIndex;
        }

        /// <summary>True desde que el jugador voltea la mesa hasta que termina la ronda.</summary>
        public bool PlayerFlippedThisRound
        {
            get { return playerFlippedThisRound; }
        }

        public void ArmFaceDownThrow(int slotIndex)
        {
            nextThrowFaceDown = true;
            nextThrowSlot = slotIndex;
            playerFlippedThisRound = true;
        }

        /// <summary>Consume el lanzamiento boca abajo pendiente.</summary>
        public bool TakeFaceDownThrow()
        {
            bool armed = nextThrowFaceDown;
            nextThrowFaceDown = false;
            return armed;
        }

        public bool CancelTargeting()
        {
            if (!awaitingTarget) return false;
            awaitingTarget = false;
            awaitingHandCard = false;
            hasPendingTableCard = false;
            PendingKind = ItemEffectKind.None;
            return true;
        }

        public bool TryChooseTableCard(Guid cardId)
        {
            if (!IsAwaitingTableCard) return false;
            pendingTableCardId = cardId;
            hasPendingTableCard = true;
            awaitingHandCard = true;
            return true;
        }

        /// <summary>Gasta el uso después del intercambio. No gasta si la elección se cancela.</summary>
        public bool TryCommitCardSwap()
        {
            if (!awaitingTarget || PendingKind != ItemEffectKind.CardSwap || !awaitingHandCard)
                return false;
            if (!IsAvailable(pendingTeam, pendingSlot)) return false;
            if (!cooldown.TryBeginUse(
                    ItemEffectMath.TeamKey(pendingTeam),
                    pendingSlot,
                    pendingHasCooldown,
                    pendingCooldownKind,
                    pendingCooldownCount))
                return false;
            usedThisTurn[Index(pendingTeam, pendingSlot)] = true;

            awaitingTarget = false;
            awaitingHandCard = false;
            hasPendingTableCard = false;
            PendingKind = ItemEffectKind.None;
            return true;
        }

        public bool BeginSeatTargeting(SeatItemUse use)
        {
            if (awaitingTarget || !ItemMath.IsValidSlotIndex(use.Slot) || !IsAvailable(use.Team, use.Slot))
                return false;
            awaitingTarget = true;
            awaitingSeat = true;
            awaitingHandCard = false;
            hasPendingTableCard = false;
            PendingKind = use.Kind;
            pendingTeam = use.Team;
            pendingSlot = use.Slot;
            pendingActivatingSeat = use.Activator;
            return true;
        }

        /// <summary>Gasta un uso. Si hubo elección se gasta al confirmar; cancelar no lo gasta.</summary>
        public bool TrySpendSeatUse(SeatItemUse use)
        {
            if (!ItemMath.IsValidSlotIndex(use.Slot) || !IsAvailable(use.Team, use.Slot)) return false;
            if (!cooldown.TryBeginUse(
                    ItemEffectMath.TeamKey(use.Team),
                    use.Slot,
                    use.Command.HasCooldown,
                    use.Command.CooldownKind,
                    use.Command.CooldownCount))
                return false;
            usedThisTurn[Index(use.Team, use.Slot)] = true;
            return true;
        }

        /// <summary>Efecto con duración sobre todos los personajes alcanzados por ese uso.</summary>
        public void StartSeatEffect(SeatItemUse use)
        {
            var e = new EffectSlot();
            e.Active = true;
            e.RemainingTurns = ItemEffectMath.ClampDurationTurns(use.Command.DurationTurns);
            e.ActivatingSeat = use.Activator;
            e.Kind = use.Kind;
            e.DurationUnit = ItemEffectMath.ClampDurationUnit(use.Command.DurationUnit);
            e.TargetSeat = use.Affected[0];
            for (int i = 0; i < use.Affected.Count; i++) e.AffectedSeats |= 1 << (int)use.Affected[i];
            effects[Index(use.Team, use.Slot)] = e;
        }

        /// <summary>
        /// Inicio de turno del asiento activador: resta 1 a X. Al llegar a 0
        /// termina el efecto. El cooldown ya corre desde el uso, salvo en Estado en caída.
        /// El turno de activación cuenta, pero no se gasta al terminar ese
        /// asiento: la caída del compañero en el mismo ciclo sigue en ventana.
        /// </summary>
        public void OnActivatorTurnStarted(SeatId seat)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                EffectSlot e = effects[i];
                if (!e.Active) continue;
                if (e.DurationUnit != ItemEffectDurationUnit.Turns) continue;
                if (e.ActivatingSeat != seat) continue;
                e.RemainingTurns--;
                if (e.RemainingTurns > 0)
                {
                    effects[i] = e;
                    continue;
                }

                EndEffect(i);
            }
        }

        /// <summary>Llegó el turno de un asiento que ya no juega en esta ronda.</summary>
        public void OnSeatTurnSkipped(SeatId seat)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                EffectSlot e = effects[i];
                if (e.Active && e.Kind == ItemEffectKind.StatusOnCaida && e.ActivatingSeat == seat)
                    EndEffect(i);
            }
        }

        private void EndEffect(int i)
        {
            EffectSlot e = effects[i];
            e.Active = false;
            e.RemainingTurns = 0;
            effects[i] = e;
            if (e.Kind != ItemEffectKind.StatusOnCaida) return;

            TeamId team = i < ItemMath.SlotsPerTeam ? TeamId.Us : TeamId.Them;
            cooldown.TryBeginUse(ItemEffectMath.TeamKey(team), i % ItemMath.SlotsPerTeam,
                e.HasCooldown, e.CooldownKind, e.CooldownCount);
        }

        public void OnMatchEvent(string eventKind, SeatId currentSeatAfterEvent)
        {
            if (eventKind == ItemCooldownMath.EventMatchEnded)
            {
                ResetAll();
                return;
            }

            if (eventKind == ItemCooldownMath.EventDealOccurred)
                TickHandEffects();

            if (eventKind == ItemCooldownMath.EventRoundEnded)
            {
                ClearBlocks();
                // La ventana no pasa a la ronda siguiente. Su cooldown arranca antes del
                // descuento de abajo, así Por ronda ×1 queda libre en la ronda nueva.
                for (int i = 0; i < effects.Length; i++)
                    if (effects[i].Active && effects[i].Kind == ItemEffectKind.StatusOnCaida)
                        EndEffect(i);
            }

            if (eventKind == ItemCooldownMath.EventTurnStarted)
            {
                // El cooldown avanza antes de cerrar efectos: el que arranca ahora no se descuenta.
                if (ItemCooldownMath.SeatTicksPorTurnoForUsTeam(currentSeatAfterEvent))
                    cooldown.TickPorTurnoForTeam(ItemEffectMath.TeamKey(TeamId.Us));
                else if (ItemCooldownMath.SeatTicksPorTurnoForThemTeam(currentSeatAfterEvent))
                    cooldown.TickPorTurnoForTeam(ItemEffectMath.TeamKey(TeamId.Them));
                OnActivatorTurnStarted(currentSeatAfterEvent);
                return;
            }

            cooldown.TickMatchEvent(eventKind);
        }

        private void TickHandEffects()
        {
            for (int i = 0; i < effects.Length; i++)
            {
                EffectSlot e = effects[i];
                if (!e.Active) continue;
                if (e.DurationUnit != ItemEffectDurationUnit.Hands) continue;
                e.RemainingTurns--;
                if (e.RemainingTurns > 0)
                {
                    effects[i] = e;
                    continue;
                }

                e.Active = false;
                e.RemainingTurns = 0;
                effects[i] = e;
            }
        }

        private static int Index(TeamId team, int slotIndex)
        {
            int slot = ItemMath.IsValidSlotIndex(slotIndex) ? slotIndex : 0;
            int teamOffset = team == TeamId.Them ? ItemMath.SlotsPerTeam : 0;
            return teamOffset + slot;
        }
    }
}
