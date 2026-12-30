using System.Collections.Generic;
using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class MatchFxRefsRulesTests
    {
        private static string PrefabPath
        {
            get
            {
                return Path.GetFullPath(Path.Combine(Application.dataPath, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));
            }
        }

        [Test]
        public void GraphicVisible_RequiresActiveGoAndEnabledComponent()
        {
            Assert.That(MatchFxRefsRules.IsGraphicVisible(true, true), Is.True);
            Assert.That(MatchFxRefsRules.IsGraphicVisible(true, false), Is.False);
            Assert.That(MatchFxRefsRules.IsGraphicVisible(false, true), Is.False);
        }

        [Test]
        public void FxOverlaySortsAboveHud_RequiresOverrideAndHigherOrder()
        {
            Assert.That(MatchFxRefsRules.FxOverlaySortsAboveHud(true, 100, 0), Is.True);
            Assert.That(MatchFxRefsRules.FxOverlaySortsAboveHud(false, 100, 0), Is.False);
            Assert.That(MatchFxRefsRules.FxOverlaySortsAboveHud(true, 0, 0), Is.False);
            Assert.That(MatchFxMath.DefaultFxOverlaySortingOrder, Is.EqualTo(100));
        }

        [Test]
        public void MatchCanvas_FxOverlay_HasOverrideSortingAbovePiles()
        {
            Assert.That(System.IO.File.Exists(PrefabPath), Is.True);
            string yaml = System.IO.File.ReadAllText(PrefabPath);
            StringAssert.Contains("m_Name: FX Overlay", yaml);
            StringAssert.Contains("MatchFxOverlayRootView", yaml);
            StringAssert.Contains("m_OverrideSorting: 1", yaml);
            StringAssert.Contains("m_SortingOrder: 100", yaml);
            StringAssert.Contains("SortingOrder: 100", yaml);
            StringAssert.Contains("FxOverlayLayer:", yaml);

            // FX Overlay debe aparecer después de Pile Us en m_Children (hermano más al frente),
            // y Cursor al final (sorting 1000 propio).
            int childrenIdx = yaml.IndexOf("m_Name: MatchCanvas", System.StringComparison.Ordinal);
            Assert.That(childrenIdx, Is.GreaterThanOrEqualTo(0));
            int listIdx = yaml.IndexOf("m_Children:", childrenIdx, System.StringComparison.Ordinal);
            // Root gained more siblings (F5 seats, etc.); keep a wide window past Pile Us → FX → Cursor.
            string block = yaml.Substring(listIdx, System.Math.Min(2000, yaml.Length - listIdx));
            int pileUs = block.IndexOf("3555042042335137434", System.StringComparison.Ordinal);
            int fx = block.IndexOf("7201001001001004002", System.StringComparison.Ordinal);
            int cursor = block.IndexOf("7020689223804168567", System.StringComparison.Ordinal);
            Assert.That(pileUs, Is.GreaterThanOrEqualTo(0), "Pile Us en children");
            Assert.That(fx, Is.GreaterThan(pileUs), "FX Overlay después de Pile Us");
            Assert.That(cursor, Is.GreaterThan(fx), "Cursor después de FX Overlay");
        }

        [Test]
        public void Cursor_KeepsPrefabSize()
        {
            string view = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Presentation/MalandroMatchView.cs"));
            StringAssert.Contains("cursorRect.position = screen;", view);
            StringAssert.DoesNotContain("cursorRect.sizeDelta", view);
        }

        [Test]
        public void MissingRequiredRefs_ListsAbsent()
        {
            Dictionary<string, bool> present = new Dictionary<string, bool>
            {
                { "FxOverlayRoot", true },
                { "FxSuperCaidaBanner", true },
                { "FxBannerBg", true },
                { "FxBannerPortrait", false },
                { "FxBannerFrame", true },
                { "FxBannerLabel", true },
                { "FxCaidaImage", false },
                { "FxLimpiaRoot", true },
                { "FxLimpiaLabel", true }
            };
            List<string> missing = MatchFxRefsRules.MissingRequiredRefs(present);
            CollectionAssert.Contains(missing, "FxBannerPortrait");
            CollectionAssert.Contains(missing, "FxCaidaImage");
            StringAssert.Contains("FxBannerPortrait", MatchFxRefsRules.FormatMissingMessage(missing));
        }

        [Test]
        public void MatchCanvasPrefab_DeclaresRequiredFxNodesAndRefFields()
        {
            Assert.That(File.Exists(PrefabPath), Is.True);
            string yaml = File.ReadAllText(PrefabPath);
            for (int i = 0; i < MatchFxRefsRules.RequiredFxNodeNames.Length; i++)
                StringAssert.Contains("m_Name: " + MatchFxRefsRules.RequiredFxNodeNames[i], yaml);

            StringAssert.Contains("FxOverlayRoot:", yaml);
            StringAssert.Contains("FxSuperCaidaBanner:", yaml);
            StringAssert.Contains("FxCaidaImage:", yaml);
            StringAssert.Contains("FxLimpiaRoot:", yaml);
            StringAssert.Contains("FxBannerBg:", yaml);
        }

        [Test]
        public void MatchCanvasPrefab_FxGraphicsEnabledInYaml()
        {
            // Regresión: Image/Text de FX no pueden quedar m_Enabled: 0 (invisible aunque SetActive).
            string yaml = File.ReadAllText(PrefabPath);
            string[] fxImageIds =
            {
                "7201001001001004044", // VFX Caida
                "7201001001001004064"  // Limpia Label
            };
            for (int i = 0; i < fxImageIds.Length; i++)
            {
                string id = fxImageIds[i];
                int idx = yaml.IndexOf("--- !u!114 &" + id);
                Assert.That(idx, Is.GreaterThanOrEqualTo(0), "missing " + id);
                int enabledIdx = yaml.IndexOf("m_Enabled:", idx);
                Assert.That(enabledIdx, Is.GreaterThan(idx));
                string line = yaml.Substring(enabledIdx, 14);
                StringAssert.Contains("m_Enabled: 1", line, "FX graphic " + id + " must be enabled");
            }
        }

        [Test]
        public void SuperCaidaBannerPrefab_BannerGraphicsEnabledInYaml()
        {
            string bannerPath = Path.GetFullPath(Path.Combine(
                Application.dataPath, "Malandro/Prefabs/Combat/SuperCaidaBanner.prefab"));
            Assert.That(File.Exists(bannerPath), Is.True);
            string yaml = File.ReadAllText(bannerPath);
            string[] ids =
            {
                "81021001001001014", // Banner BG
                "81021001001001034", // Banner Frame
                "81021001001001074"  // Banner Label
            };
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                int idx = yaml.IndexOf("--- !u!114 &" + id);
                Assert.That(idx, Is.GreaterThanOrEqualTo(0), "missing " + id);
                int enabledIdx = yaml.IndexOf("m_Enabled:", idx);
                Assert.That(enabledIdx, Is.GreaterThan(idx));
                string line = yaml.Substring(enabledIdx, 14);
                StringAssert.Contains("m_Enabled: 1", line, "Banner graphic " + id + " must be enabled");
            }
        }

        [Test]
        public void RoundWithKnockdownAndLimpia_AdvancesAndOrdersFx()
        {
            // Caída: FX antes de captura (pendingKnockdown). Limpia: diferida tras motion.
            bool[] limpia = { false, true, false };
            bool[] knockdown = { true, false, true };
            string reason;
            bool ok = PresentationResolveGate.SimulateRoundNeverStalls(
                playCount: 3,
                deferredLimpiaPerPlay: limpia,
                pendingKnockdownPerPlay: knockdown,
                turnPauseSec: 0.8f,
                stepSec: 0.1f,
                watchdogSec: 20f,
                stuckReason: out reason);
            Assert.That(ok, Is.True, reason ?? "stall");

            // Contrato de visibilidad al mostrar VFX.
            Assert.That(MatchFxRefsRules.IsGraphicVisible(true, true), Is.True);
            Assert.That(MatchFxMath.CaptureWaitsForKnockdownFx(true), Is.True);
            Assert.That(MatchFxMath.CaptureWaitsForKnockdownFx(false), Is.False);
        }
    }
}
