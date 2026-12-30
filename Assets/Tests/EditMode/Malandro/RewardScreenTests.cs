using System.IO;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class RewardScreenTests
    {
        [Test]
        public void GradeAndSucres_FollowRemainingLife()
        {
            Assert.That(RewardGradeMath.Grade(40), Is.EqualTo('S'));
            Assert.That(RewardGradeMath.Grade(39), Is.EqualTo('A'));
            Assert.That(RewardGradeMath.Grade(30), Is.EqualTo('A'));
            Assert.That(RewardGradeMath.Grade(29), Is.EqualTo('B'));
            Assert.That(RewardGradeMath.Grade(20), Is.EqualTo('B'));
            Assert.That(RewardGradeMath.Grade(19), Is.EqualTo('C'));
            Assert.That(RewardGradeMath.Grade(10), Is.EqualTo('C'));
            Assert.That(RewardGradeMath.Grade(9), Is.EqualTo('D'));
            Assert.That(RewardGradeMath.Grade(1), Is.EqualTo('D'));
            Assert.That(RewardGradeMath.Grade(0), Is.EqualTo('F'));
            Assert.That(RewardGradeMath.Sucres('S'), Is.EqualTo(100));
            Assert.That(RewardGradeMath.Sucres('A'), Is.EqualTo(50));
            Assert.That(RewardGradeMath.Sucres('B'), Is.EqualTo(35));
            Assert.That(RewardGradeMath.Sucres('C'), Is.EqualTo(25));
            Assert.That(RewardGradeMath.Sucres('D'), Is.EqualTo(15));
            Assert.That(RewardGradeMath.Sucres('F'), Is.EqualTo(0));
            Assert.That(RewardGradeMath.Grade(40, true), Is.EqualTo('S'));
            Assert.That(RewardGradeMath.Grade(40, false), Is.EqualTo('F'));
            Assert.That(RewardGradeMath.Grade(1, false), Is.EqualTo('F'));
            Assert.That(RewardGradeMath.Sucres(RewardGradeMath.Grade(40, false)), Is.EqualTo(0));
            Assert.That(RewardGradeMath.AfterFight(0, true, 'S'), Is.EqualTo(100));
            Assert.That(RewardGradeMath.AfterFight(100, true, 'A'), Is.EqualTo(150));
            Assert.That(RewardGradeMath.AfterFight(150, false, 'F'), Is.EqualTo(0));
        }

        [Test]
        public void Loss_SkipsRewardChoiceAndShowsNoPayout()
        {
            string reward = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs"));
            StringAssert.Contains("MatchRewardState.Result != MatchResult.Victory", reward);
            StringAssert.Contains("ShowFinalPhase()", reward);
            StringAssert.Contains("RewardGradeMath.Grade(MatchRewardState.PlayerLife, won)", reward);
            StringAssert.Contains("PaintChosen(won ? MatchRewardState.ChosenItem : null)", reward);
            StringAssert.Contains("SetConseguisteVisible(won)", reward);
            StringAssert.Contains("RewardGradeMath.Sucres(grade).ToString()", reward);
            StringAssert.DoesNotContain("SucresValueText.text = RunMapState.Sucres.ToString()", reward);
            string map = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Mapa.unity"));
            string versus = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/VS.unity"));
            StringAssert.Contains("m_Name: Sucres run", map);
            StringAssert.Contains("m_Name: Sucres run", versus);
            StringAssert.Contains("RunSucreTotalView", map);
            StringAssert.Contains("RunSucreTotalView", versus);
            StringAssert.Contains("LocalizedUiText", map);
            StringAssert.Contains("LocalizedUiText", versus);
            string run = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RunMapState.cs"));
            StringAssert.Contains("Sucres = 0;", run);
            string capture = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/MatchRewardState.cs"));
            StringAssert.Contains("RunMapState.SettleFightSucres(won, grade)", capture);
            StringAssert.Contains("RunMapState.ClearSucresIfRunWon()", reward);
            StringAssert.Contains("if (won && PendingBoss)", run);
            StringAssert.Contains("Sucres = 0;", run);
        }

        [Test]
        public void RewardScene_Is4kAndSkipsAnilloArt()
        {
            string path = Path.Combine(Application.dataPath, "Scenes/Reward.unity");
            Assert.That(File.Exists(path), Is.True);
            string yaml = File.ReadAllText(path);
            StringAssert.Contains("m_ReferenceResolution: {x: 3840, y: 2160}", yaml);
            StringAssert.Contains("Malandro.Flow.RewardScreen", yaml);
            StringAssert.Contains("m_Name: Bubble", yaml);
            StringAssert.Contains("m_Name: Barra", yaml);
            StringAssert.Contains("m_Name: Cuadrado", yaml);
            StringAssert.Contains("LocalizedUiText", yaml);
            StringAssert.DoesNotContain("item_anillo_big", yaml);
            StringAssert.Contains("sucres", File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs")).ToLowerInvariant());
        }

        [Test]
        public void Match_OpensRewardAfterFade()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Presentation/MalandroMatchView.cs"));
            StringAssert.Contains("ResultsScene = \"Reward\"", src);
            StringAssert.Contains("MatchRewardState.Capture", src);
            StringAssert.Contains("FadeThenOpenReward", src);
            string match = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/MalandroMatch.unity"));
            StringAssert.DoesNotContain("m_Name: Resultados", match);
            StringAssert.DoesNotContain("SceneName: Resultados", match);
            string reward = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs"));
            StringAssert.Contains("RewardNameWrap.Apply", reward);
            StringAssert.DoesNotContain("ChosenNameText.fontSize", reward);
        }

        [Test]
        public void RewardScreen_DoesNotWriteLayout()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs"));
            StringAssert.Contains("ApplyRewardFraming", src);
            StringAssert.Contains("character.RewardFraming", src);
            StringAssert.Contains("ComputeMaskedArtLayout", src);
            StringAssert.DoesNotContain("framing.Size", src);
            StringAssert.DoesNotContain("Bar.sizeDelta", src);
            StringAssert.Contains("ApplyRewardMaskPresentation", src);
            StringAssert.Contains("preserveAspect = false", src);
            StringAssert.Contains("uiMask.enabled = Application.isPlaying", src);
            StringAssert.Contains("ShowEditStats()", src);
            StringAssert.Contains("BuildPreviewStats()", src);
            StringAssert.Contains("int mine = values != null && values.Length > 0 ? values[0] : 0;", src);
            StringAssert.Contains("return label + \"  \" + mine + \"\\n\";", src);
            StringAssert.DoesNotContain("a + \"    \" + b", src);
            StringAssert.DoesNotContain("us + \"    \" + them", src);
            StringAssert.DoesNotContain("TeamName(", src);
            StringAssert.Contains("Line(\"Limpias\", MatchRewardState.Limpias)", src);
            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Reward.unity"));
            StringAssert.Contains("LocalizedUiText", scene);
        }

        [Test]
        public void Character_HasRewardFramingSeparateFromCombatAndVersus()
        {
            string character = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/CharacterDefinition.cs"));
            StringAssert.Contains("Reward framing", character);
            StringAssert.Contains("CharacterRewardFraming RewardFraming", character);
            string slots = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/CharacterArtSlots.cs"));
            StringAssert.Contains("class CharacterRewardFraming", slots);
            StringAssert.Contains("public Vector2 Offset", slots);
            StringAssert.Contains("public float Zoom", slots);
            StringAssert.Contains("public float RotationDegrees", slots);
            StringAssert.DoesNotContain("public Vector2 Size", slots);
            string editor = File.ReadAllText(Path.Combine(Application.dataPath, "Editor/Malandro/CharacterDefinitionArtEditor.cs"));
            StringAssert.Contains("DrawRewardFramingPreview", editor);
            StringAssert.Contains("Reward framing", editor);
            StringAssert.Contains("preserveAspect", editor);
            StringAssert.Contains("DrawnRewardMaskRect", editor);
            StringAssert.Contains("DrawnMaskSize", editor);
            string rewardMask = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs"));
            StringAssert.Contains("UIRewardPortraitClip", File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Shaders/UIRewardPortraitClip.shader")));
            StringAssert.Contains("PortraitClipMaterial", rewardMask);
            string versus = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/TeamDefinition.cs"));
            StringAssert.Contains("VersusMemberAPortrait", versus);
            string reward = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs"));
            StringAssert.DoesNotContain("VersusMemberAPortrait", reward);
            StringAssert.DoesNotContain("MaskFramings", reward);
            string option = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardItemOption.cs"));
            StringAssert.Contains("ApplyRewardIconFraming", option);
            StringAssert.Contains("ApplyRewardIconFraming", reward);
        }

        [Test]
        public void RewardChoice_AcceptsOnlyOneOption()
        {
            string reward = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs"));
            StringAssert.Contains("if (TryTakeChoice(option))", reward);
            int guard = reward.IndexOf("if (choiceTaken ||");
            int grant = reward.IndexOf("RunMapState.GrantSucres(amount)");
            int equip = reward.IndexOf("ResultsWinReward.TryEquip(option.Item)");
            int taken = reward.IndexOf("choiceTaken = true;");
            Assert.That(guard, Is.GreaterThanOrEqualTo(0));
            Assert.That(grant, Is.GreaterThan(guard));
            Assert.That(equip, Is.GreaterThan(guard));
            // Se marca después de equipar: un intento fallido deja la elección abierta.
            Assert.That(taken, Is.GreaterThan(equip));
            StringAssert.Contains("choiceTaken = false;", reward);
        }

        [Test]
        public void RewardOffer_IncludesItemsAndAmulets()
        {
            string reward = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs"));
            StringAssert.Contains("PassiveAmulet", reward);
            StringAssert.Contains("ItemPool.Members()", reward);
            StringAssert.Contains("ItemPool.Belongs", reward);
            StringAssert.Contains("PaintChosen", reward);
            StringAssert.Contains("ChosenDiamond", reward);
            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Reward.unity"));
            StringAssert.Contains("guid: 8d3f0b27c5e14a69b2d4e8f01a6c9b73", scene);
            StringAssert.Contains("guid: d4a8c1e27b9f4a60c3d5e7f8091b2a4c", scene);
            StringAssert.Contains("m_Name: Rombo elegido", scene);
        }

        [Test]
        public void RewardBubble_UsesWrittenWinAndLossLines()
        {
            string state = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/MatchRewardState.cs"));
            StringAssert.Contains("playerWon ? character.DefeatMessages : character.VictoryMessages", state);
            StringAssert.DoesNotContain("RewardWinLines", state);
            StringAssert.DoesNotContain("RewardLoseLines", state);
            StringAssert.DoesNotContain("character.VictoryMessages : character.DefeatMessages", state);
            string definition = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Content/CharacterDefinition.cs"));
            StringAssert.Contains("public string[] VictoryMessages;", definition);
            StringAssert.Contains("public string[] DefeatMessages;", definition);
            StringAssert.DoesNotContain("RewardWinLines", definition);
            StringAssert.DoesNotContain("RewardLoseLines", definition);
            string reward = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs"));
            StringAssert.Contains("SpeechText.text = MatchRewardState.SpokenLine", reward);
        }

        [Test]
        public void SucreReward_ShowsSingleCenteredTotal()
        {
            Assert.That(RewardGradeMath.TotalSucres('S', 50), Is.EqualTo(150));
            Assert.That(RewardGradeMath.TotalSucres('D', 30), Is.EqualTo(45));
            Assert.That(RewardGradeMath.TotalSucres('A', 0), Is.EqualTo(50));

            string reward = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs"));
            StringAssert.Contains("MatchRewardState.RememberChoice(option.Item, amount)", reward);
            StringAssert.Contains("bool combined = won && SucreOffer.IsSucre(MatchRewardState.ChosenItem);", reward);
            StringAssert.Contains("RewardGradeMath.TotalSucres(grade, MatchRewardState.ChosenSucres)", reward);
            StringAssert.Contains("ShowSucresTotal(combined);", reward);
            StringAssert.DoesNotContain("SucresTotalRoot.transform", reward);

            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Reward.unity"));
            StringAssert.Contains("m_Name: Sucres total", scene);
            StringAssert.IsMatch("SucresTotalRoot: \\{fileID: [1-9]", scene);
            StringAssert.IsMatch("SucresTotalValueText: \\{fileID: [1-9]", scene);
            StringAssert.Contains("TwoIconLayout:", scene);
        }

        [Test]
        public void RewardPopup_ShowsKindLabelWithStoreAndMapColors()
        {
            string option = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardItemOption.cs"));
            StringAssert.Contains("ShowKind(item);", option);
            StringAssert.Contains("SetKindActive(KindDinero, sucre);", option);
            StringAssert.DoesNotContain("label.text", option);
            StringAssert.DoesNotContain("kind.transform", option);

            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Reward.unity"));
            foreach (string kind in new[] { "Item", "Amuleto", "Dinero" })
            {
                Assert.That(scene.Split(new[] { "m_Name: Kind " + kind }, System.StringSplitOptions.None).Length - 1, Is.EqualTo(2), kind);
                Assert.That(System.Text.RegularExpressions.Regex.Matches(scene, "  Kind" + kind + ": \\{fileID: [1-9]").Count, Is.EqualTo(2), kind);
            }
            StringAssert.Contains("ColorKindItem: {r: 0.55, g: 0.82, b: 1, a: 1}", scene);
            StringAssert.Contains("ColorKindAmuleto: {r: 1, g: 0.58, b: 0.78, a: 1}", scene);
            StringAssert.Contains("ColorKindDinero: {r: 1, g: 0.92, b: 0.2, a: 1}", scene);
            StringAssert.Contains("Spanish: \"\\xCDtem\"", scene);
            StringAssert.Contains("Spanish: Amuleto", scene);
            StringAssert.Contains("Spanish: Dinero", scene);
        }

        [Test]
        public void RewardPopup_FrameIsOnTopAndDiamondBehindIcon()
        {
            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Reward.unity")).Replace("\r\n", "\n");
            StringAssert.Contains(
                "m_Children:\n  - {fileID: 80537511}\n  - {fileID: 1137117633}\n  - {fileID: 1311320944}",
                scene);
            StringAssert.Contains(
                "m_Children:\n  - {fileID: 2002209873}\n  - {fileID: 2046192420}\n  - {fileID: 1646571252}",
                scene);
            StringAssert.Contains(
                "m_Children:\n  - {fileID: 539141372}\n  - {fileID: 1153810389}\n  - {fileID: 668438846}",
                scene);
            StringAssert.Contains(
                "  - {fileID: 770742390}\n  - {fileID: 1816504337}",
                scene);
        }
    }
}
