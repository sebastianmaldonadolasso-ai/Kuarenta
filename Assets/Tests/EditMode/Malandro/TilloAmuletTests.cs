using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Tillo de cerveza: caída o supercaída con 2, 4 o 6 usa ese rango
    /// como daño base. Arrastre, ítems y Tortilla siguen después.
    /// </summary>
    public sealed class TilloAmuletTests
    {
        [Test]
        public void Caida_Rank2_4_6_ReplacesBaseDamage()
        {
            AssertBase(2, 2);
            AssertBase(4, 4);
            AssertBase(6, 6);
        }

        [Test]
        public void SuperCaida_Rank2_4_6_ReplacesBaseDamage()
        {
            AssertBase(2, 2, fromHold: true);
            AssertBase(4, 4, fromHold: true);
            AssertBase(6, 6, fromHold: true);
        }

        [Test]
        public void OddAndFaceRanks_KeepNormalBaseDamage()
        {
            int[] ranks = { 1, 3, 5, 7, 11, 12, 13 };
            for (int i = 0; i < ranks.Length; i++)
            {
                AssertBase(ranks[i], CaptureRules.KnockdownDamage);
                AssertBase(ranks[i], CaptureRules.SuperKnockdownDamage, fromHold: true);
            }
        }

        [Test]
        public void Unequip_RestoresNormalBaseDamage()
        {
            MatchSimulation sim = EquippedUs();
            sim.Amulets.SetEvenCaidaRankBase(TeamId.Us, false);
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Player, Suit.C, 6);
            Assert.AreEqual(hpBefore - CaptureRules.KnockdownDamage, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void PartnerCaida_AlsoReplacesBaseDamage()
        {
            MatchSimulation sim = EquippedUs();
            PlayNonCapture(sim, SeatId.Player, Suit.H, 1);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Partner, Suit.C, 4);
            Assert.AreEqual(hpBefore - 4, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void RivalCaida_ReplacesBaseDamage_WhenEquippedOnThem()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.Amulets.SetEvenCaidaRankBase(TeamId.Them, true);
            PlayNonCapture(sim, SeatId.Player, Suit.H, 1);
            int hpBefore = sim.State.GetHp(TeamId.Us);
            PlayKnockdown(sim, SeatId.RivalA, Suit.C, 6, lastTeam: TeamId.Us);
            Assert.AreEqual(hpBefore - 6, sim.State.GetHp(TeamId.Us));
        }

        [Test]
        public void ChainBonus_AppliesAfterReplacedBase()
        {
            MatchSimulation sim = EquippedUs();
            sim.State.CurrentSeat = SeatId.Player;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.Table.Clear();
            Card last = new Card(Suit.D, 6);
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.S, 7));
            sim.State.Table.Add(new Card(Suit.H, 12));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Them;
            Card played = Give(sim, SeatId.Player, Suit.C, 6);
            int hpBefore = sim.State.GetHp(TeamId.Them);
            sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));
            Assert.AreEqual(hpBefore - 7, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void ItemBonusAndMultiplier_ApplyAfterReplacedBase()
        {
            MatchSimulation sim = EquippedUs();
            Assert.That(UseCaidaBonus(sim, extraDamage: 3, multiplier: 0), Is.True);
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Player, Suit.C, 6);
            Assert.AreEqual(hpBefore - 9, sim.State.GetHp(TeamId.Them));

            MatchSimulation doubled = EquippedUs();
            Assert.That(UseCaidaBonus(doubled, extraDamage: 0, multiplier: 2), Is.True);
            hpBefore = doubled.State.GetHp(TeamId.Them);
            PlayKnockdown(doubled, SeatId.Player, Suit.C, 4);
            Assert.AreEqual(hpBefore - 8, doubled.State.GetHp(TeamId.Them));
        }

        [Test]
        public void TortillaDouble_AppliesAfterReplacedBase()
        {
            MatchSimulation sim = EquippedUs();
            sim.Amulets.SetPartnerCaidaDouble(TeamId.Us, true);
            PlayKnockdown(sim, SeatId.Player, Suit.C, 5);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Partner, Suit.S, 6);
            Assert.AreEqual(hpBefore - 12, sim.State.GetHp(TeamId.Them));
        }

        private static void AssertBase(int rank, int expectedDamage, bool fromHold = false)
        {
            MatchSimulation sim = EquippedUs();
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Player, Suit.C, rank, fromHold: fromHold);
            Assert.AreEqual(
                hpBefore - expectedDamage,
                sim.State.GetHp(TeamId.Them),
                "rank " + rank + (fromHold ? " super" : " caída"));
        }

        private static MatchSimulation EquippedUs()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.Amulets.SetEvenCaidaRankBase(TeamId.Us, true);
            return sim;
        }

        private static bool UseCaidaBonus(MatchSimulation sim, int extraDamage, int multiplier)
        {
            sim.Apply(new UseItemCommand(
                TeamId.Us, 0, ItemEffectKind.CaidaBonus,
                2, extraDamage, true, ItemCooldownKind.PorTurno, 1, multiplier));
            return sim.Items.IsEffectActive(TeamId.Us, 0);
        }

        private static void PlayKnockdown(
            MatchSimulation sim,
            SeatId seat,
            Suit suit,
            int rank,
            TeamId lastTeam = TeamId.Them,
            bool fromHold = false)
        {
            sim.State.CurrentSeat = seat;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.Table.Clear();
            Card last = new Card(Suit.D, rank);
            sim.State.Table.Add(last);
            // Carta suelta distinta del rango jugado y de su siguiente, para
            // no abrir otra captura, encadenar ni limpiar.
            sim.State.Table.Add(new Card(Suit.S, LeftoverRank(rank)));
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

        private static int LeftoverRank(int rank)
        {
            int next = 0;
            for (int i = 0; i < CaptureRules.Sequence.Length - 1; i++)
            {
                if (CaptureRules.Sequence[i] != rank) continue;
                next = CaptureRules.Sequence[i + 1];
                break;
            }

            for (int i = 0; i < CaptureRules.Sequence.Length; i++)
            {
                int candidate = CaptureRules.Sequence[i];
                if (candidate != rank && candidate != next) return candidate;
            }

            return 1;
        }

        private static Card Give(MatchSimulation sim, SeatId seatId, Suit suit, int rank)
        {
            Card card = new Card(suit, rank);
            sim.State.GetSeat(seatId).Hand.Add(card);
            return card;
        }
    }
}
