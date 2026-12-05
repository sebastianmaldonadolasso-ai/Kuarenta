using System;
using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class CaptureCollectMathTests
    {
        [Test]
        public void EqualCapture_PrimaryFirst_ThenAscendingChain()
        {
            Guid primary = Guid.NewGuid();
            Guid six = Guid.NewGuid();
            Guid seven = Guid.NewGuid();
            Guid eleven = Guid.NewGuid();

            // Mesa desordenada: 11, 5, 7, 6 — jugó 5.
            List<Guid> ids = new List<Guid> { eleven, primary, seven, six };
            List<int> ranks = new List<int> { 11, 5, 7, 6 };

            List<Guid> ordered = CaptureCollectMath.OrderCollectCardIds(5, ids, ranks);
            Assert.That(ordered.Count, Is.EqualTo(4));
            Assert.That(ordered[0], Is.EqualTo(primary));
            Assert.That(ordered[1], Is.EqualTo(six));
            Assert.That(ordered[2], Is.EqualTo(seven));
            Assert.That(ordered[3], Is.EqualTo(eleven));
        }

        [Test]
        public void SumCapture_TargetsFirstAscending_ThenChain()
        {
            Guid three = Guid.NewGuid();
            Guid four = Guid.NewGuid();
            Guid eleven = Guid.NewGuid();
            Guid twelve = Guid.NewGuid();

            // Suma 3+4=7, arrastre 11,12. Jugó 7.
            List<Guid> ids = new List<Guid> { twelve, three, eleven, four };
            List<int> ranks = new List<int> { 12, 3, 11, 4 };

            List<Guid> ordered = CaptureCollectMath.OrderCollectCardIds(7, ids, ranks);
            Assert.That(ordered.Count, Is.EqualTo(4));
            Assert.That(ordered[0], Is.EqualTo(three));
            Assert.That(ordered[1], Is.EqualTo(four));
            Assert.That(ordered[2], Is.EqualTo(eleven));
            Assert.That(ordered[3], Is.EqualTo(twelve));
        }

        [Test]
        public void StopAndImpactPauses_MatchScaledGmFrames()
        {
            Assert.That(CaptureCollectMath.DefaultStopPauseSec, Is.EqualTo((8f / 60f) * 0.4f).Within(0.0001f));
            Assert.That(CaptureCollectMath.DefaultImpactPauseSec, Is.EqualTo((20f / 60f) * 0.4f).Within(0.0001f));
        }

        [Test]
        public void SequenceIndex_MatchesCaptureRulesOrder()
        {
            Assert.That(CaptureCollectMath.SequenceIndex(1), Is.EqualTo(0));
            Assert.That(CaptureCollectMath.SequenceIndex(7), Is.EqualTo(6));
            Assert.That(CaptureCollectMath.SequenceIndex(11), Is.EqualTo(7));
            Assert.That(CaptureCollectMath.CompareBySequenceAscending(11, 7), Is.GreaterThan(0));
        }
    }
}
