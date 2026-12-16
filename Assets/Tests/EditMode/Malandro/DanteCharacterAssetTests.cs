using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Dante = Player (Us Seat A): MasterArt + MaskFramings Portrait/SuperCaida.
    /// </summary>
    public sealed class DanteCharacterAssetTests
    {
        private static string DanteAssetPath =>
            Path.Combine(Application.dataPath, "Characters/Dante/Dante.asset");

        private static string BorbotonesAssetPath =>
            Path.Combine(Application.dataPath, "Teams/Los_Borbotones/Los Borbotones.asset");

        private static string LayoutAssetPath =>
            Path.Combine(Application.dataPath, "Resources/Malandro/MatchLayoutSettings.asset");

        private static string BannerPrefabPath =>
            Path.Combine(Application.dataPath, "Malandro/Prefabs/Combat/SuperCaidaBanner.prefab");

        [Test]
        public void Dante_HasMasterArtAndSharedMaskFramings()
        {
            Assert.That(File.Exists(DanteAssetPath), Is.True);
            string yaml = File.ReadAllText(DanteAssetPath);
            StringAssert.Contains("MasterArt:", yaml);
            StringAssert.Contains("guid: 619e1a0558b2cf04892f2ba94ff43f89", yaml); // resources/Dante.png
            StringAssert.Contains("HoldArt:", yaml);
            StringAssert.Contains("guid: 55011978df7b5544d96798d637fc6844", yaml); // resources/Hold.png
            StringAssert.Contains("MaskFramings:", yaml);
            StringAssert.Contains("guid: 9e267c51933443df90b45a49da5308a1", yaml); // Portrait mask
            StringAssert.Contains("guid: e4b7c2a19f8d4e6a9c1d2b3a4e5f6071", yaml); // SuperCaida mask
            StringAssert.Contains("Situation: 0", yaml);
            StringAssert.Contains("Situation: 3", yaml);
            StringAssert.Contains("SuperCaida: 1", yaml);
        }

        [Test]
        public void Borbotones_SeatA_IsDante()
        {
            Assert.That(File.Exists(BorbotonesAssetPath), Is.True);
            string yaml = File.ReadAllText(BorbotonesAssetPath);
            StringAssert.Contains("guid: a5475dabd4d14557af0ff5a538558da8", yaml); // SeatA Dante
            StringAssert.Contains("guid: 3b5738e22f0d494dafbaba54c78ed7e8", yaml); // SeatB Perro
        }

        [Test]
        public void BannerPrefab_PreviewCharacter_IsDante_ForPrefabModeOnly()
        {
            // Prefab Mode framing edit uses PreviewCharacter. Play / F5 seat buttons must
            // resolve via CharacterFromTeamCast (PlayerTeam), not MatchLayout TestSeat.
            Assert.That(File.Exists(BannerPrefabPath), Is.True);
            string banner = File.ReadAllText(BannerPrefabPath);
            StringAssert.Contains("guid: a5475dabd4d14557af0ff5a538558da8", banner, "Banner Mask PreviewCharacter = Dante");
            StringAssert.Contains("PreviewSituation: 3", banner);
        }

        [Test]
        public void Layout_TestSeatCharacter_IsCleared_SoPlayUsesTeamCast()
        {
            // Regresión 967f2db: TestSeat=Player + Dante stole Play/F5 banners from
            // PlayerTeam cast (PCerdos → Selena). Keep override cleared; Prefab Mode
            // Dante lives only on SuperCaidaBanner.PreviewCharacter.
            Assert.That(File.Exists(LayoutAssetPath), Is.True);
            string layout = File.ReadAllText(LayoutAssetPath);
            StringAssert.Contains("TestSeatCharacter: {fileID: 0}", layout,
                "TestSeatCharacter must be cleared so CharacterForSeat uses team cast");
            Assert.That(layout.Contains("TestSeatCharacter: {fileID: 11400000, guid: a5475dabd4d14557af0ff5a538558da8"),
                Is.False,
                "Do not hard-wire TestSeatCharacter=Dante in MatchLayoutSettings");
        }
    }
}
