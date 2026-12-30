using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Una opción del popup de inicio. Icono, nombre, descripción y tipo viven en la escena.
    /// El código pinta el ítem ofrecido y no mueve el layout.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class MapStartOfferOption : MonoBehaviour
    {
        public Button Button;
        public RectTransform MaskRoot;
        public Image MaskImage;
        public Mask UiMask;
        public Image TierBaseImage;
        public RectTransform ArtRect;
        public Image ArtImage;
        public MaskDefinition DefaultMask;
        public Text Description;
        public LocalizedUiText DescriptionCopy;
        [Tooltip("Nombre del ítem ofrecido. El texto y las traducciones se editan en el Inspector.")]
        public Text Name;
        public LocalizedUiText NameCopy;
        public GameObject KindItem;
        public GameObject KindPassive;
        [Tooltip("Kind de una oferta de sucres. El texto y las traducciones se editan en el Inspector.")]
        public GameObject KindDinero;
        [Tooltip("Color del Kind cuando la opción es un ítem. Mismos valores que Store1.")]
        public Color ColorKindItem = new Color(0.55f, 0.82f, 1f, 1f);
        [Tooltip("Color del Kind cuando la opción es un amuleto. Mismos valores que Store1.")]
        public Color ColorKindAmuleto = new Color(1f, 0.58f, 0.78f, 1f);
        [Tooltip("Color del Kind cuando la opción es una oferta de sucres.")]
        public Color ColorKindDinero = new Color(1f, 0.92f, 0.2f, 1f);
        public bool CoverMask = true;

        private void OnEnable()
        {
            ShowKindColor();
        }

        private void OnValidate()
        {
            ShowKindColor();
        }

        private void Update()
        {
            ShowKindColor();
        }

        [System.NonSerialized] public ItemDefinition Item;
        [System.NonSerialized] public int SucreAmount;

        /// <summary>Pinta solo el ícono. No toca descripción ni textos de la escena.</summary>
        public void ShowIcon(ItemDefinition item)
        {
            Item = item;
            ApplyIcon(item);
        }

        public void Show(ItemDefinition item)
        {
            Show(item, 0);
        }

        public void Show(ItemDefinition item, int sucreAmount)
        {
            Item = item;
            SucreAmount = sucreAmount;
            if (Button == null)
                Button = GetComponent<Button>();
            ApplyIcon(item);
            ApplyName(item);
            ApplyDescription(item);
            bool sucre = SucreOffer.IsSucre(item);
            bool passive = item != null && item.PassiveAmulet;
            EnsureKindDinero();
            if (KindItem != null)
                KindItem.SetActive(!sucre && !passive && item != null);
            if (KindPassive != null)
                KindPassive.SetActive(!sucre && passive);
            if (KindDinero != null)
                KindDinero.SetActive(sucre);
            ShowKindColor();
            gameObject.SetActive(item != null);
        }

        /// <summary>
        /// Pinta el Kind con los colores del Inspector. No toca el texto ni el layout.
        /// </summary>
        public void ShowKindColor()
        {
            EnsureKindDinero();
            ApplyKindColor(KindItem, ColorKindItem);
            ApplyKindColor(KindPassive, ColorKindAmuleto);
            ApplyKindColor(KindDinero, ColorKindDinero);
        }

        private void EnsureKindDinero()
        {
            if (KindDinero != null) return;
            Transform found = transform.Find("Kind Dinero");
            if (found != null)
                KindDinero = found.gameObject;
        }

        private static void ApplyKindColor(GameObject kind, Color color)
        {
            if (kind == null) return;
            Text label = kind.GetComponent<Text>();
            if (label != null && label.color != color)
                label.color = color;
        }

        /// <summary>
        /// En Play pinta el nombre del ítem ofrecido. En edición no pisa el texto del Inspector.
        /// </summary>
        private void ApplyName(ItemDefinition item)
        {
            if (!Application.isPlaying) return;
            EnsureName();
            if (item == null) return;

            string next = item.ResolvedDisplayName;
            if (NameCopy != null)
            {
                if (NameCopy.Copy == null)
                    NameCopy.Copy = new LocalizedText4();
                NameCopy.Copy.English = next;
                NameCopy.Copy.French = next;
                NameCopy.Copy.Spanish = next;
                NameCopy.Copy.Portuguese = next;
                NameCopy.Apply();
                return;
            }

            if (Name != null && Name.text != next)
                Name.text = next;
        }

        private void EnsureName()
        {
            if (Name == null)
            {
                Transform found = transform.Find("Name");
                if (found != null)
                    Name = found.GetComponent<Text>();
            }
            if (NameCopy == null && Name != null)
                NameCopy = Name.GetComponent<LocalizedUiText>();
        }

        private void ApplyDescription(ItemDefinition item)
        {
            if (DescriptionCopy == null && Description != null)
                DescriptionCopy = Description.GetComponent<LocalizedUiText>();
            if (item == null) return;
            if (SucreOffer.IsSucre(item))
            {
                ApplySucreDescription();
                return;
            }
            if (item.CodexDescription == null) return;

            string en = item.CodexDescription.GetText(LocaleCodes.English);
            string fr = item.CodexDescription.GetText(LocaleCodes.French);
            string es = item.CodexDescription.GetText(LocaleCodes.Spanish);
            string pt = item.CodexDescription.GetText(LocaleCodes.Portuguese);
            if (DescriptionCopy != null)
            {
                if (DescriptionCopy.Copy == null)
                    DescriptionCopy.Copy = new LocalizedText4();
                DescriptionCopy.Copy.English = en;
                DescriptionCopy.Copy.French = fr;
                DescriptionCopy.Copy.Spanish = es;
                DescriptionCopy.Copy.Portuguese = pt;
                DescriptionCopy.Apply();
                return;
            }

            if (Description != null)
                Description.text = item.CodexDescription.ResolveSpanishOrAny();
        }

        private void ApplySucreDescription()
        {
            string next = SucreOffer.AmountText(SucreAmount);
            if (DescriptionCopy == null && Description != null)
                DescriptionCopy = Description.GetComponent<LocalizedUiText>();
            if (DescriptionCopy != null)
            {
                if (DescriptionCopy.Copy == null)
                    DescriptionCopy.Copy = new LocalizedText4();
                DescriptionCopy.Copy.English = next;
                DescriptionCopy.Copy.French = next;
                DescriptionCopy.Copy.Spanish = next;
                DescriptionCopy.Copy.Portuguese = next;
                DescriptionCopy.Apply();
                return;
            }

            if (Description != null)
                Description.text = next;
        }

        private void ApplyIcon(ItemDefinition item)
        {
            Sprite art = item != null ? item.ResolveArt(ItemArtSituation.Icon) : null;
            ItemMaskFraming framing = item != null
                ? ItemArtResolve.FindScreenFraming(item, ItemArtSituation.MapReward)
                : null;
            MaskDefinition maskDef = framing != null && framing.Mask != null
                ? framing.Mask
                : DefaultMask;

            float framingSide = ItemMath.DefaultSquareMaskSize;
            if (MaskRoot != null)
                MaskRoot.gameObject.SetActive(true);

            if (MaskImage != null)
            {
                Sprite maskSprite = maskDef != null ? maskDef.ResolvedMaskSprite : null;
                if (maskSprite != null)
                    MaskImage.sprite = maskSprite;
                MaskImage.enabled = true;
                MaskImage.color = Color.white;
                MaskImage.raycastTarget = false;
            }

            if (UiMask != null)
            {
                UiMask.enabled = true;
                UiMask.showMaskGraphic = false;
            }

            if (TierBaseImage != null)
            {
                Sprite tier = item != null ? ItemTierBaseResolve.Resolve(item.Tier) : null;
                TierBaseImage.sprite = tier;
                TierBaseImage.enabled = tier != null;
                TierBaseImage.color = Color.white;
                TierBaseImage.raycastTarget = false;
                TierBaseImage.preserveAspect = true;
            }

            if (ArtImage == null || ArtRect == null) return;
            ArtImage.preserveAspect = true;
            ArtImage.raycastTarget = false;
            if (art == null)
            {
                ArtImage.sprite = null;
                ArtImage.enabled = false;
                return;
            }

            ArtImage.enabled = true;
            ArtImage.sprite = art;

            float side = MaskRoot != null
                ? ItemMath.SquareMaskSizeFromSizeDelta(MaskRoot.sizeDelta.x, MaskRoot.sizeDelta.y)
                : framingSide;
            if (side < ItemMath.MinSquareMaskSize)
                side = framingSide;

            ArtFraming artFraming = framing != null ? framing.ToFraming() : ArtFraming.Default;
            float artW = Mathf.Max(1f, art.rect.width);
            float artH = Mathf.Max(1f, art.rect.height);
            float sizeW, sizeH, posX, posY, scaleX, scaleY, rot;
            CharacterArtMath.ComputeMaskedArtLayout(
                side, side, artW, artH, artFraming, CoverMask,
                out sizeW, out sizeH, out posX, out posY, out scaleX, out scaleY, out rot);

            ArtRect.anchorMin = ArtRect.anchorMax = new Vector2(0.5f, 0.5f);
            ArtRect.pivot = new Vector2(0.5f, 0.5f);
            ArtRect.sizeDelta = new Vector2(Mathf.Max(1f, sizeW), Mathf.Max(1f, sizeH));
            ArtRect.anchoredPosition = new Vector2(posX, posY);
            ArtRect.localScale = new Vector3(scaleX, scaleY, 1f);
            ArtRect.localRotation = Quaternion.Euler(0f, 0f, rot);
        }
    }
}
