using Malandro.Content;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Valor de una fila de INFORMACIÓN. Los slots EN/FR/ES/PT se editan en el Inspector
    /// y TeamSelectScreen los rellena con el equipo o el miembro elegido.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class TeamSelectValueText : MonoBehaviour
    {
        [Tooltip("Texto de este objeto. Si queda vacío, se usa el Text del mismo GameObject.")]
        public Text Target;

        [Tooltip("Traducciones del valor visible. El equipo elegido las reemplaza.")]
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

            Apply();
        }

        public void SetPlain(string value)
        {
            if (Copy == null) Copy = new LocalizedText4();
            string text = value ?? string.Empty;
            Copy.English = text;
            Copy.French = text;
            Copy.Spanish = text;
            Copy.Portuguese = text;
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
