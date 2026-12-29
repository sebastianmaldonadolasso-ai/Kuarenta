using Malandro.Content;
using Malandro.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Malandro.Editor
{
    /// <summary>
    /// Crea Assets/Scenes/Reward.unity. No toca VS ni el encuadre de portraits.
    /// </summary>
    public static class RewardScreenBuilder
    {
        private const string ScenePath = "Assets/Scenes/Reward.unity";

        [MenuItem("Malandro/Reward/Crear pantalla")]
        public static void BuildFromMenu()
        {
            Build(true);
        }

        public static string Build(bool save)
        {
            if (EditorApplication.isPlaying)
                return "playing";

            AssetDatabase.ImportAsset("Assets/Art/UI/reward_screen/sucres.png", ImportAssetOptions.ForceUpdate);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Font font = LoadFont();

            GameObject cameraGo = new GameObject("Main Camera");
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;
            cameraGo.tag = "MainCamera";
            cameraGo.AddComponent<AudioListener>();

            GameObject eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<EventSystem>();
            eventGo.AddComponent<InputSystemUIInputModule>();

            GameObject canvasGo = new GameObject("FlowCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(3840f, 2160f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RewardScreen screen = canvasGo.AddComponent<RewardScreen>();

            Image background = CreateImage("Background", canvasGo.transform, LoadSprite("Assets/Art/UI/reward_screen/background.png"));
            Stretch(background.rectTransform);
            background.raycastTarget = false;

            RectTransform portraitRoot = CreateUi("Rival", canvasGo.transform).GetComponent<RectTransform>();
            Place(portraitRoot, new Vector2(-1180f, -40f), new Vector2(980f, 1280f));
            Image portrait = portraitRoot.gameObject.AddComponent<Image>();
            portrait.preserveAspect = false;
            portrait.raycastTarget = false;
            Mask mask = portraitRoot.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;
            MaskDefinition maskDef = AssetDatabase.LoadAssetAtPath<MaskDefinition>("Assets/Malandro/Content/Masks/TeamPhotoMask.asset");
            if (maskDef != null && maskDef.ResolvedMaskSprite != null)
                portrait.sprite = maskDef.ResolvedMaskSprite;
            portrait.color = Color.white;

            RectTransform artRect = CreateUi("Art", portraitRoot).GetComponent<RectTransform>();
            Stretch(artRect);
            Image art = artRect.gameObject.AddComponent<Image>();
            art.preserveAspect = true;
            art.raycastTarget = false;
            screen.Portrait = art;

            Image bubble = CreateImage("Bubble", canvasGo.transform, LoadSprite("Assets/Art/UI/reward_screen/bubble.png"));
            Place(bubble.rectTransform, new Vector2(420f, 280f), new Vector2(1500f, 590f));
            bubble.preserveAspect = true;
            bubble.raycastTarget = false;

            Text speech = CreateText("Speech", bubble.transform, font, 52, TextAnchor.MiddleCenter, "…");
            Stretch(speech.rectTransform);
            speech.rectTransform.offsetMin = new Vector2(80f, 40f);
            speech.rectTransform.offsetMax = new Vector2(-60f, -40f);
            speech.color = new Color(0.12f, 0.1f, 0.08f, 1f);
            screen.SpeechText = speech;

            GameObject phaseContinue = CreateButton("Continuar fase", canvasGo.transform, font, "Continuar", "Continue", "Continuer", "Continuar");
            Place(phaseContinue.GetComponent<RectTransform>(), new Vector2(1280f, -860f), new Vector2(520f, 160f));
            screen.PhaseContinueButton = phaseContinue;

            Image dark = CreateImage("Oscurecer", canvasGo.transform, null);
            Stretch(dark.rectTransform);
            dark.color = new Color(0f, 0f, 0f, 0.72f);
            screen.DarkOverlay = dark.gameObject;

            RectTransform popup = CreateUi("Popup", canvasGo.transform).GetComponent<RectTransform>();
            Place(popup, Vector2.zero, new Vector2(2144f, 1345f));
            screen.PopupRoot = popup.gameObject;
            screen.Options = new RewardItemOption[2];
            screen.Options[0] = CreateOption("Opcion 0", popup, font, new Vector2(-460f, -20f));
            screen.Options[1] = CreateOption("Opcion 1", popup, font, new Vector2(460f, -20f));

            Image frame = CreateImage("Frame", popup, LoadSprite("Assets/Art/UI/reward_screen/frame.png"));
            Stretch(frame.rectTransform);
            frame.preserveAspect = false;
            frame.raycastTarget = false;
            screen.PopupFrame = frame;

            Image bar = CreateImage("Barra", canvasGo.transform, LoadSprite("Assets/Art/UI/reward_screen/barra.png"));
            RectTransform barRect = bar.rectTransform;
            barRect.anchorMin = new Vector2(1f, 0.5f);
            barRect.anchorMax = new Vector2(1f, 0.5f);
            barRect.pivot = new Vector2(1f, 0.5f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(1428f, 2160f);
            bar.preserveAspect = false;
            bar.raycastTarget = false;
            screen.Bar = barRect;

            screen.VictoryLabel = CreateLocalized("Victoria", barRect, font, 72, "Victoria", "Victory", "Victoire", "Vitória", new Vector2(40f, 860f), new Vector2(1100f, 120f)).gameObject;
            screen.DefeatLabel = CreateLocalized("Derrota", barRect, font, 72, "Derrota", "Defeat", "Défaite", "Derrota", new Vector2(40f, 860f), new Vector2(1100f, 120f)).gameObject;

            CreateLocalized("Stats titulo", barRect, font, 40, "Stats", "Stats", "Stats", "Stats", new Vector2(40f, 700f), new Vector2(1100f, 70f));
            screen.StatsText = CreateText("Stats valores", barRect, font, 36, TextAnchor.UpperLeft, "");
            Place(screen.StatsText.rectTransform, new Vector2(40f, 430f), new Vector2(1100f, 280f));
            screen.StatsText.color = new Color(0.12f, 0.1f, 0.08f, 1f);

            CreateLocalized("Calificacion", barRect, font, 40, "Calificación", "Grade", "Note", "Nota", new Vector2(40f, 250f), new Vector2(700f, 70f));
            screen.GradeText = CreateText("Letra", barRect, font, 160, TextAnchor.MiddleCenter, "S");
            Place(screen.GradeText.rectTransform, new Vector2(40f, 80f), new Vector2(280f, 200f));
            screen.GradeText.color = new Color(0.12f, 0.1f, 0.08f, 1f);

            CreateLocalized("Conseguiste", barRect, font, 40, "Conseguiste", "You got", "Tu as obtenu", "Conseguiste", new Vector2(40f, -80f), new Vector2(700f, 70f));
            Image chosenDiamond = CreateImage("Rombo elegido", barRect, LoadSprite("Assets/Art/UI/versus_screen/items/big_item_bg_gris.png"));
            Place(chosenDiamond.rectTransform, new Vector2(-200f, -300f), new Vector2(120f, 120f));
            chosenDiamond.preserveAspect = true;
            chosenDiamond.raycastTarget = false;
            screen.ChosenDiamond = chosenDiamond;
            Image chosen = CreateImage("Item elegido", barRect, null);
            Place(chosen.rectTransform, new Vector2(-280f, -240f), new Vector2(220f, 220f));
            chosen.preserveAspect = true;
            chosen.raycastTarget = false;
            screen.ChosenIcon = chosen;
            screen.ChosenNameText = CreateText("Item nombre", barRect, font, 40, TextAnchor.MiddleLeft, "");
            Place(screen.ChosenNameText.rectTransform, new Vector2(80f, -240f), new Vector2(700f, 80f));
            screen.ChosenNameText.color = new Color(0.12f, 0.1f, 0.08f, 1f);

            CreateLocalized("Sucres etiqueta", barRect, font, 44, "Sucres:", "Sucres:", "Sucres :", "Sucres:", new Vector2(-160f, -430f), new Vector2(360f, 70f));
            screen.SucresValueText = CreateText("Sucres valor", barRect, font, 52, TextAnchor.MiddleLeft, "0");
            Place(screen.SucresValueText.rectTransform, new Vector2(160f, -430f), new Vector2(220f, 80f));
            screen.SucresValueText.color = new Color(0.12f, 0.1f, 0.08f, 1f);
            Image sucres = CreateImage("Sucres icono", barRect, LoadSprite("Assets/Art/UI/reward_screen/sucres.png"));
            Place(sucres.rectTransform, new Vector2(420f, -430f), new Vector2(140f, 140f));
            sucres.preserveAspect = true;
            sucres.raycastTarget = false;
            screen.SucresIcon = sucres;

            GameObject finalContinue = CreateButton("Continuar final", barRect, font, "Continuar", "Continue", "Continuer", "Continuar");
            Place(finalContinue.GetComponent<RectTransform>(), new Vector2(40f, -860f), new Vector2(520f, 160f));
            screen.FinalContinueButton = finalContinue;
            screen.FinalContinueImage = finalContinue.GetComponent<Image>();

            Image fade = CreateImage("Fade", canvasGo.transform, null);
            Stretch(fade.rectTransform);
            fade.color = Color.black;
            fade.raycastTarget = false;
            screen.Fade = fade;

            screen.Pool = LoadPool();
            screen.PreviewCharacter = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/Characters/Lombriz/Lombriz.asset");
            screen.PreviewRival = AssetDatabase.LoadAssetAtPath<TeamDefinition>("Assets/Teams/Brigada_B12/Brigada B12.asset");
            screen.PreviewPlayer = AssetDatabase.LoadAssetAtPath<TeamDefinition>("Assets/Teams/Los_Borbotones/Los Borbotones.asset");
            if (screen.PreviewCharacter != null)
            {
                Sprite previewArt = screen.PreviewCharacter.ResolveArt(Malandro.Core.CharacterArtSituation.PortraitRival, false);
                if (previewArt == null)
                    previewArt = screen.PreviewCharacter.ResolveArt(Malandro.Core.CharacterArtSituation.Portrait, false);
                art.sprite = previewArt;
                art.enabled = previewArt != null;
            }

            CreateMusic();

            dark.gameObject.SetActive(false);
            popup.gameObject.SetActive(true);
            bar.gameObject.SetActive(true);

            if (save)
            {
                EditorSceneManager.SaveScene(scene, ScenePath);
                AddBuildScene(ScenePath);
                AssetDatabase.SaveAssets();
            }

            return "saved " + ScenePath;
        }

        private static RewardItemOption CreateOption(string name, Transform parent, Font font, Vector2 pos)
        {
            RectTransform root = CreateUi(name, parent).GetComponent<RectTransform>();
            Place(root, pos, new Vector2(760f, 980f));
            RewardItemOption option = root.gameObject.AddComponent<RewardItemOption>();

            Image square = CreateImage("Cuadrado", root, null);
            Place(square.rectTransform, new Vector2(0f, 180f), new Vector2(420f, 420f));
            square.color = Color.black;
            option.Square = square;

            Image diamond = CreateImage("Rombo", root, LoadSprite("Assets/Art/UI/versus_screen/items/big_item_bg_gris.png"));
            Place(diamond.rectTransform, new Vector2(150f, 20f), new Vector2(120f, 120f));
            diamond.preserveAspect = true;
            diamond.raycastTarget = false;
            option.Diamond = diamond;

            Image icon = CreateImage("Icono", root, null);
            Place(icon.rectTransform, new Vector2(0f, 180f), new Vector2(280f, 280f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            option.Icon = icon;

            option.NameText = CreateText("Nombre", root, font, 40, TextAnchor.MiddleCenter, "");
            Place(option.NameText.rectTransform, new Vector2(0f, -160f), new Vector2(680f, 70f));
            option.NameText.color = new Color(0.95f, 0.93f, 0.88f, 1f);

            option.EffectText = CreateText("Efecto", root, font, 32, TextAnchor.UpperCenter, "");
            Place(option.EffectText.rectTransform, new Vector2(0f, -280f), new Vector2(680f, 180f));
            option.EffectText.color = new Color(0.9f, 0.88f, 0.82f, 1f);

            option.GrayDiamond = LoadSprite("Assets/Art/UI/versus_screen/items/big_item_bg_gris.png");
            option.BlueDiamond = LoadSprite("Assets/Art/UI/versus_screen/items/big_item_bg_azul.png");
            option.PurpleDiamond = LoadSprite("Assets/Art/UI/versus_screen/items/big_item_bg_morado.png");
            option.GoldDiamond = LoadSprite("Assets/Art/UI/versus_screen/items/big_item_bg_dorado.png");

            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;
            return option;
        }

        private static void CreateMusic()
        {
            GameObject music = new GameObject("GameMusic");
            AudioSource source = music.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            GameMusicPlayer player = music.AddComponent<GameMusicPlayer>();
            player.Source = source;
            player.Clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/Funky_nights.wav");
            player.Volume = 0.8f;
            player.Loop = true;
            player.StopInstead = false;
        }

        private static GameObject CreateButton(string name, Transform parent, Font font, string es, string en, string fr, string pt)
        {
            GameObject go = CreateUi(name, parent);
            Image image = go.AddComponent<Image>();
            Sprite sprite = LoadSprite("Assets/Art/UI/Buttons/button_base.png");
            image.sprite = sprite;
            image.color = Color.white;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            Text label = CreateText("Label", go.transform, font, 48, TextAnchor.MiddleCenter, es);
            Stretch(label.rectTransform);
            label.color = new Color(0.12f, 0.1f, 0.08f, 1f);
            AddLocalized(label, es, en, fr, pt);
            return go;
        }

        private static Text CreateLocalized(string name, Transform parent, Font font, int size, string es, string en, string fr, string pt, Vector2 pos, Vector2 sizeDelta)
        {
            Text text = CreateText(name, parent, font, size, TextAnchor.MiddleLeft, es);
            Place(text.rectTransform, pos, sizeDelta);
            text.color = new Color(0.12f, 0.1f, 0.08f, 1f);
            AddLocalized(text, es, en, fr, pt);
            return text;
        }

        private static void AddLocalized(Text text, string es, string en, string fr, string pt)
        {
            LocalizedUiText loc = text.gameObject.AddComponent<LocalizedUiText>();
            loc.Target = text;
            loc.Copy = new LocalizedText4
            {
                English = en,
                French = fr,
                Spanish = es,
                Portuguese = pt
            };
            loc.Apply();
        }

        private static Text CreateText(string name, Transform parent, Font font, int size, TextAnchor anchor, string value)
        {
            GameObject go = CreateUi(name, parent);
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = Color.white;
            text.text = value;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite)
        {
            GameObject go = CreateUi(name, parent);
            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            return image;
        }

        private static GameObject CreateUi(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void Place(RectTransform rect, Vector2 pos, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        private static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Font LoadFont()
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/Bangers-Custom.ttf");
            if (font != null) return font;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private static ItemDefinition[] LoadPool()
        {
            string[] guids = AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/Items" });
            var list = new System.Collections.Generic.List<ItemDefinition>();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (item != null) list.Add(item);
            }
            return list.ToArray();
        }

        private static void AddBuildScene(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == path) return;
            }
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
