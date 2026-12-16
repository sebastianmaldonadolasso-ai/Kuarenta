using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Inspector de ítem: mover/escalar máscara (cuadrada) + arte, previa en vivo en Powerup 0/1.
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
                "Powerup 0 / Powerup 1 = slots inferiores del HUD (MatchCanvas).\n"
                + "Máscara: solo cuadrada por ahora (tamaño = lado).\n"
                + "Arte: arrastrá = pan, rueda = zoom. Cambios se ven en vivo en los slots.\n"
                + "Arte fuente: Assets/Items/<categoría>/resources/.",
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
                "Máscara asset: " + (framing.Mask != null ? framing.Mask.name : "(ninguna)")
                + "   |   Situación: " + framing.ResolvedKey,
                EditorStyles.boldLabel);

            bool maskChanged = DrawMaskControls(item, framing);
            bool artChanged = DrawArtControls(item, framing);
            bool buttonChanged = DrawArtTransformButtons(item, framing);

            bool previewHold = CharacterArtMath.UseHoldArtForEditorPreview(
                GetHoldPreview(item), Application.isPlaying);
            Sprite art = item.ResolveArt(framing.Situation, previewHold);
            if (art == null)
                art = item.MasterArt;

            Rect previewRect = GUILayoutUtility.GetRect(PreviewSize, PreviewSize, GUILayout.ExpandWidth(true));
            previewRect.height = PreviewSize;
            previewRect.width = Mathf.Min(previewRect.width, PreviewSize * 1.6f);
            DrawFramedPreview(previewRect, framing, art);

            bool inputChanged = HandleArtPreviewInput(previewRect, item, framing);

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

        private static bool DrawMaskControls(ItemDefinition item, ItemMaskFraming framing)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Máscara (mover / escalar — cuadrada)", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            Vector2 maskOff = EditorGUILayout.Vector2Field("Posición máscara", framing.MaskOffset);
            float maskSize = EditorGUILayout.Slider(
                "Tamaño (lado □)",
                framing.ResolvedSquareMaskSize,
                ItemMath.MinSquareMaskSize,
                ItemMath.MaxSquareMaskSize);
            bool changed = EditorGUI.EndChangeCheck();
            if (changed)
            {
                Undo.RecordObject(item, "Edit item mask framing");
                framing.MaskOffset = maskOff;
                framing.MaskSize = ItemMath.ClampSquareMaskSize(maskSize);
                EditorUtility.SetDirty(item);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset máscara", GUILayout.Height(20f)))
            {
                Undo.RecordObject(item, "Reset item mask");
                framing.MaskOffset = Vector2.zero;
                framing.MaskSize = ItemMath.DefaultSquareMaskSize;
                EditorUtility.SetDirty(item);
                changed = true;
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            return changed;
        }

        private static bool DrawArtControls(ItemDefinition item, ItemMaskFraming framing)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Arte (mover / escalar dentro de la máscara)", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            Vector2 newOffset = EditorGUILayout.Vector2Field("Offset arte", framing.Offset);
            float newZoom = EditorGUILayout.Slider(
                "Zoom arte", framing.Zoom, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
            float newRot = EditorGUILayout.FloatField("Rotación (°)", framing.RotationDegrees);
            bool newFlipX = EditorGUILayout.Toggle("Flip horizontal", framing.FlipHorizontal);
            bool newFlipY = EditorGUILayout.Toggle("Flip vertical", framing.FlipVertical);
            bool changed = EditorGUI.EndChangeCheck();
            if (changed)
            {
                Undo.RecordObject(item, "Edit item art framing");
                framing.Offset = newOffset;
                framing.Zoom = newZoom;
                framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(newRot);
                framing.FlipHorizontal = newFlipX;
                framing.FlipVertical = newFlipY;
                EditorUtility.SetDirty(item);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset arte", GUILayout.Height(20f)))
            {
                Undo.RecordObject(item, "Reset item art framing");
                framing.Offset = Vector2.zero;
                framing.Zoom = 1f;
                framing.RotationDegrees = 0f;
                framing.FlipHorizontal = false;
                framing.FlipVertical = false;
                EditorUtility.SetDirty(item);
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
                float artW = maskRect.width * zoom;
                float artH = maskRect.height * zoom;
                // Rough cover: keep aspect
                float aspect = art.rect.width / Mathf.Max(1f, art.rect.height);
                if (aspect >= 1f) artH = artW / aspect;
                else artW = artH * aspect;
                artW *= zoom;
                artH *= zoom;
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

        private static bool DrawArtTransformButtons(ItemDefinition item, ItemMaskFraming framing)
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

        private bool HandleArtPreviewInput(Rect previewRect, ItemDefinition item, ItemMaskFraming framing)
        {
            bool changed = false;
            Event e = Event.current;
            if (!previewRect.Contains(e.mousePosition) && e.type != EventType.MouseDrag && e.type != EventType.MouseUp)
                return false;

            if (e.type == EventType.ScrollWheel && previewRect.Contains(e.mousePosition))
            {
                Undo.RecordObject(item, "Zoom item art");
                framing.ApplyFraming(CharacterArtMath.WithZoom(framing.ToFraming(), -e.delta.y * 0.05f));
                EditorUtility.SetDirty(item);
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
                Undo.RecordObject(item, "Pan item art");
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
                draggingArt = false;
                e.Use();
            }

            return changed;
        }

        private static void PushFramingToScene(ItemDefinition item)
        {
            bool hold = GetHoldPreview(item);
            // Previa en vivo: aplicar a todos los Powerup 0/1 abiertos (Scene / Prefab Mode).
            ItemSlotView.EditorApplyItemToAllSlots(item, hold, onlyMatching: false);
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
