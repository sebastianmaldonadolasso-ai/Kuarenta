using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    public enum DeckSelectAction
    {
        Previous = 0,
        Next = 1,
        SelectThumbnail = 2,
        Random = 3,
        Continue = 4,
        Back = 5
    }

    /// <summary>Click de un control de escena. El Button y la acción se editan en el Inspector.</summary>
    [DisallowMultipleComponent]
    public sealed class DeckSelectClick : MonoBehaviour
    {
        public DeckSelectScreen Screen;
        public Button Button;
        public DeckSelectAction Action;
        public int ThumbnailIndex;

        private void Awake()
        {
            if (Button == null)
                Button = GetComponent<Button>();
            if (Button == null) return;
            Button.onClick.AddListener(Handle);
        }

        private void OnDestroy()
        {
            if (Button != null)
                Button.onClick.RemoveListener(Handle);
        }

        public void Handle()
        {
            if (Screen == null) return;
            switch (Action)
            {
                case DeckSelectAction.Previous:
                    Screen.ShowPrevious();
                    break;
                case DeckSelectAction.Next:
                    Screen.ShowNext();
                    break;
                case DeckSelectAction.SelectThumbnail:
                    Screen.SelectIndex(ThumbnailIndex);
                    break;
                case DeckSelectAction.Random:
                    Screen.SelectRandom();
                    break;
                case DeckSelectAction.Continue:
                    Screen.ContinueFlow();
                    break;
                case DeckSelectAction.Back:
                    Screen.BackToTeams();
                    break;
            }
        }
    }
}
