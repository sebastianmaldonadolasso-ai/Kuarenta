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
    /// Slot de ítem editable en prefab/escena (Powerup 0/1 = slots inferiores del HUD).
    /// No crea UI en runtime: solo enlaza datos a nodos ya existentes.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class ItemSlotView : MonoBehaviour
    {
        [Header("Editable en prefab")]
        public RectTransform SlotRoot;
        public Image BackgroundImage;
        public Image FrameImage;
        [Tooltip("Icono legacy (hijo Item). Se oculta si hay Item Mask.")]
        public Image IconImage;

        [Header("Máscara (pipeline como personajes; cuadrada por ahora)")]
        public RectTransform MaskRoot;
        public Image MaskImage;
        public Mask UiMask;
        public RectTransform ArtRect;
        public Image ArtImage;
        public MaskDefinition DefaultMask;

        [Header("Slot / preview")]
        public ItemSlotId SlotId = ItemSlotId.Slot0;
        [Tooltip("Ítem mostrado en Edit Mode (y fallback si el equipo no asigna).")]
        public ItemDefinition PreviewItem;
        [Tooltip("Si true, el arte cubre la máscara antes de aplicar offset/zoom.")]
        public bool CoverMask = true;

        private ItemDefinition lastApplied;
        private bool lastHold;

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
            // Tras Save Unity revalida el prefab: reaplicar sin borrar lastApplied/PreviewItem.
            UnityEditor.EditorApplication.delayCall += EditorRefreshIfAlive;
        }

        private void EditorRefreshIfAlive()
        {
            if (this == null || Application.isPlaying) return;
            // Preferir PreviewItem; si falta, lastApplied (previa del Inspector de ítem).
            RefreshPreview();
        }
#endif

        public void RefreshPreview()
        {
            // Tras Save/OnValidate PreviewItem suele ser null: no borrar la previa del editor.
            ItemDefinition item = PreviewItem != null ? PreviewItem : lastApplied;
            Apply(item, lastHold);
        }

        public void Apply(ItemDefinition item, bool holdActive = false)
        {
            EnsureWired();
            if (item != null)
            {
                lastApplied = item;
                lastHold = holdActive;
            }

            Sprite art = item != null
                ? item.ResolveArt(ItemArtSituation.Icon, holdActive)
                : null;

            if (MaskRoot != null && ArtImage != null)
            {
                ApplyMaskedArt(item, art);
                if (IconImage != null)
                    IconImage.enabled = false;
            }
            else if (IconImage != null)
            {
                IconImage.enabled = art != null;
                if (art != null)
                    IconImage.sprite = art;
                IconImage.preserveAspect = true;
            }
        }

        public bool UsesItem(ItemDefinition item)
        {
            if (item == null) return false;
            return PreviewItem == item || lastApplied == item;
        }

        public ItemDefinition LastAppliedItem
        {
            get { return lastApplied; }
        }

        public static void EditorRefreshViewsForItem(ItemDefinition item)
        {
            EditorApplyItemToAllSlots(item, holdActive: false, onlyMatching: true);
        }

        /// <summary>
        /// Editor: reaplica la ficha a slots vivos (Scene / Prefab Mode).
        /// Si onlyMatching=false, pinta todos los Powerup (previa en vivo al editar).
        /// </summary>
        public static void EditorApplyItemToAllSlots(
            ItemDefinition item,
            bool holdActive,
            bool onlyMatching)
        {
            if (item == null) return;
            List<ItemSlotView> views = CollectEditorSlotViews();
            for (int i = 0; i < views.Count; i++)
            {
                ItemSlotView view = views[i];
                if (view == null) continue;
                if (onlyMatching && !view.UsesItem(item) && view.PreviewItem != null)
                    continue;
                view.Apply(item, holdActive);
            }
#if UNITY_EDITOR
            UnityEditor.SceneView.RepaintAll();
#endif
        }

        public static List<ItemSlotView> CollectEditorSlotViews()
        {
            var list = new List<ItemSlotView>(4);
            var seen = new HashSet<ItemSlotView>();

            ItemSlotView[] sceneViews =
                Object.FindObjectsByType<ItemSlotView>(FindObjectsInactive.Include);
            AddViews(list, seen, sceneViews);

#if UNITY_EDITOR
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.prefabContentsRoot != null)
            {
                ItemSlotView[] stageViews =
                    stage.prefabContentsRoot.GetComponentsInChildren<ItemSlotView>(true);
                AddViews(list, seen, stageViews);
            }
