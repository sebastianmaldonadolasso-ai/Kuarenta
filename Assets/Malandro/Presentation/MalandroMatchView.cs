using System;
using System.Collections.Generic;
using Malandro.App;
using Malandro.Content;
using Malandro.Core;
using Malandro.Flow;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Presentación del combate (Fases A–C). HUD alineado a captura GM 16:9:
    /// fondo+mesa full-bleed (rejilla decorativa en el sprite), mesa jugable 3×3,
    /// puntajes sprite, compañero izq + 2 rivales der, mano abanico abajo.
    /// </summary>
    public sealed partial class MalandroMatchView : MonoBehaviour
    {
        [Header("Escena / prefabs (no construir UI en runtime)")]
        [SerializeField] private MatchUiRefs ui;
        [SerializeField] private MatchLayoutSettings layout;
        [SerializeField] private GameObject handCardPrefab;
        [SerializeField] private GameObject tableCardPrefab;

        [Header("Poison Filter")]
        [Tooltip("Verde del filtro de todos los retratos. La intensidad va aparte, en Opacity.")]
        public Color PoisonFilterColor = new Color(0.42f, 0.72f, 0.38f, 1f);
        [Tooltip("Qué tanto se nota el verde en compañero, Rival A y Rival B.")]
        [Range(0f, 1f)] public float PoisonFilterOpacity = 0.875f;
        [Tooltip("Normal, Multiply u Overlay. Vale para los tres retratos.")]
        public PoisonPortraitBlendMode PoisonFilterBlendMode = PoisonPortraitBlendMode.Overlay;
        [Tooltip("Solo en el editor, fuera de Play: muestra el filtro en los tres retratos. En la partida manda el Poison.")]
        public bool PoisonFilterPreviewInEditor = true;

        // Copiados desde MatchLayoutSettings en Start (editables vía SO).
        private float GmScale = 1f;
        private float MesaYNorm = 0.37f;
        private float HandYNorm = 0.85f;
        private float MesaSpacingGm = 500f;
        private float HandSpacingGm = 450f;
        private float CardSpriteGm = 450f;
        private float HoverOffsetGm = -80f;
        private float InactiveHandOffsetGm = 32f;
        private float HandMoveLerp = 0.2f;
        private float HoverHitMarginXGm = 28f;
        private float HoverHitMarginTopGm = 36f;
        private float HoverHitMarginBottomGm = 12f;
        private int HoverBufferMax = 1;
        private float TableSelectLiftGm = -18f;
        private float TableSelectScaleHovered = 0.06f;
        private float ButtonHoverScale = 1.06f;
        private TableCardPlaceMode TablePlaceMode = TableCardPlaceMode.FreeInBox;
        private bool TableJitterEnabled = true;
        private float TableJitterOffsetGm = 8f;
        private float TablePlaceAngleDeg = 8f;
        private float TablePlaceMarginGm = 24f;
        private int TablePlaceAttempts = 48;
        private float TableMaxOverlapFraction = 0.30f;
        private int TableJitterSeed;
        private float FlightStartScale = 0.9f;
        private float FlightStartAngleDeg = 10f;
        private Vector2 ThrowFallbackPlayer = new Vector2(0f, -324f);
        private Vector2 ThrowFallbackPartner = new Vector2(-860f, 0f);
        private Vector2 ThrowFallbackRivalA = new Vector2(860f, 180f);
        private Vector2 ThrowFallbackRivalB = new Vector2(860f, -40f);
        private bool FxBeforeCaptureMotion = true;
        private bool TableShakeEnabled = true;
        private float TableShakeIntensityGm = 14f;
        private float TableShakeDurationSec = 0.3f;
        private float TableShakeSuperIntensityGm = 28f;
        private float TableShakeSuperDurationSec = 0.45f;
        private float TurnPauseSeconds = TurnPaceMath.DefaultTurnPauseSec;
        private float TurnPauseExtraKnockdownSec = TurnPaceMath.DefaultExtraAfterKnockdownSec;
        private float TurnPauseExtraLimpiaSec = TurnPaceMath.DefaultExtraAfterLimpiaSec;
        private float PostCaptureTurnPauseSeconds = TurnPaceMath.DefaultPostCaptureTurnPauseSec;
        private float PostSuperCaptureTurnPauseSeconds = TurnPaceMath.DefaultPostSuperCaptureTurnPauseSec;
        private float PostLimpiaTurnPauseSeconds = TurnPaceMath.DefaultPostLimpiaTurnPauseSec;
        private float AiHandoffDelaySeconds;
        private float HoldAfterImpactSeconds = TurnPaceMath.DefaultHoldAfterImpactSec;
        private float CaptureStopPauseSec = TurnPaceMath.DefaultCaptureStopPauseSec;
        private bool CaptureKnockdownUseStopPause = false;
        private float CaptureImpactPauseSec = TurnPaceMath.DefaultCaptureImpactPauseSec;
        private float CaptureImpactSpinSeconds = CaptureImpactSpinMath.DurationSec();
        private float DealStaggerDelaySec = TurnPaceMath.DefaultDealStaggerSec;
        private bool DealSequential = true;
        private float DealOriginXCanvas = HandDealMath.DefaultOriginXCanvas;
        private float DealOriginYOffsetCanvas = HandDealMath.DefaultOriginYOffsetCanvas;
        private float DealStackStepXCanvas = HandDealMath.DefaultStackStepX;
        private float DealStackStepYCanvas = HandDealMath.DefaultStackStepY;
        private float DealPreDelaySec = HandDealMath.DefaultPreDelaySec;
        private bool DealUnlockOnArrive = true;
        private float DealMoveLerpPerFrame = HandDealMath.DefaultMoveLerp;
        private bool dealMotionActive;
        private float dealPreDelayLeft;
        private int dealLastCompleted = -1;
        private float PortraitDimFactor = SeatPortraitTintMath.DefaultDimFactor;
        private float PortraitTintSeconds = SeatPortraitTintMath.DefaultTintSeconds;
        private bool SeatTurnSlideEnabled = true;
        private float SeatTurnMoveLerp = SeatTurnPresentationMath.DefaultMoveLerp;
        private float PartnerTurnOffsetX = SeatTurnPresentationMath.DefaultPartnerOffsetX;
        private float RivalTurnOffsetX = SeatTurnPresentationMath.DefaultRivalOffsetX;
        private bool LightOnlyWhenCurrentTurn = true;
        private bool ThinkDuringAiDecide = true;
        private readonly float[] seatPortraitMul = new float[4];
        private readonly float[] seatPortraitTarget = new float[4];
        private float HoldPreviewSpeed = 0.9f;
        private int HoldPreviewLoopStart = 6;
        private float HoldPreviewLoopSpeed = 5f / 60f;
        private float HoldPreviewShakeDuration = 0.18f;
        private float HoldPreviewShakeAmountGm = 10f;
        private Vector2 HoldSpritePivot = new Vector2(358f / 611f, (592f - 391f) / 592f);
        private Vector2 HoldSelectedPivot = new Vector2(0.5f, (592f - 369.5f) / 592f);
        private Vector2 HoldGlowSize = new Vector2(1222f, 1184f);
        private float HoldSelectedAnimSpeed = 8f / 60f;
        private float HoldSlotOffsetExtra = 1.35f;
        private float HoldSlotLiftGm = 50f;
        private Vector2 HandShadowOffset = new Vector2(10f, -34f);
        private Vector2 TableShadowOffset = new Vector2(2f, -5f);

        private static readonly Color Gold = Hex("#D8B56D");
        private static readonly Color Ivory = Hex("#F4ECD8");
        private static readonly Color Red = Hex("#B94C48");

        private MatchSimulation simulation;
        private CardArtLibrary art;
        private DeckArtCatalog deckArt;
        private MatchPresentationLibrary presentation;
        private TeamDefinition playerTeam;
        private TeamDefinition rivalTeam;
        private CardPileView pileUs;
        private CardPileView pileThem;
        private CartonPowerBarView cartonPowerBarUs;
        private CartonPowerBarView cartonPowerBarThem;
        private bool rivalAAutoUseCartonPower = true;
        private bool aiAlwaysHold;
        private Color cartonPowerBarBackgroundColor = Color.white;
        private Color cartonPowerBarFillColor = new Color(0.45f, 0.82f, 0.95f, 1f);
        private Color cartonPowerBarReadyColor = new Color(0.85f, 0.12f, 0.12f, 1f);
        private int cartonPowerMaxCards = CartonPowerMath.MaxCards;
        private int cartonPowerMinCardsToUse = CartonPowerMath.MinCardsToUse;
        private Sprite activeCardBack;
        private MatchSfxPlayer sfx;
        private MatchFxOverlay fx;
        private Font uiFont;
        private readonly System.Random aiRandom = new System.Random();
        private MatchResultMessages resultMessages;
        private int lastVictoryMessageIndex = -1;
        private int lastDefeatMessageIndex = -1;
        private string lastResultMessageCharacterId;
        private readonly List<string> history = new List<string>();
        private readonly Queue<System.Action> pendingFx = new Queue<System.Action>();
        private readonly Queue<System.Action> motionSteps = new Queue<System.Action>();
        private readonly HashSet<Guid> hiddenFromHand = new HashSet<Guid>();
        private readonly HashSet<Guid> hiddenFromTable = new HashSet<Guid>();
        private readonly Dictionary<Guid, Vector2> preservedHandPos = new Dictionary<Guid, Vector2>();
        private readonly Dictionary<Guid, float> preservedHandAngle = new Dictionary<Guid, float>();
        private readonly Dictionary<Guid, TableCardVisualPose> tablePoses = new Dictionary<Guid, TableCardVisualPose>();
        private TableCardJitterRng tableJitterRng = new TableCardJitterRng();
        private int tableArrivalCounter;
        /// <summary>Captura diferida hasta que terminen FX de caída/supercaída (orden GM).</summary>
        private System.Action deferredCaptureMotion;
        /// <summary>Limpia diferida hasta mesa vacía / fin del vuelo (orden GM distinto a caída).</summary>
        private bool deferredLimpiaFx;
        private bool lastPlayHadKnockdownFx;
        private bool lastPlayHadSuperKnockdownFx;
        private bool lastPlayHadLimpiaFx;
        private Vector2 pendingKnockdownImpactPos;
        private Vector2 caidaVfxOffsetCanvas;
        private Vector2 superCaidaVfxOffsetCanvas;
        private readonly Dictionary<Guid, CardFlightLayer.Flight> stagedCaptureTableFlights =
            new Dictionary<Guid, CardFlightLayer.Flight>();
        private float caidaImpactSfxNorm = MatchFxMath.DefaultCaidaImpactSfxNorm;
        private bool pendingKnockdownTableShake;
        private bool pendingKnockdownTableShakeSuper;
        private float turnPauseTimer;
        /// <summary>Asiento que acaba de jugar; el HUD se congela aquí durante turnPause (paridad GM turn_delay).</summary>
        private SeatId lastPlaySeat = SeatId.Player;
        private float resolvingWatchdogSec = PresentationResolveGate.DefaultWatchdogSec;
        private float resolvingElapsedSec;
        private string resolvingStuckLabel = "idle";
        private float tableShakeTimer;
        private float tableShakeDuration = 0.3f;
        private float tableShakeIntensity;
        private Vector2 arenaTableBasePos;
        private Vector2 tableGridBasePos;
        private bool tableShakeBasesCached;
        private DamageFeedbackView damageFeedback;
        private struct PendingDamageFx
        {
            public bool TargetUs;
            public int Amount;
            public string Kind;
            public string Breakdown;
        }
        private PendingDamageFx? pendingKnockdownDamageFx;
        private PendingDamageFx? pendingLimpiaDamageFx;
        private readonly List<PendingDamageFx> pendingImmediateDamageFx = new List<PendingDamageFx>();
        private bool hpDisplayLocked;
        private int lockedHpUs;
        private int lockedHpThem;
        private int damageParticleSequencesPending;
        private System.Action afterDamageParticleSequences;

        private bool paused;
        private bool resolving;
        private bool motionRunning;
        private float motionDelay;
        private System.Action motionDelayCallback;
        private float aiTimer;
        private string feedback;
        private Guid? lastHoveredCardId;
        private float leftPressTime = -999f;
        private string handFingerprint = "";

        private Guid? pressCardId;
        private bool choosingCapture;
        private int chooseIndex;
        private List<CaptureOption> pressOptions = new List<CaptureOption>();

        private Text feedbackLabel, hpUsLabel, hpThemLabel, historyLabel, historyToggleLabel;
        private Image arenaFloor;
        private Image arenaTable;
        private RectTransform canvasRoot, tableGrid, handContent, cursorRect;
        private RectTransform cartonUsAnchor, cartonThemAnchor;
        private RectTransform throwOriginPlayer, throwOriginPartner, throwOriginRivalA, throwOriginRivalB;
        private CardFlightLayer flightLayer;
        private Image cursorImage;
        private GameObject pauseOverlay;
        private GameObject historyPanelRoot;
        private SeatWidgets[] seats = new SeatWidgets[4];
        private RectTransform[] tableSlots = new RectTransform[CaptureRules.TableSlotCount];
        private readonly List<HandCardVisual> handVisuals = new List<HandCardVisual>();

        private sealed class CardPose
        {
            public Guid Id;
            public Vector2 CanvasPos;
            public float Angle;
            public Sprite Sprite;
            public Sprite HiddenFace;
            public bool InHold;
            public int? GridIndex;
            public int Rank;
        }

        private sealed class SeatWidgets
        {
            public Image Portrait;
            public Image Frame;
            public Image Arrow;
            public Image Light;
            public Image ThinkBubble;
            public CharacterPortraitMaskView PortraitMask;
            public SeatId Seat;
            public RectTransform Root;
            public Vector2 RestAnchoredPos;
            public bool RestCached;
            public bool TurnActive;
        }

        private sealed class HandCardVisual
        {
            public Guid CardId;
            public RectTransform Rect;
            public Image Image;
            public float BaseX;
            public float BaseY;
            public float Angle;
            public float DisplayX;
            public float DisplayY;
            public float DisplayScale = 1f;
            public int HoverBuffer;
            public bool Charging;
            public bool Interactive;
            /// <summary>Bloqueada por un ítem: recibe el click, pero no se levanta ni se juega.</summary>
            public bool Blocked;
            public Color HoldGlowColor = Color.white;
            public bool InHold;
            public bool DealReleased;
            public bool DealArrived;
            public int DealQueueIndex;
            public bool HoldReady;
            public bool PreviewActive;
            public float PreviewFrame;
            public bool PreviewLooping;
            public bool FrontVisible;
            public float FrontShakeTimer;
            public float SelectedAnimFrame;
            /// <summary>True mientras TickHoldSelected dejó el glow de flama encendido.</summary>
            public bool HoldSelectedActive;
            public Image GlowImage;
            public Image FrontImage;
            public Image ShadowImage;
            public Text ThrowLabel;
            public Text HoldLabel;
            public RectTransform GlowRect;
            public RectTransform FrontRect;
            public RectTransform ShadowRect;
            public RectTransform ThrowRect;
            public RectTransform HoldRect;
        }

        private void OnValidate()
        {
            // Buscar y tocar los filtros durante OnValidate deja el Inspector sin objeto.
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= ApplyPoisonFilterLookIfAlive;
            UnityEditor.EditorApplication.delayCall += ApplyPoisonFilterLookIfAlive;
#else
            ApplyPoisonFilterLook();
#endif
        }

        private void ApplyPoisonFilterLookIfAlive()
        {
            if (this == null) return;
#if UNITY_EDITOR
            if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating)
            {
                UnityEditor.EditorApplication.delayCall += ApplyPoisonFilterLookIfAlive;
                return;
            }
#endif
            ApplyPoisonFilterLook();
        }

        /// <summary>Pasa color, opacidad, modo y vista previa a los tres filtros de retrato.</summary>
        public void ApplyPoisonFilterLook()
        {
#if UNITY_EDITOR
            if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating) return;
#endif
            ApplyPoisonFilterLookTo(FindObjectsByType<PoisonPortraitFilterView>(FindObjectsInactive.Include));
#if UNITY_EDITOR
            UnityEditor.SceneManagement.PrefabStage stage =
                UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.prefabContentsRoot != null)
            {
                ApplyPoisonFilterLookTo(
                    stage.prefabContentsRoot.GetComponentsInChildren<PoisonPortraitFilterView>(true));
            }
