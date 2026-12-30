using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Flow
{
    /// <summary>
    /// Escena character_vis. El personaje se elige en el Inspector.
    /// Cada preview usa la máscara y el encuadre de esa pantalla.
    /// No escribe los textos de las etiquetas. No usa las máscaras de selección de equipo.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class CharacterVisScreen : MonoBehaviour
    {
        [Tooltip("Personaje que muestran todos los previews.")]
        public CharacterDefinition Character;

        public CharacterPortraitMaskView MatchAllyPreview;
        public CharacterPortraitMaskView MatchRivalPreview;
        public CharacterPortraitMaskView CaidaPreview;
        public CharacterPortraitMaskView SuperCaidaPreview;
        public RectTransform RewardMask;
        public Image RewardArt;
        public Material RewardClipMaterial;
        public RectTransform ShopMask;
        public Image ShopArt;
        public Image ShopMaskImage;
        public MaskDefinition PortraitMask;
        public MaskDefinition BannerMask;
        public MaskDefinition ShopMaskDef;

#if UNITY_EDITOR
        private CharacterDefinition appliedCharacter;
        private bool appliedHold;
        private bool appliedOnce;
        private int appliedFramingStamp;
#endif

        private Material rewardClipInstance;
        private bool rewardClipHooked;

        private void OnEnable()
        {
            HookRewardClip();
            Apply();
        }

#if UNITY_EDITOR
        private void Update()
        {
            if (Application.isPlaying) return;
            if (CharacterPortraitMaskView.IsFramingApplySuspended) return;
            if (appliedOnce
                && appliedCharacter == Character
                && appliedHold == HoldPreviewActive(Character)
                && appliedFramingStamp == FramingStamp(Character))
                return;
            Apply();
        }
#endif

        private void OnValidate()
        {
#if UNITY_EDITOR
            EditorApplication.delayCall -= ApplyIfAlive;
            EditorApplication.delayCall += ApplyIfAlive;
#else
            Apply();
#endif
        }

        private void OnDisable()
        {
            UnhookRewardClip();
            ReleaseRewardClip();
#if UNITY_EDITOR
            EditorApplication.delayCall -= ApplyIfAlive;
#endif
        }

#if UNITY_EDITOR
        private void ApplyIfAlive()
        {
            EditorApplication.delayCall -= ApplyIfAlive;
            if (this == null) return;
            Apply();
        }
#endif

        public void Apply()
        {
            if (CharacterPortraitMaskView.IsFramingApplySuspended && !Application.isPlaying)
                return;

            ApplyMask(MatchAllyPreview, CharacterArtSituation.Portrait, PortraitMask, true);
            ApplyMask(MatchRivalPreview, CharacterArtSituation.PortraitRival, PortraitMask, true);
            ApplyMask(CaidaPreview, CharacterArtSituation.Caida, BannerMask, false);
            ApplyMask(SuperCaidaPreview, CharacterArtSituation.SuperCaida, BannerMask, false);
            ApplyReward();
            ApplyShop();

#if UNITY_EDITOR
            appliedCharacter = Character;
            appliedHold = HoldPreviewActive(Character);
            appliedFramingStamp = FramingStamp(Character);
            appliedOnce = true;
#endif
        }

        public static void EditorRefreshAll()
        {
            if (Application.isPlaying) return;
            CharacterVisScreen[] screens = FindObjectsByType<CharacterVisScreen>(FindObjectsInactive.Include);
            for (int i = 0; i < screens.Length; i++)
            {
                if (screens[i] != null)
                    screens[i].Apply();
            }
        }

        private void ApplyMask(
            CharacterPortraitMaskView view,
            CharacterArtSituation situation,
            MaskDefinition mask,
            bool hold)
        {
            if (view == null) return;
            view.PreviewCharacter = Character;
            view.PreviewSituation = situation;
            bool holdActive = hold && HoldPreviewActive(Character);
            view.Apply(Character, holdActive, situation, 0, mask);
        }

        private void ApplyReward()
        {
            if (RewardArt == null) return;
            Sprite art = null;
            if (Character != null)
            {
                art = Character.ResolveArt(CharacterArtSituation.PortraitRival, false);
                if (art == null)
                    art = Character.ResolveArt(CharacterArtSituation.Portrait, false);
            }

            RewardArt.sprite = art;
            RewardArt.enabled = art != null;
            RewardArt.preserveAspect = true;
            ApplyRewardMaskPresentation();
            if (art != null && Character != null)
                ApplyRewardFraming();
            ApplyRewardSceneClip();
        }

        private void ApplyRewardMaskPresentation()
        {
            if (RewardMask == null) return;
            Image maskImage = RewardMask.GetComponent<Image>();
            if (maskImage != null)
            {
                maskImage.type = Image.Type.Simple;
                maskImage.preserveAspect = false;
                maskImage.enabled = true;
                maskImage.maskable = true;
                Color color = Application.isPlaying ? Color.white : new Color(1f, 1f, 1f, 0f);
                if (maskImage.color != color)
                    maskImage.color = color;
                if (maskImage.canvasRenderer != null)
                    maskImage.canvasRenderer.cullTransparentMesh = false;
            }

            Mask uiMask = RewardMask.GetComponent<Mask>();
            if (uiMask != null)
            {
                uiMask.enabled = Application.isPlaying;
                uiMask.showMaskGraphic = false;
                MaskUtilities.NotifyStencilStateChanged(uiMask);
            }
        }

        private void ApplyRewardFraming()
        {
            if (RewardArt == null || Character == null) return;
            CharacterRewardFraming framing = Character.RewardFraming;
            if (framing == null) return;

            ArtFraming resolved = framing.ToFraming();
            RectTransform art = RewardArt.rectTransform;
            Sprite sprite = RewardArt.sprite;
            if (art == null || sprite == null) return;

            Rect maskRect = RewardMask != null ? RewardMask.rect : new Rect(0f, 0f, 1009.39f, 1472.70f);
            float maskW = Mathf.Max(1f, Mathf.Abs(maskRect.width));
            float maskH = Mathf.Max(1f, Mathf.Abs(maskRect.height));

            float sizeW, sizeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                maskW, maskH,
                sprite.rect.width, sprite.rect.height,
                resolved, true,
                out sizeW, out sizeH, out posX, out posY, out sx, out sy, out rot);

            art.anchorMin = new Vector2(0.5f, 0.5f);
            art.anchorMax = new Vector2(0.5f, 0.5f);
            art.pivot = new Vector2(0.5f, 0.5f);
            art.sizeDelta = new Vector2(sizeW, sizeH);
            art.anchoredPosition = new Vector2(posX, posY);
            art.localScale = new Vector3(sx, sy, 1f);
            art.localRotation = Quaternion.Euler(0f, 0f, rot);
            RewardArt.preserveAspect = false;
        }

        private void HookRewardClip()
        {
            if (rewardClipHooked) return;
            Canvas.willRenderCanvases += ApplyRewardSceneClip;
            rewardClipHooked = true;
        }

        private void UnhookRewardClip()
        {
            if (!rewardClipHooked) return;
            Canvas.willRenderCanvases -= ApplyRewardSceneClip;
            rewardClipHooked = false;
        }

        private void ApplyRewardSceneClip()
        {
            if (RewardArt == null || RewardMask == null) return;

            if (Application.isPlaying || RewardClipMaterial == null)
            {
                ReleaseRewardClip();
                return;
            }

            EnsureRewardClipInstance();
            if (rewardClipInstance == null) return;
            if (RewardArt.material != rewardClipInstance)
                RewardArt.material = rewardClipInstance;

            Image maskImage = RewardMask.GetComponent<Image>();
            Texture maskTexture = maskImage != null && maskImage.sprite != null
                ? maskImage.sprite.texture
                : null;
            PushRewardClip(RewardArt.material, maskTexture);
            PushRewardClip(RewardArt.materialForRendering, maskTexture);
        }

        private void EnsureRewardClipInstance()
        {
            if (RewardClipMaterial == null || rewardClipInstance != null) return;
            rewardClipInstance = new Material(RewardClipMaterial);
            rewardClipInstance.name = RewardClipMaterial.name + " CharacterVis";
            rewardClipInstance.hideFlags = HideFlags.HideAndDontSave;
        }

        private void PushRewardClip(Material material, Texture maskTexture)
        {
            if (material == null || RewardMask == null) return;
            Rect rect = RewardMask.rect;
            material.SetMatrix("_ClipWorldToLocal", RewardMask.worldToLocalMatrix);
            material.SetVector(
                "_ClipRectLocal",
                new Vector4(rect.xMin, rect.yMin, rect.xMax, rect.yMax));
            if (maskTexture != null)
                material.SetTexture("_MaskTex", maskTexture);
            material.SetFloat("_ClipEnabled", 1f);
        }

        private void ReleaseRewardClip()
        {
            if (RewardArt != null && rewardClipInstance != null && RewardArt.material == rewardClipInstance)
                RewardArt.material = null;

            if (rewardClipInstance == null) return;
            if (Application.isPlaying)
                Destroy(rewardClipInstance);
            else
                DestroyImmediate(rewardClipInstance);
            rewardClipInstance = null;
        }

        private void ApplyShop()
        {
            if (ShopArt == null) return;
            Sprite art = null;
            if (Character != null)
            {
                art = Character.ResolveArt(CharacterArtSituation.Portrait, false);
                if (art == null)
                    art = Character.MasterArt != null ? Character.MasterArt : Character.Portrait;
            }

            ShopArt.sprite = art;
            ShopArt.enabled = art != null;
            ShopArt.preserveAspect = false;
            ApplyShopMask();
            if (art == null || Character == null) return;

            CharacterShopFraming framing = Character.ShopFraming;
            if (framing == null) return;
            ArtFraming resolved = framing.ToFraming();

            RectTransform artRect = ShopArt.rectTransform;
            Rect maskRect = ShopMask != null ? ShopMask.rect : new Rect(0f, 0f, 900f, 1400f);
            float maskW = Mathf.Max(1f, Mathf.Abs(maskRect.width));
            float maskH = Mathf.Max(1f, Mathf.Abs(maskRect.height));

            float sizeW, sizeH, posX, posY, sx, sy, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                maskW, maskH,
                art.rect.width, art.rect.height,
                resolved, true,
                out sizeW, out sizeH, out posX, out posY, out sx, out sy, out rot);

            artRect.anchorMin = new Vector2(0.5f, 0.5f);
            artRect.anchorMax = new Vector2(0.5f, 0.5f);
            artRect.pivot = new Vector2(0.5f, 0.5f);
            artRect.sizeDelta = new Vector2(sizeW, sizeH);
            artRect.anchoredPosition = new Vector2(posX, posY);
            artRect.localScale = new Vector3(sx, sy, 1f);
            artRect.localRotation = Quaternion.Euler(0f, 0f, rot);
        }

        private void ApplyShopMask()
        {
            if (ShopMaskImage == null || ShopMaskDef == null) return;
            if (ShopMaskImage.sprite == null)
            {
                Sprite sprite = ShopMaskDef.ResolvedMaskSprite;
                if (sprite != null)
                    ShopMaskImage.sprite = sprite;
            }
            ShopMaskImage.type = Image.Type.Simple;
            ShopMaskImage.preserveAspect = false;
            ShopMaskImage.enabled = true;
        }

        private static bool HoldPreviewActive(CharacterDefinition character)
        {
#if UNITY_EDITOR
            if (character == null) return false;
            string path = AssetDatabase.GetAssetPath(character);
            if (string.IsNullOrEmpty(path)) return false;
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) return false;
            bool toggled = SessionState.GetBool("Malandro.HoldArtPreview." + guid, false);
            return CharacterArtMath.UseHoldArtForEditorPreview(toggled, Application.isPlaying);
