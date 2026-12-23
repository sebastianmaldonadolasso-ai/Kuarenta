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

        private string lastShown;

        private void OnEnable()
        {
            Apply();
        }

        private void OnValidate()
        {
            if (Copy == null) Copy = new LocalizedText4();
            KeepManualEdit();
            Apply();
        }

        private void Update()
        {
            KeepManualEdit();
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
            lastShown = next;
        }

        /// <summary>
        /// Si el Text se editó a mano, ese valor pasa al slot Español y no se pisa.
        /// </summary>
        private void KeepManualEdit()
        {
            if (Target == null)
                Target = GetComponent<Text>();
            if (Target == null) return;
            if (Copy == null) Copy = new LocalizedText4();

            string shown = Copy.ResolveSpanishOrAny();
            if (Target.text == shown) return;
            if (lastShown != null && Target.text == lastShown && shown != lastShown)
                return;

            Copy.Spanish = Target.text ?? string.Empty;
            lastShown = Copy.Spanish;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
