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
    /// What every frame of a road fight takes (2026-12-25, his "bigger skills are lagging, try fixing lag, make it butter smooth"). It plays one
    /// fight in real time on a copy of a progress: each of the three does his three joined and his round block in turn, with single blocks between
    /// them as he would press them, and nobody loses health. For every frame it keeps the time since the last one and where that went (the
    /// game's own code, the drawing on the main thread, the wait for the next one), what Unity says of the main thread, the render thread and the
    /// graphics card, and garbage; for every big skill the longest frames of its first second.
    /// The built game: `MaskClimb.exe -roadlog [file] -roadlogfight 5 -roadlogsave [road's progress] -roadlogseconds 40 -roadlogcap 150`; in the editor
    /// Editor/RoadLagProbe.cs, which adds the names of what costs most. A measure, never a judge of the game: one or two runs a change.
    /// </summary>
    public sealed class RoadFrameLog : MonoBehaviour
    {
        public static string Status { get; private set; } = "idle";
        public static bool Running { get; private set; }

        /// <summary>One run: where the log goes, which fight (from 1), the road's progress as JSON (null: a new player's), seconds, seconds from one big
        /// skill to the next, frames a second at most (0: as he has set it, -1: as fast as they come), the fight's seed, whether there are single blocks too.</summary>
        public sealed class Plan
        {
            public string File, Progress;
            public int Fight = 5, Cap, Seed = 7;
            public float Seconds = 30, Every = 1.9f;
            public bool Singles = true, Quit;
            /// <summary>So many fights one after the other: what only the first one pays is seen in the first.</summary>
            public int Fights = 1;
        }

        /// <summary>Told of every big skill as it is pressed (the editor's probe marks its frames by it).</summary>
        public static Action<string> Cast;

        /// <summary>GameRoot.Start in a build: starts when -roadlog was given (true), else nothing (false).</summary>
        public static bool FromCommandLine()
        {
            string path = ClimbDev.Has("-roadlog") ? ClimbDev.After("-roadlog") : null;
            if (string.IsNullOrEmpty(path)) return false;
            string Word(string name) => ClimbDev.Has(name) ? ClimbDev.After(name) : null;
            float Number(string name, float or) => float.TryParse(Word(name), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : or;
            string save = Word("-roadlogsave");
            Begin(new Plan
            {
                File = path, Progress = !string.IsNullOrEmpty(save) && File.Exists(save) ? File.ReadAllText(save) : null, Fight = (int)Number("-roadlogfight", 5),
                Seconds = Number("-roadlogseconds", 30), Every = Number("-roadlogevery", 1.9f), Cap = (int)Number("-roadlogcap", 0), Fights = (int)Number("-roadlogfights", 1), Quit = true
            });
            return true;
        }

        public static string Begin(Plan plan)
        {
            if (Running || GameRoot.I == null) return "busy or no game";
            PlayLog.MarkDriven();
            Running = true;
            Status = "starting";
            var log = GameRoot.I.gameObject.AddComponent<RoadFrameLog>();
            log.plan = plan;
            log.StartCoroutine(log.Run());
            return "started";
        }

        Plan plan;

        // --- One frame ---

        struct Rec
        {
            /// <summary>When its Update began, after every Update, after every LateUpdate, when it was drawn; the next one's Update.</summary>
            public long Early, Mid, Late, End;
            public long Alloc;
            public int Gc, Fight, Foes;
            public float T, Dt;
            /// <summary>Where the camera stood when it was drawn, and where its view was meant to be: the difference is a knock. Stage px.</summary>
            public float CamX, CamY, Home;
            public string Did;
            // Unity's own times for it, ms.
            public double Main, Wait, Render, Gpu;
        }
        readonly List<Rec> recs = new List<Rec>(20000);
        sealed class Big { public int At; public string Name; public int Fight; }
        readonly List<Big> casts = new List<Big>();
        static long early, late, end;
        static Vector2 seen;
        static readonly double Ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        static long Now => System.Diagnostics.Stopwatch.GetTimestamp();

        [DefaultExecutionOrder(-32000)]
        sealed class EarlyStamp : MonoBehaviour { void Update() => early = Now; }
        [DefaultExecutionOrder(32000)]
        sealed class LateStamp : MonoBehaviour
        {
            void LateUpdate()
            {
                late = Now;
                Vector2 at = GameRoot.I.Camera.transform.position;
                seen = new Vector2(at.x, -at.y) * Design.PixelsPerUnit;
            }
        }

        // Unity's own times count in the PC's clock, the Stopwatch from another beginning.
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        static extern bool QueryPerformanceCounter(out long now);
        static long Ahead() { QueryPerformanceCounter(out long pc); return pc - Now; }
#else
        static long Ahead() => 0;
#endif

        IEnumerator Ends()
        {
            var wait = new WaitForEndOfFrame();
            while (Running) { yield return wait; end = Now; }
        }

        // What Unity measured, with the moment that frame began: it arrives a few frames late and is laid beside the right one at the end.
        readonly List<FrameTiming> timings = new List<FrameTiming>(20000);
        readonly FrameTiming[] fresh = new FrameTiming[8];
        ulong newest;

        void Times()
        {
            FrameTimingManager.CaptureFrameTimings();
            uint n = FrameTimingManager.GetLatestTimings((uint)fresh.Length, fresh);
            ulong most = newest;
            for (int i = (int)n - 1; i >= 0; i--)
            {
                if (fresh[i].frameStartTimestamp <= newest) continue;
                timings.Add(fresh[i]);
                most = Math.Max(most, fresh[i].frameStartTimestamp);
            }
            newest = most;
        }

        ProfilerRecorder alloc;
        int swept, block = 1000000;
        string did;

        IEnumerator Run()
        {
            string stem = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(plan.File)) ?? ".", Path.GetFileNameWithoutExtension(plan.File));
            Directory.CreateDirectory(Path.GetDirectoryName(stem) ?? ".");
            // A fight he is in the middle of is put away in his own file first; then everything goes on a copy.
            if (GameRoot.I.Screen is RoadScreen his) his.Left();
            string road = stem + ".road.json", older = stem + ".progress.json";
            foreach (string f in new[] { road, older }) if (File.Exists(f)) File.Delete(f);
            if (!string.IsNullOrEmpty(plan.Progress)) File.WriteAllText(road, plan.Progress);
            RoadStore.Use(road);
            ClimbStore.Use(older);
            if (plan.Quit) Application.runInBackground = true;
            var one = gameObject.AddComponent<EarlyStamp>();
            var two = gameObject.AddComponent<LateStamp>();
            alloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            StartCoroutine(Ends());
            // As it is when he plays: the town first, the fight some seconds later.
            if (!(GameRoot.I.Screen is RoadTown)) GameRoot.I.Go(new RoadTown(), 0);
            for (float t = 0; t < 2.5f; t += Time.unscaledDeltaTime) yield return null;
            RoadStore.Gains.Won = Mathf.Max(RoadStore.Gains.Won, plan.Fight - 1);
            for (int i = 0; i < plan.Fights; i++) yield return Fight(i);
            Write(stem);
            alloc.Dispose();
            Destroy(one);
            Destroy(two);
            var title = new MaskClimbTitle();
            GameRoot.I.Go(title, 0);
            while (GameRoot.I.Screen != title) yield return null;
            ClimbStore.Use(null);
            RoadStore.Use(null);
            RoadTown.Brought = RoadTown.Grows = 0;
            RoadTown.Opened = -1;
            Running = false;
            Destroy(this);
            if (plan.Quit) Application.Quit(0);
        }

        IEnumerator Fight(int number)
        {
            UnityEngine.Random.InitState(plan.Seed);
            var s = new RoadScreen(plan.Fight - 1, plan.Seed);
            // The same way in as his: a fade, the fight, a fade.
            GameRoot.I.Go(s);
            while (GameRoot.I.Screen != s) yield return null;
            // A cap counts only without the screen's rhythm (on by default since 2026-12-25).
            if (plan.Cap != 0) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = plan.Cap; }
            var f = s.Fight;
            f.Safe = true;
            swept = GC.CollectionCount(0);
            var turns = new List<(int seat, int size)>();
            foreach (int size in new[] { 3, RoadFight.Round }) for (int seat = 0; seat < f.Heroes.Count; seat++) turns.Add((seat, size));
            int turn = 0;
            float next = 2.2f, single = 1.2f;
            RoadBlock laid = null;
            bool started = false;
            while (f.Time < plan.Seconds && !s.Over && GameRoot.I.Screen == s)
            {
                yield return null;
                Record(number, f, started);
                started = true;
                // His blocks are laid before the row half a second ahead, so that they have come to rest.
                if (laid == null && f.Time > next - .7f)
                {
                    var (seat, size) = turns[turn % turns.Count];
                    int many = size == RoadFight.Round ? 1 : size;
                    for (int i = 0; i < many; i++) f.Row.Insert(0, laid = new RoadBlock { Id = block++, Seat = seat, Round = size == RoadFight.Round });
                    turn++;
                }
                if (laid != null && f.Time >= next)
                {
                    int at = f.IndexOf(laid.Id);
                    var h = f.Heroes[laid.Seat];
                    int size = at < 0 ? 0 : laid.Round ? RoadFight.Round : f.PieceAt(at).size;
                    string name = $"{ClimbBook.MaskNames[h.Kind]} {(laid.Round ? "round" : size.ToString())}";
                    if (at >= 0 && s.Row.Press(laid.Id))
                    {
                        did = name;
                        casts.Add(new Big { At = recs.Count, Name = name, Fight = number });
                        Cast?.Invoke(name);
                    }
                    laid = null;
                    next = (float)f.Time + plan.Every;
                    single = (float)f.Time + plan.Every * .45f;
                }
                else if (plan.Singles && f.Time >= single && laid == null && f.Row.Count > 4)
                {
                    single = float.MaxValue;
                    did = "one";
                    s.Row.PressPlace(0);
                }
                Status = $"fight {number + 1}, {f.Time:0.0} s, {casts.Count} big ones";
            }
        }

        void Record(int number, RoadFight f, bool counted)
        {
            Times();
            if (recs.Count > 0)
            {
                var before = recs[recs.Count - 1];
                before.Late = late;
                before.End = end;
                (before.CamX, before.CamY) = (seen.x, seen.y);
                if (GameRoot.I.Screen is RoadScreen s) before.Home = s.Stage.Cam;
                recs[recs.Count - 1] = before;
            }
            int gc = GC.CollectionCount(0);
            int foes = 0;
            foreach (var o in f.Foes) if (!o.Down) foes++;
            recs.Add(new Rec { Early = early, Mid = Now, Alloc = alloc.Valid ? alloc.LastValue : -1, Gc = gc - swept, Fight = counted ? number : -1, Foes = foes, T = (float)f.Time, Dt = Time.deltaTime, Did = did });
            did = null;
            swept = gc;
        }

        // --- What came of it ---

        static double At(List<double> sorted, double part) => sorted.Count == 0 ? 0 : sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * part))];

        void Write(string stem)
        {
            var inv = CultureInfo.InvariantCulture;
            // Unity's times to the frame that began then: its start lies a little before the first Update of ours.
            long unit = (long)FrameTimingManager.GetCpuTimerFrequency();
            int r0 = 0;
            long ahead = Ahead();
            timings.Sort((a, b) => a.frameStartTimestamp.CompareTo(b.frameStartTimestamp));
            foreach (var t in timings)
            {
                long start = (long)t.frameStartTimestamp - ahead;
                if (unit > 0 && unit != System.Diagnostics.Stopwatch.Frequency) start = (long)(t.frameStartTimestamp * ((double)System.Diagnostics.Stopwatch.Frequency / unit)) - ahead;
                while (r0 < recs.Count && recs[r0].Early < start) r0++;
                if (r0 >= recs.Count) break;
                var r = recs[r0];
                if (r.Main > 0) continue;
                r.Main = t.cpuMainThreadFrameTime;
                r.Wait = t.cpuMainThreadPresentWaitTime;
                r.Render = t.cpuRenderThreadFrameTime;
                r.Gpu = t.gpuFrameTime;
                recs[r0] = r;
            }
            double Took(int i) => i + 1 < recs.Count ? (recs[i + 1].Early - recs[i].Early) * Ms : 0;
            bool Same(int i) => i + 1 < recs.Count && recs[i].Fight >= 0 && recs[i].Fight == recs[i + 1].Fight;
            var sb = new StringBuilder();
            sb.AppendLine($"# the road, {DateTime.Now:yyyy-MM-dd HH:mm:ss}, fight {plan.Fight}, {(Application.isEditor ? "editor" : "build")}, {Screen.width}x{Screen.height}, cap {(plan.Cap != 0 ? plan.Cap : ClimbSettings.MovingCap(60))}, vsync {QualitySettings.vSyncCount}, " +
                          $"refresh {Screen.currentResolution.refreshRateRatio.value.ToString("0.##", inv)}, {SystemInfo.graphicsDeviceType}, frame timing {FrameTimingManager.IsFeatureEnabled()}, {timings.Count} of {recs.Count} frames timed");
            for (int fight = 0; fight < plan.Fights; fight++)
            {
                var all = new List<double>();
                int over10 = 0, over14 = 0, over20 = 0, over30 = 0, gcs = 0;
                double bytes = 0, gpu = 0, main = 0, render = 0;
                for (int i = 0; i < recs.Count; i++)
                {
                    if (recs[i].Fight != fight || !Same(i)) continue;
                    double ms = Took(i);
                    all.Add(ms);
                    if (ms > 10) over10++;
                    if (ms > 14) over14++;
                    if (ms > 20) over20++;
                    if (ms > 30) over30++;
                    gcs += recs[i].Gc;
                    bytes += Math.Max(0, recs[i].Alloc);
                    gpu += recs[i].Gpu;
                    main += recs[i].Main - recs[i].Wait;
                    render += recs[i].Render;
                }
                if (all.Count == 0) continue;
                double sum = 0;
                foreach (double ms in all) sum += ms;
                all.Sort();
                sb.AppendLine(string.Format(inv, "fight {0}: {1} frames, mean {2:0.00} ms, half {3:0.00}, 99% {4:0.0}, worst {5:0.0}; over 10 ms {6}, over 14 {7}, over 20 {8}, over 30 {9}; swept {10} times, {11:0.0} KB a frame; mean main {12:0.0} render {13:0.0} gpu {14:0.0}",
                    fight + 1, all.Count, sum / all.Count, At(all, .5), At(all, .99), all[all.Count - 1], over10, over14, over20, over30, gcs, bytes / all.Count / 1024, main / all.Count, render / all.Count, gpu / all.Count));
            }
            sb.AppendLine("big skills, in the second after the press: longest frame (ms, how long after), frames over 10 / 14 / 20 ms; the most of code, drawing, main, render, gpu; KB");
            foreach (var c in casts)
            {
                double worst = 0, after = 0, code = 0, draw = 0, main = 0, render = 0, gpu = 0, kb = 0;
                int a = 0, b = 0, d = 0;
                for (int i = Math.Max(0, c.At - 1); i + 1 < recs.Count && Same(i) && (recs[i].Early - recs[Math.Min(c.At, recs.Count - 1)].Early) * Ms < 1000; i++)
                {
                    var r = recs[i];
                    double ms = Took(i);
                    if (ms > worst) { worst = ms; after = (r.Early - recs[c.At].Early) * Ms; }
                    if (ms > 10) a++;
                    if (ms > 14) b++;
                    if (ms > 20) d++;
                    code = Math.Max(code, (r.Late - r.Early) * Ms);
                    draw = Math.Max(draw, (r.End - r.Late) * Ms);
                    main = Math.Max(main, r.Main - r.Wait);
                    render = Math.Max(render, r.Render);
                    gpu = Math.Max(gpu, r.Gpu);
                    kb += Math.Max(0, r.Alloc) / 1024.0;
                }
                sb.AppendLine(string.Format(inv, "  {0} {1,-14} {2,6:0.0} ms +{3,4:0}  {4,3}/{5,3}/{6,3}  code {7,5:0.0} draw {8,5:0.0} main {9,5:0.0} render {10,5:0.0} gpu {11,5:0.0}  {12,6:0} KB  at {13:0.0} s", c.Fight + 1, c.Name, worst, after, a, b, d, code, draw, main, render, gpu, kb,
                    c.At < recs.Count ? recs[c.At].T : 0));
            }
            sb.AppendLine("frames over 14 ms: second, ms = code + drawing + gap; main render gpu; swept; foes; what was pressed how long before");
            string last = "";
            long lastAt = 0;
            for (int i = 0; i + 1 < recs.Count; i++)
            {
                var r = recs[i];
                if (r.Did != null) { last = r.Did; lastAt = r.Early; }
                if (!Same(i) || Took(i) <= 14) continue;
                sb.AppendLine(string.Format(inv, "  {0}: {1:0.00} s {2,5:0.0} = {3:0.0} + {4:0.0} + {5:0.0}; {6:0.0} {7:0.0} {8:0.0}; {9}; {10}; {11} +{12:0}", r.Fight + 1, r.T, Took(i), (r.Late - r.Early) * Ms, (r.End - r.Late) * Ms, (recs[i + 1].Early - r.End) * Ms,
                    r.Main - r.Wait, r.Render, r.Gpu, r.Gc, r.Foes, last, (r.Early - lastAt) * Ms));
            }
            File.WriteAllText(stem + ".txt", sb.ToString());
            // Every frame as one row, with the time of day for what is measured beside it (nvidia-smi).
            long now = Now;
            var day = DateTime.Now;
            var rows = new StringBuilder("i,fight,clock,t,ms,code,mid,draw,gap,main,wait,render,gpu,alloc,gc,foes,dt,camx,camy,home,did\n");
            for (int i = 0; i < recs.Count; i++)
            {
                var r = recs[i];
                rows.AppendLine(string.Format(inv, "{0},{1},{2:HH:mm:ss.fff},{3:0.000},{4:0.00},{5:0.00},{6:0.00},{7:0.00},{8:0.00},{9:0.00},{10:0.00},{11:0.00},{12:0.00},{13},{14},{15},{16:0.0000},{17:0.00},{18:0.00},{19:0.00},{20}", i, r.Fight, day.AddMilliseconds((r.Early - now) * Ms), r.T, Took(i), (r.Late - r.Early) * Ms,
                    (r.Mid - r.Early) * Ms, (r.End - r.Late) * Ms, i + 1 < recs.Count ? (recs[i + 1].Early - r.End) * Ms : 0, r.Main, r.Wait, r.Render, r.Gpu, r.Alloc, r.Gc, r.Foes, r.Dt, r.CamX, r.CamY, r.Home, r.Did));
            }
            File.WriteAllText(stem + ".csv", rows.ToString());
            Status = "done: " + stem + ".txt";
        }
    }
}
