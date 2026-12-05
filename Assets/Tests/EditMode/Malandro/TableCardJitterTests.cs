using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    /// <summary>
    /// Paridad GM de jitter de mesa (animarCartaAMesa ±8; obj_cartamesa Create ±10°)
    /// y determinismo con semilla inyectable.
    /// </summary>
    public sealed class TableCardJitterTests
    {
        [Test]
        public void Disabled_ReturnsZero()
        {
            TableCardJitterRng rng = new TableCardJitterRng(42);
            TableCardJitter j = rng.Next(8f, 10f, enabled: false);
            Assert.That(j.OffsetXGm, Is.EqualTo(0f));
            Assert.That(j.OffsetYGm, Is.EqualTo(0f));
            Assert.That(j.AngleDeg, Is.EqualTo(0f));
        }

        [Test]
        public void Next_StaysWithinGmRanges()
        {
            TableCardJitterRng rng = new TableCardJitterRng(7);
            for (int i = 0; i < 200; i++)
            {
                TableCardJitter j = rng.Next(8f, 10f, enabled: true);
                Assert.That(j.OffsetXGm, Is.InRange(-8f, 8f));
                Assert.That(j.OffsetYGm, Is.InRange(-8f, 8f));
                Assert.That(j.AngleDeg, Is.InRange(-10f, 10f));
            }
        }

        [Test]
        public void SameSeed_IsDeterministic()
        {
            TableCardJitterRng a = new TableCardJitterRng(12345);
            TableCardJitterRng b = new TableCardJitterRng(12345);
            for (int i = 0; i < 20; i++)
            {
                TableCardJitter ja = a.Next(8f, 10f, true);
                TableCardJitter jb = b.Next(8f, 10f, true);
                Assert.That(ja.OffsetXGm, Is.EqualTo(jb.OffsetXGm));
                Assert.That(ja.OffsetYGm, Is.EqualTo(jb.OffsetYGm));
                Assert.That(ja.AngleDeg, Is.EqualTo(jb.AngleDeg));
            }
        }

        [Test]
        public void Reseed_RestartsSequence()
        {
            TableCardJitterRng rng = new TableCardJitterRng(99);
            TableCardJitter first = rng.Next(8f, 10f, true);
            rng.Next(8f, 10f, true);
            rng.Reseed(99);
            TableCardJitter again = rng.Next(8f, 10f, true);
            Assert.That(again.OffsetXGm, Is.EqualTo(first.OffsetXGm));
            Assert.That(again.OffsetYGm, Is.EqualTo(first.OffsetYGm));
            Assert.That(again.AngleDeg, Is.EqualTo(first.AngleDeg));
        }

        [Test]
        public void UnityLocal_FlipsGmYAndScales()
        {
            // Misma conversión que MalandroMatchView.TableJitterLocal.
            const float gmScale = 0.5f;
            TableCardJitter j = new TableCardJitter { OffsetXGm = 8f, OffsetYGm = -4f, AngleDeg = 5f };
            float ux = j.OffsetXGm * gmScale;
            float uy = -j.OffsetYGm * gmScale;
            Assert.That(ux, Is.EqualTo(4f).Within(0.0001f));
            Assert.That(uy, Is.EqualTo(2f).Within(0.0001f));
        }
    }
}
