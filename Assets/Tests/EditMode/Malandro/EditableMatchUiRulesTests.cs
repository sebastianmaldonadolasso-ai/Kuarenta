using System.Collections.Generic;
using Malandro.Core;
using NUnit.Framework;

namespace Malandro.Tests
{
    public sealed class EditableMatchUiRulesTests
    {
        [Test]
        public void RequiredVisualNodes_IncludeSeatChromeAndScores()
        {
            CollectionAssert.Contains(EditableMatchUiRules.RequiredVisualNodeNames, "Seat Partner Back");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredVisualNodeNames, "Seat RivalA Back");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredVisualNodeNames, "Score Us");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredVisualNodeNames, "Pile Us");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredVisualNodeNames, "Pile Them");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredVisualNodeNames, "Carton Power Bar Us");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredVisualNodeNames, "Carton Power Bar Them");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredVisualNodeNames, "Powerup 0");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredVisualNodeNames, "Powerup 1");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredVisualNodeNames, "Damage Badge Us");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredVisualNodeNames, "Hit Callout Them");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredVisualNodeNames, "Chromatic Overlay");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredSeatChildNames, "Portrait Mask");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredSeatChildNames, "Light");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredSeatChildNames, "Arrow");
            CollectionAssert.Contains(EditableMatchUiRules.RequiredSeatChildNames, "Think");
        }

        [Test]
        public void MissingRequired_ReportsAbsentSeatBack()
        {
            List<string> present = new List<string>
            {
                "MatchCanvas", "Arena Floor", "Arena Table", "Score Us", "Score Them", "Pile Us", "Pile Them",
                "Seat Partner", "Seat RivalA", "Seat RivalB",
                "Playable 3x3", "Hand cards", "Hold Slot Marker", "Cursor", "Card flights", "FX Overlay",
                "VFX Caida", "Limpia Root",
                "Damage Badge Us", "Damage Badge Them", "Hit Callout Us", "Hit Callout Them", "Chromatic Overlay"
            };
            List<string> missing = EditableMatchUiRules.MissingRequired(present);
            CollectionAssert.Contains(missing, "Seat Partner Back");
            CollectionAssert.Contains(missing, "Seat RivalA Back");
            CollectionAssert.Contains(missing, "Seat RivalB Back");
        }

        [Test]
        public void AllowedRuntimeNames_OnlyCardsAndEphemeralFx()
        {
            Assert.That(EditableMatchUiRules.IsAllowedRuntimeVisualName("Card 5♥"), Is.True);
            Assert.That(EditableMatchUiRules.IsAllowedRuntimeVisualName("Table card 3♦"), Is.True);
            Assert.That(EditableMatchUiRules.IsAllowedRuntimeVisualName("Flight"), Is.True);
            Assert.That(EditableMatchUiRules.IsAllowedRuntimeVisualName("Pile card 0"), Is.True);
            Assert.That(EditableMatchUiRules.IsAllowedRuntimeVisualName("FlipRoot"), Is.True);
            Assert.That(EditableMatchUiRules.IsAllowedRuntimeVisualName("Back"), Is.True);
            Assert.That(EditableMatchUiRules.IsAllowedRuntimeVisualName("Limpia Particle 0"), Is.True);
            Assert.That(EditableMatchUiRules.IsAllowedRuntimeVisualName("Seat Partner Back"), Is.False);
            Assert.That(EditableMatchUiRules.IsAllowedRuntimeVisualName("Light"), Is.False);
            Assert.That(EditableMatchUiRules.IsAllowedRuntimeVisualName("FX Overlay"), Is.False);
            Assert.That(EditableMatchUiRules.IsAllowedRuntimeVisualName("Card flights"), Is.False);
            Assert.That(EditableMatchUiRules.IsAllowedRuntimeVisualName("Banner Label"), Is.False);
        }
    }
}
