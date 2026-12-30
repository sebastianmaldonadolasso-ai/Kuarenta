using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    public sealed class NewCharacterAssetTests
    {
        private static readonly string[] ExpectedMasterGuids =
        {
            "53622b3b4262272448e9ae438c3a34f2",
            "01ef1bfa043e808408cad93208b08ba4",
            "a00aa6d887fd3144faabc5cef5634f25",
            "4e45756eef22bae449ca895759b134ea",
            "e80b3dd2b82c2b94b8b10a303a494c05",
            "2452b39e7132f5c428dd37bc0a1d2a2f",
            "a120ff983095bac4f84508bbba1b009b",
            "79719c9840ed505469c03dd60c7190e1",
            "a133083feca3e2048b1fb69ffc613e51",
            "cbf9560b53dcf1c47b34b1cdd452a5de"
        };

        private static readonly string[] ExpectedHoldGuids =
        {
            "2f3bb2d905da8274ea54e749e27e4c43",
            "fe2fbf43fd4e1b845b76e31237c5f20f",
            "b16f96b63e95f1b42aa2c9f736b6578b",
            "eada28117e4d3674496ce8ae7f8e0917",
            "a52cd55ab07f9054e852d1eeb6cce1c3",
            "3c2fdc38866586f4298fc488de876f38",
            "fdd9f09e9f5ee774fba4477cf3fd2aa9",
            "072921cfb60233a47afbff72d047a8d4",
            "0509d8f68dde6bb47b81afc55fc8ec06",
            "59dd64b883fbc634da7cc358017afd58"
        };

        private static readonly string[] AssetGuids =
        {
            "c13a7e91b4d24f6083a5c7e9d1f20413",
            "c14a7e91b4d24f6083a5c7e9d1f20414",
            "c15a7e91b4d24f6083a5c7e9d1f20415",
            "c16a7e91b4d24f6083a5c7e9d1f20416",
            "c17a7e91b4d24f6083a5c7e9d1f20417",
            "c18a7e91b4d24f6083a5c7e9d1f20418",
            "c19a7e91b4d24f6083a5c7e9d1f20419",
            "c20a7e91b4d24f6083a5c7e9d1f20420",
            "c21a7e91b4d24f6083a5c7e9d1f20421",
            "c22a7e91b4d24f6083a5c7e9d1f20422"
        };

        [Test]
        public void Character13Through22_WireFolderArtAndStayOutOfTeamSelect()
        {
            string roster = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Malandro/ContentRoster.asset"));
            string teamSelect = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/SeleccionEquipo.unity"));
            string dante = File.ReadAllText(Path.Combine(Application.dataPath, "Characters/Dante/Dante.asset"));
            StringAssert.Contains("Offset: {x: -49.333313, y: -153.3335}", dante);

            for (int i = 0; i < 10; i++)
            {
                int number = 13 + i;
                string name = "Character" + number;
                string assetPath = Path.Combine(Application.dataPath, "Characters/" + name + "/" + name + ".asset");
                Assert.That(File.Exists(assetPath), Is.True, assetPath);
                string yaml = File.ReadAllText(assetPath);
                StringAssert.Contains("Id: " + name, yaml);
                StringAssert.Contains("guid: " + ExpectedMasterGuids[i], yaml);
                StringAssert.Contains("guid: " + ExpectedHoldGuids[i], yaml);
                StringAssert.Contains("MaskFramings: []", yaml);
                StringAssert.DoesNotContain(AssetGuids[i], roster);
                StringAssert.DoesNotContain(AssetGuids[i], teamSelect);
            }

            string[] teamFiles = Directory.GetFiles(Path.Combine(Application.dataPath, "Teams"), "*.asset", SearchOption.AllDirectories);
            for (int t = 0; t < teamFiles.Length; t++)
            {
                string teamYaml = File.ReadAllText(teamFiles[t]);
                for (int i = 0; i < AssetGuids.Length; i++)
                    StringAssert.DoesNotContain(AssetGuids[i], teamYaml, teamFiles[t]);
            }
        }
    }
}
