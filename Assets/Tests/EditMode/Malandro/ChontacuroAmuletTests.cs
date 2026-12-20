using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Chontacuro: recoger 3 cartas o más en una jugada cura 3,
    /// contando la carta jugada, la captura y el arrastre. Tope 40.
    /// </summary>
    public sealed class ChontacuroAmuletTests
    {
        [Test]
        public void SumOfThree_HealsThree()
        {
            MatchSimulation sim = EquippedUs(hp: 30);
            PlaySum(sim, SeatId.Player, Suit.C, 7, 3, 4);
            Assert.AreEqual(33, sim.State.GetHp(TeamId.Us));
        }

        [Test]
        public void EqualOfTwo_DoesNotHeal()
        {
            MatchSimulation sim = EquippedUs(hp: 30);
            PlayEqual(sim, SeatId.Player, Suit.C, 5);
            Assert.AreEqual(30, sim.State.GetHp(TeamId.Us));
        }

        [Test]
        public void ChainThatReachesThree_HealsThree()
        {
            MatchSimulation sim = EquippedUs(hp: 30);
            sim.State.CurrentSeat = SeatId.Player;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.Table.Clear();
            Card match = new Card(Suit.D, 5);
            sim.State.Table.Add(match);
            sim.State.Table.Add(new Card(Suit.H, 6));
            sim.State.Table.Add(new Card(Suit.S, 13));
            sim.State.LastUncapturedCard = new Card(Suit.S, 13);
            sim.State.LastUncapturedTeam = TeamId.Them;
            Card played = Give(sim, SeatId.Player, Suit.C, 5);
            sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));
            Assert.AreEqual(33, sim.State.GetHp(TeamId.Us));
            Assert.AreEqual(1, sim.State.Table.Count);
        }

        [Test]
        public void Heal_CapsAtForty()
        {
            MatchSimulation sim = EquippedUs(hp: 39);
            PlaySum(sim, SeatId.Player, Suit.C, 7, 3, 4);
            Assert.AreEqual(40, sim.State.GetHp(TeamId.Us));
        }

        [Test]
        public void FullHp_DoesNotChange()
        {
            MatchSimulation sim = EquippedUs(hp: 40);
            PlaySum(sim, SeatId.Player, Suit.C, 7, 3, 4);
            Assert.AreEqual(40, sim.State.GetHp(TeamId.Us));
        }

        [Test]
        public void Rival_HealsOnlyWhenEquipped()
        {
            MatchSimulation bare = FreshPlaySeat();
            bare.State.Hp[(int)TeamId.Them] = 30;
            PlayNonCapture(bare, SeatId.Player, Suit.H, 1);
            PlaySum(bare, SeatId.RivalA, Suit.C, 7, 3, 4);
            Assert.AreEqual(30, bare.State.GetHp(TeamId.Them));

            MatchSimulation equipped = FreshPlaySeat();
            equipped.Amulets.SetCaptureThreeHeal(TeamId.Them, true);
            equipped.State.Hp[(int)TeamId.Them] = 30;
            PlayNonCapture(equipped, SeatId.Player, Suit.H, 1);
            PlaySum(equipped, SeatId.RivalA, Suit.C, 7, 3, 4);
            Assert.AreEqual(33, equipped.State.GetHp(TeamId.Them));
        }

        private static MatchSimulation EquippedUs(int hp)
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.Amulets.SetCaptureThreeHeal(TeamId.Us, true);
            sim.State.Hp[(int)TeamId.Us] = hp;
            return sim;
        }

        private static void PlaySum(MatchSimulation sim, SeatId seat, Suit suit, int rank, int a, int b)
        {
            sim.State.CurrentSeat = seat;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.Table.Clear();
            sim.State.Table.Add(new Card(Suit.D, a));
            sim.State.Table.Add(new Card(Suit.H, b));
            sim.State.Table.Add(new Card(Suit.S, 13));
            sim.State.LastUncapturedCard = sim.State.Table[2];
            sim.State.LastUncapturedTeam = TeamId.Them;
            Card played = Give(sim, seat, suit, rank);
            sim.Apply(new PlayCardCommand(seat, played.Id));
        }

        private static void PlayEqual(MatchSimulation sim, SeatId seat, Suit suit, int rank)
        {
            sim.State.CurrentSeat = seat;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.Table.Clear();
            Card match = new Card(Suit.D, rank);
            sim.State.Table.Add(match);
            sim.State.Table.Add(new Card(Suit.S, 13));
            sim.State.LastUncapturedCard = sim.State.Table[1];
            sim.State.LastUncapturedTeam = TeamId.Them;
            Card played = Give(sim, seat, suit, rank);
            sim.Apply(new PlayCardCommand(seat, played.Id));
        }

        private static void PlayNonCapture(MatchSimulation sim, SeatId seat, Suit suit, int rank)
        {
            sim.State.CurrentSeat = seat;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.Table.Clear();
            sim.State.LastUncapturedCard = null;
            sim.State.LastUncapturedTeam = null;
            Card played = Give(sim, seat, suit, rank);
            sim.Apply(new PlayCardCommand(seat, played.Id));
        }

        private static MatchSimulation FreshPlaySeat()
        {
            MatchSimulation sim = new MatchSimulation(11);
            for (int i = 0; i < sim.State.Seats.Length; i++)
            {
                SeatState seat = sim.State.GetSeat(sim.State.Seats[i].Id);
                seat.Hand.Clear();
                seat.Hold = new HoldState();
            }

            Give(sim, SeatId.RivalA, Suit.S, 1);
            Give(sim, SeatId.Partner, Suit.H, 1);
            Give(sim, SeatId.RivalB, Suit.D, 1);
            Give(sim, SeatId.Player, Suit.H, 2);

            sim.State.Table.Clear();
            sim.State.LastUncapturedCard = null;
            sim.State.LastUncapturedTeam = null;
            sim.State.PendingPlayedCard = null;
            sim.State.PendingOptions.Clear();
            sim.State.CurrentSeat = SeatId.Player;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.MatchOver = false;
            sim.State.Result = MatchResult.None;
            sim.State.Hp[0] = 40;
            sim.State.Hp[1] = 40;
            return sim;
        }

        private static Card Give(MatchSimulation sim, SeatId seatId, Suit suit, int rank)
        {
            Card card = new Card(suit, rank);
            sim.State.GetSeat(seatId).Hand.Add(card);
            return card;
        }
    }
}