#else
            return false;
#endif
        }

        private static int FramingStamp(CharacterDefinition character)
        {
            if (character == null) return 0;
            unchecked
            {
                int stamp = 17;
                stamp = stamp * 31 + StampFraming(character.RewardFraming != null ? character.RewardFraming.ToFraming() : ArtFraming.Default);
                stamp = stamp * 31 + StampFraming(character.ShopFraming != null ? character.ShopFraming.ToFraming() : ArtFraming.Default);
                if (character.MaskFramings != null)
                {
                    for (int i = 0; i < character.MaskFramings.Length; i++)
                    {
                        CharacterMaskFraming entry = character.MaskFramings[i];
                        if (entry == null) continue;
                        stamp = stamp * 31 + (int)entry.Situation;
                        stamp = stamp * 31 + StampFraming(entry.ToFraming());
                    }
                }
                return stamp;
            }
        }

        private static int StampFraming(ArtFraming framing)
        {
            unchecked
            {
                int stamp = framing.OffsetX.GetHashCode();
                stamp = stamp * 31 + framing.OffsetY.GetHashCode();
                stamp = stamp * 31 + framing.Zoom.GetHashCode();
                stamp = stamp * 31 + framing.RotationDegrees.GetHashCode();
                stamp = stamp * 31 + (framing.FlipX ? 1 : 0);
                stamp = stamp * 31 + (framing.FlipY ? 2 : 0);
                return stamp;
            }
        }
    }
}
