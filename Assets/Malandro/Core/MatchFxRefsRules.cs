using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Contrato de referencias FX editables en MatchUiRefs / MatchCanvas.
    /// Banner Super caída vive en SuperCaidaBanner.prefab (instancia anidada).
    /// </summary>
    public static class MatchFxRefsRules
    {
        public static readonly string[] RequiredFxRefNames =
        {
            "FxOverlayRoot",
            "FxSuperCaidaBanner",
            "FxBannerBg",
            "FxBannerPortrait",
            "FxBannerFrame",
            "FxBannerLabel",
            "FxCaidaImage",
            "FxLimpiaRoot",
            "FxLimpiaLabel"
        };

        /// <summary>Nodos que deben existir en MatchCanvas (sin el banner, que es prefab propio).</summary>
        public static readonly string[] RequiredFxNodeNames =
        {
            "FX Overlay",
            "VFX Caida",
            "Limpia Root",
            "Limpia Label"
        };

        /// <summary>Nodos del prefab SuperCaidaBanner.prefab.</summary>
        public static readonly string[] RequiredBannerNodeNames =
        {
            "SuperCaidaBanner",
            "Banner BG",
            "Banner Portrait",
            "Banner Mask",
            "Banner Frame",
            "Banner Label"
        };

        /// <summary>
        /// Un Graphic UI solo se ve si el GameObject está activo Y el componente enabled.
        /// (Bug: prefab tenía Image.enabled=0 y solo se hacía SetActive en el GO.)
        /// </summary>
        public static bool IsGraphicVisible(bool gameObjectActiveInHierarchy, bool graphicEnabled)
        {
            return gameObjectActiveInHierarchy && graphicEnabled;
        }

        /// <summary>
        /// True si el FX Overlay dibuja por encima del HUD del MatchCanvas (sorting 0).
        /// </summary>
        public static bool FxOverlaySortsAboveHud(bool overrideSorting, int sortingOrder, int matchCanvasSortingOrder = 0)
        {
            if (!overrideSorting) return false;
            return sortingOrder > matchCanvasSortingOrder;
        }

        public static List<string> MissingRequiredRefs(IDictionary<string, bool> presentByName)
        {
            List<string> missing = new List<string>();
            for (int i = 0; i < RequiredFxRefNames.Length; i++)
            {
                string name = RequiredFxRefNames[i];
                bool ok;
                if (presentByName == null || !presentByName.TryGetValue(name, out ok) || !ok)
                    missing.Add(name);
            }
            return missing;
        }

        public static string FormatMissingMessage(IList<string> missing)
        {
            if (missing == null || missing.Count == 0) return string.Empty;
            return "Faltan referencias FX obligatorias en MatchUiRefs/MatchCanvas: "
                   + string.Join(", ", missing)
                   + ". Corre Malandro > Ensure Super Caida Banner Editable / Build Prefabs.";
        }
    }
}
