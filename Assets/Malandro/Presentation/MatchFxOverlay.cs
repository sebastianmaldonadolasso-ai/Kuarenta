using System.Collections;
using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// VFX/banners de caída, super caída y limpia (paridad GM).
    /// Capas banner: bg → texto → personaje enmascarado → frame (portrait sobre texto).
    /// </summary>
    public sealed class MatchFxOverlay : MonoBehaviour
    {
        private MatchLayoutSettings settings;
        private Image vfxImage;
        private SuperCaidaBannerView bannerView;
        private Image bannerBg;
        private Image bannerPortrait;
        private CharacterPortraitMaskView bannerPortraitMask;
        private Image bannerFrame;
        private Text bannerLabel;
        private Text limpiaLabel;
        private RectTransform limpiaRoot;
        private readonly List<Image> limpiaParticles = new List<Image>();
        private CanvasGroup group;
        private Coroutine playing;
        private bool impactFlashStateSaved;
        private Sprite impactFlashOriginalSprite;
        private Color impactFlashOriginalColor;
        private bool impactFlashOriginalPreserveAspect;
        private bool impactFlashOriginalEnabled;
        private bool impactFlashOriginalActiveSelf;

        public bool IsPlaying { get { return playing != null; } }

        public void Build(RectTransform root, Font font, MatchLayoutSettings layout = null)
        {
            Build(root, font, layout, null);
        }

        /// <summary>
        /// Solo enlaza nodos de <see cref="MatchUiRefs"/> / hijos ya serializados.
        /// No crea FX Overlay ni banners en Play — usar Malandro &gt; Build Prefabs.
        /// </summary>
        public void Build(RectTransform root, Font font, MatchLayoutSettings layout, MatchUiRefs ui)
        {
            settings = layout;

            RectTransform rect = null;
            if (ui != null && ui.FxOverlayRoot != null)
                rect = ui.FxOverlayRoot;
            else if (root != null)
            {
                Transform existing = root.Find("FX Overlay");
                if (existing != null) rect = existing as RectTransform;
            }

            if (rect == null)
            {
                Debug.LogError("MatchFxOverlay: falta FX Overlay en MatchCanvas. Corre Malandro > Ensure Seat Chrome Editable / Build Prefabs.");
                return;
            }

            // Asegura el root activo (CanvasGroup.alpha maneja el hide).
            if (!rect.gameObject.activeSelf) rect.gameObject.SetActive(true);

            group = rect.GetComponent<CanvasGroup>();
            if (group == null) group = rect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            // Sorting Order del Canvas de FX Overlay (prefab): encima de Pile/HUD.
            MatchFxOverlayRootView fxLayer = rect.GetComponent<MatchFxOverlayRootView>();
            if (fxLayer != null)
                fxLayer.ApplySorting();
            else if (rect.GetComponent<Canvas>() == null)
            {
                Debug.LogError(
                    "MatchFxOverlay: FX Overlay sin Canvas Override Sorting. "
                    + "Abrí MatchCanvas y asegurate de MatchFxOverlayRootView (sorting 100).");
            }

            bannerView = ResolveBannerView(ui, rect);
            if (bannerView != null)
            {
                bannerView.ApplyDesignSizeAndLayerOrder();
                bannerBg = bannerView.Background != null ? bannerView.Background : ui != null ? ui.FxBannerBg : null;
                bannerLabel = bannerView.Label != null ? bannerView.Label : ui != null ? ui.FxBannerLabel : null;
                bannerPortrait = bannerView.Portrait != null ? bannerView.Portrait : ui != null ? ui.FxBannerPortrait : null;
                bannerPortraitMask = bannerView.PortraitMask != null
                    ? bannerView.PortraitMask
                    : ResolveBannerMask(ui, bannerPortrait);
                bannerFrame = bannerView.Frame != null ? bannerView.Frame : ui != null ? ui.FxBannerFrame : null;
            }
            else
            {
                bannerBg = ResolveImage(ui != null ? ui.FxBannerBg : null, rect, "Banner BG");
                bannerLabel = ResolveText(ui != null ? ui.FxBannerLabel : null, rect, "Banner Label");
                bannerPortrait = ResolveImage(ui != null ? ui.FxBannerPortrait : null, rect, "Banner Portrait");
                bannerPortraitMask = ResolveBannerMask(ui, bannerPortrait);
                bannerFrame = ResolveImage(ui != null ? ui.FxBannerFrame : null, rect, "Banner Frame");
            }

            if (bannerBg == null)
                Debug.LogError("MatchFxOverlay: falta Banner BG (SuperCaidaBanner.prefab / MatchUiRefs).");
            if (bannerLabel == null)
                Debug.LogError("MatchFxOverlay: falta Banner Label (SuperCaidaBanner.prefab / MatchUiRefs).");
            if (bannerPortrait == null)
                Debug.LogError("MatchFxOverlay: falta Banner Portrait (SuperCaidaBanner.prefab / MatchUiRefs).");
            if (bannerFrame == null)
                Debug.LogError("MatchFxOverlay: falta Banner Frame (SuperCaidaBanner.prefab / MatchUiRefs).");

            vfxImage = ResolveImage(ui != null ? ui.FxCaidaImage : null, rect, "VFX Caida");
            if (vfxImage != null) vfxImage.preserveAspect = true;
            // Prefab inyectado dejó Graphic.enabled=0; sin esto SetActive no pinta nada.
            EnsureGraphicReady(bannerBg);
            EnsureGraphicReady(bannerPortrait);
            EnsureGraphicReady(bannerFrame);
            EnsureGraphicReady(vfxImage);
            EnsureGraphicReady(bannerLabel);

            if (ui != null && ui.FxLimpiaRoot != null)
                limpiaRoot = ui.FxLimpiaRoot;
            else
            {
                Transform lr = rect.Find("Limpia Root");
                limpiaRoot = lr as RectTransform;
            }
            if (limpiaRoot == null)
                Debug.LogError("MatchFxOverlay: falta Limpia Root bajo FX Overlay.");
            else
            {
                limpiaLabel = ResolveText(ui != null ? ui.FxLimpiaLabel : null, limpiaRoot, "Limpia Label");
                EnsureGraphicReady(limpiaLabel);
            }

            // Fuente: solo la del prefab/Inspector (Bangers). No asignar Arial/LegacyRuntime aquí.
            if (bannerLabel != null && bannerLabel.font == null)
                Debug.LogError("MatchFxOverlay: Banner Label sin fuente. Asigna Bangers-Custom en el prefab.");
            if (limpiaLabel != null && limpiaLabel.font == null)
                Debug.LogError("MatchFxOverlay: Limpia Label sin fuente. Asigna Bangers-Custom en el prefab.");

            HideAll();
        }

        private static void EnsureGraphicReady(Behaviour graphic)
        {
            if (graphic == null) return;
            // Debe poder habilitarse al mostrar; el hide usa SetActive en el GO.
            graphic.enabled = true;
        }

        private static void SetGraphicShown(Behaviour graphic, bool shown)
        {
            if (graphic == null) return;
            if (shown) graphic.enabled = true;
            if (graphic.gameObject != null)
                graphic.gameObject.SetActive(shown);
        }

        private static Image ResolveImage(Image wired, RectTransform parent, string name)
        {
            if (wired != null) return wired;
            if (parent == null) return null;
            Transform t = parent.Find(name);
            Image img = t != null ? t.GetComponent<Image>() : null;
            if (img == null)
                Debug.LogError("MatchFxOverlay: falta Image '" + name + "' en prefab (no se crea en Play).");
            return img;
        }

        private static Text ResolveText(Text wired, RectTransform parent, string name)
        {
            if (wired != null) return wired;
            if (parent == null) return null;
            Transform t = parent.Find(name);
            Text text = t != null ? t.GetComponent<Text>() : null;
            if (text == null)
                Debug.LogError("MatchFxOverlay: falta Text '" + name + "' en prefab (no se crea en Play).");
            return text;
        }

        public void ApplySettings(MatchLayoutSettings layout)
        {
            settings = layout;
            // Banner Label: texto/fuente/color/tamaño viven en el Inspector (no pisar).
            if (limpiaLabel != null)
                limpiaLabel.fontSize = Mathf.RoundToInt(LimpiaFontSize());
        }

        public void PlayKnockdown(
            MatchPresentationLibrary lib,
            bool fromHold,
            Sprite portrait,
            System.Action onDone)
        {
            PlayKnockdown(lib, fromHold, null, portrait, Vector2.zero, Vector2.zero,
                MatchFxMath.DefaultCaidaImpactSfxNorm, null, onDone);
        }

        public void PlayKnockdown(
            MatchPresentationLibrary lib,
            bool fromHold,
            Sprite portrait,
            Vector2 impactCanvasPos,
            Vector2 vfxOffset,
            float impactSfxNorm,
            System.Action onImpact,
            System.Action onDone,
            System.Action onFrame03 = null)
        {
            PlayKnockdown(
                lib, fromHold, null, portrait, impactCanvasPos, vfxOffset,
                impactSfxNorm, onImpact, onDone, onFrame03);
        }

        /// <param name="character">Ficha con MasterArt / SuperCaidaOverride (pipeline de máscara).</param>
        /// <param name="legacyPortrait">Fallback sprite si no hay MasterArt.</param>
        /// <param name="impactCanvasPos">Centro de la carta objetivo (espacio canvas / vuelos).</param>
        /// <param name="vfxOffset">Offset editable desde MatchLayoutSettings.</param>
        /// <param name="impactSfxNorm">0–1 dentro del VFX para el SFX de impacto.</param>
        /// <param name="onImpact">p.ej. shake de mesa al impacto.</param>
        public void PlayKnockdown(
            MatchPresentationLibrary lib,
            bool fromHold,
            CharacterDefinition character,
            Sprite legacyPortrait,
            Vector2 impactCanvasPos,
            Vector2 vfxOffset,
            float impactSfxNorm,
            System.Action onImpact,
            System.Action onDone,
            System.Action onFrame03 = null)
        {
            MatchFxKind kind = MatchFxMath.KindFromHold(fromHold);
            Sprite[] frames = fromHold ? lib.VfxSuperCaida : lib.VfxCaida;
            AudioClip impactSfx = fromHold ? lib.SfxSuperCaida : lib.SfxCaida;
            AudioClip bannerSfx = lib.SfxBanner;
            bool showBanner = MatchFxMath.ShowsBanner(
                kind, settings != null && settings.FxBannerOnNormalCaida);
            MatchBannerSet bannerSet = lib != null ? lib.ResolveBannerSet(kind) : null;
            string configuredTitle = bannerSet != null ? bannerSet.DefaultTitle : null;
            string title = MatchFxMath.ResolveBannerTitle(kind, configuredTitle);

            ClearImpactFlash();
            if (playing != null) StopCoroutine(playing);
            if (group == null)
            {
                playing = null;
                if (onDone != null) onDone();
                return;
            }
            playing = StartCoroutine(PlayKnockdownRoutine(
                lib, kind, frames, showBanner, character, legacyPortrait, title, bannerSfx, impactSfx,
                impactCanvasPos, vfxOffset, impactSfxNorm, onImpact, onFrame03, onDone));
        }

        public void PlayLimpia(MatchPresentationLibrary lib, System.Action onDone)
        {
            ClearImpactFlash();
            if (playing != null) StopCoroutine(playing);
            if (group == null)
            {
                playing = null;
                if (onDone != null) onDone();
                return;
            }
            playing = StartCoroutine(PlayLimpiaRoutine(lib, onDone));
        }

        /// <summary>Cancela FX en curso (watchdog / restart). No invoca onDone.</summary>
        public void ForceStop()
        {
            if (playing != null)
            {
                StopCoroutine(playing);
                playing = null;
            }
            HideAll();
            if (group != null) group.alpha = 0f;
        }

        private IEnumerator PlayKnockdownRoutine(
            MatchPresentationLibrary lib,
            MatchFxKind kind,
            Sprite[] frames,
            bool showBanner,
            CharacterDefinition character,
            Sprite legacyPortrait,
            string title,
            AudioClip bannerSfx,
            AudioClip impactSfx,
            Vector2 impactCanvasPos,
            Vector2 vfxOffset,
            float impactSfxNorm,
            System.Action onImpact,
            System.Action onFrame03,
            System.Action onDone)
        {
            if (group == null)
            {
                playing = null;
                if (onDone != null) onDone();
                yield break;
            }
            if (group.gameObject != null && !group.gameObject.activeSelf)
                group.gameObject.SetActive(true);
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
                    ShowBanner(lib, kind, character, legacyPortrait, title);
                    if (bannerSfx != null) AudioSource.PlayClipAtPoint(bannerSfx, Vector3.zero);
                    // Un frame: Mask/UI a veces mide 0 el mismo frame que SetActive tras HideBanner.
                    yield return null;
                    ReinforceBannerPortraitAfterLayout(lib, kind, character, legacyPortrait);
                    yield return new WaitForSeconds(BannerDuration());
                    HideBanner();
                }
                else if (phase == MatchFxPhase.ImpactVfx)
                {
                    PlaceCaidaVfxAtImpact(impactCanvasPos, vfxOffset);
                    yield return PlayFrames(
                        frames,
                        FrameDuration(kind == MatchFxKind.SuperCaida),
                        impactSfx,
                        impactSfxNorm,
                        onImpact,
                        onFrame03,
                        kind == MatchFxKind.SuperCaida);
                }
            }

            HideAll();
            group.alpha = 0f;
            playing = null;
            if (onDone != null) onDone();
        }

        private void PlaceCaidaVfxAtImpact(Vector2 impactCanvasPos, Vector2 vfxOffset)
        {
            if (vfxImage == null) return;
            RectTransform rt = vfxImage.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            float x, y;
            MatchFxMath.ImpactVfxCanvasPos(impactCanvasPos.x, impactCanvasPos.y, vfxOffset.x, vfxOffset.y, out x, out y);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = CaidaSize();
        }

        private IEnumerator PlayLimpiaRoutine(MatchPresentationLibrary lib, System.Action onDone)
        {
            if (group.gameObject != null && !group.gameObject.activeSelf)
                group.gameObject.SetActive(true);
            // Sin flash blanco: banner/BG ocultos antes de mostrar el grupo.
            // No mutar bannerBg.color.a (pegajoso): HideBanner ya SetActive(false).
            HideBanner();
            SetGraphicShown(vfxImage, false);
            group.alpha = 1f;

            if (lib.SfxLimpia != null) AudioSource.PlayClipAtPoint(lib.SfxLimpia, Vector3.zero);

            float duration = LimpiaDuration();
            float elapsed = 0f;
            float spawnTimer = 0f;
            Sprite[] frames = lib.VfxLimpia;
            if (limpiaRoot != null && !limpiaRoot.gameObject.activeSelf)
                limpiaRoot.gameObject.SetActive(true);
            EnsureLimpiaPool(12);

            if (limpiaLabel != null)
            {
                SetGraphicShown(limpiaLabel, true);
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
            SetGraphicShown(limpiaLabel, false);
            HideAll();
            group.alpha = 0f;
            playing = null;
            if (onDone != null) onDone();
        }

        private IEnumerator PlayFrames(Sprite[] frames, float frameTime)
        {
            yield return PlayFrames(frames, frameTime, null, 0f, null);
        }

        private IEnumerator PlayFrames(
            Sprite[] frames,
            float frameTime,
            AudioClip impactSfx,
            float impactSfxNorm,
            System.Action onImpact,
            System.Action onFrame03 = null,
            bool superCaida = false)
        {
            if (vfxImage == null)
            {
                if (impactSfx != null) AudioSource.PlayClipAtPoint(impactSfx, Vector3.zero);
                if (onImpact != null) onImpact();
                if (onFrame03 != null) onFrame03();
                yield return new WaitForSeconds(0.45f);
                yield break;
            }

            if (frames == null || frames.Length == 0)
            {
                if (impactSfx != null) AudioSource.PlayClipAtPoint(impactSfx, Vector3.zero);
                if (onImpact != null) onImpact();
                if (onFrame03 != null) onFrame03();
                yield return new WaitForSeconds(0.45f);
                yield break;
            }

            SetGraphicShown(vfxImage, true);
            vfxImage.rectTransform.sizeDelta = CaidaSize();
            int timedFrameCount = frames.Length + (superCaida ? 2 : 0);
            float sfxAt = MatchFxMath.ImpactSfxDelaySec(timedFrameCount, frameTime, impactSfxNorm);
            float elapsed = 0f;
            bool impactFired = false;
            for (int i = 0; i < frames.Length; i++)
            {
                float displayedFrameTime = frameTime;
                if (superCaida && (i == 1 || i == 2))
                    displayedFrameTime *= 2f;

                if (frames[i] != null) vfxImage.sprite = frames[i];
                if (superCaida && i == 1) ShowImpactFlash(Color.red);
                else if (superCaida && i == 2) ShowImpactFlash(Color.black);
                else if (superCaida && i == 3) ClearImpactFlash();

                if (i == 3 && onFrame03 != null)
                {
                    System.Action callback = onFrame03;
                    onFrame03 = null;
                    callback();
                }
                if (!impactFired && elapsed + 0.0001f >= sfxAt)
                {
                    if (impactSfx != null) AudioSource.PlayClipAtPoint(impactSfx, Vector3.zero);
                    if (onImpact != null) onImpact();
                    impactFired = true;
                }
                yield return new WaitForSeconds(displayedFrameTime);
                elapsed += displayedFrameTime;
            }

            if (!impactFired)
            {
                if (impactSfx != null) AudioSource.PlayClipAtPoint(impactSfx, Vector3.zero);
                if (onImpact != null) onImpact();
            }

            ClearImpactFlash();
            SetGraphicShown(vfxImage, false);
        }

        private void ShowImpactFlash(Color color)
        {
            if (bannerBg == null) return;
            if (!impactFlashStateSaved)
            {
                impactFlashOriginalSprite = bannerBg.sprite;
                impactFlashOriginalColor = bannerBg.color;
                impactFlashOriginalPreserveAspect = bannerBg.preserveAspect;
                impactFlashOriginalEnabled = bannerBg.enabled;
                impactFlashOriginalActiveSelf = bannerBg.gameObject.activeSelf;
                impactFlashStateSaved = true;
            }

            // Una Image sin sprite dibuja un quad blanco; el tinte cubre el canvas.
            bannerBg.sprite = null;
            bannerBg.color = color;
            bannerBg.preserveAspect = false;
            bannerBg.transform.SetAsFirstSibling();
            SetGraphicShown(bannerBg, true);
        }

        private void ClearImpactFlash()
        {
            if (!impactFlashStateSaved) return;
            impactFlashStateSaved = false;
            if (bannerBg == null) return;

            bannerBg.sprite = impactFlashOriginalSprite;
            bannerBg.color = impactFlashOriginalColor;
            bannerBg.preserveAspect = impactFlashOriginalPreserveAspect;
            bannerBg.enabled = impactFlashOriginalEnabled;
            bannerBg.gameObject.SetActive(impactFlashOriginalActiveSelf);
        }

        private void ShowBanner(
            MatchPresentationLibrary lib,
            MatchFxKind kind,
            CharacterDefinition character,
            Sprite legacyPortrait,
            string title)
        {
            Sprite bgSprite = lib != null ? lib.ResolveBannerBackground(kind) : null;
            Sprite frameSprite = lib != null ? lib.ResolveBannerFrame(kind) : null;
            MaskDefinition bannerMask = lib != null ? lib.ResolveBannerMask(kind) : null;
            CharacterArtSituation situation = kind == MatchFxKind.SuperCaida
                ? CharacterArtSituation.SuperCaida
                : CharacterArtSituation.Caida;

            // 1) Caja + capas ANTES del framing: CoverSize usa el rect real de la máscara.
            if (bannerView != null)
                bannerView.ApplyDesignSizeAndLayerOrder();
            else
            {
                if (bannerBg != null) bannerBg.transform.SetSiblingIndex(0);
                if (bannerLabel != null) bannerLabel.transform.SetSiblingIndex(1);
                if (bannerPortrait != null) bannerPortrait.transform.SetSiblingIndex(2);
                if (bannerFrame != null) bannerFrame.transform.SetSiblingIndex(3);
            }

            // 2) Activar jerarquía ANTES de medir (HideBanner deja Portrait/Mask inactivos).
            bool maskWasInactive = bannerPortraitMask == null
                || !bannerPortraitMask.gameObject.activeInHierarchy;
            PrepareBannerPortraitHierarchyActive();
            RebuildBannerLayoutForFraming(maskWasInactive);

            if (bannerBg != null)
            {
                if (bgSprite != null) bannerBg.sprite = bgSprite;
                // Restaura alpha/tinte: Limpia/impact flash no deben dejar el fondo negro invisible.
                Color c = bannerBg.color;
                float r, g, b, a;
                MatchFxBannerShowMath.RestoreBannerBackgroundColor(
                    c.r, c.g, c.b, c.a, out r, out g, out b, out a);
                bannerBg.color = new Color(r, g, b, a);
                SetGraphicShown(bannerBg, bannerBg.sprite != null);
                bannerBg.preserveAspect = false;
            }

            if (bannerPortraitMask != null && CharacterArtResolve.UsesMasterArtPipeline(character))
            {
                if (bannerPortrait != null)
                {
                    // El Image del contenedor no pinta el sprite legacy full-bleed.
                    bannerPortrait.sprite = null;
                    SetGraphicShown(bannerPortrait, true);
                    bannerPortrait.color = new Color(1f, 1f, 1f, 0f);
                }

                bannerPortraitMask.gameObject.SetActive(true);
                if (bannerPortraitMask.ArtImage != null)
                    bannerPortraitMask.ArtImage.enabled = true;

                Vector2 maskSize = bannerPortraitMask.CurrentMaskRectSize;
                if (MatchFxBannerShowMath.MaskRectLooksInvalid(maskSize.x, maskSize.y))
                {
                    Debug.LogWarning(MatchFxBannerShowMath.LogInvalidMaskRect);
                    RebuildBannerLayoutForFraming(true);
                }

                // hold=false: MasterArt + framing SuperCaida (mismo path que Prefab Mode sin Hold toggle).
                bannerPortraitMask.Apply(character, false, situation, 0, bannerMask);
                WarnIfBannerArtMissing(character, situation, legacy: false);
            }
            else if (bannerPortrait != null)
            {
                Sprite legacy = ResolveLegacyBannerSprite(character, legacyPortrait);
                if (bannerPortraitMask != null)
                    bannerPortraitMask.Apply(null, false, situation, 0);
                bannerPortrait.sprite = legacy;
                bannerPortrait.color = Color.white;
                SetGraphicShown(bannerPortrait, legacy != null);
                bannerPortrait.preserveAspect = false;
                if (legacy == null)
                {
                    Debug.LogWarning(
                        MatchFxBannerShowMath.LogNullLegacySprite
                        + " character="
                        + (character != null ? character.name : "null"));
                }
            }

            if (bannerFrame != null)
            {
                if (frameSprite != null) bannerFrame.sprite = frameSprite;
                SetGraphicShown(bannerFrame, bannerFrame.sprite != null);
                bannerFrame.preserveAspect = false;
            }

            if (bannerLabel != null)
            {
                // Texto/fuente/color/tamaño/rect: Inspector (no pisar scale/fontSize de Randi).
                if (!string.IsNullOrEmpty(title))
                    bannerLabel.text = title;
                bool hasTitle = !string.IsNullOrEmpty(bannerLabel.text);
                SetGraphicShown(bannerLabel, hasTitle);
            }
        }

        /// <summary>
        /// Segundo Apply tras un frame: corrige framing si el Mask midió mal el frame de SetActive.
        /// </summary>
        private void ReinforceBannerPortraitAfterLayout(
            MatchPresentationLibrary lib,
            MatchFxKind kind,
            CharacterDefinition character,
            Sprite legacyPortrait)
        {
            if (bannerPortraitMask == null) return;
            RebuildBannerLayoutForFraming(false);

            CharacterArtSituation situation = kind == MatchFxKind.SuperCaida
                ? CharacterArtSituation.SuperCaida
                : CharacterArtSituation.Caida;
            MaskDefinition bannerMask = lib != null ? lib.ResolveBannerMask(kind) : null;

            if (CharacterArtResolve.UsesMasterArtPipeline(character))
            {
                if (!bannerPortraitMask.gameObject.activeSelf)
                    bannerPortraitMask.gameObject.SetActive(true);
                bannerPortraitMask.Apply(character, false, situation, 0, bannerMask);
                WarnIfBannerArtMissing(character, situation, legacy: false);
                return;
            }

            if (bannerPortrait == null) return;
            Sprite legacy = ResolveLegacyBannerSprite(character, legacyPortrait);
            if (legacy != null && (bannerPortrait.sprite == null || !bannerPortrait.enabled))
            {
                bannerPortrait.sprite = legacy;
                bannerPortrait.color = Color.white;
                SetGraphicShown(bannerPortrait, true);
            }
        }

        private void PrepareBannerPortraitHierarchyActive()
        {
            if (bannerView != null && bannerView.gameObject != null && !bannerView.gameObject.activeSelf)
                bannerView.gameObject.SetActive(true);
            if (bannerPortrait != null)
                SetGraphicShown(bannerPortrait, true);
            if (bannerPortraitMask != null && !bannerPortraitMask.gameObject.activeSelf)
                bannerPortraitMask.gameObject.SetActive(true);
            if (bannerPortraitMask != null && bannerPortraitMask.ArtImage != null)
                bannerPortraitMask.ArtImage.enabled = true;
        }

        private void RebuildBannerLayoutForFraming(bool maskWasInactive)
        {
            // Siempre rebuild: tras HideBanner el rect suele ser 0 el mismo frame del SetActive.
            // maskWasInactive queda documentado para tests / callers.
            _ = maskWasInactive;
            Canvas.ForceUpdateCanvases();
            if (bannerView != null)
            {
                RectTransform root = bannerView.transform as RectTransform;
                if (root != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(root);
            }

            if (bannerPortraitMask != null)
            {
                RectTransform maskRt = bannerPortraitMask.MaskRoot != null
                    ? bannerPortraitMask.MaskRoot
                    : bannerPortraitMask.transform as RectTransform;
                if (maskRt != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(maskRt);
            }

            Canvas.ForceUpdateCanvases();
        }

        private static Sprite ResolveLegacyBannerSprite(CharacterDefinition character, Sprite provided)
        {
            if (provided != null) return provided;
            if (character == null) return null;
            if (character.KnockdownBanner != null) return character.KnockdownBanner;
            return character.Portrait;
        }

        private void WarnIfBannerArtMissing(
            CharacterDefinition character,
            CharacterArtSituation situation,
            bool legacy)
        {
            if (legacy) return;
            if (bannerPortraitMask == null || bannerPortraitMask.ArtImage == null)
            {
                Debug.LogWarning(
                    MatchFxBannerShowMath.LogNullMasterSprite
                    + " (ArtImage null) character="
                    + (character != null ? character.name : "null"));
                return;
            }

            if (bannerPortraitMask.ArtImage.sprite == null)
            {
                Debug.LogWarning(
                    MatchFxBannerShowMath.LogNullMasterSprite
                    + " character="
                    + (character != null ? character.name : "null")
                    + " situation="
                    + situation);
                return;
            }

            if (!bannerPortraitMask.ArtImage.enabled)
                bannerPortraitMask.ArtImage.enabled = true;
        }

        private void HideBanner()
        {
            SetGraphicShown(bannerBg, false);
            SetGraphicShown(bannerPortrait, false);
            SetGraphicShown(bannerFrame, false);
            SetGraphicShown(bannerLabel, false);
            if (bannerPortraitMask != null)
            {
                // No dejar ArtImage.enabled=false de forma pegajosa: Apply/Prepare lo reactivan.
                if (bannerPortraitMask.ArtImage != null)
                    bannerPortraitMask.ArtImage.sprite = null;
                bannerPortraitMask.gameObject.SetActive(false);
            }
        }

        private static SuperCaidaBannerView ResolveBannerView(MatchUiRefs ui, RectTransform fxRoot)
        {
            if (ui != null && ui.FxSuperCaidaBanner != null)
                return ui.FxSuperCaidaBanner;
            if (fxRoot == null) return null;
            SuperCaidaBannerView nested = fxRoot.GetComponentInChildren<SuperCaidaBannerView>(true);
            if (nested != null) return nested;
            Transform t = fxRoot.Find("SuperCaidaBanner");
            return t != null ? t.GetComponent<SuperCaidaBannerView>() : null;
        }

        private static CharacterPortraitMaskView ResolveBannerMask(MatchUiRefs ui, Image bannerPortrait)
        {
            if (ui != null && ui.FxBannerPortraitMask != null)
                return ui.FxBannerPortraitMask;
            if (bannerPortrait == null) return null;
            CharacterPortraitMaskView onSelf = bannerPortrait.GetComponent<CharacterPortraitMaskView>();
            if (onSelf != null) return onSelf;
            Transform child = bannerPortrait.transform.Find("Banner Mask");
            return child != null ? child.GetComponent<CharacterPortraitMaskView>() : null;
        }

        private void HideAll()
        {
            ClearImpactFlash();
            HideBanner();
            SetGraphicShown(vfxImage, false);
            SetGraphicShown(limpiaLabel, false);
            ClearLimpiaParticles();
        }

        private void EnsureLimpiaPool(int count)
        {
            while (limpiaParticles.Count < count)
            {
                Image img = CreateImage(limpiaRoot, "Limpia Particle " + limpiaParticles.Count, new Vector2(0.5f, 0.5f), new Vector2(200f, 200f));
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
                slot.enabled = true;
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

        private float FrameDuration(bool superCaida)
        {
            float defaultFps = superCaida
                ? MatchFxMath.DefaultSuperCaidaFrameFps
                : MatchFxMath.DefaultCaidaFrameFps;
            float configuredFps = settings == null
                ? defaultFps
                : superCaida
                    ? settings.FxSuperCaidaFrameFps
                    : settings.FxCaidaFrameFps;
            float fps = configuredFps > 0f ? configuredFps : defaultFps;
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

        /// <summary>Solo partículas limpia efímeras (excepción documentada).</summary>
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
    }
}
