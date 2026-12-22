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
        private int draggingSlot = -1;
        private Vector2 lastMouse;

        public override void OnInspectorGUI()
        {
            TeamDefinition team = (TeamDefinition)target;
            if (team.MemberAPortrait == null) team.MemberAPortrait = new TeamMemberPortrait();
            if (team.MemberBPortrait == null) team.MemberBPortrait = new TeamMemberPortrait();
            if (team.ThumbnailPortrait == null) team.ThumbnailPortrait = new TeamMemberPortrait();

            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            bool changed = EditorGUI.EndChangeCheck();

            EditorGUILayout.Space(8f);
            EditorGUILayout.HelpBox(
                "SeatA → Player (Us) o RivalA (Them).\n"
                + "SeatB → Partner (Us) o RivalB (Them).\n"
                + "Portrait Mask es la máscara compartida por Member A y Member B.\n"
                + "Cada miembro guarda sprite, offset, zoom, rotación y flip. SeleccionEquipo recorta ambos con esa máscara, detrás de photo_frame.\n"
                + "Thumbnail Portrait es solo el asiento A de la miniatura. En el asset: arrastrá la previa = pan, rueda = zoom. En Scene: seleccioná Portrait o Art de Thumbnail 1 o 2, arrastrá = pan, rueda = zoom, handle = rotación.\n"
                + "ItemSlot0 / ItemSlot1 → slots de ítem del equipo (HUD Powerup 0/1).\n"
                + "AmuletSlotCount (5) y AmuletSlot0-4 → amuletos pasivos. El HUD muestra solo los del equipo local.\n"
                + "En Edit Mode, Powerup 0/1 de Scene muestran esos ítems (arte y framing) sin Play.\n"
                + "Si este equipo es Player Team o Rival Team en MatchLayoutSettings, "
                + "los paneles de MatchCanvas en Edit Mode se actualizan al cambiar SeatA/SeatB.",
                MessageType.Info);

            DrawMemberFraming(team, team.MemberAPortrait, 0, "Member A", team.ResolvedPortraitMask(null), ref changed);
            DrawMemberFraming(team, team.MemberBPortrait, 1, "Member B", team.ResolvedPortraitMask(null), ref changed);
            DrawMemberFraming(
                team,
                team.ThumbnailPortrait,
                2,
                "Thumbnail",
                team.ResolvedThumbnailMask(null),
                ref changed);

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

        private void DrawMemberFraming(
            TeamDefinition team,
            TeamMemberPortrait portrait,
            int slot,
            string label,
            MaskDefinition sharedMask,
            ref bool changed)
        {
            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField(label + " — encuadre en la máscara compartida", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Arrastrá la previa = pan. Rueda = zoom.\n"
                + (slot == 2
                    ? "Sprite, offset, zoom, rotación y flip se guardan en Thumbnail Portrait. La máscara es Thumbnail Mask. En Scene, seleccioná Portrait o Art de la miniatura y arrastrá."
                    : "Sprite, offset, zoom, rotación y flip se guardan en " + label + " Portrait. La máscara es Portrait Mask del Team."),
                MessageType.Info);

            if (portrait.Sprite == null)
            {
                EditorGUILayout.HelpBox(
                    label + " Sprite vacío: asignalo en " + label + " Portrait. "
                    + (slot == 2
                        ? "Sin sprite, la miniatura no muestra personaje."
                        : "Mientras esté vacío, SeleccionEquipo usa el portrait del personaje del asiento."),
                    MessageType.Warning);
                return;
            }

            EditorGUI.BeginChangeCheck();
            Vector2 offset = EditorGUILayout.Vector2Field("Offset (px locales de la máscara)", portrait.Offset);
            float zoom = EditorGUILayout.Slider("Zoom", portrait.Zoom, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
            float rotation = EditorGUILayout.FloatField("Rotación (°)", portrait.RotationDegrees);
            bool flipX = EditorGUILayout.Toggle("Flip horizontal", portrait.FlipHorizontal);
            bool flipY = EditorGUILayout.Toggle("Flip vertical", portrait.FlipVertical);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(team, "Edit team member portrait framing");
                portrait.Offset = offset;
                portrait.Zoom = zoom;
                portrait.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(rotation);
                portrait.FlipHorizontal = flipX;
                portrait.FlipVertical = flipY;
                EditorUtility.SetDirty(team);
                changed = true;
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Rotar -90°"))
            {
                Undo.RecordObject(team, "Rotate team member portrait");
                portrait.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(portrait.RotationDegrees - 90f);
                EditorUtility.SetDirty(team);
                changed = true;
            }
            if (GUILayout.Button("Rotar +90°"))
            {
                Undo.RecordObject(team, "Rotate team member portrait");
                portrait.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(portrait.RotationDegrees + 90f);
                EditorUtility.SetDirty(team);
                changed = true;
            }
            EditorGUILayout.EndHorizontal();

            Vector2 maskSize = sharedMask != null
                ? sharedMask.ResolvedSize
                : (slot == 2 ? new Vector2(256f, 256f) : new Vector2(980f, 1180f));
            float previewH = 240f;
            float previewW = previewH * (maskSize.x / Mathf.Max(1f, maskSize.y));
            Rect previewRect = GUILayoutUtility.GetRect(previewW, previewH, GUILayout.ExpandWidth(false));
            DrawPortraitPreview(previewRect, portrait, maskSize);
            HandlePreviewInput(previewRect, team, portrait, slot, maskSize, ref changed);
        }

        private static void DrawPortraitPreview(Rect previewRect, TeamMemberPortrait portrait, Vector2 maskSize)
        {
            EditorGUI.DrawRect(previewRect, new Color(0.08f, 0.08f, 0.08f, 1f));
            Sprite art = portrait.Sprite;
            if (art == null || art.texture == null) return;

            float sizeW, sizeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                maskSize.x, maskSize.y,
                art.rect.width, art.rect.height,
                portrait.ResolvedFraming(), true,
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

        private void HandlePreviewInput(
            Rect previewRect,
            TeamDefinition team,
            TeamMemberPortrait portrait,
            int slot,
            Vector2 maskSize,
            ref bool changed)
        {
            Event e = Event.current;
            if (e == null) return;
            float scale = previewRect.height / Mathf.Max(1f, maskSize.y);

            if (e.type == EventType.MouseDown && e.button == 0 && previewRect.Contains(e.mousePosition))
            {
                draggingSlot = slot;
                lastMouse = e.mousePosition;
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && draggingSlot == slot)
            {
                Vector2 delta = e.mousePosition - lastMouse;
                lastMouse = e.mousePosition;
                Undo.RecordObject(team, "Pan team member portrait");
                portrait.Offset += new Vector2(delta.x / scale, -delta.y / scale);
                EditorUtility.SetDirty(team);
                changed = true;
                e.Use();
                Repaint();
            }
            else if (e.type == EventType.MouseUp && draggingSlot == slot)
            {
                draggingSlot = -1;
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel && previewRect.Contains(e.mousePosition))
            {
                Undo.RecordObject(team, "Zoom team member portrait");
                portrait.Zoom = Mathf.Clamp(
                    portrait.Zoom - e.delta.y * 0.05f,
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
