using System.Collections.Generic;
using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class SuperCaidaBannerPrefabTests
    {
        private static string BannerPrefabPath
        {
            get
            {
                return Path.GetFullPath(Path.Combine(
                    Application.dataPath, "Malandro/Prefabs/Combat/SuperCaidaBanner.prefab"));
            }
        }

        private static string CanvasPrefabPath
        {
            get
            {
                return Path.GetFullPath(Path.Combine(
                    Application.dataPath, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));
            }
        }

        [Test]
        public void SuperCaidaBannerPrefab_DeclaresEditableLayers()
        {
            Assert.That(File.Exists(BannerPrefabPath), Is.True, "Falta SuperCaidaBanner.prefab");
            string yaml = File.ReadAllText(BannerPrefabPath);
            for (int i = 0; i < EditableMatchUiRules.RequiredSuperCaidaBannerNodeNames.Length; i++)
            {
                string name = EditableMatchUiRules.RequiredSuperCaidaBannerNodeNames[i];
                StringAssert.Contains("m_Name: " + name, yaml, "Falta nodo " + name);
            }

            StringAssert.Contains("PreviewSituation: 3", yaml, "Banner Mask = SuperCaida");
            StringAssert.Contains("guid: 96eaf232889d46a4a02eaf38bda21aee", yaml, "PreviewCharacter = Tio");
            StringAssert.Contains("m_Alpha: 1", yaml, "CanvasGroup visible en Prefab Mode");
            StringAssert.Contains("m_BlocksRaycasts: 1", yaml,
                "CanvasGroup.blocksRaycasts debe ser 1 para pick en Prefab Mode");
            Assert.That(yaml.Contains("m_RaycastTarget: 0"), Is.False,
                "Capas del banner deben tener raycastTarget=1 para seleccionar en Scene");
        }

        [Test]
        public void MatchCanvas_NestsSuperCaidaBannerPrefab()
        {
            Assert.That(File.Exists(CanvasPrefabPath), Is.True);
            string yaml = File.ReadAllText(CanvasPrefabPath);
            StringAssert.Contains("guid: c4a8f1e29b7d4650a3e6c8d1f0b2a495", yaml,
                "MatchCanvas debe anidar SuperCaidaBanner.prefab");
            StringAssert.Contains("FxSuperCaidaBanner:", yaml);
            StringAssert.Contains("FxBannerBg:", yaml);

            // Capas banner ya no son hijos inline de FX Overlay.
            Assert.That(yaml.Contains("m_Name: Banner BG"), Is.False,
                "Banner BG huérfano en MatchCanvas; debe vivir solo en SuperCaidaBanner.prefab");
        }

        [Test]
        public void RequiredBannerNodeNames_MatchContract()
        {
            CollectionAssert.Contains(EditableMatchUiRules.RequiredSuperCaidaBannerNodeNames, "Banner Mask");
            CollectionAssert.Contains(MatchFxRefsRules.RequiredBannerNodeNames, "Banner Label");
            CollectionAssert.Contains(MatchFxRefsRules.RequiredFxRefNames, "FxSuperCaidaBanner");
        }
    }
}
