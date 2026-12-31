using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Filtro verdoso sobre el retrato mientras el equipo tiene Poison.
    /// Color, intensidad, posición y tamaño se editan en este objeto.
    /// El verde solo cubre los píxeles opacos del arte.
    /// </summary>
    public enum PoisonPortraitBlendMode
    {
        Normal = 0,
        Multiply = 1,
        Overlay = 2
    }

    [ExecuteAlways]
    public sealed class PoisonPortraitFilterView : MonoBehaviour
    {
        [Tooltip("Imagen del filtro. Sin sprite usa el color plano, igual que el aviso de Poison.")]
        public Image Filter;
        [Tooltip("Material que recorta el verde con el alfa del retrato.")]
        public Material ArtClipMaterial;
        [Tooltip("Verde del filtro. La intensidad va aparte, en Opacidad.")]
        public Color Color = new Color(0.42f, 0.72f, 0.38f, 1f);
        [Tooltip("Qué tanto se nota el verde. 0.22 deja ver el arte. 0 = invisible.")]
        [Range(0f, 1f)] public float Opacity = 0.22f;
        [Tooltip("Solo en el editor, fuera de Play: muestra el filtro para acomodarlo. En la partida manda el Poison.")]
        public bool PreviewInEditor;
        [Tooltip("Normal deja el tinte actual. Multiply y Overlay mezclan el verde con el arte.")]
        public PoisonPortraitBlendMode BlendMode = PoisonPortraitBlendMode.Normal;

        private Material clipInstance;
        private bool clipHooked;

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
            HookClip();
        }

        private void OnDisable()
        {
            UnhookClip();
        }

        private void OnDestroy()
        {
            UnhookClip();
            ReleaseClip();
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
            ApplyArtClip();
        }

        private void HookClip()
        {
            if (clipHooked) return;
            Canvas.willRenderCanvases += ApplyArtClip;
            clipHooked = true;
        }

        private void UnhookClip()
        {
            if (!clipHooked) return;
            Canvas.willRenderCanvases -= ApplyArtClip;
            clipHooked = false;
        }

        /// <summary>El verde usa el alfa del arte del mismo Portrait Mask.</summary>
        private void ApplyArtClip()
        {
            if (Filter == null) Filter = GetComponent<Image>();
            if (Filter == null || ArtClipMaterial == null) return;

            EnsureClipInstance();
            if (clipInstance == null) return;
            if (Filter.material != clipInstance) Filter.material = clipInstance;

            Image art = FindArt();
            PushArtClip(Filter.material, art);
            PushArtClip(Filter.materialForRendering, art);
            PushBlend(Filter.material, art);
            PushBlend(Filter.materialForRendering, art);
        }

        private void EnsureClipInstance()
        {
            if (ArtClipMaterial == null || clipInstance != null) return;
            clipInstance = new Material(ArtClipMaterial);
            clipInstance.name = ArtClipMaterial.name + " Portrait";
            clipInstance.hideFlags = HideFlags.HideAndDontSave;
        }

        private void ReleaseClip()
        {
            if (Filter != null && clipInstance != null && Filter.material == clipInstance)
                Filter.material = null;
            if (clipInstance == null) return;
            if (Application.isPlaying) Destroy(clipInstance);
            else DestroyImmediate(clipInstance);
            clipInstance = null;
        }

        private Image FindArt()
        {
            Transform parent = transform.parent;
            if (parent == null) return null;
            CharacterPortraitMaskView mask = parent.GetComponent<CharacterPortraitMaskView>();
            if (mask != null && mask.ArtImage != null) return mask.ArtImage;
            Transform art = parent.Find("Art");
            return art != null ? art.GetComponent<Image>() : null;
        }

        private static void PushArtClip(Material material, Image art)
        {
            if (material == null) return;
            Sprite sprite = art != null ? art.sprite : null;
            Texture texture = sprite != null ? sprite.texture : null;
            RectTransform artRect = art != null ? art.rectTransform : null;
            if (texture == null || artRect == null || art.color.a <= 0.001f || !art.enabled)
            {
                material.SetFloat("_ClipEnabled", 1f);
                material.SetTexture("_ArtTex", Texture2D.blackTexture);
                return;
            }

            Rect rect = artRect.rect;
            Rect textureRect = sprite.textureRect;
            material.SetTexture("_ArtTex", texture);
            material.SetMatrix("_ArtWorldToLocal", artRect.worldToLocalMatrix);
            material.SetVector("_ArtRectLocal", new Vector4(rect.xMin, rect.yMin, rect.xMax, rect.yMax));
            material.SetVector("_ArtUV", new Vector4(
                textureRect.x / texture.width,
                textureRect.y / texture.height,
                textureRect.width / texture.width,
                textureRect.height / texture.height));
            material.SetFloat("_ClipEnabled", 1f);
        }

        private void PushBlend(Material material, Image art)
        {
            if (material == null) return;
            material.SetFloat("_BlendMode", (float)BlendMode);
            Color tint = art != null ? art.color : Color.white;
            material.SetColor("_ArtTint", tint);
        }
    }
}
