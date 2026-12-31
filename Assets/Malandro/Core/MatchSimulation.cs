using System;
using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Pure C# match rules. No UnityEngine. Presentation sends commands; AI uses EasyAiAgent.
    /// Spec: MalandroV2/docs/unity-port/00-base-gameplay-spec.md
    /// </summary>
    public sealed partial class MatchSimulation
    {
        private readonly Random random;
        // Aparte del reparto, para que bloquear cartas no cambie las manos siguientes.
        private readonly Random cardBlockRandom;
        private readonly List<MatchEvent> events = new List<MatchEvent>();
        private readonly MatchItemRuntime items = new MatchItemRuntime();
        private readonly MatchAmuletRuntime amulets = new MatchAmuletRuntime();
        private readonly TeamStatusRuntime statuses = new TeamStatusRuntime();

        public MatchState State { get; private set; }

        /// <summary>Runtime de ítems (efecto + cooldown). Misma instancia toda la pelea.</summary>
        public MatchItemRuntime Items
        {
            get { return items; }
        }

        public MatchAmuletRuntime Amulets
        {
            get { return amulets; }
        }

        /// <summary>Estados por equipo (Poison y los que se agreguen).</summary>
        public TeamStatusRuntime Statuses
        {
            get { return statuses; }
        }

        /// <summary>
        /// True: la limpia del rival le quita el Poison antes de que esa carta lo cobre.
        /// False: esa limpia rival sí recibe el daño. La limpia del jugador no cambia.
        /// </summary>
        public bool RivalLimpiaClearsPoison = true;

        public MatchSimulation(int? seed = null)
            : this(seed, true)
        {
        }

        /// <summary>
        /// startImmediately en false deja el reparto para después de equipar amuletos.
        /// </summary>
        public MatchSimulation(int? seed, bool startImmediately)
        {
            random = seed.HasValue ? new Random(seed.Value) : new Random();
            cardBlockRandom = seed.HasValue ? new Random(seed.Value ^ 0x5bd1e995) : new Random();
            RegisterBuiltInSeatEffects();
            if (startImmediately) StartNewMatch();
        }

        public void StartNewMatch()
        {
            State = new MatchState();
            State.Seats[0] = NewSeat(SeatId.Player, TeamId.Us, "Jugador", ControllerKind.Human, true);
            State.Seats[1] = NewSeat(SeatId.RivalA, TeamId.Them, "Rival A", ControllerKind.Ai, true);
            State.Seats[2] = NewSeat(SeatId.Partner, TeamId.Us, "Compañero", ControllerKind.Ai, false);
            State.Seats[3] = NewSeat(SeatId.RivalB, TeamId.Them, "Rival B", ControllerKind.Ai, false);
            State.RoundFirstSeat = State.CurrentSeat = SeatId.Player;
            State.RoundNumber = 1;
            events.Clear();
            items.ResetAll();
            amulets.ResetMatchState();
            statuses.Reset();
            StartRound();
            State.Version++;
        }

        private static SeatState NewSeat(
            SeatId id, TeamId team, string name, ControllerKind controller, bool superCaida)
        {
            return new SeatState
            {
                Id = id,
                Team = team,
                DisplayName = name,
                Controller = controller,
                SuperCaida = superCaida
            };
        }

        /// <summary>Aplica nombre visible y SuperCaída desde fichas de equipo (presentación / config).</summary>
        public void ApplySeatLoadout(SeatId seat, string displayName, bool superCaida)
        {
            if (State == null) return;
            SeatState s = State.GetSeat(seat);
            if (s == null) return;
            if (!string.IsNullOrWhiteSpace(displayName))
                s.DisplayName = displayName;
            s.SuperCaida = superCaida;
            State.Version++;
        }

        public List<MatchEvent> Apply(MatchCommand command)
        {
            events.Clear();
            if (State == null || State.MatchOver || command == null) return CopyEvents();

            PlaceHoldCommand hold = command as PlaceHoldCommand;
            PlayCardCommand play = command as PlayCardCommand;
            ChooseCaptureCommand choose = command as ChooseCaptureCommand;
            UseCartonPowerCommand power = command as UseCartonPowerCommand;
            UseItemCommand item = command as UseItemCommand;
            ChooseItemTargetCommand chooseTarget = command as ChooseItemTargetCommand;
            ChooseItemTableCardCommand chooseTable = command as ChooseItemTableCardCommand;
            ChooseItemHandCardCommand chooseHand = command as ChooseItemHandCardCommand;
            CancelItemTargetCommand cancelTarget = command as CancelItemTargetCommand;

            if (hold != null)
            {
                if (items.IsAwaitingTarget)
                    Add("IllegalCommand", "Elegí un asiento para el ítem.");
                else if (!PlaceHold(hold.Seat, hold.CardId))
                    Add("IllegalCommand", "No se puede poner esa carta en hold ahora.");
            }
            else if (play != null)
            {
                if (items.IsAwaitingTarget)
                    Add("IllegalCommand", "Elegí un asiento para el ítem.");
                else if (!PlayCard(play.Seat, play.CardId, play.CaptureOptionIndex))
                    Add("IllegalCommand", "Esa carta no se puede jugar ahora.");
            }
            else if (choose != null)
            {
                if (!ChooseCapture(choose.OptionIndex))
                    Add("IllegalCommand", "Esa opción de captura ya no está disponible.");
            }
            else if (power != null)
            {
                if (!UseCartonPower(power.Seat))
                    Add("IllegalCommand", "No se puede usar el poder de cartón ahora.");
            }
            else if (item != null)
            {
                if (!UseItem(item))
                    Add("IllegalCommand", "No se puede usar ese ítem ahora.");
            }
            else if (chooseTarget != null)
            {
                if (!ChooseItemTarget(chooseTarget.Seat))
                    Add("IllegalCommand", "Ese asiento no se puede elegir.");
            }
            else if (chooseTable != null)
            {
                if (!ChooseItemTableCard(chooseTable.CardId))
                    Add("IllegalCommand", "Esa carta de la mesa no se puede elegir.");
            }
            else if (chooseHand != null)
            {
                if (!ChooseItemHandCard(chooseHand.CardId))
                    Add("IllegalCommand", "Esa carta de la mano no se puede intercambiar.");
            }
            else if (cancelTarget != null)
            {
                if (!items.CancelTargeting())
                    Add("IllegalCommand", "No hay un ítem esperando asiento.");
                else
                    Add("ItemTargetCancelled", "Ítem cancelado.");
            }

            State.Version++;
            return CopyEvents();
        }

        public bool CanPlaceHold(SeatId seat, Guid cardId)
        {
            if (State.MatchOver || State.Phase != MatchPhase.AwaitingPlay || State.CurrentSeat != seat) return false;
            SeatState player = State.GetSeat(seat);
            if (player.Hold.Used || player.Hold.Card != null || player.Hand.Count <= 1) return false;
            Card card = FindCard(player, cardId);
            if (card == null || card.InHold) return false;
            if (items.BlockedCardCount(seat) == 0) return true;
            // Con cartas bloqueadas, el hold no puede llevarse la única carta jugable.
            return !items.IsCardBlocked(seat, cardId) && CountPlayableCards(player) > 1;
        }

        public bool CanPlay(SeatId seat, Guid cardId)
        {
            if (State.MatchOver || State.Phase != MatchPhase.AwaitingPlay || State.CurrentSeat != seat) return false;
            Card card = FindCard(State.GetSeat(seat), cardId);
            return card != null && (!card.InHold || card.HoldReady) && !items.IsCardBlocked(seat, cardId);
        }

        public bool CanUseCartonPower(SeatId seat)
        {
            if (State == null) return false;
            SeatState seatState = State.GetSeat(seat);
            if (seatState == null) return false;
            TeamId team = CartonPowerMath.TeamForSeat(seat);
            int count = State.GetCarton(team).Count;
            return CartonPowerMath.CanUse(
                State.Phase, State.MatchOver, State.CurrentSeat, seat, count, seatState.SuperCaida);
        }

        /// <summary>
        /// Consume todo el cartón del equipo del asiento y aplica daño al rival.
        /// No cambia de turno ni de fase (el poder no termina el turno).
        /// </summary>
        public bool UseCartonPower(SeatId seat)
        {
            if (!CanUseCartonPower(seat)) return false;
            TeamId team = CartonPowerMath.TeamForSeat(seat);
            TeamId other = team == TeamId.Us ? TeamId.Them : TeamId.Us;
            List<Card> carton = State.GetCarton(team);
            int count = carton.Count;
            int damage = CartonPowerMath.DamageFromCards(count);
            carton.Clear();
            State.SuperPoderes[(int)team]++;
            Add("CartonPowerUsed", TeamName(team) + " usa poder de cartón (" + count + " cartas → −" + damage + ").");
            ApplyDamage(other, damage, "poder de cartón");
            if (State.GetHp(other) <= 0)
                EndMatch(team == TeamId.Us ? MatchResult.Victory : MatchResult.Defeat);
            return true;
        }

        public List<CaptureOption> GetCaptureOptions(Card card, TeamId team)
        {
            return CaptureRules.GetCaptureOptions(
                card,
                State.Table,
                State.LastUncapturedCard,
                State.LastUncapturedTeam,
                team);
        }

        /// <summary>Capturas posibles contando solo las cartas que ese equipo ve boca arriba.</summary>
        public List<CaptureOption> GetVisibleCaptureOptions(Card card, TeamId team)
        {
            if (!items.HasFaceDownFor(team)) return GetCaptureOptions(card, team);
            List<Card> visible = new List<Card>(State.Table.Count);
            for (int i = 0; i < State.Table.Count; i++)
                if (!items.IsFaceDownFor(State.Table[i].Id, team)) visible.Add(State.Table[i]);
            return CaptureRules.GetCaptureOptions(
                card,
                visible,
                State.LastUncapturedCard,
                State.LastUncapturedTeam,
                team);
        }

        private bool PlaceHold(SeatId seat, Guid cardId)
        {
            if (!CanPlaceHold(seat, cardId)) return false;
            SeatState player = State.GetSeat(seat);
            Card card = FindCard(player, cardId);
            card.InHold = true;
            card.HoldReady = false;
            card.PlayedFromHold = false;
            player.Hold.Card = card;
            player.Hold.Used = true;
            Add("HoldPlaced", player.DisplayName + " apartó " + card.ShortName + " en hold.");
            return true;
        }

        private bool PlayCard(SeatId seat, Guid cardId, int? captureOptionIndex)
        {
            if (!CanPlay(seat, cardId)) return false;
            SeatState player = State.GetSeat(seat);
            Card played = FindCard(player, cardId);
            bool fromHold = played.InHold;
            player.Hand.Remove(played);
            played.PlayedFromHold = fromHold;
            if (fromHold)
            {
                played.InHold = false;
                played.HoldReady = false;
                player.Hold.Card = null;
            }
            else if (player.Hold.Card != null)
            {
                player.Hold.Card.HoldReady = true;
            }

            Add("CardPlayed", player.DisplayName + " juega " + played.ShortName + (fromHold ? " desde hold." : "."));
            List<CaptureOption> options = GetCaptureOptions(played, player.Team);
            bool faceDownThrow = seat == SeatId.Player && items.TakeFaceDownThrow();

            if (options.Count == 0)
            {
                played.GridIndex = CaptureRules.FindFreeGridSlot(State.Table);
                State.Table.Add(played);
                if (faceDownThrow) items.SetFaceDown(played.Id, Opposite(player.Team));
                State.LastUncapturedCard = played;
                State.LastUncapturedTeam = player.Team;
                Add("CardWentToTable", played.ShortName + " queda en la mesa.");
                FinishResolvedPlay();
                return true;
            }

            // Si alguna captura toca una carta boca abajo, solo se elige entre las visibles.
            // El índice recibido es el de GetVisibleCaptureOptions.
            if (options.Count > 1 && items.HasFaceDownFor(player.Team))
            {
                List<CaptureOption> visible = GetVisibleCaptureOptions(played, player.Team);
                if (visible.Count < options.Count)
                {
                    CaptureOption picked;
                    if (visible.Count == 0)
                        picked = options[CaptureRules.PreferredCaptureIndex(options)];
                    else if (captureOptionIndex.HasValue
                        && captureOptionIndex.Value >= 0 && captureOptionIndex.Value < visible.Count)
                        picked = visible[captureOptionIndex.Value];
                    else
                        picked = visible[CaptureRules.PreferredCaptureIndex(visible)];
                    ExecuteCapture(played, picked, player.Team);
                    FinishResolvedPlay();
                    return true;
                }
            }

            if (options.Count > 1 && captureOptionIndex.HasValue
                && captureOptionIndex.Value >= 0
                && captureOptionIndex.Value < options.Count)
            {
                ExecuteCapture(played, options[captureOptionIndex.Value], player.Team);
                FinishResolvedPlay();
                return true;
            }

            if (player.Controller == ControllerKind.Human && options.Count > 1)
            {
                State.PendingPlayedCard = played;
                State.PendingOptions = options;
                State.Phase = MatchPhase.AwaitingCaptureChoice;
                Add("CaptureChoice", "Elige qué cartas recoger con " + played.ShortName + ".");
                return true;
            }

            ExecuteCapture(played, options[CaptureRules.PreferredCaptureIndex(options)], player.Team);
            FinishResolvedPlay();
            return true;
        }

        private bool ChooseCapture(int optionIndex)
        {
            if (State.Phase != MatchPhase.AwaitingCaptureChoice || State.CurrentSeat != SeatId.Player
                || State.PendingPlayedCard == null || optionIndex < 0 || optionIndex >= State.PendingOptions.Count)
                return false;

            Card played = State.PendingPlayedCard;
            CaptureOption option = State.PendingOptions[optionIndex];
            State.PendingPlayedCard = null;
            State.PendingOptions.Clear();
            State.Phase = MatchPhase.AwaitingPlay;
            ExecuteCapture(played, option, TeamId.Us);
            FinishResolvedPlay();
            return true;
        }

        private void ExecuteCapture(Card played, CaptureOption option, TeamId team)
        {
            TeamId other = Opposite(team);
            List<Card> taken = new List<Card>();
            for (int i = 0; i < option.TableCards.Count; i++)
            {
                if (State.Table.Remove(option.TableCards[i]))
                    taken.Add(option.TableCards[i]);
            }

            List<Card> chain = CaptureRules.TakeChain(State.Table, played.Rank);
            for (int i = 0; i < chain.Count; i++)
            {
                taken.Add(chain[i]);
                Add("ChainTook", "Arrastre: recoge " + chain[i].ShortName + ".");
            }

            State.LastUncapturedCard = null;
            State.LastUncapturedTeam = null;
            bool sweep = State.Table.Count == 0;
            if (option.IsKnockdown)
            {
                int knockdownDamage = played.PlayedFromHold
                    ? CaptureRules.SuperKnockdownDamage
                    : CaptureRules.KnockdownDamage;
                knockdownDamage = amulets.ReplaceKnockdownBaseDamage(team, played.Rank, knockdownDamage);
                int rankSevenBonus = amulets.RankSevenBonus(team, played.Rank);
                knockdownDamage += rankSevenBonus;
                // Aurora/starter: +N por carta de arrastre (no la de la caída). Paridad GM ejecutarOpcion.
                int chainBonus = DeckRules.KnockdownChainBonus(State.ActiveDeckId, chain.Count);
                knockdownDamage += chainBonus;
                int itemBonus = items.CaidaBonusForTeam(team);
                int itemMultiplier = items.CaidaMultiplierProductForTeam(team);
                knockdownDamage = items.ApplyCaidaItemModifiers(team, knockdownDamage);
                bool amuletDouble = amulets.ShouldDoublePartnerCaida(team, State.CurrentSeat);
                if (amuletDouble)
                    knockdownDamage *= 2;
                string reason = played.PlayedFromHold ? "supercaída" : "caída";
                if (rankSevenBonus > 0)
                    reason += " (+" + rankSevenBonus + " amuleto)";
                if (chainBonus > 0)
                    reason += " (+" + chainBonus + " cadena)";
                if (itemBonus > 0)
                    reason += " (+" + itemBonus + " ítem)";
                if (itemMultiplier > 1)
                    reason += " (×" + itemMultiplier + " ítem)";
                if (amuletDouble)
                    reason += " (×2 amuleto)";
                if (amulets.TryBlockIncomingKnockdown(other))
                    Add("KnockdownBlocked", TeamName(other) + " anula el daño de la primera caída de la ronda.");
                else
                    ApplyDamage(other, knockdownDamage, reason);
                ApplyCaidaStatuses(team, other);
                amulets.OnKnockdown(team, State.CurrentSeat);
                if (played.PlayedFromHold)
                    State.SuperCaidas[(int)team]++;
                else
                    State.Caidas[(int)team]++;
            }
            if (sweep)
            {
                State.Limpias[(int)team]++;
                ApplyDamage(other, CaptureRules.LimpiaDamage, "limpia");
            }

            for (int i = 0; i < taken.Count; i++)
            {
                taken[i].GridIndex = null;
                items.ForgetFaceDown(taken[i].Id);
                State.GetCarton(team).Add(taken[i]);
            }
            played.GridIndex = null;
            State.GetCarton(team).Add(played);
            TrimCartonToMax(team);

            string kind = option.IsKnockdown ? "Caída" : option.Kind == CaptureKind.Equal ? "Igual" : "Suma";
            string details = option.IsKnockdown ? " ¡Caída!" : "";
            if (sweep) details += " ¡Limpia!";
            int cardsCollected = taken.Count + 1;
            State.CartonCollected[(int)team] += cardsCollected;
            Add("CaptureStarted", kind + ": " + TeamName(team) + " recoge " + cardsCollected + " cartas." + details);

            // La limpia quita todo el Poison del equipo que la hace, antes de que esta carta lo cobre.
            // RivalLimpiaClearsPoison en false deja el Poison del rival para que esa carta lo cobre.
            bool limpiaClears = team != TeamId.Them || RivalLimpiaClearsPoison;
            if (sweep && limpiaClears && statuses.Has(team, TeamStatusKind.Poison))
            {
                statuses.Clear(team, TeamStatusKind.Poison);
                Add("StatusCleared", TeamName(team) + " ya no tiene Poison.");
            }

            int amuletHeal = amulets.CaptureHealAmount(team, cardsCollected);
            if (amuletHeal > 0)
                HealTeamHp(team, amuletHeal, "amuleto");

            if (State.GetHp(other) <= 0)
                EndMatch(team == TeamId.Us ? MatchResult.Victory : MatchResult.Defeat);
        }

        /// <summary>
        /// Quita cartas viejas del cartón del equipo activador y daña al rival.
        /// </summary>
        private bool StrikeWithCarton(TeamId team, int cardsRequired, int damage)
        {
            int need = ItemEffectMath.ClampCartonCardsRequired(cardsRequired);
            int dmg = ItemEffectMath.ClampCartonStrikeDamage(damage);
            List<Card> carton = State.GetCarton(team);
            if (carton.Count < need) return false;

            for (int i = 0; i < need; i++)
                carton.RemoveAt(0);

            TeamId other = team == TeamId.Us ? TeamId.Them : TeamId.Us;
            Add("ItemUsed", TeamName(team) + " gasta " + need
                + " cartas de cartón. Quedan " + carton.Count + ".");
            ApplyDamage(other, dmg, "ítem de cartón");
            if (State.GetHp(other) <= 0)
                EndMatch(team == TeamId.Us ? MatchResult.Victory : MatchResult.Defeat);
            return true;
        }

        private bool RecoverTeamHp(TeamId team, int heal)
        {
            int amount = ItemEffectMath.ClampHealHp(heal);
            return HealTeamHp(team, amount, "ítem");
        }

        private bool HealTeamHp(TeamId team, int amount, string source)
        {
            int before = State.GetHp(team);
            if (before >= State.MaxHp) return false;
            int after = before + amount;
            if (after > State.MaxHp) after = State.MaxHp;
            int gained = after - before;
            if (gained <= 0) return false;
            State.Hp[(int)team] = after;
            Add("HpChanged", TeamName(team) + ": " + after + " HP.");
            if (source == "ítem")
                Add("ItemUsed", TeamName(team) + " recupera " + gained + " HP.");
            else
                Add("HpHealed", TeamName(team) + " recupera " + gained + " HP por " + source + ".");
            return true;
        }

        private void ApplyDamage(TeamId target, int amount, string reason)
        {
            int applied = Math.Min(amount, State.Hp[(int)target]);
            if (applied <= 0) return;
            State.Hp[(int)target] -= applied;
            Add("DamageDealt", TeamName(target) + " pierde " + applied + " de vida por " + reason + ".");
            Add("HpChanged", TeamName(target) + ": " + State.GetHp(target) + " HP.");
        }

        private bool UseItem(UseItemCommand command)
        {
            if (command == null || State.MatchOver) return false;
            if (State.Phase != MatchPhase.AwaitingPlay
                && State.Phase != MatchPhase.AwaitingCaptureChoice)
                return false;
            if (!ItemMath.IsValidSlotIndex(command.SlotIndex)) return false;
            SeatId activator = command.HasActivatingSeat ? command.ActivatingSeat : State.CurrentSeat;
            ItemEffectKind effectKind = ItemEffectMath.ClampKind(command.EffectKind);
            // Los ítems del equipo local solo se usan en el turno del jugador.
            if (command.Team == TeamId.Us && State.CurrentSeat != SeatId.Player)
                return false;

            if (effectKind == ItemEffectKind.CardSwap)
            {
                if (State.Phase != MatchPhase.AwaitingPlay) return false;
                if (State.Table.Count == 0) return false;
                SeatState activatorSeat = State.GetSeat(activator);
                if (activatorSeat == null || activatorSeat.Hand.Count == 0) return false;
            }

            if (effectKind == ItemEffectKind.HandRefresh)
            {
                if (State.Phase != MatchPhase.AwaitingPlay) return false;
                SeatState activatorSeat = State.GetSeat(activator);
                if (activatorSeat == null || activatorSeat.Hand.Count == 0) return false;
            }

            if (effectKind == ItemEffectKind.HpRecover)
            {
                if (State.Phase != MatchPhase.AwaitingPlay) return false;
                if (State.GetHp(command.Team) >= State.MaxHp) return false;
            }

            if (effectKind == ItemEffectKind.CartonStrike)
            {
                if (State.Phase != MatchPhase.AwaitingPlay) return false;
                int need = ItemEffectMath.ClampCartonCardsRequired(command.CartonCardsRequired);
                if (State.GetCarton(command.Team).Count < need) return false;
            }

            // El kind crudo: un efecto futuro registrado (p. ej. 999) no debe caer en este corte.
            if (command.EffectKind == ItemEffectKind.StatusOnCaida)
            {
                if (State.Phase != MatchPhase.AwaitingPlay) return false;
                if (TeamStatusMath.Clamp(command.Status) == TeamStatusKind.None) return false;
            }

            if (command.EffectKind == ItemEffectKind.StatusCleanse)
            {
                if (State.Phase != MatchPhase.AwaitingPlay) return false;
                TeamStatusKind cleanse = TeamStatusMath.Clamp(command.Status);
                if (cleanse == TeamStatusKind.None) return false;
                if (!statuses.Has(command.Team, cleanse)
                    && (ItemEffectMath.ClampCleanseFallbackHealHp(command.CleanseFallbackHealHp) == 0
                        || State.GetHp(command.Team) >= State.MaxHp))
                    return false;
            }

            if (effectKind == ItemEffectKind.TableFaceDown)
            {
                if (command.Team == TeamId.Us
                    ? !CanFlipTableBeforeThrow(command.MinTableCards)
                    : CountFlippableCards(command.Team) == 0)
                    return false;
            }

            // Solo en el turno de quien lo activa, antes de lanzar su carta.
            if (effectKind == ItemEffectKind.ItemBlock
                && (activator != State.CurrentSeat || State.GetSeat(activator).Team != command.Team
                    || !CanBlockItems(command.Team)))
                return false;

            SeatItemEffect seatEffect;
            if (seatEffects.TryGetValue(command.EffectKind, out seatEffect))
                return UseSeatEffect(new SeatItemUse(command, command.EffectKind, activator), seatEffect);

            if (!items.TryUse(
                    command.Team,
                    command.SlotIndex,
                    command.EffectKind,
                    command.DurationTurns,
                    command.ExtraCaidaDamage,
                    command.HasCooldown,
                    command.CooldownKind,
                    command.CooldownCount,
                    activator,
                    command.CaidaMultiplier,
                    command.DurationUnit))
                return false;

            string teamName = TeamName(command.Team);
            if (effectKind == ItemEffectKind.CardSwap)
            {
                Add("ItemTargeting", teamName + " elige una carta de la mesa.");
                return true;
            }

            if (effectKind == ItemEffectKind.HandRefresh)
                return RefreshActivatorHand(activator);

            if (effectKind == ItemEffectKind.HpRecover)
                return RecoverTeamHp(command.Team, command.HealHp);

            if (effectKind == ItemEffectKind.CartonStrike)
                return StrikeWithCarton(command.Team, command.CartonCardsRequired, command.CartonStrikeDamage);

            if (effectKind == ItemEffectKind.TableFaceDown)
            {
                for (int i = 0; i < State.Table.Count; i++)
                    items.SetFaceDown(State.Table[i].Id, Opposite(command.Team));
                if (command.Team == TeamId.Us)
                    items.ArmFaceDownThrow(command.SlotIndex);
                Add("ItemUsed", teamName + " voltea las cartas de la mesa para "
                    + TeamName(Opposite(command.Team)) + ".");
                return true;
            }

            if (command.EffectKind == ItemEffectKind.StatusOnCaida)
            {
                items.ArmStatusOnCaida(
                    command.Team,
                    command.SlotIndex,
                    command.Status,
                    command.PoisonAmount,
                    command.PoisonDamagePerTurn,
                    command.PoisonDurationRounds);
                Add("ItemUsed", teamName + " activa ítem: la caída aplica "
                    + TeamStatusMath.DisplaySpanish(command.Status) + " durante "
                    + ItemEffectMath.ClampDurationTurns(command.DurationTurns) + " turno(s).");
                return true;
            }

            if (command.EffectKind == ItemEffectKind.StatusCleanse)
            {
                if (!statuses.Has(command.Team, command.Status))
                    return RecoverTeamHp(command.Team, command.CleanseFallbackHealHp);
                statuses.Clear(command.Team, command.Status);
                Add("ItemUsed", teamName + " quita " + TeamStatusMath.DisplaySpanish(command.Status) + ".");
                Add("StatusCleared", teamName + " ya no tiene " + TeamStatusMath.DisplaySpanish(command.Status) + ".");
                return true;
            }

            if (effectKind == ItemEffectKind.ItemBlock)
            {
                TeamId blockedTeam = Opposite(command.Team);
                items.BlockTeam(blockedTeam, command.SlotIndex);
                // Un asiento sin más turnos en la ronda no retiene el bloqueo.
                for (int i = 0; i < State.Seats.Length; i++)
                    if (State.Seats[i].Team == blockedTeam && !SeatPlaysAgainThisRound(State.Seats[i].Id))
                        items.OnSeatTurnEnded(State.Seats[i].Id, blockedTeam);
                Add("ItemUsed", teamName + " bloquea los ítems de " + TeamName(Opposite(command.Team)) + ".");
                return true;
            }

            if (ItemEffectMath.ClampKind(command.EffectKind) == ItemEffectKind.CaidaBonus)
            {
                int y = ItemEffectMath.ClampExtraCaidaDamage(command.ExtraCaidaDamage);
                int m = ItemEffectMath.ClampCaidaMultiplier(command.CaidaMultiplier);
                string detail = teamName + " activa ítem: caída +" + y;
                if (ItemEffectMath.IsCaidaMultiplierActive(m))
                    detail += ", luego ×" + m;
                detail += " durante "
                    + ItemEffectMath.ClampDurationTurns(command.DurationTurns)
                    + " turno(s).";
                Add("ItemUsed", detail);
            }
            else
            {
                Add("ItemUsed", teamName + " usa un ítem.");
            }

            return true;
        }

        private void BlockSeatCards(TeamId team, int slot, SeatId targetSeat, int count)
        {
            SeatState target = State.GetSeat(targetSeat);
            List<Guid> picked = CardBlockMath.Pick(target.Hand, CardBlockMath.ClampCount(count), cardBlockRandom);
            items.BlockCards(target.Id, picked, team, slot);
            Add("ItemUsed", TeamName(team) + " bloquea " + picked.Count + " cartas de la mano de "
                + target.DisplayName + ".");
        }

        private bool ChooseItemTableCard(Guid cardId)
        {
            if (State.MatchOver || !items.IsAwaitingTableCard) return false;
            if (FindTableCard(cardId) == null) return false;
            return items.TryChooseTableCard(cardId);
        }

        private bool ChooseItemHandCard(Guid cardId)
        {
            if (State.MatchOver || !items.IsAwaitingHandCard) return false;
            Guid tableId;
            if (!items.TryGetPendingTableCard(out tableId)) return false;

            SeatId activator = items.PendingActivatingSeat;
            SeatState seat = State.GetSeat(activator);
            Card handCard = FindCard(seat, cardId);
            Card tableCard = FindTableCard(tableId);
            if (seat == null || handCard == null || tableCard == null) return false;

            int handIndex = seat.Hand.IndexOf(handCard);
            int tableIndex = State.Table.IndexOf(tableCard);
            if (handIndex < 0 || tableIndex < 0) return false;

            bool lostHold = handCard.InHold;
            if (lostHold)
            {
                handCard.InHold = false;
                handCard.HoldReady = false;
                handCard.PlayedFromHold = false;
                if (seat.Hold != null && seat.Hold.Card == handCard)
                    seat.Hold.Card = null;
            }

            tableCard.InHold = false;
            tableCard.HoldReady = false;
            tableCard.PlayedFromHold = false;
            handCard.GridIndex = tableCard.GridIndex;
            tableCard.GridIndex = null;

            seat.Hand[handIndex] = tableCard;
            State.Table[tableIndex] = handCard;
            if (State.LastUncapturedCard == tableCard)
                State.LastUncapturedCard = handCard;

            if (!items.TryCommitCardSwap()) return false;
            items.ForgetFaceDown(tableCard.Id);
            items.MoveBlockedCard(activator, handCard.Id, tableCard.Id);

            string holdNote = lostHold ? " La carta que salió de la mano pierde el hold." : "";
            Add("ItemUsed", seat.DisplayName + " intercambia " + handCard.ShortName
                + " de la mano con " + tableCard.ShortName + " de la mesa." + holdNote);
            return true;
        }

        private Card FindTableCard(Guid id)
        {
            for (int i = 0; i < State.Table.Count; i++)
                if (State.Table[i] != null && State.Table[i].Id == id) return State.Table[i];
            return null;
        }

        /// <summary>
        /// Descarta la mano de quien activa, incluido el hold, baraja esas cartas
        /// de vuelta al mazo y roba la misma cantidad. El hold se pierde.
        /// </summary>
        private bool RefreshActivatorHand(SeatId activator)
        {
            SeatState seat = State.GetSeat(activator);
            if (seat == null || seat.Hand.Count == 0) return false;

            int drawCount = seat.Hand.Count;
            int blockedCount = items.BlockedCardCount(activator);
            bool lostHold = false;
            for (int i = 0; i < seat.Hand.Count; i++)
            {
                Card card = seat.Hand[i];
                if (card == null) continue;
                if (card.InHold) lostHold = true;
                card.InHold = false;
                card.HoldReady = false;
                card.PlayedFromHold = false;
                card.GridIndex = null;
                State.Deck.Add(card);
            }

            seat.Hand.Clear();
            if (seat.Hold != null)
                seat.Hold.Card = null;

            for (int i = State.Deck.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                Card temp = State.Deck[i];
                State.Deck[i] = State.Deck[j];
                State.Deck[j] = temp;
            }

            for (int i = 0; i < drawCount && State.Deck.Count > 0; i++)
            {
                seat.Hand.Add(State.Deck[0]);
                State.Deck.RemoveAt(0);
            }

            // El bloqueo sigue sobre la mano nueva.
            if (blockedCount > 0)
                items.ReplaceBlockedCards(activator, CardBlockMath.Pick(seat.Hand, blockedCount, cardBlockRandom));

            string holdNote = lostHold ? " El hold se pierde." : "";
            Add("ItemUsed", seat.DisplayName + " renueva la mano: descarta "
                + drawCount + " y roba " + seat.Hand.Count + "." + holdNote);
            return true;
        }

        private void ApplyCaidaStatuses(TeamId source, TeamId target)
        {
            bool before = statuses.Has(target, TeamStatusKind.Poison);
            int stacksBefore = statuses.PoisonAmount(target);
            items.ApplyArmedStatuses(source, statuses, target);
            if (!statuses.Has(target, TeamStatusKind.Poison)) return;
            int stacks = statuses.PoisonAmount(target);
            int tick = statuses.PoisonDamagePerTurn(target);
            if (!before)
                Add("StatusApplied", TeamName(target) + " queda con Poison (" + stacks + ", −" + tick + " por carta lanzada).");
            else if (stacks > stacksBefore)
                Add("StatusApplied", TeamName(target) + " suma Poison (" + stacks + ", −" + tick + " por carta lanzada).");
        }

        /// <summary>Poison daña solo al equipo de quien acaba de lanzar una carta.</summary>
        private void TickTeamStatuses(TeamId throwingTeam)
        {
            TickPoison(throwingTeam);
            if (State.MatchOver) return;
            bool usDead = State.GetHp(TeamId.Us) <= 0;
            bool themDead = State.GetHp(TeamId.Them) <= 0;
            if (usDead)
                EndMatch(MatchResult.Defeat);
            else if (themDead)
                EndMatch(MatchResult.Victory);
        }

        private void TickPoison(TeamId team)
        {
            int damage = statuses.PoisonDamagePerTurn(team);
            if (damage <= 0) return;
            ApplyDamage(team, damage, "veneno");
        }

        private void FinishResolvedPlay()
        {
            // El lanzamiento boca abajo vale solo para el turno en que se activó.
            items.TakeFaceDownThrow();
            items.EndUseTurn();
            if (State.MatchOver) return;
            TickTeamStatuses(State.GetSeat(State.CurrentSeat).Team);
            if (State.MatchOver) return;
            items.OnSeatTurnEnded(State.CurrentSeat, State.GetSeat(State.CurrentSeat).Team);
            amulets.OnSeatTurnEnded(State.CurrentSeat);
            State.Phase = MatchPhase.AwaitingPlay;
            if (AllHandsEmpty())
            {
                if (State.Deck.Count > 0) StartDeal();
                else EndRound();
                return;
            }

            int next = ((int)State.CurrentSeat + 1) % 4;
            for (int step = 0; step < 4; step++)
            {
                if (State.Seats[next].Hand.Count > 0)
                {
                    State.CurrentSeat = (SeatId)next;
                    BeginCurrentTurn();
                    return;
                }
                if (!SeatPlaysAgainThisRound((SeatId)next))
                {
                    items.OnSeatTurnEnded((SeatId)next, State.Seats[next].Team);
                    items.OnSeatTurnSkipped((SeatId)next);
                }
                amulets.OnSeatTurnEnded((SeatId)next);
                next = (next + 1) % 4;
            }

            if (State.Deck.Count > 0) StartDeal();
            else EndRound();
        }

        /// <summary>True si el asiento todavía juega otra carta en esta ronda.</summary>
        public bool SeatPlaysAgainThisRound(SeatId seat)
        {
            return State.Deck.Count > 0 || State.GetSeat(seat).Hand.Count > 0;
        }

        public bool TeamPlaysAgainThisRound(TeamId team)
        {
            for (int i = 0; i < State.Seats.Length; i++)
                if (State.Seats[i].Team == team && SeatPlaysAgainThisRound(State.Seats[i].Id))
                    return true;
            return false;
        }

        /// <summary>
        /// Hace falta que alguien que usa los ítems del equipo contrario
        /// todavía juegue en esta ronda y que esos ítems no estén ya bloqueados.
        /// </summary>
        public bool CanBlockItems(TeamId team)
        {
            if (State == null || State.MatchOver || State.Phase != MatchPhase.AwaitingPlay) return false;
            TeamId target = Opposite(team);
            if (items.IsTeamBlocked(target)) return false;
            for (int i = 0; i < State.Seats.Length; i++)
            {
                SeatId seat = State.Seats[i].Id;
                if (MatchItemRuntime.SeatUsesTeamItems(seat, target) && SeatPlaysAgainThisRound(seat))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Primera mano válida para el bloqueo de cartas. Para el rival es siempre la del jugador.
        /// Para el jugador solo indica que hay algún rival que puede elegir.
        /// </summary>
        public bool TryFindCardBlockTarget(TeamId team, int count, out SeatId target)
        {
            target = SeatId.Player;
            if (State == null) return false;
            for (int i = 0; i < State.Seats.Length; i++)
            {
                if (!CanCardBlockSeat(team, count, State.Seats[i].Id)) continue;
                target = State.Seats[i].Id;
                return true;
            }
            return false;
        }

        /// <summary>True si ese equipo puede bloquear cartas de la mano de ese asiento.</summary>
        public bool CanCardBlockSeat(TeamId team, int count, SeatId seatId)
        {
            if (State == null || State.MatchOver || State.Phase != MatchPhase.AwaitingPlay) return false;
            if (!MatchItemRuntime.SeatUsesTeamItems(seatId, Opposite(team))) return false;
            return HandCanBeBlocked(State.GetSeat(seatId), count);
        }

        private bool HandCanBeBlocked(SeatState seat, int count)
        {
            if (State.MatchOver || State.Phase != MatchPhase.AwaitingPlay) return false;
            return seat.Hand.Count >= CardBlockMath.MinHandCards(count)
                && items.BlockedCardCount(seat.Id) == 0
                && CountPlayableCards(seat) > 0;
        }

        /// <summary>True si el bloqueo que espera objetivo acepta ese asiento.</summary>
        public bool CanChooseCardBlockTarget(SeatId seat)
        {
            return items.IsAwaitingCardBlockTarget && CanChooseSeatTarget(seat);
        }

        private int CountPlayableCards(SeatState seat)
        {
            int count = 0;
            for (int i = 0; i < seat.Hand.Count; i++)
                if (CardBlockMath.IsPlayable(seat.Hand[i]) && !items.IsCardBlocked(seat.Id, seat.Hand[i].Id))
                    count++;
            return count;
        }

        /// <summary>Nadie empieza su turno sin una carta que pueda lanzar.</summary>
        private void EnsurePlayableCard(SeatState seat)
        {
            if (items.BlockedCardCount(seat.Id) == 0 || CountPlayableCards(seat) > 0) return;
            for (int i = 0; i < seat.Hand.Count; i++)
            {
                if (!CardBlockMath.IsPlayable(seat.Hand[i])) continue;
                items.UnblockCard(seat.Id, seat.Hand[i].Id);
                return;
            }
        }

        /// <summary>
        /// True si la mesa permite que el jugador la voltee antes de lanzar su carta.
        /// No mira de quién es el turno: sirve también para apagar el ícono.
        /// </summary>
        public bool CanFlipTableBeforeThrow(int minTableCards)
        {
            if (State == null || items.NextThrowFaceDown) return false;
            if (State.Table.Count < Math.Max(1, minTableCards)) return false;
            return CountFlippableCards(TeamId.Us) > 0;
        }

        /// <summary>
        /// Cartas que el equipo voltearía ahora. 0 si no se puede voltear:
        /// mesa vacía, todo ya volteado o ningún rival vuelve a jugar en la ronda.
        /// </summary>
        public int CountFlippableCards(TeamId team)
        {
            if (State == null || State.MatchOver || State.Phase != MatchPhase.AwaitingPlay) return 0;
            TeamId target = Opposite(team);
            if (!TeamPlaysAgainThisRound(target)) return 0;
            int count = 0;
            for (int i = 0; i < State.Table.Count; i++)
                if (!items.IsFaceDownFor(State.Table[i].Id, target)) count++;
            return count;
        }

        private bool AllHandsEmpty()
        {
            for (int i = 0; i < State.Seats.Length; i++)
                if (State.Seats[i].Hand.Count > 0) return false;
            return true;
        }

        private void StartDeal()
        {
            State.HandIndex++;
            for (int i = 0; i < State.Seats.Length; i++)
            {
                State.Seats[i].Hold = new HoldState();
                for (int j = 0; j < State.Seats[i].Hand.Count; j++)
                {
                    State.Seats[i].Hand[j].InHold = false;
                    State.Seats[i].Hand[j].HoldReady = false;
                    State.Seats[i].Hand[j].PlayedFromHold = false;
                }
            }
            DealFiveEach();
            State.LastUncapturedCard = null;
            State.LastUncapturedTeam = null;
            State.CurrentSeat = State.RoundFirstSeat;
            State.Phase = MatchPhase.AwaitingPlay;
            Add("DealOccurred", "Reparto " + (State.HandIndex + 1) + ": 5 cartas para cada asiento.");
            items.OnMatchEvent(ItemCooldownMath.EventDealOccurred, State.CurrentSeat);
            // Mano nueva ≠ turno nuevo: Por turno descuenta al TurnStarted del dueño,
            // también cuando el reparto deja el turno en ese asiento.
            BeginCurrentTurn();
        }

        private void EndRound()
        {
            // El daño por conteo de cartón al fin de ronda ya no existe:
            // el cartón alimenta la barra de poder y persiste entre rondas hasta usarse.
            int cartonUs = State.GetCarton(TeamId.Us).Count;
            int cartonThem = State.GetCarton(TeamId.Them).Count;
            Add("RoundEnded", "Fin de ronda. Cartón acumulado: nosotros " + cartonUs + ", rivales " + cartonThem + ".");
            items.OnMatchEvent(ItemCooldownMath.EventRoundEnded, State.CurrentSeat);
            bool usPoisoned = statuses.Has(TeamId.Us, TeamStatusKind.Poison);
            bool themPoisoned = statuses.Has(TeamId.Them, TeamStatusKind.Poison);
            statuses.OnRoundEnded();
            if (usPoisoned && !statuses.Has(TeamId.Us, TeamStatusKind.Poison))
                Add("StatusCleared", TeamName(TeamId.Us) + " ya no tiene Poison.");
            if (themPoisoned && !statuses.Has(TeamId.Them, TeamStatusKind.Poison))
                Add("StatusCleared", TeamName(TeamId.Them) + " ya no tiene Poison.");
            State.Table.Clear();
            State.LastUncapturedCard = null;
            State.LastUncapturedTeam = null;
            State.RoundFirstSeat = (SeatId)(((int)State.RoundFirstSeat + 1) % 4);
            State.RoundNumber++;
            State.Phase = MatchPhase.BetweenRounds;
            StartRound();
        }

        private void StartRound()
        {
            State.Phase = MatchPhase.Dealing;
            State.Deck.Clear();
            State.Table.Clear();
            items.ClearFaceDown();
            State.LastUncapturedCard = null;
            State.LastUncapturedTeam = null;
            for (int suit = 0; suit < 4; suit++)
                for (int i = 0; i < CaptureRules.Ranks.Length; i++)
                    State.Deck.Add(new Card((Suit)suit, CaptureRules.Ranks[i]));

            for (int i = State.Deck.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                Card temp = State.Deck[i];
                State.Deck[i] = State.Deck[j];
                State.Deck[j] = temp;
            }

            for (int i = 0; i < State.Seats.Length; i++)
            {
                State.Seats[i].Hand.Clear();
                State.Seats[i].Hold = new HoldState();
            }
            State.HandIndex = 0;
            amulets.ResetRoundState();
            DealFiveEach();
            State.CurrentSeat = State.RoundFirstSeat;
            State.Phase = MatchPhase.AwaitingPlay;
            Add("DealOccurred", "Nueva ronda. Reparto 1: 5 cartas para cada asiento.");
            items.OnMatchEvent(ItemCooldownMath.EventDealOccurred, State.CurrentSeat);
            BeginCurrentTurn();
        }

        private void BeginCurrentTurn()
        {
            EnsurePlayableCard(State.GetSeat(State.CurrentSeat));
            Add("TurnStarted", "Turno de " + State.GetSeat(State.CurrentSeat).DisplayName + ".");
            items.OnMatchEvent(ItemCooldownMath.EventTurnStarted, State.CurrentSeat);
        }

        private void DealFiveEach()
        {
            bool us = amulets.IsPartnerRankEchoEquipped(TeamId.Us);
            bool them = amulets.IsPartnerRankEchoEquipped(TeamId.Them);
            if (!us && !them)
            {
                DealRoundRobin();
                return;
            }

            // Con Cachito, el primer asiento cierra su mano y el compañero
            // se reparte mientras todavía quedan cartas sin entregar.
            if (us) DealTeamWithCachito(TeamId.Us);
            if (them) DealTeamWithCachito(TeamId.Them);
            if (!us) DealTeamInSeatOrder(TeamId.Us);
            if (!them) DealTeamInSeatOrder(TeamId.Them);
        }

        private void DealRoundRobin()
        {
            for (int card = 0; card < 5; card++)
                for (int seat = 0; seat < State.Seats.Length; seat++)
                    DealOneCard(State.Seats[seat]);
        }

        private void DealTeamWithCachito(TeamId team)
        {
            DealSeatCards(MatchAmuletRuntime.LeadSeat(team), 5);
            ApplyPartnerRankEcho(team);
            FillSeatToFive(MatchAmuletRuntime.PartnerSeat(team));
        }

        private void DealTeamInSeatOrder(TeamId team)
        {
            DealSeatCards(MatchAmuletRuntime.LeadSeat(team), 5);
            DealSeatCards(MatchAmuletRuntime.PartnerSeat(team), 5);
        }

        private void DealSeatCards(SeatId seatId, int count)
        {
            SeatState seat = State.GetSeat(seatId);
            for (int i = 0; i < count; i++)
                DealOneCard(seat);
        }

        private void FillSeatToFive(SeatId seatId)
        {
            SeatState seat = State.GetSeat(seatId);
            if (seat == null) return;
            while (seat.Hand.Count < 5 && State.Deck.Count > 0)
                DealOneCard(seat);
        }

        private void DealOneCard(SeatState seat)
        {
            if (seat == null || State.Deck.Count == 0) return;
            int index = 0;
            if (ShouldBiasFirstHandDeal(seat))
                index = MatchAmuletRuntime.PickFirstHandRankIndex(
                    State.Deck, seat.Hand, random);
            seat.Hand.Add(State.Deck[index]);
            State.Deck.RemoveAt(index);
        }

        /// <summary>
        /// Cachito: con la mano del primer asiento ya completa y antes de
        /// repartir al compañero, este puede recibir un valor coincidente
        /// desde cartas que todavía no se han entregado. Si ya tiene 5, cambia una.
        /// No se toca una carta ya repartida ni la mano sesgada por Tazo.
        /// </summary>
        private void ApplyPartnerRankEcho(TeamId team)
        {
            if (!amulets.IsPartnerRankEchoEquipped(team)) return;

            SeatState lead = State.GetSeat(MatchAmuletRuntime.LeadSeat(team));
            SeatState partner = State.GetSeat(MatchAmuletRuntime.PartnerSeat(team));
            if (lead == null || partner == null) return;

            List<int> ranks = new List<int>();
            for (int i = 0; i < lead.Hand.Count; i++)
            {
                int rank = lead.Hand[i].Rank;
                if (!ranks.Contains(rank)) ranks.Add(rank);
            }

            for (int r = 0; r < ranks.Count; r++)
            {
                int rank = ranks[r];
                if (!amulets.RollPartnerRankEcho(random)) continue;
                if (HandHasRank(partner.Hand, rank)) continue;

                int deckIndex = IndexOfRank(State.Deck, rank);
                if (deckIndex < 0) continue;

                Card incoming = State.Deck[deckIndex];
                if (partner.Hand.Count < 5)
                {
                    partner.Hand.Add(incoming);
                    State.Deck.RemoveAt(deckIndex);
                    continue;
                }

                int giveBack = PartnerCardToReplace(partner.Hand, rank);
                if (giveBack < 0) continue;

                State.Deck[deckIndex] = partner.Hand[giveBack];
                partner.Hand[giveBack] = incoming;
            }
        }

        private static bool HandHasRank(List<Card> hand, int rank)
        {
            for (int i = 0; i < hand.Count; i++)
                if (hand[i] != null && hand[i].Rank == rank) return true;
            return false;
        }

        private static int IndexOfRank(List<Card> deck, int rank)
        {
            for (int i = 0; i < deck.Count; i++)
                if (deck[i] != null && deck[i].Rank == rank) return i;
            return -1;
        }

        private static int PartnerCardToReplace(List<Card> hand, int rank)
        {
            for (int i = hand.Count - 1; i >= 0; i--)
            {
                if (hand[i] == null) continue;
                if (hand[i].Rank != rank) return i;
            }

            return -1;
        }

        private bool ShouldBiasFirstHandDeal(SeatState seat)
        {
            if (seat == null || State.HandIndex != 0) return false;
            if (!amulets.IsFirstHandRankBiasEquipped(seat.Team)) return false;
            return MatchAmuletRuntime.IsPlayerSeat(seat.Team, seat.Id);
        }

        private void TrimCartonToMax(TeamId team)
        {
            List<Card> carton = State.GetCarton(team);
            while (carton.Count > CartonPowerMath.MaxCards)
                carton.RemoveAt(0);
        }

        /// <summary>Cierra la partida con el mismo final que una victoria o derrota normal.</summary>
        public void Finish(MatchResult result)
        {
            if (State == null || State.MatchOver) return;
            if (result != MatchResult.Victory && result != MatchResult.Defeat) return;
            events.Clear();
            EndMatch(result);
        }

        public List<MatchEvent> DrainEvents()
        {
            var copy = new List<MatchEvent>(events);
            events.Clear();
            return copy;
        }

        private void EndMatch(MatchResult result)
        {
            State.Result = result;
            State.MatchOver = true;
            State.Phase = MatchPhase.MatchOver;
            Add("MatchEnded", MatchResultMessageMath.FallbackFor(result));
            items.OnMatchEvent(ItemCooldownMath.EventMatchEnded, State.CurrentSeat);
        }

        private static TeamId Opposite(TeamId team)
        {
            return team == TeamId.Us ? TeamId.Them : TeamId.Us;
        }

        private static string TeamName(TeamId team)
        {
            return team == TeamId.Us ? "Nosotros" : "Rivales";
        }

        private static Card FindCard(SeatState seat, Guid id)
        {
            for (int i = 0; i < seat.Hand.Count; i++)
                if (seat.Hand[i].Id == id) return seat.Hand[i];
            return null;
        }

        private void Add(string kind, string message)
        {
            events.Add(new MatchEvent(kind, message));
        }

        private List<MatchEvent> CopyEvents()
        {
            return new List<MatchEvent>(events);
        }
    }
}
