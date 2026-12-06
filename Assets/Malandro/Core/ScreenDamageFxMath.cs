namespace Malandro.Core
{
    /// <summary>
    /// Shake de pantalla + intensidad de aberración cromática al recibir daño.
    /// GM aplica shake/CA en paneles/mano/retratos; aquí el canvas Overlay se trata como “pantalla”.
    /// </summary>
    public static class ScreenDamageFxMath
    {
        /// <summary>Fuerza de shake de UI en px canvas (GM score force 8 @ half ≈ 4; ampliamos un poco para “toda la pantalla”).</summary>
        public const float DefaultShakeIntensityCanvas = 10f;
        public const float DefaultShakeDurationSec = 10f / 60f;
        public const float DefaultMaxChromatic = 0.55f;

        public static float ShakeForce(float intensity, float timerSec, float durationSec)
        {
            return TableShakeMath.CurrentForce(intensity, timerSec, durationSec);
        }

        /// <summary>GM: u_aberration = (shake_timer/shake_duration) * 0.0075 — escalamos a un rango UI usable.</summary>
        public static float ChromaticIntensity(float timerSec, float durationSec, float maxIntensity = DefaultMaxChromatic)
        {
            if (durationSec <= 0f || timerSec <= 0f || maxIntensity <= 0f) return 0f;
            float t = timerSec / durationSec;
            if (t > 1f) t = 1f;
            // Conservar la curva GM y mapear 0.0075 → maxIntensity en t=1.
            float gm = t * DamageFeedbackMath.ChromaticPerShakeT;
            float peakGm = DamageFeedbackMath.ChromaticPerShakeT;
            return (gm / peakGm) * maxIntensity;
        }

        public static float AxisOffset(float force, float unitNoise)
        {
            return TableShakeMath.AxisOffset(force, unitNoise);
        }
    }
}
