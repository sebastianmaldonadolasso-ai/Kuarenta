using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Flow
{
    /// <summary>
    /// Tabla de tiers de la recompensa post combate. Se edita en el Inspector.
    /// No afecta a la tienda ni a la oferta de inicio del mapa.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RewardTierTable : MonoBehaviour
    {
        [Tooltip("Probabilidad (%) de que una de las dos opciones sean sucres. No depende de la nota ni del tier.")]
        [Range(0f, 100f)]
        public float SucreChancePercent = RewardTierMath.DefaultSucreChancePercent;

        [Tooltip("Número de combate que se usa al probar una pelea fuera de una run.")]
        [Min(1)]
        public int CombatWithoutRun = 1;

        [Tooltip("Marcado = cada ítem de rival solo sale si una opción de la tabla tiene su tier o uno superior, y ocupa esa opción antes que los sucres y los ítems normales. Si hay más ítems de rival que opciones válidas, se sortea cuál sale. Desmarcado = salen siempre, sin mirar la tabla.")]
        public bool RivalItemsRespectTiers = true;

        [Tooltip("Opción (1 o 2) que prefiere el ítem de rival al vencer a su dueño. Si esa opción no admite su tier, usa la otra. Si el equipo tiene dos, el segundo ocupa la otra opción.")]
        [Range(1, 2)]
        public int RivalItemOption = 1;

        [Tooltip("Una fila por combate de la run. Después de la última se repite la última. Las notas menores que D usan D. Si falta un tier se usa el más cercano, primero el de abajo.")]
        public RewardTierRow[] Combats = RewardTierMath.DefaultTable();

        public int CombatNumber()
        {
            int won = RunMapState.CombatsWonInRun();
            return won > 0 ? won : Mathf.Max(1, CombatWithoutRun);
        }

        public ItemDefinition[] Draw(IList<ItemDefinition> pool, char grade, IList<ItemDefinition> guaranteed = null)
        {
            return Draw(pool, CombatNumber(), grade, Combats, SucreChancePercent, guaranteed, RivalItemOption - 1, RivalItemsRespectTiers);
        }

        public static ItemDefinition[] Draw(
            IList<ItemDefinition> pool, int combat, char grade, RewardTierRow[] table, float sucreChance,
            IList<ItemDefinition> guaranteed = null, int guaranteedSlot = 0, bool guaranteedRespectTiers = true)
        {
            // Los ítems de rival solo entran como drops de su dueño, nunca por el pool ni sus reemplazos.
            return RewardTierMath.Draw(
                ItemPool.WithoutExclusive(pool),
                item => item.Tier,
                SucreOffer.IsSucre,
                RewardTierMath.TiersFor(table, combat, grade),
                sucreChance,
                count => Random.Range(0, count),
                Random.value,
                guaranteed,
                guaranteedSlot,
                guaranteedRespectTiers);
        }
    }
}
