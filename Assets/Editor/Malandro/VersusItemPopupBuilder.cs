using Malandro.Content;
using Malandro.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Malandro.Editor
{
    /// <summary>
    /// Agrega el popup de ítems a la escena VS. No mueve el layout que ya está.
    /// </summary>
    public static class VersusItemPopupBuilder
    {
        private const string ScenePath = "Assets/Scenes/VS.unity";
        private const string Art = "Assets/Art/UI/versus_screen/items/";

        [MenuItem("Malandro/VS/Crear popup de ítems")]
        public static void BuildFromMenu()
        {
            Debug.Log(Build(true));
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

            VersusScreen screen = canvas.GetComponent<VersusScreen>();
            if (screen == null)
                return "missing-screen";

            Transform existing = canvas.Find("Item Popup");
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);

            Font font = LoadFont();
            MaskDefinition itemMask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(
                "Assets/Malandro/Content/Masks/ItemIconRoundedRect.asset");
            Sprite window = LoadNamedSprite(Art + "window.png", "window_0");
            Sprite frame = LoadSprite(Art + "frame.png");
            Sprite frameOff = LoadSprite(Art + "frame_off.png");
            Sprite frameEquipped = LoadSprite(Art + "frame_equiped.png");
            Sprite close = LoadSprite(Art + "button_close.png");

            GameObject root = CreateUi("Item Popup", canvas);
            RectTransform rootRt = root.GetComponent<RectTransform>();
            Stretch(rootRt);
            Image blocker = root.AddComponent<Image>();
            blocker.color = new Color(0f, 0f, 0f, 0.45f);
            blocker.raycastTarget = true;

            GameObject windowGo = CreateUi("window", root.transform);
            RectTransform windowRt = windowGo.GetComponent<RectTransform>();
            windowRt.anchorMin = windowRt.anchorMax = new Vector2(0.5f, 0.5f);
            windowRt.anchoredPosition = Vector2.zero;
            windowRt.sizeDelta = new Vector2(2978f, 1894f);
            Image windowImg = windowGo.AddComponent<Image>();
            windowImg.sprite = window;
            windowImg.color = Color.white;
            windowImg.preserveAspect = true;
            windowImg.raycastTarget = true;

            VersusItemPopup popup = root.AddComponent<VersusItemPopup>();
            popup.Screen = screen;
            popup.Root = root;
            popup.GrayBackground = LoadSprite(Art + "big_item_bg_gris.png");
            popup.BlueBackground = LoadSprite(Art + "big_item_bg_azul.png");
            popup.PurpleBackground = LoadSprite(Art + "big_item_bg_morado.png");
            popup.GoldBackground = LoadSprite(Art + "big_item_bg_dorado.png");

            popup.Equipped = new VersusItemPopupCell[2];
            popup.Equipped[0] = CreateCell(windowGo.transform, "Equipped 0", new Vector2(-900f, 540f), new Vector2(220f, 220f),
                itemMask, frameEquipped, frameOff, popup, true, 0);
            popup.Equipped[1] = CreateCell(windowGo.transform, "Equipped 1", new Vector2(-640f, 540f), new Vector2(220f, 220f),
                itemMask, frameEquipped, frameOff, popup, true, 1);

            popup.Grid = new VersusItemPopupCell[16];
            int index = 0;
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    Vector2 pos = new Vector2(-1040f + col * 200f, 40f - row * 190f);
                    popup.Grid[index] = CreateCell(windowGo.transform, "Grid " + index, pos, new Vector2(170f, 170f),
                        itemMask, frame, frameOff, popup, false, index);
                    index++;
                }
            }

            popup.DetailName = CreateLabel(windowGo.transform, "Detail Name", font, "",
                "", "", "", "",
                new Vector2(0.5f, 0.5f), new Vector2(760f, 680f), new Vector2(1100f, 120f), 64, false);
            popup.DetailName.alignment = TextAnchor.MiddleCenter;
            popup.DetailName.color = Color.white;

            Image detailBg = CreateImage(windowGo.transform, "big_item_bg", popup.GrayBackground, false);
            RectTransform bgRt = detailBg.rectTransform;
            bgRt.anchorMin = bgRt.anchorMax = new Vector2(0.5f, 0.5f);
            bgRt.anchoredPosition = new Vector2(760f, 80f);
            bgRt.sizeDelta = new Vector2(620f, 740f);
            detailBg.preserveAspect = true;
            popup.DetailBackground = detailBg;

            Image detailArt = CreateImage(windowGo.transform, "Detail Art", null, false);
            RectTransform artRt = detailArt.rectTransform;
            artRt.anchorMin = artRt.anchorMax = new Vector2(0.5f, 0.5f);
            artRt.anchoredPosition = new Vector2(760f, 80f);
            artRt.sizeDelta = new Vector2(420f, 420f);
            detailArt.preserveAspect = true;
            detailArt.enabled = false;
            popup.DetailArt = detailArt;

            popup.DetailDescription = CreateLabel(windowGo.transform, "Detail Description", font, "",
                "", "", "", "",
                new Vector2(0.5f, 0.5f), new Vector2(760f, -620f), new Vector2(1100f, 220f), 36, false);
            popup.DetailDescription.alignment = TextAnchor.UpperCenter;
            popup.DetailDescription.color = Color.white;
            popup.DetailDescription.horizontalOverflow = HorizontalWrapMode.Wrap;
            popup.DetailDescription.verticalOverflow = VerticalWrapMode.Overflow;

            Button closeButton = CreateClose(windowGo.transform, font, close);
            popup.CloseButton = closeButton;

            screen.ItemPopup = popup;
            WirePlayerSlots(screen);

            popup.Refresh();
            EditorUtility.SetDirty(screen);
            EditorUtility.SetDirty(popup);
            EditorSceneManager.MarkSceneDirty(scene);
            if (save)
                EditorSceneManager.SaveScene(scene);
            return "built";
        }

        private static void WirePlayerSlots(VersusScreen screen)
        {
            if (screen.PlayerItems == null) return;
            for (int i = 0; i < screen.PlayerItems.Length; i++)
            {
                if (screen.PlayerItems[i] == null) continue;
                VersusItemSlotClick click = screen.PlayerItems[i].GetComponent<VersusItemSlotClick>();
                if (click == null)
                    click = screen.PlayerItems[i].gameObject.AddComponent<VersusItemSlotClick>();
                click.Screen = screen;
                click.EnsureHit();
                EditorUtility.SetDirty(click);
                if (click.Hit != null)
                    EditorUtility.SetDirty(click.Hit);
            }
        }

        private static VersusItemPopupCell CreateCell(
            Transform parent, string name, Vector2 pos, Vector2 size,
            MaskDefinition itemMask, Sprite frame, Sprite frameOff,
            VersusItemPopup popup, bool equipped, int slot)
        {
            GameObject go = CreateUi(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image hit = go.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;

            GameObject maskGo = CreateUi("Item Mask", go.transform);
            RectTransform maskRt = maskGo.GetComponent<RectTransform>();
            maskRt.anchorMin = maskRt.anchorMax = new Vector2(0.5f, 0.5f);
            maskRt.sizeDelta = size * 0.78f;
            Image maskImg = maskGo.AddComponent<Image>();
            maskImg.raycastTarget = false;
            Mask uiMask = maskGo.AddComponent<Mask>();
            uiMask.showMaskGraphic = false;

            Image tier = CreateImage(maskGo.transform, "Tier Base", null, true);
            tier.preserveAspect = true;
            Image art = CreateImage(maskGo.transform, "Art", null, false);
            art.rectTransform.sizeDelta = maskRt.sizeDelta;
            art.preserveAspect = true;

            Image frameImg = CreateImage(go.transform, "Frame", frame, true);
            frameImg.preserveAspect = true;
            frameImg.raycastTarget = false;
            Image offImg = CreateImage(go.transform, "Frame Off", frameOff, true);
            offImg.preserveAspect = true;
            offImg.raycastTarget = false;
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

            VersusItemPopupCell cell = go.AddComponent<VersusItemPopupCell>();
            cell.Popup = popup;
            cell.View = view;
            cell.FrameImage = frameImg;
            cell.EquippedSlot = equipped;
            cell.SlotIndex = slot;
            return cell;
        }

        private static Button CreateClose(Transform parent, Font font, Sprite sprite)
        {
            GameObject go = CreateUi("CERRAR", parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(-820f, -760f);
            rt.sizeDelta = new Vector2(577f, 190f);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = Color.white;
            img.preserveAspect = true;
            img.raycastTarget = true;
            Button button = go.AddComponent<Button>();
            button.targetGraphic = img;
            CreateLabel(go.transform, "Label", font, "CERRAR",
                "CLOSE", "FERMER", "CERRAR", "FECHAR",
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 140f), 64, true);
            return button;
        }

        private static void ImportSprites()
        {
            AssetDatabase.Refresh();
            string[] paths =
            {
                Art + "big_item_bg_gris.png",
                Art + "big_item_bg_azul.png",
                Art + "big_item_bg_morado.png",
                Art + "big_item_bg_dorado.png",
                Art + "button_close.png",
                Art + "window.png",
                Art + "frame.png",
                Art + "frame_off.png",
                Art + "frame_equiped.png"
            };
            for (int i = 0; i < paths.Length; i++)
            {
                TextureImporter importer = AssetImporter.GetAtPath(paths[i]) as TextureImporter;
                if (importer == null) continue;
                bool dirty = importer.textureType != TextureImporterType.Sprite
                    || importer.mipmapEnabled
                    || !importer.alphaIsTransparency;
                if (!dirty) continue;
                importer.textureType = TextureImporterType.Sprite;
                if (paths[i].EndsWith("window.png"))
                    importer.spriteImportMode = SpriteImportMode.Multiple;
                else
                    importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        private static Sprite LoadNamedSprite(string path, string spriteName)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                Sprite sprite = assets[i] as Sprite;
                if (sprite != null && sprite.name == spriteName)
                    return sprite;
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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

        private static Image CreateImage(Transform parent, string name, Sprite sprite, bool stretch)
        {
            GameObject go = CreateUi(name, parent);
            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.raycastTarget = false;
            image.enabled = sprite != null || name == "Art" || name == "Tier Base";
            if (stretch)
                Stretch(go.GetComponent<RectTransform>());
            return image;
        }

        private static Text CreateLabel(
            Transform parent, string name, Font font, string visible,
            string en, string fr, string es, string pt,
            Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, bool localized)
        {
            GameObject go = CreateUi(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = visible;
            if (localized)
            {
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
            }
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
