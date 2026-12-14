using UnityEditor;

namespace Malandro.Editor
{
    /// <summary>
    /// Menú único del banner Super caída.
    /// </summary>
    public static class SuperCaidaBannerMenu
    {
        public const string MenuPathEnsure = "Malandro/Ensure Super Caida Banner Editable";

        [MenuItem(MenuPathEnsure, false, 50)]
        public static void EnsureEditable()
        {
            SuperCaidaBannerBuilder.EnsureEditable();
            EditorUtility.DisplayDialog(
                "Malandro — Super caída",
                "Banner en prefab propio.\n\n"
                + "• Abrí: Assets/Malandro/Prefabs/Combat/SuperCaidaBanner.prefab\n"
                + "• Capas: Banner BG / Banner Mask / Banner Label / Banner Frame\n"
                + "• MatchCanvas referencia la instancia bajo FX Overlay\n"
                + "• Play → F5 → «Super caída»\n"
                + "• Framing: Tio_borracho → MaskFramings (SuperCaida)",
                "OK");
        }

        [MenuItem(MenuPathEnsure, true)]
        public static bool EnsureEditableValidate()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }
    }
}
