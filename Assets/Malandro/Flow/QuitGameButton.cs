using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Cierra el juego al pulsar el Button de este objeto.
    /// El botón y el texto se editan en el Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class QuitGameButton : MonoBehaviour
    {
        [Tooltip("Button de este objeto. Si queda vacío, se usa el Button del mismo GameObject.")]
        public Button Button;

        private void Awake()
        {
            if (Button == null)
                Button = GetComponent<Button>();
            if (Button == null) return;
            Button.onClick.AddListener(Quit);
        }

        private void OnDestroy()
        {
            if (Button != null)
                Button.onClick.RemoveListener(Quit);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
