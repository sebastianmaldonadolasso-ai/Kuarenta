using Malandro.Content;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Malandro.Flow
{
    /// <summary>
    /// Mapa de la run. Nodos, caminos, token y popup viven en la escena.
    /// El código no mueve esos objetos: solo el token sigue al nodo actual.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class MapScreen : MonoBehaviour
    {
        public MapNodeView[] Nodes;
        public MapPathView[] Paths;
        public RectTransform Token;
        public GameObject Popup;
        public TeamDefinition[] RivalPool;

        [Tooltip("Escena del combate.")]
        public string MatchScene = "MalandroMatch";

        [Tooltip("Desplazamiento del token respecto al centro del nodo.")]
        public Vector2 TokenOffset = new Vector2(0f, 70f);

        private void OnEnable()
        {
            if (Application.isPlaying)
                EnsureRun();
            Refresh();
        }

        public bool CanChoose(int nodeId)
        {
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
                RunMapState.MoveTo(nodeId, path);
            }

            if (IsCombat(node))
            {
                StartCombat(node, from);
                return;
            }

            RunMapState.MarkCleared(nodeId);
            Refresh();
            if (node.Kind == MapNodeKind.Event || node.Kind == MapNodeKind.Store)
                ShowPopup(true);
        }

        public void ClosePopup()
        {
            ShowPopup(false);
        }

        public void Refresh()
        {
            int current = CurrentNodeId();
            PlaceToken(current);
            if (Paths != null)
            {
                for (int i = 0; i < Paths.Length; i++)
                {
                    if (Paths[i] == null) continue;
                    bool taken = Application.isPlaying && RunMapState.IsPathTaken(i);
                    Paths[i].ShowTraversed(taken);
                }
            }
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
            RollRivals();
            ShuffleEvents();
        }

        private void RollRivals()
        {
            if (Nodes == null || RivalPool == null || RivalPool.Length == 0) return;
            TeamDefinition player = TeamSelectionState.ConfirmedTeam();
            for (int i = 0; i < Nodes.Length; i++)
            {
                MapNodeView node = Nodes[i];
                if (node == null || !IsCombat(node)) continue;
                int pick = Random.Range(0, RivalPool.Length);
                if (RivalPool.Length > 1 && player != null)
                {
                    int guard = 0;
                    while (RivalPool[pick] == player && guard < 8)
                    {
                        pick = Random.Range(0, RivalPool.Length);
                        guard++;
                    }
                }
                RunMapState.RivalIndex[node.NodeId] = pick;
            }
            RunMapState.Persist();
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
            RunMapState.BeginCombat(from, node.NodeId, rival);
            if (!string.IsNullOrEmpty(MatchScene))
            {
                EditorInspectorGuard.ReleaseSceneSelection();
                SceneManager.LoadScene(MatchScene);
            }
        }

        private TeamDefinition RivalFor(int nodeId)
        {
            if (RivalPool == null || RivalPool.Length == 0) return null;
            if (RunMapState.RivalIndex == null || nodeId < 0 || nodeId >= RunMapState.RivalIndex.Length)
                return RivalPool[0];
            int index = RunMapState.RivalIndex[nodeId];
            if (index < 0 || index >= RivalPool.Length) return RivalPool[0];
            return RivalPool[index];
        }

        private void PlaceToken(int nodeId)
        {
            if (Token == null) return;
            MapNodeView node = FindNode(nodeId);
            if (node == null) return;
            RectTransform nodeRect = node.transform as RectTransform;
            if (nodeRect == null) return;
            Token.anchoredPosition = nodeRect.anchoredPosition + TokenOffset;
        }

        private void ShowPopup(bool show)
        {
            if (Popup != null && Popup.activeSelf != show)
                Popup.SetActive(show);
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

        private static bool IsCombat(MapNodeView node)
        {
            return node.Kind == MapNodeKind.Fight || node.Kind == MapNodeKind.Boss;
        }
    }
}
