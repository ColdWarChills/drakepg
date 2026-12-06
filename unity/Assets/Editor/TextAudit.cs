using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;
using UnityEngine.UIElements;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// Measures the text that is really on screen in play mode, for the Steam Deck check (Valve: the smallest character
    /// at least 9 px tall at 1280x800, 12 recommended). Walks the live UI tree, keeps every text that is drawn (not empty,
    /// shown, not see-through, on screen) and works out how tall its capitals and its lowercase letters are in screen
    /// pixels at 1280x800, from the font's own metrics. Through the Unity MCP, e.g.
    /// <c>TextAudit.Begin(); TextAudit.Shoot("bag", "C:/tmp/bag.png", 1.5f); ... TextAudit.Write("C:/tmp/list.md");</c>
    /// Changes nothing in the game.
    /// </summary>
    public static class TextAudit
    {
        /// <summary>Valve's minimum and recommended height of the smallest character, in px at 1280x800.</summary>
        public const float Minimum = 9, Recommended = 12;

        [Serializable]
        public class Entry
        {
            public string screen, text, font;
            /// <summary>Font size in design px = screen px at 1280x800 (the design area is drawn 1:1 there).</summary>
            public float size;
            /// <summary>Capital and lowercase ("x") height in px at 1280x800.</summary>
            public float cap, low;
            /// <summary>Where it is in the shot (screen px, top-left origin) and whether it is in the shot at all.</summary>
            public float x, y, w, h;
            public bool inShot;
            /// <summary>"red" (capitals under 9 px), "orange" (9 to under 12) or "".</summary>
            public string mark;
        }

        [Serializable]
        class Dump
        {
            public List<Entry> entries = new List<Entry>();
            public List<string> shots = new List<string>();
        }

        static Dump dump = new Dump();
        static readonly Dictionary<string, (float cap, float low)> ratios = new Dictionary<string, (float, float)>();
        static readonly HashSet<string> seen = new HashSet<string>();

        /// <summary>What the last Shoot/Sample did ("busy" while one runs).</summary>
        public static string Status = "idle";

        public static void Begin()
        {
            dump = new Dump();
            seen.Clear();
            Status = "idle";
        }

        /// <summary>Capital and x height as a share of the font size, from the font's face info (cached per font).</summary>
        public static (float cap, float low) Ratio(Font font)
        {
            if (font == null) return (0, 0);
            if (ratios.TryGetValue(font.name, out var r)) return r;
            var fa = FontAsset.CreateFontAsset(font);
            var fi = fa.faceInfo;
            r = (fi.capLine / fi.pointSize, fi.meanLine / fi.pointSize);
            UnityEngine.Object.DestroyImmediate(fa, true);
            ratios[font.name] = r;
            return r;
        }

        static Font FontOf(TextElement t)
        {
            var def = t.resolvedStyle.unityFontDefinition;
            if (def.font != null) return def.font;
            return t.resolvedStyle.unityFont;
        }

        static readonly Regex Tags = new Regex("<[^>]+>");

        /// <summary>Same screen, font, size and words (digits as #) count once.</summary>
        static string KeyOf(Entry e) => $"{e.screen}|{e.font}|{e.size:0.0}|{Regex.Replace(e.text, "[0-9]+", "#")}";

        /// <summary>Every text drawn right now, as entries for `screen` (`inShot`: the picture taken this frame shows them).</summary>
        public static List<Entry> Scan(string screen, bool inShot)
        {
            var list = new List<Entry>();
            var design = GameRoot.I?.DesignRoot;
            if (design?.panel == null) return list;
            var tree = design.panel.visualTree;
            var designScale = Scale(design.worldTransform);
            // Panel px to screen px (1 with this project's constant pixel size panel).
            var toScreen = UnityEngine.Screen.width / Mathf.Max(1, tree.layout.width);
            var screenRect = new Rect(0, 0, tree.layout.width, tree.layout.height);
            Walk(tree, 1, screenRect, screen, designScale, toScreen, inShot, list);
            return list;
        }

        static float Scale(Matrix4x4 m) => ((Vector3)m.GetColumn(1)).magnitude;

        static void Walk(VisualElement e, float opacity, Rect clip, string screen, float designScale, float toScreen, bool inShot, List<Entry> list)
        {
            var rs = e.resolvedStyle;
            if (rs.display == DisplayStyle.None) return;
            opacity *= rs.opacity;
            if (opacity < 0.05f) return;
            var bound = e.worldBound;
            if (e is TextElement t && rs.visibility == Visibility.Visible && rs.color.a * opacity >= 0.05f)
            {
                var words = Tags.Replace(t.text ?? "", "").Trim();
                var shown = Rect.MinMaxRect(Mathf.Max(bound.xMin, clip.xMin), Mathf.Max(bound.yMin, clip.yMin),
                    Mathf.Min(bound.xMax, clip.xMax), Mathf.Min(bound.yMax, clip.yMax));
                if (words.Length > 0 && shown.width > 1 && shown.height > 1)
                {
                    var font = FontOf(t);
                    var (capR, lowR) = Ratio(font);
                    var size = rs.fontSize * Scale(e.worldTransform) / Mathf.Max(0.0001f, designScale);
                    var entry = new Entry
                    {
                        screen = screen,
                        text = words.Length > 48 ? words.Substring(0, 45) + "..." : words,
                        font = font != null ? font.name : "?",
                        size = Mathf.Round(size * 10) / 10,
                        cap = Mathf.Round(size * capR * 10) / 10,
                        low = Mathf.Round(size * lowR * 10) / 10,
                        x = shown.x * toScreen,
                        y = shown.y * toScreen,
                        w = shown.width * toScreen,
                        h = shown.height * toScreen,
                        inShot = inShot,
                    };
                    entry.text = entry.text.Replace("\n", " / ");
                    entry.mark = entry.cap < Minimum ? "red" : entry.cap < Recommended ? "orange" : "";
                    list.Add(entry);
                }
            }
            // Clipped by its parent: set inline (all this UI is built in code) or a scroll view's viewport.
            if (e.style.overflow.value == Overflow.Hidden || e.ClassListContains("unity-scroll-view__content-viewport")) clip = Rect.MinMaxRect(Mathf.Max(bound.xMin, clip.xMin), Mathf.Max(bound.yMin, clip.yMin),
                Mathf.Min(bound.xMax, clip.xMax), Mathf.Min(bound.yMax, clip.yMax));
            if (clip.width <= 0 || clip.height <= 0) return;
            var n = e.hierarchy.childCount;
            for (int i = 0; i < n; i++) Walk(e.hierarchy[i], opacity, clip, screen, designScale, toScreen, inShot, list);
        }

        static int Add(List<Entry> list)
        {
            var added = 0;
            foreach (var e in list)
                if (seen.Add(KeyOf(e)))
                {
                    dump.entries.Add(e);
                    added++;
                }
                else if (e.inShot)
                {
                    // Seen before only between pictures: take this frame's place, so the picture can box it.
                    var old = dump.entries.Find(o => KeyOf(o) == KeyOf(e));
                    if (old != null && !old.inShot)
                    {
                        old.inShot = true;
                        old.x = e.x; old.y = e.y; old.w = e.w; old.h = e.h;
                    }
                }
            return added;
        }

        /// <summary>After `delay` s: a picture of the screen to `path` and a scan of the same frame, filed under `screen`.</summary>
        public static void Shoot(string screen, string path, float delay = 0) => GameRoot.I.StartCoroutine(ShootLater(screen, path, delay));

        static IEnumerator ShootLater(string screen, string path, float delay)
        {
            Status = "busy";
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            var list = Scan(screen, true);
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
            // This frame's texts and boxes beside the picture (path + ".json"), for the picture sheets.
            System.IO.File.WriteAllText(path + ".json", "[" + string.Join(",", list.ConvertAll(e => JsonUtility.ToJson(e))) + "]");
            // Earlier entries of this screen are not in this picture unless seen again now.
            foreach (var e in dump.entries) if (e.screen == screen) e.inShot = false;
            var added = Add(list);
            dump.shots.Add(screen + "|" + path);
            Status = $"shot {screen}: {list.Count} texts, {added} new";
        }

        /// <summary>Scan every `every` s for `seconds` (floating numbers, tags, the log during a turn), no picture.</summary>
        public static void Sample(string screen, float seconds, float every = 0.1f) => GameRoot.I.StartCoroutine(SampleLoop(screen, seconds, every));

        static IEnumerator SampleLoop(string screen, float seconds, float every)
        {
            Status = "busy";
            var added = 0;
            for (float t = 0; t < seconds; t += every)
            {
                yield return new WaitForEndOfFrame();
                added += Add(Scan(screen, false));
                yield return new WaitForSecondsRealtime(every);
            }
            Status = $"sampled {screen}: {added} new";
        }

        /// <summary>The entries and shots as JSON (for the picture sheets).</summary>
        public static void WriteJson(string path) => System.IO.File.WriteAllText(path, JsonUtility.ToJson(dump, true));

        /// <summary>Per font: the font size where capitals reach 9 and 12 px and lowercase letters reach 9 px.</summary>
        public static string Thresholds()
        {
            var sb = new StringBuilder();
            foreach (var kv in ratios)
                sb.Append($"| {kv.Key} | {kv.Value.cap:0.000} | {kv.Value.low:0.000} | {Minimum / kv.Value.cap:0.0} | {Recommended / kv.Value.cap:0.0} | {Minimum / kv.Value.low:0.0} |\n");
            return sb.ToString();
        }

        /// <summary>The list for the designer: per screen the red and orange texts, then a table by font size and the totals.</summary>
        public static string Write(string path, string notReached = "")
        {
            var sb = new StringBuilder();
            var red = dump.entries.FindAll(e => e.mark == "red");
            var orange = dump.entries.FindAll(e => e.mark == "orange");
            sb.Append("# Steam Deck text check (1280x800)\n\n");
            sb.Append($"Valve: the smallest letter must be at least {Minimum} px tall at 1280x800 (they recommend {Recommended}).\n");
            sb.Append($"Red = capital letters under {Minimum} px (fails). Orange = capitals {Minimum} to under {Recommended} px (passes, below the recommended size).\n");
            sb.Append("Sizes are screen pixels on a Steam Deck (1280x800, where the game is drawn at 1:1). Each text counts once per screen (same words, font and size; numbers ignored).\n\n");
            sb.Append($"**{dump.entries.Count} texts measured: {red.Count} red, {orange.Count} orange.**\n\n");
            var screens = new List<string>();
            foreach (var e in dump.entries) if (!screens.Contains(e.screen)) screens.Add(e.screen);
            foreach (var s in screens)
            {
                var all = dump.entries.FindAll(e => e.screen == s);
                var bad = all.FindAll(e => e.mark != "");
                bad.Sort((a, b) => a.cap.CompareTo(b.cap));
                sb.Append($"## {s}\n\n{all.Count} texts: {bad.FindAll(e => e.mark == "red").Count} red, {bad.FindAll(e => e.mark == "orange").Count} orange.\n\n");
                if (bad.Count == 0) continue;
                sb.Append("| mark | text | font | font size | capital px | lowercase px |\n|---|---|---|---|---|---|\n");
                foreach (var e in bad)
                    sb.Append($"| {e.mark} | {e.text.Replace("|", "/")}{(e.inShot ? "" : " (not in the picture)")} | {e.font} | {e.size:0.#} | {e.cap:0.0} | {e.low:0.0} |\n");
                sb.Append("\n");
            }
            sb.Append("## By font size\n\n| font size | texts | red | orange | screens |\n|---|---|---|---|---|\n");
            var sizes = new SortedDictionary<float, List<Entry>>();
            foreach (var e in dump.entries)
            {
                if (!sizes.TryGetValue(e.size, out var l)) sizes[e.size] = l = new List<Entry>();
                l.Add(e);
            }
            foreach (var kv in sizes)
            {
                var on = new List<string>();
                foreach (var e in kv.Value) if (!on.Contains(e.screen)) on.Add(e.screen);
                sb.Append($"| {kv.Key:0.#} | {kv.Value.Count} | {kv.Value.FindAll(e => e.mark == "red").Count} | {kv.Value.FindAll(e => e.mark == "orange").Count} | {string.Join(", ", on)} |\n");
            }
            sb.Append($"\n**Totals: {red.Count} red, {orange.Count} orange, of {dump.entries.Count} texts.**\n\n");
            sb.Append("## The size each font needs\n\n| font | capital / size | lowercase / size | capitals 9 px from size | capitals 12 px from size | lowercase 9 px from size |\n|---|---|---|---|---|---|\n");
            sb.Append(Thresholds());
            if (!string.IsNullOrEmpty(notReached)) sb.Append($"\n## Not reached\n\n{notReached}\n");
            System.IO.File.WriteAllText(path, sb.ToString());
            return $"{dump.entries.Count} texts, {red.Count} red, {orange.Count} orange";
        }
    }
}
