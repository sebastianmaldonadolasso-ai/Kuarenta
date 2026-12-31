using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Filtro verdoso sobre el retrato mientras el equipo tiene Poison.
    /// Color, intensidad, posición y tamaño se editan en este objeto.
    /// </summary>
    public sealed class PoisonPortraitFilterView : MonoBehaviour
    {
        [Tooltip("Imagen del filtro. Sin sprite usa el color plano, igual que el aviso de Poison.")]
        public Image Filter;
        [Tooltip("Verde del filtro. La intensidad va aparte, en Opacidad.")]
        public Color Color = new Color(0.42f, 0.72f, 0.38f, 1f);
        [Tooltip("Qué tanto se nota el verde. 0.22 deja ver el arte. 0 = invisible.")]
        [Range(0f, 1f)] public float Opacity = 0.22f;
        [Tooltip("Solo en el editor, fuera de Play: muestra el filtro para acomodarlo. En la partida manda el Poison.")]
        public bool PreviewInEditor;

        /// <summary>Muestra u oculta el filtro. En el editor, la vista previa lo deja visible.</summary>
        public void SetShown(bool poisoned)
        {
            bool show = poisoned || (!Application.isPlaying && PreviewInEditor);
            if (gameObject.activeSelf != show) gameObject.SetActive(show);
            if (show) ApplyLook();
        }

        private void OnEnable()
        {
            ApplyLook();
        }

        private void OnValidate()
        {
            ApplyLook();
        }

        private void ApplyLook()
        {
            if (Filter == null) Filter = GetComponent<Image>();
            if (Filter == null) return;
            Color look = Color;
            look.a = Opacity;
            Filter.color = look;
            Filter.raycastTarget = false;
            Filter.maskable = true;
        }
    }
}
