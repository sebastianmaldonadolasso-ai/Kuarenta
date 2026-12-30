using Malandro.Content;
using Malandro.Core;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Flow
{
    /// <summary>
    /// Run del mapa. Continuar en SeleccionDeck pide una run nueva.
    /// El combate pendiente y el rival viven aquí hasta ganar y volver a Mapa.
    /// Al entrar a Play la run anterior se borra. Volver de un combate no entra a Play otra vez, así que esa run sigue.
    /// </summary>
    public static class RunMapState
    {
        public static bool Active;
        public static bool NewRunRequested;
        public static int CurrentNode;
        public static int PendingFrom = -1;
        public static int PendingNode = -1;
        public static TeamDefinition PendingRival;
        public static bool[] Cleared;
        public static bool[] PathTaken;
        public static int[] PathPainted;
        public static int[] PathPaintFrom;
        public static int[] RivalIndex;
        public static TeamDefinition[] UsedRivals;
        public static int[] EventOnNode;
        public static bool StartOfferPending;
        public static string[] StartOfferGuids;
        public static int[] StartOfferSucres;
        public static int BonusItemSlot = -1;
        public static ItemDefinition BonusItem;
        public static int BonusAmuletSlot = -1;
        public static ItemDefinition BonusAmulet;
        public static ItemDefinition[] BonusItems;
        public static ItemDefinition[] BonusAmulets;
        public static bool MatchRewardPending;
        public static bool MatchRewardResolved;
        public static string[] MatchRewardGuids;
        public static bool BattleLoadoutReady;
        public static bool BattleAmuletsReady;
        public static int Sucres;
        public static int CombatsWon;
        public static bool PendingBoss;
        public static bool RunWon;
        public static TeamDefinition BattleTeam;
        public static ItemDefinition[] BattleItems;
        public static ItemDefinition[] OwnedItems;
        public static ItemDefinition[] BattleAmulets;
        public static ItemDefinition[] OwnedAmulets;
        public static ItemDefinition[] ShopBoughtItems;
        public static string[] ShopBoughtBoxes;
        public static string[] ShopVisitKeys;

        private const string ActiveKey = "Malandro.RunMap.Active";
        private const string NewRunKey = "Malandro.RunMap.NewRun";
        private const string CurrentKey = "Malandro.RunMap.Current";
        private const string PendingFromKey = "Malandro.RunMap.PendingFrom";
        private const string PendingNodeKey = "Malandro.RunMap.PendingNode";
        private const string RivalGuidKey = "Malandro.RunMap.RivalGuid";
        private const string ClearedKey = "Malandro.RunMap.Cleared";
        private const string PathKey = "Malandro.RunMap.Path";
        private const string PathPaintedKey = "Malandro.RunMap.PathPainted";
        private const string PathFromKey = "Malandro.RunMap.PathFrom";
        private const string RivalIndexKey = "Malandro.RunMap.RivalIndex";
        private const string UsedRivalsKey = "Malandro.RunMap.UsedRivals";
        private const string EventKey = "Malandro.RunMap.Event";
        private const string OfferPendingKey = "Malandro.RunMap.OfferPending";
        private const string OfferGuidsKey = "Malandro.RunMap.OfferGuids";
        private const string OfferSucresKey = "Malandro.RunMap.OfferSucres";
        private const string BonusItemSlotKey = "Malandro.RunMap.BonusItemSlot";
        private const string BonusItemGuidKey = "Malandro.RunMap.BonusItemGuid";
        private const string BonusAmuletSlotKey = "Malandro.RunMap.BonusAmuletSlot";
        private const string BonusAmuletGuidKey = "Malandro.RunMap.BonusAmuletGuid";
        private const string BonusItemsKey = "Malandro.RunMap.BonusItems";
        private const string BonusAmuletsKey = "Malandro.RunMap.BonusAmulets";
        private const string MatchRewardPendingKey = "Malandro.RunMap.MatchRewardPending";
        private const string MatchRewardResolvedKey = "Malandro.RunMap.MatchRewardResolved";
        private const string MatchRewardGuidsKey = "Malandro.RunMap.MatchRewardGuids";
        private const string BattleReadyKey = "Malandro.RunMap.BattleReady";
        private const string BattleAmuletsReadyKey = "Malandro.RunMap.BattleAmuletsReady";
        private const string SucresKey = "Malandro.RunMap.Sucres";
        private const string CombatsWonKey = "Malandro.RunMap.CombatsWon";
        private const string PendingBossKey = "Malandro.RunMap.PendingBoss";
        private const string RunWonKey = "Malandro.RunMap.RunWon";
        private const string BattleItemsKey = "Malandro.RunMap.BattleItems";
        private const string OwnedItemsKey = "Malandro.RunMap.OwnedItems";
        private const string BattleAmuletsKey = "Malandro.RunMap.BattleAmulets";
        private const string OwnedAmuletsKey = "Malandro.RunMap.OwnedAmulets";
        private const string ShopBoughtKey = "Malandro.RunMap.ShopBought";
        private const string ShopBoughtBoxesKey = "Malandro.RunMap.ShopBoughtBoxes";
        private const string ShopVisitKeysKey = "Malandro.RunMap.ShopVisitKeys";
        private const int ItemBonusCount = 2;
        private const int AmuletBonusCount = 5;
        // Cleared queda en null si la versus se abre sin pasar por el mapa.
        // RestoreIfNeeded no puede usar esa null como "todavía no restauré":
        // un segundo restore pisaría el loadout que recién se sembró en memoria.
        private static bool restored;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetForNewPlay()
        {
            // SessionState y los estáticos sobreviven al salir de Play
            // porque el domain reload está apagado. Un Play nuevo empieza de cero.
            Active = false;
            NewRunRequested = false;
            CurrentNode = 0;
            PendingFrom = -1;
            PendingNode = -1;
            PendingRival = null;
            Cleared = null;
            PathTaken = null;
            PathPainted = null;
            PathPaintFrom = null;
            RivalIndex = null;
            UsedRivals = null;
            EventOnNode = null;
            ClearStartOffer();
            ClearMatchReward();
            ClearItemBag();
            Sucres = 0;
            CombatsWon = 0;
            PendingBoss = false;
            RunWon = false;
            restored = false;
#if UNITY_EDITOR
            SessionState.EraseBool(ActiveKey);
            SessionState.EraseBool(NewRunKey);
            SessionState.EraseInt(CurrentKey);
            SessionState.EraseInt(PendingFromKey);
            SessionState.EraseInt(PendingNodeKey);
            SessionState.EraseString(RivalGuidKey);
            SessionState.EraseString(ClearedKey);
            SessionState.EraseString(PathKey);
            SessionState.EraseString(PathPaintedKey);
            SessionState.EraseString(PathFromKey);
            SessionState.EraseString(RivalIndexKey);
            SessionState.EraseString(UsedRivalsKey);
            SessionState.EraseString(EventKey);
            SessionState.EraseBool(OfferPendingKey);
            SessionState.EraseString(OfferGuidsKey);
            SessionState.EraseString(OfferSucresKey);
            SessionState.EraseInt(BonusItemSlotKey);
            SessionState.EraseString(BonusItemGuidKey);
            SessionState.EraseInt(BonusAmuletSlotKey);
            SessionState.EraseString(BonusAmuletGuidKey);
            SessionState.EraseString(BonusItemsKey);
            SessionState.EraseString(BonusAmuletsKey);
            SessionState.EraseBool(MatchRewardPendingKey);
            SessionState.EraseBool(MatchRewardResolvedKey);
            SessionState.EraseString(MatchRewardGuidsKey);
            SessionState.EraseBool(BattleReadyKey);
            SessionState.EraseBool(BattleAmuletsReadyKey);
            SessionState.EraseString(BattleItemsKey);
            SessionState.EraseString(OwnedItemsKey);
            SessionState.EraseString(BattleAmuletsKey);
            SessionState.EraseString(OwnedAmuletsKey);
            SessionState.EraseString(ShopBoughtKey);
            SessionState.EraseString(ShopBoughtBoxesKey);
            SessionState.EraseString(ShopVisitKeysKey);
            SessionState.EraseInt(SucresKey);
            SessionState.EraseInt(CombatsWonKey);
            SessionState.EraseBool(PendingBossKey);
            SessionState.EraseBool(RunWonKey);
#endif
        }

        public static void RequestNewRun()
        {
            NewRunRequested = true;
            Active = false;
            Sucres = 0;
            PendingBoss = false;
            RunWon = false;
            PendingNode = -1;
            PendingFrom = -1;
            PendingRival = null;
            UsedRivals = null;
            ClearStartOffer();
            ClearMatchReward();
            Persist();
        }

        public static bool ConsumeNewRun()
        {
            RestoreIfNeeded();
            if (!NewRunRequested) return false;
            NewRunRequested = false;
            Persist();
            return true;
        }

        public static void Begin(int nodeCount, int pathCount)
        {
            Active = true;
            CurrentNode = 0;
            PendingFrom = -1;
            PendingNode = -1;
            PendingRival = null;
            Cleared = new bool[nodeCount];
            PathTaken = new bool[pathCount];
            PathPainted = new int[pathCount];
            PathPaintFrom = new int[pathCount];
            if (nodeCount > 0) Cleared[0] = true;
            RivalIndex = new int[nodeCount];
            UsedRivals = null;
            EventOnNode = new int[nodeCount];
            for (int i = 0; i < nodeCount; i++)
            {
                RivalIndex[i] = -1;
                EventOnNode[i] = -1;
            }
            for (int i = 0; i < pathCount; i++)
                PathPaintFrom[i] = -1;
            ClearStartOffer();
            ClearMatchReward();
            ClearItemBag();
            Sucres = 0;
            CombatsWon = 0;
            PendingBoss = false;
            RunWon = false;
            StartOfferPending = true;
            Persist();
        }

        /// <summary>Suma el pago de una victoria. Una derrota deja los sucres en 0. Ganar el jefe marca la run ganada.</summary>
        public static void SettleFightSucres(bool won, char grade)
        {
            RestoreIfNeeded();
            Sucres = RewardGradeMath.AfterFight(Sucres, won, grade);
            if (won && PendingBoss)
                RunWon = true;
            Persist();
        }

        public static int CurrentSucres()
        {
            RestoreIfNeeded();
            return Sucres;
        }

        public static void GrantSucres(int amount)
        {
            RestoreIfNeeded();
            if (amount <= 0) return;
            Sucres += amount;
            Persist();
        }

        /// <summary>
        /// Compra un ítem de tienda. Resta el precio del total de la run y lo deja en el inventario de versus.
        /// Si no alcanza, no compra y no cambia el total.
        /// </summary>
        public static bool TryBuyShopItem(ItemDefinition item, int price)
        {
            return TryBuyShopItem(item, price, null);
        }

        public static bool TryBuyShopItem(ItemDefinition item, int price, string boxKey)
        {
            RestoreIfNeeded();
            if (item == null) return false;
            if (ItemPool.IsExclusive(item)) return false;
            if (!string.IsNullOrEmpty(boxKey))
            {
                if (ShopBoxBought(boxKey)) return false;
            }
            else if (ShopItemBought(item)) return false;
            if (!ShopPriceMath.CanAfford(Sucres, price)) return false;

            Sucres -= price;
            if (item.PassiveAmulet)
                RememberOwnedAmulet(item);
            else
                RememberOwnedItem(item);
            RememberShopBought(item);
            RememberShopBoughtBox(boxKey);
            Persist();
            return true;
        }

        public static bool ShopItemBought(ItemDefinition item)
        {
            RestoreIfNeeded();
            if (item == null || ShopBoughtItems == null) return false;
            for (int i = 0; i < ShopBoughtItems.Length; i++)
            {
                if (ShopBoughtItems[i] == item) return true;
            }
            return false;
        }

        public static bool ShopBoxBought(string boxKey)
        {
            RestoreIfNeeded();
            if (string.IsNullOrEmpty(boxKey) || ShopBoughtBoxes == null) return false;
            for (int i = 0; i < ShopBoughtBoxes.Length; i++)
            {
                if (ShopBoughtBoxes[i] == boxKey) return true;
            }
            return false;
        }

        private static void RememberShopBoughtBox(string boxKey)
        {
            if (string.IsNullOrEmpty(boxKey)) return;
            if (ShopBoughtBoxes == null)
                ShopBoughtBoxes = new string[0];
            for (int i = 0; i < ShopBoughtBoxes.Length; i++)
            {
                if (ShopBoughtBoxes[i] == boxKey) return;
            }

            string[] next = new string[ShopBoughtBoxes.Length + 1];
            for (int i = 0; i < ShopBoughtBoxes.Length; i++)
                next[i] = ShopBoughtBoxes[i];
            next[ShopBoughtBoxes.Length] = boxKey;
            ShopBoughtBoxes = next;
        }

        private static void RememberShopBought(ItemDefinition item)
        {
            if (item == null) return;
            if (ShopBoughtItems == null)
                ShopBoughtItems = new ItemDefinition[0];
            for (int i = 0; i < ShopBoughtItems.Length; i++)
            {
                if (ShopBoughtItems[i] == item) return;
            }

            ItemDefinition[] next = new ItemDefinition[ShopBoughtItems.Length + 1];
            for (int i = 0; i < ShopBoughtItems.Length; i++)
                next[i] = ShopBoughtItems[i];
            next[ShopBoughtItems.Length] = item;
            ShopBoughtItems = next;
        }

        /// <summary>Al volver al mapa después de ganar la run, los sucres vuelven a 0.</summary>
        public static void ClearSucresIfRunWon()
        {
            RestoreIfNeeded();
            if (!RunWon) return;
            Sucres = 0;
            RunWon = false;
            PendingBoss = false;
            Persist();
        }

        public static void ClearItemBag()
        {
            BattleLoadoutReady = false;
            BattleAmuletsReady = false;
            BattleTeam = null;
            BattleItems = null;
            OwnedItems = null;
            BattleAmulets = null;
            OwnedAmulets = null;
            ShopBoughtItems = null;
            ShopBoughtBoxes = null;
            ShopVisitKeys = null;
        }

        /// <summary>Nueva visita a la tienda: sortea otras 10 cajas y limpia lo vendido de la visita anterior.</summary>
        public static void BeginShopVisit()
        {
            RestoreIfNeeded();
            ShopVisitKeys = null;
            ShopBoughtBoxes = null;
            Persist();
        }

        public static void RememberShopVisit(string[] keys)
        {
            RestoreIfNeeded();
            ShopVisitKeys = keys;
            Persist();
        }

        public static void ClearStartOffer()
        {
            StartOfferPending = false;
            StartOfferGuids = null;
            StartOfferSucres = null;
            BonusItemSlot = -1;
            BonusItem = null;
            BonusAmuletSlot = -1;
            BonusAmulet = null;
            BonusItems = null;
            BonusAmulets = null;
        }

        public static void ClearMatchReward()
        {
            MatchRewardPending = false;
            MatchRewardResolved = false;
            MatchRewardGuids = null;
        }

        public static bool IsStartOfferPending()
        {
            RestoreIfNeeded();
            return Active && StartOfferPending;
        }

        /// <summary>
        /// Ítem de la run en un slot de powerup que el equipo dejó vacío.
        /// No reemplaza el ítem escrito en la ficha del equipo.
        /// </summary>
        public static ItemDefinition BonusItemFor(TeamDefinition team, int slot)
        {
            RestoreIfNeeded();
            if (!Active || team == null) return null;
            if (TeamSelectionState.PlayTeam() != team) return null;
            EnsureBonusArrays();
            if (slot >= 0 && slot < BonusItems.Length && BonusItems[slot] != null)
                return BonusItems[slot];
            if (BonusItem != null && BonusItemSlot == slot)
                return BonusItem;
            return null;
        }

        /// <summary>
        /// Amuleto de la run en un slot que el equipo dejó vacío.
        /// No reemplaza el amuleto escrito en la ficha del equipo.
        /// </summary>
        public static ItemDefinition BonusAmuletFor(TeamDefinition team, int slot)
        {
            RestoreIfNeeded();
            if (!Active || team == null) return null;
            if (TeamSelectionState.PlayTeam() != team) return null;
            EnsureBonusArrays();
            if (slot >= 0 && slot < BonusAmulets.Length && BonusAmulets[slot] != null)
                return BonusAmulets[slot];
            if (BonusAmulet != null && BonusAmuletSlot == slot)
                return BonusAmulet;
            return null;
        }

        public static void RememberStartOffer(string[] guids)
        {
            RememberStartOffer(guids, null);
        }

        public static void RememberStartOffer(string[] guids, int[] amounts)
        {
            StartOfferGuids = guids;
            StartOfferSucres = amounts;
            Persist();
        }

        public static int StartOfferSucreAmount(int index)
        {
            RestoreIfNeeded();
            if (StartOfferSucres == null || index < 0 || index >= StartOfferSucres.Length)
                return 0;
            return StartOfferSucres[index];
        }

        public static void ResolveStartOfferNone()
        {
            StartOfferPending = false;
            Persist();
        }

        public static void ResolveStartOfferSucres(int amount)
        {
            GrantSucres(amount);
            StartOfferPending = false;
            Persist();
        }

        public static void ResolveStartOfferItem(int slot, ItemDefinition item)
        {
            EquipBonusItem(slot, item);
            StartOfferPending = false;
            Persist();
        }

        public static void ResolveStartOfferAmulet(int slot, ItemDefinition item)
        {
            EquipBonusAmulet(slot, item);
            StartOfferPending = false;
            Persist();
        }

        /// <summary>
        /// Guarda un ítem de la run en un slot vacío. No escribe la ficha del equipo.
        /// </summary>
        public static void EquipBonusItem(int slot, ItemDefinition item)
        {
            EnsureBonusArrays();
            if (slot < 0 || slot >= BonusItems.Length) return;
            BonusItems[slot] = item;
            BonusItemSlot = slot;
            BonusItem = item;
            RememberOwnedItem(item);
            if (BattleLoadoutReady)
            {
                EnsureBattleArray();
                if (slot < BattleItems.Length)
                    BattleItems[slot] = item;
            }
            Persist();
        }

        /// <summary>
        /// Ítem que el jugador ya tiene, ganó o compró. No es un amuleto.
        /// </summary>
        public static void RememberOwnedItem(ItemDefinition item)
        {
            if (item == null || item.PassiveAmulet) return;
            EnsureOwnedArray();
            for (int i = 0; i < OwnedItems.Length; i++)
            {
                if (OwnedItems[i] == item) return;
            }

            ItemDefinition[] next = new ItemDefinition[OwnedItems.Length + 1];
            for (int i = 0; i < OwnedItems.Length; i++)
                next[i] = OwnedItems[i];
            next[OwnedItems.Length] = item;
            OwnedItems = next;
        }

        public static ItemDefinition[] OwnedBattleItems()
        {
            RestoreIfNeeded();
            EnsureOwnedArray();
            return OwnedItems;
        }

        public static ItemDefinition[] OwnedBattleAmulets()
        {
            RestoreIfNeeded();
            EnsureOwnedAmuletArray();
            return OwnedAmulets;
        }

        public static void EnsureBattleLoadout(TeamDefinition team)
        {
            RestoreIfNeeded();
            if (team == null) return;
            if (!IsBattleTeam(team, true)) return;
            BattleTeam = team;
            if (BattleAmuletsReady)
                AdoptStoredMapAmulets(team);
            SeedOwnedFromTeam(team);
            SeedOwnedAmuletsFromTeam(team);
            if (BattleLoadoutReady)
            {
                EnsureBattleArray();
                SeedBattleAmuletsIfNeeded(team);
                return;
            }

            EnsureBattleArray();
            for (int i = 0; i < BattleItems.Length; i++)
            {
                ItemDefinition authored = team.AuthoredItemSlot(i);
                BattleItems[i] = authored != null ? authored : BonusItemFor(team, i);
            }
            SeedBattleAmuletsIfNeeded(team);
            BattleLoadoutReady = true;
            Persist();
        }

        private static void SeedBattleAmuletsIfNeeded(TeamDefinition team)
        {
            if (BattleAmuletsReady)
            {
                EnsureBattleAmuletArray();
                return;
            }

            EnsureBattleAmuletArray();
            for (int i = 0; i < BattleAmulets.Length; i++)
            {
                ItemDefinition authored = team.AuthoredAmuletSlot(i);
                BattleAmulets[i] = authored != null ? authored : StoredMapAmulet(i);
            }
            BattleAmuletsReady = true;
            Persist();
        }

        /// <summary>
        /// Un amuleto ganado en el mapa ya está en BonusAmulets.
        /// Si la versus sembró el loadout antes, el slot de batalla sigue vacío
        /// y la bolsa de amuletos no lo tiene. Copia ese amuleto una vez.
        /// Si ya está en la bolsa, no lo vuelve a equipar: pudo desequiparlo.
        /// </summary>
        private static void AdoptStoredMapAmulets(TeamDefinition team)
        {
            if (team == null || !Active) return;
            int previous = BattleAmulets != null ? BattleAmulets.Length : 0;
            EnsureBattleAmuletArray();
            EnsureBonusArrays();
            bool changed = false;
            if (previous > 0 && previous < BattleAmulets.Length)
            {
                for (int i = previous; i < BattleAmulets.Length; i++)
                {
                    if (BattleAmulets[i] != null) continue;
                    ItemDefinition authored = team.AuthoredAmuletSlot(i);
                    BattleAmulets[i] = authored != null ? authored : StoredMapAmulet(i);
                    if (BattleAmulets[i] != null) changed = true;
                }
            }

            int count = team.ResolvedAmuletSlotCount;
            if (count > BattleAmulets.Length) count = BattleAmulets.Length;
            for (int i = 0; i < count; i++)
            {
                ItemDefinition bonus = StoredMapAmulet(i);
                if (bonus == null || ContainsOwnedAmulet(bonus)) continue;
                if (team.AuthoredAmuletSlot(i) != null) continue;
                if (BattleAmulets[i] != null) continue;
                if (BattleAmuletContains(bonus)) continue;
                BattleAmulets[i] = bonus;
                RememberOwnedAmulet(bonus);
                changed = true;
            }

            if (changed) Persist();
        }

        private static ItemDefinition StoredMapAmulet(int slot)
        {
            if (!Active) return null;
            EnsureBonusArrays();
            if (slot >= 0 && slot < BonusAmulets.Length && BonusAmulets[slot] != null)
                return BonusAmulets[slot];
            if (BonusAmulet != null && BonusAmuletSlot == slot)
                return BonusAmulet;
            return null;
        }

        private static bool ContainsOwnedAmulet(ItemDefinition item)
        {
            if (item == null || OwnedAmulets == null) return false;
            for (int i = 0; i < OwnedAmulets.Length; i++)
            {
                if (OwnedAmulets[i] == item) return true;
            }
            return false;
        }

        private static bool BattleAmuletContains(ItemDefinition item)
        {
            if (item == null || BattleAmulets == null) return false;
            for (int i = 0; i < BattleAmulets.Length; i++)
            {
                if (BattleAmulets[i] == item) return true;
            }
            return false;
        }

        public static bool TryBattleAmulet(TeamDefinition team, int slot, out ItemDefinition item)
        {
            item = null;
            RestoreIfNeeded();
            if (!BattleAmuletsReady || team == null) return false;
            if (!IsBattleTeam(team, false)) return false;
            EnsureBattleAmuletArray();
            if (slot < 0 || slot >= BattleAmulets.Length) return false;
            item = BattleAmulets[slot];
            return true;
        }

        /// <summary>
        /// Equipa en el primer slot de amuleto vacío. Si los dos están llenos, reemplaza el segundo.
        /// </summary>
        public static void EquipBattleAmulet(ItemDefinition item)
        {
            RestoreIfNeeded();
            if (item == null || !item.PassiveAmulet) return;
            RememberOwnedAmulet(item);
            EnsureBattleAmuletArray();
            BattleAmuletsReady = true;
            for (int i = 0; i < BattleAmulets.Length; i++)
            {
                if (BattleAmulets[i] == item)
                {
                    Persist();
                    return;
                }
            }

            for (int i = 0; i < BattleAmulets.Length; i++)
            {
                if (BattleAmulets[i] != null) continue;
                BattleAmulets[i] = item;
                Persist();
                return;
            }

            BattleAmulets[BattleAmulets.Length - 1] = item;
            Persist();
        }

        public static void UnequipBattleAmuletSlot(int slot)
        {
            RestoreIfNeeded();
            EnsureBattleAmuletArray();
            if (slot < 0 || slot >= BattleAmulets.Length) return;
            BattleAmuletsReady = true;
            BattleAmulets[slot] = null;
            Persist();
        }

        public static void RememberOwnedAmulet(ItemDefinition item)
        {
            if (item == null || !item.PassiveAmulet) return;
            EnsureOwnedAmuletArray();
            for (int i = 0; i < OwnedAmulets.Length; i++)
            {
                if (OwnedAmulets[i] == item) return;
            }

            ItemDefinition[] next = new ItemDefinition[OwnedAmulets.Length + 1];
            for (int i = 0; i < OwnedAmulets.Length; i++)
                next[i] = OwnedAmulets[i];
            next[OwnedAmulets.Length] = item;
            OwnedAmulets = next;
        }

        public static bool TryBattleItem(TeamDefinition team, int slot, out ItemDefinition item)
        {
            item = null;
            RestoreIfNeeded();
            if (!BattleLoadoutReady || team == null) return false;
            if (!IsBattleTeam(team, false)) return false;
            EnsureBattleArray();
            if (slot < 0 || slot >= BattleItems.Length) return false;
            item = BattleItems[slot];
            return true;
        }

        /// <summary>
        /// El loadout de versus vale para el equipo jugador, también si la escena VS se abre sin run.
        /// El rival sigue leyendo la ficha del equipo.
        /// </summary>
        private static bool IsBattleTeam(TeamDefinition team, bool remember)
        {
            TeamDefinition confirmed = TeamSelectionState.ConfirmedTeam();
            if (confirmed != null)
                return confirmed == team;
            if (BattleTeam != null)
                return BattleTeam == team;
            return remember;
        }

        /// <summary>
        /// Equipa en el primer slot vacío. Si los dos están llenos, reemplaza el segundo.
        /// </summary>
        public static void EquipBattleItem(ItemDefinition item)
        {
            RestoreIfNeeded();
            if (item == null || item.PassiveAmulet) return;
            RememberOwnedItem(item);
            EnsureBattleArray();
            BattleLoadoutReady = true;
            for (int i = 0; i < BattleItems.Length; i++)
            {
                if (BattleItems[i] == item)
                {
                    Persist();
                    return;
                }
            }

            for (int i = 0; i < BattleItems.Length; i++)
            {
                if (BattleItems[i] != null) continue;
                BattleItems[i] = item;
                Persist();
                return;
            }

            BattleItems[BattleItems.Length - 1] = item;
            Persist();
        }

        public static void UnequipBattleSlot(int slot)
        {
            RestoreIfNeeded();
            EnsureBattleArray();
            if (slot < 0 || slot >= BattleItems.Length) return;
            BattleLoadoutReady = true;
            BattleItems[slot] = null;
            Persist();
        }

        /// <summary>
        /// Guarda un amuleto de la run en un slot vacío. No escribe la ficha del equipo.
        /// </summary>
        public static void EquipBonusAmulet(int slot, ItemDefinition item)
        {
            EnsureBonusArrays();
            if (slot < 0 || slot >= BonusAmulets.Length) return;
            BonusAmulets[slot] = item;
            BonusAmuletSlot = slot;
            BonusAmulet = item;
            RememberOwnedAmulet(item);
            if (BattleAmuletsReady)
            {
                EnsureBattleAmuletArray();
                if (slot < BattleAmulets.Length)
                    BattleAmulets[slot] = item;
            }
            Persist();
        }

        public static void EnsureRestored()
        {
            RestoreIfNeeded();
        }

        public static bool IsMatchRewardPending()
        {
            RestoreIfNeeded();
            return Active && MatchRewardPending && !MatchRewardResolved;
        }

        public static void BeginMatchReward()
        {
            RestoreIfNeeded();
            if (!Active || MatchRewardResolved) return;
            MatchRewardPending = true;
            Persist();
        }

        public static void RememberMatchReward(string[] guids)
        {
            MatchRewardGuids = guids;
            MatchRewardPending = true;
            Persist();
        }

        public static void ResolveMatchReward()
        {
            MatchRewardPending = false;
            MatchRewardResolved = true;
            Persist();
        }

        public static bool IsCleared(int node)
        {
            RestoreIfNeeded();
            return Cleared != null && node >= 0 && node < Cleared.Length && Cleared[node];
        }

        public static void MarkCleared(int node)
        {
            RestoreIfNeeded();
            if (Cleared == null || node < 0 || node >= Cleared.Length) return;
            Cleared[node] = true;
            Persist();
        }

        public static void MoveTo(int node, int pathIndex)
        {
            RestoreIfNeeded();
            CurrentNode = node;
            if (pathIndex >= 0)
                MarkPathTaken(pathIndex);
            else
                Persist();
        }

        public static void MarkPathTaken(int pathIndex)
        {
            RestoreIfNeeded();
            EnsurePathProgress();
            if (PathTaken != null && pathIndex >= 0 && pathIndex < PathTaken.Length)
                PathTaken[pathIndex] = true;
            Persist();
        }

        public static void SetPathPaint(int pathIndex, int painted, int fromNode)
        {
            RestoreIfNeeded();
            EnsurePathProgress();
            if (PathPainted == null || pathIndex < 0 || pathIndex >= PathPainted.Length) return;
            PathPainted[pathIndex] = painted < 0 ? 0 : painted;
            if (PathPaintFrom != null && pathIndex < PathPaintFrom.Length)
                PathPaintFrom[pathIndex] = fromNode;
            Persist();
        }

        public static int PaintedSegments(int pathIndex)
        {
            RestoreIfNeeded();
            if (PathPainted == null || pathIndex < 0 || pathIndex >= PathPainted.Length) return 0;
            return PathPainted[pathIndex];
        }

        public static int PathTravelFrom(int pathIndex)
        {
            RestoreIfNeeded();
            if (PathPaintFrom == null || pathIndex < 0 || pathIndex >= PathPaintFrom.Length) return -1;
            return PathPaintFrom[pathIndex];
        }

        public static bool IsPathTaken(int pathIndex)
        {
            RestoreIfNeeded();
            return PathTaken != null && pathIndex >= 0 && pathIndex < PathTaken.Length && PathTaken[pathIndex];
        }

        /// <summary>Rivales ya enfrentados en esta run, en orden. Cada run nueva empieza vacía.</summary>
        public static TeamDefinition[] UsedRivalList()
        {
            RestoreIfNeeded();
            return UsedRivals;
        }

        public static void RememberUsedRival(TeamDefinition rival)
        {
            RestoreIfNeeded();
            if (rival == null) return;
            int count = UsedRivals != null ? UsedRivals.Length : 0;
            for (int i = 0; i < count; i++)
            {
                if (UsedRivals[i] == rival) return;
            }

            TeamDefinition[] next = new TeamDefinition[count + 1];
            for (int i = 0; i < count; i++)
                next[i] = UsedRivals[i];
            next[count] = rival;
            UsedRivals = next;
            Persist();
        }

        public static void ClearUsedRivals()
        {
            RestoreIfNeeded();
            UsedRivals = null;
            Persist();
        }

        public static void BeginCombat(int fromNode, int node, TeamDefinition rival, bool boss = false)
        {
            RestoreIfNeeded();
            ClearMatchReward();
            PendingFrom = fromNode;
            PendingNode = node;
            PendingRival = rival;
            PendingBoss = boss;
            RunWon = false;
            Persist();
        }

        public static bool HasPendingCombat()
        {
            RestoreIfNeeded();
            return Active && PendingNode >= 0;
        }

        public static TeamDefinition CombatRival()
        {
            RestoreIfNeeded();
            return PendingRival;
        }

        public static void CompletePendingCombat()
        {
            RestoreIfNeeded();
            if (PendingNode < 0) return;
            CurrentNode = PendingNode;
            CombatsWon++;
            MarkCleared(PendingNode);
            PendingNode = -1;
            PendingFrom = -1;
            PendingRival = null;
            Persist();
        }

        /// <summary>Combates ganados en la run, incluido el recién ganado. 0 fuera de una run.</summary>
        public static int CombatsWonInRun()
        {
            RestoreIfNeeded();
            return Active ? CombatsWon : 0;
        }

        public static void AbandonPendingCombat()
        {
            RestoreIfNeeded();
            // El token ya llegó al nodo antes del combate. Se queda ahí,
            // con el tramo recorrido pintado detrás.
            if (PendingNode >= 0)
                CurrentNode = PendingNode;
            PendingNode = -1;
            PendingFrom = -1;
            PendingRival = null;
            Persist();
        }

        public static void Persist()
        {
#if UNITY_EDITOR
            SessionState.SetBool(ActiveKey, Active);
            SessionState.SetBool(NewRunKey, NewRunRequested);
            SessionState.SetInt(CurrentKey, CurrentNode);
            SessionState.SetInt(PendingFromKey, PendingFrom);
            SessionState.SetInt(PendingNodeKey, PendingNode);
            SessionState.SetString(ClearedKey, PackBools(Cleared));
            SessionState.SetString(PathKey, PackBools(PathTaken));
            SessionState.SetString(PathPaintedKey, PackInts(PathPainted));
            SessionState.SetString(PathFromKey, PackInts(PathPaintFrom));
            SessionState.SetString(RivalIndexKey, PackInts(RivalIndex));
            SessionState.SetString(UsedRivalsKey, PackTeams(UsedRivals));
            SessionState.SetString(EventKey, PackInts(EventOnNode));
            SessionState.SetBool(OfferPendingKey, StartOfferPending);
            SessionState.SetString(OfferGuidsKey, PackStrings(StartOfferGuids));
            SessionState.SetString(OfferSucresKey, PackInts(StartOfferSucres));
            SessionState.SetInt(BonusItemSlotKey, BonusItemSlot);
            SessionState.SetString(BonusItemGuidKey, GuidOf(BonusItem));
            SessionState.SetInt(BonusAmuletSlotKey, BonusAmuletSlot);
            SessionState.SetString(BonusAmuletGuidKey, GuidOf(BonusAmulet));
            SessionState.SetString(BonusItemsKey, PackItems(BonusItems, ItemBonusCount));
            SessionState.SetString(BonusAmuletsKey, PackItems(BonusAmulets, AmuletBonusCount));
            SessionState.SetBool(MatchRewardPendingKey, MatchRewardPending);
            SessionState.SetBool(MatchRewardResolvedKey, MatchRewardResolved);
            SessionState.SetString(MatchRewardGuidsKey, PackStrings(MatchRewardGuids));
            SessionState.SetBool(BattleReadyKey, BattleLoadoutReady);
            SessionState.SetBool(BattleAmuletsReadyKey, BattleAmuletsReady);
            SessionState.SetString(BattleItemsKey, PackItems(BattleItems, ItemBonusCount));
            SessionState.SetString(OwnedItemsKey, PackOwned(OwnedItems));
            SessionState.SetString(BattleAmuletsKey, PackItems(BattleAmulets, AmuletBonusCount));
            SessionState.SetString(OwnedAmuletsKey, PackOwned(OwnedAmulets));
            SessionState.SetString(ShopBoughtKey, PackOwned(ShopBoughtItems));
            SessionState.SetString(ShopBoughtBoxesKey, PackStrings(ShopBoughtBoxes));
            SessionState.SetString(ShopVisitKeysKey, PackStrings(ShopVisitKeys));
            SessionState.SetInt(SucresKey, Sucres);
            SessionState.SetInt(CombatsWonKey, CombatsWon);
            SessionState.SetBool(PendingBossKey, PendingBoss);
            SessionState.SetBool(RunWonKey, RunWon);
            if (PendingRival == null)
            {
                SessionState.EraseString(RivalGuidKey);
            }
            else
            {
                string path = AssetDatabase.GetAssetPath(PendingRival);
                string guid = string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path);
                SessionState.SetString(RivalGuidKey, guid ?? string.Empty);
            }
#endif
        }

        private static void RestoreIfNeeded()
        {
#if UNITY_EDITOR
            if (restored) return;
            if (Cleared != null)
            {
                restored = true;
                return;
            }
            restored = true;
            Active = SessionState.GetBool(ActiveKey, false);
            NewRunRequested = SessionState.GetBool(NewRunKey, false);
            CurrentNode = SessionState.GetInt(CurrentKey, 0);
            PendingFrom = SessionState.GetInt(PendingFromKey, -1);
            PendingNode = SessionState.GetInt(PendingNodeKey, -1);
            Cleared = UnpackBools(SessionState.GetString(ClearedKey, string.Empty));
            PathTaken = UnpackBools(SessionState.GetString(PathKey, string.Empty));
            PathPainted = UnpackInts(SessionState.GetString(PathPaintedKey, string.Empty));
            PathPaintFrom = UnpackInts(SessionState.GetString(PathFromKey, string.Empty));
            RivalIndex = UnpackInts(SessionState.GetString(RivalIndexKey, string.Empty));
            UsedRivals = UnpackTeams(SessionState.GetString(UsedRivalsKey, string.Empty));
            EventOnNode = UnpackInts(SessionState.GetString(EventKey, string.Empty));
            StartOfferPending = SessionState.GetBool(OfferPendingKey, false);
            StartOfferGuids = UnpackStrings(SessionState.GetString(OfferGuidsKey, string.Empty));
            StartOfferSucres = UnpackInts(SessionState.GetString(OfferSucresKey, string.Empty));
            BonusItemSlot = SessionState.GetInt(BonusItemSlotKey, -1);
            BonusItem = LoadItem(SessionState.GetString(BonusItemGuidKey, string.Empty));
            BonusAmuletSlot = SessionState.GetInt(BonusAmuletSlotKey, -1);
            BonusAmulet = LoadItem(SessionState.GetString(BonusAmuletGuidKey, string.Empty));
            BonusItems = UnpackItems(SessionState.GetString(BonusItemsKey, string.Empty), ItemBonusCount);
            BonusAmulets = UnpackItems(SessionState.GetString(BonusAmuletsKey, string.Empty), AmuletBonusCount);
            MatchRewardPending = SessionState.GetBool(MatchRewardPendingKey, false);
            MatchRewardResolved = SessionState.GetBool(MatchRewardResolvedKey, false);
            MatchRewardGuids = UnpackStrings(SessionState.GetString(MatchRewardGuidsKey, string.Empty));
            BattleLoadoutReady = SessionState.GetBool(BattleReadyKey, false);
            BattleAmuletsReady = SessionState.GetBool(BattleAmuletsReadyKey, false);
            Sucres = SessionState.GetInt(SucresKey, 0);
            CombatsWon = SessionState.GetInt(CombatsWonKey, 0);
            PendingBoss = SessionState.GetBool(PendingBossKey, false);
            RunWon = SessionState.GetBool(RunWonKey, false);
            BattleItems = UnpackItems(SessionState.GetString(BattleItemsKey, string.Empty), ItemBonusCount);
            OwnedItems = UnpackOwned(SessionState.GetString(OwnedItemsKey, string.Empty));
            BattleAmulets = UnpackItems(SessionState.GetString(BattleAmuletsKey, string.Empty), AmuletBonusCount);
            OwnedAmulets = UnpackOwned(SessionState.GetString(OwnedAmuletsKey, string.Empty));
            ShopBoughtItems = UnpackOwned(SessionState.GetString(ShopBoughtKey, string.Empty));
            ShopBoughtBoxes = UnpackStrings(SessionState.GetString(ShopBoughtBoxesKey, string.Empty));
            ShopVisitKeys = UnpackStrings(SessionState.GetString(ShopVisitKeysKey, string.Empty));
            EnsureBonusArrays();
            string guid = SessionState.GetString(RivalGuidKey, string.Empty);
            if (!string.IsNullOrEmpty(guid))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path))
                    PendingRival = AssetDatabase.LoadAssetAtPath<TeamDefinition>(path);
            }
