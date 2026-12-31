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
            Assert.That(Push(q, DamageBadgeKind.Veneno, 2), Is.False);
            Assert.That(Push(q, DamageBadgeKind.Veneno, 1), Is.False);
            Assert.That(Push(q, DamageBadgeKind.Caida, 5), Is.False);
            Assert.That(q.Kind, Is.EqualTo(DamageBadgeKind.Caida));
            Assert.That(q.Amount, Is.EqualTo(3));

            Assert.That(q.Tick(0.3f, MinVisible), Is.False);
            Assert.That(q.Tick(0.2f, MinVisible), Is.True);
            Assert.That(q.Kind, Is.EqualTo(DamageBadgeKind.Veneno));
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
            Push(q, DamageBadgeKind.Veneno, 2);
            q.Tick(0.5f, MinVisible);
            Assert.That(Push(q, DamageBadgeKind.Veneno, 2), Is.True);
            Assert.That(q.Amount, Is.EqualTo(2));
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
            Assert.That(prefab.Split(new[] { "\n  FlipArtHorizontal: " }, StringSplitOptions.None).Length - 1, Is.EqualTo(2));
            foreach (DamageBadgeKind kind in Enum.GetValues(typeof(DamageBadgeKind)))
            {
                StringAssert.Contains("public Color " + kind + "Color ", view);
                Assert.That(prefab.Split(new[] { "\n  " + kind + "Color: " }, StringSplitOptions.None).Length - 1, Is.EqualTo(2), kind.ToString());
            }
        }
    }
}
