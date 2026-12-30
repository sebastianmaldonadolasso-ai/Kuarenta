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
        private static string RewardSourcePath =>
            Path.Combine(Application.dataPath, "Malandro/Flow/ResultsWinReward.cs");

        private static string RunSourcePath =>
            Path.Combine(Application.dataPath, "Malandro/Flow/RunMapState.cs");

        private static string OfferOptionSourcePath =>
            Path.Combine(Application.dataPath, "Malandro/Flow/MapStartOfferOption.cs");

        [Test]
        public void ResultadosScene_IsRemoved()
        {
            Assert.That(File.Exists(Path.Combine(Application.dataPath, "Scenes/Resultados.unity")), Is.False);
            string builds = File.ReadAllText(Path.Combine(Application.dataPath, "../ProjectSettings/EditorBuildSettings.asset"));
            StringAssert.DoesNotContain("Resultados.unity", builds);
            Assert.That(File.Exists(Path.Combine(Application.dataPath, "Malandro/Flow/ResultsScreen.cs")), Is.False);
            string reward = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Reward.unity"));
            StringAssert.Contains("m_Text: Resultados", reward);
            string match = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Presentation/MalandroMatchView.cs"));
            StringAssert.Contains("ResultsScene = \"Reward\"", match);
        }

        [Test]
        public void MapStartOfferOption_KeepsInspectorMaskLayout()
        {
            string src = File.ReadAllText(OfferOptionSourcePath);
            StringAssert.DoesNotContain("MaskRoot.sizeDelta =", src);
            StringAssert.DoesNotContain("MaskRoot.anchoredPosition =", src);
            StringAssert.DoesNotContain("MaskRoot.anchorMin =", src);
            StringAssert.DoesNotContain("Name.rectTransform.anchoredPosition =", src);
            StringAssert.DoesNotContain("Description.rectTransform.anchoredPosition =", src);
            StringAssert.DoesNotContain("label.text", src);
        }

        [Test]
        public void ResultsWinReward_EquipsChosenReward()
        {
            string src = File.ReadAllText(RewardSourcePath);
            StringAssert.Contains("EquipBonusItem", src);
            StringAssert.Contains("EquipBonusAmulet", src);
            StringAssert.Contains("RewardTeam", src);
            StringAssert.Contains("BattleTeam", src);
            StringAssert.DoesNotContain("ResultsScreen", src);
            string reward = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs"));
            StringAssert.Contains("ResultsWinReward.TryEquip", reward);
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
