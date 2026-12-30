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

        /// <summary>Última ficha aplicada a esta vista. character_vis la usa para detectar un preview ajeno.</summary>
        public CharacterDefinition LastAppliedCharacter
        {
            get { return lastApplied; }
        }
        private bool lastHold;
        private CharacterArtSituation lastSituation = CharacterArtSituation.Portrait;
        private MaskDefinition lastMaskOverride;
        private bool externalPortraitHeld;

        /// <summary>
        /// Si true, no reaplica framing desde la ficha (Rect tool libre en Mask/Art).
        /// Siempre presente en el DLL (no solo #if UNITY_EDITOR) para que Assembly-CSharp-Editor
        /// no falle CS0117 si el runtime se compiló sin define de editor.
        /// </summary>
        private static bool suspendFramingApply;

        public void BindLegacyPortrait(Image portrait)
        {
            if (portrait != null && portrait != MaskImage)
                legacyPortrait = portrait;
        }

        private void OnEnable()
        {
            EnsureWired();
            if (!Application.isPlaying && !UsesSharedTeamPhotoClip() && !UsesTeamThumbnailPortrait())
                RefreshPreview();
        }

        /// <summary>
        /// Pausa Apply desde framing mientras Randi edita con Rect tool.
        /// PushFramingToScene lo desactiva. Stub no-op en player builds.
        /// </summary>
        public static void SetSuspendFramingApply(bool suspend)
        {
            suspendFramingApply = suspend;
        }

        public static bool IsFramingApplySuspended
        {
            get { return suspendFramingApply; }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Solo cablear + sprite de máscara. NO Apply/framing: eso pisa el Rect tool.
            EnsureWired();
            UnityEditor.EditorApplication.delayCall += EditorConfigureMaskIfAlive;
        }

        private void EditorConfigureMaskIfAlive()
        {
            if (this == null || Application.isPlaying) return;
            if (UsesSharedTeamPhotoClip() || UsesTeamThumbnailPortrait()) return;
            if (externalPortraitHeld && UiMask != null && !UiMask.enabled) return;
            ConfigureMaskGraphic();
        }
#endif

        /// <summary>
        /// Edit Mode: asientos usan cast (PlayerTeam/RivalTeam/TestSeat) con PreviewCharacter
        /// como fallback; Banner Mask sigue con PreviewCharacter.
        /// RivalA/B aplican Situation PortraitRival (framing propio o fallback Portrait).
        /// </summary>
        public void RefreshPreview()
        {
            if (externalPortraitHeld) return;
            if (UsesSharedTeamPhotoClip() || UsesTeamThumbnailPortrait()) return;
            if (suspendFramingApply && !Application.isPlaying) return;
            CharacterDefinition character = ResolveEditModePreviewCharacter();
            Apply(character, EditorHoldPreviewActive(character), ResolveApplySituation(), 0);
        }

        /// <summary>
        /// Banner → PreviewSituation; asiento Us → Portrait; asiento Them → PortraitRival.
        /// </summary>
        public CharacterArtSituation ResolveApplySituation()
        {
            if (IsBannerMaskPreview) return PreviewSituation;
            SeatId seat;
            if (TryInferSeatId(out seat))
                return MatchCastMath.PortraitSituationForSeat(seat);
            return PreviewSituation;
        }

        /// <summary>
        /// Personaje que debe verse en Edit Mode (cast de equipos o PreviewCharacter).
        /// No muta el campo PreviewCharacter del prefab.
        /// </summary>
        public CharacterDefinition ResolveEditModePreviewCharacter()
        {
            if (Application.isPlaying || IsBannerMaskPreview)
                return PreviewCharacter;

            SeatId seat;
            if (!TryInferSeatId(out seat))
                return PreviewCharacter;

            MatchLayoutSettings layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
            if (layout == null)
                return PreviewCharacter;

            CharacterDefinition cast = MatchCastResolver.CharacterForSeat(
                layout.PlayerTeam,
                layout.RivalTeam,
                seat,
                layout.TestSeat,
                layout.TestSeatCharacter);
            return MatchCastMath.ResolveEditModeSeatArt(cast, PreviewCharacter);
        }

        /// <summary>True si este Portrait Mask cuelga de Seat RivalA / Partner / etc.</summary>
        public bool TryInferSeatId(out SeatId seat)
        {
            return MatchCastMath.TryParseSeatIdFromObjectName(SeatObjectNameOrParent(), out seat);
        }

