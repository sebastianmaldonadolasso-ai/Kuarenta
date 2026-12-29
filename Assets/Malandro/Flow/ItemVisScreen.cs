using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEngine;

namespace Malandro.Flow
{
    /// <summary>
    /// Escena item_vis. El ítem se elige en el Inspector. Cada preview lee el framing
    /// de su pantalla. No escribe los textos de las etiquetas.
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

        private void OnEnable()
        {
            Apply();
        }

        private void OnValidate()
        {
            Apply();
        }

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
