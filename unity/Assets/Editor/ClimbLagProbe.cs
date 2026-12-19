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
    // Where a slow frame of the climb goes. In Play: ClimbLagProbe.Run(seconds, file). The drive's bot plays, a triple of
    // each mask is cast in turn every few seconds, Unity's profiler records, and every slow frame is written out with
    // its biggest costs (own time, by name) on the main and the render thread.
    public static class ClimbLagProbe
    {
        public static string Status = "Idle";
        static bool active;

        public static string Run(float seconds, string file, float slowMs = 10, int cap = 0, float castEvery = 3)
        {
            if (active || GameRoot.I == null) return "Need Play and no probe running.";
            GameRoot.I.StartCoroutine(Loop(seconds, file, slowMs, cap, castEvery));
            return "Started";
        }

        static IEnumerator Loop(float seconds, string file, float slowMs, int cap, float castEvery)
        {
            active = true;
            int oldTarget = Application.targetFrameRate, oldSync = QualitySettings.vSyncCount;
            bool oldProfiler = ProfilerDriver.enabled, oldEditor = ProfilerDriver.profileEditor;
            var report = new StringBuilder();
            var all = new List<float>();
            var wait = new WaitForEndOfFrame();
            var bot = typeof(MaskClimbDrive).GetMethod("Bot", BindingFlags.NonPublic | BindingFlags.Static);
            var cast = typeof(MaskClimbScreen).GetMethod("Cast", BindingFlags.NonPublic | BindingFlags.Instance);
            var notes = new Queue<string>();
            try
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = cap > 0 ? cap : -1;
                var screen = new MaskClimbScreen(new MaskClimb(12));
                GameRoot.I.Go(screen, 0);
                yield return new WaitForSecondsRealtime(.6f);
                ProfilerDriver.profileEditor = false;
                ProfilerDriver.ClearAllFrames();
                ProfilerDriver.enabled = true;
                yield return wait;
                yield return wait;
                int done = ProfilerDriver.lastFrameIndex, dumps = 0, kind = 0;
                float next = 0, nextCast = castEvery, start = Time.realtimeSinceStartup;
                object[] args = { screen, screen.Run, next };
                report.AppendLine($"screen {Screen.width}x{Screen.height} cap {cap} slow over {slowMs} ms");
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
                        screen = new MaskClimbScreen(new MaskClimb(12));
                        GameRoot.I.Go(screen, 0);
                        next = 0;
                        continue;
                    }
                    args[0] = screen; args[1] = c; args[2] = next;
                    int before = c.Shots.Count;
                    try { bot.Invoke(null, args); } catch (Exception e) { report.AppendLine("bot: " + e.InnerException?.Message); }
                    next = (float)args[2];
                    string note = null;
                    if (c.Shots.Count > before) note = "bot cast size " + c.Shots[c.Shots.Count - 1].Size + " kind " + c.Shots[c.Shots.Count - 1].Kind;
                    if (castEvery > 0 && Time.realtimeSinceStartup - start > nextCast && c.Attacker?.Visible == true)
                    {
                        nextCast += castEvery;
                        c.Shots.Add(new MaskClimb.Shot { X = MaskClimb.HandX, From = MaskClimb.HandX, Kind = kind, Effects = 1 << kind, Power = 60,
                            Left = 5, Size = 3, Speed = kind == MaskClimb.Bow ? 1790 : 1390 });
                        cast?.Invoke(screen, new object[] { kind, 3 });
                        note = "FORCED triple kind " + kind;
                        kind = (kind + 1) % 3;
                    }
                    notes.Enqueue($"t{Time.realtimeSinceStartup - start:0.00} shots {c.Shots.Count} f{c.Floor}w{c.Wave} pack {c.Pack.Count}" + (note != null ? " " + note : ""));
                    while (notes.Count > 6) notes.Dequeue();
                    int last = ProfilerDriver.lastFrameIndex - 1;
                    for (int f = Math.Max(done + 1, ProfilerDriver.firstFrameIndex); f <= last; f++)
                    {
                        using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                                   HierarchyFrameDataView.columnSelfTime, false))
                        {
                            if (!v.valid) continue;
                            all.Add(v.frameTimeMs);
                            if (v.frameTimeMs < slowMs || dumps >= 60) continue;
                            dumps++;
                            report.AppendLine($"--- frame {f} {v.frameTimeMs:0.0} ms | {string.Join(" | ", notes)}");
                            report.AppendLine("  main: " + Top(v, 14));
                        }
                        for (int th = 1; th < 40; th++)
                            using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, th, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                                       HierarchyFrameDataView.columnSelfTime, false))
                            {
                                if (!v.valid) break;
                                if (v.threadName != "Render Thread") continue;
                                report.AppendLine("  render: " + Top(v, 8));
                                break;
                            }
                    }
                    done = Math.Max(done, last);
                }
                all.Sort();
                if (all.Count > 0)
                    report.Insert(0, $"frames {all.Count} mean {all.Average():0.00} median {all[all.Count / 2]:0.00} p95 {all[(int)(all.Count * .95f)]:0.00} " +
                                     $"p99 {all[(int)(all.Count * .99f)]:0.00} worst {all[all.Count - 1]:0.0} over {slowMs}: {all.Count(x => x >= slowMs)} " +
                                     $"over 33: {all.Count(x => x >= 33)}\n");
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

        static string Top(HierarchyFrameDataView v, int n)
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
            var top = self.OrderByDescending(p => p.Value).Take(n).Select(p => $"{p.Key} {p.Value:0.00}");
            float total = gc.Values.Sum();
            return string.Join(", ", top) + (total > 0 ? $" || GC {total / 1024:0} KB" : "");
        }
    }
}
