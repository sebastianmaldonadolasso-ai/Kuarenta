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
                DealSnapshot plain = UnbiasedDeal(seed);
                int rank;
                if (!TryAvailableMissingRank(plain, SeatId.Player, SeatId.Partner, out rank))
                    continue;

                MatchSimulation sim = Started(seed, chance: 1);
                Assert.AreEqual(5, sim.State.GetSeat(SeatId.Partner).Hand.Count);
                Assert.That(
                    HandHasRank(sim.State.GetSeat(SeatId.Partner).Hand, rank)
                    || PartnerGainedLeadRankFromLeftover(sim, plain),
                    Is.True,
                    "El compañero tiene que recibir un valor disponible del reparto.");
                AssertOtherSeatsUnchanged(sim, plain, SeatId.Partner);
                found = PartnerGainedLeadRankFromLeftover(sim, plain);
            }

            Assert.That(found, Is.True, "Hace falta una semilla con valor disponible en el mazo.");
        }

        [Test]
        public void RankAlreadyInAnotherHand_IsNotTaken()
        {
            bool found = false;
            for (int seed = 1; seed <= 120 && !found; seed++)
            {
                DealSnapshot plain = UnbiasedDeal(seed);
                int rank;
                if (!TryFullyDealtMissingRank(plain, SeatId.Player, SeatId.Partner, out rank))
                    continue;

                MatchSimulation sim = Started(seed, chance: 1);
                Assert.That(
                    HandHasRank(sim.State.GetSeat(SeatId.Partner).Hand, rank),
                    Is.False,
                    "No se le quita a otro asiento un valor que ya no está en el mazo.");
                AssertOtherSeatsUnchanged(sim, plain, SeatId.Partner);
                Assert.AreEqual(5, sim.State.GetSeat(SeatId.Partner).Hand.Count);
                found = true;
            }

            Assert.That(found, Is.True, "Hace falta una semilla donde el valor ya esté repartido.");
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

            DealSnapshot secondPlain = SequentialDeal(leftover);
            Assert.AreEqual(0, sim.State.Deck.Count, "La segunda mano reparte las últimas 20 cartas.");
            AssertHands(sim, secondPlain);
            Assert.AreEqual(5, sim.State.GetSeat(SeatId.Partner).Hand.Count);

            int round = sim.State.RoundNumber;
            PlayUntilNextRound(sim, round);
            Assert.AreEqual(round + 1, sim.State.RoundNumber);
            Assert.AreEqual(0, sim.State.HandIndex);

            DealSnapshot nextRoundPlain = NextRoundDealWithoutEcho(seed, chance: 1);
            Assert.That(
                SameHand(sim.State.GetSeat(SeatId.Player).Hand, nextRoundPlain.Hands[0]),
                Is.True,
                "La segunda mano también tira: si no, el reparto de la ronda siguiente no coincide.");

            bool changed = false;
            for (int s = 1; s <= 40 && !changed; s++)
            {
                MatchSimulation later = Started(s, chance: 1);
                PlayUntilNextDeal(later);
                PlayUntilNextRound(later, later.State.RoundNumber);
                DealSnapshot plain = NextRoundDealWithoutEcho(s, chance: 1);
                Assert.That(
                    SameHand(later.State.GetSeat(SeatId.Player).Hand, plain.Hands[0]),
                    Is.True,
                    "La mano del jugador de la ronda siguiente sigue el mismo azar.");
                changed = PartnerGainedLeadRankFromLeftover(later, plain);
                Assert.AreEqual(5, later.State.GetSeat(SeatId.Partner).Hand.Count);
            }

            Assert.That(changed, Is.True, "Una mano posterior vuelve a tirar y puede darle el valor al compañero.");
        }

        [Test]
        public void TazoLeadHand_StaysAfterCachito()
        {
            const int seed = 23;
            MatchSimulation tazoOnly = new MatchSimulation(seed, false);
            tazoOnly.Amulets.SetFirstHandRankBias(TeamId.Us, true);
            tazoOnly.StartNewMatch();

            MatchSimulation both = new MatchSimulation(seed, false);
            both.Amulets.SetFirstHandRankBias(TeamId.Us, true);
            both.Amulets.SetPartnerRankEcho(TeamId.Us, true);
            both.Amulets.SetPartnerRankEchoChance(1);
            both.StartNewMatch();

            Assert.That(
                SameHand(tazoOnly.State.GetSeat(SeatId.Player).Hand, both.State.GetSeat(SeatId.Player).Hand),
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

        private static void PlayUntilNextRound(MatchSimulation sim, int round)
        {
            int guard = 0;
            while (sim.State.RoundNumber == round && !sim.State.MatchOver && guard < 80)
            {
                guard++;
                if (sim.State.Phase == MatchPhase.AwaitingCaptureChoice)
                {
                    sim.Apply(new ChooseCaptureCommand(0));
                    continue;
                }

                SeatState seat = sim.State.GetSeat(sim.State.CurrentSeat);
                if (seat.Hand.Count == 0)
                {
                    sim.Apply(new PlayCardCommand(seat.Id, Guid.Empty));
                    continue;
                }

                sim.Apply(new PlayCardCommand(seat.Id, seat.Hand[0].Id));
            }

            Assert.That(sim.State.MatchOver, Is.False);
            Assert.That(guard, Is.LessThan(80));
            Assert.AreEqual(round + 1, sim.State.RoundNumber);
        }

        /// <summary>
        /// Reparto de la ronda siguiente sin el eco, después de consumir las
        /// tiradas de las dos manos de la ronda anterior.
        /// </summary>
        private static DealSnapshot NextRoundDealWithoutEcho(int seed, double chance)
        {
            Random random = new Random(seed);
            List<Card> deck = FreshDeck();
            Shuffle(deck, random);
            DealSnapshot first = DealFrom(deck, random, tazo: false, echo: true, chance);
            DealFrom(Copy(first.Deck), random, tazo: false, echo: true, chance);

            deck = FreshDeck();
            Shuffle(deck, random);
            return DealFrom(deck, random, tazo: false, echo: false, chance: 0);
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

            for (int card = 0; card < 5; card++)
            {
                for (int seat = 0; seat < 4; seat++)
                {
                    int index = 0;
                    bool bias = tazo && MatchAmuletRuntime.IsPlayerSeat(teams[seat], seats[seat]);
                    if (bias)
                        index = MatchAmuletRuntime.PickFirstHandRankIndex(deck, hands[seat], random);
                    hands[seat].Add(deck[index]);
                    deck.RemoveAt(index);
                }
            }

            if (echo)
                ApplyEcho(hands, deck, TeamId.Us, chance, random);

            return new DealSnapshot { Hands = hands, Deck = deck };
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
                int giveBack = PartnerCardToReplace(hands[partner], rank);
                if (giveBack < 0) continue;
                Card incoming = deck[deckIndex];
                deck[deckIndex] = hands[partner][giveBack];
                hands[partner][giveBack] = incoming;
            }
        }

        private static bool TryAvailableMissingRank(
            DealSnapshot plain,
            SeatId lead,
            SeatId partner,
            out int rank)
        {
            rank = 0;
            List<Card> leadHand = plain.Hands[(int)lead];
            List<Card> partnerHand = plain.Hands[(int)partner];
            for (int i = 0; i < leadHand.Count; i++)
            {
                int candidate = leadHand[i].Rank;
                if (HandHasRank(partnerHand, candidate)) continue;
                if (IndexOfRank(plain.Deck, candidate) < 0) continue;
                rank = candidate;
                return true;
            }

            return false;
        }

        private static bool TryFullyDealtMissingRank(
            DealSnapshot plain,
            SeatId lead,
            SeatId partner,
            out int rank)
        {
            rank = 0;
            List<Card> leadHand = plain.Hands[(int)lead];
            List<Card> partnerHand = plain.Hands[(int)partner];
            for (int i = 0; i < leadHand.Count; i++)
            {
                int candidate = leadHand[i].Rank;
                if (HandHasRank(partnerHand, candidate)) continue;
                if (IndexOfRank(plain.Deck, candidate) >= 0) continue;
                rank = candidate;
                return true;
            }

            return false;
        }

        private static bool PartnerGainedLeadRankFromLeftover(MatchSimulation sim, DealSnapshot plain)
        {
            List<Card> partner = sim.State.GetSeat(SeatId.Partner).Hand;
            List<Card> lead = sim.State.GetSeat(SeatId.Player).Hand;
            for (int i = 0; i < partner.Count; i++)
            {
                Card card = partner[i];
                if (ContainsCard(plain.Hands[2], card)) continue;
                if (!ContainsCard(plain.Deck, card)) return false;
                if (!HandHasRank(lead, card.Rank)) return false;
                return true;
            }

            return false;
        }

        private static void AssertOtherSeatsUnchanged(
            MatchSimulation sim,
            DealSnapshot plain,
            SeatId changedSeat)
        {
            SeatId[] seats = { SeatId.Player, SeatId.RivalA, SeatId.Partner, SeatId.RivalB };
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] == changedSeat) continue;
                Assert.That(
                    SameHand(sim.State.GetSeat(seats[i]).Hand, plain.Hands[i]),
                    Is.True,
                    seats[i] + " no puede perder una carta ya repartida.");
            }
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
