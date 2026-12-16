using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>
    /// Refs a Assets/Items/base/{gris|azul|morado|dorado} para runtime (Resources).
    /// </summary>
    [CreateAssetMenu(menuName = "Malandro/Item Tier Base Library", fileName = "ItemTierBaseLibrary")]
    public sealed class ItemTierBaseLibrary : ScriptableObject
    {
        public const string ResourcesPath = "Malandro/ItemTierBaseLibrary";

        public Sprite Gris;
        public Sprite Azul;
        public Sprite Morado;
        public Sprite Dorado;

        public Sprite Get(ItemTier tier)
        {
            switch (ItemMath.ClampTier(tier))
            {
                case ItemTier.Azul: return Azul != null ? Azul : Gris;
                case ItemTier.Morado: return Morado != null ? Morado : Gris;
                case ItemTier.Dorado: return Dorado != null ? Dorado : Gris;
                default: return Gris;
            }
        }

        public static ItemTierBaseLibrary Load()
        {
            return Resources.Load<ItemTierBaseLibrary>(ResourcesPath);
        }
    }
}
