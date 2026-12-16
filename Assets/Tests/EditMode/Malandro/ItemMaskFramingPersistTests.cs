using Malandro.Content;
using Malandro.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// MaskSize debe persistir como el Inspector: SerializedProperty + dirty, no solo campo C#.
    /// </summary>
    public sealed class ItemMaskFramingPersistTests
    {
        [Test]
        public void SerializedProperty_WriteMaskSize_UpdatesItemDefinition()
        {
            ItemDefinition item = ScriptableObject.CreateInstance<ItemDefinition>();
            try
            {
                item.MaskFramings = new[]
                {
                    new ItemMaskFraming
                    {
                        Situation = ItemArtSituation.Icon,
                        MaskSize = ItemMath.DefaultSquareMaskSize,
                        MaskOffset = Vector2.zero,
                        Zoom = 1f
                    }
                };

                SerializedObject so = new SerializedObject(item);
                SerializedProperty framings = so.FindProperty("MaskFramings");
                Assert.That(framings, Is.Not.Null);
                Assert.That(framings.arraySize, Is.EqualTo(1));

                SerializedProperty entry = framings.GetArrayElementAtIndex(0);
                SerializedProperty maskSize = entry.FindPropertyRelative("MaskSize");
                SerializedProperty maskOffset = entry.FindPropertyRelative("MaskOffset");
                Assert.That(maskSize, Is.Not.Null);
                Assert.That(maskOffset, Is.Not.Null);

                maskSize.floatValue = 156f;
                maskOffset.vector2Value = new Vector2(12f, -4f);
                so.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(item.MaskFramings[0].MaskSize, Is.EqualTo(156f));
                Assert.That(item.MaskFramings[0].MaskOffset, Is.EqualTo(new Vector2(12f, -4f)));
            }
            finally
            {
                Object.DestroyImmediate(item);
            }
        }

        [Test]
        public void SquareMaskSizeFromSizeDelta_MatchesRectToolLargerAxis()
        {
            // Rect Tool puede dejar width≠height; el lado guardado es el mayor.
            Assert.That(ItemMath.SquareMaskSizeFromSizeDelta(140f, 100f), Is.EqualTo(140f));
        }
    }
}
