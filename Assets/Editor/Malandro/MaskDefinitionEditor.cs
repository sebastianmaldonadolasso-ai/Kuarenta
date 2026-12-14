using Malandro.Content;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    [CustomEditor(typeof(MaskDefinition))]
    public sealed class MaskDefinitionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();

            MaskDefinition mask = (MaskDefinition)target;
            EditorGUILayout.Space(8f);
            EditorGUILayout.HelpBox(
                "PNG: Source Kind = Sprite Alpha, arrastrá un sprite blanco+alpha.\n"
                + "Importá el PNG como Sprite (Single), Alpha Is Transparency, Texture Type = Sprite.\n"
                + "Generado: Source Kind = Generated Rounded Rect; editá Width/Height/Corner Radius.",
                MessageType.Info);

            if (mask.SourceKind == MaskSourceKind.GeneratedRoundedRect)
            {
                if (GUILayout.Button("Rebuild generated sprite"))
                {
                    mask.RebuildGeneratedSprite();
                    EditorUtility.SetDirty(mask);
                }
            }

            Sprite preview = mask.ResolvedMaskSprite;
            if (preview != null)
            {
                Rect r = GUILayoutUtility.GetRect(128f, 128f, GUILayout.ExpandWidth(false));
                EditorGUI.DrawRect(r, new Color(0.15f, 0.15f, 0.18f));
                Rect tr = preview.textureRect;
                Rect uv = new Rect(
                    tr.x / preview.texture.width,
                    tr.y / preview.texture.height,
                    tr.width / preview.texture.width,
                    tr.height / preview.texture.height);
                GUI.DrawTextureWithTexCoords(r, preview.texture, uv, true);
            }
        }
    }
}
