namespace Malandro.Core
{
    /// <summary>
    /// SFX de recolección: exactamente un disparo por carta de mesa recogida,
    /// en la llegada a cada parada (no en CaptureStarted ni al volar al cartón).
    /// </summary>
    public static class CaptureCollectSfxMath
    {
        /// <summary>Número de SFX = cartas de mesa en la secuencia de paradas.</summary>
        public static int ExpectedSfxCount(int tableCardsCollected)
        {
            return tableCardsCollected < 0 ? 0 : tableCardsCollected;
        }

        public static bool ShouldPlayOnMatchEvent(string eventKind)
        {
            // CaptureStarted era un disparo global duplicado.
            return false;
        }

        public static bool ShouldPlayOnCartonFly()
        {
            return false;
        }

        public static bool ShouldPlayOnStopArrival(int stopIndex, int stopCount)
        {
            if (stopCount <= 0) return false;
            return stopIndex >= 0 && stopIndex < stopCount;
        }
    }
}
