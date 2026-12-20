using System;
using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Cachito: en cada mano, el compañero puede recibir un valor
    /// que ya tiene el primer asiento, solo desde cartas sin repartir.
    /// </summary>
    public sealed class CachitoAmuletTests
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
        public void ForcedSuccess_PartnerReceivesAvailableRank()
        {
            bool found = false;
            for (int seed = 1; seed <= 80 && !found; seed++)
            {
                DealSnapshot beforeEcho = FirstHandUntilPartner(seed);
                int rank;
                if (!TryUndealtMissingRank(beforeEcho, SeatId.Player, SeatId.Partner, out rank))
                    continue;

                MatchSimulation sim = Started(seed, chance: 1);
                Assert.AreEqual(5, sim.State.GetSeat(SeatId.Partner).Hand.Count);
                Assert.AreEqual(5, sim.State.GetSeat(SeatId.Player).Hand.Count);
                Assert.That(SameHand(sim.State.GetSeat(SeatId.Player).Hand, beforeEcho.Hands[0]), Is.True);
                found = HandHasRank(sim.State.GetSeat(SeatId.Partner).Hand, rank);
            }

            Assert.That(found, Is.True, "Hace falta una semilla con valor disponible en el mazo.");
        }

        [Test]
        public void RankAlreadyInAnotherHand_IsNotTaken()
        {
            const int seed = 23;
            DealSnapshot beforeEcho = FirstHandUntilPartner(seed);
            MatchSimulation sim = Started(seed, chance: 1);
            List<Card> player = sim.State.GetSeat(SeatId.Player).Hand;
            List<Card> partner = sim.State.GetSeat(SeatId.Partner).Hand;
            Assert.AreEqual(5, partner.Count);
            Assert.That(SameHand(player, beforeEcho.Hands[0]), Is.True, "El jugador conserva las cartas ya repartidas.");
            for (int i = 0; i < beforeEcho.Hands[0].Count; i++)
            {
                Assert.That(
                    ContainsCard(partner, beforeEcho.Hands[0][i]),
                    Is.False,
                    "El compañero no recibe una carta que ya estaba en la mano del jugador.");
            }

            int rank;
            if (TryFullyDealtMissingRank(beforeEcho, out rank))
            {
                Assert.That(
                    HandHasRank(partner, rank),
                    Is.False,
                    "No se le quita a otro asiento un valor que ya se entregó.");
            }
        }

        [Test]
        public void EachHand_RollsAgain()
        {
            const int seed = 23;
            MatchSimulation sim = Started(seed, chance: 1);
            DealSnapshot first = EchoDeal(seed, chance: 1, tazo: false);
            AssertDeal(sim, first);

            List<Card> leftover = Copy(sim.State.Deck);
            PlayUntilNextDeal(sim);
            Assert.AreEqual(1, sim.State.HandIndex);

            DealSnapshot secondEcho = EchoSecondHand(seed, chance: 1);
            AssertHands(sim, secondEcho);
            Assert.AreEqual(5, sim.State.GetSeat(SeatId.Partner).Hand.Count);
            DealSnapshot beforeEcho = DealUntilEcho(leftover);
            int rank;
            Assert.That(
                TryUndealtMissingRank(beforeEcho, SeatId.Player, SeatId.Partner, out rank)
                && HandHasRank(sim.State.GetSeat(SeatId.Partner).Hand, rank),
                Is.True,
                "La segunda mano también puede darle al compañero un valor todavía sin entregar.");
        }

        [Test]
        public void SecondHand_ForcedSuccess_PartnerReceivesUndealtRank()
        {
            bool found = false;
            for (int seed = 1; seed <= 80 && !found; seed++)
            {
                MatchSimulation sim = Started(seed, chance: 1);
                List<Card> leftover = Copy(sim.State.Deck);
                PlayUntilNextDeal(sim);
                Assert.AreEqual(1, sim.State.HandIndex);

                DealSnapshot beforeEcho = DealUntilEcho(leftover);
                int rank;
                if (!TryUndealtMissingRank(beforeEcho, SeatId.Player, SeatId.Partner, out rank))
                    continue;
                if (LastTwoContainRank(leftover, rank))
                    continue;

                Assert.AreEqual(5, sim.State.GetSeat(SeatId.Partner).Hand.Count);
                Assert.That(
                    HandHasRank(sim.State.GetSeat(SeatId.Partner).Hand, rank),
                    Is.True,
                    "En la segunda mano el compañero recibe el valor aunque no esté entre las dos últimas cartas.");
                Assert.That(ContainsRank(beforeEcho.Deck, rank), Is.True);
                Assert.That(beforeEcho.Deck.Count, Is.GreaterThan(2));
                found = HandHasRank(sim.State.GetSeat(SeatId.Partner).Hand, rank);
            }

            Assert.That(found, Is.True, "Hace falta una segunda mano con el valor todavía sin entregar.");
        }

        [Test]
        public void TazoLeadHand_StaysAfterCachito()
        {
            const int seed = 23;
            MatchSimulation both = new MatchSimulation(seed, false);
            both.Amulets.SetFirstHandRankBias(TeamId.Us, true);
            both.Amulets.SetPartnerRankEcho(TeamId.Us, true);
            both.Amulets.SetPartnerRankEchoChance(1);
            both.StartNewMatch();

            List<Card> expected = TazoLeadHand(seed);
            Assert.That(
                SameHand(both.State.GetSeat(SeatId.Player).Hand, expected),
                Is.True,
                "Cachito no deshace la mano sesgada por Tazo.");
        }

        private static MatchSimulation Started(int seed, double chance)
        {
            MatchSimulation sim = new MatchSimulation(seed, false);
            sim.Amulets.SetPartnerRankEcho(TeamId.Us, true);
            sim.Amulets.SetPartnerRankEchoChance(chance);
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

        private static DealSnapshot FirstHandUntilPartner(int seed)
        {
            Random random = new Random(seed);
            List<Card> deck = FreshDeck();
            Shuffle(deck, random);
            return DealUntilEcho(deck);
        }

        private static DealSnapshot UnbiasedDeal(int seed)
        {
            Random random = new Random(seed);
            List<Card> deck = FreshDeck();
            Shuffle(deck, random);
            return DealFrom(deck, random, tazo: false, echo: false, chance: 0);
        }

        private static DealSnapshot EchoDeal(int seed, double chance, bool tazo)
        {
            Random random = new Random(seed);
            List<Card> deck = FreshDeck();
            Shuffle(deck, random);
            return DealFrom(deck, random, tazo, echo: true, chance);
        }

        private static DealSnapshot SequentialDeal(List<Card> deck)
        {
            return DealFrom(Copy(deck), new Random(1), tazo: false, echo: false, chance: 0);
        }

        private static DealSnapshot EchoSecondHand(int seed, double chance)
        {
            Random random = new Random(seed);
            List<Card> deck = FreshDeck();
            Shuffle(deck, random);
            DealSnapshot first = DealFrom(deck, random, tazo: false, echo: true, chance);
            return DealFrom(Copy(first.Deck), random, tazo: false, echo: true, chance);
        }

        private static DealSnapshot DealUntilEcho(List<Card> source)
        {
            List<Card> deck = Copy(source);
            List<Card>[] hands =
            {
                new List<Card>(),
                new List<Card>(),
                new List<Card>(),
                new List<Card>()
            };

            for (int card = 0; card < 5 && deck.Count > 0; card++)
            {
                hands[0].Add(deck[0]);
                deck.RemoveAt(0);
            }

            return new DealSnapshot { Hands = hands, Deck = deck };
        }

        private static List<Card> TazoLeadHand(int seed)
        {
            Random random = new Random(seed);
            List<Card> deck = FreshDeck();
            Shuffle(deck, random);
            List<Card> hand = new List<Card>();
            for (int i = 0; i < 5 && deck.Count > 0; i++)
            {
                int index = MatchAmuletRuntime.PickFirstHandRankIndex(deck, hand, random);
                hand.Add(deck[index]);
                deck.RemoveAt(index);
            }

            return hand;
        }

        private static bool LastTwoContainRank(List<Card> deck, int rank)
        {
            int start = deck.Count - 2;
            if (start < 0) start = 0;
            for (int i = start; i < deck.Count; i++)
                if (deck[i] != null && deck[i].Rank == rank) return true;
            return false;
        }

        private static void AssertPlayerKeepsRank(MatchSimulation sim, int rank)
        {
            Assert.That(
                HandHasRank(sim.State.GetSeat(SeatId.Player).Hand, rank),
                Is.True,
                "El jugador conserva el valor que ya había recibido.");
        }

        private static DealSnapshot DealFrom(
            List<Card> deck,
            Random random,
            bool tazo,
            bool echo,
            double chance)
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

            if (!echo)
            {
                for (int card = 0; card < 5; card++)
                {
                    for (int seat = 0; seat < 4; seat++)
                        DealOne(deck, hands[seat], random, tazo && MatchAmuletRuntime.IsPlayerSeat(teams[seat], seats[seat]));
                }

                return new DealSnapshot { Hands = hands, Deck = deck };
            }

            for (int i = 0; i < 5; i++)
                DealOne(deck, hands[0], random, tazo);
            ApplyEcho(hands, deck, TeamId.Us, chance, random);
            while (hands[2].Count < 5 && deck.Count > 0)
                DealOne(deck, hands[2], random, false);
            for (int i = 0; i < 5; i++)
                DealOne(deck, hands[1], random, tazo);
            for (int i = 0; i < 5; i++)
                DealOne(deck, hands[3], random, false);

            return new DealSnapshot { Hands = hands, Deck = deck };
        }

        private static void DealOne(List<Card> deck, List<Card> hand, Random random, bool bias)
        {
            if (deck.Count == 0) return;
            int index = 0;
            if (bias)
                index = MatchAmuletRuntime.PickFirstHandRankIndex(deck, hand, random);
            hand.Add(deck[index]);
            deck.RemoveAt(index);
        }

        private static void ApplyEcho(
            List<Card>[] hands,
            List<Card> deck,
            TeamId team,
            double chance,
            Random random)
        {
            int lead = (int)MatchAmuletRuntime.LeadSeat(team);
            int partner = (int)MatchAmuletRuntime.PartnerSeat(team);
            List<int> ranks = new List<int>();
            for (int i = 0; i < hands[lead].Count; i++)
            {
                int rank = hands[lead][i].Rank;
                if (!ranks.Contains(rank)) ranks.Add(rank);
            }

            for (int r = 0; r < ranks.Count; r++)
            {
                int rank = ranks[r];
                if (random.NextDouble() >= chance) continue;
                if (HandHasRank(hands[partner], rank)) continue;
                int deckIndex = IndexOfRank(deck, rank);
                if (deckIndex < 0) continue;
                Card incoming = deck[deckIndex];
                if (hands[partner].Count < 5)
                {
                    hands[partner].Add(incoming);
                    deck.RemoveAt(deckIndex);
                    continue;
                }

                int giveBack = PartnerCardToReplace(hands[partner], rank);
                if (giveBack < 0) continue;
                deck[deckIndex] = hands[partner][giveBack];
                hands[partner][giveBack] = incoming;
            }
        }

        private static bool TryUndealtMissingRank(
            DealSnapshot beforeEcho,
            SeatId lead,
            SeatId partner,
            out int rank)
        {
            rank = 0;
            List<Card> leadHand = beforeEcho.Hands[(int)lead];
            List<Card> partnerHand = beforeEcho.Hands[(int)partner];
            for (int i = 0; i < leadHand.Count; i++)
            {
                int candidate = leadHand[i].Rank;
                if (HandHasRank(partnerHand, candidate)) continue;
                if (IndexOfRank(beforeEcho.Deck, candidate) < 0) continue;
                rank = candidate;
                return true;
            }

            return false;
        }

        private static bool TryFullyDealtMissingRank(DealSnapshot beforeEcho, out int rank)
        {
            rank = 0;
            List<Card> leadHand = beforeEcho.Hands[0];
            for (int i = 0; i < leadHand.Count; i++)
            {
                int candidate = leadHand[i].Rank;
                if (HandHasRank(beforeEcho.Hands[2], candidate)) continue;
                if (IndexOfRank(beforeEcho.Deck, candidate) >= 0) continue;
                rank = candidate;
                return true;
            }

            return false;
        }

        private static bool ContainsRank(List<Card> cards, int rank)
        {
            return IndexOfRank(cards, rank) >= 0;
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

        private static bool ContainsCard(List<Card> cards, Card card)
        {
            for (int i = 0; i < cards.Count; i++)
                if (SameCard(cards[i], card)) return true;
            return false;
        }

        private static bool HandHasRank(List<Card> hand, int rank)
        {
            for (int i = 0; i < hand.Count; i++)
                if (hand[i] != null && hand[i].Rank == rank) return true;
            return false;
        }

        private static int IndexOfRank(List<Card> deck, int rank)
        {
            for (int i = 0; i < deck.Count; i++)
                if (deck[i] != null && deck[i].Rank == rank) return i;
            return -1;
        }

        private static int PartnerCardToReplace(List<Card> hand, int rank)
        {
            for (int i = hand.Count - 1; i >= 0; i--)
            {
                if (hand[i] == null) continue;
                if (hand[i].Rank != rank) return i;
            }

            return -1;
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
