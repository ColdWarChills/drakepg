#if UNITY_EDITOR || DRAKEPG_SELFTEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Drakepg.Rules;
using Unity.Profiling;
using UnityEngine;

namespace Drakepg
{
    // Time actual rendered frames. No screenshots, simulated clock or per-frame logging.
    // Play from Boot, then call Drakepg.ClimbBenchmark.Start(csvPath). One warm-up, then repeats.
    public static class ClimbBenchmark
    {
        public static string Status { get; private set; } = "Idle";
        static bool active;
        static long began;
        static double tickMs;
#if DRAKEPG_SELFTEST && !UNITY_EDITOR
        // Test player only. -climb -measure-climb <fresh.csv> [frame cap] [repeat count]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static async void PlayerTest()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args,"-measure-climb");
            if (i<0 || i+1>=args.Length || Array.IndexOf(args,"-climb")<0) return;
            int cap=0, repeats=3;
            if (i+2<args.Length && int.TryParse(args[i+2],out int rate)) cap=Mathf.Clamp(rate,-1,360);
            if (i+3<args.Length && int.TryParse(args[i+3],out int runs)) repeats=Mathf.Clamp(runs,1,12);
            Application.runInBackground=true;
            double until=Time.realtimeSinceStartupAsDouble+180;
            while (!(GameRoot.I?.Screen is MaskClimbScreen) && Time.realtimeSinceStartupAsDouble<until)
                await System.Threading.Tasks.Task.Yield();
            var start=Start(args[i+1],repeats,cap);
            UnityEngine.Debug.Log("Climb benchmark starting. "+start);
            while (active && Time.realtimeSinceStartupAsDouble<until) await System.Threading.Tasks.Task.Delay(500);
            UnityEngine.Debug.Log("Climb benchmark ending. "+Status);
            Application.Quit(Status.StartsWith("Done ") ? 0 : 1);
        }
#endif
        struct Frame
        {
            public int Pass, Wave, Kills, Collections;
            public float Elapsed;
            public double Ms, Tick, Before;
            public long FrameBytes;
        }

        public static void BeginTick()
        {
            if (!active) return;
            began = Stopwatch.GetTimestamp();
        }
        public static void EndTick()
        {
            if (!active) return;
            tickMs = (Stopwatch.GetTimestamp()-began)*1000.0/Stopwatch.Frequency;
        }

        public static string Start(string path, int repeats = 3, int cap = 0)
        {
            if (active || Time.captureFramerate!=0 || !(GameRoot.I?.Screen is MaskClimbScreen))
                return "Need idle climb in Play without capture";
            if (repeats < 1 || repeats > 12 || File.Exists(path)) return "Check repeats and use a new file";
            GameRoot.I.StartCoroutine(Loop(path,repeats,cap));
            return Status;
        }

        static IEnumerator Loop(string path, int repeats, int cap)
        {
            int previous = Application.targetFrameRate, sync = QualitySettings.vSyncCount;
            var frames = new List<Frame>(4096*repeats);
            var wait = new WaitForEndOfFrame();
            var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
            active = true;
            try
            {
                for(int pass=0; pass<=repeats; pass++)
                {
                    Status = pass==0 ? "Warm-up" : "Run "+pass+" of "+repeats;
                    var screen = new MaskClimbScreen(new MaskClimb(12));
                    GameRoot.I.Go(screen,0);
                    if (cap!=0) { QualitySettings.vSyncCount=0; Application.targetFrameRate=cap; }
                    yield return new WaitForSecondsRealtime(.8f);
                    // Measure full end-to-end intervals. The current frame's tick may already be over.
                    yield return wait;
                    if (GameRoot.I.Screen!=screen || !screen.InputEnabled) { Status="Screen unavailable"; yield break; }
                    var c=screen.Run;
                    long last=Stopwatch.GetTimestamp();
                    int collections=GC.CollectionCount(0);
                    screen.Play(2);
                    bool peak=false, counter=false;
                    while (true)
                    {
                        yield return wait;
                        if (GameRoot.I.Screen!=screen || c.Time>9 || c.State!=MaskClimb.Phase.Fighting ||
                            Stopwatch.GetTimestamp()-last>Stopwatch.Frequency*3)
                        { Status="Playback interrupted"; yield break; }
                        long now=Stopwatch.GetTimestamp();
                        int current=GC.CollectionCount(0);
                        if (pass>0) frames.Add(new Frame { Pass=pass, Wave=c.Wave, Kills=c.Kills, Elapsed=c.Time,
                            Ms=(now-last)*1000.0/Stopwatch.Frequency, Tick=tickMs, FrameBytes=gc.Valid ? gc.LastValue : -1,
                            Before=(began-last)*1000.0/Stopwatch.Frequency, Collections=current-collections });
                        collections=current;
                        last=now;
                        var e=c.Attacker;
                        if (!peak && e?.AtCrest==true && e.Lift<=35) { screen.Play(0); peak=true; }
                        if (!counter && e?.InReach==true && e.X<MaskClimb.Front+85) { screen.Play(0); counter=true; }
                        if (c.Wave==2 && c.Kills==8 && c.Break<.86f) break;
                    }
                    if(c.Smashes!=1 || c.Reversals!=1 || c.Health!=100)
                    { Status="Unexpected combat outcome"; yield break; }
                }
                using(var output = new StreamWriter(path))
                {
                    output.WriteLine($"# {Screen.width}x{Screen.height} editor={Application.isEditor} cap={Application.targetFrameRate} vsync={QualitySettings.vSyncCount} refresh={Screen.currentResolution.refreshRateRatio.value:F2} Hz");
                    output.WriteLine("pass,wave,kills,game_s,frame_ms,tick_ms,gc_frame_bytes,before_tick_ms,collections");
                    foreach(var f in frames)
                        output.WriteLine(string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3:F4},{4:F4},{5:F4},{6},{7:F4},{8}",
                            f.Pass,f.Wave,f.Kills,f.Elapsed,f.Ms,f.Tick,f.FrameBytes,f.Before,f.Collections));
                }
                Status="Done "+frames.Count+" frames";
            }
            finally
            {
                active=false;
                gc.Dispose();
                Application.targetFrameRate=previous;
                QualitySettings.vSyncCount=sync;
                if (GameRoot.I?.Screen is MaskClimbScreen) GameRoot.I.Go(new MaskClimbScreen(),0);
            }
        }
    }
}
#endif
