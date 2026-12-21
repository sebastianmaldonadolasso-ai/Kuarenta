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
            // Prefab Mode preview: Dante (Us Seat A / jugador) para editar SuperCaida framing.
            StringAssert.Contains("guid: a5475dabd4d14557af0ff5a538558da8", yaml, "PreviewCharacter = Dante");
            StringAssert.Contains("m_Alpha: 1", yaml, "CanvasGroup visible en Prefab Mode");
            StringAssert.Contains("m_BlocksRaycasts: 1", yaml,
                "CanvasGroup.blocksRaycasts debe ser 1 para pick en Prefab Mode");
            Assert.That(yaml.Contains("m_RaycastTarget: 0"), Is.False,
                "Capas del banner deben tener raycastTarget=1 para seleccionar en Scene");

            // Orden de hermanos bajo root: BG → Label → Portrait → Frame (portrait sobre texto).
            int childrenIdx = yaml.IndexOf("m_Name: SuperCaidaBanner", System.StringComparison.Ordinal);
            Assert.That(childrenIdx, Is.GreaterThanOrEqualTo(0));
            int listIdx = yaml.IndexOf("m_Children:", childrenIdx, System.StringComparison.Ordinal);
            Assert.That(listIdx, Is.GreaterThan(childrenIdx));
            string childrenBlock = yaml.Substring(listIdx, 220);
            int bg = childrenBlock.IndexOf("81021001001001012", System.StringComparison.Ordinal);
            int label = childrenBlock.IndexOf("81021001001001072", System.StringComparison.Ordinal);
            int portrait = childrenBlock.IndexOf("81021001001001022", System.StringComparison.Ordinal);
            int frame = childrenBlock.IndexOf("81021001001001032", System.StringComparison.Ordinal);
            Assert.That(bg, Is.GreaterThanOrEqualTo(0));
            Assert.That(label, Is.GreaterThan(bg), "Label debe ir después de BG");
            Assert.That(portrait, Is.GreaterThan(label), "Portrait debe ir después de Label (sobre el texto)");
            Assert.That(frame, Is.GreaterThan(portrait), "Frame debe ir al final");

            // DesignSize: misma caja Prefab Mode / Play (no stretch al Canvas Environment).
            StringAssert.Contains("UseDesignSize: 1", yaml);
            StringAssert.Contains("DesignSize: {x: 3840, y: 2160}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 3840, y: 2160}", yaml);
            StringAssert.Contains("m_AnchorMin: {x: 0.5, y: 0.5}", yaml);

            // Edits de Label (texto/caja) deben vivir en el prefab y no pisarse en Play.
            StringAssert.Contains("m_FontSize: 386", yaml);
            StringAssert.Contains("m_LocalScale: {x: 1.6529071, y: 1.6529071, z: 1.6529071}", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 1800, y: 440}", yaml);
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

            // Nested instance: DesignSize 3840×2160 (no stretch sizeDelta 0 que dependía del padre).
            StringAssert.Contains("propertyPath: m_SizeDelta.x", yaml);
            Assert.That(yaml.Contains("propertyPath: m_SizeDelta.x\n      value: 3840")
                        || yaml.Contains("propertyPath: m_SizeDelta.x\r\n      value: 3840"),
                Is.True,
                "MatchCanvas nested SuperCaidaBanner debe override sizeDelta.x=3840");
            Assert.That(yaml.Contains("propertyPath: m_SizeDelta.y\n      value: 2160")
                        || yaml.Contains("propertyPath: m_SizeDelta.y\r\n      value: 2160"),
                Is.True,
                "MatchCanvas nested SuperCaidaBanner debe override sizeDelta.y=2160");

            // No debe haber override de fontSize/scale del Label (Randi edita en SuperCaidaBanner.prefab).
            Assert.That(yaml.Contains("propertyPath: m_FontData.m_FontSize"), Is.False);
            Assert.That(yaml.Contains("81021001001001072") && yaml.Contains("m_FontSize"), Is.False);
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
