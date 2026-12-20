namespace Malandro.Core
{
    /// <summary>
    /// Amuletos pasivos. El efecto dura mientras el amuleto está equipado.
    /// Tortilla: caída del jugador arma el doble; la siguiente caída del compañero lo cobra.
    /// </summary>
    public sealed class MatchAmuletRuntime
    {
        private readonly bool[] partnerCaidaDouble = new bool[2];
        private readonly bool[] evenCaidaRankBase = new bool[2];
        private readonly bool[] captureThreeHeal = new bool[2];

        public const int CaptureThreeHealThreshold = 3;
        public const int CaptureThreeHealAmount = 3;
        private readonly bool[] armed = new bool[2];

        public void ResetMatchState()
        {
            armed[0] = false;
            armed[1] = false;
        }

        public void SetPartnerCaidaDouble(TeamId team, bool equipped)
        {
            int i = Index(team);
            partnerCaidaDouble[i] = equipped;
            if (!equipped)
                armed[i] = false;
        }

        public bool IsPartnerCaidaDoubleEquipped(TeamId team)
        {
            return partnerCaidaDouble[Index(team)];
        }

        public void SetEvenCaidaRankBase(TeamId team, bool equipped)
        {
            evenCaidaRankBase[Index(team)] = equipped;
        }

        public bool IsEvenCaidaRankBaseEquipped(TeamId team)
        {
            return evenCaidaRankBase[Index(team)];
        }

        public void SetCaptureThreeHeal(TeamId team, bool equipped)
        {
            captureThreeHeal[Index(team)] = equipped;
        }

        public bool IsCaptureThreeHealEquipped(TeamId team)
        {
            return captureThreeHeal[Index(team)];
        }

        /// <summary>
        /// Cartas de la jugada: la jugada, las de la mesa de esa captura y el arrastre.
        /// </summary>
        public int CaptureHealAmount(TeamId team, int cardsCollected)
        {
            if (!captureThreeHeal[Index(team)]) return 0;
            if (cardsCollected < CaptureThreeHealThreshold) return 0;
            return CaptureThreeHealAmount;
        }

        /// <summary>
        /// Si el amuleto está equipado y el rango es 2, 4 o 6, el daño base pasa a ese valor.
        /// </summary>
        public int ReplaceKnockdownBaseDamage(TeamId team, int rank, int baseDamage)
        {
            if (!evenCaidaRankBase[Index(team)]) return baseDamage;
            if (rank == 2 || rank == 4 || rank == 6) return rank;
            return baseDamage;
        }

        public bool IsArmed(TeamId team)
        {
            return armed[Index(team)];
        }

        /// <summary>True si esta caída del compañero debe duplicarse.</summary>
        public bool ShouldDoublePartnerCaida(TeamId team, SeatId seat)
        {
            int i = Index(team);
            return partnerCaidaDouble[i] && armed[i] && IsPartnerSeat(team, seat);
        }

        public void OnKnockdown(TeamId team, SeatId seat)
        {
            int i = Index(team);
            if (!partnerCaidaDouble[i]) return;

            if (IsPlayerSeat(team, seat))
            {
                armed[i] = true;
                return;
            }

            if (IsPartnerSeat(team, seat) && armed[i])
                armed[i] = false;
        }

        /// <summary>
        /// El turno del compañero terminó o se saltó. Si no cobró el doble, se pierde.
        /// </summary>
        public void OnSeatTurnEnded(SeatId seat)
        {
            TeamId team = TeamForSeat(seat);
            if (!IsPartnerSeat(team, seat)) return;
            armed[Index(team)] = false;
        }

        public static bool IsPlayerSeat(TeamId team, SeatId seat)
        {
            return team == TeamId.Us ? seat == SeatId.Player : seat == SeatId.RivalA;
        }

        public static bool IsPartnerSeat(TeamId team, SeatId seat)
        {
            return team == TeamId.Us ? seat == SeatId.Partner : seat == SeatId.RivalB;
        }

        public static TeamId TeamForSeat(SeatId seat)
        {
            return seat == SeatId.RivalA || seat == SeatId.RivalB ? TeamId.Them : TeamId.Us;
        }

        private static int Index(TeamId team)
        {
            return team == TeamId.Them ? 1 : 0;
        }
    }
}
