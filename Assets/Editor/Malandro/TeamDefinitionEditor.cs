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
        private int inspectorTab;
        private static readonly Color PreviewBackground = new Color(0.08f, 0.08f, 0.08f, 1f);
        private static readonly System.Collections.Generic.Dictionary<long, Texture2D> MaskCoverCache =
            new System.Collections.Generic.Dictionary<long, Texture2D>();
        private static readonly System.Collections.Generic.Dictionary<EntityId, Texture2D> ReadableMaskCache =
            new System.Collections.Generic.Dictionary<EntityId, Texture2D>();

        public override void OnInspectorGUI()
        {
            TeamDefinition team = (TeamDefinition)target;
            if (team.MemberAPortrait == null) team.MemberAPortrait = new TeamMemberPortrait();
            if (team.MemberBPortrait == null) team.MemberBPortrait = new TeamMemberPortrait();
            if (team.VersusMemberAPortrait == null) team.VersusMemberAPortrait = new TeamVersusPortrait();
            if (team.VersusMemberBPortrait == null) team.VersusMemberBPortrait = new TeamVersusPortrait();
            if (team.ThumbnailPortrait == null) team.ThumbnailPortrait = new TeamMemberPortrait();

            inspectorTab = GUILayout.Toolbar(inspectorTab, new[] { "Equipo", "Foto versus" });
            EditorGUILayout.Space(6f);
            if (inspectorTab == 1)
            {
                DrawVersusPhoto(team);
                return;
            }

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

            MaskDefinition previewMask = ResolvePreviewMask(slot, sharedMask);
            Vector2 maskSize = previewMask != null
                ? previewMask.ResolvedSize
                : (slot == 2 ? new Vector2(256f, 256f) : new Vector2(980f, 1180f));
            Sprite maskSprite = previewMask != null ? previewMask.ResolvedMaskSprite : null;
            float previewH = 240f;
            float previewW = previewH * (maskSize.x / Mathf.Max(1f, maskSize.y));
            Rect previewRect = GUILayoutUtility.GetRect(previewW, previewH, GUILayout.ExpandWidth(false));
            DrawPortraitPreview(previewRect, portrait, maskSize, maskSprite);
            HandlePreviewInput(previewRect, team, portrait, slot, maskSize, ref changed);
        }

        private static MaskDefinition ResolvePreviewMask(int slot, MaskDefinition assigned)
        {
            if (assigned != null) return assigned;

            if (slot == 2)
            {
                TeamThumbnailView[] thumbs = Object.FindObjectsByType<TeamThumbnailView>(
                    FindObjectsInactive.Include);
                for (int i = 0; i < thumbs.Length; i++)
                {
                    if (thumbs[i] != null && thumbs[i].SquareMask != null)
                        return thumbs[i].SquareMask;
                }

                return AssetDatabase.LoadAssetAtPath<MaskDefinition>(
                    "Assets/Malandro/Content/Masks/TeamThumbnailSquare.asset");
            }

            TeamPhotoMaskView[] photos = Object.FindObjectsByType<TeamPhotoMaskView>(
                FindObjectsInactive.Include);
            for (int i = 0; i < photos.Length; i++)
            {
                if (photos[i] != null && photos[i].PhotoMask != null)
                    return photos[i].PhotoMask;
            }

            return AssetDatabase.LoadAssetAtPath<MaskDefinition>(
                "Assets/Malandro/Content/Masks/TeamPhotoMask.asset");
        }

        private static void DrawPortraitPreview(
            Rect previewRect,
            TeamMemberPortrait portrait,
            Vector2 maskSize,
            Sprite maskSprite)
        {
            EditorGUI.DrawRect(previewRect, PreviewBackground);
            Sprite art = portrait.Sprite;
            if (art == null || art.texture == null) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;

            float sizeW, sizeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                maskSize.x, maskSize.y,
                art.rect.width, art.rect.height,
                portrait.ResolvedFraming(), true,
                out sizeW, out sizeH, out posX, out posY, out sx, out sy, out rot);

            float scale = previewRect.height / Mathf.Max(1f, maskSize.y);
            float drawW = sizeW * Mathf.Abs(sx) * scale;
            float drawH = sizeH * Mathf.Abs(sy) * scale;
            float cx = previewRect.width * 0.5f + posX * scale;
            float cy = previewRect.height * 0.5f - posY * scale;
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

            GUI.BeginClip(previewRect);
            Matrix4x4 previous = GUI.matrix;
            try
            {
                GUIUtility.RotateAroundPivot(-rot, new Vector2(cx, cy));
                GUI.DrawTextureWithTexCoords(artRect, art.texture, uv, true);
            }
            finally
            {
                GUI.matrix = previous;
            }

            Texture2D cover = GetMaskCover(maskSprite, previewRect);
            if (cover != null)
            {
                GUI.DrawTexture(
                    new Rect(0f, 0f, previewRect.width, previewRect.height),
                    cover,
                    ScaleMode.StretchToFill,
                    true);
            }

            GUI.EndClip();
            Handles.DrawSolidRectangleWithOutline(previewRect, Color.clear, new Color(1f, 1f, 1f, 0.35f));
        }

        private static Texture2D GetMaskCover(Sprite maskSprite, Rect previewRect)
        {
            if (maskSprite == null || maskSprite.texture == null) return null;

            int width = Mathf.Max(8, Mathf.RoundToInt(previewRect.width));
            int height = Mathf.Max(8, Mathf.RoundToInt(previewRect.height));
            long key = maskSprite.GetEntityId().GetHashCode();
            key = key * 31 + width;
            key = key * 31 + height;
            key = key * 31 + Mathf.RoundToInt(maskSprite.textureRect.x);
            key = key * 31 + Mathf.RoundToInt(maskSprite.textureRect.y);

            Texture2D cached;
            if (MaskCoverCache.TryGetValue(key, out cached) && cached != null)
                return cached;

            Texture2D source = ReadableMaskTexture(maskSprite.texture);
            if (source == null) return null;

            Rect spriteRect = maskSprite.textureRect;
            Color32[] pixels = new Color32[width * height];
            Color32 background = new Color32(20, 20, 20, 255);
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                float maskY = spriteRect.y + v * spriteRect.height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float maskX = spriteRect.x + u * spriteRect.width;
                    float alpha = source.GetPixelBilinear(
                        maskX / source.width,
                        maskY / source.height).a;
                    background.a = (byte)Mathf.Clamp(Mathf.RoundToInt((1f - alpha) * 255f), 0, 255);
                    pixels[y * width + x] = background;
                }
            }

            Texture2D cover = new Texture2D(width, height, TextureFormat.RGBA32, false);
            cover.hideFlags = HideFlags.HideAndDontSave;
            cover.wrapMode = TextureWrapMode.Clamp;
            cover.filterMode = FilterMode.Bilinear;
            cover.SetPixels32(pixels);
            cover.Apply(false, true);
            MaskCoverCache[key] = cover;
            return cover;
        }

        private static Texture2D ReadableMaskTexture(Texture texture)
        {
            Texture2D readable = texture as Texture2D;
            if (readable != null && readable.isReadable) return readable;

            EntityId id = texture.GetEntityId();
            Texture2D cached;
            if (ReadableMaskCache.TryGetValue(id, out cached) && cached != null)
                return cached;

            RenderTexture rt = RenderTexture.GetTemporary(
                texture.width, texture.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(texture, rt);
            RenderTexture.active = rt;
            Texture2D copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            copy.hideFlags = HideFlags.HideAndDontSave;
            copy.ReadPixels(new Rect(0f, 0f, texture.width, texture.height), 0, 0);
            copy.Apply(false, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            ReadableMaskCache[id] = copy;
            return copy;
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

        private void DrawVersusPhoto(TeamDefinition team)
        {
            EditorGUILayout.HelpBox(
                "Foto versus es solo para la pantalla VS. No cambia la foto de SeleccionEquipo, el combate ni otras pantallas.\n"
                + "Cada integrante guarda sprite, offset, zoom, tamaño, rotación y flip. Arrastrá la previa = pan. Rueda = zoom.",
                MessageType.Info);

            bool changed = false;
            DrawVersusMember(team, team.VersusMemberAPortrait, 3, "Member A", ref changed);
            DrawVersusMember(team, team.VersusMemberBPortrait, 4, "Member B", ref changed);
            if (!changed) return;
            RefreshVersusScreens();
        }

        private void DrawVersusMember(
            TeamDefinition team,
            TeamVersusPortrait portrait,
            int slot,
            string label,
            ref bool changed)
        {
            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField(label + " — Foto versus", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            Sprite sprite = (Sprite)EditorGUILayout.ObjectField("Sprite", portrait.Sprite, typeof(Sprite), false);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(team, "Edit versus portrait sprite");
                portrait.Sprite = sprite;
                EditorUtility.SetDirty(team);
                changed = true;
            }

            if (portrait.Sprite == null)
            {
                EditorGUILayout.HelpBox(
                    label + " Sprite vacío: VS cubre el portrait del personaje con la máscara de esta pantalla.",
                    MessageType.Warning);
                if (GUILayout.Button("Copiar foto de SeleccionEquipo"))
                {
                    Undo.RecordObject(team, "Copy team photo into Foto versus");
                    portrait.CopyFrom(slot == 4 ? team.MemberBPortrait : team.MemberAPortrait);
                    EditorUtility.SetDirty(team);
                    changed = true;
                }
                return;
            }

            EditorGUI.BeginChangeCheck();
            Vector2 offset = EditorGUILayout.Vector2Field("Offset (px locales de la máscara VS)", portrait.Offset);
            float zoom = EditorGUILayout.Slider("Zoom", portrait.Zoom, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
            float scale = EditorGUILayout.Slider("Tamaño", portrait.Scale, CharacterArtMath.MinZoom, CharacterArtMath.MaxZoom);
            float rotation = EditorGUILayout.FloatField("Rotación (°)", portrait.RotationDegrees);
            bool flipX = EditorGUILayout.Toggle("Flip horizontal", portrait.FlipHorizontal);
            bool flipY = EditorGUILayout.Toggle("Flip vertical", portrait.FlipVertical);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(team, "Edit versus portrait framing");
                portrait.Offset = offset;
                portrait.Zoom = zoom;
                portrait.Scale = scale;
                portrait.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(rotation);
                portrait.FlipHorizontal = flipX;
                portrait.FlipVertical = flipY;
                EditorUtility.SetDirty(team);
                changed = true;
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Rotar -90°"))
            {
                Undo.RecordObject(team, "Rotate versus portrait");
                portrait.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(portrait.RotationDegrees - 90f);
                EditorUtility.SetDirty(team);
                changed = true;
            }
            if (GUILayout.Button("Rotar +90°"))
            {
                Undo.RecordObject(team, "Rotate versus portrait");
                portrait.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(portrait.RotationDegrees + 90f);
                EditorUtility.SetDirty(team);
                changed = true;
            }
            EditorGUILayout.EndHorizontal();

            Vector2 maskSize = ResolveVersusMaskSize();
            float previewH = 240f;
            float previewW = previewH * (maskSize.x / Mathf.Max(1f, maskSize.y));
            Rect previewRect = GUILayoutUtility.GetRect(previewW, previewH, GUILayout.ExpandWidth(false));
            DrawVersusPreview(previewRect, portrait, maskSize);
            HandleVersusPreviewInput(previewRect, team, portrait, slot, maskSize, ref changed);
        }

        private static Vector2 ResolveVersusMaskSize()
        {
            VersusScreen[] screens = Object.FindObjectsByType<VersusScreen>(FindObjectsInactive.Include);
            for (int i = 0; i < screens.Length; i++)
            {
                VersusScreen screen = screens[i];
                if (screen == null || screen.PlayerPhoto == null || screen.PlayerPhoto.MemberA == null)
                    continue;
                var view = screen.PlayerPhoto.MemberA.View;
                if (view == null) continue;
                RectTransform rt = view.transform as RectTransform;
                if (rt == null) continue;
                Rect rect = rt.rect;
                if (rect.width > 1f && rect.height > 1f)
                    return new Vector2(rect.width, rect.height);
            }

            return new Vector2(340f, 760f);
        }

        private static void DrawVersusPreview(Rect previewRect, TeamVersusPortrait portrait, Vector2 maskSize)
        {
            EditorGUI.DrawRect(previewRect, PreviewBackground);
            Sprite art = portrait.Sprite;
            if (art == null || art.texture == null) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;

            float sizeW, sizeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                maskSize.x, maskSize.y,
                art.rect.width, art.rect.height,
                portrait.ResolvedFraming(), true,
                out sizeW, out sizeH, out posX, out posY, out sx, out sy, out rot);

            float scale = previewRect.height / Mathf.Max(1f, maskSize.y);
            float drawW = sizeW * Mathf.Abs(sx) * scale;
            float drawH = sizeH * Mathf.Abs(sy) * scale;
            float cx = previewRect.width * 0.5f + posX * scale;
            float cy = previewRect.height * 0.5f - posY * scale;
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

            GUI.BeginClip(previewRect);
            Matrix4x4 previous = GUI.matrix;
            try
            {
                GUIUtility.RotateAroundPivot(-rot, new Vector2(cx, cy));
                GUI.DrawTextureWithTexCoords(artRect, art.texture, uv, true);
            }
            finally
            {
                GUI.matrix = previous;
            }

            GUI.EndClip();
            Handles.DrawSolidRectangleWithOutline(previewRect, Color.clear, new Color(1f, 1f, 1f, 0.35f));
        }

        private void HandleVersusPreviewInput(
            Rect previewRect,
            TeamDefinition team,
            TeamVersusPortrait portrait,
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
                Undo.RecordObject(team, "Pan versus portrait");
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
                Undo.RecordObject(team, "Zoom versus portrait");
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

        private static void RefreshVersusScreens()
        {
            VersusScreen[] screens = Object.FindObjectsByType<VersusScreen>(FindObjectsInactive.Include);
            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i] != null)
                    screens[i].Refresh();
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
