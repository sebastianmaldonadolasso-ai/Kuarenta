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
                    ClearStatus();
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

            if (!TryPlayBanner(character, MatchFxDebugSeatRole.Partner))
                return;
            ClearStatus();
        }

        public void PlaySuperCaidaForRole(MatchFxDebugSeatRole role)
        {
#if !UNITY_EDITOR
            if (!Debug.isDebugBuild) return;
#endif
            CharacterDefinition character = ResolveCharacterForRole(role);
            if (character == null)
            {
                SetStatus(MatchFxDebugMath.StatusMessage(role, false, false));
                return;
            }

            if (!TryPlayBanner(character, role))
                return;
            ClearStatus();
        }

        private bool TryPlayBanner(CharacterDefinition character, MatchFxDebugSeatRole role)
        {
            bool hasArt = MatchFxDebugMath.HasBannerArt(
                true,
                character.SuperCaidaOverride != null,
                character.MasterArt != null,
                character.KnockdownBanner != null,
                character.Portrait != null);
            if (!hasArt)
            {
                SetStatus(MatchFxDebugMath.StatusMessage(role, true, false));
                return false;
            }

            MatchFxOverlay fx = Overlay != null ? Overlay : FindAnyObjectByType<MatchFxOverlay>();
            MatchPresentationLibrary lib = Library;
            if (lib == null)
                lib = Resources.Load<MatchPresentationLibrary>("Malandro/MatchPresentationLibrary");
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
                legacyPortrait: null,
                impactCanvasPos: Vector2.zero,
                vfxOffset: Vector2.zero,
                impactSfxNorm: MatchFxMath.DefaultCaidaImpactSfxNorm,
                onImpact: null,
                onDone: null);
            return true;
        }

        private CharacterDefinition ResolveCharacterForRole(MatchFxDebugSeatRole role)
        {
            MatchLayoutSettings layout = ResolveLayout();
            if (layout == null) return null;

            SeatId seat = MatchFxDebugMath.SeatForRole(role);
            TeamDefinition playerTeam = layout.PlayerTeam;
            TeamDefinition rivalTeam = layout.RivalTeam;
            return MatchCastResolver.CharacterForSeat(
                playerTeam, rivalTeam, seat, layout.TestSeat, null);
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
