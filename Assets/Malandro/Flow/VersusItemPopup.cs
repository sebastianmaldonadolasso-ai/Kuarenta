using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Popup de equipar ítems en versus. El layout vive en la escena.
    /// El código pinta la cuadrícula, los dos slots y el detalle. No pisa el texto de CERRAR.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VersusItemPopup : MonoBehaviour
    {
        public VersusScreen Screen;
        public GameObject Root;
        public Button CloseButton;
        public VersusItemPopupCell[] Equipped;
        public VersusItemPopupCell[] Grid;
        public Text DetailName;
        public Text DetailDescription;
        public Image DetailBackground;
        public Image DetailArt;
        public Sprite GrayBackground;
        public Sprite BlueBackground;
        public Sprite PurpleBackground;
        public Sprite GoldBackground;
        [Tooltip("Si está activo, este popup equipa amuletos. Si no, equipa ítems.")]
        public bool Amulets;

        private readonly List<ItemDefinition> owned = new List<ItemDefinition>();
        private readonly ItemDefinition[] previewSlots = new ItemDefinition[ItemMath.SlotsPerTeam];
        private bool previewReady;
        private bool wired;
        private ItemDefinition detail;

        private bool opening;

        private void OnEnable()
        {
            Wire();
            // Al entrar a Play la pantalla lo cierra. Si el click lo abre,
            // OnEnable no puede volver a cerrarlo.
            if (Application.isPlaying && !opening)
            {
                Hide();
                return;
            }

            Refresh();
        }

        public void Open()
        {
            Wire();
            opening = true;
            if (Root != null && !Root.activeSelf)
                Root.SetActive(true);
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
            opening = false;
            Refresh();
        }

        public void Hide()
        {
            if (Root != null && Root.activeSelf)
                Root.SetActive(false);
        }

        public bool IsOpen
        {
            get { return Root != null && Root.activeSelf; }
        }

        public void Refresh()
        {
            TeamDefinition team = ResolveTeam();
            CollectOwned(team);
            ShowEquipped(team);
            ShowGrid();
            if (detail == null && owned.Count > 0)
                detail = owned[0];
            ShowDetail(detail);
        }

        public void Equip(ItemDefinition item)
        {
            if (!Accepts(item)) return;
            TeamDefinition team = ResolveTeam();
            if (team == null) return;

            if (Application.isPlaying)
            {
                RunMapState.EnsureBattleLoadout(team);
                if (Amulets)
                    RunMapState.EquipBattleAmulet(item);
                else
                    RunMapState.EquipBattleItem(item);
            }
            else
            {
                EnsurePreview(team);
                EquipPreview(item);
            }

            if (Screen != null)
                Screen.Refresh();
            Refresh();
            ShowDetail(item);
        }

        public void Unequip(int slot)
        {
            TeamDefinition team = ResolveTeam();
            if (team == null) return;
            if (slot < 0 || slot >= ItemMath.SlotsPerTeam) return;

            if (Application.isPlaying)
            {
                RunMapState.EnsureBattleLoadout(team);
                if (Amulets)
                    RunMapState.UnequipBattleAmuletSlot(slot);
                else
                    RunMapState.UnequipBattleSlot(slot);
            }
            else
            {
                EnsurePreview(team);
                previewSlots[slot] = null;
            }

            if (Screen != null)
                Screen.Refresh();
            Refresh();
        }

        public ItemDefinition PreviewItem(int slot)
        {
            ItemDefinition item;
            return TryPreviewItem(slot, out item) ? item : null;
        }

        public bool TryPreviewItem(int slot, out ItemDefinition item)
        {
            item = null;
            if (Application.isPlaying || !previewReady) return false;
            if (slot < 0 || slot >= previewSlots.Length) return false;
            item = previewSlots[slot];
            return true;
        }

        public bool HasPreview
        {
            get { return !Application.isPlaying && previewReady; }
        }

        public void ShowDetail(ItemDefinition item)
        {
            detail = item;
            if (DetailName != null)
                DetailName.text = item != null ? item.ResolvedDisplayName : string.Empty;
            if (DetailDescription != null)
                DetailDescription.text = item != null ? item.ResolvedCodexDescription : string.Empty;

            if (DetailBackground != null)
            {
                Sprite bg = item != null ? BackgroundFor(item.Tier) : null;
                DetailBackground.sprite = bg;
                DetailBackground.enabled = bg != null;
                DetailBackground.color = Color.white;
                DetailBackground.preserveAspect = true;
                DetailBackground.raycastTarget = false;
            }

            if (DetailArt != null)
            {
                Sprite art = item != null ? item.ResolveArt(ItemArtSituation.Codex) : null;
                if (art == null && item != null)
                    art = item.ResolveArt(ItemArtSituation.Icon);
                DetailArt.sprite = art;
                DetailArt.enabled = art != null;
                DetailArt.color = Color.white;
                DetailArt.preserveAspect = true;
                DetailArt.raycastTarget = false;
            }
        }

        private void Wire()
        {
            if (CloseButton == null) return;
            if (wired) return;
            wired = true;
            CloseButton.onClick.RemoveListener(Hide);
            CloseButton.onClick.AddListener(Hide);
        }

        private TeamDefinition ResolveTeam()
        {
            if (Screen != null)
                return Screen.CurrentPlayerTeam();
            return null;
        }

        private void CollectOwned(TeamDefinition team)
        {
            owned.Clear();
            if (Application.isPlaying)
            {
                RunMapState.EnsureBattleLoadout(team);
                ItemDefinition[] bag = Amulets
                    ? RunMapState.OwnedBattleAmulets()
                    : RunMapState.OwnedBattleItems();
                if (bag == null) return;
                for (int i = 0; i < bag.Length; i++)
                    AddOwned(bag[i]);
                return;
            }

            if (team == null) return;
            if (Amulets)
            {
                for (int i = 0; i < team.ResolvedAmuletSlotCount; i++)
                    AddOwned(team.AuthoredAmuletSlot(i));
            }
            else
            {
                for (int i = 0; i < ItemMath.SlotsPerTeam; i++)
                    AddOwned(team.AuthoredItemSlot(i));
            }
            EnsurePreview(team);
        }

        private void AddOwned(ItemDefinition item)
        {
            if (!Accepts(item)) return;
            if (owned.Contains(item)) return;
            owned.Add(item);
        }

        private bool Accepts(ItemDefinition item)
        {
            if (item == null) return false;
            return Amulets ? item.PassiveAmulet : !item.PassiveAmulet;
        }

        private ItemDefinition EquippedAt(TeamDefinition team, int slot)
        {
            if (team == null) return null;
            return Amulets ? team.GetAmuletSlot(slot) : team.GetItemSlot(slot);
        }

        private void ShowEquipped(TeamDefinition team)
        {
            if (Equipped == null) return;
            for (int i = 0; i < Equipped.Length; i++)
            {
                if (Equipped[i] == null) continue;
                ItemDefinition item = null;
                if (Application.isPlaying)
                    item = EquippedAt(team, i);
                else if (previewReady && i < previewSlots.Length)
                    item = previewSlots[i];
                else
                    item = EquippedAt(team, i);
                Equipped[i].Show(item);
            }
        }

        private void ShowGrid()
        {
            if (Grid == null) return;
            for (int i = 0; i < Grid.Length; i++)
            {
                if (Grid[i] == null) continue;
                ItemDefinition item = i < owned.Count ? owned[i] : null;
                Grid[i].Show(item);
                Grid[i].gameObject.SetActive(true);
            }
        }

        private void EnsurePreview(TeamDefinition team)
        {
            if (previewReady || team == null) return;
            for (int i = 0; i < previewSlots.Length; i++)
                previewSlots[i] = EquippedAt(team, i);
            previewReady = true;
        }

        private void EquipPreview(ItemDefinition item)
        {
            for (int i = 0; i < previewSlots.Length; i++)
            {
                if (previewSlots[i] == item) return;
            }

            for (int i = 0; i < previewSlots.Length; i++)
            {
                if (previewSlots[i] != null) continue;
                previewSlots[i] = item;
                return;
            }

            previewSlots[previewSlots.Length - 1] = item;
        }

        private Sprite BackgroundFor(ItemTier tier)
        {
            switch (ItemMath.ClampTier(tier))
            {
                case ItemTier.Azul: return BlueBackground;
                case ItemTier.Morado: return PurpleBackground;
                case ItemTier.Dorado: return GoldBackground;
                default: return GrayBackground;
            }
        }
    }
}
