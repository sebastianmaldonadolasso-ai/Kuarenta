using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Flow
{
    /// <summary>
    /// Popup de inicio de run. Las 3 opciones y Ninguno son objetos de escena.
    /// Solo aparece al empezar una run nueva.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MapStartOffer : MonoBehaviour
    {
        public GameObject Root;
        public MapStartOfferOption[] Options;
        public Button NoneButton;
        public ItemDefinition[] Pool;

        public bool IsOpen
        {
            get { return Root != null && Root.activeSelf; }
        }

        private void OnEnable()
        {
            Wire();
        }

        private void OnDisable()
        {
            Unwire();
        }

        public void ShowForCurrentRun()
        {
            if (!Application.isPlaying) return;
            Wire();
            if (!RunMapState.IsStartOfferPending())
            {
                Hide();
                return;
            }

            ItemDefinition[] offer = ResolveOffer();
            if (offer == null || offer.Length == 0)
            {
                RunMapState.ResolveStartOfferNone();
                Hide();
                return;
            }

            if (Options != null)
            {
                for (int i = 0; i < Options.Length; i++)
                {
                    if (Options[i] == null) continue;
                    Options[i].Show(i < offer.Length ? offer[i] : null);
                }
            }

            if (Root != null && !Root.activeSelf)
                Root.SetActive(true);
        }

        public void ChooseNone()
        {
            if (!Application.isPlaying) return;
            RunMapState.ResolveStartOfferNone();
            Hide();
        }

        public void Choose(MapStartOfferOption option)
        {
            if (!Application.isPlaying || option == null || option.Item == null) return;
            if (!TryEquip(option.Item))
                return;
            Hide();
        }

        private void Hide()
        {
            if (Root != null && Root.activeSelf)
                Root.SetActive(false);
        }

        private void Wire()
        {
            if (NoneButton == null) return;
            NoneButton.onClick.RemoveListener(ChooseNone);
            NoneButton.onClick.AddListener(ChooseNone);
            if (Options == null) return;
            for (int i = 0; i < Options.Length; i++)
            {
                MapStartOfferOption option = Options[i];
                if (option == null) continue;
                if (option.Button == null)
                    option.Button = option.GetComponent<Button>();
                if (option.Button == null) continue;
                option.Button.onClick.RemoveAllListeners();
                MapStartOfferOption captured = option;
                option.Button.onClick.AddListener(delegate { Choose(captured); });
            }
        }

        private void Unwire()
        {
            if (NoneButton != null)
                NoneButton.onClick.RemoveListener(ChooseNone);
        }

        private ItemDefinition[] ResolveOffer()
        {
            ItemDefinition[] saved = LoadSavedOffer();
            if (saved != null && saved.Length > 0)
                return saved;

            List<ItemDefinition> eligible = EligibleItems();
            int count = eligible.Count < 3 ? eligible.Count : 3;
            var picked = new ItemDefinition[count];
            var guids = new string[count];
            for (int i = 0; i < count; i++)
            {
                int index = Random.Range(0, eligible.Count);
                picked[i] = eligible[index];
                eligible.RemoveAt(index);
                guids[i] = GuidOf(picked[i]);
            }
            RunMapState.RememberStartOffer(guids);
            return picked;
        }

        private ItemDefinition[] LoadSavedOffer()
        {
            string[] guids = RunMapState.StartOfferGuids;
            if (guids == null || guids.Length == 0) return null;
            var items = new List<ItemDefinition>();
            for (int i = 0; i < guids.Length; i++)
            {
                ItemDefinition item = LoadItem(guids[i]);
                if (item != null) items.Add(item);
            }
            return items.Count > 0 ? items.ToArray() : null;
        }

        private List<ItemDefinition> EligibleItems()
        {
            var list = new List<ItemDefinition>();
            ItemDefinition[] pool = Pool;
            if (pool == null) return list;
            TeamDefinition team = TeamSelectionState.PlayTeam();
            for (int i = 0; i < pool.Length; i++)
            {
                ItemDefinition item = pool[i];
                if (item == null || list.Contains(item)) continue;
                ItemTier tier = ItemMath.ClampTier(item.Tier);
                if (tier != ItemTier.Gris && tier != ItemTier.Azul && tier != ItemTier.Morado)
                    continue;
                if (team != null && TeamHasItem(team, item)) continue;
                list.Add(item);
            }
            return list;
        }

        private static bool TeamHasItem(TeamDefinition team, ItemDefinition item)
        {
            for (int i = 0; i < ItemMath.SlotsPerTeam; i++)
            {
                if (team.AuthoredItemSlot(i) == item) return true;
            }
            int amulets = team.ResolvedAmuletSlotCount;
            for (int i = 0; i < amulets; i++)
            {
                if (team.AuthoredAmuletSlot(i) == item) return true;
            }
            return false;
        }

        /// <summary>
        /// Equipa en el primer slot vacío del tipo que corresponde.
        /// Amuleto pasivo va a un slot de amuleto. El resto va a un slot de ítem.
        /// El hueco se mira en la ficha y en la bolsa de la run, no en el loadout de versus.
        /// Si no hay slot libre, no elige otro destino y deja el popup abierto.
        /// </summary>
        public static bool TryEquip(ItemDefinition item)
        {
            TeamDefinition team = TeamSelectionState.PlayTeam();
            if (team == null || item == null) return false;

            if (item.PassiveAmulet)
            {
                int count = team.ResolvedAmuletSlotCount;
                for (int i = 0; i < count; i++)
                {
                    if (team.AuthoredAmuletSlot(i) != null) continue;
                    if (RunMapState.BonusAmuletFor(team, i) != null) continue;
                    RunMapState.ResolveStartOfferAmulet(i, item);
                    return true;
                }
                Debug.LogWarning("MapStartOffer: no hay slot de amuleto libre. No se equipó " + item.ResolvedDisplayName + ".");
                return false;
            }

            for (int i = 0; i < ItemMath.SlotsPerTeam; i++)
            {
                if (team.AuthoredItemSlot(i) != null) continue;
                if (RunMapState.BonusItemFor(team, i) != null) continue;
                RunMapState.ResolveStartOfferItem(i, item);
                return true;
            }
            Debug.LogWarning("MapStartOffer: no hay slot de ítem libre. No se equipó " + item.ResolvedDisplayName + ".");
            return false;
        }

        private static string GuidOf(ItemDefinition item)
        {
#if UNITY_EDITOR
            if (item == null) return string.Empty;
            string path = AssetDatabase.GetAssetPath(item);
            return string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path);
#else
            return item != null ? item.ResolvedId : string.Empty;
#endif
        }

        private static ItemDefinition LoadItem(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
#if UNITY_EDITOR
            string path = AssetDatabase.GUIDToAssetPath(key);
            if (!string.IsNullOrEmpty(path))
                return AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
#endif
            return null;
        }
    }
}
