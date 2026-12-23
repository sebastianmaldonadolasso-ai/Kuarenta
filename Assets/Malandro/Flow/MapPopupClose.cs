using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>Cierra el popup del mapa. El Button se edita en el Inspector.</summary>
    [DisallowMultipleComponent]
    public sealed class MapPopupClose : MonoBehaviour
    {
        public MapScreen Screen;
        public Button Button;

        private void Awake()
        {
            if (Button == null)
                Button = GetComponent<Button>();
            if (Button == null) return;
            Button.onClick.AddListener(Close);
        }

        private void OnDestroy()
        {
            if (Button != null)
                Button.onClick.RemoveListener(Close);
        }

        public void Close()
        {
            if (Screen != null)
                Screen.ClosePopup();
        }
    }
}
