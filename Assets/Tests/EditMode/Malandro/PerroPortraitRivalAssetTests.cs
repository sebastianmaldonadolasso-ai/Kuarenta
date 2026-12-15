using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Perro (Borbotones SeatB) puede ser rival si el jugador elige Pcerdos:
    /// necesita MaskFraming PortraitRival (Situation 6) editable en Inspector.
    /// Nota: Malandro.Tests solo referencia Malandro.Core (no Assembly-CSharp / Content).
    /// </summary>
    public sealed class PerroPortraitRivalAssetTests
    {
        private static readonly string PerroAssetPath = Path.GetFullPath(Path.Combine(
            Application.dataPath, "Characters/Perro/Perro.asset"));

        [Test]
        public void Perro_HasPortraitAndPortraitRivalMaskFramings()
        {
            Assert.That(File.Exists(PerroAssetPath), Is.True);
            string yaml = File.ReadAllText(PerroAssetPath);
            // PortraitRoundedRect mask
            StringAssert.Contains("guid: 9e267c51933443df90b45a49da5308a1", yaml);
            // Situation Portrait = 0 and PortraitRival = 6
            StringAssert.Contains("Situation: 0", yaml);
            StringAssert.Contains("Situation: 6", yaml);
            // SuperCaida still present
            StringAssert.Contains("Situation: 3", yaml);
        }
    }
}
