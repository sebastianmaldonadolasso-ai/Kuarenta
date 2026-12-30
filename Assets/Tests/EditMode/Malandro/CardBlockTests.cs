using System;
using System.Collections.Generic;
using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class CardBlockTests
    {
        private static bool Ok(List<MatchEvent> events)
        {
            return !events.Exists(e => e.Kind == "IllegalCommand");
        }

        private static bool Start(MatchSimulation sim, SeatId seat, int count = 2, int slot = 0)
        {
            return Ok(sim.Apply(new UseItemCommand(sim.State.GetSeat(seat).Team, slot, ItemEffectKind.CardBlock,
                1, 0, true, ItemCooldownKind.PorRonda, 1).WithActivatingSeat(seat).WithCardBlockCount(count)));
        }

        private static bool Choose(MatchSimulation sim, SeatId seat)
        {
            return Ok(sim.Apply(new ChooseItemTargetCommand(seat)));
        }

        /// <summary>Usa el ítem. El jugador confirma al primer rival válido.</summary>
        private static bool Use(MatchSimulation sim, SeatId seat, int count = 2, int slot = 0)
        {
            if (!Start(sim, seat, count, slot)) return false;
            if (seat != SeatId.Player) return true;
            return Choose(sim, sim.CanChooseCardBlockTarget(SeatId.RivalA) ? SeatId.RivalA : SeatId.RivalB);
        }

        private static Card Playable(MatchSimulation sim, SeatId seat)
        {
            return sim.State.GetSeat(seat).Hand.Find(c => sim.CanPlay(seat, c.Id));
        }

        private static void PlayAny(MatchSimulation sim)
        {
            SeatId seat = sim.State.CurrentSeat;
            sim.State.Hp[0] = sim.State.Hp[1] = 40;
            Assert.That(Ok(sim.Apply(new PlayCardCommand(seat, Playable(sim, seat).Id, 0))), Is.True);
        }

        private static void PlayUntil(MatchSimulation sim, SeatId seat)
        {
            for (int i = 0; i < 8 && sim.State.CurrentSeat != seat; i++) PlayAny(sim);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(seat));
        }

        private static void Trim(MatchSimulation sim, SeatId seat, int count)
        {
            List<Card> hand = sim.State.GetSeat(seat).Hand;
            while (hand.Count > count) hand.RemoveAt(hand.Count - 1);
        }

        private static void Hold(MatchSimulation sim, SeatId seat)
        {
            SeatState s = sim.State.GetSeat(seat);
            Card card = s.Hand[0];
            card.InHold = true;
            card.HoldReady = true;
            s.Hold.Card = card;
            s.Hold.Used = true;
        }

        [Test]
        public void RivalBlock_LastsUntilThePlayersTurnEnds()
        {
            var sim = new MatchSimulation(5);
            PlayUntil(sim, SeatId.RivalA);
            Assert.That(Use(sim, SeatId.RivalA), Is.True);
            Assert.That(sim.Items.BlockedCardCount(SeatId.Player), Is.EqualTo(2));
            Assert.That(sim.Items.BlockedCardCount(SeatId.Partner), Is.EqualTo(0));
            Assert.That(sim.Items.CardBlockingSlot(TeamId.Them), Is.EqualTo(0));
            PlayUntil(sim, SeatId.Player);
            Assert.That(sim.Items.BlockedCardCount(SeatId.Player), Is.EqualTo(2));

            Card blocked = sim.State.GetSeat(SeatId.Player).Hand.Find(c => sim.Items.IsCardBlocked(SeatId.Player, c.Id));
            Assert.That(sim.CanPlay(SeatId.Player, blocked.Id), Is.False);
            Assert.That(sim.CanPlaceHold(SeatId.Player, blocked.Id), Is.False);
            Assert.That(Ok(sim.Apply(new PlayCardCommand(SeatId.Player, blocked.Id, 0))), Is.False);

            PlayAny(sim);
            Assert.That(sim.Items.BlockedCardCount(SeatId.Player), Is.EqualTo(0));
            Assert.That(sim.Items.CardBlockingSlot(TeamId.Them), Is.EqualTo(-1));
        }

        [Test]
        public void Block_NeedsThreeCardsCountingHold()
        {
            var sim = new MatchSimulation(5);
            PlayUntil(sim, SeatId.RivalA);
            Trim(sim, SeatId.Player, 2);
            Assert.That(Use(sim, SeatId.RivalA), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Them, 0), Is.True);

            bool holdWasBlocked = false;
            for (int seed = 0; seed < 20; seed++)
            {
                sim = new MatchSimulation(seed);
                PlayUntil(sim, SeatId.RivalA);
                Trim(sim, SeatId.Player, 3);
                Hold(sim, SeatId.Player);
                Assert.That(Use(sim, SeatId.RivalA), Is.True);
                PlayUntil(sim, SeatId.Player);
                SeatState player = sim.State.GetSeat(SeatId.Player);
                Card held = player.Hold.Card;
                Assert.That(held.InHold && held.HoldReady, Is.True);
                Assert.That(Playable(sim, SeatId.Player), Is.Not.Null);
                if (!sim.Items.IsCardBlocked(SeatId.Player, held.Id)) continue;
                holdWasBlocked = true;
                Assert.That(sim.CanPlay(SeatId.Player, held.Id), Is.False);
                PlayAny(sim);
                Assert.That(player.Hold.Card, Is.SameAs(held));
                Assert.That(held.InHold, Is.True);
            }
            Assert.That(holdWasBlocked, Is.True);
        }

        [Test]
        public void PlayerBlock_WaitsForTheChosenRival()
        {
            var sim = new MatchSimulation(5);
            Assert.That(Start(sim, SeatId.Player, 3), Is.True);
            Assert.That(sim.Items.IsAwaitingCardBlockTarget, Is.True);
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalA), Is.EqualTo(0));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
            Assert.That(Ok(sim.Apply(new PlayCardCommand(SeatId.Player, Playable(sim, SeatId.Player).Id, 0))), Is.False);

            Assert.That(Choose(sim, SeatId.RivalB), Is.True);
            Assert.That(sim.Items.IsAwaitingTarget, Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalB), Is.EqualTo(3));
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalA), Is.EqualTo(0));
            Assert.That(sim.Items.CardBlockingSlot(TeamId.Us), Is.EqualTo(0));

            Assert.That(Start(sim, SeatId.Player, 2, 1), Is.True);
            Assert.That(Choose(sim, SeatId.RivalB), Is.False);
            Assert.That(Choose(sim, SeatId.RivalA), Is.True);
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalA), Is.EqualTo(2));
            PlayAny(sim);
            PlayAny(sim);
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalA), Is.EqualTo(0));
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalB), Is.EqualTo(3));
        }

        [Test]
        public void PlayerBlock_OnlyAcceptsRivalsWithThreeCards()
        {
            var sim = new MatchSimulation(5);
            Trim(sim, SeatId.RivalA, 2);
            Trim(sim, SeatId.RivalB, 3);
            Hold(sim, SeatId.RivalB);
            Assert.That(Start(sim, SeatId.Player), Is.True);
            foreach (SeatId invalid in new[] { SeatId.Player, SeatId.Partner, SeatId.RivalA })
            {
                Assert.That(sim.CanChooseCardBlockTarget(invalid), Is.False);
                Assert.That(Choose(sim, invalid), Is.False);
                Assert.That(sim.Items.IsAwaitingCardBlockTarget, Is.True);
            }
            Assert.That(sim.CanChooseCardBlockTarget(SeatId.RivalB), Is.True);
            Assert.That(Choose(sim, SeatId.RivalB), Is.True);
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalB), Is.EqualTo(2));

            sim = new MatchSimulation(5);
            Trim(sim, SeatId.RivalA, 2);
            Trim(sim, SeatId.RivalB, 1);
            Assert.That(Start(sim, SeatId.Player), Is.False);
            Assert.That(sim.Items.IsAwaitingTarget, Is.False);
        }

        [Test]
        public void PlayerBlock_CancelKeepsTheItem()
        {
            var sim = new MatchSimulation(5);
            Assert.That(Start(sim, SeatId.Player), Is.True);
            Assert.That(Ok(sim.Apply(new CancelItemTargetCommand())), Is.True);
            Assert.That(sim.Items.IsAwaitingTarget, Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
            Assert.That(Choose(sim, SeatId.RivalA), Is.False);
            Assert.That(Use(sim, SeatId.Player), Is.True);
        }

        [Test]
        public void PlayerBlock_ChoiceIsIndependentFromTheRevealedHand()
        {
            foreach (SeatId target in new[] { SeatId.RivalA, SeatId.RivalB })
            {
                var sim = new MatchSimulation(5);
                Assert.That(Ok(sim.Apply(new UseItemCommand(TeamId.Us, 1, ItemEffectKind.CardReveal,
                    1, 0, true, ItemCooldownKind.PorPartida, 1, 0, ItemEffectDurationUnit.Hands))), Is.True);
                Assert.That(Choose(sim, SeatId.RivalA), Is.True);
                Assert.That(Start(sim, SeatId.Player), Is.True);
                Assert.That(sim.Items.IsAwaitingCardBlockTarget, Is.True);
                Assert.That(sim.Items.BlockedCardCount(SeatId.RivalA), Is.EqualTo(0));
                Assert.That(Choose(sim, target), Is.True);
                Assert.That(sim.Items.BlockedCardCount(target), Is.EqualTo(2));
                SeatId revealed;
                Assert.That(sim.Items.TryGetRevealedSeat(out revealed), Is.True);
                Assert.That(revealed, Is.EqualTo(SeatId.RivalA));
            }
        }

        [Test]
        public void RivalBlock_TargetsThePlayerWithoutChoosing()
        {
            foreach (SeatId rival in new[] { SeatId.RivalA, SeatId.RivalB })
            {
                var sim = new MatchSimulation(5);
                PlayUntil(sim, rival);
                Assert.That(Start(sim, rival), Is.True);
                Assert.That(sim.Items.IsAwaitingTarget, Is.False);
                Assert.That(sim.Items.BlockedCardCount(SeatId.Player), Is.EqualTo(2));
                Assert.That(sim.Items.BlockedCardCount(SeatId.Partner), Is.EqualTo(0));
            }
        }

        [Test]
        public void Block_OnlyBeforeThrowingAndOncePerRound()
        {
            var sim = new MatchSimulation(5);
            Assert.That(Use(sim, SeatId.RivalA), Is.False);
            Assert.That(Use(sim, SeatId.Player), Is.True);
            for (int i = 0; i < 60 && sim.State.RoundNumber == 1; i++)
            {
                Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
                PlayAny(sim);
            }
            PlayUntil(sim, SeatId.Player);
            Assert.That(Use(sim, SeatId.Player), Is.True);
            sim.Finish(MatchResult.Victory);
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalA), Is.EqualTo(0));
        }

        [Test]
        public void Block_AlwaysLeavesAPlay()
        {
            var sim = new MatchSimulation(5);
            PlayUntil(sim, SeatId.RivalA);
            Trim(sim, SeatId.Player, 3);
            Assert.That(Use(sim, SeatId.RivalA), Is.True);
            PlayUntil(sim, SeatId.Player);
            Assert.That(sim.CanPlaceHold(SeatId.Player, Playable(sim, SeatId.Player).Id), Is.False);

            for (int seed = 0; seed < 20; seed++)
            {
                sim = new MatchSimulation(seed);
                Trim(sim, SeatId.RivalA, 3);
                if (seed % 2 == 0) Hold(sim, SeatId.RivalA);
                Assert.That(Use(sim, SeatId.Player), Is.True);
                PlayAny(sim);
                var rng = new System.Random(seed);
                for (int i = 0; i < 3 && sim.State.CurrentSeat == SeatId.RivalA; i++)
                {
                    MatchCommand command = EasyAiAgent.Decide(sim, SeatId.RivalA, rng, true, null, true);
                    Assert.That(command, Is.Not.Null);
                    Assert.That(Ok(sim.Apply(command)), Is.True);
                }
                Assert.That(sim.State.CurrentSeat, Is.Not.EqualTo(SeatId.RivalA));
            }

            var hand = new List<Card> { new Card(Suit.S, 1), new Card(Suit.S, 2), new Card(Suit.S, 3) };
            hand[0].InHold = true;
            List<Guid> picked = CardBlockMath.Pick(hand, 4, new System.Random(1));
            Assert.That(picked.Count, Is.EqualTo(2));
            Assert.That(picked, Does.Contain(hand[0].Id));
        }

        [Test]
        public void Block_SurvivesSwapAndRefresh()
        {
            var sim = new MatchSimulation(5);
            PlayUntil(sim, SeatId.RivalA);
            Assert.That(Use(sim, SeatId.RivalA), Is.True);
            PlayUntil(sim, SeatId.Player);
            sim.State.Table.Add(new Card(Suit.D, 6) { GridIndex = 20 });
            Card incoming = sim.State.Table[sim.State.Table.Count - 1];
            Card blocked = sim.State.GetSeat(SeatId.Player).Hand.Find(c => sim.Items.IsCardBlocked(SeatId.Player, c.Id));
            sim.Apply(new UseItemCommand(TeamId.Us, 0, ItemEffectKind.CardSwap, 1, 0, true, ItemCooldownKind.PorRonda, 1));
            sim.Apply(new ChooseItemTableCardCommand(incoming.Id));
            Assert.That(Ok(sim.Apply(new ChooseItemHandCardCommand(blocked.Id))), Is.True);
            Assert.That(sim.Items.IsCardBlocked(SeatId.Player, incoming.Id), Is.True);

            Assert.That(Ok(sim.Apply(new UseItemCommand(TeamId.Us, 1, ItemEffectKind.HandRefresh, 1, 0, true,
                ItemCooldownKind.PorRonda, 1))), Is.True);
            Assert.That(sim.State.GetSeat(SeatId.Player).Hand.FindAll(
                c => sim.Items.IsCardBlocked(SeatId.Player, c.Id)).Count, Is.EqualTo(2));
        }

        [Test]
        public void HandCards_DimByDarkeningAtFullOpacity()
        {
            float off = CardBlockMath.DefaultOffTurnDarkening;
            float blocked = CardBlockMath.DefaultBlockedDarkening;
            Assert.That(CardBlockMath.Brightness(false, off, false, blocked), Is.EqualTo(1f));
            Assert.That(CardBlockMath.Brightness(true, off, false, blocked), Is.EqualTo(0.7f).Within(0.001f));
            Assert.That(CardBlockMath.Brightness(false, off, true, blocked), Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(CardBlockMath.Brightness(true, off, true, blocked), Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(CardBlockMath.Brightness(true, 3f, false, 0f), Is.EqualTo(0f));
            string view = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Presentation/MalandroMatchView.cs"));
            StringAssert.DoesNotContain("image.color.b, 0.55f", view);
        }

        [Test]
        public void RosaEterna_IsWiredAsMadrinaRivalItem()
        {
            string root = Application.dataPath;
            string path = Path.Combine(root, "Items/rivales/rosa_eterna.asset");
            string item = File.ReadAllText(path);
            StringAssert.Contains("EffectKind: 16", item);
            StringAssert.Contains("Tier: 3", item);
            StringAssert.Contains("CooldownKind: 2", item);
            StringAssert.Contains("RivalItem: 1", item);
            StringAssert.Contains("1a0a6b359aeb6f5429945dec0e5450b5", item);
            StringAssert.Contains("d829bae6cb7885549935a7f7232b4d24", item);
            string guid = File.ReadAllLines(path + ".meta")[1].Substring(6).Trim();
            StringAssert.Contains(guid, File.ReadAllText(Path.Combine(root, "Resources/Malandro/ContentRoster.asset")));

            string card = File.ReadAllText(Path.Combine(root, "Malandro/Prefabs/Combat/HandCard.prefab"));
            StringAssert.Contains("m_Name: Blocked Mark", card);
            StringAssert.Contains("BlockedMark: {fileID: 7103001001001004001}", card);
            StringAssert.Contains("f3ad48a0b99d7a5479ac519cf5071889", card);
        }
    }
}
