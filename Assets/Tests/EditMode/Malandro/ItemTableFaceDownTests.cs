using System;
using System.Collections.Generic;
using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class ItemTableFaceDownTests
    {
        private static bool Use(MatchSimulation sim, TeamId team, SeatId seat, int turns = 1)
        {
            List<MatchEvent> events = sim.Apply(new UseItemCommand(
                team, 0, ItemEffectKind.TableFaceDown, turns, 3, true, ItemCooldownKind.PorRonda, 1)
                .WithActivatingSeat(seat));
            return !events.Exists(e => e.Kind == "IllegalCommand");
        }

        private static void PlayAny(MatchSimulation sim)
        {
            SeatState seat = sim.State.GetSeat(sim.State.CurrentSeat);
            sim.State.Hp[0] = sim.State.Hp[1] = 40;
            sim.Apply(new PlayCardCommand(seat.Id, seat.Hand[0].Id, 0));
        }

        [Test]
        public void PlayerUse_BlindsEachRivalForOneTurn()
        {
            var sim = new MatchSimulation(5);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.True);
            Assert.That(sim.Items.IsTableFaceDownFor(SeatId.Player), Is.False);
            Assert.That(sim.Items.IsTableFaceDownFor(SeatId.Partner), Is.False);
            Assert.That(sim.Items.CaidaBonusForTeam(TeamId.Us), Is.EqualTo(0));

            PlayAny(sim);
            Assert.That(sim.Items.IsTableFaceDownFor(SeatId.RivalA), Is.True);
            PlayAny(sim);
            Assert.That(sim.Items.IsTableFaceDownFor(SeatId.RivalA), Is.False);
            Assert.That(sim.Items.IsTableFaceDownFor(SeatId.RivalB), Is.True);
            PlayAny(sim);
            PlayAny(sim);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.Player));
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.False);
        }

        [Test]
        public void RivalUse_ReachesThePlayerAfterThePartner()
        {
            var sim = new MatchSimulation(5);
            PlayAny(sim);
            Assert.That(Use(sim, TeamId.Them, SeatId.RivalA), Is.True);
            PlayAny(sim);
            PlayAny(sim);
            PlayAny(sim);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.Player));
            Assert.That(sim.Items.IsTableFaceDownFor(SeatId.Player), Is.True);
            PlayAny(sim);
            Assert.That(sim.Items.IsTableFaceDownFor(SeatId.Player), Is.False);
        }

        [Test]
        public void Cooldown_OncePerRound()
        {
            var sim = new MatchSimulation(5);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.True);
            for (int i = 0; i < 24; i++) PlayAny(sim);
            Assert.That(sim.State.HandIndex, Is.EqualTo(1));
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.False);
            while (sim.State.RoundNumber == 1) PlayAny(sim);
            while (sim.State.CurrentSeat != SeatId.Player) PlayAny(sim);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.True);
        }

        [Test]
        public void RoundEnd_ClearsEffectAndCooldown()
        {
            var sim = new MatchSimulation(5);
            for (int i = 0; i < 36; i++) PlayAny(sim);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player, 5), Is.True);
            while (sim.State.RoundNumber == 1) PlayAny(sim);
            Assert.That(sim.Items.IsTableFaceDownFor(TeamId.Them), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void NoOpponentTurnLeft_DoesNotSpend()
        {
            var sim = new MatchSimulation(5);
            sim.State.Deck.Clear();
            sim.State.GetSeat(SeatId.RivalA).Hand.Clear();
            sim.State.GetSeat(SeatId.RivalB).Hand.Clear();
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void BlindAi_PlaysRandomCard()
        {
            var sim = new MatchSimulation(5);
            Use(sim, TeamId.Us, SeatId.Player);
            sim.State.CurrentSeat = SeatId.RivalA;
            sim.State.Table.Add(new Card(Suit.S, sim.State.GetSeat(SeatId.RivalA).Hand[0].Rank));
            var rng = new System.Random(1);
            var seen = new HashSet<Guid>();
            for (int i = 0; i < 60; i++)
            {
                var play = EasyAiAgent.Decide(sim, SeatId.RivalA, rng, true, 0.0, true) as PlayCardCommand;
                Assert.That(play, Is.Not.Null);
                seen.Add(play.CardId);
            }
            Assert.That(seen.Count, Is.GreaterThan(2));
        }

        [Test]
        public void BlindPlayer_SkipsCaptureChoice()
        {
            var sim = new MatchSimulation(5);
            sim.State.Table.Add(new Card(Suit.S, 5));
            sim.State.Table.Add(new Card(Suit.H, 2));
            sim.State.Table.Add(new Card(Suit.H, 3));
            var card = new Card(Suit.C, 5);
            sim.State.GetSeat(SeatId.Player).Hand.Add(card);
            Use(sim, TeamId.Them, SeatId.RivalB);
            sim.Apply(new PlayCardCommand(SeatId.Player, card.Id));
            Assert.That(sim.State.Phase, Is.EqualTo(MatchPhase.AwaitingPlay));
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.RivalA));
        }

        [Test]
        public void Flip_RunsBothWaysWithPerspective()
        {
            float t = CardFlipMath.AdvanceToward(0f, true, 1f, 0.25f);
            Assert.That(t, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(CardFlipMath.AdvanceToward(t, false, 1f, 0.5f), Is.EqualTo(0f));
            Assert.That(CardFlipMath.AdvanceToward(0f, true, 0f, 0.01f), Is.EqualTo(1f));

            float x, left, right;
            CardFlipMath.Project(-100f, 100f, 100f, 0.25f, 0.9f, 0.07f, out x, out left);
            CardFlipMath.Project(100f, 100f, 100f, 0.25f, 0.9f, 0.07f, out x, out right);
            Assert.That(x, Is.GreaterThan(0f));
            Assert.That(left, Is.GreaterThan(right));
            CardFlipMath.Project(100f, 100f, 100f, 0.75f, 0.9f, 0.07f, out x, out right);
            Assert.That(x, Is.GreaterThan(0f));
            Assert.That(right, Is.GreaterThan(100f));
        }

        [Test]
        public void Flip_StartsEachCardAtItsOwnTime()
        {
            var rng = new System.Random(7);
            var firsts = new HashSet<int>();
            for (int run = 0; run < 20; run++)
            {
                float[] delays = CardFlipMath.StaggerDelays(4, 0.12f, 0.3f, 0.5f, rng);
                firsts.Add(Array.IndexOf(delays, 0f));
                Array.Sort(delays);
                Assert.That(delays[0], Is.EqualTo(0f));
                for (int i = 1; i < delays.Length; i++)
                    Assert.That(delays[i] - delays[i - 1], Is.InRange(0.083f, 0.157f));
            }
            Assert.That(firsts.Count, Is.GreaterThan(1));

            float[] many = CardFlipMath.StaggerDelays(9, 0.12f, 0.3f, 0.5f, rng);
            Array.Sort(many);
            Assert.That(many[8], Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(CardFlipMath.StaggerDelays(1, 0.12f, 0.3f, 0.5f, rng), Is.EqualTo(new[] { 0f }));
            Assert.That(CardFlipMath.StaggerDelays(3, 0f, 0.3f, 0.5f, rng), Is.EqualTo(new[] { 0f, 0f, 0f }));
        }

        [Test]
        public void RivalLoadout_FillsFreeSlotThenReplacesLast()
        {
            Assert.That(RivalItemMath.Loadout(new string[] { null, null }, new[] { "r" }), Is.EqualTo(new[] { "r", null }));
            Assert.That(RivalItemMath.Loadout(new[] { "a", null }, new[] { "r" }), Is.EqualTo(new[] { "a", "r" }));
            Assert.That(RivalItemMath.Loadout(new[] { "a", "b" }, new[] { "r" }), Is.EqualTo(new[] { "a", "r" }));
            Assert.That(RivalItemMath.Loadout(new[] { "r", "b" }, new[] { "r" }), Is.EqualTo(new[] { "r", "b" }));
        }

        [Test]
        public void GuaranteedReward_OverridesOneSlot()
        {
            var pool = new List<string> { "g1", "g2", "sucre" };
            var tiers = new RewardTierPair(ItemTier.Gris, ItemTier.Gris);
            Func<string, ItemTier> tier = s => s == "ring" ? ItemTier.Dorado : ItemTier.Gris;
            Func<string, bool> sucre = s => s == "sucre";
            var drop = new[] { "ring" };
            Assert.That(RewardTierMath.Draw(pool, tier, sucre, tiers, 0, n => 0, 0f, drop), Is.EqualTo(new[] { "ring", "g1" }));
            Assert.That(RewardTierMath.Draw(pool, tier, sucre, tiers, 100, n => 0, 0f, drop), Is.EqualTo(new[] { "ring", "sucre" }));
            Assert.That(RewardTierMath.Draw(pool, tier, sucre, tiers, 0, n => 0, 0f, drop, 1), Is.EqualTo(new[] { "g1", "ring" }));
            Assert.That(RewardTierMath.Draw(pool, tier, sucre, tiers, 100, n => 0, 0f, new[] { "ring", "x" }), Is.EqualTo(new[] { "ring", "x" }));
        }

        [Test]
        public void RingAsset_IsWired()
        {
            string root = Application.dataPath;
            string item = File.ReadAllText(Path.Combine(root, "Items/rivales/anillo_del_abuelo.asset"));
            StringAssert.Contains("Tier: 4", item);
            StringAssert.Contains("TypeFlags: 2", item);
            StringAssert.Contains("EffectKind: 14", item);
            StringAssert.Contains("CooldownKind: 2", item);
            StringAssert.Contains("CooldownCount: 1", item);
            StringAssert.Contains("RivalItem: 1", item);
            StringAssert.Contains("96eaf232889d46a4a02eaf38bda21aee", item);
            StringAssert.Contains("74eb01ee5e9b31c4784fa6ae854bda28", item);
            StringAssert.Contains("Situation: 0", item);
            StringAssert.Contains("Situation: 7", item);
            string guid = File.ReadAllLines(Path.Combine(root, "Items/rivales/anillo_del_abuelo.asset.meta"))[1].Substring(6).Trim();
            StringAssert.Contains(guid, File.ReadAllText(Path.Combine(root, "Resources/Malandro/ContentRoster.asset")));
            StringAssert.Contains("item.RivalItem", File.ReadAllText(Path.Combine(root, "Malandro/Content/ItemPool.cs")));
            StringAssert.Contains("RivalTeam.RivalItems()", File.ReadAllText(Path.Combine(root, "Malandro/Flow/RewardScreen.cs")));
            string prefab = File.ReadAllText(Path.Combine(root, "Malandro/Prefabs/Combat/TableCard.prefab"));
            StringAssert.Contains("TwoFaceCardVisual", prefab);
            StringAssert.Contains("FlipDurationSec:", prefab);
        }
    }
}
