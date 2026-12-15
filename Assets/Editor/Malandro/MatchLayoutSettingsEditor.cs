using System.Collections.Generic;
using System.Text;
using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    [CustomEditor(typeof(MatchLayoutSettings))]
    public sealed class MatchLayoutSettingsEditor : UnityEditor.Editor
    {
        private TeamDefinition lastPlayer;
        private TeamDefinition lastRival;
        private SeatId lastTestSeat;
        private CharacterDefinition lastTestCharacter;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            MatchLayoutSettings settings = (MatchLayoutSettings)target;
            if (settings == null) return;

            EditorGUI.BeginChangeCheck();

            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (iterator.propertyPath == "m_Script")
                {
                    using (new EditorGUI.DisabledScope(true))
                        EditorGUILayout.PropertyField(iterator, true);
                    continue;
                }

                EditorGUILayout.PropertyField(iterator, true);

                // Justo debajo de Rival Team (sección Equipos de esta partida).
                if (iterator.name == "RivalTeam" || iterator.propertyPath == "RivalTeam")
                    DrawSeatCastRefreshBlock(settings);
            }

            bool changed = EditorGUI.EndChangeCheck();
            serializedObject.ApplyModifiedProperties();

            if (changed
                || settings.PlayerTeam != lastPlayer
                || settings.RivalTeam != lastRival
                || settings.TestSeat != lastTestSeat
                || settings.TestSeatCharacter != lastTestCharacter)
            {
                lastPlayer = settings.PlayerTeam;
                lastRival = settings.RivalTeam;
                lastTestSeat = settings.TestSeat;
                lastTestCharacter = settings.TestSeatCharacter;
                MatchSeatCastPreview.RefreshSeats("layout-inspector");
            }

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

        private static void DrawSeatCastRefreshBlock(MatchLayoutSettings settings)
        {
            EditorGUILayout.Space(4f);
            EditorGUILayout.HelpBox(
                "Edit Mode: paneles = cast (Them SeatA→RivalA, SeatB→RivalB). "
                + "Test Seat=Player no pinta panel — usá RivalA/RivalB. "
                + "Ficha PortraitRival = encuadre en asiento rival (p. ej. Perro en RivalB).",
                MessageType.Info);

            DrawCastPreviewLines(settings);

            if (GUILayout.Button(
                    new GUIContent(
                        "Refrescar asientos desde equipos",
                        "Reaplica el cast a los Portrait Mask de MatchCanvas. "
                        + "No modifica PreviewCharacter del prefab."),
                    GUILayout.Height(24f)))
            {
                MatchSeatCastPreview.RefreshSeats("inspector-button", log: true);
            }

            EditorGUILayout.Space(4f);
        }

        private static void DrawCastPreviewLines(MatchLayoutSettings settings)
        {
            SeatId[] seats = { SeatId.Partner, SeatId.RivalA, SeatId.RivalB };
            for (int i = 0; i < seats.Length; i++)
            {
                SeatId seat = seats[i];
                CharacterDefinition cast = MatchCastResolver.CharacterForSeat(
                    settings.PlayerTeam,
                    settings.RivalTeam,
                    seat,
                    settings.TestSeat,
                    settings.TestSeatCharacter);
                string label = MatchCastMath.SeatObjectName(seat);
                string who = cast != null ? cast.name : "(vacío → PreviewCharacter del panel)";
                EditorGUILayout.LabelField(label, who, EditorStyles.miniLabel);
            }
        }
    }
}
