using Malandro.Core;
using UnityEngine.Animations;
using UnityEngine.Playables;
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

        [Header("Giro con Animation Clip (cartas de la mesa)")]
        [Tooltip("Marcado = reproduce Flip Clip. Desmarcado = vuelve al giro por script.")]
        public bool UseFlipClip;
        [Tooltip("Clip del giro de cara a dorso. Su duración es la del giro. Se edita abriendo este prefab y la ventana Animation. El clip activa y desactiva Face y Back.")]
        public AnimationClip FlipClip;
        [Tooltip("Animator de este prefab. Su controller solo sirve para editar el clip en la ventana Animation.")]
        public Animator FlipAnimator;
        [Tooltip("Hijo que anima el clip. La raíz queda libre para el movimiento normal.")]
        public RectTransform FlipPivot;

        [Header("Giro 3D (cartas de la mesa)")]
        [Tooltip("Usa perspectiva, elevación y sombra en vez del aplastado plano.")]
        public bool PerspectiveFlip;
        [Tooltip("Solo giro por script. Segundos que tarda el giro, en los dos sentidos. 0 = instantáneo.")]
        [Min(0f)] public float FlipDurationSec = CardFlipMath.DefaultTableDurationSec;
        [Tooltip("Segundos entre el arranque de una carta y la siguiente, en orden aleatorio. 0 = todas a la vez.")]
        [Min(0f)] public float FlipStaggerSec = CardFlipMath.DefaultTableStaggerSec;
        [Tooltip("Cuánto varía al azar cada separación. 0.3 = ±30%.")]
        [Range(0f, 0.8f)] public float FlipStaggerVariation = CardFlipMath.DefaultTableStaggerVariation;
        [Tooltip("Retraso máximo de la última carta cuando hay muchas en la mesa. 0 = sin tope.")]
        [Min(0f)] public float FlipStaggerMaxSec = CardFlipMath.DefaultTableStaggerMaxSec;
        [Tooltip("Fuerza de la perspectiva, con clip o por script. 0 = plano.")]
        [Range(0f, 1.5f)] public float Perspective = 0.9f;
        [Tooltip("Solo giro por script. Cuánto crece la carta a mitad del giro.")]
        [Range(0f, 0.5f)] public float LiftScale = 0.15f;
        [Tooltip("Solo giro por script. Cuánto se oscurece la carta a mitad del giro.")]
        [Range(0f, 0.8f)] public float FlipShade = 0.3f;
        [Tooltip("Aviso sobre la carta mientras los rivales juegan a ciegas. El color se edita en su Image.")]
        public Image BlindRivalCue;

        public CardFlipPerspective FrontPerspective;
        public CardFlipPerspective BackPerspective;
        public CardFlipPerspective ShadowPerspective;

        private PlayableGraph flipGraph;
        private AnimationClipPlayable flipPlayable;
        private AnimationClip flipGraphClip;

        public bool UsesFlipClip
        {
            get { return UseFlipClip && FlipClip != null && FlipAnimator != null; }
        }

        /// <summary>Duración real del giro: la del clip o la del script.</summary>
        public float ResolvedFlipDurationSec
        {
            get { return UsesFlipClip ? FlipClip.length : FlipDurationSec; }
        }

        public bool IsFaceDown
        {
            get
            {
                if (UsesFlipClip && Back != null) return Back.gameObject.activeSelf;
                return CardFlipMath.ShowBack(FlipT);
            }
        }

        /// <summary>Busca una pieza de la carta, en la raíz o dentro de FlipPivot.</summary>
        public static Transform FindPart(Transform root, string partName)
        {
            if (root == null) return null;
            Transform part = root.Find(partName);
            if (part != null) return part;
            TwoFaceCardVisual visual = root.GetComponent<TwoFaceCardVisual>();
            return visual != null && visual.FlipPivot != null ? visual.FlipPivot.Find(partName) : null;
        }

        private void Awake()
        {
            // El controller es solo para editar: en juego el clip lo avanza este script.
            if (FlipAnimator != null) FlipAnimator.runtimeAnimatorController = null;
        }

        private void OnDestroy()
        {
            if (flipGraph.IsValid()) flipGraph.Destroy();
        }

        private void SampleFlipClip(float time)
        {
            if (!Application.isPlaying)
            {
                FlipClip.SampleAnimation(FlipAnimator.gameObject, time);
                return;
            }
            if (!flipGraph.IsValid() || flipGraphClip != FlipClip)
            {
                if (flipGraph.IsValid()) flipGraph.Destroy();
                FlipAnimator.runtimeAnimatorController = null;
                FlipAnimator.enabled = true;
                FlipAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                flipPlayable = AnimationPlayableUtilities.PlayClip(FlipAnimator, FlipClip, out flipGraph);
                flipGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                flipGraphClip = FlipClip;
            }
            flipPlayable.SetTime(time);
            flipGraph.Evaluate(0f);
        }

        private void UpdateClipPerspective()
        {
            bool on = UsesFlipClip && FlipPivot != null && Perspective > 0f;
            if (FrontPerspective != null) FrontPerspective.SetFromTransform(on ? transform : null, Perspective);
            if (BackPerspective != null) BackPerspective.SetFromTransform(on ? transform : null, Perspective);
            if (ShadowPerspective != null) ShadowPerspective.SetFromTransform(on ? transform : null, Perspective);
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
            if (UsesFlipClip)
            {
                SampleFlipClip(FlipT * FlipClip.length);
                UpdateClipPerspective();
                UpdateShadowSprite(IsFaceDown);
                return;
            }
            if (FlipAnimator != null && Application.isPlaying) FlipAnimator.enabled = false;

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

            UpdateShadowSprite(showBack);
        }

        private void UpdateShadowSprite(bool showBack)
        {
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
