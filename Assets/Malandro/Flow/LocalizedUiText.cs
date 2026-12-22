using Malandro.Content;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Texto visible con slots EN/FR/ES/PT. El Text y los idiomas se editan en el Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class LocalizedUiText : MonoBehaviour
    {
        [Tooltip("Texto de este objeto. Si queda vacío, se usa el Text del mismo GameObject.")]
        public Text Target;

        [Tooltip("Traducciones. Español es el idioma visible por defecto.")]
        public LocalizedText4 Copy = new LocalizedText4();

        private void OnEnable()
        {
            Apply();
        }

        private void OnValidate()
        {
            if (Copy == null) Copy = new LocalizedText4();
            Apply();
        }

        private void Update()
        {
            Apply();
        }

        public void Apply()
        {
            if (Target == null)
                Target = GetComponent<Text>();
            if (Target == null || Copy == null) return;

            string next = Copy.ResolveSpanishOrAny();
            if (Target.text != next)
                Target.text = next;
        }
    }
}
