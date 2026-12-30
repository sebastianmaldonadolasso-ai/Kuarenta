using Malandro.Core;
using NUnit.Framework;
using System.IO;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class SucreRewardMathTests
    {
        [Test]
        public void Amounts_AreMultiplesOfTenFromThirtyToHundred()
        {
            int[] amounts = SucreRewardMath.Amounts(30, 100);
            Assert.That(amounts, Is.EqualTo(new[] { 30, 40, 50, 60, 70, 80, 90, 100 }));
        }

        [Test]
        public void Hundred_HasLowerWeightThanTheOtherAmounts()
        {
            Assert.That(SucreRewardMath.HundredWeight, Is.EqualTo(1));
            Assert.That(SucreRewardMath.CommonWeight, Is.EqualTo(4));
            Assert.That(SucreRewardMath.WeightFor(100), Is.LessThan(SucreRewardMath.WeightFor(30)));
            Assert.That(SucreRewardMath.WeightFor(90), Is.EqualTo(SucreRewardMath.CommonWeight));
            Assert.That(SucreRewardMath.TotalWeight(30, 100), Is.EqualTo(29));
            Assert.That(SucreRewardMath.Pick(30, 100, 0), Is.EqualTo(30));
            Assert.That(SucreRewardMath.Pick(30, 100, 28), Is.EqualTo(100));
        }

        [Test]
        public void SucreAsset_IsRewardOnlyWithIconAndRewardFraming()
        {
            string yaml = File.ReadAllText(Path.Combine(Application.dataPath, "Items/sucres/sucre.asset"));
            StringAssert.Contains("Id: sucre", yaml);
            StringAssert.Contains("RecompensaSucres: 1", yaml);
            StringAssert.Contains("SucreMinimo: 30", yaml);
            StringAssert.Contains("SucreMaximo: 100", yaml);
            StringAssert.Contains("guid: 5a35acad5870824479cce22dcc08b976", yaml);
            StringAssert.Contains("Situation: 0", yaml);
            StringAssert.Contains("Situation: 7", yaml);
            StringAssert.DoesNotContain("Situation: 1", yaml);
            StringAssert.DoesNotContain("Situation: 2", yaml);
            StringAssert.DoesNotContain("Situation: 3", yaml);
            StringAssert.DoesNotContain("Situation: 4", yaml);
            StringAssert.DoesNotContain("Situation: 5", yaml);
            StringAssert.DoesNotContain("Situation: 6", yaml);

            string item = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/ItemDefinition.cs"));
            StringAssert.Contains("public bool RecompensaSucres", item);
            StringAssert.Contains("public int SucreMinimo", item);
            StringAssert.Contains("public int SucreMaximo", item);

            string pool = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/ItemPool.cs"));
            StringAssert.Contains("ShopBelongs", pool);
            StringAssert.Contains("DrawShop", pool);
            StringAssert.Contains("item.RecompensaSucres", pool);

            string store = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/StoreScreen.cs"));
            StringAssert.Contains("ItemPool.DrawShop", store);
            StringAssert.DoesNotContain("ItemPool.Draw(", store);

            string start = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/MapStartOffer.cs"));
            StringAssert.Contains("RecompensaSucres", start);
            StringAssert.Contains("ResolveStartOfferSucres", start);
            string reward = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs"));
            StringAssert.Contains("RecompensaSucres", reward);
            StringAssert.Contains("GrantSucres", reward);
        }
    }
}
