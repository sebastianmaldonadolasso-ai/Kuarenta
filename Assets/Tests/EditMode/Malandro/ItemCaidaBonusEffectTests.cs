using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Efecto reusable CaidaBonus: X/Y de la ficha, caída jugador/compañero,
    /// sin bonus fuera de ventana; cooldown desde el uso, en paralelo con el efecto.
    /// </summary>
    public sealed class ItemCaidaBonusEffectTests
    {
        [Test]
        public void ResetTeamSlots_ClearsUsCooldownAndLeavesThem()
        {
            var items = new MatchItemRuntime();
            Assert.That(
                items.TryUse(
                    TeamId.Us, 0, ItemEffectKind.None, 0, 0,
                    true, ItemCooldownKind.PorPartida, 1, SeatId.Player),
                Is.True);
            Assert.That(
                items.TryUse(
                    TeamId.Them, 0, ItemEffectKind.None, 0, 0,
                    true, ItemCooldownKind.PorPartida, 1, SeatId.RivalA),
                Is.True);
            Assert.That(items.IsAvailable(TeamId.Us, 0), Is.False);
            Assert.That(items.IsAvailable(TeamId.Them, 0), Is.False);

            items.ResetTeamSlots(TeamId.Us);
            Assert.That(items.IsAvailable(TeamId.Us, 0), Is.True);
            Assert.That(items.IsAvailable(TeamId.Them, 0), Is.False);
        }

        [Test]
        public void PlayerCaida_DuringWindow_AddsExtraDamage()
        {
            MatchSimulation sim = FreshPlaySeat();
            Assert.That(UseCaidaBonus(sim, TeamId.Us, 0, durationTurns: 2, extraDamage: 3), Is.True);

            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayPlayerKnockdown(sim);
            Assert.AreEqual(
                hpBefore - CaptureRules.KnockdownDamage - 3,
                sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void PartnerCaida_DuringWindow_AddsExtraDamage()
        {
            // X=1 de trompo: el compañero juega después del jugador y sigue en ventana.
            MatchSimulation sim = FreshPlaySeat();
            Assert.That(UseCaidaBonus(sim, TeamId.Us, 0, durationTurns: 1, extraDamage: 1), Is.True);

            PlayNonCapture(sim, SeatId.Player, Suit.S, 1);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.True);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.True);

            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Partner, TeamId.Us, Suit.C, 5, lastTeam: TeamId.Them);
            Assert.AreEqual(
                hpBefore - CaptureRules.KnockdownDamage - 1,
                sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void Caida_AfterWindow_NoExtraDamage()
        {
            MatchSimulation sim = FreshPlaySeat();
            Assert.That(UseCaidaBonus(sim, TeamId.Us, 0, durationTurns: 1, extraDamage: 5), Is.True);

            // X=1 cubre el ciclo hasta que el jugador vuelve a empezar turno.
            PlayNonCapture(sim, SeatId.Player, Suit.S, 1);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.True);

            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            PlayNonCapture(sim, SeatId.Partner, Suit.D, 3);
            PlayNonCapture(sim, SeatId.RivalB, Suit.S, 4);
            Assert.AreEqual(SeatId.Player, sim.State.CurrentSeat);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.False);

            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayPlayerKnockdown(sim);
            Assert.AreEqual(
                hpBefore - CaptureRules.KnockdownDamage,
                sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void RivalCaida_DoesNotGetPlayerItemBonus()
        {
            MatchSimulation sim = FreshPlaySeat();
            Assert.That(UseCaidaBonus(sim, TeamId.Us, 0, durationTurns: 4, extraDamage: 7), Is.True);

            PlayNonCapture(sim, SeatId.Player, Suit.S, 1);

            int hpBefore = sim.State.GetHp(TeamId.Us);
            PlayKnockdown(sim, SeatId.RivalA, TeamId.Them, Suit.C, 5, lastTeam: TeamId.Us);
            Assert.AreEqual(
                hpBefore - CaptureRules.KnockdownDamage,
                sim.State.GetHp(TeamId.Us));
        }

        [Test]
        public void Cooldown_RunsAlongsideTheEffect()
        {
            MatchSimulation sim = FreshPlaySeat();
            Assert.That(
                UseCaidaBonus(
                    sim, TeamId.Us, 0,
                    durationTurns: 2,
                    extraDamage: 3,
                    hasCooldown: true,
                    kind: ItemCooldownKind.PorTurno,
                    count: 2),
                Is.True);

            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.True);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
            Assert.That(sim.Items.GetCooldownRemaining(TeamId.Us, 0), Is.EqualTo(2));

            PlayNonCapture(sim, SeatId.Player, Suit.S, 1);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.True);
            Assert.That(sim.Items.GetCooldownRemaining(TeamId.Us, 0), Is.EqualTo(2));

            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            PlayNonCapture(sim, SeatId.Partner, Suit.D, 3);
            PlayNonCapture(sim, SeatId.RivalB, Suit.S, 4);
            // X=2 y cooldown 2: al volver el turno del jugador queda 1 de cada uno.
            Assert.AreEqual(SeatId.Player, sim.State.CurrentSeat);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.True);
            Assert.That(sim.Items.GetCooldownRemaining(TeamId.Us, 0), Is.EqualTo(1));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);

            PlayNonCapture(sim, SeatId.Player, Suit.S, 5);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 6);
            PlayNonCapture(sim, SeatId.Partner, Suit.D, 7);
            PlayNonCapture(sim, SeatId.RivalB, Suit.S, 8);
            // Efecto y cooldown terminan juntos.
            Assert.AreEqual(SeatId.Player, sim.State.CurrentSeat);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.False);
            Assert.That(sim.Items.GetCooldownRemaining(TeamId.Us, 0), Is.EqualTo(0));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void PorTurno_CountOne_IsReadyOnTheNextOwnerTurn()
        {
            MatchSimulation sim = FreshPlaySeat();
            Assert.That(
                UseCaidaBonus(
                    sim, TeamId.Us, 0, 1, 1, true, ItemCooldownKind.PorTurno, 1),
                Is.True);

            PlayNonCapture(sim, SeatId.Player, Suit.S, 1);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            PlayNonCapture(sim, SeatId.Partner, Suit.D, 3);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);

            PlayNonCapture(sim, SeatId.RivalB, Suit.S, 4);
            Assert.AreEqual(SeatId.Player, sim.State.CurrentSeat);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
            Assert.That(
                UseCaidaBonus(
                    sim, TeamId.Us, 0, 1, 1, true, ItemCooldownKind.PorTurno, 1),
                Is.True);
        }

        [Test]
        public void PorTurno_CountTwo_WaitsTwoOwnerTurnsFromUse()
        {
            MatchSimulation sim = FreshPlaySeat();
            Assert.That(
                UseCaidaBonus(
                    sim, TeamId.Us, 0, 1, 1, true, ItemCooldownKind.PorTurno, 2),
                Is.True);
            Assert.That(sim.Items.GetCooldownRemaining(TeamId.Us, 0), Is.EqualTo(2));

            PlayNonCapture(sim, SeatId.Player, Suit.S, 1);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            PlayNonCapture(sim, SeatId.Partner, Suit.D, 3);
            PlayNonCapture(sim, SeatId.RivalB, Suit.S, 4);
            // Vuelve su turno: termina X=1 y ya pasó 1 de los 2 turnos de espera.
            Assert.AreEqual(SeatId.Player, sim.State.CurrentSeat);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.False);
            Assert.That(sim.Items.GetCooldownRemaining(TeamId.Us, 0), Is.EqualTo(1));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);

            PlayNonCapture(sim, SeatId.Player, Suit.S, 5);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 6);
            PlayNonCapture(sim, SeatId.Partner, Suit.D, 7);
            PlayNonCapture(sim, SeatId.RivalB, Suit.S, 8);
            Assert.AreEqual(SeatId.Player, sim.State.CurrentSeat);
            Assert.That(sim.Items.GetCooldownRemaining(TeamId.Us, 0), Is.EqualTo(0));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void DealStartingOnPlayerTurn_TicksPorTurnoWait()
        {
            MatchSimulation sim = new MatchSimulation(11);
            for (int i = 0; i < sim.State.Seats.Length; i++)
            {
                SeatState seat = sim.State.GetSeat(sim.State.Seats[i].Id);
                while (seat.Hand.Count > 1)
                    seat.Hand.RemoveAt(seat.Hand.Count - 1);
            }

            Assert.That(
                UseCaidaBonus(
                    sim, TeamId.Us, 0, 1, 1, true, ItemCooldownKind.PorTurno, 2),
                Is.True);

            PlayCurrentFirstCard(sim);
            PlayCurrentFirstCard(sim);
            PlayCurrentFirstCard(sim);
            PlayCurrentFirstCard(sim);

            Assert.That(sim.State.HandIndex, Is.EqualTo(1));
            Assert.AreEqual(SeatId.Player, sim.State.CurrentSeat);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.False);
            Assert.That(sim.Items.GetCooldownRemaining(TeamId.Us, 0), Is.EqualTo(1));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
        }

        [Test]
        public void PorMano_UsedOnTheLastCardOfTheHand_IsReadyOnTheNextHand()
        {
            MatchSimulation sim = new MatchSimulation(11);
            for (int i = 0; i < sim.State.Seats.Length; i++)
            {
                SeatState seat = sim.State.GetSeat(sim.State.Seats[i].Id);
                while (seat.Hand.Count > 1)
                    seat.Hand.RemoveAt(seat.Hand.Count - 1);
            }

            Assert.That(
                UseCaidaBonus(
                    sim, TeamId.Us, 0, 1, 1, true, ItemCooldownKind.PorMano, 1),
                Is.True);

            PlayCurrentFirstCard(sim);
            PlayCurrentFirstCard(sim);
            PlayCurrentFirstCard(sim);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.True);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
            PlayCurrentFirstCard(sim);

            Assert.That(sim.State.HandIndex, Is.EqualTo(1));
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void PorTurno_CountTwo_CanActivateAgainAfterWaiting()
        {
            MatchSimulation sim = FreshPlaySeat();
            Assert.That(
                UseCaidaBonus(
                    sim, TeamId.Us, 0, 1, 1, true, ItemCooldownKind.PorTurno, 2),
                Is.True);
            PlayNonCapture(sim, SeatId.Player, Suit.S, 1);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            PlayNonCapture(sim, SeatId.Partner, Suit.D, 3);
            PlayNonCapture(sim, SeatId.RivalB, Suit.S, 4);
            PlayNonCapture(sim, SeatId.Player, Suit.S, 5);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 6);
            PlayNonCapture(sim, SeatId.Partner, Suit.D, 7);
            PlayNonCapture(sim, SeatId.RivalB, Suit.S, 8);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.True);

            Assert.That(
                UseCaidaBonus(
                    sim, TeamId.Us, 0, 1, 1, true, ItemCooldownKind.PorTurno, 2),
                Is.True);
        }

        [Test]
        public void SecondConfig_DifferentXY_UsesThoseValues()
        {
            MatchSimulation simA = FreshPlaySeat();
            Assert.That(UseCaidaBonus(simA, TeamId.Us, 0, durationTurns: 1, extraDamage: 2), Is.True);
            int hpA = simA.State.GetHp(TeamId.Them);
            PlayPlayerKnockdown(simA);
            Assert.AreEqual(hpA - CaptureRules.KnockdownDamage - 2, simA.State.GetHp(TeamId.Them));

            MatchSimulation simB = FreshPlaySeat();
            Assert.That(UseCaidaBonus(simB, TeamId.Us, 0, durationTurns: 1, extraDamage: 9), Is.True);
            int hpB = simB.State.GetHp(TeamId.Them);
            PlayPlayerKnockdown(simB);
            Assert.AreEqual(hpB - CaptureRules.KnockdownDamage - 9, simB.State.GetHp(TeamId.Them));
        }

        [Test]
        public void SecondUse_WhileEffectActive_Fails()
        {
            MatchSimulation sim = FreshPlaySeat();
            Assert.That(UseCaidaBonus(sim, TeamId.Us, 0, 2, 3), Is.True);
            Assert.That(UseCaidaBonus(sim, TeamId.Us, 0, 2, 3), Is.False);
        }

        [Test]
        public void MultiplierTwo_DoublesCaidaAfterFlatBonus()
        {
            MatchSimulation sim = FreshPlaySeat();
            Assert.That(UseCaidaBonus(sim, TeamId.Us, 0, durationTurns: 1, extraDamage: 1), Is.True);
            Assert.That(
                UseCaidaBonus(sim, TeamId.Us, 1, durationTurns: 1, extraDamage: 0, multiplier: 2),
                Is.True);

            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayPlayerKnockdown(sim);
            int expected = (CaptureRules.KnockdownDamage + 1) * 2;
            Assert.AreEqual(hpBefore - expected, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void Multiplier_ActivationOrder_DoesNotChangeDamage()
        {
            MatchSimulation simA = FreshPlaySeat();
            Assert.That(UseCaidaBonus(simA, TeamId.Us, 1, 1, 0, multiplier: 2), Is.True);
            Assert.That(UseCaidaBonus(simA, TeamId.Us, 0, 1, 1), Is.True);
            int hpA = simA.State.GetHp(TeamId.Them);
            PlayPlayerKnockdown(simA);

            MatchSimulation simB = FreshPlaySeat();
            Assert.That(UseCaidaBonus(simB, TeamId.Us, 0, 1, 1), Is.True);
            Assert.That(UseCaidaBonus(simB, TeamId.Us, 1, 1, 0, multiplier: 2), Is.True);
            int hpB = simB.State.GetHp(TeamId.Them);
            PlayPlayerKnockdown(simB);

            Assert.AreEqual(simA.State.GetHp(TeamId.Them), simB.State.GetHp(TeamId.Them));
            Assert.AreEqual(
                hpA - (CaptureRules.KnockdownDamage + 1) * 2,
                simA.State.GetHp(TeamId.Them));
            Assert.AreEqual(hpA, hpB);
        }

        [Test]
        public void PartnerCaida_DuringWindow_GetsMultiplier()
        {
            MatchSimulation sim = FreshPlaySeat();
            Assert.That(
                UseCaidaBonus(sim, TeamId.Us, 0, durationTurns: 1, extraDamage: 0, multiplier: 2),
                Is.True);

            PlayNonCapture(sim, SeatId.Player, Suit.S, 1);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.True);

            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayKnockdown(sim, SeatId.Partner, TeamId.Us, Suit.C, 5, lastTeam: TeamId.Them);
            Assert.AreEqual(
                hpBefore - CaptureRules.KnockdownDamage * 2,
                sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void TwoActiveMultipliers_MultiplyInSequenceAfterFlats()
        {
            MatchSimulation sim = FreshPlaySeat();
            Assert.That(
                UseCaidaBonus(sim, TeamId.Us, 0, 1, 1, multiplier: 2),
                Is.True);
            Assert.That(
                UseCaidaBonus(sim, TeamId.Us, 1, 1, 0, multiplier: 3),
                Is.True);
            int hpBefore = sim.State.GetHp(TeamId.Them);
            PlayPlayerKnockdown(sim);
            int expected = (CaptureRules.KnockdownDamage + 1) * 2 * 3;
            Assert.AreEqual(hpBefore - expected, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void MultiplierOneOrZero_LeavesCaidaUnchanged()
        {
            MatchSimulation simZero = FreshPlaySeat();
            Assert.That(
                UseCaidaBonus(simZero, TeamId.Us, 0, 1, 0, multiplier: 0),
                Is.True);
            int hpZero = simZero.State.GetHp(TeamId.Them);
            PlayPlayerKnockdown(simZero);
            Assert.AreEqual(hpZero - CaptureRules.KnockdownDamage, simZero.State.GetHp(TeamId.Them));

            MatchSimulation simOne = FreshPlaySeat();
            Assert.That(
                UseCaidaBonus(simOne, TeamId.Us, 0, 1, 0, multiplier: 1),
                Is.True);
            int hpOne = simOne.State.GetHp(TeamId.Them);
            PlayPlayerKnockdown(simOne);
            Assert.AreEqual(hpOne - CaptureRules.KnockdownDamage, simOne.State.GetHp(TeamId.Them));
        }

        [Test]
        public void MultiplierCooldown_RunsFromUse()
        {
            MatchSimulation sim = FreshPlaySeat();
            Assert.That(
                UseCaidaBonus(
                    sim, TeamId.Us, 0, 1, 0, true, ItemCooldownKind.PorTurno, 2, multiplier: 2),
                Is.True);

            PlayNonCapture(sim, SeatId.Player, Suit.S, 1);
            PlayNonCapture(sim, SeatId.RivalA, Suit.H, 2);
            PlayNonCapture(sim, SeatId.Partner, Suit.D, 3);
            PlayNonCapture(sim, SeatId.RivalB, Suit.S, 4);
            Assert.AreEqual(SeatId.Player, sim.State.CurrentSeat);
            Assert.That(sim.Items.IsEffectActive(TeamId.Us, 0), Is.False);
            Assert.That(sim.Items.GetCooldownRemaining(TeamId.Us, 0), Is.EqualTo(1));
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
        }

        private static bool UseCaidaBonus(
            MatchSimulation sim,
            TeamId team,
            int slot,
            int durationTurns,
            int extraDamage,
            bool hasCooldown = true,
            ItemCooldownKind kind = ItemCooldownKind.PorTurno,
            int count = 1,
            int multiplier = 0)
        {
            List<MatchEvent> events = sim.Apply(
                new UseItemCommand(
                    team, slot, ItemEffectKind.CaidaBonus,
                    durationTurns, extraDamage,
                    hasCooldown, kind, count, multiplier));
            if (events == null) return false;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] != null && events[i].Kind == "IllegalCommand")
                    return false;
            }

            return sim.Items.IsEffectActive(team, slot);
        }

        private static void PlayPlayerKnockdown(MatchSimulation sim)
        {
            PlayKnockdown(sim, SeatId.Player, TeamId.Us, Suit.C, 5, lastTeam: TeamId.Them);
        }

        private static void PlayKnockdown(
            MatchSimulation sim,
            SeatId seat,
            TeamId team,
            Suit suit,
            int rank,
            TeamId lastTeam)
        {
            sim.State.CurrentSeat = seat;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            Card last = new Card(Suit.D, rank);
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.S, 13));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = lastTeam;
            Card played = Give(sim, seat, suit, rank);
            sim.Apply(new PlayCardCommand(seat, played.Id));
        }

        private static void PlayNonCapture(MatchSimulation sim, SeatId seat, Suit suit, int rank)
        {
            sim.State.CurrentSeat = seat;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.LastUncapturedCard = null;
            sim.State.LastUncapturedTeam = null;
            Card played = Give(sim, seat, suit, rank);
            sim.Apply(new PlayCardCommand(seat, played.Id));
        }

        private static void PlayCurrentFirstCard(MatchSimulation sim)
        {
            if (sim.State.Phase == MatchPhase.AwaitingCaptureChoice)
            {
                sim.Apply(new ChooseCaptureCommand(0));
                return;
            }

            SeatId seat = sim.State.CurrentSeat;
            SeatState st = sim.State.GetSeat(seat);
            sim.Apply(new PlayCardCommand(seat, st.Hand[0].Id, 0));
            if (sim.State.Phase == MatchPhase.AwaitingCaptureChoice)
                sim.Apply(new ChooseCaptureCommand(0));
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

            Give(sim, SeatId.RivalA, Suit.S, 12);
            Give(sim, SeatId.Partner, Suit.H, 12);
            Give(sim, SeatId.RivalB, Suit.D, 12);
            Give(sim, SeatId.Player, Suit.H, 11);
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
