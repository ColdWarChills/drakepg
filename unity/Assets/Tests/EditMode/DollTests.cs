using System;
using System.Collections.Generic;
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
                version = DollRig.Version, fps = 30, scale = 1, w = 64, h = 64, ppu = 200,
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
                // every class alike (the doll holds the hero's own weapon): only the moves file or the art can say no
                var warrior = DollHero.Why(Player.CreateNew("Hero", "warrior"));
                foreach (var c in Db.Data.Classes)
                    Assert.AreEqual(warrior, DollHero.Why(Player.CreateNew("Hero", c.Id)), c.Id);
            }
            finally { Saves.PaperHero = was; }
        }

        [Test]
        public void TheRoomPlaysTheRunWhileHeWalksAndStandsStill()
        {
            Assert.AreEqual("idle", DollHero.RoomMove(false, true), "standing");
            Assert.AreEqual("run", DollHero.RoomMove(true, true), "walking");
            Assert.AreEqual("idle", DollHero.RoomMove(true, false), "walking, but no run baked (an old file): he stands");
            Assert.AreEqual(0, DollHero.Pace(300, 0), "no size, no pace");
            Assert.AreEqual(1500, DollHero.Pace(300, 0.2f), 0.01f, "300 px a second at 0.2 px a texel");
        }

        [Test]
        public void WithTheSwitchOffTheRoomsShowTodaysHero()
        {
            var was = Saves.PaperHero;
            try
            {
                Saves.PaperHero = false;
                var doll = DollHero.For(Player.CreateNew("Hero", "warrior"));
                Assert.AreEqual(DollHero.RoomLook.Still, DollHero.RoomHero(doll, true), "its one still picture, as before, when its art is there");
                Assert.AreEqual(DollHero.RoomLook.Today, DollHero.RoomHero(doll, false), "else today's hero");
                Assert.AreEqual(DollHero.RoomLook.Doll, DollHero.RoomHero(true, true), "on: the paper hero");
            }
            finally { Saves.PaperHero = was; }
        }

        /// <summary>
        /// A made-up run: frames 0-5 both feet on the ground sliding back unevenly (10, 20, 30, 10, 10 texels), frames
        /// 6-9 in the air (100 texels up) coming forward again.
        /// </summary>
        static DollMove MadeRun()
        {
            float[] x = { 0, -10, -30, -60, -70, -80, -60, -40, -20, -5 };
            var run = Made("run", x.Length, (i, k) => 0, loop: true);
            var stride = DollRig.FrameHead + N;
            for (int k = 0; k < x.Length; k++)
            {
                run.frames[k * stride] = x[k];
                run.frames[k * stride + 1] = k >= 6 ? 100 : 0;
            }
            return run;
        }

        [Test]
        public void TheRunIsPlayedByTheGroundHeCovers()
        {
            var run = MadeRun();
            var rig = Rig(run);
            var s = DollStride.Make(rig);
            Assert.IsNotNull(s);
            Assert.AreEqual(0b11, s.OnGround[0], "both feet down at the start");
            Assert.AreEqual(0, s.OnGround[7], "in the air");
            // the planted stretch covers its own 80 texels; the five stretches in the air go on at the mean step (16)
            Assert.AreEqual(160, s.Cycle, 0.01f);
            Assert.AreEqual(160 / run.length, s.NaturalSpeed, 0.01f);
            var pose = new DollPose(rig);
            var foot = rig.IndexOf("foot_near");
            pose.Solve(run, 0, null, 0, 0, 0);
            var planted = pose.P[foot].x;
            // walking 1 texel at a time over the planted stretch: the foot's place on the ground (its x plus the ground
            // covered) stays put, though the run's frames slide back unevenly
            for (float d = 0; d <= 80; d += 1)
            {
                pose.Solve(run, s.TimeAt(d), null, 0, 0, 0);
                Assert.AreEqual(planted, pose.P[foot].x + d, 0.01f, $"after {d} texels");
            }
            Assert.AreEqual(5 * run.length / 10, s.TimeAt(80), 0.0001f, "the planted stretch ends at frame 5");
            Assert.AreEqual(80, s.DistAt(s.TimeAt(80)), 0.01f, "DistAt undoes TimeAt");
            Assert.AreEqual(0, s.TimeAt(s.Cycle), 0.0001f, "a whole loop");
        }

        [Test]
        public void ThePlantedFootKeepsItsPlaceOnScreenAtAnyWalkingSpeed()
        {
            var run = MadeRun();
            var rig = Rig(run);
            var s = DollStride.Make(rig);
            var pose = new DollPose(rig);
            var foot = rig.IndexOf("foot_near");
            const float pxPerTexel = 0.2f, dt = 1 / 120f;
            var frames = new List<int>();
            foreach (var speed in new[] { 150f, 300f, 600f })
            {
                // the room: he moves `speed` px a second, the run goes on by the ground that covers under his feet
                float x = 0, walked = 0, first = float.NaN;
                int f = 0;
                for (; walked + DollHero.Pace(speed, pxPerTexel) * dt <= 80; f++)
                {
                    pose.Solve(run, s.TimeAt(walked), null, 0, 0, 0);
                    var onScreen = x + pose.P[foot].x * pxPerTexel;
                    if (float.IsNaN(first)) first = onScreen;
                    Assert.AreEqual(first, onScreen, 0.01f, $"{speed} px/s, frame {f}");
                    x += speed * dt;
                    walked += DollHero.Pace(speed, pxPerTexel) * dt;
                }
                frames.Add(f);
            }
            // twice as fast, the step is over in half the time
            Assert.AreEqual(frames[0], 2 * frames[1], 2, "150 against 300 px/s");
            Assert.AreEqual(frames[1], 2 * frames[2], 2, "300 against 600 px/s");
        }

        [Test]
        public void TheBakedRunsPlantedFeetSlideAtMostTwoPixels()
        {
            var path = Path.Combine(Application.dataPath, "Resources/DollMotion/doll.json");
            if (!File.Exists(path)) Assert.Ignore("no baked moves here (DollTest.Bake on the designer's PC)");
            var rig = DollRig.Make(Db.Data.Doll, JsonUtility.FromJson<DollMotionFile>(File.ReadAllText(path)), out var why);
            Assert.IsNotNull(rig, why);
            if (!rig.Has("run")) Assert.Ignore("no run in the baked moves (an older bake: he stands in rooms)");
            var s = DollStride.Make(rig);
            Assert.IsNotNull(s, "the run's feet touch the ground");
            var pose = new DollPose(rig);
            // the largest the hero is drawn: 0.25 design px a texel (rooms draw him at 0.85 of that or less)
            const float pxPerTexel = 0.25f;
            for (int k = 0; k < 2; k++)
            {
                var foot = rig.IndexOf(DollStride.FootNames[k]);
                for (int f = 0; f < s.Frames; f++)
                {
                    // each planted stretch from where it starts
                    int prev = (f + s.Frames - 1) % s.Frames;
                    if ((s.OnGround[f] & (1 << k)) == 0 || (s.OnGround[prev] & (1 << k)) != 0) continue;
                    int end = f;
                    while ((s.OnGround[(end + 1) % s.Frames] & (1 << k)) != 0 && end - f < s.Frames) end++;
                    float d0 = s.DistAt(f * s.Run.length / s.Frames), d1 = d0 + (s.DistAt(end * s.Run.length / s.Frames) - d0 + s.Cycle) % s.Cycle;
                    float lo = float.MaxValue, hi = float.MinValue;
                    for (var d = d0; d <= d1; d += 0.5f)
                    {
                        pose.Solve(s.Run, s.TimeAt(d), null, 0, 0, 0);
                        var ground = pose.P[foot].x + (d - d0);
                        lo = Mathf.Min(lo, ground);
                        hi = Mathf.Max(hi, ground);
                    }
                    Assert.LessOrEqual((hi - lo) * pxPerTexel, 2, $"{DollStride.FootNames[k]} planted from frame {f} to {end}");
                }
            }
        }

        [Test]
        public void EveryArmorPieceDressesPiecesThatAreDrawn()
        {
            var doll = Db.Data.Doll;
            var armor = Db.Data.Items.Where(i => i.IsArmor).ToList();
            Assert.Greater(armor.Count, 40);
            foreach (var a in armor)
            {
                if (a.Kit != null) CollectionAssert.Contains(doll.Kits, a.Kit, a.Id + ": a kit the doll has");
                var kit = DollGear.KitOf(a, doll);
                var pieces = DollGear.PiecesOf(a, doll);
                Assert.IsNotEmpty(pieces, a.Id + " (" + (a.Slot ?? "body") + ") dresses no piece");
                foreach (var piece in pieces)
                    Assert.IsTrue(Art.Has(DollHero.PieceKey(kit, piece)), $"{a.Id}: no drawing {DollHero.PieceKey(kit, piece)}");
            }
            // an empty slot: kit a
            Assert.AreEqual(DollGear.BaseKit, DollGear.KitOf(null, doll));
            foreach (var p in doll.Pieces) Assert.IsTrue(Art.Has(DollHero.PieceKey(DollGear.BaseKit, p.Name)), p.Name);
        }

        [Test]
        public void EveryWeaponKindHasItsPlaceInTheFist()
        {
            var rig = Rig();
            var doll = Db.Data.Doll;
            var sword = Index("sword");
            Assert.AreEqual(sword, rig.Weapon, "the sword is the weapon piece");
            foreach (var w in Db.Data.Items.Where(i => i.IsWeapon))
            {
                Assert.IsTrue(doll.Held.ContainsKey(Db.WeaponKind(w)), w.Id + ": its kind " + Db.WeaponKind(w));
                Assert.IsTrue(w.Art != null && Art.Has(w.Art), w.Id + ": its art");
                var art = new Vector2(100, 400);
                var (size, pin, turn) = DollGear.Hold(rig, doll, w, art, 960);
                var held = doll.Held[Db.WeaponKind(w)];
                // as long as in today's hero's hand (rig scale 1 here), held by the grip at the art's middle across
                Assert.AreEqual((float)((w.Size ?? 0.6) * (held.Size ?? 1) * 960), size.y, 0.01f, w.Id);
                Assert.AreEqual(size.x / 2, pin.x, 0.01f, w.Id);
                Assert.AreEqual((float)(w.Grip ?? 0.85) * size.y, pin.y, 0.01f, w.Id);
                Assert.AreEqual(rig.Rest[sword] - 90 + (float)held.Turn, turn, 0.01f, w.Id);
            }
        }

        [Test]
        public void GearDressesOnlyItsOwnPiecesAndMakesNoTextures()
        {
            var rig = Rig();
            var a = new Texture2D(4, 4) { name = "kit a" };
            var b = new Texture2D(4, 4) { name = "kit b" };
            DollPaint paint = null;
            try
            {
                paint = new DollPaint(rig, (k, piece) => (k == "b" ? b : a, new Rect(0, 0, 1, 1)), "a");
                var dress = new DollDress(rig, Db.Data.Doll, paint, (k, piece) => (k == "b" ? b : a, new Rect(0, 0, 1, 1)), "a");
                var p = Player.CreateNew("Hero", "mage");
                foreach (var slot in DollGear.ArmorSlots) p.Data.Equipment[slot] = null;
                Assert.IsTrue(dress.Dress(p), "the first dressing");
                Assert.IsFalse(dress.Dress(p), "nothing changed");
                string Kit(string piece) => dress.Kits[rig.IndexOf(piece)];
                Assert.IsTrue(rig.Names.Where(n => n != "sword").All(n => Kit(n) == "a"), "bare: kit a");
                Assert.AreEqual(p.Weapon, dress.Weapon, "the mage's staff in hand");
                Assert.IsNotNull(paint.Wearing(rig.Weapon), "drawn in place of the sword");
                string Put(string id)
                {
                    var g = p.MakeGear(id);
                    p.Data.Gear.Add(g);
                    Assert.IsTrue(p.Equip(g.Uid), id);
                    dress.Dress(p);
                    return string.Join(" ", rig.Names.Where(n => n != "sword" && Kit(n) == "b"));
                }
                Assert.AreEqual("head", Put("scale_coif"));
                Assert.AreEqual("head arm_near_lower hand_near arm_far_lower hand_far", Put("ridgeplate_gauntlets"));
                Assert.AreEqual("head arm_near_lower hand_near arm_far_lower hand_far leg_near_lower foot_near leg_far_lower foot_far", Put("ridgeplate_boots"));
                Assert.AreEqual("hips chest head arm_near_upper arm_near_lower hand_near arm_far_upper arm_far_lower hand_far leg_near_upper leg_near_lower foot_near leg_far_upper leg_far_lower foot_far", Put("scale_mail"));
                // leg armor goes over the body armor's thighs
                Assert.AreEqual("hips chest head arm_near_upper arm_near_lower hand_near arm_far_upper arm_far_lower hand_far leg_near_lower foot_near leg_far_lower foot_far", Put("leather_leggings"));
                Assert.IsTrue(p.Unequip("helm"));
                dress.Dress(p);
                Assert.AreEqual("a", Kit("head"), "the helm taken off: kit a");
                Put("iron_sword");
                Assert.AreEqual("iron_sword", dress.Weapon.Id, "the new weapon in hand");
                Assert.IsTrue(p.Unequip("weapon"));
                dress.Dress(p);
                Assert.IsNull(dress.Weapon);
                Assert.IsNull(paint.Wearing(rig.Weapon), "an empty hand");
                // fifty changes in a row, each drawn: no new textures
                var pose = new DollPose(rig);
                pose.Solve(rig.Move("idle"), 0, null, 0, 0, 0);
                paint.Draw(pose);
                var before = Resources.FindObjectsOfTypeAll<Texture>().Length;
                var coif = p.MakeGear("scale_coif");
                p.Data.Gear.Add(coif);
                for (int k = 0; k < 50; k++)
                {
                    if (k % 2 == 0) Assert.IsTrue(p.Equip(coif.Uid));
                    else Assert.IsTrue(p.Unequip("helm"));
                    Assert.IsTrue(dress.Dress(p), "change " + k);
                    paint.Draw(pose);
                }
                Assert.AreEqual(before, Resources.FindObjectsOfTypeAll<Texture>().Length, "live textures after 50 changes");
            }
            finally
            {
                paint?.Dispose();
                UnityEngine.Object.DestroyImmediate(a);
                UnityEngine.Object.DestroyImmediate(b);
            }
        }
    }
}
