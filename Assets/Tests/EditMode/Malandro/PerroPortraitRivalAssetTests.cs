using System.IO;
using Malandro.Content;
using Malandro.Core;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Perro (Borbotones SeatB) puede ser rival si el jugador elige Pcerdos:
    /// necesita MaskFraming PortraitRival (Situation 6) editable en Inspector.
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

        [Test]
        public void TryAddPortraitRivalFramingFromPortrait_CopiesAndIsIdempotent()
        {
            var character = ScriptableObject.CreateInstance<CharacterDefinition>();
            try
            {
                var mask = ScriptableObject.CreateInstance<MaskDefinition>();
                character.MaskFramings = new[]
                {
                    new CharacterMaskFraming
                    {
                        Mask = mask,
                        Situation = CharacterArtSituation.Portrait,
                        Offset = new Vector2(-10f, -20f),
                        Zoom = 1.5f
                    }
                };

                CharacterMaskFraming created;
                Assert.That(
                    CharacterArtResolve.TryAddPortraitRivalFramingFromPortrait(
                        character, null, out created),
                    Is.True);
                Assert.That(created, Is.Not.Null);
                Assert.That(created.Situation, Is.EqualTo(CharacterArtSituation.PortraitRival));
                Assert.That(created.Mask, Is.SameAs(mask));
                Assert.That(created.Offset.x, Is.EqualTo(-10f));
                Assert.That(created.Zoom, Is.EqualTo(1.5f));
                Assert.That(character.MaskFramings.Length, Is.EqualTo(2));
                Assert.That(
                    CharacterArtResolve.HasExactSituationFraming(
                        character, CharacterArtSituation.PortraitRival),
                    Is.True);

                CharacterMaskFraming again;
                Assert.That(
                    CharacterArtResolve.TryAddPortraitRivalFramingFromPortrait(
                        character, null, out again),
                    Is.False,
                    "No duplicar PortraitRival");
                Assert.That(character.MaskFramings.Length, Is.EqualTo(2));

                Object.DestroyImmediate(mask);
            }
            finally
            {
                Object.DestroyImmediate(character);
            }
        }
    }
}
