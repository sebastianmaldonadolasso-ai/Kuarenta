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

        private static Entry[] DrawGated(List<Entry> pool, RewardTierPair tiers, float chance, Entry[] drops,
            int slot = 0, int pick = 0)
        {
            return RewardTierMath.Draw(pool, e => e.Tier, e => e.Sucre, tiers, chance, n => pick, 0f, drops, slot, true);
        }

        private static List<Entry> FullPool()
        {
            return Pool(ItemTier.Gris, ItemTier.Gris, ItemTier.Azul, ItemTier.Azul,
                ItemTier.Morado, ItemTier.Morado, ItemTier.Dorado, ItemTier.Dorado);
        }

        [Test]
        public void Draw_ExclusiveNeedsEqualOrHigherOptionTier()
        {
            var pool = FullPool();
            var drop = new Entry { Tier = ItemTier.Morado };
            var drops = new[] { drop };

            Entry[] got = DrawGated(pool, new RewardTierPair(ItemTier.Azul, ItemTier.Gris), 0, drops);
            Assert.That(got, Has.No.Member(drop));
            Assert.That(got[0].Tier, Is.EqualTo(ItemTier.Azul));
            Assert.That(got[1].Tier, Is.EqualTo(ItemTier.Gris));

            foreach (ItemTier allowed in new[] { ItemTier.Morado, ItemTier.Dorado })
            {
                got = DrawGated(pool, new RewardTierPair(allowed, ItemTier.Azul), 0, drops);
                Assert.That(got[0], Is.SameAs(drop));
                Assert.That(got[1].Tier, Is.EqualTo(ItemTier.Azul));

                // La opción preferida no alcanza: usa la otra y tiene prioridad sobre los sucres.
                got = DrawGated(pool, new RewardTierPair(ItemTier.Azul, allowed), 100, drops);
                Assert.That(got[1], Is.SameAs(drop));
                Assert.That(got[0].Sucre, Is.True);
            }
        }

        [Test]
        public void Draw_BetterGradeNeverRemovesAnExclusive()
        {
            var table = RewardTierMath.DefaultTable();
            var pool = FullPool();
            foreach (ItemTier tier in new[] { ItemTier.Gris, ItemTier.Azul, ItemTier.Morado, ItemTier.Dorado })
            for (int combat = 1; combat <= table.Length; combat++)
            {
                var drop = new Entry { Tier = tier };
                bool seen = false;
                foreach (char grade in "DCBAS")
                {
                    RewardTierPair tiers = RewardTierMath.TiersFor(table, combat, grade);
                    bool shown = System.Array.IndexOf(DrawGated(pool, tiers, 100, new[] { drop }), drop) >= 0;
                    Assert.That(shown, Is.EqualTo(tiers.Opcion1 >= tier || tiers.Opcion2 >= tier));
                    if (seen) Assert.That(shown, Is.True);
                    seen = shown;
                }
            }
        }

        [Test]
        public void Draw_TwoExclusivesFillAsManyOptionsAsAllowed()
        {
            var pool = FullPool();
            var a = new Entry { Tier = ItemTier.Morado };
            var b = new Entry { Tier = ItemTier.Morado };
            var drops = new[] { a, b };

            var both = new RewardTierPair(ItemTier.Dorado, ItemTier.Morado);
            Assert.That(DrawGated(pool, both, 100, drops), Is.EqualTo(new[] { a, b }));
            Assert.That(DrawGated(pool, both, 100, drops, 1), Is.EqualTo(new[] { b, a }));

            var one = new RewardTierPair(ItemTier.Morado, ItemTier.Azul);
            Entry[] got = DrawGated(pool, one, 0, drops, 0, 0);
            Assert.That(got[0], Is.SameAs(a));
            Assert.That(got[1].Tier, Is.EqualTo(ItemTier.Azul));
            Assert.That(DrawGated(pool, one, 0, drops, 0, 1)[0], Is.SameAs(b));

            // El de tier bajo deja libre la única opción que admite al de tier alto.
            var low = new Entry { Tier = ItemTier.Azul };
            Assert.That(DrawGated(pool, both, 0, new[] { low, new Entry { Tier = ItemTier.Dorado } })[1], Is.SameAs(low));
        }

        [Test]
        public void RewardTierTable_RespectsTiersByDefaultWithInspectorToggle()
        {
            string table = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardTierTable.cs"));
            StringAssert.Contains("public bool RivalItemsRespectTiers = true;", table);
            StringAssert.Contains("RivalItemOption - 1, RivalItemsRespectTiers)", table);
            StringAssert.Contains("bool guaranteedRespectTiers = true", table);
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
