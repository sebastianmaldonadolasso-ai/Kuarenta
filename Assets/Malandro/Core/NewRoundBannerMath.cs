using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>Tiempos del aviso de nueva ronda, en segundos.</summary>
    public struct NewRoundBannerTiming
    {
        public float DimIn;
        public float TextIn;
        public float Hold;
        public float TextOut;
        public float DimOut;

        public float Total
        {
            get { return Pos(DimIn) + Pos(TextIn) + Pos(Hold) + Pos(TextOut) + Pos(DimOut); }
        }

        internal static float Pos(float value)
        {
            return value > 0f ? value : 0f;
        }
    }

    /// <summary>Reglas y curva del aviso de nueva ronda.</summary>
    public static class NewRoundBannerMath
    {
        /// <summary>Mismo límite de ronda que descuenta los cooldowns Por ronda.</summary>
        public static bool ShouldShow(List<MatchEvent> events, bool matchOver)
        {
            if (events == null || matchOver) return false;
            for (int i = 0; i < events.Count; i++)
                if (events[i] != null
                    && ItemCooldownMath.EventTicksKind(events[i].Kind, ItemCooldownKind.PorRonda))
                    return true;
            return false;
        }

        /// <summary>True desde que el fondo terminó de oscurecerse.</summary>
        public static bool FullyDimmed(NewRoundBannerTiming timing, float elapsed)
        {
            return elapsed >= NewRoundBannerTiming.Pos(timing.DimIn);
        }

        /// <summary>
        /// Oscurece, aparece el texto, se mantiene, se va el texto y el fondo vuelve.
        /// Devuelve 0..1 para cada capa.
        /// </summary>
        public static void Evaluate(NewRoundBannerTiming timing, float elapsed, out float dim, out float text)
        {
            float t = NewRoundBannerTiming.Pos(elapsed);
            float step = NewRoundBannerTiming.Pos(timing.DimIn);
            if (t < step) { dim = t / step; text = 0f; return; }
            t -= step;

            step = NewRoundBannerTiming.Pos(timing.TextIn);
            if (t < step) { dim = 1f; text = t / step; return; }
            t -= step;

            step = NewRoundBannerTiming.Pos(timing.Hold);
            if (t < step) { dim = 1f; text = 1f; return; }
            t -= step;

            step = NewRoundBannerTiming.Pos(timing.TextOut);
            if (t < step) { dim = 1f; text = 1f - t / step; return; }
            t -= step;

            step = NewRoundBannerTiming.Pos(timing.DimOut);
            text = 0f;
            dim = t < step ? 1f - t / step : 0f;
        }
    }
}
