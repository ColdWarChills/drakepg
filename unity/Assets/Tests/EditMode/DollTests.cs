using System;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The paper hero's pose (Game/World/DollPose.cs, DollHero.cs): the baked moves solved as the test tool posed them,
    /// angles turning the short way, the cross-fade, the head drawn over the raised sword arm (on above 110, off below
    /// 90), and today's hero when it can't fight as the paper hero. The baked file (Resources/DollMotion/doll.json) is
    /// made on the designer's PC only (DollTest.Bake); without it the check against the tool is skipped.
    /// </summary>
    public class DollTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        static int N => Db.Data.Doll.Pieces.Count;
        static int Index(string piece) => Db.Data.Doll.Pieces.FindIndex(p => p.Name == piece);

        /// <summary>A move of made-up frames: every piece at `angle(piece, frame)`, the hips at (frame, 0).</summary>
        static DollMove Made(string name, int frames, Func<int, int, float> angle, bool loop = false)
        {
            var stride = DollRig.FrameHead + N;
            var f = new float[frames * stride];
            for (int k = 0; k < frames; k++)
            {
                f[k * stride] = k;
                for (int i = 0; i < N; i++) f[k * stride + DollRig.FrameHead + i] = angle(i, k);
            }
            return new DollMove { name = name, loop = loop, length = frames / 30f, frames = f };
        }

        /// <summary>A rig on made-up moves (plus still ones for the moves a battle needs), in the data's piece order, the far arm still.</summary>
        static DollRig Rig(params DollMove[] moves)
        {
            var all = moves.Concat(DollRig.Needed.Where(n => moves.All(mv => mv.name != n)).Select(n => Made(n, 1, (i, k) => 0))).ToArray();
            var m = new DollMotionFile
            {
                version = DollRig.Version, fps = 30, scale = 1, w = 64, h = 64,
                pieces = Db.Data.Doll.Pieces.Select(p => p.Name).ToArray(), moves = all,
                arm = new DollTrack { length = 1 / 30f, frames = new float[DollRig.FarNames.Length] },
            };
            var rig = DollRig.Make(Db.Data.Doll, m, out var why);
            Assert.IsNotNull(rig, why);
            return rig;
        }

        [Test]
        public void BakedMovesSolveAsTheToolPosedThem()
        {
            var path = Path.Combine(Application.dataPath, "Resources/DollMotion/doll.json");
            if (!File.Exists(path)) Assert.Ignore("no baked moves here (DollTest.Bake on the designer's PC)");
            var file = JsonUtility.FromJson<DollMotionFile>(File.ReadAllText(path));
            var rig = DollRig.Make(Db.Data.Doll, file, out var why);
            Assert.IsNotNull(rig, why);
            Assert.IsNotNull(file.checks);
            foreach (var move in new[] { "idle", "attack", "cast", "hit", "die" })
                Assert.AreEqual(5, file.checks.Count(c => c.move == move), "five check frames of " + move);
            var pose = new DollPose(rig);
            foreach (var c in file.checks)
            {
                pose.Raised = false;
                pose.Solve(rig.Move(c.move), c.t, null, 0, 0, c.armT);
                for (int i = 0; i < rig.N; i++)
                {
                    var tool = new Vector2(c.p[2 * i], c.p[2 * i + 1]);
                    Assert.Less((pose.P[i] - tool).magnitude, 1f, $"{c.move} at {c.t:0.000} s: {rig.Names[i]}'s pin");
                    Assert.Less(Mathf.Abs(Mathf.DeltaAngle(pose.A[i], c.a[i])), 0.5f, $"{c.move} at {c.t:0.000} s: {rig.Names[i]}'s angle");
                }
                Assert.AreEqual(c.raised, pose.Raised, $"{c.move} at {c.t:0.000} s: the head over the sword arm");
            }
        }

        [Test]
        public void AnglesTurnTheShortWayRound()
        {
            var head = Index("head");
            // within a move: 170 then -170 is 20 degrees through 180, not 340 back through 0
            var across = Made("across", 2, (i, k) => i == head ? (k == 0 ? 170 : -170) : 0);
            var a = Made("a", 1, (i, k) => i == head ? 170 : 0);
            var b = Made("b", 1, (i, k) => i == head ? -170 : 0);
            var rig = Rig(across, a, b);
            var pose = new DollPose(rig);
            pose.Solve(across, 0.5f / 30f, null, 0, 0, 0);
            Assert.AreEqual(0, Mathf.DeltaAngle(pose.A[head], 180), 0.01f, "between two frames");
            // and between two moves
            pose.Solve(a, 0, b, 0, 0.5f, 0);
            Assert.AreEqual(0, Mathf.DeltaAngle(pose.A[head], 180), 0.01f, "cross-fading two moves");
        }

        [Test]
        public void TheCrossFadeGoesFromOneMoveToTheOther()
        {
            var chest = Index("chest");
            var a = Made("a", 1, (i, k) => i == chest ? 10 : 0);
            var b = Made("b", 2, (i, k) => i == chest ? 40 : 0);
            var rig = Rig(a, b);
            var pose = new DollPose(rig);
            pose.Solve(a, 0, b, 1 / 30f, 0, 0);
            Assert.AreEqual(10, pose.A[chest], 0.001f, "nothing of b yet");
            pose.Solve(a, 0, b, 1 / 30f, 0.25f, 0);
            Assert.AreEqual(17.5f, pose.A[chest], 0.001f, "a quarter of the way");
            Assert.AreEqual(0.25f, pose.P[rig.Hips].x, 0.001f, "the hips a quarter of the way to b's second frame");
            pose.Solve(a, 0, b, 1 / 30f, 1, 0);
            Assert.AreEqual(40, pose.A[chest], 0.001f, "all b");
        }

        [Test]
        public void TheHeadGoesOverTheSwordArmAbove110AndBackBelow90()
        {
            var near = Index("arm_near_upper");
            var chest = Index("chest");
            DollRig rig = null;
            // the near upper arm's angle that raises it `r` degrees from hanging along the chest (chest at 0)
            Func<float, float> at = r => r + rig.Rest[chest] + 180 - rig.Rest[near];
            DollMove Raise(float r) => Made("r" + r, 1, (i, k) => i == near ? at(r) : 0);
            rig = Rig(Made("probe", 1, (i, k) => 0));
            var steps = new (float raise, bool raised)[] { (100, false), (115, true), (100, true), (95, true), (85, false), (100, false), (170, true), (30, false) };
            var moves = steps.Select(s => Raise(s.raise)).ToArray();
            rig = Rig(moves);
            var pose = new DollPose(rig);
            for (int k = 0; k < steps.Length; k++)
            {
                pose.Solve(moves[k], 0, null, 0, 0, 0);
                Assert.AreEqual(steps[k].raise, pose.NearRaise(), 0.01f, "the raise measured");
                Assert.AreEqual(steps[k].raised, pose.Raised, $"step {k}: raised to {steps[k].raise}");
            }
        }

        [Test]
        public void WithoutTheMovesOrTheSwitchItIsTodaysHero()
        {
            Assert.IsNull(DollRig.Make(Db.Data.Doll, null, out var why), "no moves file");
            StringAssert.Contains("moves", why);
            // a file without a move the battle plays (an old bake): no rig, so today's hero
            var only = new DollMotionFile
            {
                version = DollRig.Version, fps = 30, scale = 1, w = 64, h = 64,
                pieces = Db.Data.Doll.Pieces.Select(p => p.Name).ToArray(), moves = new[] { Made("idle", 1, (i, k) => 0) },
                arm = new DollTrack { length = 1 / 30f, frames = new float[DollRig.FarNames.Length] },
            };
            Assert.IsNull(DollRig.Make(Db.Data.Doll, only, out why), "only an idle move");
            StringAssert.Contains("attack", why);
            var was = Saves.PaperHero;
            try
            {
                Saves.PaperHero = false;
                Assert.IsFalse(DollHero.For(Player.CreateNew("Hero", "warrior")), "switch off");
                Saves.PaperHero = true;
                var other = Db.Data.Classes.First(c => c.Id != "warrior").Id;
                Assert.IsFalse(DollHero.For(Player.CreateNew("Hero", other)), "not a warrior");
                Assert.IsNotNull(DollHero.Why(Player.CreateNew("Hero", other)));
            }
            finally { Saves.PaperHero = was; }
        }
    }
}
