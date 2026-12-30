using System.Collections.Generic;
using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class RewardTierMathTests
    {
        private sealed class Entry
        {
            public ItemTier Tier;
            public bool Sucre;
        }

        private static string Code(RewardTierPair pair)
        {
            const string letters = "?GBPO";
            return "" + letters[(int)pair.Opcion1] + letters[(int)pair.Opcion2];
        }

        [TestCase(1, "GG GG GG GG GG")]
        [TestCase(2, "BG BG GG GG GG")]
        [TestCase(3, "PP PB BB GG GG")]
        [TestCase(4, "OP PP PB BB GG")]
        [TestCase(5, "OO OP PP PB BB")]
        [TestCase(6, "OO OP PP PB BB")]
        public void DefaultTable_MatchesCombatAndGrade(int combat, string expected)
        {
            var table = RewardTierMath.DefaultTable();
            var got = new List<string>();
            foreach (char grade in "SABCD")
                got.Add(Code(RewardTierMath.TiersFor(table, combat, grade)));
            Assert.That(string.Join(" ", got), Is.EqualTo(expected));
            Assert.That(Code(RewardTierMath.TiersFor(table, combat, 'F')),
                Is.EqualTo(Code(RewardTierMath.TiersFor(table, combat, 'D'))));
        }

        private static List<Entry> Pool(params ItemTier[] tiers)
        {
            var pool = new List<Entry> { new Entry { Tier = ItemTier.Dorado, Sucre = true } };
            foreach (ItemTier t in tiers) pool.Add(new Entry { Tier = t });
            return pool;
        }

        private static Entry[] Draw(List<Entry> pool, ItemTier a, ItemTier b, float chance, float roll)
        {
            return RewardTierMath.Draw(pool, e => e.Tier, e => e.Sucre, new RewardTierPair(a, b), chance, n => 0, roll);
        }

        [Test]
        public void Draw_PicksDistinctItemsOfEachTier()
        {
            var pool = Pool(ItemTier.Gris, ItemTier.Morado, ItemTier.Morado, ItemTier.Dorado);
            Entry[] got = Draw(pool, ItemTier.Morado, ItemTier.Morado, 10, 0.5f);
            Assert.That(got[0].Tier, Is.EqualTo(ItemTier.Morado));
            Assert.That(got[1].Tier, Is.EqualTo(ItemTier.Morado));
            Assert.That(got[0], Is.Not.SameAs(got[1]));
        }

        [Test]
        public void Draw_MissingTierUsesNearestAndPrefersLower()
        {
            var pool = Pool(ItemTier.Gris, ItemTier.Azul, ItemTier.Dorado);
            Entry[] got = Draw(pool, ItemTier.Morado, ItemTier.Azul, 0, 0f);
            Assert.That(got[1].Tier, Is.EqualTo(ItemTier.Azul));
            Assert.That(got[0].Tier, Is.EqualTo(ItemTier.Dorado));
            got = Draw(pool, ItemTier.Morado, ItemTier.Gris, 0, 0f);
            Assert.That(got[0].Tier, Is.EqualTo(ItemTier.Azul));
            got = Draw(pool, ItemTier.Dorado, ItemTier.Dorado, 0, 0f);
            Assert.That(got[0].Sucre || got[1].Sucre, Is.False);
            Assert.That(got[1].Tier, Is.EqualTo(ItemTier.Azul));
        }

        [Test]
        public void Draw_SucreReplacesOneOptionByChance()
        {
            var pool = Pool(ItemTier.Gris, ItemTier.Gris);
            Entry[] got = Draw(pool, ItemTier.Gris, ItemTier.Gris, 25, 0.2f);
            Assert.That(got[0].Sucre ^ got[1].Sucre, Is.True);
            got = Draw(pool, ItemTier.Gris, ItemTier.Gris, 25, 0.3f);
            Assert.That(got[0].Sucre || got[1].Sucre, Is.False);
            got = Draw(pool, ItemTier.Gris, ItemTier.Gris, 100, 1f);
            Assert.That(got[0].Sucre ^ got[1].Sucre, Is.True);
            got = Draw(Pool(ItemTier.Gris), ItemTier.Gris, ItemTier.Gris, 0, 0f);
            Assert.That(got.Length, Is.EqualTo(2));
        }

        [Test]
        public void Draw_TwoGuaranteedDropsFillBothOptionsForEveryCombatAndGrade()
        {
            var table = RewardTierMath.DefaultTable();
            var full = Pool(ItemTier.Gris, ItemTier.Gris, ItemTier.Azul, ItemTier.Azul,
                ItemTier.Morado, ItemTier.Morado, ItemTier.Dorado, ItemTier.Dorado);
            var pools = new[] { full, Pool(), Pool(ItemTier.Gris), new List<Entry>() };
            var drops = new[] { new Entry { Tier = ItemTier.Morado }, new Entry { Tier = ItemTier.Morado } };
            var random = new System.Random(7);
            for (int combat = 1; combat <= table.Length + 1; combat++)
            foreach (char grade in "SABCDF")
            foreach (List<Entry> pool in pools)
            foreach (float chance in new[] { 0f, 10f, 100f })
            for (int slot = 0; slot < 2; slot++)
            {
                Entry[] got = RewardTierMath.Draw(pool, e => e.Tier, e => e.Sucre,
                    RewardTierMath.TiersFor(table, combat, grade), chance,
                    n => random.Next(n), 0f, drops, slot);
                Assert.That(got.Length, Is.EqualTo(2));
                Assert.That(got[slot], Is.SameAs(drops[0]));
                Assert.That(got[1 - slot], Is.SameAs(drops[1]));
            }
        }

        [Test]
        public void RewardScene_HasEditableTableAndOnlyRewardUsesIt()
        {
            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Reward.unity"));
            StringAssert.Contains("Malandro.Flow.RewardTierTable", scene);
            StringAssert.Contains("SucreChancePercent:", scene);
            StringAssert.IsMatch("TierTable: \\{fileID: [1-9]", scene);
            string run = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RunMapState.cs"));
            StringAssert.Contains("CombatsWon++;", run);
            foreach (string other in new[] { "StoreScreen", "MapStartOffer" })
                StringAssert.DoesNotContain("RewardTier", File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/" + other + ".cs")));
        }
    }
}
