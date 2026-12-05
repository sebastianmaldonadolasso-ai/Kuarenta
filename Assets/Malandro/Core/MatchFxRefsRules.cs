using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Contrato de referencias FX editables en MatchUiRefs / MatchCanvas.
    /// </summary>
    public static class MatchFxRefsRules
    {
        public static readonly string[] RequiredFxRefNames =
        {
            "FxOverlayRoot",
            "FxBannerBg",
            "FxBannerPortrait",
            "FxBannerFrame",
            "FxBannerLabel",
            "FxCaidaImage",
            "FxLimpiaRoot",
            "FxLimpiaLabel"
        };

        public static readonly string[] RequiredFxNodeNames =
        {
            "FX Overlay",
            "Banner BG",
            "Banner Portrait",
            "Banner Frame",
            "Banner Label",
            "VFX Caida",
            "Limpia Root",
            "Limpia Label"
        };

        /// <summary>
        /// Un Graphic UI solo se ve si el GameObject está activo Y el componente enabled.
        /// (Bug: prefab tenía Image.enabled=0 y solo se hacía SetActive en el GO.)
        /// </summary>
        public static bool IsGraphicVisible(bool gameObjectActiveInHierarchy, bool graphicEnabled)
        {
            return gameObjectActiveInHierarchy && graphicEnabled;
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
                   + ". Corre Malandro > Validate Match FX Refs / Build Editable Match Prefabs.";
        }
    }
}
