using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Carta de dos caras (Front / Back) con squash de giro estilo GM.
    /// Reutilizable en vuelos, montón; Hand/Table pueden cablear los mismos hijos.
    /// </summary>
    public sealed class TwoFaceCardVisual : MonoBehaviour
    {
        public RectTransform FlipRoot;
        public Image Front;
        public Image Back;
        public Image Shadow;

        [Range(0f, 1f)]
        public float FlipT;

        public float MinSquash = CardFlipMath.DefaultMinSquash;

        [Header("Giro 3D (cartas de la mesa)")]
        [Tooltip("Usa perspectiva, elevación y sombra en vez del aplastado plano.")]
        public bool PerspectiveFlip;
        [Tooltip("Segundos que tarda el giro, en los dos sentidos. 0 = instantáneo.")]
        [Min(0f)] public float FlipDurationSec = CardFlipMath.DefaultTableDurationSec;
        [Tooltip("Segundos entre el arranque de una carta y la siguiente, en orden aleatorio. 0 = todas a la vez.")]
        [Min(0f)] public float FlipStaggerSec = CardFlipMath.DefaultTableStaggerSec;
        [Tooltip("Cuánto varía al azar cada separación. 0.3 = ±30%.")]
        [Range(0f, 0.8f)] public float FlipStaggerVariation = CardFlipMath.DefaultTableStaggerVariation;
        [Tooltip("Retraso máximo de la última carta cuando hay muchas en la mesa. 0 = sin tope.")]
        [Min(0f)] public float FlipStaggerMaxSec = CardFlipMath.DefaultTableStaggerMaxSec;
        [Tooltip("Fuerza de la perspectiva. 0 = plano.")]
        [Range(0f, 1.5f)] public float Perspective = 0.9f;
        [Tooltip("Cuánto crece la carta a mitad del giro.")]
        [Range(0f, 0.5f)] public float LiftScale = 0.15f;
        [Tooltip("Cuánto se oscurece la carta a mitad del giro.")]
        [Range(0f, 0.8f)] public float FlipShade = 0.3f;
        [Tooltip("Aviso sobre la carta mientras los rivales juegan a ciegas. El color se edita en su Image.")]
        public Image BlindRivalCue;

        public CardFlipPerspective FrontPerspective;
        public CardFlipPerspective BackPerspective;
        public CardFlipPerspective ShadowPerspective;

        public bool IsFaceDown
        {
            get { return CardFlipMath.ShowBack(FlipT); }
        }


        public void SetSprites(Sprite front, Sprite back)
        {
            if (Front != null)
            {
                Front.sprite = front;
                Front.enabled = front != null;
            }
            if (Back != null)
            {
                Back.sprite = back;
                Back.enabled = back != null;
            }
            if (Shadow != null && front != null)
                Shadow.sprite = front;
            ApplyFlipVisual();
        }

        public void SetFlipT(float t)
        {
            FlipT = CardFlipMath.Clamp01(t);
            ApplyFlipVisual();
        }

        public void ApplyFlipVisual()
        {
            bool showBack = CardFlipMath.ShowBack(FlipT);
            if (Front != null) Front.gameObject.SetActive(!showBack);
            if (Back != null) Back.gameObject.SetActive(showBack);

            if (PerspectiveFlip)
            {
                float t = CardFlipMath.Ease(FlipT);
                float scale = 1f + LiftScale * CardFlipMath.Lift(t);
                if (FrontPerspective != null) FrontPerspective.Set(t, Perspective, MinSquash, scale, FlipShade);
                if (BackPerspective != null) BackPerspective.Set(t, Perspective, MinSquash, scale, FlipShade);
                if (ShadowPerspective != null) ShadowPerspective.Set(t, Perspective, MinSquash, 1f, 0f);
            }
            else
            {
                float squash = CardFlipMath.SquashScaleX(FlipT, MinSquash);
                RectTransform root = FlipRoot != null ? FlipRoot : transform as RectTransform;
                if (root != null)
                    root.localScale = new Vector3(squash, 1f, 1f);
            }

            if (Shadow != null && showBack && Back != null && Back.sprite != null)
                Shadow.sprite = Back.sprite;
            else if (Shadow != null && Front != null && Front.sprite != null)
                Shadow.sprite = Front.sprite;
        }

        /// <summary>Construye Front/Back/Shadow bajo este transform si faltan (vuelos efímeros).</summary>
        public static TwoFaceCardVisual EnsureOn(RectTransform host, float cardSize, Vector2 shadowOffset)
        {
            if (host == null) return null;
            TwoFaceCardVisual visual = host.GetComponent<TwoFaceCardVisual>();
            if (visual == null) visual = host.gameObject.AddComponent<TwoFaceCardVisual>();

            if (visual.FlipRoot == null)
            {
                Transform existing = host.Find("FlipRoot");
                if (existing != null) visual.FlipRoot = existing as RectTransform;
                else
                {
                    GameObject flipGo = new GameObject("FlipRoot", typeof(RectTransform));
                    flipGo.transform.SetParent(host, false);
                    RectTransform flipRt = flipGo.GetComponent<RectTransform>();
                    flipRt.anchorMin = Vector2.zero;
                    flipRt.anchorMax = Vector2.one;
                    flipRt.offsetMin = Vector2.zero;
                    flipRt.offsetMax = Vector2.zero;
                    flipRt.localScale = Vector3.one;
                    visual.FlipRoot = flipRt;
                }
            }

            visual.Front = EnsureImage(visual.FlipRoot, "Front", cardSize, Color.white);
            visual.Back = EnsureImage(visual.FlipRoot, "Back", cardSize, Color.white);
            if (visual.Shadow == null)
            {
                Transform sh = host.Find("Shadow");
                if (sh != null) visual.Shadow = sh.GetComponent<Image>();
                else
                {
                    GameObject shadowGo = new GameObject("Shadow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    shadowGo.transform.SetParent(host, false);
                    shadowGo.transform.SetAsFirstSibling();
                    RectTransform shadowRt = shadowGo.GetComponent<RectTransform>();
                    shadowRt.anchorMin = shadowRt.anchorMax = new Vector2(0.5f, 0.5f);
                    shadowRt.pivot = new Vector2(0.5f, 0.5f);
                    shadowRt.sizeDelta = new Vector2(cardSize, cardSize);
                    shadowRt.anchoredPosition = shadowOffset;
                    Image shadowImg = shadowGo.GetComponent<Image>();
                    shadowImg.color = Color.black;
                    shadowImg.preserveAspect = true;
                    shadowImg.raycastTarget = false;
                    visual.Shadow = shadowImg;
                }
            }

            visual.ApplyFlipVisual();
            return visual;
        }

        private static Image EnsureImage(RectTransform parent, string name, float cardSize, Color color)
        {
            Transform t = parent.Find(name);
            RectTransform rt;
            Image img;
            if (t == null)
            {
                GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(parent, false);
                rt = go.GetComponent<RectTransform>();
                img = go.GetComponent<Image>();
            }
            else
            {
                rt = t as RectTransform;
                img = t.GetComponent<Image>();
                if (img == null) img = t.gameObject.AddComponent<Image>();
            }

            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }
    }
}
