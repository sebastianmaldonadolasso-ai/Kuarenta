using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Aproximación de VFX/banners de caída y limpia (Fase C).
    /// </summary>
    public sealed class MatchFxOverlay : MonoBehaviour
    {
        private Image vfxImage;
        private Image bannerBg;
        private Image bannerPortrait;
        private Image bannerFrame;
        private Text bannerLabel;
        private CanvasGroup group;
        private Coroutine playing;

        public bool IsPlaying { get { return playing != null; } }

        public void Build(RectTransform root, Font font)
        {
            GameObject go = new GameObject("FX Overlay", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(root, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            Stretch(rect);
            group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            bannerBg = CreateImage(rect, "Banner BG", new Vector2(0.5f, 0.72f), new Vector2(900, 220));
            bannerPortrait = CreateImage(rect, "Banner Portrait", new Vector2(0.5f, 0.72f), new Vector2(860, 200));
            bannerFrame = CreateImage(rect, "Banner Frame", new Vector2(0.5f, 0.72f), new Vector2(900, 220));
            bannerLabel = CreateLabel(rect, font);

            vfxImage = CreateImage(rect, "VFX", new Vector2(0.5f, 0.48f), new Vector2(720, 480));
            vfxImage.preserveAspect = true;
            HideAll();
        }

        public void PlayKnockdown(MatchPresentationLibrary lib, bool fromHold, Sprite portrait, string title, System.Action onDone)
        {
            Sprite[] frames = fromHold ? lib.VfxSuperCaida : lib.VfxCaida;
            AudioClip clip = fromHold ? lib.SfxSuperCaida : lib.SfxCaida;
            StartFx(lib, frames, clip, portrait, title, fromHold ? 0.05f : 0.06f, onDone);
        }

        public void PlayLimpia(MatchPresentationLibrary lib, System.Action onDone)
        {
            StartFx(lib, lib.VfxLimpia, lib.SfxLimpia, lib.BannerGeneric, "¡LIMPIA!", 0.07f, onDone);
        }

        private void StartFx(MatchPresentationLibrary lib, Sprite[] frames, AudioClip clip, Sprite portrait, string title, float frameTime, System.Action onDone)
        {
            if (playing != null) StopCoroutine(playing);
            playing = StartCoroutine(PlayRoutine(lib, frames, clip, portrait, title, frameTime, onDone));
        }

        private IEnumerator PlayRoutine(MatchPresentationLibrary lib, Sprite[] frames, AudioClip clip, Sprite portrait, string title, float frameTime, System.Action onDone)
        {
            group.alpha = 1f;
            bannerBg.gameObject.SetActive(lib.BannerBg != null);
            bannerBg.sprite = lib.BannerBg;
            bannerPortrait.gameObject.SetActive(portrait != null);
            bannerPortrait.sprite = portrait;
            bannerFrame.gameObject.SetActive(lib.BannerFrame != null);
            bannerFrame.sprite = lib.BannerFrame;
            bannerLabel.gameObject.SetActive(!string.IsNullOrEmpty(title));
            bannerLabel.text = title ?? string.Empty;

            if (clip != null) AudioSource.PlayClipAtPoint(clip, Vector3.zero);

            if (frames != null && frames.Length > 0)
            {
                vfxImage.gameObject.SetActive(true);
                for (int i = 0; i < frames.Length; i++)
                {
                    if (frames[i] == null) continue;
                    vfxImage.sprite = frames[i];
                    yield return new WaitForSeconds(frameTime);
                }
            }
            else
            {
                yield return new WaitForSeconds(0.55f);
            }

            HideAll();
            group.alpha = 0f;
            playing = null;
            if (onDone != null) onDone();
        }

        private void HideAll()
        {
            if (vfxImage != null) vfxImage.gameObject.SetActive(false);
            if (bannerBg != null) bannerBg.gameObject.SetActive(false);
            if (bannerPortrait != null) bannerPortrait.gameObject.SetActive(false);
            if (bannerFrame != null) bannerFrame.gameObject.SetActive(false);
            if (bannerLabel != null) bannerLabel.gameObject.SetActive(false);
        }

        private static Image CreateImage(RectTransform parent, string name, Vector2 anchor, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            Image image = go.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            go.SetActive(false);
            return image;
        }

        private static Text CreateLabel(RectTransform parent, Font font)
        {
            GameObject go = new GameObject("Banner Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.58f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(700, 48);
            Text text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = 28;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.96f, 0.93f, 0.85f);
            text.raycastTarget = false;
            go.SetActive(false);
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
