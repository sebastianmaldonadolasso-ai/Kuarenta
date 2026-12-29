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
        }

        [Test]
        public void RewardScreen_DoesNotWriteLayout()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "Malandro/Flow/RewardScreen.cs"));
            StringAssert.DoesNotContain("Portrait.rectTransform.sizeDelta", src);
            StringAssert.DoesNotContain("Portrait.rectTransform.anchoredPosition", src);
            StringAssert.Contains("LocalizedUiText", File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Reward.unity")));
        }
    }
}
