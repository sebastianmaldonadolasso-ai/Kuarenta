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
        // GM Partida 3840×2160 → canvas 1920×1080 (escala 0.5).
        private const float GmScale = 0.5f;
        private const float MesaYNorm = 0.37f;
        private const float HandYNorm = 0.85f;
        private const float MesaSpacingGm = 500f;
        private const float HandSpacingGm = 450f;
        private const float CardSpriteGm = 450f;
        // obj_carta Create_0: hover_offset=-80 (GM y↓); move_speed=0.2; visual_inactiva_offset_y=32.
        private const float HoverOffsetGm = -80f;
        private const float InactiveHandOffsetGm = 32f;
        private const float HandMoveLerp = 0.2f;
        private const float HoverHitMarginXGm = 28f;
        private const float HoverHitMarginTopGm = 36f;
        private const float HoverHitMarginBottomGm = 12f;
        private const int HoverBufferMax = 1;
        // obj_cartamesa: select_lift_y → -18; select_scale +0.03 hovered.
        private const float TableSelectLiftGm = -18f;
        private const float TableSelectScaleHovered = 0.06f;
        private const float ButtonHoverScale = 1.06f;
        // spr_card_hold preview (Create_0 / Step_0).
        private const float HoldPreviewSpeed = 0.9f;
        private const int HoldPreviewLoopStart = 6;
        private const float HoldPreviewLoopSpeed = 5f / 60f;
        private const float HoldPreviewShakeDuration = 0.18f;
        private const float HoldPreviewShakeAmountGm = 10f;
        // spr_card_hold origin (716,782) in 1222×1183 → UI pivot (from bottom-left) on half-res art.
        private static readonly Vector2 HoldSpritePivot = new Vector2(358f / 611f, (592f - 391f) / 592f);
        // spr_card_hold_cartaelegida origin (611,739) → half-res pivot.
        private static readonly Vector2 HoldSelectedPivot = new Vector2(0.5f, (592f - 369.5f) / 592f);
        private static readonly Vector2 HoldGlowSize = new Vector2(611f, 592f);
        // GM hold_selected_anim_speed = 8 / room_speed → ~8 fps.
        private const float HoldSelectedAnimSpeed = 8f / 60f;
        // GM: hold a la derecha (((n-1)*0.5)+1.35)*spacing, y = cy-50, angle 0.
        private const float HoldSlotOffsetExtra = 1.35f;
        private const float HoldSlotLiftGm = 50f;
        // GM sombra mano: +10,+34 (Y↓); mesa: +2,+5.
        private static readonly Vector2 HandShadowOffset = new Vector2(10f * GmScale, -34f * GmScale);
        private static readonly Vector2 TableShadowOffset = new Vector2(2f * GmScale, -5f * GmScale);

        private static readonly Color Felt = Hex("#0C342D");
        private static readonly Color PanelDark = Hex("#102F29");
        private static readonly Color Gold = Hex("#D8B56D");
        private static readonly Color Ivory = Hex("#F4ECD8");
        private static readonly Color Muted = Hex("#B6C9BC");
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
        }

        private sealed class SeatWidgets
        {
            public Image Portrait;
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
            BuildUI();
            if (art == null)
                feedback = "Falta la biblioteca de cartas. Ejecuta Malandro > Create Playable Match Scene.";
            else if (presentation == null)
                feedback = "Falta MatchPresentationLibrary. Ejecuta Malandro > Build Match Presentation Library.";
            Cursor.visible = false;
            RefreshUI();
        }

        private void OnDestroy()
        {
            Cursor.visible = true;
        }

        private void Update()
        {
            TickMotionDelay();
            if (flightLayer != null) flightLayer.Tick(Time.deltaTime);
            UpdateCursor();
            TickHandHover();
            HandleKeyboard();
            HandlePointer();
            TickAi();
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
            if (command != null) ApplyCommandWithMotion(command);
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
                    TickHoldPreview(visual, hover && !visual.Charging, holdPreviewEnabled, frameStep);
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

        private static RectTransform ConfigureHoldOverlayRect(RectTransform rect, Vector2 pivot)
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

        private void BuildUI()
        {
            GameObject canvasObject = new GameObject("Malandro UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            RectTransform root = canvasObject.GetComponent<RectTransform>();
            canvasRoot = root;

            BuildArena(root);
            BuildScoreHud(root, TeamId.Us);
            BuildScoreHud(root, TeamId.Them);

            // GM default_table @ 0.5: partner_panel (-223,661), rivals (3280,661) stacked.
            BuildSeatPortrait(root, SeatId.Partner, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(-20, -320), new Vector2(300, 450));
            BuildSeatPortrait(root, SeatId.RivalA, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(20, -300), new Vector2(260, 230));
            BuildSeatPortrait(root, SeatId.RivalB, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(20, -520), new Vector2(260, 230));

            BuildPowerupSlots(root);
            BuildPlayableTable(root);

            // Historial oculto por defecto (GM mostrar_debug).
            RectTransform historyPanel = CreatePanel(root, "History", new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(0, 0.5f), new Vector2(310, 0), new Vector2(280, 360), new Color(0.04f, 0.08f, 0.07f, 0.88f));
            historyPanelRoot = historyPanel.gameObject;
            AddText(historyPanel, "History title", I18nStub.T("match.history"), 14, Gold, TextAnchor.MiddleLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -14), new Vector2(200, 24), FontStyle.Bold);
            historyLabel = AddText(historyPanel, "History body", "", 12, Ivory, TextAnchor.UpperLeft,
                new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero, FontStyle.Normal);
            historyLabel.rectTransform.offsetMin = new Vector2(14, 12);
            historyLabel.rectTransform.offsetMax = new Vector2(-14, -40);
            historyLabel.alignment = TextAnchor.UpperLeft;
            historyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            historyLabel.verticalOverflow = VerticalWrapMode.Truncate;
            historyPanelRoot.SetActive(SettingsStore.Current.Gameplay.ShowMatchHistory);

            // Mano: abanico centrado, solapa el borde inferior del tablero (GM cy = 0.85).
            float handYFromCenter = 540f - (1080f * HandYNorm);
            handContent = CreateRect(root, "Hand cards", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0, handYFromCenter), new Vector2(1400, 320));

            feedbackLabel = AddText(root, "Feedback", feedback, 14, Ivory, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(900, 32), FontStyle.Normal);
            feedbackLabel.color = new Color(Ivory.r, Ivory.g, Ivory.b, 0.85f);

            pauseOverlay = new GameObject("Pause overlay", typeof(RectTransform), typeof(Image));
            pauseOverlay.transform.SetParent(root, false);
            Stretch(pauseOverlay.GetComponent<RectTransform>());
            Image dim = pauseOverlay.GetComponent<Image>();
            dim.color = new Color(0.015f, 0.035f, 0.03f, 0.82f);
            dim.raycastTarget = true;
            RectTransform pauseModal = CreatePanel(pauseOverlay.transform, "Pause modal", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460, 360), PanelDark);
            AddText(pauseModal, "Pause title", I18nStub.T("match.pause"), 28, Gold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(400, 40), FontStyle.Bold);
            AddText(pauseModal, "Pause hint", "Escape para continuar", 14, Ivory, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -68), new Vector2(400, 28), FontStyle.Normal);
            historyToggleLabel = CreateTextButton(pauseModal, "History toggle", HistoryToggleCaption(), Gold,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(320, 48),
                OnHistoryTogglePressed).GetComponentInChildren<Text>();
            CreateTextButton(pauseModal, "Restart", I18nStub.T("match.new_game"), Red,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(220, 48), OnRestartPressed);
            CreateTextButton(pauseModal, "Resume", I18nStub.T("match.resume"), new Color(0.36f, 0.64f, 0.44f),
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(220, 48), () =>
                {
                    paused = false;
                    feedback = I18nStub.T("match.feedback.select");
                    RefreshUI();
                });
            pauseOverlay.SetActive(false);

            fx = gameObject.GetComponent<MatchFxOverlay>();
            if (fx == null) fx = gameObject.AddComponent<MatchFxOverlay>();
            fx.Build(root, uiFont);

            float cardSize = CardSpriteGm * GmScale;
            flightLayer = new CardFlightLayer(root, cardSize, HandShadowOffset);

            cursorRect = CreateRect(root, "Cursor", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.15f, 0.85f), Vector2.zero, new Vector2(64, 64));
            cursorImage = cursorRect.gameObject.AddComponent<Image>();
            cursorImage.color = Color.white;
            cursorImage.preserveAspect = true;
            cursorImage.raycastTarget = false;
            if (presentation != null && presentation.CursorPointer != null)
                cursorImage.sprite = presentation.CursorPointer;
            cursorRect.SetAsLastSibling();
        }

        private void BuildArena(RectTransform root)
        {
            int floorIndex = 0;
            int tableIndex = 0;
            if (presentation != null)
            {
                if (presentation.FloorBackgrounds != null && presentation.FloorBackgrounds.Length > 0)
                    floorIndex = aiRandom.Next(presentation.FloorBackgrounds.Length);
                if (presentation.TableOverlays != null && presentation.TableOverlays.Length > 0)
                    tableIndex = aiRandom.Next(presentation.TableOverlays.Length);
            }

            // GM obj_bk_mesa: floor + table stretched to full room. La rejilla 7×5 y
            // las zonas azul/naranja de esquina van pintadas en bg_table_* (no son slots).
            RectTransform floorRect = CreateRect(root, "Arena Floor", new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(floorRect);
            arenaFloor = floorRect.gameObject.AddComponent<Image>();
            arenaFloor.raycastTarget = false;
            arenaFloor.preserveAspect = false;
            if (presentation != null && presentation.FloorBackgrounds != null && presentation.FloorBackgrounds.Length > 0)
                arenaFloor.sprite = presentation.FloorBackgrounds[floorIndex];
            else
                arenaFloor.color = Felt;

            RectTransform tableRect = CreateRect(root, "Arena Table", new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(tableRect);
            arenaTable = tableRect.gameObject.AddComponent<Image>();
            arenaTable.raycastTarget = false;
            arenaTable.preserveAspect = false;
            if (presentation != null && presentation.TableOverlays != null && presentation.TableOverlays.Length > 0)
                arenaTable.sprite = presentation.TableOverlays[tableIndex];
            else
                arenaTable.color = new Color(0.1f, 0.22f, 0.18f, 0.35f);
        }

        private void BuildScoreHud(RectTransform root, TeamId team)
        {
            bool us = team == TeamId.Us;
            Vector2 anchor = us ? new Vector2(0, 1) : new Vector2(1, 1);
            // GM: puntaje_panel_nosotros (0,0); cpu = room_width - sprite_w.
            Vector2 panelPos = us ? new Vector2(0, 0) : new Vector2(0, 0);
            Vector2 panelSize = new Vector2(300, 351);

            RectTransform panel = CreateRect(root, us ? "Score Us" : "Score Them", anchor, anchor, anchor, panelPos, panelSize);
            Image bg = panel.gameObject.AddComponent<Image>();
            bg.raycastTarget = false;
            bg.preserveAspect = true;
            Sprite bgSprite = presentation == null ? null : (us ? presentation.ScorePlayerBg : presentation.ScoreCpuBg);
            if (bgSprite != null) bg.sprite = bgSprite;
            else bg.color = new Color(0.12f, 0.1f, 0.08f, 0.85f);

            Sprite squareSprite = presentation == null ? null : (us ? presentation.ScorePlayerSquare : presentation.ScoreCpuSquare);
            Vector2 squareSize = new Vector2(200, 197);
            // GM: square centered on panel with ±20 x bias.
            float squareBiasX = us ? -10f : 10f;
            RectTransform square = CreateRect(panel, "Score square", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(squareBiasX, 0), squareSize);
            Image squareImg = square.gameObject.AddComponent<Image>();
            squareImg.raycastTarget = false;
            squareImg.preserveAspect = true;
            if (squareSprite != null) squareImg.sprite = squareSprite;
            else squareImg.color = us ? new Color(0.25f, 0.45f, 0.85f) : new Color(0.9f, 0.45f, 0.15f);

            Sprite layerSprite = presentation == null ? null : (us ? presentation.ScorePlayerLayer : presentation.ScoreCpuLayer);
            if (layerSprite != null)
            {
                RectTransform layer = CreateRect(panel, "Score layer", new Vector2(0, 0), new Vector2(1, 1),
                    new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                Stretch(layer);
                Image layerImg = layer.gameObject.AddComponent<Image>();
                layerImg.sprite = layerSprite;
                layerImg.raycastTarget = false;
                layerImg.preserveAspect = true;
            }

            Text hp = AddText(square, "HP number", "40", 72, Color.black, TextAnchor.MiddleCenter,
                new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero, FontStyle.Bold);
            hp.resizeTextForBestFit = true;
            hp.resizeTextMinSize = 28;
            hp.resizeTextMaxSize = 78;
            if (us) hpUsLabel = hp;
            else hpThemLabel = hp;

            // Ancla de vuelo al cartón (aprox. bajo el panel de puntaje).
            RectTransform carton = CreateRect(panel, "Carton anchor",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -40f), new Vector2(40f, 40f));
            if (us) cartonUsAnchor = carton;
            else cartonThemAnchor = carton;
        }

        private void BuildPlayableTable(RectTransform root)
        {
            // Mesa jugable = 3×3 lógica (Create_0 spacing 500 alrededor de mesa_x/y).
            // La rejilla dibujada (≈7×5) y esquinas azul/naranja viven en bg_table_*.
            float mesaYFromCenter = 540f - (1080f * MesaYNorm);
            float spacing = MesaSpacingGm * GmScale;
            float cardSize = CardSpriteGm * GmScale;
            float gridSize = spacing * 2f + cardSize;

            tableGrid = CreateRect(root, "Playable 3x3", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0, mesaYFromCenter), new Vector2(gridSize, gridSize));

            for (int fila = -1; fila <= 1; fila++)
            {
                for (int col = -1; col <= 1; col++)
                {
                    int index = (fila + 1) * 3 + (col + 1);
                    float x = col * spacing;
                    float y = -fila * spacing; // GM y↓; Unity UI y↑
                    RectTransform slot = CreateRect(tableGrid, "Slot " + index,
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(x, y), new Vector2(cardSize, cardSize));
                    // Sin fondo verde: la casilla dibujada está en el sprite de mesa.
                    tableSlots[index] = slot;
                }
            }
        }

        private void BuildSeatPortrait(RectTransform root, SeatId id, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size)
        {
            RectTransform panel = CreateRect(root, "Seat " + id, anchor, anchor, pivot, position, size);
            Image portrait = panel.gameObject.AddComponent<Image>();
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            CharacterArtSet artSet = presentation != null ? presentation.GetCharacter(id) : null;
            if (artSet != null && artSet.Panel != null) portrait.sprite = artSet.Panel;
            else portrait.color = Ivory;
            seats[(int)id] = new SeatWidgets { Portrait = portrait, Seat = id };
        }

        private void BuildPowerupSlots(RectTransform root)
        {
            // GM: powerup_slot_x=42, w=255, gap=22 → ×0.5; bajo el compañero a la izquierda.
            float slotW = 128f;
            float slotH = 124f;
            float gap = 11f;
            float startX = 21f;
            float y = 180f;

            for (int i = 0; i < 2; i++)
            {
                float x = startX + i * (slotW + gap);
                RectTransform slot = CreateRect(root, "Powerup " + i, new Vector2(0, 0), new Vector2(0, 0),
                    new Vector2(0, 0), new Vector2(x, y), new Vector2(slotW, slotH));
                Image bg = slot.gameObject.AddComponent<Image>();
                bg.raycastTarget = false;
                bg.preserveAspect = true;
                if (presentation != null && presentation.PowerupSlotBg != null)
                    bg.sprite = presentation.PowerupSlotBg;
                else
                    bg.color = new Color(0.08f, 0.1f, 0.12f, 0.9f);

                if (i == 0 && presentation != null && presentation.PowerupItemSample != null)
                {
                    RectTransform icon = CreateRect(slot, "Item", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88, 88));
                    Image iconImg = icon.gameObject.AddComponent<Image>();
                    iconImg.sprite = presentation.PowerupItemSample;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                }

                if (presentation != null && presentation.PowerupSlotFrame != null)
                {
                    RectTransform frame = CreateRect(slot, "Frame", new Vector2(0, 0), new Vector2(1, 1),
                        new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    Stretch(frame);
                    Image frameImg = frame.gameObject.AddComponent<Image>();
                    frameImg.sprite = presentation.PowerupSlotFrame;
                    frameImg.preserveAspect = true;
                    frameImg.raycastTarget = false;
                }
            }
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
            }
        }

        private void RefreshTable()
        {
            for (int i = 0; i < tableSlots.Length; i++)
            {
                RectTransform slot = tableSlots[i];
                if (slot == null) continue;
                for (int c = slot.childCount - 1; c >= 0; c--)
                    Destroy(slot.GetChild(c).gameObject);
            }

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

            for (int i = 0; i < cards.Count; i++)
            {
                Card card = cards[i];
                int slotIndex = card.GridIndex.HasValue ? card.GridIndex.Value : (i % CaptureRules.TableSlotCount);
                if (slotIndex < 0 || slotIndex >= tableSlots.Length) slotIndex = i % CaptureRules.TableSlotCount;
                RectTransform slot = tableSlots[slotIndex];
                if (slot == null) continue;

                if (hiddenFromTable.Contains(card.Id)) continue;

                bool selected = highlighted.Contains(card.Id);
                float size = cardSize * (selected ? (1f + TableSelectScaleHovered) : 1f);
                float y = selected ? lift : 0f;
                RectTransform root = CreateRect(slot, "Table card " + card.ShortName,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0, y), new Vector2(size, size));

                // obj_cartamesa: sombra negra offset (+2,+5) Y↓ antes de la cara.
                RectTransform shadowRect = CreateRect(root, "Shadow",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    TableShadowOffset, new Vector2(size, size));
                Image shadowImg = shadowRect.gameObject.AddComponent<Image>();
                shadowImg.sprite = art != null ? art.GetFace(card) : null;
                shadowImg.color = Color.black;
                shadowImg.preserveAspect = true;
                shadowImg.raycastTarget = false;

                RectTransform faceRect = CreateRect(root, "Face",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(size, size));
                Image image = faceRect.gameObject.AddComponent<Image>();
                image.sprite = shadowImg.sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                if (image.sprite == null) image.color = Ivory;
                if (selected)
                {
                    Outline outline = faceRect.gameObject.AddComponent<Outline>();
                    outline.effectColor = pressOptions[chooseIndex].IsKnockdown ? Red : Gold;
                    outline.effectDistance = new Vector2(4, 4);
                }
            }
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
            if (nextFp == handFingerprint && handVisuals.Count == player.Hand.Count)
            {
                for (int i = 0; i < handVisuals.Count; i++)
                {
                    Card card = player.Hand[i];
                    handVisuals[i].Interactive = interactive && !(card.InHold && !card.HoldReady);
                    handVisuals[i].Charging = pressCardId.HasValue && pressCardId.Value == handVisuals[i].CardId;
                    handVisuals[i].InHold = card.InHold;
                    handVisuals[i].HoldReady = card.HoldReady;
                }
                return;
            }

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
            ClearChildren(handContent);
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
                Vector2 slot = CardMotionMath.HoldSlotLocal(normalCount, spacing, HoldSlotLiftGm * GmScale);
                float holdY = slot.y + (interactive ? 0f : -inactiveDrop);
                handVisuals.Add(CreateHandCardVisual(holdCard, slot.x, holdY, 0f, cardSize, interactive, true));
            }
        }

        private HandCardVisual CreateHandCardVisual(Card card, float x, float y, float angle, float cardSize,
            bool handInteractive, bool inHoldSlot)
        {
            bool charging = pressCardId.HasValue && pressCardId.Value == card.Id;
            bool canPlay = handInteractive && !(card.InHold && !card.HoldReady);

            GameObject go = new GameObject((inHoldSlot ? "Hold " : "Card ") + card.ShortName,
                typeof(RectTransform), typeof(Image), typeof(CardHandTag));
            go.transform.SetParent(handContent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(cardSize, cardSize);
            rect.anchoredPosition = new Vector2(x, y);
            rect.localRotation = Quaternion.Euler(0, 0, angle);

            Image image = go.GetComponent<Image>();
            image.sprite = art != null ? art.GetFace(card) : null;
            image.preserveAspect = true;
            image.raycastTarget = true;
            if (image.sprite == null) image.color = Ivory;
            // Hold slot: color pleno (GM). Inactiva solo para cartas normales no jugables.
            if (!canPlay && !inHoldSlot)
                image.color = new Color(image.color.r, image.color.g, image.color.b, 0.55f);
            go.GetComponent<CardHandTag>().CardId = card.Id;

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
                HoldReady = card.HoldReady
            };
            rect.anchoredPosition = new Vector2(startX, startY);
            rect.localRotation = Quaternion.Euler(0, 0, startAngle);
            BuildHoldPreviewOverlays(visual);

            if (charging && visual.Image != null)
            {
                Outline outline = visual.Image.gameObject.AddComponent<Outline>();
                outline.effectColor = Gold;
                outline.effectDistance = new Vector2(4, 4);
            }

            return visual;
        }

        private void OnRestartPressed()
        {
            paused = false;
            CancelCharge();
            motionSteps.Clear();
            motionRunning = false;
            motionDelay = 0f;
            motionDelayCallback = null;
            hiddenFromHand.Clear();
            hiddenFromTable.Clear();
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
            Dictionary<Guid, CardPose> before = SnapshotCardPoses();
            List<MatchEvent> events = simulation.Apply(command);
            ReadEvents(events, deferFx: true);
            if (!TryBeginCardMotion(before, events))
            {
                RefreshUI();
                PumpFxQueue();
            }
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
                    InHold = v.InHold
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
                    if (slotIndex < 0 || slotIndex >= tableSlots.Length || tableSlots[slotIndex] == null) continue;
                    map[c.Id] = new CardPose
                    {
                        Id = c.Id,
                        CanvasPos = AnchoredInRoot(tableSlots[slotIndex]),
                        Angle = 0f,
                        Sprite = art != null ? art.GetFace(c) : null,
                        GridIndex = c.GridIndex
                    };
                }
            }
            return map;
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

        private bool TryBeginCardMotion(Dictionary<Guid, CardPose> before, List<MatchEvent> events)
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
                QueueHoldMotion(before);
                return true;
            }
            if (toTable)
            {
                QueueThrowToTableMotion(before);
                return true;
            }
            if (capture)
            {
                QueueCaptureMotion(before, InferActingTeam(events));
                return true;
            }
            if (deal)
            {
                QueueDealMotion();
                return true;
            }
            return false;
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
            resolving = false;
            RefreshUI();
            if (pendingFx.Count > 0) PumpFxQueue();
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

        private void QueueHoldMotion(Dictionary<Guid, CardPose> before)
        {
            SeatState player = simulation.State.GetSeat(SeatId.Player);
            Card hold = player.Hold.Card;
            if (hold == null || !before.ContainsKey(hold.Id))
            {
                RefreshUI();
                return;
            }

            CardPose pose = before[hold.Id];
            hiddenFromHand.Add(hold.Id);
            BeginMotion();
            RefreshHand(CurrentMode());
            RefreshSeats();

            int normals = 0;
            for (int i = 0; i < player.Hand.Count; i++)
                if (!player.Hand[i].InHold) normals++;
            float spacing = HandSpacingGm * GmScale;
            Vector2 slotLocal = CardMotionMath.HoldSlotLocal(normals, spacing, HoldSlotLiftGm * GmScale);
            Vector2 dest = (handContent != null ? handContent.anchoredPosition : Vector2.zero) + slotLocal;

            flightLayer.Spawn(pose.Sprite, pose.CanvasPos, pose.Angle, dest, 0f, () =>
            {
                hiddenFromHand.Remove(hold.Id);
                handFingerprint = "";
                RefreshHand(CurrentMode());
                DelayMotion(0.02f, FinishMotion);
            });
        }

        private void QueueThrowToTableMotion(Dictionary<Guid, CardPose> before)
        {
            Card played = FindPlayedToTableCard(before);
            if (played == null)
            {
                RefreshUI();
                return;
            }

            CardPose pose;
            if (!before.TryGetValue(played.Id, out pose))
            {
                pose = new CardPose
                {
                    Id = played.Id,
                    CanvasPos = handContent != null ? handContent.anchoredPosition : Vector2.zero,
                    Angle = 0f,
                    Sprite = art != null ? art.GetFace(played) : null
                };
            }

            int slot = played.GridIndex.HasValue ? played.GridIndex.Value : 0;
            Vector2 dest = TableSlotCanvas(slot);
            hiddenFromHand.Add(played.Id);
            hiddenFromTable.Add(played.Id);
            BeginMotion();
            RefreshHand(CurrentMode());
            RefreshTable();

            flightLayer.Spawn(pose.Sprite, pose.CanvasPos, pose.Angle, dest, 0f, () =>
            {
                hiddenFromHand.Remove(played.Id);
                hiddenFromTable.Remove(played.Id);
                RefreshTable();
                handFingerprint = "";
                RefreshHand(CurrentMode());
                DelayMotion(0.02f, FinishMotion);
            }, CardMotionMath.MoveLerpPerFrame, CardMotionMath.ArriveTablePx);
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

        private void QueueCaptureMotion(Dictionary<Guid, CardPose> before, TeamId team)
        {
            // Lead = carta jugada (ya no en mano ni mesa); followers = cartas que estaban en mesa y ya no.
            List<Card> carton = simulation.State.GetCarton(team);
            if (carton.Count == 0)
            {
                RefreshUI();
                return;
            }

            List<CardPose> takenPoses = new List<CardPose>();
            CardPose leadPose = null;
            Card leadCard = null;

            for (int i = 0; i < carton.Count; i++)
            {
                Card c = carton[i];
                CardPose pose;
                if (!before.TryGetValue(c.Id, out pose)) continue;
                if (pose.GridIndex.HasValue)
                    takenPoses.Add(pose);
                else
                {
                    leadPose = pose;
                    leadCard = c;
                }
            }

            // Si no hay lead en before (IA), inventar desde mano.
            if (leadPose == null)
            {
                leadCard = carton[carton.Count - 1];
                leadPose = new CardPose
                {
                    Id = leadCard.Id,
                    CanvasPos = handContent != null ? handContent.anchoredPosition : Vector2.zero,
                    Angle = 0f,
                    Sprite = art != null ? art.GetFace(leadCard) : null
                };
            }

            Vector2 firstStop = takenPoses.Count > 0
                ? takenPoses[0].CanvasPos + new Vector2(CardMotionMath.CaptureArriveOxGm * GmScale, -CardMotionMath.CaptureArriveOyGm * GmScale)
                : leadPose.CanvasPos;
            Vector2 cartonDest = CartonCanvas(team);

            for (int i = 0; i < takenPoses.Count; i++)
                hiddenFromTable.Add(takenPoses[i].Id);
            hiddenFromHand.Add(leadPose.Id);

            BeginMotion();
            RefreshHand(CurrentMode());
            RefreshTable();

            CardFlightLayer.Flight lead = null;
            lead = flightLayer.SpawnLead(leadPose.Sprite, leadPose.CanvasPos, leadPose.Angle, firstStop, () =>
            {
                // Spawn followers at table poses, then pause, then all to carton.
                List<CardFlightLayer.Flight> pack = new List<CardFlightLayer.Flight> { lead };
                for (int i = 0; i < takenPoses.Count; i++)
                {
                    Vector2 off = new Vector2(UnityEngine.Random.Range(-10f, 10f) * GmScale, UnityEngine.Random.Range(-10f, 10f) * GmScale);
                    pack.Add(flightLayer.SpawnFollower(takenPoses[i].Sprite, takenPoses[i].CanvasPos, 0f, lead, off));
                }

                DelayMotion(CardMotionMath.CaptureStopDelaySec + CardMotionMath.CaptureImpactDelaySec, () =>
                {
                    int pending = pack.Count;
                    for (int i = 0; i < pack.Count; i++)
                    {
                        CardFlightLayer.Flight f = pack[i];
                        f.FollowLead = false;
                        f.Lead = null;
                        flightLayer.Retarget(f, cartonDest + new Vector2(i * 6f, -i * 4f), () =>
                        {
                            pending--;
                            if (pending <= 0)
                            {
                                hiddenFromHand.Clear();
                                hiddenFromTable.Clear();
                                flightLayer.DestroyAll();
                                FinishMotion();
                            }
                        });
                    }
                });
            });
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
                        if (!playedKnockdownFx && ev.Message != null
                            && ev.Message.IndexOf("supercaída", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            QueueKnockdownFx(bannerSeat, true);
                            playedKnockdownFx = true;
                            queuedFx = true;
                        }
                        else if (!playedKnockdownFx && ev.Message != null
                                 && ev.Message.IndexOf("caída", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            QueueKnockdownFx(bannerSeat, false);
                            playedKnockdownFx = true;
                            queuedFx = true;
                        }
                        else if (!playedLimpiaFx && ev.Message != null
                                 && ev.Message.IndexOf("limpia", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            QueueLimpiaFx();
                            playedLimpiaFx = true;
                            queuedFx = true;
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
            Sprite portrait = presentation.GetBannerPortrait(seat);
            string title = fromHold ? "¡SUPERCAÍDA!" : "¡CAÍDA!";
            pendingFx.Enqueue(() =>
            {
                resolving = true;
                if (sfx != null) sfx.PlayBanner();
                fx.PlayKnockdown(presentation, fromHold, portrait, title, OnFxFinished);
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
            resolving = false;
            if (pendingFx.Count > 0) PumpFxQueue();
            else RefreshUI();
        }

        private Text AddText(RectTransform parent, string name, string value, int size, Color color, TextAnchor alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 rectSize, FontStyle style)
        {
            Vector2 pivot = new Vector2(anchorMin.x == anchorMax.x ? anchorMin.x : 0.5f, anchorMin.y == anchorMax.y ? anchorMin.y : 0.5f);
            RectTransform rect = CreateRect(parent, name, anchorMin, anchorMax, pivot, position, rectSize);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = uiFont;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.text = value;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private Button CreateTextButton(Transform parent, string name, string label, Color color, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            RectTransform rect = CreateRect(parent, name, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
            colors.selectedColor = color;
            colors.disabledColor = new Color(color.r, color.g, color.b, 0.42f);
            button.colors = colors;
            button.onClick.AddListener(action);
            Text text = AddText(rect, "Label", label, 14, PanelDark, TextAnchor.MiddleCenter,
                new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero, FontStyle.Bold);
            text.raycastTarget = false;

            // Escala suave al hover (battle_setup / UI GM ~1.06).
            EventTrigger trigger = rect.gameObject.AddComponent<EventTrigger>();
            EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => rect.localScale = Vector3.one * ButtonHoverScale);
            trigger.triggers.Add(enter);
            EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => rect.localScale = Vector3.one);
            trigger.triggers.Add(exit);
            return button;
        }

        private RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 position, Vector2 size, Color color)
        {
            RectTransform rect = CreateRect(parent, name, anchorMin, anchorMax, pivot, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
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

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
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

    public sealed class CardHandTag : MonoBehaviour
    {
        public Guid CardId;
    }
}