#endif
        }

        private static void ApplyPoisonFilterLookTo(PoisonPortraitFilterView[] filters)
        {
            if (filters == null) return;
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i] != null) filters[i].ApplySharedLook();
            }
        }

        private void Start()
        {
            SettingsStore.Load();
            CacheLayoutFromSettings();
            art = Resources.Load<CardArtLibrary>("Malandro/CardArtLibrary");
            deckArt = Resources.Load<DeckArtCatalog>("Malandro/DeckArtCatalog");
            presentation = Resources.Load<MatchPresentationLibrary>("Malandro/MatchPresentationLibrary");
            activeCardBack = ResolveActiveCardBack();
            uiFont = presentation != null ? presentation.HudFont : null;
            if (uiFont == null)
                uiFont = Resources.Load<Font>("Malandro/Bangers-Custom");
            if (uiFont == null)
                Debug.LogError("MalandroMatchView: falta Bangers-Custom (HudFont / Resources/Malandro).");
            simulation = new MatchSimulation(null, false);
            SyncRivalPoisonRules();
            SyncAmuletEquipment();
            simulation.StartNewMatch();
            ApplyChosenDeck();
            activeCardBack = ResolveActiveCardBack();
            ApplyConfiguredCast();
            feedback = I18nStub.T("match.feedback.select");
            aiTimer = SettingsStore.CpuTurnDelaySeconds;
            sfx = gameObject.GetComponent<MatchSfxPlayer>();
            if (sfx == null) sfx = gameObject.AddComponent<MatchSfxPlayer>();
            sfx.Initialize(presentation);
            StartCombatMusic();
            EnsureEventSystem();
            if (!BindSceneUi())
            {
                feedback = "Falta MatchCanvas en escena. Ejecuta Malandro > Build Editable Match Prefabs.";
                return;
            }
            if (art == null)
                feedback = "Falta la biblioteca de cartas. Ejecuta Malandro > Create Playable Match Scene.";
            else if (presentation == null)
                feedback = "Falta MatchPresentationLibrary. Ejecuta Malandro > Build Match Presentation Library.";
            Cursor.visible = false;
            SyncAmuletEquipment();
            RefreshAmuletSlots();
            RefreshUI();
        }

        private void CacheLayoutFromSettings()
        {
            if (layout == null)
                layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
            if (layout == null) return;
            resultMessages = layout.ResultMessages;
            if (resultMessages == null)
                resultMessages = Resources.Load<MatchResultMessages>("Malandro/MatchResultMessages");
            GmScale = layout.GmScale;
            MesaYNorm = layout.MesaYNorm;
            HandYNorm = layout.HandYNorm;
            MesaSpacingGm = layout.MesaSpacingGm;
            HandSpacingGm = layout.HandSpacingGm;
            CardSpriteGm = layout.CardSpriteGm;
            HoverOffsetGm = layout.HoverOffsetGm;
            InactiveHandOffsetGm = layout.InactiveHandOffsetGm;
            HandMoveLerp = layout.HandMoveLerp;
            HoverHitMarginXGm = layout.HoverHitMarginXGm;
            HoverHitMarginTopGm = layout.HoverHitMarginTopGm;
            HoverHitMarginBottomGm = layout.HoverHitMarginBottomGm;
            HoverBufferMax = layout.HoverBufferMax;
            TableSelectLiftGm = layout.TableSelectLiftGm;
            TableSelectScaleHovered = layout.TableSelectScaleHovered;
            ButtonHoverScale = layout.ButtonHoverScale;
            TablePlaceMode = layout.TablePlaceMode;
            TableJitterEnabled = layout.TableJitterEnabled;
            TableJitterOffsetGm = layout.TableJitterOffsetGm;
            TablePlaceAngleDeg = layout.TablePlaceAngleDeg;
            TablePlaceMarginGm = layout.TablePlaceMarginGm;
            TablePlaceAttempts = layout.TablePlaceAttempts < 1
                ? TableCardJitterRng.DefaultFreeInBoxAttempts
                : layout.TablePlaceAttempts;
            TableMaxOverlapFraction = layout.TableMaxOverlapFraction;
            if (TableMaxOverlapFraction < 0f) TableMaxOverlapFraction = 0f;
            if (TableMaxOverlapFraction > 0.9f) TableMaxOverlapFraction = 0.9f;
            TableJitterSeed = layout.TableJitterSeed;
            FlightStartScale = layout.FlightStartScale > 0f ? layout.FlightStartScale : ThrowOriginMath.DefaultFlightStartScale;
            FlightStartAngleDeg = layout.FlightStartAngleDeg;
            ThrowFallbackPlayer = layout.ThrowFallbackPlayer;
            ThrowFallbackPartner = layout.ThrowFallbackPartner;
            ThrowFallbackRivalA = layout.ThrowFallbackRivalA;
            ThrowFallbackRivalB = layout.ThrowFallbackRivalB;
            FxBeforeCaptureMotion = layout.FxBeforeCaptureMotion;
            caidaVfxOffsetCanvas = layout.CaidaVfxOffsetCanvas;
            superCaidaVfxOffsetCanvas = layout.SuperCaidaVfxOffsetCanvas;
            caidaImpactSfxNorm = layout.CaidaImpactSfxNorm >= 0f
                ? layout.CaidaImpactSfxNorm
                : MatchFxMath.DefaultCaidaImpactSfxNorm;
            TableShakeEnabled = layout.TableShakeEnabled;
            TableShakeIntensityGm = layout.TableShakeIntensityGm;
            TableShakeDurationSec = layout.TableShakeDurationSec;
            TableShakeSuperIntensityGm = layout.TableShakeSuperIntensityGm;
            TableShakeSuperDurationSec = layout.TableShakeSuperDurationSec;
            TurnPauseSeconds = layout.TurnPauseSeconds;
            TurnPauseExtraKnockdownSec = layout.TurnPauseExtraKnockdownSec;
            TurnPauseExtraLimpiaSec = layout.TurnPauseExtraLimpiaSec;
            PostCaptureTurnPauseSeconds = layout.PostCaptureTurnPauseSeconds > 0f
                ? layout.PostCaptureTurnPauseSeconds
                : TurnPaceMath.DefaultPostCaptureTurnPauseSec;
            PostSuperCaptureTurnPauseSeconds = layout.PostSuperCaptureTurnPauseSeconds > 0f
                ? layout.PostSuperCaptureTurnPauseSeconds
                : TurnPaceMath.DefaultPostSuperCaptureTurnPauseSec;
            PostLimpiaTurnPauseSeconds = layout.PostLimpiaTurnPauseSeconds > 0f
                ? layout.PostLimpiaTurnPauseSeconds
                : TurnPaceMath.DefaultPostLimpiaTurnPauseSec;
            AiHandoffDelaySeconds = layout.AiHandoffDelaySeconds;
            HoldAfterImpactSeconds = layout.HoldAfterImpactSeconds > 0f
                ? layout.HoldAfterImpactSeconds
                : TurnPaceMath.DefaultHoldAfterImpactSec;
            resolvingWatchdogSec = layout.ResolvingWatchdogSeconds > 0f
                ? layout.ResolvingWatchdogSeconds
                : PresentationResolveGate.DefaultWatchdogSec;
            CaptureStopPauseSec = layout.CaptureStopPauseSec > 0f
                ? layout.CaptureStopPauseSec
                : TurnPaceMath.DefaultCaptureStopPauseSec;
            CaptureKnockdownUseStopPause = layout.CaptureKnockdownUseStopPause;
            CaptureImpactPauseSec = layout.CaptureImpactPauseSec > 0f
                ? layout.CaptureImpactPauseSec
                : TurnPaceMath.DefaultCaptureImpactPauseSec;
            CaptureImpactSpinSeconds = layout.CaptureImpactSpinSeconds > 0f
                ? layout.CaptureImpactSpinSeconds
                : CaptureImpactSpinMath.DurationSec();
            DealStaggerDelaySec = layout.DealStaggerDelaySec > 0f
                ? layout.DealStaggerDelaySec
                : TurnPaceMath.DefaultDealStaggerSec;
            DealSequential = layout.DealSequential;
            DealOriginXCanvas = layout.DealOriginXCanvas;
            DealOriginYOffsetCanvas = layout.DealOriginYOffsetCanvas;
            DealStackStepXCanvas = layout.DealStackStepXCanvas;
            DealStackStepYCanvas = layout.DealStackStepYCanvas;
            DealPreDelaySec = layout.DealPreDelaySec >= 0f ? layout.DealPreDelaySec : HandDealMath.DefaultPreDelaySec;
            DealUnlockOnArrive = layout.DealUnlockOnArrive;
            DealMoveLerpPerFrame = layout.DealMoveLerpPerFrame > 0f
                ? layout.DealMoveLerpPerFrame
                : HandDealMath.DefaultMoveLerp;
            PortraitDimFactor = layout.PortraitDimFactor > 0f
                ? layout.PortraitDimFactor
                : SeatPortraitTintMath.DefaultDimFactor;
            PortraitTintSeconds = layout.PortraitTintSeconds > 0f
                ? layout.PortraitTintSeconds
                : SeatPortraitTintMath.DefaultTintSeconds;
            SeatTurnSlideEnabled = layout.SeatTurnSlideEnabled;
            SeatTurnMoveLerp = layout.SeatTurnMoveLerp > 0f
                ? layout.SeatTurnMoveLerp
                : SeatTurnPresentationMath.DefaultMoveLerp;
            PartnerTurnOffsetX = layout.PartnerTurnOffsetX;
            RivalTurnOffsetX = layout.RivalTurnOffsetX;
            LightOnlyWhenCurrentTurn = layout.LightOnlyWhenCurrentTurn;
            ThinkDuringAiDecide = layout.ThinkDuringAiDecide;
            rivalAAutoUseCartonPower = layout.RivalAAutoUseCartonPower;
            aiAlwaysHold = layout.AiAlwaysHold;
            playerTeam = layout.PlayerTeam;
            rivalTeam = layout.RivalTeam;
            TeamDefinition chosen = TeamSelectionState.ConfirmedTeam();
            if (chosen != null)
            {
                playerTeam = chosen;
                if (rivalTeam == playerTeam && layout.PlayerTeam != null && layout.PlayerTeam != playerTeam)
                    rivalTeam = layout.PlayerTeam;
            }
            TeamDefinition mapRival = Malandro.Flow.RunMapState.CombatRival();
            if (Malandro.Flow.RunMapState.HasPendingCombat() && mapRival != null && mapRival != playerTeam)
                rivalTeam = mapRival;
            cartonPowerBarBackgroundColor = layout.CartonPowerBarBackgroundColor;
            cartonPowerBarFillColor = layout.CartonPowerBarFillColor;
            cartonPowerBarReadyColor = layout.CartonPowerBarReadyColor;
            cartonPowerMaxCards = layout.CartonPowerMaxCards > 0
                ? layout.CartonPowerMaxCards
                : CartonPowerMath.MaxCards;
            cartonPowerMinCardsToUse = layout.CartonPowerMinCardsToUse > 0
                ? layout.CartonPowerMinCardsToUse
                : CartonPowerMath.MinCardsToUse;
            for (int i = 0; i < seatPortraitMul.Length; i++)
            {
                seatPortraitMul[i] = PortraitDimFactor;
                seatPortraitTarget[i] = PortraitDimFactor;
            }
            if (TableJitterSeed != 0)
                tableJitterRng = new TableCardJitterRng(TableJitterSeed);
            else
                tableJitterRng = new TableCardJitterRng();
            HoldPreviewSpeed = layout.HoldPreviewSpeed;
            HoldPreviewLoopStart = layout.HoldPreviewLoopStart;
            HoldPreviewLoopSpeed = layout.HoldPreviewLoopSpeed;
            HoldPreviewShakeDuration = layout.HoldPreviewShakeDuration;
            HoldPreviewShakeAmountGm = layout.HoldPreviewShakeAmountGm;
            HoldSpritePivot = layout.HoldSpritePivot;
            HoldSelectedPivot = layout.HoldSelectedPivot;
            HoldGlowSize = layout.HoldGlowSize;
            HoldSelectedAnimSpeed = layout.HoldSelectedAnimSpeed;
            HoldSlotOffsetExtra = layout.HoldSlotOffsetExtra;
            HoldSlotLiftGm = layout.HoldSlotLiftGm;
            HandShadowOffset = layout.HandShadowOffset;
            TableShadowOffset = layout.TableShadowOffset;
            CardMotionMath.MoveLerpPerFrame = layout.MoveLerpPerFrame;
            CardMotionMath.DealMoveLerpPerFrame = layout.DealMoveLerpPerFrame;
            CardMotionMath.AngleLerpPerFrame = layout.AngleLerpPerFrame;
            CardMotionMath.ArriveTablePx = layout.ArriveTablePx;
            CardMotionMath.ArriveHandPx = layout.ArriveHandPx;
            CardMotionMath.CaptureStopDelaySec = layout.CaptureStopDelaySec;
            CardMotionMath.CaptureImpactDelaySec = layout.CaptureImpactDelaySec;
            CardMotionMath.CaptureArriveOxGm = layout.CaptureArriveOffsetGm.x;
            CardMotionMath.CaptureArriveOyGm = layout.CaptureArriveOffsetGm.y;
        }

        private bool BindSceneUi()
        {
            if (ui == null) ui = GetComponentInChildren<MatchUiRefs>(true);
            if (ui == null || ui.CanvasRoot == null || ui.HandContent == null || ui.TableSlots == null
                || ui.TableSlots.Length < CaptureRules.TableSlotCount)
                return false;

            canvasRoot = ui.CanvasRoot;
            arenaFloor = ui.ArenaFloor;
            arenaTable = ui.ArenaTable;
            hpUsLabel = ui.HpUsLabel;
            hpThemLabel = ui.HpThemLabel;
            cartonUsAnchor = ui.CartonUsAnchor;
            cartonThemAnchor = ui.CartonThemAnchor;
            pileUs = ui.PileUs;
            pileThem = ui.PileThem;
            cartonPowerBarUs = ui.CartonPowerBarUs;
            cartonPowerBarThem = ui.CartonPowerBarThem;
            tableGrid = ui.TableGrid;
            tableSlots = ui.TableSlots;
            handContent = ui.HandContent;
            feedbackLabel = ui.FeedbackLabel;
            historyPanelRoot = ui.HistoryPanelRoot;
            historyLabel = ui.HistoryLabel;
            historyToggleLabel = ui.HistoryToggleLabel;
            pauseOverlay = ui.PauseOverlay;
            cursorRect = ui.CursorRect;
            cursorImage = ui.CursorImage;

            seats[(int)SeatId.Partner] = BindSeatWidgets(
                SeatId.Partner, ui.PartnerPortrait, ui.PartnerFrame, ui.PartnerArrow, ui.PartnerThinkBubble, ui.PartnerLight,
                ui.PartnerPortraitMask);
            seats[(int)SeatId.RivalA] = BindSeatWidgets(
                SeatId.RivalA, ui.RivalAPortrait, ui.RivalAFrame, ui.RivalAArrow, ui.RivalAThinkBubble, ui.RivalALight,
                ui.RivalAPortraitMask);
            seats[(int)SeatId.RivalB] = BindSeatWidgets(
                SeatId.RivalB, ui.RivalBPortrait, ui.RivalBFrame, ui.RivalBArrow, ui.RivalBThinkBubble, ui.RivalBLight,
                ui.RivalBPortraitMask);
            WireSeatItemTarget(ui.PartnerItemTarget);
            WireSeatItemTarget(ui.RivalAItemTarget);
            WireSeatItemTarget(ui.RivalBItemTarget);

            throwOriginPlayer = ui.ThrowOriginPlayer;
            throwOriginPartner = ui.ThrowOriginPartner;
            throwOriginRivalA = ui.ThrowOriginRivalA;
            throwOriginRivalB = ui.ThrowOriginRivalB;
            damageFeedback = ui.DamageFeedback;
            if (damageFeedback == null) damageFeedback = ui.GetComponent<DamageFeedbackView>();
            if (damageFeedback == null) damageFeedback = GetComponentInChildren<DamageFeedbackView>(true);
            if (throwOriginPlayer != null) throwOriginPlayer.gameObject.SetActive(false);
            if (throwOriginPartner != null) throwOriginPartner.gameObject.SetActive(false);
            if (throwOriginRivalA != null) throwOriginRivalA.gameObject.SetActive(false);
            if (throwOriginRivalB != null) throwOriginRivalB.gameObject.SetActive(false);

            if (ui.HistoryToggleButton != null)
            {
                ui.HistoryToggleButton.onClick.RemoveAllListeners();
                ui.HistoryToggleButton.onClick.AddListener(OnHistoryTogglePressed);
            }
            if (ui.RestartButton != null)
            {
                ui.RestartButton.onClick.RemoveAllListeners();
                ui.RestartButton.onClick.AddListener(OnRestartPressed);
            }
            if (ui.ResumeButton != null)
            {
                ui.ResumeButton.onClick.RemoveAllListeners();
                ui.ResumeButton.onClick.AddListener(() =>
                {
                    paused = false;
                    feedback = I18nStub.T("match.feedback.select");
                    RefreshUI();
                });
            }
            WireButtonHover(ui.HistoryToggleButton);
            WireButtonHover(ui.RestartButton);
            WireButtonHover(ui.ResumeButton);
            WireItemSlots();

            // Marker de hold: guía de edición; runtime usa fórmula de layout.
            if (ui.HoldSlotMarker != null)
                ui.HoldSlotMarker.gameObject.SetActive(false);

            // Arena sprites (aleatorio como antes).
            if (presentation != null)
            {
                if (arenaFloor != null && presentation.FloorBackgrounds != null && presentation.FloorBackgrounds.Length > 0)
                    arenaFloor.sprite = presentation.FloorBackgrounds[aiRandom.Next(presentation.FloorBackgrounds.Length)];
                if (arenaTable != null && presentation.TableOverlays != null && presentation.TableOverlays.Length > 0)
                    arenaTable.sprite = presentation.TableOverlays[aiRandom.Next(presentation.TableOverlays.Length)];
                if (cursorImage != null && presentation.CursorPointer != null)
                    cursorImage.sprite = presentation.CursorPointer;
            }

            fx = gameObject.GetComponent<MatchFxOverlay>();
            if (fx == null) fx = gameObject.AddComponent<MatchFxOverlay>();
            fx.Build(canvasRoot, uiFont, layout, ui);
            fx.ApplySettings(layout);

            float cardSize = CardSpriteGm * GmScale;
            RectTransform flightRoot = ui.FlightLayerRoot != null ? ui.FlightLayerRoot : canvasRoot;
            flightLayer = new CardFlightLayer(flightRoot, cardSize, HandShadowOffset, reuseParentAsRoot: ui.FlightLayerRoot != null);
            flightLayer.SetDefaultBack(activeCardBack);
            ConfigurePiles();
            BindNewRoundBanner();
            if (pauseOverlay != null) pauseOverlay.SetActive(false);
            if (historyPanelRoot != null)
                historyPanelRoot.SetActive(SettingsStore.Current.Gameplay.ShowMatchHistory);
            return true;
        }

        private void WireButtonHover(Button button)
        {
            if (button == null) return;
            // El hover de escala vive en UiHoverScale y vuelve a la escala de reposo.
            // No pisar localScale aquí: History, Restart y Resume ya lo tienen en la escena.
            if (button.GetComponent<Malandro.Flow.UiHoverScale>() != null) return;
        }

        private void OnDestroy()
        {
            Cursor.visible = true;
            EndCombatMusic();
        }

        private void Update()
        {
            TickMotionDelay();
            if (flightLayer != null) flightLayer.Tick(Time.deltaTime);
            TickTableShake();
            TickTableFlip();
            if (damageFeedback != null)
            {
                int heldPoison = HeldPoisonHp(TeamId.Us) + HeldPoisonHp(TeamId.Them);
                damageFeedback.Tick(Time.deltaTime);
                if (heldPoison != HeldPoisonHp(TeamId.Us) + HeldPoisonHp(TeamId.Them)) RefreshHpLabels();
            }
            TickTurnPause();
            TickNewRoundBanner(Time.deltaTime);
            TickCombatMusic(Time.unscaledDeltaTime);
            TickResolvingWatchdog();
            TickPortraitTints();
            TickSeatSlides();
            TickDealMotion();
            UpdateCursor();
            TickHandHover();
            ReleaseItemsAfterTurnHandoff();
            HandleKeyboard();
            HandlePointer();
            TickAi();
            TryOpenResults();
        }

        private bool openedResults;

        [Tooltip("Pantalla de reward al terminar la partida.")]
        public string ResultsScene = "Reward";

        [Tooltip("Segundos del fade a negro antes de abrir reward.")]
        public float RewardFadeSeconds = 0.6f;

        /// <summary>F5: cierra la partida como una victoria o derrota normal y abre resultados.</summary>
        public void DebugFinishMatch(MatchResult result)
        {
            if (!Application.isPlaying || simulation == null || simulation.State == null) return;
            if (simulation.State.MatchOver) return;
            simulation.Finish(result);
            ReadEvents(simulation.DrainEvents());
            RefreshUI();
            TryOpenResults();
        }

        private void TryOpenResults()
        {
            if (openedResults || !Application.isPlaying) return;
            if (simulation == null || simulation.State == null || !simulation.State.MatchOver) return;
            MatchResult result = simulation.State.Result;
            if (result != MatchResult.Victory && result != MatchResult.Defeat) return;
            openedResults = true;
            Malandro.Flow.MatchResultState.Remember(result);
            Malandro.Flow.MatchRewardState.Capture(simulation.State, playerTeam, rivalTeam);
            if (result == MatchResult.Victory && Malandro.Flow.RunMapState.HasPendingCombat())
                Malandro.Flow.RunMapState.CompletePendingCombat();
            StartCoroutine(FadeThenOpenReward());
        }

        private System.Collections.IEnumerator FadeThenOpenReward()
        {
            FadeOutCombatMusic();
            yield return FadeMatchToBlack();
            StopCombatMusic();
            Malandro.Flow.EditorInspectorGuard.ReleaseSceneSelection();
            if (!string.IsNullOrEmpty(ResultsScene))
                UnityEngine.SceneManagement.SceneManager.LoadScene(ResultsScene);
        }

        private System.Collections.IEnumerator FadeMatchToBlack()
        {
            Canvas canvas = ui != null ? ui.Canvas : null;
            if (canvas == null) yield break;

            GameObject fade = new GameObject("Reward Fade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fade.transform.SetParent(canvas.transform, false);
            RectTransform rect = fade.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = fade.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = true;
            fade.transform.SetAsLastSibling();

            float seconds = RewardFadeSeconds > 0f ? RewardFadeSeconds : 0.01f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                image.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t / seconds));
                yield return null;
            }
            image.color = Color.black;
        }

        /// <summary>
        /// Solo enlaza nodos ya presentes en el prefab/escena. No crea ni mueve transforms de reposo.
        /// </summary>
        private static SeatWidgets BindSeatWidgets(
            SeatId seat,
            Image portrait,
            Image frame,
            Image arrow,
            Image think,
            Image light,
            CharacterPortraitMaskView portraitMask = null)
        {
            RectTransform root = null;
            if (portrait != null)
            {
                // Casillero = padre del portrait si existe; si no, el propio portrait.
                Transform p = portrait.transform.parent;
                root = p != null ? p as RectTransform : portrait.rectTransform;
            }
            if (portraitMask != null)
                portraitMask.BindLegacyPortrait(portrait);
            return new SeatWidgets
            {
                Seat = seat,
                Portrait = portrait,
                Frame = frame,
                Arrow = arrow,
                PortraitMask = portraitMask,
                Root = root,
                RestCached = false,
                TurnActive = false,
                ThinkBubble = think,
                Light = light
            };
        }

        private void EnsureEventSystem()
        {
            EventSystem system = FindAnyObjectByType<EventSystem>();
            if (system == null)
            {
                GameObject go = new GameObject("EventSystem");
                system = go.AddComponent<EventSystem>();
            }
            InputSystemUIInputModule module = system.GetComponent<InputSystemUIInputModule>();
            if (module == null) module = system.gameObject.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        private MatchInputMode CurrentMode()
        {
            return InputGate.Evaluate(simulation != null ? simulation.State : null, paused, resolving);
        }

        private void HandleKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (simulation != null && simulation.State.MatchOver) return;
                paused = !paused;
                if (paused)
                {
                    CancelCharge();
                    feedback = I18nStub.T("match.feedback.paused");
                }
                else
                {
                    feedback = I18nStub.T("match.feedback.select");
                }
                RefreshUI();
            }
        }

        private void HandlePointer()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || simulation == null || resolving) return;

            MatchInputMode mode = CurrentMode();
            Vector2 screen = mouse.position.ReadValue();
            // Los clics sobre el menú F5 no llegan a la mesa. Soltar una carta ya tomada sí.
            if (!pressCardId.HasValue && DebugMenuCovers(screen)) return;

            // Licor: el click de asiento o de carta no debe perderse detrás de cartas ni del Image invisible.
            if (simulation.Items != null && simulation.Items.IsAwaitingTarget)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (simulation.Items.IsAwaitingTableCard || simulation.Items.IsAwaitingHandCard)
                        TryChooseCardSwapAt(screen);
                    else
                        TryChooseItemTargetAt(screen);
                }
                return;
            }

            // Poder de cartón: botón medio, solo jugador humano, no termina el turno.
            if (mouse.middleButton.wasPressedThisFrame
                && InputGate.AllowsCardPlay(mode)
                && simulation.CanUseCartonPower(SeatId.Player))
            {
                ApplyCartonPower(SeatId.Player);
                return;
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                if (pressCardId.HasValue)
                {
                    CancelCharge();
                    feedback = "Jugada cancelada.";
                    RefreshUI();
                    return;
                }

                if (InputGate.AllowsHold(mode))
                {
                    Guid? hovered = HitTestHandCard(screen);
                    if (hovered.HasValue && simulation.CanPlaceHold(SeatId.Player, hovered.Value))
                        ApplyCommandWithMotion(new PlaceHoldCommand(SeatId.Player, hovered.Value));
                    else if (hovered.HasValue && IsPlayerCardBlocked(hovered.Value))
                        ShowBlockedCardNotice();
                }
                return;
            }

            if (!InputGate.AllowsCardPlay(mode) && !choosingCapture)
            {
                if (pressCardId.HasValue) CancelCharge();
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame && !pressCardId.HasValue)
            {
                Guid? hovered = HitTestHandCard(screen);
                if (!hovered.HasValue) return;
                if (IsPlayerCardBlocked(hovered.Value))
                {
                    ShowBlockedCardNotice();
                    return;
                }
                if (!simulation.CanPlay(SeatId.Player, hovered.Value)) return;

                Card card = FindInHand(simulation.State.GetSeat(SeatId.Player), hovered.Value);
                pressCardId = hovered;
                pressOptions = simulation.GetVisibleCaptureOptions(card, TeamId.Us);
                choosingCapture = pressOptions.Count >= 2;
                chooseIndex = choosingCapture ? CaptureIndexFromPointer(screen, pressOptions.Count) : 0;
                RefreshUI();
                return;
            }

            if (pressCardId.HasValue && mouse.leftButton.isPressed && choosingCapture)
            {
                int next = CaptureIndexFromPointer(screen, pressOptions.Count);
                if (next != chooseIndex)
                {
                    chooseIndex = next;
                    RefreshUI();
                }
            }

            if (pressCardId.HasValue && mouse.leftButton.wasReleasedThisFrame)
            {
                Guid id = pressCardId.Value;
                int? option = choosingCapture ? (int?)chooseIndex : null;
                if (!choosingCapture && pressOptions.Count == 1) option = 0;
                CancelCharge();
                ApplyCommandWithMotion(new PlayCardCommand(SeatId.Player, id, option));
            }
        }

        private static int CaptureIndexFromPointer(Vector2 screen, int optionCount)
        {
            if (optionCount <= 0) return 0;
            float t = Mathf.Clamp(screen.x / Mathf.Max(1f, Screen.width), 0f, 0.999999f);
            return Mathf.Clamp(Mathf.FloorToInt((1f - t) * optionCount), 0, optionCount - 1);
        }

        private void CancelCharge()
        {
            pressCardId = null;
            choosingCapture = false;
            chooseIndex = 0;
            pressOptions = new List<CaptureOption>();
        }

        private void TickAi()
        {
            if (simulation == null || resolving) return;
            MatchInputMode mode = CurrentMode();
            if (InputGate.BlocksAi(mode) || simulation.State.MatchOver) return;
            if (simulation.Items != null && simulation.Items.IsAwaitingTarget) return;
            if (simulation.State.Phase != MatchPhase.AwaitingPlay) return;

            SeatState current = simulation.State.GetSeat(simulation.State.CurrentSeat);
            if (current.Controller != ControllerKind.Ai) return;

            aiTimer -= Time.deltaTime;
            if (aiTimer > 0f) return;
            if (TableFlipRunning()) return;
            if (PlayPendingRivalPoisonLimpia()) return;
            // Con Poison y limpia posible, esa limpia manda sobre la caída que el trompo dejó comprometida.
            if (RivalPoisonPrefersLimpia(current)) aiCaidaPlan.Clear();
            else if (PlayAiPlannedCaida(current)) return;

            if (TryAiStatusCleanse(current))
            {
                aiTimer = 0.05f;
                return;
            }

            if (TryAiHandRefresh(current))
            {
                aiTimer = 0.05f;
                return;
            }

            if (TryAiHpRecover(current))
            {
                aiTimer = 0.05f;
                return;
            }

            if (TryAiCartonStrike(current))
            {
                aiTimer = 0.05f;
                return;
            }

            if (TryAiCardSwap(current))
            {
                aiTimer = 0.05f;
                return;
            }

            if (TryAiItemBlock(current))
            {
                aiTimer = Mathf.Max(0.05f, RivalItemBlockDelaySec);
                return;
            }

            if (TryAiCardBlock(current))
            {
                aiTimer = Mathf.Max(0.05f, RivalCardBlockDelaySec);
                return;
            }

            MatchCommand command = EasyAiAgent.Decide(
                simulation, current.Id, aiRandom, rivalAAutoUseCartonPower,
                holdRollOverride: null, aiAlwaysHold: aiAlwaysHold);
            if (command != null)
            {
                UseCartonPowerCommand power = command as UseCartonPowerCommand;
                if (power != null)
                {
                    // Poder primero; luego la IA decide la carta en el siguiente tick (mismo turno).
                    ApplyCartonPower(power.Seat);
                    aiTimer = 0.05f;
                }
                else
                {
                    PlayCardCommand poisonLimpia = RivalPoisonLimpiaCommand(current);
                    if (poisonLimpia != null) command = poisonLimpia;
                    // Va al final: ningún otro ítem cambia la mano o la mesa antes de la caída.
                    if (TryAiStatusOnCaida(current)) return;
                    if (poisonLimpia != null && HoldRivalPoisonLimpia(poisonLimpia)) return;
                    ApplyCommandWithMotion(command);
                    // El ritmo entre jugadas lo marca TurnPauseSeconds (capa de vista).
                    aiTimer = 0f;
                }
            }
            else
            {
                PlayCardCommand poisonLimpia = RivalPoisonLimpiaCommand(current);
                if (poisonLimpia != null)
                {
                    if (TryAiStatusOnCaida(current)) return;
                    if (HoldRivalPoisonLimpia(poisonLimpia)) return;
                    ApplyCommandWithMotion(poisonLimpia);
                    aiTimer = 0f;
                    return;
                }
                aiTimer = Mathf.Max(0.35f, SettingsStore.CpuTurnDelaySeconds);
            }
        }

        /// <summary>Poder de cartón: daño inmediato (badge −N), sin pausa de turno ni motion.</summary>
        private void ApplyCartonPower(SeatId seat)
        {
            if (simulation == null) return;
            lockedHpUs = simulation.State.GetHp(TeamId.Us);
            lockedHpThem = simulation.State.GetHp(TeamId.Them);
            hpDisplayLocked = true;
            List<MatchEvent> events = simulation.Apply(new UseCartonPowerCommand(seat));
            ReadEvents(events, deferFx: false);
            FlushImmediateDamageFeedback();
            RefreshUI();
            if (damageParticleSequencesPending > 0)
            {
                SetResolving(true, "carton-power-damage-particles");
                afterDamageParticleSequences += CompleteCartonPowerDamage;
                return;
            }
            CompleteCartonPowerDamage();
        }

        private void CompleteCartonPowerDamage()
        {
            UnlockHpDisplay();
            // Antes de RefreshUI: la mano solo queda jugable si se redibuja sin resolving.
            SetResolving(false, "carton-power-damage-complete");
            RefreshUI();
            RefreshSeats();
        }

        private void UpdateCursor()
        {
            if (cursorRect == null) return;
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 screen = mouse.position.ReadValue();
            cursorRect.position = screen;
            if (cursorImage == null) return;

            // GM mouseCursorApply: middle > right > left (click then hold after delay).
            Sprite sprite = null;
            if (presentation != null)
            {
                if (mouse.middleButton.isPressed)
                {
                    sprite = presentation.CursorMiddleClick != null
                        ? presentation.CursorMiddleClick
                        : presentation.CursorPointer;
                }
                else if (mouse.rightButton.isPressed)
                {
                    sprite = presentation.CursorRightClick;
                }
                else if (mouse.leftButton.isPressed)
                {
                    if (mouse.leftButton.wasPressedThisFrame)
                        leftPressTime = Time.unscaledTime;
                    float delayMs = SettingsStore.Current != null && SettingsStore.Current.Controls != null
                        ? SettingsStore.Current.Controls.CursorHoldDelayMs
                        : 150;
                    delayMs = Mathf.Clamp(delayMs, 0f, 500f);
                    bool holding = (Time.unscaledTime - leftPressTime) * 1000f >= delayMs
                                   || choosingCapture
                                   || pressCardId.HasValue;
                    sprite = holding ? presentation.CursorLeftHold : presentation.CursorLeftClick;
                }
                else
                {
                    sprite = presentation.CursorPointer;
                }
            }

            if (sprite != null)
            {
                cursorImage.sprite = sprite;
                cursorImage.color = Color.white;
            }
            else
            {
                cursorImage.sprite = null;
                if (mouse.middleButton.isPressed) cursorImage.color = Gold;
                else if (mouse.leftButton.isPressed) cursorImage.color = Gold;
                else if (mouse.rightButton.isPressed) cursorImage.color = Red;
                else cursorImage.color = Ivory;
            }

            Guid? hovered = HitTestHandCard(screen);
            if (hovered.HasValue && hovered != lastHoveredCardId && InputGate.AllowsCardPlay(CurrentMode())
                && !IsPlayerCardBlocked(hovered.Value))
            {
                if (sfx != null) sfx.PlayHover();
            }
            lastHoveredCardId = hovered;
        }

        private bool DebugMenuCovers(Vector2 screen)
        {
            return ui != null && ui.FxDebugMenu != null && ui.FxDebugMenu.CoversScreenPoint(screen);
        }

        private Guid? HitTestHandCard(Vector2 screen)
        {
            if (handContent == null || handVisuals.Count == 0 || DebugMenuCovers(screen)) return null;
            float cardSize = CardSpriteGm * GmScale;
            float half = cardSize * 0.5f;
            float marginX = HoverHitMarginXGm * GmScale;
            float marginTop = HoverHitMarginTopGm * GmScale;
            float marginBottom = HoverHitMarginBottomGm * GmScale;
            float hoverLift = -HoverOffsetGm * GmScale; // Unity UI +Y = up

            // Frente = último índice (como depth menor en GM).
            for (int i = handVisuals.Count - 1; i >= 0; i--)
            {
                HandCardVisual visual = handVisuals[i];
                if (visual.Rect == null || !visual.Interactive) continue;
                Vector2 local;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(handContent, screen, null, out local))
                    continue;

                float baseY = visual.BaseY;
                float raisedY = baseY + hoverLift;
                float left = visual.BaseX - half - marginX;
                float right = visual.BaseX + half + marginX;
                float top = Mathf.Max(baseY + half + marginTop, raisedY + half + marginTop);
                float bottom = Mathf.Min(baseY - half - marginBottom, raisedY - half - marginBottom);
                if (local.x >= left && local.x <= right && local.y >= bottom && local.y <= top)
                    return visual.CardId;
            }
            return null;
        }

        private void TickHandHover()
        {
            if (handVisuals.Count == 0) return;
            Mouse mouse = Mouse.current;
            Vector2 screen = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            Guid? hovered = mouse != null ? HitTestHandCard(screen) : null;
            if (pressCardId.HasValue) hovered = pressCardId;

            float hoverLift = -HoverOffsetGm * GmScale;
            float t = 1f - Mathf.Pow(1f - HandMoveLerp, Time.deltaTime * 60f);
            float cardSize = CardSpriteGm * GmScale;
            bool holdPreviewEnabled = SettingsStore.Current.Gameplay.HoldPreview;
            float frameStep = Time.deltaTime * 60f;

            for (int i = 0; i < handVisuals.Count; i++)
            {
                HandCardVisual visual = handVisuals[i];
                if (visual.Rect == null) continue;
                // Durante reparto secuencial, TickDealMotion mueve las cartas liberadas.
                if (dealMotionActive && visual.DealReleased && !visual.DealArrived)
                    continue;
                if (dealMotionActive && !visual.DealReleased)
                    continue;

                bool wantHover = visual.Interactive && !visual.Blocked && hovered.HasValue && hovered.Value == visual.CardId;
                if (wantHover) visual.HoverBuffer = HoverBufferMax;
                else if (visual.HoverBuffer > 0) visual.HoverBuffer--;

                bool hover = visual.HoverBuffer > 0 || (visual.Charging && visual.Interactive);
                float targetY = visual.BaseY + (hover ? hoverLift : 0f);
                float targetScale = visual.Charging ? 1.04f : 1f;
                // GM move_speed 0.2: lerp X/Y del abanico (reacomodo al salir/entrar).
                visual.DisplayX = Mathf.Lerp(visual.DisplayX, visual.BaseX, t);
                visual.DisplayY = Mathf.Lerp(visual.DisplayY, targetY, t);
                visual.DisplayScale = Mathf.Lerp(visual.DisplayScale, targetScale, t);
                visual.Rect.anchoredPosition = new Vector2(visual.DisplayX, visual.DisplayY);
                visual.Rect.localScale = new Vector3(visual.DisplayScale, visual.DisplayScale, 1f);
                visual.Rect.sizeDelta = new Vector2(cardSize, cardSize);
                float targetAngle = visual.InHold ? 0f : visual.Angle;
                float ang = CardMotionMath.StepAngle(visual.Rect.localEulerAngles.z, targetAngle, CardMotionMath.AngleLerpPerFrame, Time.deltaTime);
                visual.Rect.localRotation = Quaternion.Euler(0f, 0f, ang);

                if (visual.InHold)
                    TickHoldSelected(visual, frameStep);
                else
                {
                    // Si salió de hold, apagar flama aunque PreviewActive sea false (bug dos llamas).
                    if (visual.HoldSelectedActive)
                        ClearHoldSelectedVisual(visual);
                    TickHoldPreview(visual, hover && !visual.Charging, holdPreviewEnabled, frameStep);
                }
            }
        }

        private void TickHoldSelected(HandCardVisual visual, float frameStep)
        {
            // GM es_hold: spr_card_hold_cartaelegida loop a 8 fps detrás de la cara a color normal.
            Sprite[] frames = presentation != null ? presentation.HoldSelectedFrames : null;
            if (frames == null || frames.Length == 0 || visual.GlowImage == null)
            {
                SetHoldPreviewVisible(visual, false, false);
                return;
            }

            visual.SelectedAnimFrame += HoldSelectedAnimSpeed * frameStep;
            if (visual.SelectedAnimFrame >= frames.Length)
                visual.SelectedAnimFrame %= frames.Length;

            int frameIndex = Mathf.Clamp(Mathf.FloorToInt(visual.SelectedAnimFrame), 0, frames.Length - 1);
            SetHoldPreviewVisible(visual, true, false);
            visual.HoldSelectedActive = true;
            ConfigureHoldOverlayRect(visual.GlowRect, HoldSelectedPivot);
            visual.GlowImage.sprite = frames[frameIndex];
            visual.GlowImage.preserveAspect = false;
            visual.GlowImage.color = visual.HoldGlowColor;

            if (visual.ShadowImage != null)
            {
                visual.ShadowImage.sprite = frames[frameIndex];
                visual.ShadowImage.preserveAspect = false;
                visual.ShadowImage.color = Color.black;
                visual.ShadowRect.pivot = HoldSelectedPivot;
                visual.ShadowRect.sizeDelta = HoldGlowSize;
                visual.ShadowRect.anchoredPosition = HandShadowOffset;
            }

            // Cara a color pleno (sin gris ni badge HOLD).
            if (visual.Image != null)
            {
                Color c = visual.Image.color;
                visual.Image.color = new Color(c.r, c.g, c.b, 1f);
            }
        }

        private void ClearHoldSelectedVisual(HandCardVisual visual)
        {
            if (visual == null) return;
            visual.HoldSelectedActive = false;
            visual.SelectedAnimFrame = 0f;
            SetHoldPreviewVisible(visual, false, false);
            if (visual.ShadowImage != null && visual.Image != null)
            {
                visual.ShadowImage.sprite = visual.Image.sprite;
                visual.ShadowImage.preserveAspect = true;
                visual.ShadowImage.color = Color.black;
                if (visual.ShadowRect != null)
                {
                    float cardSize = CardSpriteGm * GmScale;
                    visual.ShadowRect.pivot = new Vector2(0.5f, 0.5f);
                    visual.ShadowRect.sizeDelta = new Vector2(cardSize, cardSize);
                    visual.ShadowRect.anchoredPosition = HandShadowOffset;
                }
            }
        }

        private void TickHoldPreview(HandCardVisual visual, bool hover, bool enabled, float frameStep)
        {
            visual.SelectedAnimFrame = 0f;
            // GM: hover + !es_hold + hold_preview setting → mostrar_hold_preview.
            bool wantPreview = enabled && hover && visual.Interactive && !visual.InHold && !visual.Charging
                               && presentation != null
                               && presentation.HoldPreviewFrames != null
                               && presentation.HoldPreviewFrames.Length > 0;

            if (!wantPreview)
            {
                if (visual.PreviewActive || visual.FrontVisible)
                    SetHoldPreviewVisible(visual, false, false);
                visual.PreviewActive = false;
                visual.PreviewFrame = 0f;
                visual.PreviewLooping = false;
                visual.FrontVisible = false;
                visual.FrontShakeTimer = 0f;
                return;
            }

            if (!visual.PreviewActive)
            {
                visual.PreviewActive = true;
                visual.PreviewFrame = 0f;
                visual.PreviewLooping = false;
                visual.FrontVisible = false;
                visual.FrontShakeTimer = 0f;
            }

            int frameCount = presentation.HoldPreviewFrames.Length;
            int loopStart = Mathf.Clamp(HoldPreviewLoopStart, 0, frameCount - 1);
            if (!visual.PreviewLooping)
            {
                visual.PreviewFrame += HoldPreviewSpeed * frameStep;
                if (visual.PreviewFrame >= frameCount)
                {
                    visual.PreviewFrame = loopStart;
                    visual.PreviewLooping = true;
                }
            }
            else
            {
                visual.PreviewFrame += HoldPreviewLoopSpeed * frameStep;
                if (visual.PreviewFrame >= frameCount)
                {
                    float span = Mathf.Max(1, frameCount - loopStart);
                    visual.PreviewFrame = loopStart + ((visual.PreviewFrame - loopStart) % span);
                }
            }

            int frameIndex = Mathf.Clamp(Mathf.FloorToInt(visual.PreviewFrame), 0, frameCount - 1);
            bool frontOn = visual.PreviewLooping || frameIndex >= loopStart;
            if (frontOn && !visual.FrontVisible)
            {
                visual.FrontVisible = true;
                visual.FrontShakeTimer = 0f;
            }

            if (visual.FrontVisible && visual.FrontShakeTimer < HoldPreviewShakeDuration)
                visual.FrontShakeTimer += Time.deltaTime;

            // GM hold_preview_available = puede_hacer_hold (no capturas múltiples).
            bool holdAvailable = simulation != null && simulation.CanPlaceHold(SeatId.Player, visual.CardId);
            SetHoldPreviewVisible(visual, true, frontOn);
            if (visual.GlowImage != null)
            {
                ConfigureHoldOverlayRect(visual.GlowRect, HoldSpritePivot);
                visual.GlowImage.sprite = presentation.HoldPreviewFrames[frameIndex];
                visual.GlowImage.preserveAspect = false;
            }
            if (visual.FrontImage != null)
            {
                ConfigureHoldOverlayRect(visual.FrontRect, HoldSpritePivot);
                visual.FrontImage.sprite = holdAvailable
                    ? presentation.HoldPreviewFront
                    : (presentation.HoldPreviewFrontUnavailable != null
                        ? presentation.HoldPreviewFrontUnavailable
                        : presentation.HoldPreviewFront);
            }

            float shakeMix = visual.FrontVisible
                ? 1f - Mathf.Clamp01(visual.FrontShakeTimer / HoldPreviewShakeDuration)
                : 0f;
            float shakeAmt = HoldPreviewShakeAmountGm * GmScale * shakeMix;
            float phase = visual.FrontShakeTimer * 60f;
            float shakeX = Mathf.Sin(phase * 1.7f) * shakeAmt;
            float shakeY = Mathf.Cos(phase * 2.3f) * shakeAmt * 0.42f;
            if (visual.FrontRect != null)
                visual.FrontRect.anchoredPosition = new Vector2(shakeX, shakeY);

            // Sombra: con preview usa el frame del glow (GM); si no, la cara.
            if (visual.ShadowImage != null)
            {
                bool glowOn = visual.GlowImage != null && visual.GlowImage.enabled && visual.GlowImage.sprite != null;
                visual.ShadowImage.sprite = glowOn ? visual.GlowImage.sprite : visual.Image.sprite;
                visual.ShadowImage.preserveAspect = !glowOn;
                visual.ShadowRect.sizeDelta = glowOn ? HoldGlowSize : visual.Rect.sizeDelta;
                visual.ShadowRect.pivot = glowOn ? HoldSpritePivot : new Vector2(0.5f, 0.5f);
                visual.ShadowRect.anchoredPosition = HandShadowOffset;
            }

            if (visual.HoldLabel != null)
                visual.HoldLabel.color = holdAvailable ? Color.black : new Color(0f, 0f, 0f, 0.45f);
        }

        private void SetHoldPreviewVisible(HandCardVisual visual, bool glow, bool front)
        {
            if (visual.GlowImage != null) visual.GlowImage.enabled = glow;
            if (visual.FrontImage != null) visual.FrontImage.enabled = front;
            if (visual.ThrowLabel != null) visual.ThrowLabel.enabled = front;
            if (visual.HoldLabel != null) visual.HoldLabel.enabled = front;
            if (!glow && visual.ShadowImage != null && visual.Image != null)
            {
                visual.ShadowImage.sprite = visual.Image.sprite;
                visual.ShadowRect.pivot = new Vector2(0.5f, 0.5f);
                visual.ShadowRect.sizeDelta = visual.Rect.sizeDelta;
                visual.ShadowRect.anchoredPosition = HandShadowOffset;
            }
        }

        private void BuildHoldPreviewOverlays(HandCardVisual visual)
        {
            // Reparent: Shadow → Glow → Face → Front(+labels).
            // Ancla al CENTRO de la carta (0.5,0.5); pivote del hold = origen GM.
            GameObject faceGo = new GameObject("Face", typeof(RectTransform), typeof(Image));
            faceGo.transform.SetParent(visual.Rect, false);
            RectTransform faceRect = faceGo.GetComponent<RectTransform>();
            Stretch(faceRect);
            Image faceImage = faceGo.GetComponent<Image>();
            faceImage.sprite = visual.Image.sprite;
            faceImage.color = visual.Image.color;
            faceImage.preserveAspect = true;
            faceImage.raycastTarget = true;

            CardHandTag tag = visual.Rect.GetComponent<CardHandTag>();
            if (tag != null)
            {
                CardHandTag faceTag = faceGo.AddComponent<CardHandTag>();
                faceTag.CardId = tag.CardId;
                Destroy(tag);
            }
            Image rootImage = visual.Image;
            rootImage.sprite = null;
            rootImage.color = new Color(0, 0, 0, 0);
            rootImage.raycastTarget = false;
            visual.Image = faceImage;

            GameObject shadowGo = new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            shadowGo.transform.SetParent(visual.Rect, false);
            visual.ShadowRect = shadowGo.GetComponent<RectTransform>();
            visual.ShadowRect.anchorMin = visual.ShadowRect.anchorMax = new Vector2(0.5f, 0.5f);
            visual.ShadowRect.pivot = new Vector2(0.5f, 0.5f);
            visual.ShadowRect.sizeDelta = visual.Rect.sizeDelta;
            visual.ShadowRect.anchoredPosition = HandShadowOffset;
            visual.ShadowImage = shadowGo.GetComponent<Image>();
            visual.ShadowImage.sprite = faceImage.sprite;
            visual.ShadowImage.color = Color.black;
            visual.ShadowImage.preserveAspect = true;
            visual.ShadowImage.raycastTarget = false;

            GameObject glowGo = new GameObject("HoldGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(visual.Rect, false);
            visual.GlowRect = ConfigureHoldOverlayRect(glowGo.GetComponent<RectTransform>(), HoldSpritePivot);
            visual.GlowImage = glowGo.GetComponent<Image>();
            visual.GlowImage.preserveAspect = false;
            visual.GlowImage.raycastTarget = false;
            visual.GlowImage.enabled = false;

            GameObject frontGo = new GameObject("HoldFront", typeof(RectTransform), typeof(Image));
            frontGo.transform.SetParent(visual.Rect, false);
            visual.FrontRect = ConfigureHoldOverlayRect(frontGo.GetComponent<RectTransform>(), HoldSpritePivot);
            visual.FrontImage = frontGo.GetComponent<Image>();
            visual.FrontImage.preserveAspect = false;
            visual.FrontImage.raycastTarget = false;
            visual.FrontImage.enabled = false;

            // Textos hijos del front: mismos locales GM respecto al origen del sprite.
            visual.ThrowLabel = CreateHoldBannerLabel(visual.FrontRect, "ThrowLabel",
                I18nStub.T("hold.preview.throw"),
                new Vector2(118f * GmScale, 502f * GmScale),
                new Vector2(296f * GmScale, 104f * GmScale),
                52f);
            visual.ThrowRect = visual.ThrowLabel.rectTransform;
            visual.ThrowLabel.enabled = false;

            visual.HoldLabel = CreateHoldBannerLabel(visual.FrontRect, "HoldLabel",
                I18nStub.T("hold.preview.hold"),
                new Vector2(292f * GmScale, 334f * GmScale),
                new Vector2(470f * GmScale, 100f * GmScale),
                22f);
            visual.HoldRect = visual.HoldLabel.rectTransform;
            visual.HoldLabel.enabled = false;

            shadowGo.transform.SetSiblingIndex(0);
            glowGo.transform.SetSiblingIndex(1);
            faceGo.transform.SetSiblingIndex(2);
            frontGo.transform.SetSiblingIndex(3);
        }

        private RectTransform ConfigureHoldOverlayRect(RectTransform rect, Vector2 pivot)
        {
            // Ancla al centro de la carta; pivote = origen GM del sprite de hold.
            if (rect == null) return null;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = pivot;
            rect.sizeDelta = HoldGlowSize;
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        private Text CreateHoldBannerLabel(RectTransform parent, string name, string value,
            Vector2 localPos, Vector2 boxSize, float angleDeg)
        {
            // Ancla en el pivote del front (= origen GM); el texto rota con el banner.
            // GM drawHoldPreviewFrontLabel: escala para caber en caja local ×1.15 (clamp 0.22–1.65).
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = HoldSpritePivot;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = boxSize;
            rect.anchoredPosition = localPos;
            rect.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            Text text = go.AddComponent<Text>();
            text.font = uiFont;
            // GM MENU_UI_FONT_PX=38; best-fit hasta caja×1.65 como drawHoldPreviewFrontLabel.
            text.fontSize = 76;
            text.fontStyle = FontStyle.Normal;
            text.color = Color.black;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = value;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 8;
            text.resizeTextMaxSize = Mathf.RoundToInt(Mathf.Max(boxSize.y * 1.65f, 48f));
            return text;
        }

        private void RefreshUI()
        {
            if (simulation == null || hpUsLabel == null) return;
            MatchState state = simulation.State;

            RefreshHpLabels();
            if (feedbackLabel != null) feedbackLabel.text = FeedbackWithTableCue();
            if (pauseOverlay != null) pauseOverlay.SetActive(paused);
            if (historyPanelRoot != null)
                historyPanelRoot.SetActive(SettingsStore.Current.Gameplay.ShowMatchHistory);
            if (historyToggleLabel != null)
                historyToggleLabel.text = HistoryToggleCaption();

            RefreshHistory();
            RefreshSeats();
            RefreshPiles();
            RefreshCartonPowerBars();
            RefreshTable();
            RefreshHand(CurrentMode());
            RefreshItemSlotUseVisuals();
            SyncAmuletEquipment();
            RefreshAmuletSlots();
            RefreshHandReveal();
            RefreshPoisonStatus();
        }

        private void RefreshPoisonStatus()
        {
            RefreshOnePoisonStatus(
                ui != null ? ui.PoisonStatusUs : null,
                ui != null ? ui.PoisonStatusUsLabel : null,
                TeamId.Us);
            RefreshOnePoisonStatus(
                ui != null ? ui.PoisonStatusThem : null,
                ui != null ? ui.PoisonStatusThemLabel : null,
                TeamId.Them);
            RefreshPoisonPortraitFilters();
        }

        /// <summary>El filtro sigue al Poison actual: se va con la limpia, la Colada o el fin de ronda.</summary>
        private void RefreshPoisonPortraitFilters()
        {
            if (ui == null) return;
            bool us = simulation != null && simulation.Statuses != null
                && simulation.Statuses.Has(TeamId.Us, TeamStatusKind.Poison);
            bool them = simulation != null && simulation.Statuses != null
                && simulation.Statuses.Has(TeamId.Them, TeamStatusKind.Poison);
            if (ui.PoisonFilterPartner != null) ui.PoisonFilterPartner.SetShown(us);
            if (ui.PoisonFilterRivalA != null) ui.PoisonFilterRivalA.SetShown(them);
            if (ui.PoisonFilterRivalB != null) ui.PoisonFilterRivalB.SetShown(them);
        }

        private void RefreshOnePoisonStatus(RectTransform root, Text label, TeamId team)
        {
            if (root == null) return;
            int amount = 0;
            int damage = 0;
            if (simulation != null && simulation.Statuses != null)
            {
                // Mientras se ve la ronda que terminó, su veneno sigue en pantalla.
                bool endedRound = endedRoundTable != null;
                amount = endedRound ? simulation.Statuses.PoisonAmountBeforeRoundEnd(team) : simulation.Statuses.PoisonAmount(team);
                damage = endedRound ? simulation.Statuses.PoisonDamageBeforeRoundEnd(team) : simulation.Statuses.PoisonDamagePerTurn(team);
            }
            bool poisoned = amount > 0;
            root.gameObject.SetActive(poisoned);
            if (!poisoned || label == null) return;
            label.text = amount > 1
                ? "VENENO x" + amount + "  −" + damage
                : "VENENO  −" + damage;
        }

        private void SyncAmuletEquipment()
        {
            if (simulation == null || simulation.Amulets == null) return;
            simulation.Amulets.SetPartnerCaidaDouble(
                TeamId.Us,
                playerTeam != null && playerTeam.HasPassiveEffect(ItemEffectKind.PartnerCaidaDouble));
            simulation.Amulets.SetPartnerCaidaDouble(
                TeamId.Them,
                rivalTeam != null && rivalTeam.HasPassiveEffect(ItemEffectKind.PartnerCaidaDouble));
            simulation.Amulets.SetEvenCaidaRankBase(
                TeamId.Us,
                playerTeam != null && playerTeam.HasPassiveEffect(ItemEffectKind.EvenCaidaRankBase));
            simulation.Amulets.SetEvenCaidaRankBase(
                TeamId.Them,
                rivalTeam != null && rivalTeam.HasPassiveEffect(ItemEffectKind.EvenCaidaRankBase));
            simulation.Amulets.SetCaptureThreeHeal(
                TeamId.Us,
                playerTeam != null && playerTeam.HasPassiveEffect(ItemEffectKind.CaptureThreeHeal));
            simulation.Amulets.SetCaptureThreeHeal(
                TeamId.Them,
                rivalTeam != null && rivalTeam.HasPassiveEffect(ItemEffectKind.CaptureThreeHeal));
            simulation.Amulets.SetFirstHandRankBias(
                TeamId.Us,
                playerTeam != null && playerTeam.HasPassiveEffect(ItemEffectKind.FirstHandRankBias));
            simulation.Amulets.SetFirstHandRankBias(
                TeamId.Them,
                rivalTeam != null && rivalTeam.HasPassiveEffect(ItemEffectKind.FirstHandRankBias));
            simulation.Amulets.SetRankSevenKnockdownBonus(
                TeamId.Us,
                playerTeam != null && playerTeam.HasPassiveEffect(ItemEffectKind.RankSevenKnockdownBonus));
            simulation.Amulets.SetRankSevenKnockdownBonus(
                TeamId.Them,
                rivalTeam != null && rivalTeam.HasPassiveEffect(ItemEffectKind.RankSevenKnockdownBonus));
            simulation.Amulets.SetFirstIncomingKnockdownBlock(
                TeamId.Us,
                playerTeam != null && playerTeam.HasPassiveEffect(ItemEffectKind.FirstIncomingKnockdownBlock));
            simulation.Amulets.SetFirstIncomingKnockdownBlock(
                TeamId.Them,
                rivalTeam != null && rivalTeam.HasPassiveEffect(ItemEffectKind.FirstIncomingKnockdownBlock));
            simulation.Amulets.SetPartnerRankEcho(
                TeamId.Us,
                playerTeam != null && playerTeam.HasPassiveEffect(ItemEffectKind.PartnerRankEcho));
            simulation.Amulets.SetPartnerRankEcho(
                TeamId.Them,
                rivalTeam != null && rivalTeam.HasPassiveEffect(ItemEffectKind.PartnerRankEcho));
            simulation.Amulets.SetItemSpreadToPartner(
                TeamId.Us,
                playerTeam != null && playerTeam.HasPassiveEffect(ItemEffectKind.ItemSpreadToPartner));
            simulation.Amulets.SetItemSpreadToPartner(
                TeamId.Them,
                rivalTeam != null && rivalTeam.HasPassiveEffect(ItemEffectKind.ItemSpreadToPartner));
        }

        private void RefreshAmuletSlots()
        {
            if (ui == null) return;
            RefreshAmuletSlotRow(ui.AmuletSlots, playerTeam, rivalSide: false);
            RefreshAmuletSlotRow(ui.RivalAmuletSlots, rivalTeam, rivalSide: true);
        }

        private static void RefreshAmuletSlotRow(AmuletSlotView[] slots, TeamDefinition team, bool rivalSide)
        {
            if (slots == null) return;
            int count = team != null ? team.ResolvedAmuletSlotCount : 5;
            for (int i = 0; i < slots.Length; i++)
            {
                AmuletSlotView slot = slots[i];
                if (slot == null) continue;
                slot.OwnerTeam = team;
                slot.RivalSide = rivalSide;
                slot.SlotIndex = i;
                bool shown = i < count;
                if (slot.gameObject.activeSelf != shown)
                    slot.gameObject.SetActive(shown);
                if (shown)
                    slot.RefreshFromTeam();
            }
        }

        private void ApplyChosenDeck()
        {
            string deckId = DeckSelectionState.ConfirmedDeckId();
            DeckDefinition chosen = DeckSelectionState.ConfirmedDeck();
            if (chosen != null && chosen.Faces != null)
                art = chosen.Faces;
            else if (deckArt != null)
                art = deckArt.ResolveFaces(string.IsNullOrEmpty(deckId) ? deckArt.ActiveDeckId : deckId, art);

            if (simulation == null || simulation.State == null) return;
            if (!string.IsNullOrEmpty(deckId))
                simulation.State.ActiveDeckId = deckId;
        }

        private Sprite ResolveActiveCardBack()
        {
            DeckDefinition chosen = DeckSelectionState.ConfirmedDeck();
            if (chosen != null && chosen.CardBack != null)
                return chosen.CardBack;

            string deckId = DeckSelectionState.ConfirmedDeckId();
            if (string.IsNullOrEmpty(deckId))
                deckId = art != null ? art.DeckId : "aurora";
            if (deckArt != null)
            {
                string catalogId = string.IsNullOrEmpty(DeckSelectionState.ConfirmedDeckId())
                    ? deckArt.ActiveDeckId
                    : deckId;
                Sprite fromCatalog = deckArt.ResolveBack(catalogId, null);
                if (fromCatalog != null) return fromCatalog;
                fromCatalog = deckArt.ResolveBack(deckId, null);
                if (fromCatalog != null) return fromCatalog;
            }
            return art != null ? art.GetBack() : null;
        }

        private void ConfigurePiles()
        {
            Sprite back = activeCardBack;
            Sprite frameUs = presentation != null ? presentation.CartonPlayer : null;
            Sprite frameThem = presentation != null ? presentation.CartonCpu : null;
            if (pileUs != null) pileUs.Configure(layout, back, frameUs, true);
            if (pileThem != null) pileThem.Configure(layout, back, frameThem, false);
        }

        private void RefreshPiles()
        {
            if (simulation == null) return;
            int us = simulation.State.GetCarton(TeamId.Us).Count;
            int them = simulation.State.GetCarton(TeamId.Them).Count;
            if (pileUs != null) pileUs.SetCount(us);
            if (pileThem != null) pileThem.SetCount(them);
        }

        private void RefreshCartonPowerBars()
        {
            if (simulation == null) return;
            int us = simulation.State.GetCarton(TeamId.Us).Count;
            int them = simulation.State.GetCarton(TeamId.Them).Count;
            if (cartonPowerBarUs != null)
            {
                cartonPowerBarUs.FillFromRight = false;
                cartonPowerBarUs.Apply(
                    us, cartonPowerMaxCards, cartonPowerMinCardsToUse,
                    cartonPowerBarBackgroundColor, cartonPowerBarFillColor, cartonPowerBarReadyColor);
            }
            if (cartonPowerBarThem != null)
            {
                cartonPowerBarThem.FillFromRight = true;
                cartonPowerBarThem.Apply(
                    them, cartonPowerMaxCards, cartonPowerMinCardsToUse,
                    cartonPowerBarBackgroundColor, cartonPowerBarFillColor, cartonPowerBarReadyColor);
            }
        }

        private void OnHistoryTogglePressed()
        {
            SettingsStore.Current.Gameplay.ShowMatchHistory = !SettingsStore.Current.Gameplay.ShowMatchHistory;
            SettingsStore.Save();
            if (sfx != null) sfx.PlayClick();
            RefreshUI();
        }

        private static string HistoryToggleCaption()
        {
            return SettingsStore.Current.Gameplay.ShowMatchHistory
                ? I18nStub.T("gameplay.debugPanel.on")
                : I18nStub.T("gameplay.debugPanel.off");
        }

        private void RefreshHistory()
        {
            if (historyLabel == null) return;
            if (!SettingsStore.Current.Gameplay.ShowMatchHistory) return;
            int start = Math.Max(0, history.Count - 14);
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = start; i < history.Count; i++)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append("· ").Append(history[i]);
            }
            historyLabel.text = sb.Length == 0 ? "—" : sb.ToString();
        }

        private void ApplyConfiguredCast()
        {
            if (simulation == null) return;
            SeatId testSeat;
            CharacterDefinition testCharacter;
            ReadTestSeatOverride(out testSeat, out testCharacter);
            MatchCastResolver.ApplyToSimulation(
                simulation, playerTeam, rivalTeam, testSeat, testCharacter);
        }

        private void ReadTestSeatOverride(out SeatId testSeat, out CharacterDefinition testCharacter)
        {
            // Default alineado al retrato arriba-derecha (Seat RivalA).
            testSeat = SeatId.RivalA;
            testCharacter = null;
            if (layout == null) return;
            testSeat = layout.TestSeat;
            testCharacter = layout.TestSeatCharacter;
        }

        private CharacterDefinition CharacterForSeat(SeatId seat)
        {
            SeatId testSeat;
            CharacterDefinition testCharacter;
            ReadTestSeatOverride(out testSeat, out testCharacter);
            return MatchCastResolver.CharacterForSeat(
                playerTeam, rivalTeam, seat, testSeat, testCharacter);
        }

        private void RefreshSeats()
        {
            MatchState state = simulation.State;
            bool awaiting = state.Phase == MatchPhase.AwaitingPlay;
            bool canAct = awaiting && !resolving && turnPauseTimer <= 0f;
            for (int i = 0; i < state.Seats.Length; i++)
            {
                SeatState seat = state.Seats[i];
                SeatWidgets widget = seats[i];
                if (widget == null || widget.Portrait == null) continue;

                bool hold = seat.Hold.Card != null;
                CharacterDefinition character = CharacterForSeat(seat.Id);
                bool usesMaster = CharacterArtResolve.UsesMasterArtPipeline(character);
                bool hasArt = character != null && SeatPortraitResolveMath.HasAnyCharacterArt(
                    character.MasterArt != null,
                    character.HoldArt != null,
                    character.Portrait != null,
                    character.PortraitHold != null);
                SeatPortraitArtSource artSource = SeatPortraitResolveMath.Choose(
                    character != null,
                    usesMaster && widget.PortraitMask != null,
                    hasArt,
                    presentation != null);

                if (artSource == SeatPortraitArtSource.MasterMask)
                {
                    // Pipeline máscara + MasterArt / HoldArt. Sin framing → ArtFraming.Default.
                    // Chrome del asiento se deja del prefab (no pisar frame de equipo).
                    // Them (RivalA/B) → PortraitRival; Us → Portrait.
                    CharacterArtSituation portraitSit =
                        MatchCastMath.PortraitSituationForSeat(seat.Id);
                    widget.PortraitMask.Apply(character, hold, portraitSit, 0);
                    if (MatchCastMath.CharacterDefinitionMayReplaceSeatChrome())
                        ApplyCharacterSeatChrome(widget, character);
                }
                else if (artSource == SeatPortraitArtSource.LegacyPortrait)
                {
                    Sprite portrait = character.ResolveArt(CharacterArtSituation.Portrait, hold, 0);
                    ApplyLegacySeatPortraitImage(widget.Portrait, portrait);
                    if (widget.PortraitMask != null)
                        widget.PortraitMask.Apply(null, false);
                    if (MatchCastMath.CharacterDefinitionMayReplaceSeatChrome())
                        ApplyCharacterSeatChrome(widget, character);
                }
                else if (artSource == SeatPortraitArtSource.PresentationLibrary)
                {
                    // Asiento vacío: sin Panel legacy → clear (máscara/MasterArt cubren el cast).
                    ClearSeatPortraitVisual(widget);
                }
                else
                {
                    // Personaje del cast sin arte: ocultar, no blanco.
                    ClearSeatPortraitVisual(widget);
                }

                // GM: durante turn_delay el turno visual aún no avanza (siguienteTurno al llegar a 0).
                SeatId hudSeat = TurnPaceMath.HudTurnSeat(
                    TurnPaceMath.InterTurnPauseActive(turnPauseTimer) || newRoundPending,
                    lastPlaySeat,
                    state.CurrentSeat);
                bool isCurrent = awaiting && hudSeat == seat.Id;
                bool simIsCurrent = awaiting && state.CurrentSeat == seat.Id;
                // Luz de turno = tint del retrato (nunca apagar Frame/Light/GameObject del marco).
                bool portraitLit = SeatTurnPresentationMath.PortraitFullyLit(
                    SeatPortraitTintMath.IsPortraitActiveTurn(awaiting, isCurrent),
                    LightOnlyWhenCurrentTurn);
                seatPortraitTarget[i] = SeatPortraitTintMath.TargetMultiplier(portraitLit, PortraitDimFactor);

                // Marco y overlay Light siempre visibles si tienen sprite; flecha solo cuando puede actuar de verdad.
                if (widget.Frame != null)
                    widget.Frame.enabled = SeatTurnPresentationMath.OverlayImageEnabled(widget.Frame.sprite != null);

                if (widget.Light != null)
                    widget.Light.enabled = SeatTurnPresentationMath.OverlayImageEnabled(widget.Light.sprite != null);

                if (widget.Arrow != null)
                    widget.Arrow.enabled = canAct && simIsCurrent && widget.Arrow.sprite != null;

                if (widget.ThinkBubble != null)
                {
                    bool motionBlocked = motionRunning
                        || newRoundPending
                        || deferredCaptureMotion != null
                        || pendingFx.Count > 0
                        || turnPauseTimer > 0f;
                    // Pensar solo tras handoff (GM ia_turno_pensar), no durante turn_delay.
                    bool aiDecide = ThinkDuringAiDecide && aiTimer > 0f && turnPauseTimer <= 0f;
                    bool thinking = SeatTurnPresentationMath.ThinkBubbleVisible(
                        seat.Controller == ControllerKind.Ai,
                        simIsCurrent,
                        false,
                        aiDecide,
                        motionBlocked);
                    widget.ThinkBubble.enabled = thinking && widget.ThinkBubble.sprite != null;
                }

                widget.TurnActive = isCurrent;
                if (widget.Root != null && !widget.RestCached)
                {
                    widget.RestAnchoredPos = widget.Root.anchoredPosition;
                    widget.RestCached = true;
                }
            }
        }

        /// <summary>
        /// Solo si <see cref="MatchCastMath.CharacterDefinitionMayReplaceSeatChrome"/> es true.
        /// En MatchCanvas, RivalAFrame está cableado a "Seat RivalA Back" (chrome del equipo);
        /// pisarlo con CharacterDefinition.Frame (p. ej. frame_ally de Tio) rompe Play vs Scene.
        /// </summary>
        private static void ApplyCharacterSeatChrome(SeatWidgets widget, CharacterDefinition character)
        {
            if (widget == null || character == null) return;
            if (widget.Frame != null && character.Frame != null)
                widget.Frame.sprite = character.Frame;
            if (widget.Light != null && character.FrameLight != null)
                widget.Light.sprite = character.FrameLight;
            if (widget.Arrow != null && character.FrameArrow != null)
                widget.Arrow.sprite = character.FrameArrow;
        }

        /// <summary>Sprite legacy visible; Image sin sprite se oculta (no cuadro blanco).</summary>
        private static void ApplyLegacySeatPortraitImage(Image portrait, Sprite sprite)
        {
            if (portrait == null) return;
            portrait.sprite = sprite;
            bool show = SeatPortraitResolveMath.LegacyPortraitShouldShow(sprite != null);
            portrait.enabled = show;
            if (show)
            {
                Color c = portrait.color;
                if (c.a < 0.01f)
                {
                    c.a = 1f;
                    portrait.color = c;
                }
            }
        }

        private static void ClearSeatPortraitVisual(SeatWidgets widget)
        {
            if (widget == null) return;
            ApplyLegacySeatPortraitImage(widget.Portrait, null);
            if (widget.PortraitMask != null)
                widget.PortraitMask.Apply(null, false);
        }

        private void TickSeatSlides()
        {
            if (!SeatTurnSlideEnabled || seats == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < seats.Length; i++)
            {
                SeatWidgets w = seats[i];
                if (w == null || w.Root == null || !w.RestCached) continue;
                float ox = SeatTurnPresentationMath.OffsetXForSeat(w.Seat, PartnerTurnOffsetX, RivalTurnOffsetX);
                float tx, ty;
                SeatTurnPresentationMath.TargetPosition(
                    w.RestAnchoredPos.x, w.RestAnchoredPos.y, w.TurnActive, ox, out tx, out ty);
                Vector2 cur = w.Root.anchoredPosition;
                float nx = SeatTurnPresentationMath.StepToward(cur.x, tx, SeatTurnMoveLerp, dt);
                float ny = SeatTurnPresentationMath.StepToward(cur.y, ty, SeatTurnMoveLerp, dt);
                w.Root.anchoredPosition = new Vector2(nx, ny);
            }
        }

        private void TickPortraitTints()
        {
            for (int i = 0; i < seats.Length; i++)
            {
                SeatWidgets widget = seats[i];
                if (widget == null) continue;
                float next = SeatPortraitTintMath.StepMultiplier(
                    seatPortraitMul[i], seatPortraitTarget[i], PortraitTintSeconds, Time.deltaTime);
                seatPortraitMul[i] = next;
                float r, g, b;
                SeatPortraitTintMath.ToRgb(next, out r, out g, out b);
                Image target = null;
                if (widget.PortraitMask != null && widget.PortraitMask.ArtImage != null
                    && widget.PortraitMask.ArtImage.enabled)
                    target = widget.PortraitMask.ArtImage;
                else if (widget.Portrait != null)
                    target = widget.Portrait;
                if (target == null) continue;
                Color c = target.color;
                target.color = new Color(r, g, b, c.a);
            }
        }

        private void RefreshTable()
        {
            ClearTableCardVisuals();

            List<Card> cards = ShownTable;
            HashSet<Guid> highlighted = new HashSet<Guid>();
            if (choosingCapture && pressOptions != null && chooseIndex >= 0 && chooseIndex < pressOptions.Count)
            {
                CaptureOption option = pressOptions[chooseIndex];
                for (int i = 0; i < option.TableCards.Count; i++)
                    highlighted.Add(option.TableCards[i].Id);
            }

            float cardSize = CardSpriteGm * GmScale;
            float lift = -TableSelectLiftGm * GmScale;
            bool free = TablePlaceMode == TableCardPlaceMode.FreeInBox;
            Transform freeParent = free && tableGrid != null ? tableGrid : null;

            // Asegurar poses y ordenar por llegada (última encima).
            List<Card> drawOrder = new List<Card>(cards.Count);
            for (int i = 0; i < cards.Count; i++)
            {
                Card card = cards[i];
                GetOrCreateTablePose(card);
                drawOrder.Add(card);
            }
            drawOrder.Sort((a, b) =>
            {
                int oa = tablePoses.ContainsKey(a.Id) ? tablePoses[a.Id].ArrivalOrder : 0;
                int ob = tablePoses.ContainsKey(b.Id) ? tablePoses[b.Id].ArrivalOrder : 0;
                return oa.CompareTo(ob);
            });

            for (int i = 0; i < drawOrder.Count; i++)
            {
                Card card = drawOrder[i];
                if (hiddenFromTable.Contains(card.Id)) continue;

                TableCardVisualPose pose = GetOrCreateTablePose(card);
                bool selected = highlighted.Contains(card.Id);
                float size = cardSize * (selected ? (1f + TableSelectScaleHovered) : 1f);

                Transform parent;
                Vector2 local;
                if (free)
                {
                    if (freeParent == null) continue;
                    parent = freeParent;
                    local = new Vector2(pose.LocalX, pose.LocalY);
                    if (selected) local.y += lift;
                }
                else
                {
                    int slotIndex = card.GridIndex.HasValue ? card.GridIndex.Value : (i % CaptureRules.TableSlotCount);
                    if (slotIndex < 0 || slotIndex >= tableSlots.Length) slotIndex = i % CaptureRules.TableSlotCount;
                    RectTransform slot = tableSlots[slotIndex];
                    if (slot == null) continue;
                    parent = slot;
                    // Slot mode: pose Local* están en px GM; convertir a Unity (Y↑).
                    local = new Vector2(pose.LocalX * GmScale, -pose.LocalY * GmScale);
                    if (selected) local.y += lift;
                }

                GameObject cardGo = SpawnTableCardVisual(parent, card, size);
                RectTransform root = cardGo.GetComponent<RectTransform>();
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
                root.anchoredPosition = local;
                root.localRotation = Quaternion.Euler(0f, 0f, pose.AngleDeg);
                root.sizeDelta = new Vector2(size, size);
                root.SetAsLastSibling();

                ApplyTableCardFace(root, card, size, selected);
                ApplyTableCardFlip(root, card, size, selected);
                ApplyGuarandaTableVisual(root, card.Id);
            }

            PruneTablePoses(cards);
        }

        private void ClearTableCardVisuals()
        {
            tableFlipViews.Clear();
            for (int i = 0; i < tableSlots.Length; i++)
            {
                RectTransform slot = tableSlots[i];
                if (slot == null) continue;
                for (int c = slot.childCount - 1; c >= 0; c--)
                    Destroy(slot.GetChild(c).gameObject);
            }

            if (tableGrid == null) return;
            for (int i = tableGrid.childCount - 1; i >= 0; i--)
            {
                Transform child = tableGrid.GetChild(i);
                if (IsTableSlotTransform(child)) continue;
                Destroy(child.gameObject);
            }
        }

        private bool IsTableSlotTransform(Transform t)
        {
            if (t == null || tableSlots == null) return false;
            for (int i = 0; i < tableSlots.Length; i++)
                if (tableSlots[i] == t) return true;
            return false;
        }

        private GameObject SpawnTableCardVisual(Transform parent, Card card, float size)
        {
            GameObject cardGo;
            if (tableCardPrefab != null)
            {
                cardGo = Instantiate(tableCardPrefab, parent);
                cardGo.name = "Table card " + card.Id;
            }
            else
            {
                cardGo = new GameObject("Table card " + card.Id, typeof(RectTransform));
                cardGo.transform.SetParent(parent, false);
                RectTransform fallbackRoot = cardGo.GetComponent<RectTransform>();
                fallbackRoot.anchorMin = fallbackRoot.anchorMax = fallbackRoot.pivot = new Vector2(0.5f, 0.5f);
                CreateRect(fallbackRoot, "Shadow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), TableShadowOffset, new Vector2(size, size))
                    .gameObject.AddComponent<Image>();
                CreateRect(fallbackRoot, "Face", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size))
                    .gameObject.AddComponent<Image>();
            }
            return cardGo;
        }

        private void ApplyTableCardFace(RectTransform root, Card card, float size, bool selected)
        {
            Sprite faceSprite = art != null ? art.GetFace(card) : null;
            Transform shadowT = TwoFaceCardVisual.FindPart(root, "Shadow");
            Transform faceT = TwoFaceCardVisual.FindPart(root, "Face");
            Image shadowImg = shadowT != null ? shadowT.GetComponent<Image>() : null;
            Image image = faceT != null ? faceT.GetComponent<Image>() : null;
            if (shadowImg != null)
            {
                shadowImg.sprite = faceSprite;
                shadowImg.color = Color.black;
                shadowImg.preserveAspect = true;
                shadowImg.raycastTarget = false;
                RectTransform shadowRect = shadowImg.rectTransform;
                shadowRect.sizeDelta = new Vector2(size, size);
                shadowRect.anchoredPosition = TableShadowOffset;
            }
            if (image != null)
            {
                image.sprite = faceSprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                if (image.sprite == null) image.color = Ivory;
                image.rectTransform.sizeDelta = new Vector2(size, size);
                if (selected)
                {
                    Outline outline = image.gameObject.AddComponent<Outline>();
                    outline.effectColor = pressOptions[chooseIndex].IsKnockdown ? Red : Gold;
                    outline.effectDistance = new Vector2(4, 4);
                }
            }
        }

        private TableCardVisualPose GetOrCreateTablePose(Card card)
        {
            TableCardVisualPose existing;
            if (tablePoses.TryGetValue(card.Id, out existing))
                return existing;

            tableArrivalCounter++;
            int arrival = tableArrivalCounter;
            TableCardVisualPose created;
            if (TablePlaceMode == TableCardPlaceMode.FreeInBox)
                created = CreateFreeTablePose(card.Id, arrival);
            else
            {
                float offset = TableJitterOffsetGm;
                created = tableJitterRng.NextSlotJitter(offset, TablePlaceAngleDeg, TableJitterEnabled, arrival);
            }
            tablePoses[card.Id] = created;
            return created;
        }

        private TableCardVisualPose CreateFreeTablePose(Guid selfId, int arrival)
        {
            float cardSize = CardSpriteGm * GmScale;
            float boxW;
            float boxH;
            if (tableGrid != null)
            {
                boxW = tableGrid.rect.width;
                boxH = tableGrid.rect.height;
            }
            else
            {
                float spacing = MesaSpacingGm * GmScale;
                float grid = spacing * 2f + cardSize;
                boxW = grid;
                boxH = grid;
            }

            float halfW;
            float halfH;
            TableCardJitterRng.UsableHalfExtents(boxW, boxH, cardSize, TablePlaceMarginGm * GmScale, out halfW, out halfH);

            List<TableCardVisualPose> occupied = new List<TableCardVisualPose>();
            foreach (KeyValuePair<Guid, TableCardVisualPose> kv in tablePoses)
            {
                if (kv.Key == selfId) continue;
                occupied.Add(kv.Value);
            }

            return tableJitterRng.ChooseFreeInBox(
                halfW, halfH, TablePlaceAngleDeg, TablePlaceAttempts, occupied, arrival, TableJitterEnabled,
                cardSize, TableMaxOverlapFraction);
        }

        private Vector2 TableCardCanvas(Guid cardId, int gridIndex)
        {
            TableCardVisualPose pose;
            if (!tablePoses.TryGetValue(cardId, out pose))
            {
                // Fallback: crear sin Card (solo id) vía stub — no debería pasar en vuelo normal.
                pose = TableCardVisualPose.Zero;
            }

            if (TablePlaceMode == TableCardPlaceMode.FreeInBox)
            {
                if (tableGrid == null) return TableSlotCanvas(gridIndex);
                Vector3 world = tableGrid.TransformPoint(new Vector3(pose.LocalX, pose.LocalY, 0f));
                return (Vector2)canvasRoot.InverseTransformPoint(world);
            }

            Vector2 slot = TableSlotCanvas(gridIndex);
            return slot + new Vector2(pose.LocalX * GmScale, -pose.LocalY * GmScale);
        }

        private void PruneTablePoses(List<Card> tableCards)
        {
            if (tablePoses.Count == 0) return;
            HashSet<Guid> live = new HashSet<Guid>();
            if (tableCards != null)
            {
                for (int i = 0; i < tableCards.Count; i++)
                    live.Add(tableCards[i].Id);
            }
            List<Guid> remove = null;
            foreach (KeyValuePair<Guid, TableCardVisualPose> kv in tablePoses)
            {
                if (live.Contains(kv.Key)) continue;
                if (remove == null) remove = new List<Guid>();
                remove.Add(kv.Key);
            }
            if (remove == null) return;
            for (int i = 0; i < remove.Count; i++)
                tablePoses.Remove(remove[i]);
        }

        /// <summary>Inyecta semilla determinista (EditMode / replay). Limpia poses cacheadas.</summary>
        /// <summary>DEBUG: Partner/Rivales intentan HOLD siempre que la regla lo permita.</summary>
        public void SetAiAlwaysHold(bool enabled)
        {
            aiAlwaysHold = enabled;
            if (layout != null)
                layout.AiAlwaysHold = enabled;
        }

        public bool AiAlwaysHoldEnabled
        {
            get { return aiAlwaysHold; }
        }

        public void SetTableJitterSeed(int seed)
        {
            TableJitterSeed = seed;
            tableJitterRng = new TableCardJitterRng(seed);
            tablePoses.Clear();
            tableArrivalCounter = 0;
        }

        private void RefreshHand(MatchInputMode mode)
        {
            MatchState state = simulation.State;
            SeatState player = state.GetSeat(SeatId.Player);
            bool interactive = InputGate.AllowsCardPlay(mode);
            System.Text.StringBuilder fp = new System.Text.StringBuilder();
            fp.Append(interactive ? '1' : '0').Append('|');
            fp.Append(pressCardId.HasValue ? pressCardId.Value.ToString() : "-").Append('|');
            for (int i = 0; i < player.Hand.Count; i++)
            {
                Card c = player.Hand[i];
                fp.Append(c.Id).Append(':').Append(c.InHold ? 'H' : 'N').Append(c.HoldReady ? 'R' : '_')
                    .Append(IsPlayerCardBlocked(c.Id) ? 'B' : '_').Append(';');
            }
            string nextFp = fp.ToString();
            if (nextFp == handFingerprint && handVisuals.Count == player.Hand.Count
                && TrySyncHandVisualsByCardId(player, interactive))
                return;

            // Preservar poses para lerp de reacomodo (GM move_speed 0.2).
            preservedHandPos.Clear();
            preservedHandAngle.Clear();
            for (int i = 0; i < handVisuals.Count; i++)
            {
                HandCardVisual old = handVisuals[i];
                if (old.Rect == null) continue;
                preservedHandPos[old.CardId] = new Vector2(old.DisplayX, old.DisplayY);
                preservedHandAngle[old.CardId] = old.Rect.localEulerAngles.z;
            }

            handFingerprint = nextFp;
            ClearHandCards();
            handVisuals.Clear();

            int count = player.Hand.Count;
            if (count == 0 || newRoundPending) return;

            // GM mostrarManoJugador: cartas normales en abanico; en_hold separada a la derecha con llama.
            float cardSize = CardSpriteGm * GmScale;
            float spacing = HandSpacingGm * GmScale;
            float inactiveDrop = InactiveHandOffsetGm * GmScale;

            List<Card> normals = new List<Card>();
            Card holdCard = null;
            for (int i = 0; i < count; i++)
            {
                Card c = player.Hand[i];
                if (hiddenFromHand.Contains(c.Id)) continue;
                if (c.InHold) holdCard = c;
                else normals.Add(c);
            }

            int normalCount = normals.Count;
            for (int i = 0; i < normalCount; i++)
            {
                Card card = normals[i];
                float offset = i - (normalCount - 1) * 0.5f;
                float x = offset * spacing;
                float y = Mathf.Abs(offset) * (20f * GmScale) + (interactive ? 0f : -inactiveDrop);
                float angle = -offset * 2f;
                handVisuals.Add(CreateHandCardVisual(card, x, y, angle, cardSize, interactive, false));
            }

            if (holdCard != null)
            {
                Vector2 slot = CardMotionMath.HoldSlotLocal(normalCount, spacing, HoldSlotLiftGm * GmScale, HoldSlotOffsetExtra);
                float holdY = slot.y + (interactive ? 0f : -inactiveDrop);
                handVisuals.Add(CreateHandCardVisual(holdCard, slot.x, holdY, 0f, cardSize, interactive, true));
            }
        }

        /// <summary>
        /// Fast-path: empareja por CardId (el abanico no sigue el orden de Hand).
        /// Evita que otra carta herede InHold por índice y deje dos llamas.
        /// </summary>
        private bool TrySyncHandVisualsByCardId(SeatState player, bool interactive)
        {
            if (player == null || handVisuals.Count != player.Hand.Count) return false;

            Guid[] visualIds = new Guid[handVisuals.Count];
            bool[] visualHold = new bool[handVisuals.Count];
            Guid[] handIds = new Guid[player.Hand.Count];
            bool[] handHold = new bool[player.Hand.Count];
            for (int i = 0; i < handVisuals.Count; i++)
                visualIds[i] = handVisuals[i].CardId;
            for (int i = 0; i < player.Hand.Count; i++)
            {
                handIds[i] = player.Hand[i].Id;
                handHold[i] = player.Hand[i].InHold;
            }

            // Todas las cartas de la mano deben existir en visuals (mismo conjunto).
            for (int h = 0; h < handIds.Length; h++)
            {
                bool found = false;
                for (int v = 0; v < visualIds.Length; v++)
                {
                    if (visualIds[v] == handIds[h]) { found = true; break; }
                }
                if (!found) return false;
            }

            int holdFlames = HandHoldVisualMath.ApplyHoldFlagsByCardId(visualIds, visualHold, handIds, handHold);
            if (!HandHoldVisualMath.IsValidHoldFlameCount(holdFlames))
                return false;

            for (int i = 0; i < handVisuals.Count; i++)
            {
                HandCardVisual visual = handVisuals[i];
                Card card = null;
                for (int h = 0; h < player.Hand.Count; h++)
                {
                    if (player.Hand[h].Id == visual.CardId)
                    {
                        card = player.Hand[h];
                        break;
                    }
                }
                if (card == null) return false;

                bool wasHold = visual.InHold;
                visual.Interactive = interactive && !(card.InHold && !card.HoldReady);
                visual.Charging = pressCardId.HasValue && pressCardId.Value == visual.CardId;
                visual.InHold = visualHold[i];
                visual.HoldReady = card.HoldReady;
                if (wasHold && !visual.InHold)
                    ClearHoldSelectedVisual(visual);
                ApplyGuarandaHandVisual(visual);
            }

            return true;
        }

        private HandCardVisual CreateHandCardVisual(Card card, float x, float y, float angle, float cardSize,
            bool handInteractive, bool inHoldSlot)
        {
            bool charging = pressCardId.HasValue && pressCardId.Value == card.Id;
            bool canPlay = handInteractive && !(card.InHold && !card.HoldReady);

            HandCardView view;
            if (handCardPrefab != null)
            {
                GameObject instance = Instantiate(handCardPrefab, handContent);
                instance.name = (inHoldSlot ? "Hold " : "Card ") + card.ShortName;
                view = instance.GetComponent<HandCardView>();
                if (view == null) view = instance.AddComponent<HandCardView>();
            }
            else
            {
                GameObject go = new GameObject((inHoldSlot ? "Hold " : "Card ") + card.ShortName,
                    typeof(RectTransform), typeof(HandCardView));
                go.transform.SetParent(handContent, false);
                view = go.GetComponent<HandCardView>();
                view.Rect = go.GetComponent<RectTransform>();
                BuildHoldPreviewOverlaysFallback(view);
            }

            RectTransform rect = view.Rect != null ? view.Rect : view.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(cardSize, cardSize);
            rect.anchoredPosition = new Vector2(x, y);
            rect.localRotation = Quaternion.Euler(0, 0, angle);
            ApplyGuarandaHandVisual(new HandCardVisual { Rect = rect, CardId = card.Id });

            Image image = view.Face != null ? view.Face : view.GetComponentInChildren<Image>();
            if (image == null) image = view.gameObject.AddComponent<Image>();
            image.sprite = art != null ? art.GetFace(card) : null;
            image.preserveAspect = true;
            image.raycastTarget = true;
            if (image.sprite == null) image.color = Ivory;

            CardHandTag tag = view.Tag != null ? view.Tag : view.GetComponentInChildren<CardHandTag>(true);
            if (tag == null) tag = image.gameObject.AddComponent<CardHandTag>();
            tag.CardId = card.Id;

            if (view.Shadow != null)
            {
                view.Shadow.sprite = image.sprite;
                view.Shadow.color = Color.black;
                if (view.ShadowRect != null)
                {
                    view.ShadowRect.sizeDelta = new Vector2(cardSize, cardSize);
                    view.ShadowRect.anchoredPosition = HandShadowOffset;
                }
            }

            float startX = x;
            float startY = y;
            float startAngle = angle;
            Vector2 preserved;
            if (preservedHandPos.TryGetValue(card.Id, out preserved))
            {
                startX = preserved.x;
                startY = preserved.y;
            }
            float prevAng;
            if (preservedHandAngle.TryGetValue(card.Id, out prevAng))
                startAngle = prevAng;

            HandCardVisual visual = new HandCardVisual
            {
                CardId = card.Id,
                Rect = rect,
                Image = image,
                BaseX = x,
                BaseY = y,
                Angle = angle,
                DisplayX = startX,
                DisplayY = startY,
                DisplayScale = 1f,
                Charging = charging,
                Interactive = canPlay,
                InHold = card.InHold,
                HoldReady = card.HoldReady,
                GlowImage = view.Glow,
                FrontImage = view.Front,
                ShadowImage = view.Shadow,
                ThrowLabel = view.ThrowLabel,
                HoldLabel = view.HoldLabel,
                GlowRect = view.GlowRect,
                FrontRect = view.FrontRect,
                ShadowRect = view.ShadowRect,
                ThrowRect = view.ThrowRect,
                HoldRect = view.HoldRect
            };
            ApplyHandCardShade(view, visual, !canPlay && !inHoldSlot);
            rect.anchoredPosition = new Vector2(startX, startY);
            rect.localRotation = Quaternion.Euler(0, 0, startAngle);

            if (charging && visual.Image != null)
            {
                Outline outline = visual.Image.gameObject.AddComponent<Outline>();
                outline.effectColor = Gold;
                outline.effectDistance = new Vector2(4, 4);
            }

            return visual;
        }

        private void BuildHoldPreviewOverlaysFallback(HandCardView view)
        {
            // Solo si no hay prefab: reutiliza el builder histórico sobre un GO vacío.
            HandCardVisual temp = new HandCardVisual { Rect = view.Rect, Image = view.gameObject.AddComponent<Image>() };
            BuildHoldPreviewOverlays(temp);
            view.Face = temp.Image;
            view.Shadow = temp.ShadowImage;
            view.ShadowRect = temp.ShadowRect;
            view.Glow = temp.GlowImage;
            view.GlowRect = temp.GlowRect;
            view.Front = temp.FrontImage;
            view.FrontRect = temp.FrontRect;
            view.ThrowLabel = temp.ThrowLabel;
            view.ThrowRect = temp.ThrowRect;
            view.HoldLabel = temp.HoldLabel;
            view.HoldRect = temp.HoldRect;
            view.Tag = view.GetComponentInChildren<CardHandTag>(true);
        }

        private void OnRestartPressed()
        {
            paused = false;
            CancelCharge();
            motionSteps.Clear();
            motionRunning = false;
            motionDelay = 0f;
            motionDelayCallback = null;
            deferredCaptureMotion = null;
            deferredLimpiaFx = false;
            pendingFx.Clear();
            hiddenFromHand.Clear();
            hiddenFromTable.Clear();
            stagedCaptureTableFlights.Clear();
            tablePoses.Clear();
            tableArrivalCounter = 0;
            tableShakeTimer = 0f;
            tableShakeIntensity = 0f;
            turnPauseTimer = 0f;
            lastPlaySeat = SeatId.Player;
            lastPlayHadKnockdownFx = false;
            lastPlayHadSuperKnockdownFx = false;
            lastPlayHadLimpiaFx = false;
            deferredLimpiaFx = false;
            deferredCaptureMotion = null;
            pendingKnockdownDamageFx = null;
            pendingLimpiaDamageFx = null;
            pendingImmediateDamageFx.Clear();
            damageParticleSequencesPending = 0;
            afterDamageParticleSequences = null;
            if (damageFeedback != null)
            {
                damageFeedback.CancelDamageParticleSequences();
                damageFeedback.HideDamageBadges();
            }
            UnlockHpDisplay();
            if (flightLayer != null) flightLayer.DestroyAll();
            if (fx != null) fx.ForceStop();
            SetResolving(false, "restart");
            SyncAmuletEquipment();
            simulation.StartNewMatch();
            ClearLocalPlayItemOverrides();
            ResetTableFlip();
            ResetItemBlock();
            ResetNewRound();
            dealMotionActive = false;
            ResetItemTurn();
            WireItemSlots();
            SyncAmuletEquipment();
            RefreshAmuletSlots();
            ApplyConfiguredCast();
            lastPlaySeat = simulation.State.CurrentSeat;
            history.Clear();
            handFingerprint = "";
            handVisuals.Clear();
            feedback = I18nStub.T("match.feedback.select");
            aiTimer = SettingsStore.CpuTurnDelaySeconds;
            RefreshItemSlotUseVisuals();
            RefreshUI();
        }

        private void ApplyCommandWithMotion(MatchCommand command)
        {
            if (command == null || simulation == null) return;
            SeatId actor = InferCommandSeat(command);
            lastPlaySeat = actor;
            Dictionary<Guid, CardPose> before = SnapshotCardPoses();
            // Congela HP visual al valor pre-Apply; el commit es al llegar al montón / fin limpia.
            lockedHpUs = simulation.State.GetHp(TeamId.Us);
            lockedHpThem = simulation.State.GetHp(TeamId.Them);
            BeforeTableFlipPlay(before);
            BeforeItemBlockPlay();
            HoldItemUsesBeforePlay();
            BeforeNewRoundPlay(command);
            List<MatchEvent> events = simulation.Apply(command);
            AfterNewRoundPlay(events);
            AfterTableFlipPlay(actor, events, before);
            bool endsTurn = AfterItemBlockPlay(events);
            HoldItemsForTurnHandoff(actor, endsTurn);
            ReadEvents(events, deferFx: true);
            hpDisplayLocked = HpVisualCommitMath.ShouldLockForDeferredDamage(
                pendingKnockdownDamageFx.HasValue || pendingImmediateDamageFx.Count > 0,
                pendingLimpiaDamageFx.HasValue);
            if (!TryBeginCardMotion(before, events, actor))
            {
                RefreshUI();
                if (pendingFx.Count > 0)
                    PumpFxQueue();
                else
                    BeginTurnPause();
            }
        }

        private static SeatId InferCommandSeat(MatchCommand command)
        {
            PlayCardCommand play = command as PlayCardCommand;
            if (play != null) return play.Seat;
            PlaceHoldCommand hold = command as PlaceHoldCommand;
            if (hold != null) return hold.Seat;
            return SeatId.Player;
        }

        private Dictionary<Guid, CardPose> SnapshotCardPoses()
        {
            Dictionary<Guid, CardPose> map = new Dictionary<Guid, CardPose>();
            for (int i = 0; i < handVisuals.Count; i++)
            {
                HandCardVisual v = handVisuals[i];
                if (v.Rect == null || v.Image == null) continue;
                map[v.CardId] = new CardPose
                {
                    Id = v.CardId,
                    CanvasPos = AnchoredInRoot(v.Rect),
                    Angle = v.Rect.localEulerAngles.z,
                    Sprite = v.Image.sprite,
                    InHold = v.InHold,
                    Rank = LookupCardRank(v.CardId)
                };
            }

            if (simulation != null)
            {
                List<Card> table = simulation.State.Table;
                for (int i = 0; i < table.Count; i++)
                {
                    Card c = table[i];
                    if (map.ContainsKey(c.Id)) continue;
                    int slotIndex = c.GridIndex.HasValue ? c.GridIndex.Value : (i % CaptureRules.TableSlotCount);
                    if (TablePlaceMode == TableCardPlaceMode.SlotWithJitter
                        && (slotIndex < 0 || slotIndex >= tableSlots.Length || tableSlots[slotIndex] == null))
                        continue;
                    TableCardVisualPose tablePose = GetOrCreateTablePose(c);
                    map[c.Id] = new CardPose
                    {
                        Id = c.Id,
                        CanvasPos = TableCardCanvas(c.Id, slotIndex),
                        Angle = tablePose.AngleDeg,
                        Sprite = art != null ? art.GetFace(c) : null,
                        GridIndex = c.GridIndex,
                        Rank = c.Rank
                    };
                }
            }
            return map;
        }

        private int LookupCardRank(Guid cardId)
        {
            if (simulation == null) return 0;
            for (int s = 0; s < simulation.State.Seats.Length; s++)
            {
                SeatState seat = simulation.State.Seats[s];
                if (seat == null) continue;
                for (int i = 0; i < seat.Hand.Count; i++)
                    if (seat.Hand[i].Id == cardId) return seat.Hand[i].Rank;
                if (seat.Hold.Card != null && seat.Hold.Card.Id == cardId)
                    return seat.Hold.Card.Rank;
            }
            List<Card> table = simulation.State.Table;
            for (int i = 0; i < table.Count; i++)
                if (table[i].Id == cardId) return table[i].Rank;
            return 0;
        }

        private Vector2 AnchoredInRoot(RectTransform rt)
        {
            if (canvasRoot == null || rt == null) return Vector2.zero;
            return (Vector2)canvasRoot.InverseTransformPoint(rt.TransformPoint(rt.rect.center));
        }

        private Vector2 TableSlotCanvas(int gridIndex)
        {
            if (gridIndex < 0 || gridIndex >= tableSlots.Length || tableSlots[gridIndex] == null)
                return Vector2.zero;
            return AnchoredInRoot(tableSlots[gridIndex]);
        }

        private Vector2 CartonCanvas(TeamId team)
        {
            CardPileView pile = team == TeamId.Us ? pileUs : pileThem;
            if (pile != null)
            {
                RectTransform land = pile.LandingAnchor != null ? pile.LandingAnchor
                    : (pile.StackRoot != null ? pile.StackRoot : pile.Root);
                if (land != null) return AnchoredInRoot(land);
            }
            RectTransform anchor = team == TeamId.Us ? cartonUsAnchor : cartonThemAnchor;
            if (anchor != null) return AnchoredInRoot(anchor);
            float xNorm = layout != null
                ? (team == TeamId.Us ? layout.PileUsXNorm : layout.PileThemXNorm)
                : (team == TeamId.Us ? 0.241f : 0.760f);
            float yNorm = layout != null
                ? (team == TeamId.Us ? layout.PileUsYNorm : layout.PileThemYNorm)
                : 0.154f;
            float cx, cy;
            CardPileMath.CanvasCenterFromGmNorm(xNorm, yNorm, out cx, out cy);
            return new Vector2(cx, cy);
        }

        private Vector2 PileStackOffset(TeamId team, int indexFromBottom)
        {
            float gm = layout != null ? layout.GmScale : GmScale;
            float stepX = (layout != null ? layout.PileStepXGm : CardPileMath.DefaultStepXGm) * gm;
            float stepY = (layout != null ? layout.PileStepYGm : CardPileMath.DefaultStepYGm) * gm;
            float ox, oy;
            CardPileMath.StackOffsetCanvas(team == TeamId.Us, indexFromBottom, stepX, stepY, out ox, out oy);
            return new Vector2(ox, oy);
        }

        private bool TryBeginCardMotion(Dictionary<Guid, CardPose> before, List<MatchEvent> events, SeatId actor)
        {
            if (flightLayer == null || events == null) return false;
            bool hold = false;
            bool toTable = false;
            bool capture = false;
            bool deal = false;
            for (int i = 0; i < events.Count; i++)
            {
                string k = events[i].Kind;
                if (k == "HoldPlaced") hold = true;
                if (k == "CardWentToTable") toTable = true;
                if (k == "CaptureStarted") capture = true;
                if (k == "DealOccurred") deal = true;
            }

            if (hold)
            {
                QueueHoldMotion(before, actor);
                return true;
            }
            if (toTable)
            {
                QueueThrowToTableMotion(before, actor);
                return true;
            }
            if (capture)
            {
                // Equipo del cartón = asiento del comando (no InferActingTeam del mensaje:
                // DisplayName frágil → stops vacíos → ThrowOrigin / VFX sobre portrait).
                TeamId team = MatchKnockdownSeatMath.CaptureTeamForActingSeat(actor);
                // Caída/supercaída: FX primero. Limpia sola: cartas primero (deferredLimpiaFx al final).
                bool waitKnockdownFx = FxBeforeCaptureMotion
                    && MatchFxMath.CaptureWaitsForKnockdownFx(pendingFx.Count > 0);
                bool skipLeadTravel = MatchFxMath.KnockdownSkipsLeadTravelToFirstStop(waitKnockdownFx);
                pendingKnockdownImpactPos = ResolvePrimaryCaptureTargetCanvas(before, team, actor);
                if (waitKnockdownFx)
                {
                    deferredCaptureMotion = () => QueueCaptureMotion(before, team, actor, skipLeadTravel);
                    StageCaptureTableFlights(before, team, actor);
                    PumpFxQueue();
                    return true;
                }

                QueueCaptureMotion(before, team, actor, skipLeadTravelToFirstStop: false);
                return true;
            }
            if (deal)
            {
                QueueDealMotion();
                return true;
            }
            return false;
        }

        private Vector2 ThrowOriginCanvas(SeatId seat)
        {
            RectTransform anchor = null;
            Vector2 fallback = ThrowFallbackPlayer;
            switch (seat)
            {
                case SeatId.Partner:
                    anchor = throwOriginPartner;
                    fallback = ThrowFallbackPartner;
                    break;
                case SeatId.RivalA:
                    anchor = throwOriginRivalA;
                    fallback = ThrowFallbackRivalA;
                    break;
                case SeatId.RivalB:
                    anchor = throwOriginRivalB;
                    fallback = ThrowFallbackRivalB;
                    break;
                default:
                    anchor = throwOriginPlayer != null ? throwOriginPlayer : handContent;
                    fallback = ThrowFallbackPlayer;
                    break;
            }
            if (anchor != null) return AnchoredInRoot(anchor);
            return fallback;
        }

        private float RandomFlightStartAngle()
        {
            if (FlightStartAngleDeg <= 0f) return 0f;
            return UnityEngine.Random.Range(-FlightStartAngleDeg, FlightStartAngleDeg);
        }

        private TeamId InferActingTeam(List<MatchEvent> events)
        {
            // Misma resolución que InferActingSeat (DisplayName de ficha, no solo "Rival…").
            return CartonPowerMath.TeamForSeat(InferActingSeat(events));
        }

        private void BeginMotion()
        {
            SetResolving(true, "card-motion");
            motionRunning = true;
        }

        private void EnqueueMotionStep(System.Action step)
        {
            motionSteps.Enqueue(step);
        }

        private void PumpMotionSteps()
        {
            if (!motionRunning) return;
            if (motionDelay > 0f) return;
            if (motionSteps.Count == 0)
            {
                FinishMotion();
                return;
            }
            System.Action next = motionSteps.Dequeue();
            if (next != null) next();
        }

        private void FinishMotion()
        {
            motionRunning = false;
            motionDelay = 0f;
            motionDelayCallback = null;
            hiddenFromHand.Clear();
            hiddenFromTable.Clear();
            if (flightLayer != null) flightLayer.DestroyAll();
            if (DeferUntilDamageParticlesFinish(FinishMotion)) return;

            PresentationResolveGate.AfterMotion next = PresentationResolveGate.DecideAfterMotion(
                deferredLimpiaFx, pendingFx.Count > 0);
            if (next == PresentationResolveGate.AfterMotion.PumpDeferredLimpiaFx)
            {
                // Limpia: mesa ya vacía → FX ahora. Hay que bajar resolving antes de PumpFxQueue.
                deferredLimpiaFx = false;
                lastPlayHadLimpiaFx = true;
                QueueLimpiaFx();
                RefreshUI();
                SetResolving(false, "finish-motion-before-limpia-fx");
                PumpFxQueue();
                return;
            }
            if (next == PresentationResolveGate.AfterMotion.PumpPendingFx)
            {
                SetResolving(false, "finish-motion-before-pending-fx");
                RefreshUI();
                PumpFxQueue();
                return;
            }
            BeginTurnPause();
        }

        private void BeginTurnPause()
        {
            // Si quedó feedback diferido sin FX (edge), soltarlo al entrar en pausa.
            if (pendingKnockdownDamageFx.HasValue)
                CommitKnockdownVisualDamage(refreshHp: false);
            if (pendingLimpiaDamageFx.HasValue)
                CommitLimpiaVisualDamage(refreshHp: false);
            FlushImmediateDamageFeedback();
            if (DeferUntilDamageParticlesFinish(BeginTurnPause)) return;
            OnTableFlipPlayResolved();
            OnItemBlockPlayResolved();
            UnlockHpDisplay();
            if (TryFinishNewRoundDeal()) return;

            // Cuenta desde el fin real de la secuencia (llamado al terminar motion/FX).
            turnPauseTimer = TurnPaceMath.ResolveAfterSequencePause(
                lastPlayHadKnockdownFx,
                lastPlayHadSuperKnockdownFx,
                lastPlayHadLimpiaFx,
                TurnPauseSeconds,
                PostCaptureTurnPauseSeconds,
                PostSuperCaptureTurnPauseSeconds,
                PostLimpiaTurnPauseSeconds);
            lastPlayHadKnockdownFx = false;
            lastPlayHadSuperKnockdownFx = false;
            lastPlayHadLimpiaFx = false;
            if (rivalTableFlipSeat.HasValue && turnPauseTimer <= 0f) turnPauseTimer = 0.01f;
            RefreshUI();
            RefreshSeats();
            if (!TurnPaceMath.BlocksNextPlay(false, turnPauseTimer))
            {
                if (TryBeginNewRoundBanner()) return;
                SetResolving(false, "turn-pause-skipped");
                return;
            }
            SetResolving(true, "turn-pause");
        }

        private void UnlockHpDisplay()
        {
            hpDisplayLocked = false;
            if (simulation == null) return;
            lockedHpUs = simulation.State.GetHp(TeamId.Us);
            lockedHpThem = simulation.State.GetHp(TeamId.Them);
        }

        private void CommitKnockdownVisualDamage(bool refreshHp = true)
        {
            if (!pendingKnockdownDamageFx.HasValue) return;
            PendingDamageFx item = pendingKnockdownDamageFx.Value;
            pendingKnockdownDamageFx = null;
            PlayDamageFeedback(item, refreshHp);
        }

        private void CommitLimpiaVisualDamage(bool refreshHp = true)
        {
            if (!pendingLimpiaDamageFx.HasValue) return;
            PendingDamageFx item = pendingLimpiaDamageFx.Value;
            pendingLimpiaDamageFx = null;
            PlayDamageFeedback(item, refreshHp);
        }

        private void TickTurnPause()
        {
            if (turnPauseTimer <= 0f) return;
            if (HoldTurnForRivalTableFlip(Time.deltaTime)) return;
            turnPauseTimer -= Time.deltaTime;
            if (turnPauseTimer > 0f) return;
            turnPauseTimer = 0f;
            if (TryBeginNewRoundBanner()) return;
            // GM siguienteTurno: el HUD pasa al CurrentSeat simulado; IA recibe delay de pensar.
            if (simulation != null)
                lastPlaySeat = simulation.State.CurrentSeat;
            aiTimer = TurnPaceMath.ResolveAiHandoffDelaySec(
                SettingsStore.CpuTurnDelaySeconds, AiHandoffDelaySeconds);
            SetResolving(false, "turn-pause-done");
            RefreshUI();
            RefreshSeats();
        }

        private void SetResolving(bool value, string label)
        {
            resolving = value;
            resolvingStuckLabel = label ?? "unknown";
            if (!value) resolvingElapsedSec = 0f;
        }

        private void TickResolvingWatchdog()
        {
            if (!resolving)
            {
                resolvingElapsedSec = 0f;
                return;
            }

            resolvingElapsedSec += Time.deltaTime;
            if (!PresentationResolveGate.WatchdogTripped(resolvingElapsedSec, resolvingWatchdogSec))
                return;

            string stuck = resolvingStuckLabel;
            if (deferredCaptureMotion != null) stuck = "deferred-capture-motion";
            else if (deferredLimpiaFx) stuck = "deferred-limpia-fx";
            else if (pendingFx.Count > 0) stuck = "pending-fx-x" + pendingFx.Count;
            else if (motionRunning) stuck = "motion-running";
            else if (damageParticleSequencesPending > 0) stuck = "damage-particles-x" + damageParticleSequencesPending;
            else if (turnPauseTimer > 0f) stuck = "turn-pause-timer";
            else if (fx != null && fx.IsPlaying) stuck = "fx-overlay-playing";
            else if (flightLayer != null && flightLayer.Busy) stuck = "card-flight-busy";

            Debug.LogWarning(
                "[Malandro] Watchdog: resolving atascado (" + stuck + ") tras "
                + resolvingElapsedSec.ToString("0.0") + "s. Liberando.");

            motionSteps.Clear();
            motionRunning = false;
            motionDelay = 0f;
            motionDelayCallback = null;
            deferredCaptureMotion = null;
            deferredLimpiaFx = false;
            pendingFx.Clear();
            damageParticleSequencesPending = 0;
            afterDamageParticleSequences = null;
            if (damageFeedback != null) damageFeedback.CancelDamageParticleSequences();
            turnPauseTimer = 0f;
            if (flightLayer != null) flightLayer.DestroyAll();
            if (fx != null) fx.ForceStop();
            UnlockHpDisplay();
            SetResolving(false, "watchdog-release:" + stuck);
            OnTableFlipPlayResolved();
            FinishRivalTableFlipWait();
            OnItemBlockPlayResolved();
            ResetNewRound();
            dealMotionActive = false;
            RefreshUI();
            RefreshSeats();
        }

        private void DelayMotion(float seconds, System.Action then)
        {
            motionDelay = Mathf.Max(0f, seconds);
            motionDelayCallback = then;
        }

        private void TickMotionDelay()
        {
            if (motionDelay <= 0f) return;
            motionDelay -= Time.deltaTime;
            if (motionDelay > 0f) return;
            motionDelay = 0f;
            System.Action cb = motionDelayCallback;
            motionDelayCallback = null;
            if (cb != null) cb();
            else PumpMotionSteps();
        }

        private void QueueHoldMotion(Dictionary<Guid, CardPose> before, SeatId actor)
        {
            SeatState seat = simulation.State.GetSeat(actor);
            Card hold = seat != null ? seat.Hold.Card : null;
            if (hold == null)
            {
                RefreshUI();
                BeginTurnPause();
                return;
            }

            // Rival/compañero: sin carta grande en vuelo; solo panel hold (RefreshSeats).
            if (actor != SeatId.Player)
            {
                BeginMotion();
                RefreshSeats();
                DelayMotion(0.05f, FinishMotion);
                return;
            }

            // Jugador: vuelo mano → slot hold.
            Vector2 start;
            float startAngle;
            Sprite sprite;
            if (before.ContainsKey(hold.Id))
            {
                CardPose pose = before[hold.Id];
                start = pose.CanvasPos;
                startAngle = pose.Angle;
                sprite = pose.Sprite;
                hiddenFromHand.Add(hold.Id);
            }
            else
            {
                start = ThrowOriginCanvas(actor);
                startAngle = RandomFlightStartAngle();
                sprite = art != null ? art.GetFace(hold) : null;
            }

            int normals = 0;
            for (int i = 0; i < seat.Hand.Count; i++)
                if (!seat.Hand[i].InHold) normals++;
            float spacing = HandSpacingGm * GmScale;
            Vector2 slotLocal = CardMotionMath.HoldSlotLocal(normals, spacing, HoldSlotLiftGm * GmScale, HoldSlotOffsetExtra);
            Vector2 dest = (handContent != null ? handContent.anchoredPosition : Vector2.zero) + slotLocal;

            BeginMotion();
            RefreshHand(CurrentMode());
            RefreshSeats();

            flightLayer.Spawn(sprite, start, startAngle, dest, 0f, () =>
            {
                hiddenFromHand.Remove(hold.Id);
                handFingerprint = "";
                RefreshHand(CurrentMode());
                RefreshSeats();
                DelayMotion(0.02f, FinishMotion);
            }, CardMotionMath.MoveLerpPerFrame, CardMotionMath.ArriveHandPx, FlightStartScale, 1f);
        }

        private void QueueThrowToTableMotion(Dictionary<Guid, CardPose> before, SeatId actor)
        {
            Card played = FindPlayedToTableCard(before);
            if (played == null)
            {
                RefreshUI();
                BeginTurnPause();
                return;
            }

            Vector2 start;
            float startAngle;
            Sprite sprite;
            CardPose handPose;
            if (actor == SeatId.Player && before.TryGetValue(played.Id, out handPose))
            {
                start = handPose.CanvasPos;
                startAngle = handPose.Angle;
                sprite = handPose.Sprite;
            }
            else
            {
                start = ThrowOriginCanvas(actor);
                startAngle = RandomFlightStartAngle();
                sprite = art != null ? art.GetFace(played) : null;
            }

            int slot = played.GridIndex.HasValue ? played.GridIndex.Value : 0;
            TableCardVisualPose tablePose = GetOrCreateTablePose(played);
            Vector2 dest = TableCardCanvas(played.Id, slot);
            float destAngle = tablePose.AngleDeg;
            if (actor == SeatId.Player) hiddenFromHand.Add(played.Id);
            hiddenFromTable.Add(played.Id);
            BeginMotion();
            RefreshHand(CurrentMode());
            RefreshTable();

            CardFlightLayer.Flight thrown = flightLayer.Spawn(sprite, start, startAngle, dest, destAngle, () =>
            {
                hiddenFromHand.Remove(played.Id);
                hiddenFromTable.Remove(played.Id);
                RefreshTable();
                handFingerprint = "";
                RefreshHand(CurrentMode());
                DelayMotion(0.02f, FinishMotion);
            }, CardMotionMath.MoveLerpPerFrame, CardMotionMath.ArriveTablePx, FlightStartScale, 1f);
            ThrowFaceDownIfArmed(played.Id, thrown);
        }

        private Card FindPlayedToTableCard(Dictionary<Guid, CardPose> before)
        {
            List<Card> table = ShownTable;
            for (int i = table.Count - 1; i >= 0; i--)
            {
                CardPose pose;
                if (before.TryGetValue(table[i].Id, out pose) && pose.GridIndex == null)
                    return table[i];
            }
            for (int i = table.Count - 1; i >= 0; i--)
                if (!before.ContainsKey(table[i].Id)) return table[i];
            return null;
        }

        private void QueueCaptureMotion(Dictionary<Guid, CardPose> before, TeamId team, SeatId actor,
            bool skipLeadTravelToFirstStop = false)
        {
            // Lead = carta jugada; stops = cartas de mesa en orden de recolección (objetivo → arrastre).
            List<Card> carton = simulation.State.GetCarton(team);
            if (carton.Count == 0)
            {
                PresentationResolveGate.AfterMotion next = PresentationResolveGate.DecideAfterEmptyCaptureStart(
                    deferredLimpiaFx, pendingFx.Count > 0);
                if (next == PresentationResolveGate.AfterMotion.PumpDeferredLimpiaFx)
                {
                    deferredLimpiaFx = false;
                    lastPlayHadLimpiaFx = true;
                    QueueLimpiaFx();
                    RefreshUI();
                    SetResolving(false, "empty-capture-before-limpia-fx");
                    PumpFxQueue();
                }
                else if (next == PresentationResolveGate.AfterMotion.PumpPendingFx)
                {
                    SetResolving(false, "empty-capture-before-pending-fx");
                    RefreshUI();
                    PumpFxQueue();
                }
                else
                    BeginTurnPause();
                return;
            }

            CardPose leadPose;
            List<CardPose> stops;
            BuildCaptureStops(before, team, actor, out leadPose, out stops);
            if (!skipLeadTravelToFirstStop && leadPose.Sprite == null && art != null)
            {
                // Ángulo de salida solo si hay vuelo (no caída).
                leadPose.Angle = RandomFlightStartAngle();
            }

            Vector2 arriveOff = new Vector2(
                CardMotionMath.CaptureArriveOxGm * GmScale,
                -CardMotionMath.CaptureArriveOyGm * GmScale);
            Vector2 firstStop = stops.Count > 0
                ? stops[0].CanvasPos + arriveOff
                : leadPose.CanvasPos;
            Vector2 cartonDest = CartonCanvas(team);

            List<CardFlightLayer.Flight> stopFlights = new List<CardFlightLayer.Flight>(stops.Count);
            for (int i = 0; i < stops.Count; i++)
            {
                hiddenFromTable.Add(stops[i].Id);
                CardFlightLayer.Flight stopFlight;
                if (!stagedCaptureTableFlights.TryGetValue(stops[i].Id, out stopFlight)
                    || stopFlight == null || stopFlight.Rect == null)
                {
                    stopFlight = flightLayer.Spawn(
                        stops[i].Sprite,
                        stops[i].CanvasPos,
                        stops[i].Angle,
                        stops[i].CanvasPos,
                        stops[i].Angle,
                        null,
                        CardMotionMath.MoveLerpPerFrame,
                        CardMotionMath.ArriveTablePx);
                }
                stopFlights.Add(stopFlight);
            }
            stagedCaptureTableFlights.Clear();
            hiddenFromHand.Add(leadPose.Id);

            BeginMotion();
            RefreshHand(CurrentMode());
            RefreshTable();

            CardFlightLayer.Flight lead = null;
            List<CardFlightLayer.Flight> pack = new List<CardFlightLayer.Flight>();

            System.Action flyPackToCarton = null;
            flyPackToCarton = () =>
            {
                // Sin SFX aquí: solo en llegadas a paradas de mesa.
                // Vuelo al montón del equipo con giro cara→dorso (GM capture_flip).
                int pending = pack.Count;
                if (pending == 0)
                {
                    hiddenFromHand.Clear();
                    hiddenFromTable.Clear();
                    if (flightLayer != null) flightLayer.DestroyAll();
                    RefreshPiles();
                    FinishMotion();
                    return;
                }

                float flipDur = layout != null ? layout.CaptureFlipDurationSec : CardFlipMath.DefaultDurationSec;
                int baseCount = Math.Max(0, simulation.State.GetCarton(team).Count - pack.Count);
                int packCount = pack.Count;
                for (int i = 0; i < pack.Count; i++)
                {
                    CardFlightLayer.Flight f = pack[i];
                    f.FollowLead = false;
                    f.Lead = null;
                    int idx = i;
                    flightLayer.BeginFlipToBack(f, flipDur, activeCardBack);
                    Vector2 dest = cartonDest + PileStackOffset(team, baseCount + idx);
                    flightLayer.Retarget(f, dest, () =>
                    {
                        pending--;
                        if (pending > 0) return;
                        // GM: daño / badge / HIT / +N al llegar al montón.
                        CommitKnockdownVisualDamage();
                        if (damageFeedback != null)
                            damageFeedback.PlayCartonDelta(team == TeamId.Us, packCount);
                        hiddenFromHand.Clear();
                        hiddenFromTable.Clear();
                        flightLayer.DestroyAll();
                        RefreshPiles();
                        FinishMotion();
                    });
                }
            };

            System.Action PlayCollectSfxAtStop = () =>
            {
                if (sfx != null) sfx.PlayCapture();
            };

            // Caída GM: followers encadenados solo por arrive (sin pause 8 f).
            System.Action<System.Action> afterStopPause = then =>
            {
                bool knockdownChain = skipLeadTravelToFirstStop && !CaptureKnockdownUseStopPause;
                float pause = knockdownChain ? 0f : CaptureStopPauseSec;
                if (pause <= 0.0001f)
                {
                    if (then != null) then();
                    return;
                }
                DelayMotion(pause, then);
            };

            System.Action<int> goToStop = null;
            goToStop = stopIndex =>
            {
                if (stopIndex >= stops.Count)
                {
                    // Captura normal: impacto 20 f. Caída: hold ya hecho; pause opcional.
                    float pause = skipLeadTravelToFirstStop
                        ? (CaptureKnockdownUseStopPause ? CaptureStopPauseSec : 0f)
                        : CaptureImpactPauseSec;
                    if (pause <= 0.0001f) flyPackToCarton();
                    else DelayMotion(pause, flyPackToCarton);
                    return;
                }

                CardPose stop = stops[stopIndex];
                Vector2 target = stop.CanvasPos + arriveOff;
                int arrivedStop = stopIndex;
                flightLayer.Retarget(lead, target, () =>
                {
                    Vector2 off = arrivedStop == 0
                        ? Vector2.zero
                        : new Vector2(
                            UnityEngine.Random.Range(-10f, 10f) * GmScale,
                            UnityEngine.Random.Range(-10f, 10f) * GmScale);
                    CardFlightLayer.Flight gathered = stopFlights[arrivedStop];
                    RevealCapturedCard(stop, gathered);
                    flightLayer.AttachFollower(gathered, lead, off);
                    pack.Add(gathered);
                    if (CaptureCollectSfxMath.ShouldPlayOnStopArrival(arrivedStop, stops.Count))
                        PlayCollectSfxAtStop();
                    afterStopPause(() => goToStop(stopIndex + 1));
                });
            };

            System.Action beginChainOrFly = () =>
            {
                if (stops.Count <= 1)
                {
                    afterStopPause(flyPackToCarton);
                    return;
                }
                goToStop(1);
            };

            System.Action afterImpactHold = () =>
            {
                float spin = CaptureImpactSpinSeconds > 0f ? CaptureImpactSpinSeconds : CaptureImpactSpinMath.DurationSec();
                float hold = HoldAfterImpactSeconds > 0f ? HoldAfterImpactSeconds : TurnPaceMath.DefaultHoldAfterImpactSec;
                float rest = hold - spin;
                if (rest < 0f) rest = 0f;
                DelayMotion(rest, beginChainOrFly);
            };

            // Caída/supercaída: la carta jugada no viaja; aparece ya en el objetivo (impacto).
            Vector2 leadStart = skipLeadTravelToFirstStop && stops.Count > 0
                ? firstStop
                : leadPose.CanvasPos;
            float leadStartAngle = skipLeadTravelToFirstStop ? 0f : leadPose.Angle;
            float leadStartScale = skipLeadTravelToFirstStop ? 1f : FlightStartScale;

            lead = flightLayer.SpawnLead(leadPose.Sprite, leadStart, leadStartAngle, firstStop, () =>
            {
                pack.Add(lead);
                RevealCapturedCard(leadPose, lead);
                if (stops.Count == 0)
                {
                    if (skipLeadTravelToFirstStop)
                    {
                        float spinDur = CaptureImpactSpinSeconds > 0f
                            ? CaptureImpactSpinSeconds
                            : CaptureImpactSpinMath.DurationSec();
                        flightLayer.BeginImpactSpin(lead, spinDur, GmScale, afterImpactHold);
                    }
                    else
                        DelayMotion(CaptureImpactPauseSec, flyPackToCarton);
                    return;
                }

                // Primera parada: la carta sobre la que “cayó”.
                CardFlightLayer.Flight firstTableCard = stopFlights[0];
                RevealCapturedCard(stops[0], firstTableCard);
                flightLayer.AttachFollower(firstTableCard, lead, Vector2.zero);
                pack.Add(firstTableCard);
                if (CaptureCollectSfxMath.ShouldPlayOnStopArrival(0, stops.Count))
                    PlayCollectSfxAtStop();

                if (skipLeadTravelToFirstStop)
                {
                    // Spin de la JUGADA + hold lectura 60 f, luego arrastre/vuelo.
                    float spinDur = CaptureImpactSpinSeconds > 0f
                        ? CaptureImpactSpinSeconds
                        : CaptureImpactSpinMath.DurationSec();
                    flightLayer.BeginImpactSpin(lead, spinDur, GmScale, afterImpactHold);
                }
                else
                    afterStopPause(() => goToStop(1));
            }, leadStartScale, 1f);
            ThrowFaceDownIfArmed(leadPose.Id, lead);
        }

        private void StageCaptureTableFlights(Dictionary<Guid, CardPose> before, TeamId team, SeatId actor)
        {
            if (flightLayer == null || before == null) return;
            CardPose leadPose;
            List<CardPose> stops;
            BuildCaptureStops(before, team, actor, out leadPose, out stops);
            if (leadPose == null) return;
            for (int i = 0; i < stops.Count; i++)
            {
                CardPose stop = stops[i];
                hiddenFromTable.Add(stop.Id);
                if (stagedCaptureTableFlights.ContainsKey(stop.Id)) continue;
                stagedCaptureTableFlights[stop.Id] = flightLayer.Spawn(
                    stop.Sprite,
                    stop.CanvasPos,
                    stop.Angle,
                    stop.CanvasPos,
                    stop.Angle,
                    null,
                    CardMotionMath.MoveLerpPerFrame,
                    CardMotionMath.ArriveTablePx);
            }
        }

        /// <summary>Centro canvas de la primera carta de mesa a recoger (objetivo de la caída).</summary>
        private Vector2 ResolvePrimaryCaptureTargetCanvas(
            Dictionary<Guid, CardPose> before, TeamId team, SeatId actor)
        {
            List<CardPose> stops;
            CardPose leadPose;
            bool leadFromThrowOrigin;
            BuildCaptureStops(before, team, actor, out leadPose, out stops, out leadFromThrowOrigin);

            if (MatchKnockdownSeatMath.KnockdownImpactUsesTableCard(stops != null && stops.Count > 0))
                return stops[0].CanvasPos;

            float x, y;
            if (MatchKnockdownSeatMath.TryResolveKnockdownImpactPos(
                    false, 0f, 0f,
                    leadPose != null, leadPose != null ? leadPose.CanvasPos.x : 0f,
                    leadPose != null ? leadPose.CanvasPos.y : 0f,
                    leadFromThrowOrigin,
                    out x, out y))
                return new Vector2(x, y);

            // Último recurso: cualquier carta de mesa del snapshot (nunca ThrowOrigin).
            if (before != null)
            {
                foreach (KeyValuePair<Guid, CardPose> kv in before)
                {
                    if (kv.Value.GridIndex.HasValue)
                        return kv.Value.CanvasPos;
                }
            }

            return leadPose != null ? leadPose.CanvasPos : Vector2.zero;
        }

        private void BuildCaptureStops(
            Dictionary<Guid, CardPose> before,
            TeamId team,
            SeatId actor,
            out CardPose leadPose,
            out List<CardPose> stops)
        {
            bool unused;
            BuildCaptureStops(before, team, actor, out leadPose, out stops, out unused);
        }

        private void BuildCaptureStops(
            Dictionary<Guid, CardPose> before,
            TeamId team,
            SeatId actor,
            out CardPose leadPose,
            out List<CardPose> stops,
            out bool leadFromThrowOrigin)
        {
            leadPose = null;
            leadFromThrowOrigin = false;
            stops = new List<CardPose>();
            if (simulation == null || before == null) return;

            List<Card> carton = simulation.State.GetCarton(team);
            List<CardPose> takenUnordered = new List<CardPose>();
            Card leadCard = null;

            for (int i = 0; i < carton.Count; i++)
            {
                Card c = carton[i];
                CardPose pose;
                if (!before.TryGetValue(c.Id, out pose)) continue;
                if (pose.GridIndex.HasValue)
                {
                    if (pose.Rank == 0) pose.Rank = c.Rank;
                    takenUnordered.Add(pose);
                }
                else
                {
                    leadPose = pose;
                    leadCard = c;
                    if (leadPose.Rank == 0) leadPose.Rank = c.Rank;
                }
            }

            if (leadPose == null)
            {
                leadFromThrowOrigin = true;
                leadCard = carton.Count > 0 ? carton[carton.Count - 1] : null;
                leadPose = new CardPose
                {
                    Id = leadCard != null ? leadCard.Id : Guid.Empty,
                    CanvasPos = ThrowOriginCanvas(actor),
                    Angle = 0f,
                    Sprite = leadCard != null && art != null ? art.GetFace(leadCard) : null,
                    Rank = leadCard != null ? leadCard.Rank : 0
                };
            }

            List<Guid> takenIds = new List<Guid>(takenUnordered.Count);
            List<int> takenRanks = new List<int>(takenUnordered.Count);
            Dictionary<Guid, CardPose> takenById = new Dictionary<Guid, CardPose>();
            for (int i = 0; i < takenUnordered.Count; i++)
            {
                CardPose p = takenUnordered[i];
                takenIds.Add(p.Id);
                takenRanks.Add(p.Rank);
                takenById[p.Id] = p;
            }
            List<Guid> orderedIds = CaptureCollectMath.OrderCollectCardIds(leadPose.Rank, takenIds, takenRanks);
            for (int i = 0; i < orderedIds.Count; i++)
            {
                CardPose stop;
                if (takenById.TryGetValue(orderedIds[i], out stop))
                    stops.Add(stop);
            }
        }

        private void QueueDealMotion()
        {
            BeginMotion();
            handFingerprint = "";
            RefreshUI();
            dealLastCompleted = -1;
            dealPreDelayLeft = DealPreDelaySec > 0f ? DealPreDelaySec : 0f;
            float originX = DealOriginXCanvas;
            float yOff = DealOriginYOffsetCanvas;
            float stepX = DealStackStepXCanvas;
            float stepY = DealStackStepYCanvas;

            for (int i = 0; i < handVisuals.Count; i++)
            {
                HandCardVisual v = handVisuals[i];
                v.DealQueueIndex = i;
                v.DealReleased = false;
                v.DealArrived = false;
                float ox, oy;
                HandDealMath.StackOffset(i, stepX, stepY, out ox, out oy);
                v.DisplayX = originX + ox;
                v.DisplayY = v.BaseY + yOff + oy;
                if (v.Rect != null) v.Rect.anchoredPosition = new Vector2(v.DisplayX, v.DisplayY);
            }

            if (!DealSequential)
            {
                // Legacy: todas vuelan a la vez; unlock por timer.
                for (int i = 0; i < handVisuals.Count; i++)
                    handVisuals[i].DealReleased = true;
                dealMotionActive = true;
                if (!DealUnlockOnArrive)
                    DelayMotion(DealStaggerDelaySec, () =>
                    {
                        dealMotionActive = false;
                        FinishMotion();
                    });
                return;
            }

            dealMotionActive = true;
            // Primera carta se libera tras DealPreDelay (TickDealMotion).
            if (dealPreDelayLeft <= 0f)
                ReleaseNextDealCard();
        }

        private void ReleaseNextDealCard()
        {
            int next = dealLastCompleted + 1;
            if (next < 0 || next >= handVisuals.Count) return;
            if (!HandDealMath.ShouldReleaseNext(dealLastCompleted, next)) return;
            HandCardVisual v = handVisuals[next];
            if (v.DealReleased) return;
            v.DealReleased = true;
            v.DealArrived = false;
        }

        private void TickDealMotion()
        {
            if (!dealMotionActive) return;
            if (dealPreDelayLeft > 0f)
            {
                dealPreDelayLeft -= Time.deltaTime;
                if (dealPreDelayLeft > 0f) return;
                dealPreDelayLeft = 0f;
                if (DealSequential) ReleaseNextDealCard();
            }

            float lerp = DealMoveLerpPerFrame > 0f ? DealMoveLerpPerFrame : HandDealMath.DefaultMoveLerp;
            float t = 1f - Mathf.Pow(1f - lerp, Time.deltaTime * 60f);
            float arrive = CardMotionMath.ArriveHandPx > 0f ? CardMotionMath.ArriveHandPx : HandDealMath.DefaultArrivePx;

            for (int i = 0; i < handVisuals.Count; i++)
            {
                HandCardVisual v = handVisuals[i];
                if (!v.DealReleased || v.DealArrived || v.Rect == null) continue;
                v.DisplayX = Mathf.Lerp(v.DisplayX, v.BaseX, t);
                v.DisplayY = Mathf.Lerp(v.DisplayY, v.BaseY, t);
                v.Rect.anchoredPosition = new Vector2(v.DisplayX, v.DisplayY);
                float ang = CardMotionMath.StepAngle(
                    v.Rect.localEulerAngles.z, v.InHold ? 0f : v.Angle, CardMotionMath.AngleLerpPerFrame, Time.deltaTime);
                v.Rect.localRotation = Quaternion.Euler(0f, 0f, ang);

                if (HandDealMath.Arrived(v.DisplayX, v.DisplayY, v.BaseX, v.BaseY, arrive))
                {
                    v.DisplayX = v.BaseX;
                    v.DisplayY = v.BaseY;
                    v.Rect.anchoredPosition = new Vector2(v.DisplayX, v.DisplayY);
                    v.DealArrived = true;
                    dealLastCompleted = Mathf.Max(dealLastCompleted, v.DealQueueIndex);
                    if (DealSequential) ReleaseNextDealCard();
                }
            }

            if (!DealUnlockOnArrive) return;
            if (!HandDealMath.AllComplete(dealLastCompleted, handVisuals.Count)) return;
            dealMotionActive = false;
            FinishMotion();
        }

        private void ReadEvents(List<MatchEvent> result, bool deferFx = false)
        {
            if (result == null) return;
            bool queuedFx = false;
            bool playedKnockdownFx = false;
            bool playedLimpiaFx = false;
            // Asiento del comando (lastPlaySeat), no InferActingSeat del mensaje DisplayName.
            SeatId bannerSeat = lastPlaySeat;

            for (int i = 0; i < result.Count; i++)
            {
                MatchEvent ev = result[i];
                if (ev.Kind == "MatchEnded")
                {
                    string resolved = ResolveMatchEndedMessage();
                    feedback = resolved;
                    history.Add(resolved);
                    continue;
                }

                if (!string.IsNullOrEmpty(ev.Message))
                {
                    feedback = ev.Message;
                    history.Add(ev.Message);
                }

                switch (ev.Kind)
                {
                    case "CardPlayed":
                        if (sfx != null) sfx.PlayCardPlay();
                        break;
                    case "HoldPlaced":
                        if (sfx != null) sfx.PlayHold();
                        break;
                    case "CaptureStarted":
                        // SFX de recolección solo en llegadas a paradas (QueueCaptureMotion).
                        break;
                    case "DamageDealt":
                        if (sfx != null) sfx.PlayDamage();
                        // Shake al impacto del VFX (no al encolar), sincronizado con SFX de caída.
                        bool shakeNow = TableShakeMath.ShouldShakeForPlayerDamage(ev.Message);
                        bool shakeSuper = TableShakeMath.IsSuperCaidaDamage(ev.Message);
                        EnqueueDamageFeedbackFromEvent(ev.Message, deferFx);
                        if (!playedKnockdownFx
                            && MatchKnockdownSeatMath.DamageMessageIsSuperKnockdown(ev.Message))
                        {
                            pendingKnockdownTableShake = shakeNow;
                            pendingKnockdownTableShakeSuper = shakeSuper;
                            QueueKnockdownFx(bannerSeat, true);
                            playedKnockdownFx = true;
                            lastPlayHadKnockdownFx = true;
                            lastPlayHadSuperKnockdownFx = true;
                            queuedFx = true;
                        }
                        else if (!playedKnockdownFx
                                 && MatchKnockdownSeatMath.DamageMessageIsNormalKnockdown(ev.Message))
                        {
                            pendingKnockdownTableShake = shakeNow;
                            pendingKnockdownTableShakeSuper = shakeSuper;
                            QueueKnockdownFx(bannerSeat, false);
                            playedKnockdownFx = true;
                            lastPlayHadKnockdownFx = true;
                            lastPlayHadSuperKnockdownFx = false;
                            queuedFx = true;
                        }
                        else if (shakeNow)
                            TriggerTableShake(shakeSuper);
                        else if (!playedLimpiaFx && ev.Message != null
                                 && ev.Message.IndexOf("limpia", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            // Limpia después del vuelo (mesa vacía), no en la cola pre-captura.
                            deferredLimpiaFx = true;
                            playedLimpiaFx = true;
                            lastPlayHadLimpiaFx = true;
                        }
                        break;
                    case "DealOccurred":
                        if (sfx != null && !newRoundPending) sfx.PlayDeal();
                        break;
                    case "TurnStarted":
                    case "RoundEnded":
                        break;
                }

                // Efecto / cooldown de ítems viven en MatchSimulation.Items.
            }

            RefreshItemSlotUseVisuals();
            while (history.Count > 40) history.RemoveAt(0);
            if (queuedFx && !deferFx) PumpFxQueue();
        }

        /// <summary>
        /// DEBUG Play: dos ítems al azar en los Powerups del jugador.
        /// No modifica ItemSlot0/1 del equipo.
        /// </summary>
        public bool DebugRandomizeLocalMatchItems(ItemDefinition slot0, ItemDefinition slot1, out string message)
        {
            message = string.Empty;
            if (!Application.isPlaying)
            {
                message = "Solo en Play.";
                return false;
            }

            if (slot0 == null || slot1 == null)
            {
                message = "Faltan ítems para randomizar.";
                return false;
            }

            if (ui == null || ui.ItemSlot0 == null || ui.ItemSlot1 == null)
            {
                message = "Faltan los Powerups del jugador.";
                return false;
            }

            ui.ItemSlot0.SetPlayMatchOverride(slot0);
            ui.ItemSlot1.SetPlayMatchOverride(slot1);
            if (simulation != null && simulation.Items != null && simulation.Items.IsAwaitingTarget)
                simulation.Apply(new CancelItemTargetCommand());
            if (simulation != null && simulation.Items != null)
                simulation.Items.ResetTeamSlots(TeamId.Us);
            RefreshItemSlotUseVisuals();
            message = "Ítems de esta partida: " + slot0.ResolvedDisplayName
                + " / " + slot1.ResolvedDisplayName + ".";
            feedback = message;
            RefreshUI();
            return true;
        }

        private void ClearLocalPlayItemOverrides()
        {
            if (ui != null && ui.ItemSlot0 != null)
                ui.ItemSlot0.ClearPlayMatchOverride();
            if (ui != null && ui.ItemSlot1 != null)
                ui.ItemSlot1.ClearPlayMatchOverride();
        }

        private void WireItemSlots()
        {
            rivalLoadout = rivalTeam != null ? rivalTeam.RivalLoadout() : null;
            WireOneItemSlot(ui != null ? ui.ItemSlot0 : null, playerTeam, ItemSlotId.Slot0);
            WireOneItemSlot(ui != null ? ui.ItemSlot1 : null, playerTeam, ItemSlotId.Slot1);
            // Los del rival solo se miran: sin click, con hover.
            WireOneItemSlot(ui != null ? ui.RivalItemSlot0 : null, rivalTeam, ItemSlotId.Slot0);
            WireOneItemSlot(ui != null ? ui.RivalItemSlot1 : null, rivalTeam, ItemSlotId.Slot1);
            RefreshItemSlotUseVisuals();
        }

        private void WireOneItemSlot(ItemSlotView slot, TeamDefinition team, ItemSlotId slotId)
        {
            if (slot == null) return;
            bool rival = IsRivalItemSlot(slot);
            slot.RivalSide = rival;
            slot.OwnerTeam = team;
            slot.SlotId = slotId;
            slot.UseClicked -= OnItemSlotUseClicked;
            if (!rival) slot.UseClicked += OnItemSlotUseClicked;
            slot.EnableMatchHover(ui);
            ItemDefinition item = team == null ? null
                : rival ? RivalItemAt((int)slotId) : team.GetItemSlot(slotId);
            if (!rival && Application.isPlaying && slot.PlayMatchOverride != null && team == playerTeam)
                item = slot.PlayMatchOverride;
            if (item != null)
                slot.Apply(item, applyMaskBoxFromFraming: true);
            else if (Application.isPlaying)
                slot.ClearPlayItem();
            slot.SetHudIconState(ItemHudIconState.Available);
        }

        private void OnItemSlotUseClicked(ItemSlotView slot)
        {
            if (slot == null || simulation == null || IsRivalItemSlot(slot)) return;
            if (HandleTableFlipClick(slot)) return;
            if (HandleItemBlockClick(slot)) return;
            if (HandleCardBlockClick(slot)) return;
            if (paused || resolving) return;

            ItemDefinition item = slot.LastAppliedItem;
            if (item == null && slot.PlayMatchOverride != null)
                item = slot.PlayMatchOverride;
            if (item == null)
            {
                TeamDefinition owner = slot.ResolveOwnerTeam();
                item = owner != null ? owner.GetItemSlot(slot.SlotId) : null;
            }
            if (item == null)
            {
                feedback = "Sin ítem en este Powerup.";
                RefreshUI();
                return;
            }

            if (item.PassiveAmulet)
            {
                feedback = "El amuleto es pasivo y no se activa con click.";
                RefreshUI();
                return;
            }

            if (simulation.Items != null && simulation.Items.IsAwaitingTarget)
            {
                List<MatchEvent> cancelEvents = simulation.Apply(new CancelItemTargetCommand());
                ReadEvents(cancelEvents, deferFx: false);
                feedback = "Elección cancelada.";
                RefreshUI();
                return;
            }

            TeamId team = TeamForItemSlot(slot);
            int slotIndex = (int)ItemMath.ClampSlot(slot.SlotId);
            if (team == TeamId.Us && !PlayerHasTurnForItems)
            {
                feedback = "Los ítems del equipo solo se usan en tu turno.";
                RefreshItemSlotUseVisuals();
                RefreshUI();
                return;
            }

            SeatId activator = team == TeamId.Us ? SeatId.Player : simulation.State.CurrentSeat;
            if (team == TeamId.Them
                && activator != SeatId.RivalA
                && activator != SeatId.RivalB)
                activator = SeatId.RivalA;
            bool cleanseHeals = CleanseWouldHeal(item, team);
            List<MatchEvent> events = simulation.Apply(
                new UseItemCommand(
                    team,
                    slotIndex,
                    item.ResolvedEffectKind,
                    item.ResolvedEffectDurationTurns,
                    item.ResolvedExtraCaidaDamage,
                    item.HasCooldown,
                    item.ResolvedCooldownKind,
                    item.ResolvedCooldownCount,
                    item.ResolvedCaidaMultiplier,
                    item.ResolvedEffectDurationUnit,
                    item.ResolvedHealHp,
                    item.ResolvedCartonCardsRequired,
                    item.ResolvedCartonStrikeDamage)
                    .WithActivatingSeat(activator)
                    .WithStatus(item.ResolvedEstado, item.ResolvedPoisonDamagePerTurn, item.ResolvedPoisonAmount)
                    .WithPoisonDuration(item.ResolvedPoisonDurationRounds)
                    .WithCleanseFallbackHeal(item.ResolvedCleanseFallbackHealHp));

            bool illegal = false;
            if (events != null)
            {
                for (int i = 0; i < events.Count; i++)
                {
                    if (events[i] != null && events[i].Kind == "IllegalCommand")
                        illegal = true;
                }
            }

            if (illegal)
            {
                if (item.HasCardSwapEffect && simulation.State.Table.Count == 0)
                    feedback = "No hay cartas en la mesa. El ítem no se gasta.";
                else if (item.HasTableFaceDownEffect && simulation.Items.IsAvailable(team, slotIndex))
                    feedback = TableFlipText(TableFlipUnavailableText);
                else if (item.HasHandRefreshEffect)
                    feedback = "No se puede renovar la mano ahora. El ítem no se gasta.";
                else if ((item.HasHpRecoverEffect || cleanseHeals) && simulation.State.GetHp(team) >= simulation.State.MaxHp)
                    feedback = "El HP del equipo ya está al máximo. El ítem no se gasta.";
                else if (item.HasCartonStrikeEffect
                    && simulation.State.GetCarton(team).Count < item.ResolvedCartonCardsRequired)
                    feedback = "El cartón no tiene suficientes cartas. El ítem no se gasta.";
                else if (item.HasStatusCleanseEffect
                    && (item.ResolvedEstado == TeamStatusKind.None
                        || !simulation.Statuses.Has(team, item.ResolvedEstado)))
                    feedback = "El equipo no tiene ese estado. El ítem no se gasta.";
                else if (item.HasStatusOnCaidaEffect && item.ResolvedEstado == TeamStatusKind.None)
                    feedback = "El ítem no tiene un Estado elegido. No se gasta.";
                else if (team == TeamId.Us && simulation.State.CurrentSeat != SeatId.Player)
                    feedback = "Los ítems del equipo solo se usan en tu turno.";
                else
                    feedback = "Ítem no disponible (efecto o cooldown).";
                RefreshItemSlotUseVisuals();
                RefreshUI();
                return;
            }

            ReadEvents(events, deferFx: false);
            RefreshItemSlotUseVisuals();
            if (item.HasHandRefreshEffect)
            {
                feedback = item.ResolvedDisplayName + ": mano renovada.";
            }
            else if (item.HasHpRecoverEffect || cleanseHeals)
            {
                feedback = item.ResolvedDisplayName + ": el equipo recupera +"
                    + (cleanseHeals ? item.ResolvedCleanseFallbackHealHp : item.ResolvedHealHp) + " HP.";
            }
            else if (item.HasCartonStrikeEffect)
            {
                feedback = item.ResolvedDisplayName + ": gasta "
                    + item.ResolvedCartonCardsRequired + " cartas de cartón y el rival pierde "
                    + item.ResolvedCartonStrikeDamage + " HP.";
            }
            else if (item.HasCardSwapEffect)
            {
                feedback = simulation.Items.IsAwaitingTableCard
                    ? "Elegí una carta de la mesa."
                    : item.ResolvedDisplayName + " cancelado.";
            }
            else if (item.HasCardRevealEffect)
            {
                feedback = simulation.Items.IsAwaitingTarget
                    ? "Elegí un personaje (no vos) para revelar su mano."
                    : item.ResolvedDisplayName + " cancelado.";
            }
            else if (item.HasTableFaceDownEffect)
            {
                feedback = item.ResolvedDisplayName + " activado.";
            }
            else if (item.HasStatusOnCaidaEffect)
            {
                feedback = item.ResolvedDisplayName + ": una caída aplica "
                    + TeamStatusMath.DisplaySpanish(item.ResolvedEstado) + ".";
            }
            else if (item.HasStatusCleanseEffect)
            {
                feedback = item.ResolvedDisplayName + ": quita "
                    + TeamStatusMath.DisplaySpanish(item.ResolvedEstado) + ".";
            }
            else if (item.HasCaidaBonusEffect)
            {
                feedback = item.ResolvedDisplayName + ": caída +"
                    + item.ResolvedExtraCaidaDamage;
                if (ItemEffectMath.IsCaidaMultiplierActive(item.ResolvedCaidaMultiplier))
                    feedback += ", luego ×" + item.ResolvedCaidaMultiplier;
                feedback += " durante " + item.ResolvedEffectDurationTurns + " turno(s).";
            }
            else if (simulation.PendingSeatUse != null)
            {
                feedback = "Elegí un personaje.";
            }
            else
            {
                feedback = "Ítem usado.";
            }

            history.Add(item.ResolvedDisplayName + " — usado.");
            while (history.Count > 40) history.RemoveAt(0);
            RefreshUI();
        }

        private bool IsRivalItemSlot(ItemSlotView slot)
        {
            return slot != null && ui != null && (slot == ui.RivalItemSlot0 || slot == ui.RivalItemSlot1);
        }

        private TeamId TeamForItemSlot(ItemSlotView slot)
        {
            return IsRivalItemSlot(slot) ? TeamId.Them : TeamId.Us;
        }

        private void WireSeatItemTarget(SeatItemTargetView target)
        {
            if (target == null) return;
            target.Clicked -= OnSeatItemTargetClicked;
            target.Clicked += OnSeatItemTargetClicked;
            target.SetTargeting(false);
        }

        private void TryChooseCardSwapAt(Vector2 screen)
        {
            if (simulation == null || simulation.Items == null) return;
            if (PointerOverItemSlot(ui != null ? ui.ItemSlot0 : null, screen)
                || PointerOverItemSlot(ui != null ? ui.ItemSlot1 : null, screen))
                return;

            if (simulation.Items.IsAwaitingTableCard)
            {
                Guid? tableId = HitTestTableCard(screen);
                if (!tableId.HasValue) return;
                List<MatchEvent> events = simulation.Apply(new ChooseItemTableCardCommand(tableId.Value));
                ReadEvents(events, deferFx: false);
                if (simulation.Items.IsAwaitingHandCard
                    && simulation.Items.PendingActivatingSeat != SeatId.Player)
                {
                    FinishNonPlayerCardSwap();
                    return;
                }

                feedback = simulation.Items.IsAwaitingHandCard
                    ? "Elegí una carta de tu mano."
                    : "Esa carta de la mesa no se puede elegir.";
                RefreshUI();
                return;
            }

            if (!simulation.Items.IsAwaitingHandCard) return;
            if (simulation.Items.PendingActivatingSeat != SeatId.Player)
            {
                feedback = "El rival elige la carta de su mano.";
                RefreshUI();
                return;
            }

            Guid? handId = HitTestHandCardForSwap(screen);
            if (!handId.HasValue) return;
            List<MatchEvent> swapped = simulation.Apply(new ChooseItemHandCardCommand(handId.Value));
            bool illegal = false;
            if (swapped != null)
            {
                for (int i = 0; i < swapped.Count; i++)
                {
                    if (swapped[i] != null && swapped[i].Kind == "IllegalCommand")
                        illegal = true;
                }
            }

            ReadEvents(swapped, deferFx: false);
            feedback = illegal
                ? "Esa carta de la mano no se puede intercambiar."
                : "Cartas intercambiadas.";
            RefreshItemSlotUseVisuals();
            RefreshUI();
        }

        private void FinishNonPlayerCardSwap()
        {
            if (simulation == null || simulation.Items == null) return;
            SeatState activator = simulation.State.GetSeat(simulation.Items.PendingActivatingSeat);
            if (activator == null || activator.Hand.Count == 0)
            {
                simulation.Apply(new CancelItemTargetCommand());
                feedback = "No hay carta en la mano de quien activa. El ítem no se gasta.";
                RefreshUI();
                return;
            }

            List<MatchEvent> swapped = simulation.Apply(new ChooseItemHandCardCommand(activator.Hand[0].Id));
            bool illegal = false;
            if (swapped != null)
            {
                for (int i = 0; i < swapped.Count; i++)
                {
                    if (swapped[i] != null && swapped[i].Kind == "IllegalCommand")
                        illegal = true;
                }
            }

            ReadEvents(swapped, deferFx: false);
            feedback = illegal
                ? "Esa carta de la mano no se puede intercambiar."
                : activator.DisplayName + " intercambia una carta con la mesa.";
            RefreshItemSlotUseVisuals();
            RefreshUI();
        }

        private Guid? HitTestTableCard(Vector2 screen)
        {
            if (tableGrid == null || simulation == null) return null;
            for (int i = tableGrid.childCount - 1; i >= 0; i--)
            {
                Transform child = tableGrid.GetChild(i);
                if (child == null || !child.name.StartsWith("Table card ")) continue;
                RectTransform rect = child as RectTransform;
                if (rect == null) continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(rect, screen, null))
                    continue;
                Guid id;
                if (Guid.TryParse(child.name.Substring("Table card ".Length), out id))
                    return id;
            }

            if (tableSlots == null) return null;
            for (int s = 0; s < tableSlots.Length; s++)
            {
                RectTransform slot = tableSlots[s];
                if (slot == null) continue;
                for (int i = slot.childCount - 1; i >= 0; i--)
                {
                    Transform child = slot.GetChild(i);
                    if (child == null || !child.name.StartsWith("Table card ")) continue;
                    RectTransform rect = child as RectTransform;
                    if (rect == null) continue;
                    if (!RectTransformUtility.RectangleContainsScreenPoint(rect, screen, null))
                        continue;
                    Guid id;
                    if (Guid.TryParse(child.name.Substring("Table card ".Length), out id))
                        return id;
                }
            }

            return null;
        }

        private Guid? HitTestHandCardForSwap(Vector2 screen)
        {
            if (handContent == null || handVisuals.Count == 0) return null;
            float cardSize = CardSpriteGm * GmScale;
            float half = cardSize * 0.5f;
            for (int i = handVisuals.Count - 1; i >= 0; i--)
            {
                HandCardVisual visual = handVisuals[i];
                if (visual.Rect == null) continue;
                Vector2 local;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(handContent, screen, null, out local))
                    continue;
                float left = visual.BaseX - half;
                float right = visual.BaseX + half;
                float top = visual.BaseY + half;
                float bottom = visual.BaseY - half;
                if (local.x >= left && local.x <= right && local.y >= bottom && local.y <= top)
                    return visual.CardId;
            }

            return null;
        }

        private void ApplyGuarandaTableVisual(RectTransform root, Guid cardId)
        {
            if (root == null) return;
            bool targeting = simulation != null && simulation.Items != null
                && (simulation.Items.IsAwaitingTableCard || simulation.Items.IsAwaitingHandCard);
            Guid selectedId;
            bool selected = targeting
                && simulation.Items.TryGetPendingTableCard(out selectedId)
                && selectedId == cardId;
            SetNamedChildActive(root, "GuarandaTint", targeting);
            SetNamedChildActive(root, "GuarandaSelected", selected);
        }

        private void ApplyGuarandaHandVisual(HandCardVisual visual)
        {
            if (visual == null || visual.Rect == null) return;
            bool choosing = simulation != null && simulation.Items != null
                && simulation.Items.IsAwaitingHandCard
                && simulation.Items.PendingActivatingSeat == SeatId.Player;
            SetNamedChildActive(visual.Rect, "GuarandaSelect", choosing);
        }

        private static void SetNamedChildActive(Transform root, string childName, bool active)
        {
            if (root == null) return;
            Transform child = TwoFaceCardVisual.FindPart(root, childName);
            if (child == null) return;
            if (child.gameObject.activeSelf != active)
                child.gameObject.SetActive(active);
        }

        /// <summary>True si Limpiar estado va a curar porque el equipo no tiene ese estado.</summary>
        private bool CleanseWouldHeal(ItemDefinition item, TeamId team)
        {
            return item.HasStatusCleanseEffect
                && item.ResolvedCleanseFallbackHealHp > 0
                && item.ResolvedEstado != TeamStatusKind.None
                && simulation.Statuses != null
                && !simulation.Statuses.Has(team, item.ResolvedEstado);
        }

        /// <summary>True si conviene guardar la limpieza porque el contrario aún puede aplicar ese Estado.</summary>
        private bool AiHoldsCleanse(ItemDefinition item, TeamId team, int slot)
        {
            int userSeats = 0;
            foreach (SeatState seat in simulation.State.Seats)
                if (seat.Team == team && RivalSeatMayUse(item, seat.Id)) userSeats |= 1 << (int)seat.Id;

            TeamId other = team == TeamId.Us ? TeamId.Them : TeamId.Us;
            var opposing = new AiStatusItem[ItemMath.SlotsPerTeam];
            for (int i = 0; i < opposing.Length; i++)
            {
                ItemDefinition source = TeamItemAt(other, i);
                if (source == null || source.PassiveAmulet || !source.HasStatusOnCaidaEffect) continue;
                if (source.ResolvedEstado == TeamStatusKind.Poison && source.ResolvedPoisonDamagePerTurn <= 0) continue;
                opposing[i] = AiStatusItemOf(source);
            }
            return AiCleanseMath.ShouldHold(simulation, team, slot, AiStatusItemOf(item), userSeats, opposing);
        }

        private static AiStatusItem AiStatusItemOf(ItemDefinition item)
        {
            return new AiStatusItem(item.ResolvedEffectKind, item.ResolvedEstado, item.HasCooldown,
                item.ResolvedCooldownKind, item.ResolvedCooldownCount);
        }

        private bool TryAiStatusCleanse(SeatState current)
        {
            if (current == null || simulation == null || simulation.Items == null || simulation.Statuses == null)
                return false;
            if (current.Team != TeamId.Them) return false;

            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                ItemDefinition item = RivalItemAt(slot);
                if (!RivalSeatMayUse(item, current.Id)) continue;
                if (item == null || !item.HasStatusCleanseEffect) continue;
                if (item.ResolvedEstado == TeamStatusKind.None) continue;
                bool heals = CleanseWouldHeal(item, current.Team);
                if (heals ? simulation.State.GetHp(current.Team) >= simulation.State.MaxHp
                    : !simulation.Statuses.Has(current.Team, item.ResolvedEstado)) continue;
                if (!simulation.Items.IsAvailable(current.Team, slot)) continue;
                if (heals && item.AiHoldCleanse && AiHoldsCleanse(item, current.Team, slot)) continue;
                if (RivalPoisonBlocksCleanse(current, item)) continue;

                List<MatchEvent> used = simulation.Apply(
                    new UseItemCommand(
                        current.Team,
                        slot,
                        item.ResolvedEffectKind,
                        item.ResolvedEffectDurationTurns,
                        item.ResolvedExtraCaidaDamage,
                        item.HasCooldown,
                        item.ResolvedCooldownKind,
                        item.ResolvedCooldownCount,
                        item.ResolvedCaidaMultiplier,
                        item.ResolvedEffectDurationUnit,
                        item.ResolvedHealHp,
                        item.ResolvedCartonCardsRequired,
                        item.ResolvedCartonStrikeDamage)
                        .WithActivatingSeat(current.Id)
                        .WithStatus(item.ResolvedEstado, item.ResolvedPoisonDamagePerTurn, item.ResolvedPoisonAmount)
                        .WithCleanseFallbackHeal(item.ResolvedCleanseFallbackHealHp));
                bool illegal = false;
                if (used != null)
                {
                    for (int i = 0; i < used.Count; i++)
                    {
                        if (used[i] != null && used[i].Kind == "IllegalCommand")
                            illegal = true;
                    }
                }

                if (illegal) continue;
                ReadEvents(used, deferFx: false);
                feedback = heals
                    ? current.DisplayName + " recupera HP del equipo."
                    : current.DisplayName + " quita "
                        + TeamStatusMath.DisplaySpanish(item.ResolvedEstado) + ".";
                MarkRivalItemUsed(slot);
                RefreshItemSlotUseVisuals();
                RefreshUI();
                return true;
            }

            return false;
        }

        private bool TryAiHandRefresh(SeatState current)
        {
            if (current == null || simulation == null || simulation.Items == null) return false;
            if (current.Team != TeamId.Them) return false;
            if (current.Hand.Count == 0) return false;

            TeamDefinition team = rivalTeam;
            if (team == null) return false;

            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                ItemDefinition item = RivalItemAt(slot);
                if (!RivalSeatMayUse(item, current.Id)) continue;
                if (item == null || !item.HasHandRefreshEffect) continue;
                if (!simulation.Items.IsAvailable(current.Team, slot)) continue;

                List<MatchEvent> used = simulation.Apply(
                    new UseItemCommand(
                        current.Team,
                        slot,
                        item.ResolvedEffectKind,
                        item.ResolvedEffectDurationTurns,
                        item.ResolvedExtraCaidaDamage,
                        item.HasCooldown,
                        item.ResolvedCooldownKind,
                        item.ResolvedCooldownCount,
                        item.ResolvedCaidaMultiplier,
                        item.ResolvedEffectDurationUnit,
                        item.ResolvedHealHp,
                        item.ResolvedCartonCardsRequired,
                        item.ResolvedCartonStrikeDamage).WithActivatingSeat(current.Id));
                bool illegal = false;
                if (used != null)
                {
                    for (int i = 0; i < used.Count; i++)
                    {
                        if (used[i] != null && used[i].Kind == "IllegalCommand")
                            illegal = true;
                    }
                }

                if (illegal) continue;
                ReadEvents(used, deferFx: false);
                feedback = current.DisplayName + " renueva su mano.";
                MarkRivalItemUsed(slot);
                RefreshItemSlotUseVisuals();
                RefreshUI();
                return true;
            }

            return false;
        }

        private bool TryAiHpRecover(SeatState current)
        {
            if (current == null || simulation == null || simulation.Items == null) return false;
            if (current.Team != TeamId.Them) return false;
            if (simulation.State.GetHp(current.Team) >= simulation.State.MaxHp) return false;

            TeamDefinition team = rivalTeam;
            if (team == null) return false;

            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                ItemDefinition item = RivalItemAt(slot);
                if (!RivalSeatMayUse(item, current.Id)) continue;
                if (item == null || !item.HasHpRecoverEffect) continue;
                if (!simulation.Items.IsAvailable(current.Team, slot)) continue;

                List<MatchEvent> used = simulation.Apply(
                    new UseItemCommand(
                        current.Team,
                        slot,
                        item.ResolvedEffectKind,
                        item.ResolvedEffectDurationTurns,
                        item.ResolvedExtraCaidaDamage,
                        item.HasCooldown,
                        item.ResolvedCooldownKind,
                        item.ResolvedCooldownCount,
                        item.ResolvedCaidaMultiplier,
                        item.ResolvedEffectDurationUnit,
                        item.ResolvedHealHp,
                        item.ResolvedCartonCardsRequired,
                        item.ResolvedCartonStrikeDamage).WithActivatingSeat(current.Id));
                bool illegal = false;
                if (used != null)
                {
                    for (int i = 0; i < used.Count; i++)
                    {
                        if (used[i] != null && used[i].Kind == "IllegalCommand")
                            illegal = true;
                    }
                }

                if (illegal) continue;
                ReadEvents(used, deferFx: false);
                feedback = current.DisplayName + " recupera HP del equipo.";
                MarkRivalItemUsed(slot);
                RefreshItemSlotUseVisuals();
                RefreshUI();
                return true;
            }

            return false;
        }

        private bool TryAiCartonStrike(SeatState current)
        {
            if (current == null || simulation == null || simulation.Items == null) return false;
            if (current.Team != TeamId.Them) return false;

            TeamDefinition team = rivalTeam;
            if (team == null) return false;

            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                ItemDefinition item = RivalItemAt(slot);
                if (!RivalSeatMayUse(item, current.Id)) continue;
                if (item == null || !item.HasCartonStrikeEffect) continue;
                if (!simulation.Items.IsAvailable(current.Team, slot)) continue;
                if (simulation.State.GetCarton(current.Team).Count < item.ResolvedCartonCardsRequired)
                    continue;

                List<MatchEvent> used = simulation.Apply(
                    new UseItemCommand(
                        current.Team,
                        slot,
                        item.ResolvedEffectKind,
                        item.ResolvedEffectDurationTurns,
                        item.ResolvedExtraCaidaDamage,
                        item.HasCooldown,
                        item.ResolvedCooldownKind,
                        item.ResolvedCooldownCount,
                        item.ResolvedCaidaMultiplier,
                        item.ResolvedEffectDurationUnit,
                        item.ResolvedHealHp,
                        item.ResolvedCartonCardsRequired,
                        item.ResolvedCartonStrikeDamage).WithActivatingSeat(current.Id));
                bool illegal = false;
                if (used != null)
                {
                    for (int i = 0; i < used.Count; i++)
                    {
                        if (used[i] != null && used[i].Kind == "IllegalCommand")
                            illegal = true;
                    }
                }

                if (illegal) continue;
                ReadEvents(used, deferFx: false);
                feedback = current.DisplayName + " gasta cartón y daña al rival.";
                MarkRivalItemUsed(slot);
                RefreshItemSlotUseVisuals();
                RefreshUI();
                return true;
            }

            return false;
        }

        private bool TryAiCardSwap(SeatState current)
        {
            if (current == null || simulation == null || simulation.Items == null) return false;
            if (current.Team != TeamId.Them) return false;
            if (simulation.State.Table.Count == 0 || current.Hand.Count == 0) return false;
            Card tableCard = simulation.State.Table.Find(
                c => !simulation.Items.IsFaceDownFor(c.Id, current.Team));
            if (tableCard == null) return false;

            TeamDefinition team = current.Team == TeamId.Us ? playerTeam : rivalTeam;
            if (team == null) return false;

            for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
            {
                ItemDefinition item = RivalItemAt(slot);
                if (!RivalSeatMayUse(item, current.Id)) continue;
                if (item == null || !item.HasCardSwapEffect) continue;
                if (!simulation.Items.IsAvailable(current.Team, slot)) continue;

                List<MatchEvent> used = simulation.Apply(
                    new UseItemCommand(
                        current.Team,
                        slot,
                        item.ResolvedEffectKind,
                        item.ResolvedEffectDurationTurns,
                        item.ResolvedExtraCaidaDamage,
                        item.HasCooldown,
                        item.ResolvedCooldownKind,
                        item.ResolvedCooldownCount,
                        item.ResolvedCaidaMultiplier,
                        item.ResolvedEffectDurationUnit,
                        item.ResolvedHealHp,
                        item.ResolvedCartonCardsRequired,
                        item.ResolvedCartonStrikeDamage).WithActivatingSeat(current.Id));
                if (!simulation.Items.IsAwaitingTableCard) continue;

                Card handCard = current.Hand[0];
                simulation.Apply(new ChooseItemTableCardCommand(tableCard.Id));
                List<MatchEvent> swapped = simulation.Apply(new ChooseItemHandCardCommand(handCard.Id));
                ReadEvents(used, deferFx: false);
                ReadEvents(swapped, deferFx: false);
                feedback = current.DisplayName + " intercambia una carta con la mesa.";
                MarkRivalItemUsed(slot);
                RefreshItemSlotUseVisuals();
                RefreshUI();
                return true;
            }

            return false;
        }

        private void TryChooseItemTargetAt(Vector2 screen)
        {
            if (ui == null) return;
            // El asiento del compañero tapa los Powerup: un click ahí cancela o reusa, no elige.
            if (PointerOverItemSlot(ui.ItemSlot0, screen) || PointerOverItemSlot(ui.ItemSlot1, screen))
                return;
            // Un personaje válido gana si su caja se cruza con la de otro.
            if (simulation != null && simulation.PendingSeatUse != null)
            {
                if (simulation.CanChooseSeatTarget(SeatId.Partner) && TrySeatTarget(ui.PartnerItemTarget, screen)) return;
                if (simulation.CanChooseSeatTarget(SeatId.RivalA) && TrySeatTarget(ui.RivalAItemTarget, screen)) return;
                if (simulation.CanChooseSeatTarget(SeatId.RivalB) && TrySeatTarget(ui.RivalBItemTarget, screen)) return;
            }
            if (TrySeatTarget(ui.PartnerItemTarget, screen)) return;
            if (TrySeatTarget(ui.RivalAItemTarget, screen)) return;
            TrySeatTarget(ui.RivalBItemTarget, screen);
        }

        private static bool PointerOverItemSlot(ItemSlotView slot, Vector2 screen)
        {
            if (slot == null) return false;
            RectTransform rect = slot.transform as RectTransform;
            if (rect == null) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(rect, screen, null);
        }

        private bool TrySeatTarget(SeatItemTargetView target, Vector2 screen)
        {
            if (target == null) return false;
            RectTransform rect = target.transform as RectTransform;
            if (rect == null) return false;
            if (!RectTransformUtility.RectangleContainsScreenPoint(rect, screen, null))
                return false;
            OnSeatItemTargetClicked(target.Seat);
            return true;
        }

        private void OnSeatItemTargetClicked(SeatId seat)
        {
            if (simulation == null || paused || resolving) return;
            if (simulation.Items == null || !simulation.Items.IsAwaitingTarget) return;
            if (ChoosingCardBlockTarget)
            {
                ChooseCardBlockTarget(seat);
                return;
            }
            if (seat == SeatId.Player)
            {
                feedback = "No podés elegirte a vos.";
                RefreshUI();
                return;
            }

            bool reveal = simulation.Items.PendingKind == ItemEffectKind.CardReveal;
            List<MatchEvent> events = simulation.Apply(new ChooseItemTargetCommand(seat));
            bool illegal = false;
            if (events != null)
            {
                for (int i = 0; i < events.Count; i++)
                {
                    if (events[i] != null && events[i].Kind == "IllegalCommand")
                        illegal = true;
                }
            }

            if (illegal)
            {
                feedback = "Ese asiento no se puede elegir.";
                RefreshUI();
                return;
            }

            ReadEvents(events, deferFx: false);
            feedback = reveal ? "Mano y hold revelados." : "Ítem usado.";
            RefreshUI();
        }

        private void RefreshHandReveal()
        {
            bool targeting = simulation != null
                && simulation.Items != null
                && simulation.Items.IsAwaitingTarget;
            bool seatChoice = targeting && simulation.PendingSeatUse != null;
            SetSeatTargeting(ui != null ? ui.PartnerItemTarget : null,
                seatChoice ? simulation.CanChooseSeatTarget(SeatId.Partner) : targeting);
            SetSeatTargeting(ui != null ? ui.RivalAItemTarget : null,
                seatChoice ? simulation.CanChooseSeatTarget(SeatId.RivalA) : targeting);
            SetSeatTargeting(ui != null ? ui.RivalBItemTarget : null,
                seatChoice ? simulation.CanChooseSeatTarget(SeatId.RivalB) : targeting);

            RefreshOneHandReveal(ui != null ? ui.PartnerHandReveal : null, SeatId.Partner);
            RefreshOneHandReveal(ui != null ? ui.RivalAHandReveal : null, SeatId.RivalA);
            RefreshOneHandReveal(ui != null ? ui.RivalBHandReveal : null, SeatId.RivalB);
        }

        private static void SetSeatTargeting(SeatItemTargetView target, bool targeting)
        {
            if (target != null)
                target.SetTargeting(targeting);
        }

        /// <summary>Cada fila se decide por separado: pueden verse varias manos a la vez.</summary>
        private void RefreshOneHandReveal(HandRevealRowView row, SeatId seat)
        {
            if (row == null) return;
            bool revealed = simulation != null && simulation.Items != null
                && !newRoundPending && simulation.Items.IsSeatRevealed(seat);
            if (!revealed)
            {
                if (simulation != null && ShowBlockedRivalHand && activeCardBack != null && !newRoundPending
                    && simulation.Items.BlockedCardCount(seat) > 0)
                    row.ShowHand(simulation.State.GetSeat(seat), simulation.Items, BlockedCardDarkening, activeCardBack);
                else
                    row.Hide();
                return;
            }

            row.ShowHand(simulation.State.GetSeat(seat), simulation.Items, BlockedCardDarkening);
        }

        private void RefreshItemSlotUseVisuals()
        {
            RefreshOneItemSlotUseVisual(ui != null ? ui.ItemSlot0 : null);
            RefreshOneItemSlotUseVisual(ui != null ? ui.ItemSlot1 : null);
            RefreshOneItemSlotUseVisual(ui != null ? ui.RivalItemSlot0 : null);
            RefreshOneItemSlotUseVisual(ui != null ? ui.RivalItemSlot1 : null);
        }

        private void RefreshOneItemSlotUseVisual(ItemSlotView slot)
        {
            if (slot == null) return;
            bool available = true;
            bool effectActive = false;
            bool blocked = ShowsItemBlock(slot);
            slot.SetBlockedMark(blocked);
            if (simulation != null && simulation.Items != null)
            {
                TeamId team = TeamForItemSlot(slot);
                int slotIndex = (int)ItemMath.ClampSlot(slot.SlotId);
                bool windowHeld = StatusWindowHeld(team, slotIndex);
                available = !windowHeld && simulation.Items.IsAvailable(team, slotIndex);
                effectActive = windowHeld || simulation.Items.IsEffectActive(team, slotIndex)
                    || AwaitsFaceDownThrow(team, slotIndex)
                    || ShowsBlocking(team, slotIndex)
                    || ShowsCardBlocking(team, slotIndex)
                    || ShowsRivalItemUse(team, slotIndex);
                // Mientras un ítem espera objetivo, otro click en cualquier slot cancela la elección.
                slot.SetHoverGrowth(ItemHoverMath.AllowsGrowth(
                    effectActive, simulation.Items.IsAwaitingTarget, ui.ItemHoverGrowsWhileActive));
                bool playerSlot = slot == ui.ItemSlot0 || slot == ui.ItemSlot1;
                bool rivalSlot = team == TeamId.Them;
                ItemDefinition item = TeamItemAt(team, slotIndex);
                slot.SetCooldownMark(ItemCooldownMath.ShowsCooldownMark(
                    item != null, !windowHeld && simulation.Items.IsOnCooldown(team, slotIndex),
                    ItemUsedInShownTurn(team, slotIndex), blocked));
                // Ambos lados comparten estados; cada uno sigue su propio turno.
                if (blocked || ((playerSlot || rivalSlot)
                    && ItemCooldownMath.PlayerSlotLooksInactive(
                        item != null,
                        rivalSlot ? RivalHasTurnForItems(item) : PlayerHasTurnForItems, available,
                        BlockedTableFlipItem(team, slotIndex) != null || ItemBlockLooksUnavailable(team, item)
                            || CardBlockLooksUnavailable(team, item),
                        effectActive, ui.ItemKeepActiveLookOffTurn)))
                {
                    slot.SetInactive(ui.ItemInactiveTint, ui.ItemInactiveOpacity);
                    return;
                }
            }
            else
                slot.SetCooldownMark(false);

            slot.SetHudIconState(ItemCooldownMath.ResolveHudIconState(effectActive, available));
        }

        /// <summary>
        /// Criterio: mensajes del personaje en Seat Player (jugador local humano).
        /// Victoria → sus Victory Messages; derrota → sus Defeat Messages.
        /// Así la línea es la voz del personaje que controla el jugador, no del rival.
        /// </summary>
        private string ResolveMatchEndedMessage()
        {
            MatchResult result = simulation != null ? simulation.State.Result : MatchResult.None;
            CharacterDefinition localCharacter = CharacterForSeat(SeatId.Player);
            string characterId = localCharacter != null ? localCharacter.ResolvedId : null;
            if (characterId != lastResultMessageCharacterId)
            {
                lastResultMessageCharacterId = characterId;
                lastVictoryMessageIndex = -1;
                lastDefeatMessageIndex = -1;
            }

            IList<string> characterPool = null;
            IList<string> globalPool = null;
            int lastIndex = -1;
            if (result == MatchResult.Victory)
            {
                characterPool = localCharacter != null ? localCharacter.ResolvedVictoryMessages() : null;
                globalPool = resultMessages != null ? resultMessages.VictoryMessages : null;
                lastIndex = lastVictoryMessageIndex;
            }
            else if (result == MatchResult.Defeat)
            {
                characterPool = localCharacter != null ? localCharacter.ResolvedDefeatMessages() : null;
                globalPool = resultMessages != null ? resultMessages.DefeatMessages : null;
                lastIndex = lastDefeatMessageIndex;
            }
            else
                return string.Empty;

            System.Random rng = aiRandom;
            string text = MatchResultMessageMath.PickWithFallbacks(
                result,
                characterPool,
                globalPool,
                lastIndex,
                max => rng.Next(max),
                out int chosen);
            if (result == MatchResult.Victory)
                lastVictoryMessageIndex = chosen;
            else
                lastDefeatMessageIndex = chosen;
            return text;
        }

        private SeatId InferActingSeat(List<MatchEvent> events)
        {
            if (events == null || events.Count == 0) return SeatId.Player;

            string playerName = SeatDisplayName(SeatId.Player);
            string partnerName = SeatDisplayName(SeatId.Partner);
            string rivalAName = SeatDisplayName(SeatId.RivalA);
            string rivalBName = SeatDisplayName(SeatId.RivalB);

            int playedCount = 0;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind == "CardPlayed" && !string.IsNullOrEmpty(events[i].Message))
                    playedCount++;
            }

            if (playedCount <= 0) return SeatId.Player;

            string[] messages = new string[playedCount];
            int w = 0;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind != "CardPlayed" || string.IsNullOrEmpty(events[i].Message)) continue;
                messages[w++] = events[i].Message;
            }

            return MatchKnockdownSeatMath.InferActingSeatFromEvents(
                messages, playerName, partnerName, rivalAName, rivalBName);
        }

        private string SeatDisplayName(SeatId seat)
        {
            if (simulation == null || simulation.State == null) return null;
            SeatState s = simulation.State.GetSeat(seat);
            return s != null ? s.DisplayName : null;
        }

        private void QueueKnockdownFx(SeatId seat, bool fromHold)
        {
            if (presentation == null || fx == null) return;

            // Misma resolución visible que F5 / portraits: cast → PreviewCharacter → library.
            CharacterDefinition character;
            Sprite legacyPortrait;
            ResolveKnockdownBannerArt(seat, out character, out legacyPortrait);

            bool shake = pendingKnockdownTableShake;
            bool shakeSuper = pendingKnockdownTableShakeSuper;
            pendingKnockdownTableShake = false;
            pendingKnockdownTableShakeSuper = false;
            pendingFx.Enqueue(() =>
            {
                SetResolving(true, "fx-knockdown");
                System.Action onImpact = () =>
                {
                    // Solo mesa shake al impacto. Daño UI / HP visual al llegar al montón.
                    if (shake) TriggerTableShake(shakeSuper);
                };
                System.Action onFrame03 = StartDeferredCaptureMotionOnFrame03;
                // Posición: carta objetivo (+ offset editable). SFX de caída en el impacto del VFX.
                fx.PlayKnockdown(
                    presentation,
                    fromHold,
                    character,
                    legacyPortrait,
                    pendingKnockdownImpactPos,
                    fromHold ? superCaidaVfxOffsetCanvas : caidaVfxOffsetCanvas,
                    caidaImpactSfxNorm,
                    onImpact,
                    OnFxFinished,
                    onFrame03);
            });
        }

        /// <summary>
        /// Arte del banner de caída: cast del equipo del actor (sin TestSeat override),
        /// si no PreviewCharacter del mask, si no library.
        /// </summary>
        private void ResolveKnockdownBannerArt(
            SeatId seat,
            out CharacterDefinition character,
            out Sprite legacyPortrait)
        {
            character = null;
            legacyPortrait = null;

            // Sin TestSeatCharacter: evita que TestSeat=Player + Lombriz pinte el banner de Dante.
            CharacterDefinition cast = MatchCastResolver.CharacterFromTeamCast(
                playerTeam, rivalTeam, seat);
            CharacterDefinition seatPreview = SeatPreviewCharacter(seat);

            CharacterArtSet artSet = presentation != null ? presentation.GetCharacter(seat) : null;
            Sprite librarySprite = null;
            if (presentation != null)
            {
                string characterId = cast != null
                    ? cast.ResolvedId
                    : presentation.GetCharacterId(seat);
                // Panel/PanelHold legacy retirados: solo KnockdownBanner de library.
                librarySprite = presentation.ResolveKnockdownBanner(characterId, seat);
            }

            bool hasLibraryVisual = MatchFxDebugMath.LibraryHasVisual(
                false,
                false,
                artSet != null && artSet.KnockdownBanner != null,
                librarySprite != null);

            bool castUsesMaster = CharacterArtResolve.UsesMasterArtPipeline(cast);
            bool castHasArt = cast != null && SeatPortraitResolveMath.HasAnyCharacterArt(
                cast.MasterArt != null,
                cast.HoldArt != null,
                cast.Portrait != null,
                cast.PortraitHold != null);

            MatchFxDebugBannerSource source = MatchFxDebugMath.ChooseBannerSource(
                cast != null,
                castUsesMaster,
                castHasArt,
                seatPreview != null,
                hasLibraryVisual);

            switch (source)
            {
                case MatchFxDebugBannerSource.CastCharacter:
                    character = cast;
                    if (!CharacterArtResolve.UsesMasterArtPipeline(character))
                    {
                        legacyPortrait = character != null && character.KnockdownBanner != null
                            ? character.KnockdownBanner
                            : character != null ? character.Portrait : null;
                        if (legacyPortrait == null)
                            legacyPortrait = librarySprite;
                    }
                    break;
                case MatchFxDebugBannerSource.SeatPreviewCharacter:
                    character = seatPreview;
                    if (!CharacterArtResolve.UsesMasterArtPipeline(character))
                    {
                        legacyPortrait = character != null && character.KnockdownBanner != null
                            ? character.KnockdownBanner
                            : character != null ? character.Portrait : null;
                        if (legacyPortrait == null)
                            legacyPortrait = librarySprite;
                    }
                    break;
                case MatchFxDebugBannerSource.LibraryLegacySprite:
                    legacyPortrait = librarySprite;
                    break;
            }
        }

        private CharacterDefinition SeatPreviewCharacter(SeatId seat)
        {
            SeatWidgets widget = seats != null ? seats[(int)seat] : null;
            if (widget != null && widget.PortraitMask != null)
                return widget.PortraitMask.PreviewCharacter;
            return null;
        }

        private void QueueLimpiaFx()
        {
            if (presentation == null || fx == null) return;
            pendingFx.Enqueue(() =>
            {
                SetResolving(true, "fx-limpia");
                // GM: VFX limpia 90 f → luego −2 + HIT LIMPIA (merge si callout fresco).
                fx.PlayLimpia(presentation, () =>
                {
                    CommitLimpiaVisualDamage();
                    OnFxFinished();
                });
            });
        }

        private void EnqueueDamageFeedbackFromEvent(string message, bool deferFx)
        {
            bool targetUs;
            int amount;
            string reason;
            if (!HitCalloutRules.TryParseDamageDealt(message, out targetUs, out amount, out reason))
                return;

            string kind = HitCalloutRules.KindFromDamageReason(reason);
            string breakdown = string.Empty;
            int chainBonus = 0;
            int chainIdx = reason.IndexOf("(+", System.StringComparison.Ordinal);
            if (chainIdx >= 0)
            {
                int numStart = chainIdx + 2;
                int numEnd = numStart;
                while (numEnd < reason.Length && char.IsDigit(reason[numEnd])) numEnd++;
                if (numEnd > numStart)
                    int.TryParse(reason.Substring(numStart, numEnd - numStart), out chainBonus);
            }
            if (chainBonus > 0 && (kind == HitCalloutRules.KindCaida || kind == HitCalloutRules.KindCaidaHold))
            {
                int baseDmg = kind == HitCalloutRules.KindCaidaHold
                    ? CaptureRules.SuperKnockdownDamage
                    : CaptureRules.KnockdownDamage;
                breakdown = HitCalloutRules.FormatCaidaBreakdown(baseDmg, 0, chainBonus);
            }

            PendingDamageFx fxItem = new PendingDamageFx
            {
                TargetUs = targetUs,
                Amount = amount,
                Kind = kind,
                Breakdown = breakdown
            };

            if (kind == HitCalloutRules.KindCaida || kind == HitCalloutRules.KindCaidaHold)
                pendingKnockdownDamageFx = fxItem;
            else if (kind == HitCalloutRules.KindLimpia)
                pendingLimpiaDamageFx = fxItem;
            else if (!deferFx)
                PlayDamageFeedback(fxItem);
            else
                pendingImmediateDamageFx.Add(fxItem);
        }

        private void FlushPendingKnockdownDamageFeedback()
        {
            CommitKnockdownVisualDamage();
            FlushImmediateDamageFeedback();
        }

        private void FlushPendingLimpiaDamageFeedback()
        {
            CommitLimpiaVisualDamage();
            FlushImmediateDamageFeedback();
        }

        private void FlushImmediateDamageFeedback()
        {
            for (int i = 0; i < pendingImmediateDamageFx.Count; i++)
                PlayDamageFeedback(pendingImmediateDamageFx[i]);
            pendingImmediateDamageFx.Clear();
        }

        private void PlayDamageFeedback(PendingDamageFx item, bool refreshHp = true)
        {
            RectTransform healthTarget = item.TargetUs
                ? (hpUsLabel != null ? hpUsLabel.rectTransform : null)
                : (hpThemLabel != null ? hpThemLabel.rectTransform : null);

            if (item.Kind != HitCalloutRules.KindVeneno
                && damageFeedback != null && ShouldUseDamageParticle(item.Kind) && healthTarget != null)
            {
                WireDamageShakeTargets();
                damageParticleSequencesPending++;
                bool started = damageFeedback.PlayDamageTravel(
                    ResolveDamageParticleSource(item.Kind), item.TargetUs, healthTarget,
                    () => CompleteDamageParticleFeedback(item, healthTarget),
                    ResolveDamageParticleHoldAtSource(item.Kind));
                if (started) return;
                damageParticleSequencesPending--;
            }

            ApplyVisualDamageValue(item);
            if (refreshHp) RefreshUI();
            if (damageFeedback == null) return;
            WireDamageShakeTargets();
            damageFeedback.PlayDamage(item.TargetUs, item.Amount, item.Kind, item.Breakdown, healthTarget);
            if (refreshHp && damageFeedback.WaitingPoison(item.TargetUs) > 0) RefreshHpLabels();
        }

        /// <summary>Veneno cuyo badge espera: la vida mostrada baja recién cuando aparece.</summary>
        private int HeldPoisonHp(TeamId team)
        {
            return damageFeedback != null ? damageFeedback.WaitingPoison(team == TeamId.Us) : 0;
        }

        private void RefreshHpLabels()
        {
            if (simulation == null || hpUsLabel == null) return;
            MatchState state = simulation.State;
            hpUsLabel.text = (HpVisualCommitMath.ResolveDisplay(
                hpDisplayLocked, lockedHpUs, state.GetHp(TeamId.Us)) + HeldPoisonHp(TeamId.Us)).ToString();
            hpThemLabel.text = (HpVisualCommitMath.ResolveDisplay(
                hpDisplayLocked, lockedHpThem, state.GetHp(TeamId.Them)) + HeldPoisonHp(TeamId.Them)).ToString();
        }

        private float ResolveDamageParticleHoldAtSource(string kind)
        {
            if (IsKnockdownDamageKind(kind))
                return Mathf.Max(HoldAfterImpactSeconds, CaptureImpactSpinSeconds);

            return damageFeedback != null && damageFeedback.Settings != null
                ? damageFeedback.Settings.DamageParticleHoldAtSourceSec
                : 0.35f;
        }

        private void CompleteDamageParticleFeedback(PendingDamageFx item, RectTransform healthTarget)
        {
            ApplyVisualDamageValue(item);
            RefreshUI();
            if (damageFeedback != null)
            {
                WireDamageShakeTargets();
                damageFeedback.PlayDamage(
                    item.TargetUs, item.Amount, item.Kind, item.Breakdown, healthTarget, playHitspark: false);
            }

            damageParticleSequencesPending = Mathf.Max(0, damageParticleSequencesPending - 1);
            if (damageParticleSequencesPending > 0) return;
            System.Action continuation = afterDamageParticleSequences;
            afterDamageParticleSequences = null;
            if (continuation != null) continuation();
        }

        private void ApplyVisualDamageValue(PendingDamageFx item)
        {
            if (!hpDisplayLocked) return;
            if (item.TargetUs)
                lockedHpUs = HpVisualCommitMath.AfterDamage(lockedHpUs, item.Amount);
            else
                lockedHpThem = HpVisualCommitMath.AfterDamage(lockedHpThem, item.Amount);
        }

        private bool DeferUntilDamageParticlesFinish(System.Action continuation)
        {
            if (damageParticleSequencesPending <= 0) return false;
            afterDamageParticleSequences += continuation;
            return true;
        }

        private static bool ShouldUseDamageParticle(string kind)
        {
            return kind == HitCalloutRules.KindCaida
                || kind == HitCalloutRules.KindCaidaHold
                || kind == HitCalloutRules.KindCaidaYLimpia
                || kind == HitCalloutRules.KindCaidaHoldYLimpia
                || kind == HitCalloutRules.KindLimpia
                || kind == HitCalloutRules.KindCartonPower;
        }

        private static bool IsKnockdownDamageKind(string kind)
        {
            return kind == HitCalloutRules.KindCaida
                || kind == HitCalloutRules.KindCaidaHold
                || kind == HitCalloutRules.KindCaidaYLimpia
                || kind == HitCalloutRules.KindCaidaHoldYLimpia;
        }

        private Vector2 ResolveDamageParticleSource(string kind)
        {
            if (IsKnockdownDamageKind(kind))
                return pendingKnockdownImpactPos;
            if (tableGrid != null) return AnchoredInRoot(tableGrid);
            if (arenaTable != null) return AnchoredInRoot(arenaTable.rectTransform);
            return Vector2.zero;
        }

        private void WireDamageShakeTargets()
        {
            if (damageFeedback == null) return;

            // Retratos del equipo (jugador no tiene panel): Us = Partner; Them = RivalA+RivalB.
            List<RectTransform> us = new List<RectTransform>(2);
            List<RectTransform> them = new List<RectTransform>(4);
            if (seats != null)
            {
                for (int i = 0; i < seats.Length; i++)
                {
                    SeatWidgets w = seats[i];
                    if (w == null || w.Portrait == null) continue;
                    RectTransform rt = w.Portrait.rectTransform;
                    SeatId id = (SeatId)i;
                    if (id == SeatId.Partner) us.Add(rt);
                    else if (id == SeatId.RivalA || id == SeatId.RivalB) them.Add(rt);
                    // También el root del panel si el Portrait es hijo (sacude el casillero).
                    if (w.Portrait.transform.parent is RectTransform parentRt)
                    {
                        if (id == SeatId.Partner && !us.Contains(parentRt)) us.Add(parentRt);
                        if ((id == SeatId.RivalA || id == SeatId.RivalB) && !them.Contains(parentRt))
                            them.Add(parentRt);
                    }
                }
            }
            damageFeedback.UsPortraitShakeTargets = us.ToArray();
            damageFeedback.ThemPortraitShakeTargets = them.ToArray();

            if (handVisuals != null && handVisuals.Count > 0)
            {
                List<RectTransform> hands = new List<RectTransform>(handVisuals.Count);
                for (int i = 0; i < handVisuals.Count; i++)
                {
                    if (handVisuals[i] != null && handVisuals[i].Rect != null)
                        hands.Add(handVisuals[i].Rect);
                }
                damageFeedback.SetHandShakeTargets(hands.ToArray());
            }
            else
                damageFeedback.SetHandShakeTargets(null);

            if (presentation != null && presentation.VfxHitspark != null && presentation.VfxHitspark.Length > 0)
                damageFeedback.HitsparkFrames = presentation.VfxHitspark;
            damageFeedback.SetDamageParticleFrames(
                presentation != null ? presentation.VfxDamageParticle1Hit : null,
                presentation != null ? presentation.VfxDamageParticle2Hit : null,
                canvasRoot);
        }

        private void PumpFxQueue()
        {
            if (resolving || pendingFx.Count == 0) return;
            System.Action next = pendingFx.Dequeue();
            next();
            RefreshUI();
        }

        private void OnFxFinished()
        {
            // Una caída con captura puede iniciar su movimiento antes de que termine el VFX.
            if (motionRunning) return;
            if (DeferUntilDamageParticlesFinish(OnFxFinished)) return;

            if (pendingFx.Count > 0)
            {
                SetResolving(false, "fx-chain-next");
                PumpFxQueue();
                return;
            }

            // Tras FX de caída: recién entonces el vuelo de cartas (orden GM).
            if (deferredCaptureMotion != null)
            {
                System.Action capture = deferredCaptureMotion;
                deferredCaptureMotion = null;
                SetResolving(true, "deferred-capture-after-fx");
                capture();
                return;
            }

            BeginTurnPause();
        }

        private void StartDeferredCaptureMotionOnFrame03()
        {
            if (pendingKnockdownDamageFx.HasValue)
            {
                PendingDamageFx item = pendingKnockdownDamageFx.Value;
                pendingKnockdownDamageFx = null;
                PlayDamageFeedback(item, refreshHp: false);
            }

            for (int i = 0; i < pendingImmediateDamageFx.Count;)
            {
                PendingDamageFx item = pendingImmediateDamageFx[i];
                if (!IsKnockdownDamageKind(item.Kind))
                {
                    i++;
                    continue;
                }
                pendingImmediateDamageFx.RemoveAt(i);
                PlayDamageFeedback(item, refreshHp: false);
            }

            if (deferredCaptureMotion == null) return;
            System.Action capture = deferredCaptureMotion;
            deferredCaptureMotion = null;
            capture();
        }

        private void CacheTableShakeBases()
        {
            if (tableShakeBasesCached) return;
            if (arenaTable != null)
                arenaTableBasePos = arenaTable.rectTransform.anchoredPosition;
            if (tableGrid != null)
                tableGridBasePos = tableGrid.anchoredPosition;
            tableShakeBasesCached = true;
        }

        private void TriggerTableShake(bool superCaida)
        {
            if (!TableShakeEnabled) return;
            CacheTableShakeBases();
            float intensityGm = superCaida ? TableShakeSuperIntensityGm : TableShakeIntensityGm;
            float duration = superCaida ? TableShakeSuperDurationSec : TableShakeDurationSec;
            if (intensityGm <= 0f || duration <= 0f) return;
            float intensity = intensityGm * GmScale;
            // Si ya hay shake, refuerza al máximo y reinicia timer (GM max intensidad).
            if (intensity > tableShakeIntensity) tableShakeIntensity = intensity;
            tableShakeDuration = duration;
            tableShakeTimer = duration;
        }

        private void TickTableShake()
        {
            if (!TableShakeEnabled && tableShakeTimer <= 0f) return;
            CacheTableShakeBases();

            if (tableShakeTimer <= 0f)
            {
                if (arenaTable != null)
                    arenaTable.rectTransform.anchoredPosition = arenaTableBasePos;
                if (tableGrid != null)
                    tableGrid.anchoredPosition = tableGridBasePos;
                return;
            }

            tableShakeTimer -= Time.deltaTime;
            float force = TableShakeMath.CurrentForce(tableShakeIntensity, Mathf.Max(0f, tableShakeTimer), tableShakeDuration);
            Vector2 offset = new Vector2(
                TableShakeMath.AxisOffset(force, UnityEngine.Random.Range(-1f, 1f)),
                TableShakeMath.AxisOffset(force, UnityEngine.Random.Range(-1f, 1f)));

            if (tableShakeTimer <= 0f)
            {
                tableShakeTimer = 0f;
                tableShakeIntensity = 0f;
                offset = Vector2.zero;
            }

            if (arenaTable != null)
                arenaTable.rectTransform.anchoredPosition = arenaTableBasePos + offset;
            if (tableGrid != null)
                tableGrid.anchoredPosition = tableGridBasePos + offset;
        }

        private RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void ClearHandCards()
        {
            if (handContent == null) return;
            for (int i = handContent.childCount - 1; i >= 0; i--)
            {
                Transform child = handContent.GetChild(i);
                if (ui != null && ui.HoldSlotMarker != null && child == ui.HoldSlotMarker)
                    continue;
                Destroy(child.gameObject);
            }
        }

        private static Card FindInHand(SeatState seat, Guid id)
        {
            for (int i = 0; i < seat.Hand.Count; i++)
                if (seat.Hand[i].Id == id) return seat.Hand[i];
            return null;
        }

        private static Color Hex(string value)
        {
            Color color;
            ColorUtility.TryParseHtmlString(value, out color);
            return color;
        }
    }
}
