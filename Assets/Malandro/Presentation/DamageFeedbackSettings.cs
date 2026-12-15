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
        [Tooltip("GM bg_puntaje_resta_bk 211×208 @ half ≈ 105.5×104.")]
        public Vector2 BadgeSize = new Vector2(105.5f, 104f);
        [Tooltip("Si true, al reproducir se aplica BadgeSize al Rect (sin mover ancla).")]
        public bool ApplyBadgeSizeOnPlay = true;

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

        [Header("Score / retratos / mano shake (GM puntaje_shake)")]
        public bool ScorePanelShakeEnabled = true;
        public float ScoreShakeIntensityCanvas = 4f;
        public float ScoreShakeDurationSec = 10f / 60f;
        [Tooltip("También sacudir paneles/retratos del equipo dañado.")]
        public bool PortraitShakeEnabled = true;
        public float PortraitShakeIntensityCanvas = 4f;
        [Tooltip("Si nosotros recibimos daño, sacudir cartas de mano.")]
        public bool HandShakeOnDamageUs = true;
        public float HandShakeIntensityCanvas = 4f;

        [Header("Score tint rosa + hitspark")]
        public bool ScoreHitTintEnabled = true;
        [Tooltip("GM puntaje_panel_hit_intensidad 0.4.")]
        public float ScoreHitTintMix = 0.4f;
        public Color ScoreHitTintColor = new Color(1f, 160f / 255f, 160f / 255f, 1f);
        public bool HitsparkEnabled = true;
        [Tooltip("Velocidad de reproducción del hitspark en fotogramas por segundo.")]
        public float HitsparkFrameSpeed = 24f;
        [Tooltip("Escala visual aplicada al hitspark para cubrir el cuadro de vida.")]
        public float HitsparkScale = 3f;

        [Header("Dragón de partículas de daño")]
        public float DamageParticleTravelSec = 0.65f;
        public float DamageParticleHoldAtSourceSec = 0.35f;
        public float DamageParticleArcCanvas = 400f;
        public float DamageParticleSegmentSpacingCanvas = 120f;
        public float DamageParticleFrameSpeed = 15f;
        public bool DamageParticleBodyEnabled = true;
        public Vector2 DamageParticleHeadSize = new Vector2(128f, 128f);
        public Vector2 DamageParticleBodySize = new Vector2(32f, 32f);
    }
}
