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
                Panel.SetActive(false);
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
            return Object.FindFirstObjectByType<MalandroMatchView>();
        }

        /// <summary>Legacy F5: PreviewCharacter / TestSeatCharacter.</summary>
        public void PlaySuperCaidaBannerLegacy()
        {
#if !UNITY_EDITOR
            if (!Debug.isDebugBuild) return;
#endif
            CharacterDefinition character = PreviewCharacter;
            if (character == null)
            {
                MatchLayoutSettings layout = ResolveLayout();
                if (layout != null)
                    character = layout.TestSeatCharacter;
            }

            if (character == null)
            {
                SetStatus("Super caída: sin PreviewCharacter ni TestSeatCharacter.");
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
                librarySprite = lib.ResolveKnockdownBanner(
                    cast != null ? cast.ResolvedId : null, seat);
                if (librarySprite == null && artSet != null)
                    librarySprite = artSet.Panel != null ? artSet.Panel : artSet.PanelHold;
            }

            bool hasLibraryVisual = MatchFxDebugMath.LibraryHasVisual(
                artSet != null && artSet.Panel != null,
                artSet != null && artSet.PanelHold != null,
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
            return MatchCastResolver.CharacterForSeat(
                layout.PlayerTeam,
                layout.RivalTeam,
                seat,
                layout.TestSeat,
                layout.TestSeatCharacter);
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
