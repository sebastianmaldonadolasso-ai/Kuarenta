using Malandro.Content;
using Malandro.Flow;
using Malandro.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Malandro.Editor
{
    /// <summary>
    /// Arma la primera versión de la pantalla VS. No mueve otras escenas.
    /// </summary>
    public static class VersusScreenBuilder
    {
        private const string ScenePath = "Assets/Scenes/VS.unity";
        private const string Art = "Assets/Art/UI/versus_screen/";

        [MenuItem("Malandro/VS/Crear pantalla")]
        public static void BuildFromMenu()
        {
            Build(true);
        }

        public static string Build(bool save)
        {
            if (EditorApplication.isPlaying)
                return "playing";

            ImportSprites();

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Transform canvas = FindCanvas();
            if (canvas == null)
                return "missing-canvas";

            ClearOld(canvas);

            Font font = LoadFont();
            MaskDefinition photoMask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(
                "Assets/Malandro/Content/Masks/TeamPhotoMask.asset");
            MaskDefinition itemMask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(
                "Assets/Malandro/Content/Masks/ItemIconRoundedRect.asset");
            Material clip = AssetDatabase.LoadAssetAtPath<Material>(
                AssetDatabase.GUIDToAssetPath("c4e8a1b29d7f4e6a8c0d2f4b6a8e1357"));
            MaskDefinition memberMask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(
                "Assets/Malandro/Content/Masks/PortraitRoundedRect.asset");

            Image background = CreateImage(canvas, "Background", LoadSprite(Art + "background.png"), true);
            Stretch(background.rectTransform);

            Text title = CreateLabel(canvas, "Title", font, "VS",
                "VS", "VS", "VS", "VS",
                new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(800f, 180f), 140);

            TeamPhotoMaskView playerPhoto;
            Image playerBg;
            Text playerName;
            LocalizedUiText playerCopy;
            CreateSide(canvas, "Player", false, font, photoMask, clip, memberMask,
                LoadSprite(Art + "team/background1.png"), LoadSprite(Art + "team/frame.png"),
                new Vector2(-1180f, 40f), out playerPhoto, out playerBg, out playerName, out playerCopy);

            TeamPhotoMaskView rivalPhoto;
            Image rivalBg;
            Text rivalName;
            LocalizedUiText rivalCopy;
            CreateSide(canvas, "Rival", true, font, photoMask, clip, memberMask,
                LoadSprite(Art + "rivals/background.png"), LoadSprite(Art + "rivals/frame.png"),
                new Vector2(1180f, 40f), out rivalPhoto, out rivalBg, out rivalName, out rivalCopy);

            VersusItemView[] playerItems = CreateItemColumn(canvas, "Player Items", new Vector2(-1760f, 220f), itemMask,
                LoadSprite(Art + "items/frame.png"), LoadSprite(Art + "items/frame_off.png"), 2);
            VersusItemView[] playerAmulets = CreateItemColumn(canvas, "Player Amulets", new Vector2(-1760f, -280f), itemMask,
                LoadSprite(Art + "items/frame.png"), LoadSprite(Art + "items/frame_off.png"), 5);
            VersusItemView[] rivalItems = CreateItemColumn(canvas, "Rival Items", new Vector2(1760f, 220f), itemMask,
                LoadSprite(Art + "items/frame.png"), LoadSprite(Art + "items/frame_off.png"), 2);
            VersusItemView[] rivalAmulets = CreateItemColumn(canvas, "Rival Amulets", new Vector2(1760f, -280f), itemMask,
                LoadSprite(Art + "items/frame.png"), LoadSprite(Art + "items/frame_off.png"), 5);

            Image deckCard = CreateImage(canvas, "Deck Card", null, false);
            RectTransform deckCardRt = deckCard.rectTransform;
            deckCardRt.anchorMin = deckCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            deckCardRt.anchoredPosition = new Vector2(0f, 40f);
            deckCardRt.sizeDelta = new Vector2(420f, 620f);
            deckCard.preserveAspect = true;

            Image deckFrame = CreateImage(canvas, "Deck Frame", LoadSprite(Art + "deck/deck_frame.png"), false);
            RectTransform deckFrameRt = deckFrame.rectTransform;
            deckFrameRt.anchorMin = deckFrameRt.anchorMax = new Vector2(0.5f, 0.5f);
            deckFrameRt.anchoredPosition = new Vector2(0f, 40f);
            deckFrameRt.sizeDelta = new Vector2(667f, 667f);
            deckFrame.preserveAspect = true;

            Button play = CreatePlay(canvas, font, LoadSprite(Art + "deck/deck_button.png"));

            VersusScreen screen = canvas.GetComponent<VersusScreen>();
            if (screen == null)
                screen = canvas.gameObject.AddComponent<VersusScreen>();
            screen.Background = background;
            screen.PlayerPhoto = playerPhoto;
            screen.RivalPhoto = rivalPhoto;
            screen.PlayerBackground = playerBg;
            screen.RivalBackground = rivalBg;
            screen.PlayerName = playerName;
            screen.PlayerNameCopy = playerCopy;
            screen.RivalName = rivalName;
            screen.RivalNameCopy = rivalCopy;
            screen.PlayerItems = playerItems;
            screen.PlayerAmulets = playerAmulets;
            screen.RivalItems = rivalItems;
            screen.RivalAmulets = rivalAmulets;
            screen.DeckCard = deckCard;
            screen.DeckFrame = deckFrame;
            screen.PlayButton = play;
            screen.BorbotonesBackground = LoadSprite(Art + "team/background1.png");
            screen.PcerdosBackground = LoadSprite(Art + "team/background2.png");
            screen.PreviewPlayer = AssetDatabase.LoadAssetAtPath<TeamDefinition>(
                "Assets/Teams/Los_Borbotones/Los Borbotones.asset");
            screen.PreviewRival = AssetDatabase.LoadAssetAtPath<TeamDefinition>(
                "Assets/Teams/PCerdos/PCerdos.asset");
            screen.MatchScene = "MalandroMatch";
            screen.Refresh();

            EditorUtility.SetDirty(screen);
            EditorSceneManager.MarkSceneDirty(scene);
            if (save)
                EditorSceneManager.SaveScene(scene);
            return "built";
        }

        private static void CreateSide(
            Transform canvas, string name, bool rival, Font font,
            MaskDefinition photoMask, Material clip, MaskDefinition memberMask,
            Sprite backgroundSprite, Sprite frameSprite, Vector2 pos,
            out TeamPhotoMaskView photo, out Image background, out Text nameText, out LocalizedUiText nameCopy)
        {
            GameObject root = CreateUi(name, canvas);
            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.anchoredPosition = pos;
            rootRt.sizeDelta = new Vector2(900f, 1180f);

            background = CreateImage(root.transform, "Background", backgroundSprite, false);
            RectTransform bgRt = background.rectTransform;
            bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 0.5f);
            bgRt.anchoredPosition = new Vector2(0f, 70f);
            bgRt.sizeDelta = new Vector2(780f, 900f);
            background.preserveAspect = true;

            photo = CreatePhoto(root.transform, photoMask, clip, memberMask);
            RectTransform photoRt = photo.transform as RectTransform;
            photoRt.anchorMin = photoRt.anchorMax = new Vector2(0.5f, 0.5f);
            photoRt.anchoredPosition = new Vector2(0f, 70f);
            photoRt.sizeDelta = new Vector2(700f, 820f);

            Image frame = CreateImage(root.transform, "Frame", frameSprite, false);
            RectTransform frameRt = frame.rectTransform;
            frameRt.anchorMin = frameRt.anchorMax = new Vector2(0.5f, 0.5f);
            frameRt.anchoredPosition = new Vector2(0f, 70f);
            frameRt.sizeDelta = new Vector2(820f, 946f);
            frame.preserveAspect = true;

            string placeholder = rival ? "Rival" : "Equipo";
            nameText = CreateLabel(root.transform, "Name", font, placeholder,
                placeholder, placeholder, placeholder, placeholder,
                new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(860f, 110f), 56);
            nameCopy = nameText.GetComponent<LocalizedUiText>();
        }

        private static TeamPhotoMaskView CreatePhoto(
            Transform parent, MaskDefinition photoMask, Material clip, MaskDefinition memberMask)
        {
            GameObject maskGo = CreateUi("Team Photo Mask", parent);
            RectTransform maskRt = maskGo.GetComponent<RectTransform>();
            maskRt.anchorMin = maskRt.anchorMax = new Vector2(0.5f, 0.5f);
            maskRt.sizeDelta = new Vector2(700f, 820f);
            Image maskImg = maskGo.AddComponent<Image>();
            maskImg.color = new Color(1f, 1f, 1f, 0f);
            maskImg.raycastTarget = false;
            Mask uiMask = maskGo.AddComponent<Mask>();
            uiMask.showMaskGraphic = false;
            uiMask.enabled = false;
            maskGo.AddComponent<RectMask2D>();

            CharacterPortraitMaskView memberA = CreateMember(maskGo.transform, "Member A", new Vector2(-160f, 0f), memberMask);
            CharacterPortraitMaskView memberB = CreateMember(maskGo.transform, "Member B", new Vector2(160f, 0f), memberMask);

            TeamPhotoMaskView photo = maskGo.AddComponent<TeamPhotoMaskView>();
            photo.MaskRoot = maskRt;
            photo.MaskImage = maskImg;
            photo.UiMask = uiMask;
            photo.RectClip = maskGo.GetComponent<RectMask2D>();
            photo.PhotoMask = photoMask;
            photo.PortraitClipMaterial = clip;
            photo.CoverMask = true;
            photo.MemberA = new CharacterPortraitMaskViewRef { View = memberA };
            photo.MemberB = new CharacterPortraitMaskViewRef { View = memberB };
            return photo;
        }

        private static CharacterPortraitMaskView CreateMember(
            Transform parent, string name, Vector2 pos, MaskDefinition memberMask)
        {
            GameObject go = CreateUi(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(340f, 760f);
            Image maskImg = go.AddComponent<Image>();
            maskImg.raycastTarget = false;
            maskImg.enabled = false;
            Mask uiMask = go.AddComponent<Mask>();
            uiMask.showMaskGraphic = false;
            uiMask.enabled = false;

            GameObject art = CreateUi("Art", go.transform);
            RectTransform artRt = art.GetComponent<RectTransform>();
            artRt.anchorMin = artRt.anchorMax = new Vector2(0.5f, 0.5f);
            artRt.sizeDelta = new Vector2(340f, 760f);
            Image artImg = art.AddComponent<Image>();
            artImg.raycastTarget = false;
            artImg.preserveAspect = true;

            CharacterPortraitMaskView view = go.AddComponent<CharacterPortraitMaskView>();
            view.MaskRoot = rt;
            view.MaskImage = maskImg;
            view.UiMask = uiMask;
            view.ArtRect = artRt;
            view.ArtImage = artImg;
            view.DefaultMask = memberMask;
            view.CoverMask = true;
            return view;
        }

        private static VersusItemView[] CreateItemColumn(
            Transform canvas, string name, Vector2 pos, MaskDefinition itemMask,
            Sprite frame, Sprite frameOff, int count)
        {
            GameObject root = CreateUi(name, canvas);
            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.anchoredPosition = pos;
            rootRt.sizeDelta = new Vector2(280f, count * 150f);

            var views = new VersusItemView[count];
            float top = (count - 1) * 75f;
            for (int i = 0; i < count; i++)
            {
                views[i] = CreateItem(root.transform, "Slot " + i, new Vector2(0f, top - i * 150f), itemMask, frame, frameOff);
            }
            return views;
        }

        private static VersusItemView CreateItem(
            Transform parent, string name, Vector2 pos, MaskDefinition itemMask, Sprite frame, Sprite frameOff)
        {
            GameObject go = CreateUi(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(140f, 140f);

            GameObject maskGo = CreateUi("Item Mask", go.transform);
            RectTransform maskRt = maskGo.GetComponent<RectTransform>();
            maskRt.anchorMin = maskRt.anchorMax = new Vector2(0.5f, 0.5f);
            maskRt.sizeDelta = new Vector2(112f, 112f);
            Image maskImg = maskGo.AddComponent<Image>();
            maskImg.raycastTarget = false;
            Mask uiMask = maskGo.AddComponent<Mask>();
            uiMask.showMaskGraphic = false;

            Image tier = CreateImage(maskGo.transform, "Tier Base", null, true);
            tier.preserveAspect = true;
            Image art = CreateImage(maskGo.transform, "Art", null, false);
            art.rectTransform.sizeDelta = new Vector2(112f, 112f);
            art.preserveAspect = true;

            Image frameImg = CreateImage(go.transform, "Frame", frame, true);
            frameImg.preserveAspect = true;
            Image offImg = CreateImage(go.transform, "Frame Off", frameOff, true);
            offImg.preserveAspect = true;
            offImg.gameObject.SetActive(false);

            VersusItemView view = go.AddComponent<VersusItemView>();
            view.TierBaseImage = tier;
            view.ArtImage = art;
            view.FrameImage = frameImg;
            view.FrameOffImage = offImg;
            view.DefaultMask = itemMask;
            view.MaskRoot = maskRt;
            view.MaskImage = maskImg;
            view.UiMask = uiMask;
            return view;
        }

        private static Button CreatePlay(Transform canvas, Font font, Sprite buttonSprite)
        {
            GameObject go = CreateUi("JUGAR", canvas);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 70f);
            rt.sizeDelta = new Vector2(577f, 190f);
            Image img = go.AddComponent<Image>();
            img.sprite = buttonSprite;
            img.color = Color.white;
            img.preserveAspect = true;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = img;
            CreateLabel(go.transform, "Label", font, "JUGAR",
                "PLAY", "JOUER", "JUGAR", "JOGAR",
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 140f), 64);
            return button;
        }

        private static void ClearOld(Transform canvas)
        {
            for (int i = canvas.childCount - 1; i >= 0; i--)
            {
                Transform child = canvas.GetChild(i);
                if (child == null) continue;
                Object.DestroyImmediate(child.gameObject);
            }
        }

        private static Transform FindCanvas()
        {
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] != null && canvases[i].name == "FlowCanvas")
                    return canvases[i].transform;
            }
            return null;
        }

        private static void ImportSprites()
        {
            AssetDatabase.Refresh();
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/UI/versus_screen" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                bool dirty = importer.textureType != TextureImporterType.Sprite
                    || importer.spriteImportMode != SpriteImportMode.Single
                    || importer.mipmapEnabled
                    || !importer.alphaIsTransparency;
                if (!dirty) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        private static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, bool stretch)
        {
            GameObject go = CreateUi(name, parent);
            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.raycastTarget = false;
            image.enabled = sprite != null || name == "Deck Card" || name == "Tier Base" || name == "Art";
            if (stretch)
                Stretch(go.GetComponent<RectTransform>());
            return image;
        }

        private static Text CreateLabel(
            Transform parent, string name, Font font, string visible,
            string en, string fr, string es, string pt,
            Vector2 anchor, Vector2 pos, Vector2 size, int fontSize)
        {
            GameObject go = CreateUi(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = visible;
            LocalizedUiText loc = go.AddComponent<LocalizedUiText>();
            loc.Target = text;
            loc.Copy = new LocalizedText4
            {
                English = en,
                French = fr,
                Spanish = es,
                Portuguese = pt
            };
            loc.Apply();
            return text;
        }

        private static GameObject CreateUi(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        private static Font LoadFont()
        {
            string path = AssetDatabase.GUIDToAssetPath("7f3b434cbeb3ce944a9a55ca75ee661f");
            Font font = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Font>(path);
            if (font != null) return font;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
