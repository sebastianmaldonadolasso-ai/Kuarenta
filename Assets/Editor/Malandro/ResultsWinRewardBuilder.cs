using Malandro.Content;
using Malandro.Core;
using Malandro.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Malandro.Editor
{
    /// <summary>
    /// Crea la recompensa de victoria en Resultados. No mueve el resto de la pantalla.
    /// </summary>
    public static class ResultsWinRewardBuilder
    {
        private const string ScenePath = "Assets/Scenes/Resultados.unity";

        [MenuItem("Malandro/Resultados/Crear recompensa de victoria")]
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

            ResultsScreen screen = Object.FindAnyObjectByType<ResultsScreen>();
            if (screen == null)
                return "missing-screen";

            Transform canvas = screen.transform;
            Font font = LoadFont();
            MaskDefinition mask = AssetDatabase.LoadAssetAtPath<MaskDefinition>(
                "Assets/Malandro/Content/Masks/ItemIconRoundedRect.asset");

            Transform existing = canvas.Find("Win Reward");
            GameObject root = existing != null ? existing.gameObject : null;
            if (root == null)
                root = CreateReward(canvas, font, mask);

            ResultsWinReward reward = screen.GetComponent<ResultsWinReward>();
            if (reward == null)
                reward = screen.gameObject.AddComponent<ResultsWinReward>();
            WireReward(reward, root, LoadPool());
            screen.WinReward = reward;
            reward.Screen = screen;

            root.SetActive(true);
            EditorUtility.SetDirty(screen);
            EditorUtility.SetDirty(reward);
            EditorSceneManager.MarkSceneDirty(scene);
            if (save)
                EditorSceneManager.SaveScene(scene);
            return "built";
        }

        private static void WireReward(ResultsWinReward reward, GameObject root, ItemDefinition[] pool)
        {
            reward.Root = root;
            reward.Pool = pool;
            reward.Options = new MapStartOfferOption[2];
            for (int i = 0; i < 2; i++)
            {
                Transform option = root.transform.Find("Option " + i);
                reward.Options[i] = option != null ? option.GetComponent<MapStartOfferOption>() : null;
            }
        }

        private static GameObject CreateReward(Transform canvas, Font font, MaskDefinition mask)
        {
            GameObject root = CreateUi("Win Reward", canvas);
            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.anchoredPosition = new Vector2(0f, -300f);
            rootRt.sizeDelta = new Vector2(3200f, 760f);

            CreateLabel(root.transform, "Title", font, "Elige una recompensa",
                "Choose a reward", "Choisis une récompense", "Elige una recompensa", "Escolha uma recompensa",
                new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(2800f, 100f), 64);

            CreateOption(root.transform, 0, font, mask, new Vector2(-780f, -50f));
            CreateOption(root.transform, 1, font, mask, new Vector2(780f, -50f));
            return root;
        }

        private static void CreateOption(Transform parent, int index, Font font, MaskDefinition mask, Vector2 pos)
        {
            GameObject option = CreateUi("Option " + index, parent);
            RectTransform rt = option.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(1480f, 620f);
            Image bg = option.AddComponent<Image>();
            bg.color = new Color(0.18f, 0.18f, 0.2f, 1f);
            Button button = option.AddComponent<Button>();
            button.targetGraphic = bg;

            GameObject icon = CreateUi("Icon", option.transform);
            RectTransform iconRt = icon.GetComponent<RectTransform>();
            iconRt.anchorMin = iconRt.anchorMax = new Vector2(0.5f, 1f);
            iconRt.pivot = new Vector2(0.5f, 1f);
            iconRt.anchoredPosition = new Vector2(0f, -20f);
            iconRt.sizeDelta = new Vector2(260f, 260f);

            GameObject maskGo = CreateUi("Item Mask", icon.transform);
            RectTransform maskRt = maskGo.GetComponent<RectTransform>();
            maskRt.anchorMin = maskRt.anchorMax = new Vector2(0.5f, 0.5f);
            maskRt.pivot = new Vector2(0.5f, 0.5f);
            maskRt.sizeDelta = new Vector2(ItemMath.DefaultSquareMaskSize, ItemMath.DefaultSquareMaskSize);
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
            artRt.sizeDelta = new Vector2(ItemMath.DefaultSquareMaskSize, ItemMath.DefaultSquareMaskSize);
            Image artImg = art.AddComponent<Image>();
            artImg.raycastTarget = false;
            artImg.preserveAspect = true;

            GameObject frame = CreateUi("Frame", icon.transform);
            Stretch(frame.GetComponent<RectTransform>());
            Image frameImg = frame.AddComponent<Image>();
            frameImg.color = new Color(1f, 1f, 1f, 0f);
            frameImg.raycastTarget = false;
            frameImg.enabled = false;

            Text description = CreateLabel(option.transform, "Description", font, "Descripción del ítem",
                "Item description", "Description de l'objet", "Descripción del ítem", "Descrição do item",
                new Vector2(0.5f, 0f), new Vector2(0f, 112f), new Vector2(1360f, 200f), 52);
            RectTransform descRt = description.rectTransform;
            descRt.anchorMin = descRt.anchorMax = new Vector2(0.5f, 0f);
            descRt.pivot = new Vector2(0.5f, 0f);
            description.alignment = TextAnchor.UpperCenter;
            description.horizontalOverflow = HorizontalWrapMode.Wrap;
            description.verticalOverflow = VerticalWrapMode.Truncate;

            CreateLabel(option.transform, "Kind Item", font, "Ítem",
                "Item", "Objet", "Ítem", "Item",
                new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(520f, 72f), 48);
            GameObject kindItem = option.transform.Find("Kind Item").gameObject;

            CreateLabel(option.transform, "Kind Passive", font, "Habilidad pasiva",
                "Passive ability", "Capacité passive", "Habilidad pasiva", "Habilidade passiva",
                new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(720f, 72f), 48);
            GameObject kindPassive = option.transform.Find("Kind Passive").gameObject;
            kindPassive.SetActive(false);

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
            view.KindItem = kindItem;
            view.KindPassive = kindPassive;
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
