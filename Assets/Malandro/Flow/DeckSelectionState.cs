using Malandro.Content;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Flow
{
    /// <summary>
    /// Mazo elegido en SeleccionDeck. Continuar lo confirma y MalandroMatch lo lee.
    /// El asset DeckArtCatalog no se escribe: su ActiveDeckId sigue siendo el valor de catálogo.
    /// </summary>
    public static class DeckSelectionState
    {
        public static DeckDefinition SelectedDeck;
        public static int SelectedIndex;
        public static bool Confirmed;

        private const string GuidKey = "Malandro.DeckSelection.Guid";
        private const string IndexKey = "Malandro.DeckSelection.Index";
        private const string ConfirmedKey = "Malandro.DeckSelection.Confirmed";
        private const string DeckIdKey = "Malandro.DeckSelection.DeckId";

        public static void Remember(DeckDefinition deck, int index)
        {
            SelectedDeck = deck;
            SelectedIndex = index;
            Persist();
        }

        public static void Confirm()
        {
            Confirmed = SelectedDeck != null && SelectedDeck.Unlocked;
            Persist();
        }

        public static void ClearConfirmation()
        {
            Confirmed = false;
            Persist();
        }

        /// <summary>Mazo confirmado para la partida. Null si todavía no se pulsó Continuar.</summary>
        public static DeckDefinition ConfirmedDeck()
        {
            RestoreIfNeeded();
            if (!Confirmed || SelectedDeck == null) return null;
            return SelectedDeck;
        }

        /// <summary>Id del mazo confirmado. Vacío si todavía no se pulsó Continuar.</summary>
        public static string ConfirmedDeckId()
        {
            DeckDefinition deck = ConfirmedDeck();
            if (deck == null || string.IsNullOrWhiteSpace(deck.DeckId)) return string.Empty;
            return deck.DeckId.Trim();
        }

        private static void Persist()
        {
#if UNITY_EDITOR
            if (SelectedDeck == null)
            {
                SessionState.EraseString(GuidKey);
                SessionState.EraseString(DeckIdKey);
            }
            else
            {
                string path = AssetDatabase.GetAssetPath(SelectedDeck);
                string guid = string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path);
                SessionState.SetString(GuidKey, guid ?? string.Empty);
                SessionState.SetString(DeckIdKey, SelectedDeck.DeckId ?? string.Empty);
            }

            SessionState.SetInt(IndexKey, SelectedIndex);
            SessionState.SetBool(ConfirmedKey, Confirmed);
#endif
        }

        private static void RestoreIfNeeded()
        {
            if (SelectedDeck != null) return;
#if UNITY_EDITOR
            string guid = SessionState.GetString(GuidKey, string.Empty);
            if (string.IsNullOrEmpty(guid)) return;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) return;
            SelectedDeck = AssetDatabase.LoadAssetAtPath<DeckDefinition>(path);
            SelectedIndex = SessionState.GetInt(IndexKey, SelectedIndex);
            Confirmed = SessionState.GetBool(ConfirmedKey, false);
#endif
        }
    }
}
