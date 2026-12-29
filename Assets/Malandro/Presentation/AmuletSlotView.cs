using Malandro.Content;
using Malandro.Core;
using Malandro.Flow;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Presentation
{
    /// <summary>
    /// Slot de amuleto pasivo. Máscara y arte editables en Scene. Sin click de uso.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class AmuletSlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public int SlotIndex;
        public TeamDefinition OwnerTeam;
        [Tooltip("Si está activo, el slot muestra el equipo rival de MatchLayoutSettings. El OwnerTeam de Play lo asigna la partida.")]
        public bool RivalSide;
        public RectTransform SlotRoot;
        public Image BackgroundImage;
        public RectTransform MaskRoot;
        public Image MaskImage;
        public Mask UiMask;
        public Image TierBaseImage;
        public RectTransform ArtRect;
        public Image ArtImage;
        public MaskDefinition DefaultMask;
        public bool CoverMask = true;
        [Tooltip("Framing de la ficha que lee este slot de partida.")]
        public ItemArtSituation ArtSituation = ItemArtSituation.Match;

        private void OnEnable()
        {
            EnsureWired();
            RefreshFromTeam();
        }

        public void RefreshFromTeam()
        {
            TeamDefinition team = ResolveTeam();
            int count = team != null ? team.ResolvedAmuletSlotCount : 5;
            bool shown = SlotIndex >= 0 && SlotIndex < count;
            if (shown && !gameObject.activeSelf)
                gameObject.SetActive(true);
            if (!shown)
            {
                if (gameObject.activeSelf)
                    gameObject.SetActive(false);
                return;
            }

            ItemDefinition item = team != null ? team.GetAmuletSlot(SlotIndex) : null;
            Apply(item);
        }

        public ItemDefinition EquippedItem()
        {
            TeamDefinition team = ResolveTeam();
            return team != null ? team.GetAmuletSlot(SlotIndex) : null;
        }

        public bool UsesItem(ItemDefinition item)
        {
            if (item == null) return false;
            return EquippedItem() == item;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Application.isPlaying) return;
            ItemDefinition item = EquippedItem();
            if (item == null) return;
            AmuletTooltipView tooltip = ResolveTooltip();
            if (tooltip == null) return;
            RectTransform beside = SlotRoot != null ? SlotRoot : transform as RectTransform;
            tooltip.Show(item, beside);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!Application.isPlaying) return;
            AmuletTooltipView tooltip = ResolveTooltip();
            if (tooltip != null)
                tooltip.Hide();
        }

        public void Apply(ItemDefinition item)
        {
            EnsureWired();
            Sprite art = item != null ? item.MasterArt : null;
            ItemMaskFraming framing = item != null
                ? ItemArtResolve.FindScreenFraming(item, ArtSituation)
                : null;
            MaskDefinition maskDef = framing != null && framing.Mask != null
                ? framing.Mask
                : DefaultMask;

            float framingSide = ItemMath.DefaultSquareMaskSize;
            Vector2 maskOffset = framing != null ? framing.MaskOffset : Vector2.zero;
            if (MaskRoot != null)
            {
                MaskRoot.gameObject.SetActive(true);
                MaskRoot.anchorMin = MaskRoot.anchorMax = new Vector2(0.5f, 0.5f);
                MaskRoot.pivot = new Vector2(0.5f, 0.5f);
                MaskRoot.sizeDelta = new Vector2(framingSide, framingSide);
                MaskRoot.anchoredPosition = maskOffset;
                MaskRoot.localScale = Vector3.one;
                MaskRoot.localRotation = Quaternion.identity;
            }

            if (MaskImage != null)
            {
                Sprite maskSprite = maskDef != null ? maskDef.ResolvedMaskSprite : null;
                if (maskSprite != null)
                    MaskImage.sprite = maskSprite;
                MaskImage.enabled = true;
                MaskImage.color = Color.white;
                MaskImage.raycastTarget = true;
            }

            if (UiMask != null)
            {
                UiMask.enabled = true;
                UiMask.showMaskGraphic = false;
            }

            if (TierBaseImage != null)
            {
                Sprite tier = item != null ? ItemTierBaseResolve.Resolve(item.Tier) : null;
                TierBaseImage.sprite = tier;
                TierBaseImage.enabled = tier != null;
                TierBaseImage.color = Color.white;
                TierBaseImage.raycastTarget = false;
                TierBaseImage.preserveAspect = true;
            }

            if (ArtImage == null || ArtRect == null) return;
            ArtImage.preserveAspect = true;
            ArtImage.raycastTarget = false;
            if (art == null)
            {
                ArtImage.sprite = null;
                ArtImage.enabled = false;
                return;
            }

            ArtImage.enabled = true;
            ArtImage.sprite = art;

            float side = MaskRoot != null
                ? ItemMath.SquareMaskSizeFromSizeDelta(MaskRoot.sizeDelta.x, MaskRoot.sizeDelta.y)
                : framingSide;
            if (side < ItemMath.MinSquareMaskSize)
                side = framingSide;

            ArtFraming artFraming = framing != null ? framing.ToFraming() : ArtFraming.Default;
            float artW = Mathf.Max(1f, art.rect.width);
            float artH = Mathf.Max(1f, art.rect.height);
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

        public static void EditorRefreshAll()
        {
            if (Application.isPlaying) return;
            AmuletSlotView[] views = FindObjectsByType<AmuletSlotView>(
                FindObjectsInactive.Include);
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i] == null) continue;
                views[i].EnsureWired();
                views[i].RefreshFromTeam();
            }

            AmuletTooltipView[] tips = FindObjectsByType<AmuletTooltipView>(
                FindObjectsInactive.Include);
            for (int i = 0; i < tips.Length; i++)
            {
                if (tips[i] == null) continue;
                tips[i].ShowEditorPreview();
            }
