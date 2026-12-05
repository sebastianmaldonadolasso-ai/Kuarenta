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
            StringAssert.Contains("RivalALight:", yaml);
            StringAssert.Contains("RivalBLight:", yaml);
        }
    }
}
