using System.Collections;
using System.Collections.Generic;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// VFX/banners de caída, super caída y limpia (paridad GM).
    /// Tamaños relativos a canvas 1920×1080; orden editable vía <see cref="MatchLayoutSettings"/>.
    /// </summary>
    public sealed class MatchFxOverlay : MonoBehaviour
    {
        private MatchLayoutSettings settings;
        private Image vfxImage;
        private Image bannerBg;
        private Image bannerPortrait;
        private Image bannerFrame;
        private Text bannerLabel;
        private Text limpiaLabel;
        private RectTransform limpiaRoot;
        private readonly List<Image> limpiaParticles = new List<Image>();
        private CanvasGroup group;
        private Coroutine playing;

        public bool IsPlaying { get { return playing != null; } }

        public void Build(RectTransform root, Font font, MatchLayoutSettings layout = null)
        {
            settings = layout;

            GameObject go = new GameObject("FX Overlay", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(root, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            Stretch(rect);
            group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            // Capas banner GM: fondo → texto → personaje → marco (full-bleed 1920×1080).
            bannerBg = CreateFullBleed(rect, "Banner BG");
            bannerLabel = CreateBannerLabel(rect, font);
            bannerPortrait = CreateFullBleed(rect, "Banner Portrait");
            bannerFrame = CreateFullBleed(rect, "Banner Frame");

            vfxImage = CreateImage(rect, "VFX Caida", new Vector2(0.5f, 0.5f), CaidaSize());
            vfxImage.preserveAspect = true;

            limpiaRoot = new GameObject("Limpia Root", typeof(RectTransform)).GetComponent<RectTransform>();
            limpiaRoot.SetParent(rect, false);
            Stretch(limpiaRoot);
            limpiaLabel = CreateLimpiaLabel(limpiaRoot, font);

            HideAll();
        }

        public void ApplySettings(MatchLayoutSettings layout)
        {
            settings = layout;
            if (vfxImage != null)
            {
                RectTransform r = vfxImage.rectTransform;
                Vector2 size = CaidaSize();
                r.sizeDelta = size;
            }

            if (bannerLabel != null)
                bannerLabel.fontSize = Mathf.RoundToInt(BannerFontSize());
            if (limpiaLabel != null)
                limpiaLabel.fontSize = Mathf.RoundToInt(LimpiaFontSize());
        }

        public void PlayKnockdown(
            MatchPresentationLibrary lib,
            bool fromHold,
            Sprite portrait,
            System.Action onDone)
        {
            MatchFxKind kind = MatchFxMath.KindFromHold(fromHold);
            Sprite[] frames = fromHold ? lib.VfxSuperCaida : lib.VfxCaida;
            AudioClip impactSfx = fromHold ? lib.SfxSuperCaida : lib.SfxCaida;
            AudioClip bannerSfx = lib.SfxBanner;
            bool showBanner = fromHold || (settings != null && settings.FxBannerOnNormalCaida);
            string title = fromHold ? MatchFxMath.TitleSuperCaida : string.Empty;

            if (playing != null) StopCoroutine(playing);
            playing = StartCoroutine(PlayKnockdownRoutine(
                lib, kind, frames, showBanner, portrait, title, bannerSfx, impactSfx, onDone));
        }

        public void PlayLimpia(MatchPresentationLibrary lib, System.Action onDone)
        {
            if (playing != null) StopCoroutine(playing);
            playing = StartCoroutine(PlayLimpiaRoutine(lib, onDone));
        }

        private IEnumerator PlayKnockdownRoutine(
            MatchPresentationLibrary lib,
            MatchFxKind kind,
            Sprite[] frames,
            bool showBanner,
            Sprite portrait,
            string title,
            AudioClip bannerSfx,
            AudioClip impactSfx,
            System.Action onDone)
        {
            group.alpha = 1f;
            List<MatchFxPhase> sequence = new List<MatchFxPhase>(MatchFxMath.SequenceFor(kind));
            if (showBanner && !sequence.Contains(MatchFxPhase.Banner))
                sequence.Insert(0, MatchFxPhase.Banner);
            if (settings != null && !settings.FxRespectGmSequenceOrder && showBanner
                && sequence.Count >= 2
                && sequence[0] == MatchFxPhase.Banner)
            {
                sequence.Clear();
                sequence.Add(MatchFxPhase.ImpactVfx);
                sequence.Add(MatchFxPhase.Banner);
            }

            for (int p = 0; p < sequence.Count; p++)
            {
                MatchFxPhase phase = sequence[p];
                if (phase == MatchFxPhase.Banner && showBanner)
                {
                    ShowBanner(lib, portrait, title);
                    if (bannerSfx != null) AudioSource.PlayClipAtPoint(bannerSfx, Vector3.zero);
                    yield return new WaitForSeconds(BannerDuration());
                    HideBanner();
                }
                else if (phase == MatchFxPhase.ImpactVfx)
                {
                    if (impactSfx != null) AudioSource.PlayClipAtPoint(impactSfx, Vector3.zero);
                    yield return PlayFrames(frames, FrameDuration());
                }
            }

            HideAll();
            group.alpha = 0f;
            playing = null;
            if (onDone != null) onDone();
        }

        private IEnumerator PlayLimpiaRoutine(MatchPresentationLibrary lib, System.Action onDone)
        {
            group.alpha = 1f;
            HideBanner();
            if (vfxImage != null) vfxImage.gameObject.SetActive(false);

            if (lib.SfxLimpia != null) AudioSource.PlayClipAtPoint(lib.SfxLimpia, Vector3.zero);

            float duration = LimpiaDuration();
            float elapsed = 0f;
            float spawnTimer = 0f;
            Sprite[] frames = lib.VfxLimpia;
            EnsureLimpiaPool(12);

            if (limpiaLabel != null)
            {
                limpiaLabel.gameObject.SetActive(true);
                limpiaLabel.text = MatchFxMath.TitleLimpia;
                limpiaLabel.fontSize = Mathf.RoundToInt(LimpiaFontSize());
            }

            SpawnLimpiaBurst(frames, 1);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                spawnTimer -= Time.deltaTime;
                if (spawnTimer <= 0f)
                {
                    SpawnLimpiaBurst(frames, 1);
                    spawnTimer = Random.Range(8f, 11f) / 60f;
                }

                AdvanceLimpiaParticles(frames);
                yield return null;
            }

            ClearLimpiaParticles();
            if (limpiaLabel != null) limpiaLabel.gameObject.SetActive(false);
            HideAll();
            group.alpha = 0f;
            playing = null;
            if (onDone != null) onDone();
        }

        private IEnumerator PlayFrames(Sprite[] frames, float frameTime)
        {
            if (frames == null || frames.Length == 0)
            {
                yield return new WaitForSeconds(0.45f);
                yield break;
            }

            vfxImage.gameObject.SetActive(true);
            vfxImage.rectTransform.sizeDelta = CaidaSize();
            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] == null) continue;
                vfxImage.sprite = frames[i];
                yield return new WaitForSeconds(frameTime);
            }

            vfxImage.gameObject.SetActive(false);
        }

        private void ShowBanner(MatchPresentationLibrary lib, Sprite portrait, string title)
        {
            if (bannerBg != null)
            {
                bannerBg.sprite = lib != null ? lib.BannerBg : null;
                bannerBg.gameObject.SetActive(bannerBg.sprite != null);
                bannerBg.preserveAspect = false;
            }

            if (bannerPortrait != null)
            {
                bannerPortrait.sprite = portrait;
                bannerPortrait.gameObject.SetActive(portrait != null);
                bannerPortrait.preserveAspect = false;
            }

            if (bannerFrame != null)
            {
                bannerFrame.sprite = lib != null ? lib.BannerFrame : null;
                bannerFrame.gameObject.SetActive(bannerFrame.sprite != null);
                bannerFrame.preserveAspect = false;
            }

            if (bannerLabel != null)
            {
                bool hasTitle = !string.IsNullOrEmpty(title);
                bannerLabel.gameObject.SetActive(hasTitle);
                bannerLabel.text = title ?? string.Empty;
                bannerLabel.fontSize = Mathf.RoundToInt(BannerFontSize());
                // GM: derecha, mitad vertical; margen ~6.5% del ancho.
                RectTransform lr = bannerLabel.rectTransform;
                float margin = MatchFxMath.BannerTextRightMargin(MatchFxMath.RefWidth);
                lr.anchorMin = lr.anchorMax = new Vector2(1f, 0.5f);
                lr.pivot = new Vector2(1f, 0.5f);
                lr.anchoredPosition = new Vector2(-margin, 0f);
                lr.sizeDelta = new Vector2(MatchFxMath.RefWidth * 0.72f, BannerFontSize() * 1.4f);
            }

            // Orden de siblings: bg, label, portrait, frame (frame encima).
            if (bannerBg != null) bannerBg.transform.SetAsFirstSibling();
            if (bannerLabel != null) bannerLabel.transform.SetSiblingIndex(1);
            if (bannerPortrait != null) bannerPortrait.transform.SetSiblingIndex(2);
            if (bannerFrame != null) bannerFrame.transform.SetAsLastSibling();
        }

        private void HideBanner()
        {
            if (bannerBg != null) bannerBg.gameObject.SetActive(false);
            if (bannerPortrait != null) bannerPortrait.gameObject.SetActive(false);
            if (bannerFrame != null) bannerFrame.gameObject.SetActive(false);
            if (bannerLabel != null) bannerLabel.gameObject.SetActive(false);
        }

        private void HideAll()
        {
            HideBanner();
            if (vfxImage != null) vfxImage.gameObject.SetActive(false);
            if (limpiaLabel != null) limpiaLabel.gameObject.SetActive(false);
            ClearLimpiaParticles();
        }

        private void EnsureLimpiaPool(int count)
        {
            while (limpiaParticles.Count < count)
            {
                Image img = CreateImage(limpiaRoot, "Limpia P" + limpiaParticles.Count, new Vector2(0.5f, 0.5f), new Vector2(200f, 200f));
                img.preserveAspect = true;
                limpiaParticles.Add(img);
            }
        }

        private void SpawnLimpiaBurst(Sprite[] frames, int count)
        {
            if (frames == null || frames.Length == 0) return;
            float halfW = MatchFxMath.RefWidth * LimpiaSpawnHalf();
            float halfH = MatchFxMath.RefHeight * LimpiaSpawnHalf();
            // Mesa ~ MesaYNorm desde arriba → en anclas UI centradas, y ≈ (0.5 - MesaYNorm) * H
            float mesaYNorm = settings != null ? settings.MesaYNorm : 0.37f;
            float mesaY = (0.5f - mesaYNorm) * MatchFxMath.RefHeight;

            for (int n = 0; n < count; n++)
            {
                Image slot = null;
                for (int i = 0; i < limpiaParticles.Count; i++)
                {
                    if (!limpiaParticles[i].gameObject.activeSelf)
                    {
                        slot = limpiaParticles[i];
                        break;
                    }
                }

                if (slot == null)
                {
                    EnsureLimpiaPool(limpiaParticles.Count + 2);
                    slot = limpiaParticles[limpiaParticles.Count - 1];
                }

                float scale = Random.Range(ParticleScaleMin(), ParticleScaleMax());
                float size = MatchFxMath.GmLimpiaSpriteSize * scale * GmScale();
                RectTransform rt = slot.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(
                    Random.Range(-halfW, halfW),
                    mesaY + Random.Range(-halfH, halfH));
                rt.sizeDelta = new Vector2(size, size);
                slot.sprite = frames[0];
                slot.gameObject.SetActive(true);
                // Guarda progreso de frame en color.a unused → usar name tag via localScale.z hack avoided;
                // frame index in image fillAmount unused. Store via GetInstanceID map — simple: use material?
                // Use sibling index * 0 + tag via component: store in name.
                slot.name = "LimpiaP|0|" + Random.Range(ParticleAnimSpeedMin(), ParticleAnimSpeedMax()).ToString("R");
            }
        }

        private void AdvanceLimpiaParticles(Sprite[] frames)
        {
            if (frames == null || frames.Length == 0) return;
            for (int i = 0; i < limpiaParticles.Count; i++)
            {
                Image img = limpiaParticles[i];
                if (!img.gameObject.activeSelf) continue;
                string[] parts = img.name.Split('|');
                float index = 0f;
                float speed = 0.12f;
                if (parts.Length >= 3)
                {
                    float.TryParse(parts[1], out index);
                    float.TryParse(parts[2], out speed);
                }

                index += speed * 60f * Time.deltaTime; // image_speed GM ≈ frames por step @60
                if (index >= frames.Length)
                {
                    img.gameObject.SetActive(false);
                    continue;
                }

                int frame = Mathf.Clamp(Mathf.FloorToInt(index), 0, frames.Length - 1);
                if (frames[frame] != null) img.sprite = frames[frame];
                img.name = "LimpiaP|" + index.ToString("R") + "|" + speed.ToString("R");
            }
        }

        private void ClearLimpiaParticles()
        {
            for (int i = 0; i < limpiaParticles.Count; i++)
            {
                if (limpiaParticles[i] != null)
                    limpiaParticles[i].gameObject.SetActive(false);
            }
        }

        private Vector2 CaidaSize()
        {
            float w = settings != null ? settings.FxCaidaSpriteWGm : MatchFxMath.GmCaidaSpriteW;
            float h = settings != null ? settings.FxCaidaSpriteHGm : MatchFxMath.GmCaidaSpriteH;
            float s = GmScale();
            return new Vector2(w * s, h * s);
        }

        private float BannerDuration()
        {
            return settings != null && settings.FxBannerDurationSec > 0f
                ? settings.FxBannerDurationSec
                : MatchFxMath.DefaultBannerDurationSec;
        }

        private float FrameDuration()
        {
            float fps = settings != null && settings.FxCaidaFrameFps > 0f
                ? settings.FxCaidaFrameFps
                : MatchFxMath.DefaultCaidaFrameFps;
            return MatchFxMath.FrameDurationSec(fps);
        }

        private float LimpiaDuration()
        {
            return settings != null && settings.FxLimpiaDurationSec > 0f
                ? settings.FxLimpiaDurationSec
                : MatchFxMath.DefaultLimpiaDurationSec;
        }

        private float BannerFontSize()
        {
            float fontPx = settings != null ? settings.FxBannerFontPx : MatchFxMath.GmBannerFontPx;
            float textScale = settings != null ? settings.FxBannerTextScale : MatchFxMath.GmBannerTextScale;
            return fontPx * textScale * GmScale();
        }

        private float LimpiaFontSize()
        {
            float fontPx = settings != null ? settings.FxBannerFontPx : MatchFxMath.GmBannerFontPx;
            float textScale = settings != null ? settings.FxLimpiaTextScale : MatchFxMath.GmLimpiaTextScale;
            return fontPx * textScale * GmScale();
        }

        private float LimpiaSpawnHalf()
        {
            return settings != null ? settings.FxLimpiaSpawnHalfNorm : MatchFxMath.GmLimpiaSpawnHalfNorm;
        }

        private float ParticleScaleMin()
        {
            return settings != null ? settings.FxLimpiaParticleScaleMin : MatchFxMath.GmLimpiaParticleScaleMin;
        }

        private float ParticleScaleMax()
        {
            return settings != null ? settings.FxLimpiaParticleScaleMax : MatchFxMath.GmLimpiaParticleScaleMax;
        }

        private static float ParticleAnimSpeedMin() { return 0.07f; }
        private static float ParticleAnimSpeedMax() { return 0.20f; }

        private float GmScale()
        {
            return settings != null && settings.GmScale > 0f ? settings.GmScale : 0.5f;
        }

        private static Image CreateFullBleed(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            Stretch(rect);
            Image image = go.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = false;
            go.SetActive(false);
            return image;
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

        private static Text CreateBannerLabel(RectTransform parent, Font font)
        {
            GameObject go = new GameObject("Banner Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-MatchFxMath.BannerTextRightMargin(MatchFxMath.RefWidth), 0f);
            rect.sizeDelta = new Vector2(1400f, 280f);
            Text text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = Mathf.RoundToInt(MatchFxMath.BannerTitleFontSize(0.5f));
            text.fontStyle = FontStyle.Normal;
            text.alignment = TextAnchor.MiddleRight;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            // Sombra GM: offset ~0.006 * rw
            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = Color.black;
            shadow.effectDistance = new Vector2(0f, -Mathf.Max(4f, MatchFxMath.RefWidth * 0.006f * 0.5f));
            go.SetActive(false);
            return text;
        }

        private static Text CreateLimpiaLabel(RectTransform parent, Font font)
        {
            GameObject go = new GameObject("Limpia Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(1200f, 220f);
            Text text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = Mathf.RoundToInt(MatchFxMath.LimpiaTitleFontSize(0.5f));
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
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
