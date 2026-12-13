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

        /// <summary>The data's pieces with baked moves (not the worn extras), in the data's order: a made-up moves file's.</summary>
        static List<DollPieceDef> BakedPieces => Db.Data.Doll.Pieces.Where(p => p.Sway == null).ToList();
        static int N => BakedPieces.Count;
        static int Index(string piece) => BakedPieces.FindIndex(p => p.Name == piece);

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
                pieces = BakedPieces.Select(p => p.Name).ToArray(), moves = all,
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
                // the baked pieces (the checks hold those; the worn extras come after them)
                for (int i = 0; i < rig.Baked; i++)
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
                pieces = BakedPieces.Select(p => p.Name).ToArray(), moves = new[] { Made("idle", 1, (i, k) => 0) },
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
        public void TheWalksSmoothLeapsMoveOnlyTheFramesInTheAirAndNeverSinkAFoot()
        {
            var path = Path.Combine(Application.dataPath, "Resources/DollMotion/doll.json");
            if (!File.Exists(path)) Assert.Ignore("no baked moves here (DollTest.Bake on the designer's PC)");
            var rig = DollRig.Make(Db.Data.Doll, JsonUtility.FromJson<DollMotionFile>(File.ReadAllText(path)), out var why);
            Assert.IsNotNull(rig, why);
            if (!rig.Has("run")) Assert.Ignore("no run in the baked moves (an older bake: he stands in rooms)");
            var s = DollStride.Make(rig);
            Assert.IsNotNull(s, "the run's feet touch the ground");
            Assert.AreEqual(s.Frames, s.Drop.Length);
            bool moved = false;
            for (int f = 0; f < s.Frames; f++)
            {
                if (s.OnGround[f] != 0) Assert.AreEqual(0, s.Drop[f], $"frame {f} has a foot down: it keeps its height");
                var low = Mathf.Min(s.SoleY[f * 2], s.SoleY[f * 2 + 1]) + s.Drop[f];
                if (s.OnGround[f] == 0)
                    Assert.GreaterOrEqual(low, s.Ground + DollStride.Contact - 0.01f, $"frame {f}: in the air, no sole touches down early");
                moved |= s.Drop[f] != 0;
            }
            Assert.IsTrue(moved, "the leaps are smoothed");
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
                // the worn extras' drawings are optional (only robes have a skirt)
                // the hips are leg armor's since step 7, and the bark kit (e) never drew them: kit a's there (DollDress)
                foreach (var piece in pieces.Where(n => doll.Pieces.Find(p => p.Name == n).Sway == null && !(n == "hips" && kit == "e")))
                    Assert.IsTrue(Art.Has(DollHero.PieceKey(kit, piece)), $"{a.Id}: no drawing {DollHero.PieceKey(kit, piece)}");
            }
            // an empty slot: kit a
            Assert.AreEqual(DollGear.BaseKit, DollGear.KitOf(null, doll));
            foreach (var p in doll.Pieces.Where(p => p.Sway == null)) Assert.IsTrue(Art.Has(DollHero.PieceKey(DollGear.BaseKit, p.Name)), p.Name);
            // the robe's skirt
            Assert.IsTrue(Art.Has(DollHero.PieceKey("d", "skirt")), "kit d's skirt");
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
                Assert.IsNotNull(w.Art, w.Id + ": its art key");
                // The Darts' picture is being made (BOOKS_SPEC section 4): until it lands the hero draws no weapon there.
                if (w.Id != "darts") Assert.IsTrue(Art.Has(w.Art), w.Id + ": its art");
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
            // every drawing but the skirt, which only kit d has (as in the game's art)
            (Texture, Rect) Look(string k, string piece) => piece == "skirt" && k != "d" ? ((Texture)null, default(Rect)) : ((Texture)(k == "b" ? b : a), new Rect(0, 0, 1, 1));
            try
            {
                paint = new DollPaint(rig, Look, "a");
                var dress = new DollDress(rig, Db.Data.Doll, paint, Look, "a");
                var p = Player.CreateNew("Hero", "mage");
                foreach (var slot in DollGear.ArmorSlots) p.Data.Equipment[slot] = null;
                Assert.IsTrue(dress.Dress(p), "the first dressing");
                Assert.IsFalse(dress.Dress(p), "nothing changed");
                string Kit(string piece) => dress.Kits[rig.IndexOf(piece)];
                Assert.IsTrue(rig.Names.Where(n => n != "sword" && n != "skirt").All(n => Kit(n) == "a"), "bare: kit a");
                Assert.IsNull(Kit("skirt"), "bare: no skirt (kit a has none)");
                Assert.IsNull(paint.Wearing(rig.IndexOf("skirt")), "none drawn");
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
                // body armor leaves the legs alone (his notes 19 and 23): no hips, thighs or shins
                Assert.AreEqual("chest head arm_near_upper arm_near_lower hand_near arm_far_upper arm_far_lower hand_far leg_near_lower foot_near leg_far_lower foot_far", Put("ridgeplate"));
                Assert.IsNull(paint.Wearing(rig.IndexOf("skirt")), "plate has no skirt: none drawn, not kit a's");
                // leg armor: the hips, the thighs and the shins' tops (kit c), the boots keep the shins' rest
                Assert.AreEqual("chest head arm_near_upper arm_near_lower hand_near arm_far_upper arm_far_lower hand_far leg_near_lower foot_near leg_far_lower foot_far", Put("leather_leggings"));
                Assert.AreEqual("c", dress.TopKits[rig.IndexOf("leg_near_lower")], "the leggings on the knee over the boot");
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

        /// <summary>
        /// His notes 19 and 23 (2026-12-06): each piece colours only what it covers. Body armor leaves the legs alone;
        /// leggings dress the hips, the thighs and each shin's top (the knee of the pants, down to where a boot starts);
        /// boots the rest of each shin and the feet; worn together, neither takes the other's part. Checked on the
        /// game's own drawings for the leather set (kit c) and the ridge plate set (kit b), mixed kits, and a robe.
        /// </summary>
        [Test]
        public void EachArmorPieceColoursOnlyWhatItCovers()
        {
            var rig = Rig();
            string[] hipsAndThighs = { "hips", "leg_near_upper", "leg_far_upper" }, shins = { "leg_near_lower", "leg_far_lower" }, feet = { "foot_near", "foot_far" };
            DollPaint paint = null;
            try
            {
                paint = new DollPaint(rig, DollHero.Look, DollHero.Kit);
                var dress = new DollDress(rig, Db.Data.Doll, paint, DollHero.Look, DollHero.Kit);
                // what the hero wears: these pieces only (the weapon left as it is)
                void Wear(params string[] ids)
                {
                    var p = Player.CreateNew("Hero", "warrior");
                    foreach (var slot in DollGear.ArmorSlots) p.Data.Equipment[slot] = null;
                    foreach (var id in ids)
                    {
                        var g = p.MakeGear(id);
                        p.Data.Gear.Add(g);
                        Assert.IsTrue(p.Equip(g.Uid), id);
                    }
                    dress.Dress(p);
                }
                string Kit(string piece) => dress.Kits[rig.IndexOf(piece)];
                string Top(string piece) => dress.TopKits[rig.IndexOf(piece)];
                void Expect(string what, string legs, string shinTop, string shin, string foot)
                {
                    foreach (var n in hipsAndThighs) Assert.AreEqual(legs, Kit(n), $"{what}: {n}");
                    foreach (var n in shins)
                    {
                        Assert.AreEqual(shinTop, Top(n), $"{what}: {n}'s top (the knee)");
                        Assert.AreEqual(shin, Kit(n), $"{what}: {n} (the boot)");
                        // one drawing when both are the same kit, the top's drawn over it when they differ
                        Assert.AreEqual(shinTop != shin, paint.WearingTop(rig.IndexOf(n)) != null, $"{what}: {n} drawn in two parts");
                    }
                    foreach (var n in feet) Assert.AreEqual(foot, Kit(n), $"{what}: {n}");
                }
                foreach (var (kit, body, legs, boots) in new[] { ("c", "leather_armor", "leather_leggings", "leather_boots"), ("b", "ridgeplate", "ridgeplate_legguards", "ridgeplate_boots") })
                {
                    Wear(body);
                    Assert.AreEqual(kit, Kit("chest"), body);
                    Expect(body + " alone", "a", "a", "a", "a");
                    Wear(legs);
                    Assert.AreEqual("a", Kit("chest"), legs);
                    Expect(legs + " alone", kit, kit, "a", "a");
                    Wear(boots);
                    Expect(boots + " alone", "a", "a", kit, kit);
                    Wear(body, boots);
                    Expect(body + " and boots", "a", "a", kit, kit);
                    Wear(body, legs);
                    Expect(body + " and leggings", kit, kit, "a", "a");
                    Wear(legs, boots);
                    Expect(legs + " and boots", kit, kit, kit, kit);
                    Wear(body, legs, boots);
                    Expect("the whole " + kit + " set", kit, kit, kit, kit);
                    Assert.AreEqual(kit, Kit("chest"));
                }
                // mixed kits: the leggings keep the knee, the boots the shin and foot
                Wear("leather_leggings", "ridgeplate_boots");
                Expect("leather leggings, plate boots", "c", "c", "b", "b");
                Wear("ridgeplate_legguards", "leather_boots");
                Expect("plate legs, leather boots", "b", "b", "c", "c");
                // which pieces each one names (the bag's and the data checks' list)
                var doll = Db.Data.Doll;
                CollectionAssert.AreEquivalent(new[] { "chest", "arm_near_upper", "arm_far_upper", "skirt" }, DollGear.PiecesOf(Db.Item("leather_armor"), doll), "body armor");
                CollectionAssert.AreEquivalent(hipsAndThighs.Concat(shins), DollGear.PiecesOf(Db.Item("leather_leggings"), doll), "leggings");
                CollectionAssert.AreEquivalent(shins.Concat(feet), DollGear.PiecesOf(Db.Item("leather_boots"), doll), "boots");
                // a robe alone hangs its skirt over its own hips and thighs (not the pants); leggings go under it
                Wear("apprentice_robe");
                Expect("a robe alone", "d", "a", "a", "a");
                Wear("apprentice_robe", "leather_leggings");
                Expect("a robe over leggings", "c", "c", "a", "a");
                Assert.AreEqual("d", Kit("skirt"));
            }
            finally { paint?.Dispose(); }
        }

        /// <summary>A made-up moves file of these pieces, with the moves and far arm of `like`.</summary>
        static DollMotionFile Moves(DollRig like, IEnumerable<string> pieces) => new DollMotionFile
        {
            version = DollRig.Version, fps = 30, scale = 1, w = 64, h = 64, ppu = 200,
            pieces = pieces.ToArray(), moves = like.Motion.moves, arm = like.Motion.arm,
        };

        [Test]
        public void TheSkirtIsAWornExtraWithNoMovesOfItsOwn()
        {
            var rig = Rig();
            var skirt = rig.IndexOf("skirt");
            Assert.AreEqual(N, rig.Baked, "the moves hold the baked pieces only");
            Assert.AreEqual(rig.Baked + 1, rig.N, "the rig has the skirt besides");
            Assert.GreaterOrEqual(skirt, rig.Baked, "after the baked pieces");
            Assert.IsTrue(rig.Extra[skirt], "a worn extra");
            Assert.IsFalse(Enumerable.Range(0, rig.Baked).Any(i => rig.Extra[i]), "the baked pieces are not");
            Assert.AreEqual(rig.Hips, rig.Parent[skirt], "it hangs from the hips");
            CollectionAssert.AreEquivalent(new[] { rig.IndexOf("leg_near_upper"), rig.IndexOf("leg_far_upper") }, rig.SwayWith[skirt], "it swings with the thighs");
            // drawn over the hips and both thighs, under the near arm and the weapon
            int Drawn(string name) => Array.IndexOf(rig.DrawOrder, rig.IndexOf(name));
            foreach (var under in new[] { "hips", "leg_near_upper", "leg_far_upper" }) Assert.Less(Drawn(under), Drawn("skirt"), "over " + under);
            foreach (var over in new[] { "sword", "hand_near", "arm_near_lower", "arm_near_upper" }) Assert.Greater(Drawn(over), Drawn("skirt"), "under " + over);
            // a moves file that has the skirt, or lacks a baked piece: no rig (today's hero)
            var baked = BakedPieces.Select(p => p.Name).ToList();
            Assert.IsNull(DollRig.Make(Db.Data.Doll, Moves(rig, baked.Concat(new[] { "skirt" })), out var why), "the skirt in the moves");
            StringAssert.Contains("skirt", why);
            Assert.IsNull(DollRig.Make(Db.Data.Doll, Moves(rig, baked.Where(n => n != "foot_far")), out why), "a baked piece missing");
            StringAssert.Contains("foot_far", why);
        }

        [Test]
        public void TheSkirtHangsStraightDownAndSwingsHalfAsFarAsTheThighs()
        {
            int hips = Index("hips"), near = Index("leg_near_upper"), far = Index("leg_far_upper");
            // every piece as drawn
            var rest = Made("rest", 1, (i, k) => 0);
            // the hips turned 10 degrees, the thighs 30 and 10 more than the hips
            var stride = Made("stride", 1, (i, k) => i == hips ? 10 : i == near ? 40 : i == far ? 20 : 0);
            // the same past the half turn: the hips at 170, the thighs 30 and 10 past them
            var across = Made("across", 1, (i, k) => i == hips ? 170 : i == near ? -160 : i == far ? 180 : 0);
            var rig = Rig(rest, stride, across);
            var skirt = rig.IndexOf("skirt");
            Assert.AreEqual(0.5f, rig.SwayShare[skirt], 1e-6f, "half the thighs' swing (the data's share)");
            var pose = new DollPose(rig);
            pose.Solve(rest, 0, null, 0, 0, 0);
            Assert.AreEqual(0, Mathf.DeltaAngle(pose.A[skirt] + rig.Rest[skirt], -90), 0.01f, "in the rest pose its axis points straight down");
            var spot = rig.At[skirt] - rig.Pin[rig.Hips];
            Assert.AreEqual(pose.P[rig.Hips].x + spot.x, pose.P[skirt].x, 0.01f, "pinned at its spot on the hips (x)");
            Assert.AreEqual(pose.P[rig.Hips].y - spot.y, pose.P[skirt].y, 0.01f, "pinned at its spot on the hips (y)");
            pose.Solve(stride, 0, null, 0, 0, 0);
            Assert.AreEqual(10 + 0.5f * (30 + 10) / 2, pose.A[skirt], 0.01f, "the hips' turn plus half the thighs' mean turn from them");
            pose.Solve(across, 0, null, 0, 0, 0);
            Assert.AreEqual(0, Mathf.DeltaAngle(pose.A[skirt], 180), 0.01f, "the short way round");
            // in a cross-fade it follows the thighs as faded: the hips at 5, the thighs 15 and 5 more
            pose.Solve(rest, 0, stride, 0, 0.5f, 0);
            Assert.AreEqual(5 + 0.5f * (15 + 5) / 2, pose.A[skirt], 0.01f, "half way through a cross-fade");
        }

        [Test]
        public void ARobeWearsTheSkirtAndOtherBodyArmorNone()
        {
            var rig = Rig();
            var skirt = rig.IndexOf("skirt");
            var drawing = DollHero.Look("d", "skirt").tex;
            Assert.IsNotNull(drawing, "doll_d_skirt in the game's art");
            DollPaint paint = null;
            try
            {
                // the game's own drawings: kit a has no skirt
                paint = new DollPaint(rig, DollHero.Look, DollHero.Kit);
                Assert.IsNull(paint.Wearing(skirt), "kit a: none drawn");
                var dress = new DollDress(rig, Db.Data.Doll, paint, DollHero.Look, DollHero.Kit);
                var p = Player.CreateNew("Hero", "mage");
                foreach (var slot in DollGear.ArmorSlots) p.Data.Equipment[slot] = null;
                dress.Dress(p);
                Assert.IsNull(paint.Wearing(skirt), "no body armor: no skirt");
                Gear Give(string id)
                {
                    var g = p.MakeGear(id);
                    p.Data.Gear.Add(g);
                    return g;
                }
                var robe = Give("apprentice_robe");
                Assert.IsTrue(p.Equip(robe.Uid));
                Assert.IsTrue(dress.Dress(p));
                Assert.AreSame(drawing, paint.Wearing(skirt), "a robe: doll_d_skirt");
                Assert.AreEqual("d", dress.Kits[skirt]);
                // leg armor goes over the thighs, not the skirt
                Assert.IsTrue(p.Equip(Give("leather_leggings").Uid));
                dress.Dress(p);
                Assert.AreNotEqual("d", dress.Kits[rig.IndexOf("leg_near_upper")], "the leggings on the thighs");
                Assert.AreSame(drawing, paint.Wearing(skirt), "the skirt stays");
                // plate (kit b) has no skirt: none, not kit a's
                var plate = Give("ridgeplate");
                Assert.IsTrue(p.Equip(plate.Uid));
                dress.Dress(p);
                Assert.IsNull(paint.Wearing(skirt), "plate: no skirt");
                Assert.IsNull(dress.Kits[skirt]);
                // the robe on and off fifty times, each drawn: no new textures
                var pose = new DollPose(rig);
                pose.Solve(rig.Move("idle"), 0, null, 0, 0, 0);
                Assert.IsTrue(p.Unequip("body"));
                Assert.IsTrue(p.Equip(robe.Uid));
                dress.Dress(p);
                paint.Draw(pose);
                var before = Resources.FindObjectsOfTypeAll<Texture>().Length;
                for (int k = 0; k < 50; k++)
                {
                    if (k % 2 == 0) Assert.IsTrue(p.Unequip("body"));
                    else Assert.IsTrue(p.Equip(robe.Uid));
                    Assert.IsTrue(dress.Dress(p), "change " + k);
                    Assert.AreEqual(k % 2 == 1, paint.Wearing(skirt) != null, "change " + k + ": the skirt only with the robe on");
                    paint.Draw(pose);
                }
                Assert.AreEqual(before, Resources.FindObjectsOfTypeAll<Texture>().Length, "live textures after 50 changes");
            }
            finally { paint?.Dispose(); }
        }
    }
}
