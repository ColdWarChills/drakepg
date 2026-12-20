using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Drakepg.Rules;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace Drakepg.EditorTools
{
    // Where a slow frame of the climb goes. In Play: ClimbLagProbe.Run(seconds, file). The drive's bot plays a climb of
    // `tier` with the masks last worn (all around view, paper on), a triple of each worn mask is cast in turn every few
    // seconds, the upgrade cards are taken, Unity's profiler records, and every slow frame is written out with its
    // biggest costs (own time, by name) on the main and the render thread. The first lines total the run: frames over
    // 10, 16 and 25 ms, the worst, and the names that cost most summed over the slow frames.
    public static class ClimbLagProbe
    {
        public static string Status = "Idle";
        static bool active;

        public static string Run(float seconds, string file, float slowMs = 10, int cap = 0, float castEvery = 3, int tier = 3)
        {
            if (active || GameRoot.I == null) return "Need Play and no probe running.";
            GameRoot.I.StartCoroutine(Loop(seconds, file, slowMs, cap, castEvery, tier));
            return "Started";
        }

        static MaskClimbScreen NewClimb(int tier, int seed)
        {
            MaskClimbScreen.PaperLook = true;
            ClimbSetup setup = null;
            if (tier > 0)
            {
                var last = ClimbStore.LastSetup;
                var worn = last != null && last.Worn != null && last.Worn.Length == 3 ? (int[])last.Worn.Clone() : new[] { 3, 4, 5 };
                setup = new ClimbSetup { Tier = tier, Worn = worn };
            }
            var screen = new MaskClimbScreen(setup != null ? new MaskClimb(seed, setup) : new MaskClimb(seed));
            GameRoot.I.Go(screen, 0);
            screen.SetView(1);
            return screen;
        }

        static IEnumerator Loop(float seconds, string file, float slowMs, int cap, float castEvery, int tier)
        {
            active = true;
            Status = "Running";
            int oldTarget = Application.targetFrameRate, oldSync = QualitySettings.vSyncCount;
            bool oldProfiler = ProfilerDriver.enabled, oldEditor = ProfilerDriver.profileEditor;
            var report = new StringBuilder();
            var all = new List<float>();
            var mainCost = new Dictionary<string, float>();
            var renderCost = new Dictionary<string, float>();
            int slowFrames = 0;
            var wait = new WaitForEndOfFrame();
            var bot = typeof(MaskClimbDrive).GetMethod("Bot", BindingFlags.NonPublic | BindingFlags.Static);
            var cast = typeof(MaskClimbScreen).GetMethod("Cast", BindingFlags.NonPublic | BindingFlags.Instance);
            var notes = new Queue<string>();
            int seed = 12;
            try
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = cap > 0 ? cap : -1;
                var screen = NewClimb(tier, seed);
                yield return new WaitForSecondsRealtime(.6f);
                ProfilerDriver.profileEditor = false;
                ProfilerDriver.ClearAllFrames();
                ProfilerDriver.enabled = true;
                yield return wait;
                yield return wait;
                int done = ProfilerDriver.lastFrameIndex, dumps = 0, kind = 0;
                float next = 0, nextCast = castEvery, start = Time.realtimeSinceStartup;
                object[] args = { screen, screen.Run, next };
                report.AppendLine($"screen {Screen.width}x{Screen.height} cap {cap} tier {tier} worn {string.Join(",", screen.Run.Worn)} " +
                                  $"view {screen.ViewIndex} paper {MaskClimbScreen.PaperLook} warm {MaskClimbScreen.WarmUp} slow over {slowMs} ms");
                int bakes0 = UiSmooth.Bakes;
                while (Time.realtimeSinceStartup - start < seconds)
                {
                    yield return wait;
                    if (GameRoot.I.Screen != screen)
                    {
                        if (!(GameRoot.I.Screen is MaskClimbScreen s2)) break;
                        screen = s2;
                    }
                    var c = screen.Run;
                    if (c.State == MaskClimb.Phase.Lost || c.State == MaskClimb.Phase.Won)
                    {
                        notes.Enqueue($"t{Time.realtimeSinceStartup - start:0.00} climb ended {c.State}, new climb");
                        screen = NewClimb(tier, ++seed);
                        next = 0;
                        // A new screen's opening frames are not the fight: skip them.
                        yield return new WaitForSecondsRealtime(1f);
                        done = ProfilerDriver.lastFrameIndex - 1;
                        continue;
                    }
                    if (c.State == MaskClimb.Phase.Choosing)
                    {
                        if (screen.Cards)
                        {
                            notes.Enqueue($"t{Time.realtimeSinceStartup - start:0.00} card taken, floor {c.Floor + 1}");
                            screen.Choose(c.Worn[0]);
                            next = 0;
                        }
                    }
                    else
                    {
                        args[0] = screen; args[1] = c; args[2] = next;
                        int before = c.Shots.Count;
                        try { bot.Invoke(null, args); } catch (Exception e) { report.AppendLine("bot: " + e.InnerException?.Message); }
                        next = (float)args[2];
                        string note = null;
                        if (c.Shots.Count > before) note = "bot cast size " + c.Shots[c.Shots.Count - 1].Size + " kind " + c.Shots[c.Shots.Count - 1].Kind;
                        if (castEvery > 0 && Time.realtimeSinceStartup - start > nextCast && c.Attacker?.Visible == true && c.State == MaskClimb.Phase.Fighting)
                        {
                            nextCast += castEvery;
                            int k = c.Worn[kind % 3];
                            c.Shots.Add(new MaskClimb.Shot { X = MaskClimb.HandX, From = MaskClimb.HandX, Kind = k, Effects = 1 << k, Power = 60,
                                Left = 5, Size = 3, Speed = k == MaskClimb.Bow ? 1790 : 1390 });
                            cast?.Invoke(screen, new object[] { k, 3 });
                            note = "FORCED triple kind " + k;
                            kind++;
                        }
                        notes.Enqueue($"t{Time.realtimeSinceStartup - start:0.00} shots {c.Shots.Count} f{c.Floor}w{c.Wave} pack {c.Pack.Count}" + (note != null ? " " + note : ""));
                    }
                    while (notes.Count > 6) notes.Dequeue();
                    int last = ProfilerDriver.lastFrameIndex - 1;
                    for (int f = Math.Max(done + 1, ProfilerDriver.firstFrameIndex); f <= last; f++)
                    {
                        bool slow = false;
                        using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                                   HierarchyFrameDataView.columnSelfTime, false))
                        {
                            if (!v.valid) continue;
                            all.Add(v.frameTimeMs);
                            if (v.frameTimeMs < slowMs) continue;
                            slow = true;
                            slowFrames++;
                            string top = Top(v, 14, mainCost);
                            if (dumps < 60)
                            {
                                report.AppendLine($"--- frame {f} {v.frameTimeMs:0.0} ms | {string.Join(" | ", notes)}");
                                report.AppendLine("  main: " + top);
                            }
                        }
                        if (!slow) continue;
                        for (int th = 1; th < 40; th++)
                            using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, th, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                                       HierarchyFrameDataView.columnSelfTime, false))
                            {
                                if (!v.valid) break;
                                if (v.threadName != "Render Thread") continue;
                                string top = Top(v, 8, renderCost);
                                if (dumps < 60) report.AppendLine("  render: " + top);
                                break;
                            }
                        dumps++;
                    }
                    done = Math.Max(done, last);
                }
                all.Sort();
                if (all.Count > 0)
                {
                    var head = new StringBuilder();
                    head.AppendLine($"frames {all.Count} mean {all.Average():0.00} median {all[all.Count / 2]:0.00} p95 {all[(int)(all.Count * .95f)]:0.00} " +
                                    $"p99 {all[(int)(all.Count * .99f)]:0.00} worst {all[all.Count - 1]:0.0}");
                    head.AppendLine($"over 10 ms: {all.Count(x => x >= 10)}  over 13 ms: {all.Count(x => x >= 13)}  over 16 ms: {all.Count(x => x >= 16)}  " +
                                    $"over 25 ms: {all.Count(x => x >= 25)}  over 33 ms: {all.Count(x => x >= 33)}");
                    head.AppendLine($"main thread, summed over the {slowFrames} slow frames: " +
                                    string.Join(", ", mainCost.OrderByDescending(p => p.Value).Take(12).Select(p => $"{p.Key} {p.Value:0.0}")));
                    head.AppendLine("render thread, same frames: " +
                                    string.Join(", ", renderCost.OrderByDescending(p => p.Value).Take(8).Select(p => $"{p.Key} {p.Value:0.0}")));
                    report.Insert(0, head.ToString());
                }
                report.AppendLine($"UI pictures baked during the run: {UiSmooth.Bakes - bakes0}");
                Status = "Done";
            }
            finally
            {
                active = false;
                ProfilerDriver.enabled = oldProfiler;
                ProfilerDriver.profileEditor = oldEditor;
                Application.targetFrameRate = oldTarget;
                QualitySettings.vSyncCount = oldSync;
                File.WriteAllText(file, report.ToString());
                if (Status != "Done") Status = "Stopped early";
            }
        }

        static string Top(HierarchyFrameDataView v, int n, Dictionary<string, float> sum)
        {
            var self = new Dictionary<string, float>();
            var gc = new Dictionary<string, float>();
            var kids = new List<int>();
            var stack = new Stack<int>();
            stack.Push(v.GetRootItemID());
            while (stack.Count > 0)
            {
                int id = stack.Pop();
                string name = v.GetItemName(id);
                float ms = v.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnSelfTime);
                float bytes = v.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnGcMemory);
                self[name] = (self.TryGetValue(name, out var a) ? a : 0) + ms;
                kids.Clear();
                v.GetItemChildren(id, kids);
                // GC of a parent includes its children: keep only what the leaves took.
                if (kids.Count == 0 && bytes > 0) gc[name] = (gc.TryGetValue(name, out var b) ? b : 0) + bytes;
                foreach (int k in kids) stack.Push(k);
            }
            foreach (var p in self)
                if (p.Value > .05f && !p.Key.Contains("WaitFor") && p.Key != "Idle" && !p.Key.StartsWith("Gfx.WaitFor"))
                    sum[p.Key] = (sum.TryGetValue(p.Key, out var s) ? s : 0) + p.Value;
            var top = self.OrderByDescending(p => p.Value).Take(n).Select(p => $"{p.Key} {p.Value:0.00}");
            float total = gc.Values.Sum();
            return string.Join(", ", top) + (total > 0 ? $" || GC {total / 1024:0} KB" : "");
        }
    }
}