#if UNITY_EDITOR
            Canvas.ForceUpdateCanvases();
            SceneView.RepaintAll();
#endif
        }

        /// <summary>
        /// Reaplica máscara y arte del amuleto que se está editando en los slots que lo muestran.
        /// </summary>
        public static void EditorApplyItemToMatchingSlots(ItemDefinition item)
        {
            if (Application.isPlaying || item == null) return;
            AmuletSlotView[] views = FindObjectsByType<AmuletSlotView>(
                FindObjectsInactive.Include);
            for (int i = 0; i < views.Length; i++)
            {
                AmuletSlotView view = views[i];
                if (view == null || !view.UsesItem(item)) continue;
                view.EnsureWired();
                view.Apply(item);
            }
#if UNITY_EDITOR
            Canvas.ForceUpdateCanvases();
            SceneView.RepaintAll();
#endif
        }

        public void EnsureWired()
        {
            if (SlotRoot == null)
                SlotRoot = transform as RectTransform;
            if (BackgroundImage == null)
                BackgroundImage = GetComponent<Image>();
            if (BackgroundImage != null)
                BackgroundImage.raycastTarget = true;
            if (MaskRoot == null)
            {
                Transform mask = transform.Find("Item Mask");
                if (mask != null) MaskRoot = mask as RectTransform;
            }

            if (MaskRoot != null)
            {
                if (MaskImage == null) MaskImage = MaskRoot.GetComponent<Image>();
                if (MaskImage != null)
                    MaskImage.raycastTarget = true;
                if (UiMask == null) UiMask = MaskRoot.GetComponent<Mask>();
                if (TierBaseImage == null)
                {
                    Transform tier = MaskRoot.Find("Tier Base");
                    if (tier != null) TierBaseImage = tier.GetComponent<Image>();
                }

                if (ArtRect == null)
                {
                    Transform art = MaskRoot.Find("Art");
                    if (art != null) ArtRect = art as RectTransform;
                }
            }

            if (ArtImage == null && ArtRect != null)
                ArtImage = ArtRect.GetComponent<Image>();
        }

        private AmuletTooltipView ResolveTooltip()
        {
            MatchUiRefs refs = GetComponentInParent<MatchUiRefs>();
            if (refs != null && refs.AmuletTooltip != null)
                return refs.AmuletTooltip;
            Transform parent = transform.parent;
            if (parent == null) return null;
            Transform found = parent.Find("Amulet Tooltip");
            return found != null ? found.GetComponent<AmuletTooltipView>() : null;
        }

        private TeamDefinition ResolveTeam()
        {
            if (OwnerTeam != null) return OwnerTeam;
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                MatchLayoutSettings layoutAsset =
                    AssetDatabase.LoadAssetAtPath<MatchLayoutSettings>(
                        "Assets/Resources/Malandro/MatchLayoutSettings.asset");
                if (layoutAsset != null)
                    return RivalSide ? layoutAsset.RivalTeam : layoutAsset.PlayerTeam;
            }
#endif
            MatchLayoutSettings layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
            if (layout == null) return null;
            if (RivalSide) return layout.RivalTeam;
            if (!Application.isPlaying) return layout.PlayerTeam;
            TeamDefinition chosen = TeamSelectionState.ConfirmedTeam();
            return chosen != null ? chosen : layout.PlayerTeam;
        }
    }
}
