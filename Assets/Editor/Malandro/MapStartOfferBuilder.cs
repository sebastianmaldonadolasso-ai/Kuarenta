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
    /// Crea el popup de inicio de run en Mapa. No mueve el resto del mapa.
    /// </summary>
    public static class MapStartOfferBuilder
    {
        private const string ScenePath = "Assets/Scenes/Mapa.unity";

        [MenuItem("Malandro/Mapa/Crear popup de inicio")]
        public static void BuildFromMenu()
        {
            Build(true);
        }

        public static string Build(bool save)
        {
            if (EditorApplication.isPlaying)
                return "playing";

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            MapScreen screen = Object.FindAnyObjectByType<MapScreen>();
            if (screen == null)
                return "missing-screen";

            Transform canvas = screen.transform;
            Font font = LoadFont();
            MaskDefinition mask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(
                "Assets/Malandro/Content/Masks/ItemIconRoundedRect.asset");

            Transform existing = canvas.Find("Start Offer Popup");
            GameObject root = existing != null ? existing.gameObject : null;
            if (root == null)
                root = CreatePopup(canvas, font, mask);

            MapStartOffer offer = screen.GetComponent<MapStartOffer>();
            if (offer == null)
                offer = screen.gameObject.AddComponent<MapStartOffer>();
            WireOffer(offer, root, LoadPool());
            screen.StartOffer = offer;

            root.SetActive(true);
            EditorUtility.SetDirty(screen);
            EditorUtility.SetDirty(offer);
            EditorSceneManager.MarkSceneDirty(scene);
            if (save)
                EditorSceneManager.SaveScene(scene);
            return "built";
        }

        private static void WireOffer(MapStartOffer offer, GameObject root, ItemDefinition[] pool)
        {
            offer.Root = root;
            offer.Pool = pool;
            Transform none = root.transform.Find("Panel/Ninguno");
            offer.NoneButton = none != null ? none.GetComponent<Button>() : null;
            offer.Options = new MapStartOfferOption[3];
            for (int i = 0; i < 3; i++)
            {
                Transform option = root.transform.Find("Panel/Option " + i);
                offer.Options[i] = option != null ? option.GetComponent<MapStartOfferOption>() : null;
            }
        }

        private static GameObject CreatePopup(Transform canvas, Font font, MaskDefinition mask)
        {
            GameObject root = CreateUi("Start Offer Popup", canvas);
            Stretch(root.GetComponent<RectTransform>());
            Image dim = root.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.62f);
            dim.raycastTarget = true;

            GameObject panel = CreateUi("Panel", root.transform);
            RectTransform panelRt = panel.GetComponent<RectTransform>();
            panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = new Vector2(2800f, 1680f);
            Image panelImg = panel.AddComponent<Image>();
            panelImg.color = new Color(0.12f, 0.12f, 0.14f, 0.98f);
            panelImg.raycastTarget = true;

            CreateLabel(panel.transform, "Title", font, "Elige un ítem",
                "Choose an item", "Choisis un objet", "Elige un ítem", "Escolha um item",
                new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(2400f, 120f), 72);

            for (int i = 0; i < 3; i++)
                CreateOption(panel.transform, i, font, mask);

            GameObject none = CreateUi("Ninguno", panel.transform);
            RectTransform noneRt = none.GetComponent<RectTransform>();
            noneRt.anchorMin = noneRt.anchorMax = new Vector2(0.5f, 0f);
            noneRt.pivot = new Vector2(0.5f, 0f);
            noneRt.anchoredPosition = new Vector2(0f, 48f);
            noneRt.sizeDelta = new Vector2(520f, 140f);
            Image noneImg = none.AddComponent<Image>();
            noneImg.color = new Color(0.22f, 0.42f, 0.34f, 1f);
            Button noneBtn = none.AddComponent<Button>();
            noneBtn.targetGraphic = noneImg;
            CreateLabel(none.transform, "Label", font, "Ninguno",
                "None", "Aucun", "Ninguno", "Nenhum",
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 120f), 56);

            return root;
        }

        private static void CreateOption(Transform panel, int index, Font font, MaskDefinition mask)
        {
            GameObject option = CreateUi("Option " + index, panel);
            RectTransform rt = option.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -220f - index * 400f);
            rt.sizeDelta = new Vector2(2560f, 370f);
            Image bg = option.AddComponent<Image>();
            bg.color = new Color(0.18f, 0.18f, 0.2f, 1f);
            Button button = option.AddComponent<Button>();
            button.targetGraphic = bg;

            GameObject icon = CreateUi("Icon", option.transform);
            RectTransform iconRt = icon.GetComponent<RectTransform>();
            iconRt.anchorMin = iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(36f, 0f);
            iconRt.sizeDelta = new Vector2(300f, 300f);

            GameObject maskGo = CreateUi("Item Mask", icon.transform);
            RectTransform maskRt = maskGo.GetComponent<RectTransform>();
            maskRt.anchorMin = maskRt.anchorMax = new Vector2(0.5f, 0.5f);
            maskRt.pivot = new Vector2(0.5f, 0.5f);
            maskRt.sizeDelta = new Vector2(ItemMathSize(), ItemMathSize());
            Image maskImg = maskGo.AddComponent<Image>();
            maskImg.color = Color.white;
            maskImg.raycastTarget = false;
            Mask uiMask = maskGo.AddComponent<Mask>();
            uiMask.showMaskGraphic = false;

            GameObject tier = CreateUi("Tier Base", maskGo.transform);
            Stretch(tier.GetComponent<RectTransform>());
            Image tierImg = tier.AddComponent<Image>();
            tierImg.raycastTarget = false;
            tierImg.preserveAspect = true;

            GameObject art = CreateUi("Art", maskGo.transform);
            RectTransform artRt = art.GetComponent<RectTransform>();
            artRt.anchorMin = artRt.anchorMax = new Vector2(0.5f, 0.5f);
            artRt.pivot = new Vector2(0.5f, 0.5f);
            artRt.sizeDelta = new Vector2(ItemMathSize(), ItemMathSize());
            Image artImg = art.AddComponent<Image>();
            artImg.raycastTarget = false;
            artImg.preserveAspect = true;

            GameObject frame = CreateUi("Frame", icon.transform);
            Stretch(frame.GetComponent<RectTransform>());
            Image frameImg = frame.AddComponent<Image>();
            frameImg.color = new Color(1f, 1f, 1f, 0f);
            frameImg.raycastTarget = false;
            frameImg.enabled = false;

            Text name = CreateLabel(option.transform, "Name", font, "Nombre del ítem",
                "Item name", "Nom de l'objet", "Nombre del ítem", "Nome do item",
                new Vector2(0f, 1f), new Vector2(380f, -18f), new Vector2(1600f, 52f), 44);
            RectTransform nameRt = name.rectTransform;
            nameRt.anchorMin = new Vector2(0f, 1f);
            nameRt.anchorMax = new Vector2(0f, 1f);
            nameRt.pivot = new Vector2(0f, 1f);
            name.alignment = TextAnchor.MiddleLeft;
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            name.verticalOverflow = VerticalWrapMode.Truncate;

            Text description = CreateLabel(option.transform, "Description", font, "Descripción del ítem",
                "Item description", "Description de l'objet", "Descripción del ítem", "Descrição do item",
                new Vector2(0f, 0.5f), new Vector2(380f, 24f), new Vector2(1680f, 220f), 42);
            RectTransform descRt = description.rectTransform;
            descRt.anchorMin = new Vector2(0f, 0.5f);
            descRt.anchorMax = new Vector2(0f, 0.5f);
            descRt.pivot = new Vector2(0f, 0.5f);
            description.alignment = TextAnchor.MiddleLeft;
            description.horizontalOverflow = HorizontalWrapMode.Wrap;
            description.verticalOverflow = VerticalWrapMode.Truncate;

            CreateLabel(option.transform, "Kind Item", font, "Ítem",
                "Item", "Objet", "Ítem", "Item",
                new Vector2(1f, 1f), new Vector2(-40f, -28f), new Vector2(420f, 70f), 40);
            GameObject kindItem = option.transform.Find("Kind Item").gameObject;
            RectTransform kindItemRt = kindItem.GetComponent<RectTransform>();
            kindItemRt.anchorMin = kindItemRt.anchorMax = new Vector2(1f, 1f);
            kindItemRt.pivot = new Vector2(1f, 1f);

            CreateLabel(option.transform, "Kind Passive", font, "Habilidad pasiva",
                "Passive ability", "Capacité passive", "Habilidad pasiva", "Habilidade passiva",
                new Vector2(1f, 1f), new Vector2(-40f, -28f), new Vector2(520f, 70f), 40);
            GameObject kindPassive = option.transform.Find("Kind Passive").gameObject;
            RectTransform kindPassiveRt = kindPassive.GetComponent<RectTransform>();
            kindPassiveRt.anchorMin = kindPassiveRt.anchorMax = new Vector2(1f, 1f);
            kindPassiveRt.pivot = new Vector2(1f, 1f);
            kindPassive.SetActive(false);

            CreateLabel(option.transform, "Kind Dinero", font, "Dinero",
                "Money", "Argent", "Dinero", "Dinheiro",
                new Vector2(1f, 1f), new Vector2(-40f, -28f), new Vector2(420f, 70f), 40);
            GameObject kindDinero = option.transform.Find("Kind Dinero").gameObject;
            RectTransform kindDineroRt = kindDinero.GetComponent<RectTransform>();
            kindDineroRt.anchorMin = kindDineroRt.anchorMax = new Vector2(1f, 1f);
            kindDineroRt.pivot = new Vector2(1f, 1f);
            kindDinero.SetActive(false);

            MapStartOfferOption view = option.AddComponent<MapStartOfferOption>();
            view.Button = button;
            view.MaskRoot = maskRt;
            view.MaskImage = maskImg;
            view.UiMask = uiMask;
            view.TierBaseImage = tierImg;
            view.ArtRect = artRt;
            view.ArtImage = artImg;
            view.DefaultMask = mask;
            view.Description = description;
            view.DescriptionCopy = description.GetComponent<LocalizedUiText>();
            view.Name = name;
            view.NameCopy = name.GetComponent<LocalizedUiText>();
            view.KindItem = kindItem;
            view.KindPassive = kindPassive;
            view.KindDinero = kindDinero;
            view.ColorKindItem = new Color(0.55f, 0.82f, 1f, 1f);
            view.ColorKindAmuleto = new Color(1f, 0.58f, 0.78f, 1f);
            view.ColorKindDinero = new Color(1f, 0.92f, 0.2f, 1f);
            view.ShowKindColor();
        }

        private static float ItemMathSize()
        {
            return Malandro.Core.ItemMath.DefaultSquareMaskSize;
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
    }
}
