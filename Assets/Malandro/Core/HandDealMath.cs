namespace Malandro.Core
{
    /// <summary>
    /// Reparto de mano estilo GM: cola 1-a-1 desde la derecha, unlock al arrive de la última.
    /// </summary>
    public static class HandDealMath
    {
        public const float DefaultMoveLerp = 0.14f;
        public const float DefaultArrivePx = 26f;
        public const float DefaultOriginXCanvas = 2300f;
        public const float DefaultOriginYOffsetCanvas = -36f;
        public const float DefaultStackStepX = 4f;
        public const float DefaultStackStepY = 2f;
        public const float DefaultPreDelaySec = 30f / 60f;

        /// <summary>GM: room_width + max(380, 6%*width) relativo al centro room/2, × GmScale.</summary>
        public static float OriginXFromGmRoom(float roomWidth, float gmScale)
        {
            float s = gmScale > 0f ? gmScale : 1f;
            float deck = roomWidth + Max(380f, Round(roomWidth * 0.06f));
            float center = roomWidth * 0.5f;
            return (deck - center) * s;
        }

        public static void StackOffset(int queueIndex, float stepX, float stepY, out float ox, out float oy)
        {
            int i = queueIndex < 0 ? 0 : queueIndex;
            ox = i * stepX;
            oy = i * stepY;
        }

        public static bool Arrived(float x, float y, float targetX, float targetY, float arrivePx)
        {
            float dx = x - targetX;
            float dy = y - targetY;
            float eps = arrivePx > 0f ? arrivePx : DefaultArrivePx;
            return dx * dx + dy * dy <= eps * eps;
        }

        public static bool ShouldReleaseNext(int lastCompletedIndex, int nextIndex)
        {
            if (nextIndex <= 0) return true;
            return lastCompletedIndex >= nextIndex - 1;
        }

        public static bool AllComplete(int lastCompletedIndex, int cardCount)
        {
            if (cardCount <= 0) return true;
            return lastCompletedIndex >= cardCount - 1;
        }

        private static float Max(float a, float b)
        {
            return a >= b ? a : b;
        }

        private static float Round(float v)
        {
            return (float)System.Math.Round(v);
        }
    }
}
