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
