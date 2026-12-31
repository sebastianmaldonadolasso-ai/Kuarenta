using System;
using System.Collections.Generic;

namespace Malandro.Flow
{
    /// <summary>
    /// Arma el grafo del mapa de prueba. No crea objetos: eso lo hace la escena.
    /// </summary>
    public sealed class ProceduralMapGraph
    {
        public sealed class Node
        {
            public int Id;
            public int Column;
            public int Lane;
            public MapNodeKind Kind;
            public readonly List<int> Next = new List<int>();
        }

        public readonly List<Node> Nodes = new List<Node>();
        public int StartId;
        public int BossId;
        public int SeedUsed;
        public int ShortestCombats;
        public int LongestCombats;
        public int Cuts;
        public int StartPaths;
        public int RareMinColumn;
        public string Error;

        public static ProceduralMapGraph Build(
            int branches,
            int length,
            int teamFights,
            int miniBosses,
            int stores,
            int events,
            int surprises,
            int rares,
            int rareMinColumn,
            int startMin,
            int startMax,
            int seed)
        {
            var graph = new ProceduralMapGraph();
            branches = Clamp(branches, 2, 5);
            length = Clamp(length, 4, 12);
            teamFights = Math.Max(1, teamFights);
            miniBosses = Math.Max(0, miniBosses);
            stores = Math.Max(0, stores);
            events = Math.Max(0, events);
            surprises = Math.Max(0, surprises);
            rares = Math.Max(0, rares);
            rareMinColumn = RareFloor(length, rareMinColumn);
            startMin = Clamp(startMin, 1, branches);
            startMax = Clamp(startMax, startMin, branches);

            int middle = startMax + (length - 1) * branches;
            int reserved = teamFights + miniBosses + stores + events + surprises + rares;
            if (reserved > middle)
            {
                graph.Error = "No caben " + reserved + " nodos pedidos en " + middle + " huecos. Sube Ramas o Largo.";
                return graph;
            }

            int startSeed = seed == 0 ? 1 : seed;
            var startRng = new Random(startSeed);
            int chosenStart = startMin + startRng.Next(startMax - startMin + 1);
            for (int attempt = 0; attempt < 160; attempt++)
            {
                int trySeed = startSeed + attempt * 997;
                if (graph.TryBuild(branches, length, teamFights, miniBosses, stores, events, surprises, rares, rareMinColumn, chosenStart, chosenStart, trySeed))
                {
                    graph.SeedUsed = trySeed;
                    graph.RareMinColumn = rareMinColumn;
                    graph.Error = null;
                    return graph;
                }
            }

            graph.Error = "No salió un mapa válido con esas cantidades. Prueba otra semilla, más largo o menos tiendas.";
            return graph;
        }

