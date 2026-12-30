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
        private static bool Use(MatchSimulation sim, TeamId team, SeatId seat,
            ItemCooldownKind cooldown = ItemCooldownKind.PorRonda)
        {
            List<MatchEvent> events = sim.Apply(new UseItemCommand(
                team, 0, ItemEffectKind.TableFaceDown, 1, 3, true, cooldown, 1)
                .WithActivatingSeat(seat));
            return !events.Exists(e => e.Kind == "IllegalCommand");
        }

        private static void PlayAny(MatchSimulation sim)
        {
            SeatState seat = sim.State.GetSeat(sim.State.CurrentSeat);
            sim.State.Hp[0] = sim.State.Hp[1] = 40;
            sim.Apply(new PlayCardCommand(seat.Id, seat.Hand[0].Id, 0));
        }

        private static Card OnTable(MatchSimulation sim, Suit suit, int rank)
        {
            var card = new Card(suit, rank);
            sim.State.Table.Add(card);
            return card;
        }

        private static List<Card> Hand(MatchSimulation sim, SeatId seat, params int[] ranks)
        {
            List<Card> hand = sim.State.GetSeat(seat).Hand;
            hand.Clear();
            foreach (int rank in ranks) hand.Add(new Card(Suit.C, rank));
            return hand;
        }

        private static Guid AiPick(MatchSimulation sim, SeatId seat)
        {
            var play = EasyAiAgent.Decide(sim, seat, new System.Random(1), false, 1.0) as PlayCardCommand;
            Assert.That(play, Is.Not.Null);
            return play.CardId;
        }

        [Test]
        public void FlippedCards_StayHiddenUntilCaptured()
        {
            var sim = new MatchSimulation(5);
            Card hidden = OnTable(sim, Suit.S, 13);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.True);
            Assert.That(sim.Items.IsFaceDownFor(hidden.Id, TeamId.Them), Is.True);
            Assert.That(sim.Items.IsFaceDownFor(hidden.Id, TeamId.Us), Is.False);
            Assert.That(sim.Items.CaidaBonusForTeam(TeamId.Us), Is.EqualTo(0));

            // Nadie lleva un 13, así que la carta cruza turnos y el segundo reparto.
            foreach (SeatState seat in sim.State.Seats) Hand(sim, seat.Id, 1, 1, 1);
            foreach (Card card in sim.State.Deck.FindAll(c => c.Rank == 13)) sim.State.Deck.Remove(card);
            for (int i = 0; i < 12; i++) PlayAny(sim);
            Assert.That(sim.State.HandIndex, Is.EqualTo(1));
            Assert.That(sim.Items.IsFaceDownFor(hidden.Id, TeamId.Them), Is.True);

            sim.State.Table.RemoveAll(c => c != hidden);
            List<Card> hand = Hand(sim, SeatId.Player, 13, 2);
            sim.Apply(new PlayCardCommand(SeatId.Player, hand[0].Id, 0));
            Assert.That(sim.State.GetCarton(TeamId.Us), Does.Contain(hidden));
            Assert.That(sim.Items.HasFaceDownFor(TeamId.Them), Is.False);
        }

        [Test]
        public void CardsPlayedLater_LandFaceUp()
        {
            var sim = new MatchSimulation(5);
            Card hidden = OnTable(sim, Suit.S, 13);
            List<Card> hand = Hand(sim, SeatId.Player, 11, 12);
            Card later = hand[0];
            Use(sim, TeamId.Them, SeatId.RivalB);
            sim.Apply(new PlayCardCommand(SeatId.Player, later.Id));
            Assert.That(sim.State.Table, Does.Contain(later));
            Assert.That(sim.Items.IsFaceDownFor(later.Id, TeamId.Us), Is.False);
            Assert.That(sim.Items.IsFaceDownFor(hidden.Id, TeamId.Us), Is.True);
        }

        [Test]
        public void PlayerUse_FlipsTableAndNextThrow()
        {
            var sim = new MatchSimulation(5);
            Card hidden = OnTable(sim, Suit.S, 13);
            List<Card> hand = Hand(sim, SeatId.Player, 11, 12);
            Card thrown = hand[0];
            Card later = hand[1];
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.True);
            Assert.That(sim.Items.IsFaceDownFor(hidden.Id, TeamId.Them), Is.True);
            Assert.That(sim.Items.AwaitsFaceDownThrow(0), Is.True);

            sim.Apply(new PlayCardCommand(SeatId.Player, thrown.Id));
            Assert.That(sim.Items.IsFaceDownFor(thrown.Id, TeamId.Them), Is.True);
            Assert.That(sim.Items.IsFaceDownFor(thrown.Id, TeamId.Us), Is.False);
            Assert.That(sim.Items.NextThrowFaceDown, Is.False);

            Card rival = Hand(sim, SeatId.RivalA, 7, 6)[0];
            sim.Apply(new PlayCardCommand(SeatId.RivalA, rival.Id));
            Assert.That(sim.Items.IsFaceDownFor(rival.Id, TeamId.Them), Is.False);
            sim.State.CurrentSeat = SeatId.Player;
            sim.Apply(new PlayCardCommand(SeatId.Player, later.Id));
            Assert.That(sim.Items.IsFaceDownFor(later.Id, TeamId.Them), Is.False);
        }

        [Test]
        public void PlayerUse_OnlyBeforeThrowing()
        {
            var sim = new MatchSimulation(5);
            Card thrown = Hand(sim, SeatId.Player, 11, 12)[0];
            sim.Apply(new PlayCardCommand(SeatId.Player, thrown.Id));
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.RivalA));
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void PlayerUse_RespectsMinimumTableCards()
        {
            var sim = new MatchSimulation(5);
            Assert.That(sim.CanFlipTableBeforeThrow(1), Is.False);
            OnTable(sim, Suit.S, 13);
            Assert.That(sim.CanFlipTableBeforeThrow(1), Is.True);
            var two = new UseItemCommand(TeamId.Us, 0, ItemEffectKind.TableFaceDown, 1, 3, true,
                ItemCooldownKind.PorRonda, 1).WithActivatingSeat(SeatId.Player).WithMinTableCards(2);
            sim.Apply(two);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
            OnTable(sim, Suit.S, 12);
            sim.Apply(two);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
        }

        [Test]
        public void FaceDownThrow_CapturesNormallyAndKeepsTheRest()
        {
            var sim = new MatchSimulation(5);
            Card taken = OnTable(sim, Suit.S, 11);
            Card kept = OnTable(sim, Suit.S, 13);
            Card thrown = Hand(sim, SeatId.Player, 11, 12)[0];
            Use(sim, TeamId.Us, SeatId.Player);
            sim.Apply(new PlayCardCommand(SeatId.Player, thrown.Id, 0));
            Assert.That(sim.State.GetCarton(TeamId.Us), Does.Contain(taken));
            Assert.That(sim.State.GetCarton(TeamId.Us), Does.Contain(thrown));
            Assert.That(sim.Items.IsFaceDownFor(taken.Id, TeamId.Them), Is.False);
            Assert.That(sim.Items.IsFaceDownFor(thrown.Id, TeamId.Them), Is.False);
            Assert.That(sim.Items.IsFaceDownFor(kept.Id, TeamId.Them), Is.True);
            Assert.That(sim.Items.NextThrowFaceDown, Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
        }

        private static bool Hidden(MatchSimulation sim, Card card)
        {
            return sim.Items.IsFaceDownFor(card.Id, TeamId.Us) || sim.Items.IsFaceDownFor(card.Id, TeamId.Them);
        }

        private static void Play(MatchSimulation sim, Card card, int? option = 0)
        {
            List<MatchEvent> events = sim.Apply(new PlayCardCommand(sim.State.CurrentSeat, card.Id, option));
            Assert.That(events.Exists(e => e.Kind == "IllegalCommand"), Is.False);
        }

        /// <summary>Cada asiento, empezando por el actual, lanza una carta que cae boca arriba.</summary>
        private static void LaterThrowsLandFaceUp(MatchSimulation sim, params int[] ranks)
        {
            foreach (int rank in ranks)
            {
                SeatId seat = sim.State.CurrentSeat;
                var card = new Card(Suit.D, rank);
                sim.State.GetSeat(seat).Hand.Insert(0, card);
                Play(sim, card);
                Assert.That(sim.State.Table, Does.Contain(card), seat + " " + rank);
                Assert.That(Hidden(sim, card), Is.False, seat + " " + rank);
                Assert.That(sim.Items.NextThrowFaceDown, Is.False);
            }
        }

        [Test]
        public void AfterPlayerThrow_EveryLaterSeatPlaysFaceUp()
        {
            var sim = new MatchSimulation(5);
            Card hidden = OnTable(sim, Suit.S, 13);
            foreach (SeatState seat in sim.State.Seats) Hand(sim, seat.Id, 12, 1);
            Card thrown = sim.State.GetSeat(SeatId.Player).Hand[0];
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.True);
            Play(sim, thrown);
            Assert.That(Hidden(sim, thrown), Is.True);

            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.RivalA));
            LaterThrowsLandFaceUp(sim, 11, 7, 6, 5);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.RivalA));
            Assert.That(Hidden(sim, hidden), Is.True);
            Assert.That(Hidden(sim, thrown), Is.True);
        }

        [Test]
        public void AfterFaceDownCapture_LaterThrowsLandFaceUp()
        {
            var sim = new MatchSimulation(5);
            Card hidden = OnTable(sim, Suit.S, 13);
            OnTable(sim, Suit.S, 11);
            foreach (SeatState seat in sim.State.Seats) Hand(sim, seat.Id, 11, 1);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.True);
            Play(sim, sim.State.GetSeat(SeatId.Player).Hand[0]);
            Assert.That(sim.Items.NextThrowFaceDown, Is.False);
            LaterThrowsLandFaceUp(sim, 12, 11, 7, 6);
            Assert.That(Hidden(sim, hidden), Is.True);
        }

        [Test]
        public void AfterFaceDownCaptureChoice_LaterThrowsLandFaceUp()
        {
            var sim = new MatchSimulation(5);
            Card hidden = OnTable(sim, Suit.S, 13);
            OnTable(sim, Suit.S, 5);
            OnTable(sim, Suit.S, 2);
            OnTable(sim, Suit.S, 3);
            foreach (SeatState seat in sim.State.Seats) Hand(sim, seat.Id, 5, 1);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.True);
            Play(sim, sim.State.GetSeat(SeatId.Player).Hand[0], null);
            Assert.That(sim.State.Phase, Is.EqualTo(MatchPhase.AwaitingCaptureChoice));
            sim.Apply(new ChooseCaptureCommand(0));
            Assert.That(sim.Items.NextThrowFaceDown, Is.False);
            LaterThrowsLandFaceUp(sim, 12, 11, 7, 6);
            Assert.That(Hidden(sim, hidden), Is.True);
        }

        [Test]
        public void Hold_KeepsFaceDownThrowForTheSameTurnOnly()
        {
            var sim = new MatchSimulation(5);
            OnTable(sim, Suit.S, 13);
            foreach (SeatState seat in sim.State.Seats) Hand(sim, seat.Id, 12, 5, 1);
            List<Card> hand = sim.State.GetSeat(SeatId.Player).Hand;
            Card thrown = hand[0];
            Card held = hand[1];
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.True);
            sim.Apply(new PlaceHoldCommand(SeatId.Player, held.Id));
            Assert.That(sim.Items.NextThrowFaceDown, Is.True);
            Play(sim, thrown);
            Assert.That(Hidden(sim, thrown), Is.True);

            LaterThrowsLandFaceUp(sim, 11, 7, 6);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.Player));
            Play(sim, held);
            Assert.That(sim.State.Table, Does.Contain(held));
            Assert.That(Hidden(sim, held), Is.False);
        }

        [Test]
        public void PlayerThrowsTwiceInARow_OnlyFirstGoesFaceDown()
        {
            var sim = new MatchSimulation(5);
            OnTable(sim, Suit.S, 13);
            List<Card> hand = Hand(sim, SeatId.Player, 12, 11, 1);
            Card first = hand[0];
            Card second = hand[1];
            foreach (SeatId seat in new[] { SeatId.RivalA, SeatId.Partner, SeatId.RivalB }) Hand(sim, seat);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.True);
            Play(sim, first);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.Player));
            Play(sim, second);
            Assert.That(Hidden(sim, first), Is.True);
            Assert.That(sim.State.Table, Does.Contain(second));
            Assert.That(Hidden(sim, second), Is.False);
        }

        [Test]
        public void FaceDownThrowEndingTheDeal_NextDealStartsFaceUp()
        {
            var sim = new MatchSimulation(5);
            OnTable(sim, Suit.S, 13);
            foreach (SeatState seat in sim.State.Seats) Hand(sim, seat.Id);
            Card thrown = Hand(sim, SeatId.Player, 12)[0];
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.True);
            Play(sim, thrown);
            Assert.That(sim.State.HandIndex, Is.EqualTo(1));
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.Player));
            Assert.That(Hidden(sim, thrown), Is.True);
            LaterThrowsLandFaceUp(sim, 11, 7);
        }

        [Test]
        public void PlayerFlip_IsRememberedUntilRoundEnds()
        {
            var sim = new MatchSimulation(5);
            OnTable(sim, Suit.S, 11);
            Assert.That(sim.Items.PlayerFlippedThisRound, Is.False);
            Card thrown = Hand(sim, SeatId.Player, 11, 12)[0];
            Use(sim, TeamId.Us, SeatId.Player);
            Play(sim, thrown);
            Assert.That(sim.Items.HasFaceDownFor(TeamId.Them), Is.False);
            Assert.That(sim.Items.PlayerFlippedThisRound, Is.True);
            while (sim.State.RoundNumber == 1) PlayAny(sim);
            Assert.That(sim.Items.PlayerFlippedThisRound, Is.False);
        }

        [Test]
        public void RivalUse_HidesFromPlayerAndPartner()
        {
            var sim = new MatchSimulation(5);
            PlayAny(sim);
            Card thrown = Hand(sim, SeatId.RivalA, 13, 12)[0];
            sim.State.Table.Clear();
            sim.Apply(new PlayCardCommand(SeatId.RivalA, thrown.Id));
            Assert.That(Use(sim, TeamId.Them, SeatId.RivalA), Is.True);
            Assert.That(sim.Items.IsFaceDownFor(thrown.Id, TeamId.Us), Is.True);

            List<Card> partner = Hand(sim, SeatId.Partner, 1, 13);
            Assert.That(AiPick(sim, SeatId.Partner), Is.EqualTo(partner[0].Id));
        }

        [Test]
        public void OnlyTheUseHasCooldown()
        {
            var sim = new MatchSimulation(5);
            Card first = OnTable(sim, Suit.S, 13);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player, ItemCooldownKind.PorTurno), Is.True);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
            for (int i = 0; i < 8; i++)
            {
                sim.State.Table.RemoveAll(c => c != first);
                PlayAny(sim);
            }
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
            Assert.That(sim.Items.IsFaceDownFor(first.Id, TeamId.Them), Is.True);

            Card second = OnTable(sim, Suit.S, 12);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player, ItemCooldownKind.PorTurno), Is.True);
            Assert.That(sim.Items.IsFaceDownFor(second.Id, TeamId.Them), Is.True);
        }

        [Test]
        public void Cooldown_OncePerRound()
        {
            var sim = new MatchSimulation(5);
            OnTable(sim, Suit.S, 13);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.True);
            for (int i = 0; i < 24; i++) PlayAny(sim);
            Assert.That(sim.State.HandIndex, Is.EqualTo(1));
            OnTable(sim, Suit.S, 12);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.False);
            while (sim.State.RoundNumber == 1) PlayAny(sim);
            Assert.That(sim.Items.HasFaceDownFor(TeamId.Them), Is.False);
            while (sim.State.CurrentSeat != SeatId.Player) PlayAny(sim);
            OnTable(sim, Suit.S, 12);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.True);
        }

        [Test]
        public void NothingToFlip_DoesNotSpend()
        {
            var sim = new MatchSimulation(5);
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);

            OnTable(sim, Suit.S, 13);
            sim.State.Deck.Clear();
            sim.State.GetSeat(SeatId.RivalA).Hand.Clear();
            sim.State.GetSeat(SeatId.RivalB).Hand.Clear();
            Assert.That(Use(sim, TeamId.Us, SeatId.Player), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void AffectedAi_IgnoresHiddenCardsAndPlaysVisibleOnes()
        {
            var sim = new MatchSimulation(5);
            Card hidden = OnTable(sim, Suit.S, 13);
            sim.State.LastUncapturedCard = hidden;
            sim.State.LastUncapturedTeam = TeamId.Us;
            List<Card> hand = Hand(sim, SeatId.RivalA, 13, 1, 11);
            sim.State.CurrentSeat = SeatId.RivalA;
            Assert.That(AiPick(sim, SeatId.RivalA), Is.EqualTo(hand[0].Id));

            sim.State.CurrentSeat = SeatId.Player;
            Use(sim, TeamId.Us, SeatId.Player);
            sim.State.CurrentSeat = SeatId.RivalA;
            Assert.That(AiPick(sim, SeatId.RivalA), Is.EqualTo(hand[1].Id));

            OnTable(sim, Suit.H, 11);
            Assert.That(AiPick(sim, SeatId.RivalA), Is.EqualTo(hand[2].Id));
        }

        [Test]
        public void PlayerChoice_OnlyOffersVisibleCaptures()
        {
            var sim = new MatchSimulation(5);
            OnTable(sim, Suit.S, 5);
            OnTable(sim, Suit.H, 2);
            Use(sim, TeamId.Them, SeatId.RivalB);
            Card card = Hand(sim, SeatId.Player, 5, 13)[0];
            Assert.That(sim.GetVisibleCaptureOptions(card, TeamId.Us), Is.Empty);

            Card three = OnTable(sim, Suit.H, 3);
            Assert.That(sim.GetVisibleCaptureOptions(card, TeamId.Us), Is.Empty);
            Card two = OnTable(sim, Suit.D, 2);
            Assert.That(sim.GetVisibleCaptureOptions(card, TeamId.Us).Count, Is.EqualTo(1));

            sim.Apply(new PlayCardCommand(SeatId.Player, card.Id, 0));
            Assert.That(sim.State.Phase, Is.EqualTo(MatchPhase.AwaitingPlay));
            Assert.That(sim.State.GetCarton(TeamId.Us), Does.Contain(two));
            Assert.That(sim.State.GetCarton(TeamId.Us), Does.Contain(three));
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

        [Test]
        public void Ring_DoesNotTintCards()
        {
            string root = Application.dataPath;
            string prefab = File.ReadAllText(Path.Combine(root, "Malandro/Prefabs/Combat/TableCard.prefab"));
            StringAssert.DoesNotContain("BlindRivalCue", prefab);
            StringAssert.Contains("SetNamedChildActive(visual.Rect, \"GuarandaSelect\", choosing);",
                File.ReadAllText(Path.Combine(root, "Malandro/Presentation/MalandroMatchView.cs")));
        }
    }
}
