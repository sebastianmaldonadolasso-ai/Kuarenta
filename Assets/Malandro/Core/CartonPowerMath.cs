namespace Malandro.Core
{
    /// <summary>
    /// Poder de cartón: barra por equipo (tope 40), umbral de uso 20, daño = cartas − 14.
    /// Reemplaza el daño por conteo de cartón al fin de ronda.
    /// </summary>
    public static class CartonPowerMath
    {
        public const int MaxCards = 40;
        public const int MinCardsToUse = 20;
        public const int DamageOffset = 14;

        public static int ClampCardCount(int count)
        {
            if (count < 0) return 0;
            if (count > MaxCards) return MaxCards;
            return count;
        }

        /// <summary>Fill 0..1 de la barra (100% = <see cref="MaxCards"/>).</summary>
        public static float Fill01(int cardCount)
        {
            int n = ClampCardCount(cardCount);
            return n / (float)MaxCards;
        }

        public static bool MeetsUseThreshold(int cardCount)
        {
            return cardCount >= MinCardsToUse;
        }

        /// <summary>Daño = cartas − 14; 0 si &lt; 20. Tope efectivo 40 cartas → 26.</summary>
        public static int DamageFromCards(int cardCount)
        {
            int n = ClampCardCount(cardCount);
            if (n < MinCardsToUse) return 0;
            return n - DamageOffset;
        }

        /// <summary>
        /// Quién puede activar el poder: solo Player (nosotros) o RivalA (rivales).
        /// Compañero y RivalB nunca.
        /// </summary>
        public static bool SeatMayActivate(SeatId seat)
        {
            return seat == SeatId.Player || seat == SeatId.RivalA;
        }

        public static TeamId TeamForSeat(SeatId seat)
        {
            switch (seat)
            {
                case SeatId.Player:
                case SeatId.Partner:
                    return TeamId.Us;
                default:
                    return TeamId.Them;
            }
        }

        public static bool CanUse(
            MatchPhase phase,
            bool matchOver,
            SeatId currentSeat,
            SeatId actorSeat,
            int teamCartonCount)
        {
            if (matchOver || phase != MatchPhase.AwaitingPlay) return false;
            if (currentSeat != actorSeat) return false;
            if (!SeatMayActivate(actorSeat)) return false;
            return MeetsUseThreshold(teamCartonCount);
        }

        /// <summary>IA Rival A: usar apenas tenga ≥ umbral (heurística simple, flag editable).</summary>
        public static bool AiShouldUseNow(bool aiAutoUseEnabled, SeatId seat, bool canUse)
        {
            if (!aiAutoUseEnabled) return false;
            if (seat != SeatId.RivalA) return false;
            return canUse;
        }
    }
}
