using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    public enum TeamSelectAction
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
    public sealed class TeamSelectClick : MonoBehaviour
    {
        public TeamSelectScreen Screen;
        public Button Button;
        public TeamSelectAction Action;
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
                case TeamSelectAction.Previous:
                    Screen.ShowPrevious();
                    break;
                case TeamSelectAction.Next:
                    Screen.ShowNext();
                    break;
                case TeamSelectAction.SelectThumbnail:
                    Screen.SelectIndex(ThumbnailIndex);
                    break;
                case TeamSelectAction.Random:
                    Screen.SelectRandom();
                    break;
                case TeamSelectAction.Continue:
                    Screen.ContinueFlow();
                    break;
                case TeamSelectAction.Back:
                    Screen.BackToMenu();
                    break;
            }
        }
    }
}
