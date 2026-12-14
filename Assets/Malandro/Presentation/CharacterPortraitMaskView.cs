using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace Malandro.Presentation
{
    /// <summary>
    /// Contenedor editable: máscara UI + hijo Art.
    /// Detrás de Frame/Light y delante del Back. Visible en Edit Mode con PreviewCharacter.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class CharacterPortraitMaskView : MonoBehaviour
    {
        [Header("Editable en prefab")]
        public RectTransform MaskRoot;
        public Image MaskImage;
        public Mask UiMask;
        public RectTransform ArtRect;
        public Image ArtImage;

        [Tooltip("Máscara default de este asiento (p. ej. portrait rounded).")]
        public MaskDefinition DefaultMask;

        [Header("Preview (Edit Mode + fallback)")]
        [Tooltip("Personaje cuyo MasterArt se muestra en el editor (y si el cast no asigna otro).")]
        public CharacterDefinition PreviewCharacter;

        [Tooltip("Situación de preview/framing de esta vista (Portrait en asientos; SuperCaida en banner).")]
        public CharacterArtSituation PreviewSituation = CharacterArtSituation.Portrait;

        [Tooltip("Si true, el arte cubre la máscara (cover) antes de aplicar offset/zoom de la ficha.")]
        public bool CoverMask = true;

        [SerializeField] private bool hideLegacyPortraitWhenActive = true;

        private Image legacyPortrait;
        private CharacterDefinition lastApplied;
        private bool lastHold;
        private CharacterArtSituation lastSituation = CharacterArtSituation.Portrait;

        public void BindLegacyPortrait(Image portrait)
        {
            if (portrait != null && portrait != MaskImage)
                legacyPortrait = portrait;
        }

        private void OnEnable()
        {
            EnsureWired();
            if (!Application.isPlaying)
                RefreshPreview();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            EnsureWired();
            // Diferir un frame para que MaskDefinition.ResolvedMaskSprite esté listo.
            UnityEditor.EditorApplication.delayCall += EditorRefreshIfAlive;
        }

        private void EditorRefreshIfAlive()
        {
            if (this == null) return;
            if (!Application.isPlaying)
                RefreshPreview();
        }
#endif

        /// <summary>Edit Mode: pinta PreviewCharacter (o Hold Art si el toggle de editor está activo).</summary>
        public void RefreshPreview()
        {
            Apply(PreviewCharacter, EditorHoldPreviewActive(PreviewCharacter), PreviewSituation, 0);
        }

        /// <summary>
        /// Reaplica framing/arte desde la ficha en Scene y Prefab Mode (stage incluido).
        /// Cada vista usa su PreviewSituation / lastSituation (banner SuperCaida ≠ portrait).
        /// No marca dirty el prefab: el encuadre vive en la CharacterDefinition.
        /// </summary>
        public static void EditorRefreshViewsForCharacter(CharacterDefinition character)
        {
            if (character == null) return;

            List<CharacterPortraitMaskView> views = CollectEditorMaskViews();
            for (int i = 0; i < views.Count; i++)
            {
                CharacterPortraitMaskView view = views[i];
                if (view == null) continue;

                bool matchesPreview = view.PreviewCharacter == character;
                bool matchesApplied = view.lastApplied == character;
                if (!matchesPreview && !matchesApplied) continue;

                CharacterDefinition applyChar = matchesApplied && view.lastApplied != null
                    ? view.lastApplied
                    : view.PreviewCharacter;
                if (applyChar == null) applyChar = character;

                bool hold = Application.isPlaying
                    ? view.lastHold
                    : EditorHoldPreviewActive(applyChar);
                // Banner Mask: PreviewSituation=SuperCaida → FindFraming SuperCaida.
                // Seat Portrait: PreviewSituation=Portrait → no usa el framing SuperCaida.
                CharacterArtSituation situation = matchesApplied && view.lastApplied != null
                    ? view.lastSituation
                    : view.PreviewSituation;
                view.Apply(applyChar, hold, situation, 0);
            }

#if UNITY_EDITOR
            UnityEditor.SceneView.RepaintAll();
#endif
        }

        /// <summary>
        /// Scene + Prefab Stage (FindObjectsByType no ve el contenido del Prefab Mode).
        /// </summary>
        public static List<CharacterPortraitMaskView> CollectEditorMaskViews()
        {
            var list = new List<CharacterPortraitMaskView>(16);
            var seen = new HashSet<CharacterPortraitMaskView>();

            CharacterPortraitMaskView[] sceneViews =
                Object.FindObjectsByType<CharacterPortraitMaskView>(FindObjectsInactive.Include);
            AddMaskViews(list, seen, sceneViews);

#if UNITY_EDITOR
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.prefabContentsRoot != null)
            {
                CharacterPortraitMaskView[] stageViews =
                    stage.prefabContentsRoot.GetComponentsInChildren<CharacterPortraitMaskView>(true);
                AddMaskViews(list, seen, stageViews);
            }
#endif
            return list;
        }

        private static void AddMaskViews(
            List<CharacterPortraitMaskView> list,
            HashSet<CharacterPortraitMaskView> seen,
            CharacterPortraitMaskView[] views)
        {
            if (views == null) return;
            for (int i = 0; i < views.Length; i++)
            {
                CharacterPortraitMaskView view = views[i];
                if (view == null) continue;
                if (!seen.Add(view)) continue;
                list.Add(view);
            }
        }

        /// <summary>True si esta vista es el Banner Mask (SuperCaida), no un asiento.</summary>
        public bool IsBannerMaskPreview
        {
            get { return CharacterArtMath.IsBannerMaskPreviewSituation(PreviewSituation); }
        }

        /// <summary>Editor-only: SessionState del toggle Hold Art junto al campo de la ficha.</summary>
        private static bool EditorHoldPreviewActive(CharacterDefinition character)
        {
#if UNITY_EDITOR
            if (character == null) return false;
            string path = UnityEditor.AssetDatabase.GetAssetPath(character);
            if (string.IsNullOrEmpty(path)) return false;
            string guid = UnityEditor.AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) return false;
            bool toggled = UnityEditor.SessionState.GetBool("Malandro.HoldArtPreview." + guid, false);
            return CharacterArtMath.UseHoldArtForEditorPreview(toggled, Application.isPlaying);
#else
            return false;
#endif
        }

        public bool UsesCharacter(CharacterDefinition character)
        {
            return character != null
                && (PreviewCharacter == character || lastApplied == character);
        }

        public string SeatObjectNameOrParent()
        {
            Transform p = transform.parent;
            if (p != null && p.name.StartsWith("Seat "))
                return p.name;
            return gameObject.name;
        }

        public void Apply(
            CharacterDefinition character,
            bool holdActive,
            CharacterArtSituation situation = CharacterArtSituation.Portrait,
            int portraitIndex = 0,
            MaskDefinition maskOverride = null)
        {
            EnsureWired();
            if (ArtImage == null) return;

            lastApplied = character;
            lastHold = holdActive;
            lastSituation = situation;

            MaskDefinition mask = maskOverride != null ? maskOverride : DefaultMask;
            if (maskOverride != null)
                DefaultMask = maskOverride;

            ConfigureMaskGraphic();

            bool useMaster = CharacterArtResolve.UsesMasterArtPipeline(character);
            if (!useMaster)
            {
                // Sin master art: no mostrar cuadro blanco vacío.
                ClearArt();
                SetMaskedVisible(false);
                return;
            }

            Sprite art = CharacterArtResolve.ResolveSprite(character, situation, holdActive, portraitIndex);
            if (art == null)
            {
                ClearArt();
                SetMaskedVisible(false);
                return;
            }

            SetMaskedVisible(true);
            ArtImage.sprite = art;
            ArtImage.preserveAspect = true;
            ArtImage.enabled = true;
            ArtImage.color = Color.white;
            ArtImage.maskable = true;
            ArtImage.raycastTarget = false;

            CharacterMaskFraming framingEntry = CharacterArtResolve.FindFraming(character, mask, situation);
            ArtFraming framing = framingEntry != null ? framingEntry.ToFraming() : ArtFraming.Default;
            ApplyFramingToArt(art, framing);
        }

        private void EnsureWired()
        {
            if (MaskRoot == null)
                MaskRoot = transform as RectTransform;
            if (MaskImage == null)
                MaskImage = GetComponent<Image>();
            if (UiMask == null)
                UiMask = GetComponent<Mask>();
            if (ArtRect == null)
            {
                Transform artT = transform.Find("Art");
                if (artT != null) ArtRect = artT as RectTransform;
            }
            if (ArtImage == null && ArtRect != null)
                ArtImage = ArtRect.GetComponent<Image>();
            EnsureLegacyPortraitBound();
        }

        /// <summary>
        /// El Image del asiento (padre) es el portrait legacy serializado en MatchCanvas.
        /// En Edit Mode BindLegacyPortrait no corre; hay que encontrarlo aquí para ocultarlo.
        /// </summary>
        private void EnsureLegacyPortraitBound()
        {
            if (legacyPortrait != null) return;
            Transform parent = transform.parent;
            if (parent == null) return;
            Image seatImage = parent.GetComponent<Image>();
            if (seatImage != null && seatImage != MaskImage)
                legacyPortrait = seatImage;
        }

        private void ConfigureMaskGraphic()
        {
            if (UiMask != null)
                UiMask.showMaskGraphic = false;

            if (MaskImage == null) return;

            Sprite maskSprite = null;
            if (DefaultMask != null)
                maskSprite = DefaultMask.ResolvedMaskSprite;

            if (maskSprite != null)
            {
                MaskImage.sprite = maskSprite;
                MaskImage.type = Image.Type.Simple;
                MaskImage.preserveAspect = false;
            }

            // Blanca para stencil; no se pinta (showMaskGraphic=false).
            MaskImage.color = Color.white;
            MaskImage.raycastTarget = false;
            MaskImage.enabled = true;
        }

        private void ApplyFramingToArt(Sprite art, ArtFraming framing)
        {
            if (ArtRect == null || art == null) return;

            RectTransform maskRt = MaskRoot != null ? MaskRoot : transform as RectTransform;
            Rect maskRect = maskRt != null ? maskRt.rect : new Rect(0, 0, 100, 100);
            float maskW = Mathf.Abs(maskRect.width);
            float maskH = Mathf.Abs(maskRect.height);
            if (maskW < 1f) maskW = 100f;
            if (maskH < 1f) maskH = 100f;

            float artW;
            float artH;
            CharacterArtMath.EffectiveArtPixelSize(
                art.rect.width, art.rect.height, framing.RotationDegrees, out artW, out artH);

            float outW;
            float outH;
            if (CoverMask)
                CharacterArtMath.CoverSize(maskW, maskH, artW, artH, out outW, out outH);
            else
            {
                outW = maskW;
                outH = maskH;
            }

            float sx, sy;
            CharacterArtMath.ScaleWithFlips(framing.Zoom, framing.FlipX, framing.FlipY, out sx, out sy);

            ArtRect.anchorMin = ArtRect.anchorMax = new Vector2(0.5f, 0.5f);
            ArtRect.pivot = new Vector2(0.5f, 0.5f);
            // sizeDelta usa el aspecto efectivo (sin deformar); Image.preserveAspect refuerza.
            ArtRect.sizeDelta = new Vector2(outW, outH);
            ArtRect.anchoredPosition = new Vector2(framing.OffsetX, framing.OffsetY);
            ArtRect.localScale = new Vector3(sx, sy, 1f);
            ArtRect.localRotation = Quaternion.Euler(0f, 0f, framing.RotationDegrees);

            if (ArtImage != null)
                ArtImage.preserveAspect = true;
        }

        /// <summary>Rect local actual de la máscara (para previas del Inspector).</summary>
        public Vector2 CurrentMaskRectSize
        {
            get
            {
                RectTransform maskRt = MaskRoot != null ? MaskRoot : transform as RectTransform;
                if (maskRt == null) return Vector2.zero;
                Rect r = maskRt.rect;
                return new Vector2(Mathf.Abs(r.width), Mathf.Abs(r.height));
            }
        }

        private void ClearArt()
        {
            if (ArtImage == null) return;
            ArtImage.sprite = null;
        }

        private void SetMaskedVisible(bool visible)
        {
            EnsureLegacyPortraitBound();

            GameObject rootGo = MaskRoot != null ? MaskRoot.gameObject : gameObject;
            if (rootGo != null && rootGo.activeSelf != visible)
                rootGo.SetActive(visible);

            if (hideLegacyPortraitWhenActive && legacyPortrait != null)
            {
                // Play y Edit Mode: no pintar el sprite full-seat debajo del Art enmascarado.
                legacyPortrait.enabled = !visible;
                if (visible)
                    legacyPortrait.color = new Color(1f, 1f, 1f, 0f);
                else if (legacyPortrait.color.a < 0.01f)
                    legacyPortrait.color = Color.white;
            }
        }

#if UNITY_EDITOR
        // Reaplicar si Randi mueve/escala la máscara en el editor.
        private Vector2 lastMaskSize;

        private void Update()
        {
            if (Application.isPlaying) return;
            if (!isActiveAndEnabled) return;
            RectTransform maskRt = MaskRoot != null ? MaskRoot : transform as RectTransform;
            if (maskRt == null) return;
            Vector2 size = maskRt.rect.size;
            if ((size - lastMaskSize).sqrMagnitude > 0.01f)
            {
                lastMaskSize = size;
                if (lastApplied != null || PreviewCharacter != null)
                {
                    CharacterDefinition ch = lastApplied != null ? lastApplied : PreviewCharacter;
                    CharacterArtSituation sit = lastApplied != null ? lastSituation : PreviewSituation;
                    Apply(ch, lastHold, sit, 0);
                }
            }
        }
#endif
    }
}
