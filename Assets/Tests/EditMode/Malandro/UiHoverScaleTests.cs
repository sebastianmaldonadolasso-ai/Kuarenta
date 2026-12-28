using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Contrato del hover: 1.2, vuelve a la escala previa, no pisa layout.
    /// </summary>
    public sealed class UiHoverScaleTests
    {
        [Test]
        public void HoverScale_GrowsAndRestoresWithoutRewritingLayout()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/UiHoverScale.cs"));
            StringAssert.Contains("public float HoverScale = 1.2f", src);
            StringAssert.Contains("public float HoverDuration = 0.12f", src);
            StringAssert.Contains("restScale = transform.localScale", src);
            StringAssert.Contains("BeginTween(restScale * amount, alsoRestScale * amount)", src);
            StringAssert.Contains("BeginTween(restScale, alsoRestScale)", src);
            StringAssert.Contains("ApplyScale(restScale, alsoRestScale)", src);
            StringAssert.Contains("Time.unscaledDeltaTime", src);
            StringAssert.Contains("Application.isPlaying", src);
            StringAssert.DoesNotContain("anchoredPosition", src);
            StringAssert.DoesNotContain("sizeDelta", src);
        }

        [Test]
        public void RunScenes_HaveEditableHoverScale()
        {
            string[] scenes =
            {
                "MenuPrincipal.unity",
                "SeleccionEquipo.unity",
                "SeleccionDeck.unity",
                "Mapa.unity",
                "VS.unity",
                "Resultados.unity"
            };

            for (int i = 0; i < scenes.Length; i++)
            {
                string yaml = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/" + scenes[i]));
                StringAssert.Contains("Malandro.Flow.UiHoverScale", yaml, scenes[i]);
                StringAssert.Contains("HoverScale: 1.2", yaml, scenes[i]);
            }

            string mapa = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Mapa.unity"));
            StringAssert.Contains("m_Name: Option 0", mapa);
            StringAssert.Contains("m_Name: Option 1", mapa);
            StringAssert.Contains("m_Name: Option 2", mapa);
            StringAssert.Contains("m_Name: Ninguno", mapa);
            StringAssert.Contains("HoverScale: 1.1", mapa);
            Assert.That(CountToken(mapa, "HoverScale: 1.1"), Is.EqualTo(4));
            Assert.That(CountToken(mapa, "HoverScale: 1.2"), Is.EqualTo(19));

            string versus = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/VS.unity"));
            StringAssert.Contains("m_Name: JUGAR", versus);
            StringAssert.Contains("m_Name: CERRAR", versus);
            StringAssert.Contains("m_Name: Amulet Popup", versus);
            StringAssert.Contains("m_Name: Item Popup", versus);
            StringAssert.Contains("m_Name: Deck Frame", versus);
            StringAssert.Contains("m_Name: Deck Card", versus);
            StringAssert.Contains("AlsoScale:", versus);
            StringAssert.Contains("HoverScale: 1.1", versus);
            StringAssert.Contains("HoverDuration: 0.12", versus);

            string match = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/MalandroMatch.unity"));
            StringAssert.Contains("Malandro.Flow.UiHoverScale", match);
            StringAssert.Contains("HoverScale: 1.2", match);
            StringAssert.Contains("m_Name: Resultados", match);

            string canvas = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));
            StringAssert.Contains("Malandro.Flow.UiHoverScale", canvas);
            StringAssert.Contains("HoverScale: 1.2", canvas);
            StringAssert.Contains("m_Name: Resume", canvas);
            StringAssert.Contains("m_Name: Restart", canvas);
            StringAssert.Contains("m_Name: History toggle", canvas);
        }

        private static int CountToken(string text, string token)
        {
            int count = 0;
            int index = 0;
            while (index < text.Length)
            {
                int found = text.IndexOf(token, index, System.StringComparison.Ordinal);
                if (found < 0) break;
                count++;
                index = found + token.Length;
            }
            return count;
        }
    }
}
