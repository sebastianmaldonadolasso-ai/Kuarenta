using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Flow
{
    /// <summary>
    /// Foto de equipo. Member A y Member B son las dos ilustraciones.
    /// Sprite, máscara y encuadre salen del asset Team. Los RectTransform se editan en el Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class TeamPhotoMaskView : MonoBehaviour
    {
        public RectTransform MaskRoot;
        public Image MaskImage;
        public Mask UiMask;
        public RectMask2D RectClip;
        public MaskDefinition PhotoMask;

        [Tooltip("Material de Member A y Member B. Recorta el portrait al cuadrado de Team Photo Mask, también en Scene.")]
        public Material PortraitClipMaterial;

        [Tooltip("Art único anterior. La foto muestra Member A y Member B.")]
        public RectTransform ArtRect;
        public Image ArtImage;

        public bool CoverMask = true;

        private Material clipInstance;

        [Tooltip("Ilustración del miembro A, con máscara de portrait.")]
        public CharacterPortraitMaskViewRef MemberA;

        [Tooltip("Ilustración del miembro B, con máscara de portrait.")]
        public CharacterPortraitMaskViewRef MemberB;

        private void OnEnable()
        {
            ApplyMask();
            QueueSceneClip();
            Canvas.willRenderCanvases -= ApplyPortraitClip;
            Canvas.willRenderCanvases += ApplyPortraitClip;
        }

        private void OnValidate()
        {
            ApplyMask();
            QueueSceneClip();
        }

        private void LateUpdate()
        {
            ApplyPortraitClip();
        }

        private void OnDisable()
        {
            Canvas.willRenderCanvases -= ApplyPortraitClip;
#if UNITY_EDITOR
            EditorApplication.delayCall -= ApplySceneClipIfAlive;
#endif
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

        public void ApplyMask()
        {
            if (MaskRoot == null)
                MaskRoot = transform as RectTransform;
            if (MaskImage == null)
                MaskImage = GetComponent<Image>();
            if (UiMask == null)
                UiMask = GetComponent<Mask>();
            if (RectClip == null)
                RectClip = GetComponent<RectMask2D>();
            if (ArtRect == null)
            {
                Transform art = transform.Find("Team Portrait Art");
                if (art != null) ArtRect = art as RectTransform;
            }
            if (ArtImage == null && ArtRect != null)
                ArtImage = ArtRect.GetComponent<Image>();

            ApplyClipGraphic(PhotoMask);
            ApplyPortraitClip();
        }

        public void ShowTeam(TeamDefinition team)
        {
            MaskDefinition mask = team != null ? team.ResolvedPortraitMask(PhotoMask) : PhotoMask;
            ApplySharedMask(mask);
            ClearLegacyArt();
            ShowMember(MemberA, team, TeamSlot.A, false);
            ShowMember(MemberB, team, TeamSlot.B, false);
        }

        /// <summary>Foto de la pantalla VS. Lee Foto versus del Team, no la foto de SeleccionEquipo.</summary>
        public void ShowVersusTeam(TeamDefinition team)
        {
            MaskDefinition mask = team != null ? team.ResolvedPortraitMask(PhotoMask) : PhotoMask;
            ApplySharedMask(mask);
            ClearLegacyArt();
            ShowMember(MemberA, team, TeamSlot.A, true);
            ShowMember(MemberB, team, TeamSlot.B, true);
            ApplyVersusOrder(team);
        }

        /// <summary>
        /// Pone delante al integrante elegido en Foto versus. Solo intercambia el orden
        /// de Member A y Member B; no toca sprite, encuadre ni RectTransform.
        /// </summary>
        public void ApplyVersusOrder(TeamDefinition team)
        {
            if (MemberA == null || MemberA.View == null || MemberB == null || MemberB.View == null) return;
            Transform a = MemberA.View.transform;
            Transform b = MemberB.View.transform;
            if (a == b || a.parent == null || a.parent != b.parent) return;

            bool wantAInFront = team != null && team.VersusFrontMember == TeamVersusFrontMember.MemberA;
            int indexA = a.GetSiblingIndex();
            int indexB = b.GetSiblingIndex();
            bool aInFront = indexA > indexB;
            if (aInFront == wantAInFront) return;

            Transform back = aInFront ? b : a;
            Transform front = aInFront ? a : b;
            back.SetSiblingIndex(Mathf.Max(indexA, indexB));
            front.SetSiblingIndex(Mathf.Min(indexA, indexB));
        }

        public void ApplySharedMask(MaskDefinition mask)
        {
            ApplyMask();
            ApplyClipGraphic(mask != null ? mask : PhotoMask);
            ReleaseMemberMasks();
            ApplyPortraitClip();
        }

        private void QueueSceneClip()
        {
#if UNITY_EDITOR
            if (Application.isPlaying) return;
            EditorApplication.delayCall -= ApplySceneClipIfAlive;
            EditorApplication.delayCall += ApplySceneClipIfAlive;
#endif
        }

        private void ApplySceneClipIfAlive()
        {
#if UNITY_EDITOR
            EditorApplication.delayCall -= ApplySceneClipIfAlive;
#endif
            if (this == null) return;
            ApplySharedMask(PhotoMask);
        }

        private void ApplyClipGraphic(MaskDefinition mask)
        {
            if (MaskImage == null) return;

            Sprite sprite = mask != null ? mask.ResolvedMaskSprite : null;
            if (HasMaskTexture(sprite))
            {
                if (MaskImage.sprite != sprite)
                    MaskImage.sprite = sprite;
            }
            else if (!HasMaskTexture(MaskImage.sprite))
            {
                // Un sprite sin textura deja el stencil vacío y el arte se sale del marco.
                MaskImage.sprite = null;
            }

            MaskImage.type = Image.Type.Simple;
            MaskImage.preserveAspect = false;
            // En Scene el Mask no oculta su gráfico y el sprite blanco tapa photo_background.
            // En Play el stencil necesita el gráfico opaco, con showMaskGraphic apagado.
            MaskImage.color = Application.isPlaying ? Color.white : new Color(1f, 1f, 1f, 0f);
            MaskImage.enabled = true;
            MaskImage.maskable = true;
            if (MaskImage.canvasRenderer != null)
                MaskImage.canvasRenderer.cullTransparentMesh = false;

            if (UiMask != null)
            {
                UiMask.enabled = Application.isPlaying;
                UiMask.showMaskGraphic = false;
            }

            if (RectClip == null)
                RectClip = GetComponent<RectMask2D>();
            if (RectClip != null)
                RectClip.enabled = true;
        }

        private void ShowMember(CharacterPortraitMaskViewRef member, TeamDefinition team, TeamSlot slot, bool versus)
        {
            if (member == null || member.View == null) return;
            if (!member.View.gameObject.activeSelf)
                member.View.gameObject.SetActive(true);

            if (versus)
            {
                ShowVersusMember(member, team, slot);
                return;
            }

            TeamMemberPortrait portrait = team != null ? team.GetMemberPortrait(slot) : null;
            if (portrait != null && portrait.Sprite != null)
            {
                member.View.ApplyExternalPortrait(
                    portrait.Sprite,
                    null,
                    portrait.ResolvedFraming(),
                    member.View.CoverMask,
                    false);
                ReleaseMemberMask(member.View);
                return;
            }

            ShowCharacterFallback(member, team, slot);
        }

        private void ShowVersusMember(CharacterPortraitMaskViewRef member, TeamDefinition team, TeamSlot slot)
        {
            TeamVersusPortrait portrait = team != null ? team.GetVersusMemberPortrait(slot) : null;
            if (portrait != null && portrait.Sprite != null)
            {
                member.View.ApplyExternalPortrait(
                    portrait.Sprite,
                    null,
                    portrait.ResolvedFraming(),
                    member.View.CoverMask,
                    false);
                ReleaseMemberMask(member.View);
                return;
            }

            // Sin Foto versus, se muestra el portrait del personaje y se deja el Art como está en el Inspector.
            CharacterDefinition character = null;
            if (team != null)
                character = slot == TeamSlot.B ? team.SeatB : team.SeatA;
            Sprite art = character != null
                ? CharacterArtResolve.ResolveSprite(character, CharacterArtSituation.Portrait, false, 0)
                : null;
            if (art != null)
            {
                member.View.ApplyExternalPortraitKeepingLayout(art);
                ReleaseMemberMask(member.View);
                return;
            }

            ShowCharacterFallback(member, team, slot);
        }

        private void ShowCharacterFallback(CharacterPortraitMaskViewRef member, TeamDefinition team, TeamSlot slot)
        {
            member.View.ClearExternalPortrait();
            CharacterDefinition character = null;
            if (team != null)
                character = slot == TeamSlot.B ? team.SeatB : team.SeatA;
            member.Show(character);
            ReleaseMemberMask(member.View);
        }

        private void ApplyPortraitClip()
        {
            if (PortraitClipMaterial == null || MaskRoot == null) return;

            ApplyPortraitClipTo(MemberA);
            ApplyPortraitClipTo(MemberB);
        }

        private void ApplyPortraitClipTo(CharacterPortraitMaskViewRef member)
        {
            if (member == null || member.View == null || member.View.ArtImage == null) return;

            Image art = member.View.ArtImage;
            EnsureClipInstance();
            Material clip = clipInstance != null ? clipInstance : PortraitClipMaterial;
            if (art.material != clip)
                art.material = clip;

            PushClip(art.material);
            PushClip(art.materialForRendering);
        }

        private void EnsureClipInstance()
        {
            if (PortraitClipMaterial == null || clipInstance != null) return;
            clipInstance = new Material(PortraitClipMaterial);
            clipInstance.name = PortraitClipMaterial.name + " TeamPhoto";
            clipInstance.hideFlags = HideFlags.HideAndDontSave;
        }

        private void PushClip(Material material)
        {
            if (material == null || MaskRoot == null) return;
            Rect rect = MaskRoot.rect;
            material.SetMatrix("_ClipWorldToLocal", MaskRoot.worldToLocalMatrix);
            material.SetVector(
                "_ClipRectLocal",
                new Vector4(rect.xMin, rect.yMin, rect.xMax, rect.yMax));
            // En Play el recorte del shader usa un espacio que no coincide con la máscara
            // y descarta a Dante y al perro. El stencil de Mask recorta en Game view.
            material.SetFloat("_ClipEnabled", Application.isPlaying ? 0f : 1f);
        }

        private void ReleaseMemberMasks()
        {
            if (MemberA != null)
                ReleaseMemberMask(MemberA.View);
            if (MemberB != null)
                ReleaseMemberMask(MemberB.View);
        }

        private static void ReleaseMemberMask(Malandro.Presentation.CharacterPortraitMaskView view)
        {
            if (view == null) return;
            if (view.UiMask != null)
                view.UiMask.enabled = false;
            if (view.MaskImage != null)
                view.MaskImage.enabled = false;
            if (view.ArtImage != null)
                view.ArtImage.maskable = true;
        }

        private static bool HasMaskTexture(Sprite sprite)
        {
            return sprite != null && sprite.texture != null;
        }

        private void ClearLegacyArt()
        {
            if (ArtImage == null) return;
            ArtImage.sprite = null;
            ArtImage.enabled = false;
        }
    }

    /// <summary>Puente serializable al portrait de personaje.</summary>
    [System.Serializable]
    public sealed class CharacterPortraitMaskViewRef
    {
        public Malandro.Presentation.CharacterPortraitMaskView View;

        public void Show(CharacterDefinition character)
        {
            if (View == null) return;
            View.ClearExternalPortrait();
            View.PreviewCharacter = character;
            View.Apply(character, false);
        }
    }
}
