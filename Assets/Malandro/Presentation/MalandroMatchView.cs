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
    /// Presentación del combate (Fases A–C). Lee MatchState; envía comandos.
    /// Input: clic / hold-to-choose / hold derecho / Escape. Fase C: arena, paneles, cursor, SFX, VFX.
    /// </summary>
    public sealed class MalandroMatchView : MonoBehaviour
    {
        private static readonly Color Felt = Hex("#0C342D");
        private static readonly Color Panel = Hex("#17473D");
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

        private bool paused;
        private bool resolving;
        private float aiTimer;
        private string feedback;
        private Guid? lastHoveredCardId;

        private Guid? pressCardId;
        private bool choosingCapture;
        private int chooseIndex;
        private List<CaptureOption> pressOptions = new List<CaptureOption>();

        private Text roundLabel, turnLabel, feedbackLabel, hpUsLabel, hpThemLabel, cartonUsLabel, cartonThemLabel, tableCountLabel, historyLabel, modeLabel, historyToggleLabel;
        private Image hpUsFill, hpThemFill;
        private Image arenaFloor;
        private Image arenaTable;
        private RectTransform tableGrid, handContent, cursorRect;
        private Image cursorImage;
        private GameObject pauseOverlay;
        private GameObject historyPanelRoot;
        private SeatWidgets[] seats = new SeatWidgets[4];
        private RectTransform[] tableSlots = new RectTransform[CaptureRules.TableSlotCount];

        private sealed class SeatWidgets
        {
            public Text Count;
            public Text Hold;
            public RectTransform Backs;
            public Image Portrait;
            public SeatId Seat;
        }

        private void Start()
        {
            SettingsStore.Load();
            art = Resources.Load<CardArtLibrary>("Malandro/CardArtLibrary");
            presentation = Resources.Load<MatchPresentationLibrary>("Malandro/MatchPresentationLibrary");
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
            UpdateCursor();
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
                    {
                        ReadEvents(simulation.Apply(new PlaceHoldCommand(SeatId.Player, hovered.Value)));
                        RefreshUI();
                    }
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
                ReadEvents(simulation.Apply(new PlayCardCommand(SeatId.Player, id, option)));
                RefreshUI();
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
            if (command != null) ReadEvents(simulation.Apply(command));
            aiTimer = Mathf.Max(0.35f, SettingsStore.CpuTurnDelaySeconds);
            RefreshUI();
        }

        private void UpdateCursor()
        {
            if (cursorRect == null) return;
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 screen = mouse.position.ReadValue();
            cursorRect.position = screen;
            if (cursorImage == null) return;

            Sprite sprite = null;
            if (presentation != null)
            {
                if (mouse.rightButton.isPressed) sprite = presentation.CursorRightClick;
                else if (mouse.leftButton.isPressed)
                    sprite = choosingCapture || pressCardId.HasValue
                        ? presentation.CursorLeftHold
                        : presentation.CursorLeftClick;
                else sprite = presentation.CursorPointer;
            }

            if (sprite != null)
            {
                cursorImage.sprite = sprite;
                cursorImage.color = Color.white;
                cursorRect.sizeDelta = new Vector2(48, 48);
            }
            else
            {
                cursorImage.sprite = null;
                if (mouse.leftButton.isPressed) cursorImage.color = Gold;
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
            if (handContent == null) return null;
            for (int i = 0; i < handContent.childCount; i++)
            {
                RectTransform child = handContent.GetChild(i) as RectTransform;
                if (child == null) continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(child, screen, null)) continue;
                CardHandTag tag = child.GetComponent<CardHandTag>();
                if (tag != null) return tag.CardId;
            }
            return null;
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
            Image background = root.gameObject.AddComponent<Image>();
            background.color = Felt;
            background.raycastTarget = false;
            BuildArena(root);

            CreatePanel(root, "Top accent", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(1920, 8), Gold);
            CreatePanel(root, "Bottom accent", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(1920, 6), Gold);
            AddText(root, "Title", I18nStub.T("match.title"), 30, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -38), new Vector2(440, 46), FontStyle.Bold);
            AddText(root, "Subtitle", I18nStub.T("match.subtitle"), 15, Ivory, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(440, 28), FontStyle.Bold);
            BuildHpPanel(root, TeamId.Us);
            BuildHpPanel(root, TeamId.Them);
            roundLabel = AddText(root, "Round", "", 18, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -118), new Vector2(420, 38), FontStyle.Bold);
            modeLabel = AddText(root, "Mode", "", 13, Muted, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -148), new Vector2(420, 24), FontStyle.Normal);

            // GM default_table: compañero izquierda; CPU1 arriba-derecha y CPU2 abajo-derecha; jugador = mano abajo/centro.
            BuildSeatPanel(root, SeatId.Partner, new Vector2(0, 0.55f), new Vector2(0, 0.5f), new Vector2(18, 20), new Vector2(240, 300));
            BuildSeatPanel(root, SeatId.RivalA, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -170), new Vector2(240, 250));
            BuildSeatPanel(root, SeatId.RivalB, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-18, 320), new Vector2(240, 250));

            RectTransform board = CreatePanel(root, "Table", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 48), new Vector2(560, 500), new Color(0.06f, 0.14f, 0.12f, 0.55f));
            AddText(board, "Table title", I18nStub.T("match.table"), 16, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(200, 28), FontStyle.Bold);
            tableCountLabel = AddText(board, "Table count", "", 13, Muted, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-25, -8), new Vector2(160, 26), FontStyle.Normal);
            BuildTableGrid(board);

            // GM debug/historial: esquina izquierda, solo si mostrar_debug / ShowMatchHistory.
            RectTransform historyPanel = CreatePanel(root, "History", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(270, 40), new Vector2(300, 420), Panel);
            historyPanelRoot = historyPanel.gameObject;
            AddText(historyPanel, "History title", I18nStub.T("match.history"), 14, Gold, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -14), new Vector2(200, 24), FontStyle.Bold);
            historyLabel = AddText(historyPanel, "History body", "", 12, Ivory, TextAnchor.UpperLeft, new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero, FontStyle.Normal);
            historyLabel.rectTransform.offsetMin = new Vector2(14, 12);
            historyLabel.rectTransform.offsetMax = new Vector2(-14, -40);
            historyLabel.alignment = TextAnchor.UpperLeft;
            historyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            historyLabel.verticalOverflow = VerticalWrapMode.Truncate;
            historyPanelRoot.SetActive(SettingsStore.Current.Gameplay.ShowMatchHistory);

            RectTransform handPanel = CreatePanel(root, "Your hand", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(1100, 280), Panel);
            AddText(handPanel, "Your hand title", I18nStub.T("match.your_hand"), 16, Gold, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -18), new Vector2(240, 30), FontStyle.Bold);
            turnLabel = AddText(handPanel, "Turn label", "", 14, Ivory, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -18), new Vector2(550, 30), FontStyle.Normal);
            handContent = CreateRect(handPanel, "Hand cards", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -48), new Vector2(980, 142));
            HorizontalLayoutGroup handLayout = handContent.gameObject.AddComponent<HorizontalLayoutGroup>();
            handLayout.spacing = 18;
            handLayout.childAlignment = TextAnchor.MiddleCenter;
            handLayout.childControlWidth = handLayout.childControlHeight = false;
            handLayout.childForceExpandWidth = handLayout.childForceExpandHeight = false;

            feedbackLabel = AddText(handPanel, "Feedback", feedback, 14, Ivory, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 64), new Vector2(1000, 40), FontStyle.Normal);
            CreateTextButton(handPanel, "Restart button", I18nStub.T("match.new_game"), Red, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(200, 42), OnRestartPressed);

            pauseOverlay = new GameObject("Pause overlay", typeof(RectTransform), typeof(Image));
            pauseOverlay.transform.SetParent(root, false);
            Stretch(pauseOverlay.GetComponent<RectTransform>());
            Image dim = pauseOverlay.GetComponent<Image>();
            dim.color = new Color(0.015f, 0.035f, 0.03f, 0.82f);
            dim.raycastTarget = true;
            RectTransform pauseModal = CreatePanel(pauseOverlay.transform, "Pause modal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460, 320), PanelDark);
            AddText(pauseModal, "Pause title", I18nStub.T("match.pause"), 28, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(400, 40), FontStyle.Bold);
            AddText(pauseModal, "Pause hint", "Escape para continuar", 14, Ivory, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -68), new Vector2(400, 28), FontStyle.Normal);
            historyToggleLabel = CreateTextButton(pauseModal, "History toggle", HistoryToggleCaption(), Gold,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 18), new Vector2(320, 48), OnHistoryTogglePressed).GetComponentInChildren<Text>();
            CreateTextButton(pauseModal, "Resume", I18nStub.T("match.resume"), new Color(0.36f, 0.64f, 0.44f), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(220, 48), () =>
            {
                paused = false;
                feedback = I18nStub.T("match.feedback.select");
                RefreshUI();
            });
            pauseOverlay.SetActive(false);

            fx = gameObject.GetComponent<MatchFxOverlay>();
            if (fx == null) fx = gameObject.AddComponent<MatchFxOverlay>();
            fx.Build(root, uiFont);

            cursorRect = CreateRect(root, "Cursor", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.15f, 0.85f), Vector2.zero, new Vector2(48, 48));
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

            RectTransform floorRect = CreateRect(root, "Arena Floor", new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(floorRect);
            arenaFloor = floorRect.gameObject.AddComponent<Image>();
            arenaFloor.raycastTarget = false;
            arenaFloor.preserveAspect = false;
            if (presentation != null && presentation.FloorBackgrounds != null && presentation.FloorBackgrounds.Length > 0)
                arenaFloor.sprite = presentation.FloorBackgrounds[floorIndex];
            else
                arenaFloor.color = Felt;

            RectTransform tableRect = CreateRect(root, "Arena Table", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1400, 820));
            arenaTable = tableRect.gameObject.AddComponent<Image>();
            arenaTable.raycastTarget = false;
            arenaTable.preserveAspect = true;
            if (presentation != null && presentation.TableOverlays != null && presentation.TableOverlays.Length > 0)
                arenaTable.sprite = presentation.TableOverlays[tableIndex];
            else
                arenaTable.color = new Color(0.1f, 0.22f, 0.18f, 0.35f);
        }

        private void BuildTableGrid(RectTransform board)
        {
            tableGrid = CreateRect(board, "Table grid", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(420, 420));
            GridLayoutGroup grid = tableGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(120, 120);
            grid.spacing = new Vector2(12, 12);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            for (int i = 0; i < CaptureRules.TableSlotCount; i++)
            {
                RectTransform slot = CreateRect(tableGrid, "Slot " + i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 120));
                Image slotBg = slot.gameObject.AddComponent<Image>();
                slotBg.color = new Color(0.04f, 0.12f, 0.10f, 0.65f);
                slotBg.raycastTarget = false;
                tableSlots[i] = slot;
            }
        }

        private void BuildHpPanel(RectTransform root, TeamId team)
        {
            bool us = team == TeamId.Us;
            Vector2 anchor = us ? new Vector2(0, 1) : new Vector2(1, 1);
            // GM: bg_puntaje player top-left / cpu top-right (Create_0 puntaje_panel_*).
            Vector2 position = us ? new Vector2(24, -110) : new Vector2(-24, -110);
            RectTransform panel = CreatePanel(root, us ? "Us HP" : "Them HP", anchor, anchor, anchor, position, new Vector2(340, 100), Panel);
            Vector2 sideAnchor = us ? new Vector2(0, 0.5f) : new Vector2(1, 0.5f);
            CreatePanel(panel, "Team accent", sideAnchor, sideAnchor, new Vector2(us ? 0 : 1, 0.5f), Vector2.zero, new Vector2(5, 106), Gold);
            AddText(panel, "Team name", us ? I18nStub.T("match.team.us") : I18nStub.T("match.team.them"), 15, Gold, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -12), new Vector2(180, 24), FontStyle.Bold);
            Text hp = AddText(panel, "HP number", "", 25, Ivory, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -10), new Vector2(180, 30), FontStyle.Bold);
            Text carton = AddText(panel, "Carton", "", 13, Muted, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -39), new Vector2(250, 22), FontStyle.Normal);
            RectTransform bar = CreateRect(panel, "HP bar", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 13), new Vector2(-40, 12));
            Image back = bar.gameObject.AddComponent<Image>();
            back.color = new Color(0.04f, 0.13f, 0.11f, 1);
            RectTransform fill = CreateRect(bar, "Fill", new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = us ? new Color(0.42f, 0.74f, 0.49f) : new Color(0.78f, 0.34f, 0.30f);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            if (us) { hpUsLabel = hp; cartonUsLabel = carton; hpUsFill = fillImage; }
            else { hpThemLabel = hp; cartonThemLabel = carton; hpThemFill = fillImage; }
        }

        private void BuildSeatPanel(RectTransform root, SeatId id, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            SeatState seat = simulation.State.GetSeat(id);
            RectTransform panel = CreatePanel(root, "Seat " + seat.DisplayName, anchor, anchor, pivot, position, size, Panel);
            Color accent = seat.Team == TeamId.Us ? Gold : Red;
            CreatePanel(panel, "Seat accent", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 4), accent);
            AddText(panel, "Seat name", seat.DisplayName.ToUpperInvariant(), 14, Ivory, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(size.x - 24, 22), FontStyle.Bold);

            RectTransform portraitRect = CreateRect(panel, "Portrait", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(size.x - 40, size.y - 100));
            Image portrait = portraitRect.gameObject.AddComponent<Image>();
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            CharacterArtSet artSet = presentation != null ? presentation.GetCharacter(id) : null;
            if (artSet != null && artSet.Panel != null) portrait.sprite = artSet.Panel;
            else portrait.color = Ivory;

            Text count = AddText(panel, "Seat count", "", 12, Muted, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 44), new Vector2(size.x - 24, 20), FontStyle.Normal);
            Text hold = AddText(panel, "Seat hold", "", 11, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(size.x - 20, 18), FontStyle.Bold);
            RectTransform backs = CreateRect(panel, "Card backs", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(size.x - 24, 28));
            HorizontalLayoutGroup layout = backs.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 5;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            seats[(int)id] = new SeatWidgets { Count = count, Hold = hold, Backs = backs, Portrait = portrait, Seat = id };
        }

        private void RefreshUI()
        {
            if (simulation == null || hpUsLabel == null) return;
            MatchState state = simulation.State;
            MatchInputMode mode = CurrentMode();

            hpUsLabel.text = state.GetHp(TeamId.Us) + " / " + state.MaxHp;
            hpThemLabel.text = state.GetHp(TeamId.Them) + " / " + state.MaxHp;
            cartonUsLabel.text = I18nStub.Tf("match.carton", state.GetCarton(TeamId.Us).Count);
            cartonThemLabel.text = I18nStub.Tf("match.carton", state.GetCarton(TeamId.Them).Count);
            hpUsFill.fillAmount = (float)state.GetHp(TeamId.Us) / state.MaxHp;
            hpThemFill.fillAmount = (float)state.GetHp(TeamId.Them) / state.MaxHp;
            roundLabel.text = I18nStub.Tf("match.round", state.RoundNumber, state.HandIndex + 1);
            string current = state.MatchOver ? "PARTIDA TERMINADA" : state.GetSeat(state.CurrentSeat).DisplayName.ToUpperInvariant();
            turnLabel.text = "MAZO " + state.Deck.Count + "   ·   " + I18nStub.Tf("match.turn", current);
            modeLabel.text = mode.ToString();
            feedbackLabel.text = feedback;
            tableCountLabel.text = state.Table.Count + (state.Table.Count == 1 ? " carta" : " cartas");
            if (pauseOverlay != null) pauseOverlay.SetActive(paused);
            if (historyPanelRoot != null)
                historyPanelRoot.SetActive(SettingsStore.Current.Gameplay.ShowMatchHistory);
            if (historyToggleLabel != null)
                historyToggleLabel.text = HistoryToggleCaption();

            RefreshHistory();
            RefreshSeats();
            RefreshTable();
            RefreshHand(mode);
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
                if (widget == null) continue;
                widget.Count.text = seat.Hand.Count + (seat.Hand.Count == 1 ? " carta" : " cartas");
                widget.Hold.text = state.CurrentSeat == seat.Id
                    ? "JUGANDO"
                    : (seat.Hold.Card != null
                        ? (seat.Hold.Card.HoldReady ? I18nStub.T("match.hold_ready") : I18nStub.T("match.hold"))
                        : "");

                if (widget.Portrait != null && presentation != null)
                {
                    CharacterArtSet artSet = presentation.GetCharacter(seat.Id);
                    if (artSet != null)
                    {
                        bool hold = seat.Hold.Card != null;
                        widget.Portrait.sprite = hold && artSet.PanelHold != null ? artSet.PanelHold : artSet.Panel;
                    }
                }

                ClearChildren(widget.Backs);
                for (int j = 0; j < Mathf.Min(seat.Hand.Count, 6); j++)
                {
                    RectTransform rect = CreateRect(widget.Backs, "Back " + j, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28, 28));
                    Image image = rect.gameObject.AddComponent<Image>();
                    image.sprite = art != null ? art.CardBack : null;
                    image.preserveAspect = true;
                    image.raycastTarget = false;
                    if (image.sprite == null) image.color = Gold;
                }
            }
        }

        private void RefreshTable()
        {
            for (int i = 0; i < tableSlots.Length; i++)
            {
                RectTransform slot = tableSlots[i];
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

            for (int i = 0; i < cards.Count; i++)
            {
                Card card = cards[i];
                int slotIndex = card.GridIndex.HasValue ? card.GridIndex.Value : (i % CaptureRules.TableSlotCount);
                if (slotIndex < 0 || slotIndex >= tableSlots.Length) slotIndex = i % CaptureRules.TableSlotCount;
                RectTransform slot = tableSlots[slotIndex];
                RectTransform rect = CreateRect(slot, "Table card " + card.ShortName, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100));
                Image image = rect.gameObject.AddComponent<Image>();
                image.sprite = art != null ? art.GetFace(card) : null;
                image.preserveAspect = true;
                image.raycastTarget = false;
                if (image.sprite == null) image.color = Ivory;
                if (highlighted.Contains(card.Id))
                {
                    Outline outline = rect.gameObject.AddComponent<Outline>();
                    outline.effectColor = pressOptions[chooseIndex].IsKnockdown ? Red : Gold;
                    outline.effectDistance = new Vector2(4, 4);
                }
            }
        }

        private void RefreshHand(MatchInputMode mode)
        {
            ClearChildren(handContent);
            MatchState state = simulation.State;
            SeatState player = state.GetSeat(SeatId.Player);
            bool interactive = InputGate.AllowsCardPlay(mode);
            float yOffset = interactive ? 0f : -18f;

            for (int i = 0; i < player.Hand.Count; i++)
            {
                Card card = player.Hand[i];
                bool charging = pressCardId.HasValue && pressCardId.Value == card.Id;
                GameObject go = new GameObject("Card " + card.ShortName, typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(CardHandTag));
                go.transform.SetParent(handContent, false);
                RectTransform rect = go.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(118, 118);
                rect.anchoredPosition = new Vector2(0, yOffset + (charging ? 16f : 0f));
                LayoutElement element = go.GetComponent<LayoutElement>();
                element.preferredWidth = 118;
                element.preferredHeight = 118;
                Image image = go.GetComponent<Image>();
                image.sprite = art != null ? art.GetFace(card) : null;
                image.preserveAspect = true;
                image.raycastTarget = true;
                if (image.sprite == null) image.color = Ivory;
                if (!interactive || (card.InHold && !card.HoldReady))
                    image.color = new Color(image.color.r, image.color.g, image.color.b, 0.55f);
                go.GetComponent<CardHandTag>().CardId = card.Id;

                if (charging)
                {
                    Outline outline = go.AddComponent<Outline>();
                    outline.effectColor = Gold;
                    outline.effectDistance = new Vector2(4, 4);
                }

                if (card.InHold)
                {
                    CreatePanel(rect, "Hold stripe", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 30), new Color(0.04f, 0.12f, 0.10f, 0.9f));
                    Text badge = AddText(rect, "Hold badge", card.HoldReady ? I18nStub.T("match.hold_ready") : I18nStub.T("match.hold"), 10, Gold, TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 10), new Vector2(100, 20), FontStyle.Bold);
                    badge.raycastTarget = false;
                }
            }
        }

        private void OnRestartPressed()
        {
            paused = false;
            CancelCharge();
            simulation.StartNewMatch();
            history.Clear();
            feedback = I18nStub.T("match.feedback.select");
            aiTimer = SettingsStore.CpuTurnDelaySeconds;
            RefreshUI();
        }

        private void ReadEvents(List<MatchEvent> result)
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
            if (queuedFx) PumpFxQueue();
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
