using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Menú debug de FX (F5). Solo Editor / Development builds.
    /// Prefab editable: agregá botones hijos bajo Panel.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MatchFxDebugMenu : MonoBehaviour
    {
        [Header("Editable")]
        [Tooltip("Panel con los botones. F5 lo muestra/oculta.")]
        public GameObject Panel;
        [Tooltip("Dispara el banner de Super caída con PreviewCharacter.")]
        public Button SuperCaidaButton;
        [Tooltip("Personaje de prueba (p. ej. Tio_borracho / TestSeat).")]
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
            WireButton();
        }

        private void Update()
        {
#if !UNITY_EDITOR
            if (!Debug.isDebugBuild) return;
#endif
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || Panel == null) return;
            if (keyboard.f5Key.wasPressedThisFrame)
                Panel.SetActive(!Panel.activeSelf);
        }

        private void WireButton()
        {
            if (wired) return;
            wired = true;
            if (SuperCaidaButton == null) return;
            SuperCaidaButton.onClick.RemoveListener(PlaySuperCaidaBanner);
            SuperCaidaButton.onClick.AddListener(PlaySuperCaidaBanner);
        }

        /// <summary>Botón Super caída: reproduce banner + VFX con el personaje de preview.</summary>
        public void PlaySuperCaidaBanner()
        {
#if !UNITY_EDITOR
            if (!Debug.isDebugBuild) return;
#endif
            MatchFxOverlay fx = Overlay != null ? Overlay : FindAnyObjectByType<MatchFxOverlay>();
            MatchPresentationLibrary lib = Library;
            if (lib == null)
                lib = Resources.Load<MatchPresentationLibrary>("Malandro/MatchPresentationLibrary");
            if (fx == null || lib == null)
            {
                Debug.LogWarning("MatchFxDebugMenu: falta MatchFxOverlay o MatchPresentationLibrary.");
                return;
            }

            CharacterDefinition character = PreviewCharacter;
            if (character == null)
            {
                MatchLayoutSettings layout = Layout != null
                    ? Layout
                    : Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
                if (layout != null)
                    character = layout.TestSeatCharacter;
            }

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
        }
    }
}
