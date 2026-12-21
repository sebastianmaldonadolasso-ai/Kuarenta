namespace Malandro.Core
{
    /// <summary>
    /// Layout GM de paneles de asiento + puntaje en canvas 3840×2160
    /// (room nativo 3840×2160, escala 1). Origen top-left, Y↓ en GM → Y↑ Unity = −y.
    /// </summary>
    public static class SeatHudLayoutMath
    {
        public const float RefWidth = 3840f;
        public const float RefHeight = 2160f;

        // Partner (Companero) — GM (-223,661) 805×1202
        public const float PartnerX = -223f;
        public const float PartnerY = 661f;
        public const float PartnerW = 805f;
        public const float PartnerH = 1202f;
        public const float PartnerTurnOffsetX = 140f;

        // Rival A (CPU1 top) — GM (3280,661) 693×600
        public const float RivalAX = 3280f;
        public const float RivalAY = 661f;
        public const float RivalW = 693f;
        public const float RivalH = 600f;
        public const float RivalTurnOffsetX = -120f;

        // Rival B (CPU2 bottom) — GM (3280,1191)
        public const float RivalBX = 3280f;
        public const float RivalBY = 1191f;

        public const float ArrowInset = 25f;
        public const float ArrowW = 98f;
        public const float ArrowH = 122f;

        public const float ThinkPad = 8f;
        public const float ThinkInsetCentro = 22f;
        public const float ThinkScale = 1.008f;
        public const float ThinkBubbleNativeW = 300f;
        public const float ThinkBubbleNativeH = 250f;

        // Score panels 600×702
        public const float ScoreW = 600f;
        public const float ScoreH = 702f;
        public const float ScoreUsX = 0f;
        public const float ScoreUsY = 0f;
        public const float ScoreThemX = 3240f;
        public const float ScoreThemY = 0f;

        // Square _c 401×394 at ~(159, 308) TL
        public const float ScoreSquareW = 401f;
        public const float ScoreSquareH = 394f;
        public const float ScoreSquareUsX = 159f;
        public const float ScoreSquareUsY = 308f;
        public const float ScoreSquareThemX = 159f;
        public const float ScoreSquareThemY = 308f;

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
        /// Arrow top-left inside seat local space (GM inset 25).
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
