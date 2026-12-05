using Malandro.Core;
using UnityEngine;

namespace Malandro.Presentation
{
    /// <summary>
    /// Ajustes visuales/timing del combate editables en Inspector.
    /// Valores por defecto = paridad GM actual (canvas 1920×1080 = room ×0.5).
    /// </summary>
    [CreateAssetMenu(menuName = "Malandro/Match Layout Settings", fileName = "MatchLayoutSettings")]
    public sealed class MatchLayoutSettings : ScriptableObject
    {
        [Header("Canvas / mesa")]
        public float GmScale = 0.5f;
        public float MesaYNorm = 0.37f;
        public float HandYNorm = 0.85f;
        public float MesaSpacingGm = 500f;
        public float HandSpacingGm = 450f;
        public float CardSpriteGm = 450f;

        [Header("Hover mano")]
        public float HoverOffsetGm = -80f;
        public float InactiveHandOffsetGm = 32f;
        public float HandMoveLerp = 0.2f;
        public float HoverHitMarginXGm = 28f;
        public float HoverHitMarginTopGm = 36f;
        public float HoverHitMarginBottomGm = 12f;
        public int HoverBufferMax = 1;

        [Header("Mesa selección")]
        public float TableSelectLiftGm = -18f;
        public float TableSelectScaleHovered = 0.06f;
        public float ButtonHoverScale = 1.06f;

        [Header("Mesa asiento visual (solo presentación)")]
        [Tooltip("Libre = cualquier punto interior de la caja 3×3. Slot = ancla al índice lógico + jitter GM.")]
        public TableCardPlaceMode TablePlaceMode = TableCardPlaceMode.FreeInBox;
        [Tooltip("Si false: centro (Libre) o slot sin offset (Slot), ángulo 0.")]
        public bool TableJitterEnabled = true;
        [Tooltip("Solo modo SlotWithJitter (GM ±8 room px → ×GmScale en vista).")]
        public float TableJitterOffsetGm = 8f;
        [Tooltip("Ángulo máximo al azar (±). Recomendado 10–15°.")]
        public float TablePlaceAngleDeg = 12.5f;
        [Tooltip("Margen extra (GM) más allá de la media-carta para no salir del recuadro.")]
        public float TablePlaceMarginGm = 24f;
        [Tooltip("Candidatos al elegir posición libre (elige el más separado del resto).")]
        public int TablePlaceAttempts = 10;
        [Tooltip("0 = no determinista. ≠0 fija la semilla al cargar (tests / replay).")]
        public int TableJitterSeed = 0;

        [Header("Hold preview (hover)")]
        public float HoldPreviewSpeed = 0.9f;
        public int HoldPreviewLoopStart = 6;
        public float HoldPreviewLoopSpeed = 5f / 60f;
        public float HoldPreviewShakeDuration = 0.18f;
        public float HoldPreviewShakeAmountGm = 10f;
        public Vector2 HoldSpritePivot = new Vector2(358f / 611f, (592f - 391f) / 592f);
        public Vector2 HoldSelectedPivot = new Vector2(0.5f, (592f - 369.5f) / 592f);
        public Vector2 HoldGlowSize = new Vector2(611f, 592f);

        [Header("Hold slot / llama")]
        public float HoldSelectedAnimSpeed = 8f / 60f;
        public float HoldSlotOffsetExtra = 1.35f;
        public float HoldSlotLiftGm = 50f;

        [Header("Sombras (GM Y↓ → Unity Y↑)")]
        public Vector2 HandShadowOffset = new Vector2(5f, -17f);
        public Vector2 TableShadowOffset = new Vector2(1f, -2.5f);

        [Header("Motion / vuelo")]
        public float MoveLerpPerFrame = 0.2f;
        public float DealMoveLerpPerFrame = 0.14f;
        public float AngleLerpPerFrame = 0.1f;
        public float ArriveTablePx = 5f;
        public float ArriveHandPx = 13f;
        public float CaptureStopDelaySec = 8f / 60f;
        public float CaptureImpactDelaySec = 20f / 60f;
        public Vector2 CaptureArriveOffsetGm = new Vector2(-14f, -12f);
        public float DealStaggerDelaySec = 1.1f;

        [Header("Origen de lanzamiento (GM obj_cartamesa / obtenerOrigenFallback)")]
        [Tooltip("Escala inicial del vuelo (GM image_xscale 0.9 → 1 al llegar).")]
        public float FlightStartScale = 0.9f;
        [Tooltip("Ángulo inicial al azar ± este valor al salir del origen (GM Create ±10).")]
        public float FlightStartAngleDeg = 10f;
        [Tooltip("Fallbacks canvas (centro 1920×1080) si faltan anclas en escena.")]
        public Vector2 ThrowFallbackPlayer = new Vector2(0f, -324f);
        public Vector2 ThrowFallbackPartner = new Vector2(-860f, 0f);
        public Vector2 ThrowFallbackRivalA = new Vector2(860f, 180f);
        public Vector2 ThrowFallbackRivalB = new Vector2(860f, -40f);

        public float CardSize { get { return CardSpriteGm * GmScale; } }
        public float HandSpacing { get { return HandSpacingGm * GmScale; } }
        public float MesaSpacing { get { return MesaSpacingGm * GmScale; } }
        public float HoverLift { get { return -HoverOffsetGm * GmScale; } }
        public float HoldSlotLift { get { return HoldSlotLiftGm * GmScale; } }
        public Vector2 CaptureArriveOffset
        {
            get { return new Vector2(CaptureArriveOffsetGm.x * GmScale, -CaptureArriveOffsetGm.y * GmScale); }
        }
    }
}
