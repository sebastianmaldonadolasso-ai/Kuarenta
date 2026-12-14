using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Menús dedicados del banner Super caída (archivo chico para que no se pierdan
    /// si MatchPrefabBuilder tiene errores de compilación).
    /// </summary>
    public static class SuperCaidaBannerMenu
    {
        public const string MenuPathEnsure =
            "Malandro/Ensure Super Caida Banner Editable";
        public const string MenuPathEnsureAccent =
            "Malandro/Ensure Super Caída Banner Editable";
        public const string MenuPathSubmenu =
            "Malandro/Super Caida Banner/Ensure Editable";

        [MenuItem(MenuPathEnsure, false, 50)]
        [MenuItem(MenuPathEnsureAccent, false, 51)]
        [MenuItem(MenuPathSubmenu, false, 52)]
        public static void EnsureEditable()
        {
            MatchPrefabBuilder.EnsureSuperCaidaBannerEditable();
            EditorUtility.DisplayDialog(
                "Malandro — Super caída",
                "Banner Super caída listo.\n\n"
                + "• Capas: Banner BG / Banner Mask / Banner Label / Banner Frame\n"
                + "• Play → F5 → botón «Super caída»\n"
                + "• Framing: Tio_borracho → MaskFramings (SuperCaida)\n\n"
                + "Rutas de menú:\n"
                + "  " + MenuPathEnsure + "\n"
                + "  " + MenuPathSubmenu,
                "OK");
        }

        [MenuItem(MenuPathEnsure, true)]
        [MenuItem(MenuPathEnsureAccent, true)]
        [MenuItem(MenuPathSubmenu, true)]
        public static bool EnsureEditableValidate()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        [MenuItem("Malandro/Super Caida Banner/Log Menu Paths", false, 60)]
        public static void LogMenuPaths()
        {
            Debug.Log(
                "[Malandro] Menús Super caída:\n"
                + "  " + MenuPathEnsure + "\n"
                + "  " + MenuPathEnsureAccent + "\n"
                + "  " + MenuPathSubmenu + "\n"
                + "Play: F5 abre FX Debug Menu.");
        }
    }
}
