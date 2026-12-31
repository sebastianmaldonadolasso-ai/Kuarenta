using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Filtro verdoso sobre el retrato mientras el equipo tiene Poison.
    /// Color, opacidad, modo y vista previa se editan en Malandro Match.
    /// Posición y tamaño siguen en este objeto. El verde solo cubre el arte.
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
        [HideInInspector] public Color Color = new Color(0.42f, 0.72f, 0.38f, 1f);
        [HideInInspector] [Range(0f, 1f)] public float Opacity = 0.22f;
        [HideInInspector] public bool PreviewInEditor;
        [HideInInspector] public PoisonPortraitBlendMode BlendMode = PoisonPortraitBlendMode.Normal;

        private Material clipInstance;
        private bool clipHooked;

        /// <summary>Muestra u oculta el filtro. En el editor, la vista previa lo deja visible.</summary>
        public void SetShown(bool poisoned)
        {
            bool show = poisoned || (!Application.isPlaying && SharedPreview());
            if (gameObject.activeSelf != show) gameObject.SetActive(show);
            // Si el filtro empezó Play oculto, el primer SetActive llama Awake y ese Awake lo vuelve a apagar.
            if (show && Application.isPlaying && !gameObject.activeSelf) gameObject.SetActive(true);
            if (show) ApplyLook();
        }

        /// <summary>Lee el control único de Malandro Match y reaplica el filtro.</summary>
        public void ApplySharedLook()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying && (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating))
            {
                UnityEditor.EditorApplication.delayCall -= ApplyLookIfAlive;
                UnityEditor.EditorApplication.delayCall += ApplyLookIfAlive;
                return;
            }
#endif
            ApplyLook();
            ApplyEditorPreview();
        }

        private void Awake()
        {
            // Si el prefab quedó visible por la vista previa, Play empieza oculto hasta mirar el Poison.
            if (Application.isPlaying && gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            HookClip();
            if (Application.isPlaying)
            {
                ApplyLook();
                return;
            }
#if UNITY_EDITOR
            // En la recarga del editor, tocar material o activeSelf deja el Inspector sin objeto.
            UnityEditor.EditorApplication.delayCall -= ApplyLookIfAlive;
            UnityEditor.EditorApplication.delayCall += ApplyLookIfAlive;
#else
            ApplyLook();
            ApplyEditorPreview();
#endif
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
            // El Inspector no puede reconstruir el objeto si el filtro cambia material aquí.
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= ApplyLookIfAlive;
            UnityEditor.EditorApplication.delayCall += ApplyLookIfAlive;
#else
            ApplyLook();
            ApplyEditorPreview();
#endif
        }

        private void ApplyLookIfAlive()
        {
            if (this == null || Application.isPlaying) return;
#if UNITY_EDITOR
            if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating)
            {
                UnityEditor.EditorApplication.delayCall += ApplyLookIfAlive;
                return;
            }
#endif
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
            bool show = SharedPreview();
            if (gameObject.activeSelf == show) return;
#if UNITY_EDITOR
            // Cambiar activeSelf dentro de OnValidate no es seguro; se hace al terminar ese aviso.
            UnityEditor.EditorApplication.delayCall += ApplyEditorPreviewNow;
#endif
        }

        private void ApplyEditorPreviewNow()
        {
            if (this == null || Application.isPlaying) return;
#if UNITY_EDITOR
            if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating)
            {
                UnityEditor.EditorApplication.delayCall += ApplyEditorPreviewNow;
                return;
            }
#endif
            bool show = SharedPreview();
            if (gameObject.activeSelf != show) gameObject.SetActive(show);
            if (show) ApplyLook();
        }

        private void ApplyLook()
        {
            if (Filter == null) Filter = GetComponent<Image>();
            if (Filter == null) return;
            Color look = SharedColor();
            look.a = SharedOpacity();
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
            PushArtClip(Filter.material, art, Filter);
            PushArtClip(Filter.materialForRendering, art, Filter);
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
#if UNITY_EDITOR
            // DestroyImmediate durante la recarga deja el Inspector con el objeto en null.
            if (!Application.isPlaying && (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating))
            {
                clipInstance = null;
                return;
            }
#endif
            if (Application.isPlaying) Destroy(clipInstance);
            else DestroyImmediate(clipInstance);
            clipInstance = null;
        }

        /// <summary>
        /// El Canvas Overlay entrega el vértice en espacio local del Canvas raíz.
        /// Esa matriz lo pasa al espacio local del arte, que es donde está el rectángulo del retrato.
        /// </summary>
        private static Matrix4x4 VertexToArtLocal(Image filter, RectTransform artRect)
        {
            Canvas canvas = null;
            if (filter != null)
            {
                canvas = filter.canvas;
                if (canvas == null) canvas = filter.GetComponentInParent<Canvas>();
            }
            Canvas root = canvas != null ? canvas.rootCanvas : null;
            Matrix4x4 vertexToWorld = root != null ? root.transform.localToWorldMatrix : Matrix4x4.identity;
            return artRect.worldToLocalMatrix * vertexToWorld;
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

        private static void PushArtClip(Material material, Image art, Image filter)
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
            material.SetMatrix("_VertexToArtLocal", VertexToArtLocal(filter, artRect));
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
            material.SetFloat("_BlendMode", (float)SharedBlendMode());
            Color tint = art != null ? art.color : Color.white;
            material.SetColor("_ArtTint", tint);
        }

        private MalandroMatchView FindShared()
        {
#if UNITY_EDITOR
            if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating) return null;
#endif
            return FindAnyObjectByType<MalandroMatchView>(FindObjectsInactive.Include);
        }

        private Color SharedColor()
        {
            MalandroMatchView view = FindShared();
            return view != null ? view.PoisonFilterColor : Color;
        }

        private float SharedOpacity()
        {
            MalandroMatchView view = FindShared();
            return view != null ? view.PoisonFilterOpacity : Opacity;
        }

        private PoisonPortraitBlendMode SharedBlendMode()
        {
            MalandroMatchView view = FindShared();
            return view != null ? view.PoisonFilterBlendMode : BlendMode;
        }

        private bool SharedPreview()
        {
            MalandroMatchView view = FindShared();
            return view != null ? view.PoisonFilterPreviewInEditor : PreviewInEditor;
        }
    }

#if UNITY_EDITOR
    /// <summary>Fuera de Play, enciende los filtros inactivos cuando la vista previa compartida está activa.</summary>
    [UnityEditor.InitializeOnLoad]
    static class PoisonFilterPreviewWake
    {
        static PoisonFilterPreviewWake()
        {
            ScheduleWake();
            UnityEditor.SceneManagement.PrefabStage.prefabStageOpened += OnPrefabStageOpened;
        }

        private static void OnPrefabStageOpened(UnityEditor.SceneManagement.PrefabStage stage)
        {
            ScheduleWake();
        }

        private static void ScheduleWake()
        {
            UnityEditor.EditorApplication.delayCall -= Wake;
            UnityEditor.EditorApplication.delayCall += Wake;
        }

        private static void Wake()
        {
            if (Application.isPlaying) return;
            if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating)
            {
                ScheduleWake();
                return;
            }
            MalandroMatchView view = Object.FindAnyObjectByType<MalandroMatchView>(FindObjectsInactive.Include);
            if (view != null) view.ApplyPoisonFilterLook();
        }
    }
#endif
}
