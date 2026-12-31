namespace Malandro.Core
{
    /// <summary>Lo que la IA necesita saber de un ítem que aplica o limpia un Estado.</summary>
    public struct AiStatusItem
    {
        public ItemEffectKind Kind;
        public TeamStatusKind Status;
        public bool HasCooldown;
        public ItemCooldownKind CooldownKind;
        public int CooldownCount;

        public AiStatusItem(ItemEffectKind kind, TeamStatusKind status, bool hasCooldown,
            ItemCooldownKind cooldownKind, int cooldownCount)
        {
            Kind = kind;
            Status = TeamStatusMath.Clamp(status);
            HasCooldown = hasCooldown;
            CooldownKind = cooldownKind;
            CooldownCount = cooldownCount;
        }
    }

    /// <summary>
    /// La IA guarda su ítem de Limpiar estado, sin gastarlo en curarse, mientras el equipo
    /// contrario todavía pueda aplicarle ese Estado antes de que el ítem vuelva a estar listo.
    /// Con cooldown Por mano ×1 eso es el resto de la mano actual.
    /// </summary>
    public static class AiCleanseMath
    {
        private const int CardsPerHand = 5;
        private const int MaxRoundsAhead = 3;

        private struct Wait
        {
            public ItemCooldownKind Kind;
            public int Left;
            public bool Forever;

            public bool Ready { get { return !Forever && Left <= 0; } }

            public void Tick(ItemCooldownKind kind)
            {
                if (Kind == kind && Left > 0) Left--;
            }

            public static Wait AfterUse(AiStatusItem item)
            {
                Wait w = new Wait();
                w.Kind = ItemCooldownMath.KindOnUse(item.HasCooldown, item.CooldownKind);
                w.Left = ItemCooldownMath.UnitsOnUse(item.HasCooldown, item.CooldownCount);
                w.Forever = w.Kind == ItemCooldownKind.PorPartida || w.Kind == ItemCooldownKind.PorRun;
                return w;
            }
        }

        /// <param name="userSeats">Un bit por asiento que puede usar el ítem de limpieza.</param>
        /// <param name="opposing">Ítems del equipo contrario, por slot.</param>
        public static bool ShouldHold(
            MatchSimulation sim, TeamId team, int slot, AiStatusItem cleanse, int userSeats, AiStatusItem[] opposing)
        {
            if (sim == null || sim.State == null || opposing == null) return false;
            if (cleanse.Status == TeamStatusKind.None) return false;

            Wait cleanseWait = Wait.AfterUse(cleanse);
            if (cleanseWait.Kind == ItemCooldownKind.PorPartida)
            {
                int left = sim.Items.GetCooldownRemaining(team, slot);
                int uses = left > 0 ? left : cleanseWait.Left;
                // Queda otro uso para limpiar después de curarse.
                if (uses > 1) return false;
            }

            TeamId other = team == TeamId.Us ? TeamId.Them : TeamId.Us;
            for (int i = 0; i < opposing.Length && i < ItemMath.SlotsPerTeam; i++)
            {
                AiStatusItem source = opposing[i];
                if (source.Kind != ItemEffectKind.StatusOnCaida || source.Status != cleanse.Status) continue;
                if (Threatens(sim, team, other, i, source, cleanseWait, userSeats)) return true;
            }
            return false;
        }

        private static bool Threatens(MatchSimulation sim, TeamId team, TeamId other, int slot,
            AiStatusItem source, Wait cleanse, int userSeats)
        {
            MatchState state = sim.State;
            MatchItemRuntime items = sim.Items;

            bool open = items.IsStatusWindowOpen(other, slot);
            int windowLeft = items.GetEffectRemainingTurns(other, slot);
            SeatId activator = items.GetEffectActivator(other, slot);
            Wait afterUse = Wait.AfterUse(source);

            Wait wait = new Wait();
            wait.Kind = afterUse.Kind;
            if (!open && items.IsOnCooldown(other, slot))
            {
                if (afterUse.Forever) return false;
                wait.Left = items.GetCooldownRemaining(other, slot);
            }

            bool blocked = items.IsTeamBlocked(other);
            int[] cards = new int[4];
            for (int i = 0; i < 4; i++) cards[i] = state.Seats[i].Hand.Count;
            int current = (int)state.CurrentSeat;
            if (cards[current] > 0) cards[current]--;
            int deck = state.Deck.Count;
            int first = (int)state.RoundFirstSeat;
            int roundsAhead = 0;
            bool threatened = false;

            while (true)
            {
                int next = -1;
                if (cards[0] + cards[1] + cards[2] + cards[3] > 0)
                {
                    int seat = (current + 1) % 4;
                    for (int step = 0; step < 4; step++, seat = (seat + 1) % 4)
                    {
                        if (cards[seat] > 0) { next = seat; break; }
                        if (deck > 0) continue;
                        if (MatchItemRuntime.SeatUsesTeamItems((SeatId)seat, other)) blocked = false;
                        if (open && (int)activator == seat) { open = false; wait = afterUse; }
                    }
                }

                if (next < 0)
                {
                    if (deck <= 0)
                    {
                        if (++roundsAhead > MaxRoundsAhead)
                            return threatened || open || !wait.Forever;
                        if (open) { open = false; wait = afterUse; }
                        blocked = false;
                        wait.Tick(ItemCooldownKind.PorRonda);
                        cleanse.Tick(ItemCooldownKind.PorRonda);
                        deck = CaptureRules.Ranks.Length * 4;
                        first = (first + 1) % 4;
                    }
                    for (int c = 0; c < CardsPerHand; c++)
                        for (int i = 0; i < 4 && deck > 0; i++, deck--) cards[i]++;
                    wait.Tick(ItemCooldownKind.PorMano);
                    cleanse.Tick(ItemCooldownKind.PorMano);
                    next = first;
                }

                current = next;
                cards[current]--;
                SeatId id = (SeatId)current;
                bool sourceUser = MatchItemRuntime.SeatUsesTeamItems(id, other);
                if (sourceUser) wait.Tick(ItemCooldownKind.PorTurno);
                if (MatchItemRuntime.SeatUsesTeamItems(id, team)) cleanse.Tick(ItemCooldownKind.PorTurno);
                // Gastarlo ahora no costaría nada: para este turno ya estaría listo otra vez.
                if (cleanse.Ready) return false;
                if (open && id == activator && --windowLeft <= 0) { open = false; wait = afterUse; }

                if (threatened && (userSeats & (1 << current)) != 0) return true;
                if (!threatened && !open && wait.Forever) return false;

                if (state.Seats[current].Team == other && (open || (sourceUser && !blocked && wait.Ready)))
                    threatened = true;
                if (sourceUser) blocked = false;
            }
        }
    }
}
