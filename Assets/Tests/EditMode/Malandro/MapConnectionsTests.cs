using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Grafo del mapa en Mapa.unity. El asmdef de tests no referencia Flow, así que se lee el YAML.
    /// </summary>
    public sealed class MapConnectionsTests
    {
        private const int BossKind = 4;
        private Dictionary<int, List<int>> links;
        private Dictionary<int, int> kinds;
        private HashSet<string> paths;

        [SetUp]
        public void Load()
        {
            string yaml = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes/Mapa.unity")).Replace("\r\n", "\n");
            links = new Dictionary<int, List<int>>();
            kinds = new Dictionary<int, int>();
            paths = new HashSet<string>();
            foreach (Match m in Regex.Matches(yaml, @"NodeId: (\d+)\n  Kind: (\d+)\n  Connected: ?([0-9a-f]*)"))
            {
                int id = int.Parse(m.Groups[1].Value);
                kinds[id] = int.Parse(m.Groups[2].Value);
                var list = new List<int>();
                string hex = m.Groups[3].Value;
                for (int i = 0; i + 8 <= hex.Length; i += 8)
                    list.Add(System.Convert.ToInt32(hex.Substring(i, 2), 16));
                links[id] = list;
            }
            foreach (Match m in Regex.Matches(yaml, @"FromNode: (\d+)\n  ToNode: (\d+)"))
                paths.Add(Key(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value)));
            Assert.That(links.Count, Is.GreaterThan(0));
        }

        private static string Key(int a, int b)
        {
            return Mathf.Min(a, b) + "-" + Mathf.Max(a, b);
        }

        [Test]
        public void CenterEvent_ConnectsBothFightsAndTheBoss()
        {
            CollectionAssert.Contains(links[7], 9);
            CollectionAssert.Contains(links[10], 9);
            CollectionAssert.AreEqual(new[] { 15 }, links[9]);
            Assert.That(kinds[15], Is.EqualTo(BossKind));
        }

        [Test]
        public void BottomRoute_HasFiveFights()
        {
            int[] route = { 0, 1, 2, 3, 4, 6, 10, 11, 12, 14, 15 };
            int[] expected = { 0, 1, 1, 2, 3, 1, 1, 2, 1, 3, BossKind };
            for (int i = 0; i < route.Length; i++)
            {
                Assert.That(kinds[route[i]], Is.EqualTo(expected[i]), "node " + route[i]);
                if (i > 0) CollectionAssert.Contains(links[route[i - 1]], route[i]);
            }
        }

        [Test]
        public void EveryConnection_HasAPath()
        {
            var used = new HashSet<string>();
            foreach (var pair in links)
            {
                foreach (int other in pair.Value)
                {
                    Assert.That(links.ContainsKey(other), Is.True, pair.Key + " -> " + other);
                    Assert.That(paths.Contains(Key(pair.Key, other)), Is.True, "no path " + Key(pair.Key, other));
                    used.Add(Key(pair.Key, other));
                }
            }
            CollectionAssert.AreEquivalent(paths, used);
        }

        /// <summary>
        /// Los nodos cerrados no se pueden volver a elegir. Donde se juntan dos caminos,
        /// retroceder por la otra rama dejaría la run sin salida.
        /// </summary>
        [Test]
        public void EveryRoute_ReachesTheBoss()
        {
            Walk(0, new HashSet<int> { 0 });
        }

        private void Walk(int node, HashSet<int> cleared)
        {
            if (kinds[node] == BossKind) return;
            bool advanced = false;
            foreach (int next in links[node])
            {
                if (cleared.Contains(next)) continue;
                advanced = true;
                cleared.Add(next);
                Walk(next, cleared);
                cleared.Remove(next);
            }
            Assert.That(advanced, Is.True, "dead end at node " + node);
        }
    }
}
