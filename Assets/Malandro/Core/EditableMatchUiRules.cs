using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Contrato: la UI visual del combate vive en prefab/escena.
    /// El runtime no debe crear estos nodos (solo cartas desde prefab + vuelos temporales).
    /// </summary>
    public static class EditableMatchUiRules
    {
        public static readonly string[] RequiredVisualNodeNames =
        {
            "MatchCanvas",
            "Arena Floor",
            "Arena Table",
            "Score Us",
            "Score Them",
            "Pile Us",
            "Pile Them",
            "Carton Power Bar Us",
            "Carton Power Bar Them",
            "Powerup 0",
            "Powerup 1",
            "Seat Partner",
            "Seat Partner Back",
            "Seat RivalA",
            "Seat RivalA Back",
            "Seat RivalB",
            "Seat RivalB Back",
            "Playable 3x3",
            "Hand cards",
            "Hold Slot Marker",
            "Cursor",
            "Card flights",
            "FX Overlay",
            "VFX Caida",
            "Limpia Root",
            "Damage Badge Us",
            "Damage Badge Them",
            "Hit Callout Us",
            "Hit Callout Them",
            "Chromatic Overlay"
        };

        public static readonly string[] RequiredSeatChildNames =
        {
            "Portrait Mask",
            "Light",
            "Arrow",
            "Think"
        };

        /// <summary>
        /// Nodos del banner Super caída (prefab propio SuperCaidaBanner.prefab).
        /// </summary>
        public static readonly string[] RequiredSuperCaidaBannerNodeNames =
        {
            "SuperCaidaBanner",
            "Banner BG",
            "Banner Portrait",
            "Banner Mask",
            "Banner Frame",
            "Banner Label"
        };

        /// <summary>
        /// Nombres que el runtime SÍ puede crear (excepciones documentadas).
        /// Contenedores HUD (asientos, FX Overlay, Card flights, banners) NO están aquí.
        /// </summary>
        public static bool IsAllowedRuntimeVisualName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            // Cartas desde prefab + hijos visuales de la carta.
            // "Card flights" es contenedor HUD serializado, no carta runtime.
            if (name.StartsWith("Table card ") || name.StartsWith("Hold "))
                return true;
            if (name.StartsWith("Card ") && name != "Card flights")
                return true;
            if (name.StartsWith("Pile card"))
                return true;
            if (name == "Flight" || name == "Face" || name == "Back" || name == "FlipRoot"
                || name == "Shadow" || name == "HoldGlow" || name == "HoldFront")
                return true;
            // Input (no es HUD de combate).
            if (name == "EventSystem")
                return true;
            // Partículas limpia efímeras bajo Limpia Root ya serializado.
            if (name.StartsWith("Limpia Particle"))
                return true;
            return false;
        }

        public static List<string> MissingRequired(ICollection<string> presentNames)
        {
            List<string> missing = new List<string>();
            if (presentNames == null) return missing;
            HashSet<string> set = new HashSet<string>(presentNames);
            for (int i = 0; i < RequiredVisualNodeNames.Length; i++)
            {
                if (!set.Contains(RequiredVisualNodeNames[i]))
                    missing.Add(RequiredVisualNodeNames[i]);
            }
            return missing;
        }
    }
}
