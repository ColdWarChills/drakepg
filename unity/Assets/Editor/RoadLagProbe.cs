using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// What a big skill of the road costs, by name (2026-12-25, his "bigger skills are lagging ... make it butter smooth"). In Play:
    /// RoadLagProbe.Run(file, progress, fight, seconds) lets RoadFrameLog play one fight on a copy of `progress` and records it with Unity's
    /// profiler; when it is over, `file` + ".costs.txt" says for every big skill what its heaviest frames were busy with on the main and the
    /// render thread, and what a big skill costs more than a quiet frame. Without the profiler (names: false) only the frame times: the
    /// profiler makes every frame a little longer.
    /// </summary>
    public static class RoadLagProbe
    {
        public static string Status = "idle";
        /// <summary>With names: also what Unity's own windows do between two pictures; also who makes memory, by method (`file` + ".allocs.txt", slow).</summary>
        public static bool Windows, Makers;
        static readonly List<(int frame, string name)> marks = new List<(int, string)>();
        /// <summary>Not work: the frame waits.</summary>
        static readonly string[] Waits = { "WaitForTargetFPS", "Gfx.WaitForPresentOnGfxThread", "Gfx.WaitForGfxCommandsFromMainThread", "Gfx.WaitForRenderThread", "Semaphore.WaitForSignal", "Idle", "WaitForJobGroupID", "Gfx.PresentFrame", "GfxDeviceD3D12.WaitForLastPresent", "Gfx.WaitForLastPresentation" };

        public static string Run(string file, string progress, int fight = 5, float seconds = 28, bool names = true, int cap = 0, int fights = 1, float every = 1.9f)
        {
            if (RoadFrameLog.Running || GameRoot.I == null) return "Need Play and no log running.";
            marks.Clear();
            RoadFrameLog.Cast = name => marks.Add((ProfilerDriver.lastFrameIndex + 1, name));
            string said = RoadFrameLog.Begin(new RoadFrameLog.Plan { File = file, Progress = progress, Fight = fight, Seconds = seconds, Cap = cap, Fights = fights, Every = every });
            Take(names, cap != 0);
            GameRoot.I.StartCoroutine(Loop(file, names));
            return said;
        }

        // What Unity was set to before a run. It is put back when the run is over, and also when Play ends in the middle of it: a coroutine's own
        // `finally` does not run then, and the profiler would go on recording and slow down every Play after it.
        static bool held, named, paced, was, editor, stacks;
        static object before;

        static void Take(bool names, bool pace)
        {
            if (!held)
            {
                held = true;
                was = ProfilerDriver.enabled;
                editor = ProfilerDriver.profileEditor;
                stacks = UnityEngine.Profiling.Profiler.enableAllocationCallstacks;
                before = Kept?.GetValue(null);
            }
            named = names;
            paced = pace;
            // A pace of its own: not in the screen's rhythm.
            if (paced) PlaySync.Turn(false);
            EditorApplication.playModeStateChanged -= Ends;
            EditorApplication.playModeStateChanged += Ends;
        }

        static void GiveBack()
        {
            EditorApplication.playModeStateChanged -= Ends;
            RoadFrameLog.Cast = null;
            if (!held) return;
            held = false;
            ProfilerDriver.enabled = was;
            ProfilerDriver.profileEditor = editor;
            UnityEngine.Profiling.Profiler.enableAllocationCallstacks = stacks;
            if (named && before != null) Kept.SetValue(null, before);
            if (paced) PlaySync.Turn(ClimbSettings.Vsync);
            if (!Status.StartsWith("done")) Status = "stopped early";
        }

        static void Ends(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.ExitingPlayMode) return;
            // The Game view's own rhythm is put back by PlaySync then.
            paced = false;
            GiveBack();
        }

        static PropertyInfo Kept => typeof(ProfilerDriver).Assembly.GetType("UnityEditor.Profiling.ProfilerUserSettings")?.GetProperty("frameCount", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        static IEnumerator Loop(string file, bool names)
        {
            Status = "running";
            try
            {
                while (!(GameRoot.I.Screen is RoadScreen) && RoadFrameLog.Running) yield return null;
                if (names)
                {
                    Kept?.SetValue(null, 2000);
                    ProfilerDriver.profileEditor = Windows;
                    UnityEngine.Profiling.Profiler.enableAllocationCallstacks = Makers;
                    ProfilerDriver.ClearAllFrames();
                    ProfilerDriver.enabled = true;
                }
                while (RoadFrameLog.Running && !RoadFrameLog.Status.StartsWith("done")) yield return null;
                ProfilerDriver.enabled = false;
                while (RoadFrameLog.Running) yield return null;
                if (names) File.WriteAllText(Path.ChangeExtension(file, null) + ".costs.txt", Costs());
                if (names && Makers) File.WriteAllText(Path.ChangeExtension(file, null) + ".allocs.txt", Allocs());
                Status = "done: " + RoadFrameLog.Status;
            }
            finally { GiveBack(); }
        }

        sealed class Frame { public int At; public double Busy; public Dictionary<string, double> Main, Render; public double Kb; }

        static Dictionary<string, double> Own(int frame, int thread, out string of, out double kb)
        {
            of = null;
            kb = 0;
            using (var v = ProfilerDriver.GetRawFrameDataView(frame, thread))
            {
                if (!v.valid) return null;
                of = v.threadName;
                var own = new Dictionary<string, double>();
                int alloc = v.GetMarkerId("GC.Alloc");
                // Every sample's own time: its time less its children's.
                var open = new Stack<(int left, string name, double time)>();
                for (int i = 0; i < v.sampleCount; i++)
                {
                    string name = v.GetSampleName(i) ?? "?";
                    double ms = v.GetSampleTimeMs(i);
                    if (v.GetSampleMarkerId(i) == alloc && v.GetSampleMetadataCount(i) > 0) kb += v.GetSampleMetadataAsLong(i, 0) / 1024.0;
                    own[name] = (own.TryGetValue(name, out var a) ? a : 0) + ms;
                    while (open.Count > 0 && open.Peek().left == 0) open.Pop();
                    if (open.Count > 0)
                    {
                        var p = open.Pop();
                        own[p.name] -= ms;
                        open.Push((p.left - 1, p.name, p.time));
                    }
                    int kids = v.GetSampleChildrenCount(i);
                    if (kids > 0) open.Push((kids, name, ms));
                }
                return own;
            }
        }

        static int renderAt = -1;
        static Frame Look(int frame)
        {
            var main = Own(frame, 0, out _, out double kb);
            if (main == null) return null;
            Dictionary<string, double> render = null;
            if (renderAt >= 0) { render = Own(frame, renderAt, out string of, out _); if (of != "Render Thread") render = null; }
            for (int t = 1; render == null && t < 60; t++)
            {
                var one = Own(frame, t, out string of, out _);
                if (one == null) break;
                if (of == "Render Thread") { render = one; renderAt = t; }
            }
            // The first sample is the whole frame.
            double busy = main.Where(p => !Waits.Contains(p.Key)).Sum(p => p.Value);
            return new Frame { At = frame, Busy = busy, Main = main, Render = render ?? new Dictionary<string, double>(), Kb = kb };
        }

        /// <summary>What a frame's main thread did, one inside the other: everything of `least` ms and more.</summary>
        static void Tree(StringBuilder sb, int frame, double least)
        {
            using (var v = ProfilerDriver.GetRawFrameDataView(frame, 0))
            {
                if (!v.valid) return;
                var ends = new Stack<int>();
                for (int i = 0; i < v.sampleCount; i++)
                {
                    while (ends.Count > 0 && i > ends.Peek()) ends.Pop();
                    double ms = v.GetSampleTimeMs(i);
                    if (ms >= least) sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      {0}{1:0.0} {2}", new string(' ', 2 * ends.Count), ms, v.GetSampleName(i) ?? "?"));
                    ends.Push(i + v.GetSampleChildrenCountRecursive(i));
                }
            }
        }

        /// <summary>Who makes memory, bytes a frame: the nearest method of the game's own on the way there, and the one that asked in the end.</summary>
        static string Allocs()
        {
            var by = new Dictionary<string, (double bytes, int times)>();
            var names = new Dictionary<ulong, string>();
            var way = new List<ulong>();
            int first = ProfilerDriver.firstFrameIndex, last = ProfilerDriver.lastFrameIndex, looked = 0;
            for (int i = first; i <= last; i += 5)
                using (var v = ProfilerDriver.GetRawFrameDataView(i, 0))
                {
                    if (!v.valid) continue;
                    looked++;
                    int alloc = v.GetMarkerId("GC.Alloc");
                    for (int k = 0; k < v.sampleCount; k++)
                    {
                        if (v.GetSampleMarkerId(k) != alloc || v.GetSampleMetadataCount(k) == 0) continue;
                        way.Clear();
                        v.GetSampleCallstack(k, way);
                        string own = null, end = null, under = null;
                        foreach (ulong at in way)
                        {
                            if (!names.TryGetValue(at, out var n)) names[at] = n = v.ResolveMethodInfo(at).methodName ?? "";
                            if (n.Length == 0) continue;
                            end ??= n;
                            if (n.Contains("Drakepg")) { if (own == null) own = n; else { under = n; break; } }
                        }
                        string key = (own ?? "(Unity's own)") + "  <- " + (under ?? "") + "  : " + end;
                        by.TryGetValue(key, out var had);
                        by[key] = (had.bytes + v.GetSampleMetadataAsLong(k, 0), had.times + 1);
                    }
                }
            var sb = new StringBuilder();
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} frames looked at, {1:0} bytes a frame", looked, by.Sum(p => p.Value.bytes) / Math.Max(1, looked)));
            foreach (var p in by.OrderByDescending(p => p.Value.bytes).Take(90))
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,8:0.0} bytes {1,7:0.00} times  {2}", p.Value.bytes / looked, (double)p.Value.times / looked, p.Key));
            return sb.ToString();
        }

        static string Most(Dictionary<string, double> of, int many) =>
            string.Join(", ", of.Where(p => !Waits.Contains(p.Key)).OrderByDescending(p => p.Value).Take(many).Select(p => p.Key + " " + p.Value.ToString("0.00", CultureInfo.InvariantCulture)));

        static string Costs()
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            int first = ProfilerDriver.firstFrameIndex, last = ProfilerDriver.lastFrameIndex;
            sb.AppendLine($"frames {first} to {last}, {marks.Count} big skills");
            var loud = new List<Frame>();
            var near = new HashSet<int>();
            var frames = new Dictionary<int, Frame>();
            Frame Of(int i) { if (!frames.TryGetValue(i, out var f)) frames[i] = f = Look(i); return f; }
            foreach (var (at, name) in marks)
            {
                if (at < first) { sb.AppendLine($"{name}: no longer kept"); continue; }
                // Some 100 frames are its first .7 s.
                var some = new List<Frame>();
                for (int i = at; i <= Math.Min(last, at + 100); i++)
                {
                    near.Add(i);
                    var f = Of(i);
                    if (f != null) some.Add(f);
                }
                if (some.Count == 0) continue;
                sb.AppendLine(string.Format(inv, "--- {0}: mean busy {1:0.0} ms, KB {2:0}", name, some.Average(f => f.Busy), some.Sum(f => f.Kb)));
                foreach (var f in some.OrderByDescending(o => o.Busy).Take(4))
                {
                    loud.Add(f);
                    sb.AppendLine(string.Format(inv, "  +{0} frames: {1:0.0} ms, {2:0} KB", f.At - at, f.Busy, f.Kb));
                    sb.AppendLine("    main: " + Most(f.Main, 16));
                    sb.AppendLine("    render: " + Most(f.Render, 9));
                }
                Tree(sb, some.OrderByDescending(o => o.Busy).First().At, .3);
            }
            // What the engine still had to make ready while they fought: each method the first time it was called.
            var made = new List<(int at, double ms, string what)>();
            for (int i = first; i <= last; i++)
                using (var v = ProfilerDriver.GetRawFrameDataView(i, 0))
                {
                    if (!v.valid) continue;
                    int jit = v.GetMarkerId("Mono.JIT");
                    for (int k = 0; k < v.sampleCount; k++)
                        if (v.GetSampleMarkerId(k) == jit) made.Add((i, v.GetSampleTimeMs(k), v.GetSampleMetadataCount(k) > 0 ? v.GetSampleMetadataAsString(k, 0) : "?"));
                }
            sb.AppendLine(string.Format(inv, "--- made ready in the fight: {0} methods, {1:0.0} ms in all", made.Count, made.Sum(m => m.ms)));
            foreach (var g in made.GroupBy(m => m.at).OrderByDescending(g => g.Sum(m => m.ms)).Take(14))
                sb.AppendLine(string.Format(inv, "  frame {0}: {1:0.0} ms in {2}: {3}", g.Key, g.Sum(m => m.ms), g.Count(), string.Join(" | ", g.OrderByDescending(m => m.ms).Take(12).Select(m => m.what + " " + m.ms.ToString("0.00", inv)))));
            // The longest frames of all, wherever they came.
            sb.AppendLine("--- the ten longest frames of the run");
            var long_ = new List<(int at, double ms)>();
            for (int i = first; i <= last; i++) using (var v = ProfilerDriver.GetRawFrameDataView(i, 0)) if (v.valid) long_.Add((i, v.frameTimeMs));
            foreach (var (at, ms) in long_.OrderByDescending(o => o.ms).Take(10))
            {
                var after = marks.Where(m => m.frame <= at).DefaultIfEmpty((at, "nothing")).Last();
                sb.AppendLine(string.Format(inv, "  frame {0}: {1:0.0} ms, {2} frames after {3}", at, ms, at - after.Item1, after.Item2));
                Tree(sb, at, .5);
            }
            // What a big skill's heaviest frames cost more than quiet ones.
            var quiet = new List<Frame>();
            for (int i = first; i <= last; i += 3) if (!near.Contains(i)) { var f = Of(i); if (f != null) quiet.Add(f); }
            foreach (bool main in new[] { true, false })
            {
                var more = new Dictionary<string, (double a, double b)>();
                foreach (var f in loud) foreach (var p in main ? f.Main : f.Render) more[p.Key] = ((more.TryGetValue(p.Key, out var m) ? m.a : 0) + p.Value / loud.Count, m.b);
                foreach (var f in quiet) foreach (var p in main ? f.Main : f.Render) more[p.Key] = (more.TryGetValue(p.Key, out var m) ? m.a : 0, m.b + p.Value / quiet.Count);
                sb.AppendLine((main ? "main" : "render") + $" thread, ms a frame in the {loud.Count} heaviest frames of the skills / in {quiet.Count} quiet ones:");
                foreach (var p in more.Where(p => !Waits.Contains(p.Key)).OrderByDescending(p => p.Value.a - p.Value.b).Take(40)) sb.AppendLine(string.Format(inv, "  {0,7:0.00} {1,7:0.00}  {2}", p.Value.a, p.Value.b, p.Key));
            }
            return sb.ToString();
        }
    }
}
