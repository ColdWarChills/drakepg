using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// Plays the heroes' road in Play by itself and keeps pictures of it (2026-12-23), through the row's own press. His progress
    /// is never touched: it runs on an empty file and goes to the old climb's title at the end, before his file is there again.
    /// </summary>
    public static class RoadDrive
    {
        public static string Status = "Idle";
        static bool active;

        /// <summary>
        /// `hand`: 0 nobody, 1 the first piece at once, 2 waits for threes, 3 spends pairs. `every`: seconds between presses.
        /// `at`: the seconds at which a picture is taken; `moments`: also one of every hero's one, two and three, the
        /// giant and the end. `until`: stop there. `point`: rest the pointer on this place of the row. `real`: no
        /// pictures, real time, and Status says how long the frames took. `start`: what he has won before (null: the first day); it
        /// lives in a file of its own in `folder`. `give`: back on the road after the fight the paper goes to this mask (its number,
        /// -1: to nobody). `named`: the game's name hangs over them, as when it has just begun.
        /// </summary>
        public static string Run(string folder, int hand = 2, float every = .8f, int seed = 7, float[] at = null, bool moments = true, float until = 200,
            int point = -1, bool real = false, bool safe = false, int width = 1920, int height = 1080, RoadGains start = null, int give = -1, bool named = false)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(Loop(folder, hand, every, seed, at ?? new float[0], moments, until, point, real, safe, width, height, start, give, named));
            return Status;
        }

        /// <summary>
        /// The movement of one thing, picture by picture: `what` are names like "h6_0" (hero of mask 6 strikes by himself),
        /// "h1_3" (mask 1's three), "f4_Blow" (monster 4 strikes), "join", "hurt6", "fall". Each comes once as a sheet of 5 by 4
        /// small pictures, one every `step` frames, cut to `cut` (px of the 1280 by 720 view).
        /// </summary>
        public static string Strips(string folder, string[] what, int step = 2, int hand = 2, float every = .8f, int seed = 7, float until = 200, Rect? cut = null)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(StripLoop(folder, new List<string>(what), step, hand, every, seed, until, cut ?? new Rect(40, 130, 880, 495)));
            return Status;
        }

        /// <summary>
        /// The road between two fights, a few pictures a state, no fight played: "first" (never fought, the game's name over them),
        /// "open" (begun again later), "after" (a lost fight), "given" (Stone gets the paper), "later" (one of them strong), "poor", "fen",
        /// "all" (both giants down), "menu", "settings", "go" (they set off), "stop" (a stop in the fight).
        /// </summary>
        public static string Rests(string folder, params string[] which)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(RestLoop(folder, which.Length > 0 ? which : new[] { "first", "open", "after", "given", "later", "poor", "fen", "all", "menu", "settings", "go", "stop" }));
            return Status;
        }

        static IEnumerator RestLoop(string folder, string[] which)
        {
            active = true;
            Status = "Starting";
            int oldRate = Time.captureFramerate, made = 0;
            var rt = new RenderTexture(1920, 1080, 0);
            var buffer = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var wait = new WaitForEndOfFrame();
            RoadGains Has(int paper, int fights, int giants, double far, int bow, int fire, int stone)
            {
                var g = new RoadGains { Paper = paper, Fights = fights, Giants = giants, Far = far };
                g.Steps[0] = bow; g.Steps[1] = fire; g.Steps[6] = stone;
                return g;
            }
            try
            {
                string file = Path.Combine(folder, "progress.json");
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                Time.captureFramerate = 60;
                foreach (string name in which)
                {
                    Won(folder, name == "first" ? null : name == "later" ? Has(97, 6, 0, 1.8, 1, 2, 3) : name == "poor" ? Has(11, 1, 0, .62, 0, 1, 0)
                        : name == "fen" ? Has(97, 9, 1, 1.3, 1, 2, 3) : name == "all" ? Has(240, 20, 2, 0, 5, 6, 6) : Has(51, 1, 0, 1.55, 0, 0, 0));
                    UnityEngine.Random.InitState(7);
                    RoadScreen.Hung = !(name == "first" || name == "open");
                    var s = new RoadScreen(7);
                    GameRoot.I.Go(s, 0);
                    while (GameRoot.I.Screen != s) yield return wait;
                    int frame = 0;
                    IEnumerator Until(int f) { while (frame < f) { frame++; yield return wait; } }
                    void Keep(string to) { File.WriteAllBytes(Path.Combine(folder, to + ".jpg"), Grab(rt, buffer)); made++; Status = $"rests: {made}, {to}"; }
                    yield return Until(150);
                    if (name == "given") s.Rest.Give(6);
                    if (name == "menu" || name == "settings") Press(s, "road-menu");
                    if (name == "settings") { yield return Until(156); Press(s, "road-settings"); }
                    if (name == "go" || name == "stop") s.Go();
                    int[] at = name == "given" ? new[] { 162, 176, 186, 194, 204, 240 } : name == "go" ? new[] { 156, 164, 174, 190, 212, 250, 300 } : name == "stop" ? new[] { 300 } : new[] { 175 };
                    if (name == "stop") { yield return Until(270); s.Pause(); }
                    for (int i = 0; i < at.Length; i++) { yield return Until(at[i]); Keep(at.Length > 1 ? $"{name}_{at[i] - 150:000}" : name); }
                }
                Status = $"Done rests: {made}";
            }
            finally
            {
                Time.captureFramerate = oldRate;
                GameRoot.I.StartCoroutine(Home());
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        /// <summary>A press on the thing with this name, as the mouse would do it.</summary>
        static void Press(RoadScreen s, string name)
        {
            var e = UnityEngine.UIElements.UQueryExtensions.Q(s.Root, name);
            if (e == null) { Debug.LogWarning("RoadDrive: nothing is called " + name); return; }
            var how = new Event { type = EventType.MouseDown, button = 0, mousePosition = e.worldBound.center };
            using (var down = UnityEngine.UIElements.PointerDownEvent.GetPooled(how)) { down.target = e; e.SendEvent(down); }
        }

        static IEnumerator StripLoop(string folder, List<string> what, int step, int hand, float every, int seed, float until, Rect cut)
        {
            active = true;
            Status = "Starting";
            int oldRate = Time.captureFramerate;
            const int w = 480, h = 270, across = 5, down = 4;
            var rt = new RenderTexture(w, h, 0);
            var small = new Texture2D(w, h, TextureFormat.RGB24, false);
            var wait = new WaitForEndOfFrame();
            string file = Path.Combine(folder, "progress.json"), now = null;
            var made = new List<string>();
            Texture2D sheet = null;
            int count = 0, tick = 0;
            try
            {
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                Won(folder, null);
                Time.captureFramerate = 60;
                UnityEngine.Random.InitState(seed);
                RoadScreen.Hung = true;
                var s = new RoadScreen(seed);
                GameRoot.I.Go(s, 0);
                while (GameRoot.I.Screen != s) yield return wait;
                var f = s.Fight;
                while (s.Resting) { yield return wait; s.Go(); }
                float next = 1.2f;
                var last = new Dictionary<int, RoadAct>();
                while (f.Time < until && what.Count + (now != null ? 1 : 0) > 0)
                {
                    yield return wait;
                    if (GameRoot.I.Screen != s || s.Over && now == null) break;
                    if (!s.Over && f.Time >= next)
                    {
                        int i = Choose(f, hand);
                        if (i >= 0) { s.Row.PressPlace(i); next = (float)f.Time + every; }
                    }
                    if (now == null)
                    {
                        foreach (var u in f.Heroes)
                        {
                            last.TryGetValue(u.Id, out var was);
                            if (u.Doing != RoadAct.None && (was == RoadAct.None || was != u.Doing)) Start($"h{u.Kind}_{(u.Doing == RoadAct.Skill ? u.Size : 0)}");
                            last[u.Id] = u.Doing;
                        }
                        foreach (var u in f.Foes)
                        {
                            if (!u.Awake || !s.Stage.Sees((float)u.X, -60)) continue;
                            last.TryGetValue(u.Id, out var was);
                            if (u.Doing != RoadAct.None && was != u.Doing) Start($"f{u.Kind}_{u.Doing}");
                            if (u.Down && was != (RoadAct)99) Start("fall" + u.Kind);
                            last[u.Id] = u.Down ? (RoadAct)99 : u.Doing;
                        }
                    }
                    void Start(string name)
                    {
                        if (now != null || !what.Remove(name)) return;
                        now = name;
                        count = tick = 0;
                        sheet = new Texture2D(w * across, h * down, TextureFormat.RGB24, false);
                    }
                    if (now != null && tick++ % step == 0)
                    {
                        var tex = ScreenCapture.CaptureScreenshotAsTexture();
                        float k = Mathf.Min(tex.width / Design.Width, tex.height / Design.Height);
                        var scale = new Vector2(cut.width * k / tex.width, cut.height * k / tex.height);
                        var from = new Vector2(.5f + (cut.x - Design.Width * .5f) * k / tex.width, .5f + (Design.Height * .5f - cut.yMax) * k / tex.height);
                        var old = RenderTexture.active;
                        Graphics.Blit(tex, rt, scale, from);
                        Object.Destroy(tex);
                        RenderTexture.active = rt;
                        small.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                        RenderTexture.active = old;
                        sheet.SetPixels32(count % across * w, (down - 1 - count / across) * h, w, h, small.GetPixels32());
                        if (++count == across * down)
                        {
                            sheet.Apply();
                            File.WriteAllBytes(Path.Combine(folder, now + ".jpg"), sheet.EncodeToJPG(88));
                            Object.Destroy(sheet);
                            made.Add(now);
                            now = null;
                        }
                    }
                    Status = $"strips {f.Time:0.0}s: {string.Join(",", made)}; left {string.Join(",", what)}";
                }
                Status = $"Done strips: {string.Join(",", made)}; not seen {string.Join(",", what)}";
            }
            finally
            {
                Time.captureFramerate = oldRate;
                GameRoot.I.StartCoroutine(Home());
                Object.Destroy(rt);
                Object.Destroy(small);
            }
        }

        /// <summary>To the older climb's title, and only there his own files again: a road that still stands must not write into them.</summary>
        static IEnumerator Home()
        {
            var title = new MaskClimbTitle();
            GameRoot.I.Go(title, 0);
            while (GameRoot.I.Screen != title) yield return null;
            ClimbStore.Use(null);
            RoadStore.Use(null);
            active = false;
        }

        /// <summary>The road's own progress, in a file of this folder: never his.</summary>
        static void Won(string folder, RoadGains start)
        {
            // A fight he is in the middle of is put away in his own file first.
            if (GameRoot.I.Screen is RoadScreen his) his.Left();
            string road = Path.Combine(folder, "road.json");
            if (File.Exists(road)) File.Delete(road);
            if (start != null) File.WriteAllText(road, JsonUtility.ToJson(start));
            RoadStore.Use(road);
        }

        static byte[] Grab(RenderTexture rt, Texture2D buffer)
        {
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            // Without the black bars of a window that is not 16 to 9.
            float k = Mathf.Min(tex.width / Design.Width, tex.height / Design.Height);
            var scale = new Vector2(Design.Width * k / tex.width, Design.Height * k / tex.height);
            var old = RenderTexture.active;
            Graphics.Blit(tex, rt, scale, (Vector2.one - scale) * .5f);
            Object.Destroy(tex);
            RenderTexture.active = rt;
            buffer.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            buffer.Apply();
            RenderTexture.active = old;
            return buffer.EncodeToJPG(90);
        }

        /// <summary>The place in the row this hand presses now, -1: it waits.</summary>
        static int Choose(RoadFight f, int hand)
        {
            if (hand == 0 || f.Row.Count == 0) return -1;
            // A round one waits for its moment: the wall for the big blow, the sun for a crowd, the great arrow for the giant.
            bool big = f.Boss.Big && !f.Boss.Struck, near = f.Boss.X - f.Heroes[0].X < 520;
            int crowd = 0, held = 0;
            foreach (var e in f.Foes) if (!e.Down && e.Awake && e.X - f.Heroes[0].X < RoadFight.Far) crowd++;
            for (int i = 0; i < f.Row.Count; i++)
            {
                if (!f.Row[i].Round) continue;
                held++;
                int kind = f.Heroes[f.Row[i].Seat].Kind;
                if (kind == 6 ? big && f.Boss.Gather > .4 && f.Wall <= 0 : kind == 1 ? crowd >= 5 : near) return i;
            }
            if (hand == 1) { for (int i = 0; i < f.Row.Count; i++) if (!f.Row[i].Round) return i; return -1; }
            int best = -1, bestSize = 0;
            for (int i = 0; i < f.Row.Count;)
            {
                int n = f.PieceAt(i).size;
                if (n > bestSize && !f.Row[i].Round) { bestSize = n; best = i; }
                i += n;
            }
            int want = hand == 2 ? 3 : 2;
            if (bestSize >= want) return best;
            // One between two others, taken out to bring them together; or the row is nearly full.
            for (int i = 1; i + 1 < f.Row.Count; i++)
                if (!f.Row[i - 1].Round && !f.Row[i].Round && !f.Row[i + 1].Round && f.Row[i - 1].Seat == f.Row[i + 1].Seat && f.Row[i].Seat != f.Row[i - 1].Seat && f.PieceAt(i).size == 1) return i;
            for (int i = 0; i < f.Row.Count && f.Row.Count >= 8; i++) if (!f.Row[i].Round) return i;
            return -1;
        }

        static IEnumerator Loop(string folder, int hand, float every, int seed, float[] at, bool moments, float until, int point, bool real, bool safe, int width, int height, RoadGains start, int give, bool named)
        {
            active = true;
            Status = "Starting";
            int oldRate = Time.captureFramerate;
            var rt = new RenderTexture(width, height, 0);
            var buffer = new Texture2D(width, height, TextureFormat.RGB24, false);
            var wait = new WaitForEndOfFrame();
            var taken = new List<string>();
            var times = new List<float>();
            var slow = new StringBuilder();
            string file = Path.Combine(folder, "progress.json");
            try
            {
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                Won(folder, start);
                if (!real) Time.captureFramerate = 60;
                UnityEngine.Random.InitState(seed);
                RoadScreen.Hung = !named;
                var s = new RoadScreen(seed);
                GameRoot.I.Go(s, 0);
                while (GameRoot.I.Screen != s) yield return wait;
                // They stand first, then he sends them off.
                if (!real)
                {
                    for (int i = 0; i < 100; i++) yield return wait;
                    if (moments) { File.WriteAllBytes(Path.Combine(folder, "rest.jpg"), Grab(rt, buffer)); taken.Add("rest"); }
                }
                while (s.Resting) { yield return wait; s.Go(); }
                s.Fight.Safe = safe;
                s.Row.Point = point;
                float next = 1.2f;
                int shot = 0;
                var due = new List<(int frame, string name)>();
                var seen = new HashSet<string>();
                var struck = new Dictionary<int, bool>();
                int frame = 0, swept = GC.CollectionCount(0);
                var f = s.Fight;
                var last = System.Diagnostics.Stopwatch.GetTimestamp();
                while (f.Time < until)
                {
                    yield return wait;
                    if (GameRoot.I.Screen != s) break;
                    frame++;
                    long now = System.Diagnostics.Stopwatch.GetTimestamp();
                    float ms = (now - last) * 1000f / System.Diagnostics.Stopwatch.Frequency;
                    last = now;
                    if (real && frame > 5)
                    {
                        times.Add(ms);
                        int now0 = GC.CollectionCount(0);
                        if (ms > 30) slow.Append($" {f.Time:0.0}s:{ms:0}{(now0 != swept ? " swept" : "")} ({f.Shots.Count} shots, dt {Time.unscaledDeltaTime * 1000:0})");
                        swept = now0;
                    }
                    if (!s.Over && f.Time >= next)
                    {
                        int i = Choose(f, hand);
                        if (i >= 0) { s.Row.PressPlace(i); next = (float)f.Time + every; }
                    }
                    string save = null;
                    if (shot < at.Length && f.Time >= at[shot]) { save = $"t{at[shot]:000.0}"; shot++; }
                    if (moments)
                    {
                        void Once(string name, int after) { if (seen.Add(name)) due.Add((frame + after, name)); }
                        foreach (var h in f.Heroes)
                        {
                            struck.TryGetValue(h.Id, out bool was);
                            if (h.Struck && !was)
                            {
                                if (h.Doing == RoadAct.Skill) { Once($"skill{h.Kind}_{h.Size}a", 6); Once($"skill{h.Kind}_{h.Size}b", 26); Once($"skill{h.Kind}_{h.Size}c", 46); }
                                else if (h.Doing == RoadAct.Blow && f.Time > 7) Once($"own{h.Kind}", 3);
                            }
                            struck[h.Id] = h.Struck;
                            if (h.Down) Once("fallen", 40);
                            if (h.Doing == RoadAct.Skill && h.Size == RoadFight.Round && h.Struck) Once($"round{h.Kind}_d", 62);
                            if (h.Holds) Once("hold" + h.Kind, 16);
                        }
                        foreach (var e in f.Foes)
                        {
                            if (!e.Awake || e.Down) continue;
                            if (e.Big) { string how = f.Wall > 0 ? "stopped" : "big"; if (!e.Struck) { Once("rear_a", 20); Once("rear_b", 84); } else { Once(how + "_a", 4); Once(how + "_b", 14); Once(how + "_c", 30); } }
                            else if (e.Of.Boss && e.Doing == RoadAct.Blow) Once(e.Struck ? "boss_hit" : "boss_wind", e.Struck ? 3 : 36);
                            if (e.Of.Boss && s.Stage.Sees((float)e.X, -120)) Once("boss", 30);
                        }
                        if (f.Row.Exists(b => b.Round && b.Slide <= 0)) Once("round", 12);
                        if (f.Paper > 0) { Once("paper_a", 14); Once("paper_b", 46); }
                        if (f.Won || f.Lost) { Once("over", 60); Once("end", 190); }
                    }
                    foreach (var d in due) if (d.frame == frame) save = save == null ? d.name : save + "_" + d.name;
                    if (save != null && !real) { File.WriteAllBytes(Path.Combine(folder, save + ".jpg"), Grab(rt, buffer)); taken.Add(save); }
                    Status = $"{f.Time:0.0}s frame {frame} x {f.Heroes[0].X:0} team {string.Join("/", f.Heroes.ConvertAll(h => h.Hp.ToString("0")))} pressed {s.Row.Pressed[1]}/{s.Row.Pressed[2]}/{s.Row.Pressed[3]}+{s.Row.Pressed[4]}, paper {f.Paper}, giant {f.Boss.Hp / f.Boss.MaxHp:0.00}, big {f.Smashes}/{f.Walled}";
                    if (s.Over && (!moments || due.TrueForAll(d => d.frame <= frame)) && frame > 10) { if (!real || times.Count > 100) { if (moments || real) break; } }
                }
                // Back on their road: what he has now, and what a mask gets for it.
                if (give >= 0 && !real && s.Over)
                {
                    while (GameRoot.I.Screen == s || !(GameRoot.I.Screen is RoadScreen)) yield return wait;
                    var home = (RoadScreen)GameRoot.I.Screen;
                    for (int i = 0; i < 100; i++) yield return wait;
                    void Keep(string name) { File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), Grab(rt, buffer)); taken.Add(name); }
                    Keep("back");
                    if (home.Rest.Give(give))
                        foreach (var (name, after) in new[] { ("given_a", 22), ("given_b", 26), ("given_c", 70) })
                        {
                            for (int i = 0; i < after; i++) yield return wait;
                            Keep(name);
                        }
                }
                Status = $"Done: {(f.Won ? "won" : f.Lost ? "lost" : "stopped")} at {f.Time:0.0}s, team {string.Join("/", f.Heroes.ConvertAll(h => h.Hp.ToString("0")))}, pressed {s.Row.Pressed[1]}/{s.Row.Pressed[2]}/{s.Row.Pressed[3]}+{s.Row.Pressed[4]}, paper {f.Paper}, giant {f.Boss.Hp / f.Boss.MaxHp:0.00}, big {f.Smashes}/{f.Walled}, stills {taken.Count}";
                if (real && times.Count > 0)
                {
                    times.Sort();
                    Status += $", frames {times.Count}: half under {times[times.Count / 2]:0.0} ms, 99% under {times[times.Count * 99 / 100]:0.0}, worst {times[times.Count - 1]:0.0};{slow}";
                }
            }
            finally
            {
                Time.captureFramerate = oldRate;
                GameRoot.I.StartCoroutine(Home());
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }
    }
}
