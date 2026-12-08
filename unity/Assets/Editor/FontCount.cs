using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// How many text font copies (TextCore <c>FontAsset</c>) are alive in the editor right now, grouped by font, with the
    /// memory of their atlas textures. Changes nothing. Through the Unity MCP, e.g.
    /// <c>FontCount.Now()</c> or <c>FontCount.Row("at the title", "C:/.../count.tsv")</c>.
    /// </summary>
    public static class FontCount
    {
        public struct Group
        {
            public string Font;
            public int Count, Atlases;
            public long Bytes;
        }

        /// <summary>
        /// Every live FontAsset made in memory (not an asset file), by family and style; "os:" marks the operating system's
        /// fallback fonts Unity loads by itself (population mode DynamicOS).
        /// </summary>
        public static List<Group> Groups()
        {
            var map = new SortedDictionary<string, Group>();
            foreach (var f in Resources.FindObjectsOfTypeAll<FontAsset>())
            {
                if (f == null || EditorUtility.IsPersistent(f)) continue;
                var key = (f.atlasPopulationMode == AtlasPopulationMode.DynamicOS ? "os:" : "") +
                          (f.sourceFontFile != null ? f.sourceFontFile.name : (f.faceInfo.familyName + " " + f.faceInfo.styleName).Trim());
                map.TryGetValue(key, out var g);
                g.Font = key;
                g.Count++;
                if (f.atlasTextures != null)
                    foreach (var t in f.atlasTextures)
                    {
                        if (t == null) continue;
                        g.Atlases++;
                        g.Bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
                    }
                map[key] = g;
            }
            return map.Values.ToList();
        }

        /// <summary>One line: the total, the game's fonts and the OS fallbacks, with atlas memory in MB.</summary>
        public static string Now()
        {
            var gs = Groups();
            int all = gs.Sum(g => g.Count), os = gs.Where(g => g.Font.StartsWith("os:")).Sum(g => g.Count);
            var mb = gs.Sum(g => g.Bytes) / 1048576.0;
            var ours = string.Join(", ", gs.Where(g => !g.Font.StartsWith("os:")).Select(g => $"{g.Font} {g.Count}"));
            return $"{all} live ({os} OS fallback), atlases {mb:0} MB; {ours}";
        }

        const string Header = "moment\tfont\tcopies\tatlases\tatlas_MB";

        /// <summary>Append the table for this moment to a TSV (one row per font plus a total row); returns <see cref="Now"/>.</summary>
        public static string Row(string moment, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var lines = new List<string>();
            if (!File.Exists(path)) lines.Add(Header);
            var gs = Groups();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var g in gs) lines.Add($"{moment}\t{g.Font}\t{g.Count}\t{g.Atlases}\t{(g.Bytes / 1048576.0).ToString("0.0", inv)}");
            lines.Add($"{moment}\tTOTAL\t{gs.Sum(g => g.Count)}\t{gs.Sum(g => g.Atlases)}\t{(gs.Sum(g => g.Bytes) / 1048576.0).ToString("0.0", inv)}");
            File.AppendAllLines(path, lines);
            return moment + ": " + Now();
        }
    }
}
