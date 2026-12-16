using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Menú debug de FX (F5). Solo Editor / Development builds.
    /// Prefab editable: botones hijos bajo Panel (jugador / compañero / rivales).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MatchFxDebugMenu : MonoBehaviour
    {
        [Header("Editable")]
        [Tooltip("Panel con los botones. F5 lo muestra/oculta.")]
        public GameObject Panel;

        [Tooltip("Us SeatA → jugador.")]
        public Button SuperCaidaPlayerButton;
        [Tooltip("Us SeatB → compañero.")]
        public Button SuperCaidaPartnerButton;
        [Tooltip("Them SeatA → Rival 1.")]
        public Button SuperCaidaRival1Button;
        [Tooltip("Them SeatB → Rival 2.")]
        public Button SuperCaidaRival2Button;
        [Tooltip("Reproduce una lluvia de meteoritos de prueba sin consumir cartón ni aplicar daño.")]
        public Button MeteoriteAttackButton;

        [Tooltip("Mensaje si el asiento no tiene ficha/arte (no rompe).")]
        public Text StatusLabel;

        [Tooltip("Legacy: un solo botón (se cablea a compañero si los cuatro nuevos están vacíos).")]
        public Button SuperCaidaButton;

        [Tooltip("Fallback legacy si no hay equipo (p. ej. Tio). Preferí botones por asiento.")]
        public CharacterDefinition PreviewCharacter;

        [Tooltip("Library de presentación (sprites VFX / SFX).")]
        public MatchPresentationLibrary Library;

        [Header("Opcional")]
        public MatchFxOverlay Overlay;
        public MatchLayoutSettings Layout;
        [Tooltip("Para leer PreviewCharacter de cada PortraitMask (fallback asiento vacío).")]
        public MatchUiRefs UiRefs;
        [Tooltip("DEBUG: toggle Inspector/F5 para AI Always Hold (Partner/Rivales, 1×/ronda).")]
        public Toggle AiAlwaysHoldToggle;
        [Tooltip("Alternativa al Toggle: botón que invierte AI Always Hold.")]
        public Button AiAlwaysHoldButton;

        private bool wired;

        private void Awake()
        {
#if !UNITY_EDITOR
            if (!Debug.isDebugBuild)
            {
                gameObject.SetActive(false);
                return;
            }
#endif
            if (Panel != null)
            {
                Panel.SetActive(false);
                EnsureMeteoriteAttackButton();
            }
            WireButtons();
            ClearStatus();
        }

        private void Update()
        {
#if !UNITY_EDITOR
            if (!Debug.isDebugBuild) return;
#endif
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || Panel == null) return;
            if (keyboard.f5Key.wasPressedThisFrame)
            {
                bool next = !Panel.activeSelf;
                Panel.SetActive(next);
                if (next)
                    RefreshAiAlwaysHoldUi();
            }
        }

        private void WireButtons()
        {
            if (wired) return;
            wired = true;
            Wire(SuperCaidaPlayerButton, MatchFxDebugSeatRole.Player);
            Wire(SuperCaidaPartnerButton, MatchFxDebugSeatRole.Partner);
            Wire(SuperCaidaRival1Button, MatchFxDebugSeatRole.Rival1);
            Wire(SuperCaidaRival2Button, MatchFxDebugSeatRole.Rival2);
            if (MeteoriteAttackButton != null)
            {
                MeteoriteAttackButton.onClick.RemoveAllListeners();
                MeteoriteAttackButton.onClick.AddListener(PlayMeteoriteAttackPreview);
            }
            WireAiAlwaysHoldControls();

            // Compat: botón viejo → compañero (Us SeatB), o preview legacy si no hay botones nuevos.
            if (SuperCaidaPartnerButton == null && SuperCaidaButton != null)
            {
                SuperCaidaButton.onClick.RemoveAllListeners();
                SuperCaidaButton.onClick.AddListener(() => PlaySuperCaidaForRole(MatchFxDebugSeatRole.Partner));
            }
            else if (SuperCaidaButton != null
                && SuperCaidaPlayerButton == null
                && SuperCaidaPartnerButton == null
                && SuperCaidaRival1Button == null
                && SuperCaidaRival2Button == null)
            {
                SuperCaidaButton.onClick.RemoveAllListeners();
                SuperCaidaButton.onClick.AddListener(PlaySuperCaidaBannerLegacy);
            }
        }

        private void Wire(Button button, MatchFxDebugSeatRole role)
        {
            if (button == null) return;
            MatchFxDebugSeatRole captured = role;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => PlaySuperCaidaForRole(captured));
        }

        private void WireAiAlwaysHoldControls()
        {
            bool on = ReadAiAlwaysHold();
            if (AiAlwaysHoldToggle != null)
            {
                AiAlwaysHoldToggle.SetIsOnWithoutNotify(on);
                AiAlwaysHoldToggle.onValueChanged.RemoveAllListeners();
                AiAlwaysHoldToggle.onValueChanged.AddListener(SetAiAlwaysHold);
            }

            if (AiAlwaysHoldButton != null)
            {
                AiAlwaysHoldButton.onClick.RemoveAllListeners();
                AiAlwaysHoldButton.onClick.AddListener(() => SetAiAlwaysHold(!ReadAiAlwaysHold()));
            }
        }

        private void EnsureMeteoriteAttackButton()
        {
            if (MeteoriteAttackButton != null || Panel == null) return;

            Transform existing = Panel.transform.Find("Meteorite Attack Button");
            if (existing != null)
                MeteoriteAttackButton = existing.GetComponent<Button>();
            if (MeteoriteAttackButton != null) return;

            GameObject buttonObject = new GameObject(
                "Meteorite Attack Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(Panel.transform, false);
            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            SetAnchors(buttonRect, new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.32f));

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.72f, 0.3f, 0.28f, 1f);
            MeteoriteAttackButton = buttonObject.GetComponent<Button>();

            GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(buttonObject.transform, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            SetAnchors(labelRect, Vector2.zero, Vector2.one);

            Text label = labelObject.GetComponent<Text>();
            if (StatusLabel != null) label.font = StatusLabel.font;
            label.text = "Probar Meteoritos";
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.fontSize = 16;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 11;
            label.resizeTextMaxSize = 18;
            label.raycastTarget = false;

            RectTransform panelRect = Panel.GetComponent<RectTransform>();
            if (panelRect != null)
                panelRect.sizeDelta = new Vector2(Mathf.Max(280f, panelRect.sizeDelta.x), 400f);
            SetButtonAnchors(SuperCaidaPlayerButton, new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.96f));
            SetButtonAnchors(SuperCaidaPartnerButton, new Vector2(0.06f, 0.66f), new Vector2(0.94f, 0.80f));
            SetButtonAnchors(SuperCaidaRival1Button, new Vector2(0.06f, 0.50f), new Vector2(0.94f, 0.64f));
            SetButtonAnchors(SuperCaidaRival2Button, new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.48f));
        }

        private static void SetButtonAnchors(Button button, Vector2 min, Vector2 max)
        {
            if (button != null) SetAnchors(button.GetComponent<RectTransform>(), min, max);
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            if (rect == null) return;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void PlayMeteoriteAttackPreview()
        {
#if !UNITY_EDITOR
            if (!Debug.isDebugBuild) return;
#endif
            MalandroMatchView view = FindMatchView();
            if (view == null)
            {
                SetStatus("Meteoritos: no se encontró la vista de combate.");
                return;
            }

            if (!view.PlayMeteoriteDebugPreview())
            {
                SetStatus("Meteoritos: no se pudo iniciar la animación.");
                return;
            }

            SetStatus("Prueba: 6 meteoritos, sin gastar cartón ni hacer daño.");
        }

        private void RefreshAiAlwaysHoldUi()
        {
            bool on = ReadAiAlwaysHold();
            if (AiAlwaysHoldToggle != null)
                AiAlwaysHoldToggle.SetIsOnWithoutNotify(on);
            SetStatus(on
                ? "AI Always Hold ON (Partner/Rivales, 1×/ronda). Apagar: Toggle o MatchLayoutSettings."
                : "AI Always Hold OFF");
        }

        private bool ReadAiAlwaysHold()
        {
            MalandroMatchView view = FindMatchView();
            if (view != null)
                return view.AiAlwaysHoldEnabled;
            MatchLayoutSettings layout = ResolveLayout();
            return layout != null && layout.AiAlwaysHold;
        }

        private void SetAiAlwaysHold(bool enabled)
        {
            MatchLayoutSettings layout = ResolveLayout();
            if (layout != null)
                layout.AiAlwaysHold = enabled;
            MalandroMatchView view = FindMatchView();
            if (view != null)
                view.SetAiAlwaysHold(enabled);
            if (AiAlwaysHoldToggle != null)
                AiAlwaysHoldToggle.SetIsOnWithoutNotify(enabled);
            SetStatus(enabled
                ? "AI Always Hold ON (Partner/Rivales, 1×/ronda)."
                : "AI Always Hold OFF");
        }

        private static MalandroMatchView FindMatchView()
        {
            return Object.FindAnyObjectByType<MalandroMatchView>();
        }

        /// <summary>
        /// Legacy F5: PlayerTeam SeatA cast, then Prefab PreviewCharacter.
        /// Never TestSeatCharacter (steals banner when TestSeat=Player).
        /// </summary>
        public void PlaySuperCaidaBannerLegacy()
        {
#if !UNITY_EDITOR
            if (!Debug.isDebugBuild) return;
#endif
            CharacterDefinition character = ResolveCastCharacter(SeatId.Player);
            if (character == null)
                character = PreviewCharacter;

            if (character == null)
            {
                SetStatus("Super caída: sin cast PlayerTeam ni PreviewCharacter.");
                return;
            }

            if (!TryPlayBanner(character, null))
                return;
            ClearStatus();
        }

        public void PlaySuperCaidaForRole(MatchFxDebugSeatRole role)
        {
#if !UNITY_EDITOR
            if (!Debug.isDebugBuild) return;
#endif
            CharacterDefinition character;
            Sprite legacyPortrait;
            MatchFxDebugBannerSource source = ResolveVisibleBanner(role, out character, out legacyPortrait);
            if (source == MatchFxDebugBannerSource.None)
            {
                SetStatus(MatchFxDebugMath.StatusMessage(role, false, false));
                return;
            }

            bool characterHasArt = character != null && MatchFxDebugMath.HasBannerArt(
                true,
                character.SuperCaidaOverride != null,
                character.MasterArt != null,
                character.KnockdownBanner != null,
                character.Portrait != null);
            bool hasLibraryVisual = legacyPortrait != null;
            if (!MatchFxDebugMath.HasPlayableBanner(source, characterHasArt, hasLibraryVisual))
            {
                SetStatus(MatchFxDebugMath.StatusMessage(role, true, false));
                return;
            }

            if (!TryPlayBanner(character, legacyPortrait))
                return;
            ClearStatus();
        }

        private bool TryPlayBanner(CharacterDefinition character, Sprite legacyPortrait)
        {
            MatchFxOverlay fx = Overlay != null ? Overlay : FindAnyObjectByType<MatchFxOverlay>();
            MatchPresentationLibrary lib = ResolveLibrary();
            if (fx == null || lib == null)
            {
                SetStatus("Super caída: falta MatchFxOverlay o MatchPresentationLibrary.");
                Debug.LogWarning("MatchFxDebugMenu: falta MatchFxOverlay o MatchPresentationLibrary.");
                return false;
            }

            // fromHold=true → MatchFxKind.SuperCaida; ShowBanner aplica hold=false + framing SuperCaida.
            fx.PlayKnockdown(
                lib,
                fromHold: true,
                character: character,
                legacyPortrait: legacyPortrait,
                impactCanvasPos: Vector2.zero,
                vfxOffset: Vector2.zero,
                impactSfxNorm: MatchFxMath.DefaultCaidaImpactSfxNorm,
                onImpact: null,
                onDone: null);
            return true;
        }

        /// <summary>
        /// Misma política que RefreshSeats / SeatPortraitResolveMath: cast → PreviewCharacter → library.
        /// </summary>
        private MatchFxDebugBannerSource ResolveVisibleBanner(
            MatchFxDebugSeatRole role,
            out CharacterDefinition character,
            out Sprite legacyPortrait)
        {
            character = null;
            legacyPortrait = null;

            SeatId seat = MatchFxDebugMath.SeatForRole(role);
            CharacterDefinition cast = ResolveCastCharacter(seat);
            CharacterDefinition seatPreview = ResolveSeatPreviewCharacter(seat);
            MatchPresentationLibrary lib = ResolveLibrary();
            CharacterArtSet artSet = lib != null ? lib.GetCharacter(seat) : null;
            Sprite librarySprite = null;
            if (lib != null)
            {
                // Panel/PanelHold legacy retirados: solo KnockdownBanner de library.
                librarySprite = lib.ResolveKnockdownBanner(
                    cast != null ? cast.ResolvedId : null, seat);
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
                    break;
                case MatchFxDebugBannerSource.SeatPreviewCharacter:
                    character = seatPreview;
                    break;
                case MatchFxDebugBannerSource.LibraryLegacySprite:
                    legacyPortrait = librarySprite;
                    break;
            }

            return source;
        }

        private CharacterDefinition ResolveCastCharacter(SeatId seat)
        {
            MatchLayoutSettings layout = ResolveLayout();
            if (layout == null) return null;
            // Same as Play knockdown banner: team cast only. TestSeatCharacter must not
            // steal Super Caída art (e.g. TestSeat=Player + Dante while PlayerTeam=PCerdos/Selena).
            return MatchCastResolver.CharacterFromTeamCast(
                layout.PlayerTeam,
                layout.RivalTeam,
                seat);
        }

        private CharacterDefinition ResolveSeatPreviewCharacter(SeatId seat)
        {
            MatchUiRefs refs = UiRefs != null ? UiRefs : FindAnyObjectByType<MatchUiRefs>();
            if (refs == null) return null;
            CharacterPortraitMaskView mask = null;
            switch (seat)
            {
                case SeatId.Partner: mask = refs.PartnerPortraitMask; break;
                case SeatId.RivalA: mask = refs.RivalAPortraitMask; break;
                case SeatId.RivalB: mask = refs.RivalBPortraitMask; break;
            }

            return mask != null ? mask.PreviewCharacter : null;
        }

        private MatchPresentationLibrary ResolveLibrary()
        {
            if (Library != null) return Library;
            return Resources.Load<MatchPresentationLibrary>("Malandro/MatchPresentationLibrary");
        }

        private MatchLayoutSettings ResolveLayout()
        {
            if (Layout != null) return Layout;
            return Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
        }

        private void SetStatus(string message)
        {
            if (StatusLabel == null)
            {
                if (!string.IsNullOrEmpty(message))
                    Debug.LogWarning("MatchFxDebugMenu: " + message);
                return;
            }

            StatusLabel.text = message ?? string.Empty;
            StatusLabel.enabled = !string.IsNullOrEmpty(message);
        }

        private void ClearStatus()
        {
            SetStatus(string.Empty);
        }
    }
}
