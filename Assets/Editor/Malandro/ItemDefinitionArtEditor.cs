using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Inspector de ítem: mover/escalar máscara (cuadrada) + arte, previa en vivo en Powerup 0/1.
    /// Edita MaskFramings vía SerializedProperty para que Save persista MaskSize/Offset.
    /// </summary>
    [CustomEditor(typeof(ItemDefinition))]
    public sealed class ItemDefinitionArtEditor : UnityEditor.Editor
    {
        private const float PreviewSize = 200f;
        private const string ItemIconMaskPath =
            "Assets/Malandro/Content/Masks/ItemIconRoundedRect.asset";
        private const string MatchCanvasPrefabPath =
            "Assets/Malandro/Prefabs/Combat/MatchCanvas.prefab";

        private int framingIndex;
        private bool draggingArt;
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
            EditorGUILayout.LabelField("Encuadre — máscara + arte (como personajes)", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            bool framingHold = EditorGUILayout.ToggleLeft(
                new GUIContent(
                    "Previsualizar Hold Art (editor)",
                    "Muestra Hold Art en esta previa y en Powerup 0/1. Solo editor."),
                GetHoldPreview(item));
            if (EditorGUI.EndChangeCheck())
            {
                SetHoldPreview(item, framingHold);
                holdPreviewChanged = true;
                defaultChanged = true;
                PushFramingToScene(item);
            }

            EditorGUILayout.HelpBox(
                "Powerup 0 / Powerup 1 = slots inferiores del HUD.\n"
                + "Rect Tool en Item Mask: el tamaño vive en Hierarchy (como Portrait). Ctrl+S lo escribe a MaskSize del asset.\n"
                + "«Aplicar a Powerup» / sliders del Inspector sí empujan MaskSize → Scene. Tras Play/Stop se restaura desde el asset.\n"
                + "Arte: Assets/Items/<categoría>/resources/.",
                MessageType.Info);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent("Abrir MatchCanvas", "Prefab Mode — Powerup 0/1."),
                    GUILayout.Height(22f)))
            {
                Object prefab = AssetDatabase.LoadAssetAtPath<Object>(MatchCanvasPrefabPath);
                if (prefab != null) AssetDatabase.OpenAsset(prefab);
                else
                    EditorUtility.DisplayDialog("Malandro", "No se encontró:\n" + MatchCanvasPrefabPath, "OK");
            }
            if (GUILayout.Button(
                    new GUIContent(
                        "Aplicar a Powerup 0/1",
                        "Reaplica máscara/arte a los ItemSlotView vivos."),
                    GUILayout.Height(22f)))
            {
                PushFramingToScene(item);
                defaultChanged = true;
            }
            EditorGUILayout.EndHorizontal();

            if (item.MasterArt == null)
            {
                EditorGUILayout.HelpBox(
                    "Master Art vacío: asigná un Sprite (p. ej. Assets/Items/.../resources/).",
                    MessageType.Warning);
            }

            bool addedFraming = DrawAddDefaultFramingButtons(item);
            if (addedFraming)
                defaultChanged = true;

            SerializedProperty framingsProp = serializedObject.FindProperty("MaskFramings");
            if (framingsProp == null || !framingsProp.isArray || framingsProp.arraySize == 0)
            {
                EditorGUILayout.HelpBox(
                    "Mask Framings vacío: usá «Crear framing Icon por defecto».",
                    MessageType.Warning);
                if (defaultChanged)
                    PushFramingToScene(item);
                return;
            }

            framingIndex = Mathf.Clamp(framingIndex, 0, framingsProp.arraySize - 1);
            string[] labels = new string[framingsProp.arraySize];
            for (int i = 0; i < labels.Length; i++)
            {
                ItemMaskFraming f = item.MaskFramings != null && i < item.MaskFramings.Length
                    ? item.MaskFramings[i]
                    : null;
                string maskName = f != null && f.Mask != null ? f.Mask.name : "(sin máscara)";
                string sit = f != null ? f.ResolvedKey : "?";
                labels[i] = i + ": " + sit + " / " + maskName;
            }

            EditorGUI.BeginChangeCheck();
            framingIndex = EditorGUILayout.Popup("Framing", framingIndex, labels);
            bool framingSelectionChanged = EditorGUI.EndChangeCheck();

            SerializedProperty entryProp = framingsProp.GetArrayElementAtIndex(framingIndex);
            ItemMaskFraming framing = item.MaskFramings[framingIndex];
            if (entryProp == null || framing == null)
            {
                EditorGUILayout.HelpBox("Entrada de framing nula.", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField(
                "Máscara asset: " + (framing.Mask != null ? framing.Mask.name : "(ninguna)")
                + "   |   Situación: " + framing.ResolvedKey,
                EditorStyles.boldLabel);

            bool maskChanged = DrawMaskControlsSerialized(entryProp);
            bool artChanged = DrawArtControlsSerialized(entryProp);
            bool buttonChanged = DrawArtTransformButtonsSerialized(entryProp, framing);

            if (maskChanged || artChanged || buttonChanged)
            {
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(item);
            }

            // Releer framing tras ApplyModifiedProperties.
            framing = item.MaskFramings[framingIndex];

            bool previewHold = CharacterArtMath.UseHoldArtForEditorPreview(
                GetHoldPreview(item), Application.isPlaying);
            Sprite art = item.ResolveArt(framing.Situation, previewHold);
            if (art == null)
                art = item.MasterArt;

            Rect previewRect = GUILayoutUtility.GetRect(PreviewSize, PreviewSize, GUILayout.ExpandWidth(true));
            previewRect.height = PreviewSize;
            previewRect.width = Mathf.Min(previewRect.width, PreviewSize * 1.6f);
            DrawFramedPreview(previewRect, framing, art);

            bool inputChanged = HandleArtPreviewInputSerialized(previewRect, entryProp, framing);
            if (inputChanged)
            {
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(item);
                framing = item.MaskFramings[framingIndex];
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(
                string.Format(
                    "Mask ({0:0.#},{1:0.#}) □{2:0}  |  Art Off ({3:0.#},{4:0.#}) Z {5:0.##}",
                    framing.MaskOffset.x, framing.MaskOffset.y, framing.ResolvedSquareMaskSize,
                    framing.Offset.x, framing.Offset.y, framing.Zoom),
                EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();

            if (defaultChanged || maskChanged || artChanged || framingSelectionChanged
                || buttonChanged || inputChanged || holdPreviewChanged)
                PushFramingToScene(item);
        }

        private static bool DrawMaskControlsSerialized(SerializedProperty entryProp)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Máscara (mover / escalar — cuadrada)", EditorStyles.boldLabel);

            SerializedProperty maskOffset = entryProp.FindPropertyRelative("MaskOffset");
            SerializedProperty maskSize = entryProp.FindPropertyRelative("MaskSize");

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(maskOffset, new GUIContent("Posición máscara"));
            float size = ItemMath.ClampSquareMaskSize(
                maskSize.floatValue <= 0.01f ? ItemMath.DefaultSquareMaskSize : maskSize.floatValue);
            float nextSize = EditorGUILayout.Slider(
                "Tamaño (lado □)",
                size,
                ItemMath.MinSquareMaskSize,
                ItemMath.MaxSquareMaskSize);
            bool changed = EditorGUI.EndChangeCheck();
            if (changed)
                maskSize.floatValue = ItemMath.ClampSquareMaskSize(nextSize);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset máscara", GUILayout.Height(20f)))
            {
                maskOffset.vector2Value = Vector2.zero;
                maskSize.floatValue = ItemMath.DefaultSquareMaskSize;
                changed = true;
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            return changed;
        }

        private static bool DrawArtControlsSerialized(SerializedProperty entryProp)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Arte (mover / escalar dentro de la máscara)", EditorStyles.boldLabel);

            SerializedProperty offset = entryProp.FindPropertyRelative("Offset");
            SerializedProperty zoom = entryProp.FindPropertyRelative("Zoom");
            SerializedProperty rot = entryProp.FindPropertyRelative("RotationDegrees");
            SerializedProperty flipX = entryProp.FindPropertyRelative("FlipHorizontal");
            SerializedProperty flipY = entryProp.FindPropertyRelative("FlipVertical");

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(offset, new GUIContent("Offset arte"));
            zoom.floatValue = EditorGUILayout.Slider(
                "Zoom arte", zoom.floatValue, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
            rot.floatValue = CharacterArtMath.NormalizeRotationDegrees(
                EditorGUILayout.FloatField("Rotación (°)", rot.floatValue));
            flipX.boolValue = EditorGUILayout.Toggle("Flip horizontal", flipX.boolValue);
            flipY.boolValue = EditorGUILayout.Toggle("Flip vertical", flipY.boolValue);
            bool changed = EditorGUI.EndChangeCheck();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset arte", GUILayout.Height(20f)))
            {
                offset.vector2Value = Vector2.zero;
                zoom.floatValue = 1f;
                rot.floatValue = 0f;
                flipX.boolValue = false;
                flipY.boolValue = false;
                changed = true;
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            return changed;
        }

        private static void DrawFramedPreview(Rect previewRect, ItemMaskFraming framing, Sprite art)
        {
            EditorGUI.DrawRect(previewRect, new Color(0.12f, 0.12f, 0.14f, 1f));

            float side = framing.ResolvedSquareMaskSize;
            float pad = 12f;
            float avail = Mathf.Min(previewRect.width, previewRect.height) - pad * 2f;
            float scale = avail / Mathf.Max(side, 1f);
            float drawSide = side * scale;
            Rect maskRect = new Rect(
                previewRect.x + (previewRect.width - drawSide) * 0.5f + framing.MaskOffset.x * scale * 0.15f,
                previewRect.y + (previewRect.height - drawSide) * 0.5f - framing.MaskOffset.y * scale * 0.15f,
                drawSide,
                drawSide);
            EditorGUI.DrawRect(maskRect, new Color(0.22f, 0.24f, 0.28f, 1f));

            if (art != null && art.texture != null)
            {
                float zoom = Mathf.Max(0.1f, framing.Zoom);
                float aspect = art.rect.width / Mathf.Max(1f, art.rect.height);
                float artW = maskRect.width * zoom;
                float artH = maskRect.height * zoom;
                if (aspect >= 1f) artH = artW / aspect;
                else artW = artH * aspect;
                Rect artRect = new Rect(
                    maskRect.x + (maskRect.width - artW) * 0.5f + framing.Offset.x * scale,
                    maskRect.y + (maskRect.height - artH) * 0.5f - framing.Offset.y * scale,
                    artW,
                    artH);
                GUI.BeginClip(maskRect);
                Rect clipped = new Rect(
                    artRect.x - maskRect.x, artRect.y - maskRect.y, artRect.width, artRect.height);
                GUI.DrawTexture(clipped, art.texture, ScaleMode.ScaleAndCrop, true);
                GUI.EndClip();
            }
            else
            {
                EditorGUI.LabelField(maskRect, "Sin arte", EditorStyles.centeredGreyMiniLabel);
            }

            Handles.BeginGUI();
            Handles.color = new Color(0.85f, 0.85f, 0.9f, 0.9f);
            Handles.DrawSolidRectangleWithOutline(
                maskRect, new Color(0, 0, 0, 0), new Color(0.9f, 0.9f, 1f, 0.7f));
            Handles.EndGUI();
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

                // MaskFramings se edita abajo con SerializedProperty (evita stomping al Save).
                if (iterator.name == "MaskFramings" || iterator.propertyPath == "MaskFramings")
                {
                    EditorGUILayout.HelpBox(
                        "Mask Framings: usá los controles de Máscara/Arte de abajo (serializan al Save).",
                        MessageType.None);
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
                        new GUIContent("VISUALIZAR", "VISUALIZAR Hold Art en Inspector y Powerup 0/1"),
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
                EditorGUILayout.LabelField("MaskFramings: Icon OK (máscara cuadrada).", EditorStyles.miniLabel);
                return false;
            }

            bool changed = false;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Añadir Mask Framings", EditorStyles.boldLabel);
            if (GUILayout.Button(
                    new GUIContent(
                        "Crear framing Icon por defecto",
                        "Icon + máscara cuadrada ItemIconRoundedRect (88×88)."),
                    GUILayout.Height(26f)))
            {
                MaskDefinition mask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(ItemIconMaskPath);
                if (mask == null)
                {
                    EditorUtility.DisplayDialog(
                        "Malandro",
                        "No se encontró la máscara:\n" + ItemIconMaskPath
                        + "\nCorré Malandro → Ensure Item Slots Editable.",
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
                        serializedObject.Update();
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

        private bool DrawArtTransformButtonsSerialized(SerializedProperty entryProp, ItemMaskFraming framing)
        {
            bool changed = false;
            SerializedProperty offset = entryProp.FindPropertyRelative("Offset");
            SerializedProperty zoom = entryProp.FindPropertyRelative("Zoom");
            SerializedProperty rot = entryProp.FindPropertyRelative("RotationDegrees");
            SerializedProperty flipX = entryProp.FindPropertyRelative("FlipHorizontal");
            SerializedProperty flipY = entryProp.FindPropertyRelative("FlipVertical");

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Rotar 90° ↺", GUILayout.Height(22f)))
            {
                ArtFraming next = CharacterArtMath.WithRotationDelta(framing.ToFraming(), 90f);
                WriteArtFraming(offset, zoom, rot, flipX, flipY, next);
                changed = true;
            }
            if (GUILayout.Button("Rotar 90° ↻", GUILayout.Height(22f)))
            {
                ArtFraming next = CharacterArtMath.WithRotationDelta(framing.ToFraming(), -90f);
                WriteArtFraming(offset, zoom, rot, flipX, flipY, next);
                changed = true;
            }
            if (GUILayout.Button("Flip H", GUILayout.Height(22f)))
            {
                ArtFraming next = CharacterArtMath.WithFlipX(framing.ToFraming());
                WriteArtFraming(offset, zoom, rot, flipX, flipY, next);
                changed = true;
            }
            if (GUILayout.Button("Flip V", GUILayout.Height(22f)))
            {
                ArtFraming next = CharacterArtMath.WithFlipY(framing.ToFraming());
                WriteArtFraming(offset, zoom, rot, flipX, flipY, next);
                changed = true;
            }
            EditorGUILayout.EndHorizontal();
            return changed;
        }

        private bool HandleArtPreviewInputSerialized(
            Rect previewRect,
            SerializedProperty entryProp,
            ItemMaskFraming framing)
        {
            bool changed = false;
            Event e = Event.current;
            if (!previewRect.Contains(e.mousePosition) && e.type != EventType.MouseDrag && e.type != EventType.MouseUp)
                return false;

            SerializedProperty offset = entryProp.FindPropertyRelative("Offset");
            SerializedProperty zoom = entryProp.FindPropertyRelative("Zoom");
            SerializedProperty rot = entryProp.FindPropertyRelative("RotationDegrees");
            SerializedProperty flipX = entryProp.FindPropertyRelative("FlipHorizontal");
            SerializedProperty flipY = entryProp.FindPropertyRelative("FlipVertical");

            if (e.type == EventType.ScrollWheel && previewRect.Contains(e.mousePosition))
            {
                ArtFraming next = CharacterArtMath.WithZoom(framing.ToFraming(), -e.delta.y * 0.05f);
                WriteArtFraming(offset, zoom, rot, flipX, flipY, next);
                e.Use();
                Repaint();
                changed = true;
            }

            if (e.type == EventType.MouseDown && e.button == 0 && previewRect.Contains(e.mousePosition))
            {
                draggingArt = true;
                lastMouse = e.mousePosition;
                e.Use();
            }

            if (e.type == EventType.MouseDrag && draggingArt)
            {
                Vector2 delta = e.mousePosition - lastMouse;
                lastMouse = e.mousePosition;
                ArtFraming next = CharacterArtMath.WithPan(framing.ToFraming(), delta.x, -delta.y);
                WriteArtFraming(offset, zoom, rot, flipX, flipY, next);
                e.Use();
                Repaint();
                changed = true;
            }

            if (e.type == EventType.MouseUp && e.button == 0)
            {
                draggingArt = false;
                e.Use();
            }

            return changed;
        }

        private static void WriteArtFraming(
            SerializedProperty offset,
            SerializedProperty zoom,
            SerializedProperty rot,
            SerializedProperty flipX,
            SerializedProperty flipY,
            ArtFraming framing)
        {
            offset.vector2Value = new Vector2(framing.OffsetX, framing.OffsetY);
            zoom.floatValue = framing.Zoom;
            rot.floatValue = framing.RotationDegrees;
            flipX.boolValue = framing.FlipX;
            flipY.boolValue = framing.FlipY;
        }

        private static void PushFramingToScene(ItemDefinition item)
        {
            if (item == null) return;
            // SessionState: RefreshPreview/OnValidate resuelven este ítem aunque PreviewItem esté vacío.
            ItemArtEditorPreview.SetLivePreview(item);
            bool hold = GetHoldPreview(item);
            ItemSlotView.EditorApplyItemToAllSlots(item, hold, onlyMatching: false);
            // Segunda pasada tras layout UI (Scene debe coincidir con la previa del Inspector).
            EditorApplication.delayCall += () =>
            {
                if (item == null) return;
                ItemSlotView.EditorApplyItemToAllSlots(item, hold, onlyMatching: false);
            };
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
    }
}
