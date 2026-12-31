using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class ItemCooldownMarkTests
    {
        private static bool Use(MatchItemRuntime items, TeamId team, ItemEffectKind kind, ItemCooldownKind cooldown, int count = 1)
        {
            SeatId seat = team == TeamId.Us ? SeatId.Player : SeatId.RivalA;
            return items.TryUse(team, 0, kind, 1, 2, true, cooldown, count, seat);
        }

        [Test]
        public void InstantItem_IsOnCooldownUntilItExpires()
        {
            foreach (TeamId team in new[] { TeamId.Us, TeamId.Them })
            {
                var items = new MatchItemRuntime();
                Assert.That(items.IsOnCooldown(team, 0), Is.False);
                Assert.That(Use(items, team, ItemEffectKind.HpRecover, ItemCooldownKind.PorMano), Is.True);
                Assert.That(items.IsOnCooldown(team, 0), Is.True);
                Assert.That(items.IsOnCooldown(team, 1), Is.False);
                items.OnMatchEvent(ItemCooldownMath.EventDealOccurred, SeatId.Player);
                Assert.That(items.IsOnCooldown(team, 0), Is.False);
            }
        }

        [Test]
        public void TimedItem_EntersCooldownAfterItsEffect()
        {
            var items = new MatchItemRuntime();
            Assert.That(Use(items, TeamId.Us, ItemEffectKind.CaidaBonus, ItemCooldownKind.PorTurno), Is.True);
            Assert.That(items.IsOnCooldown(TeamId.Us, 0), Is.False);
            items.OnMatchEvent(ItemCooldownMath.EventTurnStarted, SeatId.Player);
            Assert.That(items.IsOnCooldown(TeamId.Us, 0), Is.True);
            items.OnMatchEvent(ItemCooldownMath.EventTurnStarted, SeatId.Player);
            Assert.That(items.IsOnCooldown(TeamId.Us, 0), Is.False);
        }

        [Test]
        public void MatchBudget_CountsOnlyWhenSpent()
        {
            var items = new MatchItemRuntime();
            Assert.That(Use(items, TeamId.Us, ItemEffectKind.HpRecover, ItemCooldownKind.PorPartida, 2), Is.True);
            Assert.That(items.IsOnCooldown(TeamId.Us, 0), Is.False);
            Assert.That(Use(items, TeamId.Us, ItemEffectKind.HpRecover, ItemCooldownKind.PorPartida, 2), Is.True);
            Assert.That(items.IsOnCooldown(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void Block_IsNotCooldown_AndHidesTheMark()
        {
            var items = new MatchItemRuntime();
            Assert.That(Use(items, TeamId.Us, ItemEffectKind.HpRecover, ItemCooldownKind.PorRonda), Is.True);
            items.BlockTeam(TeamId.Us, 0);
            Assert.That(items.IsOnCooldown(TeamId.Us, 1), Is.False);
            Assert.That(items.IsOnCooldown(TeamId.Us, 0), Is.True);

            Assert.That(ItemCooldownMath.ShowsCooldownMark(true, true, false, false), Is.True);
            Assert.That(ItemCooldownMath.ShowsCooldownMark(true, true, false, true), Is.False);
            Assert.That(ItemCooldownMath.ShowsCooldownMark(true, true, true, false), Is.False);
            Assert.That(ItemCooldownMath.ShowsCooldownMark(true, false, false, false), Is.False);
            Assert.That(ItemCooldownMath.ShowsCooldownMark(false, true, false, false), Is.False);
        }

        [Test]
        public void EveryItemSlot_HasItsCooldownMark()
        {
            string root = Application.dataPath;
            string prefab = File.ReadAllText(Path.Combine(root, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));
            Assert.That(prefab.Split(new[] { "m_Name: Cooldown Mark" }, System.StringSplitOptions.None).Length - 1, Is.EqualTo(4));
            for (int i = 1; i <= 4; i++)
                StringAssert.Contains("CooldownMark: {fileID: 910200200200200" + i + "401}", prefab);
            StringAssert.Contains("ae0f37f6063befc4eae32ea427ead4db", prefab);
            StringAssert.Contains("slot.SetCooldownMark(", File.ReadAllText(
                Path.Combine(root, "Malandro/Presentation/MalandroMatchView.cs")));
        }
    }
}
