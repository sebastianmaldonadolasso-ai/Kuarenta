using Malandro.Content;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Nombre o descripción del mazo visible. Los slots EN/FR/ES/PT se editan en el Inspector.
    /// Si el Text se cambia a mano, ese valor pasa al slot Español y no se pisa.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class DeckSelectValueText : MonoBehaviour
    {
        [Tooltip("Texto de este objeto. Si queda vacío, se usa el Text del mismo GameObject.")]
        public Text Target;

        [Tooltip("Traducciones del valor visible.")]
        public LocalizedText4 Copy = new LocalizedText4();

        private string lastShown;
        private bool holdManual;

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
            if (!holdManual)
                Apply();
        }

        public void SetCopy(LocalizedText4 source)
        {
            if (Copy == null) Copy = new LocalizedText4();
            if (source == null)
            {
                Copy.English = string.Empty;
                Copy.French = string.Empty;
                Copy.Spanish = string.Empty;
                Copy.Portuguese = string.Empty;
            }
            else
            {
                Copy.English = source.English;
                Copy.French = source.French;
                Copy.Spanish = source.Spanish;
                Copy.Portuguese = source.Portuguese;
            }

            holdManual = false;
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

        /// <summary>True si el Text o los slots ya no coinciden con el último valor aplicado.</summary>
        public bool HasManualEdit()
        {
            KeepManualEdit();
            return holdManual;
        }

        public LocalizedText4 CurrentCopy()
        {
            if (Copy == null) Copy = new LocalizedText4();
            KeepManualEdit();
            return Copy;
        }

        private void KeepManualEdit()
        {
            if (Target == null)
                Target = GetComponent<Text>();
            if (Target == null) return;
            if (Copy == null) Copy = new LocalizedText4();

            string shown = Copy.ResolveSpanishOrAny();
            if (Target.text == shown)
            {
                if (holdManual && lastShown != null && Target.text == lastShown)
                    return;
                holdManual = false;
                return;
            }

            if (lastShown != null && Target.text == lastShown && shown != lastShown)
                return;

            Copy.Spanish = Target.text ?? string.Empty;
            lastShown = Copy.Spanish;
            holdManual = true;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
