using System.Collections.Generic;
using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class NewRoundBannerTests
    {
        private static readonly NewRoundBannerTiming Timing = new NewRoundBannerTiming
        {
            DimIn = 1f, TextIn = 1f, Hold = 2f, TextOut = 1f, DimOut = 1f
        };

        private static List<MatchEvent> PlayAny(MatchSimulation sim)
        {
            SeatState seat = sim.State.GetSeat(sim.State.CurrentSeat);
            sim.State.Hp[0] = sim.State.Hp[1] = 40;
            return sim.Apply(new PlayCardCommand(seat.Id, seat.Hand[0].Id, 0));
        }

        private static void AssertLayers(float elapsed, float dim, float text)
        {
            float d, t;
            NewRoundBannerMath.Evaluate(Timing, elapsed, out d, out t);
            Assert.That(d, Is.EqualTo(dim).Within(0.001f), "dim at " + elapsed);
            Assert.That(t, Is.EqualTo(text).Within(0.001f), "text at " + elapsed);
        }

        [Test]
        public void Shows_OnlyWhenTheRoundEnds()
        {
            var sim = new MatchSimulation(5);
            for (int i = 1; i < 40; i++)
                Assert.That(NewRoundBannerMath.ShouldShow(PlayAny(sim), false), Is.False, "play " + i);
            List<MatchEvent> last = PlayAny(sim);
            Assert.That(sim.State.RoundNumber, Is.EqualTo(2));
            Assert.That(NewRoundBannerMath.ShouldShow(last, false), Is.True);
            Assert.That(NewRoundBannerMath.ShouldShow(last, true), Is.False);
        }

        [Test]
        public void Layers_FollowDimTextHoldAndBack()
        {
            Assert.That(Timing.Total, Is.EqualTo(6f));
            AssertLayers(0f, 0f, 0f);
            AssertLayers(0.5f, 0.5f, 0f);
            AssertLayers(1.5f, 1f, 0.5f);
            AssertLayers(3f, 1f, 1f);
            AssertLayers(4.5f, 1f, 0.5f);
            AssertLayers(5.5f, 0.5f, 0f);
            AssertLayers(6f, 0f, 0f);
            Assert.That(NewRoundBannerMath.FullyDimmed(Timing, 0.9f), Is.False);
            Assert.That(NewRoundBannerMath.FullyDimmed(Timing, 1f), Is.True);
        }

        [Test]
        public void MatchCanvas_HasEditableBanner()
        {
            string yaml = File.ReadAllText(Path.Combine(
                Application.dataPath, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));
            StringAssert.Contains("m_Name: New Round Banner", yaml);
            StringAssert.Contains("Malandro.Presentation.NewRoundBannerView", yaml);
            StringAssert.Contains("Malandro.Flow.LocalizedUiText", yaml);
            StringAssert.DoesNotContain("NewRoundBanner: {fileID: 0}", yaml);
            StringAssert.Contains("NewRoundBanner: {fileID:", yaml);
        }
    }
}
