using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Poison por equipo: caída con el trompo, daño al terminar cada turno,
    /// apilado y limpieza con la Colada.
    /// </summary>
    public sealed class PoisonStatusTests
    {
        [Test]
        public void Caida_AppliesPoison_AndTurnEndTicksTwo()
        {
            MatchSimulation sim = Fresh();
            Assert.That(ArmTrompo(sim), Is.True);
            int hp = sim.State.GetHp(TeamId.Them);
            PlayPlayerKnockdown(sim);
            Assert.That(sim.Statuses.Has(TeamId.Them, TeamStatusKind.Poison), Is.True);
            Assert.That(sim.Statuses.PoisonAmount(TeamId.Them), Is.EqualTo(1));
            Assert.That(
                sim.State.GetHp(TeamId.Them),
                Is.EqualTo(hp - CaptureRules.KnockdownDamage - 2));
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
        public void Poison_TicksOnEachOfFourTurns()
        {
            MatchSimulation sim = Fresh();
            sim.Statuses.ApplyPoison(TeamId.Us, 1, 2);
            int hp = sim.State.GetHp(TeamId.Us);
            PlayNonCapture(sim, SeatId.Player);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(hp - 2));
            PlayNonCapture(sim, SeatId.RivalA);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(hp - 4));
            PlayNonCapture(sim, SeatId.Partner);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(hp - 6));
            PlayNonCapture(sim, SeatId.RivalB);
            Assert.That(sim.State.GetHp(TeamId.Us), Is.EqualTo(hp - 8));
        }

        [Test]
        public void Items_AreWired_AndPrefabHasPoisonMarks()
        {
            string root = Application.dataPath;
            string trompo = File.ReadAllText(Path.Combine(root, "Items/trompos/trompo_plastico.asset"));
            string colada = File.ReadAllText(Path.Combine(root, "Items/vasos/colada_morada.asset"));
            StringAssert.Contains("EffectKind: 18", trompo);
            StringAssert.Contains("Estado: 1", trompo);
            StringAssert.Contains("PoisonDamagePerTurn: 2", trompo);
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
            string feedback = File.ReadAllText(Path.Combine(root, "Malandro/Presentation/DamageFeedbackView.cs"));
            StringAssert.Contains("KindVeneno", feedback);
            StringAssert.Contains("m_Name: Poison Damage Badge Us", prefab);
            StringAssert.Contains("m_Name: Poison Damage Badge Them", prefab);
            foreach (string field in new[] { "PoisonBadgeUsRoot", "PoisonBadgeUsLabel", "PoisonBadgeThemRoot", "PoisonBadgeThemLabel" })
            {
                StringAssert.Contains(field, feedback);
                StringAssert.IsMatch(field + @": \{fileID: [1-9]", prefab);
            }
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
            sim.State.CurrentSeat = SeatId.Player;
            sim.State.Phase = MatchPhase.AwaitingPlay;
            Card last = new Card(Suit.D, 5);
            sim.State.Table.Clear();
            sim.State.Table.Add(last);
            sim.State.Table.Add(new Card(Suit.S, 13));
            sim.State.LastUncapturedCard = last;
            sim.State.LastUncapturedTeam = TeamId.Them;
            Card played = new Card(Suit.C, 5);
            sim.State.GetSeat(SeatId.Player).Hand.Add(played);
            sim.Apply(new PlayCardCommand(SeatId.Player, played.Id));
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

        private static bool HasIllegal(System.Collections.Generic.List<MatchEvent> events)
        {
            if (events == null) return false;
            for (int i = 0; i < events.Count; i++)
                if (events[i] != null && events[i].Kind == "IllegalCommand") return true;
            return false;
        }
    }
}
