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

            float squash = CardFlipMath.SquashScaleX(FlipT, MinSquash);
            RectTransform root = FlipRoot != null ? FlipRoot : transform as RectTransform;
            if (root != null)
                root.localScale = new Vector3(squash, 1f, 1f);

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
