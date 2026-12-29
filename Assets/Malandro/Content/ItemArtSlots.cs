using System;
using Malandro.Core;
using UnityEngine;

namespace Malandro.Content
{
    /// <summary>Encuadre por máscara + situación, propio del ítem.</summary>
    [Serializable]
    public sealed class ItemMaskFraming
    {
        public MaskDefinition Mask;
        public ItemArtSituation Situation = ItemArtSituation.Icon;
        [Tooltip("Clave libre opcional (situaciones futuras).")]
        public string CustomKey;

        [Header("Máscara (cuadrada por ahora)")]
        [Tooltip("Offset del rectángulo de máscara dentro del slot Powerup.")]
        public Vector2 MaskOffset;
        [Tooltip("Lado del cuadrado de máscara (px). Solo cuadrada por ahora.")]
        [Min(8f)] public float MaskSize = ItemMath.DefaultSquareMaskSize;

        [Header("Arte (dentro de la máscara)")]
        [Tooltip("Pan del arte dentro de la máscara.")]
        public Vector2 Offset;
        [Min(0.1f)] public float Zoom = 1f;
        [Tooltip("Rotación Z en grados (antihorario).")]
        public float RotationDegrees;
        public bool FlipHorizontal;
        public bool FlipVertical;

        public float ResolvedSquareMaskSize
        {
            get { return ItemMath.ClampSquareMaskSize(MaskSize); }
        }

