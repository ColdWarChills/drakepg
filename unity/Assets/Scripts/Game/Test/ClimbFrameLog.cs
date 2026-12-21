using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Drakepg.Rules;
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
            try
            {
                var p = ClimbStore.Progress;
                p.Open = 3;
                MaskClimbScreen screen = NewClimb();
                // The switch in (a fade) and the fight's first frames: not counted.
                for (int i = 0; i < 40; i++) yield return null;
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
