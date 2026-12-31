using System.Collections;
using System.Collections.Generic;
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
        [Tooltip("Máximo de caminos cuando el mapa ya se abrió.")]
        [Range(2, 5)] public int Ramas = 3;
        [Tooltip("Mínimo de caminos que puede abrir el inicio.")]
        [Range(1, 5)] public int CaminosInicioMin = 1;
        [Tooltip("Máximo de caminos que puede abrir el inicio.")]
        [Range(1, 5)] public int CaminosInicioMax = 3;
        [Tooltip("Columnas entre el inicio y el jefe.")]
        [Range(4, 12)] public int Largo = 9;
        [Tooltip("Peleas contra equipos. No incluye subjefes ni el jefe final.")]
        public int Equipos = 10;
        public int Subjefes = 4;
        public int Tiendas = 3;
        public int Eventos = 4;
        [Tooltip("Nodos sorpresa en cada generación.")]
        public int Sorpresas = 3;
        [Tooltip("Eventos raros en cada generación. Cada uno reemplaza un nodo de evento.")]
        public int Raros = 1;
        [Tooltip("Primer segmento donde puede salir el evento raro. No baja del cuarto ni de la mitad del mapa.")]
        [Range(4, 12)] public int SegmentoRaroMin = 4;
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
        public Sprite[] RareSprites;
        public Sprite TokenSprite;

        [Header("Textos")]
        public string TextoInicio = "Inicio";
        public string TextoPelea = "Equipo";
        public string TextoEvento = "Evento";
        public string TextoTienda = "Tienda";
        public string TextoSubjefe = "Subjefe";
        public string TextoJefe = "Jefe";
        public string TextoSorpresa = "Sorpresa";
        public string TextoRaro = "Raro";

        [Tooltip("Desplazamiento del token respecto al centro del nodo.")]
        public Vector2 TokenOffset = new Vector2(0f, 70f);

        [Tooltip("Velocidad del token sobre el camino, en unidades del canvas por segundo.")]
        public float TokenSpeed = 720f;

        public string LastSummary;

        private bool traveling;
        private Coroutine travel;
        private ProceduralMapNodeView[] nodes;
        private MapPathView[] paths;
        private Sprite[] loadedRareSprites;
        private int rareSpriteIndex;

        private void Awake()
        {
            if (!Application.isPlaying) return;
            if (!ShouldGenerateForPlay()) return;
            GenerateForRun();
        }

        private void OnEnable()
        {
            BindViews();
            if (Application.isPlaying)
                EnsureRun();
            Refresh();
        }

        private void OnDisable()
        {
            if (travel != null)
            {
                StopCoroutine(travel);
                travel = null;
            }
            traveling = false;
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
                Ramas, Largo, Equipos, Subjefes, Tiendas, Eventos, Sorpresas, Raros, SegmentoRaroMin, CaminosInicioMin, CaminosInicioMax, Semilla);
            if (!string.IsNullOrEmpty(graph.Error))
            {
                WriteSummary(graph.Error);
                return;
            }

            Semilla = graph.SeedUsed;
            PickRareSprite(graph.SeedUsed);
            int branches = Mathf.Clamp(Ramas, 2, 5);
            int length = Mathf.Clamp(Largo, 4, 12);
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

            BindViews();
            if (Application.isPlaying)
                EnsureRun();
            Refresh();
            if (Token != null) Token.SetAsLastSibling();
            WriteSummary(
                "Semilla " + graph.SeedUsed
                + "  ·  Inicio " + graph.StartPaths
                + (graph.StartPaths == 1 ? " camino" : " caminos")
                + "  ·  Equipos " + Count(graph, MapNodeKind.Fight)
                + "  ·  Subjefes " + Count(graph, MapNodeKind.MiniBoss)
                + "  ·  Tiendas " + Count(graph, MapNodeKind.Store)
                + "  ·  Sorpresas " + Count(graph, MapNodeKind.Surprise)
                + "  ·  Raros " + Count(graph, MapNodeKind.Rare)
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
            var go = new GameObject("Camino " + fromId + "-" + toId, typeof(RectTransform));
            go.transform.SetParent(MapRoot, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);

            Vector2 delta = to - from;
            float length = delta.magnitude;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            var lineGo = new GameObject("Linea", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            lineGo.transform.SetParent(go.transform, false);
            RectTransform lineRect = lineGo.GetComponent<RectTransform>();
            lineRect.anchorMin = lineRect.anchorMax = new Vector2(0.5f, 0.5f);
            lineRect.pivot = new Vector2(0.5f, 0.5f);
            lineRect.sizeDelta = new Vector2(Mathf.Max(8f, length), 10f);
            lineRect.anchoredPosition = (from + to) * 0.5f;
            lineRect.localRotation = Quaternion.Euler(0f, 0f, angle);
            Image line = lineGo.GetComponent<Image>();
            line.color = new Color(0.78f, 0.8f, 0.84f, 0.95f);
            line.raycastTarget = false;

            int segmentCount = Mathf.Max(4, Mathf.RoundToInt(length / 55f));
            var segments = new Image[segmentCount];
            for (int i = 0; i < segmentCount; i++)
            {
                float t0 = i / (float)segmentCount;
                float t1 = (i + 1) / (float)segmentCount;
                Vector2 a = Vector2.Lerp(from, to, t0);
                Vector2 b = Vector2.Lerp(from, to, t1);
                var segmentGo = new GameObject("Segment " + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                segmentGo.transform.SetParent(go.transform, false);
                RectTransform segmentRect = segmentGo.GetComponent<RectTransform>();
                segmentRect.anchorMin = segmentRect.anchorMax = new Vector2(0.5f, 0.5f);
                segmentRect.pivot = new Vector2(0.5f, 0.5f);
                segmentRect.sizeDelta = new Vector2(Mathf.Max(8f, Vector2.Distance(a, b)), 16f);
                segmentRect.anchoredPosition = (a + b) * 0.5f;
                segmentRect.localRotation = Quaternion.Euler(0f, 0f, angle);
                Image segment = segmentGo.GetComponent<Image>();
                segment.color = new Color(33f / 255f, 181f / 255f, 222f / 255f, 0f);
                segment.raycastTarget = false;
                segments[i] = segment;
            }

            MapPathView path = go.AddComponent<MapPathView>();
            path.FromNode = fromId;
            path.ToNode = toId;
            path.Segments = segments;
            path.TraversedColor = new Color(33f / 255f, 181f / 255f, 222f / 255f, 1f);
            path.ShowTraversed(false);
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
            icon.raycastTarget = true;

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
            view.Screen = this;
            view.NodeId = node.Id;
            view.Column = node.Column;
            view.Kind = node.Kind;
            view.Connected = node.Next.ToArray();
            view.Icon = icon;
            view.Label = label;
            view.NormalSprite = icon.sprite;
            view.HoverSprite = HoverOf(node.Kind);
        }

        public bool CanChoose(int nodeId)
        {
            if (traveling) return false;
            ProceduralMapNodeView node = FindNode(nodeId);
            if (node == null) return false;
            int current = CurrentNodeId();
            if (nodeId == current)
                return Application.isPlaying && IsCombat(node) && !RunMapState.IsCleared(nodeId);
            ProceduralMapNodeView here = FindNode(current);
            if (here == null || node.Column <= here.Column) return false;
            return IsConnected(current, nodeId) && !RunMapState.IsCleared(nodeId);
        }

        public void Choose(int nodeId)
        {
            if (!Application.isPlaying) return;
            if (!CanChoose(nodeId)) return;

            ProceduralMapNodeView node = FindNode(nodeId);
            if (node == null) return;

            int from = CurrentNodeId();
            if (nodeId != from)
            {
                int path = FindPathIndex(from, nodeId);
                travel = StartCoroutine(TravelThenResolve(from, nodeId, path, node));
                return;
            }

            ResolveArrival(node);
        }

        public void Refresh()
        {
            if (traveling) return;
            PlaceToken(CurrentNodeId());
            if (paths == null) return;
            for (int i = 0; i < paths.Length; i++)
            {
                if (paths[i] == null) continue;
                ShowPathProgress(i);
            }
        }

        private IEnumerator TravelThenResolve(int from, int to, int pathIndex, ProceduralMapNodeView node)
        {
            traveling = true;
            yield return WalkPath(from, to, pathIndex);
            RunMapState.MoveTo(to, pathIndex);
            traveling = false;
            travel = null;
            Refresh();
            ResolveArrival(node);
        }

        private IEnumerator WalkPath(int from, int to, int pathIndex)
        {
            MapPathView path = PathAt(pathIndex);
            Vector2 cursor;
            if (!TryNodePoint(from, out cursor))
                yield break;

            PlaceAt(cursor);
            if (path == null || path.SegmentCount <= 0)
            {
                Vector2 destination;
                if (TryNodePoint(to, out destination))
                    yield return MoveToken(cursor, destination);
                yield break;
            }

            bool reverse = path.ToNode == from;
            int total = path.SegmentCount;
            RunMapState.SetPathPaint(pathIndex, 0, from);
            path.ShowPainted(0, reverse);

            for (int step = 0; step < total; step++)
            {
                int index = reverse ? total - 1 - step : step;
                Vector2 a;
                Vector2 b;
                if (!path.TrySegmentEnds(index, out a, out b))
                    continue;

                Vector2 entry = a;
                Vector2 exit = b;
                if ((b - cursor).sqrMagnitude < (a - cursor).sqrMagnitude)
                {
                    entry = b;
                    exit = a;
                }

                if ((entry - cursor).sqrMagnitude > 1f)
                    yield return MoveToken(cursor, entry);
                yield return MoveToken(entry, exit);
                cursor = exit;
                path.SetSegment(index, true);
                RunMapState.SetPathPaint(pathIndex, step + 1, from);
            }

            Vector2 end;
            if (TryNodePoint(to, out end) && (end - cursor).sqrMagnitude > 1f)
                yield return MoveToken(cursor, end);
        }

        private IEnumerator MoveToken(Vector2 from, Vector2 to)
        {
            float distance = Vector2.Distance(from, to);
            float speed = TokenSpeed > 1f ? TokenSpeed : 1f;
            float duration = distance / speed;
            if (duration <= 0.0001f)
            {
                PlaceAt(to);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                PlaceAt(Vector2.Lerp(from, to, u));
                yield return null;
            }
            PlaceAt(to);
        }

        private void ResolveArrival(ProceduralMapNodeView node)
        {
            if (node == null) return;
            if (IsCombat(node)) return;
            RunMapState.MarkCleared(node.NodeId);
            Refresh();
        }

        private void ShowPathProgress(int pathIndex)
        {
            MapPathView path = paths[pathIndex];
            if (path == null) return;
            if (!Application.isPlaying)
            {
                path.ShowTraversed(false);
                return;
            }

            if (RunMapState.IsPathTaken(pathIndex))
            {
                path.ShowTraversed(true);
                return;
            }

            int painted = RunMapState.PaintedSegments(pathIndex);
            int travelFrom = RunMapState.PathTravelFrom(pathIndex);
            bool reverse = travelFrom >= 0 && travelFrom == path.ToNode;
            path.ShowPainted(painted, reverse);
        }

        private void EnsureRun()
        {
            BindViews();
            bool fresh = RunMapState.ConsumeNewRun() || !RunMapState.Active || RunMapState.Cleared == null;
            if (!fresh) return;
            int nodeCount = 0;
            if (nodes != null)
            {
                for (int i = 0; i < nodes.Length; i++)
                {
                    if (nodes[i] != null && nodes[i].NodeId + 1 > nodeCount)
                        nodeCount = nodes[i].NodeId + 1;
                }
            }
            int pathCount = paths != null ? paths.Length : 0;
            RunMapState.Begin(nodeCount, pathCount);
        }

        private void BindViews()
        {
            if (MapRoot == null) return;
            nodes = MapRoot.GetComponentsInChildren<ProceduralMapNodeView>(true);
            paths = MapRoot.GetComponentsInChildren<MapPathView>(true);
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null)
                    nodes[i].Screen = this;
            }
            WireConnected();
        }

        private void WireConnected()
        {
            if (nodes == null || paths == null) return;
            for (int i = 0; i < nodes.Length; i++)
            {
                ProceduralMapNodeView node = nodes[i];
                if (node == null) continue;
                var linked = new List<int>();
                if (node.Connected != null)
                {
                    for (int c = 0; c < node.Connected.Length; c++)
                    {
                        ProceduralMapNodeView next = FindNode(node.Connected[c]);
                        if (next != null && next.Column > node.Column)
                            AddUnique(linked, node.Connected[c]);
                    }
                }
                for (int p = 0; p < paths.Length; p++)
                {
                    MapPathView path = paths[p];
                    if (path == null) continue;
                    if (path.FromNode == node.NodeId)
                    {
                        ProceduralMapNodeView next = FindNode(path.ToNode);
                        if (next != null && next.Column > node.Column)
                            AddUnique(linked, path.ToNode);
                    }
                }
                node.Connected = linked.ToArray();
            }
        }

        private static void AddUnique(List<int> list, int id)
        {
            if (!list.Contains(id))
                list.Add(id);
        }

        private void PlaceToken(int nodeId)
        {
            Vector2 point;
            if (!TryNodePoint(nodeId, out point)) return;
            PlaceAt(point);
        }

        private void PlaceAt(Vector2 point)
        {
            if (Token == null) return;
            Token.anchoredPosition = point + TokenOffset;
            Image image = Token.GetComponent<Image>();
            if (image != null && TokenSprite != null)
                image.sprite = TokenSprite;
        }

        private bool TryNodePoint(int nodeId, out Vector2 point)
        {
            point = Vector2.zero;
            ProceduralMapNodeView node = FindNode(nodeId);
            if (node == null) return false;
            RectTransform nodeRect = node.transform as RectTransform;
            if (nodeRect == null) return false;
            point = nodeRect.anchoredPosition;
            return true;
        }

        private int CurrentNodeId()
        {
            if (!Application.isPlaying) return 0;
            return RunMapState.CurrentNode;
        }

        private ProceduralMapNodeView FindNode(int nodeId)
        {
            if (nodes == null) return null;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null && nodes[i].NodeId == nodeId)
                    return nodes[i];
            }
            return null;
        }

        private bool IsConnected(int from, int to)
        {
            ProceduralMapNodeView node = FindNode(from);
            if (node == null || node.Connected == null) return false;
            for (int i = 0; i < node.Connected.Length; i++)
            {
                if (node.Connected[i] == to) return true;
            }
            return false;
        }

        private int FindPathIndex(int from, int to)
        {
            if (paths == null) return -1;
            for (int i = 0; i < paths.Length; i++)
            {
                if (paths[i] != null && paths[i].Connects(from, to))
                    return i;
            }
            return -1;
        }

        private MapPathView PathAt(int pathIndex)
        {
            if (paths == null || pathIndex < 0 || pathIndex >= paths.Length) return null;
            return paths[pathIndex];
        }

        private static bool IsCombat(ProceduralMapNodeView node)
        {
            return node.Kind == MapNodeKind.Fight || node.Kind == MapNodeKind.MiniBoss || node.Kind == MapNodeKind.Boss;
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
                case MapNodeKind.Rare: return RareSprite();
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
                case MapNodeKind.Rare: return TextoRaro;
                default: return TextoPelea;
            }
        }

        private void PickRareSprite(int seed)
        {
            Sprite[] choices = RareChoices();
            rareSpriteIndex = 0;
            if (choices == null || choices.Length == 0) return;
            var rng = new System.Random(seed == 0 ? 1 : seed);
            rareSpriteIndex = rng.Next(choices.Length);
        }

        private Sprite RareSprite()
        {
            Sprite[] choices = RareChoices();
            if (choices == null || choices.Length == 0) return EventSprite;
            int index = rareSpriteIndex;
            if (index < 0 || index >= choices.Length) index = 0;
            return choices[index] != null ? choices[index] : EventSprite;
        }

        private Sprite[] RareChoices()
        {
            if (RareSprites != null)
            {
                int assigned = 0;
                for (int i = 0; i < RareSprites.Length; i++)
                {
                    if (RareSprites[i] != null) assigned++;
                }

                if (assigned > 0) return RareSprites;
            }

#if UNITY_EDITOR
            if (loadedRareSprites == null)
            {
                loadedRareSprites = new Sprite[4];
                loadedRareSprites[0] = LoadEditorSprite("Assets/Art/UI/map/rare1.png");
                loadedRareSprites[1] = LoadEditorSprite("Assets/Art/UI/map/rare2.png");
                loadedRareSprites[2] = LoadEditorSprite("Assets/Art/UI/map/rare3.png");
                loadedRareSprites[3] = LoadEditorSprite("Assets/Art/UI/map/rare4.png");
            }

            return loadedRareSprites;
#else
            return RareSprites;
#endif
        }

#if UNITY_EDITOR
        private static Sprite LoadEditorSprite(string path)
        {
            UnityEngine.Object[] assets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                Sprite sprite = assets[i] as Sprite;
                if (sprite != null) return sprite;
            }

            return null;
        }
#endif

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
