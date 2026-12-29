using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Flow
{
    /// <summary>
    /// Escena item_vis. El ítem se elige en el Inspector. Las pantallas cuadradas
    /// comparten la máscara Icon. La pantalla de reward usa su propio framing.
    /// No escribe los textos de las etiquetas.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class ItemVisScreen : MonoBehaviour
    {
        [Tooltip("Ítem que muestran todos los previews.")]
        public ItemDefinition Item;

        public ItemSlotView TeamSelectPreview;
        public VersusItemView VersusPreview;
        public VersusItemView VersusPopupPreview;
        public ItemSlotView MatchPreview;
        public MapStartOfferOption MapRewardPreview;
        public RewardItemOption RewardPreview;

#if UNITY_EDITOR
        private ItemDefinition appliedItem;
        private ItemTier appliedTier;
        private bool appliedOnce;
#endif

        private void OnEnable()
        {
            Apply();
        }

#if UNITY_EDITOR
        private void Update()
        {
            if (Application.isPlaying) return;
            if (ItemSlotView.IsFramingApplySuspended) return;
            ItemTier tier = Item != null ? Item.Tier : ItemTier.Gris;
            if (appliedOnce && appliedItem == Item && appliedTier == tier) return;
            Apply();
        }
#endif

        private void OnValidate()
        {
            // Apply reordena hijos (SetAsLastSibling). Unity rechaza ese SendMessage
            // durante OnValidate, Awake y CheckConsistency.
#if UNITY_EDITOR
            EditorApplication.delayCall -= ApplyIfAlive;
            EditorApplication.delayCall += ApplyIfAlive;
#else
            Apply();
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            EditorApplication.delayCall -= ApplyIfAlive;
#endif
        }

#if UNITY_EDITOR
        private void ApplyIfAlive()
        {
            EditorApplication.delayCall -= ApplyIfAlive;
            if (this == null) return;
            Apply();
        }
#endif

        public void Apply()
        {
            if (ItemSlotView.IsFramingApplySuspended && !Application.isPlaying)
                return;

            if (TeamSelectPreview != null)
            {
                TeamSelectPreview.PreviewItem = Item;
                TeamSelectPreview.RememberSlotItem = false;
                TeamSelectPreview.ArtSituation = ItemArtSituation.TeamSelect;
                TeamSelectPreview.Apply(Item, applyMaskBoxFromFraming: true);
            }

            if (VersusPreview != null)
            {
                VersusPreview.ArtSituation = ItemArtSituation.Versus;
                VersusPreview.Show(Item);
            }

            if (VersusPopupPreview != null)
            {
                VersusPopupPreview.ArtSituation = ItemArtSituation.VersusPopup;
                VersusPopupPreview.Show(Item);
            }

            if (MatchPreview != null)
            {
                MatchPreview.PreviewItem = Item;
                MatchPreview.RememberSlotItem = false;
                MatchPreview.ArtSituation = ItemArtSituation.Match;
                MatchPreview.Apply(Item, applyMaskBoxFromFraming: true);
            }

            if (MapRewardPreview != null)
                MapRewardPreview.ShowIcon(Item);

            if (RewardPreview != null)
                RewardPreview.ShowIcon(Item);

#if UNITY_EDITOR
            appliedItem = Item;
            appliedTier = Item != null ? Item.Tier : ItemTier.Gris;
            appliedOnce = true;
#endif
        }

        public static void EditorRefreshAll()
        {
            if (Application.isPlaying) return;
            ItemVisScreen[] screens = FindObjectsByType<ItemVisScreen>(FindObjectsInactive.Include);
            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i] != null)
                    screens[i].Apply();
            }
        }
    }
}