        private bool TryBuild(
            int branches,
            int length,
            int teamFights,
            int miniBosses,
            int stores,
            int events,
            int surprises,
            int rares,
            int rareMinColumn,
            int startMin,
            int startMax,
            int seed)
        {
            Nodes.Clear();
            Cuts = 0;
            RareMinColumn = rareMinColumn;
            var rng = new Random(seed);
            StartId = Add(0, 0, MapNodeKind.Start);
            int[,] ids = new int[length + 1, branches];
            for (int column = 0; column <= length; column++)
            {
                for (int lane = 0; lane < branches; lane++)
                    ids[column, lane] = -1;
            }

            int startCount = startMin + rng.Next(startMax - startMin + 1);
            StartPaths = startCount;
            OpenLanes(ids, 1, startCount, branches, rng);
            for (int column = 2; column <= length; column++)
            {
                int width = CountLanes(ids, column - 1, branches);
                if (width < branches && (width < 3 || rng.Next(100) < 55))
                    width++;
                if (width > branches) width = branches;
                OpenLanes(ids, column, width, branches, rng, ids, column - 1);
            }

            int reserved = teamFights + miniBosses + stores + events + surprises + rares;
            EnsureRoom(ids, length, branches, reserved, rng);

            int middle = 0;
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].Kind != MapNodeKind.Start) middle++;
            }
            if (reserved > middle) return false;

            BossId = Add(length + 1, 0, MapNodeKind.Boss);
            for (int lane = 0; lane < branches; lane++)
            {
                if (ids[1, lane] >= 0)
                    Link(StartId, ids[1, lane]);
            }

            for (int column = 1; column < length; column++)
            {
                for (int lane = 0; lane < branches; lane++)
                {
                    if (ids[column, lane] < 0) continue;
                    int straight = ids[column + 1, lane] >= 0 ? lane : NearestLane(ids, column + 1, lane, branches);
                    bool cut = branches > 1 && rng.Next(100) < 40;
                    int other = NeighborLane(ids, column + 1, straight, branches, rng);
                    if (cut && other != straight && ids[column + 1, other] >= 0)
                    {
                        Link(ids[column, lane], ids[column + 1, other]);
                        Cuts++;
                    }
                    else
                    {
                        Link(ids[column, lane], ids[column + 1, straight]);
                        if (rng.Next(100) < 55)
                        {
                            int side = NeighborLane(ids, column + 1, straight, branches, rng);
                            if (side != straight && ids[column + 1, side] >= 0)
                                Link(ids[column, lane], ids[column + 1, side]);
                        }
                    }
                }

                for (int lane = 0; lane < branches; lane++)
                {
                    if (ids[column, lane] >= 0 && Nodes[ids[column, lane]].Next.Count == 0)
                    {
                        int next = NearestLane(ids, column + 1, lane, branches);
                        if (next >= 0) Link(ids[column, lane], ids[column + 1, next]);
                    }
                    if (ids[column + 1, lane] < 0) continue;
                    if (HasParentInColumn(ids[column + 1, lane], column)) continue;
                    int parent = NearestLane(ids, column, lane, branches);
                    if (parent >= 0) Link(ids[column, parent], ids[column + 1, lane]);
                }
            }

            if (Cuts == 0 && length > 2)
            {
                int fromLane = FirstLane(ids, 1, branches);
                int toLane = FirstLane(ids, 2, branches);
                int other = NeighborLane(ids, 2, toLane, branches, rng);
                if (fromLane >= 0 && other >= 0 && other != toLane && ids[2, other] >= 0)
                {
                    if (ids[2, toLane] >= 0)
                        Unlink(ids[1, fromLane], ids[2, toLane]);
                    Link(ids[1, fromLane], ids[2, other]);
                    if (ids[2, toLane] >= 0 && !HasParentInColumn(ids[2, toLane], 1))
                        Link(ids[1, fromLane], ids[2, toLane]);
                    Cuts++;
                }
            }

            for (int lane = 0; lane < branches; lane++)
            {
                if (ids[length, lane] >= 0)
                    Link(ids[length, lane], BossId);
            }

            var free = new List<int>();
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].Kind == MapNodeKind.Start || Nodes[i].Kind == MapNodeKind.Boss) continue;
                free.Add(Nodes[i].Id);
            }

            if (!PlaceMiniBosses(ids, length, branches, miniBosses, rng, free)) return false;
            if (!PlaceFirstColumn(ids, branches, rng, free)) return false;
            if (!PlaceRares(rares, rareMinColumn, rng, free)) return false;
            if (!PlaceFights(teamFights, rng, free)) return false;
            if (!PlaceStores(stores, rng, free)) return false;
            if (!PlaceSurprises(surprises, rng, free)) return false;
            int eventsLeft = events - Count(MapNodeKind.Event);
            if (eventsLeft < 0) eventsLeft = 0;
            if (!PlaceEvents(eventsLeft, free)) return false;
            FillRest(free);

            if (!FirstColumnValid(ids, branches)) return false;
            if (HasAdjacentStores()) return false;
            if (Count(MapNodeKind.Fight) != teamFights) return false;
            if (Count(MapNodeKind.MiniBoss) != miniBosses) return false;
            if (Count(MapNodeKind.Surprise) != surprises) return false;
            if (Count(MapNodeKind.Rare) != rares) return false;
            if (!RaresPastFloor(rareMinColumn)) return false;
            if (!AllReachBoss()) return false;

            MeasureRoutes();
            int shortLimit = StartPaths <= 1 ? 4 : 2;
            return ShortestCombats <= shortLimit && LongestCombats >= 5 && ShortestCombats < LongestCombats;
        }

        private bool PlaceMiniBosses(int[,] ids, int length, int branches, int miniBosses, Random rng, List<int> free)
        {
            var late = new List<int>();
            int firstLate = Math.Max(2, length - 1);
            for (int column = length; column >= firstLate; column--)
            {
                for (int lane = 0; lane < branches; lane++)
                {
                    if (ids[column, lane] >= 0)
                        late.Add(ids[column, lane]);
                }
            }

            Shuffle(late, rng);
            int placed = 0;
            for (int i = 0; i < late.Count && placed < miniBosses; i++)
            {
                int id = late[i];
                if (!free.Contains(id)) continue;
                Nodes[id].Kind = MapNodeKind.MiniBoss;
                free.Remove(id);
                placed++;
            }

            return placed == miniBosses;
        }

        private bool PlaceFirstColumn(int[,] ids, int branches, Random rng, List<int> free)
        {
            var first = new List<int>();
            for (int lane = 0; lane < branches; lane++)
            {
                int id = ids[1, lane];
                if (id >= 0 && free.Contains(id)) first.Add(id);
            }

            if (first.Count == 0) return false;
            Shuffle(first, rng);
            bool anyFight = false;
            for (int i = 0; i < first.Count; i++)
            {
                int id = first[i];
                bool fight = rng.Next(100) < 55;
                Nodes[id].Kind = fight ? MapNodeKind.Fight : MapNodeKind.Event;
                if (fight) anyFight = true;
                free.Remove(id);
            }

            if (!anyFight)
            {
                Nodes[first[0]].Kind = MapNodeKind.Fight;
            }

            return true;
        }

        private bool PlaceFights(int teamFights, Random rng, List<int> free)
        {
            int have = Count(MapNodeKind.Fight);
            if (have > teamFights) return false;
            Shuffle(free, rng);
            int need = teamFights - have;
            if (free.Count < need) return false;
            for (int i = 0; i < need; i++)
            {
                int id = free[0];
                free.RemoveAt(0);
                Nodes[id].Kind = MapNodeKind.Fight;
            }

            return true;
        }

        private bool PlaceSurprises(int surprises, Random rng, List<int> free)
        {
            Shuffle(free, rng);
            if (free.Count < surprises) return false;
            for (int i = 0; i < surprises; i++)
            {
                int id = free[0];
                free.RemoveAt(0);
                Nodes[id].Kind = MapNodeKind.Surprise;
            }

            return true;
        }

        private void EnsureRoom(int[,] ids, int length, int branches, int reserved, Random rng)
        {
            int middle = 0;
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].Kind != MapNodeKind.Start) middle++;
            }

            int guard = 0;
            while (middle < reserved && guard < length * branches)
            {
                guard++;
                bool opened = false;
                for (int column = length; column >= 2 && !opened; column--)
                {
                    int lane = BestClosedLane(ids, column, branches, rng);
                    if (lane < 0) continue;
                    ids[column, lane] = Add(column, lane, MapNodeKind.Event);
                    middle++;
                    opened = true;
                }

                if (!opened) break;
            }
        }

        private bool PlaceRares(int rares, int rareMinColumn, Random rng, List<int> free)
        {
            if (rares <= 0) return true;
            var late = new List<int>();
            for (int i = 0; i < free.Count; i++)
            {
                int id = free[i];
                if (Nodes[id].Column >= rareMinColumn)
                    late.Add(id);
            }

            if (late.Count < rares) return false;
            Shuffle(late, rng);
            for (int i = 0; i < rares; i++)
            {
                int id = late[i];
                Nodes[id].Kind = MapNodeKind.Rare;
                free.Remove(id);
            }

            return true;
        }

        private bool RaresPastFloor(int rareMinColumn)
        {
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].Kind != MapNodeKind.Rare) continue;
                if (Nodes[i].Column < rareMinColumn) return false;
                if (Nodes[i].Column <= 0) return false;
            }

            return true;
        }

        /// <summary>
        /// El evento raro no entra al inicio ni a los primeros tramos.
        /// El piso es el segmento pedido, nunca antes del cuarto, y siempre pasado la mitad.
        /// </summary>
        public static int RareFloor(int length, int rareMinColumn)
        {
            length = Clamp(length, 4, 12);
            int floor = rareMinColumn;
            if (floor < 4) floor = 4;
            int pastHalf = length / 2 + 1;
            if (floor < pastHalf) floor = pastHalf;
            if (floor > length) floor = length;
            return floor;
        }

        private bool PlaceStores(int stores, Random rng, List<int> free)
        {
            Shuffle(free, rng);
            int placed = 0;
            for (int i = 0; i < free.Count && placed < stores; i++)
            {
                int id = free[i];
                if (TouchesStore(id)) continue;
                Nodes[id].Kind = MapNodeKind.Store;
                placed++;
            }

            if (placed < stores) return false;
            for (int i = free.Count - 1; i >= 0; i--)
            {
                if (Nodes[free[i]].Kind == MapNodeKind.Store)
                    free.RemoveAt(i);
            }

            return true;
        }

        private bool PlaceEvents(int events, List<int> free)
        {
            int placed = 0;
            for (int i = 0; i < free.Count && placed < events; i++)
            {
                Nodes[free[i]].Kind = MapNodeKind.Event;
                placed++;
            }

            if (placed < events) return false;
            free.RemoveRange(0, placed);
            return true;
        }

        private void FillRest(List<int> free)
        {
            for (int i = 0; i < free.Count; i++)
                Nodes[free[i]].Kind = MapNodeKind.Event;
            free.Clear();
        }

        private bool FirstColumnValid(int[,] ids, int branches)
        {
            bool anyFight = false;
            bool anyNode = false;
            for (int lane = 0; lane < branches; lane++)
            {
                if (ids[1, lane] < 0) continue;
                anyNode = true;
                MapNodeKind kind = Nodes[ids[1, lane]].Kind;
                if (kind == MapNodeKind.Store) return false;
                if (kind == MapNodeKind.Fight || kind == MapNodeKind.MiniBoss) anyFight = true;
            }

            if (!anyNode) return false;

            return anyFight;
        }

        private bool HasAdjacentStores()
        {
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].Kind != MapNodeKind.Store) continue;
                for (int n = 0; n < Nodes[i].Next.Count; n++)
                {
                    if (Nodes[Nodes[i].Next[n]].Kind == MapNodeKind.Store)
                        return true;
                }
            }

            return false;
        }

        private bool TouchesStore(int id)
        {
            if (Nodes[id].Kind == MapNodeKind.Store) return true;
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].Next.Contains(id) && Nodes[i].Kind == MapNodeKind.Store)
                    return true;
            }

            for (int n = 0; n < Nodes[id].Next.Count; n++)
            {
                if (Nodes[Nodes[id].Next[n]].Kind == MapNodeKind.Store)
                    return true;
            }

            return false;
        }

        private void MeasureRoutes()
        {
            ShortestCombats = int.MaxValue;
            LongestCombats = 0;
            Walk(StartId, 0);
            if (ShortestCombats == int.MaxValue) ShortestCombats = 0;
        }

        private void Walk(int id, int combats)
        {
            MapNodeKind kind = Nodes[id].Kind;
            if (kind == MapNodeKind.Fight || kind == MapNodeKind.MiniBoss || kind == MapNodeKind.Boss)
                combats++;
            if (id == BossId)
            {
                if (combats < ShortestCombats) ShortestCombats = combats;
                if (combats > LongestCombats) LongestCombats = combats;
                return;
            }

            for (int i = 0; i < Nodes[id].Next.Count; i++)
                Walk(Nodes[id].Next[i], combats);
        }

        private int Add(int column, int lane, MapNodeKind kind)
        {
            var node = new Node();
            node.Id = Nodes.Count;
            node.Column = column;
            node.Lane = lane;
            node.Kind = kind;
            Nodes.Add(node);
            return node.Id;
        }

        private void Link(int from, int to)
        {
            if (!Nodes[from].Next.Contains(to))
                Nodes[from].Next.Add(to);
        }

        private void Unlink(int from, int to)
        {
            Nodes[from].Next.Remove(to);
        }

        private void OpenLanes(int[,] ids, int column, int width, int branches, Random rng)
        {
            OpenLanes(ids, column, width, branches, rng, null, 0);
        }

        private void OpenLanes(int[,] ids, int column, int width, int branches, Random rng, int[,] previous, int previousColumn)
        {
            if (width < 1) width = 1;
            if (width > branches) width = branches;
            int open = 0;
            if (previous != null)
            {
                for (int lane = 0; lane < branches && open < width; lane++)
                {
                    if (previous[previousColumn, lane] < 0) continue;
                    ids[column, lane] = Add(column, lane, MapNodeKind.Event);
                    open++;
                }
            }

            while (open < width)
            {
                int lane = BestClosedLane(ids, column, branches, rng);
                if (lane < 0) break;
                ids[column, lane] = Add(column, lane, MapNodeKind.Event);
                open++;
            }
        }

        private static int BestClosedLane(int[,] ids, int column, int branches, Random rng)
        {
            int best = -1;
            int bestScore = int.MaxValue;
            int center = (branches - 1) / 2;
            for (int lane = 0; lane < branches; lane++)
            {
                if (ids[column, lane] >= 0) continue;
                int score = Math.Abs(lane - center) * 10 + rng.Next(3);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = lane;
                }
            }

            return best;
        }

        private static int CountLanes(int[,] ids, int column, int branches)
        {
            int count = 0;
            for (int lane = 0; lane < branches; lane++)
            {
                if (ids[column, lane] >= 0) count++;
            }

            return count;
        }

        private static int FirstLane(int[,] ids, int column, int branches)
        {
            for (int lane = 0; lane < branches; lane++)
            {
                if (ids[column, lane] >= 0) return lane;
            }

            return -1;
        }

        private static int NearestLane(int[,] ids, int column, int lane, int branches)
        {
            if (lane >= 0 && lane < branches && ids[column, lane] >= 0) return lane;
            for (int distance = 1; distance < branches; distance++)
            {
                int left = lane - distance;
                int right = lane + distance;
                if (left >= 0 && ids[column, left] >= 0) return left;
                if (right < branches && ids[column, right] >= 0) return right;
            }

            return FirstLane(ids, column, branches);
        }

        private static int NeighborLane(int[,] ids, int column, int lane, int branches, Random rng)
        {
            var options = new List<int>();
            for (int other = 0; other < branches; other++)
            {
                if (other == lane || ids[column, other] < 0) continue;
                if (Math.Abs(other - lane) == 1) options.Add(other);
            }

            if (options.Count == 0)
            {
                for (int other = 0; other < branches; other++)
                {
                    if (other != lane && ids[column, other] >= 0)
                        options.Add(other);
                }
            }

            if (options.Count == 0) return lane;
            return options[rng.Next(options.Count)];
        }

        private bool AllReachBoss()
        {
            var seen = new bool[Nodes.Count];
            var stack = new List<int>();
            stack.Add(StartId);
            seen[StartId] = true;
            while (stack.Count > 0)
            {
                int id = stack[stack.Count - 1];
                stack.RemoveAt(stack.Count - 1);
                for (int i = 0; i < Nodes[id].Next.Count; i++)
                {
                    int next = Nodes[id].Next[i];
                    if (seen[next]) continue;
                    seen[next] = true;
                    stack.Add(next);
                }
            }

            if (!seen[BossId]) return false;
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (!seen[i]) return false;
                if (Nodes[i].Id != BossId && Nodes[i].Next.Count == 0) return false;
            }

            return true;
        }

        private bool HasParentInColumn(int id, int column)
        {
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].Column == column && Nodes[i].Next.Contains(id))
                    return true;
            }

            return false;
        }

        private int Count(MapNodeKind kind)
        {
            int count = 0;
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].Kind == kind) count++;
            }

            return count;
        }

        private static void Shuffle(List<int> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                int swap = list[i];
                list[i] = list[j];
                list[j] = swap;
            }
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
