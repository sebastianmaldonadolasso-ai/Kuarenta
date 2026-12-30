using System.Collections;
using Malandro.Content;
using Malandro.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Mapa de la run. Nodos, caminos, token y popup viven en la escena.
    /// El código no mueve el layout: el token recorre el camino y la estela se pinta detrás.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class MapScreen : MonoBehaviour
    {
        public MapNodeView[] Nodes;
        public MapPathView[] Paths;
        public RectTransform Token;
        public GameObject Popup;
        public MapStartOffer StartOffer;
        public TeamDefinition[] RivalPool;

        [Tooltip("Pantalla VS antes de la pelea. JUGAR entra al combate.")]
        public string VersusScene = "VS";

        [Tooltip("Escena del combate. La usa la pantalla VS.")]
        public string MatchScene = "MalandroMatch";

        [Tooltip("Tienda. Por ahora Store1. Las tiendas siguientes pueden ser Store2 y así.")]
        public string StoreScene = "Store1";

        [Tooltip("Desplazamiento del token respecto al centro del nodo.")]
        public Vector2 TokenOffset = new Vector2(0f, 70f);

        [Tooltip("Velocidad del token sobre el camino, en unidades del canvas por segundo.")]
        public float TokenSpeed = 720f;

        private bool traveling;
        private Coroutine travel;
        private Button popupCloseButton;
        private bool popupCloseWired;

        private void OnEnable()
        {
            if (Application.isPlaying)
            {
                EnsureRun();
                WirePopupClose();
                if (StartOffer != null)
                    StartOffer.ShowForCurrentRun();
            }
            Refresh();
        }

        private void OnDisable()
        {
            UnwirePopupClose();
            if (travel != null)
            {
                StopCoroutine(travel);
                travel = null;
            }
            traveling = false;
        }

        public bool CanChoose(int nodeId)
        {
            if (traveling) return false;
            if (StartOffer != null && StartOffer.IsOpen) return false;
            MapNodeView node = FindNode(nodeId);
            if (node == null) return false;
            int current = CurrentNodeId();
            if (nodeId == current)
                return Application.isPlaying && IsCombat(node) && !RunMapState.IsCleared(nodeId);
            return IsConnected(current, nodeId) && !RunMapState.IsCleared(nodeId);
        }

        public void Choose(int nodeId)
        {
            if (!Application.isPlaying) return;
            if (!CanChoose(nodeId)) return;

            MapNodeView node = FindNode(nodeId);
            if (node == null) return;

            int from = CurrentNodeId();
            if (nodeId != from)
            {
                int path = FindPathIndex(from, nodeId);
                travel = StartCoroutine(TravelThenResolve(from, nodeId, path, node));
                return;
            }

            ResolveArrival(node, from);
        }

        public void ClosePopup()
        {
            ShowPopup(false);
        }

        public void Refresh()
        {
            if (traveling) return;
            int current = CurrentNodeId();
            PlaceToken(current);
            if (Paths == null) return;
            for (int i = 0; i < Paths.Length; i++)
            {
                if (Paths[i] == null) continue;
                ShowPathProgress(i);
            }
        }

        private IEnumerator TravelThenResolve(int from, int to, int pathIndex, MapNodeView node)
        {
            traveling = true;
            yield return WalkPath(from, to, pathIndex);
            RunMapState.MoveTo(to, pathIndex);
            traveling = false;
            travel = null;
            Refresh();
            ResolveArrival(node, from);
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

        private void ResolveArrival(MapNodeView node, int from)
        {
            if (node == null) return;
            if (IsCombat(node))
            {
                StartCombat(node, from);
                return;
            }

            RunMapState.MarkCleared(node.NodeId);
            Refresh();
            if (node.Kind == MapNodeKind.Store)
            {
                OpenStore();
                return;
            }
            if (node.Kind == MapNodeKind.Event)
                ShowPopup(true);
        }

        private void OpenStore()
        {
            if (string.IsNullOrEmpty(StoreScene)) return;
            RunMapState.BeginShopVisit();
            EditorInspectorGuard.ReleaseSceneSelection();
            SceneManager.LoadScene(StoreScene);
        }

        private void ShowPathProgress(int pathIndex)
        {
            MapPathView path = Paths[pathIndex];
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
            bool fresh = RunMapState.ConsumeNewRun() || !RunMapState.Active || RunMapState.Cleared == null;
            if (RunMapState.HasPendingCombat())
                RunMapState.AbandonPendingCombat();
            if (!fresh) return;

            int nodeCount = Nodes != null ? Nodes.Length : 0;
            int pathCount = Paths != null ? Paths.Length : 0;
            RunMapState.Begin(nodeCount, pathCount);
            ShuffleEvents();
        }

        /// <summary>
        /// Elige al azar un equipo del pool que todavía no salió en esta run.
        /// El equipo confirmado del jugador queda fuera. Peleas y jefe comparten la lista.
        /// Si el pool se agota, empieza otra vuelta y avisa en la consola.
        /// </summary>
        private int PickRivalIndex(TeamDefinition player)
        {
            bool recycled;
            int index = RivalDrawMath.Pick(
                RivalPool,
                team => IsEligibleRival(team, player),
                RunMapState.UsedRivalList(),
                count => UnityEngine.Random.Range(0, count),
                out recycled);
            if (index < 0) return -1;

            if (recycled)
            {
                Debug.LogWarning(
                    "MapScreen: RivalPool se quedó sin rivales nuevos en esta run. "
                    + "Se repite " + RivalPool[index].name + ".",
                    this);
                RunMapState.ClearUsedRivals();
            }
            RunMapState.RememberUsedRival(RivalPool[index]);
            return index;
        }

        private static bool IsEligibleRival(TeamDefinition team, TeamDefinition player)
        {
            return team != null && team != player;
        }

        private void ShuffleEvents()
        {
            if (Nodes == null) return;
            int[] greens = new int[4];
            int count = 0;
            for (int i = 0; i < Nodes.Length && count < greens.Length; i++)
            {
                if (Nodes[i] != null && Nodes[i].Kind == MapNodeKind.Event)
                    greens[count++] = Nodes[i].NodeId;
            }

            int[] order = new int[count];
            for (int i = 0; i < count; i++)
                order[i] = i;
            for (int i = count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int swap = order[i];
                order[i] = order[j];
                order[j] = swap;
            }

            for (int i = 0; i < count; i++)
                RunMapState.EventOnNode[greens[i]] = order[i];
            RunMapState.Persist();
        }

        private void StartCombat(MapNodeView node, int from)
        {
            TeamDefinition rival = RivalFor(node.NodeId);
            RunMapState.BeginCombat(from, node.NodeId, rival, node.Kind == MapNodeKind.Boss);
            string scene = !string.IsNullOrEmpty(VersusScene) ? VersusScene : MatchScene;
            if (!string.IsNullOrEmpty(scene))
            {
                EditorInspectorGuard.ReleaseSceneSelection();
                SceneManager.LoadScene(scene);
            }
        }

        /// <summary>
        /// El rival se sortea al entrar al combate, así los caminos no tomados no gastan rivales.
        /// Volver a entrar al mismo nodo conserva su rival.
        /// </summary>
        private TeamDefinition RivalFor(int nodeId)
        {
            if (RivalPool == null || RivalPool.Length == 0) return null;
            TeamDefinition player = TeamSelectionState.ConfirmedTeam();
            bool stored = RunMapState.RivalIndex != null && nodeId >= 0 && nodeId < RunMapState.RivalIndex.Length;
            if (stored)
            {
                int index = RunMapState.RivalIndex[nodeId];
                if (index >= 0 && index < RivalPool.Length && IsEligibleRival(RivalPool[index], player))
                    return RivalPool[index];
            }

            int drawn = PickRivalIndex(player);
            if (drawn < 0) return null;
            if (stored)
            {
                RunMapState.RivalIndex[nodeId] = drawn;
                RunMapState.Persist();
            }
            return RivalPool[drawn];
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
        }

        private bool TryNodePoint(int nodeId, out Vector2 point)
        {
            point = Vector2.zero;
            MapNodeView node = FindNode(nodeId);
            if (node == null) return false;
            RectTransform nodeRect = node.transform as RectTransform;
            if (nodeRect == null) return false;
            point = nodeRect.anchoredPosition;
            return true;
        }

        private void ShowPopup(bool show)
        {
            if (Popup != null && Popup.activeSelf != show)
                Popup.SetActive(show);
        }

        private void WirePopupClose()
        {
            UnwirePopupClose();
            Button button = FindPopupCloseButton();
            if (button == null) return;

            MapPopupClose closer = button.GetComponent<MapPopupClose>();
            if (closer != null)
            {
                if (closer.Screen == null)
                    closer.Screen = this;
                return;
            }

            popupCloseButton = button;
            popupCloseButton.onClick.AddListener(ClosePopup);
            popupCloseWired = true;
        }

        private void UnwirePopupClose()
        {
            if (popupCloseWired && popupCloseButton != null)
                popupCloseButton.onClick.RemoveListener(ClosePopup);
            popupCloseButton = null;
            popupCloseWired = false;
        }

        private Button FindPopupCloseButton()
        {
            if (Popup == null) return null;
            Transform close = Popup.transform.Find("Panel/Close");
            if (close != null)
                return close.GetComponent<Button>();

            Button[] buttons = Popup.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null && buttons[i].name == "Close")
                    return buttons[i];
            }
            return null;
        }

        private int CurrentNodeId()
        {
            if (!Application.isPlaying) return 0;
            return RunMapState.CurrentNode;
        }

        private MapNodeView FindNode(int nodeId)
        {
            if (Nodes == null) return null;
            for (int i = 0; i < Nodes.Length; i++)
            {
                if (Nodes[i] != null && Nodes[i].NodeId == nodeId)
                    return Nodes[i];
            }
            return null;
        }

        private bool IsConnected(int from, int to)
        {
            MapNodeView node = FindNode(from);
            if (node == null || node.Connected == null) return false;
            for (int i = 0; i < node.Connected.Length; i++)
            {
                if (node.Connected[i] == to) return true;
            }
            return false;
        }

        private int FindPathIndex(int from, int to)
        {
            if (Paths == null) return -1;
            for (int i = 0; i < Paths.Length; i++)
            {
                if (Paths[i] != null && Paths[i].Connects(from, to))
                    return i;
            }
            return -1;
        }

        private MapPathView PathAt(int pathIndex)
        {
            if (Paths == null || pathIndex < 0 || pathIndex >= Paths.Length) return null;
            return Paths[pathIndex];
        }

        private static bool IsCombat(MapNodeView node)
        {
            return node.Kind == MapNodeKind.Fight || node.Kind == MapNodeKind.Boss;
        }
    }
}
