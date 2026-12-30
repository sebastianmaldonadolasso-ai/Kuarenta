namespace Malandro.Core
{
    /// <summary>Hover de los ítems en combate: escala del slot y encaje del tooltip.</summary>
    public static class ItemHoverMath
    {
        public const float DefaultScale = 1.1f;
        public const float DefaultDurationSec = 0.12f;

        /// <summary>
        /// Un ítem con su habilidad activa no crece con el hover, salvo que acepte otro click.
        /// El tooltip se muestra igual.
        /// </summary>
        public static bool AllowsGrowth(bool effectActive, bool acceptsAnotherClick, bool growWhileActive)
        {
            return !effectActive || acceptsAnotherClick || growWhileActive;
        }

        /// <summary>Avance 0..1 del hover. Duración 0 = instantáneo.</summary>
        public static float Advance(float progress, bool hovered, float dt, float durationSec)
        {
            if (durationSec <= 0f) return hovered ? 1f : 0f;
            float next = progress + (hovered ? dt : -dt) / durationSec;
            return next < 0f ? 0f : next > 1f ? 1f : next;
        }

        /// <summary>Multiplicador de escala. Nunca achica el slot, para no perder el cursor en el borde.</summary>
        public static float Scale(float progress, float hoverScale)
        {
            float target = hoverScale < 1f ? 1f : hoverScale;
            float t = progress < 0f ? 0f : progress > 1f ? 1f : progress;
            float eased = t * t * (3f - 2f * t);
            return t >= 1f ? target : 1f + (target - 1f) * eased;
        }

        /// <summary>Desplazamiento del pivote para que el slot crezca desde su centro.</summary>
        public static float CenterShift(float centerFromPivot, float scale)
        {
            return -centerFromPivot * (scale - 1f);
        }

        /// <summary>Cuánto mover un tramo [start, start+size] para que quede dentro de [min, max].</summary>
        public static float KeepInside(float start, float size, float min, float max)
        {
            if (size >= max - min || start < min) return min - start;
            if (start + size > max) return max - (start + size);
            return 0f;
        }

        /// <summary>Alto extra que necesita el tooltip para que el texto quepa.</summary>
        public static float ExtraHeight(float textHeight, float labelHeight)
        {
            return textHeight > labelHeight ? textHeight - labelHeight : 0f;
        }
    }
}
