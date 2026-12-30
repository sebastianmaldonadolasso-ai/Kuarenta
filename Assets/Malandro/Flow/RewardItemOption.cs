using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Una opción del popup de reward. El cuadrado, el ícono, el rombo y los textos viven en la escena.
    /// El código pinta el ítem y el color del cuadrado. No mueve el layout ni pisa el texto fijo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RewardItemOption : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public RewardScreen Screen;
        public Image Square;
        public Image Icon;
        public Image Diamond;
        public Text NameText;
        public Text EffectText;
        public Sprite GrayDiamond;
        public Sprite BlueDiamond;
        public Sprite PurpleDiamond;
        public Sprite GoldDiamond;
        public Color RestColor = Color.black;
        public Color HoverColor = new Color(0.35f, 0.35f, 0.35f, 1f);
        public Color ChosenColor = Color.white;
        [Tooltip("Posición del ícono antes del framing Reward. El framing se suma a este reposo.")]
        public Vector2 IconRestPosition;
        public Vector3 IconRestScale = Vector3.one;
        public bool IconRestStored;

        [System.NonSerialized] public ItemDefinition Item;
        [System.NonSerialized] public int SucreAmount;

        private bool chosen;
        private bool hovering;

        public void Show(ItemDefinition item)
        {
            Show(item, 0);
        }

        public void Show(ItemDefinition item, int sucreAmount)
        {
            Item = item;
            SucreAmount = sucreAmount;
            chosen = false;
            hovering = false;
            ApplySquare();

            ShowIcon(item);

            if (Diamond != null)
            {
                Sprite diamond = item != null ? DiamondSprite(item.Tier) : null;
                Diamond.sprite = diamond;
                Diamond.enabled = diamond != null;
                Diamond.preserveAspect = true;
                Diamond.raycastTarget = false;
            }

            if (NameText != null)
                RewardNameWrap.Apply(NameText, item != null ? item.ResolvedDisplayName : string.Empty);
            if (EffectText != null)
            {
                if (SucreOffer.IsSucre(item))
                    EffectText.text = SucreOffer.AmountText(SucreAmount);
                else
                    EffectText.text = item != null ? item.ResolvedCodexDescription : string.Empty;
            }
        }

        /// <summary>Pinta ícono y rombo. No escribe nombre ni efecto.</summary>
        public void ShowIcon(ItemDefinition item)
        {
            Item = item;
            if (Icon != null)
            {
                Sprite art = item != null ? item.ResolveArt(ItemArtSituation.Icon) : null;
                Icon.sprite = art;
                Icon.enabled = art != null;
                Icon.preserveAspect = true;
                Icon.raycastTarget = false;
                ItemArtResolve.ApplyRewardIconFraming(
                    Icon.rectTransform, item, IconRestPosition, IconRestScale, IconRestStored);
            }

            if (Diamond != null)
            {
                Sprite diamond = item != null ? DiamondSprite(item.Tier) : null;
                Diamond.sprite = diamond;
                Diamond.enabled = diamond != null;
                Diamond.preserveAspect = true;
                Diamond.raycastTarget = false;
            }
        }

        public void MarkChosen()
        {
            chosen = true;
            ApplySquare();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovering = true;
            ApplySquare();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovering = false;
            ApplySquare();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left) return;
            if (Screen != null)
                Screen.Choose(this);
        }

        private void ApplySquare()
        {
            if (Square == null) return;
            if (chosen) Square.color = ChosenColor;
            else if (hovering) Square.color = HoverColor;
            else Square.color = RestColor;
        }

        public Sprite DiamondSprite(ItemTier tier)
        {
            switch (ItemMath.ClampTier(tier))
            {
                case ItemTier.Azul: return BlueDiamond;
                case ItemTier.Morado: return PurpleDiamond;
                case ItemTier.Dorado: return GoldDiamond;
                default: return GrayDiamond;
            }
        }
    }
}
