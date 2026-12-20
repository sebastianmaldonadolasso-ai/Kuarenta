using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Tortilla de Tiesto: caída del jugador arma el doble de la caída
    /// siguiente del compañero. El pasivo no expira mientras está equipado.
    /// </summary>
    public sealed class TortillaAmuletTests
    {
        [Test]
        public void PartnerCaida_AfterPlayerCaida_DealsDouble()
        {
            MatchSimulation sim = EquippedUs();
            PlayKnockdown(sim, SeatId.Player, TeamId.Us, Suit.C, 5, TeamId.Them);
            Assert.That(sim.Amulets.IsArmed(TeamId.Us), Is.True);

            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Partner, TeamId.Us, Suit.C, 6, TeamId.Them);
            Assert.AreEqual(hpBefore - CaptureRules.KnockdownDamage * 2, sim.State.GetHp(TeamId.Them));
            Assert.That(sim.Amulets.IsArmed(TeamId.Us), Is.False);
            Assert.That(sim.Amulets.IsPartnerCaidaDoubleEquipped(TeamId.Us), Is.True);
        }

        [Test]
        public void PartnerMiss_LosesDouble_UntilPlayerCaidaAgain()
        {
            MatchSimulation sim = EquippedUs();
            PlayKnockdown(sim, SeatId.Player, TeamId.Us, Suit.C, 5, TeamId.Them);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            PlayNonCapture(sim, SeatId.Partner, Suit.D, 3);
            Assert.That(sim.Amulets.IsArmed(TeamId.Us), Is.False);

            PlayNonCapture(sim, SeatId.RivalB, Suit.S, 4);
            PlayNonCapture(sim, SeatId.Player, Suit.H, 1);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 7);
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Partner, TeamId.Us, Suit.S, 6, TeamId.Them);
            Assert.AreEqual(hpBefore - CaptureRules.KnockdownDamage, sim.State.GetHp(TeamId.Them));

            PlayNonCapture(sim, SeatId.RivalB, Suit.D, 9);
            PlayKnockdown(sim, SeatId.Player, TeamId.Us, Suit.S, 5, TeamId.Them);
            PlayNonCapture(sim, SeatId.RivalA, Suit.C, 3);
            hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Partner, TeamId.Us, Suit.H, 6, TeamId.Them);
            Assert.AreEqual(hpBefore - CaptureRules.KnockdownDamage * 2, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void Unequip_RemovesArmedDouble()
        {
            MatchSimulation sim = EquippedUs();
            PlayKnockdown(sim, SeatId.Player, TeamId.Us, Suit.C, 5, TeamId.Them);
            sim.Amulets.SetPartnerCaidaDouble(TeamId.Us, false);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Partner, TeamId.Us, Suit.C, 6, TeamId.Them);
            Assert.AreEqual(hpBefore - CaptureRules.KnockdownDamage, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void RivalPartnerCaida_AfterRivalPlayerCaida_DealsDouble()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.Amulets.SetPartnerCaidaDouble(TeamId.Them, true);
            PlayNonCapture(sim, SeatId.Player, Suit.H, 1);
            PlayKnockdown(sim, SeatId.RivalA, TeamId.Them, Suit.C, 5, TeamId.Us);
            PlayNonCapture(sim, SeatId.Partner, Suit.D, 3);
            int hpBefore = sim.State.GetHp(TeamId.Us);
            PlayKnockdown(sim, SeatId.RivalB, TeamId.Them, Suit.S, 6, TeamId.Us);
            Assert.AreEqual(hpBefore - CaptureRules.KnockdownDamage * 2, sim.State.GetHp(TeamId.Us));
        }

        [Test]
        public void PlayerCaida_IsNotDoubled()
        {
            MatchSimulation sim = EquippedUs();
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Player, TeamId.Us, Suit.C, 5, TeamId.Them);
            Assert.AreEqual(hpBefore - CaptureRules.KnockdownDamage, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void SuperCaida_CountsAsCaida_AndPartnerSuperDoubles()
        {
            MatchSimulation sim = EquippedUs();
            PlayKnockdown(sim, SeatId.Player, TeamId.Us, Suit.C, 5, TeamId.Them, fromHold: true);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Partner, TeamId.Us, Suit.C, 6, TeamId.Them, fromHold: true);
            Assert.AreEqual(hpBefore - CaptureRules.SuperKnockdownDamage * 2, sim.State.GetHp(TeamId.Them));
        }

        private static MatchSimulation EquippedUs()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.Amulets.SetPartnerCaidaDouble(TeamId.Us, true);
            return sim;
        }

        private static void PlayKnockdown(
            MatchSimulation sim,
            SeatId seat,
            TeamId team,
            Suit suit,
            int rank,
            TeamId lastTeam,
            bool fromHold = false)
        {
            sim.State.CurrentSeat = seat;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.Table.Clear();
            Card last = new Card(Suit.D, rank);
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.S, 11));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = lastTeam;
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
