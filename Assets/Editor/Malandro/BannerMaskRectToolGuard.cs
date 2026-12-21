using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Al manipular Banner Mask / Art con Rect tool: suspende Apply de framing
    /// para no pisar el drag. Menú para convertir Art → MaskFraming.
    /// </summary>
    [InitializeOnLoad]
    public static class BannerMaskRectToolGuard
    {
        static BannerMaskRectToolGuard()
        {
            Selection.selectionChanged -= OnSelectionChanged;
            Selection.selectionChanged += OnSelectionChanged;
            PrefabStage.prefabStageOpened -= OnPrefabStageOpened;
            PrefabStage.prefabStageOpened += OnPrefabStageOpened;
            PrefabStage.prefabSaving -= OnPrefabSaving;
            PrefabStage.prefabSaving += OnPrefabSaving;
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;
        }

        private static void OnPrefabStageOpened(PrefabStage stage)
        {
            if (stage == null || stage.prefabContentsRoot == null) return;
            SuperCaidaBannerView banner =
                stage.prefabContentsRoot.GetComponent<SuperCaidaBannerView>();
            if (banner == null)
                banner = stage.prefabContentsRoot.GetComponentInChildren<SuperCaidaBannerView>(true);
            if (banner == null) return;
            banner.EnsureEditModePicking();
            // Siempre reaplicar framing al abrir: el Art serializado (p.ej. sizeDelta 1024×874)
            // puede contradecir CoverSize de runtime (768×655) y dejar Scene ≠ Play.
            ForceApplyBannerFraming(banner);
        }

        private static void OnPrefabSaving(GameObject prefabContentsRoot)
        {
            if (prefabContentsRoot == null) return;
            SuperCaidaBannerView banner =
                prefabContentsRoot.GetComponent<SuperCaidaBannerView>();
            if (banner == null)
                banner = prefabContentsRoot.GetComponentInChildren<SuperCaidaBannerView>(true);
            if (banner == null) return;
            // Antes de guardar: Art = mismo Apply que Play (no dejar sizeDelta del Rect tool).
            ForceApplyBannerFraming(banner);
        }

        private static bool _lastRectEditing;

        private static void OnEditorUpdate()
        {
            if (Application.isPlaying) return;
            // Tools.currentChanged no es API pública en Unity 6: poll al cambiar Rect tool.
            bool editing = SelectionOwnsBannerMaskOrArt() && Tools.current == Tool.Rect;
            if (editing == _lastRectEditing) return;
            _lastRectEditing = editing;
            UpdateSuspendFromToolAndSelection(editing);
        }

        private static void OnSelectionChanged()
        {
            if (Application.isPlaying) return;
            bool editing = SelectionOwnsBannerMaskOrArt() && Tools.current == Tool.Rect;
            _lastRectEditing = editing;
            UpdateSuspendFromToolAndSelection(editing);
            if (SelectionOwnsBannerMaskOrArt())
                EnsureMaskSpriteOnSelection();
        }

        /// <summary>
        /// Solo suspender Apply mientras el Rect tool edita Mask/Art.
        /// Seleccionar Mask sin Rect tool ya no deja Art desfasado del framing.
        /// </summary>
        private static void UpdateSuspendFromToolAndSelection(bool editingBannerRect)
        {
            bool wasSuspended = CharacterPortraitMaskView.IsFramingApplySuspended;
            CharacterPortraitMaskView.SetSuspendFramingApply(editingBannerRect);

            if (wasSuspended && !editingBannerRect)
            {
                CharacterPortraitMaskView banner = FindBannerMaskInContext();
                if (banner != null && banner.PreviewCharacter != null)
                    CharacterPortraitMaskView.EditorRefreshViewsForCharacter(banner.PreviewCharacter);
            }
        }

        private static void ForceApplyBannerFraming(SuperCaidaBannerView banner)
        {
            if (banner == null) return;
            // Misma caja que Play antes de Apply (máscara 1536×945.3 @ DesignSize 3840×2160).
            banner.ApplyDesignSizeAndLayerOrder();
            if (banner.PortraitMask == null) return;
            CharacterPortraitMaskView.SetSuspendFramingApply(false);
            banner.PortraitMask.RefreshPreview();
            if (banner.PortraitMask.PreviewCharacter != null)
            {
                CharacterPortraitMaskView.EditorRefreshViewsForCharacter(
                    banner.PortraitMask.PreviewCharacter);
            }
        }

        private static bool SelectionOwnsBannerMaskOrArt()
        {
            GameObject go = Selection.activeGameObject;
            if (go == null) return false;
            CharacterPortraitMaskView mask = go.GetComponent<CharacterPortraitMaskView>();
            if (mask != null && mask.IsBannerMaskPreview) return true;
            if (go.name == "Art")
            {
                CharacterPortraitMaskView parent =
                    go.GetComponentInParent<CharacterPortraitMaskView>();
                if (parent != null && parent.IsBannerMaskPreview) return true;
            }

            return false;
        }

        private static void EnsureMaskSpriteOnSelection()
        {
            CharacterPortraitMaskView view = null;
            GameObject go = Selection.activeGameObject;
            if (go == null) return;
            view = go.GetComponent<CharacterPortraitMaskView>();
            if (view == null)
                view = go.GetComponentInParent<CharacterPortraitMaskView>();
            if (view == null || !view.IsBannerMaskPreview) return;
            view.EnsurePreviewArtSpriteOnly();
        }

        public const string MenuCapture =
            "Malandro/Capture Banner Art Rect To SuperCaida Framing";

        [MenuItem(MenuCapture, false, 52)]
        public static void CaptureArtRectToFraming()
        {
            CharacterPortraitMaskView view = FindBannerMaskInContext();
            if (view == null || view.ArtRect == null)
            {
                EditorUtility.DisplayDialog(
                    "Malandro",
                    "Abrí SuperCaidaBanner.prefab (o MatchCanvas) y seleccioná Banner Mask / Art.",
                    "OK");
                return;
            }

            CharacterDefinition character = view.PreviewCharacter;
            if (character == null)
            {
                EditorUtility.DisplayDialog("Malandro", "Banner Mask sin PreviewCharacter.", "OK");
                return;
            }

            MaskDefinition mask = view.DefaultMask;
            CharacterMaskFraming framing = CharacterArtResolve.FindFraming(
                character, mask, CharacterArtSituation.SuperCaida);
            if (framing == null)
            {
                EditorUtility.DisplayDialog(
                    "Malandro",
                    "Falta MaskFraming SuperCaida en " + character.name + ".",
                    "OK");
                return;
            }

            Undo.RecordObject(character, "Capture banner Art to SuperCaida framing");
            RectTransform art = view.ArtRect;
            framing.Offset = art.anchoredPosition;
            float zoom = Mathf.Abs(art.localScale.x);
            if (zoom < CharacterArtMath.MinZoom) zoom = CharacterArtMath.MinZoom;
            if (zoom > CharacterArtMath.MaxZoom) zoom = CharacterArtMath.MaxZoom;
            framing.Zoom = zoom;
            framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(art.localEulerAngles.z);
            framing.FlipHorizontal = art.localScale.x < 0f;
            framing.FlipVertical = art.localScale.y < 0f;
            EditorUtility.SetDirty(character);
            AssetDatabase.SaveAssets();

            CharacterPortraitMaskView.SetSuspendFramingApply(false);
            CharacterPortraitMaskView.EditorRefreshViewsForCharacter(character);

            EditorUtility.DisplayDialog(
                "Malandro",
                "Art Rect → MaskFraming SuperCaida en " + character.name + ".\n"
                + "Offset/Zoom/Rot/Flip actualizados. El Inspector de la ficha queda sincronizado.",
                "OK");
        }

        [MenuItem(MenuCapture, true)]
        public static bool CaptureArtRectToFramingValidate()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode
                   && FindBannerMaskInContext() != null;
        }

        private static CharacterPortraitMaskView FindBannerMaskInContext()
        {
            GameObject go = Selection.activeGameObject;
            if (go != null)
            {
                CharacterPortraitMaskView v = go.GetComponent<CharacterPortraitMaskView>();
                if (v != null && v.IsBannerMaskPreview) return v;
                v = go.GetComponentInParent<CharacterPortraitMaskView>();
                if (v != null && v.IsBannerMaskPreview) return v;
            }

            System.Collections.Generic.List<CharacterPortraitMaskView> all =
                CharacterPortraitMaskView.CollectEditorMaskViews();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && all[i].IsBannerMaskPreview)
                    return all[i];
            }

            return null;
        }
    }
}
