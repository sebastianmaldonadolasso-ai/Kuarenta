using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Content
{
    /// <summary>
    /// Pool general de ítems y amuletos.
    /// Vive en ContentRoster.Items. En el editor también entran las fichas de Assets/Items.
    /// Un ítem queda fuera si FueraDelPool o RivalItem están marcados, o si tiene ExclusiveCharacter o ExclusiveTeam.
    /// Tienda, oferta de inicio y reward de combate sacan de aquí al azar.
    /// </summary>
    public static class ItemPool
    {
        public const string RosterResource = "Malandro/ContentRoster";
        public const string ItemsFolder = "Assets/Items";
        public const string RivalItemsFolder = ItemsFolder + "/rivales";

        public static bool Belongs(ItemDefinition item)
        {
            if (item == null) return false;
            if (item.FueraDelPool) return false;
            return !IsExclusive(item);
        }

        /// <summary>Ítem de un personaje o equipo. Solo se gana venciendo a su dueño.</summary>
        public static bool IsExclusive(ItemDefinition item)
        {
            if (item == null) return false;
            if (item.RivalItem) return true;
            if (item.ExclusiveCharacter != null) return true;
            if (item.ExclusiveTeam != null) return true;
            return false;
        }

        /// <summary>Copia de la lista sin los ítems exclusivos.</summary>
        public static List<ItemDefinition> WithoutExclusive(IList<ItemDefinition> items)
        {
            var list = new List<ItemDefinition>();
            if (items == null) return list;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && !IsExclusive(items[i])) list.Add(items[i]);
            }
            return list;
        }

        /// <summary>La tienda vende ítems y amuletos. La recompensa de sucres no entra.</summary>
        public static bool ShopBelongs(ItemDefinition item)
        {
            return Belongs(item) && !item.RecompensaSucres;
        }

        /// <summary>Ítems de rival del catálogo, estén o no en el pool.</summary>
        public static List<ItemDefinition> RivalItems()
        {
            var list = new List<ItemDefinition>();
            ContentRoster roster = Resources.Load<ContentRoster>(RosterResource);
            if (roster != null && roster.Items != null)
            {
                for (int i = 0; i < roster.Items.Length; i++)
                    TryAddRival(list, roster.Items[i]);
            }
#if UNITY_EDITOR
            string[] guids = AssetDatabase.FindAssets("t:ItemDefinition", new[] { ItemsFolder });
            for (int i = 0; i < guids.Length; i++)
                TryAddRival(list, AssetDatabase.LoadAssetAtPath<ItemDefinition>(
                    AssetDatabase.GUIDToAssetPath(guids[i])));
#endif
            return list;
        }

        private static void TryAddRival(List<ItemDefinition> list, ItemDefinition item)
        {
            if (item != null && item.IsRivalItem && !list.Contains(item)) list.Add(item);
        }

        public static ItemDefinition[] Members()
        {
            var list = new List<ItemDefinition>();
#if UNITY_EDITOR
            AddEditorItems(list);
#endif
            AddRosterItems(list);
            return list.ToArray();
        }

        public static ItemDefinition[] Draw(int count)
        {
            return DrawFrom(Members(), count);
        }

        public static ItemDefinition[] DrawShop(int count)
        {
            ItemDefinition[] members = Members();
            var shop = new List<ItemDefinition>();
            if (members != null)
            {
                for (int i = 0; i < members.Length; i++)
                {
                    if (ShopBelongs(members[i])) shop.Add(members[i]);
                }
            }
            return DrawFrom(shop.ToArray(), count);
        }

        private static ItemDefinition[] DrawFrom(ItemDefinition[] members, int count)
        {
            var eligible = new List<ItemDefinition>();
            if (members != null)
            {
                for (int i = 0; i < members.Length; i++)
                {
                    if (members[i] != null) eligible.Add(members[i]);
                }
            }
            if (count < 0) count = 0;
            int n = eligible.Count < count ? eligible.Count : count;
            var picked = new ItemDefinition[n];
            for (int i = 0; i < n; i++)
            {
                int index = Random.Range(0, eligible.Count);
                picked[i] = eligible[index];
                eligible.RemoveAt(index);
            }
            return picked;
        }

        public static string KeyOf(ItemDefinition item)
        {
            if (item == null) return string.Empty;
#if UNITY_EDITOR
            string path = AssetDatabase.GetAssetPath(item);
            if (!string.IsNullOrEmpty(path))
            {
                string guid = AssetDatabase.AssetPathToGUID(path);
                if (!string.IsNullOrEmpty(guid)) return guid;
            }
#endif
            return item.ResolvedId;
        }

        public static ItemDefinition Load(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
#if UNITY_EDITOR
            string path = AssetDatabase.GUIDToAssetPath(key);
            if (!string.IsNullOrEmpty(path))
            {
                ItemDefinition byGuid = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (byGuid != null) return byGuid;
            }
#endif
            return FindById(key);
        }

        public static ItemDefinition FindById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            ItemDefinition[] members = Members();
            for (int i = 0; i < members.Length; i++)
            {
                ItemDefinition item = members[i];
                if (item != null && item.ResolvedId == id) return item;
            }

            ContentRoster roster = Resources.Load<ContentRoster>(RosterResource);
            if (roster == null || roster.Items == null) return null;
            for (int i = 0; i < roster.Items.Length; i++)
            {
                ItemDefinition item = roster.Items[i];
                if (item != null && item.ResolvedId == id) return item;
            }
            return null;
        }

        private static void AddRosterItems(List<ItemDefinition> list)
        {
            ContentRoster roster = Resources.Load<ContentRoster>(RosterResource);
            if (roster == null || roster.Items == null) return;
            for (int i = 0; i < roster.Items.Length; i++)
                TryAdd(list, roster.Items[i]);
        }

        private static void TryAdd(List<ItemDefinition> list, ItemDefinition item)
        {
            if (!Belongs(item) || list.Contains(item)) return;
            list.Add(item);
        }

#if UNITY_EDITOR
        private static void AddEditorItems(List<ItemDefinition> list)
        {
            string[] guids = AssetDatabase.FindAssets("t:ItemDefinition", new[] { ItemsFolder });
            if (guids == null) return;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(path)) continue;
                TryAdd(list, AssetDatabase.LoadAssetAtPath<ItemDefinition>(path));
            }
        }
#endif
    }
}
