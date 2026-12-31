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
        public float DeltaSpeedYCanvas = -18f;
        public float DeltaSlowdown = 0.88f;
        public float DeltaOffsetXCanvas = 195f;
        [Tooltip("GM bg_puntaje_resta_bk 211×208.")]
        public Vector2 BadgeSize = new Vector2(211f, 208f);
        [Tooltip("Si true, al reproducir se aplica BadgeSize al Rect (sin mover ancla).")]
        public bool ApplyBadgeSizeOnPlay = true;

        [Header("Badge de veneno (junto a la vida)")]
        [Tooltip("Tamaño del contador −N cuando el daño es de veneno. No mueve el ancla.")]
        public Vector2 PoisonBadgeSize = new Vector2(280f, 260f);
        [Tooltip("Tamaño de letra del −N de veneno.")]
        public float PoisonBadgeFontSize = 96f;
        [Tooltip("Color del badge de veneno. El sprite se tiñe con este color.")]
        public Color PoisonBadgeColor = new Color(0.18f, 0.62f, 0.22f, 1f);
        [Tooltip("Color de las letras del −N de veneno.")]
        public Color PoisonBadgeTextColor = Color.white;

        [Header("Hit callout")]
        public float CalloutDurationSec = 34f / 60f;
        public float CalloutFadeSec = 10f / 60f;
        public float CalloutMergeWindowSec = 6f / 60f;
        public float CalloutSpeedYCanvas = -5f;
        public float CalloutSlowdown = 0.9f;
        public float CalloutScalePop = 0.32f;
        public float CalloutScaleLerp = 0.18f;
        [Tooltip("Ancla Y normalizada 0–1 (GM room_height * 0.39).")]
        public float CalloutYNorm = 0.39f;
        public float CalloutNumberFontSize = 192f;
        public float CalloutHitFontSize = 56f;
        public float CalloutSublabelFontSize = 72f;
        public float CalloutBreakdownFontSize = 44f;

        [Header("Cartón +N (delta montón)")]
        public float CartonDeltaDurationSec = 32f / 60f;
        public float CartonDeltaFadeSec = 10f / 60f;
        public float CartonDeltaSpeedYCanvas = 12f;
        public float CartonDeltaSlowdown = 0.9f;
        public float CartonDeltaFontSize = 72f;

        [Header("Screen shake + CRT chromatic")]
        public bool ScreenShakeEnabled = true;
        public float ScreenShakeIntensityCanvas = 20f;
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
        public float ScoreShakeIntensityCanvas = 8f;
        public float ScoreShakeDurationSec = 10f / 60f;
        [Tooltip("También sacudir paneles/retratos del equipo dañado.")]
        public bool PortraitShakeEnabled = true;
        public float PortraitShakeIntensityCanvas = 8f;
        [Tooltip("Si nosotros recibimos daño, sacudir cartas de mano.")]
        public bool HandShakeOnDamageUs = true;
        public float HandShakeIntensityCanvas = 8f;

        [Header("Score tint rosa + hitspark")]
        public bool ScoreHitTintEnabled = true;
        [Tooltip("GM puntaje_panel_hit_intensidad 0.4.")]
        public float ScoreHitTintMix = 0.4f;
        public Color ScoreHitTintColor = new Color(1f, 160f / 255f, 160f / 255f, 1f);
        public bool HitsparkEnabled = true;
        [Tooltip("Velocidad de reproducción del hitspark en fotogramas por segundo.")]
        public float HitsparkFrameSpeed = 24f;
        [Tooltip("Escala visual aplicada al hitspark para cubrir el cuadro de vida.")]
        public float HitsparkScale = 6f;

        [Header("Dragón de partículas de daño")]
        public float DamageParticleTravelSec = 0.65f;
        public float DamageParticleHoldAtSourceSec = 0.35f;
        public float DamageParticleArcCanvas = 800f;
        public float DamageParticleSegmentSpacingCanvas = 240f;
        public float DamageParticleFrameSpeed = 15f;
        public bool DamageParticleBodyEnabled = true;
        public Vector2 DamageParticleHeadSize = new Vector2(256f, 256f);
        public Vector2 DamageParticleBodySize = new Vector2(64f, 64f);
    }
}
