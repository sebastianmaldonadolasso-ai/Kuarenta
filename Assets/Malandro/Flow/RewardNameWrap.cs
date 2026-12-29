using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Escribe el nombre del reward con saltos de línea. No cambia fuente, tamaño ni rect.
    /// </summary>
    public static class RewardNameWrap
    {
        public static void Apply(Text text, string name)
        {
            if (text == null) return;
            string source = name ?? string.Empty;
            RectTransform rect = text.rectTransform;
            float width = rect != null ? rect.rect.width : 0f;
            string next = source;
            if (width > 1f && source.Length > 0)
                next = SpanishNameWrap.Wrap(source, width, piece => Measure(text, piece));
            if (text.text != next)
                text.text = next;
        }

        private static float Measure(Text text, string piece)
        {
            TextGenerationSettings settings = text.GetGenerationSettings(new Vector2(10000f, 10000f));
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            settings.generateOutOfBounds = true;
            float pixels = text.cachedTextGeneratorForLayout.GetPreferredWidth(piece ?? string.Empty, settings);
            float unit = text.pixelsPerUnit;
            if (unit <= 0f) unit = 1f;
            return pixels / unit;
        }
    }
}
