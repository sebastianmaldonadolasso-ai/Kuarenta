namespace Malandro.Core
{
    /// <summary>
    /// Orígenes de lanzamiento (paridad GM <c>obtenerOrigenFallbackPorJugador</c>).
    /// Coords en espacio canvas centrado 3840×2160 (Unity UI Y↑), room GM Y↓.
    /// </summary>
    public static class ThrowOriginMath
    {
        public const float RefWidth = 3840f;
        public const float RefHeight = 2160f;

        /// <summary>GM: (room_w*0.5, room_h*0.8) → canvas centro.</summary>
        public static void PlayerFallback(out float x, out float y)
        {
            x = 0f;
            y = RefHeight * 0.5f - RefHeight * 0.8f; // -648
        }

        /// <summary>GM allies: x=100; y≈panel.y+310. Fallback lateral izquierdo.</summary>
        public static void PartnerFallback(out float x, out float y)
        {
            x = 200f - RefWidth * 0.5f; // -1720
            y = 0f;
        }

        /// <summary>GM rivals: x=room_w-100. Fallback lateral derecho.</summary>
        public static void RivalFallback(out float x, out float y)
        {
            x = RefWidth * 0.5f - 200f; // 1720
            y = 0f;
        }

        public static void FallbackForSeat(SeatId seat, out float x, out float y)
        {
            switch (seat)
            {
                case SeatId.Partner:
                    PartnerFallback(out x, out y);
                    return;
                case SeatId.RivalA:
                case SeatId.RivalB:
                    RivalFallback(out x, out y);
                    // RivalA arriba / RivalB abajo (HUD apilado a la derecha).
                    y = seat == SeatId.RivalA ? 360f : -80f;
                    return;
                default:
                    PlayerFallback(out x, out y);
                    return;
            }
        }

        public static float DefaultFlightStartScale { get { return 0.9f; } }
        public static float DefaultFlightStartAngleDeg { get { return 10f; } }
    }
}
