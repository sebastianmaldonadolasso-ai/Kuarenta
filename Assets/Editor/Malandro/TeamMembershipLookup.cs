using System.Collections.Generic;
using System.Text;
using Malandro.Content;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    /// <summary>Busca en qué TeamDefinition aparece un CharacterDefinition (Editor only).</summary>
    public static class TeamMembershipLookup
    {
        public static List<TeamDefinition> FindTeamsContaining(
            CharacterDefinition character,
            TeamDefinition exclude = null)
        {
            var result = new List<TeamDefinition>();
            if (character == null) return result;

            string[] guids = AssetDatabase.FindAssets("t:TeamDefinition");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                TeamDefinition team = AssetDatabase.LoadAssetAtPath<TeamDefinition>(path);
                if (team == null || team == exclude) continue;
                if (team.SeatA == character || team.SeatB == character)
                    result.Add(team);
            }

            return result;
        }

        public static string FormatTeamNames(IList<TeamDefinition> teams)
        {
            if (teams == null || teams.Count == 0) return string.Empty;
            var sb = new StringBuilder();
            for (int i = 0; i < teams.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                TeamDefinition t = teams[i];
                if (t == null) continue;
                string label = t.ResolvedDisplayName();
                if (string.IsNullOrWhiteSpace(label)) label = t.name;
                sb.Append(label);
            }
            return sb.ToString();
        }

        public static List<CharacterDefinition> FindSharedCharacters(
            TeamDefinition a,
            TeamDefinition b)
        {
            var shared = new List<CharacterDefinition>();
            if (a == null || b == null || a == b) return shared;

            AddIfShared(shared, a.SeatA, b);
            AddIfShared(shared, a.SeatB, b);
            return shared;
        }

        private static void AddIfShared(
            List<CharacterDefinition> shared,
            CharacterDefinition character,
            TeamDefinition other)
        {
            if (character == null) return;
            if (other.SeatA != character && other.SeatB != character) return;
            for (int i = 0; i < shared.Count; i++)
            {
                if (shared[i] == character) return;
            }
            shared.Add(character);
        }

        public static void DrawSeatShareHelpBox(
            CharacterDefinition character,
            TeamDefinition currentTeam,
            string seatLabel)
        {
            if (character == null) return;

            // Mismo equipo en A y B.
            if (currentTeam != null
                && currentTeam.SeatA == character
                && currentTeam.SeatB == character)
            {
                EditorGUILayout.HelpBox(
                    seatLabel + ": este personaje está en Seat A y Seat B del mismo equipo. "
                    + "Recomendación: deja un solo asiento.",
                    MessageType.Warning);
            }

            List<TeamDefinition> others = FindTeamsContaining(character, currentTeam);
            if (others.Count == 0) return;

            string names = FormatTeamNames(others);
            EditorGUILayout.HelpBox(
                seatLabel + ": \"" + character.ResolvedDisplayName + "\" ya está en: "
                + names + ". Recomendación: quítalo de uno de los equipos.",
                MessageType.Warning);
        }
    }
}
