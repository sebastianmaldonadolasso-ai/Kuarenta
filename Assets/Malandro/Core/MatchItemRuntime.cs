using System;

namespace Malandro.Core
{
    /// <summary>
    /// Uso de ítems en partida: efecto de duración, luego cooldown.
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
            public bool HasCooldown;
            public ItemCooldownKind CooldownKind;
            public int CooldownCount;
            public SeatId ActivatingSeat;
            public ItemEffectKind Kind;
            public ItemEffectDurationUnit DurationUnit;
            public SeatId RevealedSeat;
            public bool SpendsUseOnStart;
            /// <summary>Mesa boca abajo: turnos que le quedan a cada asiento contrario.</summary>
            public int[] BlindTurns;
        }

        private readonly ItemCooldownBoard cooldown = new ItemCooldownBoard();
        private readonly EffectSlot[] effects = new EffectSlot[ItemMath.SlotsPerTeam * 2];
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
                cooldown.ClearSlot(ItemEffectMath.TeamKey(team), slot);
            }
        }

        public void ResetAll()
        {
            cooldown.ResetAll();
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
                seat = e.RevealedSeat;
                return true;
            }

            seat = SeatId.Player;
            return false;
        }

        public bool IsAvailable(TeamId team, int slotIndex)
        {
            int i = Index(team, slotIndex);
            if (effects[i].Active) return false;
            return cooldown.IsAvailable(ItemEffectMath.TeamKey(team), slotIndex);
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

        /// <summary>Suma Y de todos los efectos CaidaBonus activos del equipo.</summary>
        public int CaidaBonusForTeam(TeamId team)
        {
            int sum = 0;
            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                EffectSlot e = effects[Index(team, slot)];
                if (!e.Active) continue;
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
                if (!e.Active) continue;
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
                if (!e.Active) continue;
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
            if (!ItemMath.IsValidSlotIndex(slotIndex)) return false;
            if (awaitingTarget) return false;
            if (!IsAvailable(team, slotIndex)) return false;

            ItemEffectKind kind = ItemEffectMath.ClampKind(effectKind);
            if (kind == ItemEffectKind.CardReveal || kind == ItemEffectKind.CardSwap)
            {
                awaitingTarget = true;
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

            if (kind == ItemEffectKind.CaidaBonus)
            {
                int i = Index(team, slotIndex);
                EffectSlot e;
                e.Active = true;
                e.RemainingTurns = ItemEffectMath.ClampDurationTurns(durationTurns);
                e.ExtraCaidaDamage = ItemEffectMath.ClampExtraCaidaDamage(extraCaidaDamage);
                e.CaidaMultiplier = ItemEffectMath.ClampCaidaMultiplier(caidaMultiplier);
                e.HasCooldown = hasCooldown;
                e.CooldownKind = cooldownKind;
                e.CooldownCount = cooldownCount;
                e.ActivatingSeat = activatingSeat;
                e.Kind = ItemEffectKind.CaidaBonus;
                e.DurationUnit = ItemEffectDurationUnit.Turns;
                e.RevealedSeat = SeatId.Player;
                e.SpendsUseOnStart = false;
                e.BlindTurns = null;
                effects[i] = e;
                cooldown.LockForEffect(ItemEffectMath.TeamKey(team), slotIndex);
                return true;
            }

            if (kind == ItemEffectKind.TableFaceDown)
            {
                TeamId target = team == TeamId.Us ? TeamId.Them : TeamId.Us;
                if (IsTableFaceDownFor(target)) return false;
                if (!cooldown.TryBeginUse(
                        ItemEffectMath.TeamKey(team), slotIndex, hasCooldown, cooldownKind, cooldownCount))
                    return false;

                EffectSlot e = default(EffectSlot);
                e.Active = true;
                e.RemainingTurns = ItemEffectMath.ClampDurationTurns(durationTurns);
                e.HasCooldown = hasCooldown;
                e.CooldownKind = cooldownKind;
                e.CooldownCount = cooldownCount;
                e.ActivatingSeat = activatingSeat;
                e.Kind = ItemEffectKind.TableFaceDown;
                e.DurationUnit = ItemEffectDurationUnit.Turns;
                e.SpendsUseOnStart = true;
                e.BlindTurns = new int[4];
                for (int s = 0; s < 4; s++)
                    if (CartonPowerMath.TeamForSeat((SeatId)s) == target)
                        e.BlindTurns[s] = e.RemainingTurns;
                effects[Index(team, slotIndex)] = e;
                return true;
            }

            if (kind == ItemEffectKind.HandRefresh
                || kind == ItemEffectKind.HpRecover
                || kind == ItemEffectKind.CartonStrike)
            {
                return cooldown.TryBeginUse(
                    ItemEffectMath.TeamKey(team),
                    slotIndex,
                    hasCooldown,
                    cooldownKind,
                    cooldownCount);
            }

            // Sin efecto de duración: cooldown inmediato (comportamiento previo).
            return cooldown.TryBeginUse(
                ItemEffectMath.TeamKey(team),
                slotIndex,
                hasCooldown,
                cooldownKind,
                cooldownCount);
        }

        /// <summary>True si este asiento todavía debe jugar sin ver la mesa.</summary>
        public bool IsTableFaceDownFor(SeatId seat)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                EffectSlot e = effects[i];
                if (e.Active && e.BlindTurns != null && e.BlindTurns[(int)seat] > 0) return true;
            }
            return false;
        }

        public bool IsTableFaceDownFor(TeamId team)
        {
            for (int s = 0; s < 4; s++)
                if (CartonPowerMath.TeamForSeat((SeatId)s) == team && IsTableFaceDownFor((SeatId)s))
                    return true;
            return false;
        }

        /// <summary>Cada jugada de un asiento afectado gasta uno de sus turnos a ciegas.</summary>
        public void OnSeatTurnEnded(SeatId seat)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                EffectSlot e = effects[i];
                if (!e.Active || e.BlindTurns == null || e.BlindTurns[(int)seat] <= 0) continue;
                e.BlindTurns[(int)seat]--;
                int left = 0;
                for (int s = 0; s < 4; s++)
                    left = Math.Max(left, e.BlindTurns[s]);
                e.RemainingTurns = left;
                e.Active = left > 0;
                effects[i] = e;
            }
        }

        /// <summary>Quita a un asiento que ya no vuelve a jugar en esta ronda.</summary>
        public void DropTableFaceDown(SeatId seat)
        {
            while (IsTableFaceDownFor(seat))
                OnSeatTurnEnded(seat);
        }

        private void EndTableFaceDown()
        {
            for (int i = 0; i < effects.Length; i++)
                if (effects[i].BlindTurns != null)
                    effects[i] = default(EffectSlot);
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

            awaitingTarget = false;
            awaitingHandCard = false;
            hasPendingTableCard = false;
            PendingKind = ItemEffectKind.None;
            return true;
        }

        /// <summary>
        /// Confirma el asiento. No se puede elegir al jugador local.
        /// El uso se gasta recién acá (Por partida u otra unidad).
        /// </summary>
        public bool TryChooseTarget(SeatId seat)
        {
            if (!awaitingTarget || PendingKind != ItemEffectKind.CardReveal) return false;
            if (seat == SeatId.Player) return false;
            if (seat != SeatId.RivalA && seat != SeatId.Partner && seat != SeatId.RivalB)
                return false;
            if (!IsAvailable(pendingTeam, pendingSlot)) return false;

            if (!cooldown.TryBeginUse(
                    ItemEffectMath.TeamKey(pendingTeam),
                    pendingSlot,
                    pendingHasCooldown,
                    pendingCooldownKind,
                    pendingCooldownCount))
                return false;

            int i = Index(pendingTeam, pendingSlot);
            EffectSlot e;
            e.Active = true;
            e.RemainingTurns = pendingDuration;
            e.ExtraCaidaDamage = 0;
            e.CaidaMultiplier = 0;
            e.HasCooldown = pendingHasCooldown;
            e.CooldownKind = pendingCooldownKind;
            e.CooldownCount = pendingCooldownCount;
            e.ActivatingSeat = pendingActivatingSeat;
            e.Kind = ItemEffectKind.CardReveal;
            e.DurationUnit = pendingDurationUnit;
            e.RevealedSeat = seat;
            e.SpendsUseOnStart = true;
            e.BlindTurns = null;
            effects[i] = e;
            awaitingTarget = false;
            awaitingHandCard = false;
            hasPendingTableCard = false;
            PendingKind = ItemEffectKind.None;
            return true;
        }

        /// <summary>
        /// Inicio de turno del asiento activador: resta 1 a X. Al llegar a 0
        /// termina el efecto y recién ahí arranca el cooldown.
        /// El turno de activación cuenta, pero no se gasta al terminar ese
        /// asiento: la caída del compañero en el mismo ciclo sigue en ventana.
        /// </summary>
        public void OnActivatorTurnStarted(SeatId seat)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                EffectSlot e = effects[i];
                if (!e.Active || e.BlindTurns != null) continue;
                if (e.DurationUnit != ItemEffectDurationUnit.Turns) continue;
                if (e.ActivatingSeat != seat) continue;
                e.RemainingTurns--;
                if (e.RemainingTurns > 0)
                {
                    effects[i] = e;
                    continue;
                }

                e.Active = false;
                e.RemainingTurns = 0;
                effects[i] = e;

                if (e.SpendsUseOnStart) continue;

                TeamId team = i < ItemMath.SlotsPerTeam ? TeamId.Us : TeamId.Them;
                int slot = i % ItemMath.SlotsPerTeam;
                cooldown.UnlockEffectAndBeginCooldown(
                    ItemEffectMath.TeamKey(team),
                    slot,
                    e.HasCooldown,
                    e.CooldownKind,
                    e.CooldownCount);
            }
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

            if (eventKind == ItemCooldownMath.EventTurnStarted)
            {
                // Primero descuenta un Por turno ya en curso; después cierra X
                // y arranca cooldown nuevo (ese inicio no consume un turno de espera).
                if (ItemCooldownMath.SeatTicksPorTurnoForUsTeam(currentSeatAfterEvent))
                    cooldown.TickPorTurnoForTeam(ItemEffectMath.TeamKey(TeamId.Us));
                else if (ItemCooldownMath.SeatTicksPorTurnoForThemTeam(currentSeatAfterEvent))
                    cooldown.TickPorTurnoForTeam(ItemEffectMath.TeamKey(TeamId.Them));
                OnActivatorTurnStarted(currentSeatAfterEvent);
                return;
            }

            if (eventKind == ItemCooldownMath.EventRoundEnded)
                EndTableFaceDown();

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
