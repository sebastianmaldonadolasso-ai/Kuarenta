using Malandro.Content;
using Malandro.Presentation;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Flow
{
    /// <summary>
    /// Equipo elegido en SeleccionEquipo. Continuar lo confirma y MalandroMatch lo lee.
    /// El asset MatchLayoutSettings no se escribe: su PlayerTeam sigue siendo el valor de escena.
    /// </summary>
    public static class TeamSelectionState
    {
        public static TeamDefinition SelectedTeam;
        public static int SelectedIndex;
        public static bool Confirmed;

        private const string GuidKey = "Malandro.TeamSelection.Guid";
        private const string IndexKey = "Malandro.TeamSelection.Index";
        private const string ConfirmedKey = "Malandro.TeamSelection.Confirmed";

        public static void Remember(TeamDefinition team, int index)
        {
            SelectedTeam = team;
            SelectedIndex = index;
            Persist();
        }

        public static void Confirm()
        {
            Confirmed = SelectedTeam != null;
            Persist();
        }

        public static void ClearConfirmation()
        {
            Confirmed = false;
            Persist();
        }

        /// <summary>Equipo confirmado para la partida. Null si todavía no se pulsó Continuar.</summary>
        public static TeamDefinition ConfirmedTeam()
        {
            RestoreIfNeeded();
            if (!Confirmed || SelectedTeam == null) return null;
            return SelectedTeam;
        }

        /// <summary>
        /// Equipo que juega la run. Si todavía no hay confirmación, usa el elegido
        /// o el PlayerTeam del layout, igual que el combate.
        /// </summary>
        public static TeamDefinition PlayTeam()
        {
            TeamDefinition confirmed = ConfirmedTeam();
            if (confirmed != null) return confirmed;
            RestoreIfNeeded();
            if (SelectedTeam != null) return SelectedTeam;
            return LayoutPlayerTeam();
        }

        private static TeamDefinition LayoutPlayerTeam()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                MatchLayoutSettings layoutAsset = AssetDatabase.LoadAssetAtPath<MatchLayoutSettings>(
                    "Assets/Resources/Malandro/MatchLayoutSettings.asset");
                if (layoutAsset != null && layoutAsset.PlayerTeam != null)
                    return layoutAsset.PlayerTeam;
            }
#endif
            MatchLayoutSettings layout = Resources.Load<MatchLayoutSettings>("Malandro/MatchLayoutSettings");
            return layout != null ? layout.PlayerTeam : null;
        }

        private static void Persist()
        {
#if UNITY_EDITOR
            if (SelectedTeam == null)
            {
                SessionState.EraseString(GuidKey);
            }
            else
            {
                string path = AssetDatabase.GetAssetPath(SelectedTeam);
                string guid = string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path);
                SessionState.SetString(GuidKey, guid ?? string.Empty);
            }

            SessionState.SetInt(IndexKey, SelectedIndex);
            SessionState.SetBool(ConfirmedKey, Confirmed);
#endif
        }

        private static void RestoreIfNeeded()
        {
            if (SelectedTeam != null) return;
#if UNITY_EDITOR
            string guid = SessionState.GetString(GuidKey, string.Empty);
            if (string.IsNullOrEmpty(guid)) return;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) return;
            SelectedTeam = AssetDatabase.LoadAssetAtPath<TeamDefinition>(path);
            SelectedIndex = SessionState.GetInt(IndexKey, SelectedIndex);
            Confirmed = SessionState.GetBool(ConfirmedKey, false);
#endif
        }
    }
}
