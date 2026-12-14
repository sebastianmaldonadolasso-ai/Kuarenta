using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Menú único del banner Super caída (no duplicar MenuItem aquí ni en MatchPrefabBuilder).
    /// </summary>
    public static class SuperCaidaBannerMenu
    {
        public const string MenuPathEnsure = "Malandro/Ensure Super Caida Banner Editable";

        [MenuItem(MenuPathEnsure, false, 50)]
        public static void EnsureEditable()
        {
            MatchPrefabBuilder.EnsureSuperCaidaBannerEditable();
            EditorUtility.DisplayDialog(
                "Malandro — Super caída",
                "Banner Super caída listo.\n\n"
                + "• Capas: Banner BG / Banner Mask / Banner Label / Banner Frame\n"
                + "• Play → F5 → botón «Super caída»\n"
                + "• Framing: Tio_borracho → MaskFramings (SuperCaida)\n\n"
                + "Menú: " + MenuPathEnsure,
                "OK");
        }

        [MenuItem(MenuPathEnsure, true)]
        public static bool EnsureEditableValidate()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }
    }
}
