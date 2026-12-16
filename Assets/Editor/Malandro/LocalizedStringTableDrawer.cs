using Malandro.Content;
using Malandro.Core;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Pestañas a la derecha: English / Portuguese / French / Spanish + añadir locale.
    /// </summary>
    [CustomPropertyDrawer(typeof(LocalizedStringTable))]
    public sealed class LocalizedStringTableDrawer : PropertyDrawer
    {
        private const string TabIndexKeyPrefix = "Malandro.LocalizedStringTable.Tab.";

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            SerializedProperty entries = property.FindPropertyRelative("Entries");
            EnsureEntries(entries);

            float line = EditorGUIUtility.singleLineHeight;
            float pad = EditorGUIUtility.standardVerticalSpacing;
            // Header + tabs row + text area (~5 lines) + optional locale code + buttons
            float textH = line * 5f + 4f;
            float extra = 0f;
            int tab = GetTabIndex(property, entries);
            if (tab >= 0 && tab < entries.arraySize)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(tab);
                SerializedProperty locale = entry.FindPropertyRelative("Locale");
                if (locale != null && !LocaleCodes.IsDefaultFour(locale.stringValue))
                    extra = line + pad;
            }

            return line + pad + line + pad + textH + extra + line + pad;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            SerializedProperty entries = property.FindPropertyRelative("Entries");
            EnsureEntries(entries);

            EditorGUI.BeginProperty(position, label, property);

            float line = EditorGUIUtility.singleLineHeight;
            float pad = EditorGUIUtility.standardVerticalSpacing;
            Rect row = new Rect(position.x, position.y, position.width, line);

            // Título a la izquierda; pestañas a la derecha.
            GUIContent title = label != null && !string.IsNullOrEmpty(label.text)
                ? label
                : new GUIContent("Text");
            float titleW = Mathf.Min(EditorStyles.boldLabel.CalcSize(title).x + 8f, position.width * 0.42f);
            Rect titleRect = new Rect(row.x, row.y, titleW, line);
            EditorGUI.LabelField(titleRect, title, EditorStyles.boldLabel);

            Rect tabsRect = new Rect(row.x + titleW, row.y, row.width - titleW, line);
            int tab = DrawTabs(tabsRect, property, entries);

            row.y += line + pad;

            if (tab < 0 || tab >= entries.arraySize)
            {
                EditorGUI.EndProperty();
                return;
            }

            SerializedProperty entry = entries.GetArrayElementAtIndex(tab);
            SerializedProperty localeProp = entry.FindPropertyRelative("Locale");
            SerializedProperty textProp = entry.FindPropertyRelative("Text");

            bool isCustom = localeProp != null && !LocaleCodes.IsDefaultFour(localeProp.stringValue);
            if (isCustom)
            {
                Rect localeRow = new Rect(row.x, row.y, row.width, line);
                EditorGUI.BeginChangeCheck();
                string nextLocale = EditorGUI.TextField(
                    localeRow,
                    new GUIContent("Locale code", "Ej. de, ja, it"),
                    localeProp.stringValue);
                if (EditorGUI.EndChangeCheck())
                    localeProp.stringValue = LocaleCodes.Normalize(nextLocale);
                row.y += line + pad;
            }

            float textH = line * 5f + 4f;
            Rect textRect = new Rect(row.x, row.y, row.width, textH);
            string localeLabel = LocaleCodes.DisplayLabel(
                localeProp != null ? localeProp.stringValue : "?");
            EditorGUI.LabelField(
                new Rect(textRect.x, textRect.y - 2f, textRect.width, 0f),
                GUIContent.none);
            textProp.stringValue = EditorGUI.TextArea(textRect, textProp.stringValue ?? string.Empty);
            row.y += textH + pad;

            Rect btnRow = new Rect(row.x, row.y, row.width, line);
            float btnW = 120f;
            Rect addRect = new Rect(btnRow.xMax - btnW, btnRow.y, btnW, line);
            if (GUI.Button(addRect, new GUIContent("+ Locale", "Añadir otro idioma")))
            {
                string code = PromptNewLocaleCode(entries);
                if (!string.IsNullOrEmpty(code))
                {
                    int newIndex = entries.arraySize;
                    entries.arraySize++;
                    SerializedProperty created = entries.GetArrayElementAtIndex(newIndex);
                    created.FindPropertyRelative("Locale").stringValue = code;
                    created.FindPropertyRelative("Text").stringValue = string.Empty;
                    SetTabIndex(property, newIndex);
                }
            }

            if (isCustom)
            {
                Rect removeRect = new Rect(addRect.x - btnW - 6f, btnRow.y, btnW, line);
                if (GUI.Button(removeRect, new GUIContent("Remove locale", "Quitar este idioma extra")))
                {
                    entries.DeleteArrayElementAtIndex(tab);
                    SetTabIndex(property, Mathf.Clamp(tab - 1, 0, Mathf.Max(0, entries.arraySize - 1)));
                }
            }

            EditorGUI.LabelField(
                new Rect(btnRow.x, btnRow.y, Mathf.Max(40f, addRect.x - btnRow.x - 8f), line),
                localeLabel + " — qué hace el ítem",
                EditorStyles.miniLabel);

            EditorGUI.EndProperty();
        }

        private static int DrawTabs(Rect tabsRect, SerializedProperty property, SerializedProperty entries)
        {
            int count = entries.arraySize;
            if (count <= 0) return 0;

            var labels = new string[count + 1];
            for (int i = 0; i < count; i++)
            {
                SerializedProperty locale = entries.GetArrayElementAtIndex(i)
                    .FindPropertyRelative("Locale");
                labels[i] = LocaleCodes.DisplayLabel(locale != null ? locale.stringValue : "?");
                // Pestañas cortas para caber a la derecha.
                if (labels[i] == "English") labels[i] = "EN";
                else if (labels[i] == "Portuguese") labels[i] = "PT";
                else if (labels[i] == "French") labels[i] = "FR";
                else if (labels[i] == "Spanish") labels[i] = "ES";
            }

            labels[count] = "+";

            int tab = Mathf.Clamp(GetTabIndex(property, entries), 0, count - 1);
            int next = GUI.Toolbar(tabsRect, tab, labels);
            if (next == count)
            {
                string code = PromptNewLocaleCode(entries);
                if (!string.IsNullOrEmpty(code))
                {
                    int newIndex = entries.arraySize;
                    entries.arraySize++;
                    SerializedProperty created = entries.GetArrayElementAtIndex(newIndex);
                    created.FindPropertyRelative("Locale").stringValue = code;
                    created.FindPropertyRelative("Text").stringValue = string.Empty;
                    SetTabIndex(property, newIndex);
                    return newIndex;
                }

                return tab;
            }

            if (next != tab)
                SetTabIndex(property, next);
            return next;
        }

        private static string PromptNewLocaleCode(SerializedProperty entries)
        {
            // Sin EditorInputDialog nativo: usar un código sugerido editable vía prompt simple.
            string code = "de";
            for (int n = 0; n < 8; n++)
            {
                string candidate = n == 0 ? code : "loc" + n;
                if (!LocaleExists(entries, candidate))
                {
                    code = candidate;
                    break;
                }
            }

            // Mini prompt: Toolbar "+" ya eligió; pedimos confirmación con TextField en dialog.
            bool ok = ShowLocalePrompt(ref code);
            if (!ok) return null;
            code = LocaleCodes.Normalize(code);
            if (string.IsNullOrEmpty(code)) return null;
            if (LocaleExists(entries, code))
            {
                EditorUtility.DisplayDialog("Malandro", "Ese locale ya existe: " + code, "OK");
                return null;
            }

            return code;
        }

        private static bool ShowLocalePrompt(ref string code)
        {
            // Unity no tiene input dialog; usamos DisplayDialog complex workaround via
            // EditorUtility + valor por defecto. Alternativa: campo en inspector tras +.
            // Aquí fijamos el código y el usuario lo edita en "Locale code" si es custom.
            return EditorUtility.DisplayDialog(
                "Add locale",
                "Se añadirá el locale \"" + code
                + "\". Podés cambiar el código en el campo Locale code.\n\n¿Añadir?",
                "Add",
                "Cancel");
        }

        private static bool LocaleExists(SerializedProperty entries, string locale)
        {
            string want = LocaleCodes.Normalize(locale);
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty loc = entries.GetArrayElementAtIndex(i)
                    .FindPropertyRelative("Locale");
                if (loc != null && LocaleCodes.Normalize(loc.stringValue) == want)
                    return true;
            }

            return false;
        }

        private static void EnsureEntries(SerializedProperty entries)
        {
            if (entries == null || !entries.isArray) return;
            if (entries.arraySize > 0) return;

            string[] codes = LocaleCodes.DefaultFour;
            entries.arraySize = codes.Length;
            for (int i = 0; i < codes.Length; i++)
            {
                SerializedProperty e = entries.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Locale").stringValue = codes[i];
                e.FindPropertyRelative("Text").stringValue = string.Empty;
            }
        }

        private static int GetTabIndex(SerializedProperty property, SerializedProperty entries)
        {
            string key = TabIndexKeyPrefix + property.propertyPath;
            int tab = SessionState.GetInt(key, 0);
            if (entries == null || entries.arraySize <= 0) return 0;
            return Mathf.Clamp(tab, 0, entries.arraySize - 1);
        }

        private static void SetTabIndex(SerializedProperty property, int tab)
        {
            string key = TabIndexKeyPrefix + property.propertyPath;
            SessionState.SetInt(key, tab);
        }
    }
}
