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
    /// Inspector: ficha completa + vista previa pan/zoom de MaskFramings.
    /// Arrastrar = pan; rueda = zoom. Se guarda en MaskFramings del personaje.
    /// Al cambiar framing, refresca Portrait Mask en Scene/Prefab Stage en vivo.
    /// </summary>
    [CustomEditor(typeof(CharacterDefinition))]
    public sealed class CharacterDefinitionArtEditor : UnityEditor.Editor
    {
        private const float PreviewSize = 220f;
        private int framingIndex;
        private bool dragging;
        private Vector2 lastMouse;

        public override void OnInspectorGUI()
        {
            CharacterDefinition character = (CharacterDefinition)target;

            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            bool defaultChanged = EditorGUI.EndChangeCheck();
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Encuadre — vista previa (pan / zoom)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Arrastrá = pan (offset). Rueda = zoom. Campos numéricos o Reset también aplican.\n"
                + "Los valores viven en Mask Framings de ESTA ficha. Scene/Play leen los mismos Offset/Zoom.\n"
                + "Al cambiar, se refrescan los Portrait Mask abiertos (no se ensucia el prefab con framing).",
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
            bool numericChanged = EditorGUI.EndChangeCheck();
            if (numericChanged)
            {
                Undo.RecordObject(character, "Edit framing fields");
                framing.Offset = newOffset;
                framing.Zoom = newZoom;
                EditorUtility.SetDirty(character);
            }

            Sprite art = character.ResolveArt(framing.Situation, false, 0);
            if (art == null)
                art = character.MasterArt != null ? character.MasterArt : character.Portrait;

            Rect previewRect = GUILayoutUtility.GetRect(PreviewSize, PreviewSize, GUILayout.ExpandWidth(true));
            previewRect.height = PreviewSize;
            previewRect.width = Mathf.Min(previewRect.width, PreviewSize * 1.6f);
            EditorGUI.DrawRect(previewRect, new Color(0.12f, 0.12f, 0.14f, 1f));

            bool inputChanged = HandlePreviewInput(previewRect, character, framing);
            DrawMaskedPreview(previewRect, art, framing);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(
                string.Format("Offset ({0:0.#}, {1:0.#})  Zoom {2:0.##}  — mismos valores en Scene y Play",
                    framing.Offset.x, framing.Offset.y, framing.Zoom));
            if (GUILayout.Button("Reset", GUILayout.Width(64f)))
            {
                Undo.RecordObject(character, "Reset framing");
                framing.Offset = Vector2.zero;
                framing.Zoom = 1f;
                EditorUtility.SetDirty(character);
                inputChanged = true;
            }
            EditorGUILayout.EndHorizontal();

            if (GUI.changed)
                EditorUtility.SetDirty(character);

            if (defaultChanged || numericChanged || inputChanged || framingSelectionChanged)
                PushFramingToScene(character);
        }

        private static void PushFramingToScene(CharacterDefinition character)
        {
            CharacterPortraitMaskView.EditorRefreshViewsForCharacter(character);
        }

        private static void DrawSeatBindingHelp(CharacterDefinition character)
        {
            List<string> lines = BuildSeatBindingLines(character);
            if (lines.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "Aplica a: (ningún asiento visible). Este personaje no es Test Seat Character "
                    + "ni PreviewCharacter de un Portrait Mask abierto en Scene/Prefab. "
                    + "Asignalo en MatchLayoutSettings.Test Seat Character y/o Preview Character del asiento.",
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
                    "{0} / SeatId.{1} (Test Seat) — Play + Scene si el Portrait Mask tiene preview o cast",
                    MatchCastMath.SeatObjectName(layout.TestSeat),
                    layout.TestSeat));
            }

            CharacterPortraitMaskView[] views = Object.FindObjectsByType<CharacterPortraitMaskView>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < views.Length; i++)
            {
                CharacterPortraitMaskView view = views[i];
                if (view == null || !view.UsesCharacter(character)) continue;
                string seatName = view.SeatObjectNameOrParent();
                string how = view.PreviewCharacter == character ? "PreviewCharacter" : "cast/último Apply";
                string line = seatName + " (" + how + ")";
                if (!lines.Contains(line) && !lines.Exists(l => l.StartsWith(seatName)))
                    lines.Add(line);
                else if (!lines.Exists(l => l.Contains(seatName)))
                    lines.Add(line);
            }

            // Dedup by seat name preference: keep Test Seat line + preview lines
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
                ArtFraming af = framing.ToFraming();
                af = CharacterArtMath.WithZoom(af, -e.delta.y * 0.05f);
                framing.ApplyFraming(af);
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
                ArtFraming af = framing.ToFraming();
                af = CharacterArtMath.WithPan(af, delta.x, -delta.y);
                framing.ApplyFraming(af);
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

        private static void DrawMaskedPreview(Rect previewRect, Sprite art, CharacterMaskFraming framing)
        {
            if (art == null)
            {
                GUI.Label(previewRect, "Sin arte", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            MaskDefinition mask = framing.Mask;
            Sprite maskSprite = mask != null ? mask.ResolvedMaskSprite : null;

            float zoom = framing.Zoom <= 0.01f ? 1f : framing.Zoom;
            float artAspect = art.rect.width / Mathf.Max(1f, art.rect.height);
            float box = Mathf.Min(previewRect.width, previewRect.height) * 0.92f;
            Rect maskBox = new Rect(
                previewRect.center.x - box * 0.5f,
                previewRect.center.y - box * 0.5f,
                box,
                box);

            if (mask != null)
            {
                Vector2 ms = mask.ResolvedSize;
                float maskAspect = ms.x / Mathf.Max(1f, ms.y);
                if (maskAspect >= 1f)
                {
                    maskBox.height = box / maskAspect;
                    maskBox.y = previewRect.center.y - maskBox.height * 0.5f;
                }
                else
                {
                    maskBox.width = box * maskAspect;
                    maskBox.x = previewRect.center.x - maskBox.width * 0.5f;
                }
            }

            // Misma convención que CharacterPortraitMaskView: offset en px del rect de máscara;
            // aquí se escala la previa al box del Inspector (solo visual del drawer).
            float scale = maskBox.width / Mathf.Max(1f, mask != null ? mask.ResolvedSize.x : 220f);
            Rect artRect = new Rect(
                maskBox.center.x - (maskBox.width * 0.5f * zoom * artAspect)
                    + framing.Offset.x * scale,
                maskBox.center.y - (maskBox.height * 0.5f * zoom)
                    - framing.Offset.y * scale,
                maskBox.width * zoom * artAspect,
                maskBox.height * zoom);

            GUI.BeginClip(maskBox);
            Rect localArt = new Rect(
                artRect.x - maskBox.x,
                artRect.y - maskBox.y,
                artRect.width,
                artRect.height);
            DrawSprite(localArt, art);
            GUI.EndClip();

            if (maskSprite != null)
            {
                Color prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.35f);
                DrawSprite(maskBox, maskSprite);
                GUI.color = prev;
            }

            Handles.DrawSolidRectangleWithOutline(maskBox, Color.clear, new Color(0.85f, 0.75f, 0.4f, 0.9f));
        }

        private static void DrawSprite(Rect rect, Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return;
            Rect tr = sprite.textureRect;
            Rect uv = new Rect(
                tr.x / sprite.texture.width,
                tr.y / sprite.texture.height,
                tr.width / sprite.texture.width,
                tr.height / sprite.texture.height);
            GUI.DrawTextureWithTexCoords(rect, sprite.texture, uv, true);
        }
    }
}
