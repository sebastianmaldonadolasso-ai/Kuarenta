using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Flow
{
    /// <summary>
    /// Contorno del botón de menú. Sigue el alpha de button_base.
    /// OutlineEnabled, Thickness, OutlineColor y HoverOutlineColor se editan en el Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class MenuButtonOutline : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("RectTransform de este botón.")]
        public RectTransform Target;

        [Tooltip("Image del botón, para leer el sprite y su alpha.")]
        public Image ButtonImage;

        [Tooltip("Image de escena que dibuja el contorno, detrás del botón.")]
        public Image OutlineImage;

        [Tooltip("Material del contorno. Si queda vacío, se usa el del Outline Image.")]
        public Material OutlineMaterial;

        [Tooltip("Activa o apaga el outline.")]
        public bool OutlineEnabled = true;

        [Tooltip("Grosor del outline, en píxeles de UI.")]
        public float Thickness = 8f;

        [Tooltip("Color del outline en reposo.")]
        public Color OutlineColor = Color.white;

        [Tooltip("Color del outline al pasar el mouse.")]
        public Color HoverOutlineColor = new Color(1f, 0.85f, 0.35f, 1f);

        private bool hovered;
        private bool applyQueued;
        private Material runtimeMaterial;

        private void OnEnable()
        {
#if UNITY_EDITOR
            // CheckConsistency puede llamar OnEnable; sizeDelta no es seguro ahí.
            if (!Application.isPlaying)
            {
                QueueApply();
                return;
            }
#endif
            Apply();
        }

        private void OnValidate()
        {
            if (Thickness < 0f) Thickness = 0f;
            // No tocar RectTransform aquí: sizeDelta dispara OnRectTransformDimensionsChange
            // y Unity rechaza ese SendMessage durante OnValidate / CheckConsistency.
            QueueApply();
        }

        private void Update()
        {
            Apply();
        }

        private void OnDestroy()
        {
#if UNITY_EDITOR
            EditorApplication.delayCall -= ApplyQueued;
#endif
            applyQueued = false;

            if (runtimeMaterial == null) return;
            if (Application.isPlaying)
                Destroy(runtimeMaterial);
            else
                DestroyImmediate(runtimeMaterial);
            runtimeMaterial = null;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            Apply();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            Apply();
        }

        private void OnDisable()
        {
            hovered = false;
        }

        private void QueueApply()
        {
            if (applyQueued) return;
            applyQueued = true;
#if UNITY_EDITOR
            EditorApplication.delayCall += ApplyQueued;
#else
            Apply();
            applyQueued = false;
#endif
        }

        private void ApplyQueued()
        {
#if UNITY_EDITOR
            EditorApplication.delayCall -= ApplyQueued;
#endif
            applyQueued = false;
            if (this == null) return;
            Apply();
        }

        private void Apply()
        {
            if (Target == null)
                Target = transform as RectTransform;
            if (ButtonImage == null)
                ButtonImage = GetComponent<Image>();
            if (Target == null || OutlineImage == null) return;

            if (OutlineImage.enabled != OutlineEnabled)
                OutlineImage.enabled = OutlineEnabled;
            if (OutlineImage.raycastTarget)
                OutlineImage.raycastTarget = false;
            if (OutlineImage.sprite != null)
                OutlineImage.sprite = null;
            if (OutlineImage.color != Color.white)
                OutlineImage.color = Color.white;

            Vector2 buttonSize = Target.rect.size;
            if (buttonSize.x < 1f || buttonSize.y < 1f)
                buttonSize = Target.sizeDelta;

            SyncOutlineRect();

            Material mat = EnsureMaterial();
            if (mat == null) return;

            Sprite sprite = ButtonImage != null ? ButtonImage.sprite : null;
            if (sprite != null && sprite.texture != null)
            {
                mat.SetTexture("_MainTex", sprite.texture);
                Rect tr = sprite.textureRect;
                float tw = sprite.texture.width;
                float th = sprite.texture.height;
                mat.SetVector("_SpriteUV", new Vector4(tr.x / tw, tr.y / th, tr.width / tw, tr.height / th));
            }

            Color outlineColor = hovered ? HoverOutlineColor : OutlineColor;
            mat.SetColor("_OutlineColor", outlineColor);
            mat.SetFloat("_Thickness", Thickness);
            mat.SetVector("_ButtonSize", new Vector4(buttonSize.x, buttonSize.y, 0f, 0f));
        }

        private void SyncOutlineRect()
        {
            RectTransform outlineRt = OutlineImage.rectTransform;
            Vector2 outlineSize = Target.sizeDelta + new Vector2(Thickness * 2f, Thickness * 2f);

            if (outlineRt.anchorMin != Target.anchorMin)
                outlineRt.anchorMin = Target.anchorMin;
            if (outlineRt.anchorMax != Target.anchorMax)
                outlineRt.anchorMax = Target.anchorMax;
            if (outlineRt.pivot != Target.pivot)
                outlineRt.pivot = Target.pivot;
            if (outlineRt.anchoredPosition != Target.anchoredPosition)
                outlineRt.anchoredPosition = Target.anchoredPosition;
            if (outlineRt.sizeDelta != outlineSize)
                outlineRt.sizeDelta = outlineSize;
            if (outlineRt.localRotation != Target.localRotation)
                outlineRt.localRotation = Target.localRotation;
            if (outlineRt.localScale != Target.localScale)
                outlineRt.localScale = Target.localScale;
        }

        private Material EnsureMaterial()
        {
            if (OutlineImage == null) return null;
            if (runtimeMaterial != null)
            {
                if (OutlineImage.material != runtimeMaterial)
                    OutlineImage.material = runtimeMaterial;
                return runtimeMaterial;
            }

            Material source = OutlineMaterial != null ? OutlineMaterial : OutlineImage.material;
            if (source == null) return null;
            runtimeMaterial = new Material(source);
            runtimeMaterial.name = source.name + " (Instance)";
            runtimeMaterial.hideFlags = HideFlags.HideAndDontSave;
            OutlineImage.material = runtimeMaterial;
            return runtimeMaterial;
        }
    }
}
