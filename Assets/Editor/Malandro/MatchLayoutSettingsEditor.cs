using System.Collections.Generic;
using System.Text;
using Malandro.Content;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    [CustomEditor(typeof(MatchLayoutSettings))]
    public sealed class MatchLayoutSettingsEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            MatchLayoutSettings settings = (MatchLayoutSettings)target;
            if (settings == null) return;

            List<CharacterDefinition> shared = TeamMembershipLookup.FindSharedCharacters(
                settings.PlayerTeam,
                settings.RivalTeam);
            if (shared == null || shared.Count == 0) return;

            var sb = new StringBuilder();
            sb.Append("Player Team y Rival Team comparten personaje(s): ");
            for (int i = 0; i < shared.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                CharacterDefinition c = shared[i];
                sb.Append(c != null ? c.ResolvedDisplayName : "?");
            }
            sb.Append(". Recomendación: usa integrantes distintos en cada equipo de la partida.");

            EditorGUILayout.Space(6f);
            EditorGUILayout.HelpBox(sb.ToString(), MessageType.Warning);
        }
    }
}
