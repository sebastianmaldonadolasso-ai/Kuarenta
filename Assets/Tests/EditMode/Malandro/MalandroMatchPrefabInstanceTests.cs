using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Malandro.Tests
{
    /// <summary>
    /// Guards MalandroMatch.unity MatchCanvas PrefabInstance overrides against missing
    /// source fileIDs (stale overrides after SuperCaida extract / merges). Those missing
    /// targets surface as Unity "Prefab mismatch" errors when MatchCanvas reimports.
    /// </summary>
    public sealed class MalandroMatchPrefabInstanceTests
    {
        private const string MatchCanvasGuid = "029a301717cff1d48aa1edada96c88af";
        private const string SuperCaidaBannerGuid = "c4a8f1e29b7d4650a3e6c8d1f0b2a495";
        private const long NestedBannerPrefabInstanceId = 81022001001001001L;
        private const long FileIdMask = 0x7FFFFFFFFFFFFFFF;

        private static string ScenePath =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "Scenes/MalandroMatch.unity"));

        private static string CanvasPath =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "Malandro/Prefabs/Combat/MatchCanvas.prefab"));

        private static string BannerPath =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "Malandro/Prefabs/Combat/SuperCaidaBanner.prefab"));

        [Test]
        public void MalandroMatch_MatchCanvasOverrides_TargetExistingPrefabObjects()
        {
            Assert.That(File.Exists(ScenePath), Is.True);
            Assert.That(File.Exists(CanvasPath), Is.True);
            Assert.That(File.Exists(BannerPath), Is.True);

            HashSet<string> resolvable = BuildResolvableMatchCanvasIds(
                File.ReadAllText(CanvasPath),
                File.ReadAllText(BannerPath));

            string scene = File.ReadAllText(ScenePath);
            var targetRe = new Regex(
                @"target:\s*\{fileID:\s*(\d+),\s*guid:\s*" + MatchCanvasGuid + @",\s*type:\s*3\}",
                RegexOptions.CultureInvariant);
            var missing = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match m in targetRe.Matches(scene))
            {
                string fid = m.Groups[1].Value;
                if (!seen.Add(fid))
                    continue;
                if (!resolvable.Contains(fid))
                    missing.Add(fid);
            }

            Assert.That(missing, Is.Empty,
                "MalandroMatch.unity has MatchCanvas PrefabInstance overrides for fileIDs that do not exist in MatchCanvas (or its nested SuperCaidaBanner). Remove/rebind these stale overrides:\n"
                + string.Join("\n", missing));
        }

        private static HashSet<string> BuildResolvableMatchCanvasIds(string canvasYaml, string bannerYaml)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match m in Regex.Matches(canvasYaml, @"^--- !u!\d+ &(\d+)", RegexOptions.Multiline))
                ids.Add(m.Groups[1].Value);

            // Nested SuperCaidaBanner objects are addressable from the scene via
            // (PrefabInstanceId ^ sourceFileId) & 0x7fffffffffffffff local IDs.
            foreach (Match m in Regex.Matches(bannerYaml, @"^--- !u!\d+ &(\d+)", RegexOptions.Multiline))
            {
                long sourceId;
                if (!long.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out sourceId))
                    continue;
                long local = (NestedBannerPrefabInstanceId ^ sourceId) & FileIdMask;
                ids.Add(local.ToString(CultureInfo.InvariantCulture));
            }

            return ids;
        }
    }
}
