using Malandro.Content;
using Malandro.Presentation;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Flow
{
    /// <summary>
    /// Popup de solo lectura del mazo elegido. El layout vive en la escena.
    /// Pinta la caja, el nombre y el texto de juego. No pisa el título ni el botón de cierre.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VersusDeckPopup : MonoBehaviour
    {
        public VersusScreen Screen;
        public GameObject Root;
        public Button CloseButton;
        public Image BoxImage;
        public Text DeckName;
        public Text GameplayText;

        private bool wired;
        private bool opening;

        private void OnEnable()
        {
            Wire();
            if (Application.isPlaying && !opening)
            {
                Hide();
                return;
            }

            Refresh();
        }

        public void Open()
        {
            Wire();
            opening = true;
            if (Root != null && !Root.activeSelf)
                Root.SetActive(true);
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
            opening = false;
            Refresh();
        }

        public void Hide()
        {
            if (Root != null && Root.activeSelf)
                Root.SetActive(false);
        }

        public bool IsOpen
        {
            get { return Root != null && Root.activeSelf; }
        }

        public void Refresh()
        {
            DeckDefinition deck = ResolveDeck();
            if (BoxImage != null)
            {
                Sprite art = deck != null ? deck.BoxArt : null;
                BoxImage.sprite = art;
                BoxImage.enabled = art != null;
                BoxImage.color = Color.white;
                BoxImage.preserveAspect = true;
                BoxImage.raycastTarget = false;
            }

            if (DeckName != null)
                DeckName.text = deck != null ? deck.ResolvedDisplayName : string.Empty;
            if (GameplayText != null)
                GameplayText.text = deck != null ? deck.ResolvedGameplayText : string.Empty;
        }

        private void Wire()
        {
            if (CloseButton == null) return;
            if (wired) return;
            wired = true;
            CloseButton.onClick.RemoveListener(Hide);
            CloseButton.onClick.AddListener(Hide);
        }

        public static DeckDefinition ResolveDeck()
        {
            DeckDefinition confirmed = DeckSelectionState.ConfirmedDeck();
            if (confirmed != null) return confirmed;

            DeckArtCatalog catalog = Resources.Load<DeckArtCatalog>("Malandro/DeckArtCatalog");
            string id = catalog != null ? catalog.ActiveDeckId : string.Empty;
            if (string.IsNullOrWhiteSpace(id)) return null;
            return FindDeck(id);
        }

        private static DeckDefinition FindDeck(string deckId)
        {
#if UNITY_EDITOR
            string[] guids = AssetDatabase.FindAssets("t:DeckDefinition");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                DeckDefinition deck = AssetDatabase.LoadAssetAtPath<DeckDefinition>(path);
                if (deck == null || string.IsNullOrWhiteSpace(deck.DeckId)) continue;
                if (string.Equals(deck.DeckId.Trim(), deckId.Trim(), System.StringComparison.OrdinalIgnoreCase))
                    return deck;
            }
#endif
            return null;
        }
    }
}
