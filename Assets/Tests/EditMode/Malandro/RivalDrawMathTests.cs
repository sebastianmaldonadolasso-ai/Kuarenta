using System.Collections.Generic;
using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class RivalDrawMathTests
    {
        private static string[] Pool(int count)
        {
            var pool = new string[count];
            for (int i = 0; i < count; i++)
                pool[i] = "Team" + i;
            return pool;
        }

        private static string Draw(string[] pool, string player, List<string> used, System.Random rng, out bool recycled)
        {
            int index = RivalDrawMath.Pick(pool, team => team != null && team != player, used, rng.Next, out recycled);
            if (index < 0) return null;
            if (recycled) used.Clear();
            used.Add(pool[index]);
            return pool[index];
        }

        [Test]
        public void Pick_NeverRepeatsRivalAcrossSixFightsIncludingBoss()
        {
            string[] pool = Pool(11);
            var rng = new System.Random(40);
            var seen = new HashSet<string>();
            for (int run = 0; run < 200; run++)
            {
                var used = new List<string>();
                for (int fight = 0; fight < 6; fight++)
                {
                    bool recycled;
                    string rival = Draw(pool, "Team0", used, rng, out recycled);
                    Assert.That(recycled, Is.False);
                    Assert.That(rival, Is.Not.EqualTo("Team0"));
                    Assert.That(used.IndexOf(rival), Is.EqualTo(fight));
                    seen.Add(rival);
                }
                Assert.That(new HashSet<string>(used).Count, Is.EqualTo(6));
            }
            Assert.That(seen.Count, Is.EqualTo(10));
        }

        [Test]
        public void Pick_EmptyUsedListAllowsEveryRivalAgain()
        {
            string[] pool = Pool(3);
            bool recycled;
            int index = RivalDrawMath.Pick(pool, team => team != "Team0", new List<string> { "Team1" }, n => 0, out recycled);
            Assert.That(pool[index], Is.EqualTo("Team2"));
            index = RivalDrawMath.Pick<string>(pool, team => team != "Team0", null, n => 0, out recycled);
            Assert.That(pool[index], Is.EqualTo("Team1"));
            Assert.That(recycled, Is.False);
        }

        [Test]
        public void Pick_ExhaustedPoolStartsNewRoundWithoutImmediateRepeat()
        {
            string[] pool = Pool(6);
            var rng = new System.Random(7);
            for (int run = 0; run < 100; run++)
            {
                var used = new List<string>();
                bool recycled;
                string last = null;
                for (int fight = 0; fight < 5; fight++)
                {
                    last = Draw(pool, "Team0", used, rng, out recycled);
                    Assert.That(recycled, Is.False);
                }
                string boss = Draw(pool, "Team0", used, rng, out recycled);
                Assert.That(recycled, Is.True);
                Assert.That(boss, Is.Not.EqualTo(last));
                Assert.That(boss, Is.Not.EqualTo("Team0"));
            }
        }

        [Test]
        public void Pick_HandlesSingleDuplicateAndMissingRivals()
        {
            bool recycled;
            var used = new List<string> { "A" };
            Assert.That(RivalDrawMath.Pick(new[] { "A" }, t => true, used, n => 0, out recycled), Is.EqualTo(0));
            Assert.That(recycled, Is.True);

            Assert.That(RivalDrawMath.Pick(new[] { "A", "A", "B" }, t => true, used, n => 0, out recycled), Is.EqualTo(2));
            Assert.That(recycled, Is.False);

            Assert.That(RivalDrawMath.Pick(new[] { "A" }, t => false, used, n => 0, out recycled), Is.EqualTo(-1));
            Assert.That(RivalDrawMath.Pick<string>(null, t => true, used, n => 0, out recycled), Is.EqualTo(-1));
        }

        [Test]
        public void MapScreen_DrawsFightsAndBossFromTheRunUsedList()
        {
            string map = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/MapScreen.cs"));
            StringAssert.Contains("RivalDrawMath.Pick(", map);
            StringAssert.Contains("RunMapState.UsedRivalList()", map);
            StringAssert.Contains("RunMapState.RememberUsedRival(", map);
            StringAssert.Contains("return team != null && team != player;", map);
            StringAssert.Contains("node.Kind == MapNodeKind.Fight || node.Kind == MapNodeKind.Boss", map);
            StringAssert.DoesNotContain("IsPlayable", map);

            string run = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RunMapState.cs"));
            StringAssert.Contains("UsedRivals = null;", Body(run, "public static void ResetForNewPlay", "public static void RequestNewRun"));
            StringAssert.Contains("UsedRivals = null;", Body(run, "public static void RequestNewRun", "public static bool ConsumeNewRun"));
            StringAssert.Contains("UsedRivals = null;", Body(run, "public static void Begin(", "public static void SettleFightSucres"));
            StringAssert.Contains("PackTeams(UsedRivals)", run);
            StringAssert.Contains("UsedRivals = UnpackTeams(", run);
        }

        private static string Body(string src, string start, string end)
        {
            int from = src.IndexOf(start);
            int to = src.IndexOf(end);
            Assert.That(from, Is.GreaterThanOrEqualTo(0));
            Assert.That(to, Is.GreaterThan(from));
            return src.Substring(from, to - from);
        }
    }
}
