using Malandro.Content;
using Malandro.Core;
using Malandro.Flow;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    [CustomEditor(typeof(TeamDefinition))]
    public sealed class TeamDefinitionEditor : UnityEditor.Editor
    {
        private bool dragging;
        private Vector2 lastMouse;

        public override void OnInspectorGUI()
        {
            TeamDefinition team = (TeamDefinition)target;

            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            bool changed = EditorGUI.EndChangeCheck();

            EditorGUILayout.Space(8f);
            EditorGUILayout.HelpBox(
                "SeatA → Player (Us) o RivalA (Them).\n"
                + "SeatB → Partner (Us) o RivalB (Them).\n"
                + "Portrait, Portrait Mask y el encuadre (offset, zoom, rotación, flip) se guardan en este asset Team.\n"
                + "SeleccionEquipo muestra ese portrait dentro de la máscara al elegir el equipo.\n"
                + "ItemSlot0 / ItemSlot1 → slots de ítem del equipo (HUD Powerup 0/1).\n"
                + "AmuletSlotCount (5) y AmuletSlot0-4 → amuletos pasivos. El HUD muestra solo los del equipo local.\n"
                + "En Edit Mode, Powerup 0/1 de Scene muestran esos ítems (arte y framing) sin Play.\n"
                + "Si este equipo es Player Team o Rival Team en MatchLayoutSettings, "
                + "los paneles de MatchCanvas en Edit Mode se actualizan al cambiar SeatA/SeatB.",
                MessageType.Info);

            DrawPortraitFraming(team, ref changed);

            if (GUILayout.Button(
                    new GUIContent(
                        "Refrescar asientos MatchCanvas",
                        "Si este equipo está asignado en MatchLayoutSettings, reaplica el cast a Scene."),
                    GUILayout.Height(22f)))
            {
                MatchSeatCastPreview.RefreshSeats("team-inspector-button", log: true);
                ItemSlotView.EditorRefreshAllSlotsFromTeam();
                AmuletSlotView.EditorRefreshAll();
                RefreshTeamSelectScreens();
            }

            if (changed)
            {
                MatchSeatCastPreview.RefreshSeats("team-inspector");
                ItemSlotView.EditorRefreshAllSlotsFromTeam();
                AmuletSlotView.EditorRefreshAll();
                RefreshTeamSelectScreens();
            }
        }

        private void DrawPortraitFraming(TeamDefinition team, ref bool changed)
        {
            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField("Portrait de equipo — encuadre en la máscara", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Arrastrá la previa = pan. Rueda = zoom.\n"
                + "Los valores se guardan en Portrait Offset, Zoom, Rotation y Flip de este asset.",
                MessageType.Info);

            if (team.Portrait == null)
            {
                EditorGUILayout.HelpBox(
                    "Portrait vacío: asigná el Sprite de la foto del equipo arriba. "
                    + "Sin Portrait, SeleccionEquipo sigue mostrando los portraits de SeatA y SeatB.",
                    MessageType.Warning);
                return;
            }

            EditorGUI.BeginChangeCheck();
            Vector2 offset = EditorGUILayout.Vector2Field("Offset (px locales de la máscara)", team.PortraitOffset);
            float zoom = EditorGUILayout.Slider("Zoom", team.PortraitZoom, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
            float rotation = EditorGUILayout.FloatField("Rotación (°)", team.PortraitRotationDegrees);
            bool flipX = EditorGUILayout.Toggle("Flip horizontal", team.PortraitFlipHorizontal);
            bool flipY = EditorGUILayout.Toggle("Flip vertical", team.PortraitFlipVertical);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(team, "Edit team portrait framing");
                team.PortraitOffset = offset;
                team.PortraitZoom = zoom;
                team.PortraitRotationDegrees = CharacterArtMath.NormalizeRotationDegrees(rotation);
                team.PortraitFlipHorizontal = flipX;
                team.PortraitFlipVertical = flipY;
                EditorUtility.SetDirty(team);
                changed = true;
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Rotar -90°"))
            {
                Undo.RecordObject(team, "Rotate team portrait");
                team.PortraitRotationDegrees = CharacterArtMath.NormalizeRotationDegrees(team.PortraitRotationDegrees - 90f);
                EditorUtility.SetDirty(team);
                changed = true;
            }
            if (GUILayout.Button("Rotar +90°"))
            {
                Undo.RecordObject(team, "Rotate team portrait");
                team.PortraitRotationDegrees = CharacterArtMath.NormalizeRotationDegrees(team.PortraitRotationDegrees + 90f);
                EditorUtility.SetDirty(team);
                changed = true;
            }
            EditorGUILayout.EndHorizontal();

            MaskDefinition mask = team.ResolvedPortraitMask(null);
            Vector2 maskSize = mask != null ? mask.ResolvedSize : new Vector2(980f, 1180f);
            float previewH = 240f;
            float previewW = previewH * (maskSize.x / Mathf.Max(1f, maskSize.y));
            Rect previewRect = GUILayoutUtility.GetRect(previewW, previewH, GUILayout.ExpandWidth(false));
            DrawPortraitPreview(previewRect, team, maskSize);
            HandlePreviewInput(previewRect, team, maskSize, ref changed);
        }

        private static void DrawPortraitPreview(Rect previewRect, TeamDefinition team, Vector2 maskSize)
        {
            EditorGUI.DrawRect(previewRect, new Color(0.08f, 0.08f, 0.08f, 1f));
            Sprite art = team.Portrait;
            if (art == null || art.texture == null) return;

            float sizeW, sizeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                maskSize.x, maskSize.y,
                art.rect.width, art.rect.height,
                team.ResolvedPortraitFraming(), true,
                out sizeW, out sizeH, out posX, out posY, out sx, out sy, out rot);

            float scale = previewRect.height / Mathf.Max(1f, maskSize.y);
            float drawW = sizeW * Mathf.Abs(sx) * scale;
            float drawH = sizeH * Mathf.Abs(sy) * scale;
            float cx = previewRect.center.x + posX * scale;
            float cy = previewRect.center.y - posY * scale;
            Rect artRect = new Rect(cx - drawW * 0.5f, cy - drawH * 0.5f, drawW, drawH);

            Rect tex = art.textureRect;
            Rect uv = new Rect(
                tex.x / art.texture.width,
                tex.y / art.texture.height,
                tex.width / art.texture.width,
                tex.height / art.texture.height);
            if (sx < 0f)
            {
                uv.x += uv.width;
                uv.width = -uv.width;
            }
            if (sy < 0f)
            {
                uv.y += uv.height;
                uv.height = -uv.height;
            }

            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(-rot, new Vector2(cx, cy));
            GUI.DrawTextureWithTexCoords(artRect, art.texture, uv, true);
            GUI.matrix = previous;
            Handles.DrawSolidRectangleWithOutline(previewRect, Color.clear, new Color(1f, 1f, 1f, 0.35f));
        }

        private void HandlePreviewInput(Rect previewRect, TeamDefinition team, Vector2 maskSize, ref bool changed)
        {
            Event e = Event.current;
            if (e == null) return;
            float scale = previewRect.height / Mathf.Max(1f, maskSize.y);

            if (e.type == EventType.MouseDown && e.button == 0 && previewRect.Contains(e.mousePosition))
            {
                dragging = true;
                lastMouse = e.mousePosition;
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && dragging)
            {
                Vector2 delta = e.mousePosition - lastMouse;
                lastMouse = e.mousePosition;
                Undo.RecordObject(team, "Pan team portrait");
                team.PortraitOffset += new Vector2(delta.x / scale, -delta.y / scale);
                EditorUtility.SetDirty(team);
                changed = true;
                e.Use();
                Repaint();
            }
            else if (e.type == EventType.MouseUp && dragging)
            {
                dragging = false;
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel && previewRect.Contains(e.mousePosition))
            {
                Undo.RecordObject(team, "Zoom team portrait");
                team.PortraitZoom = Mathf.Clamp(
                    team.PortraitZoom - e.delta.y * 0.05f,
                    CharacterArtMath.MinZoom,
                    CharacterArtMath.MaxZoom);
                EditorUtility.SetDirty(team);
                changed = true;
                e.Use();
                Repaint();
            }
        }

        private static void RefreshTeamSelectScreens()
        {
            TeamSelectScreen[] screens = Object.FindObjectsByType<TeamSelectScreen>(FindObjectsInactive.Include);
            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i] != null)
                    screens[i].ShowSelected();
            }
        }
    }
}
