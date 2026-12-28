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
    /// Recompensa al ganar. Las 2 opciones son objetos de escena.
    /// El pool es aleatorio. Un equipo podrá entregar un ítem especial más adelante.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ResultsWinReward : MonoBehaviour
    {
        public GameObject Root;
        public MapStartOfferOption[] Options;
        public ItemDefinition[] Pool;

        [System.NonSerialized] public ResultsScreen Screen;

        public bool IsOpen
        {
            get { return Root != null && Root.activeSelf; }
        }

        public bool BlocksContinue
        {
            get { return Application.isPlaying && RunMapState.IsMatchRewardPending(); }
        }

        private void OnEnable()
        {
            Wire();
        }

        private void OnDisable()
        {
            Unwire();
        }

        public void ShowForWin()
        {
            if (!Application.isPlaying) return;
            if (MatchResultState.Current() != MatchResult.Victory)
            {
                Hide();
                return;
            }

            RunMapState.EnsureRestored();
            if (!RunMapState.Active)
            {
                Hide();
                return;
            }

            if (RunMapState.MatchRewardResolved)
            {
                Hide();
                return;
            }

            RunMapState.BeginMatchReward();
            ItemDefinition[] offer = ResolveOffer();
            if (offer == null || offer.Length == 0)
            {
                RunMapState.ResolveMatchReward();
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

        public void Hide()
        {
            if (Root != null && Root.activeSelf)
                Root.SetActive(false);
        }

        public void Choose(MapStartOfferOption option)
        {
            if (!Application.isPlaying || option == null || option.Item == null) return;
            if (!TryEquip(option.Item))
                return;
            RunMapState.ResolveMatchReward();
            Hide();
            if (Screen != null)
                Screen.Refresh();
        }

        /// <summary>
        /// Equipa en el primer slot vacío del tipo que corresponde.
        /// Amuleto pasivo va a un slot de amuleto. El resto va a un slot de ítem.
        /// Si no hay slot libre, no elige otro destino y deja la elección abierta.
        /// </summary>
        public static bool TryEquip(ItemDefinition item)
        {
            TeamDefinition team = RewardTeam();
            if (team == null || item == null) return false;
            RunMapState.RememberOwnedItem(item);

            if (item.PassiveAmulet)
            {
                int count = team.ResolvedAmuletSlotCount;
                for (int i = 0; i < count; i++)
                {
                    if (team.GetAmuletSlot(i) != null) continue;
                    RunMapState.EquipBonusAmulet(i, item);
                    return true;
                }
                Debug.LogWarning("ResultsWinReward: no hay slot de amuleto libre. No se equipó " + item.ResolvedDisplayName + ".");
                return false;
            }

            for (int i = 0; i < ItemMath.SlotsPerTeam; i++)
            {
                if (team.GetItemSlot(i) != null) continue;
                RunMapState.EquipBonusItem(i, item);
                return true;
            }
            return true;
        }

        /// <summary>
        /// Ítem especial de equipo. Hoy no hay ninguno: la oferta sigue siendo aleatoria.
        /// </summary>
        public ItemDefinition ResolveSpecialOffer(TeamDefinition team)
        {
            return null;
        }

        private void Wire()
        {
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
        }

        private ItemDefinition[] ResolveOffer()
        {
            ItemDefinition[] saved = LoadSavedOffer();
            if (saved != null && saved.Length > 0)
                return saved;

            TeamDefinition team = RewardTeam();
            ItemDefinition special = ResolveSpecialOffer(team);
            List<ItemDefinition> eligible = EligibleItems();
            var picked = new List<ItemDefinition>();
            if (special != null && eligible.Contains(special))
            {
                picked.Add(special);
                eligible.Remove(special);
            }

            int want = 2;
            while (picked.Count < want && eligible.Count > 0)
            {
                int index = Random.Range(0, eligible.Count);
                picked.Add(eligible[index]);
                eligible.RemoveAt(index);
            }

            var guids = new string[picked.Count];
            for (int i = 0; i < picked.Count; i++)
                guids[i] = GuidOf(picked[i]);
            RunMapState.RememberMatchReward(guids);
            return picked.ToArray();
        }

        private ItemDefinition[] LoadSavedOffer()
        {
            string[] guids = RunMapState.MatchRewardGuids;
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
            TeamDefinition team = RewardTeam();
            bool itemSlotFree = team != null && HasFreeItemSlot(team);
            bool amuletSlotFree = team != null && HasFreeAmuletSlot(team);
            for (int i = 0; i < pool.Length; i++)
            {
                ItemDefinition item = pool[i];
                if (item == null || list.Contains(item)) continue;
                ItemTier tier = ItemMath.ClampTier(item.Tier);
                if (tier != ItemTier.Gris && tier != ItemTier.Azul && tier != ItemTier.Morado)
                    continue;
                if (team != null && TeamHasItem(team, item)) continue;
                if (item.PassiveAmulet && !amuletSlotFree) continue;
                if (!item.PassiveAmulet && !itemSlotFree) continue;
                list.Add(item);
            }
            return list;
        }

        /// <summary>
        /// Equipo que ganó. Versus abre con el equipo de batalla si todavía no hay confirmación.
        /// </summary>
        public static TeamDefinition RewardTeam()
        {
            TeamDefinition confirmed = TeamSelectionState.ConfirmedTeam();
            if (confirmed != null) return confirmed;
            RunMapState.EnsureRestored();
            if (RunMapState.BattleTeam != null) return RunMapState.BattleTeam;
            return TeamSelectionState.PlayTeam();
        }

        private static bool TeamHasItem(TeamDefinition team, ItemDefinition item)
        {
            for (int i = 0; i < ItemMath.SlotsPerTeam; i++)
            {
                if (team.GetItemSlot(i) == item) return true;
            }
            int amulets = team.ResolvedAmuletSlotCount;
            for (int i = 0; i < amulets; i++)
            {
                if (team.GetAmuletSlot(i) == item) return true;
            }
            return false;
        }

        private static bool HasFreeItemSlot(TeamDefinition team)
        {
            for (int i = 0; i < ItemMath.SlotsPerTeam; i++)
            {
                if (team.GetItemSlot(i) == null) return true;
            }
            return false;
        }

        private static bool HasFreeAmuletSlot(TeamDefinition team)
        {
            int count = team.ResolvedAmuletSlotCount;
            for (int i = 0; i < count; i++)
            {
                if (team.GetAmuletSlot(i) == null) return true;
            }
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
