using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Diablillo: caída o supercaída sobre un 7 suma 7, antes del arrastre
    /// y dentro del doble de Tortilla.
    /// </summary>
    public sealed class DiablilloAmuletTests
    {
        [Test]
        public void CaidaOnSeven_AddsSeven()
        {
            MatchSimulation sim = EquippedUs();
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Player, Suit.C, 7);
            Assert.AreEqual(hpBefore - (CaptureRules.KnockdownDamage + 7), sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void SuperCaidaOnSeven_AddsSeven()
        {
            MatchSimulation sim = EquippedUs();
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Player, Suit.C, 7, fromHold: true);
            Assert.AreEqual(hpBefore - (CaptureRules.SuperKnockdownDamage + 7), sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void CaidaOnOtherRank_DoesNotAddSeven()
        {
            MatchSimulation sim = EquippedUs();
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Player, Suit.C, 5);
            Assert.AreEqual(hpBefore - CaptureRules.KnockdownDamage, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void TortillaDouble_IncludesTheSeven()
        {
            MatchSimulation sim = EquippedUs();
            sim.Amulets.SetPartnerCaidaDouble(TeamId.Us, true);
            PlayKnockdown(sim, SeatId.Player, Suit.C, 5);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Partner, Suit.S, 7);
            Assert.AreEqual(hpBefore - ((CaptureRules.KnockdownDamage + 7) * 2), sim.State.GetHp(TeamId.Them));
        }

        private static MatchSimulation EquippedUs()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.Amulets.SetRankSevenKnockdownBonus(TeamId.Us, true);
            return sim;
        }

        private static void PlayKnockdown(
            MatchSimulation sim,
            SeatId seat,
            Suit suit,
            int rank,
            bool fromHold = false)
        {
            sim.State.CurrentSeat = seat;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.Table.Clear();
            Card last = new Card(Suit.D, rank);
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.S, 13));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Them;
            Card played = Give(sim, seat, suit, rank);
            if (fromHold)
            {
                played.InHold = true;
                played.HoldReady = true;
                SeatState st = sim.State.GetSeat(seat);
                st.Hold.Card = played;
                st.Hold.Used = true;
            }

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
