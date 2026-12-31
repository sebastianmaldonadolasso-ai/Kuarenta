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
        public void TimedItem_IsOnCooldownFromTheMomentItIsUsed()
        {
            foreach (ItemEffectKind kind in new[] { ItemEffectKind.CaidaBonus })
            {
                var items = new MatchItemRuntime();
                Assert.That(Use(items, TeamId.Us, kind, ItemCooldownKind.PorTurno), Is.True);
                Assert.That(items.IsEffectActive(TeamId.Us, 0), Is.True);
                Assert.That(items.IsOnCooldown(TeamId.Us, 0), Is.True);
                items.OnMatchEvent(ItemCooldownMath.EventTurnStarted, SeatId.RivalA);
                Assert.That(items.IsOnCooldown(TeamId.Us, 0), Is.True);
                items.OnMatchEvent(ItemCooldownMath.EventTurnStarted, SeatId.Player);
                Assert.That(items.IsOnCooldown(TeamId.Us, 0), Is.False);
                Assert.That(items.IsAvailable(TeamId.Us, 0), Is.True);
            }
        }

        [Test]
        public void EveryEffectKind_CountsItsCooldownFromUse_ForBothTeams()
        {
            foreach (TeamId team in new[] { TeamId.Us, TeamId.Them })
            foreach (ItemEffectKind kind in System.Enum.GetValues(typeof(ItemEffectKind)))
            {
                if (kind == ItemEffectKind.CardSwap || kind == ItemEffectKind.StatusOnCaida) continue;
                SeatId owner = team == TeamId.Us ? SeatId.Player : SeatId.RivalA;
                foreach (var pair in new[]
                {
                    new { Kind = ItemCooldownKind.PorTurno, Event = ItemCooldownMath.EventTurnStarted },
                    new { Kind = ItemCooldownKind.PorMano, Event = ItemCooldownMath.EventDealOccurred },
                    new { Kind = ItemCooldownKind.PorRonda, Event = ItemCooldownMath.EventRoundEnded }
                })
                {
                    string label = team + " " + kind + " " + pair.Kind;
                    var items = new MatchItemRuntime();
                    Assert.That(items.TryUse(team, 0, kind, 3, 2, true, pair.Kind, 2, owner), Is.True, label);
                    Assert.That(items.GetCooldownRemaining(team, 0), Is.EqualTo(2), label);
                    items.OnMatchEvent(pair.Event, owner);
                    Assert.That(items.GetCooldownRemaining(team, 0), Is.EqualTo(1), label);
                    items.OnMatchEvent(pair.Event, owner);
                    Assert.That(items.GetCooldownRemaining(team, 0), Is.EqualTo(0), label);
                }
            }
        }

        [Test]
        public void EffectLongerThanItsCooldown_StaysMarkedUntilItCanBeUsed()
        {
            foreach (TeamId team in new[] { TeamId.Us, TeamId.Them })
            {
                SeatId owner = team == TeamId.Us ? SeatId.Player : SeatId.RivalA;
                var items = new MatchItemRuntime();
                Assert.That(items.TryUse(team, 0, ItemEffectKind.CaidaBonus, 1, 2, true,
                    ItemCooldownKind.PorMano, 1, owner), Is.True);
                items.OnMatchEvent(ItemCooldownMath.EventDealOccurred, SeatId.Partner);
                Assert.That(items.GetCooldownRemaining(team, 0), Is.EqualTo(0));
                Assert.That(items.IsAvailable(team, 0), Is.False);
                Assert.That(items.IsOnCooldown(team, 0), Is.True);
                items.OnMatchEvent(ItemCooldownMath.EventTurnStarted, owner);
                Assert.That(items.IsAvailable(team, 0), Is.True);
                Assert.That(items.IsOnCooldown(team, 0), Is.False);
            }
        }

        [Test]
        public void TimedItem_WithUsesLeft_IsNotOnCooldown()
        {
            var items = new MatchItemRuntime();
            Assert.That(Use(items, TeamId.Us, ItemEffectKind.CaidaBonus, ItemCooldownKind.PorPartida, 2), Is.True);
            Assert.That(items.IsOnCooldown(TeamId.Us, 0), Is.False);
            items.OnMatchEvent(ItemCooldownMath.EventTurnStarted, SeatId.Player);
            Assert.That(items.IsOnCooldown(TeamId.Us, 0), Is.False);
            Assert.That(Use(items, TeamId.Us, ItemEffectKind.CaidaBonus, ItemCooldownKind.PorPartida, 2), Is.True);
            Assert.That(items.IsOnCooldown(TeamId.Us, 0), Is.True);
            items.OnMatchEvent(ItemCooldownMath.EventTurnStarted, SeatId.Player);
            Assert.That(items.IsOnCooldown(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void LicorDeSerpiente_IsOnCooldownWhileRevealing()
        {
            var sim = new MatchSimulation(11);
            sim.Apply(new UseItemCommand(TeamId.Us, 0, ItemEffectKind.CardReveal, 1, 0, true,
                ItemCooldownKind.PorPartida, 1, 0, ItemEffectDurationUnit.Hands));
            Assert.That(sim.Items.IsOnCooldown(TeamId.Us, 0), Is.False);
            sim.Apply(new ChooseItemTargetCommand(SeatId.RivalA));
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.True);
            Assert.That(sim.Items.IsOnCooldown(TeamId.Us, 0), Is.True);
            sim.Items.OnMatchEvent(ItemCooldownMath.EventDealOccurred, SeatId.Player);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.False);
            Assert.That(sim.Items.IsOnCooldown(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void EveryEffectKind_IsOnCooldownOnceUsed()
        {
            foreach (ItemEffectKind kind in System.Enum.GetValues(typeof(ItemEffectKind)))
            {
                if (kind == ItemEffectKind.CardSwap || kind == ItemEffectKind.StatusOnCaida) continue;
                var items = new MatchItemRuntime();
                Assert.That(Use(items, TeamId.Them, kind, ItemCooldownKind.PorRonda), Is.True, kind.ToString());
                Assert.That(items.IsOnCooldown(TeamId.Them, 0), Is.True, kind.ToString());
            }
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
            Assert.That(ItemCooldownMath.ShowsCooldownMark(true, true, true, false), Is.False);
            Assert.That(ItemCooldownMath.ShowsCooldownMark(true, true, false, true), Is.False);
            Assert.That(ItemCooldownMath.ShowsCooldownMark(true, false, false, false), Is.False);
            Assert.That(ItemCooldownMath.ShowsCooldownMark(false, true, false, false), Is.False);
        }

        private static bool ShowsMark(MatchSimulation sim, TeamId team, int slot)
        {
            return ItemCooldownMath.ShowsCooldownMark(true, sim.Items.IsOnCooldown(team, slot),
                sim.Items.WasUsedThisTurn(team, slot), sim.Items.IsTeamBlocked(team));
        }

        private static void PlayAny(MatchSimulation sim)
        {
            SeatState seat = sim.State.GetSeat(sim.State.CurrentSeat);
            sim.Apply(new PlayCardCommand(seat.Id, seat.Hand[0].Id, 0));
        }

        [Test]
        public void Mark_AppearsWhenTheUseTurnEnds_EvenWithTheEffectRunning()
        {
            var sim = new MatchSimulation(5);
            sim.Apply(new UseItemCommand(TeamId.Us, 0, ItemEffectKind.CardReveal, 1, 0, true,
                ItemCooldownKind.PorPartida, 1, 0, ItemEffectDurationUnit.Hands));
            Assert.That(sim.Items.WasUsedThisTurn(TeamId.Us, 0), Is.False);
            sim.Apply(new ChooseItemTargetCommand(SeatId.RivalA));
            sim.Apply(new UseItemCommand(TeamId.Us, 1, ItemEffectKind.CaidaBonus, 1, 2, true,
                ItemCooldownKind.PorTurno, 1).WithActivatingSeat(SeatId.Player));
            Assert.That(ShowsMark(sim, TeamId.Us, 0), Is.False);
            Assert.That(ShowsMark(sim, TeamId.Us, 1), Is.False);

            PlayAny(sim);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.True);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 1), Is.True);
            Assert.That(ShowsMark(sim, TeamId.Us, 0), Is.True);
            Assert.That(ShowsMark(sim, TeamId.Us, 1), Is.True);

            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.RivalA));
            sim.Apply(new UseItemCommand(TeamId.Them, 0, ItemEffectKind.HandRefresh, 1, 0, true,
                ItemCooldownKind.PorRonda, 1).WithActivatingSeat(SeatId.RivalA));
            Assert.That(sim.Items.IsOnCooldown(TeamId.Them, 0), Is.True);
            Assert.That(ShowsMark(sim, TeamId.Them, 0), Is.False);
            PlayAny(sim);
            Assert.That(ShowsMark(sim, TeamId.Them, 0), Is.True);
        }

        [Test]
        public void CardSwap_CountsAsUsedOnlyWhenCommitted()
        {
            var items = new MatchItemRuntime();
            Assert.That(Use(items, TeamId.Us, ItemEffectKind.CardSwap, ItemCooldownKind.PorPartida), Is.True);
            Assert.That(items.WasUsedThisTurn(TeamId.Us, 0), Is.False);
            Assert.That(items.TryChooseTableCard(System.Guid.NewGuid()), Is.True);
            Assert.That(items.TryCommitCardSwap(), Is.True);
            Assert.That(items.WasUsedThisTurn(TeamId.Us, 0), Is.True);
            items.EndUseTurn(TeamId.Us, 0);
            Assert.That(items.WasUsedThisTurn(TeamId.Us, 0), Is.False);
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
