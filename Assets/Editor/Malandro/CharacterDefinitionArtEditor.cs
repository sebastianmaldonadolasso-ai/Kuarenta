using Malandro.Content;
using Malandro.Core;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// Inspector: ficha completa + vista previa pan/zoom de MaskFramings.
    /// Arrastrar = pan; rueda = zoom. Se guarda en MaskFramings del personaje.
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
            serializedObject.Update();
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();

            CharacterDefinition character = (CharacterDefinition)target;
            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Encuadre — vista previa (pan / zoom)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Arrastrá con el mouse para pan (offset). Rueda del mouse para zoom.\n"
                + "La previa muestra el arte recortado por la máscara del framing seleccionado.\n"
                + "Los valores se guardan en Mask Framings de esta ficha (no afectan a otros personajes).",
                MessageType.Info);

            if (character.MaskFramings == null || character.MaskFramings.Length == 0)
            {
                EditorGUILayout.HelpBox(
                    "Agregá al menos un Mask Framing (Mask + Situation + Offset/Zoom).",
                    MessageType.Warning);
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

            framingIndex = EditorGUILayout.Popup("Framing", framingIndex, labels);
            CharacterMaskFraming framing = character.MaskFramings[framingIndex];
            if (framing == null)
            {
                EditorGUILayout.HelpBox("Entrada de framing nula.", MessageType.Warning);
                return;
            }

            Sprite art = character.ResolveArt(framing.Situation, false, 0);
            if (art == null)
                art = character.MasterArt != null ? character.MasterArt : character.Portrait;

            Rect previewRect = GUILayoutUtility.GetRect(PreviewSize, PreviewSize, GUILayout.ExpandWidth(true));
            previewRect.height = PreviewSize;
            previewRect.width = Mathf.Min(previewRect.width, PreviewSize * 1.6f);
            EditorGUI.DrawRect(previewRect, new Color(0.12f, 0.12f, 0.14f, 1f));

            HandlePreviewInput(previewRect, character, framing);

            DrawMaskedPreview(previewRect, art, framing);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(
                string.Format("Offset ({0:0.#}, {1:0.#})  Zoom {2:0.##}",
                    framing.Offset.x, framing.Offset.y, framing.Zoom));
            if (GUILayout.Button("Reset", GUILayout.Width(64f)))
            {
                Undo.RecordObject(character, "Reset framing");
                framing.Offset = Vector2.zero;
                framing.Zoom = 1f;
                EditorUtility.SetDirty(character);
            }
            EditorGUILayout.EndHorizontal();

            if (GUI.changed)
                EditorUtility.SetDirty(character);
        }

        private void HandlePreviewInput(Rect previewRect, CharacterDefinition character, CharacterMaskFraming framing)
        {
            Event e = Event.current;
            if (!previewRect.Contains(e.mousePosition) && e.type != EventType.MouseDrag && e.type != EventType.MouseUp)
                return;

            if (e.type == EventType.ScrollWheel && previewRect.Contains(e.mousePosition))
            {
                Undo.RecordObject(character, "Zoom framing");
                ArtFraming af = framing.ToFraming();
                af = CharacterArtMath.WithZoom(af, -e.delta.y * 0.05f);
                framing.ApplyFraming(af);
                EditorUtility.SetDirty(character);
                e.Use();
                Repaint();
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
                // En UI, +Y es arriba; en GUI +Y es abajo → invertir Y.
                ArtFraming af = framing.ToFraming();
                af = CharacterArtMath.WithPan(af, delta.x, -delta.y);
                framing.ApplyFraming(af);
                EditorUtility.SetDirty(character);
                e.Use();
                Repaint();
            }

            if (e.type == EventType.MouseUp && e.button == 0)
            {
                dragging = false;
                e.Use();
            }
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

            Rect artRect = new Rect(
                maskBox.center.x - maskBox.width * 0.5f * zoom * artAspect
                    + framing.Offset.x * (maskBox.width / 220f),
                maskBox.center.y - maskBox.height * 0.5f * zoom
                    - framing.Offset.y * (maskBox.height / 220f),
                maskBox.width * zoom * artAspect,
                maskBox.height * zoom);

            // Clip to mask box (approx).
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
