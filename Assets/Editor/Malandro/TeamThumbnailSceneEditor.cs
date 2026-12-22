using Malandro.Content;
using Malandro.Core;
using Malandro.Flow;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>
    /// En Scene, Portrait o Art de una miniatura se encuadra con el mouse.
    /// El arrastre, la rueda y el handle escriben Offset, Zoom y Rotation en Thumbnail Portrait del Team.
    /// </summary>
    [InitializeOnLoad]
    public static class TeamThumbnailSceneEditor
    {
        private static bool dragging;
        private static Vector2 lastLocal;
        private static TeamThumbnailView dragView;

        static TeamThumbnailSceneEditor()
        {
            SceneView.duringSceneGui -= OnSceneGui;
            SceneView.duringSceneGui += OnSceneGui;
        }

        private static void OnSceneGui(SceneView sceneView)
        {
            if (Application.isPlaying) return;

            TeamThumbnailView view = FindSelectedThumbnail();
            if (view == null || view.Portrait == null || view.Portrait.MaskRoot == null)
                return;
            if (!IsPortraitSelection(view))
                return;

            TeamDefinition team = FindTeam(view);
            if (team == null) return;
            if (team.ThumbnailPortrait == null)
                team.ThumbnailPortrait = new TeamMemberPortrait();
            if (team.ThumbnailPortrait.Sprite == null)
                return;

            RectTransform mask = view.Portrait.MaskRoot;
            DrawMaskOutline(mask);
            HandleRotation(view, team, mask);
            HandlePointer(view, team, mask);
        }

        private static bool IsPortraitSelection(TeamThumbnailView view)
        {
            Transform selected = Selection.activeTransform;
            if (selected == null || view.Portrait == null) return false;
            Transform portrait = view.Portrait.transform;
            return selected == portrait || selected.IsChildOf(portrait);
        }

        private static TeamThumbnailView FindSelectedThumbnail()
        {
            Transform selected = Selection.activeTransform;
            if (selected == null) return null;
            return selected.GetComponentInParent<TeamThumbnailView>();
        }

        private static TeamDefinition FindTeam(TeamThumbnailView view)
        {
            TeamSelectScreen screen = view.GetComponentInParent<TeamSelectScreen>();
            if (screen == null || screen.Thumbnails == null || screen.Teams == null)
                return null;

            for (int i = 0; i < screen.Thumbnails.Length; i++)
            {
                if (screen.Thumbnails[i] != view) continue;
                if (i < screen.Teams.Length)
                    return screen.Teams[i];
            }

            return null;
        }

        private static void DrawMaskOutline(RectTransform mask)
        {
            Vector3[] corners = new Vector3[4];
            mask.GetWorldCorners(corners);
            Handles.color = new Color(1f, 1f, 1f, 0.85f);
            Handles.DrawLine(corners[0], corners[1]);
            Handles.DrawLine(corners[1], corners[2]);
            Handles.DrawLine(corners[2], corners[3]);
            Handles.DrawLine(corners[3], corners[0]);
        }

        private static void HandleRotation(TeamThumbnailView view, TeamDefinition team, RectTransform mask)
        {
            TeamMemberPortrait portrait = team.ThumbnailPortrait;
            Quaternion current = mask.rotation * Quaternion.Euler(0f, 0f, portrait.RotationDegrees);
            float size = HandleUtility.GetHandleSize(mask.position) * 0.55f;

            EditorGUI.BeginChangeCheck();
            Quaternion next = Handles.Disc(
                current,
                mask.position,
                mask.forward,
                size,
                false,
                1f);
            if (!EditorGUI.EndChangeCheck()) return;

            float delta = Mathf.DeltaAngle(
                portrait.RotationDegrees,
                (Quaternion.Inverse(mask.rotation) * next).eulerAngles.z);
            Undo.RecordObject(team, "Rotate thumbnail portrait");
            portrait.RotationDegrees = CharacterArtMath.NormalizeRotationDegrees(portrait.RotationDegrees + delta);
            EditorUtility.SetDirty(team);
            view.Show(team);
            SceneView.RepaintAll();
        }

        private static void HandlePointer(TeamThumbnailView view, TeamDefinition team, RectTransform mask)
        {
            Event e = Event.current;
            if (e == null) return;

            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            HandleUtility.AddDefaultControl(controlId);

            if (!TryMaskLocal(mask, e.mousePosition, out Vector2 local))
                return;

            if (e.type == EventType.ScrollWheel && IsOverMask(mask, local))
            {
                Undo.RecordObject(team, "Zoom thumbnail portrait");
                team.ThumbnailPortrait.Zoom = Mathf.Clamp(
                    team.ThumbnailPortrait.Zoom - e.delta.y * 0.05f,
                    CharacterArtMath.MinZoom,
                    CharacterArtMath.MaxZoom);
                EditorUtility.SetDirty(team);
                view.Show(team);
                e.Use();
                SceneView.RepaintAll();
                return;
            }

            if (e.type == EventType.MouseDown && e.button == 0 && IsOverMask(mask, local) && !e.alt)
            {
                dragging = true;
                dragView = view;
                lastLocal = local;
                GUIUtility.hotControl = controlId;
                e.Use();
                return;
            }

            if (e.type == EventType.MouseDrag && dragging && dragView == view)
            {
                Vector2 delta = local - lastLocal;
                lastLocal = local;
                Undo.RecordObject(team, "Pan thumbnail portrait");
                team.ThumbnailPortrait.Offset += delta;
                EditorUtility.SetDirty(team);
                view.Show(team);
                e.Use();
                SceneView.RepaintAll();
                return;
            }

            if (e.type == EventType.MouseUp && dragging && dragView == view)
            {
                dragging = false;
                dragView = null;
                GUIUtility.hotControl = 0;
                e.Use();
            }
        }

        private static bool TryMaskLocal(RectTransform mask, Vector2 guiPoint, out Vector2 local)
        {
            local = Vector2.zero;
            Ray ray = HandleUtility.GUIPointToWorldRay(guiPoint);
            Plane plane = new Plane(mask.forward, mask.position);
            if (!plane.Raycast(ray, out float enter))
                return false;

            Vector3 world = ray.GetPoint(enter);
            Vector3 maskLocal = mask.InverseTransformPoint(world);
            local = new Vector2(maskLocal.x, maskLocal.y);
            return true;
        }

        private static bool IsOverMask(RectTransform mask, Vector2 local)
        {
            Rect rect = mask.rect;
            return local.x >= rect.xMin && local.x <= rect.xMax
                && local.y >= rect.yMin && local.y <= rect.yMax;
        }
    }
}
