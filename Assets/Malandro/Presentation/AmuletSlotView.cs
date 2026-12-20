using Malandro.Content;
using Malandro.Core;
using UnityEngine;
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
    public sealed class AmuletSlotView : MonoBehaviour
    {
        public int SlotIndex;
        public TeamDefinition OwnerTeam;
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
#if UNITY_EDITOR
            if (item == null && !Application.isPlaying)
                item = ResolveLiveAmuletPreview();
#endif
            Apply(item);
        }

        public bool UsesItem(ItemDefinition item)
        {
            if (item == null) return false;
            TeamDefinition team = ResolveTeam();
            ItemDefinition slotItem = team != null ? team.GetAmuletSlot(SlotIndex) : null;
            if (slotItem != null)
                return slotItem == item;
#if UNITY_EDITOR
            return ResolveLiveAmuletPreview() == item;
#else
            return false;
#endif
        }

        public void Apply(ItemDefinition item)
        {
            EnsureWired();
            Sprite art = item != null ? item.MasterArt : null;
            ItemMaskFraming framing = item != null ? ItemArtResolve.FindIconFraming(item) : null;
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
                MaskImage.raycastTarget = false;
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
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i] == null) continue;
                views[i].EnsureWired();
                views[i].RefreshFromTeam();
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
                FindObjectsInactive.Include, FindObjectsSortMode.None);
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
            if (MaskRoot == null)
            {
                Transform mask = transform.Find("Item Mask");
                if (mask != null) MaskRoot = mask as RectTransform;
            }

            if (MaskRoot != null)
            {
                if (MaskImage == null) MaskImage = MaskRoot.GetComponent<Image>();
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

        private TeamDefinition ResolveTeam()
        {
            if (OwnerTeam != null) return OwnerTeam;
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                MatchLayoutSettings layoutAsset =
                    AssetDatabase.LoadAssetAtPath<MatchLayoutSettings>(
                        "Assets/Resources/Malandro/MatchLayoutSettings.asset");
                if (layoutAsset != null && layoutAsset.PlayerTeam != null)
                    return layoutAsset.PlayerTeam;
            }
#endif
            MatchLayoutSettings layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
            return layout != null ? layout.PlayerTeam : null;
        }

#if UNITY_EDITOR
        private static ItemDefinition ResolveLiveAmuletPreview()
        {
            string guid = SessionState.GetString("Malandro.ItemLivePreview.Guid", string.Empty);
            if (string.IsNullOrEmpty(guid)) return null;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) return null;
            ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item == null || !item.PassiveAmulet) return null;
            return item;
        }
#endif
    }
}
