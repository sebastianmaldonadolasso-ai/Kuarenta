using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Carga una escena al pulsar el Button de este objeto.
    /// El botón, el texto y SceneName se editan en el Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class SceneLoadButton : MonoBehaviour
    {
        [Tooltip("Button de este objeto. Si queda vacío, se usa el Button del mismo GameObject.")]
        public Button Button;

        [Tooltip("Nombre de la escena en Build Settings.")]
        public string SceneName;

        private void Awake()
        {
            if (Button == null)
                Button = GetComponent<Button>();
            if (Button == null) return;
            Button.onClick.AddListener(Load);
        }

        private void OnDestroy()
        {
            if (Button != null)
                Button.onClick.RemoveListener(Load);
        }

        public void Load()
        {
            if (string.IsNullOrEmpty(SceneName)) return;
            EditorInspectorGuard.ReleaseSceneSelection();
            SceneManager.LoadScene(SceneName);
        }
    }
}
