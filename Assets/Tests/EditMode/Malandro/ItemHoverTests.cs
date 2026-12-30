using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class ItemHoverTests
    {
        private static string Source(string name)
        {
            return File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Presentation/" + name));
        }

        [Test]
        public void Hover_GrowsTenPercentAndReturns()
        {
            float p = ItemHoverMath.Advance(0f, true, 0.06f, ItemHoverMath.DefaultDurationSec);
            Assert.That(ItemHoverMath.Scale(p, ItemHoverMath.DefaultScale), Is.EqualTo(1.05f).Within(0.001f));
            p = ItemHoverMath.Advance(p, true, 1f, ItemHoverMath.DefaultDurationSec);
            Assert.That(ItemHoverMath.Scale(p, ItemHoverMath.DefaultScale), Is.EqualTo(1.1f));
            p = ItemHoverMath.Advance(p, false, 1f, ItemHoverMath.DefaultDurationSec);
            Assert.That(ItemHoverMath.Scale(p, ItemHoverMath.DefaultScale), Is.EqualTo(1f));
            Assert.That(ItemHoverMath.Advance(0f, true, 0.01f, 0f), Is.EqualTo(1f));
            Assert.That(ItemHoverMath.Scale(1f, 0.5f), Is.EqualTo(1f));
        }

        [Test]
        public void ActiveItem_DoesNotGrowUnlessItAcceptsAnotherClick()
        {
            Assert.That(ItemHoverMath.AllowsGrowth(false, false, false), Is.True);
            Assert.That(ItemHoverMath.AllowsGrowth(true, false, false), Is.False);
            Assert.That(ItemHoverMath.AllowsGrowth(true, true, false), Is.True);
            Assert.That(ItemHoverMath.AllowsGrowth(true, false, true), Is.True);

            float p = ItemHoverMath.Advance(1f, ItemHoverMath.AllowsGrowth(true, false, false),
                0.06f, ItemHoverMath.DefaultDurationSec);
            Assert.That(ItemHoverMath.Scale(p, ItemHoverMath.DefaultScale), Is.EqualTo(1.05f).Within(0.001f));
            StringAssert.Contains("slot.SetHoverGrowth(ItemHoverMath.AllowsGrowth(", Source("MalandroMatchView.cs"));
        }

        [Test]
        public void Hover_KeepsCenterWithCornerPivot()
        {
            Assert.That(ItemHoverMath.CenterShift(100f, 1.1f), Is.EqualTo(-10f).Within(0.001f));
            Assert.That(ItemHoverMath.CenterShift(0f, 1.1f), Is.EqualTo(0f));
        }

        [Test]
        public void Hover_CapturesRestPoseOnlyOnce()
        {
            string src = Source("ItemSlotView.Hover.cs");
            StringAssert.IsMatch(@"if \(!hoverApplied\)\s*\{\s*hoverBaseScale = rect\.localScale;\s*hoverBasePos = rect\.anchoredPosition;\s*\}", src);
            Assert.That(src.Split(new[] { "hoverBasePos =" }, System.StringSplitOptions.None).Length, Is.EqualTo(2));
        }

        [Test]
        public void Tooltip_StaysOnScreenAndFitsText()
        {
            Assert.That(ItemHoverMath.KeepInside(-1040f, 240f, -1000f, 1000f), Is.EqualTo(40f));
            Assert.That(ItemHoverMath.KeepInside(900f, 240f, -1000f, 1000f), Is.EqualTo(-140f));
            Assert.That(ItemHoverMath.KeepInside(0f, 240f, -1000f, 1000f), Is.EqualTo(0f));
            Assert.That(ItemHoverMath.ExtraHeight(226f, 208f), Is.EqualTo(18f));
            Assert.That(ItemHoverMath.ExtraHeight(80f, 208f), Is.EqualTo(0f));
        }

        [Test]
        public void OffTurn_FadesFrameArtAndBackground()
        {
            StringAssert.Contains("public float ItemInactiveOpacity = 0.4f;", Source("MatchUiRefs.cs"));
            StringAssert.Contains("slot.SetInactive(ui.ItemInactiveTint, ui.ItemInactiveOpacity);", Source("MalandroMatchView.cs"));
            string slot = Source("ItemSlotView.cs");
            StringAssert.Contains("FrameImage.color = frameRestColor;", slot);
            StringAssert.Contains("BackgroundImage.color = backgroundRestColor;", slot);
        }

        [Test]
        public void MatchItems_ReuseAmuletTooltipWithEditableScale()
        {
            StringAssert.Contains("public float ItemHoverScale", Source("MatchUiRefs.cs"));
            StringAssert.Contains("slot.EnableMatchHover(ui);", Source("MalandroMatchView.cs"));
            StringAssert.Contains("refs.AmuletTooltip", Source("ItemSlotView.Hover.cs"));
            StringAssert.Contains("IPointerClickHandler", Source("ItemSlotView.cs"));
        }
    }
}
