using System.Collections.Generic;
using System.Text;
using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Inspector: ficha + pan/zoom/rotar/flip de MaskFramings con refresh en vivo a Scene.
    /// </summary>
    [CustomEditor(typeof(CharacterDefinition))]
    public sealed class CharacterDefinitionArtEditor : UnityEditor.Editor
    {
        private const float PreviewSize = 240f;
        private int framingIndex;
        private bool dragging;
        private Vector2 lastMouse;

        public override void OnInspectorGUI()
        {
            CharacterDefinition character = (CharacterDefinition)target;

            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            bool holdPreviewChanged = DrawPropertiesWithHoldPreviewToggle(character);
            bool defaultChanged = EditorGUI.EndChangeCheck() || holdPreviewChanged;
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Encuadre — vista previa (pan / zoom / rotar / flip)", EditorStyles.boldLabel);

            // Respaldo visible si el botón de la fila Hold Art no se nota.
            EditorGUI.BeginChangeCheck();
            bool framingHold = EditorGUILayout.ToggleLeft(
                new GUIContent(
                    "Previsualizar Hold Art (editor)",
                    "Muestra Hold Art en esta previa y en Scene. Solo editor; no se guarda en el asset ni afecta Play."),
                CharacterArtEditorPreview.GetHoldPreview(character));
            if (EditorGUI.EndChangeCheck())
            {
                CharacterArtEditorPreview.SetHoldPreview(character, framingHold);
                holdPreviewChanged = true;
                defaultChanged = true;
                PushFramingToScene(character);
            }

            EditorGUILayout.HelpBox(
                "Arrastrá = pan. Rueda = zoom. Botones = rotar 90° / flip.\n"
                + "Valores en Mask Framings de ESTA ficha; Scene / Prefab Mode / Play usan los mismos.\n"
                + "Situation SuperCaida → Banner Mask (SuperCaidaBanner.prefab); Portrait → asientos.\n"
                + "Botón «VISUALIZAR» junto a Hold Art (o el checkbox de arriba) = previa Hold solo en editor.",
                MessageType.Info);

            DrawSeatBindingHelp(character);

            if (character.MaskFramings == null || character.MaskFramings.Length == 0)
            {
                EditorGUILayout.HelpBox(
                    "Agregá al menos un Mask Framing (Mask + Situation + Offset/Zoom).",
                    MessageType.Warning);
                if (defaultChanged)
                    PushFramingToScene(character);
                return;
            }

            framingIndex = Mathf.Clamp(framingIndex, 0, character.MaskFramings.Length - 1);
            string[] labels = new string[character.MaskFramings.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                CharacterMaskFraming f = character.MaskFramings[i];
                string maskName = f != null && f.Mask != null ? f.Mask.name : "(sin máscara)";
                string sit = f != null ? f.ResolvedKey : "?";
                labels[i] = i + ": " + sit + " / " + maskName;
            }

            EditorGUI.BeginChangeCheck();
            framingIndex = EditorGUILayout.Popup("Framing", framingIndex, labels);
            bool framingSelectionChanged = EditorGUI.EndChangeCheck();

            CharacterMaskFraming framing = character.MaskFramings[framingIndex];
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
                Undo.RecordObject(character, "Edit framing fields");
                framing.Offset = newOffset;
                framing.Zoom = newZoom;
                framing.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(newRot);
                framing.FlipHorizontal = newFlipX;
                framing.FlipVertical = newFlipY;
                EditorUtility.SetDirty(character);
            }

            bool buttonChanged = DrawTransformButtons(character, framing);

            bool previewHold = CharacterArtMath.UseHoldArtForEditorPreview(
                CharacterArtEditorPreview.GetHoldPreview(character),
                Application.isPlaying);
            Sprite art = character.ResolveArt(framing.Situation, previewHold, 0);
            if (art == null)
                art = character.MasterArt != null ? character.MasterArt : character.Portrait;
            if (previewHold)
            {
                EditorGUILayout.LabelField(
                    "Previa: Hold Art" + (character.HoldArt != null ? "" : " (fallback — Hold Art vacío)"),
                    EditorStyles.miniBoldLabel);
            }

            Vector2 previewMaskSize;
            string previewSource;
            ResolvePreviewMaskSize(character, framing, out previewMaskSize, out previewSource);
            EditorGUILayout.LabelField(
                string.Format("Previa proporción máscara: {0:0.#}×{1:0.#} ({2})",
                    previewMaskSize.x, previewMaskSize.y, previewSource),
                EditorStyles.miniLabel);

            // Sincronizar Scene → Art ANTES de dibujar (antes el Push iba después y la
            // previa usaba framing mientras Scene podía tener Art del Rect tool).
            bool shouldPush = defaultChanged || numericChanged || framingSelectionChanged || buttonChanged;
            if (shouldPush || !CharacterPortraitMaskView.IsFramingApplySuspended)
                PushFramingToScene(character);

            bool coverMask = ResolvePreviewCoverMask(character, framing);
            float layoutSizeW, layoutSizeH, layoutPosX, layoutPosY, layoutSx, layoutSy, layoutRot;
            string layoutSource;
            ResolvePreviewArtLayout(
                character, framing, art, previewMaskSize, coverMask,
                out layoutSizeW, out layoutSizeH, out layoutPosX, out layoutPosY,
                out layoutSx, out layoutSy, out layoutRot, out layoutSource);

            float expectW, expectH, expectX, expectY, expectSx, expectSy, expectRot;
            CharacterArtMath.ComputeMaskedArtLayout(
                Mathf.Max(1f, previewMaskSize.x), Mathf.Max(1f, previewMaskSize.y),
                art != null ? art.rect.width : 1f, art != null ? art.rect.height : 1f,
                framing.ToFraming(), coverMask,
                out expectW, out expectH, out expectX, out expectY,
                out expectSx, out expectSy, out expectRot);
            if (CharacterArtMath.ArtLayoutDiffersFromFraming(
                    layoutSizeW, layoutSizeH, layoutPosX, layoutPosY, layoutSx, layoutSy,
                    expectW, expectH, expectX, expectY, expectSx, expectSy))
            {
                EditorGUILayout.HelpBox(
                    string.Format(
                        "Scene Art ≠ framing.\nArt vivo: pos ({0:0.#},{1:0.#}) size {2:0.#}×{3:0.#} scale {4:0.##}\n"
                        + "Framing: pos ({5:0.#},{6:0.#}) size {7:0.#}×{8:0.#} scale {9:0.##}\n"
                        + "Fuente previa: {10}. Si Rect tool está activo, la previa sigue el Art de Scene.",
                        layoutPosX, layoutPosY, layoutSizeW, layoutSizeH, layoutSx,
                        expectX, expectY, expectW, expectH, expectSx, layoutSource),
                    MessageType.Warning);
            }
            else
            {
                EditorGUILayout.LabelField(
                    string.Format("Previa = {0}: pos ({1:0.#},{2:0.#}) size {3:0.#}×{4:0.#} ×{5:0.##}",
                        layoutSource, layoutPosX, layoutPosY, layoutSizeW, layoutSizeH, layoutSx),
                    EditorStyles.miniLabel);
            }

            Rect previewRect = GUILayoutUtility.GetRect(PreviewSize, PreviewSize, GUILayout.ExpandWidth(true));
            previewRect.height = PreviewSize;
            previewRect.width = Mathf.Min(previewRect.width, PreviewSize * 1.8f);
            EditorGUI.DrawRect(previewRect, new Color(0.12f, 0.12f, 0.14f, 1f));

            bool inputChanged = HandlePreviewInput(previewRect, character, framing);
            DrawMaskedPreview(
                previewRect, art, framing.Mask,
                previewMaskSize,
                layoutSizeW, layoutSizeH, layoutPosX, layoutPosY, layoutSx, layoutSy, layoutRot);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(
                string.Format("Off ({0:0.#},{1:0.#})  Z {2:0.##}  Rot {3:0}°  Flip {4}/{5}",
                    framing.Offset.x, framing.Offset.y, framing.Zoom,
                    framing.RotationDegrees,
                    framing.FlipHorizontal ? "H" : "-",
                    framing.FlipVertical ? "V" : "-"));
            if (GUILayout.Button("Reset", GUILayout.Width(64f)))
            {
                Undo.RecordObject(character, "Reset framing");
                framing.Offset = Vector2.zero;
                framing.Zoom = 1f;
                framing.RotationDegrees = 0f;
                framing.FlipHorizontal = false;
                framing.FlipVertical = false;
                EditorUtility.SetDirty(character);
                inputChanged = true;
            }
            EditorGUILayout.EndHorizontal();

            if (GUI.changed)
                EditorUtility.SetDirty(character);

            if (inputChanged)
                PushFramingToScene(character);
        }

        /// <summary>
        /// Dibuja el inspector por defecto, con un toggle de ojo al lado de Hold Art
        /// (SessionState; no serializa en el asset).
        /// </summary>
        private bool DrawPropertiesWithHoldPreviewToggle(CharacterDefinition character)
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
                    // PropertyField a ancho completo empuja/oculta un Toggle en Horizontal:
                    // reservar ancho a la derecha con GetControlRect + GUI.Toggle etiquetado.
                    bool on = CharacterArtEditorPreview.GetHoldPreview(character);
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
                            "VISUALIZAR Hold Art en Inspector y Scene (solo editor; no se guarda ni afecta Play)"),
                        EditorStyles.miniButton);
                    if (next != on)
                    {
                        CharacterArtEditorPreview.SetHoldPreview(character, next);
                        holdPreviewChanged = true;
                        PushFramingToScene(character);
                        Repaint();
                    }

                    if (next && character.HoldArt == null)
                    {
                        EditorGUILayout.HelpBox(
                            "Hold Art vacío: la previa usa el fallback del pipeline (Master Art / legacy).",
                            MessageType.Info);
                    }

                    continue;
                }

                EditorGUILayout.PropertyField(iterator, true);
            }

            return holdPreviewChanged;
        }

        private static bool DrawTransformButtons(CharacterDefinition character, CharacterMaskFraming framing)
        {
            bool changed = false;
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Rotar 90° ↺", GUILayout.Height(22f)))
            {
                Undo.RecordObject(character, "Rotate framing CCW");
                framing.ApplyFraming(CharacterArtMath.WithRotationDelta(framing.ToFraming(), 90f));
                EditorUtility.SetDirty(character);
                changed = true;
            }
            if (GUILayout.Button("Rotar 90° ↻", GUILayout.Height(22f)))
            {
                Undo.RecordObject(character, "Rotate framing CW");
                framing.ApplyFraming(CharacterArtMath.WithRotationDelta(framing.ToFraming(), -90f));
                EditorUtility.SetDirty(character);
                changed = true;
            }
            if (GUILayout.Button("Flip H", GUILayout.Height(22f)))
            {
                Undo.RecordObject(character, "Flip framing H");
                framing.ApplyFraming(CharacterArtMath.WithFlipX(framing.ToFraming()));
                EditorUtility.SetDirty(character);
                changed = true;
            }
            if (GUILayout.Button("Flip V", GUILayout.Height(22f)))
            {
                Undo.RecordObject(character, "Flip framing V");
                framing.ApplyFraming(CharacterArtMath.WithFlipY(framing.ToFraming()));
                EditorUtility.SetDirty(character);
                changed = true;
            }
            EditorGUILayout.EndHorizontal();
            return changed;
        }

        private static void PushFramingToScene(CharacterDefinition character)
        {
            // Reanuda Apply (Rect tool pudo haberlo suspendido) y sincroniza Scene/Prefab Mode.
            CharacterPortraitMaskView.SetSuspendFramingApply(false);
            CharacterPortraitMaskView.EditorRefreshViewsForCharacter(character);
        }

        private static void ResolvePreviewMaskSize(
            CharacterDefinition character,
            CharacterMaskFraming framing,
            out Vector2 size,
            out string source)
        {
            // Preferí la vista cuya PreviewSituation coincide con el framing editado
            // (Banner Mask SuperCaida vs Portrait de asiento).
            CharacterArtSituation wantSituation = framing != null
                ? framing.Situation
                : CharacterArtSituation.Portrait;

            List<CharacterPortraitMaskView> views = CharacterPortraitMaskView.CollectEditorMaskViews();
            CharacterPortraitMaskView fallbackView = null;
            for (int i = 0; i < views.Count; i++)
            {
                CharacterPortraitMaskView view = views[i];
                if (view == null || !view.UsesCharacter(character)) continue;
                Vector2 seat = view.CurrentMaskRectSize;
                if (seat.x < 1f || seat.y < 1f) continue;

                if (view.PreviewSituation == wantSituation)
                {
                    size = seat;
                    source = view.IsBannerMaskPreview
                        ? "Banner Mask (Prefab/Scene)"
                        : "Portrait Mask en " + view.SeatObjectNameOrParent();
                    return;
                }

                if (fallbackView == null)
                    fallbackView = view;
            }

            if (fallbackView != null)
            {
                size = fallbackView.CurrentMaskRectSize;
                source = fallbackView.IsBannerMaskPreview
                    ? "Banner Mask (Prefab/Scene)"
                    : "Portrait Mask en " + fallbackView.SeatObjectNameOrParent();
                return;
            }

            if (framing != null && framing.Mask != null)
            {
                Vector2 def = framing.Mask.ResolvedSize;
                size = def.x >= 1f ? def : new Vector2(220f, 320f);
                source = "MaskDefinition (" + framing.Mask.name + ")";
                return;
            }

            size = new Vector2(220f, 320f);
            source = "fallback 220×320";
        }

        private static bool ResolvePreviewCoverMask(
            CharacterDefinition character,
            CharacterMaskFraming framing)
        {
            CharacterPortraitMaskView view = FindMatchingMaskView(character, framing);
            return view != null ? view.CoverMask : true;
        }

        private static CharacterPortraitMaskView FindMatchingMaskView(
            CharacterDefinition character,
            CharacterMaskFraming framing)
        {
            CharacterArtSituation wantSituation = framing != null
                ? framing.Situation
                : CharacterArtSituation.Portrait;
            List<CharacterPortraitMaskView> views = CharacterPortraitMaskView.CollectEditorMaskViews();
            CharacterPortraitMaskView fallback = null;
            for (int i = 0; i < views.Count; i++)
            {
                CharacterPortraitMaskView view = views[i];
                if (view == null || !view.UsesCharacter(character)) continue;
                if (view.PreviewSituation == wantSituation)
                    return view;
                if (fallback == null)
                    fallback = view;
            }

            return fallback;
        }

        /// <summary>
        /// Prefiere el Art vivo de Scene/Prefab Mode (tras sync); si no hay vista, framing puro.
        /// </summary>
        private static void ResolvePreviewArtLayout(
            CharacterDefinition character,
            CharacterMaskFraming framing,
            Sprite art,
            Vector2 maskPixelSize,
            bool coverMask,
            out float sizeW,
            out float sizeH,
            out float posX,
            out float posY,
            out float scaleX,
            out float scaleY,
            out float rotationDegrees,
            out string source)
        {
            CharacterPortraitMaskView view = FindMatchingMaskView(character, framing);
            if (view != null
                && view.TryGetLiveArtLayout(
                    out sizeW, out sizeH, out posX, out posY, out scaleX, out scaleY, out rotationDegrees))
            {
                source = view.IsBannerMaskPreview
                    ? "Scene Art (Banner Mask)"
                    : "Scene Art (" + view.SeatObjectNameOrParent() + ")";
                return;
            }

            float artW = art != null ? art.rect.width : 1f;
            float artH = art != null ? art.rect.height : 1f;
            CharacterArtMath.ComputeMaskedArtLayout(
                Mathf.Max(1f, maskPixelSize.x), Mathf.Max(1f, maskPixelSize.y),
                artW, artH, framing.ToFraming(), coverMask,
                out sizeW, out sizeH, out posX, out posY, out scaleX, out scaleY, out rotationDegrees);
            source = "framing (sin vista Scene)";
        }

        private static void DrawSeatBindingHelp(CharacterDefinition character)
        {
            List<string> lines = BuildSeatBindingLines(character);
            if (lines.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "Aplica a: (ningún asiento visible). Asigná Test Seat Character y/o Preview Character del asiento.",
                    MessageType.Warning);
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("Aplica a:");
            for (int i = 0; i < lines.Count; i++)
                sb.AppendLine("• " + lines[i]);
            EditorGUILayout.HelpBox(sb.ToString().TrimEnd(), MessageType.None);
        }

        private static List<string> BuildSeatBindingLines(CharacterDefinition character)
        {
            var lines = new List<string>();
            if (character == null) return lines;

            MatchLayoutSettings layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
            if (layout != null && layout.TestSeatCharacter == character)
            {
                lines.Add(string.Format(
                    "{0} / SeatId.{1} (Test Seat)",
                    MatchCastMath.SeatObjectName(layout.TestSeat),
                    layout.TestSeat));
            }

            List<CharacterPortraitMaskView> views = CharacterPortraitMaskView.CollectEditorMaskViews();
            for (int i = 0; i < views.Count; i++)
            {
                CharacterPortraitMaskView view = views[i];
                if (view == null || !view.UsesCharacter(character)) continue;
                string seatName = view.IsBannerMaskPreview
                    ? "Banner Mask / SuperCaida"
                    : view.SeatObjectNameOrParent();
                string how = view.PreviewCharacter == character ? "PreviewCharacter" : "cast/Apply";
                Vector2 seatSize = view.CurrentMaskRectSize;
                string line = seatName + " (" + how + ", " + view.PreviewSituation + ")";
                if (seatSize.x >= 1f && seatSize.y >= 1f)
                    line += string.Format(" — máscara {0:0}×{1:0}", seatSize.x, seatSize.y);

                if (view.DefaultMask != null)
                {
                    Vector2 def = view.DefaultMask.ResolvedSize;
                    if (CharacterArtMath.MaskAspectDiffers(seatSize.x, seatSize.y, def.x, def.y))
                    {
                        line += string.Format(
                            " ⚠ proporción ≠ MaskDefinition ({0:0}×{1:0})",
                            def.x, def.y);
                    }
                }

                bool already = false;
                for (int j = 0; j < lines.Count; j++)
                {
                    if (lines[j].Contains(seatName)) { already = true; break; }
                }
                if (!already)
                    lines.Add(line);
            }

            return lines;
        }

        private bool HandlePreviewInput(Rect previewRect, CharacterDefinition character, CharacterMaskFraming framing)
        {
            bool changed = false;
            Event e = Event.current;
            if (!previewRect.Contains(e.mousePosition) && e.type != EventType.MouseDrag && e.type != EventType.MouseUp)
                return false;

            if (e.type == EventType.ScrollWheel && previewRect.Contains(e.mousePosition))
            {
                Undo.RecordObject(character, "Zoom framing");
                framing.ApplyFraming(CharacterArtMath.WithZoom(framing.ToFraming(), -e.delta.y * 0.05f));
                EditorUtility.SetDirty(character);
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
                Undo.RecordObject(character, "Pan framing");
                Vector2 delta = e.mousePosition - lastMouse;
                lastMouse = e.mousePosition;
                framing.ApplyFraming(CharacterArtMath.WithPan(framing.ToFraming(), delta.x, -delta.y));
                EditorUtility.SetDirty(character);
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

        /// <summary>
        /// Dibuja con el layout del Art (size/pos/scale/rot), no recalcula framing por separado.
        /// </summary>
        private static void DrawMaskedPreview(
            Rect previewRect,
            Sprite art,
            MaskDefinition maskDef,
            Vector2 maskPixelSize,
            float sizeW,
            float sizeH,
            float posX,
            float posY,
            float sx,
            float sy,
            float rot)
        {
            if (art == null)
            {
                GUI.Label(previewRect, "Sin arte", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            Sprite maskSprite = maskDef != null ? maskDef.ResolvedMaskSprite : null;

            float maskW = Mathf.Max(1f, maskPixelSize.x);
            float maskH = Mathf.Max(1f, maskPixelSize.y);
            float maskAspect = maskW / maskH;
            float boxW = previewRect.width * 0.92f;
            float boxH = previewRect.height * 0.92f;
            Rect maskBox;
            if (boxW / boxH > maskAspect)
            {
                float w = boxH * maskAspect;
                maskBox = new Rect(previewRect.center.x - w * 0.5f, previewRect.center.y - boxH * 0.5f, w, boxH);
            }
            else
            {
                float h = boxW / maskAspect;
                maskBox = new Rect(previewRect.center.x - boxW * 0.5f, previewRect.center.y - h * 0.5f, boxW, h);
            }

            float scale = maskBox.width / maskW;
            // Mismo espacio que RectTransform: pos en unidades máscara; Y UI↑ → GUI↓.
            float centerX = maskBox.x + (maskW * 0.5f + posX) * scale;
            float centerY = maskBox.y + (maskH * 0.5f - posY) * scale;
            float drawW = sizeW * Mathf.Abs(sx) * scale;
            float drawH = sizeH * Mathf.Abs(sy) * scale;

            GUI.BeginClip(maskBox);
            Matrix4x4 prevMatrix = GUI.matrix;
            Vector2 artCenter = new Vector2(centerX - maskBox.x, centerY - maskBox.y);
            Rect draw = new Rect(
                artCenter.x - drawW * 0.5f,
                artCenter.y - drawH * 0.5f,
                drawW,
                drawH);
            if (Mathf.Abs(rot) > 0.01f)
                GUIUtility.RotateAroundPivot(-rot, artCenter);
            DrawSpriteFlipped(draw, art, sx < 0f, sy < 0f);
            GUI.matrix = prevMatrix;
            GUI.EndClip();

            if (maskSprite != null)
            {
                Color prevC = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.3f);
                DrawSpriteFlipped(maskBox, maskSprite, false, false);
                GUI.color = prevC;
            }

            Handles.DrawSolidRectangleWithOutline(maskBox, Color.clear, new Color(0.85f, 0.75f, 0.4f, 0.9f));
        }

        private static void DrawSpriteFlipped(Rect rect, Sprite sprite, bool flipH, bool flipV)
        {
            if (sprite == null || sprite.texture == null) return;
            Rect tr = sprite.textureRect;
            float u = tr.x / sprite.texture.width;
            float v = tr.y / sprite.texture.height;
            float uw = tr.width / sprite.texture.width;
            float vh = tr.height / sprite.texture.height;
            if (flipH) { u += uw; uw = -uw; }
            if (flipV) { v += vh; vh = -vh; }
            GUI.DrawTextureWithTexCoords(rect, sprite.texture, new Rect(u, v, uw, vh), true);
        }
    }
}
