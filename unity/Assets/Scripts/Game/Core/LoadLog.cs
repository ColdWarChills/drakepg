using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Drakepg
{
    /// <summary>
    /// The load log (dev only, off unless switched on): every first-time load that takes 8 ms or more writes one line
    /// ("art bg_brindlemoor 23 ms"), and every frame of 50 ms or more writes one line naming the last thing marked before
    /// it ("frame 140 ms, after enter BlockBattleScreen"), so one run shows the worst stalls in order. Lines go to the
    /// console and to PlayLogs/loadlog-&lt;time&gt;.txt (PlayLog.Folder).
    /// Switch it on with any one of: an empty file PlayLogs/loadlog.on (works for Play in the editor), the command line
    /// -loadlog (a built game), or the environment variable DRAKEPG_LOADLOG=1.
    /// </summary>
    public static class LoadLog
    {
        public const double LoadMs = 8, FrameMs = 50;

        public static readonly bool On = SwitchedOn();

        static bool SwitchedOn()
        {
            try
            {
                return Array.Exists(Environment.GetCommandLineArgs(), a => a == "-loadlog")
                       || Environment.GetEnvironmentVariable("DRAKEPG_LOADLOG") == "1"
                       || File.Exists(Path.Combine(PlayLog.Folder, "loadlog.on"));
            }
            catch { return false; }
        }

        static readonly HashSet<string> seen = new HashSet<string>();
        static readonly HashSet<string> frameSeen = new HashSet<string>();
        static readonly Stopwatch clock = Stopwatch.StartNew();
        static StreamWriter file;
        static string context = "boot";
        static double lastFrame = -1;

        /// <summary>Times `what` the first time it is asked for (dispose the scope when the work is done); free when off.</summary>
        public static Scope Time(string what) => On && seen.Add(what) ? new Scope(what, clock.Elapsed.TotalMilliseconds) : default;

        public readonly struct Scope : IDisposable
        {
            readonly string what;
            readonly double start;

            public Scope(string what, double start)
            {
                this.what = what;
                this.start = start;
            }

            public void Dispose()
            {
                if (what == null) return;
                var ms = clock.Elapsed.TotalMilliseconds - start;
                if (ms >= LoadMs) Write($"{what} {ms:0} ms");
            }
        }

        /// <summary>What is happening now (a screen entered, a fight begun): the next long frame is told after it.</summary>
        public static void Mark(string what)
        {
            if (On) context = what;
        }

        /// <summary>GameRoot calls it once a frame: a frame of FrameMs or more writes a line, once per thing marked.</summary>
        public static void Frame()
        {
            if (!On) return;
            var now = clock.Elapsed.TotalMilliseconds;
            var ms = lastFrame < 0 ? 0 : now - lastFrame;
            lastFrame = now;
            if (ms >= FrameMs && frameSeen.Add(context)) Write($"frame {ms:0} ms, after {context}");
        }

        public static void Write(string line)
        {
            line = $"{clock.Elapsed.TotalSeconds,7:0.00}s  {line}";
            Debug.Log("[load] " + line);
            try
            {
                if (file == null)
                {
                    Directory.CreateDirectory(PlayLog.Folder);
                    file = new StreamWriter(Path.Combine(PlayLog.Folder, $"loadlog-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt")) { AutoFlush = true };
                }
                file.WriteLine(line);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Load log: " + e.Message);
            }
        }
    }
}
