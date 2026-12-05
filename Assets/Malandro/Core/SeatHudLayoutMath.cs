namespace Malandro.Core
{
    /// <summary>
    /// Layout GM de paneles de asiento + puntaje en canvas 1920×1080
    /// (room nativo 3840×2160 ÷ 2). Origen top-left, Y↓ en GM → Y↑ Unity = −y.
    /// </summary>
    public static class SeatHudLayoutMath
    {
        public const float RefWidth = 1920f;
        public const float RefHeight = 1080f;

        // Partner (Companero) — half of (-223,661) 805×1202
        public const float PartnerX = -111.5f;
        public const float PartnerY = 330.5f;
        public const float PartnerW = 402.5f;
        public const float PartnerH = 601f;
        public const float PartnerTurnOffsetX = 70f;

        // Rival A (CPU1 top) — half of (3280,661) 693×600
        public const float RivalAX = 1640f;
        public const float RivalAY = 330.5f;
        public const float RivalW = 346.5f;
        public const float RivalH = 300f;
        public const float RivalTurnOffsetX = -60f;

        // Rival B (CPU2 bottom) — half of (3280,1191)
        public const float RivalBX = 1640f;
        public const float RivalBY = 595.5f;

        public const float ArrowInset = 12.5f; // 25/2
        public const float ArrowW = 49f;       // 98/2
        public const float ArrowH = 61f;       // 122/2

        public const float ThinkPad = 4f;          // 8/2
        public const float ThinkInsetCentro = 11f; // 22/2
        public const float ThinkScale = 0.504f;
        public const float ThinkBubbleNativeW = 300f;
        public const float ThinkBubbleNativeH = 250f;

        // Score panels half of 600×702
        public const float ScoreW = 300f;
        public const float ScoreH = 351f;
        public const float ScoreUsX = 0f;
        public const float ScoreUsY = 0f;
        public const float ScoreThemX = 1620f; // 3240/2
        public const float ScoreThemY = 0f;

        // Square _c half of 401×394 at ~(79.5, 154) TL
        public const float ScoreSquareW = 200.5f;
        public const float ScoreSquareH = 197f;
        public const float ScoreSquareUsX = 79.5f;
        public const float ScoreSquareUsY = 154f;
        public const float ScoreSquareThemX = 79.5f; // same inset mirrored in panel local
        public const float ScoreSquareThemY = 154f;

        public static void GetSeatRect(SeatId seat, bool turnActive, out float x, out float y, out float w, out float h)
        {
            switch (seat)
            {
                case SeatId.Partner:
                    x = PartnerX + (turnActive ? PartnerTurnOffsetX : 0f);
                    y = PartnerY;
                    w = PartnerW;
                    h = PartnerH;
                    break;
                case SeatId.RivalA:
                    x = RivalAX + (turnActive ? RivalTurnOffsetX : 0f);
                    y = RivalAY;
                    w = RivalW;
                    h = RivalH;
                    break;
                case SeatId.RivalB:
                    x = RivalBX + (turnActive ? RivalTurnOffsetX : 0f);
                    y = RivalBY;
                    w = RivalW;
                    h = RivalH;
                    break;
                default:
                    x = y = w = h = 0f;
                    break;
            }
        }

        /// <summary>Unity anchoredPosition with top-left pivot/anchor: (x, −y).</summary>
        public static void ToUnityTopLeft(float gmX, float gmY, out float unityX, out float unityY)
        {
            unityX = gmX;
            unityY = -gmY;
        }

        /// <summary>
        /// Arrow top-left inside seat local space (GM inset 25 native / 12.5 half).
        /// Partner: right edge; rivals: left edge. Vertically centered.
        /// </summary>
        public static void GetArrowLocalTopLeft(SeatId seat, float seatW, float seatH, out float localX, out float localY)
        {
            float ay = (seatH - ArrowH) * 0.5f;
            if (seat == SeatId.Partner)
            {
                localX = seatW - ArrowInset;
                localY = ay;
            }
            else
            {
                localX = -ArrowW + ArrowInset;
                localY = ay;
            }
        }

        /// <summary>Think bubble top-left in seat local (GM pad+inset; rivals mirrored).</summary>
        public static void GetThinkLocalTopLeft(SeatId seat, float seatW, out float localX, out float localY, out bool mirrorX)
        {
            float bw = ThinkBubbleNativeW * ThinkScale;
            float baseX = ThinkPad + ThinkInsetCentro;
            float baseY = ThinkPad + ThinkInsetCentro;
            if (seat == SeatId.Partner)
            {
                localX = baseX + (float)System.Math.Round(bw * 0.26);
                localY = baseY;
                mirrorX = false;
            }
            else
            {
                localX = seatW - baseX;
                localY = baseY;
                mirrorX = true;
            }
        }
    }
}
