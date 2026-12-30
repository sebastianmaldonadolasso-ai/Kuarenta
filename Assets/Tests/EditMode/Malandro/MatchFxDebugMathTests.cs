using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class MatchFxDebugMathTests
    {
        [Test]
        public void MatchCanvas_FxDebugMenu_DeclaresFourSeatButtons()
        {
            string path = Path.Combine(Application.dataPath, "Malandro/Prefabs/Combat/MatchCanvas.prefab");
            Assert.That(File.Exists(path), Is.True);
            string yaml = File.ReadAllText(path);
            StringAssert.Contains("Super Caida Jugador Button", yaml);
            StringAssert.Contains("Super Caida Companero Button", yaml);
            StringAssert.Contains("Super Caida Rival1 Button", yaml);
            StringAssert.Contains("Super Caida Rival2 Button", yaml);
            StringAssert.Contains("SuperCaidaPlayerButton:", yaml);
            StringAssert.Contains("StatusLabel:", yaml);
            StringAssert.Contains("Randomizar Items Button", yaml);
            StringAssert.Contains("RandomizeItemsButton:", yaml);

            string menuSrc = File.ReadAllText(
                Path.Combine(Application.dataPath, "Malandro/Presentation/MatchFxDebugMenu.cs"));
            StringAssert.Contains("Application.isPlaying", menuSrc);
            StringAssert.Contains("DebugRandomizeLocalMatchItems", menuSrc);
            StringAssert.DoesNotContain("ItemSlot0 =", menuSrc);
            StringAssert.DoesNotContain("SetItemSlot", menuSrc);

            string viewSrc = File.ReadAllText(
                Path.Combine(Application.dataPath, "Malandro/Presentation/MalandroMatchView.cs"));
            StringAssert.Contains("SetPlayMatchOverride", viewSrc);
            StringAssert.DoesNotContain("SetItemSlot", viewSrc);

            string slotSrc = File.ReadAllText(
                Path.Combine(Application.dataPath, "Malandro/Presentation/ItemSlotView.cs"));
            StringAssert.Contains("if (!Application.isPlaying) return;", slotSrc);
            StringAssert.Contains("playMatchOverride", slotSrc);
        }

        [Test]
        public void SortingOrder_AboveEffectsBelowCursor()
        {
            int order = MatchFxDebugMath.ResolveSortingOrder(
                MatchFxDebugMath.DefaultSortingOrder, MatchFxMath.DefaultFxOverlaySortingOrder);
            Assert.That(order, Is.EqualTo(MatchFxDebugMath.DefaultSortingOrder));
            Assert.That(MatchFxDebugMath.ResolveCursorSortingOrder(1000, order), Is.EqualTo(1000));

            order = MatchFxDebugMath.ResolveSortingOrder(900, 1500);
            Assert.That(order, Is.GreaterThan(1500));
            Assert.That(MatchFxDebugMath.ResolveCursorSortingOrder(1000, order), Is.GreaterThan(order));
        }

        [Test]
        public void MatchCanvas_FxDebugMenu_HasOwnCanvasAndRaycaster()
        {
            string yaml = File.ReadAllText(Path.Combine(
                Application.dataPath, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));
            int start = yaml.IndexOf("--- !u!223 &8101001001001006004");
            int end = yaml.IndexOf("--- !u!1 &8101001001001006011");
            Assert.That(start, Is.GreaterThanOrEqualTo(0));
            string block = yaml.Substring(start, end - start);
            StringAssert.Contains("m_OverrideSorting: 1", block);
            StringAssert.Contains("m_SortingOrder: " + MatchFxDebugMath.DefaultSortingOrder, block);
            StringAssert.Contains("UnityEngine.UI.GraphicRaycaster", block);
        }

        [Test]
        public void SeatForRole_MapsTeamSlots()
        {
            Assert.That(MatchFxDebugMath.SeatForRole(MatchFxDebugSeatRole.Player), Is.EqualTo(SeatId.Player));
            Assert.That(MatchFxDebugMath.SeatForRole(MatchFxDebugSeatRole.Partner), Is.EqualTo(SeatId.Partner));
            Assert.That(MatchFxDebugMath.SeatForRole(MatchFxDebugSeatRole.Rival1), Is.EqualTo(SeatId.RivalA));
            Assert.That(MatchFxDebugMath.SeatForRole(MatchFxDebugSeatRole.Rival2), Is.EqualTo(SeatId.RivalB));
        }

        [Test]
        public void ButtonLabels_MatchRequestedCopy()
        {
            Assert.That(MatchFxDebugMath.ButtonLabel(MatchFxDebugSeatRole.Player), Is.EqualTo("Super caída jugador"));
            Assert.That(MatchFxDebugMath.ButtonLabel(MatchFxDebugSeatRole.Partner), Is.EqualTo("Super caída compañero"));
            Assert.That(MatchFxDebugMath.ButtonLabel(MatchFxDebugSeatRole.Rival1), Is.EqualTo("Super caída (Rival 1)"));
            Assert.That(MatchFxDebugMath.ButtonLabel(MatchFxDebugSeatRole.Rival2), Is.EqualTo("Super caída (Rival 2)"));
        }

        [Test]
        public void HasBannerArt_RequiresCharacterAndSomeArt()
        {
            Assert.That(MatchFxDebugMath.HasBannerArt(false, true, true, true, true), Is.False);
            Assert.That(MatchFxDebugMath.HasBannerArt(true, false, false, false, false), Is.False);
            Assert.That(MatchFxDebugMath.HasBannerArt(true, true, false, false, false), Is.True);
            Assert.That(MatchFxDebugMath.HasBannerArt(true, false, true, false, false), Is.True);
            Assert.That(MatchFxDebugMath.HasBannerArt(true, false, false, false, true), Is.True);
        }

        [Test]
        public void ChooseBannerSource_CastWinsLikePortraits()
        {
            Assert.That(
                MatchFxDebugMath.ChooseBannerSource(true, true, true, true, true),
                Is.EqualTo(MatchFxDebugBannerSource.CastCharacter));
            Assert.That(
                MatchFxDebugMath.ChooseBannerSource(true, false, true, true, true),
                Is.EqualTo(MatchFxDebugBannerSource.CastCharacter));
        }

        [Test]
        public void ChooseBannerSource_EmptySeat_PrefersPreviewThenLibrary()
        {
            // Rival 1 vacío + PreviewCharacter Tío → ficha visible del panel.
            Assert.That(
                MatchFxDebugMath.ChooseBannerSource(false, false, false, true, true),
                Is.EqualTo(MatchFxDebugBannerSource.SeatPreviewCharacter));
            // Sin PreviewCharacter pero con Panel de library.
            Assert.That(
                MatchFxDebugMath.ChooseBannerSource(false, false, false, false, true),
                Is.EqualTo(MatchFxDebugBannerSource.LibraryLegacySprite));
            Assert.That(
                MatchFxDebugMath.ChooseBannerSource(false, false, false, false, false),
                Is.EqualTo(MatchFxDebugBannerSource.None));
        }

        [Test]
        public void ChooseBannerSource_CastWithoutArt_StillCast()
        {
            Assert.That(
                MatchFxDebugMath.ChooseBannerSource(true, false, false, true, true),
                Is.EqualTo(MatchFxDebugBannerSource.CastCharacter));
            Assert.That(
                SeatPortraitResolveMath.Choose(true, false, false, true),
                Is.EqualTo(SeatPortraitArtSource.ClearFallback));
        }

        [Test]
        public void HasPlayableBanner_LibraryLegacyUsesVisual()
        {
            Assert.That(
                MatchFxDebugMath.HasPlayableBanner(MatchFxDebugBannerSource.LibraryLegacySprite, false, true),
                Is.True);
            Assert.That(
                MatchFxDebugMath.HasPlayableBanner(MatchFxDebugBannerSource.SeatPreviewCharacter, true, false),
                Is.True);
            Assert.That(
                MatchFxDebugMath.HasPlayableBanner(MatchFxDebugBannerSource.None, true, true),
                Is.False);
        }

        [Test]
        public void StatusMessage_ClearWhenMissing()
        {
            StringAssert.Contains("sin personaje visible", MatchFxDebugMath.StatusMessage(MatchFxDebugSeatRole.Rival1, false, false));
            StringAssert.Contains("sin MasterArt", MatchFxDebugMath.StatusMessage(MatchFxDebugSeatRole.Partner, true, false));
            Assert.That(MatchFxDebugMath.StatusMessage(MatchFxDebugSeatRole.Player, true, true), Is.Empty);
        }

        [Test]
        public void PartnerRole_IsUsSeatB()
        {
            Assert.That(MatchCastMath.SeatFor(TeamId.Us, TeamSlot.B), Is.EqualTo(MatchFxDebugMath.SeatForRole(MatchFxDebugSeatRole.Partner)));
            Assert.That(MatchCastMath.SeatFor(TeamId.Them, TeamSlot.A), Is.EqualTo(MatchFxDebugMath.SeatForRole(MatchFxDebugSeatRole.Rival1)));
        }
    }
}
