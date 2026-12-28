using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Contrato de la recompensa al ganar. El asmdef de tests no referencia Flow.
    /// </summary>
    public sealed class ResultsWinRewardTests
    {
        private static string ResultadosPath =>
            Path.Combine(Application.dataPath, "Scenes/Resultados.unity");

        private static string RewardSourcePath =>
            Path.Combine(Application.dataPath, "Malandro/Flow/ResultsWinReward.cs");

        private static string ScreenSourcePath =>
            Path.Combine(Application.dataPath, "Malandro/Flow/ResultsScreen.cs");

        private static string RunSourcePath =>
            Path.Combine(Application.dataPath, "Malandro/Flow/RunMapState.cs");

        private static string OfferOptionSourcePath =>
            Path.Combine(Application.dataPath, "Malandro/Flow/MapStartOfferOption.cs");

        [Test]
        public void Resultados_DeclaresTwoRewardOptionsAnd4kCanvas()
        {
            Assert.That(File.Exists(ResultadosPath), Is.True);
            string yaml = File.ReadAllText(ResultadosPath);
            StringAssert.Contains("m_ReferenceResolution: {x: 3840, y: 2160}", yaml);
            StringAssert.Contains("m_Name: Win Reward", yaml);
            StringAssert.Contains("m_Name: Option 0", yaml);
            StringAssert.Contains("m_Name: Option 1", yaml);
            StringAssert.Contains("m_Name: Continuar", yaml);
            StringAssert.Contains("m_Name: Volver al menu", yaml);
            StringAssert.Contains("m_Name: Volver a empezar", yaml);
            StringAssert.Contains("Malandro.Flow.ResultsWinReward", yaml);
            StringAssert.Contains("Malandro.Flow.MapStartOfferOption", yaml);
            StringAssert.Contains("m_SizeDelta: {x: 1480, y: 620}", yaml);
            StringAssert.Contains("m_FontSize: 52", yaml);
        }

        [Test]
        public void MapStartOfferOption_KeepsInspectorMaskLayout()
        {
            string src = File.ReadAllText(OfferOptionSourcePath);
            StringAssert.DoesNotContain("MaskRoot.sizeDelta =", src);
            StringAssert.DoesNotContain("MaskRoot.anchoredPosition =", src);
            StringAssert.DoesNotContain("MaskRoot.anchorMin =", src);
        }

        [Test]
        public void Resultados_RewardFramesStayDisabled()
        {
            string yaml = File.ReadAllText(ResultadosPath);
            StringAssert.Contains("m_Name: Win Reward", yaml);
            int frames = 0;
            int search = 0;
            while (true)
            {
                int name = yaml.IndexOf("m_Name: Frame", search);
                if (name < 0) break;
                frames++;
                int image = yaml.IndexOf("m_Enabled:", name);
                Assert.That(image, Is.GreaterThan(name));
                string enabledLine = yaml.Substring(image, 16);
                StringAssert.Contains("m_Enabled: 0", enabledLine);
                search = name + 13;
            }
            Assert.That(frames, Is.EqualTo(2));
        }

        [Test]
        public void ResultsWinReward_KeepsSpecialOfferDoorAndSkipsOwnedItems()
        {
            string src = File.ReadAllText(RewardSourcePath);
            StringAssert.Contains("ResolveSpecialOffer", src);
            StringAssert.Contains("TeamHasItem", src);
            StringAssert.Contains("GetItemSlot", src);
            StringAssert.Contains("GetAmuletSlot", src);
            StringAssert.Contains("EquipBonusItem", src);
            StringAssert.Contains("EquipBonusAmulet", src);
            StringAssert.Contains("RewardTeam", src);
            StringAssert.Contains("BattleTeam", src);
            StringAssert.DoesNotContain("Ninguno", src);
        }

        [Test]
        public void ResultsScreen_ContinueWaitsForReward()
        {
            string src = File.ReadAllText(ScreenSourcePath);
            StringAssert.Contains("WinReward.BlocksContinue", src);
            StringAssert.Contains("ShowForWin", src);
            StringAssert.Contains("WinReward.Hide()", src);
            StringAssert.Contains("Volver a empezar", File.ReadAllText(ResultadosPath));
        }

        [Test]
        public void RunMapState_KeepsBonusPerSlot()
        {
            string src = File.ReadAllText(RunSourcePath);
            StringAssert.Contains("BonusItems[slot]", src);
            StringAssert.Contains("BonusAmulets[slot]", src);
            StringAssert.Contains("MatchRewardPending", src);
            int beginCombat = src.IndexOf("public static void BeginCombat");
            int beginCombatEnd = src.IndexOf("public static bool HasPendingCombat");
            Assert.That(beginCombat, Is.GreaterThanOrEqualTo(0));
            Assert.That(beginCombatEnd, Is.GreaterThan(beginCombat));
            string beginBody = src.Substring(beginCombat, beginCombatEnd - beginCombat);
            StringAssert.Contains("ClearMatchReward", beginBody);
            int bonusEquip = src.IndexOf("public static void EquipBonusAmulet");
            int bonusEquipEnd = src.IndexOf("public static void EnsureRestored");
            Assert.That(bonusEquip, Is.GreaterThanOrEqualTo(0));
            Assert.That(bonusEquipEnd, Is.GreaterThan(bonusEquip));
            string bonusBody = src.Substring(bonusEquip, bonusEquipEnd - bonusEquip);
            StringAssert.Contains("RememberOwnedAmulet(item)", bonusBody);
        }
    }
}
