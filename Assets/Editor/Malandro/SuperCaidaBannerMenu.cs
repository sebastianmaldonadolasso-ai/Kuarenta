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
                + "• Expandí SuperCaidaBanner en Hierarchy (hijos BG/Mask/Label/Frame)\n"
                + "• Rect tool: Banner Mask = recorte; Art = pose\n"
                + "• Art → framing: Malandro/Capture Banner Art Rect To SuperCaida Framing\n"
                + "• Inspector Tio → MaskFramings SuperCaida = sync en vivo\n"
                + "• Play → F5 → «Super caída»",
                "OK");
        }

        [MenuItem(MenuPathEnsure, true)]
        public static bool EnsureEditableValidate()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }
    }
}
