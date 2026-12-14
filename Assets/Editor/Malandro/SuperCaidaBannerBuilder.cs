using System.Collections.Generic;
using Malandro.Content;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Editor
{
    /// <summary>
    /// Construye SuperCaidaBanner.prefab y lo anida en MatchCanvas (FX Overlay).
    /// </summary>
    public static class SuperCaidaBannerBuilder
    {
        public const string BannerPrefabPath = "Assets/Malandro/Prefabs/Combat/SuperCaidaBanner.prefab";
        public const string CanvasPrefabPath = "Assets/Malandro/Prefabs/Combat/MatchCanvas.prefab";
        public const string BannerMaskPath = "Assets/Malandro/Content/Masks/SuperCaidaBannerMask.asset";
        public const string CaidaBgPath = "Assets/Art/VFX/Banners/caida/CAIDA_BG.png";
        public const string CaidaFramePath = "Assets/Art/VFX/Banners/caida/CAIDA_FRAME.png";
        public const string TioCharacterPath = "Assets/Characters/Tio_borracho/Tio_borracho.asset";
        public const string LibraryPath = "Assets/Resources/Malandro/MatchPresentationLibrary.asset";

        public static void EnsureEditable()
        {
            ConfigureCaidaBannerSprites();
            MaskDefinition bannerMask = EnsureBannerMaskAsset();
            MatchPresentationLibrary library = WireLibrary(bannerMask);
            EnsureTioFraming(bannerMask);
            CharacterDefinition tio = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(TioCharacterPath);

            EnsureBannerPrefabAsset(library, bannerMask, tio);
            NestBannerInMatchCanvas(library, tio);

            AssetDatabase.SaveAssets();
            Debug.Log(
                "SuperCaidaBannerBuilder: listo. Abrí "
                + BannerPrefabPath
                + " en Prefab Mode para editar BG/Mask/Label/Frame.");
        }

        private static void NestBannerInMatchCanvas(
            MatchPresentationLibrary library,
            CharacterDefinition tio)
        {
            GameObject canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabPath);
            if (canvasPrefab == null)
            {
                Debug.LogError("Falta MatchCanvas.prefab.");
                return;
            }

            string path = AssetDatabase.GetAssetPath(canvasPrefab);
            GameObject rootGo = PrefabUtility.LoadPrefabContents(path);
            try
            {
                MatchUiRefs refs = rootGo.GetComponent<MatchUiRefs>();
                if (refs == null)
                {
                    Debug.LogError("MatchCanvas sin MatchUiRefs.");
                    return;
                }

                RectTransform fxRoot = refs.FxOverlayRoot;
                if (fxRoot == null)
                {
                    Transform t = rootGo.transform.Find("FX Overlay");
                    fxRoot = t as RectTransform;
                    refs.FxOverlayRoot = fxRoot;
                }

                if (fxRoot == null)
                {
                    Debug.LogError("MatchCanvas sin FX Overlay.");
                    return;
                }

                RemoveOrphanInlineBannerChildren(fxRoot);
                SuperCaidaBannerView nested = EnsureNestedInstance(fxRoot);
                WireRefs(refs, nested);
                EnsureFxOverlaySortingCanvas(fxRoot, refs);

                CanvasGroup fxGroup = fxRoot.GetComponent<CanvasGroup>();
                if (fxGroup == null) fxGroup = fxRoot.gameObject.AddComponent<CanvasGroup>();
                fxGroup.alpha = 0f;
                fxGroup.blocksRaycasts = false;
                fxGroup.interactable = false;

                // Conserva FX Debug Menu ya cableado (F5); solo refresca library/preview.
                if (refs.FxDebugMenu != null)
                {
                    refs.FxDebugMenu.Library = library;
                    if (refs.FxDebugMenu.PreviewCharacter == null)
                        refs.FxDebugMenu.PreviewCharacter = tio;
                    EditorUtility.SetDirty(refs.FxDebugMenu);
                }

                EditorUtility.SetDirty(refs);
                PrefabUtility.SaveAsPrefabAsset(rootGo, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rootGo);
            }
        }

        private static SuperCaidaBannerView EnsureBannerPrefabAsset(
            MatchPresentationLibrary library,
            MaskDefinition bannerMask,
            CharacterDefinition tio)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(BannerPrefabPath);
            GameObject rootGo;
            bool loadedContents = false;

            if (existing != null)
            {
                rootGo = PrefabUtility.LoadPrefabContents(BannerPrefabPath);
                loadedContents = true;
            }
            else
            {
                rootGo = new GameObject("SuperCaidaBanner", typeof(RectTransform));
            }

            try
            {
                RectTransform rootRt = rootGo.GetComponent<RectTransform>();
                CanvasGroup group = rootGo.GetComponent<CanvasGroup>();
                if (group == null) group = rootGo.AddComponent<CanvasGroup>();
                group.alpha = 1f;
                // Prefab Mode necesita blocksRaycasts para pick en Scene; Play lo apaga OnEnable.
                group.blocksRaycasts = true;
                group.interactable = true;

                SuperCaidaBannerView view = rootGo.GetComponent<SuperCaidaBannerView>();
                if (view == null) view = rootGo.AddComponent<SuperCaidaBannerView>();
                view.Group = group;
                view.UseDesignSize = true;
                if (view.DesignSize.x < 1f || view.DesignSize.y < 1f)
                    view.DesignSize = new Vector2(MatchFxMath.RefWidth, MatchFxMath.RefHeight);
                // DesignSize centrado: Prefab Mode y Play comparten el mismo rect de máscara.
                view.ApplyDesignSizeAndLayerOrder();
                // Reaplicar root por si Apply corrió antes de wirear capas.
                rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.5f);
                rootRt.pivot = new Vector2(0.5f, 0.5f);
                rootRt.sizeDelta = view.DesignSize;
                rootRt.anchoredPosition = Vector2.zero;
                rootRt.localScale = Vector3.one;

                Sprite bgSprite = library != null && library.SuperCaidaBanner != null
                    ? library.SuperCaidaBanner.Background
                    : AssetDatabase.LoadAssetAtPath<Sprite>(CaidaBgPath);
                Sprite frameSprite = library != null && library.SuperCaidaBanner != null
                    ? library.SuperCaidaBanner.Frame
                    : AssetDatabase.LoadAssetAtPath<Sprite>(CaidaFramePath);

                view.Background = EnsureImage(rootRt, "Banner BG", bgSprite, Color.white, false);
                view.Portrait = EnsureImage(
                    rootRt, "Banner Portrait", null, new Color(1f, 1f, 1f, 0f), false);
                view.Frame = EnsureImage(rootRt, "Banner Frame", frameSprite, Color.white, false);
                view.Label = EnsureLabel(rootRt);
                view.PortraitMask = EnsurePortraitMask(view.Portrait, bannerMask, tio);
                view.EnsureEditModePicking();

                // BG atrás → Label → Portrait (sobre el texto) → Frame arriba.
                if (view.Background != null) view.Background.transform.SetSiblingIndex(0);
                if (view.Label != null) view.Label.transform.SetSiblingIndex(1);
                if (view.Portrait != null) view.Portrait.transform.SetSiblingIndex(2);
                if (view.Frame != null) view.Frame.transform.SetAsLastSibling();

                if (view.PortraitMask != null)
                    view.PortraitMask.RefreshPreview();

                EditorUtility.SetDirty(view);
                PrefabUtility.SaveAsPrefabAsset(rootGo, BannerPrefabPath);
            }
            finally
            {
                if (loadedContents)
                    PrefabUtility.UnloadPrefabContents(rootGo);
                else
                    Object.DestroyImmediate(rootGo);
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BannerPrefabPath);
            return prefab != null ? prefab.GetComponent<SuperCaidaBannerView>() : null;
        }

        private static Image EnsureImage(
            RectTransform parent, string name, Sprite sprite, Color color, bool preserveAspect)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null
                ? existing.gameObject
                : new GameObject(name, typeof(RectTransform));
            if (existing == null) go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            if (existing == null || (rt.anchorMin == rt.anchorMax && rt.sizeDelta == Vector2.zero
                                     && name != "Banner Label"))
            {
                // Stretch full — no pisar si ya hay anchors custom distintos de default vacío.
            }

            if (existing == null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            Image img = go.GetComponent<Image>();
            if (img == null) img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = preserveAspect;
            img.raycastTarget = true; // Prefab Mode Scene pick
            img.enabled = true;
            go.SetActive(true);
            return img;
        }

        private static Text EnsureLabel(RectTransform parent)
        {
            const string name = "Banner Label";
            Transform existing = parent.Find(name);
            GameObject go = existing != null
                ? existing.gameObject
                : new GameObject(name, typeof(RectTransform));
            if (existing == null) go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            if (existing == null)
            {
                rt.anchorMin = new Vector2(1f, 0.5f);
                rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-80f, 0f);
                rt.sizeDelta = new Vector2(900f, 220f);
            }

            Text label = go.GetComponent<Text>();
            if (label == null) label = go.AddComponent<Text>();
            if (string.IsNullOrEmpty(label.text))
                label.text = MatchFxMath.TitleSuperCaida;
            if (label.font == null)
            {
                Font bangers = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/Bangers-Custom.ttf");
                if (bangers != null) label.font = bangers;
            }

            if (label.fontSize <= 0) label.fontSize = 72;
            label.alignment = TextAnchor.MiddleRight;
            label.color = Color.white;
            label.raycastTarget = true; // Prefab Mode Scene pick
            label.enabled = true;
            go.SetActive(true);
            return label;
        }

        private static CharacterPortraitMaskView EnsurePortraitMask(
            Image bannerPortrait,
            MaskDefinition bannerMask,
            CharacterDefinition previewCharacter)
        {
            if (bannerPortrait == null) return null;
            RectTransform portraitRt = bannerPortrait.rectTransform;
            const string maskName = "Banner Mask";
            Transform existing = portraitRt.Find(maskName);
            GameObject maskGo = existing != null
                ? existing.gameObject
                : new GameObject(maskName, typeof(RectTransform));
            if (existing == null)
            {
                maskGo.transform.SetParent(portraitRt, false);
                maskGo.transform.SetSiblingIndex(0);
            }

            RectTransform maskRt = maskGo.GetComponent<RectTransform>();
            if (existing == null)
            {
                maskRt.anchorMin = new Vector2(0.08f, 0.12f);
                maskRt.anchorMax = new Vector2(0.48f, 0.88f);
                maskRt.pivot = new Vector2(0.5f, 0.5f);
                maskRt.offsetMin = Vector2.zero;
                maskRt.offsetMax = Vector2.zero;
            }

            Image maskImage = maskGo.GetComponent<Image>();
            if (maskImage == null) maskImage = maskGo.AddComponent<Image>();
            maskImage.raycastTarget = true;
            maskImage.color = Color.white;
            maskImage.preserveAspect = false;
            if (bannerMask != null && bannerMask.ResolvedMaskSprite != null)
                maskImage.sprite = bannerMask.ResolvedMaskSprite;

            Mask uiMask = maskGo.GetComponent<Mask>();
            if (uiMask == null) uiMask = maskGo.AddComponent<Mask>();
            uiMask.showMaskGraphic = false;

            CharacterPortraitMaskView view = maskGo.GetComponent<CharacterPortraitMaskView>();
            if (view == null) view = maskGo.AddComponent<CharacterPortraitMaskView>();
            view.MaskRoot = maskRt;
            view.MaskImage = maskImage;
            view.UiMask = uiMask;
            view.DefaultMask = bannerMask;
            view.PreviewCharacter = previewCharacter;
            view.PreviewSituation = CharacterArtSituation.SuperCaida;
            view.CoverMask = true;

            SerializedObject so = new SerializedObject(view);
            so.FindProperty("hideLegacyPortraitWhenActive").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            Transform artT = maskRt.Find("Art");
            GameObject artGo = artT != null
                ? artT.gameObject
                : new GameObject("Art", typeof(RectTransform));
            if (artT == null) artGo.transform.SetParent(maskRt, false);

            RectTransform artRt = artGo.GetComponent<RectTransform>();
            if (artT == null)
            {
                artRt.anchorMin = artRt.anchorMax = new Vector2(0.5f, 0.5f);
                artRt.pivot = new Vector2(0.5f, 0.5f);
                artRt.anchoredPosition = Vector2.zero;
                artRt.sizeDelta = new Vector2(720f, 900f);
                artRt.localScale = Vector3.one;
            }

            Image artImage = artGo.GetComponent<Image>();
            if (artImage == null) artImage = artGo.AddComponent<Image>();
            artImage.raycastTarget = true;
            artImage.preserveAspect = true;
            artImage.maskable = true;

            view.ArtRect = artRt;
            view.ArtImage = artImage;
            maskGo.SetActive(true);
            return view;
        }

        private static void RemoveOrphanInlineBannerChildren(RectTransform fxRoot)
        {
            string[] orphanNames = { "Banner BG", "Banner Portrait", "Banner Frame", "Banner Label" };
            for (int i = 0; i < orphanNames.Length; i++)
            {
                Transform t = fxRoot.Find(orphanNames[i]);
                if (t != null && t.parent == fxRoot)
                    Object.DestroyImmediate(t.gameObject);
            }
        }

        private static SuperCaidaBannerView EnsureNestedInstance(RectTransform fxRoot)
        {
            SuperCaidaBannerView existing = fxRoot.GetComponentInChildren<SuperCaidaBannerView>(true);
            if (existing != null)
            {
                existing.transform.SetSiblingIndex(0);
                return existing;
            }

            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(BannerPrefabPath);
            if (source == null)
            {
                Debug.LogError("Falta SuperCaidaBanner.prefab");
                return null;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(source, fxRoot) as GameObject;
            if (instance == null) return null;
            instance.name = "SuperCaidaBanner";
            instance.transform.SetSiblingIndex(0);

            RectTransform rt = instance.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            return instance.GetComponent<SuperCaidaBannerView>();
        }

        private static void WireRefs(MatchUiRefs refs, SuperCaidaBannerView banner)
        {
            if (refs == null || banner == null) return;
            refs.FxSuperCaidaBanner = banner;
            refs.FxBannerBg = banner.Background;
            refs.FxBannerPortrait = banner.Portrait;
            refs.FxBannerPortraitMask = banner.PortraitMask;
            refs.FxBannerFrame = banner.Frame;
            refs.FxBannerLabel = banner.Label;
        }

        /// <summary>
        /// Canvas Override Sorting en FX Overlay (banner sobre Pile Us/Them / HUD).
        /// Editable: MatchFxOverlayRootView.SortingOrder en el Inspector.
        /// </summary>
        private static void EnsureFxOverlaySortingCanvas(RectTransform fxRoot, MatchUiRefs refs)
        {
            if (fxRoot == null) return;
            Canvas canvas = fxRoot.GetComponent<Canvas>();
            if (canvas == null) canvas = fxRoot.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            if (canvas.sortingOrder < MatchFxMath.DefaultFxOverlaySortingOrder)
                canvas.sortingOrder = MatchFxMath.DefaultFxOverlaySortingOrder;

            if (fxRoot.GetComponent<GraphicRaycaster>() == null)
                fxRoot.gameObject.AddComponent<GraphicRaycaster>();

            MatchFxOverlayRootView layer = fxRoot.GetComponent<MatchFxOverlayRootView>();
            if (layer == null) layer = fxRoot.gameObject.AddComponent<MatchFxOverlayRootView>();
            layer.OverlayCanvas = canvas;
            layer.OverrideSorting = true;
            if (layer.SortingOrder < MatchFxMath.DefaultFxOverlaySortingOrder)
                layer.SortingOrder = MatchFxMath.DefaultFxOverlaySortingOrder;
            layer.ApplySorting();

            if (refs != null)
                refs.FxOverlayLayer = layer;

            // Hermano al frente (antes del Cursor) por si Override Sorting se apaga.
            Transform parent = fxRoot.parent;
            if (parent != null)
            {
                int cursorIdx = -1;
                for (int i = 0; i < parent.childCount; i++)
                {
                    if (parent.GetChild(i).name == "Cursor")
                    {
                        cursorIdx = i;
                        break;
                    }
                }

                if (cursorIdx >= 0)
                    fxRoot.SetSiblingIndex(Mathf.Max(0, cursorIdx));
                else
                    fxRoot.SetAsLastSibling();
            }

            EditorUtility.SetDirty(fxRoot.gameObject);
            EditorUtility.SetDirty(layer);
            EditorUtility.SetDirty(canvas);
        }

        private static void ConfigureCaidaBannerSprites()
        {
            string[] paths = { CaidaBgPath, CaidaFramePath };
            for (int i = 0; i < paths.Length; i++)
            {
                TextureImporter importer = AssetImporter.GetAtPath(paths[i]) as TextureImporter;
                if (importer == null) continue;
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }

                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }

                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }

                if (importer.maxTextureSize < 4096)
                {
                    importer.maxTextureSize = 4096;
                    changed = true;
                }

                if (changed) importer.SaveAndReimport();
            }
        }

        private const string BannerMaskSpritePath =
            "Assets/Art/VFX/Banners/caida/super_caida_banner_mask.png";

        private static MaskDefinition EnsureBannerMaskAsset()
        {
            MaskDefinition mask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(BannerMaskPath);
            if (mask == null)
            {
                mask = ScriptableObject.CreateInstance<MaskDefinition>();
                AssetDatabase.CreateAsset(mask, BannerMaskPath);
            }

            // Sprite PNG persistido: Mask UI necesita sprite para recortar en Prefab Mode.
            Sprite alpha = AssetDatabase.LoadAssetAtPath<Sprite>(BannerMaskSpritePath);
            mask.SourceKind = MaskSourceKind.SpriteAlpha;
            mask.AlphaMaskSprite = alpha;
            mask.GenWidth = 720f;
            mask.GenHeight = 900f;
            mask.GenCornerRadius = 48f;
            mask.GenPixelsPerUnit = 1f;
            EditorUtility.SetDirty(mask);
            return mask;
        }

        private static MatchPresentationLibrary WireLibrary(MaskDefinition bannerMask)
        {
            MatchPresentationLibrary library =
                AssetDatabase.LoadAssetAtPath<MatchPresentationLibrary>(LibraryPath);
            if (library == null) return null;

            Sprite bg = AssetDatabase.LoadAssetAtPath<Sprite>(CaidaBgPath);
            Sprite frame = AssetDatabase.LoadAssetAtPath<Sprite>(CaidaFramePath);

            if (library.SuperCaidaBanner == null)
                library.SuperCaidaBanner = new MatchBannerSet();
            library.SuperCaidaBanner.Background = bg;
            library.SuperCaidaBanner.Frame = frame;
            library.SuperCaidaBanner.Mask = bannerMask;
            if (string.IsNullOrEmpty(library.SuperCaidaBanner.DefaultTitle))
                library.SuperCaidaBanner.DefaultTitle = MatchFxMath.TitleSuperCaida;

            if (library.CaidaBanner == null)
                library.CaidaBanner = new MatchBannerSet();

            library.BannerBg = null;
            library.BannerFrame = null;
            library.BannerPlayer = null;
            library.BannerPartner = null;
            library.BannerRivalA = null;
            library.BannerRivalB = null;
            library.BannerGeneric = null;
            if (library.Player != null) library.Player.KnockdownBanner = null;
            if (library.Partner != null) library.Partner.KnockdownBanner = null;
            if (library.RivalA != null) library.RivalA.KnockdownBanner = null;
            if (library.RivalB != null) library.RivalB.KnockdownBanner = null;
            library.CharacterBanners = System.Array.Empty<CharacterBannerEntry>();

            EditorUtility.SetDirty(library);
            return library;
        }

        private static void EnsureTioFraming(MaskDefinition bannerMask)
        {
            CharacterDefinition tio = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(TioCharacterPath);
            if (tio == null || bannerMask == null) return;

            tio.KnockdownBanner = null;
            CharacterMaskFraming existing = CharacterArtResolve.FindFraming(
                tio, bannerMask, CharacterArtSituation.SuperCaida);
            if (existing != null)
            {
                EditorUtility.SetDirty(tio);
                return;
            }

            List<CharacterMaskFraming> list = new List<CharacterMaskFraming>();
            if (tio.MaskFramings != null)
                list.AddRange(tio.MaskFramings);
            list.Add(new CharacterMaskFraming
            {
                Mask = bannerMask,
                Situation = CharacterArtSituation.SuperCaida,
                Offset = Vector2.zero,
                Zoom = 1f,
                RotationDegrees = 0f,
                FlipHorizontal = false,
                FlipVertical = false
            });
            tio.MaskFramings = list.ToArray();
            EditorUtility.SetDirty(tio);
        }
    }
}
