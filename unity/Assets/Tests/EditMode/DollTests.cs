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
    /// angles turning the short way, the cross-fade, the head drawn over the sword arm only while it crosses his face,
    /// and today's hero when it can't fight as the paper hero. The baked file (Resources/DollMotion/doll.json) is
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
                pose.HeadOver = false;
                pose.Solve(rig.Move(c.move), c.t, null, 0, 0, c.armT);
                for (int i = 0; i < rig.N; i++)
                {
                    var tool = new Vector2(c.p[2 * i], c.p[2 * i + 1]);
                    Assert.Less((pose.P[i] - tool).magnitude, 1f, $"{c.move} at {c.t:0.000} s: {rig.Names[i]}'s pin");
                    Assert.Less(Mathf.Abs(Mathf.DeltaAngle(pose.A[i], c.a[i])), 0.5f, $"{c.move} at {c.t:0.000} s: {rig.Names[i]}'s angle");
                }
                Assert.AreEqual(c.raised, pose.HeadOver, $"{c.move} at {c.t:0.000} s: the head over the sword arm");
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

        /// <summary>A rig whose made-up moves are the straight sword arm raised `r` degrees from hanging along the chest
        /// (chest and head as drawn, the forearm and hand going on in the upper arm's line), one move per raise.</summary>
        static (DollRig rig, DollMove[] moves) Raises(params float[] raises)
        {
            int upper = Index("arm_near_upper"), lower = Index("arm_near_lower"), hand = Index("hand_near"), chest = Index("chest");
            var probe = Rig(Made("probe", 1, (i, k) => 0));
            float Along(float r, int i) => r + probe.Rest[chest] + 180 - probe.Rest[i];
            var moves = raises.Select(r => Made("r" + r, 1, (i, k) => i == upper || i == lower || i == hand ? Along(r, i) : 0)).ToArray();
            return (Rig(moves), moves);
        }

        [Test]
        public void TheHeadGoesOverTheSwordArmOnlyWhereItCrossesTheFace()
        {
            var (rig, moves) = Raises(0, 150, 185, 210);
            var pose = new DollPose(rig);
            bool Fresh(int k)
            {
                pose.HeadOver = false;
                pose.Solve(moves[k], 0, null, 0, 0, 0);
                return pose.HeadOver;
            }
            Assert.IsFalse(Fresh(0), "hanging: the arm in front, nowhere near the face");
            Assert.IsTrue(Fresh(1), "raised forward across the face: the head over the arm");
            Assert.IsFalse(Fresh(2), "raised to the bake's aim, over the back of the head: the arm in front");
            Assert.IsFalse(Fresh(3), "turned back behind the head: the arm in front");
        }

        [Test]
        public void TheHeadStaysOverTheArmUntilItIsClearOfTheFace()
        {
            // the raise where the head goes over, sweeping the arm back (from on) and forward (from off)
            var raises = Enumerable.Range(0, 81).Select(k => 150f + k).ToArray();
            var (rig, moves) = Raises(raises);
            var pose = new DollPose(rig);
            pose.HeadOver = true;
            float off = -1;
            for (int k = 0; k < moves.Length && off < 0; k++)
            {
                pose.Solve(moves[k], 0, null, 0, 0, 0);
                if (!pose.HeadOver) off = raises[k];
            }
            pose.HeadOver = false;
            float on = -1;
            for (int k = moves.Length - 1; k >= 0 && on < 0; k--)
            {
                pose.Solve(moves[k], 0, null, 0, 0, 0);
                if (pose.HeadOver) on = raises[k];
            }
            Assert.Greater(off, 0, "the arm clears the face going back");
            Assert.Greater(on, 0, "the arm reaches the face coming forward");
            Assert.Greater(off, on, "going back it lets go farther out than it takes hold coming forward (no flicker at the edge)");
            Assert.Less(off, 185, "clear of the face at the bake's aim");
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
