using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Muestra el total de sucres de la run. El layout y el texto de la etiqueta viven en la escena.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class RunSucreTotalView : MonoBehaviour
    {
        public Text Value;

        private void OnEnable()
        {
            Refresh();
        }

        private void Update()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (Value == null) return;
            string next = RunMapState.CurrentSucres().ToString();
            if (Value.text != next)
                Value.text = next;
        }
    }
}
