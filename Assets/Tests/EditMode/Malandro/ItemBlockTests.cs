using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class ItemBlockTests
    {
        private static bool Block(MatchSimulation sim, SeatId seat = SeatId.RivalB, TeamId team = TeamId.Them)
        {
            return !sim.Apply(new UseItemCommand(team, 0, ItemEffectKind.ItemBlock, 1, 0, true,
                ItemCooldownKind.PorRonda, 1).WithActivatingSeat(seat))
                .Exists(e => e.Kind == "IllegalCommand");
        }

        private static bool PlayerUses(MatchSimulation sim, int slot)
        {
            return !sim.Apply(new UseItemCommand(TeamId.Us, slot, ItemEffectKind.CaidaBonus, 1, 2, true,
                ItemCooldownKind.PorRonda, 1).WithActivatingSeat(SeatId.Player))
                .Exists(e => e.Kind == "IllegalCommand");
        }

        private static void PlayAny(MatchSimulation sim)
        {
            SeatState seat = sim.State.GetSeat(sim.State.CurrentSeat);
            sim.State.Hp[0] = sim.State.Hp[1] = 40;
            sim.Apply(new PlayCardCommand(seat.Id, seat.Hand[0].Id, 0));
        }

        private static void PlayUntil(MatchSimulation sim, SeatId seat)
        {
            for (int i = 0; i < 8 && sim.State.CurrentSeat != seat; i++) PlayAny(sim);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(seat));
        }

        [Test]
        public void Block_StopsEveryPlayerItem()
        {
            var sim = new MatchSimulation(5);
            PlayUntil(sim, SeatId.RivalB);
            Assert.That(Block(sim), Is.True);
            foreach (ItemEffectKind kind in System.Enum.GetValues(typeof(ItemEffectKind)))
            {
                for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
                {
                    Assert.That(sim.Items.IsAvailable(TeamId.Us, slot), Is.False);
                    Assert.That(sim.Items.TryUse(TeamId.Us, slot, kind, 1, 1, true,
                        ItemCooldownKind.PorRonda, 1, SeatId.Player), Is.False, kind.ToString());
                }
            }
            PlayAny(sim);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.Player));
            Assert.That(PlayerUses(sim, 0), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Them, 1), Is.True);
            Assert.That(sim.Items.CaidaBonusForTeam(TeamId.Them), Is.EqualTo(0));
        }

        [Test]
        public void Block_OnlyWorksOnTheRivalsOwnTurn()
        {
            var sim = new MatchSimulation(5);
            Assert.That(Block(sim), Is.False);
            Assert.That(Block(sim, SeatId.Player), Is.False);
            PlayUntil(sim, SeatId.RivalA);
            Assert.That(Block(sim, SeatId.RivalB), Is.False);
            PlayUntil(sim, SeatId.RivalB);
            Assert.That(Block(sim), Is.True);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.RivalB));
        }

        [Test]
        public void Block_EndsWithThePlayersNextTurn()
        {
            var sim = new MatchSimulation(5);
            PlayUntil(sim, SeatId.RivalA);
            Assert.That(Block(sim, SeatId.RivalA), Is.True);
            for (int i = 0; i < 3; i++)
            {
                PlayAny(sim);
                Assert.That(sim.Items.IsTeamBlocked(TeamId.Us), Is.True);
            }
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.Player));
            Assert.That(PlayerUses(sim, 0), Is.False);
            PlayAny(sim);
            Assert.That(sim.Items.IsTeamBlocked(TeamId.Us), Is.False);
            PlayUntil(sim, SeatId.Player);
            Assert.That(PlayerUses(sim, 0), Is.True);
        }

        [Test]
        public void Block_SurvivesTheSecondDeal()
        {
            var sim = new MatchSimulation(5);
            for (int i = 0; i < 19; i++) PlayAny(sim);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.RivalB));
            Assert.That(Block(sim), Is.True);
            PlayAny(sim);
            Assert.That(sim.State.HandIndex, Is.EqualTo(1));
            Assert.That(sim.Items.IsTeamBlocked(TeamId.Us), Is.True);
            PlayAny(sim);
            Assert.That(sim.Items.IsTeamBlocked(TeamId.Us), Is.False);
        }

        [Test]
        public void Cooldown_LastsUntilTheNextRound()
        {
            var sim = new MatchSimulation(5);
            PlayUntil(sim, SeatId.RivalB);
            Assert.That(Block(sim), Is.True);
            for (int i = 0; i < 60 && sim.State.RoundNumber == 1; i++)
            {
                Assert.That(sim.Items.IsAvailable(TeamId.Them, 0), Is.False);
                PlayAny(sim);
                if (sim.State.RoundNumber == 1 && sim.State.CurrentSeat == SeatId.RivalB)
                    Assert.That(Block(sim), Is.False);
            }
            Assert.That(sim.State.RoundNumber, Is.EqualTo(2));
            Assert.That(sim.Items.IsAvailable(TeamId.Them, 0), Is.True);
            PlayUntil(sim, SeatId.RivalB);
            Assert.That(Block(sim), Is.True);
        }

        [Test]
        public void Block_NeedsAPlayerTurnLeftAndClearsOnMatchEnd()
        {
            var sim = new MatchSimulation(5);
            PlayUntil(sim, SeatId.RivalB);
            sim.State.Deck.Clear();
            sim.State.GetSeat(SeatId.Player).Hand.Clear();
            Assert.That(Block(sim), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Them, 0), Is.True);

            sim = new MatchSimulation(5);
            PlayUntil(sim, SeatId.RivalB);
            Assert.That(Block(sim), Is.True);
            Assert.That(sim.CanBlockItems(TeamId.Them), Is.False);
            sim.Finish(MatchResult.Victory);
            Assert.That(sim.Items.IsTeamBlocked(TeamId.Us), Is.False);
        }

        [Test]
        public void PlayerBlock_CoversTheNextTurnOfEachRival()
        {
            var sim = new MatchSimulation(5);
            PlayUntil(sim, SeatId.Player);
            Assert.That(Block(sim, SeatId.Player, TeamId.Us), Is.True);
            Assert.That(sim.Items.BlockingSlot(TeamId.Us), Is.EqualTo(0));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 1), Is.True);
            foreach (SeatId seat in new[] { SeatId.RivalA, SeatId.Partner, SeatId.RivalB })
            {
                PlayAny(sim);
                Assert.That(sim.State.CurrentSeat, Is.EqualTo(seat));
                Assert.That(sim.Items.IsTeamBlocked(TeamId.Them), Is.True);
                for (int slot = 0; slot < ItemMath.SlotsPerTeam; slot++)
                    Assert.That(sim.Items.IsAvailable(TeamId.Them, slot), Is.False);
                if (seat != SeatId.Partner) Assert.That(Block(sim, seat), Is.False);
            }
            PlayAny(sim);
            Assert.That(sim.Items.IsTeamBlocked(TeamId.Them), Is.False);
            Assert.That(sim.Items.BlockingSlot(TeamId.Us), Is.EqualTo(-1));
            Assert.That(sim.Items.IsAvailable(TeamId.Them, 0), Is.True);
        }

        [Test]
        public void PlayerBlock_OnlyBeforeThrowingAndOncePerRound()
        {
            var sim = new MatchSimulation(5);
            PlayUntil(sim, SeatId.RivalA);
            Assert.That(Block(sim, SeatId.Player, TeamId.Us), Is.False);
            PlayUntil(sim, SeatId.Player);
            Assert.That(Block(sim, SeatId.Player, TeamId.Us), Is.True);
            PlayAny(sim);
            for (int i = 0; i < 60 && sim.State.RoundNumber == 1; i++)
            {
                Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
                if (sim.State.CurrentSeat == SeatId.Player)
                    Assert.That(Block(sim, SeatId.Player, TeamId.Us), Is.False);
                PlayAny(sim);
            }
            Assert.That(sim.State.RoundNumber, Is.EqualTo(2));
            PlayUntil(sim, SeatId.Player);
            Assert.That(Block(sim, SeatId.Player, TeamId.Us), Is.True);
        }

        [Test]
        public void PlayerBlock_SkipsRivalsWithoutTurnsLeft()
        {
            var sim = new MatchSimulation(5);
            PlayUntil(sim, SeatId.Player);
            sim.State.Deck.Clear();
            sim.State.GetSeat(SeatId.RivalB).Hand.Clear();
            Assert.That(Block(sim, SeatId.Player, TeamId.Us), Is.True);
            PlayAny(sim);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.RivalA));
            Assert.That(sim.Items.IsTeamBlocked(TeamId.Them), Is.True);
            PlayAny(sim);
            Assert.That(sim.Items.IsTeamBlocked(TeamId.Them), Is.False);

            sim = new MatchSimulation(5);
            PlayUntil(sim, SeatId.Player);
            sim.State.Deck.Clear();
            sim.State.GetSeat(SeatId.RivalA).Hand.Clear();
            sim.State.GetSeat(SeatId.RivalB).Hand.Clear();
            Assert.That(Block(sim, SeatId.Player, TeamId.Us), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void Helado_IsWiredAsErmitanoRivalItem()
        {
            string root = Application.dataPath;
            string path = Path.Combine(root, "Items/rivales/helado_de_salcedo.asset");
            string item = File.ReadAllText(path);
            StringAssert.Contains("EffectKind: 15", item);
            StringAssert.Contains("RivalItem: 1", item);
            StringAssert.Contains("c1edf6f1ab1615e4d8ad0560abb5dd79", item);
            StringAssert.Contains("9df37d4c1e59c8c49a7cf14dd953b37e", item);
            string guid = File.ReadAllLines(path + ".meta")[1].Substring(6).Trim();
            StringAssert.Contains(guid, File.ReadAllText(Path.Combine(root, "Resources/Malandro/ContentRoster.asset")));

            string prefab = File.ReadAllText(Path.Combine(root, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));
            Assert.That(prefab.Split(new[] { "m_Name: Blocked Mark" }, System.StringSplitOptions.None).Length, Is.EqualTo(5));
            StringAssert.DoesNotContain("BlockedMark: {fileID: 0}", prefab);
            StringAssert.Contains("f3ad48a0b99d7a5479ac519cf5071889", prefab);
        }
    }
}
