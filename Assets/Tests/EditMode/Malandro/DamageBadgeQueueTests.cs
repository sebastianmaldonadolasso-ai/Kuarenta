using System;
using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class DamageBadgeQueueTests
    {
        private const float Duration = 0.7f;
        private const float Merge = 0.1f;
        private const float MinVisible = 0.4f;

        private static bool Push(DamageBadgeQueue q, DamageBadgeKind kind, int amount)
        {
            return q.Push(kind, amount, Duration, Merge, MinVisible);
        }

        [Test]
        public void EveryDamageReason_HasItsOwnKind()
        {
            Assert.That(DamageBadgeMath.KindFrom(HitCalloutRules.KindFromDamageReason("caída (+1 cadena)")), Is.EqualTo(DamageBadgeKind.Caida));
            Assert.That(DamageBadgeMath.KindFrom(HitCalloutRules.KindFromDamageReason("supercaída")), Is.EqualTo(DamageBadgeKind.SuperCaida));
            Assert.That(DamageBadgeMath.KindFrom(HitCalloutRules.KindFromDamageReason("limpia")), Is.EqualTo(DamageBadgeKind.Limpia));
            Assert.That(DamageBadgeMath.KindFrom(HitCalloutRules.KindFromDamageReason("veneno")), Is.EqualTo(DamageBadgeKind.Veneno));
            Assert.That(DamageBadgeMath.KindFrom(HitCalloutRules.KindFromDamageReason("ítem de cartón")), Is.EqualTo(DamageBadgeKind.Carton));
            Assert.That(DamageBadgeMath.KindFrom(HitCalloutRules.KindFromDamageReason("poder de cartón")), Is.EqualTo(DamageBadgeKind.PoderCarton));
        }

        [Test]
        public void SingleDamage_ShowsForItsFullDuration()
        {
            var q = new DamageBadgeQueue();
            Assert.That(Push(q, DamageBadgeKind.Caida, 3), Is.True);
            q.Tick(0.6f, MinVisible);
            Assert.That(q.Active, Is.True);
            q.Tick(0.2f, MinVisible);
            Assert.That(q.Active, Is.False);
        }

        [Test]
        public void SameKindTogether_IsSummed()
        {
            var q = new DamageBadgeQueue();
            Push(q, DamageBadgeKind.Veneno, 2);
            Assert.That(Push(q, DamageBadgeKind.Veneno, 2), Is.True);
            Assert.That(q.Amount, Is.EqualTo(4));
            Assert.That(q.WaitingCount, Is.EqualTo(0));
        }

        [Test]
        public void DifferentKindsTogether_AreShownInOrder()
        {
            var q = new DamageBadgeQueue();
            Push(q, DamageBadgeKind.Caida, 3);
            Assert.That(Push(q, DamageBadgeKind.Limpia, 2), Is.False);
            Assert.That(Push(q, DamageBadgeKind.Limpia, 1), Is.False);
            Assert.That(Push(q, DamageBadgeKind.Caida, 5), Is.False);
            Assert.That(q.Kind, Is.EqualTo(DamageBadgeKind.Caida));
            Assert.That(q.Amount, Is.EqualTo(3));

            Assert.That(q.Tick(0.3f, MinVisible), Is.False);
            Assert.That(q.Tick(0.2f, MinVisible), Is.True);
            Assert.That(q.Kind, Is.EqualTo(DamageBadgeKind.Limpia));
            Assert.That(q.Amount, Is.EqualTo(3));

            Assert.That(q.Tick(0.5f, MinVisible), Is.True);
            Assert.That(q.Kind, Is.EqualTo(DamageBadgeKind.Caida));
            Assert.That(q.Amount, Is.EqualTo(5));
            Assert.That(q.Remaining, Is.EqualTo(Duration).Within(0.001f));
        }

        [Test]
        public void LaterDamage_ReplacesOneAlreadySeen()
        {
            var q = new DamageBadgeQueue();
            Push(q, DamageBadgeKind.Caida, 2);
            q.Tick(0.5f, MinVisible);
            Assert.That(Push(q, DamageBadgeKind.Caida, 2), Is.True);
            Assert.That(q.Amount, Is.EqualTo(2));
        }

        [Test]
        public void Poison_WaitsForPreviousToEnd_ThenPauses()
        {
            foreach (DamageBadgeKind hit in new[] { DamageBadgeKind.Caida, DamageBadgeKind.Limpia, DamageBadgeKind.SuperCaida })
            {
                var q = new DamageBadgeQueue { PoisonPauseSec = 0.3f };
                Push(q, hit, 3);
                Assert.That(Push(q, DamageBadgeKind.Veneno, 2), Is.False);
                Assert.That(Push(q, DamageBadgeKind.Veneno, 1), Is.False);

                Assert.That(q.Tick(0.6f, MinVisible), Is.False);
                Assert.That(q.Active, Is.True);
                Assert.That(q.Kind, Is.EqualTo(hit));

                Assert.That(q.Tick(0.2f, MinVisible), Is.False);
                Assert.That(q.Active, Is.False);
                Assert.That(q.WaitingPoison, Is.EqualTo(3));

                Assert.That(q.Tick(0.1f, MinVisible), Is.False);
                Assert.That(q.Tick(0.15f, MinVisible), Is.True);
                Assert.That(q.Kind, Is.EqualTo(DamageBadgeKind.Veneno));
                Assert.That(q.Amount, Is.EqualTo(3));
                Assert.That(q.WaitingPoison, Is.EqualTo(0));
                Assert.That(q.Remaining, Is.EqualTo(Duration).Within(0.001f));
            }
        }

        [Test]
        public void PoisonPause_IsAdjustable()
        {
            var none = new DamageBadgeQueue { PoisonPauseSec = 0f };
            Push(none, DamageBadgeKind.Caida, 3);
            Push(none, DamageBadgeKind.Veneno, 2);
            Assert.That(none.Tick(0.6f, MinVisible), Is.False);
            Assert.That(none.Tick(0.2f, MinVisible), Is.True);

            var longer = new DamageBadgeQueue { PoisonPauseSec = 1f };
            Push(longer, DamageBadgeKind.Caida, 3);
            longer.Tick(0.8f, MinVisible);
            Assert.That(Push(longer, DamageBadgeKind.Veneno, 2), Is.False);
            Assert.That(longer.Tick(0.8f, MinVisible), Is.False);
            Assert.That(longer.Tick(0.2f, MinVisible), Is.True);
        }

        [Test]
        public void PoisonAlone_ShowsAtOnce()
        {
            var q = new DamageBadgeQueue();
            Assert.That(Push(q, DamageBadgeKind.Veneno, 2), Is.True);
            q.Tick(0.8f, MinVisible);
            q.Tick(1f, MinVisible);
            Assert.That(Push(q, DamageBadgeKind.Veneno, 2), Is.True);
        }

        [Test]
        public void Hits_GoBeforeWaitingPoison()
        {
            var q = new DamageBadgeQueue { PoisonPauseSec = 0.3f };
            Push(q, DamageBadgeKind.Caida, 3);
            Push(q, DamageBadgeKind.Veneno, 2);
            Push(q, DamageBadgeKind.Limpia, 2);
            Assert.That(q.Tick(0.5f, MinVisible), Is.True);
            Assert.That(q.Kind, Is.EqualTo(DamageBadgeKind.Limpia));

            q.Tick(0.8f, MinVisible);
            Assert.That(q.Active, Is.False);
            Assert.That(Push(q, DamageBadgeKind.Carton, 4), Is.True);
            Assert.That(q.Tick(0.6f, MinVisible), Is.False);
            Assert.That(q.Tick(0.5f, MinVisible), Is.True);
            Assert.That(q.Kind, Is.EqualTo(DamageBadgeKind.Veneno));
        }

        [Test]
        public void Poison_WaitsForOtherTeamsHit_ButNotForItsPoison()
        {
            var us = new DamageBadgeQueue { PoisonPauseSec = 0.3f };
            var them = new DamageBadgeQueue { PoisonPauseSec = 0.3f };
            us.Other = them;
            them.Other = us;

            Push(them, DamageBadgeKind.Caida, 3);
            Assert.That(Push(us, DamageBadgeKind.Veneno, 2), Is.False);
            Assert.That(Push(them, DamageBadgeKind.Veneno, 2), Is.False);
            them.Tick(0.8f, MinVisible);
            Assert.That(us.Tick(0.8f, MinVisible), Is.False);
            Assert.That(them.Tick(0.3f, MinVisible), Is.True);
            Assert.That(us.Tick(0.3f, MinVisible), Is.True);
        }

        [Test]
        public void Poison_WaitsForIncomingHit()
        {
            var q = new DamageBadgeQueue { HoldPoison = true };
            Assert.That(Push(q, DamageBadgeKind.Veneno, 2), Is.False);
            Assert.That(q.Tick(2f, MinVisible), Is.False);
            Assert.That(Push(q, DamageBadgeKind.Caida, 3), Is.True);
            q.HoldPoison = false;
            Assert.That(q.Tick(0.5f, MinVisible), Is.False);
            Assert.That(q.Tick(1f, MinVisible), Is.True);
            Assert.That(q.Kind, Is.EqualTo(DamageBadgeKind.Veneno));
        }

        [Test]
        public void Clear_DropsWaitingDamage()
        {
            var q = new DamageBadgeQueue();
            Push(q, DamageBadgeKind.Caida, 3);
            Push(q, DamageBadgeKind.Veneno, 2);
            q.Clear();
            Assert.That(q.Active, Is.False);
            Assert.That(q.WaitingCount, Is.EqualTo(0));
        }

        [Test]
        public void MatchCanvas_HasOneBadgePerTeamWithEveryColor()
        {
            string root = Application.dataPath;
            string prefab = File.ReadAllText(Path.Combine(root, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));
            string view = File.ReadAllText(Path.Combine(root, "Malandro/Presentation/DamageBadgeView.cs"));
            StringAssert.DoesNotContain("Poison Damage Badge", prefab);
            StringAssert.IsMatch(@"BadgeUs: \{fileID: [1-9]", prefab);
            StringAssert.IsMatch(@"BadgeThem: \{fileID: [1-9]", prefab);
            StringAssert.Contains("public bool FlipArtHorizontal;", view);
            StringAssert.Contains("public float PoisonPauseSec ", view);
            StringAssert.Contains("PoisonPauseSec", File.ReadAllText(Path.Combine(root, "Editor/Malandro/DamageBadgeViewEditor.cs")));
            Assert.That(prefab.Split(new[] { "\n  FlipArtHorizontal: " }, StringSplitOptions.None).Length - 1, Is.EqualTo(2));
            foreach (DamageBadgeKind kind in Enum.GetValues(typeof(DamageBadgeKind)))
            {
                StringAssert.Contains("public Color " + kind + "Color ", view);
                Assert.That(prefab.Split(new[] { "\n  " + kind + "Color: " }, StringSplitOptions.None).Length - 1, Is.EqualTo(2), kind.ToString());
            }
        }
    }
}
