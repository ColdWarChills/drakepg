using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Drakepg.Rules;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Drakepg
{
    /// <summary>
    /// Frame times in a built game: `MaskClimb.exe -framelog &lt;file&gt; &lt;seconds&gt;` starts climb 3 (or -framelogtier, with
    /// -framelogworn a,b,c, -framelogtown s (the town first, all lit), -framelogview n, -framelogpaper 0|1, -framelogseed n,
    /// -framelogfloor n: a run standing at that floor, with the cards found on the way and no damage) by itself on a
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
            // A test start: its play record says so, or a later chat reads it as his.
            PlayLog.MarkDriven();
            traceFile = ClimbDev.Has("-psotrace") ? ClimbDev.After("-psotrace") : null;
            if (!string.IsNullOrEmpty(traceFile))
            {
                trace = new GraphicsStateCollection();
                if (!trace.BeginTrace()) Debug.LogWarning("drakepg: pipeline state tracing would not start (a development build only)");
            }
            float s =float.TryParse(secs, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 45;
            // -framelogworn 5,2,7 -framelogtier 1 -framelogview 0 (2026-12-21): the masks, the climb and the view to play.
            if (ClimbDev.Has("-framelogworn"))
            {
                var parts = (ClimbDev.After("-framelogworn") ?? "").Split(',');
                if (parts.Length == 3 && Array.TrueForAll(parts, x => int.TryParse(x, out _))) Worn = Array.ConvertAll(parts, int.Parse);
            }
            if (int.TryParse(ClimbDev.Has("-framelogtier") ? ClimbDev.After("-framelogtier") : null, out var tier)) Tier = tier;
            if (int.TryParse(ClimbDev.Has("-framelogview") ? ClimbDev.After("-framelogview") : null, out var view)) View = view;
            if (int.TryParse(ClimbDev.Has("-framelogpaper") ? ClimbDev.After("-framelogpaper") : null, out var paper)) Paper = paper;
            if (int.TryParse(ClimbDev.Has("-framelogseed") ? ClimbDev.After("-framelogseed") : null, out var seed)) Seed = seed;
            if (int.TryParse(ClimbDev.Has("-framelogfloor") ? ClimbDev.After("-framelogfloor") : null, out var floor)) AtFloor = floor;
            ScanFirstDraws = ClimbDev.Has("-framelogscan");
            Begin(path, s, true);
            return true;
        }

        /// <summary>The masks worn, the climb and the view (-1: as chosen) of the next run; set before Begin.</summary>
        public static int[] Worn = { MaskClimb.Bow, MaskClimb.Fire, MaskClimb.Dead };
        public static int Tier = 3, View = -1;
        /// <summary>The paper look on (1), off (0) or as it is (-1) for the next run.</summary>
        public static int Paper = -1;
        /// <summary>Scan every renderer for first draws in each climb's first 6 s (costly: off for timing runs).</summary>
        public static bool ScanFirstDraws;
        /// <summary>The first climb's seed (each new climb in the run takes the next one); -1: a random fight.</summary>
        public static int Seed = -1;
        /// <summary>Above 0 (2026-12-23): each climb begins as a run that came as far as this floor, and no mask takes damage: the
        /// late floors' crowds with a late run's hits, however the hand plays.</summary>
        public static int AtFloor;
        static int climbs;

        // What the fight did this frame (its rule events as the stage drew them, a cast), for the per-frame list.
        static readonly StringBuilder frameEvents = new StringBuilder();

        /// <summary>The stage drew a rule event, or a block was cast (noted only while a log runs).</summary>
        public static void Saw(MaskClimb.Effect effect)
        {
            if (!Running) return;
            int i = (int)effect;
            Saw(i >= 0 && i < effectNames.Length ? effectNames[i] : "?");
        }

        static readonly string[] effectNames = Enum.GetNames(typeof(MaskClimb.Effect));

        public static void Saw(string what)
        {
            if (!Running) return;
            if (frameEvents.Length > 0) frameEvents.Append(' ');
            frameEvents.Append(what);
        }

        /// <summary>Several runs one after another (the editor, started with one call so nothing touches the editor while
        /// they run): `runs` holds a view and a paper switch (1 on, 0 off) per run; each writes `folder/name-v&lt;view&gt;p&lt;paper&gt;.txt`.</summary>
        public static string BeginRuns(string folder, string name, float seconds, params int[] runs)
        {
            if (Running || GameRoot.I == null) return "busy or no game";
            GameRoot.I.StartCoroutine(Sequence(folder, name, seconds, runs));
            return "runs started";
        }

        static IEnumerator Sequence(string folder, string name, float seconds, int[] runs)
        {
            for (int i = 0; i + 1 < runs.Length; i += 2)
            {
                View = runs[i];
                Paper = runs[i + 1];
                Begin(Path.Combine(folder, $"{name}-v{View}p{Paper}.txt"), seconds);
                while (Running) yield return null;
                // A breath on the title between runs.
                yield return new WaitForSecondsRealtime(2);
            }
            Status = "all runs done";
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
            climbs = 0;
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
            public int Gc, Renderers, Draws, Passes, Stamps;
            public long Alloc;
            public bool Counted;
            public string Notes = "", Events = "";
            public int Floor, Wave, Phase = -1;
            public bool Cards, Break;
            // Holds and speed changes in this frame: a lifted body an aimed shot is on its way to (it hung at 45% speed
            // until 2026-12-21), a charger standing for an aimed shot, his own slow (right mouse).
            public int Hang, Stop;
            public bool Slow;
        }

        /// <summary>Brush marks the paper look drew into its mask (DrawStamps adds; the log reads and clears it).</summary>
        public static int Stamps;

        // -psotrace <file> (a development build only): every pipeline state the run makes is recorded, a frame that made
        // new ones names their shaders, and the collection is saved to <file> at the end (for Warmup.PipelineStates).
        static GraphicsStateCollection trace;
        static string traceFile;
        int traceCount;
        readonly HashSet<string> traceSeen = new HashSet<string>();
        readonly List<GraphicsStateCollection.ShaderVariant> traceVariants = new List<GraphicsStateCollection.ShaderVariant>();

        static string VariantName(GraphicsStateCollection.ShaderVariant v)
        {
            var sb = new StringBuilder(v.shader != null ? v.shader.name : "?");
            sb.Append("/p").Append(v.passId.PassIndex);
            if (v.keywords != null) foreach (var k in v.keywords) sb.Append(' ').Append(k.name);
            return sb.ToString();
        }

        string TraceStep()
        {
            if (trace == null) return "";
            int n = trace.totalGraphicsStateCount;
            if (n == traceCount) return "";
            string note = $" pso+{n - traceCount}:";
            traceCount = n;
            traceVariants.Clear();
            trace.GetVariants(traceVariants);
            foreach (var v in traceVariants)
            {
                var name = VariantName(v);
                if (traceSeen.Add(name)) note += " [" + name + "]";
            }
            return note;
        }

        readonly List<string> allFirsts = new List<string>();
        readonly List<string> titleSpikes = new List<string>();
        string titleNote = "";
        double climbStartedAt;
        readonly List<Rec> recs = new List<Rec>();
        ProfilerRecorder mainRec, renderRec, gpuRec, totalRec, drawRec, passRec, allocRec;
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
            drawRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            passRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            allocRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            lastGc = GC.CollectionCount(0);
            Stamps = 0;
            if (trace != null) { traceCount = trace.totalGraphicsStateCount; TraceStep(); }
        }

        void StopRecorders()
        {
            mainRec.Dispose(); renderRec.Dispose(); gpuRec.Dispose(); totalRec.Dispose(); drawRec.Dispose(); passRec.Dispose(); allocRec.Dispose();
        }

        static int Count(ProfilerRecorder r) => r.Valid ? (int)r.LastValue : -1;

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
                Main = Ns(mainRec), Render = Ns(renderRec), Gpu = Ns(gpuRec), Total = Ns(totalRec), Gc = gc - lastGc,
                Draws = Count(drawRec), Passes = Count(passRec), Stamps = Stamps, Alloc = allocRec.Valid ? allocRec.LastValue : -1,
                Events = frameEvents.ToString() };
            frameEvents.Clear();
            if (GameRoot.I.Screen is MaskClimbScreen s && s.Run != null)
            {
                var c = s.Run;
                // Kept as numbers (no string made per frame), written out at the end.
                r.Floor = c.Floor; r.Wave = c.Wave; r.Phase = (int)c.State; r.Cards = s.Cards; r.Break = c.Break > 0;
                r.Slow = c.Slowing;
                foreach (var e in c.Pack)
                {
                    if (e.Aimed && e.Airborne) r.Hang++;
                    // A charger an aimed shot is on its way to stands on the lane until it lands.
                    if (e.Aimed && e.Rushing) r.Stop++;
                }
            }
            Stamps = 0;
            lastGc = gc;
            if (scan && ScanFirstDraws) r.Renderers = ScanDraws(since, r);
            if (firstNotes.Length > 0) { r.Notes += firstNotes; firstNotes = ""; }
            r.Notes += TraceStep();
            if (since < 3 && r.Notes.Length > 0) allFirsts.Add(string.Format(CultureInfo.InvariantCulture, "  climb +{0:0.000} s{1}", since, r.Notes));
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
                for (int k = -8; k <= 5; k++)
                {
                    int j = i + k;
                    if (j < 0 || j >= recs.Count) continue;
                    var r = recs[j];
                    double upd = (r.Resume - r.Early) * 1000, late = (r.Late - r.Resume) * 1000, draw = (r.End - r.Late) * 1000, gap = (r.NextEarly - r.End) * 1000;
                    sb.AppendLine(string.Format(inv, "  {0,2} {1,6:0.0} ms | upd {2,5:0.0} late {3,5:0.0} draw {4,5:0.0} gap {5,5:0.0} | main {6,5:0.0} render {7,5:0.0} gpu {8,5:0.0} total {9,5:0.0} | gc {10} | r {11} dc {12} sp {13} st {14}{15}",
                        k, r.Ms, upd, late, draw, gap, r.Main, r.Render, r.Gpu, r.Total, r.Gc, r.Renderers, r.Draws, r.Passes, r.Stamps, r.Notes));
                }
            }
            sb.AppendLine("first draws in the first seconds of each climb (renderer kind | shader | keywords | queue, blend):");
            foreach (var d in drawFirsts) sb.AppendLine(d);
            sb.AppendLine("every first event, first draw and new pipeline state in each climb's first 3 s:");
            foreach (var d in allFirsts) sb.AppendLine(d);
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
            int viewBefore = MaskClimbScreen.ChosenView;
            bool paperBefore = MaskClimbScreen.PaperLook;
            firsts.Clear();
            firstNotes = "";
            frameEvents.Clear();
            StartRecorders();
            StartCoroutine(Ends());
            try
            {
                var p = ClimbStore.Progress;
                p.Open = 3;
                // -framelogtitle <seconds>: the climb's title first, as a player sees it, so the fight does not start in
                // the window's first second; its own frames over 25 ms are listed apart (seconds after the game started).
                float onTitle = float.TryParse(ClimbDev.Has("-framelogtitle") ? ClimbDev.After("-framelogtitle") : null, NumberStyles.Float, CultureInfo.InvariantCulture, out var tv) ? tv : 0;
                if (onTitle > 0)
                {
                    GameRoot.I.Go(new MaskClimbTitle(), 0);
                    double from = Time.realtimeSinceStartupAsDouble, prev = from;
                    while (Time.realtimeSinceStartupAsDouble - from < onTitle)
                    {
                        yield return null;
                        double n = Time.realtimeSinceStartupAsDouble, ms = (n - prev) * 1000;
                        prev = n;
                        if (ms > 25) titleSpikes.Add(string.Format(CultureInfo.InvariantCulture, "  {0:0.00} s after start  {1:0.0} ms", n, ms));
                    }
                    titleNote = string.Format(CultureInfo.InvariantCulture, "the title for {0:0} s before the climb (from {1:0.00} s after start)", onTitle, from);
                }
                // -framelogtown <seconds>: then the town with every place lit (its heaviest picture), counted apart.
                float inTown = float.TryParse(ClimbDev.Has("-framelogtown") ? ClimbDev.After("-framelogtown") : null, NumberStyles.Float, CultureInfo.InvariantCulture, out var wv) ? wv : 0;
                if (inTown > 0)
                {
                    p.UnlockAll();
                    for (int i = 0; i < p.Hero.Length; i++) p.Hero[i] = 1;
                    // From before the switch, so what opening the town costs is in the first frame.
                    double from = Time.realtimeSinceStartupAsDouble, prev = from, sum = 0;
                    GameRoot.I.Go(new MaskClimbRoom(), 0);
                    int n = 0, over = 0;
                    var slow = "";
                    while (Time.realtimeSinceStartupAsDouble - from < inTown)
                    {
                        yield return null;
                        double at = Time.realtimeSinceStartupAsDouble, ms = (at - prev) * 1000;
                        prev = at;
                        n++;
                        sum += ms;
                        if (ms > 20) { over++; slow += string.Format(CultureInfo.InvariantCulture, " {0:0.0}s:{1:0}ms", at - from, ms); }
                    }
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.ChangeExtension(file, ".town.jpg"), tex.EncodeToJPG(92));
                    Destroy(tex);
                    titleNote += string.Format(CultureInfo.InvariantCulture, "; the town for {0:0} s: {1} frames, mean {2:0.00} ms, over 20 ms {3}{4}", inTown, n, sum / Math.Max(1, n), over, slow);
                }
                MaskClimbScreen screen = NewClimb();
                double climbAt = Time.realtimeSinceStartupAsDouble, resumed = climbAt;
                climbStartedAt = climbAt;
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
                MaskClimbScreen.ChosenView = viewBefore;
                MaskClimbScreen.PaperLook = paperBefore;
            }
            Write(times, spikes, left, worst, worstAt, Fonts.LetterCount() - lettersAtStart);
            Running = false;
            if (quit) Application.Quit(0);
            else GameRoot.I.Go(new MaskClimbTitle(), 0);
        }

        static MaskClimbScreen NewClimb()
        {
            if (View >= 0) MaskClimbScreen.ChosenView = View;
            if (Paper >= 0) MaskClimbScreen.PaperLook = Paper == 1;
            var setup = ClimbStore.Progress.Setup(Mathf.Clamp(Tier, 1, 3), Worn, 1);
            int seed = Seed >= 0 ? Seed + climbs++ : Environment.TickCount;
            var run = AtFloor > 0 ? MaskClimb.CheatStart(setup, Tier, AtFloor, false, seed) : new MaskClimb(seed, setup);
            if (AtFloor > 0) run.NoDamage = true;
            var screen = new MaskClimbScreen(run);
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
            sb.AppendLine($"# Mask climb frame log, {DateTime.Now:yyyy-MM-dd HH:mm}, {seconds:0} s of climb {Mathf.Clamp(Tier, 1, 3)}, {(Application.isEditor ? "editor" : "build")}");
            sb.AppendLine($"# {Screen.width}x{Screen.height} {Screen.fullScreenMode}, vsync {QualitySettings.vSyncCount}, cap {Application.targetFrameRate}, refresh {Screen.currentResolution.refreshRateRatio.value.ToString("0.##", inv)} Hz, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, {SystemInfo.graphicsDeviceName}");
            sb.AppendLine($"# climb {Tier}, worn {string.Join(",", Worn)}, view {(View >= 0 ? View : MaskClimbScreen.ChosenView)}, paper {(Paper >= 0 ? Paper == 1 : MaskClimbScreen.PaperLook)}, zoom camera {MaskClimbScreen.ZoomCam}, focused {Application.isFocused}, run in background {Application.runInBackground}");
            sb.AppendLine("# letters warmed at boot: " + Fonts.WarmReport);
            sb.AppendLine($"frames {times.Count}");
            sb.AppendLine(string.Format(inv, "mean {0:0.00} ms, worst {1:0.0} ms at {2:0.0} s", times.Count > 0 ? sum / times.Count : 0, worst, worstAt));
            sb.AppendLine($"over 10 ms: {o10}, over 13 ms: {o13}, over 16 ms: {o16}, over 25 ms: {o25}");
            sb.AppendLine($"letters added to the atlases during the run: {lettersAdded}");
            sb.AppendLine($"sound clips rendered in the first fight's Enter (still unwarmed from boot): {warmedSounds}");
            sb.AppendLine("not counted: the fight's first 40 frames" + (left.Count > 0 ? "; " + string.Join("; ", left) : ""));
            sb.AppendLine("frames over 25 ms (second, ms, what the frame before showed):");
            foreach (var s in spikes) sb.AppendLine(string.Format(inv, "  {0:0.00} s  {1:0.0} ms  {2}", s.T, s.Ms, s.What));
            if (titleNote.Length > 0)
            {
                sb.AppendLine(titleNote + "; its frames over 25 ms:" + (titleSpikes.Count == 0 ? " none" : ""));
                foreach (var s in titleSpikes) sb.AppendLine(s);
            }
            sb.AppendLine(string.Format(inv, "the climb started {0:0.00} s after the game started", climbStartedAt));
            sb.AppendLine(string.Format(inv, "the fight's warm-up took {0:0} ms; pipeline states warmed at boot: {1}", MaskClimbScreen.WarmMs, Warmup.PsoReport));
            if (trace != null)
            {
                trace.EndTrace();
                bool saved = trace.SaveToFile(traceFile);
                sb.AppendLine($"pipeline state trace: {trace.totalGraphicsStateCount} states, {trace.variantCount} variants, {trace.graphicsDeviceType}, saved {saved} -> {traceFile}");
            }
            WriteSplits(sb);
            File.WriteAllText(file, sb.ToString());
            WriteFrames();
            Status = string.Format(inv, "done: mean {0:0.00} ms, worst {1:0.0} ms, over 25 ms {2}, letters added {3}", times.Count > 0 ? sum / times.Count : 0, worst, o25, lettersAdded);
            Debug.Log("drakepg: frame log " + Status + " -> " + file);
        }

        /// <summary>Every frame of the run as one CSV row next to the log (`&lt;file&gt;.frames.csv`): its time and where it
        /// went, garbage made, the fight's state, what it did (rule events, casts) and any hold in it.</summary>
        void WriteFrames()
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("i,since_s,ms,counted,upd,late,draw,gap,main,render,gpu,alloc_b,gc,hang,stop,slow,state,events\n");
            for (int i = 0; i < recs.Count; i++)
            {
                var r = recs[i];
                double upd = (r.Resume - r.Early) * 1000, late = (r.Late - r.Resume) * 1000, draw = (r.End - r.Late) * 1000, gap = (r.NextEarly - r.End) * 1000;
                sb.AppendLine(string.Format(inv, "{0},{1:0.0000},{2:0.000},{3},{4:0.00},{5:0.00},{6:0.00},{7:0.00},{8:0.00},{9:0.00},{10:0.00},{11},{12},{13},{14},{15},{16},{17}",
                    i, r.Since, r.Ms, r.Counted ? 1 : 0, upd, late, draw, gap, r.Main, r.Render, r.Gpu, r.Alloc, r.Gc, r.Hang, r.Stop, r.Slow ? 1 : 0,
                    r.Phase < 0 ? "-" : $"f{r.Floor}w{r.Wave} {(MaskClimb.Phase)r.Phase}{(r.Cards ? " cards" : "")}{(r.Break ? " break" : "")}", (r.Events + r.Notes).Replace(',', ';').Trim()));
            }
            var stem = Path.Combine(Path.GetDirectoryName(file) ?? ".", Path.GetFileNameWithoutExtension(file));
            File.WriteAllText(stem + ".frames.csv", sb.ToString());
        }

        // The editor driver's bot (Editor/MaskClimbDrive.cs): open with the middle block, turn a charge with a group,
        // otherwise play the best group about every half second.
        static void Bot(MaskClimbScreen s, MaskClimb c, ref float next)
        {
            if (c.State == MaskClimb.Phase.Waiting) { s.Play(2); next = c.Time + .46f; return; }
            if (c.Attacker?.Rushing == true)
            {
                if (c.Attacker.InReach && c.Attacker.X < MaskClimb.Front + 85)
                {
                    int group = Pick(c);
                    if (group >= 0) s.Play(group);
                }
            }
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
