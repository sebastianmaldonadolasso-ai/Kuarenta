using Malandro.Core;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Content
{
    /// <summary>
    /// Fondos de rareza: Assets/Items/base/{gris|azul|morado|dorado}.png
    /// </summary>
    public static class ItemTierBaseResolve
    {
        public const string EditorFolder = ItemMath.TierBaseAssetFolder;

        public static Sprite Resolve(ItemTier tier)
        {
            ItemTier t = ItemMath.ClampTier(tier);

            // Prefer library (Resources) — same sprites as Assets/Items/base.
            ItemTierBaseLibrary lib = ItemTierBaseLibrary.Load();
            if (lib != null)
            {
                Sprite fromLib = lib.Get(t);
                if (fromLib != null) return fromLib;
            }

#if UNITY_EDITOR
            Sprite fromEditor = LoadFromEditorFolder(t);
            if (fromEditor != null) return fromEditor;
#endif

            return Resources.Load<Sprite>("Malandro/ItemBases/" + ItemMath.TierBaseFileName(t));
        }

        public static string EditorAssetPath(ItemTier tier)
        {
            return EditorFolder + "/" + ItemMath.TierBaseFileName(tier) + ".png";
        }

#if UNITY_EDITOR
        public static Sprite LoadFromEditorFolder(ItemTier tier)
        {
            string path = EditorAssetPath(tier);
            // Multiple sprite mode: LoadAssetAtPath Sprite puede ser null → LoadAll.
            Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (direct != null) return direct;

            Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            if (all == null) return null;
            for (int i = 0; i < all.Length; i++)
            {
                Sprite s = all[i] as Sprite;
                if (s != null) return s;
            }

            return null;
        }
#endif
    }
}
