using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Inspector de ítem: ficha + pan/zoom/rotar/flip de MaskFramings (mismo patrón que personajes).
    /// </summary>
    [CustomEditor(typeof(ItemDefinition))]
    public sealed class ItemDefinitionArtEditor : UnityEditor.Editor
    {
        private const float PreviewSize = 200f;
        private const string ItemIconMaskPath =
            "Assets/Malandro/Content/Masks/ItemIconRoundedRect.asset";

        private int framingIndex;
        private bool dragging;
        private Vector2 lastMouse;

        public override void OnInspectorGUI()
        {
            ItemDefinition item = (ItemDefinition)target;

            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            bool holdPreviewChanged = DrawPropertiesWithHoldPreviewToggle(item);
            bool defaultChanged = EditorGUI.EndChangeCheck() || holdPreviewChanged;
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Encuadre — vista previa (pan / zoom / rotar / flip)", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            bool framingHold = EditorGUILayout.ToggleLeft(
                new GUIContent(
                    "Previsualizar Hold Art (editor)",
                    "Muestra Hold Art en esta previa y en slots. Solo editor; no se guarda en el asset."),
                GetHoldPreview(item));
            if (EditorGUI.EndChangeCheck())
            {
                SetHoldPreview(item, framingHold);
                holdPreviewChanged = true;
                defaultChanged = true;
                PushFramingToScene(item);
            }

            EditorGUILayout.HelpBox(
                "Arrastrá = pan. Rueda = zoom. Botones = rotar 90° / flip.\n"
                + "Valores en Mask Framings de ESTA ficha; Powerup 0/1 (ItemSlotView) usan los mismos.\n"
                + "Botón «VISUALIZAR» junto a Hold Art = previa Hold solo en editor.",
                MessageType.Info);

            if (item.MasterArt == null)
            {
                EditorGUILayout.HelpBox(
                    "Master Art vacío: asigná el Sprite del ítem arriba. "
                    + "Sin Master Art la previa y los slots no muestran el ítem.",
                    MessageType.Warning);
            }

            bool addedFraming = DrawAddDefaultFramingButtons(item);
            if (addedFraming)
                defaultChanged = true;

            if (item.MaskFramings == null || item.MaskFramings.Length == 0)
            {
                EditorGUILayout.HelpBox(
                    "Mask Framings vacío: usá «Crear framing Icon por defecto».",
                    MessageType.Warning);
                if (defaultChanged)
                    PushFramingToScene(item);
                return;
            }

            framingIndex = Mathf.Clamp(framingIndex, 0, item.MaskFramings.Length - 1);
            string[] labels = new string[item.MaskFramings.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                ItemMaskFraming f = item.MaskFramings[i];
                string maskName = f != null && f.Mask != null ? f.Mask.name : "(sin máscara)";
                string sit = f != null ? f.ResolvedKey : "?";
                labels[i] = i + ": " + sit + " / " + maskName;
            }

            EditorGUI.BeginChangeCheck();
            framingIndex = EditorGUILayout.Popup("Framing", framingIndex, labels);
            bool framingSelectionChanged = EditorGUI.EndChangeCheck();

            ItemMaskFraming framing = item.MaskFramings[framingIndex];
            if (framing == null)
            {
                EditorGUILayout.HelpBox("Entrada de framing nula.", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField(
                "Máscara: " + (framing.Mask != null ? framing.Mask.name : "(ninguna)")
                + "   |   Situación: " + framing.ResolvedKey,
                EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            Vector2 newOffset = EditorGUILayout.Vector2Field("Offset (px locales de la máscara)", framing.Offset);
            float newZoom = EditorGUILayout.Slider("Zoom", framing.Zoom, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
            float newRot = EditorGUILayout.FloatField("Rotación (°)", framing.RotationDegrees);
            bool newFlipX = EditorGUILayout.Toggle("Flip horizontal", framing.FlipHorizontal);
            bool newFlipY = EditorGUILayout.Toggle("Flip vertical", framing.FlipVertical);
            bool numericChanged = EditorGUI.EndChangeCheck();
            if (numericChanged)
            {
                Undo.RecordObject(item, "Edit item framing fields");
                framing.Offset = newOffset;
                framing.Zoom = newZoom;
                framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(newRot);
                framing.FlipHorizontal = newFlipX;
                framing.FlipVertical = newFlipY;
                EditorUtility.SetDirty(item);
            }

            bool buttonChanged = DrawTransformButtons(item, framing);

            bool previewHold = CharacterArtMath.UseHoldArtForEditorPreview(
                GetHoldPreview(item), Application.isPlaying);
            Sprite art = item.ResolveArt(framing.Situation, previewHold);
            if (art == null)
                art = item.MasterArt;

            Rect previewRect = GUILayoutUtility.GetRect(PreviewSize, PreviewSize, GUILayout.ExpandWidth(true));
            previewRect.height = PreviewSize;
            previewRect.width = Mathf.Min(previewRect.width, PreviewSize * 1.6f);
            EditorGUI.DrawRect(previewRect, new Color(0.12f, 0.12f, 0.14f, 1f));

            if (art != null)
            {
                Rect texRect = ShrinkCentered(previewRect, 0.82f);
                GUI.DrawTexture(texRect, art.texture, ScaleMode.ScaleToFit, true);
            }
            else
            {
                EditorGUI.LabelField(previewRect, "Sin arte", EditorStyles.centeredGreyMiniLabel);
            }

            bool inputChanged = HandlePreviewInput(previewRect, item, framing);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(
                string.Format("Off ({0:0.#},{1:0.#})  Z {2:0.##}  Rot {3:0}°  Flip {4}/{5}",
                    framing.Offset.x, framing.Offset.y, framing.Zoom,
                    framing.RotationDegrees,
                    framing.FlipHorizontal ? "H" : "-",
                    framing.FlipVertical ? "V" : "-"));
            if (GUILayout.Button("Reset", GUILayout.Width(64f)))
            {
                Undo.RecordObject(item, "Reset item framing");
                framing.Offset = Vector2.zero;
                framing.Zoom = 1f;
                framing.RotationDegrees = 0f;
                framing.FlipHorizontal = false;
                framing.FlipVertical = false;
                EditorUtility.SetDirty(item);
                inputChanged = true;
            }
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button(
                    new GUIContent(
                        "Aplicar framing a Item Slots",
                        "Reaplica arte/framing a Powerup 0/1 vivos (Scene / Prefab Mode)."),
                    GUILayout.Height(22f)))
            {
                PushFramingToScene(item);
                buttonChanged = true;
            }

            if (defaultChanged || numericChanged || framingSelectionChanged || buttonChanged || inputChanged)
                PushFramingToScene(item);
        }

        private bool DrawPropertiesWithHoldPreviewToggle(ItemDefinition item)
        {
            bool holdPreviewChanged = false;
            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (iterator.propertyPath == "m_Script")
                {
                    using (new EditorGUI.DisabledScope(true))
                        EditorGUILayout.PropertyField(iterator, true);
                    continue;
                }

                if (iterator.name == "HoldArt" || iterator.propertyPath == "HoldArt")
                {
                    bool on = GetHoldPreview(item);
                    const float toggleW = 96f;
                    Rect line = EditorGUILayout.GetControlRect(true);
                    Rect propRect = new Rect(line.x, line.y, Mathf.Max(40f, line.width - toggleW - 6f), line.height);
                    Rect togRect = new Rect(propRect.xMax + 4f, line.y, toggleW, line.height);
                    EditorGUI.BeginProperty(propRect, new GUIContent("Hold Art"), iterator);
                    EditorGUI.PropertyField(propRect, iterator, new GUIContent("Hold Art"), true);
                    EditorGUI.EndProperty();

                    bool next = GUI.Toggle(
                        togRect,
                        on,
                        new GUIContent(
                            "VISUALIZAR",
                            "VISUALIZAR Hold Art en Inspector y slots (solo editor)"),
                        EditorStyles.miniButton);
                    if (next != on)
                    {
                        SetHoldPreview(item, next);
                        holdPreviewChanged = true;
                        PushFramingToScene(item);
                        Repaint();
                    }

                    if (next && item.HoldArt == null)
                    {
                        EditorGUILayout.HelpBox(
                            "Hold Art vacío: la previa usa Master Art.",
                            MessageType.Info);
                    }

                    continue;
                }

                EditorGUILayout.PropertyField(iterator, true);
            }

            return holdPreviewChanged;
        }

        private bool DrawAddDefaultFramingButtons(ItemDefinition item)
        {
            bool hasIcon = ItemArtResolve.HasExactSituationFraming(item, ItemArtSituation.Icon);
            if (hasIcon)
            {
                EditorGUILayout.LabelField("MaskFramings: Icon OK.", EditorStyles.miniLabel);
                return false;
            }

            bool changed = false;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Añadir Mask Framings", EditorStyles.boldLabel);
            if (GUILayout.Button(
                    new GUIContent(
                        "Crear framing Icon por defecto",
                        "Crea Situation Icon + máscara ItemIconRoundedRect."),
                    GUILayout.Height(26f)))
            {
                MaskDefinition mask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(ItemIconMaskPath);
                if (mask == null)
                {
                    EditorUtility.DisplayDialog(
                        "Malandro",
                        "No se encontró la máscara:\n" + ItemIconMaskPath
                        + "\nCorré Malandro → Ensure Item Slots Editable (crea la máscara).",
                        "OK");
                }
                else
                {
                    Undo.RecordObject(item, "Create default Item MaskFraming");
                    ItemMaskFraming created;
                    if (ItemArtResolve.TryAddDefaultSituationFraming(
                            item, ItemArtSituation.Icon, mask, out created))
                    {
                        EditorUtility.SetDirty(item);
                        framingIndex = 0;
                        PushFramingToScene(item);
                        Repaint();
                        changed = true;
                    }
                }
            }
            EditorGUILayout.EndVertical();
            return changed;
        }

        private static bool DrawTransformButtons(ItemDefinition item, ItemMaskFraming framing)
        {
            bool changed = false;
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Rotar 90° ↺", GUILayout.Height(22f)))
            {
                Undo.RecordObject(item, "Rotate item framing CCW");
                framing.ApplyFraming(CharacterArtMath.WithRotationDelta(framing.ToFraming(), 90f));
                EditorUtility.SetDirty(item);
                changed = true;
            }
            if (GUILayout.Button("Rotar 90° ↻", GUILayout.Height(22f)))
            {
                Undo.RecordObject(item, "Rotate item framing CW");
                framing.ApplyFraming(CharacterArtMath.WithRotationDelta(framing.ToFraming(), -90f));
                EditorUtility.SetDirty(item);
                changed = true;
            }
            if (GUILayout.Button("Flip H", GUILayout.Height(22f)))
            {
                Undo.RecordObject(item, "Flip item framing H");
                framing.ApplyFraming(CharacterArtMath.WithFlipX(framing.ToFraming()));
                EditorUtility.SetDirty(item);
                changed = true;
            }
            if (GUILayout.Button("Flip V", GUILayout.Height(22f)))
            {
                Undo.RecordObject(item, "Flip item framing V");
                framing.ApplyFraming(CharacterArtMath.WithFlipY(framing.ToFraming()));
                EditorUtility.SetDirty(item);
                changed = true;
            }
            EditorGUILayout.EndHorizontal();
            return changed;
        }

        private bool HandlePreviewInput(Rect previewRect, ItemDefinition item, ItemMaskFraming framing)
        {
            bool changed = false;
            Event e = Event.current;
            if (!previewRect.Contains(e.mousePosition) && e.type != EventType.MouseDrag && e.type != EventType.MouseUp)
                return false;

            if (e.type == EventType.ScrollWheel && previewRect.Contains(e.mousePosition))
            {
                Undo.RecordObject(item, "Zoom item framing");
                framing.ApplyFraming(CharacterArtMath.WithZoom(framing.ToFraming(), -e.delta.y * 0.05f));
                EditorUtility.SetDirty(item);
                e.Use();
                Repaint();
                changed = true;
            }

            if (e.type == EventType.MouseDown && e.button == 0 && previewRect.Contains(e.mousePosition))
            {
                dragging = true;
                lastMouse = e.mousePosition;
                e.Use();
            }

            if (e.type == EventType.MouseDrag && dragging)
            {
                Undo.RecordObject(item, "Pan item framing");
                Vector2 delta = e.mousePosition - lastMouse;
                lastMouse = e.mousePosition;
                framing.ApplyFraming(CharacterArtMath.WithPan(framing.ToFraming(), delta.x, -delta.y));
                EditorUtility.SetDirty(item);
                e.Use();
                Repaint();
                changed = true;
            }

            if (e.type == EventType.MouseUp && e.button == 0)
            {
                dragging = false;
                e.Use();
            }

            return changed;
        }

        private static void PushFramingToScene(ItemDefinition item)
        {
            bool hold = GetHoldPreview(item);
            var views = ItemSlotView.CollectEditorSlotViews();
            for (int i = 0; i < views.Count; i++)
            {
                ItemSlotView view = views[i];
                if (view == null) continue;
                if (view.PreviewItem == item || view.UsesItem(item))
                    view.Apply(item, hold);
            }
#if UNITY_EDITOR
            SceneView.RepaintAll();
#endif
        }

        private static bool GetHoldPreview(ItemDefinition item)
        {
            string path = AssetDatabase.GetAssetPath(item);
            if (string.IsNullOrEmpty(path)) return false;
            string guid = AssetDatabase.AssetPathToGUID(path);
            return SessionState.GetBool("Malandro.ItemHoldArtPreview." + guid, false);
        }

        private static void SetHoldPreview(ItemDefinition item, bool value)
        {
            string path = AssetDatabase.GetAssetPath(item);
            if (string.IsNullOrEmpty(path)) return;
            string guid = AssetDatabase.AssetPathToGUID(path);
            SessionState.SetBool("Malandro.ItemHoldArtPreview." + guid, value);
        }

        private static Rect ShrinkCentered(Rect r, float factor)
        {
            float w = r.width * factor;
            float h = r.height * factor;
            return new Rect(r.x + (r.width - w) * 0.5f, r.y + (r.height - h) * 0.5f, w, h);
        }
    }
}
