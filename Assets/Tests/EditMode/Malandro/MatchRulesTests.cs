using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class MatchRulesTests
    {
        [Test]
        public void Deck_Has40Cards_WithoutEightNineTen()
        {
            MatchSimulation sim = new MatchSimulation(7);
            Assert.AreEqual(20, sim.State.Deck.Count);
            int total = sim.State.Deck.Count;
            for (int i = 0; i < sim.State.Seats.Length; i++)
                total += sim.State.Seats[i].Hand.Count;
            Assert.AreEqual(40, total);

            List<Card> all = new List<Card>(sim.State.Deck);
            for (int i = 0; i < sim.State.Seats.Length; i++)
                all.AddRange(sim.State.Seats[i].Hand);
            for (int i = 0; i < all.Count; i++)
            {
                Assert.That(all[i].Rank, Is.Not.EqualTo(8));
                Assert.That(all[i].Rank, Is.Not.EqualTo(9));
                Assert.That(all[i].Rank, Is.Not.EqualTo(10));
            }
        }

        [Test]
        public void Deal_GivesFiveCardsEach()
        {
            MatchSimulation sim = new MatchSimulation(3);
            for (int i = 0; i < 4; i++)
                Assert.AreEqual(5, sim.State.Seats[i].Hand.Count);
            Assert.AreEqual(20, sim.State.Deck.Count);
        }

        [Test]
        public void NoCapture_LeavesCardOnTable()
        {
            MatchSimulation sim = FreshPlaySeat();
            Card played = Give(sim, SeatId.Player, Suit.S, 3);
            sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));
            Assert.AreEqual(1, sim.State.Table.Count);
            Assert.AreSame(played, sim.State.LastUncapturedCard);
            Assert.AreEqual(TeamId.Us, sim.State.LastUncapturedTeam);
        }

        [Test]
        public void EqualCapture_WithoutKnockdown_Sweeps()
        {
            MatchSimulation sim = FreshPlaySeat();
            Card onTable = new Card(Suit.S, 3);
            sim.State.Table.Add(onTable);
            Card played = Give(sim, SeatId.Player, Suit.H, 3);
            sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));
            Assert.AreEqual(0, sim.State.Table.Count);
            Assert.AreEqual(2, sim.State.GetCarton(TeamId.Us).Count);
            Assert.AreEqual(38, sim.State.GetHp(TeamId.Them));
            Assert.IsNull(sim.State.LastUncapturedCard);
        }

        [Test]
        public void Limpia_ByEqualCapture_DealsTwoToRival_AndKeepsOwnHp()
        {
            // Limpia por cartón (igual/suma sin caída): mesa vacía → −2 al rival, HUD 40 propio intacto.
            MatchSimulation sim = FreshPlaySeat();
            sim.State.Table.Add(new Card(Suit.S, 6));
            Card played = Give(sim, SeatId.Player, Suit.H, 6);
            List<MatchEvent> events = sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));

            Assert.AreEqual(0, sim.State.Table.Count);
            Assert.AreEqual(40 - CaptureRules.LimpiaDamage, sim.State.GetHp(TeamId.Them));
            Assert.AreEqual(40, sim.State.GetHp(TeamId.Us));
            Assert.That(HasEvent(events, "DamageDealt", "limpia"), Is.True);
            Assert.That(HasEvent(events, "HpChanged", "Rivales"), Is.True);
        }

        [Test]
        public void Limpia_ByKnockdown_StacksWithCaidaDamage()
        {
            // Limpia por caída: caída 2 + limpia 2 = −4 al rival (paridad GM limpia_danio + caida_danio).
            MatchSimulation sim = FreshPlaySeat();
            Card last = new Card(Suit.D, 5);
            sim.State.Table.Add(last);
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Them;

            Card played = Give(sim, SeatId.Player, Suit.C, 5);
            List<MatchEvent> events = sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));

            Assert.AreEqual(0, sim.State.Table.Count);
            Assert.AreEqual(
                40 - CaptureRules.KnockdownDamage - CaptureRules.LimpiaDamage,
                sim.State.GetHp(TeamId.Them));
            Assert.AreEqual(40, sim.State.GetHp(TeamId.Us));
            Assert.That(HasEvent(events, "DamageDealt", "caída"), Is.True);
            Assert.That(HasEvent(events, "DamageDealt", "limpia"), Is.True);
        }

        [Test]
        public void Limpia_Damage_FloorsAtZero_AndEndsMatch()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.State.Hp[(int)TeamId.Them] = 1;
            sim.State.Table.Add(new Card(Suit.S, 2));
            Card played = Give(sim, SeatId.Player, Suit.H, 2);
            List<MatchEvent> events = sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));

            Assert.AreEqual(0, sim.State.GetHp(TeamId.Them));
            Assert.IsTrue(sim.State.MatchOver);
            Assert.AreEqual(MatchResult.Victory, sim.State.Result);
            Assert.That(HasEvent(events, "DamageDealt", "limpia"), Is.True);
            // Solo aplica 1 aunque LimpiaDamage sea 2 (no baja de 0).
            Assert.That(
                events.Exists(e => e.Kind == "DamageDealt" && e.Message != null
                    && e.Message.IndexOf("pierde 1", System.StringComparison.Ordinal) >= 0),
                Is.True);
        }

        [Test]
        public void Limpia_HudRefreshGate_FiresWithDeferredLimpiaTiming()
        {
            // Contrato de presentación existente: tras motion con limpia diferida, hay que refrescar HP.
            PresentationResolveGate.AfterMotion next = PresentationResolveGate.DecideAfterMotion(
                deferredLimpiaFx: true, hasPendingFx: false);
            Assert.AreEqual(PresentationResolveGate.AfterMotion.PumpDeferredLimpiaFx, next);
            Assert.That(PresentationResolveGate.ShouldRefreshHpHudAfterMotion(next), Is.True);
            Assert.That(PresentationResolveGate.MustClearResolvingBeforeFxPump(next), Is.True);
        }

        [Test]
        public void Aurora_KnockdownChain_AddsOnePerArrastreCard_NotTheCaidaCard()
        {
            // Caída de 5 + arrastre 6,7 → bono +2 (solo cadena). Sin limpia (queda un 13).
            MatchSimulation sim = FreshPlaySeat();
            sim.State.ActiveDeckId = DeckRules.AuroraDeckId;
            Card last = new Card(Suit.D, 5);
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.H, 6));
            sim.State.Table.Add(new Card(Suit.S, 7));
            sim.State.Table.Add(new Card(Suit.C, 13));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Them;

            Card played = Give(sim, SeatId.Player, Suit.C, 5);
            List<MatchEvent> events = sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));

            int expected = 40 - CaptureRules.KnockdownDamage - 2; // base 2 + 2 arrastre
            Assert.AreEqual(expected, sim.State.GetHp(TeamId.Them));
            Assert.AreEqual(1, sim.State.Table.Count);
            Assert.That(HasEvent(events, "DamageDealt", "cadena"), Is.True);
        }

        [Test]
        public void Aurora_KnockdownWithoutChain_NoExtraDamage()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.State.ActiveDeckId = DeckRules.StarterDeckId;
            Card last = new Card(Suit.D, 5);
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.S, 13));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Them;

            Card played = Give(sim, SeatId.Player, Suit.C, 5);
            sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));

            Assert.AreEqual(40 - CaptureRules.KnockdownDamage, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void Aurora_SuperKnockdownChain_StacksBaseFourPlusArrastre()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.State.ActiveDeckId = DeckRules.StarterDeckId;
            Card holdCard = Give(sim, SeatId.Player, Suit.H, 4);
            Card other = Give(sim, SeatId.Player, Suit.S, 2);
            Give(sim, SeatId.Player, Suit.D, 3);
            sim.Apply(new PlaceHoldCommand(SeatId.Player, holdCard.Id));
            sim.Apply(new PlayCardCommand(SeatId.Player, other.Id));
            sim.State.CurrentSeat = SeatId.Player;
            sim.State.Phase = MatchPhase.AwaitingPlay;

            Card last = new Card(Suit.C, 4);
            sim.State.Table.Clear();
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.H, 5));
            sim.State.Table.Add(new Card(Suit.S, 13));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Them;
            sim.State.Hp[(int)TeamId.Them] = 40;

            sim.Apply(new PlayCardCommand(SeatId.Player, holdCard.Id));
            // Super 4 + 1 arrastre (5); sin limpia.
            Assert.AreEqual(40 - CaptureRules.SuperKnockdownDamage - 1, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void Aurora_ChainWithoutKnockdown_DoesNotGrantBonus()
        {
            // Igual + cadena sin caída: solo limpia si barre, sin bono Aurora.
            MatchSimulation sim = FreshPlaySeat();
            sim.State.ActiveDeckId = DeckRules.StarterDeckId;
            sim.State.Table.Add(new Card(Suit.S, 5));
            sim.State.Table.Add(new Card(Suit.H, 6));
            sim.State.Table.Add(new Card(Suit.D, 7));
            Card played = Give(sim, SeatId.Player, Suit.C, 5);
            sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));

            Assert.AreEqual(0, sim.State.Table.Count);
            Assert.AreEqual(40 - CaptureRules.LimpiaDamage, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void Aurora_KnockdownChain_PlusLimpia_StacksSeparately()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.State.ActiveDeckId = DeckRules.AuroraDeckId;
            Card last = new Card(Suit.D, 5);
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.H, 6));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Them;

            Card played = Give(sim, SeatId.Player, Suit.C, 5);
            sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));

            // Caída 2 + arrastre 1 + limpia 2 = 5.
            Assert.AreEqual(
                40 - CaptureRules.KnockdownDamage - 1 - CaptureRules.LimpiaDamage,
                sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void NonAuroraDeck_KnockdownChain_NoBonus()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.State.ActiveDeckId = DeckRules.GalloDeckId;
            Card last = new Card(Suit.D, 5);
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.H, 6));
            sim.State.Table.Add(new Card(Suit.S, 13));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Them;

            Card played = Give(sim, SeatId.Player, Suit.C, 5);
            sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));

            Assert.AreEqual(40 - CaptureRules.KnockdownDamage, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void DeckRules_AuroraAlias_MatchesStarterAmount()
        {
            Assert.AreEqual(1, DeckRules.GetRuleAmount(DeckRules.StarterDeckId, DeckRules.EffectKnockdownExtraCards));
            Assert.AreEqual(1, DeckRules.GetRuleAmount(DeckRules.AuroraDeckId, DeckRules.EffectKnockdownExtraCards));
            Assert.AreEqual(0, DeckRules.GetRuleAmount(DeckRules.GalloDeckId, DeckRules.EffectKnockdownExtraCards));
            Assert.AreEqual(3, DeckRules.KnockdownChainBonus(DeckRules.AuroraDeckId, 3));
            Assert.AreEqual(0, DeckRules.KnockdownChainBonus(DeckRules.AuroraDeckId, 0));
        }

        [Test]
        public void Knockdown_DealsTwoDamage()
        {
            MatchSimulation sim = FreshPlaySeat();
            Card last = new Card(Suit.D, 5);
            sim.State.Table.Add(last);
            // Keep another table card so limpia does not stack on the knockdown.
            sim.State.Table.Add(new Card(Suit.S, 13));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Us;

            ClearSeat(sim, SeatId.RivalA);
            Give(sim, SeatId.RivalA, Suit.H, 2); // leftover so the seat is not empty after play
            Card played = Give(sim, SeatId.RivalA, Suit.C, 5);
            sim.State.CurrentSeat = SeatId.RivalA;
            sim.Apply(new PlayCardCommand(SeatId.RivalA, played.Id));

            Assert.AreEqual(38, sim.State.GetHp(TeamId.Us));
            Assert.AreEqual(2, sim.State.GetCarton(TeamId.Them).Count);
            Assert.IsNull(sim.State.LastUncapturedCard);
        }

        [Test]
        public void SameTeamEqual_IsNotKnockdown()
        {
            MatchSimulation sim = FreshPlaySeat();
            Card last = new Card(Suit.D, 5);
            sim.State.Table.Add(last);
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Us;

            Card played = Give(sim, SeatId.Player, Suit.C, 5);
            List<CaptureOption> options = sim.GetCaptureOptions(played, TeamId.Us);
            Assert.AreEqual(1, options.Count);
            Assert.IsFalse(options[0].IsKnockdown);
        }

        [Test]
        public void Sum_CreatesOption_NotKnockdown()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.State.Table.Add(new Card(Suit.H, 2));
            sim.State.Table.Add(new Card(Suit.S, 3));
            Card played = Give(sim, SeatId.Player, Suit.D, 5);
            List<CaptureOption> options = sim.GetCaptureOptions(played, TeamId.Us);
            Assert.AreEqual(1, options.Count);
            Assert.AreEqual(CaptureKind.Sum, options[0].Kind);
            Assert.IsFalse(options[0].IsKnockdown);
        }

        [Test]
        public void FaceCard_NeverSums()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.State.Table.Add(new Card(Suit.H, 5));
            sim.State.Table.Add(new Card(Suit.S, 6));
            Card jack = Give(sim, SeatId.Player, Suit.H, 11);
            List<CaptureOption> options = sim.GetCaptureOptions(jack, TeamId.Us);
            Assert.AreEqual(0, options.Count);
        }

        [Test]
        public void Chain_TakesSequenceAndSweeps()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.State.Table.Add(new Card(Suit.S, 5));
            sim.State.Table.Add(new Card(Suit.H, 6));
            sim.State.Table.Add(new Card(Suit.D, 7));
            Card played = Give(sim, SeatId.Player, Suit.C, 5);
            sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));
            Assert.AreEqual(0, sim.State.Table.Count);
            Assert.AreEqual(4, sim.State.GetCarton(TeamId.Us).Count);
            Assert.AreEqual(38, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void BrokenChain_StopsWithoutSkip()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.State.Table.Add(new Card(Suit.S, 5));
            sim.State.Table.Add(new Card(Suit.D, 7));
            Card played = Give(sim, SeatId.Player, Suit.C, 5);
            sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));
            Assert.AreEqual(1, sim.State.Table.Count);
            Assert.AreEqual(7, sim.State.Table[0].Rank);
            Assert.AreEqual(2, sim.State.GetCarton(TeamId.Us).Count);
        }

        [Test]
        public void Hold_BlocksUntilAnotherPlay_ThenSuperKnockdown()
        {
            MatchSimulation sim = FreshPlaySeat();
            Card holdCard = Give(sim, SeatId.Player, Suit.H, 4);
            Card other = Give(sim, SeatId.Player, Suit.S, 2);
            Give(sim, SeatId.Player, Suit.D, 3);

            Assert.IsTrue(sim.CanPlaceHold(SeatId.Player, holdCard.Id));
            sim.Apply(new PlaceHoldCommand(SeatId.Player, holdCard.Id));
            Assert.IsFalse(sim.CanPlay(SeatId.Player, holdCard.Id));

            sim.Apply(new PlayCardCommand(SeatId.Player, other.Id));
            // After player play, turn advances; force back for hold resolution test.
            sim.State.CurrentSeat = SeatId.Player;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            Assert.IsTrue(holdCard.HoldReady);
            Assert.IsTrue(sim.CanPlay(SeatId.Player, holdCard.Id));

            Card last = new Card(Suit.C, 4);
            sim.State.Table.Clear();
            sim.State.Table.Add(last);
            // Extra card so the capture is not also a limpia (damage stays at 4).
            sim.State.Table.Add(new Card(Suit.S, 13));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Them;
            sim.State.Hp[(int)TeamId.Them] = 40;

            sim.Apply(new PlayCardCommand(SeatId.Player, holdCard.Id));
            Assert.AreEqual(36, sim.State.GetHp(TeamId.Them));
        }

        [Test]
        public void EmptySeat_IsSkipped()
        {
            MatchSimulation sim = FreshPlaySeat();
            ClearSeat(sim, SeatId.RivalA);
            Card played = Give(sim, SeatId.Player, Suit.S, 1);
            sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));
            Assert.AreEqual(SeatId.Partner, sim.State.CurrentSeat);
        }

        [Test]
        public void CartonDamage_Formula_IsCardsMinusFourteen()
        {
            // Poder de cartón (reemplaza conteo por ronda): daño = cartas − 14.
            Assert.AreEqual(0, CaptureRules.DamageFromCarton(19));
            Assert.AreEqual(6, CaptureRules.DamageFromCarton(20));
            Assert.AreEqual(7, CaptureRules.DamageFromCarton(21));
            Assert.AreEqual(8, CaptureRules.DamageFromCarton(22));
            Assert.AreEqual(26, CaptureRules.DamageFromCarton(40));
        }

        [Test]
        public void Kill_FromKnockdown_EndsMatch()
        {
            MatchSimulation sim = FreshPlaySeat();
            sim.State.Hp[(int)TeamId.Them] = 2;
            Card last = new Card(Suit.D, 5);
            sim.State.Table.Add(last);
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Them;
            Card played = Give(sim, SeatId.Player, Suit.C, 5);
            sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));
            Assert.IsTrue(sim.State.MatchOver);
            Assert.AreEqual(MatchResult.Victory, sim.State.Result);
        }

        [Test]
        public void PreferredCapture_PicksKnockdownFirst()
        {
            List<CaptureOption> options = new List<CaptureOption>
            {
                new CaptureOption { Kind = CaptureKind.Equal, IsKnockdown = false },
                new CaptureOption { Kind = CaptureKind.Equal, IsKnockdown = true },
                new CaptureOption { Kind = CaptureKind.Sum, IsKnockdown = false }
            };
            Assert.AreEqual(1, CaptureRules.PreferredCaptureIndex(options));
        }

        private static MatchSimulation FreshPlaySeat()
        {
            MatchSimulation sim = new MatchSimulation(11);
            for (int i = 0; i < sim.State.Seats.Length; i++)
                ClearSeat(sim, sim.State.Seats[i].Id);
            // Keep filler cards in non-player seats so a single play does not trigger redeal.
            Give(sim, SeatId.RivalA, Suit.S, 12);
            Give(sim, SeatId.Partner, Suit.H, 12);
            Give(sim, SeatId.RivalB, Suit.D, 12);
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

        private static void ClearSeat(MatchSimulation sim, SeatId seatId)
        {
            SeatState seat = sim.State.GetSeat(seatId);
            seat.Hand.Clear();
            seat.Hold = new HoldState();
        }

        private static Card Give(MatchSimulation sim, SeatId seatId, Suit suit, int rank)
        {
            Card card = new Card(suit, rank);
            sim.State.GetSeat(seatId).Hand.Add(card);
            return card;
        }

        private static bool HasEvent(List<MatchEvent> events, string kind, string messageFragment)
        {
            if (events == null) return false;
            for (int i = 0; i < events.Count; i++)
            {
                MatchEvent ev = events[i];
                if (ev.Kind != kind || ev.Message == null) continue;
                if (ev.Message.IndexOf(messageFragment, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }
    }
}
