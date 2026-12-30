using Malandro.Content;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Flow
{
    /// <summary>Sorteo y texto de la recompensa de sucres. No la pone en la tienda.</summary>
    public static class SucreOffer
    {
        public static bool IsSucre(ItemDefinition item)
        {
            return item != null && item.RecompensaSucres;
        }

        public static int Roll(ItemDefinition item)
        {
            if (!IsSucre(item)) return 0;
            int total = SucreRewardMath.TotalWeight(item.SucreMinimo, item.SucreMaximo);
            if (total <= 0) return SucreRewardMath.DefaultMin;
            return SucreRewardMath.Pick(item.SucreMinimo, item.SucreMaximo, Random.Range(0, total));
        }

        public static string AmountText(int amount)
        {
            if (amount <= 0) return string.Empty;
            return amount + " sucres";
        }
    }
}
