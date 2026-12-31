using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Poison por equipo: caída con el trompo, daño por cada carta que lanza el equipo envenenado,
    /// apilado y limpieza con la Colada.
    /// </summary>
    public sealed class PoisonStatusTests
    {
        [Test]
        public void Caida_AppliesPoison_AndTheInfectedTeamsNextThrowTicks()
        {
            MatchSimulation sim = Fresh();
            Assert.That(ArmTrompo(sim), Is.True);
            int hp = sim.State.GetHp(TeamId.Them);
            PlayPlayerKnockdown(sim);
            Assert.That(sim.Statuses.Has(TeamId.Them, TeamStatusKind.Poison), Is.True);
            Assert.That(sim.Statuses.PoisonAmount(TeamId.Them), Is.EqualTo(1));
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(hp - CaptureRules.KnockdownDamage));
            PlayNonCapture(sim, SeatId.RivalA);
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(hp - CaptureRules.KnockdownDamage - 2));
        }

        [Test]
        public void SecondCaida_WhileAlreadyPoisoned_StacksAnotherApplication()
        {
            MatchSimulation sim = Fresh();
            Assert.That(ArmTrompo(sim), Is.True);
            PlayPlayerKnockdown(sim);
            Assert.That(sim.Statuses.PoisonAmount(TeamId.Them), Is.EqualTo(1));

            // El trompo sigue en ventana: otra caída del mismo equipo suma otra aplicación.
            sim.State.CurrentSeat = SeatId.Player;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.Hp[(int)TeamId.Them] = 40;
            PlayPlayerKnockdown(sim);
            Assert.That(sim.Statuses.PoisonAmount(TeamId.Them), Is.EqualTo(2));
            Assert.That(sim.Statuses.PoisonDamagePerTurn(TeamId.Them), Is.EqualTo(4));
        }

        private static void ArmPerRound(MatchSimulation sim, TeamId team = TeamId.Us, SeatId seat = SeatId.Player)
        {
            Assert.That(HasIllegal(sim.Apply(
                new UseItemCommand(team, 0, ItemEffectKind.StatusOnCaida, 1, 0,
                    true, ItemCooldownKind.PorRonda, 1)
                    .WithActivatingSeat(seat)
                    .WithStatus(TeamStatusKind.Poison, 2, 1))), Is.False);
        }

        private static void PlayAny(MatchSimulation sim)
        {
            SeatState seat = sim.State.GetSeat(sim.State.CurrentSeat);
            sim.State.Hp[0] = sim.State.Hp[1] = 40;
            sim.Apply(new PlayCardCommand(seat.Id, seat.Hand[0].Id, 0));
        }

        private static void PlayUntil(MatchSimulation sim, System.Func<bool> done)
        {
            for (int i = 0; i < 100 && !done(); i++) PlayAny(sim);
            Assert.That(done(), Is.True);
        }

        private static void AssertWindowOpen(MatchSimulation sim, TeamId team)
        {
            Assert.That(sim.Items.IsStatusWindowOpen(team, 0), Is.True);
            Assert.That(sim.Items.HasArmedStatus(team), Is.True);
            Assert.That(sim.Items.IsOnCooldown(team, 0), Is.False);
            Assert.That(sim.Items.GetCooldownRemaining(team, 0), Is.EqualTo(0));
            Assert.That(sim.Items.IsAvailable(team, 0), Is.False);
        }

        private static void AssertOnCooldown(MatchSimulation sim, TeamId team)
        {
            Assert.That(sim.Items.IsStatusWindowOpen(team, 0), Is.False);
            Assert.That(sim.Items.IsOnCooldown(team, 0), Is.True);
            Assert.That(sim.Items.GetCooldownRemaining(team, 0), Is.EqualTo(1));
            Assert.That(sim.Items.IsAvailable(team, 0), Is.False);
        }

        private static void AssertFree(MatchSimulation sim, TeamId team)
        {
            Assert.That(sim.Items.IsStatusWindowOpen(team, 0), Is.False);
            Assert.That(sim.Items.IsOnCooldown(team, 0), Is.False);
            Assert.That(sim.Items.IsAvailable(team, 0), Is.True);
        }

        [Test]
        public void Window_LastsUntilTheUsersNextTurn_ThenCooldownStarts()
        {
            MatchSimulation sim = Fresh();
            ArmPerRound(sim);
            AssertWindowOpen(sim, TeamId.Us);
            PlayPlayerKnockdown(sim);
            Assert.That(sim.Statuses.PoisonAmount(TeamId.Them), Is.EqualTo(1));
            AssertWindowOpen(sim, TeamId.Us);

            PlayNonCapture(sim, SeatId.RivalA);
            AssertWindowOpen(sim, TeamId.Us);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.Partner));
            PlayKnockdown(sim, SeatId.Partner);
            Assert.That(sim.Statuses.PoisonAmount(TeamId.Them), Is.EqualTo(2));
            AssertWindowOpen(sim, TeamId.Us);

            PlayNonCapture(sim, SeatId.RivalB);
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.Player));
            AssertOnCooldown(sim, TeamId.Us);
            PlayPlayerKnockdown(sim);
            Assert.That(sim.Statuses.PoisonAmount(TeamId.Them), Is.EqualTo(2));

            PlayUntil(sim, () => sim.State.HandIndex == 1);
            AssertOnCooldown(sim, TeamId.Us);
            PlayUntil(sim, () => sim.State.RoundNumber == 2);
            AssertFree(sim, TeamId.Us);
        }

        [Test]
        public void Window_OfARival_WaitsForThatSameRival()
        {
            MatchSimulation sim = Fresh();
            PlayAny(sim);
            ArmPerRound(sim, TeamId.Them, SeatId.RivalA);
            for (int i = 0; i < 4; i++)
            {
                AssertWindowOpen(sim, TeamId.Them);
                PlayAny(sim);
            }
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.RivalA));
            AssertOnCooldown(sim, TeamId.Them);
        }

        [Test]
        public void Window_CrossesIntoTheSecondHand()
        {
            MatchSimulation sim = Fresh();
            PlayUntil(sim, () => sim.State.CurrentSeat == SeatId.Player
                && sim.State.GetSeat(SeatId.Player).Hand.Count == 1);
            ArmPerRound(sim);
            PlayAny(sim);
            AssertWindowOpen(sim, TeamId.Us);
            PlayUntil(sim, () => sim.State.CurrentSeat == SeatId.Player);
            Assert.That(sim.State.HandIndex, Is.EqualTo(1));
            AssertOnCooldown(sim, TeamId.Us);
        }

        [Test]
        public void OpenWindowAndItsCooldown_DoNotCarryIntoTheNextRound()
        {
            foreach (TeamId team in new[] { TeamId.Us, TeamId.Them })
            {
                SeatId seat = team == TeamId.Us ? SeatId.Player : SeatId.RivalB;
                MatchSimulation sim = Fresh();
                PlayUntil(sim, () => sim.State.HandIndex == 1 && sim.State.CurrentSeat == seat
                    && sim.State.GetSeat(seat).Hand.Count == 1);
                ArmPerRound(sim, team, seat);
                PlayAny(sim);
                if (sim.State.RoundNumber == 1) AssertWindowOpen(sim, team);
                PlayUntil(sim, () => sim.State.RoundNumber == 2);
                AssertFree(sim, team);
            }
        }

        [Test]
        public void Window_ClosesWhenTheUserHasNoTurnsLeftInTheRound()
        {
            MatchSimulation sim = Fresh();
            sim.State.Deck.Clear();
            sim.State.HandIndex = 1;
            sim.State.GetSeat(SeatId.Player).Hand.RemoveRange(1, 4);
            ArmPerRound(sim);
            for (int i = 0; i < 4; i++)
            {
                AssertWindowOpen(sim, TeamId.Us);
                PlayAny(sim);
            }
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.RivalA));
            AssertOnCooldown(sim, TeamId.Us);
        }

        [Test]
        public void TurnCooldown_CountsFromTheEndOfTheWindow()
        {
            MatchSimulation sim = Fresh();
            Assert.That(ArmTrompo(sim), Is.True);
            for (int i = 0; i < 4; i++) PlayAny(sim);
            AssertOnCooldown(sim, TeamId.Us);
            for (int i = 0; i < 4; i++) PlayAny(sim);
            AssertFree(sim, TeamId.Us);
        }

        [Test]
        public void Poison_OutlivesTheWindow_AndEndsWithTheRound()
        {
            MatchSimulation sim = Fresh();
            ArmPerRound(sim);
            PlayPlayerKnockdown(sim);
            sim.Statuses.ApplyPoison(TeamId.Us, 1, 1);
            PlayUntil(sim, () => sim.State.CurrentSeat == SeatId.Player);
            AssertOnCooldown(sim, TeamId.Us);
            Assert.That(sim.Statuses.Has(TeamId.Them, TeamStatusKind.Poison), Is.True);

            PlayUntil(sim, () => sim.State.HandIndex == 1);
            Assert.That(sim.Statuses.Has(TeamId.Them, TeamStatusKind.Poison), Is.True);
            PlayUntil(sim, () => sim.State.RoundNumber == 2);
            foreach (TeamId team in new[] { TeamId.Us, TeamId.Them })
            {
                Assert.That(sim.Statuses.Has(team, TeamStatusKind.Poison), Is.False);
                Assert.That(sim.Statuses.PoisonDamagePerTurn(team), Is.EqualTo(0));
            }

            int hp = sim.State.GetHp(TeamId.Them);
            PlayNonCapture(sim, SeatId.RivalA);
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(hp));
        }

        [Test]
        public void Poison_StillTicksOnTheLastTurnOfTheRound()
        {
            MatchSimulation sim = Fresh();
            PlayUntil(sim, () => sim.State.HandIndex == 1 && sim.State.CurrentSeat == SeatId.RivalB
                && sim.State.GetSeat(SeatId.RivalB).Hand.Count == 1);
            sim.Statuses.ApplyPoison(TeamId.Them, 1, 2);
            sim.State.Hp[1] = 40;
            var events = sim.Apply(new PlayCardCommand(SeatId.RivalB, sim.State.GetSeat(SeatId.RivalB).Hand[0].Id, 0));
            Assert.That(sim.State.RoundNumber, Is.EqualTo(2));
            Assert.That(events.Exists(e => e.Kind == "DamageDealt" && e.Message.Contains("veneno")), Is.True);
            Assert.That(events.Exists(e => e.Kind == "StatusCleared"), Is.True);
            Assert.That(sim.Statuses.Has(TeamId.Them, TeamStatusKind.Poison), Is.False);
        }

        [Test]
        public void PoisonDuration_IsItsOwnSetting()
        {
            MatchSimulation sim = Fresh();
            sim.Apply(new UseItemCommand(TeamId.Us, 0, ItemEffectKind.StatusOnCaida, 1, 0,
                true, ItemCooldownKind.PorRonda, 1)
                .WithActivatingSeat(SeatId.Player)
                .WithStatus(TeamStatusKind.Poison, 2, 1)
                .WithPoisonDuration(2));
            PlayPlayerKnockdown(sim);
            PlayUntil(sim, () => sim.State.RoundNumber == 2);
            AssertFree(sim, TeamId.Us);
            Assert.That(sim.Statuses.Has(TeamId.Them, TeamStatusKind.Poison), Is.True);
            PlayUntil(sim, () => sim.State.RoundNumber == 3);
            Assert.That(sim.Statuses.Has(TeamId.Them, TeamStatusKind.Poison), Is.False);
        }

        [Test]
        public void Cleanse_RemovesPoison_AndDoesNotSpendWhenClean()
        {
            MatchSimulation sim = Fresh();
            Assert.That(HasIllegal(sim.Apply(Cleanse(TeamId.Us, SeatId.Player))), Is.True);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 1), Is.True);

            sim.Statuses.ApplyPoison(TeamId.Us, 1, 2);
            Assert.That(HasIllegal(sim.Apply(Cleanse(TeamId.Us, SeatId.Player))), Is.False);
            Assert.That(sim.Statuses.Has(TeamId.Us, TeamStatusKind.Poison), Is.False);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 1), Is.False);
        }

        [Test]
        public void Cleanse_WithoutPoison_HealsTheConfiguredAmount()
        {
            foreach (TeamId team in new[] { TeamId.Us, TeamId.Them })
            {
                MatchSimulation sim = Fresh();
                SeatId seat = team == TeamId.Us ? SeatId.Player : SeatId.RivalA;
                sim.State.CurrentSeat = seat;
                sim.State.Hp[(int)team] = 20;
                var events = sim.Apply(Cleanse(team, seat).WithCleanseFallbackHeal(2));
                Assert.That(HasIllegal(events), Is.False);
                Assert.That(sim.State.GetHp(team), Is.EqualTo(22));
                Assert.That(events.Exists(e => e.Kind == "ItemUsed" && e.Message.Contains("recupera 2 HP")), Is.True);
                Assert.That(sim.Items.IsAvailable(team, 1), Is.False);
            }

            MatchSimulation near = Fresh();
            near.State.Hp[0] = near.State.MaxHp - 1;
            near.Apply(Cleanse(TeamId.Us, SeatId.Player).WithCleanseFallbackHeal(5));
            Assert.That(near.State.GetHp(TeamId.Us), Is.EqualTo(near.State.MaxHp));
        }

        [Test]
        public void Cleanse_WithPoison_OnlyCleanses_EvenAtFullHealth()
        {
            foreach (int hp in new[] { 20, 40 })
            {
                MatchSimulation sim = Fresh();
                sim.State.Hp[0] = hp;
                sim.Statuses.ApplyPoison(TeamId.Us, 1, 1);
                Assert.That(HasIllegal(sim.Apply(Cleanse(TeamId.Us, SeatId.Player).WithCleanseFallbackHeal(2))), Is.False);
                Assert.That(sim.Statuses.Has(TeamId.Us, TeamStatusKind.Poison), Is.False);
                Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(hp));
            }
        }

        [Test]
        public void Cleanse_WithoutPoisonAtFullHealth_IsNotSpent()
        {
            MatchSimulation sim = Fresh();
            sim.State.Hp[0] = sim.State.MaxHp;
            Assert.That(HasIllegal(sim.Apply(Cleanse(TeamId.Us, SeatId.Player).WithCleanseFallbackHeal(2))), Is.True);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 1), Is.True);
        }

        private static bool RivalHolds(MatchSimulation sim, ItemCooldownKind cleanseKind = ItemCooldownKind.PorMano,
            ItemCooldownKind sourceKind = ItemCooldownKind.PorRonda, TeamStatusKind sourceStatus = TeamStatusKind.Poison)
        {
            var cleanse = new AiStatusItem(ItemEffectKind.StatusCleanse, TeamStatusKind.Poison, true, cleanseKind, 1);
            var opposing = new[]
            {
                new AiStatusItem(),
                new AiStatusItem(ItemEffectKind.StatusOnCaida, sourceStatus, true, sourceKind, 1)
            };
            int seats = (1 << (int)SeatId.RivalA) | (1 << (int)SeatId.RivalB);
            return AiCleanseMath.ShouldHold(sim, TeamId.Them, 0, cleanse, seats, opposing);
        }

        private static MatchSimulation Table(SeatId current, int player, int rivalA, int partner, int rivalB)
        {
            MatchSimulation sim = Fresh();
            sim.State.RoundFirstSeat = SeatId.Player;
            sim.State.CurrentSeat = current;
            int[] counts = { player, rivalA, partner, rivalB };
            for (int i = 0; i < 4; i++)
            {
                sim.State.Seats[i].Hand.Clear();
                for (int c = 0; c < counts[i]; c++) sim.State.Seats[i].Hand.Add(new Card(Suit.C, c + 1));
            }
            return sim;
        }

        private static void ArmSource(MatchSimulation sim, ItemCooldownKind kind, int count = 1, int turns = 1)
        {
            Assert.That(sim.Items.TryUse(TeamId.Us, 1, ItemEffectKind.StatusOnCaida, turns, 0, true, kind, count,
                SeatId.Player), Is.True);
            sim.Items.ArmStatusOnCaida(TeamId.Us, 1, TeamStatusKind.Poison, 1, 1);
        }

        [Test]
        public void Ai_HoldsCleanse_WhileThePlayerCanStillPoison()
        {
            MatchSimulation sim = Table(SeatId.RivalA, 3, 4, 4, 4);
            Assert.That(RivalHolds(sim), Is.True);
            Assert.That(RivalHolds(sim, sourceStatus: TeamStatusKind.None), Is.False);
        }

        [Test]
        public void Ai_HoldsCleanse_WhileThePartnersCaidaIsStillInWindow()
        {
            MatchSimulation sim = Table(SeatId.RivalA, 3, 4, 4, 4);
            ArmSource(sim, ItemCooldownKind.PorRonda);
            Assert.That(RivalHolds(sim), Is.True);

            sim.State.CurrentSeat = SeatId.RivalB;
            sim.State.GetSeat(SeatId.Partner).Hand.RemoveAt(0);
            Assert.That(RivalHolds(sim), Is.False, "Por ronda: no vuelve en esta mano.");
            Assert.That(RivalHolds(sim, ItemCooldownKind.PorPartida), Is.True, "Un solo uso se guarda para otra ronda.");
        }

        [Test]
        public void Ai_StopsHolding_WhenPoisonCannotComeThisHand()
        {
            MatchSimulation sim = Table(SeatId.RivalA, 3, 4, 4, 4);
            ArmSource(sim, ItemCooldownKind.PorRonda);
            sim.Items.OnActivatorTurnStarted(SeatId.Player);
            Assert.That(RivalHolds(sim), Is.False);
            Assert.That(RivalHolds(sim, ItemCooldownKind.PorRonda), Is.False);

            Assert.That(RivalHolds(Table(SeatId.RivalA, 0, 3, 3, 3)), Is.False, "El jugador ya no tiene cartas.");
            Assert.That(RivalHolds(Table(SeatId.RivalB, 1, 0, 1, 1)), Is.False, "Último turno rival de la mano.");
            Assert.That(RivalHolds(Table(SeatId.RivalB, 1, 0, 1, 1), ItemCooldownKind.PorRonda), Is.True);
        }

        [Test]
        public void Ai_CountsTurnCooldownsAndItemBlocks()
        {
            MatchSimulation sim = Table(SeatId.RivalA, 3, 4, 4, 4);
            ArmSource(sim, ItemCooldownKind.PorTurno, 2);
            sim.Items.OnActivatorTurnStarted(SeatId.Player);
            Assert.That(RivalHolds(sim, sourceKind: ItemCooldownKind.PorTurno), Is.True);

            sim = Table(SeatId.RivalA, 1, 2, 2, 2);
            ArmSource(sim, ItemCooldownKind.PorTurno, 2);
            sim.Items.OnActivatorTurnStarted(SeatId.Player);
            Assert.That(RivalHolds(sim, sourceKind: ItemCooldownKind.PorTurno), Is.False);

            sim = Table(SeatId.RivalA, 1, 2, 2, 2);
            Assert.That(RivalHolds(sim), Is.True);
            sim.Items.BlockTeam(TeamId.Us);
            Assert.That(RivalHolds(sim), Is.False);
        }

        [Test]
        public void Ai_IgnoresAPoisonItemWithNoUsesLeft()
        {
            MatchSimulation sim = Table(SeatId.RivalA, 3, 4, 4, 4);
            ArmSource(sim, ItemCooldownKind.PorPartida);
            sim.Items.OnActivatorTurnStarted(SeatId.Player);
            Assert.That(RivalHolds(sim, ItemCooldownKind.PorPartida, ItemCooldownKind.PorPartida), Is.False);
        }

        private static MatchSimulation RivalFacesTwo(int rivalRank, out Card rivalCard)
        {
            MatchSimulation sim = Fresh();
            sim.State.Table.Clear();
            sim.State.LastUncapturedCard = null;
            sim.State.LastUncapturedTeam = null;
            Card two = new Card(Suit.C, 2);
            sim.State.GetSeat(SeatId.Player).Hand.Add(two);
            sim.Apply(new PlayCardCommand(SeatId.Player, two.Id));
            Assert.That(sim.State.CurrentSeat, Is.EqualTo(SeatId.RivalA));
            rivalCard = new Card(Suit.D, rivalRank);
            SeatState rival = sim.State.GetSeat(SeatId.RivalA);
            rival.Hand.Clear();
            rival.Hand.Add(new Card(Suit.S, 11));
            rival.Hand.Add(rivalCard);
            rival.Hand.Add(new Card(Suit.H, 13));
            return sim;
        }

        private static UseItemCommand RivalTrompo()
        {
            return new UseItemCommand(TeamId.Them, 0, ItemEffectKind.StatusOnCaida, 1, 0,
                    true, ItemCooldownKind.PorRonda, 1)
                .WithActivatingSeat(SeatId.RivalA)
                .WithStatus(TeamStatusKind.Poison, 1, 1);
        }

        [Test]
        public void Ai_ArmsStatus_ThenMakesThatCaida()
        {
            Card card;
            MatchSimulation sim = RivalFacesTwo(2, out card);
            var plan = new AiCaidaPlan();
            Assert.That(plan.TryArm(sim, SeatId.RivalA, RivalTrompo(), true), Is.Not.Null);
            Assert.That(sim.Items.IsStatusWindowOpen(TeamId.Them, 0), Is.True);

            PlayCardCommand play = plan.Take(sim, SeatId.RivalA);
            Assert.That(play.CardId, Is.EqualTo(card.Id));
            Assert.That(plan.Take(sim, SeatId.RivalA), Is.Null);
            sim.Apply(play);
            Assert.That(sim.Statuses.Has(TeamId.Us, TeamStatusKind.Poison), Is.True);
        }

        [Test]
        public void Ai_SavesStatus_WithoutACaida()
        {
            Card card;
            MatchSimulation sim = RivalFacesTwo(3, out card);
            var plan = new AiCaidaPlan();
            Assert.That(plan.TryArm(sim, SeatId.RivalA, RivalTrompo(), true), Is.Null);
            Assert.That(sim.Items.IsAvailable(TeamId.Them, 0), Is.True);

            Assert.That(plan.TryArm(sim, SeatId.RivalA, RivalTrompo(), false), Is.Not.Null);
            Assert.That(plan.Take(sim, SeatId.RivalA), Is.Null);
        }

        [Test]
        public void Ai_IgnoresBlockedAndHiddenCaidas()
        {
            Card card;
            MatchSimulation sim = RivalFacesTwo(2, out card);
            sim.Items.BlockCards(SeatId.RivalA, new[] { card.Id }, TeamId.Us, 0);
            Assert.That(AiCaidaPlan.FindCaida(sim, SeatId.RivalA), Is.Null);
            sim.Items.UnblockCard(SeatId.RivalA, card.Id);
            Assert.That(AiCaidaPlan.FindCaida(sim, SeatId.RivalA), Is.Not.Null);
            sim.Items.SetFaceDown(sim.State.Table[0].Id, TeamId.Them);
            Assert.That(AiCaidaPlan.FindCaida(sim, SeatId.RivalA), Is.Null);
        }

        [Test]
        public void Ai_MakesTheCaida_EvenWithOtherCaptureOptions()
        {
            Card card;
            MatchSimulation sim = RivalFacesTwo(3, out card);
            sim.State.Table.Insert(0, new Card(Suit.H, 3));
            sim.State.Table.Add(new Card(Suit.C, 1));
            sim.State.LastUncapturedCard = sim.State.Table[0];
            sim.State.Table.Insert(0, new Card(Suit.S, 3));
            var plan = new AiCaidaPlan();
            Assert.That(plan.TryArm(sim, SeatId.RivalA, RivalTrompo(), true), Is.Not.Null);
            sim.Apply(plan.Take(sim, SeatId.RivalA));
            Assert.That(sim.Statuses.Has(TeamId.Us, TeamStatusKind.Poison), Is.True);
        }

        [Test]
        public void Poison_TicksOnlyWhenTheInfectedTeamThrows()
        {
            foreach (TeamId team in new[] { TeamId.Us, TeamId.Them })
            {
                MatchSimulation sim = Fresh();
                sim.Statuses.ApplyPoison(team, 1, 1);
                int hp = sim.State.GetHp(team);
                foreach (SeatId seat in new[] { SeatId.Player, SeatId.RivalA, SeatId.Partner, SeatId.RivalB })
                {
                    PlayNonCapture(sim, seat);
                    if (sim.State.GetSeat(seat).Team == team) hp--;
                    Assert.That(sim.State.GetHp(team), Is.EqualTo(hp), team + " after " + seat);
                }
                Assert.That(hp, Is.EqualTo(38));
            }
        }

        [Test]
        public void Poison_IgnoresHoldAndItems_AndCountsTheHeldCardWhenThrown()
        {
            MatchSimulation sim = Fresh();
            sim.Statuses.ApplyPoison(TeamId.Us, 1, 1);
            sim.Statuses.ApplyPoison(TeamId.Them, 1, 1);
            Card held = sim.State.GetSeat(SeatId.Player).Hand[0];
            Assert.That(HasIllegal(sim.Apply(new PlaceHoldCommand(SeatId.Player, held.Id))), Is.False);
            ArmPerRound(sim);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(40));

            PlayNonCapture(sim, SeatId.Player);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(39));
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(40));
            PlayNonCapture(sim, SeatId.RivalA);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(39));
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(39));

            sim.State.CurrentSeat = SeatId.Player;
            sim.State.GetSeat(SeatId.Player).Hand.Add(held);
            Assert.That(HasIllegal(sim.Apply(new PlayCardCommand(SeatId.Player, held.Id, 0))), Is.False);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(38));
        }

        private static void PlayLimpia(MatchSimulation sim, SeatId seat, bool knockdown)
        {
            sim.State.CurrentSeat = seat;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            TeamId team = sim.State.GetSeat(seat).Team;
            Card last = new Card(Suit.D, 5);
            sim.State.Table.Clear();
            sim.State.Table.Add(last);
            sim.State.LastUncapturedCard = knockdown ? last : null;
            sim.State.LastUncapturedTeam = knockdown ? (team == TeamId.Us ? TeamId.Them : TeamId.Us) : (TeamId?)null;
            Card played = new Card(Suit.C, 5);
            sim.State.GetSeat(seat).Hand.Add(played);
            sim.Apply(new PlayCardCommand(seat, played.Id, 0));
            Assert.That(sim.State.Limpias[(int)team], Is.EqualTo(1));
        }

        [Test]
        public void Limpia_ByEitherPlayer_ClearsAllPoisonOfTheirTeamWithoutTicking()
        {
            foreach (bool knockdown in new[] { false, true })
            foreach (SeatId seat in new[] { SeatId.Player, SeatId.RivalA, SeatId.Partner, SeatId.RivalB })
            {
                MatchSimulation sim = Fresh();
                TeamId team = sim.State.GetSeat(seat).Team;
                TeamId other = team == TeamId.Us ? TeamId.Them : TeamId.Us;
                sim.Statuses.ApplyPoison(team, 1, 1);
                sim.Statuses.ApplyPoison(team, 2, 1);
                sim.Statuses.ApplyPoison(other, 1, 1);

                PlayLimpia(sim, seat, knockdown);
                Assert.That(sim.Statuses.Has(team, TeamStatusKind.Poison), Is.False, seat.ToString());
                Assert.That(sim.State.GetHp(team), Is.EqualTo(40), seat.ToString());
                Assert.That(sim.Statuses.Has(other, TeamStatusKind.Poison), Is.True);
            }
        }

        [Test]
        public void Limpia_KeepsThePoisonThatSameCaidaApplies()
        {
            MatchSimulation sim = Fresh();
            ArmPerRound(sim);
            sim.Statuses.ApplyPoison(TeamId.Us, 1, 1);
            PlayLimpia(sim, SeatId.Player, true);
            Assert.That(sim.Statuses.Has(TeamId.Us, TeamStatusKind.Poison), Is.False);
            Assert.That(sim.Statuses.Has(TeamId.Them, TeamStatusKind.Poison), Is.True);
            Assert.That(sim.Items.IsStatusWindowOpen(TeamId.Us, 0), Is.True);
        }

        [Test]
        public void Items_AreWired_AndPrefabHasPoisonMarks()
        {
            string root = Application.dataPath;
            string trompo = File.ReadAllText(Path.Combine(root, "Items/trompos/trompo_plastico.asset"));
            string colada = File.ReadAllText(Path.Combine(root, "Items/vasos/colada_morada.asset"));
            StringAssert.Contains("EffectKind: 18", trompo);
            StringAssert.Contains("Estado: 1", trompo);
            StringAssert.Contains("PoisonDamagePerTurn: ", trompo);
            StringAssert.Contains("PoisonAmount: 1", trompo);
            StringAssert.Contains("Locale: en", trompo);
            StringAssert.Contains("Locale: pt", trompo);
            StringAssert.Contains("Locale: fr", trompo);
            StringAssert.DoesNotContain("Aun sin efecto", trompo);
            StringAssert.Contains("EffectKind: 19", colada);
            StringAssert.Contains("Estado: 1", colada);
            StringAssert.Contains("CooldownKind: 0", colada);
            StringAssert.DoesNotContain("Aun en desarrollo", colada);
            Assert.That(ItemEffectMath.ClampKind(ItemEffectKind.StatusCleanse), Is.EqualTo(ItemEffectKind.StatusCleanse));
            Assert.That(TeamStatusMath.DisplaySpanish(TeamStatusKind.None), Is.EqualTo("Ninguno"));
            Assert.That(TeamStatusMath.DisplaySpanish(TeamStatusKind.Poison), Is.EqualTo("Poison"));

            string prefab = File.ReadAllText(Path.Combine(root, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));
            StringAssert.Contains("m_Name: Poison Us", prefab);
            StringAssert.Contains("m_Name: Poison Them", prefab);
            StringAssert.Contains("PoisonStatusUs:", prefab);
            StringAssert.Contains("PoisonStatusThem:", prefab);
            string view = File.ReadAllText(Path.Combine(root, "Malandro/Presentation/MalandroMatchView.cs"));
            StringAssert.Contains("KindVeneno", view);
            StringAssert.Contains("RefreshPoisonPortraitFilters", view);
            StringAssert.Contains("PoisonFilterPartner", view);
            string filter = File.ReadAllText(Path.Combine(root, "Malandro/Presentation/PoisonPortraitFilterView.cs"));
            StringAssert.Contains("Opacity", filter);
            StringAssert.Contains("PreviewInEditor", filter);
            StringAssert.Contains("ApplyEditorPreview", filter);
            StringAssert.Contains("Application.isPlaying", filter);
            StringAssert.Contains("ArtClipMaterial", filter);
            StringAssert.Contains("_ArtTex", filter);
            StringAssert.Contains("Multiply", filter);
            StringAssert.Contains("Overlay", filter);
            string refs = File.ReadAllText(Path.Combine(root, "Malandro/Presentation/MatchUiRefs.cs"));
            StringAssert.Contains("PoisonFilterRivalA", refs);
            StringAssert.Contains("PoisonFilterRivalB", refs);
            string feedback = File.ReadAllText(Path.Combine(root, "Malandro/Presentation/DamageFeedbackView.cs"));
            StringAssert.Contains("KindVeneno", feedback);
            StringAssert.Contains("DamageBadgeMath.KindFrom(sublabelKind)", feedback);
        }

        private static bool ArmTrompo(MatchSimulation sim)
        {
            return !HasIllegal(sim.Apply(
                new UseItemCommand(
                    TeamId.Us, 0, ItemEffectKind.StatusOnCaida, 1, 0,
                    true, ItemCooldownKind.PorTurno, 1)
                    .WithActivatingSeat(SeatId.Player)
                    .WithStatus(TeamStatusKind.Poison, 2, 1)));
        }

        private static UseItemCommand Cleanse(TeamId team, SeatId seat)
        {
            return new UseItemCommand(
                team, 1, ItemEffectKind.StatusCleanse, 1, 0,
                true, ItemCooldownKind.PorMano, 1)
                .WithActivatingSeat(seat)
                .WithStatus(TeamStatusKind.Poison, 2, 1);
        }

        private static void PlayPlayerKnockdown(MatchSimulation sim)
        {
            PlayKnockdown(sim, SeatId.Player);
        }

        private static void PlayKnockdown(MatchSimulation sim, SeatId seat)
        {
            sim.State.CurrentSeat = seat;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            Card last = new Card(Suit.D, 5);
            sim.State.Table.Clear();
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.S, 13));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Them;
            Card played = new Card(Suit.C, 5);
            sim.State.GetSeat(seat).Hand.Add(played);
            sim.Apply(new PlayCardCommand(seat, played.Id));
        }

        private static void PlayNonCapture(MatchSimulation sim, SeatId seat)
        {
            sim.State.CurrentSeat = seat;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.LastUncapturedCard = null;
            sim.State.LastUncapturedTeam = null;
            sim.State.Table.Clear();
            Card played = new Card(Suit.H, 11);
            sim.State.GetSeat(seat).Hand.Clear();
            sim.State.GetSeat(seat).Hand.Add(played);
            // Los otros asientos necesitan carta para que el turno avance y cierre.
            foreach (SeatId other in new[] { SeatId.Player, SeatId.RivalA, SeatId.Partner, SeatId.RivalB })
            {
                if (other == seat) continue;
                if (sim.State.GetSeat(other).Hand.Count == 0)
                    sim.State.GetSeat(other).Hand.Add(new Card(Suit.S, 12));
            }

            sim.Apply(new PlayCardCommand(seat, played.Id));
        }

        private static MatchSimulation Fresh()
        {
            MatchSimulation sim = new MatchSimulation(11);
            sim.State.Hp[0] = 40;
            sim.State.Hp[1] = 40;
            sim.State.CurrentSeat = SeatId.Player;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            sim.State.MatchOver = false;
            return sim;
        }

        [Test]
        public void Ai_FindsTheLimpia_InsteadOfACaidaThatLeavesTheTable()
        {
            Card limpiaCard;
            MatchSimulation sim = RivalCanLimpiaOrCaida(out limpiaCard);
            MatchCommand normal = EasyAiAgent.Decide(sim, SeatId.RivalA, new System.Random(1), false, 1.0);
            PlayCardCommand normalPlay = normal as PlayCardCommand;
            Assert.That(normalPlay, Is.Not.Null);
            Assert.That(normalPlay.CardId, Is.Not.EqualTo(limpiaCard.Id));

            AiLimpiaPlay limpia = AiPoisonMath.FindLimpia(sim, SeatId.RivalA);
            Assert.That(limpia, Is.Not.Null);
            Assert.That(limpia.CardId, Is.EqualTo(limpiaCard.Id));

            sim.Statuses.ApplyPoison(TeamId.Them, 1, 1);
            int hp = sim.State.GetHp(TeamId.Them);
            Assert.That(HasIllegal(sim.Apply(limpia.ToCommand(SeatId.RivalA))), Is.False);
            Assert.That(sim.State.Table.Count, Is.EqualTo(0));
            Assert.That(sim.Statuses.Has(TeamId.Them, TeamStatusKind.Poison), Is.False);
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(hp));
        }

        [Test]
        public void Ai_FindsACaidaThatAlsoLimpiasByChain()
        {
            MatchSimulation sim = Fresh();
            sim.State.CurrentSeat = SeatId.RivalA;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            SeatState rival = sim.State.GetSeat(SeatId.RivalA);
            rival.Hand.Clear();
            Card five = new Card(Suit.C, 5);
            rival.Hand.Add(five);
            rival.Hand.Add(new Card(Suit.S, 11));
            Card last = new Card(Suit.H, 5);
            sim.State.Table.Clear();
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.D, 6));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Us;

            AiLimpiaPlay limpia = AiPoisonMath.FindLimpia(sim, SeatId.RivalA);
            Assert.That(limpia, Is.Not.Null);
            Assert.That(limpia.CardId, Is.EqualTo(five.Id));
            Assert.That(sim.GetVisibleCaptureOptions(five, TeamId.Them)[limpia.OptionIndex].IsKnockdown, Is.True);

            sim.Statuses.ApplyPoison(TeamId.Them, 2, 1);
            int hp = sim.State.GetHp(TeamId.Them);
            Assert.That(HasIllegal(sim.Apply(limpia.ToCommand(SeatId.RivalA))), Is.False);
            Assert.That(sim.State.Table.Count, Is.EqualTo(0));
            Assert.That(sim.Statuses.Has(TeamId.Them, TeamStatusKind.Poison), Is.False);
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(hp));
        }

        [Test]
        public void Ai_DoesNotCallItLimpia_WhenAHiddenCardWouldStay()
        {
            Card limpiaCard;
            MatchSimulation sim = RivalCanLimpiaOrCaida(out limpiaCard);
            Assert.That(AiPoisonMath.FindLimpia(sim, SeatId.RivalA), Is.Not.Null);
            sim.State.Table.Add(new Card(Suit.C, 13));
            sim.Items.SetFaceDown(sim.State.Table[sim.State.Table.Count - 1].Id, TeamId.Them);
            Assert.That(AiPoisonMath.FindLimpia(sim, SeatId.RivalA), Is.Null);
        }

        [Test]
        public void Ai_WithoutAnExplicitOption_StillPrefersTheCaida()
        {
            MatchSimulation sim = Fresh();
            sim.State.CurrentSeat = SeatId.RivalA;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            SeatState rival = sim.State.GetSeat(SeatId.RivalA);
            rival.Hand.Clear();
            Card four = new Card(Suit.C, 4);
            rival.Hand.Add(four);
            Card last = new Card(Suit.H, 4);
            sim.State.Table.Clear();
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.D, 1));
            sim.State.Table.Add(new Card(Suit.S, 3));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Us;

            Assert.That(HasIllegal(sim.Apply(new PlayCardCommand(SeatId.RivalA, four.Id))), Is.False);
            Assert.That(sim.State.Table.Count, Is.EqualTo(2));
            Assert.That(sim.State.Caidas[(int)TeamId.Them], Is.EqualTo(1));
        }

        [Test]
        public void RivalLimpia_CanKeepPoisonDamage_WhenTheRuleIsOff()
        {
            MatchSimulation sim = Fresh();
            sim.RivalLimpiaClearsPoison = false;
            sim.Statuses.ApplyPoison(TeamId.Them, 2, 1);
            PlayLimpia(sim, SeatId.RivalA, false);
            Assert.That(sim.Statuses.Has(TeamId.Them, TeamStatusKind.Poison), Is.True);
            Assert.That(sim.State.GetHp(TeamId.Them), Is.EqualTo(38));

            sim = Fresh();
            sim.RivalLimpiaClearsPoison = false;
            sim.Statuses.ApplyPoison(TeamId.Us, 2, 1);
            PlayLimpia(sim, SeatId.Player, false);
            Assert.That(sim.Statuses.Has(TeamId.Us, TeamStatusKind.Poison), Is.False);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(40));
        }

        [Test]
        public void RivalPoisonRules_StayOffWithoutPoison_AndSkipThePartner()
        {
            Assert.That(AiPoisonMath.PrefersLimpia(false, false, true, true, true), Is.False);
            Assert.That(AiPoisonMath.PrefersLimpia(true, false, true, true, true), Is.True);
            Assert.That(AiPoisonMath.PrefersLimpia(true, true, true, true, true), Is.True);
            Assert.That(AiPoisonMath.PrefersLimpia(true, true, true, false, true), Is.False);
            Assert.That(AiPoisonMath.PrefersLimpia(true, false, false, true, true), Is.False);
            Assert.That(AiPoisonMath.SavesCleanseForLimpia(true, true, true), Is.True);
            Assert.That(AiPoisonMath.SavesCleanseForLimpia(true, false, true), Is.False);
            Assert.That(AiPoisonMath.UsesCleanseWithoutLimpia(true, false, true), Is.True);
            Assert.That(AiPoisonMath.UsesCleanseWithoutLimpia(true, false, false), Is.False);
            Assert.That(AiPoisonMath.UsesCleanseWithoutLimpia(false, false, false), Is.True);

            string root = Application.dataPath;
            string view = File.ReadAllText(Path.Combine(root, "Malandro/Presentation/MalandroMatchView.RivalPoison.cs"));
            StringAssert.Contains("[Header(\"Rival_poison\")]", view);
            StringAssert.Contains("RivalPoisonLimpiaSinColada", view);
            StringAssert.Contains("RivalPoisonGuardarColadaSiLimpia", view);
            StringAssert.Contains("RivalPoisonUsarColadaSinLimpia", view);
            StringAssert.Contains("RivalPoisonLimpiaSinDano", view);
            StringAssert.Contains("RivalPoisonDelaySec", view);
            StringAssert.Contains("current.Team != TeamId.Them", view);
            string tick = File.ReadAllText(Path.Combine(root, "Malandro/Presentation/MalandroMatchView.cs"));
            StringAssert.Contains("RivalPoisonLimpiaCommand", tick);
            StringAssert.Contains("RivalPoisonBlocksCleanse", tick);
        }

        private static MatchSimulation RivalCanLimpiaOrCaida(out Card limpiaCard)
        {
            MatchSimulation sim = Fresh();
            sim.State.CurrentSeat = SeatId.RivalA;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            SeatState rival = sim.State.GetSeat(SeatId.RivalA);
            rival.Hand.Clear();
            rival.Hand.Add(new Card(Suit.D, 2));
            limpiaCard = new Card(Suit.C, 7);
            rival.Hand.Add(limpiaCard);
            Card last = new Card(Suit.H, 2);
            sim.State.Table.Clear();
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.S, 5));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Us;
            return sim;
        }

        private static bool HasIllegal(System.Collections.Generic.List<MatchEvent> events)
        {
            if (events == null) return false;
            for (int i = 0; i < events.Count; i++)
                if (events[i] != null && events[i].Kind == "IllegalCommand") return true;
            return false;
        }
    }
}
