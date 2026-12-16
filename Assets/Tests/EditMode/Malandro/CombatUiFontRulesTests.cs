using System.Collections.Generic;
using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class CombatUiFontRulesTests
    {
        private static string MatchCanvasPath
        {
            get
            {
                return Path.GetFullPath(Path.Combine(Application.dataPath, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));
            }
        }

        private static string HandCardPath
        {
            get
            {
                return Path.GetFullPath(Path.Combine(Application.dataPath, "Malandro/Prefabs/Combat/HandCard.prefab"));
            }
        }

        private static string SuperCaidaBannerPath
        {
            get
            {
                return Path.GetFullPath(Path.Combine(Application.dataPath, "Malandro/Prefabs/Combat/SuperCaidaBanner.prefab"));
            }
        }

        [Test]
        public void BangersGuid_IsStableArtFontsAsset()
        {
            Assert.That(CombatUiFontRules.BangersAssetGuid, Is.EqualTo("7f3b434cbeb3ce944a9a55ca75ee661f"));
            Assert.That(CombatUiFontRules.IsBangersFontGuid(CombatUiFontRules.BangersAssetGuid), Is.True);
            Assert.That(CombatUiFontRules.IsForbiddenBuiltinFontGuid("0000000000000000e000000000000000"), Is.True);
        }

        [Test]
        public void MatchCanvas_AllTextFontsAreBangers()
        {
            Assert.That(File.Exists(MatchCanvasPath), Is.True);
            string yaml = File.ReadAllText(MatchCanvasPath);
            // Banner Label vive en SuperCaidaBanner.prefab (nested), no inline en MatchCanvas.
            StringAssert.Contains("m_Name: Limpia Label", yaml);
            List<string> bad = CombatUiFontRules.FindNonBangersFontLines(yaml);
            Assert.That(bad, Is.Empty, CombatUiFontRules.FormatFontFailure(bad));
        }

        [Test]
        public void SuperCaidaBanner_BannerLabelFontIsBangers()
        {
            Assert.That(File.Exists(SuperCaidaBannerPath), Is.True);
            string yaml = File.ReadAllText(SuperCaidaBannerPath);
            StringAssert.Contains("m_Name: Banner Label", yaml);
            List<string> bad = CombatUiFontRules.FindNonBangersFontLines(yaml);
            Assert.That(bad, Is.Empty, CombatUiFontRules.FormatFontFailure(bad));
        }

        [Test]
        public void HandCard_HoldBannerFontsAreBangers()
        {
            Assert.That(File.Exists(HandCardPath), Is.True);
            List<string> bad = CombatUiFontRules.FindNonBangersFontLines(File.ReadAllText(HandCardPath));
            Assert.That(bad, Is.Empty, CombatUiFontRules.FormatFontFailure(bad));
        }

        [Test]
        public void FormatFontFailure_MentionsBangers()
        {
            List<string> bad = new List<string> { "m_Font: {fileID: 10102, guid: 0000000000000000e000000000000000, type: 0}" };
            StringAssert.Contains("Bangers-Custom", CombatUiFontRules.FormatFontFailure(bad));
        }
    }
}
