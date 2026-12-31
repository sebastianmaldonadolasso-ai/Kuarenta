using Malandro.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Malandro.Editor
{
    /// <summary>
    /// Crea la escena de prueba del mapa procedural. No abre ni guarda Mapa ni MalandroMatch.
    /// </summary>
    public static class ProceduralMapSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/MapaProcedural.unity";

        [MenuItem("Malandro/Mapa/Crear escena procedural")]
        public static void BuildFromMenu()
        {
            Debug.Log(Build());
        }

        public static string Build()
        {
            if (EditorApplication.isPlaying)
                return "playing";

            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                Scene open = EditorSceneManager.GetSceneAt(i);
                if (open.isDirty)
                    return "dirty:" + open.path;
            }

            string previous = SceneManager.GetActiveScene().path;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildContents();
            EditorSceneManager.SaveScene(scene, ScenePath);

            if (!string.IsNullOrEmpty(previous) && previous != ScenePath)
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);

            return "saved:" + ScenePath;
        }

        private static void BuildContents()
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/Bangers-Custom.ttf");
            var cameraGo = new GameObject("Main Camera");
            Camera camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.14f, 0.14f, 0.16f, 1f);
            camera.orthographic = true;
            cameraGo.tag = "MainCamera";
            cameraGo.AddComponent<AudioListener>();

            var eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<EventSystem>();
            eventGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            var canvasGo = new GameObject("MapCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(3840f, 2160f);
            scaler.matchWidthOrHeight = 0.5f;

            Image background = CreateImage(canvasGo.transform, "Fondo", Vector2.zero, new Vector2(3840f, 2160f), new Color(0.14f, 0.14f, 0.16f, 1f));
            RectTransform backgroundRect = background.rectTransform;
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;

            Text title = CreateText(canvasGo.transform, "Titulo", font, 84, new Vector2(0f, 920f), new Vector2(2800f, 120f), "Mapa de prueba");
            Text legend = CreateText(canvasGo.transform, "Leyenda", font, 36, new Vector2(0f, -940f), new Vector2(3200f, 80f), "Inicio, caminos, equipos, eventos, tiendas, subjefes y jefe");
            Text summary = CreateText(canvasGo.transform, "Resumen", font, 34, new Vector2(0f, 800f), new Vector2(3200f, 70f), "");

            var rootGo = new GameObject("MapRoot", typeof(RectTransform));
            rootGo.transform.SetParent(canvasGo.transform, false);
            RectTransform root = rootGo.GetComponent<RectTransform>();
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(3840f, 1600f);
            root.anchoredPosition = new Vector2(0f, -40f);

            Image tokenImage = CreateImage(root, "Token", new Vector2(0f, 0f), new Vector2(96f, 96f), Color.white);
            tokenImage.preserveAspect = true;
            tokenImage.raycastTarget = false;

            ProceduralMapScreen screen = canvasGo.AddComponent<ProceduralMapScreen>();
            screen.MapRoot = root;
            screen.Token = tokenImage.rectTransform;
            screen.Title = title;
            screen.Summary = summary;
            screen.Legend = legend;
            screen.Font = font;
            screen.StartSprite = LoadSprite("Assets/Art/UI/map/start_poin.png");
            screen.FightSprite = LoadSprite("Assets/Art/UI/map/fight.png");
            screen.FightHover = LoadSprite("Assets/Art/UI/map/fight_hover.png");
            screen.EventSprite = LoadSprite("Assets/Art/UI/map/event.png");
            screen.EventHover = LoadSprite("Assets/Art/UI/map/event_hover.png");
            screen.StoreSprite = LoadSprite("Assets/Art/UI/map/store.png");
            screen.StoreHover = LoadSprite("Assets/Art/UI/map/store_hover.png");
            screen.MiniBossSprite = LoadSprite("Assets/Art/UI/map/mini_boss.png");
            screen.MiniBossHover = LoadSprite("Assets/Art/UI/map/mini_boss_hover.png");
            screen.BossSprite = LoadSprite("Assets/Art/UI/map/final_boss.png");
            screen.BossHover = LoadSprite("Assets/Art/UI/map/final_boss_hover.png");
            screen.SurpriseSprite = LoadSprite("Assets/Art/UI/map/sorpresa.png");
            screen.RareSprites = new[]
            {
                LoadSprite("Assets/Art/UI/map/rare1.png"),
                LoadSprite("Assets/Art/UI/map/rare2.png"),
                LoadSprite("Assets/Art/UI/map/rare3.png"),
                LoadSprite("Assets/Art/UI/map/rare4.png")
            };
            screen.TokenSprite = LoadSprite("Assets/Art/UI/map/token.png");
            tokenImage.sprite = screen.TokenSprite;
            screen.Generate();
        }

        private static Image CreateImage(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text CreateText(Transform parent, string name, Font font, int size, Vector2 position, Vector2 box, string text)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = box;
            Text label = go.GetComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.93f, 0.93f, 0.9f, 1f);
            label.text = text;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return label;
        }

        private static Sprite LoadSprite(string path)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                Sprite sprite = assets[i] as Sprite;
                if (sprite != null) return sprite;
            }

            return null;
        }
    }
}
