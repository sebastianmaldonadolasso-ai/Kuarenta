using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Miniatura de un equipo. De abajo hacia arriba: sólido de color, portrait del asiento A, thumbnail_frame.
    /// El color se edita aquí. Sprite, máscara y encuadre salen del asset Team.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class TeamThumbnailView : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Sólido de color detrás del portrait. Editable en el Inspector.")]
        private Color FillColor = new Color(0.18f, 0.14f, 0.12f, 1f);

        private Color lastAppliedFill;
        private bool hasAppliedFill;

        public Image FillImage;
        public CharacterPortraitMaskView Portrait;
        public Image FrameImage;
        public RectMask2D RectClip;

        [Tooltip("Máscara cuadrada si el Team no asigna Thumbnail Mask.")]
        public MaskDefinition SquareMask;

        [Tooltip("Recorta el portrait al cuadrado también en Scene.")]
        public Material PortraitClipMaterial;

        private TeamDefinition shownTeam;
        private Material clipInstance;

        private void OnEnable()
        {
            ApplyFill();
            ApplySquareClip();
            EnsureClipInstance();
            if (shownTeam != null)
                Show(shownTeam);
        }

        private void OnValidate()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += ApplyFillIfAlive;
#else
            ApplyFill();
#endif
        }

#if UNITY_EDITOR
        private void ApplyFillIfAlive()
        {
            UnityEditor.EditorApplication.delayCall -= ApplyFillIfAlive;
            if (this == null) return;
            ApplyFill();
        }
#endif

        private void LateUpdate()
        {
            PersistEditedFillImage();
            ApplyPortraitClip();
        }

        public Color SerializedFillColor
        {
            get { return FillColor; }
            set
            {
                FillColor = value;
                ApplyFill();
            }
        }

        public void Show(TeamDefinition team)
        {
            shownTeam = team;
            ApplySquareClip();
            EnsureClipInstance();
            if (Portrait == null) return;

            MaskDefinition mask = team != null
                ? team.ResolvedThumbnailMask(SquareMask)
                : SquareMask;
            TeamMemberPortrait portrait = team != null ? team.ResolvedThumbnailPortrait() : null;
            Sprite sprite = portrait != null ? portrait.Sprite : null;
            ArtFraming framing = portrait != null ? portrait.ResolvedFraming() : ArtFraming.Default;

            if (sprite == null)
            {
                Portrait.ClearExternalPortrait();
                if (Portrait.ArtImage != null)
                {
                    Portrait.ArtImage.sprite = null;
                    Portrait.ArtImage.enabled = false;
                }
                return;
            }

            Portrait.ApplyExternalPortrait(sprite, mask, framing, Portrait.CoverMask, true);
            ApplySquareMaskGraphic(mask);
            ApplyPortraitClip();
        }

        public void ApplyFill()
        {
            if (FillImage == null) return;
            FillImage.sprite = null;
            if (FillImage.color != FillColor)
                FillImage.color = FillColor;
            FillImage.enabled = true;
            FillImage.raycastTarget = false;
            FillImage.maskable = false;
            lastAppliedFill = FillColor;
            hasAppliedFill = true;
        }

        private void PersistEditedFillImage()
        {
            if (FillImage == null) return;
            if (!hasAppliedFill)
            {
                ApplyFill();
                return;
            }

            if (FillImage.color == FillColor)
            {
                lastAppliedFill = FillColor;
                return;
            }

            // FillColor cambió en el Inspector: pintar el sólido, sin tocar el valor guardado.
            if (FillImage.color == lastAppliedFill)
            {
                ApplyFill();
                return;
            }

            // El color se editó en el Image Fill. Guardarlo en FillColor para que el refresco no lo pise.
            FillColor = FillImage.color;
            lastAppliedFill = FillColor;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        private void ApplySquareClip()
        {
            if (RectClip == null && Portrait != null)
                RectClip = Portrait.GetComponent<RectMask2D>();
            if (RectClip != null)
                RectClip.enabled = true;
        }

        private void ApplySquareMaskGraphic(MaskDefinition mask)
        {
            if (Portrait == null || Portrait.MaskImage == null) return;

            Image maskImage = Portrait.MaskImage;
            Sprite sprite = mask != null ? mask.ResolvedMaskSprite : null;
            if (sprite != null && sprite.texture != null)
                maskImage.sprite = sprite;
            else
                maskImage.sprite = null;

            maskImage.type = Image.Type.Simple;
            maskImage.preserveAspect = false;
            maskImage.color = Color.white;
            maskImage.enabled = true;
            maskImage.maskable = false;
            maskImage.raycastTarget = false;

            if (Portrait.UiMask != null)
            {
                Portrait.UiMask.enabled = true;
                Portrait.UiMask.showMaskGraphic = false;
            }
        }

        private void ApplyPortraitClip()
        {
            if (PortraitClipMaterial == null || Portrait == null || Portrait.ArtImage == null)
                return;
            if (Portrait.MaskRoot == null) return;

            Image art = Portrait.ArtImage;
            EnsureClipInstance();
            if (clipInstance != null && art.material != clipInstance)
                art.material = clipInstance;

            PushClip(art.material);
            PushClip(art.materialForRendering);
        }

        private void EnsureClipInstance()
        {
            if (PortraitClipMaterial == null || clipInstance != null) return;
            clipInstance = new Material(PortraitClipMaterial);
            clipInstance.name = PortraitClipMaterial.name + " Thumbnail";
            clipInstance.hideFlags = HideFlags.HideAndDontSave;
        }

        private void OnDestroy()
        {
            if (clipInstance == null) return;
            if (Application.isPlaying)
                Destroy(clipInstance);
            else
                DestroyImmediate(clipInstance);
            clipInstance = null;
        }

        private void PushClip(Material material)
        {
            if (material == null || Portrait == null || Portrait.MaskRoot == null) return;
            Rect rect = Portrait.MaskRoot.rect;
            material.SetMatrix("_ClipWorldToLocal", Portrait.MaskRoot.worldToLocalMatrix);
            material.SetVector(
                "_ClipRectLocal",
                new Vector4(rect.xMin, rect.yMin, rect.xMax, rect.yMax));
            material.SetFloat("_ClipEnabled", Application.isPlaying ? 0f : 1f);
        }
    }
}
