using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Contrato de la recompensa inicial del mapa. El asmdef de tests no referencia Flow.
    /// </summary>
    public sealed class MapStartOfferTests
    {
        [Test]
        public void MapStartOffer_EquipsRunSlotAndWiresChoiceWhenShown()
        {
            string offer = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/MapStartOffer.cs"));
            string team = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/TeamSelectionState.cs"));
            string run = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RunMapState.cs"));
            string versus = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/VersusItemPopup.cs"));
            StringAssert.Contains("Wire();", offer);
            StringAssert.Contains("ItemPool.Members()", offer);
            StringAssert.Contains("ItemPool.Belongs", offer);
            StringAssert.Contains("RecompensaSucres", offer);
            StringAssert.Contains("ResolveStartOfferSucres", offer);
            StringAssert.Contains("PlayTeam()", offer);
            StringAssert.Contains("AuthoredItemSlot", offer);
            StringAssert.Contains("BonusItemFor", offer);
            StringAssert.Contains("AuthoredAmuletSlot", offer);
            StringAssert.Contains("BonusAmuletFor", offer);
            StringAssert.DoesNotContain("team.GetItemSlot(i)", offer);
            StringAssert.Contains("PlayTeam()", team);
            StringAssert.Contains("PlayTeam()", run);
            StringAssert.Contains("UnequipBattleSlot", versus);
            StringAssert.Contains("TryBattleItem", File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/TeamDefinition.cs")));
        }

        [Test]
        public void MapStartOfferOption_ShowsItemNameWithoutMovingLayout()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/MapStartOfferOption.cs"));
            StringAssert.Contains("public Text Name;", src);
            StringAssert.Contains("public LocalizedUiText NameCopy;", src);
            StringAssert.Contains("ApplyName(item);", src);
            StringAssert.Contains("if (!Application.isPlaying) return;", src);
            StringAssert.Contains("item.ResolvedDisplayName", src);
            StringAssert.Contains("transform.Find(\"Name\")", src);
            StringAssert.DoesNotContain("Name.rectTransform.anchoredPosition", src);
            StringAssert.DoesNotContain("Name.rectTransform.sizeDelta", src);

            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Mapa.unity"));
            int names = 0;
            int from = 0;
            while (true)
            {
                int at = scene.IndexOf("m_Name: Name", from);
                if (at < 0) break;
                names++;
                from = at + 1;
            }
            Assert.That(names, Is.EqualTo(3));
            StringAssert.Contains("Spanish: \"Nombre del \\xEDtem\"", scene);
            StringAssert.Contains("NameCopy:", scene);
        }

        [Test]
        public void MapStartOfferPopup_StaysVisibleForInspectorEdit()
        {
            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Mapa.unity"));
            int nameAt = scene.IndexOf("m_Name: Start Offer Popup");
            Assert.That(nameAt, Is.GreaterThanOrEqualTo(0));
            int activeAt = scene.IndexOf("m_IsActive:", nameAt);
            Assert.That(activeAt, Is.GreaterThan(nameAt));
            string activeLine = scene.Substring(activeAt, 14);
            StringAssert.Contains("m_IsActive: 1", activeLine);

            string offer = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/MapStartOffer.cs"));
            StringAssert.Contains("if (!Application.isPlaying) return;", offer);
            StringAssert.Contains("Root.SetActive(false);", offer);

            string builder = File.ReadAllText(Path.Combine(Application.dataPath, "Editor/Malandro/MapStartOfferBuilder.cs"));
            StringAssert.Contains("root.SetActive(true);", builder);
            StringAssert.DoesNotContain("root.SetActive(false);", builder);
        }

        [Test]
        public void MapStartOfferOption_UsesStoreKindColorsWithoutChangingText()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/MapStartOfferOption.cs"));
            string box = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/StoreItemBox.cs"));
            StringAssert.Contains("public Color ColorKindItem = new Color(0.55f, 0.82f, 1f, 1f);", src);
            StringAssert.Contains("public Color ColorKindAmuleto = new Color(1f, 0.58f, 0.78f, 1f);", src);
            StringAssert.Contains("public Color ColorKindItem = new Color(0.55f, 0.82f, 1f, 1f);", box);
            StringAssert.Contains("public Color ColorKindAmuleto = new Color(1f, 0.58f, 0.78f, 1f);", box);
            StringAssert.Contains("ShowKindColor", src);
            StringAssert.DoesNotContain("KindItem.GetComponent<Text>().text", src);
            StringAssert.DoesNotContain("KindPassive.GetComponent<Text>().text", src);
            StringAssert.DoesNotContain("label.text", src);
            StringAssert.DoesNotContain("KindItem.GetComponent<RectTransform>", src);
            StringAssert.DoesNotContain("KindPassive.GetComponent<RectTransform>", src);

            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Mapa.unity"));
            StringAssert.Contains("ColorKindItem: {r: 0.55, g: 0.82, b: 1, a: 1}", scene);
            StringAssert.Contains("ColorKindAmuleto: {r: 1, g: 0.58, b: 0.78, a: 1}", scene);
            StringAssert.Contains("Spanish: \"\\xCDtem\"", scene);
            StringAssert.Contains("Spanish: Habilidad pasiva", scene);
            StringAssert.Contains("m_AnchoredPosition: {x: -40, y: -154}", scene);
        }

        [Test]
        public void MapStartOfferOption_ShowsDineroKindForSucreWithoutChangingOtherKindText()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/MapStartOfferOption.cs"));
            StringAssert.Contains("public GameObject KindDinero;", src);
            StringAssert.Contains("public Color ColorKindDinero = new Color(1f, 0.92f, 0.2f, 1f);", src);
            StringAssert.Contains("KindDinero.SetActive(sucre);", src);
            StringAssert.Contains("ApplyKindColor(KindDinero, ColorKindDinero);", src);
            StringAssert.Contains("transform.Find(\"Kind Dinero\")", src);
            StringAssert.DoesNotContain("KindDinero.GetComponent<Text>().text", src);
            StringAssert.DoesNotContain("label.text", src);

            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Mapa.unity"));
            StringAssert.Contains("m_Name: Kind Dinero", scene);
            StringAssert.Contains("ColorKindDinero: {r: 1, g: 0.92, b: 0.2, a: 1}", scene);
            StringAssert.Contains("Spanish: Dinero", scene);
            StringAssert.Contains("Spanish: \"\\xCDtem\"", scene);
            StringAssert.Contains("Spanish: Habilidad pasiva", scene);
            StringAssert.Contains("m_AnchoredPosition: {x: -40, y: -154}", scene);
        }
    }
}
