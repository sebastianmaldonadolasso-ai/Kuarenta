using System;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Editor
{
    [CustomEditor(typeof(DamageBadgeView))]
    [CanEditMultipleObjects]
    public sealed class DamageBadgeViewEditor : UnityEditor.Editor
    {
        private static readonly DamageBadgeKind[] Kinds = (DamageBadgeKind[])Enum.GetValues(typeof(DamageBadgeKind));
        private static readonly string[] Names = Array.ConvertAll(Kinds, DamageBadgeMath.DisplaySpanish);

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.HelpBox(
                "Único badge de daño de este equipo. En edición queda visible para ajustarlo; en juego solo aparece al recibir daño. "
                + "Si llegan varios daños juntos, se muestran uno tras otro. El veneno sale cuando termina el anterior.",
                MessageType.Info);

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.LabelField("Color por tipo de daño", EditorStyles.boldLabel);
            for (int i = 0; i < Kinds.Length; i++)
                EditorGUILayout.PropertyField(serializedObject.FindProperty(Kinds[i] + "Color"), new GUIContent(Names[i]));

            EditorGUILayout.Space();
            SerializedProperty preview = serializedObject.FindProperty("PreviewKind");
            Rect row = EditorGUILayout.GetControlRect();
            GUIContent previewLabel = EditorGUI.BeginProperty(row, new GUIContent("Vista previa en escena", preview.tooltip), preview);
            EditorGUI.showMixedValue = preview.hasMultipleDifferentValues;
            EditorGUI.BeginChangeCheck();
            int picked = EditorGUI.Popup(row, previewLabel.text, Array.IndexOf(Kinds, (DamageBadgeKind)preview.intValue), Names);
            if (EditorGUI.EndChangeCheck()) preview.intValue = (int)Kinds[picked];
            EditorGUI.showMixedValue = false;
            EditorGUI.EndProperty();

            SerializedProperty flip = serializedObject.FindProperty("FlipArtHorizontal");
            EditorGUILayout.PropertyField(flip, new GUIContent("Voltear arte en horizontal", flip.tooltip));

            SerializedProperty minVisible = serializedObject.FindProperty("MinVisibleSec");
            EditorGUILayout.PropertyField(minVisible, new GUIContent("Tiempo mínimo visible", minVisible.tooltip));

            SerializedProperty poisonPause = serializedObject.FindProperty("PoisonPauseSec");
            EditorGUILayout.PropertyField(poisonPause, new GUIContent("Pausa antes del veneno", poisonPause.tooltip));

            EditorGUILayout.Space();
            SerializedProperty background = serializedObject.FindProperty("Background");
            EditorGUILayout.PropertyField(background, new GUIContent("Fondo", background.tooltip));
            SerializedProperty label = serializedObject.FindProperty("Label");
            EditorGUILayout.PropertyField(label, new GUIContent("Texto", label.tooltip));

            bool changed = EditorGUI.EndChangeCheck();
            serializedObject.ApplyModifiedProperties();
            if (!changed || Application.isPlaying) return;

            foreach (UnityEngine.Object o in targets) ApplyPreview((DamageBadgeView)o);
        }

        public static void ApplyPreview(DamageBadgeView badge)
        {
            Image image = badge.ResolveBackground();
            if (image == null) return;
            Color color = badge.ColorFor(badge.PreviewKind);
            if (image.color == color) return;
            Undo.RecordObject(image, "Vista previa del badge de daño");
            image.color = color;
            PrefabUtility.RecordPrefabInstancePropertyModifications(image);
        }
    }
}
