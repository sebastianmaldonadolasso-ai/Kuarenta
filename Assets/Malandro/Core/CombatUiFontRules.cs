using System.Collections.Generic;

namespace Malandro.Core
{
    /// <summary>
    /// Todos los Text de combate deben usar Bangers-Custom (Assets/Art/Fonts).
    /// </summary>
    public static class CombatUiFontRules
    {
        public const string BangersAssetGuid = "7f3b434cbeb3ce944a9a55ca75ee661f";
        public const string BangersAssetPath = "Assets/Art/Fonts/Bangers-Custom.ttf";
        public const string BuiltinLegacyFontGuid = "0000000000000000e000000000000000";

        public static readonly string[] RequiredCombatTextNodeNames =
        {
            "Banner Label",
            "Limpia Label",
            "HP number",
            "Feedback",
            "History body",
            "History title",
            "Pause title",
            "Pause hint"
        };

        public static bool IsBangersFontGuid(string guid)
        {
            return !string.IsNullOrEmpty(guid) && guid == BangersAssetGuid;
        }

        public static bool IsForbiddenBuiltinFontGuid(string guid)
        {
            return guid == BuiltinLegacyFontGuid || guid == "0000000000000000e000000000000000";
        }

        /// <summary>
        /// Extrae guids de m_Font en YAML de prefab; marca los que no son Bangers.
        /// </summary>
        public static List<string> FindNonBangersFontLines(string prefabYaml)
        {
            List<string> bad = new List<string>();
            if (string.IsNullOrEmpty(prefabYaml)) return bad;
            const string key = "m_Font: {fileID:";
            int i = 0;
            while (i < prefabYaml.Length)
            {
                int at = prefabYaml.IndexOf(key, i);
                if (at < 0) break;
                int lineEnd = prefabYaml.IndexOf('\n', at);
                if (lineEnd < 0) lineEnd = prefabYaml.Length;
                string line = prefabYaml.Substring(at, lineEnd - at).Trim();
                if (line.IndexOf(BangersAssetGuid) < 0)
                    bad.Add(line);
                i = lineEnd + 1;
            }
            return bad;
        }

        public static string FormatFontFailure(IList<string> badLines)
        {
            if (badLines == null || badLines.Count == 0) return string.Empty;
            return "Textos de combate sin Bangers-Custom (guid " + BangersAssetGuid + "): "
                   + badLines.Count + " referencia(s). Asigna Assets/Art/Fonts/Bangers-Custom.ttf en el Inspector. "
                   + "Ejemplos: " + badLines[0];
        }
    }
}
