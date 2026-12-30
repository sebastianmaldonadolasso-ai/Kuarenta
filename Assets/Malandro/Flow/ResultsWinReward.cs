using Malandro.Content;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Flow
{
    /// <summary>
    /// Equipa la recompensa elegida en Reward. Amuleto pasivo va a un slot de amuleto.
    /// </summary>
    public static class ResultsWinReward
    {
        /// <summary>
        /// Equipa en el primer slot vacío del tipo que corresponde.
        /// Si no hay slot de amuleto libre, no elige otro destino y deja la elección abierta.
        /// </summary>
        public static bool TryEquip(ItemDefinition item)
        {
            TeamDefinition team = RewardTeam();
            if (team == null || item == null) return false;
            if (!CanGrant(item)) return false;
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

        /// <summary>Un ítem de rival solo se entrega tras vencer a su dueño.</summary>
        public static bool CanGrant(ItemDefinition item)
        {
            if (item == null) return false;
            if (!ItemPool.IsExclusive(item)) return true;
            MatchRewardState.RestoreIfNeeded();
            return MatchRewardState.Result == MatchResult.Victory
                && MatchRewardState.RivalTeam != null
                && MatchRewardState.RivalTeam.OwnsRivalItem(item);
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
    }
}