#endif
            return list;
        }

        private static void AddViews(
            List<ItemSlotView> list,
            HashSet<ItemSlotView> seen,
            ItemSlotView[] views)
        {
            if (views == null) return;
            for (int i = 0; i < views.Length; i++)
            {
                ItemSlotView view = views[i];
                if (view == null) continue;
                if (!seen.Add(view)) continue;
                list.Add(view);
            }
        }

        private void ApplyMaskedArt(ItemDefinition item, Sprite art)
        {
            ItemMaskFraming framing = item != null ? ItemArtResolve.FindIconFraming(item) : null;
            MaskDefinition maskDef = framing != null && framing.Mask != null
                ? framing.Mask
                : DefaultMask;

            float side = framing != null
                ? framing.ResolvedSquareMaskSize
                : ItemMath.DefaultSquareMaskSize;
            Vector2 maskOffset = framing != null ? framing.MaskOffset : Vector2.zero;

            if (MaskRoot != null)
            {
                MaskRoot.anchorMin = MaskRoot.anchorMax = new Vector2(0.5f, 0.5f);
                MaskRoot.pivot = new Vector2(0.5f, 0.5f);
                MaskRoot.sizeDelta = new Vector2(side, side);
                MaskRoot.anchoredPosition = maskOffset;
                MaskRoot.localScale = Vector3.one;
                MaskRoot.localRotation = Quaternion.identity;
            }

            if (MaskImage != null)
            {
                // No borrar sprite si ResolvedMaskSprite es null a mitad de un rebuild.
                Sprite maskSprite = maskDef != null ? maskDef.ResolvedMaskSprite : null;
                if (maskSprite != null)
                    MaskImage.sprite = maskSprite;
                MaskImage.enabled = true;
                MaskImage.color = Color.white;
                MaskImage.raycastTarget = false;
            }

            if (UiMask != null)
                UiMask.showMaskGraphic = false;

            if (ArtImage == null) return;

            if (art != null)
            {
                ArtImage.enabled = true;
                ArtImage.sprite = art;
            }
            // item null / sin arte: no apagar si ya había sprite (evita flash al Save/OnValidate).
            else if (item == null && ArtImage.sprite != null)
            {
                ArtImage.enabled = true;
            }
            else
            {
                ArtImage.enabled = false;
            }

            ArtImage.preserveAspect = true;
            ArtImage.raycastTarget = false;

            if (ArtRect == null) return;
            if (art == null && ArtImage.sprite == null) return;

            Sprite layoutArt = art != null ? art : ArtImage.sprite;
            ArtFraming artFraming = framing != null ? framing.ToFraming() : ArtFraming.Default;
            float artW = layoutArt != null ? Mathf.Max(1f, layoutArt.rect.width) : 1f;
            float artH = layoutArt != null ? Mathf.Max(1f, layoutArt.rect.height) : 1f;

            float sizeW, sizeH, posX, posY, scaleX, scaleY, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                side, side, artW, artH, artFraming, CoverMask,
                out sizeW, out sizeH, out posX, out posY, out scaleX, out scaleY, out rot);

            ArtRect.anchorMin = ArtRect.anchorMax = new Vector2(0.5f, 0.5f);
            ArtRect.pivot = new Vector2(0.5f, 0.5f);
            ArtRect.sizeDelta = new Vector2(Mathf.Max(1f, sizeW), Mathf.Max(1f, sizeH));
            ArtRect.anchoredPosition = new Vector2(posX, posY);
            ArtRect.localScale = new Vector3(scaleX, scaleY, 1f);
            ArtRect.localRotation = Quaternion.Euler(0f, 0f, rot);
        }

        public void EnsureWired()
        {
            if (SlotRoot == null)
                SlotRoot = transform as RectTransform;

            if (BackgroundImage == null)
                BackgroundImage = GetComponent<Image>();

            if (FrameImage == null)
            {
                Transform frame = transform.Find("Frame");
                if (frame != null) FrameImage = frame.GetComponent<Image>();
            }

            if (IconImage == null)
            {
                Transform item = transform.Find("Item");
                if (item != null) IconImage = item.GetComponent<Image>();
            }

            if (MaskRoot == null)
            {
                Transform mask = transform.Find("Item Mask");
                if (mask != null) MaskRoot = mask as RectTransform;
            }

            if (MaskRoot != null)
            {
                if (MaskImage == null) MaskImage = MaskRoot.GetComponent<Image>();
                if (UiMask == null) UiMask = MaskRoot.GetComponent<Mask>();
                if (ArtRect == null)
                {
                    Transform art = MaskRoot.Find("Art");
                    if (art != null) ArtRect = art as RectTransform;
                }
                if (ArtImage == null && ArtRect != null)
                    ArtImage = ArtRect.GetComponent<Image>();
            }
        }
    }
}
