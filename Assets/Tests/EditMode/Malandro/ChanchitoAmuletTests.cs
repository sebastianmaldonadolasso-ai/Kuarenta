using System.Collections.Generic;
using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>Chanchito: un ítem usado sobre un rival afecta también a su compañero.</summary>
    public sealed class ChanchitoAmuletTests
    {
        private static MatchSimulation Started(TeamId holder = TeamId.Us)
        {
            var sim = new MatchSimulation(5);
            sim.Amulets.SetItemSpreadToPartner(holder, true);
            return sim;
        }

        private static bool Ok(List<MatchEvent> events)
        {
            return !events.Exists(e => e.Kind == "IllegalCommand");
        }

        private static bool Reveal(MatchSimulation sim, SeatId target, int slot = 0)
        {
            return Ok(sim.Apply(new UseItemCommand(TeamId.Us, slot, ItemEffectKind.CardReveal,
                    1, 0, true, ItemCooldownKind.PorPartida, 1, 0, ItemEffectDurationUnit.Hands)))
                && Ok(sim.Apply(new ChooseItemTargetCommand(target)));
        }

        private static bool Block(MatchSimulation sim, SeatId target, int slot = 1)
        {
            return Ok(sim.Apply(new UseItemCommand(TeamId.Us, slot, ItemEffectKind.CardBlock,
                    1, 0, true, ItemCooldownKind.PorRonda, 1).WithActivatingSeat(SeatId.Player)))
                && Ok(sim.Apply(new ChooseItemTargetCommand(target)));
        }

        private static void PlayAny(MatchSimulation sim)
        {
            SeatId seat = sim.State.CurrentSeat;
            sim.State.Hp[0] = sim.State.Hp[1] = 40;
            Card card = sim.State.GetSeat(seat).Hand.Find(c => sim.CanPlay(seat, c.Id));
            Assert.That(Ok(sim.Apply(new PlayCardCommand(seat, card.Id, 0))), Is.True);
        }

        private static void Trim(MatchSimulation sim, SeatId seat, int count)
        {
            List<Card> hand = sim.State.GetSeat(seat).Hand;
            while (hand.Count > count) hand.RemoveAt(hand.Count - 1);
        }

        [Test]
        public void Reveal_ShowsBothRivalsForTheSameTime()
        {
            foreach (SeatId target in new[] { SeatId.RivalA, SeatId.RivalB })
            {
                MatchSimulation sim = Started();
                Assert.That(Reveal(sim, target), Is.True);
                Assert.That(sim.Items.IsSeatRevealed(SeatId.RivalA), Is.True);
                Assert.That(sim.Items.IsSeatRevealed(SeatId.RivalB), Is.True);
                Assert.That(sim.Items.IsSeatRevealed(SeatId.Partner), Is.False);
                Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
                for (int i = 0; i < 40 && sim.State.HandIndex == 0; i++) PlayAny(sim);
                Assert.That(sim.Items.IsSeatRevealed(SeatId.RivalA), Is.False);
                Assert.That(sim.Items.IsSeatRevealed(SeatId.RivalB), Is.False);
            }
        }

        [Test]
        public void Reveal_OnOwnPartnerOrWithoutAmuletStaysSingle()
        {
            MatchSimulation sim = Started();
            Assert.That(Reveal(sim, SeatId.Partner), Is.True);
            Assert.That(sim.Items.IsSeatRevealed(SeatId.Partner), Is.True);
            Assert.That(sim.Items.IsSeatRevealed(SeatId.Player), Is.False);
            Assert.That(sim.Items.IsSeatRevealed(SeatId.RivalA), Is.False);

            sim = Started(TeamId.Them);
            Assert.That(Reveal(sim, SeatId.RivalA), Is.True);
            Assert.That(sim.Items.IsSeatRevealed(SeatId.RivalB), Is.False);
            Assert.That(Block(sim, SeatId.RivalA), Is.True);
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalB), Is.EqualTo(0));
        }

        [Test]
        public void Block_HitsBothRivalsAndEndsWithEachTurn()
        {
            MatchSimulation sim = Started();
            Assert.That(Reveal(sim, SeatId.RivalA), Is.True);
            Assert.That(Block(sim, SeatId.RivalB), Is.True);
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalA), Is.EqualTo(2));
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalB), Is.EqualTo(2));
            Assert.That(sim.Items.IsSeatRevealed(SeatId.RivalA) && sim.Items.IsSeatRevealed(SeatId.RivalB), Is.True);

            PlayAny(sim);
            PlayAny(sim);
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalA), Is.EqualTo(0));
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalB), Is.EqualTo(2));
            Assert.That(sim.Items.CardBlockingSlot(TeamId.Us), Is.EqualTo(1));
            PlayAny(sim);
            PlayAny(sim);
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalB), Is.EqualTo(0));
            Assert.That(sim.Items.CardBlockingSlot(TeamId.Us), Is.EqualTo(-1));
        }

        [Test]
        public void Block_SecondRivalMustMeetTheSameConditions()
        {
            MatchSimulation sim = Started();
            Trim(sim, SeatId.RivalB, 2);
            Assert.That(Block(sim, SeatId.RivalA), Is.True);
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalA), Is.EqualTo(2));
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalB), Is.EqualTo(0));

            sim = Started();
            Trim(sim, SeatId.RivalB, 3);
            Assert.That(Block(sim, SeatId.RivalA), Is.True);
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalB), Is.EqualTo(2));

            // El rival elegido sigue necesitando 3 cartas.
            sim = Started();
            Trim(sim, SeatId.RivalB, 2);
            Assert.That(Block(sim, SeatId.RivalB), Is.False);
            Assert.That(sim.Items.BlockedCardCount(SeatId.RivalA), Is.EqualTo(0));
        }

        [Test]
        public void Block_HeldByRivalsAlsoReachesThePartner()
        {
            MatchSimulation sim = Started(TeamId.Them);
            PlayAny(sim);
            Assert.That(Ok(sim.Apply(new UseItemCommand(TeamId.Them, 0, ItemEffectKind.CardBlock,
                1, 0, true, ItemCooldownKind.PorRonda, 1).WithActivatingSeat(SeatId.RivalA))), Is.True);
            Assert.That(sim.Items.BlockedCardCount(SeatId.Player), Is.EqualTo(2));
            Assert.That(sim.Items.BlockedCardCount(SeatId.Partner), Is.EqualTo(2));
            Assert.That(sim.Items.CardBlockingSlot(TeamId.Them), Is.EqualTo(0));
            PlayAny(sim);
            var rng = new System.Random(1);
            for (int i = 0; i < 3 && sim.State.CurrentSeat == SeatId.Partner; i++)
                Assert.That(Ok(sim.Apply(EasyAiAgent.Decide(sim, SeatId.Partner, rng, true, null, true))), Is.True);
            Assert.That(sim.Items.BlockedCardCount(SeatId.Partner), Is.EqualTo(0));
        }

        private const ItemEffectKind FutureKind = (ItemEffectKind)999;

        private static List<SeatId> RegisterFuture(MatchSimulation sim, bool timed, bool? chooses = null)
        {
            var hits = new List<SeatId>();
            var effect = new SeatItemEffect
            {
                Timed = timed,
                CanAffect = (use, seat) => sim.State.GetSeat(seat).Hand.Count >= 4,
                Apply = (use, seat) => hits.Add(seat)
            };
            if (chooses.HasValue) effect.ChoosesTarget = use => chooses.Value;
            sim.RegisterSeatEffect(FutureKind, effect);
            return hits;
        }

        private static bool UseFuture(MatchSimulation sim, TeamId team = TeamId.Us)
        {
            return Ok(sim.Apply(new UseItemCommand(team, 0, FutureKind,
                1, 0, true, ItemCooldownKind.PorPartida, 1, 0, ItemEffectDurationUnit.Hands)));
        }

        [Test]
        public void AnyNewChosenSeatEffect_SpreadsWithoutExtraWiring()
        {
            MatchSimulation sim = Started();
            List<SeatId> hits = RegisterFuture(sim, true);
            Assert.That(UseFuture(sim), Is.True);
            Assert.That(sim.CanChooseSeatTarget(SeatId.Partner), Is.False);
            Assert.That(Ok(sim.Apply(new CancelItemTargetCommand())), Is.True);
            Assert.That(sim.PendingSeatUse, Is.Null);
            Assert.That(UseFuture(sim), Is.True);
            Assert.That(Ok(sim.Apply(new ChooseItemTargetCommand(SeatId.RivalB))), Is.True);
            Assert.That(hits, Is.EqualTo(new[] { SeatId.RivalB, SeatId.RivalA }));
            Assert.That(sim.Items.IsSeatAffected(FutureKind, SeatId.RivalA), Is.True);
            Assert.That(sim.Items.IsSeatAffected(FutureKind, SeatId.RivalB), Is.True);
            Assert.That(sim.Items.IsAvailable(TeamId.Us, 0), Is.False);
        }

        [Test]
        public void AnyNewAutomaticSeatEffect_SpreadsAndKeepsItsConditions()
        {
            MatchSimulation sim = Started();
            List<SeatId> hits = RegisterFuture(sim, false, false);
            Assert.That(UseFuture(sim), Is.True);
            Assert.That(hits, Is.EqualTo(new[] { SeatId.RivalA, SeatId.RivalB }));

            sim = Started();
            hits = RegisterFuture(sim, false, false);
            Trim(sim, SeatId.RivalB, 3);
            Assert.That(UseFuture(sim), Is.True);
            Assert.That(hits, Is.EqualTo(new[] { SeatId.RivalA }));

            sim = Started(TeamId.Them);
            hits = RegisterFuture(sim, false);
            PlayAny(sim);
            Assert.That(UseFuture(sim, TeamId.Them), Is.True);
            Assert.That(hits, Is.EqualTo(new[] { SeatId.Player, SeatId.Partner }));

            sim = new MatchSimulation(5);
            hits = RegisterFuture(sim, false, false);
            Assert.That(UseFuture(sim), Is.True);
            Assert.That(hits, Is.EqualTo(new[] { SeatId.RivalA }));
        }

        [Test]
        public void EveryEffectKind_IsClassifiedForSpread()
        {
            // Efectos sobre uno mismo, la mesa o todo el equipo. Si el efecto nuevo alcanza a un
            // personaje individual, registralo en MatchSimulation.RegisterBuiltInSeatEffects.
            var notPerSeat = new List<ItemEffectKind>
            {
                ItemEffectKind.None, ItemEffectKind.CaidaBonus, ItemEffectKind.CardSwap,
                ItemEffectKind.HandRefresh, ItemEffectKind.HpRecover, ItemEffectKind.CartonStrike,
                ItemEffectKind.PartnerCaidaDouble, ItemEffectKind.EvenCaidaRankBase,
                ItemEffectKind.CaptureThreeHeal, ItemEffectKind.FirstHandRankBias,
                ItemEffectKind.RankSevenKnockdownBonus, ItemEffectKind.FirstIncomingKnockdownBlock,
                ItemEffectKind.PartnerRankEcho, ItemEffectKind.TableFaceDown, ItemEffectKind.ItemBlock,
                ItemEffectKind.ItemSpreadToPartner, ItemEffectKind.StatusOnCaida, ItemEffectKind.StatusCleanse
            };
            var sim = new MatchSimulation(5);
            foreach (ItemEffectKind kind in System.Enum.GetValues(typeof(ItemEffectKind)))
                Assert.That(sim.IsSeatEffect(kind), Is.EqualTo(!notPerSeat.Contains(kind)),
                    kind + ": registralo como efecto por personaje o sumalo a esta lista.");
        }

        [Test]
        public void EveryMiniCard_HasItsBlockedMark()
        {
            string prefab = File.ReadAllText(Path.Combine(Application.dataPath,
                "Malandro/Prefabs/Combat/MatchCanvas.prefab")).Replace("\r\n", "\n");
            Assert.That(prefab.Split(new[] { "m_Name: Card Blocked Mark" }, System.StringSplitOptions.None).Length - 1,
                Is.EqualTo(15));
            StringAssert.DoesNotContain("BlockedMark: {fileID: 0}", prefab);
            for (int i = 0; i < 5; i++)
            {
                StringAssert.Contains("BlockedMark: {fileID: 930500100100101" + i + "01}", prefab);
                StringAssert.Contains("  - {fileID: 930500100100101" + i + "02}\n", prefab);
            }
        }

        [Test]
        public void Chanchito_IsWired()
        {
            string root = Application.dataPath;
            string item = File.ReadAllText(Path.Combine(root, "Items/amuletos/Chanchito.asset"));
            StringAssert.Contains("EffectKind: 17", item);
            StringAssert.Contains("PassiveAmulet: 1", item);
            StringAssert.DoesNotContain("sin efecto", item);
            Assert.That(ItemEffectMath.ClampKind(ItemEffectKind.ItemSpreadToPartner),
                Is.EqualTo(ItemEffectKind.ItemSpreadToPartner));
            StringAssert.Contains("fa5621db6cd292a4a89a6b558acd38fa",
                File.ReadAllText(Path.Combine(root, "Resources/Malandro/ContentRoster.asset")));
            StringAssert.Contains("ItemEffectKind.ItemSpreadToPartner",
                File.ReadAllText(Path.Combine(root, "Malandro/Presentation/MalandroMatchView.cs")));
            StringAssert.Contains("ItemEffectKind.ItemSpreadToPartner",
                File.ReadAllText(Path.Combine(root, "Editor/Malandro/ItemDefinitionArtEditor.cs")));
        }
    }
}
