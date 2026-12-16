using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Lombriz = Rival B: MasterArt + MaskFramings Portrait/SuperCaida (plantilla Tío).
    /// </summary>
    public sealed class LombrizCharacterAssetTests
    {
        private static string LombrizAssetPath =>
            Path.Combine(Application.dataPath, "Characters/Lombriz/Lombriz.asset");

        private static string BrigadaAssetPath =>
            Path.Combine(Application.dataPath, "Teams/Brigada_B12/Brigada B12.asset");

        [Test]
        public void Lombriz_HasMasterArtAndSharedMaskFramings()
        {
            Assert.That(File.Exists(LombrizAssetPath), Is.True);
            string yaml = File.ReadAllText(LombrizAssetPath);
            StringAssert.Contains("MasterArt:", yaml);
            StringAssert.Contains("guid: 4e5e90999726a0b4292360a0b440fe21", yaml); // Resources/Lombriz.png
            StringAssert.Contains("MaskFramings:", yaml);
            // PortraitRoundedRect + SuperCaidaBannerMask (mismas que Tío/Perro).
            StringAssert.Contains("guid: 9e267c51933443df90b45a49da5308a1", yaml);
            StringAssert.Contains("guid: e4b7c2a19f8d4e6a9c1d2b3a4e5f6071", yaml);
            StringAssert.Contains("Situation: 0", yaml);
            StringAssert.Contains("Situation: 3", yaml);
            // Legacy panel Portrait/PortraitHold retirados (MasterArt/HoldArt + máscara).
            StringAssert.Contains("Portrait: {fileID: 0}", yaml);
            StringAssert.Contains("PortraitHold: {fileID: 0}", yaml);
            Assert.That(File.Exists(Path.Combine(Application.dataPath, "Characters/Lombriz/panel.png")), Is.False);
            Assert.That(File.Exists(Path.Combine(Application.dataPath, "Characters/Lombriz/panel_hold.png")), Is.False);
        }

        [Test]
        public void BrigadaB12_SeatB_IsLombriz()
        {
            Assert.That(File.Exists(BrigadaAssetPath), Is.True);
            string yaml = File.ReadAllText(BrigadaAssetPath);
            // SeatA = Tío, SeatB = Lombriz.
            StringAssert.Contains("guid: 96eaf232889d46a4a02eaf38bda21aee", yaml);
            StringAssert.Contains("guid: 66c6d54ea7234266b2accfa995af8569", yaml);
        }
    }
}
