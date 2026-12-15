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
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            bool changed = EditorGUI.EndChangeCheck();

            MatchLayoutSettings settings = (MatchLayoutSettings)target;
            if (settings == null) return;

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Edit Mode — asientos MatchCanvas", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "En Edit Mode los paneles (Partner / RivalA / RivalB) muestran el cast de "
                + "Player Team / Rival Team (Them SeatA→RivalA, SeatB→RivalB).\n"
                + "Test Seat Character fuerza SOLO ese asiento.\n"
                + "PreviewCharacter del Portrait Mask es fallback si el slot del equipo está vacío.\n"
                + "Seat Player no tiene Portrait Mask HUD.",
                MessageType.Info);

            DrawCastPreviewLines(settings);

            if (GUILayout.Button(
                    new GUIContent(
                        "Refrescar asientos desde equipos",
                        "Reaplica el cast de Player/Rival/Test Seat a los Portrait Mask de Scene/Prefab Mode. "
                        + "No modifica el campo PreviewCharacter del prefab."),
                    GUILayout.Height(24f)))
            {
                MatchSeatCastPreview.RefreshSeats("inspector-button", log: true);
            }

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