#endif
        }

        private static void EnsureBonusArrays()
        {
            if (BonusItems == null || BonusItems.Length != ItemBonusCount)
            {
                ItemDefinition[] next = new ItemDefinition[ItemBonusCount];
                if (BonusItems != null)
                {
                    int copy = BonusItems.Length < ItemBonusCount ? BonusItems.Length : ItemBonusCount;
                    for (int i = 0; i < copy; i++)
                        next[i] = BonusItems[i];
                }
                BonusItems = next;
            }
            if (BonusAmulets == null || BonusAmulets.Length != AmuletBonusCount)
            {
                ItemDefinition[] next = new ItemDefinition[AmuletBonusCount];
                if (BonusAmulets != null)
                {
                    int copy = BonusAmulets.Length < AmuletBonusCount ? BonusAmulets.Length : AmuletBonusCount;
                    for (int i = 0; i < copy; i++)
                        next[i] = BonusAmulets[i];
                }
                BonusAmulets = next;
            }
            if (BonusItem != null && BonusItemSlot >= 0 && BonusItemSlot < BonusItems.Length
                && BonusItems[BonusItemSlot] == null)
                BonusItems[BonusItemSlot] = BonusItem;
            if (BonusAmulet != null && BonusAmuletSlot >= 0 && BonusAmuletSlot < BonusAmulets.Length
                && BonusAmulets[BonusAmuletSlot] == null)
                BonusAmulets[BonusAmuletSlot] = BonusAmulet;
        }

        private static void EnsureBattleArray()
        {
            if (BattleItems != null && BattleItems.Length == ItemBonusCount) return;
            ItemDefinition[] next = new ItemDefinition[ItemBonusCount];
            if (BattleItems != null)
            {
                int copy = BattleItems.Length < ItemBonusCount ? BattleItems.Length : ItemBonusCount;
                for (int i = 0; i < copy; i++)
                    next[i] = BattleItems[i];
            }
            BattleItems = next;
        }

        private static void EnsureBattleAmuletArray()
        {
            if (BattleAmulets != null && BattleAmulets.Length == AmuletBonusCount) return;
            ItemDefinition[] next = new ItemDefinition[AmuletBonusCount];
            if (BattleAmulets != null)
            {
                int copy = BattleAmulets.Length < AmuletBonusCount ? BattleAmulets.Length : AmuletBonusCount;
                for (int i = 0; i < copy; i++)
                    next[i] = BattleAmulets[i];
            }
            BattleAmulets = next;
        }

        private static void EnsureOwnedArray()
        {
            if (OwnedItems != null) return;
            OwnedItems = new ItemDefinition[0];
        }

        private static void EnsureOwnedAmuletArray()
        {
            if (OwnedAmulets != null) return;
            OwnedAmulets = new ItemDefinition[0];
        }

        private static void SeedOwnedFromTeam(TeamDefinition team)
        {
            if (team == null) return;
            for (int i = 0; i < ItemBonusCount; i++)
            {
                RememberOwnedItem(team.AuthoredItemSlot(i));
                RememberOwnedItem(BonusItemFor(team, i));
            }
        }

        private static void SeedOwnedAmuletsFromTeam(TeamDefinition team)
        {
            if (team == null) return;
            for (int i = 0; i < team.ResolvedAmuletSlotCount; i++)
            {
                RememberOwnedAmulet(team.AuthoredAmuletSlot(i));
                RememberOwnedAmulet(StoredMapAmulet(i));
            }
        }

        private static string PackTeams(TeamDefinition[] teams)
        {
            if (teams == null || teams.Length == 0) return string.Empty;
            string[] guids = new string[teams.Length];
            for (int i = 0; i < teams.Length; i++)
                guids[i] = GuidOf(teams[i]);
            return string.Join("|", guids);
        }

        private static TeamDefinition[] UnpackTeams(string packed)
        {
            if (string.IsNullOrEmpty(packed)) return null;
            var list = new System.Collections.Generic.List<TeamDefinition>();
#if UNITY_EDITOR
            string[] parts = packed.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                if (string.IsNullOrEmpty(parts[i])) continue;
                string path = AssetDatabase.GUIDToAssetPath(parts[i]);
                if (string.IsNullOrEmpty(path)) continue;
                TeamDefinition team = AssetDatabase.LoadAssetAtPath<TeamDefinition>(path);
                if (team != null) list.Add(team);
            }
