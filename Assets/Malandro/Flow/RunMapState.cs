using Malandro.Content;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Flow
{
    /// <summary>
    /// Run del mapa. Continuar en SeleccionDeck pide una run nueva.
    /// El combate pendiente y el rival viven aquí hasta ganar y volver a Mapa.
    /// </summary>
    public static class RunMapState
    {
        public static bool Active;
        public static bool NewRunRequested;
        public static int CurrentNode;
        public static int PendingFrom = -1;
        public static int PendingNode = -1;
        public static TeamDefinition PendingRival;
        public static bool[] Cleared;
        public static bool[] PathTaken;
        public static int[] RivalIndex;
        public static int[] EventOnNode;

        private const string ActiveKey = "Malandro.RunMap.Active";
        private const string NewRunKey = "Malandro.RunMap.NewRun";
        private const string CurrentKey = "Malandro.RunMap.Current";
        private const string PendingFromKey = "Malandro.RunMap.PendingFrom";
        private const string PendingNodeKey = "Malandro.RunMap.PendingNode";
        private const string RivalGuidKey = "Malandro.RunMap.RivalGuid";
        private const string ClearedKey = "Malandro.RunMap.Cleared";
        private const string PathKey = "Malandro.RunMap.Path";
        private const string RivalIndexKey = "Malandro.RunMap.RivalIndex";
        private const string EventKey = "Malandro.RunMap.Event";

        public static void RequestNewRun()
        {
            NewRunRequested = true;
            Active = false;
            PendingNode = -1;
            PendingFrom = -1;
            PendingRival = null;
            Persist();
        }

        public static bool ConsumeNewRun()
        {
            RestoreIfNeeded();
            if (!NewRunRequested) return false;
            NewRunRequested = false;
            Persist();
            return true;
        }

        public static void Begin(int nodeCount, int pathCount)
        {
            Active = true;
            CurrentNode = 0;
            PendingFrom = -1;
            PendingNode = -1;
            PendingRival = null;
            Cleared = new bool[nodeCount];
            PathTaken = new bool[pathCount];
            if (nodeCount > 0) Cleared[0] = true;
            RivalIndex = new int[nodeCount];
            EventOnNode = new int[nodeCount];
            for (int i = 0; i < nodeCount; i++)
            {
                RivalIndex[i] = -1;
                EventOnNode[i] = -1;
            }
            Persist();
        }

        public static bool IsCleared(int node)
        {
            RestoreIfNeeded();
            return Cleared != null && node >= 0 && node < Cleared.Length && Cleared[node];
        }

        public static void MarkCleared(int node)
        {
            RestoreIfNeeded();
            if (Cleared == null || node < 0 || node >= Cleared.Length) return;
            Cleared[node] = true;
            Persist();
        }

        public static void MoveTo(int node, int pathIndex)
        {
            RestoreIfNeeded();
            CurrentNode = node;
            if (PathTaken != null && pathIndex >= 0 && pathIndex < PathTaken.Length)
                PathTaken[pathIndex] = true;
            Persist();
        }

        public static bool IsPathTaken(int pathIndex)
        {
            RestoreIfNeeded();
            return PathTaken != null && pathIndex >= 0 && pathIndex < PathTaken.Length && PathTaken[pathIndex];
        }

        public static void BeginCombat(int fromNode, int node, TeamDefinition rival)
        {
            RestoreIfNeeded();
            PendingFrom = fromNode;
            PendingNode = node;
            PendingRival = rival;
            Persist();
        }

        public static bool HasPendingCombat()
        {
            RestoreIfNeeded();
            return Active && PendingNode >= 0;
        }

        public static TeamDefinition CombatRival()
        {
            RestoreIfNeeded();
            return PendingRival;
        }

        public static void CompletePendingCombat()
        {
            RestoreIfNeeded();
            if (PendingNode < 0) return;
            CurrentNode = PendingNode;
            MarkCleared(PendingNode);
            PendingNode = -1;
            PendingFrom = -1;
            PendingRival = null;
            Persist();
        }

        public static void AbandonPendingCombat()
        {
            RestoreIfNeeded();
            if (PendingFrom >= 0)
                CurrentNode = PendingFrom;
            PendingNode = -1;
            PendingFrom = -1;
            PendingRival = null;
            Persist();
        }

        public static void Persist()
        {
#if UNITY_EDITOR
            SessionState.SetBool(ActiveKey, Active);
            SessionState.SetBool(NewRunKey, NewRunRequested);
            SessionState.SetInt(CurrentKey, CurrentNode);
            SessionState.SetInt(PendingFromKey, PendingFrom);
            SessionState.SetInt(PendingNodeKey, PendingNode);
            SessionState.SetString(ClearedKey, PackBools(Cleared));
            SessionState.SetString(PathKey, PackBools(PathTaken));
            SessionState.SetString(RivalIndexKey, PackInts(RivalIndex));
            SessionState.SetString(EventKey, PackInts(EventOnNode));
            if (PendingRival == null)
            {
                SessionState.EraseString(RivalGuidKey);
            }
            else
            {
                string path = AssetDatabase.GetAssetPath(PendingRival);
                string guid = string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path);
                SessionState.SetString(RivalGuidKey, guid ?? string.Empty);
            }
#endif
        }

        private static void RestoreIfNeeded()
        {
#if UNITY_EDITOR
            if (Cleared != null) return;
            Active = SessionState.GetBool(ActiveKey, false);
            NewRunRequested = SessionState.GetBool(NewRunKey, false);
            CurrentNode = SessionState.GetInt(CurrentKey, 0);
            PendingFrom = SessionState.GetInt(PendingFromKey, -1);
            PendingNode = SessionState.GetInt(PendingNodeKey, -1);
            Cleared = UnpackBools(SessionState.GetString(ClearedKey, string.Empty));
            PathTaken = UnpackBools(SessionState.GetString(PathKey, string.Empty));
            RivalIndex = UnpackInts(SessionState.GetString(RivalIndexKey, string.Empty));
            EventOnNode = UnpackInts(SessionState.GetString(EventKey, string.Empty));
            string guid = SessionState.GetString(RivalGuidKey, string.Empty);
            if (!string.IsNullOrEmpty(guid))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path))
                    PendingRival = AssetDatabase.LoadAssetAtPath<TeamDefinition>(path);
            }
#endif
        }

        private static string PackBools(bool[] values)
        {
            if (values == null) return string.Empty;
            char[] chars = new char[values.Length];
            for (int i = 0; i < values.Length; i++)
                chars[i] = values[i] ? '1' : '0';
            return new string(chars);
        }

        private static bool[] UnpackBools(string packed)
        {
            if (string.IsNullOrEmpty(packed)) return null;
            bool[] values = new bool[packed.Length];
            for (int i = 0; i < packed.Length; i++)
                values[i] = packed[i] == '1';
            return values;
        }

        private static string PackInts(int[] values)
        {
            if (values == null) return string.Empty;
            return string.Join(",", values);
        }

        private static int[] UnpackInts(string packed)
        {
            if (string.IsNullOrEmpty(packed)) return null;
            string[] parts = packed.Split(',');
            int[] values = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                int parsed;
                values[i] = int.TryParse(parts[i], out parsed) ? parsed : -1;
            }
            return values;
        }
    }
}
