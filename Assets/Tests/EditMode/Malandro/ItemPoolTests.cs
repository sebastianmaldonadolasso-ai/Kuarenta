using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Contrato del pool general. El asmdef de tests no referencia Content ni Flow.
    /// </summary>
    public sealed class ItemPoolTests
    {
        [Test]
        public void ItemPool_DrawsRandomlyWithoutTierPercents()
        {
            string pool = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/ItemPool.cs"));
            string item = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/ItemDefinition.cs"));
            string roster = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Malandro/ContentRoster.asset"));
            string store = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/StoreScreen.cs"));
            string box = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/StoreItemBox.cs"));
            string start = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/MapStartOffer.cs"));
            string reward = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs"));
            string sync = File.ReadAllText(Path.Combine(Application.dataPath, "Editor/Malandro/ItemPoolRosterSync.cs"));

            StringAssert.Contains("FueraDelPool", item);
            StringAssert.Contains("ExclusiveCharacter", item);
            StringAssert.Contains("ExclusiveTeam", item);
            StringAssert.Contains("public static bool Belongs", pool);
            StringAssert.Contains("item.FueraDelPool", pool);
            StringAssert.Contains("item.ExclusiveCharacter != null", pool);
            StringAssert.Contains("item.ExclusiveTeam != null", pool);
            StringAssert.Contains("Assets/Items", pool);
            StringAssert.Contains("Malandro/ContentRoster", pool);
            StringAssert.Contains("Random.Range", pool);
            StringAssert.DoesNotContain("ItemTier", pool);
            StringAssert.DoesNotContain("TierPercent", pool);
            StringAssert.Contains("Items:", roster);
            StringAssert.Contains("guid: d4a8c1e27b9f4a60c3d5e7f8091b2a4c", roster);
            StringAssert.Contains("guid: 0bdac753964f5bc448eaae5a78841af8", roster);

            StringAssert.Contains("ItemPool.DrawShop", store);
            StringAssert.Contains("Application.isPlaying", store);
            StringAssert.Contains("ShowDrawnItem", box);
            StringAssert.Contains("ResolvedShopPrice", box);
            StringAssert.Contains("TryBuyShopItem", box);
            StringAssert.Contains("ItemPool.Members()", start);
            StringAssert.Contains("ItemPool.Members()", reward);
            StringAssert.DoesNotContain("tier != ItemTier.Gris", start);
            StringAssert.DoesNotContain("tier != ItemTier.Gris", reward);
            StringAssert.Contains("roster.Items", sync);
            StringAssert.Contains("Assets/Items", sync);
        }
    }
}
