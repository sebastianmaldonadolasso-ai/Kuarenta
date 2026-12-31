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

        private void Awake()
        {
            // Si el prefab quedó visible por la vista previa, Play empieza oculto hasta mirar el Poison.
            if (Application.isPlaying && gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            ApplyLook();
            ApplyEditorPreview();
        }

        private void OnValidate()
        {
            ApplyLook();
            ApplyEditorPreview();
        }

        /// <summary>
        /// Fuera de Play, la casilla enciende o apaga este objeto.
        /// En Play no toca nada: ahí manda solo el Poison.
        /// </summary>
        private void ApplyEditorPreview()
        {
            if (Application.isPlaying) return;
            bool show = PreviewInEditor;
            if (gameObject.activeSelf == show) return;
#if UNITY_EDITOR
            // Cambiar activeSelf dentro de OnValidate no es seguro; se hace al terminar ese aviso.
            UnityEditor.EditorApplication.delayCall += ApplyEditorPreviewNow;
#endif
        }

        private void ApplyEditorPreviewNow()
        {
            if (this == null || Application.isPlaying) return;
            bool show = PreviewInEditor;
            if (gameObject.activeSelf != show) gameObject.SetActive(show);
            if (show) ApplyLook();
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
