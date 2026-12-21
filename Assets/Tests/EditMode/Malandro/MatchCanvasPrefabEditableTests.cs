using System.Collections.Generic;
using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Valida que MatchCanvas.prefab declare los nodos visuales editables (no solo runtime).
    /// </summary>
    public sealed class MatchCanvasPrefabEditableTests
    {
        private static string PrefabPath
        {
            get
            {
                return Path.GetFullPath(Path.Combine(Application.dataPath, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));
            }
        }

        [Test]
        public void MatchCanvasPrefab_Uses4kReferenceResolution()
        {
            Assert.That(File.Exists(PrefabPath), Is.True, "Falta MatchCanvas.prefab");
            string yaml = File.ReadAllText(PrefabPath);
            StringAssert.Contains("m_ReferenceResolution: {x: 3840, y: 2160}", yaml);
        }

        [Test]
        public void MatchCanvasPrefab_DeclaresRequiredVisualNodes()
        {
            Assert.That(File.Exists(PrefabPath), Is.True, "Falta MatchCanvas.prefab");
            string yaml = File.ReadAllText(PrefabPath);
            List<string> present = new List<string>();
            for (int i = 0; i < EditableMatchUiRules.RequiredVisualNodeNames.Length; i++)
            {
                string name = EditableMatchUiRules.RequiredVisualNodeNames[i];
                if (yaml.Contains("m_Name: " + name))
                    present.Add(name);
            }

            List<string> missing = EditableMatchUiRules.MissingRequired(present);
            Assert.That(missing, Is.Empty,
                "Nodos visuales faltantes en MatchCanvas (correr Malandro > Ensure Seat Chrome Editable / Build Prefabs):\n"
                + string.Join("\n", missing));
        }

        [Test]
        public void MatchCanvasPrefab_WiresSeatChromeRefs()
        {
            string yaml = File.ReadAllText(PrefabPath);
            StringAssert.Contains("PartnerFrame:", yaml);
            StringAssert.Contains("PartnerLight:", yaml);
            StringAssert.Contains("PartnerArrow:", yaml);
            StringAssert.Contains("PartnerThinkBubble:", yaml);
            StringAssert.Contains("PartnerPortraitMask:", yaml);
            StringAssert.Contains("RivalAPortraitMask:", yaml);
            StringAssert.Contains("RivalBPortraitMask:", yaml);
            StringAssert.Contains("RivalALight:", yaml);
            StringAssert.Contains("RivalBLight:", yaml);
            Assert.That(CountName(yaml, "m_Name: Portrait Mask"), Is.GreaterThanOrEqualTo(3));
            StringAssert.Contains("CartonPowerBarUs:", yaml);
            StringAssert.Contains("CartonPowerBarThem:", yaml);
            StringAssert.Contains("m_Name: Carton Power Bar Us", yaml);
            StringAssert.Contains("m_Name: Carton Power Bar Them", yaml);
            // Hijo Fill (relleno celeste/rojo) editable bajo cada barra.
            Assert.That(CountName(yaml, "m_Name: Fill"), Is.GreaterThanOrEqualTo(2));
            // Slots de ítem (Powerup 0/1 + ItemSlotView).
            StringAssert.Contains("ItemSlot0:", yaml);
            StringAssert.Contains("ItemSlot1:", yaml);
            StringAssert.Contains("m_Name: Powerup 0", yaml);
            StringAssert.Contains("m_Name: Powerup 1", yaml);
            StringAssert.Contains("Malandro.Presentation.ItemSlotView", yaml);
            Assert.That(CountName(yaml, "m_Name: Item Mask"), Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void MatchCanvasPrefab_RivalBPortraitMask_PreviewIsLombriz()
        {
            string yaml = File.ReadAllText(PrefabPath);
            // Rival B PortraitMask PreviewCharacter = Lombriz.asset
            StringAssert.Contains("guid: 66c6d54ea7234266b2accfa995af8569", yaml);
            // Rival A sigue con Tío (plantilla).
            StringAssert.Contains("guid: 96eaf232889d46a4a02eaf38bda21aee", yaml);
        }

        private static int CountName(string yaml, string token)
        {
            int count = 0;
            int idx = 0;
            while (idx >= 0 && idx < yaml.Length)
            {
                idx = yaml.IndexOf(token, idx, System.StringComparison.Ordinal);
                if (idx < 0) break;
                count++;
                idx += token.Length;
            }
            return count;
        }

        [Test]
        public void MatchCanvasPrefab_SeatFramesAndLightsStayActiveOpaque()
        {
            // Tras Ensure Damage Feedback: marcos (Back) y Light no deben quedar off / alpha 0.
            string[] names =
            {
                "Seat Partner Back", "Seat RivalA Back", "Seat RivalB Back"
            };
            string[] lines = File.ReadAllLines(PrefabPath);
            for (int n = 0; n < names.Length; n++)
            {
                string name = names[n];
                int nameLine = -1;
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i] == "  m_Name: " + name)
                    {
                        nameLine = i;
                        break;
                    }
                }
                Assert.That(nameLine, Is.GreaterThanOrEqualTo(0), "Falta " + name);
                string active = null;
                for (int k = nameLine; k < System.Math.Min(lines.Length, nameLine + 6); k++)
                {
                    if (lines[k].StartsWith("  m_IsActive: "))
                    {
                        active = lines[k].Substring("  m_IsActive: ".Length).Trim();
                        break;
                    }
                }
                Assert.That(active, Is.EqualTo("1"), name + " debe estar activo en prefab");
            }

            // Cada Light hijo de asiento: GameObject activo (m_IsActive 1 justo tras m_Name: Light).
            int lightActiveOk = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] != "  m_Name: Light") continue;
                for (int k = i; k < System.Math.Min(lines.Length, i + 6); k++)
                {
                    if (!lines[k].StartsWith("  m_IsActive: ")) continue;
                    if (lines[k].Trim() == "m_IsActive: 1") lightActiveOk++;
                    break;
                }
            }
            Assert.That(lightActiveOk, Is.GreaterThanOrEqualTo(3),
                "Se esperan ≥3 Light de asiento activos (Partner/RivalA/RivalB)");
        }
    }
}
