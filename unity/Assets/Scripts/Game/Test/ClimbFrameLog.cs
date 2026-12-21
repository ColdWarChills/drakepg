using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Drakepg.Rules;
using Unity.Profiling;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// Frame times in a built game: `MaskClimb.exe -framelog &lt;file&gt; &lt;seconds&gt;` starts climb 3 by itself on a
    /// test progress file next to `file` (never the player's), plays it with a simple caster (the editor driver's bot,
    /// which also picks the upgrade cards), saves one screenshot at about second 20 next to the file, writes the mean
    /// and worst frame time and the count of frames over 10, 13, 16 and 25 ms, every frame over 25 ms with what was on
    /// screen, and quits. A lost or won climb starts another. The fight's first frames, the screenshot's frame and a
    /// restart's frames are left out of the counts (and said). The editor can run it too (Start), without quitting.
    /// </summary>
    public sealed class ClimbFrameLog : MonoBehaviour
    {
        public static string Status { get; private set; } = "idle";
        public static bool Running { get; private set; }

        string file, progress, shot;
        float seconds;
        bool quit;

        /// <summary>GameRoot.Start in a build: starts the log when -framelog was given (true), else nothing (false).</summary>
        public static bool FromCommandLine()
        {
            if (!ClimbDev.Has("-framelog")) return false;
            var path = ClimbDev.After("-framelog");
            var secs = ClimbDev.After("-framelog", 1);
            if (string.IsNullOrEmpty(path)) return false;
            float s = float.TryParse(secs, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 45;
            Begin(path, s, true);
            return true;
        }

        public static string Begin(string path, float seconds, bool quitAfter = false)
        {
            if (Running || GameRoot.I == null) return "busy or no game";
            var log = GameRoot.I.gameObject.AddComponent<ClimbFrameLog>();
            log.file = Path.GetFullPath(path);
            var stem = Path.Combine(Path.GetDirectoryName(log.file) ?? ".", Path.GetFileNameWithoutExtension(log.file));
            log.progress = stem + ".progress.json";
            log.shot = stem + ".jpg";
            log.seconds = Mathf.Clamp(seconds, 5, 600);
            log.quit = quitAfter;
            Running = true;
            Status = "starting";
            log.StartCoroutine(log.Run());
            return "frame log to " + log.file;
        }

        struct Spike { public double T, Ms; public string What; }
        int musicBefore, warmedSounds;

        // ---- Where a slow frame's time went (2026-12-21) ----
        // Stamps in one frame: the earliest Update, this log's coroutine (after every Update), the latest LateUpdate and
        // the end of the frame (after rendering on the main thread); Unity's own frame timing counters (main thread,
        // render thread, GPU; they arrive a few frames late, so the log prints a window of frames); garbage collections;
        // and what was drawn or made for the first time (a new renderer kind with a new material state, the notes the
        // fight leaves through First).
        static double earlyAt, lateAt, endAt;
        static string firstNotes = "";
        static readonly HashSet<string> firsts = new HashSet<string>();

        /// <summary>A fight's first-time event, noted only while a frame log runs (one note per key).</summary>
        public static void First(string key)
        {
            if (!Running || !firsts.Add(key)) return;
            firstNotes += " " + key;
        }

        [DefaultExecutionOrder(-32000)]
        sealed class EarlyStamp : MonoBehaviour { void Update() => earlyAt = Time.realtimeSinceStartupAsDouble; }
        [DefaultExecutionOrder(32000)]
        sealed class LateStamp : MonoBehaviour { void LateUpdate() => lateAt = Time.realtimeSinceStartupAsDouble; }

        IEnumerator Ends()
        {
            var wait = new WaitForEndOfFrame();
            while (Running)
            {
                yield return wait;
                endAt = Time.realtimeSinceStartupAsDouble;
            }
        }

        class Rec
        {
            public double T, Since, Ms, Early, Resume, Late, End, NextEarly;
            public double Main, Render, Gpu, Total;
            public int Gc, Renderers;
            public bool Counted;
            public string Notes = "";
        }

        readonly List<Rec> recs = new List<Rec>();
        ProfilerRecorder mainRec, renderRec, gpuRec, totalRec;
        readonly HashSet<long> drawChecked = new HashSet<long>();
        readonly HashSet<string> drawStates = new HashSet<string>();
        readonly List<string> drawFirsts = new List<string>();
        int lastGc;

        void StartRecorders()
        {
            mainRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Main Thread Frame Time");
            renderRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Render Thread Frame Time");
            gpuRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "GPU Frame Time");
            totalRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Total Frame Time");
            lastGc = GC.CollectionCount(0);
        }

        void StopRecorders()
        {
            mainRec.Dispose(); renderRec.Dispose(); gpuRec.Dispose(); totalRec.Dispose();
        }

        static double Ns(ProfilerRecorder r) => r.Valid ? r.LastValue / 1e6 : -1;

        /// <summary>One frame's record (called on the coroutine's resume): fills the last frame's late stamps.</summary>
        Rec Record(double t, double since, double ms, bool counted, bool scan)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (recs.Count > 0)
            {
                var prev = recs[recs.Count - 1];
                prev.Late = lateAt; prev.End = endAt; prev.NextEarly = earlyAt;
            }
            int gc = GC.CollectionCount(0);
            var r = new Rec { T = t, Since = since, Ms = ms, Early = earlyAt, Resume = now, Counted = counted,
                Main = Ns(mainRec), Render = Ns(renderRec), Gpu = Ns(gpuRec), Total = Ns(totalRec), Gc = gc - lastGc };
            lastGc = gc;
            if (scan) r.Renderers = ScanDraws(since, r);
            if (firstNotes.Length > 0) { r.Notes += firstNotes; firstNotes = ""; }
            recs.Add(r);
            return r;
        }

        /// <summary>Every visible renderer: a renderer kind with a material state not drawn before is noted (on D3D12 a new
        /// shader, keyword and blend combination builds a pipeline state when it is first drawn).</summary>
        int ScanDraws(double t, Rec rec)
        {
            var all = FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var r in all)
            {
                if (r == null || !r.enabled || !r.isVisible) continue;
                var m = r.sharedMaterial;
                if (m == null) continue;
                long pair = ((long)r.GetType().GetHashCode() << 32) ^ (uint)m.GetInstanceID();
                if (!drawChecked.Add(pair)) continue;
                var sh = m.shader;
                string state = r.GetType().Name + "|" + (sh != null ? sh.name : "?") + "|" + string.Join(" ", m.shaderKeywords)
                    + "|q" + m.renderQueue + Blend(m, "_SrcBlend") + Blend(m, "_DstBlend") + Blend(m, "_Surface") + Blend(m, "_Blend");
                if (!drawStates.Add(state)) continue;
                string note = $"draw:{state}({r.name})";
                rec.Notes += " " + note;
                drawFirsts.Add(string.Format(CultureInfo.InvariantCulture, "  climb +{0:0.00} s  {1}", t, note));
            }
            return all.Length;
        }

        static string Blend(Material m, string prop) => m.HasProperty(prop) ? "," + prop.TrimStart('_') + "=" + m.GetFloat(prop).ToString(CultureInfo.InvariantCulture) : "";

        void WriteSplits(StringBuilder sb)
        {
            var inv = CultureInfo.InvariantCulture;
            sb.AppendLine("frames over 16 ms, each with the frames around it (k = frame offset; ms = this resume minus the last;");
            sb.AppendLine("  upd = earliest Update to this log (all Updates, Anim, the fight), late = this log and the bot to the last LateUpdate,");
            sb.AppendLine("  draw = last LateUpdate to end of frame (cameras, URP, UI Toolkit, waits on the render thread), gap = end of frame to");
            sb.AppendLine("  the next Update (present, frame cap, input); main/render/gpu/total = Unity's frame timing, a few frames late; gc = collections):");
            for (int i = 0; i < recs.Count; i++)
            {
                if (!recs[i].Counted || recs[i].Ms <= 16) continue;
                sb.AppendLine(string.Format(inv, " at {0:0.00} s (climb +{1:0.00} s), {2:0.0} ms:", recs[i].T, recs[i].Since, recs[i].Ms));
                for (int k = -3; k <= 5; k++)
                {
                    int j = i + k;
                    if (j < 0 || j >= recs.Count) continue;
                    var r = recs[j];
                    double upd = (r.Resume - r.Early) * 1000, late = (r.Late - r.Resume) * 1000, draw = (r.End - r.Late) * 1000, gap = (r.NextEarly - r.End) * 1000;
                    sb.AppendLine(string.Format(inv, "  {0,2} {1,6:0.0} ms | upd {2,5:0.0} late {3,5:0.0} draw {4,5:0.0} gap {5,5:0.0} | main {6,5:0.0} render {7,5:0.0} gpu {8,5:0.0} total {9,5:0.0} | gc {10} | r {11}{12}",
                        k, r.Ms, upd, late, draw, gap, r.Main, r.Render, r.Gpu, r.Total, r.Gc, r.Renderers, r.Notes));
                }
            }
            sb.AppendLine("first draws in the first seconds of each climb (renderer kind | shader | keywords | queue, blend):");
            foreach (var d in drawFirsts) sb.AppendLine(d);
        }

        IEnumerator Run()
        {
            var times = new List<double>();
            var spikes = new List<Spike>();
            var left = new List<string>();
            double worst = 0, worstAt = 0;
            int lettersAtStart = 0, restarts = 0;
            Directory.CreateDirectory(Path.GetDirectoryName(file) ?? ".");
            if (File.Exists(progress)) File.Delete(progress);
            ClimbStore.Use(progress);
            var early = gameObject.AddComponent<EarlyStamp>();
            var lateStamp = gameObject.AddComponent<LateStamp>();
            firsts.Clear();
            firstNotes = "";
            StartRecorders();
            StartCoroutine(Ends());
            try
            {
                var p = ClimbStore.Progress;
                p.Open = 3;
                MaskClimbScreen screen = NewClimb();
                double climbAt = Time.realtimeSinceStartupAsDouble, resumed = climbAt;
                // The switch in (a fade) and the fight's first frames: not counted (but recorded, for the first draws).
                for (int i = 0; i < 40; i++)
                {
                    yield return null;
                    double n = Time.realtimeSinceStartupAsDouble;
                    Record(double.NaN, n - climbAt, (n - resumed) * 1000, false, true);
                    resumed = n;
                }
                lettersAtStart = Fonts.LetterCount();
                warmedSounds = MaskClimbScreen.WarmSounds;
                musicBefore = ClimbMusic.FirstPlays.Count;
                Sfx.FirstPlayNote = "";
                MaskClimbScreen.PaperNote = "";
                double began = Time.realtimeSinceStartupAsDouble, last = began;
                float next = 0;
                int skip = 0, lettersBefore = lettersAtStart;
                bool shotTaken = false;
                string before = Describe(screen);
                while (Time.realtimeSinceStartupAsDouble - began < seconds)
                {
                    yield return null;
                    double now = Time.realtimeSinceStartupAsDouble, ms = (now - last) * 1000;
                    last = now;
                    double t = now - began;
                    Record(t, now - climbAt, ms, skip == 0, now - climbAt < 6);
                    int letters = Fonts.LetterCount();
                    // What this frame made for the first time: a sound made or rendered on its first play, a music
                    // track's first Play, what the paper look did.
                    string made = Sfx.FirstPlayNote;
                    for (int m = musicBefore; m < ClimbMusic.FirstPlays.Count; m++) made += " music:" + ClimbMusic.FirstPlays[m];
                    if (MaskClimbScreen.PaperNote.Length > 0) made += " paper:" + MaskClimbScreen.PaperNote;
                    Sfx.FirstPlayNote = "";
                    MaskClimbScreen.PaperNote = "";
                    musicBefore = ClimbMusic.FirstPlays.Count;
                    if (skip > 0) skip--;
                    else
                    {
                        times.Add(ms);
                        if (ms > worst) { worst = ms; worstAt = t; }
                        if (ms > 25) spikes.Add(new Spike { T = t, Ms = ms, What = before + (letters != lettersBefore ? $", +{letters - lettersBefore} letters" : "") + (made.Length > 0 ? ";" + made : "") });
                    }
                    lettersBefore = letters;
                    if (GameRoot.I.Screen is MaskClimbScreen s) screen = s;
                    before = Describe(screen);
                    Status = $"{t:0}s of {seconds:0}: {before}";
                    if (!shotTaken && t >= 20)
                    {
                        shotTaken = true;
                        yield return new WaitForEndOfFrame();
                        var tex = ScreenCapture.CaptureScreenshotAsTexture();
                        File.WriteAllBytes(shot, tex.EncodeToJPG(92));
                        Destroy(tex);
                        left.Add($"the screenshot at {t:0.0} s");
                        skip = 2;
                        last = Time.realtimeSinceStartupAsDouble;
                        continue;
                    }
                    if (screen == null || GameRoot.I.Screen != screen) continue;
                    var c = screen.Run;
                    if (c.State == MaskClimb.Phase.Won || c.State == MaskClimb.Phase.Lost)
                    {
                        if (screen.EndUp)
                        {
                            restarts++;
                            left.Add($"a new climb at {t:0.0} s (the last one {(c.State == MaskClimb.Phase.Won ? "won" : "lost")} on floor {c.Floor})");
                            screen = NewClimb();
                            climbAt = Time.realtimeSinceStartupAsDouble;
                            skip = 40;
                        }
                        continue;
                    }
                    if (screen.Cards) { screen.Choose(c.Worn[c.Floor % 3]); continue; }
                    Bot(screen, c, ref next);
                }
            }
            finally
            {
                ClimbStore.Use(null);
                if (File.Exists(progress)) File.Delete(progress);
                StopRecorders();
                Destroy(early);
                Destroy(lateStamp);
            }
            Write(times, spikes, left, worst, worstAt, Fonts.LetterCount() - lettersAtStart);
            Running = false;
            if (quit) Application.Quit(0);
            else GameRoot.I.Go(new MaskClimbTitle(), 0);
        }

        static MaskClimbScreen NewClimb()
        {
            var setup = ClimbStore.Progress.Setup(3, new[] { MaskClimb.Bow, MaskClimb.Fire, MaskClimb.Dead }, 1);
            var screen = new MaskClimbScreen(new MaskClimb(Environment.TickCount, setup));
            GameRoot.I.Go(screen, 0);
            return screen;
        }

        static string Describe(MaskClimbScreen s)
        {
            if (s == null || s.Run == null) return "no fight";
            var c = s.Run;
            var stamp = s.StampNow;
            return $"floor {c.Floor} wave {c.Wave} {c.State}{(s.Cards ? " cards" : "")}{(stamp.Length > 0 ? " stamp \"" + stamp + "\"" : "")}";
        }

        void Write(List<double> times, List<Spike> spikes, List<string> left, double worst, double worstAt, int lettersAdded)
        {
            double sum = 0;
            int o10 = 0, o13 = 0, o16 = 0, o25 = 0;
            foreach (var ms in times)
            {
                sum += ms;
                if (ms > 10) o10++;
                if (ms > 13) o13++;
                if (ms > 16) o16++;
                if (ms > 25) o25++;
            }
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine($"# Mask climb frame log, {DateTime.Now:yyyy-MM-dd HH:mm}, {seconds:0} s of climb 3, {(Application.isEditor ? "editor" : "build")}");
            sb.AppendLine($"# {Screen.width}x{Screen.height} {Screen.fullScreenMode}, vsync {QualitySettings.vSyncCount}, cap {Application.targetFrameRate}, refresh {Screen.currentResolution.refreshRateRatio.value.ToString("0.##", inv)} Hz, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, {SystemInfo.graphicsDeviceName}");
            sb.AppendLine("# letters warmed at boot: " + Fonts.WarmReport);
            sb.AppendLine($"frames {times.Count}");
            sb.AppendLine(string.Format(inv, "mean {0:0.00} ms, worst {1:0.0} ms at {2:0.0} s", times.Count > 0 ? sum / times.Count : 0, worst, worstAt));
            sb.AppendLine($"over 10 ms: {o10}, over 13 ms: {o13}, over 16 ms: {o16}, over 25 ms: {o25}");
            sb.AppendLine($"letters added to the atlases during the run: {lettersAdded}");
            sb.AppendLine($"sound clips rendered in the first fight's Enter (still unwarmed from boot): {warmedSounds}");
            sb.AppendLine("not counted: the fight's first 40 frames" + (left.Count > 0 ? "; " + string.Join("; ", left) : ""));
            sb.AppendLine("frames over 25 ms (second, ms, what the frame before showed):");
            foreach (var s in spikes) sb.AppendLine(string.Format(inv, "  {0:0.00} s  {1:0.0} ms  {2}", s.T, s.Ms, s.What));
            sb.AppendLine(string.Format(inv, "the fight's warm-up took {0:0} ms", MaskClimbScreen.WarmMs));
            WriteSplits(sb);
            File.WriteAllText(file, sb.ToString());
            Status = string.Format(inv, "done: mean {0:0.00} ms, worst {1:0.0} ms, over 25 ms {2}, letters added {3}", times.Count > 0 ? sum / times.Count : 0, worst, o25, lettersAdded);
            Debug.Log("drakepg: frame log " + Status + " -> " + file);
        }

        // The editor driver's bot (Editor/MaskClimbDrive.cs): open with the middle block, turn a charge with a group,
        // block a windup in its window, otherwise play the best group about every half second.
        static void Bot(MaskClimbScreen s, MaskClimb c, ref float next)
        {
            if (c.State == MaskClimb.Phase.Waiting) { s.Play(2); next = c.Time + .46f; return; }
            if (c.Attacker?.Rushing == true)
            {
                if (c.Attacker.InReach && c.Attacker.X < MaskClimb.Front + 85)
                {
                    int group = Pick(c);
                    if (group >= 0) s.Play(group);
                    else s.DefendNow();
                }
            }
            else if (c.Attacker?.Winding > 1.1f && c.GuardWindow) s.DefendNow();
            else if (c.Time >= next && c.Row.Count > 0 && c.Attacker?.Visible == true)
            {
                int pick = Pick(c);
                if (pick >= 0)
                {
                    s.Play(pick);
                    next = c.Time + .46f;
                }
            }
        }

        static int Pick(MaskClimb c)
        {
            var e = c.Attacker;
            if (e == null) return -1;
            if (e.Airborne && (!e.AtCrest || e.Lift > 48)) return -1;
            bool timed = e.Airborne || e.InReach;
            if (!timed && (e.Impact > 0 || e.Height > 0 || (c.Row.Count < 4 && e.Winding < .62f))) return -1;
            int pick = -1, best = -1;
            for (int k = 0; k < c.Row.Count; k += c.Span(k))
            {
                int n = c.Span(k);
                if (timed && n == 1) continue;
                int value = timed ? n * 20 : n + (c.Bridges(k, n) ? 7 : 0) + (n == 1 && e.CanLift ? 6 : 0);
                if (c.Row[k].Gift != 0) value += 4;
                if (value > best) { best = value; pick = k; }
            }
            return pick;
        }
    }
}