#if UNITY_EDITOR
        /// <summary>
        /// character_vis registra esto para que un refresh del compañero no pinte
        /// las máscaras del personaje seleccionado.
        /// </summary>
        public static System.Func<CharacterPortraitMaskView, CharacterDefinition, bool> EditorSkipRefresh;
#endif

        /// <summary>
        /// Reaplica framing/arte desde la ficha en Scene y Prefab Mode (stage incluido).
        /// Cada vista usa su PreviewSituation / lastSituation (banner SuperCaida ≠ portrait).
        /// No marca dirty el prefab: el encuadre vive en la CharacterDefinition.
        /// </summary>
        public static void EditorRefreshViewsForCharacter(CharacterDefinition character)
        {
            if (character == null) return;

            suspendFramingApply = false;

            List<CharacterPortraitMaskView> views = CollectEditorMaskViews();
            for (int i = 0; i < views.Count; i++)
            {
                CharacterPortraitMaskView view = views[i];
                if (view == null) continue;
#if UNITY_EDITOR
                if (EditorSkipRefresh != null && EditorSkipRefresh(view, character))
                    continue;
#endif

                CharacterDefinition editResolved = Application.isPlaying
                    ? null
                    : view.ResolveEditModePreviewCharacter();
                bool matchesPreview = view.PreviewCharacter == character;
                bool matchesApplied = view.lastApplied == character;
                bool matchesCast = editResolved == character;
                if (!matchesPreview && !matchesApplied && !matchesCast) continue;

                CharacterDefinition applyChar = matchesCast && editResolved != null
                    ? editResolved
                    : (matchesApplied && view.lastApplied != null
                        ? view.lastApplied
                        : view.PreviewCharacter);
                if (applyChar == null) applyChar = character;

                bool hold = Application.isPlaying
                    ? view.lastHold
                    : EditorHoldPreviewActive(applyChar);
                CharacterArtSituation situation = view.ResolveApplySituation();
                if (matchesApplied && view.lastApplied != null && view.IsBannerMaskPreview)
                    situation = view.lastSituation;
                if (view.externalPortraitHeld) continue;
                view.Apply(applyChar, hold, situation, 0);
            }

#if UNITY_EDITOR
            UnityEditor.SceneView.RepaintAll();
#endif
        }

        /// <summary>
        /// Tras Stop (exit Play): limpia suspend y reaplica framing de cada vista
        /// (Portrait de asientos + Banner Mask) para que el Art vivo no quede con valores de Play.
        /// </summary>
        public static void EditorRestoreAllViewsFromFraming()
        {
            suspendFramingApply = false;
            if (Application.isPlaying) return;

            List<CharacterPortraitMaskView> views = CollectEditorMaskViews();
            for (int i = 0; i < views.Count; i++)
            {
                CharacterPortraitMaskView view = views[i];
                if (view == null) continue;
                view.RefreshPreview();
            }

#if UNITY_EDITOR
            UnityEditor.SceneView.RepaintAll();
#endif
        }

        /// <summary>
        /// Edit Mode: reaplica cast de PlayerTeam/RivalTeam/TestSeat a todos los Portrait Mask
        /// de asiento (no toca el campo PreviewCharacter; Banner Mask no cambia).
        /// </summary>
        public static void EditorRefreshAllSeatCastPreviews()
        {
            suspendFramingApply = false;
            if (Application.isPlaying) return;

            List<CharacterPortraitMaskView> views = CollectEditorMaskViews();
            for (int i = 0; i < views.Count; i++)
            {
                CharacterPortraitMaskView view = views[i];
                if (view == null || view.IsBannerMaskPreview) continue;
                view.RefreshPreview();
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
            if (character == null) return false;
            if (PreviewCharacter == character || lastApplied == character) return true;
            // Edit Mode: cast de equipos manda aunque PreviewCharacter del prefab sea otro
            // (p. ej. Miria en SeatB tras Refrescar; PreviewCharacter sigue siendo Lombriz).
            if (!Application.isPlaying && !IsBannerMaskPreview)
                return ResolveEditModePreviewCharacter() == character;
            return false;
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
            if (externalPortraitHeld) return;
            if (suspendFramingApply && !Application.isPlaying)
                return;
            EnsureWired();
            if (ArtImage == null) return;

            lastApplied = character;
            lastHold = holdActive;
            lastSituation = situation;
            lastMaskOverride = maskOverride;

            // No pisar DefaultMask del prefab (Play mutaba el banner y Prefab Mode quedaba raro).
            MaskDefinition mask = maskOverride != null ? maskOverride : DefaultMask;
            ConfigureMaskGraphic(mask);

            bool useMaster = CharacterArtResolve.UsesMasterArtPipeline(character);
            if (!useMaster)
            {
                ClearArt();
                SetMaskedVisible(false);
                return;
            }

            Sprite art = CharacterArtResolve.ResolveSprite(character, situation, holdActive, portraitIndex);
            if (art == null)
            {
                ClearArt();
                SetMaskedVisible(false);
                Debug.LogWarning(
                    MatchFxBannerShowMath.LogNullMasterSprite
                    + " character="
                    + (character != null ? character.name : "null")
                    + " situation="
                    + situation);
                return;
            }

            SetMaskedVisible(true);
            ArtImage.sprite = art;
            ArtImage.preserveAspect = true;
            ArtImage.enabled = true;
            ArtImage.color = Color.white;
            ArtImage.maskable = true;
            // true: Prefab/Scene pick; Play lo tapa el CanvasGroup del FX Overlay / banner.
            ArtImage.raycastTarget = true;

            CharacterMaskFraming framingEntry = CharacterArtResolve.FindFraming(character, mask, situation);
            ArtFraming framing = framingEntry != null ? framingEntry.ToFraming() : ArtFraming.Default;
            ApplyFramingToArt(art, framing);
        }

        /// <summary>
        /// Muestra un sprite externo con máscara y encuadre propios, sin leer CharacterDefinition.
        /// Usado por la foto de equipo. RefreshPreview no pisa este arte hasta ClearExternalPortrait.
        /// </summary>
        public void ApplyExternalPortrait(Sprite art, MaskDefinition mask, ArtFraming framing, bool coverMask)
        {
            ApplyExternalPortrait(art, mask, framing, coverMask, true);
        }

        public void ApplyExternalPortrait(
            Sprite art,
            MaskDefinition mask,
            ArtFraming framing,
            bool coverMask,
            bool clipWithOwnMask)
        {
            externalPortraitHeld = true;
            EnsureWired();
            if (ArtImage == null) return;

            if (clipWithOwnMask)
            {
                MaskDefinition useMask = mask != null ? mask : DefaultMask;
                ConfigureMaskGraphic(useMask);
                if (UiMask != null)
                    UiMask.enabled = true;
            }
            else
            {
                if (UiMask != null)
                    UiMask.enabled = false;
                if (MaskImage != null)
                    MaskImage.enabled = false;
            }

            if (art == null)
            {
                ClearArt();
                SetMaskedVisible(false);
                return;
            }

            SetMaskedVisible(true);
            ArtImage.sprite = art;
            ArtImage.color = Color.white;
            ArtImage.maskable = true;
            ArtImage.enabled = true;
            ArtImage.raycastTarget = true;
            bool previousCover = CoverMask;
            CoverMask = coverMask;
            ApplyFramingToArt(art, framing);
            CoverMask = previousCover;
        }

        /// <summary>
        /// Pone el sprite externo y deja posición, tamaño, escala y rotación del Art como están en el Inspector.
        /// </summary>
        public void ApplyExternalPortraitKeepingLayout(Sprite art)
        {
            externalPortraitHeld = true;
            EnsureWired();
            if (ArtImage == null) return;

            if (UiMask != null)
                UiMask.enabled = false;
            if (MaskImage != null)
                MaskImage.enabled = false;

            if (art == null)
            {
                ClearArt();
                SetMaskedVisible(false);
                return;
            }

            SetMaskedVisible(true);
            ArtImage.sprite = art;
            ArtImage.color = Color.white;
            ArtImage.maskable = true;
            ArtImage.enabled = true;
            ArtImage.raycastTarget = true;
        }

        public void ClearExternalPortrait()
        {
            externalPortraitHeld = false;
        }

        /// <summary>
        /// Solo asigna sprite/máscara sin pisar RectTransform del Art (Rect tool / captura).
        /// </summary>
        public void EnsurePreviewArtSpriteOnly()
        {
            if (externalPortraitHeld) return;
            EnsureWired();
            ConfigureMaskGraphic();
            CharacterDefinition ch = lastApplied != null ? lastApplied : PreviewCharacter;
            if (ch == null || ArtImage == null) return;
            if (!CharacterArtResolve.UsesMasterArtPipeline(ch)) return;

            CharacterArtSituation sit = lastApplied != null ? lastSituation : PreviewSituation;
            Sprite art = CharacterArtResolve.ResolveSprite(
                ch, sit, EditorHoldPreviewActive(ch), 0);
            if (art == null) return;
            ArtImage.sprite = art;
            ArtImage.enabled = true;
            ArtImage.color = Color.white;
            ArtImage.maskable = true;
            SetMaskedVisible(true);
        }

        /// <summary>
        /// Member A/B cuelgan de Team Photo Mask. Ese padre recorta las dos ilustraciones.
        /// </summary>
        public bool UsesSharedTeamPhotoClip()
        {
            Transform parent = transform.parent;
            return parent != null && parent.GetComponent<Malandro.Flow.TeamPhotoMaskView>() != null;
        }

        /// <summary>
        /// Portrait de una miniatura. El encuadre lo aplica TeamThumbnailView desde el Team.
        /// </summary>
        public bool UsesTeamThumbnailPortrait()
        {
            Transform parent = transform.parent;
            return parent != null && parent.GetComponent<Malandro.Flow.TeamThumbnailView>() != null;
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
            ConfigureMaskGraphic(DefaultMask);
        }

        private void ConfigureMaskGraphic(MaskDefinition mask)
        {
            if (UiMask != null)
                UiMask.showMaskGraphic = false;

            if (MaskImage == null) return;

            Sprite maskSprite = null;
            if (mask != null)
                maskSprite = mask.ResolvedMaskSprite;

            if (maskSprite != null)
            {
                MaskImage.sprite = maskSprite;
                MaskImage.type = Image.Type.Simple;
                MaskImage.preserveAspect = false;
            }

            MaskImage.color = Color.white;
            MaskImage.raycastTarget = true;
            MaskImage.enabled = true;
        }

        private void ApplyFramingToArt(Sprite art, ArtFraming framing)
        {
            if (ArtRect == null || art == null) return;

            RectTransform maskRt = MaskRoot != null ? MaskRoot : transform as RectTransform;
            Rect maskRect = maskRt != null ? maskRt.rect : new Rect(0, 0, 100, 100);
            float measuredW = Mathf.Abs(maskRect.width);
            float measuredH = Mathf.Abs(maskRect.height);
            float maskW = MatchFxBannerShowMath.EffectiveMaskAxis(measuredW);
            float maskH = MatchFxBannerShowMath.EffectiveMaskAxis(measuredH);

            float sizeW, sizeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                maskW, maskH,
                art.rect.width, art.rect.height,
                framing, CoverMask,
                out sizeW, out sizeH, out posX, out posY, out sx, out sy, out rot);

            ArtRect.anchorMin = ArtRect.anchorMax = new Vector2(0.5f, 0.5f);
            ArtRect.pivot = new Vector2(0.5f, 0.5f);
            ArtRect.sizeDelta = new Vector2(sizeW, sizeH);
            ArtRect.anchoredPosition = new Vector2(posX, posY);
            ArtRect.localScale = new Vector3(sx, sy, 1f);
            ArtRect.localRotation = Quaternion.Euler(0f, 0f, rot);

            if (ArtImage != null)
            {
                // CoverSize ya fija el aspecto: preserveAspect false evita letterbox ≠ previa GUI.
                ArtImage.preserveAspect = false;
                ArtImage.enabled = true;
            }
        }

        /// <summary>Tras HideBanner / SetActive: reaplica el último personaje con el rect ya layout-eado.</summary>
        public void ReapplyLastAfterLayout()
        {
            if (lastApplied == null) return;
            Apply(lastApplied, lastHold, lastSituation, 0, lastMaskOverride);
        }

        /// <summary>
        /// Estado real del hijo Art (lo que ve Scene). False si no hay rect usable.
        /// </summary>
        public bool TryGetLiveArtLayout(
            out float sizeW,
            out float sizeH,
            out float posX,
            out float posY,
            out float scaleX,
            out float scaleY,
            out float rotationDegrees)
        {
            sizeW = sizeH = posX = posY = scaleX = scaleY = rotationDegrees = 0f;
            if (ArtRect == null) return false;
            Vector2 size = ArtRect.sizeDelta;
            if (Mathf.Abs(size.x) < 1f || Mathf.Abs(size.y) < 1f) return false;
            sizeW = size.x;
            sizeH = size.y;
            Vector2 pos = ArtRect.anchoredPosition;
            posX = pos.x;
            posY = pos.y;
            Vector3 sc = ArtRect.localScale;
            scaleX = sc.x;
            scaleY = sc.y;
            rotationDegrees = ArtRect.localEulerAngles.z;
            return true;
        }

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
                legacyPortrait.enabled = !visible;
                if (visible)
                    legacyPortrait.color = new Color(1f, 1f, 1f, 0f);
                else if (legacyPortrait.color.a < 0.01f)
                    legacyPortrait.color = Color.white;
            }
        }
    }
}
