using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Mapa de prueba. Ramas, largo y cantidades se editan aquí.
    /// Nodos, caminos, token y textos quedan como objetos de la escena.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ProceduralMapScreen : MonoBehaviour
    {
        [Header("Generación")]
        [Tooltip("Cuántos caminos puede abrir el inicio.")]
        [Range(2, 5)] public int Ramas = 3;
        [Tooltip("Columnas entre el inicio y el jefe.")]
        [Range(4, 10)] public int Largo = 8;
        [Tooltip("Peleas contra equipos. No incluye subjefes ni el jefe final.")]
        public int Equipos = 10;
        public int Subjefes = 4;
        public int Tiendas = 3;
        public int Eventos = 4;
        [Tooltip("Nodos sorpresa en cada generación.")]
        public int Sorpresas = 3;
        public int Semilla = 17;
        [Tooltip("Si está activa, al generar se usa Semilla. Si no, cada generación elige una semilla nueva.")]
        public bool ConservarSemilla;

        [Header("Escena")]
        public RectTransform MapRoot;
        public RectTransform Token;
        public Text Title;
        public Text Summary;
        public Text Legend;
        public Font Font;
        public Sprite StartSprite;
        public Sprite FightSprite;
        public Sprite FightHover;
        public Sprite EventSprite;
        public Sprite EventHover;
        public Sprite StoreSprite;
        public Sprite StoreHover;
        public Sprite MiniBossSprite;
        public Sprite MiniBossHover;
        public Sprite BossSprite;
        public Sprite BossHover;
        public Sprite SurpriseSprite;
        public Sprite TokenSprite;

        [Header("Textos")]
        public string TextoInicio = "Inicio";
        public string TextoPelea = "Equipo";
        public string TextoEvento = "Evento";
        public string TextoTienda = "Tienda";
        public string TextoSubjefe = "Subjefe";
        public string TextoJefe = "Jefe";
        public string TextoSorpresa = "Sorpresa";

        public string LastSummary;

        private void Awake()
        {
            if (!Application.isPlaying) return;
            if (!ShouldGenerateForPlay()) return;
            GenerateForRun();
        }

        /// <summary>
        /// En Play se genera al entrar, al empezar una partida y al volver a jugar después de morir.
        /// A mitad de una run activa se dejan los objetos de la escena.
        /// </summary>
        private static bool ShouldGenerateForPlay()
        {
            if (RunMapState.NewRunRequested) return true;
            if (!RunMapState.Active) return true;
            return false;
        }

        /// <summary>
        /// Genera para una partida. Sin ConservarSemilla elige una semilla nueva.
        /// </summary>
        public void GenerateForRun()
        {
            if (!ConservarSemilla)
                Semilla = NewSeed();
            Generate();
        }

        public void Generate()
        {
            if (MapRoot == null) return;
            ClearGenerated();

            ProceduralMapGraph graph = ProceduralMapGraph.Build(
                Ramas, Largo, Equipos, Subjefes, Tiendas, Eventos, Sorpresas, Semilla);
            if (!string.IsNullOrEmpty(graph.Error))
            {
                WriteSummary(graph.Error);
                return;
            }

            Semilla = graph.SeedUsed;
            int branches = Mathf.Clamp(Ramas, 2, 5);
            int length = Mathf.Clamp(Largo, 4, 10);
            var positions = new Vector2[graph.Nodes.Count];
            for (int i = 0; i < graph.Nodes.Count; i++)
                positions[i] = PositionOf(graph.Nodes[i], branches, length);

            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                ProceduralMapGraph.Node node = graph.Nodes[i];
                for (int n = 0; n < node.Next.Count; n++)
                    CreatePath(positions[node.Id], positions[node.Next[n]], node.Id, node.Next[n]);
            }

            for (int i = 0; i < graph.Nodes.Count; i++)
                CreateNode(graph.Nodes[i], positions[i]);

            PlaceToken(positions[graph.StartId]);
            if (Token != null) Token.SetAsLastSibling();
            WriteSummary(
                "Semilla " + graph.SeedUsed
                + "  ·  Equipos " + Count(graph, MapNodeKind.Fight)
                + "  ·  Subjefes " + Count(graph, MapNodeKind.MiniBoss)
                + "  ·  Tiendas " + Count(graph, MapNodeKind.Store)
                + "  ·  Sorpresas " + Count(graph, MapNodeKind.Surprise)
                + "  ·  Eventos " + Count(graph, MapNodeKind.Event)
                + "  ·  Cortes " + graph.Cuts
                + "  ·  Ruta corta " + graph.ShortestCombats
                + " combates  ·  Ruta larga " + graph.LongestCombats
                + " combates");
        }

        private void ClearGenerated()
        {
            for (int i = MapRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = MapRoot.GetChild(i);
                if (Token != null && child == Token) continue;
                if (!child.name.StartsWith("Camino ") && !child.name.StartsWith("Nodo ")) continue;
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }

        private Vector2 PositionOf(ProceduralMapGraph.Node node, int branches, int length)
        {
            float left = -1480f;
            float right = 1480f;
            float span = right - left;
            float x = left + span * (node.Column / (float)(length + 1));
            float y = 0f;
            if (node.Kind != MapNodeKind.Start && node.Kind != MapNodeKind.Boss)
            {
                float gap = branches <= 1 ? 0f : 620f / (branches - 1);
                y = ((branches - 1) * 0.5f - node.Lane) * gap;
            }

            return new Vector2(x, y);
        }

        private void CreatePath(Vector2 from, Vector2 to, int fromId, int toId)
        {
            var go = new GameObject("Camino " + fromId + "-" + toId, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(MapRoot, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            Vector2 delta = to - from;
            float length = delta.magnitude;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(Mathf.Max(8f, length), 10f);
            rect.anchoredPosition = (from + to) * 0.5f;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            Image image = go.GetComponent<Image>();
            image.color = new Color(0.78f, 0.8f, 0.84f, 0.95f);
            image.raycastTarget = false;
        }

        private void CreateNode(ProceduralMapGraph.Node node, Vector2 position)
        {
            var go = new GameObject(NodeName(node), typeof(RectTransform));
            go.transform.SetParent(MapRoot, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(168f, 210f);
            rect.anchoredPosition = position;

            var iconGo = new GameObject("Icono", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.transform.SetParent(go.transform, false);
            RectTransform iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(132f, 132f);
            iconRect.anchoredPosition = new Vector2(0f, 28f);
            Image icon = iconGo.GetComponent<Image>();
            icon.sprite = SpriteOf(node.Kind);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var labelGo = new GameObject("Texto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            RectTransform labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.sizeDelta = new Vector2(220f, 48f);
            labelRect.anchoredPosition = new Vector2(0f, -72f);
            Text label = labelGo.GetComponent<Text>();
            label.font = Font;
            label.fontSize = 32;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.93f, 0.93f, 0.9f, 1f);
            label.text = LabelOf(node.Kind);
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;

            ProceduralMapNodeView view = go.AddComponent<ProceduralMapNodeView>();
            view.NodeId = node.Id;
            view.Kind = node.Kind;
            view.Icon = icon;
            view.Label = label;
            view.NormalSprite = icon.sprite;
            view.HoverSprite = HoverOf(node.Kind);
        }

        private void PlaceToken(Vector2 start)
        {
            if (Token == null) return;
            Token.anchoredPosition = start + new Vector2(0f, 118f);
            Image image = Token.GetComponent<Image>();
            if (image != null && TokenSprite != null)
                image.sprite = TokenSprite;
        }

        private void WriteSummary(string text)
        {
            LastSummary = text;
            if (Summary != null) Summary.text = text;
        }

        private Sprite SpriteOf(MapNodeKind kind)
        {
            switch (kind)
            {
                case MapNodeKind.Start: return StartSprite;
                case MapNodeKind.Fight: return FightSprite;
                case MapNodeKind.Event: return EventSprite;
                case MapNodeKind.Store: return StoreSprite;
                case MapNodeKind.MiniBoss: return MiniBossSprite;
                case MapNodeKind.Boss: return BossSprite;
                case MapNodeKind.Surprise: return SurpriseSprite;
                default: return FightSprite;
            }
        }

        private Sprite HoverOf(MapNodeKind kind)
        {
            switch (kind)
            {
                case MapNodeKind.Fight: return FightHover;
                case MapNodeKind.Event: return EventHover;
                case MapNodeKind.Store: return StoreHover;
                case MapNodeKind.MiniBoss: return MiniBossHover;
                case MapNodeKind.Boss: return BossHover;
                default: return null;
            }
        }

        private string LabelOf(MapNodeKind kind)
        {
            switch (kind)
            {
                case MapNodeKind.Start: return TextoInicio;
                case MapNodeKind.Fight: return TextoPelea;
                case MapNodeKind.Event: return TextoEvento;
                case MapNodeKind.Store: return TextoTienda;
                case MapNodeKind.MiniBoss: return TextoSubjefe;
                case MapNodeKind.Boss: return TextoJefe;
                case MapNodeKind.Surprise: return TextoSorpresa;
                default: return TextoPelea;
            }
        }

        private static int NewSeed()
        {
            long ticks = System.DateTime.UtcNow.Ticks;
            int seed = (int)(ticks ^ (ticks >> 32));
            if (seed == int.MinValue) return 1;
            if (seed < 0) seed = -seed;
            if (seed == 0) return 1;
            return seed;
        }

        private static string NodeName(ProceduralMapGraph.Node node)
        {
            return "Nodo " + node.Id + " " + node.Kind;
        }

        private static int Count(ProceduralMapGraph graph, MapNodeKind kind)
        {
            int count = 0;
            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                if (graph.Nodes[i].Kind == kind) count++;
            }

            return count;
        }
    }
}
