using Malandro.Content;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    [CustomEditor(typeof(TeamDefinition))]
    public sealed class TeamDefinitionEditor : UnityEditor.Editor
    {
        private SerializedProperty nameProp;
        private SerializedProperty seatAProp;
        private SerializedProperty seatBProp;
        private SerializedProperty themeProp;
        private SerializedProperty historyProp;
        private SerializedProperty playableProp;

        private void OnEnable()
        {
            nameProp = serializedObject.FindProperty("Name");
            seatAProp = serializedObject.FindProperty("SeatA");
            seatBProp = serializedObject.FindProperty("SeatB");
            themeProp = serializedObject.FindProperty("ThemeMusic");
            historyProp = serializedObject.FindProperty("History");
            playableProp = serializedObject.FindProperty("IsPlayable");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            TeamDefinition team = (TeamDefinition)target;

            EditorGUILayout.PropertyField(nameProp, true);

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("Integrantes / asientos", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(seatAProp, new GUIContent("Seat A"));
            bool seatChanged = EditorGUI.EndChangeCheck();
            TeamMembershipLookup.DrawSeatShareHelpBox(
                seatAProp.objectReferenceValue as CharacterDefinition,
                team,
                "Seat A");

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(seatBProp, new GUIContent("Seat B"));
            seatChanged = EditorGUI.EndChangeCheck() || seatChanged;
            TeamMembershipLookup.DrawSeatShareHelpBox(
                seatBProp.objectReferenceValue as CharacterDefinition,
                team,
                "Seat B");

            EditorGUILayout.Space(4f);
            EditorGUILayout.PropertyField(themeProp);
            EditorGUILayout.PropertyField(historyProp, true);
            EditorGUILayout.PropertyField(playableProp);

            serializedObject.ApplyModifiedProperties();

            if (seatChanged)
                Repaint();
        }
    }
}
