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
        public CharacterPortraitMaskView MatchPartnerPreview;
        public CharacterPortraitMaskView SuperCaidaPreview;
        public RectTransform RewardMask;
        public Image RewardArt;
        public Material RewardClipMaterial;
        public MaskDefinition PortraitMask;
        public MaskDefinition BannerMask;

#if UNITY_EDITOR
        private CharacterDefinition appliedCharacter;
        private CharacterDefinition appliedPartner;
        private bool appliedHold;
        private bool appliedOnce;
        private int appliedFramingStamp;
#endif

        private Material rewardClipInstance;
        private bool rewardClipHooked;

        private void OnEnable()
        {
            HookRewardClip();
#if UNITY_EDITOR
            CharacterPortraitMaskView.EditorSkipRefresh = SkipForeignSelectedPreview;
#endif
            Apply();
        }

#if UNITY_EDITOR
        private void Update()
        {
            if (Application.isPlaying) return;
            if (CharacterPortraitMaskView.IsFramingApplySuspended) return;
            CharacterDefinition partner;
            bool partnerSeatB;
            FindPartner(Character, out partner, out partnerSeatB);
            if (appliedOnce
                && appliedCharacter == Character
                && appliedPartner == partner
                && appliedHold == HoldPreviewActive(Character)
                && appliedFramingStamp == FramingStamp(Character, partner)
                && !SelectedPreviewsDrifted())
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
            if (CharacterPortraitMaskView.EditorSkipRefresh == SkipForeignSelectedPreview)
                CharacterPortraitMaskView.EditorSkipRefresh = null;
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
            ApplyPartner();
            ApplyMask(SuperCaidaPreview, CharacterArtSituation.SuperCaida, BannerMask, false);
            ApplyReward();

#if UNITY_EDITOR
            CharacterDefinition partner;
            bool partnerSeatB;
            FindPartner(Character, out partner, out partnerSeatB);
            appliedCharacter = Character;
            appliedPartner = partner;
            appliedHold = HoldPreviewActive(Character);
            appliedFramingStamp = FramingStamp(Character, partner);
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

        /// <summary>
        /// True si esta vista es un preview del personaje seleccionado y la ficha
        /// que se está pintando no es esa. El marco del compañero queda fuera.
        /// </summary>
        public static bool ForeignToSelectedPreview(
            CharacterPortraitMaskView view,
            CharacterDefinition character)
        {
            if (view == null) return false;
            CharacterVisScreen[] screens = FindObjectsByType<CharacterVisScreen>(FindObjectsInactive.Include);
            for (int i = 0; i < screens.Length; i++)
            {
                CharacterVisScreen screen = screens[i];
                if (screen == null || !screen.IsSelectedCharacterPreview(view)) continue;
                if (screen.Character != character) return true;
            }
            return false;
        }

        private static bool SkipForeignSelectedPreview(
            CharacterPortraitMaskView view,
            CharacterDefinition character)
        {
            return ForeignToSelectedPreview(view, character);
        }

        private bool IsSelectedCharacterPreview(CharacterPortraitMaskView view)
        {
            if (view == null) return false;
            return view == MatchAllyPreview
                || view == MatchRivalPreview
                || view == SuperCaidaPreview;
        }

        private bool SelectedPreviewsDrifted()
        {
            if (PreviewDrifted(MatchAllyPreview)) return true;
            if (PreviewDrifted(MatchRivalPreview)) return true;
            if (PreviewDrifted(SuperCaidaPreview)) return true;
            if (RewardArt == null || Character == null) return false;

            Sprite art = Character.ResolveArt(CharacterArtSituation.PortraitRival, false);
            if (art == null)
                art = Character.ResolveArt(CharacterArtSituation.Portrait, false);
            return RewardArt.sprite != art;
        }

        private bool PreviewDrifted(CharacterPortraitMaskView view)
        {
            if (view == null) return false;
            if (view.PreviewCharacter != Character) return true;
            CharacterDefinition applied = view.LastAppliedCharacter;
            return applied != null && applied != Character;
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

        /// <summary>
        /// El compañero sale del equipo de la ficha. Asiento A usa el marco RivalA;
        /// asiento B usa el marco RivalB. El encuadre es el PortraitRival guardado.
        /// </summary>
        private void ApplyPartner()
        {
            if (MatchPartnerPreview == null) return;

            CharacterDefinition partner;
            bool partnerSeatB;
            FindPartner(Character, out partner, out partnerSeatB);
            ApplyPartnerMaskLayout(partnerSeatB);

            MatchPartnerPreview.PreviewCharacter = partner;
            MatchPartnerPreview.PreviewSituation = CharacterArtSituation.PortraitRival;
            MatchPartnerPreview.Apply(
                partner,
                HoldPreviewActive(partner),
                CharacterArtSituation.PortraitRival,
                0,
                PortraitMask);
        }

        private void ApplyPartnerMaskLayout(bool partnerSeatB)
        {
            RectTransform mask = MatchPartnerPreview.transform as RectTransform;
            if (mask == null) return;

            if (partnerSeatB)
            {
                mask.anchoredPosition = new Vector2(4.8002f, 7.1626f);
                mask.sizeDelta = new Vector2(-40.3998f, -74.3252f);
            }
            else
            {
                mask.anchoredPosition = new Vector2(5.029785f, 6.1452026f);
                mask.sizeDelta = new Vector2(-39.9408f, -72.29f);
            }
        }

        private static void FindPartner(
            CharacterDefinition character,
            out CharacterDefinition partner,
            out bool partnerSeatB)
        {
            partner = null;
            partnerSeatB = false;
            if (character == null) return;

            TeamDefinition[] teams = LoadTeams();
            if (teams == null) return;
            for (int i = 0; i < teams.Length; i++)
            {
                TeamDefinition team = teams[i];
                if (team == null) continue;
                if (team.SeatA == character && team.SeatB != null && team.SeatB != character)
                {
                    partner = team.SeatB;
                    partnerSeatB = true;
                    return;
                }
                if (team.SeatB == character && team.SeatA != null && team.SeatA != character)
                {
                    partner = team.SeatA;
                    partnerSeatB = false;
                    return;
                }
            }
        }

        private static TeamDefinition[] LoadTeams()
        {
#if UNITY_EDITOR
            string[] guids = AssetDatabase.FindAssets("t:TeamDefinition", new[] { "Assets/Teams" });
            if (guids != null && guids.Length > 0)
            {
                System.Array.Sort(guids, System.StringComparer.Ordinal);
                var teams = new TeamDefinition[guids.Length];
                int count = 0;
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    TeamDefinition team = AssetDatabase.LoadAssetAtPath<TeamDefinition>(path);
                    if (team == null) continue;
                    teams[count] = team;
                    count++;
                }
                if (count == teams.Length) return teams;
                var trimmed = new TeamDefinition[count];
                for (int i = 0; i < count; i++) trimmed[i] = teams[i];
                return trimmed;
            }
#endif
            ContentRoster roster = Resources.Load<ContentRoster>("Malandro/ContentRoster");
            return roster != null ? roster.Teams : null;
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

        private static int FramingStamp(CharacterDefinition character, CharacterDefinition partner)
        {
            unchecked
            {
                int stamp = StampOne(character);
                stamp = stamp * 31 + StampOne(partner);
                return stamp;
            }
        }

        private static int StampOne(CharacterDefinition character)
        {
            if (character == null) return 0;
            unchecked
            {
                int stamp = 17;
                stamp = stamp * 31 + StampFraming(character.RewardFraming != null ? character.RewardFraming.ToFraming() : ArtFraming.Default);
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
