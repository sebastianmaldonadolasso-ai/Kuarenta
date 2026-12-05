using System;
using System.Collections.Generic;
using Malandro.App;
using Malandro.Core;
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
    public sealed class MalandroMatchView : MonoBehaviour
    {
        [Header("Escena / prefabs (no construir UI en runtime)")]
        [SerializeField] private MatchUiRefs ui;
        [SerializeField] private MatchLayoutSettings layout;
        [SerializeField] private GameObject handCardPrefab;
        [SerializeField] private GameObject tableCardPrefab;

        // Copiados desde MatchLayoutSettings en Start (editables vía SO).
        private float GmScale = 0.5f;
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
        private float TurnPauseSeconds = 2f;
        private float TurnPauseExtraKnockdownSec = 0.35f;
        private float TurnPauseExtraLimpiaSec = 0.5f;
        private float CaptureStopPauseSec = 8f / 60f;
        private float CaptureImpactPauseSec = 20f / 60f;
        private float HoldPreviewSpeed = 0.9f;
        private int HoldPreviewLoopStart = 6;
        private float HoldPreviewLoopSpeed = 5f / 60f;
        private float HoldPreviewShakeDuration = 0.18f;
        private float HoldPreviewShakeAmountGm = 10f;
        private Vector2 HoldSpritePivot = new Vector2(358f / 611f, (592f - 391f) / 592f);
        private Vector2 HoldSelectedPivot = new Vector2(0.5f, (592f - 369.5f) / 592f);
        private Vector2 HoldGlowSize = new Vector2(611f, 592f);
        private float HoldSelectedAnimSpeed = 8f / 60f;
        private float HoldSlotOffsetExtra = 1.35f;
        private float HoldSlotLiftGm = 50f;
        private Vector2 HandShadowOffset = new Vector2(5f, -17f);
        private Vector2 TableShadowOffset = new Vector2(1f, -2.5f);

        private static readonly Color Gold = Hex("#D8B56D");
        private static readonly Color Ivory = Hex("#F4ECD8");
        private static readonly Color Red = Hex("#B94C48");

        private MatchSimulation simulation;
        private CardArtLibrary art;
        private MatchPresentationLibrary presentation;
        private MatchSfxPlayer sfx;
        private MatchFxOverlay fx;
        private Font uiFont;
        private readonly System.Random aiRandom = new System.Random();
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
        private bool lastPlayHadLimpiaFx;
        private float turnPauseTimer;
        private float tableShakeTimer;
        private float tableShakeDuration = 0.3f;
        private float tableShakeIntensity;
        private Vector2 arenaTableBasePos;
        private Vector2 tableGridBasePos;
        private bool tableShakeBasesCached;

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
            public SeatId Seat;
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
            public bool InHold;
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

        private void Start()
        {
            SettingsStore.Load();
            CacheLayoutFromSettings();
            art = Resources.Load<CardArtLibrary>("Malandro/CardArtLibrary");
            presentation = Resources.Load<MatchPresentationLibrary>("Malandro/MatchPresentationLibrary");
            uiFont = presentation != null && presentation.HudFont != null
                ? presentation.HudFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            simulation = new MatchSimulation();
            feedback = I18nStub.T("match.feedback.select");
            aiTimer = SettingsStore.CpuTurnDelaySeconds;
            sfx = gameObject.GetComponent<MatchSfxPlayer>();
            if (sfx == null) sfx = gameObject.AddComponent<MatchSfxPlayer>();
            sfx.Initialize(presentation);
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
            RefreshUI();
        }

        private void CacheLayoutFromSettings()
        {
            if (layout == null)
                layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
            if (layout == null) return;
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
            TableShakeEnabled = layout.TableShakeEnabled;
            TableShakeIntensityGm = layout.TableShakeIntensityGm;
            TableShakeDurationSec = layout.TableShakeDurationSec;
            TableShakeSuperIntensityGm = layout.TableShakeSuperIntensityGm;
            TableShakeSuperDurationSec = layout.TableShakeSuperDurationSec;
            TurnPauseSeconds = layout.TurnPauseSeconds;
            TurnPauseExtraKnockdownSec = layout.TurnPauseExtraKnockdownSec;
            TurnPauseExtraLimpiaSec = layout.TurnPauseExtraLimpiaSec;
            CaptureStopPauseSec = layout.CaptureStopPauseSec > 0f
                ? layout.CaptureStopPauseSec
                : CaptureCollectMath.DefaultStopPauseSec;
            CaptureImpactPauseSec = layout.CaptureImpactPauseSec > 0f
                ? layout.CaptureImpactPauseSec
                : CaptureCollectMath.DefaultImpactPauseSec;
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

            seats[(int)SeatId.Partner] = BuildSeatWidgets(
                SeatId.Partner, ui.PartnerPortrait,
                ref ui.PartnerFrame, ref ui.PartnerArrow, ref ui.PartnerThinkBubble, ref ui.PartnerLight);
            seats[(int)SeatId.RivalA] = BuildSeatWidgets(
                SeatId.RivalA, ui.RivalAPortrait,
                ref ui.RivalAFrame, ref ui.RivalAArrow, ref ui.RivalAThinkBubble, ref ui.RivalALight);
            seats[(int)SeatId.RivalB] = BuildSeatWidgets(
                SeatId.RivalB, ui.RivalBPortrait,
                ref ui.RivalBFrame, ref ui.RivalBArrow, ref ui.RivalBThinkBubble, ref ui.RivalBLight);
            ApplyScoreHudLayout();

            throwOriginPlayer = ui.ThrowOriginPlayer;
            throwOriginPartner = ui.ThrowOriginPartner;
            throwOriginRivalA = ui.ThrowOriginRivalA;
            throwOriginRivalB = ui.ThrowOriginRivalB;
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
            fx.Build(canvasRoot, uiFont, layout);
            fx.ApplySettings(layout);

            float cardSize = CardSpriteGm * GmScale;
            RectTransform flightRoot = ui.FlightLayerRoot != null ? ui.FlightLayerRoot : canvasRoot;
            flightLayer = new CardFlightLayer(flightRoot, cardSize, HandShadowOffset);
            if (pauseOverlay != null) pauseOverlay.SetActive(false);
            if (historyPanelRoot != null)
                historyPanelRoot.SetActive(SettingsStore.Current.Gameplay.ShowMatchHistory);
            return true;
        }

        private void WireButtonHover(Button button)
        {
            if (button == null) return;
            RectTransform rect = button.transform as RectTransform;
            if (rect == null) return;
            EventTrigger trigger = button.GetComponent<EventTrigger>();
            if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();
            trigger.triggers.Clear();
            EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => rect.localScale = Vector3.one * ButtonHoverScale);
            trigger.triggers.Add(enter);
            EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => rect.localScale = Vector3.one);
            trigger.triggers.Add(exit);
        }

        private void OnDestroy()
        {
            Cursor.visible = true;
        }

        private void Update()
        {
            TickMotionDelay();
            if (flightLayer != null) flightLayer.Tick(Time.deltaTime);
            TickTableShake();
            TickTurnPause();
            UpdateCursor();
            TickHandHover();
            HandleKeyboard();
            HandlePointer();
            TickAi();
        }

        private SeatWidgets BuildSeatWidgets(
            SeatId seat, Image portrait,
            ref Image frameRef, ref Image arrowRef, ref Image thinkRef, ref Image lightRef)
        {
            SeatWidgets widgets = new SeatWidgets { Seat = seat, Portrait = portrait };
            if (portrait == null) return widgets;

            ApplySeatRootLayout(portrait.rectTransform, seat, turnActive: false);
            portrait.preserveAspect = false; // mismo footprint que back/light (paridad GM)

            CharacterArtSet artSet = presentation != null ? presentation.GetCharacter(seat) : null;
            Sprite frameSprite = artSet != null && artSet.PanelBack != null
                ? artSet.PanelBack
                : (presentation != null
                    ? (seat == SeatId.Partner ? presentation.FrameAlly : presentation.FrameRival)
                    : null);
            Sprite arrowSprite = artSet != null && artSet.PanelArrow != null
                ? artSet.PanelArrow
                : (presentation != null
                    ? (seat == SeatId.Partner ? presentation.ArrowAlly : presentation.ArrowRival)
                    : null);
            Sprite lightSprite = artSet != null && artSet.PanelLight != null
                ? artSet.PanelLight
                : (presentation != null
                    ? (seat == SeatId.Partner ? presentation.LightAlly : presentation.LightRival)
                    : null);
            Sprite thinkSprite = presentation != null ? presentation.ThinkBubble : null;

            RectTransform seatRt = portrait.rectTransform;

            // Brick back: hermano justo detrás del asiento, mismo rect.
            widgets.Frame = EnsureSeatLayer(
                ref frameRef, seatRt, seat + "_Back", frameSprite,
                SeatLayerKind.SiblingBehind, Vector2.zero, seatRt.sizeDelta);
            // Marco de color (ch_*_l): hijo encima del retrato, siempre visible.
            widgets.Light = EnsureSeatLayer(
                ref lightRef, seatRt, "Light", lightSprite,
                SeatLayerKind.ChildFill, Vector2.zero, Vector2.zero);
            if (widgets.Light != null)
            {
                widgets.Light.color = Color.white;
                widgets.Light.enabled = lightSprite != null;
                widgets.Light.preserveAspect = false;
            }

            float ax, ay;
            SeatHudLayoutMath.GetArrowLocalTopLeft(seat, seatRt.sizeDelta.x, seatRt.sizeDelta.y, out ax, out ay);
            widgets.Arrow = EnsureSeatLayer(
                ref arrowRef, seatRt, "Arrow", arrowSprite,
                SeatLayerKind.ChildTopLeft,
                new Vector2(ax, -ay),
                new Vector2(SeatHudLayoutMath.ArrowW, SeatHudLayoutMath.ArrowH));
            if (widgets.Arrow != null) widgets.Arrow.enabled = false;

            float tx, ty;
            bool mirror;
            SeatHudLayoutMath.GetThinkLocalTopLeft(seat, seatRt.sizeDelta.x, out tx, out ty, out mirror);
            float bw = SeatHudLayoutMath.ThinkBubbleNativeW * SeatHudLayoutMath.ThinkScale;
            float bh = SeatHudLayoutMath.ThinkBubbleNativeH * SeatHudLayoutMath.ThinkScale;
            Vector2 thinkPos = mirror
                ? new Vector2(tx, -ty) // pivote top-right: x = borde derecho local
                : new Vector2(tx, -ty);
            widgets.ThinkBubble = EnsureSeatLayer(
                ref thinkRef, seatRt, "Think", thinkSprite,
                mirror ? SeatLayerKind.ChildTopRight : SeatLayerKind.ChildTopLeft,
                thinkPos, new Vector2(bw, bh));
            if (widgets.ThinkBubble != null)
            {
                widgets.ThinkBubble.enabled = false;
                widgets.ThinkBubble.rectTransform.localScale = mirror
                    ? new Vector3(-1f, 1f, 1f)
                    : Vector3.one;
            }

            return widgets;
        }

        private void ApplySeatRootLayout(RectTransform seatRt, SeatId seat, bool turnActive)
        {
            if (seatRt == null) return;
            float gx, gy, w, h;
            SeatHudLayoutMath.GetSeatRect(seat, turnActive, out gx, out gy, out w, out h);
            float ux, uy;
            SeatHudLayoutMath.ToUnityTopLeft(gx, gy, out ux, out uy);
            seatRt.anchorMin = seatRt.anchorMax = new Vector2(0f, 1f);
            seatRt.pivot = new Vector2(0f, 1f);
            seatRt.anchoredPosition = new Vector2(ux, uy);
            seatRt.sizeDelta = new Vector2(w, h);
        }

        private void ApplyScoreHudLayout()
        {
            if (ui == null) return;
            PlaceScorePanel(ui.HpUsLabel, true);
            PlaceScorePanel(ui.HpThemLabel, false);
        }

        private static void PlaceScorePanel(Text hpLabel, bool us)
        {
            if (hpLabel == null) return;
            // HP number → Score square → Score panel
            RectTransform square = hpLabel.rectTransform.parent as RectTransform;
            RectTransform panel = square != null ? square.parent as RectTransform : null;
            if (panel == null) return;

            float gx = us ? SeatHudLayoutMath.ScoreUsX : SeatHudLayoutMath.ScoreThemX;
            float gy = us ? SeatHudLayoutMath.ScoreUsY : SeatHudLayoutMath.ScoreThemY;
            float ux, uy;
            SeatHudLayoutMath.ToUnityTopLeft(gx, gy, out ux, out uy);
            panel.anchorMin = panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 1f);
            panel.anchoredPosition = new Vector2(ux, uy);
            panel.sizeDelta = new Vector2(SeatHudLayoutMath.ScoreW, SeatHudLayoutMath.ScoreH);

            if (square == null) return;
            float sx = us ? SeatHudLayoutMath.ScoreSquareUsX : SeatHudLayoutMath.ScoreSquareThemX;
            float sy = us ? SeatHudLayoutMath.ScoreSquareUsY : SeatHudLayoutMath.ScoreSquareThemY;
            float sux, suy;
            SeatHudLayoutMath.ToUnityTopLeft(sx, sy, out sux, out suy);
            square.anchorMin = square.anchorMax = new Vector2(0f, 1f);
            square.pivot = new Vector2(0f, 1f);
            square.anchoredPosition = new Vector2(sux, suy);
            square.sizeDelta = new Vector2(SeatHudLayoutMath.ScoreSquareW, SeatHudLayoutMath.ScoreSquareH);
        }

        private enum SeatLayerKind
        {
            SiblingBehind,
            ChildFill,
            ChildTopLeft,
            ChildTopRight
        }

        private static Image EnsureSeatLayer(
            ref Image existing, RectTransform seatRt, string name, Sprite sprite,
            SeatLayerKind kind, Vector2 anchoredPos, Vector2 size)
        {
            if (seatRt == null) return existing;
            Image img = existing;
            if (img == null)
            {
                Transform parent = kind == SeatLayerKind.SiblingBehind
                    ? seatRt.parent
                    : seatRt;
                GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                img = go.GetComponent<Image>();
                img.raycastTarget = false;
                existing = img;
            }
            else if (kind != SeatLayerKind.SiblingBehind && img.transform.parent != seatRt)
            {
                img.transform.SetParent(seatRt, false);
            }

            RectTransform rt = img.rectTransform;
            if (kind == SeatLayerKind.SiblingBehind)
            {
                rt.anchorMin = seatRt.anchorMin;
                rt.anchorMax = seatRt.anchorMax;
                rt.pivot = seatRt.pivot;
                rt.sizeDelta = seatRt.sizeDelta;
                rt.anchoredPosition = seatRt.anchoredPosition;
                int idx = seatRt.GetSiblingIndex();
                img.transform.SetSiblingIndex(idx);
            }
            else if (kind == SeatLayerKind.ChildFill)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.SetAsLastSibling();
            }
            else if (kind == SeatLayerKind.ChildTopLeft)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = anchoredPos;
                rt.sizeDelta = size;
                rt.SetAsLastSibling();
            }
            else // ChildTopRight
            {
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                // anchoredPos.x for mirror is seat-local from left; convert to inset from right.
                float fromRight = seatRt.sizeDelta.x - anchoredPos.x;
                rt.anchoredPosition = new Vector2(-fromRight, anchoredPos.y);
                rt.sizeDelta = size;
                rt.SetAsLastSibling();
            }

            if (sprite != null) img.sprite = sprite;
            img.preserveAspect = kind != SeatLayerKind.ChildFill && kind != SeatLayerKind.SiblingBehind;
            img.enabled = sprite != null;
            img.color = Color.white;
            return img;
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
                if (!simulation.CanPlay(SeatId.Player, hovered.Value)) return;

                Card card = FindInHand(simulation.State.GetSeat(SeatId.Player), hovered.Value);
                pressCardId = hovered;
                pressOptions = simulation.GetCaptureOptions(card, TeamId.Us);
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
            if (simulation.State.Phase != MatchPhase.AwaitingPlay) return;

            SeatState current = simulation.State.GetSeat(simulation.State.CurrentSeat);
            if (current.Controller != ControllerKind.Ai) return;

            aiTimer -= Time.deltaTime;
            if (aiTimer > 0f) return;

            MatchCommand command = EasyAiAgent.Decide(simulation, current.Id, aiRandom);
            if (command != null)
            {
                ApplyCommandWithMotion(command);
                // El ritmo entre jugadas lo marca TurnPauseSeconds (capa de vista).
                aiTimer = 0f;
            }
            else
                aiTimer = Mathf.Max(0.35f, SettingsStore.CpuTurnDelaySeconds);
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
                cursorRect.sizeDelta = new Vector2(64, 64);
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
            if (hovered.HasValue && hovered != lastHoveredCardId && InputGate.AllowsCardPlay(CurrentMode()))
            {
                if (sfx != null) sfx.PlayHover();
            }
            lastHoveredCardId = hovered;
        }

        private Guid? HitTestHandCard(Vector2 screen)
        {
            if (handContent == null || handVisuals.Count == 0) return null;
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

                bool wantHover = visual.Interactive && hovered.HasValue && hovered.Value == visual.CardId;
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
            visual.GlowImage.color = Color.white;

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
            text.fontSize = 38;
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

            hpUsLabel.text = state.GetHp(TeamId.Us).ToString();
            hpThemLabel.text = state.GetHp(TeamId.Them).ToString();
            if (feedbackLabel != null) feedbackLabel.text = feedback;
            if (pauseOverlay != null) pauseOverlay.SetActive(paused);
            if (historyPanelRoot != null)
                historyPanelRoot.SetActive(SettingsStore.Current.Gameplay.ShowMatchHistory);
            if (historyToggleLabel != null)
                historyToggleLabel.text = HistoryToggleCaption();

            RefreshHistory();
            RefreshSeats();
            RefreshTable();
            RefreshHand(CurrentMode());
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

        private void RefreshSeats()
        {
            MatchState state = simulation.State;
            for (int i = 1; i < state.Seats.Length; i++)
            {
                SeatState seat = state.Seats[i];
                SeatWidgets widget = seats[i];
                if (widget == null || widget.Portrait == null || presentation == null) continue;
                CharacterArtSet artSet = presentation.GetCharacter(seat.Id);
                if (artSet == null) continue;
                bool hold = seat.Hold.Card != null;
                widget.Portrait.sprite = hold && artSet.PanelHold != null ? artSet.PanelHold : artSet.Panel;
                widget.Portrait.preserveAspect = false;
                bool isSeatTurn = state.Phase == MatchPhase.AwaitingPlay && state.CurrentSeat == seat.Id;

                ApplySeatRootLayout(widget.Portrait.rectTransform, seat.Id, isSeatTurn);
                SyncSeatBackRect(widget);

                if (widget.Frame != null)
                {
                    Sprite frameSp = artSet.PanelBack != null
                        ? artSet.PanelBack
                        : (seat.Id == SeatId.Partner ? presentation.FrameAlly : presentation.FrameRival);
                    if (frameSp != null) widget.Frame.sprite = frameSp;
                    widget.Frame.enabled = frameSp != null;
                    widget.Frame.preserveAspect = false;
                    widget.Frame.color = Color.white;
                }

                if (widget.Light != null)
                {
                    // GM: ch_*_l siempre encima del retrato.
                    Sprite lightSp = artSet.PanelLight != null
                        ? artSet.PanelLight
                        : (seat.Id == SeatId.Partner ? presentation.LightAlly : presentation.LightRival);
                    if (lightSp != null) widget.Light.sprite = lightSp;
                    widget.Light.enabled = lightSp != null;
                    widget.Light.preserveAspect = false;
                    widget.Light.color = Color.white;
                    widget.Light.transform.SetAsLastSibling();
                }

                if (widget.Arrow != null)
                {
                    Sprite arrowSp = artSet.PanelArrow != null
                        ? artSet.PanelArrow
                        : (seat.Id == SeatId.Partner ? presentation.ArrowAlly : presentation.ArrowRival);
                    if (arrowSp != null) widget.Arrow.sprite = arrowSp;
                    // GM: pico solo en turno activo.
                    widget.Arrow.enabled = isSeatTurn && arrowSp != null;
                    if (widget.Arrow.enabled)
                    {
                        float ax, ay;
                        RectTransform seatRt = widget.Portrait.rectTransform;
                        SeatHudLayoutMath.GetArrowLocalTopLeft(seat.Id, seatRt.sizeDelta.x, seatRt.sizeDelta.y, out ax, out ay);
                        RectTransform art = widget.Arrow.rectTransform;
                        art.anchorMin = art.anchorMax = new Vector2(0f, 1f);
                        art.pivot = new Vector2(0f, 1f);
                        art.anchoredPosition = new Vector2(ax, -ay);
                        art.sizeDelta = new Vector2(SeatHudLayoutMath.ArrowW, SeatHudLayoutMath.ArrowH);
                        art.SetAsLastSibling();
                    }
                }

                if (widget.ThinkBubble != null)
                {
                    if (presentation.ThinkBubble != null)
                        widget.ThinkBubble.sprite = presentation.ThinkBubble;
                    bool thinking = seat.Controller == ControllerKind.Ai
                        && isSeatTurn
                        && turnPauseTimer > 0f
                        && !motionRunning
                        && deferredCaptureMotion == null
                        && pendingFx.Count == 0;
                    widget.ThinkBubble.enabled = thinking && widget.ThinkBubble.sprite != null;
                    if (widget.ThinkBubble.enabled)
                        widget.ThinkBubble.transform.SetAsLastSibling();
                }
            }
        }

        private static void SyncSeatBackRect(SeatWidgets widget)
        {
            if (widget == null || widget.Portrait == null || widget.Frame == null) return;
            RectTransform seatRt = widget.Portrait.rectTransform;
            RectTransform back = widget.Frame.rectTransform;
            back.anchorMin = seatRt.anchorMin;
            back.anchorMax = seatRt.anchorMax;
            back.pivot = seatRt.pivot;
            back.sizeDelta = seatRt.sizeDelta;
            back.anchoredPosition = seatRt.anchoredPosition;
            int idx = seatRt.GetSiblingIndex();
            if (back.GetSiblingIndex() > idx)
                back.SetSiblingIndex(idx);
        }

        private void RefreshTable()
        {
            ClearTableCardVisuals();

            List<Card> cards = simulation.State.Table;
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
            }

            PruneTablePoses(cards);
        }

        private void ClearTableCardVisuals()
        {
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
                cardGo.name = "Table card " + card.ShortName;
            }
            else
            {
                cardGo = new GameObject("Table card " + card.ShortName, typeof(RectTransform));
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
            Transform shadowT = root.Find("Shadow");
            Transform faceT = root.Find("Face");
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
                fp.Append(c.Id).Append(':').Append(c.InHold ? 'H' : 'N').Append(c.HoldReady ? 'R' : '_').Append(';');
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
            if (count == 0) return;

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

            Image image = view.Face != null ? view.Face : view.GetComponentInChildren<Image>();
            if (image == null) image = view.gameObject.AddComponent<Image>();
            image.sprite = art != null ? art.GetFace(card) : null;
            image.preserveAspect = true;
            image.raycastTarget = true;
            if (image.sprite == null) image.color = Ivory;
            if (!canPlay && !inHoldSlot)
                image.color = new Color(image.color.r, image.color.g, image.color.b, 0.55f);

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
            tablePoses.Clear();
            tableArrivalCounter = 0;
            tableShakeTimer = 0f;
            tableShakeIntensity = 0f;
            turnPauseTimer = 0f;
            lastPlayHadKnockdownFx = false;
            lastPlayHadLimpiaFx = false;
            deferredLimpiaFx = false;
            deferredCaptureMotion = null;
            if (flightLayer != null) flightLayer.DestroyAll();
            resolving = false;
            simulation.StartNewMatch();
            history.Clear();
            handFingerprint = "";
            handVisuals.Clear();
            feedback = I18nStub.T("match.feedback.select");
            aiTimer = SettingsStore.CpuTurnDelaySeconds;
            RefreshUI();
        }

        private void ApplyCommandWithMotion(MatchCommand command)
        {
            if (command == null || simulation == null) return;
            SeatId actor = InferCommandSeat(command);
            Dictionary<Guid, CardPose> before = SnapshotCardPoses();
            List<MatchEvent> events = simulation.Apply(command);
            ReadEvents(events, deferFx: true);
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
            RectTransform anchor = team == TeamId.Us ? cartonUsAnchor : cartonThemAnchor;
            if (anchor != null) return AnchoredInRoot(anchor);
            return team == TeamId.Us ? new Vector2(-700f, 350f) : new Vector2(700f, 350f);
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
                TeamId team = InferActingTeam(events);
                // Caída/supercaída: FX primero. Limpia sola: cartas primero (deferredLimpiaFx al final).
                bool waitKnockdownFx = FxBeforeCaptureMotion
                    && MatchFxMath.CaptureWaitsForKnockdownFx(pendingFx.Count > 0);
                if (waitKnockdownFx)
                {
                    deferredCaptureMotion = () => QueueCaptureMotion(before, team, actor);
                    PumpFxQueue();
                    return true;
                }

                QueueCaptureMotion(before, team, actor);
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

        private static TeamId InferActingTeam(List<MatchEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind != "CardPlayed" || string.IsNullOrEmpty(events[i].Message)) continue;
                string msg = events[i].Message;
                if (msg.StartsWith("Rival", StringComparison.Ordinal)) return TeamId.Them;
                return TeamId.Us;
            }
            return TeamId.Us;
        }

        private void BeginMotion()
        {
            resolving = true;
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
            // Limpia: mesa ya vacía → recién ahora el FX (GM tras llegar al cartón).
            if (deferredLimpiaFx)
            {
                deferredLimpiaFx = false;
                lastPlayHadLimpiaFx = true;
                QueueLimpiaFx();
                RefreshUI();
                PumpFxQueue();
                return;
            }
            if (pendingFx.Count > 0)
            {
                resolving = false;
                RefreshUI();
                PumpFxQueue();
                return;
            }
            BeginTurnPause();
        }

        private void BeginTurnPause()
        {
            float extra = TurnPaceMath.ExtraForResolvedPlay(
                lastPlayHadKnockdownFx,
                lastPlayHadLimpiaFx,
                TurnPauseExtraKnockdownSec,
                TurnPauseExtraLimpiaSec);
            lastPlayHadKnockdownFx = false;
            lastPlayHadLimpiaFx = false;
            turnPauseTimer = TurnPaceMath.ResolvePauseSec(TurnPauseSeconds, extra);
            RefreshUI();
            RefreshSeats();
            if (!TurnPaceMath.BlocksNextPlay(false, turnPauseTimer))
            {
                resolving = false;
                return;
            }
            resolving = true;
        }

        private void TickTurnPause()
        {
            if (turnPauseTimer <= 0f) return;
            turnPauseTimer -= Time.deltaTime;
            if (turnPauseTimer > 0f) return;
            turnPauseTimer = 0f;
            resolving = false;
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

            flightLayer.Spawn(sprite, start, startAngle, dest, destAngle, () =>
            {
                hiddenFromHand.Remove(played.Id);
                hiddenFromTable.Remove(played.Id);
                RefreshTable();
                handFingerprint = "";
                RefreshHand(CurrentMode());
                DelayMotion(0.02f, FinishMotion);
            }, CardMotionMath.MoveLerpPerFrame, CardMotionMath.ArriveTablePx, FlightStartScale, 1f);
        }

        private Card FindPlayedToTableCard(Dictionary<Guid, CardPose> before)
        {
            List<Card> table = simulation.State.Table;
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

        private void QueueCaptureMotion(Dictionary<Guid, CardPose> before, TeamId team, SeatId actor)
        {
            // Lead = carta jugada; stops = cartas de mesa en orden de recolección (objetivo → arrastre).
            List<Card> carton = simulation.State.GetCarton(team);
            if (carton.Count == 0)
            {
                if (deferredLimpiaFx)
                {
                    deferredLimpiaFx = false;
                    lastPlayHadLimpiaFx = true;
                    QueueLimpiaFx();
                    PumpFxQueue();
                }
                else
                    RefreshUI();
                return;
            }

            List<CardPose> takenUnordered = new List<CardPose>();
            CardPose leadPose = null;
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

            // Si no hay lead en before (IA), sale del ancla del asiento (GM obtenerOrigenFallback).
            if (leadPose == null)
            {
                leadCard = carton[carton.Count - 1];
                leadPose = new CardPose
                {
                    Id = leadCard.Id,
                    CanvasPos = ThrowOriginCanvas(actor),
                    Angle = RandomFlightStartAngle(),
                    Sprite = art != null ? art.GetFace(leadCard) : null,
                    Rank = leadCard.Rank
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
            List<CardPose> stops = new List<CardPose>(orderedIds.Count);
            for (int i = 0; i < orderedIds.Count; i++)
            {
                CardPose stop;
                if (takenById.TryGetValue(orderedIds[i], out stop))
                    stops.Add(stop);
            }

            Vector2 arriveOff = new Vector2(
                CardMotionMath.CaptureArriveOxGm * GmScale,
                -CardMotionMath.CaptureArriveOyGm * GmScale);
            Vector2 firstStop = stops.Count > 0
                ? stops[0].CanvasPos + arriveOff
                : leadPose.CanvasPos;
            Vector2 cartonDest = CartonCanvas(team);

            for (int i = 0; i < stops.Count; i++)
                hiddenFromTable.Add(stops[i].Id);
            hiddenFromHand.Add(leadPose.Id);

            BeginMotion();
            RefreshHand(CurrentMode());
            RefreshTable();

            CardFlightLayer.Flight lead = null;
            List<CardFlightLayer.Flight> pack = new List<CardFlightLayer.Flight>();

            System.Action flyPackToCarton = null;
            flyPackToCarton = () =>
            {
                if (sfx != null) sfx.PlayCapture();
                int pending = pack.Count;
                if (pending == 0)
                {
                    hiddenFromHand.Clear();
                    hiddenFromTable.Clear();
                    if (flightLayer != null) flightLayer.DestroyAll();
                    FinishMotion();
                    return;
                }
                for (int i = 0; i < pack.Count; i++)
                {
                    CardFlightLayer.Flight f = pack[i];
                    f.FollowLead = false;
                    f.Lead = null;
                    int idx = i;
                    flightLayer.Retarget(f, cartonDest + new Vector2(idx * 6f, -idx * 4f), () =>
                    {
                        pending--;
                        if (pending > 0) return;
                        hiddenFromHand.Clear();
                        hiddenFromTable.Clear();
                        flightLayer.DestroyAll();
                        FinishMotion();
                    });
                }
            };

            System.Action<int> goToStop = null;
            goToStop = stopIndex =>
            {
                if (stopIndex >= stops.Count)
                {
                    DelayMotion(CaptureImpactPauseSec, flyPackToCarton);
                    return;
                }

                CardPose stop = stops[stopIndex];
                Vector2 target = stop.CanvasPos + arriveOff;
                flightLayer.Retarget(lead, target, () =>
                {
                    Vector2 off = new Vector2(
                        UnityEngine.Random.Range(-10f, 10f) * GmScale,
                        UnityEngine.Random.Range(-10f, 10f) * GmScale);
                    pack.Add(flightLayer.SpawnFollower(stop.Sprite, stop.CanvasPos, stop.Angle, lead, off));
                    if (sfx != null) sfx.PlayCapture();
                    DelayMotion(CaptureStopPauseSec, () => goToStop(stopIndex + 1));
                });
            };

            lead = flightLayer.SpawnLead(leadPose.Sprite, leadPose.CanvasPos, leadPose.Angle, firstStop, () =>
            {
                pack.Add(lead);
                if (stops.Count == 0)
                {
                    DelayMotion(CaptureImpactPauseSec, flyPackToCarton);
                    return;
                }

                // Primera parada: la carta sobre la que “cayó”.
                CardPose first = stops[0];
                Vector2 off0 = new Vector2(
                    UnityEngine.Random.Range(-10f, 10f) * GmScale,
                    UnityEngine.Random.Range(-10f, 10f) * GmScale);
                pack.Add(flightLayer.SpawnFollower(first.Sprite, first.CanvasPos, first.Angle, lead, off0));
                if (sfx != null) sfx.PlayCapture();
                DelayMotion(CaptureStopPauseSec, () => goToStop(1));
            }, FlightStartScale, 1f);
        }

        private void QueueDealMotion()
        {
            BeginMotion();
            handFingerprint = "";
            RefreshUI();
            // Cartas ya creadas: empujar DisplayX desde fuera (derecha) y dejar que el lerp las traiga.
            float startX = 1100f;
            for (int i = 0; i < handVisuals.Count; i++)
            {
                HandCardVisual v = handVisuals[i];
                v.DisplayX = startX + i * 24f;
                v.DisplayY = v.BaseY;
                if (v.Rect != null) v.Rect.anchoredPosition = new Vector2(v.DisplayX, v.DisplayY);
            }
            DelayMotion(1.1f, FinishMotion);
        }

        private void ReadEvents(List<MatchEvent> result, bool deferFx = false)
        {
            if (result == null) return;
            bool queuedFx = false;
            bool playedKnockdownFx = false;
            bool playedLimpiaFx = false;
            SeatId bannerSeat = InferActingSeat(result);

            for (int i = 0; i < result.Count; i++)
            {
                MatchEvent ev = result[i];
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
                        if (sfx != null) sfx.PlayCapture();
                        break;
                    case "DamageDealt":
                        if (sfx != null) sfx.PlayDamage();
                        if (TableShakeMath.ShouldShakeForPlayerDamage(ev.Message))
                            TriggerTableShake(TableShakeMath.IsSuperCaidaDamage(ev.Message));
                        if (!playedKnockdownFx && ev.Message != null
                            && ev.Message.IndexOf("supercaída", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            QueueKnockdownFx(bannerSeat, true);
                            playedKnockdownFx = true;
                            lastPlayHadKnockdownFx = true;
                            queuedFx = true;
                        }
                        else if (!playedKnockdownFx && ev.Message != null
                                 && ev.Message.IndexOf("caída", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            QueueKnockdownFx(bannerSeat, false);
                            playedKnockdownFx = true;
                            lastPlayHadKnockdownFx = true;
                            queuedFx = true;
                        }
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
                        if (sfx != null) sfx.PlayDeal();
                        break;
                }
            }
            while (history.Count > 40) history.RemoveAt(0);
            if (queuedFx && !deferFx) PumpFxQueue();
        }

        private SeatId InferActingSeat(List<MatchEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind != "CardPlayed" || string.IsNullOrEmpty(events[i].Message)) continue;
                string msg = events[i].Message;
                if (msg.StartsWith("Jugador", System.StringComparison.Ordinal)) return SeatId.Player;
                if (msg.StartsWith("Compañero", System.StringComparison.Ordinal) || msg.StartsWith("Companero", System.StringComparison.Ordinal)) return SeatId.Partner;
                if (msg.StartsWith("Rival A", System.StringComparison.Ordinal)) return SeatId.RivalA;
                if (msg.StartsWith("Rival B", System.StringComparison.Ordinal)) return SeatId.RivalB;
            }
            return SeatId.Player;
        }

        private void QueueKnockdownFx(SeatId seat, bool fromHold)
        {
            if (presentation == null || fx == null) return;
            // Retrato = personaje que hizo la jugada (character_id GM / asiento).
            string characterId = presentation.GetCharacterId(seat);
            Sprite portrait = presentation.ResolveKnockdownBanner(characterId, seat);
            pendingFx.Enqueue(() =>
            {
                resolving = true;
                // SFX de banner lo dispara el overlay al iniciar la fase Banner (solo HOLD).
                fx.PlayKnockdown(presentation, fromHold, portrait, OnFxFinished);
            });
        }

        private void QueueLimpiaFx()
        {
            if (presentation == null || fx == null) return;
            pendingFx.Enqueue(() =>
            {
                resolving = true;
                fx.PlayLimpia(presentation, OnFxFinished);
            });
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
            if (pendingFx.Count > 0)
            {
                resolving = false;
                PumpFxQueue();
                return;
            }

            // Tras FX de caída: recién entonces el vuelo de cartas (orden GM).
            if (deferredCaptureMotion != null)
            {
                System.Action capture = deferredCaptureMotion;
                deferredCaptureMotion = null;
                resolving = true;
                capture();
                return;
            }

            BeginTurnPause();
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