#endif
            return list.ToArray();
        }

        private static string PackOwned(ItemDefinition[] items)
        {
            if (items == null || items.Length == 0) return string.Empty;
            string[] guids = new string[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                string guid = GuidOf(items[i]);
                guids[i] = string.IsNullOrEmpty(guid) ? "-" : guid;
            }
            return string.Join("|", guids);
        }

        private static ItemDefinition[] UnpackOwned(string packed)
        {
            if (string.IsNullOrEmpty(packed)) return new ItemDefinition[0];
            string[] parts = packed.Split('|');
            var list = new System.Collections.Generic.List<ItemDefinition>();
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == "-" || string.IsNullOrEmpty(parts[i])) continue;
                ItemDefinition item = LoadItem(parts[i]);
                if (item != null) list.Add(item);
            }
            return list.ToArray();
        }

        private static string PackItems(ItemDefinition[] items, int count)
        {
            string[] guids = new string[count];
            for (int i = 0; i < count; i++)
            {
                ItemDefinition item = items != null && i < items.Length ? items[i] : null;
                string guid = GuidOf(item);
                guids[i] = string.IsNullOrEmpty(guid) ? "-" : guid;
            }
            return string.Join("|", guids);
        }

        private static ItemDefinition[] UnpackItems(string packed, int count)
        {
            ItemDefinition[] items = new ItemDefinition[count];
            if (string.IsNullOrEmpty(packed)) return items;
            string[] parts = packed.Split('|');
            int n = parts.Length < count ? parts.Length : count;
            for (int i = 0; i < n; i++)
            {
                if (parts[i] == "-" || string.IsNullOrEmpty(parts[i])) continue;
                items[i] = LoadItem(parts[i]);
            }
            return items;
        }

        private static void EnsurePathProgress()
        {
            int count = PathTaken != null ? PathTaken.Length : 0;
            if (count <= 0) return;
            if (PathPainted == null || PathPainted.Length != count)
            {
                int[] next = new int[count];
                if (PathPainted != null)
                {
                    int copy = PathPainted.Length < count ? PathPainted.Length : count;
                    for (int i = 0; i < copy; i++)
                        next[i] = PathPainted[i];
                }
                PathPainted = next;
            }
            if (PathPaintFrom == null || PathPaintFrom.Length != count)
            {
                int[] next = new int[count];
                for (int i = 0; i < count; i++)
                    next[i] = -1;
                if (PathPaintFrom != null)
                {
                    int copy = PathPaintFrom.Length < count ? PathPaintFrom.Length : count;
                    for (int i = 0; i < copy; i++)
                        next[i] = PathPaintFrom[i];
                }
                PathPaintFrom = next;
            }
        }

        private static string PackBools(bool[] values)
        {
            if (values == null) return string.Empty;
            char[] chars = new char[values.Length];
            for (int i = 0; i < values.Length; i++)
                chars[i] = values[i] ? '1' : '0';
            return new string(chars);
        }

        private static bool[] UnpackBools(string packed)
        {
            if (string.IsNullOrEmpty(packed)) return null;
            bool[] values = new bool[packed.Length];
            for (int i = 0; i < packed.Length; i++)
                values[i] = packed[i] == '1';
            return values;
        }

        private static string GuidOf(UnityEngine.Object asset)
        {
#if UNITY_EDITOR
            if (asset == null) return string.Empty;
            string path = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(path)) return string.Empty;
            return AssetDatabase.AssetPathToGUID(path) ?? string.Empty;
#else
            return string.Empty;
#endif
        }

        private static ItemDefinition LoadItem(string guid)
        {
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(guid)) return null;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) return null;
            return AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
#else
            return null;
#endif
        }

        private static string PackStrings(string[] values)
        {
            if (values == null || values.Length == 0) return string.Empty;
            return string.Join("|", values);
        }

        private static string[] UnpackStrings(string packed)
        {
            if (string.IsNullOrEmpty(packed)) return null;
            return packed.Split('|');
        }

        private static string PackInts(int[] values)
        {
            if (values == null) return string.Empty;
            return string.Join(",", values);
        }

        private static int[] UnpackInts(string packed)
        {
            if (string.IsNullOrEmpty(packed)) return null;
            string[] parts = packed.Split(',');
            int[] values = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                int parsed;
                values[i] = int.TryParse(parts[i], out parsed) ? parsed : -1;
            }
            return values;
        }
    }
}
