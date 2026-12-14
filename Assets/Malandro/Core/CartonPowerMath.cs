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
            return Fill01(cardCount, MaxCards);
        }

        public static float Fill01(int cardCount, int maxCards)
        {
            int max = maxCards > 0 ? maxCards : MaxCards;
            int n = cardCount < 0 ? 0 : (cardCount > max ? max : cardCount);
            return n / (float)max;
        }

        public static bool MeetsUseThreshold(int cardCount)
        {
            return MeetsUseThreshold(cardCount, MinCardsToUse);
        }

        public static bool MeetsUseThreshold(int cardCount, int readyThreshold)
        {
            int ready = readyThreshold > 0 ? readyThreshold : MinCardsToUse;
            return cardCount >= ready;
        }

        /// <summary>
        /// El fondo blanco no cambia. El relleno usa color “cargando” (&lt; umbral) o “listo” (≥ umbral).
        /// </summary>
        public static bool FillUsesReadyColor(int cardCount, int readyThreshold)
        {
            return MeetsUseThreshold(cardCount, readyThreshold);
        }

        /// <summary>
        /// Anclas X del Fill dentro del track: Us crece L→R; Them R→L.
        /// fill01=0 → ancho 0; fill01=1 → ancho completo.
        /// </summary>
        public static void FillAnchorX(float fill01, bool fromRight, out float anchorMinX, out float anchorMaxX)
        {
            float f = fill01 < 0f ? 0f : (fill01 > 1f ? 1f : fill01);
            if (fromRight)
            {
                anchorMinX = 1f - f;
                anchorMaxX = 1f;
            }
            else
            {
                anchorMinX = 0f;
                anchorMaxX = f;
            }
        }

        /// <summary>0 = Left, 1 = Right (Unity Image.OriginHorizontal).</summary>
        public static int FillOriginHorizontal(bool fromRight)
        {
            return fromRight ? 1 : 0;
        }

        /// <summary>Daño = cartas − 14; 0 si &lt; 20. Tope efectivo 40 cartas → 26.</summary>
        public static int DamageFromCards(int cardCount)
        {
            int n = ClampCardCount(cardCount);
            if (n < MinCardsToUse) return 0;
            return n - DamageOffset;
        }

        /// <summary>Activa poder si la ficha del asiento tiene SuperCaída.</summary>
        public static bool SeatMayActivate(bool superCaida)
        {
            return superCaida;
        }

        /// <summary>Fallback del cast default (Player / RivalA). Preferir <see cref="SeatMayActivate(bool)"/>.</summary>
        public static bool SeatMayActivate(SeatId seat)
        {
            return SeatMayActivate(MatchCastMath.DefaultSuperCaidaForSeat(seat));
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
            int teamCartonCount,
            bool superCaida)
        {
            if (matchOver || phase != MatchPhase.AwaitingPlay) return false;
            if (currentSeat != actorSeat) return false;
            if (!SeatMayActivate(superCaida)) return false;
            return MeetsUseThreshold(teamCartonCount);
        }

        /// <summary>Compat: SuperCaída según cast default del asiento.</summary>
        public static bool CanUse(
            MatchPhase phase,
            bool matchOver,
            SeatId currentSeat,
            SeatId actorSeat,
            int teamCartonCount)
        {
            return CanUse(
                phase,
                matchOver,
                currentSeat,
                actorSeat,
                teamCartonCount,
                MatchCastMath.DefaultSuperCaidaForSeat(actorSeat));
        }

        /// <summary>IA: usar apenas <paramref name="canUse"/> si el flag auto está on (cualquier asiento AI con SuperCaída).</summary>
        public static bool AiShouldUseNow(bool aiAutoUseEnabled, bool canUse)
        {
            return aiAutoUseEnabled && canUse;
        }

        /// <summary>Compat: solo RivalA en cast default.</summary>
        public static bool AiShouldUseNow(bool aiAutoUseEnabled, SeatId seat, bool canUse)
        {
            if (!aiAutoUseEnabled) return false;
            if (seat != SeatId.RivalA) return false;
            return canUse;
        }
    }
}
