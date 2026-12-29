using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Caja de la tienda. Color, precio, icono, diamante y descripción viven en la escena.
    /// El código no escribe esos textos ni mueve el layout.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StoreItemBox : MonoBehaviour
    {
        [Tooltip("Fondo de la caja. El color se cambia en el Inspector.")]
        public Image Box;

        public Text Price;
        public Image Diamond;
        public Image Icon;
        public Text Description;
    }
}
