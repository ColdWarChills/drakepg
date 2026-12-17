using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The paper hero's moves as baked on the designer's PC (unity/Assets/Editor/DollTest.cs <c>Bake</c>) into
    /// Resources/DollMotion/doll.json (git-ignored): every piece's final angle per frame, so the game only hangs the
    /// pieces on their pins. Read with JsonUtility.
    /// </summary>
    [Serializable]
    public class DollMotionFile
    {
        public int version;
        /// <summary>Frames per second of every move and of the far arm's loop.</summary>
        public float fps;
        /// <summary>Texels of the doll's picture per px of a piece's drawing.</summary>
        public float scale;
        /// <summary>The doll picture's size (texels), the feet spot in it, the sprite's pivot (texels: the feet spot
        /// moved to where today's hero picture has its feet) and its pixels per unit (today's picture's).</summary>
        public int w, h;
        public float targetX, targetY, pivotX, pivotY, ppu;
        /// <summary>The far arm's constant turns at the shoulder: standing, and through a blow (eased by a frame's armW).</summary>
        public float turnStand, turnAttack;
        /// <summary>The piece names, in the order of each frame's angles (not the doll's worn extras: they have no moves).</summary>
        public string[] pieces;
        public DollMove[] moves;
        /// <summary>The far arm's loop: per frame its three pieces' turns from the chest (arm_far_upper, arm_far_lower, hand_far).</summary>
        public DollTrack arm;
        /// <summary>The test tool's own pins at a few frames, to check the game's solve against (EditMode tests).</summary>
        public DollCheck[] checks;
        /// <summary>What it was baked from (kit folder, clips), for the log.</summary>
        public string source;
    }

    [Serializable]
    public class DollMove
    {
        public string name;
        public bool loop;
        public float length;
        /// <summary>Beats (s): the wind-up raised by, held until, and the impact (the blade lands, the spell leaves).</summary>
        public float raiseEnd, holdEnd, impact;
        /// <summary>Per frame: the hips' pin from the feet spot (x, y texels), armW, then one angle per piece (degrees).</summary>
        public float[] frames;
    }

    [Serializable]
    public class DollTrack
    {
        public float length;
        public float[] frames;
    }

    [Serializable]
    public class DollCheck
    {
        public string move;
        public float t, armT;
        /// <summary>Each piece's pin (x, y texels from the feet spot) in `pieces` order, and its angle.</summary>
        public float[] p, a;
        public bool raised;
    }

    /// <summary>
    /// The doll's pieces (Db.Data.Doll) matched to a motion file: parents, pins, drawing order. No scene or art needed.
    /// The first <see cref="Baked"/> pieces are the moves file's, in its order (each frame's angles); after them come the
    /// worn extras (DollPieceDef.Sway: the robe's skirt), which have no moves of their own.
    /// </summary>
    public sealed class DollRig
    {
        public const int FrameHead = 3;
        /// <summary>All the pieces: the baked ones, then the worn extras.</summary>
        public readonly int N;
        /// <summary>The pieces with baked moves (the moves file's pieces; each frame holds FrameHead + Baked numbers).</summary>
        public readonly int Baked;
        /// <summary>Per piece: a worn extra (no moves; it swings with others, and a kit without a drawing of it draws nothing there).</summary>
        public readonly bool[] Extra;
        /// <summary>Per worn extra: the pieces it swings with and its share of their mean turn (null / 0 for the others).</summary>
        public readonly int[][] SwayWith;
        public readonly float[] SwayShare;
        /// <summary>The worn extras, each after its parent and the pieces it swings with.</summary>
        public readonly int[] Swaying;
        /// <summary>Per piece: its name, its gear slot, the slot whose worn piece dresses it instead (null: none), and the
        /// slot whose worn piece dresses the top of its drawing (null: none; the shins: the leggings' knee over the boot).</summary>
        public readonly string[] Names, Slots, Over, Top;
        /// <summary>Per piece with a Top: the share of its drawing's height, from its top, that Top's kit dresses.</summary>
        public readonly float[] Cut;
        public readonly int[] Parent, DrawOrder;
        /// <summary>Picture px, y down (as on the sheet).</summary>
        public readonly Vector2[] Size, Pin, Tip, At;
        /// <summary>The pin-to-tip axis on the drawing (degrees, y up).</summary>
        public readonly float[] Rest;
        /// <summary>Parents first.</summary>
        public readonly int[] Solve;
        public readonly int Hips, Chest, Head, NearUpper;
        /// <summary>The piece in the weapon slot (the kit's sword, pinned in the near fist; -1: none).</summary>
        public readonly int Weapon = -1;
        /// <summary>The sword arm's pieces that can cross the face (DollPose.ArmNames).</summary>
        public readonly int[] Arm;
        /// <summary>The far arm's pieces, in the arm track's order.</summary>
        public readonly int[] Far;
        public readonly DollMotionFile Motion;
        readonly Dictionary<string, DollMove> moves = new Dictionary<string, DollMove>();

        public static readonly string[] FarNames = { "arm_far_upper", "arm_far_lower", "hand_far" };
        /// <summary>The moves file's layout this game reads (DollTest.Bake writes it).</summary>
        public const int Version = 1;
        /// <summary>The moves a battle plays (the file must have them, each with a length).</summary>
        public static readonly string[] Needed = { "idle", "attack", "cast", "hit", "die" };

        DollRig(DollDef def, DollMotionFile m)
        {
            Motion = m;
            Baked = m.pieces.Length;
            // the moves file's pieces in its order, then the worn extras in the data's
            var index = new Dictionary<string, int>();
            var names = new List<string>(m.pieces);
            for (int i = 0; i < Baked; i++) index[names[i]] = i;
            var inData = new HashSet<string>();
            foreach (var p in def.Pieces)
            {
                if (!inData.Add(p.Name)) throw new Exception("the doll data has the piece " + p.Name + " twice");
                if (index.ContainsKey(p.Name))
                {
                    if (p.Sway != null) throw new Exception($"the moves have {p.Name}, a worn extra that swings with other pieces");
                    continue;
                }
                if (p.Sway == null) throw new Exception("the moves have no piece " + p.Name);
                index[p.Name] = names.Count;
                names.Add(p.Name);
            }
            foreach (var name in m.pieces)
                if (!inData.Contains(name)) throw new Exception("the doll data has no piece " + name + " (the moves have it)");
            N = names.Count;
            Names = names.ToArray();
            Slots = new string[N];
            Over = new string[N];
            Top = new string[N];
            Cut = new float[N];
            Parent = new int[N];
            Size = new Vector2[N]; Pin = new Vector2[N]; Tip = new Vector2[N]; At = new Vector2[N];
            Rest = new float[N];
            Extra = new bool[N];
            SwayWith = new int[N][];
            SwayShare = new float[N];
            var order = new int[N];
            foreach (var p in def.Pieces)
            {
                var i = index[p.Name];
                Extra[i] = p.Sway != null;
                Slots[i] = p.Slot ?? "body";
                Over[i] = string.IsNullOrEmpty(p.Over) ? null : p.Over;
                Top[i] = string.IsNullOrEmpty(p.Top) || p.Cut <= 0 || p.Cut >= 1 ? null : p.Top;
                Cut[i] = Top[i] != null ? (float)p.Cut : 0;
                if (Slots[i] == "weapon") Weapon = i;
                Size[i] = V(p.Size); Pin[i] = V(p.Pin); Tip[i] = V(p.Tip); At[i] = p.At != null && p.At.Length == 2 ? V(p.At) : Vector2.zero;
                Rest[i] = Mathf.Atan2(-(Tip[i].y - Pin[i].y), Tip[i].x - Pin[i].x) * Mathf.Rad2Deg;
                order[i] = p.Order;
                Parent[i] = -1;
            }
            foreach (var p in def.Pieces)
                if (!string.IsNullOrEmpty(p.Parent))
                {
                    if (!index.TryGetValue(p.Parent, out var par)) throw new Exception($"{p.Name}: no parent piece {p.Parent}");
                    Parent[index[p.Name]] = par;
                }
            foreach (var p in def.Pieces)
            {
                if (p.Sway == null) continue;
                var i = index[p.Name];
                if (Parent[i] < 0) throw new Exception($"{p.Name}: a worn extra hangs from a parent");
                var with = p.Sway.With ?? new List<string>();
                SwayWith[i] = new int[with.Count];
                for (int k = 0; k < with.Count; k++)
                    if (!index.TryGetValue(with[k], out SwayWith[i][k])) throw new Exception($"{p.Name}: no piece {with[k]} to swing with");
                SwayShare[i] = (float)p.Sway.Share;
            }
            // the extras' turns: each once its parent and the pieces it swings with have theirs (the baked ones from the start)
            var swaying = new List<int>();
            var turned = new bool[N];
            for (int i = 0; i < Baked; i++) turned[i] = true;
            while (swaying.Count < N - Baked)
            {
                var before = swaying.Count;
                for (int i = Baked; i < N; i++)
                    if (!turned[i] && turned[Parent[i]] && Array.TrueForAll(SwayWith[i], w => turned[w])) { swaying.Add(i); turned[i] = true; }
                if (swaying.Count == before) throw new Exception("the worn extras swing with each other in a loop");
            }
            Swaying = swaying.ToArray();
            var solve = new List<int>();
            var done = new bool[N];
            while (solve.Count < N)
            {
                var before = solve.Count;
                for (int i = 0; i < N; i++)
                    if (!done[i] && (Parent[i] < 0 || done[Parent[i]])) { solve.Add(i); done[i] = true; }
                if (solve.Count == before) throw new Exception("the doll's parents make a loop");
            }
            Solve = solve.ToArray();
            var draw = new List<int>();
            for (int i = 0; i < N; i++) draw.Add(i);
            draw.Sort((a, b) => order[a].CompareTo(order[b]));
            DrawOrder = draw.ToArray();
            Hips = Find(index, "hips"); Chest = Find(index, "chest"); Head = Find(index, "head"); NearUpper = Find(index, "arm_near_upper");
            Far = new int[FarNames.Length];
            for (int k = 0; k < Far.Length; k++) Far[k] = Find(index, FarNames[k]);
            Arm = new int[DollPose.ArmNames.Length];
            for (int k = 0; k < Arm.Length; k++) Arm[k] = Find(index, DollPose.ArmNames[k]);
            if (Parent[Hips] >= 0) throw new Exception("the hips must be the doll's root");
            foreach (var mv in m.moves)
            {
                if (mv.frames == null || mv.frames.Length % (FrameHead + Baked) != 0 || mv.frames.Length == 0)
                    throw new Exception($"move {mv.name}: its frames don't hold {FrameHead + Baked} numbers each");
                moves[mv.name] = mv;
            }
            if (m.arm == null || m.arm.frames == null || m.arm.frames.Length % Far.Length != 0 || m.arm.frames.Length == 0)
                throw new Exception("the far arm's loop is missing");
            if (m.fps <= 0 || m.scale <= 0 || m.w <= 0 || m.h <= 0) throw new Exception("the moves file has no size or speed");
            if (m.version != Version) throw new Exception($"the moves file is version {m.version}, the game reads {Version} (bake it again)");
            foreach (var need in Needed)
                if (!moves.TryGetValue(need, out var mv) || mv.length <= 0) throw new Exception("the moves file has no " + need + " move (bake it again)");
            if (m.arm.length <= 0) throw new Exception("the far arm's loop has no length");
        }

        static int Find(Dictionary<string, int> index, string name) =>
            index.TryGetValue(name, out var i) ? i : throw new Exception("the doll has no piece " + name);

        static Vector2 V(double[] a) => a != null && a.Length >= 2 ? new Vector2((float)a[0], (float)a[1]) : Vector2.zero;

        /// <summary>The rig, or null and why not.</summary>
        public static DollRig Make(DollDef def, DollMotionFile m, out string why)
        {
            why = null;
            if (def == null || def.Pieces == null || def.Pieces.Count == 0) { why = "no doll data in game.json"; return null; }
            if (m == null || m.pieces == null || m.moves == null) { why = "no moves file"; return null; }
            try { return new DollRig(def, m); }
            catch (Exception e) { why = e.Message; return null; }
        }

        public DollMove Move(string name) => name != null && moves.TryGetValue(name, out var m) ? m : null;
        public bool Has(string name) => name != null && moves.ContainsKey(name);
        /// <summary>A piece's index by name (-1: none).</summary>
        public int IndexOf(string name) => Array.IndexOf(Names, name);
    }

    /// <summary>
    /// The run played by the ground he covers instead of by the clock, so a planted foot keeps its place on the ground
    /// (rooms walk him at any speed): from the baked run it measures, frame by frame, how far the foot on the ground
    /// slides back under him (its ankle, while its sole is within <see cref="Contact"/> texels of the run's lowest); in
    /// the air the run goes on at the planted feet's mean pace. Distances are texels of the doll's picture. Scene-free.
    /// </summary>
    public sealed class DollStride
    {
        /// <summary>A sole this close (texels) to the run's lowest stands on the ground.</summary>
        public const float Contact = 15;
        /// <summary>A planted stretch where the foot hardly moves back (or forward, lifting off) still covers this share
        /// of the mean step, so the run's time always goes forward.</summary>
        public const float MinStep = 0.1f;
        public static readonly string[] FootNames = { "foot_near", "foot_far" };

        public readonly DollMove Run;
        public readonly int Frames;
        /// <summary>Ground covered from frame 0 to frame f (texels), f = 0..Frames.</summary>
        readonly float[] at;
        /// <summary>Per frame: the feet on the ground (bit 0 the near foot, bit 1 the far one).</summary>
        public readonly int[] OnGround;
        /// <summary>Per frame and foot (near, far): the ankle's x and the sole's lowest y (texels from the feet spot).</summary>
        public readonly float[] AnkleX, SoleY;
        /// <summary>The run's lowest sole (texels from the feet spot).</summary>
        public readonly float Ground;
        /// <summary>The run's time whose legs are nearest the idle's first frame: a walk starts there.</summary>
        public readonly float StartT;
        /// <summary>
        /// Per frame: how far a room walk moves his whole body up or down (texels) on the frames with both feet in the air
        /// (DollHero.SmoothLeaps; not the dash, not fights).
        /// The baked run leaps (step 7 of the playtest run, his note 2 "running is very jumpy"): in each flight the hips
        /// dip, then rise 86 texels in one frame to a peak 15% of his height over the ground. In the air the hips follow
        /// a smooth arc from take-off to landing instead, rising <see cref="FlightRise"/> of the baked peak; a sole in the
        /// air never comes under the contact line (it would touch down early and skim). The planted frames keep their
        /// height (0 here), so no foot slides or sinks.
        /// </summary>
        public readonly float[] Drop;
        /// <summary>Share of the baked flight's highest rise (over the line from take-off to landing) the arc keeps. Low, as
        /// the baked flight's hips dip before they leap: an arc kept higher lifts the trailing foot off the ground faster
        /// than drawn (0.5: its sole 2x as high one frame after take-off; 0.25: 1.5x).</summary>
        public const float FlightRise = 0.25f;
        /// <summary>Ground covered per loop (texels).</summary>
        public float Cycle => at[Frames];
        /// <summary>Ground covered per second at the run's own pace (texels).</summary>
        public float NaturalSpeed => Cycle / Run.length;

        /// <summary>The rig's run measured, or null (no looping run, or no foot ever on the ground).</summary>
        public static DollStride Make(DollRig rig)
        {
            var run = rig?.Move("run");
            if (run == null || !run.loop || run.length <= 0) return null;
            if (rig.IndexOf(FootNames[0]) < 0 || rig.IndexOf(FootNames[1]) < 0) return null;
            var s = new DollStride(rig, run);
            return s.Cycle > 0 ? s : null;
        }

        DollStride(DollRig rig, DollMove run)
        {
            Run = run;
            Frames = run.frames.Length / (DollRig.FrameHead + rig.Baked);
            var pose = new DollPose(rig);
            int[] feet = { rig.IndexOf(FootNames[0]), rig.IndexOf(FootNames[1]) };
            AnkleX = new float[Frames * 2];
            SoleY = new float[Frames * 2];
            OnGround = new int[Frames];
            Ground = float.MaxValue;
            for (int f = 0; f < Frames; f++)
            {
                pose.Solve(run, f * run.length / Frames, null, 0, 0, 0);
                for (int k = 0; k < 2; k++)
                {
                    AnkleX[f * 2 + k] = pose.P[feet[k]].x;
                    SoleY[f * 2 + k] = Sole(rig, pose, feet[k]);
                    Ground = Mathf.Min(Ground, SoleY[f * 2 + k]);
                }
            }
            for (int f = 0; f < Frames; f++)
                for (int k = 0; k < 2; k++)
                    if (SoleY[f * 2 + k] - Ground < Contact) OnGround[f] |= 1 << k;
            Drop = Flights(run, rig.Baked);
            // each frame-to-frame stretch: how far the feet planted at both ends slide back
            var step = new float[Frames];
            var planted = new bool[Frames];
            float sum = 0;
            int n = 0;
            for (int f = 0; f < Frames; f++)
            {
                int g = (f + 1) % Frames, c = 0;
                float s = 0;
                for (int k = 0; k < 2; k++)
                    if ((OnGround[f] & OnGround[g] & (1 << k)) != 0) { s += AnkleX[f * 2 + k] - AnkleX[g * 2 + k]; c++; }
                if (c == 0) continue;
                step[f] = s / c;
                planted[f] = true;
                sum += step[f];
                n++;
            }
            at = new float[Frames + 1];
            if (n == 0 || sum <= 0) return;
            var mean = sum / n;
            for (int f = 0; f < Frames; f++) at[f + 1] = at[f] + (planted[f] ? Mathf.Max(step[f], mean * MinStep) : mean);
            // the start: the legs (and hips) nearest standing
            var idle = rig.Move("idle");
            if (idle == null) return;
            var stand = new float[rig.N];
            pose.Solve(idle, 0, null, 0, 0, 0);
            Array.Copy(pose.A, stand, rig.N);
            var legs = new[] { "hips", "leg_near_upper", "leg_near_lower", "foot_near", "leg_far_upper", "leg_far_lower", "foot_far" };
            float best = float.MaxValue;
            for (int f = 0; f < Frames; f++)
            {
                var t = f * run.length / Frames;
                pose.Solve(run, t, null, 0, 0, 0);
                float d = 0;
                foreach (var name in legs)
                {
                    var i = rig.IndexOf(name);
                    if (i >= 0) d += Mathf.Abs(Mathf.DeltaAngle(stand[i], pose.A[i]));
                }
                if (d < best) { best = d; StartT = t; }
            }
        }

        /// <summary>Drop: per flight (frames with no foot down, between two with one down), the arc and how far each frame
        /// moves to it.</summary>
        float[] Flights(DollMove run, int baked)
        {
            var drop = new float[Frames];
            var stride = DollRig.FrameHead + baked;
            float Hip(int f) => run.frames[((f % Frames + Frames) % Frames) * stride + 1];
            // the lowest sole a frame has: the arc may lower him only that far
            float Low(int f) => Mathf.Min(SoleY[(f % Frames) * 2], SoleY[(f % Frames) * 2 + 1]);
            int start = Array.FindIndex(OnGround, g => g != 0);
            if (start < 0) return drop;
            // walk the loop once from a frame with a foot down
            for (int k = 0; k < Frames; k++)
            {
                int a = start + k;
                if (OnGround[a % Frames] == 0 || OnGround[(a + 1) % Frames] != 0) continue;
                int b = a + 1;
                while (OnGround[b % Frames] == 0 && b - a < Frames) b++;
                float h0 = Hip(a), h1 = Hip(b), peak = 0;
                for (int f = a + 1; f < b; f++) peak = Mathf.Max(peak, Hip(f) - Mathf.Lerp(h0, h1, (f - a) / (float)(b - a)));
                for (int f = a + 1; f < b; f++)
                {
                    var u = (f - a) / (float)(b - a);
                    var arc = Mathf.Lerp(h0, h1, u) + FlightRise * peak * 4 * u * (1 - u);
                    // a foot in the air stays over the contact line: none touches down early and skims forward
                    drop[f % Frames] = Mathf.Max(arc - Hip(f), Ground + Contact - Low(f));
                }
            }
            return drop;
        }

        /// <summary>How far the rooms move his body up (texels, + up) at the run's time `t` (Drop between frames).</summary>
        public float DropAt(float t)
        {
            var f = Mathf.Repeat(t, Run.length) / Run.length * Frames;
            int f0 = Mathf.Clamp(Mathf.FloorToInt(f), 0, Frames - 1), f1 = (f0 + 1) % Frames;
            return Mathf.Lerp(Drop[f0], Drop[f1], f - f0);
        }

        /// <summary>The lowest point of a foot's sole (its drawing's bottom edge) now, texels from the feet spot.</summary>
        public static float Sole(DollRig rig, DollPose pose, int foot)
        {
            var pin = rig.Pin[foot];
            var size = rig.Size[foot];
            var s = rig.Motion.scale;
            var heel = pose.P[foot] + DollPose.Rot(new Vector2(-pin.x, -(size.y - pin.y)) * s, pose.A[foot]);
            var toe = pose.P[foot] + DollPose.Rot(new Vector2(size.x - pin.x, -(size.y - pin.y)) * s, pose.A[foot]);
            return Mathf.Min(heel.y, toe.y);
        }

        /// <summary>The run's time once `dist` texels of ground are covered from its frame 0 (loops).</summary>
        public float TimeAt(float dist)
        {
            var d = Mathf.Repeat(dist, Cycle);
            int lo = 0, hi = Frames - 1;
            while (lo < hi)
            {
                var mid = (lo + hi + 1) / 2;
                if (at[mid] <= d) lo = mid; else hi = mid - 1;
            }
            var span = at[lo + 1] - at[lo];
            var u = span > 0 ? Mathf.Clamp01((d - at[lo]) / span) : 0;
            return (lo + u) * Run.length / Frames;
        }

        /// <summary>The ground covered from frame 0 at the run's time `t` (the inverse of TimeAt).</summary>
        public float DistAt(float t)
        {
            var f = Mathf.Repeat(t, Run.length) / Run.length * Frames;
            var f0 = Mathf.Clamp(Mathf.FloorToInt(f), 0, Frames - 1);
            return Mathf.Lerp(at[f0], at[f0 + 1], f - f0);
        }
    }

    /// <summary>
    /// One pose of the doll: every piece's angle (degrees, y up, from its drawing) and pin (texels from the feet spot,
    /// y up), solved from one or two moves cross-faded and the far arm's loop. Allocation-free once made.
    /// </summary>
    public sealed class DollPose
    {
        /// <summary>
        /// His face on the head's drawing (px, y down): the middle and the half sizes of an oval over eyes, nose, mouth
        /// and cheek. The sword arm is drawn in front of the head, except while it crosses this oval: then the head is
        /// drawn again over it, so his face stays in view. (The bake turns the raised arm back over the head so that in
        /// a held wind-up it clears the face: DollTest's "remap".)
        /// </summary>
        public static readonly Vector2 FaceAt = new Vector2(180, 145), FaceSize = new Vector2(50, 55);
        /// <summary>How much farther off the face (px) the arm must be before the head goes back under it.</summary>
        public const float FaceKeep = 10;
        /// <summary>The sword arm's pieces that can cross the face, each taken as a thick line along its pin-to-tip axis
        /// with this half width (px on its drawing).</summary>
        public static readonly string[] ArmNames = { "arm_near_upper", "arm_near_lower", "hand_near" };
        public static readonly float[] ArmHalf = { 34, 30, 38 };

        public readonly float[] A;
        public readonly Vector2[] P;
        /// <summary>The sword arm crosses the face (until it is FaceKeep clear of it): the head is drawn again over it.</summary>
        public bool HeadOver;
        public float ArmW;
        readonly DollRig rig;
        readonly float[] a2;
        Vector2 hip;

        public DollPose(DollRig rig)
        {
            this.rig = rig;
            A = new float[rig.N];
            a2 = new float[rig.N];
            P = new Vector2[rig.N];
        }

        /// <summary>
        /// Move `a` at time `ta` cross-faded into move `b` at `tb` by `w` (0 = all a; b may be null), the far arm at its
        /// loop time `armT`. Angles turn the short way round. Then the worn extras swing, and the pins hang from the hips.
        /// </summary>
        public void Solve(DollMove a, float ta, DollMove b, float tb, float w, float armT)
        {
            Sample(a, ta, A, out hip, out ArmW);
            if (b != null && w > 0)
            {
                Sample(b, tb, a2, out var hip2, out var armW2);
                w = Mathf.Clamp01(w);
                for (int i = 0; i < rig.Baked; i++) A[i] += Mathf.DeltaAngle(A[i], a2[i]) * w;
                hip = Vector2.Lerp(hip, hip2, w);
                ArmW = Mathf.Lerp(ArmW, armW2, w);
            }
            FarArm(armT);
            Sway();
            Hang();
            UpdateHeadOver();
        }

        /// <summary>
        /// A standing stance for the class page's tries (DollStance; CreateScreen.StanceTry, off by default): `idle` at its
        /// first frame, its legs' turns from straight down times `stride`, the pieces in `dirs` turned to their direction
        /// (degrees, 0 forward, 90 up), the weapon square across the near fist turned by `grip`; then the whole body moved
        /// up or down so the lowest sole stands where idle's does. Nothing else calls it: the moves never go through here.
        /// </summary>
        public void Stance(DollMove idle, float stride, IReadOnlyDictionary<string, double> dirs, float grip)
        {
            Solve(idle, 0, null, 0, 0, 0);
            var ground = LowestSole();
            // the legs: each ankle `stride` times as far from its hip joint across as in idle, at idle's height; the hips
            // come down as far as a wider stance needs, each knee bends forward (two pieces solved to reach the ankle)
            var legs = new[] { (StanceLegs[0], StanceLegs[1], DollStride.FootNames[0]), (StanceLegs[2], StanceLegs[3], DollStride.FootNames[1]) };
            var s = rig.Motion.scale;
            var targets = new Vector2[2];
            float drop = 0;
            for (int k = 0; k < 2; k++)
            {
                int up = rig.IndexOf(legs[k].Item1), low = rig.IndexOf(legs[k].Item2), foot = rig.IndexOf(legs[k].Item3);
                if (up < 0 || low < 0 || foot < 0) return;
                var h = P[up];
                targets[k] = new Vector2(h.x + (P[foot].x - h.x) * stride, P[foot].y);
                float l1 = (rig.At[low] - rig.Pin[up]).magnitude * s, l2 = (rig.At[foot] - rig.Pin[low]).magnitude * s;
                var dx = targets[k].x - h.x;
                var reach = (l1 + l2) * 0.97f;
                if (Mathf.Abs(dx) < reach) drop = Mathf.Max(drop, (h.y - targets[k].y) - Mathf.Sqrt(reach * reach - dx * dx));
                else drop = Mathf.Max(drop, h.y - targets[k].y);
            }
            hip.y -= Mathf.Max(0, drop);
            Hang();
            for (int k = 0; k < 2; k++)
            {
                int up = rig.IndexOf(legs[k].Item1), low = rig.IndexOf(legs[k].Item2), foot = rig.IndexOf(legs[k].Item3);
                float l1 = (rig.At[low] - rig.Pin[up]).magnitude * s, l2 = (rig.At[foot] - rig.Pin[low]).magnitude * s;
                var d = targets[k] - P[up];
                var len = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 1, l1 + l2 - 0.01f);
                var bend = Mathf.Acos(Mathf.Clamp((l1 * l1 + len * len - l2 * l2) / (2 * l1 * len), -1, 1)) * Mathf.Rad2Deg;
                var thigh = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + bend;
                var knee = P[up] + DollPose.Rot(Vector2.right * l1, thigh);
                var shin = Mathf.Atan2(targets[k].y - knee.y, targets[k].x - knee.x) * Mathf.Rad2Deg;
                A[up] = thigh - rig.Rest[up];
                A[low] = shin - rig.Rest[low];
            }
            if (dirs != null)
                foreach (var kv in dirs)
                {
                    var i = rig.IndexOf(kv.Key);
                    if (i >= 0) A[i] = (float)kv.Value - rig.Rest[i];
                }
            // the feet stay flat on the ground as drawn in idle (their turn from the shin is not kept: the sole is)
            var w = rig.Weapon;
            var hand = rig.IndexOf("hand_near");
            if (w >= 0 && hand >= 0) A[w] = Dir(hand) + 90 + grip - rig.Rest[w];
            Sway();
            Hang();
            var lift = ground - LowestSole();
            hip.y += lift;
            Hang();
            UpdateHeadOver();
        }

        // Keep the baked feet, hips and chest. Raise the bow in the near fist and
        // draw the other hand back to the shoulder. Reattach every piece at its pin.
        internal void Bow(float aim, float draw)
        {
            if (rig.Weapon < 0) return;
            void At(int i, float degrees) => A[i] = degrees - rig.Rest[i];
            At(rig.Arm[0], Mathf.Lerp(-55,-5,aim));
            At(rig.Arm[1], Mathf.Lerp(24,12,aim));
            At(rig.Arm[2], Mathf.Lerp(9,2,aim));
            // The held bow has a quarter turn in the doll's weapon table.
            At(rig.Weapon, Mathf.Lerp(-17,0,aim));
            At(rig.Far[0], Mathf.Lerp(-74,-134,draw));
            At(rig.Far[1], Mathf.Lerp(40,69,draw));
            At(rig.Far[2], Mathf.Lerp(12,21,draw));
            Hang();
            UpdateHeadOver();
        }

        /// <summary>The leg pieces a stance's stride scales (the feet keep idle's turn, flat on the ground).</summary>
        public static readonly string[] StanceLegs = { "leg_near_upper", "leg_near_lower", "leg_far_upper", "leg_far_lower" };

        /// <summary>A piece's axis now as a direction (degrees, 0 forward, 90 up).</summary>
        public float Dir(int i) => A[i] + rig.Rest[i];

        float LowestSole()
        {
            var low = float.MaxValue;
            foreach (var name in DollStride.FootNames)
            {
                var f = rig.IndexOf(name);
                if (f >= 0) low = Mathf.Min(low, DollStride.Sole(rig, this, f));
            }
            return low;
        }

        /// <summary>A move's frame at time t (looped or held at its ends), two frames mixed: the baked pieces' angles.</summary>
        void Sample(DollMove m, float t, float[] into, out Vector2 hipAt, out float armW)
        {
            var stride = DollRig.FrameHead + rig.Baked;
            var count = m.frames.Length / stride;
            var f = (m.loop ? Mathf.Repeat(t, m.length) : Mathf.Clamp(t, 0, m.length)) * rig.Motion.fps;
            int f0 = Mathf.Clamp(Mathf.FloorToInt(f), 0, count - 1);
            int f1 = m.loop ? (f0 + 1) % count : Mathf.Min(f0 + 1, count - 1);
            var u = Mathf.Clamp01(f - f0);
            int o0 = f0 * stride, o1 = f1 * stride;
            var fr = m.frames;
            hipAt = new Vector2(Mathf.Lerp(fr[o0], fr[o1], u), Mathf.Lerp(fr[o0 + 1], fr[o1 + 1], u));
            armW = Mathf.Lerp(fr[o0 + 2], fr[o1 + 2], u);
            for (int i = 0; i < rig.Baked; i++)
            {
                var x = fr[o0 + DollRig.FrameHead + i];
                into[i] = x + Mathf.DeltaAngle(x, fr[o1 + DollRig.FrameHead + i]) * u;
            }
        }

        /// <summary>The far arm: the free arm's loop, carried by the chest, turned by the blow's share (armW).</summary>
        void FarArm(float armT)
        {
            var m = rig.Motion;
            var tr = m.arm;
            var k = rig.Far.Length;
            var count = tr.frames.Length / k;
            var f = Mathf.Repeat(armT, tr.length) * m.fps;
            int f0 = Mathf.Clamp(Mathf.FloorToInt(f), 0, count - 1), f1 = (f0 + 1) % count;
            var u = Mathf.Clamp01(f - f0);
            var chest = A[rig.Chest] + rig.Rest[rig.Chest];
            var turn = Mathf.Lerp(m.turnStand, m.turnAttack, ArmW);
            for (int j = 0; j < k; j++)
            {
                var x = tr.frames[f0 * k + j];
                var rel = x + Mathf.DeltaAngle(x, tr.frames[f1 * k + j]) * u;
                var i = rig.Far[j];
                A[i] = rel + chest + turn - rig.Rest[i];
            }
        }

        /// <summary>
        /// The worn extras (the robe's skirt): each turns with its parent plus its share of the mean turn of the pieces it
        /// swings with (the thighs) away from the parent's. In the rest pose they all sit as drawn, so it hangs as drawn.
        /// </summary>
        void Sway()
        {
            foreach (var i in rig.Swaying)
            {
                var q = rig.Parent[i];
                var with = rig.SwayWith[i];
                float sum = 0;
                for (int k = 0; k < with.Length; k++) sum += Mathf.DeltaAngle(A[q], A[with[k]]);
                A[i] = A[q] + (with.Length > 0 ? rig.SwayShare[i] * sum / with.Length : 0);
            }
        }

        void Hang()
        {
            var s = rig.Motion.scale;
            foreach (var i in rig.Solve)
            {
                var q = rig.Parent[i];
                if (q < 0) { P[i] = hip; continue; }
                var off = new Vector2(rig.At[i].x - rig.Pin[q].x, -(rig.At[i].y - rig.Pin[q].y)) * s;
                P[i] = P[q] + Rot(off, A[q]);
            }
        }

        /// <summary>The whole body moved up by `dy` texels after Solve (the rooms' run in the air: DollStride.Drop).</summary>
        public void Lift(float dy)
        {
            if (dy == 0) return;
            for (int i = 0; i < P.Length; i++) P[i].y += dy;
        }

        /// <summary>The near upper arm's raise from hanging along the chest (0) through forward (90) to straight up (180).</summary>
        public float NearRaise()
        {
            var r = Mathf.DeltaAngle(A[rig.Chest] + rig.Rest[rig.Chest] + 180, A[rig.NearUpper] + rig.Rest[rig.NearUpper]);
            return r < -90 ? r + 360 : r;
        }

        void UpdateHeadOver()
        {
            var grow = HeadOver ? FaceKeep : 0;
            var h = rig.Head;
            var over = false;
            for (int j = 0; j < rig.Arm.Length && !over; j++)
            {
                var i = rig.Arm[j];
                over = CrossesFace(P[i], A[i], rig.Pin[i], rig.Tip[i], ArmHalf[j], P[h], A[h], rig.Pin[h], rig.Motion.scale, grow);
            }
            HeadOver = over;
        }

        /// <summary>
        /// Whether a piece of the sword arm crosses the face grown by `grow` px: the piece's pin-to-tip axis on its
        /// drawing (`pin`, `tip`, px y down), `half` px either side, the piece's pin at `at` turned by `angle`; the head's
        /// pin at `headAt` turned by `headAngle` (picture texels and degrees, y up, `scale` texels per drawing px).
        /// Shared with the test tool's bake (DollTest), so both decide alike.
        /// </summary>
        public static bool CrossesFace(Vector2 at, float angle, Vector2 pin, Vector2 tip, float half,
            Vector2 headAt, float headAngle, Vector2 headPin, float scale, float grow)
        {
            float rx = FaceSize.x + half + grow, ry = FaceSize.y + half + grow;
            for (int k = 0; k <= 8; k++)
            {
                var d = Vector2.Lerp(pin, tip, k / 8f);
                var w = at + Rot(new Vector2((d.x - pin.x) * scale, (pin.y - d.y) * scale), angle);
                var v = Rot(w - headAt, -headAngle) / scale;
                float hx = v.x + headPin.x - FaceAt.x, hy = headPin.y - v.y - FaceAt.y;
                if (hx * hx / (rx * rx) + hy * hy / (ry * ry) <= 1) return true;
            }
            return false;
        }

        public static Vector2 Rot(Vector2 v, float deg)
        {
            var r = deg * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
