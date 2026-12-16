using Malandro.Content;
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
        [Header("Debug: IA")]
        [Tooltip("Partner/Rivales (IA) intentan HOLD siempre que CanPlaceHold lo permita (1× por ronda). Apagar tras la prueba.")]
        public bool AiAlwaysHold = true;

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
        [Tooltip("Ángulo máximo al azar (±). Un poco más bajo reduce apilados ilegibles.")]
        public float TablePlaceAngleDeg = 8f;
        [Tooltip("Margen extra (GM) más allá de la media-carta para no salir del recuadro.")]
        public float TablePlaceMarginGm = 24f;
        [Tooltip("Candidatos FreeInBox (estratificado + random). Más = mejor reparto.")]
        public int TablePlaceAttempts = 48;
        [Tooltip("Máx. fracción de área cubierta por otras cartas (0.30 ≈ ≥70% visible).")]
        [Range(0f, 0.9f)]
        public float TableMaxOverlapFraction = 0.30f;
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
        public float CaptureStopDelaySec = (8f / 60f) * 0.4f;
        public float CaptureImpactDelaySec = (20f / 60f) * 0.4f;
        public Vector2 CaptureArriveOffsetGm = new Vector2(-14f, -12f);
        [Tooltip("Legacy: stagger paralelo. Con DealSequential el unlock es por arrive.")]
        public float DealStaggerDelaySec = 1.1f * 0.4f;
        [Tooltip("Cola 1-a-1 como GM (carta i vuela tras arrive de i-1).")]
        public bool DealSequential = true;
        [Tooltip("Origen X canvas derecha off-screen (GM ≈ 1150 desde centro).")]
        public float DealOriginXCanvas = 1150f;
        [Tooltip("Offset Y respecto BaseY (GM deck_y = cy-36 → −18).")]
        public float DealOriginYOffsetCanvas = -18f;
        public float DealStackStepXCanvas = 2f;
        public float DealStackStepYCanvas = 1f;
        [Tooltip("Pausa antes del reparto (GM 30 f).")]
        public float DealPreDelaySec = 30f / 60f;
        [Tooltip("Unlock al arrive de la última carta.")]
        public bool DealUnlockOnArrive = true;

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

        [Header("VFX / banners (paridad GM obj_vfx_caida + limpia)")]
        [Tooltip("Duración del banner de super caída (GM fin_ronda_banner_duracion×2/3 = 80/60 s).")]
        public float FxBannerDurationSec = 80f / 60f;
        [Tooltip("FPS del sprite de caída.")]
        public float FxCaidaFrameFps = 24f;
        [Tooltip("FPS del sprite de super caída.")]
        public float FxSuperCaidaFrameFps = 24f;
        [Tooltip("Duración limpia (GM room_speed×1.5).")]
        public float FxLimpiaDurationSec = 1.5f;
        [Tooltip("Escala del texto del banner (GM draw_text_transformed ×2).")]
        public float FxBannerTextScale = 2f;
        [Tooltip("Escala del texto LIMPIA (GM ×1.5).")]
        public float FxLimpiaTextScale = 1.5f;
        [Tooltip("Tamaño base Bangers en px GM (ROUND_BANNER_FONT_PX / CAIDA_FONT_PX).")]
        public float FxBannerFontPx = 200f;
        [Tooltip("Ancho visual del VFX caída en px GM (sprite 4849). ×GmScale en canvas.")]
        public float FxCaidaSpriteWGm = 4849f;
        [Tooltip("Alto visual del VFX caída en px GM (sprite 3179).")]
        public float FxCaidaSpriteHGm = 3179f;
        [Tooltip("Semiancho de spawn limpia como fracción del canvas (GM room×0.28).")]
        public float FxLimpiaSpawnHalfNorm = 0.28f;
        [Tooltip("Escala mínima partícula limpia (GM 0.18 sobre 800px).")]
        public float FxLimpiaParticleScaleMin = 0.18f;
        [Tooltip("Escala máxima partícula limpia (GM 0.52).")]
        public float FxLimpiaParticleScaleMax = 0.52f;
        [Tooltip("Si true: caída normal también muestra banner (GM = false; solo HOLD).")]
        public bool FxBannerOnNormalCaida = false;
        [Tooltip("Orden: SuperCaída = Banner→Impact; Caída = Impact; Limpia = Burst. Editable vía prefab/overlay.")]
        public bool FxRespectGmSequenceOrder = true;
        [Tooltip("Si true: FX de caída/limpia antes del vuelo de cartas (paridad GM).")]
        public bool FxBeforeCaptureMotion = true;
        [Tooltip("Offset canvas del VFX de caída respecto al centro de la carta objetivo.")]
        public Vector2 CaidaVfxOffsetCanvas = new Vector2(-80f, -209f);
        [Tooltip("Offset canvas del VFX de super caída respecto al centro de la carta objetivo.")]
        public Vector2 SuperCaidaVfxOffsetCanvas = new Vector2(-80f, -209f);
        [Tooltip("Cuándo suena el SFX de caída dentro del VFX (0=inicio, 1=fin). Default 0.4 ≈ impacto.")]
        public float CaidaImpactSfxNorm = 0.4f;

        [Header("Ritmo / pausas entre jugadas (editables; GM cpu_turn_delay)")]
        [Tooltip("Pausa tras CUALQUIER jugada (con o sin captura) antes de pasar el HUD/turno al siguiente. GM turn_delay = cpu_turn_delay default 50/60 s. Durante esta pausa el asiento activo del HUD permanece en quien jugó (como GM antes de siguienteTurno).")]
        public float TurnPauseSeconds = 50f / 60f;
        [Tooltip("Legacy: extra pequeño tras caída (preferir PostCaptureTurnPauseSeconds).")]
        public float TurnPauseExtraKnockdownSec = 0.14f;
        [Tooltip("Legacy: extra pequeño tras limpia (preferir PostLimpiaTurnPauseSeconds).")]
        public float TurnPauseExtraLimpiaSec = 0.2f;
        [Tooltip("GM hold_timer: cartas quietas tras impacto/recolección antes de volar al montón (60/60).")]
        public float HoldAfterImpactSeconds = 60f / 60f;
        [Tooltip("Pausa DESPUÉS de secuencia (GM turn_delay ≈ 50/60).")]
        public float PostCaptureTurnPauseSeconds = 50f / 60f;
        [Tooltip("Pausa tras super caída (GM turn_delay ≈ 50/60).")]
        public float PostSuperCaptureTurnPauseSeconds = 50f / 60f;
        [Tooltip("Pausa tras limpia (GM turn_delay ≈ 50/60).")]
        public float PostLimpiaTurnPauseSeconds = 50f / 60f;
        [Tooltip("Tras acabar la pausa entre turnos, delay extra antes de que la IA juegue (GM ia_turno_pensar / cpu delay). 0 = usar SettingsStore.CpuTurnDelaySeconds.")]
        public float AiHandoffDelaySeconds = 0f;
        [Tooltip("Pausa en cada parada de arrastre/cadena (captura normal / escalera).")]
        public float CaptureStopPauseSec = 8f / 60f;
        [Tooltip("Si false (GM caída): cadena post-hold solo por arrive, sin CaptureStopPauseSec.")]
        public bool CaptureKnockdownUseStopPause = false;
        [Tooltip("Legacy: pausa corta si no hay hold de caída (captura normal sin knockdown).")]
        public float CaptureImpactPauseSec = 20f / 60f;
        [Tooltip("Spin carta jugada al impacto (GM 20 f).")]
        public float CaptureImpactSpinSeconds = 20f / 60f;
        [Tooltip("Si resolving/pausa de presentación supera este tiempo, se libera con warning (0 = off).")]
        public float ResolvingWatchdogSeconds = 20f;

        [Header("Montones / cartón (GM obj_bk_mesa carton)")]
        [Tooltip("Norma X del montón nosotros (GM carton_nosotros_x / room_width = 0.241).")]
        public float PileUsXNorm = 0.241f;
        [Tooltip("Norma Y del montón nosotros (GM 0.154).")]
        public float PileUsYNorm = 0.154f;
        [Tooltip("Norma X del montón rivales (GM 0.760).")]
        public float PileThemXNorm = 0.760f;
        [Tooltip("Norma Y del montón rivales (GM 0.154).")]
        public float PileThemYNorm = 0.154f;
        [Tooltip("Offset apilado X en px GM (0.8). ×GmScale en canvas.")]
        public float PileStepXGm = 0.8f;
        [Tooltip("Offset apilado Y en px GM (1.0).")]
        public float PileStepYGm = 1.0f;
        [Tooltip("Escala base del dorso en montón (GM 0.9).")]
        public float PileScaleBase = 0.9f;
        [Tooltip("Incremento de escala por carta bajo el tope (GM 0.01).")]
        public float PileScaleStep = 0.01f;
        [Tooltip("Ángulo mínimo |°| de cartas bajo el tope (GM 2).")]
        public float PileAngleMinDeg = 2f;
        [Tooltip("Ángulo máximo |°| (GM 7).")]
        public float PileAngleMaxDeg = 7f;
        [Tooltip("Duración giro cara→dorso en vuelo al montón (GM 22/60 s).")]
        public float CaptureFlipDurationSec = 22f / 60f;
        [Tooltip("Squash mínimo del giro (GM 0.07).")]
        public float CaptureFlipMinSquash = 0.07f;
        [Tooltip("Tamaño del marco/montón en canvas. GM bg_carton 535×533 @ half ≈ 268×266; debe envolver la carta (CardSize≈225).")]
        public Vector2 PileFrameSize = new Vector2(268f, 266f);

        [Header("Equipos de esta partida (arrastrar TeamDefinition)")]
        [Tooltip("Equipo Nosotros (Us): SeatA→Player, SeatB→Partner.")]
        public TeamDefinition PlayerTeam;
        [Tooltip("Equipo Ellos (Them): SeatA→RivalA, SeatB→RivalB.")]
        public TeamDefinition RivalTeam;

        [Header("Prueba de arte (no modifica equipos)")]
        [Tooltip("Asiento HUD de prueba. RivalA = arriba-derecha; RivalB = abajo-derecha; Partner = grande izquierda (SeatB del equipo). Ignorado si TestSeatCharacter está vacío.")]
        public SeatId TestSeat = SeatId.RivalA;
        [Tooltip("Ficha forzada SOLO en TestSeat (arte/máscara/hold). Vacío = cast del equipo (Us SeatB→Partner). No hardcodear el compañero aquí.")]
        public CharacterDefinition TestSeatCharacter;

        [Header("Mensajes fin de partida (fallback global)")]
        [Tooltip("Solo si el CharacterDefinition del Seat Player no tiene Victory/Defeat Messages. Preferir editar cada ficha.")]
        public MatchResultMessages ResultMessages;

        [Header("Poder de cartón (barra bajo montón)")]
        [Tooltip("Cartas para 100% de barra / tope de acumulación.")]
        public int CartonPowerMaxCards = 40;
        [Tooltip("Mínimo de cartas para poder usar.")]
        public int CartonPowerMinCardsToUse = 20;
        [Tooltip("Color del fondo/contenedor blanco (fijo; no cambia con el cartón).")]
        public Color CartonPowerBarBackgroundColor = Color.white;
        [Tooltip("Color del relleno mientras carga (&lt; umbral). Celeste por defecto.")]
        public Color CartonPowerBarFillColor = new Color(0.45f, 0.82f, 0.95f, 1f);
        [Tooltip("Color del relleno listo para usar (≥ umbral). Rojo.")]
        public Color CartonPowerBarReadyColor = new Color(0.85f, 0.12f, 0.12f, 1f);
        [Tooltip("Tamaño default al crear la barra (Ensure); Randi puede moverla en el prefab.")]
        public Vector2 CartonPowerBarSize = new Vector2(220f, 18f);
        [Tooltip("Offset local bajo el montón al crear (solo Ensure si no existe).")]
        public Vector2 CartonPowerBarOffsetUnderPile = new Vector2(0f, -20f);
        [Tooltip("Rival A usa el poder automáticamente en su turno apenas tenga ≥ umbral.")]
        public bool RivalAAutoUseCartonPower = true;

        [Header("Retratos / tint de turno")]
        [Tooltip("Multiplicador de color cuando NO es el turno del asiento (0.5 = 50% más oscuro).")]
        public float PortraitDimFactor = 0.5f;
        [Tooltip("Segundos de transición suave al iluminar/oscurecer el retrato.")]
        public float PortraitTintSeconds = 0.12f;

        [Header("Seat slide / turno (GM panel offset)")]
        [Tooltip("Desplaza el casillero hacia la mesa en el turno activo (sin reescribir reposo del prefab).")]
        public bool SeatTurnSlideEnabled = true;
        [Tooltip("GM move_lerp 0.12 por frame.")]
        public float SeatTurnMoveLerp = 0.12f;
        [Tooltip("Offset X Partner hacia mesa (GM +140/2).")]
        public float PartnerTurnOffsetX = 70f;
        [Tooltip("Offset X Rival hacia mesa (GM −120/2).")]
        public float RivalTurnOffsetX = -60f;
        [Tooltip("Si true, oscurece (tint) el retrato fuera de turno. Frame/Light del casillero siguen siempre visibles.")]
        public bool LightOnlyWhenCurrentTurn = true;
        [Tooltip("Mostrar think bubble también durante aiTimer (decidir jugada).")]
        public bool ThinkDuringAiDecide = true;

        [Header("Shake de mesa (GM obj_bk_mesa, al recibir caída)")]
        public bool TableShakeEnabled = true;
        [Tooltip("Amplitud caída normal en px GM (14). ×GmScale en canvas.")]
        public float TableShakeIntensityGm = 14f;
        [Tooltip("Duración caída normal (GM room_speed×0.3).")]
        public float TableShakeDurationSec = 0.3f;
        [Tooltip("Amplitud super caída en px GM (28).")]
        public float TableShakeSuperIntensityGm = 28f;
        [Tooltip("Duración super caída (GM room_speed×0.45).")]
        public float TableShakeSuperDurationSec = 0.45f;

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
