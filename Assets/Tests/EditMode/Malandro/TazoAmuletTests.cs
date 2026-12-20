using System;
using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Tazo de Ecuadromon: en la primera mano de la ronda, solo el primer
    /// asiento del equipo equipado recibe el sesgo de rangos nuevos.
    /// </summary>
    public sealed class TazoAmuletTests
    {
        [Test]
        public void WithoutAmulet_DealMatchesSeededShuffle()
        {
            const int seed = 23;
            MatchSimulation sim = new MatchSimulation(seed);
            DealSnapshot expected = UnbiasedDeal(seed);
            AssertDeal(sim, expected);
        }

        [Test]
        public void WithAmulet_OnlyFirstSeatOfThatTeamUsesBiasOnFirstHand()
        {
            const int seed = 23;
            MatchSimulation sim = Started(seed, us: true, them: false);
            DealSnapshot expected = BiasedDeal(seed, biasUs: true, biasThem: false);
            AssertDeal(sim, expected);

            bool differed = false;
            for (int s = 1; s <= 40 && !differed; s++)
            {
                MatchSimulation biased = Started(s, us: true, them: false);
                DealSnapshot plain = UnbiasedDeal(s);
                differed = !SameHand(biased.State.GetSeat(SeatId.Player).Hand, plain.Hands[0]);
            }

            Assert.That(differed, Is.True, "El sesgo tiene que poder cambiar la mano del jugador.");
        }

        [Test]
        public void LaterDealOfSameRound_IsNotBiased()
        {
            const int seed = 23;
            MatchSimulation sim = Started(seed, us: true, them: false);
            List<Card> deckAfterFirst = Copy(sim.State.Deck);
            PlayUntilNextDeal(sim);
            Assert.AreEqual(1, sim.State.HandIndex);

            DealSnapshot expected = SequentialDeal(deckAfterFirst);
            AssertHands(sim, expected);
        }

        [Test]
        public void OtherTeam_IsUnaffectedWhenItDoesNotCarryTazo()
        {
            const int seed = 23;
            MatchSimulation plain = new MatchSimulation(seed);
            MatchSimulation rivalOnly = Started(seed, us: false, them: true);

            Assert.That(
                SameCard(plain.State.GetSeat(SeatId.Player).Hand[0], rivalOnly.State.GetSeat(SeatId.Player).Hand[0]),
                Is.True,
                "El jugador reparte antes que Rival A, así que su primera carta no cambia.");

            DealSnapshot expected = BiasedDeal(seed, biasUs: false, biasThem: true);
            AssertDeal(rivalOnly, expected);
            Assert.That(
                SameHand(rivalOnly.State.GetSeat(SeatId.Partner).Hand, expected.Hands[2]),
                Is.True);
        }

        private static MatchSimulation Started(int seed, bool us, bool them)
        {
            MatchSimulation sim = new MatchSimulation(seed, false);
            sim.Amulets.SetFirstHandRankBias(TeamId.Us, us);
            sim.Amulets.SetFirstHandRankBias(TeamId.Them, them);
            sim.StartNewMatch();
            return sim;
        }

        private static void PlayUntilNextDeal(MatchSimulation sim)
        {
            int guard = 0;
            while (sim.State.HandIndex == 0 && !sim.State.MatchOver && guard < 40)
            {
                guard++;
                if (sim.State.Phase == MatchPhase.AwaitingCaptureChoice)
                {
                    sim.Apply(new ChooseCaptureCommand(0));
                    continue;
                }

                SeatState seat = sim.State.GetSeat(sim.State.CurrentSeat);
                Assert.That(seat.Hand.Count, Is.GreaterThan(0));
                sim.Apply(new PlayCardCommand(seat.Id, seat.Hand[0].Id));
            }

            Assert.That(guard, Is.LessThan(40));
            Assert.AreEqual(1, sim.State.HandIndex);
        }

        private static DealSnapshot UnbiasedDeal(int seed)
        {
            return Deal(seed, false, false);
        }

        private static DealSnapshot BiasedDeal(int seed, bool biasUs, bool biasThem)
        {
            return Deal(seed, biasUs, biasThem);
        }

        private static DealSnapshot Deal(int seed, bool biasUs, bool biasThem)
        {
            Random random = new Random(seed);
            List<Card> deck = FreshDeck();
            Shuffle(deck, random);
            return DealFrom(deck, random, biasUs, biasThem, handIndex: 0);
        }

        private static DealSnapshot SequentialDeal(List<Card> deck)
        {
            return DealFrom(Copy(deck), new Random(1), false, false, handIndex: 1);
        }

        private static DealSnapshot DealFrom(
            List<Card> deck,
            Random random,
            bool biasUs,
            bool biasThem,
            int handIndex)
        {
            List<Card>[] hands =
            {
                new List<Card>(),
                new List<Card>(),
                new List<Card>(),
                new List<Card>()
            };
            SeatId[] seats = { SeatId.Player, SeatId.RivalA, SeatId.Partner, SeatId.RivalB };
            TeamId[] teams = { TeamId.Us, TeamId.Them, TeamId.Us, TeamId.Them };

            for (int card = 0; card < 5; card++)
            {
                for (int seat = 0; seat < 4; seat++)
                {
                    int index = 0;
                    bool bias = handIndex == 0
                        && MatchAmuletRuntime.IsPlayerSeat(teams[seat], seats[seat])
                        && ((teams[seat] == TeamId.Us && biasUs) || (teams[seat] == TeamId.Them && biasThem));
                    if (bias)
                        index = MatchAmuletRuntime.PickFirstHandRankIndex(deck, hands[seat], random);
                    hands[seat].Add(deck[index]);
                    deck.RemoveAt(index);
                }
            }

            return new DealSnapshot { Hands = hands, Deck = deck };
        }

        private static List<Card> FreshDeck()
        {
            List<Card> deck = new List<Card>();
            for (int suit = 0; suit < 4; suit++)
                for (int i = 0; i < CaptureRules.Ranks.Length; i++)
                    deck.Add(new Card((Suit)suit, CaptureRules.Ranks[i]));
            return deck;
        }

        private static void Shuffle(List<Card> deck, Random random)
        {
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                Card temp = deck[i];
                deck[i] = deck[j];
                deck[j] = temp;
            }
        }

        private static void AssertDeal(MatchSimulation sim, DealSnapshot expected)
        {
            AssertHands(sim, expected);
            Assert.AreEqual(expected.Deck.Count, sim.State.Deck.Count);
            for (int i = 0; i < expected.Deck.Count; i++)
                Assert.That(SameCard(expected.Deck[i], sim.State.Deck[i]), Is.True, "mazo " + i);
        }

        private static void AssertHands(MatchSimulation sim, DealSnapshot expected)
        {
            SeatId[] seats = { SeatId.Player, SeatId.RivalA, SeatId.Partner, SeatId.RivalB };
            for (int seat = 0; seat < seats.Length; seat++)
            {
                List<Card> actual = sim.State.GetSeat(seats[seat]).Hand;
                Assert.AreEqual(5, actual.Count);
                Assert.That(SameHand(actual, expected.Hands[seat]), Is.True, seats[seat].ToString());
            }
        }

        private static bool SameHand(List<Card> actual, List<Card> expected)
        {
            if (actual.Count != expected.Count) return false;
            for (int i = 0; i < actual.Count; i++)
                if (!SameCard(actual[i], expected[i])) return false;
            return true;
        }

        private static bool SameCard(Card a, Card b)
        {
            return a.Suit == b.Suit && a.Rank == b.Rank;
        }

        private static List<Card> Copy(List<Card> source)
        {
            return new List<Card>(source);
        }

        private sealed class DealSnapshot
        {
            public List<Card>[] Hands;
            public List<Card> Deck;
        }
    }
}
