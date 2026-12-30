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

        [Test]
        public void RivalItems_OnlyComeFromBeatingTheirOwner()
        {
            string root = Application.dataPath;
            string pool = File.ReadAllText(Path.Combine(root, "Malandro/Content/ItemPool.cs"));
            StringAssert.Contains("return !IsExclusive(item);", pool);
            StringAssert.Contains("if (item.RivalItem) return true;", pool);

            string item = File.ReadAllText(Path.Combine(root, "Malandro/Content/ItemDefinition.cs"));
            StringAssert.Contains("get { return ExclusiveCharacter != null || ExclusiveTeam != null; }", item);

            StringAssert.Contains("ItemPool.ShopBelongs", File.ReadAllText(Path.Combine(root, "Malandro/Flow/StoreScreen.cs")));
            StringAssert.Contains("if (ItemPool.IsExclusive(item)) return false;", File.ReadAllText(Path.Combine(root, "Malandro/Flow/RunMapState.cs")));

            string start = File.ReadAllText(Path.Combine(root, "Malandro/Flow/MapStartOffer.cs"));
            StringAssert.Contains("!ItemPool.Belongs(items[i])) return null;", start);
            StringAssert.Contains("if (ItemPool.IsExclusive(item)) return false;", start);

            StringAssert.Contains("ItemPool.WithoutExclusive(pool)", File.ReadAllText(Path.Combine(root, "Malandro/Flow/RewardTierTable.cs")));
            string grant = File.ReadAllText(Path.Combine(root, "Malandro/Flow/ResultsWinReward.cs"));
            StringAssert.Contains("if (!CanGrant(item)) return false;", grant);
            StringAssert.Contains("MatchResult.Victory", grant);
            StringAssert.Contains("RivalTeam.OwnsRivalItem(item)", grant);

            StringAssert.Contains("MarkRivalFolderItem", File.ReadAllText(Path.Combine(root, "Editor/Malandro/ItemPoolRosterSync.cs")));
        }
    }
}
