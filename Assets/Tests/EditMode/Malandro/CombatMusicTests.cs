using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class CombatMusicTests
    {
        [Test]
        public void LowHealth_StartsAtTen()
        {
            Assert.IsFalse(CombatMusicMath.IsLowHealth(11, CombatMusicMath.DefaultLowHealth));
            Assert.IsTrue(CombatMusicMath.IsLowHealth(10, CombatMusicMath.DefaultLowHealth));
            Assert.IsTrue(CombatMusicMath.IsLowHealth(3, CombatMusicMath.DefaultLowHealth));
            Assert.IsTrue(CombatMusicMath.IsLowHealth(15, 15));
        }

        [Test]
        public void PickTrack_AvoidsRepeating()
        {
            Assert.AreEqual(-1, CombatMusicMath.PickTrack(0, -1, 5));
            Assert.AreEqual(0, CombatMusicMath.PickTrack(1, 0, 5));
            for (int previous = 0; previous < 3; previous++)
                for (int roll = 0; roll < 10; roll++)
                {
                    int pick = CombatMusicMath.PickTrack(3, previous, roll);
                    Assert.AreNotEqual(previous, pick);
                    Assert.That(pick, Is.InRange(0, 2));
                }
            Assert.AreEqual(2, CombatMusicMath.PickTrack(3, -1, 2));
        }

        [Test]
        public void Crossfade_MovesBothWays()
        {
            float mix = CombatMusicMath.MoveTowards(0f, 1f, 1f, 0.25f);
            Assert.AreEqual(0.25f, mix, 0.0001f);
            Assert.AreEqual(1f, CombatMusicMath.MoveTowards(mix, 1f, 1f, 5f));
            Assert.AreEqual(0f, CombatMusicMath.MoveTowards(mix, 0f, 1f, 0.25f), 0.0001f);
            Assert.AreEqual(1f, CombatMusicMath.MoveTowards(0f, 1f, 0f, 0f));

            float normal, low;
            CombatMusicMath.Gains(0.25f, out normal, out low);
            Assert.AreEqual(0.75f, normal, 0.0001f);
            Assert.AreEqual(0.25f, low, 0.0001f);
        }

        [Test]
        public void Resync_OnlyWhenDrifted()
        {
            double target;
            Assert.IsFalse(CombatMusicMath.TryResync(50.0, 150.0, 50.01, 150.0, out target));
            Assert.IsFalse(CombatMusicMath.TryResync(0.005, 150.0, 149.995, 150.0, out target));
            Assert.IsFalse(CombatMusicMath.TryResync(149.995, 150.0, 0.005, 150.0, out target));

            Assert.IsTrue(CombatMusicMath.TryResync(0.2, 150.0, 0.1, 150.1, out target));
            Assert.AreEqual(0.2, target, 0.0001);
            // La guía está en la cola sobrante: se espera a que reinicie.
            Assert.IsFalse(CombatMusicMath.TryResync(150.05, 150.1, 0.05, 150.0, out target));
            Assert.IsTrue(CombatMusicMath.TryResync(0.05, 150.1, 0.15, 150.0, out target));
        }

        [Test]
        public void Settings_HaveTrackPair()
        {
            string yaml = File.ReadAllText(Path.Combine(
                Application.dataPath, "Resources/Malandro/CombatMusicSettings.asset"));
            StringAssert.Contains("Malandro.Presentation.CombatMusicSettings", yaml);
            StringAssert.Contains("Normal: {fileID: 8300000", yaml);
            StringAssert.Contains("LowHealth: {fileID: 8300000", yaml);
        }
    }
}
