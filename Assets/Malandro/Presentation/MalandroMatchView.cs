using System;
using System.Collections.Generic;
using Malandro.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Malandro.Presentation
{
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
        private Font uiFont;
        private Guid? selectedCardId;
        private float aiTimer = 0.8f;
        private string feedback = "Selecciona una carta y pulsa JUGAR CARTA.";

        private Text roundLabel, turnLabel, feedbackLabel, hpUsLabel, hpThemLabel, cartonUsLabel, cartonThemLabel, tableCountLabel;
        private Image hpUsFill, hpThemFill;
        private RectTransform tableContent, handContent;
        private Button holdButton, playButton;
        private SeatWidgets[] seats = new SeatWidgets[4];
        private GameObject captureOverlay;

        private sealed class SeatWidgets { public Text Count; public Text Hold; public RectTransform Backs; }

        private void Start()
        {
            art = Resources.Load<CardArtLibrary>("Malandro/CardArtLibrary");
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            simulation = new MatchSimulation();
            EnsureEventSystem();
            BuildUI();
            if (art == null) feedback = "Falta la biblioteca de cartas. Ejecuta Malandro > Create Playable Match Scene.";
            RefreshUI();
        }

        private void Update()
        {
            if (simulation == null || simulation.State.MatchOver || simulation.State.Phase != MatchPhase.AwaitingPlay) return;
            SeatState current = simulation.State.GetSeat(simulation.State.CurrentSeat);
            if (current.Controller != ControllerKind.Ai) return;
            aiTimer -= Time.deltaTime;
            if (aiTimer <= 0f)
            {
                RunAiTurn(current);
                aiTimer = UnityEngine.Random.Range(0.65f, 1.1f);
            }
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

            CreatePanel(root, "Top accent", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(1920, 8), Gold);
            CreatePanel(root, "Bottom accent", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(1920, 6), Gold);
            AddText(root, "Title", "MALANDRO", 30, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -38), new Vector2(440, 46), FontStyle.Bold);
            AddText(root, "Subtitle", "CAIDA  ·  2 CONTRA 2", 15, Ivory, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(440, 28), FontStyle.Bold);
            BuildHpPanel(root, TeamId.Us);
            BuildHpPanel(root, TeamId.Them);
            roundLabel = AddText(root, "Round", "", 18, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -145), new Vector2(330, 38), FontStyle.Bold);

            BuildSeatPanel(root, SeatId.Partner, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(320, 110));
            BuildSeatPanel(root, SeatId.RivalA, new Vector2(0, 0.55f), new Vector2(0, 0.5f), new Vector2(35, 0), new Vector2(230, 150));
            BuildSeatPanel(root, SeatId.RivalB, new Vector2(1, 0.55f), new Vector2(1, 0.5f), new Vector2(-35, 0), new Vector2(230, 150));

            RectTransform board = CreatePanel(root, "Table", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 22), new Vector2(950, 350), PanelDark);
            AddText(board, "Table title", "MESA", 16, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(200, 28), FontStyle.Bold);
            tableCountLabel = AddText(board, "Table count", "", 13, Muted, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-25, -8), new Vector2(160, 26), FontStyle.Normal);
            BuildTableScroll(board);

            RectTransform handPanel = CreatePanel(root, "Your hand", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(1160, 350), Panel);
            AddText(handPanel, "Your hand title", "TU MANO", 16, Gold, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -18), new Vector2(240, 30), FontStyle.Bold);
            turnLabel = AddText(handPanel, "Turn label", "", 14, Ivory, TextAnchor.MiddleRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -18), new Vector2(550, 30), FontStyle.Normal);
            handContent = CreateRect(handPanel, "Hand cards", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -52), new Vector2(960, 142));
            HorizontalLayoutGroup handLayout = handContent.gameObject.AddComponent<HorizontalLayoutGroup>();
            handLayout.spacing = 18;
            handLayout.childAlignment = TextAnchor.MiddleCenter;
            handLayout.childControlWidth = handLayout.childControlHeight = false;
            handLayout.childForceExpandWidth = handLayout.childForceExpandHeight = false;

            feedbackLabel = AddText(handPanel, "Feedback", feedback, 14, Ivory, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 105), new Vector2(900, 28), FontStyle.Normal);
            holdButton = CreateTextButton(handPanel, "Hold button", "PONER EN HOLD", Gold, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-215, 45), new Vector2(190, 48), OnHoldPressed);
            playButton = CreateTextButton(handPanel, "Play button", "JUGAR CARTA", new Color(0.36f, 0.64f, 0.44f), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 45), new Vector2(190, 48), OnPlayPressed);
            CreateTextButton(handPanel, "Restart button", "NUEVA PARTIDA", Red, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(215, 45), new Vector2(190, 48), OnRestartPressed);

            captureOverlay = new GameObject("Capture choices", typeof(RectTransform), typeof(Image));
            captureOverlay.transform.SetParent(root, false);
            Stretch(captureOverlay.GetComponent<RectTransform>());
            Image dim = captureOverlay.GetComponent<Image>();
            dim.color = new Color(0.015f, 0.035f, 0.03f, 0.78f);
            dim.raycastTarget = true;
            captureOverlay.SetActive(false);
        }

        private void BuildHpPanel(RectTransform root, TeamId team)
        {
            bool us = team == TeamId.Us;
            Vector2 anchor = us ? new Vector2(0, 1) : new Vector2(1, 1);
            Vector2 pivot = anchor;
            Vector2 position = us ? new Vector2(36, -132) : new Vector2(-36, -132);
            RectTransform panel = CreatePanel(root, us ? "Us HP" : "Them HP", anchor, anchor, pivot, position, new Vector2(360, 106), Panel);
            Vector2 sideAnchor = us ? new Vector2(0, 0.5f) : new Vector2(1, 0.5f);
            CreatePanel(panel, "Team accent", sideAnchor, sideAnchor, new Vector2(us ? 0 : 1, 0.5f), Vector2.zero, new Vector2(5, 106), Gold);
            AddText(panel, "Team name", us ? "NOSOTROS" : "RIVALES", 15, Gold, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -12), new Vector2(180, 24), FontStyle.Bold);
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
            AddText(panel, "Seat name", seat.DisplayName.ToUpperInvariant(), 14, Ivory, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(size.x - 24, 26), FontStyle.Bold);
            Text count = AddText(panel, "Seat count", "", 13, Muted, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -46), new Vector2(size.x - 24, 22), FontStyle.Normal);
            Text hold = AddText(panel, "Seat hold", "", 11, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 3), new Vector2(size.x - 20, 18), FontStyle.Bold);
            RectTransform backs = CreateRect(panel, "Card backs", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(size.x - 24, 40));
            HorizontalLayoutGroup layout = backs.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 5; layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            seats[(int)id] = new SeatWidgets { Count = count, Hold = hold, Backs = backs };
        }

        private void BuildTableScroll(RectTransform board)
        {
            RectTransform viewport = CreateRect(board, "Table viewport", new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-36, -68));
            viewport.offsetMin = new Vector2(18, 18);
            viewport.offsetMax = new Vector2(-18, -48);
            Image viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(0, 0, 0, 0.025f);
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            tableContent = CreateRect(viewport, "Table cards", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            GridLayoutGroup grid = tableContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(66, 66); grid.spacing = new Vector2(8, 8);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft; grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperCenter; grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 10;
            ContentSizeFitter fitter = tableContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained; fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect scroll = board.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = tableContent; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40;
        }

        private void RefreshUI()
        {
            if (simulation == null || hpUsLabel == null) return;
            MatchState state = simulation.State;
            hpUsLabel.text = state.GetHp(TeamId.Us) + " / " + state.MaxHp;
            hpThemLabel.text = state.GetHp(TeamId.Them) + " / " + state.MaxHp;
            cartonUsLabel.text = "Carton: " + state.GetCarton(TeamId.Us).Count + " cartas";
            cartonThemLabel.text = "Carton: " + state.GetCarton(TeamId.Them).Count + " cartas";
            hpUsFill.fillAmount = (float)state.GetHp(TeamId.Us) / state.MaxHp;
            hpThemFill.fillAmount = (float)state.GetHp(TeamId.Them) / state.MaxHp;
            roundLabel.text = "RONDA " + state.RoundNumber + "   ·   REPARTO " + (state.HandIndex + 1) + " / 2";
            string current = state.MatchOver ? "PARTIDA TERMINADA" : state.GetSeat(state.CurrentSeat).DisplayName.ToUpperInvariant();
            turnLabel.text = "MAZO " + state.Deck.Count + "   ·   TURNO: " + current;
            feedbackLabel.text = feedback;
            tableCountLabel.text = state.Table.Count + (state.Table.Count == 1 ? " carta" : " cartas");
            RefreshSeats(); RefreshTable(); RefreshHand(); RefreshCaptureOverlay();
        }

        private void RefreshSeats()
        {
            MatchState state = simulation.State;
            for (int i = 1; i < state.Seats.Length; i++)
            {
                SeatState seat = state.Seats[i];
                SeatWidgets widget = seats[i];
                widget.Count.text = seat.Id == SeatId.Partner ? "" : seat.Hand.Count + (seat.Hand.Count == 1 ? " carta" : " cartas") + (seat.Hold.Card != null ? "  ·  hold" : "");
                widget.Hold.text = seat.Id == SeatId.Partner ? "" : (state.CurrentSeat == seat.Id ? "JUGANDO" : (seat.Hold.Card != null ? (seat.Hold.Card.HoldReady ? "HOLD LISTO" : "HOLD") : ""));
                ClearChildren(widget.Backs);
                for (int j = 0; j < Mathf.Min(seat.Hand.Count, 6); j++)
                {
                    RectTransform rect = CreateRect(widget.Backs, "Back " + j, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32, 32));
                    Image image = rect.gameObject.AddComponent<Image>();
                    image.sprite = art != null ? art.CardBack : null; image.preserveAspect = true; image.raycastTarget = false;
                    if (image.sprite == null) image.color = Gold;
                }
            }
        }

        private void RefreshTable()
        {
            ClearChildren(tableContent);
            List<Card> cards = simulation.State.Table;
            for (int i = 0; i < cards.Count; i++)
            {
                RectTransform rect = CreateRect(tableContent, "Table card " + i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66, 66));
                Image image = rect.gameObject.AddComponent<Image>();
                image.sprite = art != null ? art.GetFace(cards[i]) : null; image.preserveAspect = true; image.raycastTarget = false;
                if (image.sprite == null) image.color = Ivory;
            }
        }

        private void RefreshHand()
        {
            ClearChildren(handContent);
            MatchState state = simulation.State;
            SeatState player = state.GetSeat(SeatId.Player);
            bool playerTurn = state.CurrentSeat == SeatId.Player && state.Phase == MatchPhase.AwaitingPlay;
            bool choice = state.Phase == MatchPhase.AwaitingCaptureChoice;
            if (selectedCardId.HasValue && FindInHand(player, selectedCardId.Value) == null) selectedCardId = null;

            for (int i = 0; i < player.Hand.Count; i++)
            {
                Card card = player.Hand[i];
                bool selected = selectedCardId.HasValue && selectedCardId.Value == card.Id;
                GameObject go = new GameObject("Card " + card.ShortName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                go.transform.SetParent(handContent, false);
                RectTransform rect = go.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(118, 118);
                LayoutElement element = go.GetComponent<LayoutElement>(); element.preferredWidth = 118; element.preferredHeight = 118;
                Image image = go.GetComponent<Image>(); image.sprite = art != null ? art.GetFace(card) : null; image.preserveAspect = true;
                if (image.sprite == null) image.color = Ivory;
                Button button = go.GetComponent<Button>(); button.targetGraphic = image; button.interactable = playerTurn && !choice;
                Guid id = card.Id; button.onClick.AddListener(() => SelectCard(id));
                if (selected)
                {
                    Outline outline = go.AddComponent<Outline>(); outline.effectColor = Gold; outline.effectDistance = new Vector2(4, 4);
                }
                if (card.InHold)
                {
                    CreatePanel(rect, "Hold stripe", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 30), new Color(0.04f, 0.12f, 0.10f, 0.9f));
                    Text badge = AddText(rect, "Hold badge", card.HoldReady ? "HOLD LISTO" : "HOLD", 10, Gold, TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 10), new Vector2(100, 20), FontStyle.Bold);
                    badge.raycastTarget = false;
                }
            }
            Card chosen = selectedCardId.HasValue ? FindInHand(player, selectedCardId.Value) : null;
            holdButton.interactable = chosen != null && playerTurn && simulation.CanPlaceHold(SeatId.Player, chosen.Id);
            playButton.interactable = chosen != null && playerTurn && simulation.CanPlay(SeatId.Player, chosen.Id);
        }

        private void RefreshCaptureOverlay()
        {
            if (captureOverlay == null) return;
            ClearChildren(captureOverlay.transform);
            MatchState state = simulation.State;
            bool show = state.Phase == MatchPhase.AwaitingCaptureChoice;
            captureOverlay.SetActive(show);
            if (!show) return;
            RectTransform overlay = captureOverlay.GetComponent<RectTransform>();
            RectTransform modal = CreatePanel(overlay, "Capture modal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660, 700), PanelDark);
            AddText(modal, "Choice title", "ELIGE LA CAPTURA", 22, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -32), new Vector2(560, 42), FontStyle.Bold);
            AddText(modal, "Choice subtitle", "Cada opción recoge una combinación distinta.", 14, Ivory, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -72), new Vector2(560, 28), FontStyle.Normal);
            RectTransform viewport = CreateRect(modal, "Choice viewport", new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-52, -142));
            viewport.offsetMin = new Vector2(26, 28); viewport.offsetMax = new Vector2(-26, -118);
            Image viewportImage = viewport.gameObject.AddComponent<Image>(); viewportImage.color = new Color(0, 0, 0, 0.06f); viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = CreateRect(viewport, "Choice options", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10; layout.padding = new RectOffset(8, 8, 10, 10); layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true; layout.childControlHeight = false; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained; fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect scroll = modal.gameObject.AddComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = content;
            scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped;

            for (int i = 0; i < state.PendingOptions.Count; i++)
            {
                int index = i; CaptureOption option = state.PendingOptions[i];
                string label = (option.IsKnockdown ? "CAIDA · " : "") + CaptureLabel(option);
                Button button = CreateTextButton(content, "Capture " + i, label, option.IsKnockdown ? Red : Gold,
                    new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(560, 64), () => ChooseCapture(index));
                LayoutElement element = button.gameObject.AddComponent<LayoutElement>(); element.preferredHeight = 64; element.minHeight = 64;
            }
        }

        private string CaptureLabel(CaptureOption option)
        {
            string label = option.Kind == CaptureKind.Equal ? "IGUAL · " : "SUMA · ";
            for (int i = 0; i < option.TableCards.Count; i++)
            {
                if (i > 0) label += " + ";
                label += option.TableCards[i].ShortName;
            }
            return label;
        }

        private void SelectCard(Guid id)
        {
            selectedCardId = id;
            Card card = FindInHand(simulation.State.GetSeat(SeatId.Player), id);
            feedback = card == null ? "" : "Seleccionaste " + card.ShortName + ". Puedes jugarla o ponerla en hold.";
            RefreshUI();
        }

        private void OnHoldPressed()
        {
            if (!selectedCardId.HasValue) return;
            ReadEvents(simulation.Apply(new PlaceHoldCommand(SeatId.Player, selectedCardId.Value)));
            RefreshUI();
        }

        private void OnPlayPressed()
        {
            if (!selectedCardId.HasValue) return;
            ReadEvents(simulation.Apply(new PlayCardCommand(SeatId.Player, selectedCardId.Value)));
            selectedCardId = null;
            RefreshUI();
        }

        private void ChooseCapture(int index)
        {
            ReadEvents(simulation.Apply(new ChooseCaptureCommand(index)));
            RefreshUI();
        }

        private void OnRestartPressed()
        {
            simulation.StartNewMatch(); selectedCardId = null;
            feedback = "Nueva partida. Tu equipo empieza con 40 de vida.";
            aiTimer = 0.8f; RefreshUI();
        }

        private void RunAiTurn(SeatState seat)
        {
            if (seat.Hand.Count == 0) return;
            Card held = seat.Hold.Card;
            if (held != null && held.HoldReady)
            {
                List<CaptureOption> options = simulation.GetCaptureOptions(held, seat.Team);
                bool knockdown = false;
                for (int i = 0; i < options.Count; i++) knockdown |= options[i].IsKnockdown;
                bool otherCard = false;
                for (int i = 0; i < seat.Hand.Count; i++) if (!seat.Hand[i].InHold) otherCard = true;
                if (knockdown || !otherCard) { ApplyAiPlay(seat, held); return; }
            }

            if (!seat.Hold.Used && seat.Hold.Card == null && seat.Hand.Count > 1 && UnityEngine.Random.value < 0.18f)
            {
                List<Card> candidates = new List<Card>();
                for (int i = 0; i < seat.Hand.Count; i++)
                    if (simulation.GetCaptureOptions(seat.Hand[i], seat.Team).Count == 0) candidates.Add(seat.Hand[i]);
                if (candidates.Count > 0)
                {
                    Card candidate = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                    ReadEvents(simulation.Apply(new PlaceHoldCommand(seat.Id, candidate.Id)));
                }
            }

            List<Card> legal = new List<Card>();
            for (int i = 0; i < seat.Hand.Count; i++)
                if (simulation.CanPlay(seat.Id, seat.Hand[i].Id)) legal.Add(seat.Hand[i]);
            if (legal.Count == 0 && seat.Hold.Card != null && seat.Hold.Card.HoldReady) legal.Add(seat.Hold.Card);
            if (legal.Count == 0) return;

            Card chosen = legal[UnityEngine.Random.Range(0, legal.Count)];
            for (int i = 0; i < legal.Count; i++)
            {
                List<CaptureOption> options = simulation.GetCaptureOptions(legal[i], seat.Team);
                bool knockdown = false;
                for (int j = 0; j < options.Count; j++) knockdown |= options[j].IsKnockdown;
                if (knockdown) { chosen = legal[i]; break; }
            }
            ApplyAiPlay(seat, chosen);
        }

        private void ApplyAiPlay(SeatState seat, Card card)
        {
            ReadEvents(simulation.Apply(new PlayCardCommand(seat.Id, card.Id)));
            RefreshUI();
        }

        private void ReadEvents(List<MatchEvent> result)
        {
            if (result == null) return;
            for (int i = 0; i < result.Count; i++)
                if (!string.IsNullOrEmpty(result[i].Message)) feedback = result[i].Message;
        }

        private Text AddText(RectTransform parent, string name, string value, int size, Color color, TextAnchor alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 rectSize, FontStyle style)
        {
            Vector2 pivot = new Vector2(anchorMin.x == anchorMax.x ? anchorMin.x : 0.5f, anchorMin.y == anchorMax.y ? anchorMin.y : 0.5f);
            RectTransform rect = CreateRect(parent, name, anchorMin, anchorMax, pivot, position, rectSize);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = uiFont; text.fontSize = size; text.fontStyle = style; text.color = color;
            text.alignment = alignment; text.text = value; text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private Button CreateTextButton(Transform parent, string name, string label, Color color, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            RectTransform rect = CreateRect(parent, name, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), position, size);
            Image image = rect.gameObject.AddComponent<Image>(); image.color = color;
            Button button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = color; colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.18f); colors.selectedColor = color;
            colors.disabledColor = new Color(color.r, color.g, color.b, 0.42f); button.colors = colors;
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
            Image image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false;
            return rect;
        }

        private RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.pivot = pivot;
            rect.anchoredPosition = position; rect.sizeDelta = size;
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--) Destroy(parent.GetChild(i).gameObject);
        }

        private static Card FindInHand(SeatState seat, Guid id)
        {
            for (int i = 0; i < seat.Hand.Count; i++) if (seat.Hand[i].Id == id) return seat.Hand[i];
            return null;
        }

        private static Color Hex(string value)
        {
            Color color; ColorUtility.TryParseHtmlString(value, out color); return color;
        }
    }
}