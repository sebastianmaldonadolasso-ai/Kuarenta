using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class RivalItemSlotTests
    {
        private static string Read(string path)
        {
            return File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/" + path));
        }

        [Test]
        public void MatchCanvas_HasTwoWiredRivalSlots()
        {
            string yaml = Read("Prefabs/Combat/MatchCanvas.prefab");
            for (int i = 0; i < 2; i++)
            {
                StringAssert.Contains("m_Name: Rival Powerup " + i, yaml);
                StringAssert.Contains("RivalItemSlot" + i + ": {fileID:", yaml);
                StringAssert.DoesNotContain("RivalItemSlot" + i + ": {fileID: 0}", yaml);
            }
            Assert.That(yaml.Split(new[] { "RivalSide: 1" }, System.StringSplitOptions.None).Length - 1,
                Is.GreaterThanOrEqualTo(7)); // 5 amuletos + 2 slots
        }

        [Test]
        public void RivalSlots_LightUpOnlyOnARivalsTurn()
        {
            Assert.That(ItemCooldownMath.RivalHasTurnForItems(SeatId.RivalA, false), Is.True);
            Assert.That(ItemCooldownMath.RivalHasTurnForItems(SeatId.RivalB, false), Is.True);
            Assert.That(ItemCooldownMath.RivalHasTurnForItems(SeatId.Player, false), Is.False);
            Assert.That(ItemCooldownMath.RivalHasTurnForItems(SeatId.Partner, false), Is.False);
            Assert.That(ItemCooldownMath.RivalHasTurnForItems(SeatId.RivalA, true), Is.False);
        }

        [Test]
        public void RivalSlots_ShowLoadoutWithoutClick()
        {
            string view = Read("Presentation/MalandroMatchView.cs");
            StringAssert.Contains("if (!rival) slot.UseClicked += OnItemSlotUseClicked;", view);
            StringAssert.Contains("rival ? RivalItemAt((int)slotId)", view);
            StringAssert.Contains("slot.EnableMatchHover(ui);", view);
            string slot = Read("Presentation/ItemSlotView.cs");
            StringAssert.Contains("if (!Application.isPlaying || RivalSide) return;", slot);
            StringAssert.Contains("team.RivalLoadout()", slot);
        }
    }
}
