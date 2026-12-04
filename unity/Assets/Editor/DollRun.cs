using System.Collections.Generic;
using System.IO;
using Drakepg.Rules;
using UnityEditor;
using UnityEngine;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// The paper hero's run for the rooms (week plan job 3). DollTest.Bake's own stance (his upright standing pose under
    /// the clips' motion, feet grounded) suits standing and fighting, but it grounds the run's flying stride too: in the
    /// air the hips drop until a foot touches, and he sits down in a split mid-stride. The clips' own stance keeps the
    /// sample run as drawn (a lifted stride, feet off the ground in the air). So: bake once more with stance "clip" into
    /// a scratch file, and put only its run (hips and check pins scaled to the moves file's size) into
    /// Resources/DollMotion/doll.json (git-ignored, on the designer's PC). DollTest.Bake runs it at the end of every bake of that file.
    /// </summary>
    public static class DollRun
    {
        public static string Swap(string kitRoot = null)
        {
            if (EditorApplication.isPlaying) return "edit mode only";
            var main = Path.GetFullPath(DollTest.MotionFile);
            if (!File.Exists(main)) return "no moves file (DollTest.Bake first)";
            // default: the kit the moves file was baked from (its source starts with the kit folder)
            if (string.IsNullOrEmpty(kitRoot))
                kitRoot = JsonUtility.FromJson<DollMotionFile>(File.ReadAllText(main)).source?.Split(';')[0].Trim();
            if (string.IsNullOrEmpty(kitRoot) || !Directory.Exists(kitRoot)) return "no kit folder: " + kitRoot;
            var scratch = Path.Combine(Path.GetTempPath(), "drakepg_doll_clip_stance.json");
            var baked = DollTest.Bake(kitRoot, scratch, 30, "witch", DollTest.DefaultRaiseFix, "clip");
            if (!File.Exists(scratch) || !baked.StartsWith("baked")) return "the clip-stance bake failed: " + baked;
            var file = JsonUtility.FromJson<DollMotionFile>(File.ReadAllText(main));
            var clip = JsonUtility.FromJson<DollMotionFile>(File.ReadAllText(scratch));
            File.Delete(scratch);
            var run = System.Array.Find(clip.moves, m => m.name == "run");
            if (run == null) return "the clip-stance bake has no run";
            if (string.Join(",", clip.pieces) != string.Join(",", file.pieces)) return "the two bakes' pieces differ";
            // the same pieces, drawn file.scale / clip.scale times bigger
            var k = file.scale / clip.scale;
            var stride = DollRig.FrameHead + file.pieces.Length;
            for (int f = 0; f < run.frames.Length; f += stride) { run.frames[f] *= k; run.frames[f + 1] *= k; }
            var moves = new List<DollMove>(file.moves);
            moves.RemoveAll(m => m.name == "run");
            moves.Add(run);
            file.moves = moves.ToArray();
            var checks = new List<DollCheck>(file.checks ?? new DollCheck[0]);
            checks.RemoveAll(c => c.move == "run");
            foreach (var c in clip.checks)
            {
                if (c.move != "run") continue;
                for (int i = 0; i < c.p.Length; i++) c.p[i] *= k;
                checks.Add(c);
            }
            file.checks = checks.ToArray();
            if (file.source == null || !file.source.Contains("DollRun.Swap")) file.source += "; run: the clips' own stance (DollRun.Swap)";
            File.WriteAllText(main, JsonUtility.ToJson(file));
            AssetDatabase.ImportAsset(DollTest.MotionFile, ImportAssetOptions.ForceUpdate);
            // the run's stride as the game measures it, and whether it stays inside the picture
            if (!Db.Loaded || Db.Data.Doll == null) Db.Load(File.ReadAllText("Assets/Resources/Data/game.json"));
            var rig = DollRig.Make(Db.Data.Doll, file, out var why);
            if (rig == null) return "swapped, but the game can't read it: " + why;
            var s = DollStride.Make(rig);
            return $"swapped the run in {DollTest.MotionFile} (x{k:0.0000}); " + (s == null ? "no stride found"
                : $"stride {s.Cycle:0} texels a loop, {s.NaturalSpeed:0} texels/s at its own pace, starts at {s.StartT:0.000} s; ") + Fits(rig);
        }

        /// <summary>How far the run reaches past its picture's edges (texels; the pieces' drawn boxes).</summary>
        static string Fits(DollRig rig)
        {
            var m = rig.Motion;
            var run = rig.Move("run");
            var pose = new DollPose(rig);
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            var n = run.frames.Length / (DollRig.FrameHead + rig.Baked);
            for (int f = 0; f < n; f++)
            {
                pose.Solve(run, f * run.length / n, null, 0, 0, 0);
                for (int i = 0; i < rig.N; i++)
                {
                    var pin = rig.Pin[i];
                    var size = rig.Size[i];
                    foreach (var c in new[] { Vector2.zero, new Vector2(size.x, 0), new Vector2(0, size.y), size })
                    {
                        var q = pose.P[i] + DollPose.Rot(new Vector2(c.x - pin.x, -(c.y - pin.y)) * m.scale, pose.A[i]) + new Vector2(m.targetX, m.targetY);
                        x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); y0 = Mathf.Min(y0, q.y); y1 = Mathf.Max(y1, q.y);
                    }
                }
            }
            return $"pieces' boxes over the run: x {x0:0}..{x1:0}, y {y0:0}..{y1:0} in a {m.w}x{m.h} picture (boxes include clear margins)";
        }
    }
}