        public string ResolvedKey
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(CustomKey)) return CustomKey.Trim();
                return ItemMath.SituationKey(Situation);
            }
        }

        public ArtFraming ToFraming()
        {
            return new ArtFraming
            {
                OffsetX = Offset.x,
                OffsetY = Offset.y,
                Zoom = Zoom,
                RotationDegrees = RotationDegrees,
                FlipX = FlipHorizontal,
                FlipY = FlipVertical
            };
        }

        public void ApplyFraming(ArtFraming framing)
        {
            Offset = new Vector2(framing.OffsetX, framing.OffsetY);
            Zoom = framing.Zoom;
            RotationDegrees = framing.RotationDegrees;
            FlipHorizontal = framing.FlipX;
            FlipVertical = framing.FlipY;
        }
    }

    /// <summary>Resolución de sprites de ítem (testable vía wrappers).</summary>
    public static class ItemArtResolve
    {
        public static Sprite ResolveSprite(ItemDefinition item, ItemArtSituation situation)
        {
            if (item == null) return null;
            // Ítems no usan Hold: siempre MasterArt (situación solo afecta framing).
            if (item.MasterArt != null)
                return item.MasterArt;
            return null;
        }

        public static ItemMaskFraming FindFraming(
            ItemDefinition item,
            MaskDefinition mask,
            ItemArtSituation situation)
        {
            if (item == null || item.MaskFramings == null) return null;
            string key = ItemMath.SituationKey(situation);
            for (int i = 0; i < item.MaskFramings.Length; i++)
            {
                ItemMaskFraming entry = item.MaskFramings[i];
                if (entry == null) continue;
                if (mask != null && entry.Mask != mask) continue;
                if (mask == null && entry.Mask != null) continue;
                if (!string.Equals(entry.ResolvedKey, key, StringComparison.OrdinalIgnoreCase))
                    continue;
                return entry;
            }
            return null;
        }

        public static ArtFraming GetFramingOrDefault(
            ItemDefinition item,
            MaskDefinition mask,
            ItemArtSituation situation)
        {
            ItemMaskFraming entry = FindFraming(item, mask, situation);
            return entry != null ? entry.ToFraming() : ArtFraming.Default;
        }

        public static bool HasExactSituationFraming(ItemDefinition item, ItemArtSituation situation)
        {
            return FindFramingExactIgnoringMask(item, situation) != null;
        }

        private static ItemMaskFraming FindFramingExactIgnoringMask(
            ItemDefinition item,
            ItemArtSituation situation)
        {
            if (item == null || item.MaskFramings == null) return null;
            for (int i = 0; i < item.MaskFramings.Length; i++)
            {
                ItemMaskFraming entry = item.MaskFramings[i];
                if (entry == null) continue;
                if (!string.IsNullOrWhiteSpace(entry.CustomKey)) continue;
                if (entry.Situation != situation) continue;
                return entry;
            }
            return null;
        }

        /// <summary>
        /// Crea MaskFraming con Situation + máscara (Offset 0, Zoom 1).
        /// False si ya existía esa Situation o falta máscara.
        /// </summary>
        public static bool TryAddDefaultSituationFraming(
            ItemDefinition item,
            ItemArtSituation situation,
            MaskDefinition mask,
            out ItemMaskFraming created)
        {
            created = null;
            if (item == null || mask == null) return false;
            if (HasExactSituationFraming(item, situation)) return false;

            created = new ItemMaskFraming
            {
                Mask = mask,
                Situation = situation,
                CustomKey = string.Empty,
                MaskOffset = Vector2.zero,
                MaskSize = ItemMath.DefaultSquareMaskSize,
                Offset = Vector2.zero,
                Zoom = 1f,
                RotationDegrees = 0f,
                FlipHorizontal = false,
                FlipVertical = false
            };
            AppendMaskFraming(item, created);
            return true;
        }

        /// <summary>Framing Icon de la ficha (ignora máscara exacta).</summary>
        public static ItemMaskFraming FindIconFraming(ItemDefinition item)
        {
            return FindFramingExactIgnoringMask(item, ItemArtSituation.Icon);
        }

        /// <summary>
        /// Situación donde se guarda el framing de una pantalla.
        /// Las pantallas cuadradas comparten Icon. Reward y Codex quedan aparte.
        /// </summary>
        public static ItemArtSituation FramingSituationForScreen(ItemArtSituation situation)
        {
            if (situation == ItemArtSituation.Reward) return ItemArtSituation.Reward;
            if (situation == ItemArtSituation.Codex) return ItemArtSituation.Codex;
            return ItemArtSituation.Icon;
        }

        /// <summary>
        /// Framing de una pantalla. Selección de equipo, versus, popup de versus,
        /// partida y popup de recompensa del mapa leen la máscara cuadrada (Icon).
        /// Reward no cae a Icon: el ícono de reward no usa el recorte de máscara.
        /// </summary>
        public static ItemMaskFraming FindScreenFraming(
            ItemDefinition item,
            ItemArtSituation situation)
        {
            ItemArtSituation stored = FramingSituationForScreen(situation);
            if (stored == ItemArtSituation.Reward || stored == ItemArtSituation.Codex)
                return FindFramingExactIgnoringMask(item, stored);
            return FindIconFraming(item);
        }

        /// <summary>
        /// Aplica el framing Reward como desplazamiento sobre el rectángulo de la escena.
        /// Offset 0 y Zoom 1 dejan el ícono donde está el layout.
        /// </summary>
        public static void ApplyRewardIconFraming(
            RectTransform icon,
            ItemDefinition item,
            Vector2 restPosition,
            Vector3 restScale,
            bool restStored)
        {
            if (icon == null || !restStored) return;
            ItemMaskFraming framing = FindScreenFraming(item, ItemArtSituation.Reward);
            Vector2 offset = framing != null ? framing.Offset : Vector2.zero;
            float zoom = framing != null ? framing.Zoom : 1f;
            if (zoom < 0.1f) zoom = 0.1f;
            float rot = framing != null ? framing.RotationDegrees : 0f;
            bool flipX = framing != null && framing.FlipHorizontal;
            bool flipY = framing != null && framing.FlipVertical;
            icon.anchoredPosition = restPosition + offset;
            float sx = restScale.x * zoom * (flipX ? -1f : 1f);
            float sy = restScale.y * zoom * (flipY ? -1f : 1f);
            icon.localScale = new Vector3(sx, sy, restScale.z);
            icon.localRotation = Quaternion.Euler(0f, 0f, rot);
        }

        private static void AppendMaskFraming(ItemDefinition item, ItemMaskFraming entry)
        {
            ItemMaskFraming[] old = item.MaskFramings;
            int n = old != null ? old.Length : 0;
            var next = new ItemMaskFraming[n + 1];
            if (n > 0) Array.Copy(old, next, n);
            next[n] = entry;
            item.MaskFramings = next;
        }
    }
}
