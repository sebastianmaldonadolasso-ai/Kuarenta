using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>
    /// Ajustes editables de badge −N, callout HIT, delta montón +N y shake/CA CRT (paridad GM).
    /// Asset: Resources/Malandro/DamageFeedbackSettings.
    /// </summary>
    [CreateAssetMenu(fileName = "DamageFeedbackSettings", menuName = "Malandro/Damage Feedback Settings")]
    public sealed class DamageFeedbackSettings : ScriptableObject
    {
        [Header("Badge −N (puntaje_delta)")]
        public float DeltaDurationSec = 42f / 60f;
        public float DeltaFadeSec = 10f / 60f;
        public float DeltaSpeedYCanvas = -9f;
        public float DeltaSlowdown = 0.88f;
        public float DeltaOffsetXCanvas = 97.5f;
        public Vector2 BadgeSize = new Vector2(120f, 56f);

        [Header("Hit callout")]
        public float CalloutDurationSec = 34f / 60f;
        public float CalloutFadeSec = 10f / 60f;
        public float CalloutMergeWindowSec = 6f / 60f;
        public float CalloutSpeedYCanvas = -2.5f;
        public float CalloutSlowdown = 0.9f;
        public float CalloutScalePop = 0.32f;
        public float CalloutScaleLerp = 0.18f;
        [Tooltip("Ancla Y normalizada 0–1 (GM room_height * 0.39).")]
        public float CalloutYNorm = 0.39f;
        public float CalloutNumberFontSize = 96f;
        public float CalloutHitFontSize = 28f;
        public float CalloutSublabelFontSize = 36f;
        public float CalloutBreakdownFontSize = 22f;

        [Header("Cartón +N (delta montón)")]
        public float CartonDeltaDurationSec = 32f / 60f;
        public float CartonDeltaFadeSec = 10f / 60f;
        public float CartonDeltaSpeedYCanvas = 6f;
        public float CartonDeltaSlowdown = 0.9f;
        public float CartonDeltaFontSize = 36f;

        [Header("Screen shake + CRT chromatic")]
        public bool ScreenShakeEnabled = true;
        public float ScreenShakeIntensityCanvas = 10f;
        public float ScreenShakeDurationSec = 10f / 60f;
        [Tooltip("Intensidad máx. del RGB-split CRT (0–1).")]
        public float ChromaticMaxIntensity = 0.55f;
        [Tooltip("Duración CA si se usa timer propio; por defecto acoplada al shake.")]
        public float ChromaticDurationSec = 10f / 60f;
        [Tooltip("Separación RGB en UV (shader _SplitAmount).")]
        public float ChromaticSplitAmount = 0.012f;
        [Tooltip("Amplitud wobble CRT.")]
        public float ChromaticWobbleAmp = 0.004f;
        [Tooltip("Velocidad wobble CRT.")]
        public float ChromaticWobbleSpeed = 12f;
        [Tooltip("Si true, nunca se muestra flash blanco en el overlay CA.")]
        public bool ChromaticSuppressWhiteFlash = true;
        [Tooltip("También sacudir Score Us/Them (GM puntaje_shake).")]
        public bool ScorePanelShakeEnabled = true;
        public float ScoreShakeIntensityCanvas = 4f;
        public float ScoreShakeDurationSec = 10f / 60f;
    }
}
