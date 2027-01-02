using System.Collections.Generic;
using Drakepg.Rules;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// A hero as he was drawn: loose pieces on one sheet, each with the pin it turns about, and where they hang on the body
    /// (Resources/Data/heroes.json: art/heroes/heroes.json with the outlines, heels and toes measured). Sheet px, y down.
    /// </summary>
    internal sealed class RoadDoll
    {
        /// <summary>The pieces, from back to front. The arm with the weapon is his own right one: nearest to us, over all the rest.</summary>
        public const int Back = 0, FarLeg = 1, Leg = 2, Body = 3, Head = 4, Arm = 5, Parts = 6;
        /// <summary>The mosquito's wings, behind all the rest: one piece, laid twice.</summary>
        public const int FarWing = 6, NearWing = 7, All = 8;
        static readonly string[] Names = { "back", "farLeg", "leg", "body", "head", "arm" }, Joints = { "tail", "farHip", "hip", "pin", "neck", "shoulder" };

        public sealed class Piece
        {
            /// <summary>Its box and its pin on the sheet. Everything after that is counted from the pin.</summary>
            public Rect Box;
            public Vector2 Pin;
            /// <summary>The corners of its outline; the weapon's tip and middle; the sole's heel, lowest point and toe.</summary>
            public Vector2[] Rim;
            public Vector2 Tip, Middle, Heel, Sole, Toe;
            /// <summary>Where it hangs, from the body's own pin (his hips).</summary>
            public Vector2 Joint;
        }

        public readonly Piece[] Of = new Piece[Parts];
        /// <summary>A second head, laughing (the hyena's): it stands in the head's place. Null: he has none.</summary>
        public readonly Piece Laugh;
        /// <summary>The mosquito's: his belly when there is something in it (it stands in the back's place), and a wing.</summary>
        public readonly Piece Full, Wing;
        /// <summary>The llama's body without his wool: it stands in the body's place, and all the rest hangs on it at the same spots.</summary>
        public readonly Piece Bare;
        /// <summary>The whole figure, and how high his hips are over the road when he stands.</summary>
        public readonly float Tall, Hips;

        RoadDoll(JToken t)
        {
            Tall = (float)t["tall"];
            Vector2 At(JToken p, Vector2 from) => p == null ? Vector2.zero : new Vector2((float)p[0], (float)p[1]) - from;
            var body = t["body"];
            var hips = At(body["pin"], Vector2.zero);
            Piece Read(JToken p, string joint)
            {
                if (p == null) return null;
                var pin = At(p["pin"], Vector2.zero);
                var rim = new List<Vector2>();
                foreach (var c in p["rim"]) rim.Add(At(c, pin));
                return new Piece
                {
                    Box = new Rect((float)p["rect"][0], (float)p["rect"][1], (float)p["rect"][2], (float)p["rect"][3]), Pin = pin, Rim = rim.ToArray(),
                    Tip = At(p["tip"], pin), Middle = At(p["middle"], pin), Heel = At(p["heel"], pin), Sole = At(p["sole"], pin), Toe = At(p["toe"], pin),
                    Joint = At(body[joint], hips)
                };
            }
            for (int i = 0; i < Parts; i++) Of[i] = Read(t[Names[i]], Joints[i]);
            Laugh = Read(t["laugh"], Joints[Head]);
            Full = Read(t["full"], Joints[Back]);
            Wing = Read(t["wing"], "wing");
            Bare = Read(t["bare"], Joints[Body]);
            Hips = Mathf.Max(Of[Leg].Sole.y + Of[Leg].Joint.y, Of[FarLeg].Sole.y + Of[FarLeg].Joint.y);
        }

        public static Dictionary<string, RoadDoll> Read(string json)
        {
            var all = new Dictionary<string, RoadDoll>();
            foreach (var kv in JObject.Parse(json)) all[kv.Key] = new RoadDoll(kv.Value);
            return all;
        }
    }

    /// <summary>
    /// How a hero's pieces stand on the road right now: only sums, RoadBody draws them. Places are px from the spot he stands on
    /// (x to the right, y down, the road at 0), turns are degrees clockwise. His feet go by the ground he covers: one stands
    /// still on its own spot and rolls from heel to toe under him while the other comes past it, so no sole ever slides. What his
    /// arm does comes from the rules (RoadUnit.Gather and Strike).
    /// </summary>
    internal sealed class RoadPose
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8, Hyena = 10, Hare = 11, Mosquito = RoadFight.Mosquito, Llama = RoadFight.Llama;
        /// <summary>px his hip goes on over a flat foot before the foot begins to roll.</summary>
        const float Flat = 3.5f;

        /// <summary>How he holds himself: the arm's turn and the body's, px the hips go forward and down, how big the weapon is.</summary>
        struct Move
        {
            public float Arm, Lean, X, Down, Big;
            public Move(float arm, float lean, float x, float down = 0, float big = 1) { Arm = arm; Lean = lean; X = x; Down = down; Big = big; }
            public static Move operator +(Move a, Move b) => new Move(a.Arm + b.Arm, a.Lean + b.Lean, a.X + b.X, a.Down + b.Down, a.Big + b.Big);
            public static Move operator *(Move a, float s) => new Move(a.Arm * s, a.Lean * s, a.X * s, a.Down * s, a.Big * s);
            public static Move Mix(Move a, Move b, float u) => a * (1 - u) + b * u;
        }

        sealed class Foot
        {
            public RoadDoll.Piece Of;
            public int Part;
            /// <summary>Where on the road it stands, how far his hip is past that, where the hip is with nothing going on.</summary>
            public double Spot;
            public float Past, Home;
            /// <summary>In the air: how much of its way is done, and how it left.</summary>
            public float Way, Turn0, Slip0, Lift0;
            public float Turn, Slip, Lift;
        }

        readonly RoadDoll doll;
        readonly int kind;
        readonly float phase, unit;
        readonly Foot[] feet;
        /// <summary>His height, px.</summary>
        public readonly float Tall;
        /// <summary>How high he hops, px.</summary>
        public float Up { get; private set; }
        /// <summary>So much of that is for joy: they have won.</summary>
        public float Hop { get; private set; }

        readonly Vector2[] at = new Vector2[RoadDoll.All];
        readonly float[] turn = new float[RoadDoll.All], size = new float[RoadDoll.All];
        double walked = -1;
        float time, still = 1, pace, go, run, step, swing, rise, shove, chin;
        // Which foot is in the air (-1: none), and whether it only comes home because he has stopped.
        int air = -1;
        bool home, anew;
        Move shown, carry;
        /// <summary>Ram with the chain: what hangs on it is not swung through the road.</summary>
        bool hooked;
        /// <summary>Stone holds the hockey stick: long and light, its blade belongs on the road before him.</summary>
        bool stick;
        float cut;
        RoadAct doing;
        double doneAt;
        MaskClimbScreen.Spring tail;

        public RoadPose(RoadDoll doll, int kind, int seat)
        {
            this.doll = doll;
            this.kind = kind;
            phase = seat * 1.9f;
            Tall = kind == Stone ? 214 : kind == Ram ? 206 : 200;
            unit = Tall / doll.Tall;
            feet = new[] { new Foot { Part = RoadDoll.Leg }, new Foot { Part = RoadDoll.FarLeg } };
            foreach (var f in feet) f.Of = doll.Of[f.Part];
            shown = Rest(0);
        }

        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        static Vector2 Turned(Vector2 p, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
        }

        // --- What he does with his weapon ---

        /// <summary>0: his own blow, 1 to 3 the skill of so many blocks; anything bigger looks like three.</summary>
        static int Big(RoadAct act, int size) => act == RoadAct.Skill ? Mathf.Clamp(size, 1, 3) : 0;

        /// <summary>He stands (0) or walks (1).</summary>
        Move Rest(float walks) => stick ? new Move(Meets(new Move(0, 0, 0)) - 2 - 5 * walks, 0, 0) : kind == Stone ? new Move(-7 + 4 * walks, 0, 0) : kind == Hare ? new Move(HareArm, 0, 0) : new Move(0, 0, 0);

        /// <summary>In the town and on a card he stands in a way of his own (2026-12-25; all six with one arm straight ahead looked like stickers in a row):
        /// Ranger's bow and Ram's axe low, Stone's hammer down on the ground, Frost's sword, Fire's torch and Thorn's staff up. Chest out and chin up, for with
        /// both hanging they looked beaten. 0 to 1; it goes while he walks.</summary>
        public float Resting;
        /// <summary>So far down he holds it then, with this weapon (less than 0: up); his body leans back a little, his head more.</summary>
        static float Holds(int kind, int arm) => kind == Stone ? arm == 3 ? 0 : arm > 0 ? 60 : 62 : kind == Ram ? arm == 1 ? 22 : 46 : kind == Frost ? arm == 1 ? -18 : -22 : kind == Fire ? arm == 1 ? -8 : -18 : kind == Thorn ? arm > 0 ? 22 : -16 : kind == Hyena ? arm > 0 ? 4 : 12 : kind == Hare ? HareArm : kind == Llama ? arm == 1 ? 8 : 14 : arm == 1 ? 42 : 46;
        static float Proud(int kind) => kind == Ram || kind == Fire ? -5 : kind == Stone ? -1 : -3;
        static float Chin(int kind) => kind == Stone || kind == Hare ? 0 : kind == Fire ? -6 : -5;

        /// <summary>The weapon raised for a blow of this size (0: his own, 1 to 3 the skill).</summary>
        Move High(int n)
        {
            if (kind == Stone) return n == 0 ? new Move(-74, -8, -7) : new Move(-76 - 2 * n, -7 - 1.5f * n, -6 - 2 * n, 0, 1 + .11f * n);
            if (kind == Fire) return n == 0 ? new Move(-36, -6, -5) : new Move(-38 - 5 * n, -6 - 2 * n, -5 - 2 * n, n, 1 + .09f * n);
            if (kind == Ram) return new Move(-66, -8, -7);
            if (kind == Frost) return new Move(-52, -7, -6);
            if (kind == Thorn) return new Move(-32, -6, -5);
            // The hyena: a flick of the brush, or a big swing with it over his head.
            if (kind == Hyena) return n == 0 ? new Move(-34, -5, -4) : new Move(-86 - 6 * n, -8 - 2 * n, -6 - 2 * n, n, 1 + .06f * n);
            // The llama spits: he draws himself back, and what he holds has nothing to do with it.
            if (kind == Llama) return new Move(-5, -7, -6);
            return n == 0 ? new Move(2, -2, -1) : new Move(2, -3 - n, -2 - n, n, 1 + .08f * n);
        }

        /// <summary>And where that blow lands: the hammer on them, or with the skill on the road; the staff thrust forward; he leans
        /// back out of the shot, the bow stays level.</summary>
        Move Low(int n)
        {
            if (kind == Stone)
            {
                if (n == 0 && !stick) return new Move(40, 12, 9, 4);
                var m = n == 0 ? new Move(0, 12, 9, 4) : new Move(0, 11 + 2 * n, 8 + 2 * n, 6 + 1.5f * n, 1 + .11f * n);
                m.Arm = Meets(m);
                return m;
            }
            // He goes in head first, the axe held back; Frost's sword and Thorn's staff go down to the road.
            if (kind == Ram) return n == 0 ? new Move(hooked ? 14 : 44, 12, 9, hooked ? 0 : 4) : new Move(-20 - 4 * n, 22 + 2 * n, 10, 7 + n, 1 + .05f * n);
            if (kind == Frost) return n == 0 ? new Move(40, 12, 10, 3) : new Move(52 + 3 * n, 10 + 2 * n, 9 + 2 * n, 5 + n, 1 + .09f * n);
            if (kind == Thorn) return n == 0 ? new Move(24, 10, 9, 2) : new Move(44 + 3 * n, 9 + 2 * n, 8 + 2 * n, 5 + n, 1 + .09f * n);
            if (kind == Hyena) return n == 0 ? new Move(24, 8, 8, 2) : new Move(40 + 4 * n, 13 + 2 * n, 10 + 2 * n, 5 + n, 1 + .06f * n);
            if (kind == Fire) return n == 0 ? new Move(22, 10, 9, 2) : new Move(24 + n, 10 + 2 * n, 9 + 2 * n, 2 + n, 1 + .09f * n);
            if (kind == Llama) return new Move(5, 9, 8, 1);
            return n == 0 ? new Move(-3, -8, -6) : new Move(-3 - n, -9 - 3 * n, -7 - 2 * n, n, 1 + .08f * n);
        }

        /// <summary>How far down the arm turns until the hammer's face is on the road (his fist a little nearer to us).</summary>
        float Meets(Move m)
        {
            var arm = doll.Of[RoadDoll.Arm];
            float high = (doll.Hips - Turned(arm.Joint, m.Lean).y) * unit - m.Down;
            return (Mathf.Asin(Mathf.Clamp01(high / (arm.Tip.magnitude * unit * m.Big))) - Mathf.Atan2(arm.Tip.y, arm.Tip.x)) * Mathf.Rad2Deg;
        }

        /// <summary>Where the weapon's tip is when his blow of this size lands (0: his own).</summary>
        public Vector2 Lands(int n)
        {
            var m = Low(Mathf.Clamp(n, 0, 3));
            var arm = doll.Of[RoadDoll.Arm];
            var p = new Vector2(m.X, m.Down - doll.Hips * unit) + Turned(arm.Joint, m.Lean) * unit + Turned(arm.Tip, m.Arm) * (unit * m.Big);
            return new Vector2(p.x, Mathf.Min(0, p.y));
        }

        /// <summary>A block of a second weapon goes by what is thrown (Rules/RoadArms.cs): out with the chain or the line, then he hauls; Thorn shakes the
        /// seeds out of his bag; Stone flicks his pan up, as one tosses a pancake; the llama lets his wool fly. Null: the others swing theirs like any blow.</summary>
        Move? Throws(RoadUnit of, Move rest)
        {
            float t = (float)of.T, big = 1 + .05f * of.Size;
            Move Between(Move a, Move b, float from, float to) => Move.Mix(a, b, Smooth(from, to, t));
            if (kind == Ram)
            {
                // Thrown with the whole arm; then he leans back into it, until they are there.
                const float back = (float)(RoadHook.Out + RoadHook.Back);
                Move out_ = new Move(8, 13, 12, 1, big), pull = new Move(-38, -13, -12, 5, big);
                return t < back ? Between(out_, pull, (float)RoadHook.Out * .8f, (float)RoadHook.Out + .12f) : Between(pull, rest, back, (float)of.Tail);
            }
            if (kind == Frost)
            {
                // Out with the line, up with the rod, and down with him.
                const float up = .20f, down = (float)RoadCatch.Time;
                Move out_ = new Move(34, 11, 10, 3, big), heave = new Move(-58, -12, -10, 0, big), slam = new Move(46, 14, 12, 6, big);
                return t < up ? Between(out_, heave, (float)RoadCatch.Bites, up) : t < down ? Between(heave, slam, up + .05f, down) : Between(slam, rest, down + .03f, (float)of.Tail);
            }
            if (stick)
            {
                // A slap shot: the blade is on the road as he is pressed, through, and far up before him; then he brings it down again.
                int n = Mathf.Min(of.Size, 3);
                Move hit = Low(n), through = new Move(-46 - 6 * n, 9 + 2 * n, 9 + 2 * n, 3, 1 + .05f * n);
                return t < .17f ? Between(hit, through, .03f, .12f) : Between(through, rest, .22f, Mathf.Max(.42f, (float)of.Tail));
            }
            if (kind == Stone && of.Arm == 2)
            {
                // Low already as he is pressed, up out of the knees at once; there it waits for a blink, and he brings it down again.
                Move dip = new Move(46, 9 + of.Size, 8, 7, big), flick = new Move(-58 - 4 * of.Size, -9 - of.Size, -7, -2, big + .05f * of.Size);
                return t < .16f ? Between(dip, flick, .015f, .10f) : Between(flick, rest, .22f, Mathf.Max(.4f, (float)of.Tail));
            }
            if (kind == Hyena)
            {
                int n = Mathf.Min(of.Size, 3);
                // His box, or the dartboard: from below out of the whole arm, up and off.
                if (of.Arm > 0 && of.Size < RoadFight.Round)
                {
                    Move under = new Move(20, 4, 2, 3, big), off = new Move(-46 - 3 * n, 10 + n, 12, 0, big);
                    return t < .14f ? Between(under, off, .01f, .09f) : Between(off, rest, .18f, Mathf.Max(.40f, (float)of.Tail));
                }
                // The brush: up from the road in one big swing, the poster flies off it, and over his head it stays for a blink.
                Move low = new Move(30 + 3 * n, 8 + 2 * n, 8 + n, 3 + n, big), over = new Move(-86 - 2 * n, -8 - 2 * n, -5 - 2 * n, 0, big);
                return t < .16f ? Between(low, over, .02f, .11f) : Between(over, rest, .20f + .02f * n, Mathf.Max(.42f, (float)of.Tail));
            }
            if (kind == Llama)
            {
                int n = Mathf.Min(of.Size, 3);
                big = 1 + .05f * n;
                float ends = Mathf.Max(.42f, (float)of.Tail);
                if (of.Size == RoadFight.Round)
                {
                    // All the wool he has goes up along the needle: down into it once, and far out before him he lets it run. (High over his head the ball sat on his mop like one of his own hats.)
                    Move into = new Move(26, 10, 4, 7, big), high = new Move(-2, -11, -2, -2, big + .10f);
                    return t < .5f ? Between(into, high, .02f, .12f) : Between(high, rest, .5f, .5f + ends);
                }
                // The scarf goes round once over his head and out, as one throws a lasso; the needle comes down from over his shoulder, and the ball runs off it.
                Move over = new Move(-66 - 4 * n, -8 - 2 * n, -6 - 2 * n, 0, big), down = of.Arm == 1 ? new Move(5 + 2 * n, 11 + 2 * n, 10 + 2 * n, 3 + n, big) : new Move(13 + 4 * n, 10 + 2 * n, 9 + 2 * n, 3 + n, big);
                return t < .15f ? Between(over, down, .01f, .10f) : Between(down, rest, .19f, ends);
            }
            if (kind == Thorn) return Between(new Move(26, 9 + of.Size, 9 + of.Size, 2, big), rest, .08f, (float)of.Tail);
            return null;
        }

        Move Now(float dt, RoadUnit of, float lit, float cheer, float walks)
        {
            hooked = kind == Ram && of.Arm == 1;
            boxed = kind == Hyena && of.Arm > 0;
            stick = kind == Stone && of.Arm == 3;
            var m = Rest(walks);
            float rests = Resting * (1 - walks);
            chin = Chin(kind) * rests;
            m.Arm = Mathf.Lerp(m.Arm, Holds(kind, of.Arm), rests);
            m.Lean += Proud(kind) * rests;
            m.Arm -= (kind == Stone ? 6 : kind == Fire ? 9 : 5) * lit;
            if (cheer > 0)
            {
                // Up with every hop, down again on the road, so that his face is seen.
                float hop = Mathf.Sin(cheer * 6.5f + phase);
                hop *= hop;
                m = Move.Mix(m, new Move(Mathf.Lerp(kind == Stone ? -10 : 0, kind == Stone ? -72 : kind == Fire ? -42 : -20, hop), -4 * hop, 0, 0, 1 + .06f * hop), Smooth(0, .4f, cheer));
            }
            drawn = spat = 0;
            // (The hare goes by his leap.)
            if (of.Doing != RoadAct.None && kind != Hare)
            {
                // He raises it, and the last third of that is the blow: it lands as the rules count it, then he comes back.
                float g = (float)of.Gather, s = (float)of.Strike, q = Mathf.Clamp01((g - .64f) / .36f), hit = of.Struck ? s * s * (3 - 2 * s) : q * q, raise = Smooth(0, .56f, g) * (1 - hit);
                int n = Big(of.Doing, of.Size);
                if (of.Doing == RoadAct.Blow) (drawn, spat) = (raise, hit);
                m = (of.Arm > 0 && of.Size < RoadFight.Round || kind == Hyena || kind == Llama) && of.Doing == RoadAct.Skill && Throws(of, m) is Move throws ? throws : m * (1 - raise - hit) + High(n) * raise + Low(n) * hit;
            }
            // Cut short by the next one: he goes on from where he is.
            if (of.Doing != doing || of.T < doneAt) { carry = shown + m * -1; cut = 1; }
            doing = of.Doing;
            doneAt = of.T;
            cut = Mathf.MoveTowards(cut, 0, dt / .08f);
            return shown = m + carry * Smooth(0, 1, cut);
        }

        // --- One frame ---

        /// <summary>`x`: where he is, `ways`: px he has gone so far; `put`: he was put somewhere else, he did not go there; `leap`: px he is
        /// up in a leap. `lit`: the pointer is on his block; `cheer`: seconds he has been hopping; `push`, `tilt`, `pop`: what a blow does to
        /// him, px, degrees, part of his size.</summary>
        public void Step(float dt, RoadUnit of, double x, double ways, bool put, float leap, float lit, float cheer, float push, float tilt, float pop)
        {
            time += dt;
            if (fallen > 0) { Lie(dt); return; }
            shove = push;
            // Brought back (Rise): he may stand somewhere else than where he fell.
            bool raised = walked < 0;
            float moved = raised ? 0 : Mathf.Max(0, (float)(ways - walked));
            walked = ways;
            still = moved > .001f ? 0 : still + dt;
            if (dt > 0) pace = Mathf.MoveTowards(pace, moved / dt, 1500 * dt);
            go = Mathf.MoveTowards(go, still < .05f ? 1 : 0, dt * 6);
            run = Smooth(195, 330, pace);
            float walks = Smooth(0, 1, go), k = unit * (1 + .05f * lit + pop);
            // He sways with every step; one broken off lets go of it softly.
            swing = Mathf.MoveTowards(swing, Mathf.Sin(step * Mathf.PI) * walks, 25 * dt);
            rise = Mathf.MoveTowards(rise, Mathf.Abs(Mathf.Sin(step * Mathf.PI)) * walks, 25 * dt);
            float breath = Mathf.Sin(time * (2.1f + .12f * phase) + phase) * (1 - walks);
            Hop = cheer > 0 ? Mathf.Abs(Mathf.Sin(cheer * 6.5f + phase)) * 32 * Smooth(0, .4f, cheer) : 0;
            Up = leap + Hop;
            // (He has no feet on the road to go by.)
            if (kind == Mosquito) { Hovers(dt, of, lit, cheer, push, tilt, walks, k); return; }
            // Where he comes down his feet stand anew.
            anew = put || raised || leap > 0 || anew && Up > 0;

            Bare = of.Shorn > 0;
            var m = Now(dt, of, lit, cheer, walks);
            up = of.Ears > 0 && !Unaware || of.Leap != null;
            Laughing(dt, cheer, walks, ref m, out float shakes, out float nods);
            float lean = m.Lean + (4 + 5 * run) * walks + 1.4f * swing - tilt + .4f * breath;
            // Lowest when a foot comes down, highest when the other goes past it.
            float bob = (2.6f + 2 * run) * walks - (4 + 3 * run) * rise + .8f * breath + shakes;
            var hips = new Vector2(push + m.X, m.Down + bob - doll.Hips * k - Up);
            hips.y += Walk(dt, moved, still < .05f, x, hips, lean, k);
            Set(RoadDoll.Body, hips, lean, k);
            // (Laughing he shakes, his head a little more than the rest.)
            Vector2 Joint(int part) => hips + Turned(doll.Of[part].Joint, lean) * k - (part == RoadDoll.Head ? new Vector2(0, 1.2f * Mathf.Abs(shakes)) : Vector2.zero);
            // Ram goes in with his horns.
            Set(RoadDoll.Head, Joint(RoadDoll.Head), .45f * lean + chin + (kind == Ram ? 1.1f * Mathf.Max(0, m.Lean - 12) : 0) + .5f * breath - .8f * swing + nods, k);
            Set(RoadDoll.Arm, Joint(RoadDoll.Arm), m.Arm + 3 * swing - .6f * tilt + Mathf.Sin(time * (2.1f + .12f * phase) + phase - .7f) * (1 - walks), k * m.Big);
            if (doll.Of[RoadDoll.Back] != null)
                Set(RoadDoll.Back, Joint(RoadDoll.Back), .5f * lean + tail.Step(dt, -.5f * lean - 4 * walks * (1 + run) + Mathf.Sin(time * 2.7f + phase) * (2 + walks), 10, .45f), k);
        }

        // --- He laughs (the hyena) ---

        /// <summary>At ease he giggles in bursts: every so many seconds, so long, so many shakes a second; px his shoulders go, degrees his head nods.</summary>
        const float GiggleEvery = 2.7f, GiggleLasts = .85f, GiggleShakes = 6.5f, GigglePx = 2.6f, GiggleNod = 3.2f;
        /// <summary>He roars: bent over so far, degrees, to and fro by so much so many times a second; how far his knees give, px; his head up so that one sees his face; his arm
        /// down; shakes a second, px, degrees.</summary>
        const float LaughLean = 23, LaughRocks = 7, LaughBeat = 1.1f, LaughDown = 11, LaughChin = -15, LaughArm = 26, LaughShakes = 7.5f, LaughPx = 4, LaughNod = 6;
        float laugh, laughs;
        bool boxed;

        /// <summary>So many seconds from now he laughs at them.</summary>
        public void Laugh(float seconds) => laugh = Mathf.Max(laugh, seconds);
        /// <summary>His laughing head is to be seen.</summary>
        public bool Laughs { get; private set; }

        void Laughing(float dt, float cheer, float walks, ref Move m, out float shakes, out float nods)
        {
            shakes = nods = 0;
            if (kind == Hare) { Dozing(dt, cheer, walks, ref m, out nods); return; }
            if (kind == Llama) { Chewing(out nods); return; }
            if (kind != Hyena) return;
            laugh = Mathf.Max(0, laugh - dt);
            laughs = Mathf.MoveTowards(laughs, laugh > 0 ? 1 : 0, dt * 8);
            Laughs = laughs > .3f || cheer > 0;
            // While he throws or strikes his arm and his back do that; going on he bends less.
            float l = laughs * laughs * (3 - 2 * laughs), bent = l * (doing == RoadAct.None ? 1 : .35f) * (1 - .55f * walks);
            m.Lean += bent * (LaughLean + LaughRocks * Mathf.Sin(time * LaughBeat * Mathf.PI * 2));
            m.Down += bent * LaughDown;
            // (With the box in his hand he lets it hang, or it would be in the road.)
            m.Arm += bent * (boxed ? -LaughArm * .3f : LaughArm);
            float roar = Mathf.Sin(time * LaughShakes * Mathf.PI * 2);
            shakes = l * LaughPx * roar;
            nods = l * (LaughNod * roar) + bent * LaughChin;
            if (l >= 1) return;
            float t = Mathf.Repeat(time + phase * .7f, GiggleEvery), g = (1 - l) * Smooth(0, .10f, t) * (1 - Smooth(GiggleLasts - .25f, GiggleLasts, t)), beat = Mathf.Sin(t * GiggleShakes * Mathf.PI * 2);
            shakes += g * GigglePx * beat * (1 - .5f * walks);
            nods += g * (GiggleNod * beat - 2);
        }

        // --- He chews (the llama) ---

        /// <summary>So many times a second, so many degrees up and down; after so many seconds he stops for a while and looks as if he had thought of something.</summary>
        const float Chews = 1.5f, ChewNod = 1.6f, ChewFor = 4.6f, ChewRests = .8f;
        /// <summary>He spits: so far his head goes back first, and then out, degrees.</summary>
        const float SpitBack = -13, SpitOut = 11;
        float drawn, spat;
        /// <summary>His wool is off (RoadUnit.Shorn): one sees his other body.</summary>
        public bool Bare { get; private set; }

        /// <summary>Whatever happens to him, he chews: struck, shorn, or while thirty of them fly through the air. Only to spit he takes a moment off.</summary>
        void Chewing(out float nods)
        {
            float t = Mathf.Repeat(time + phase * .7f, ChewFor + ChewRests) * Chews;
            bool rests = t > ChewFor * Chews;
            Laughs = spat > .3f || drawn <= 0 && !rests && Mathf.Repeat(t, 1) > .5f;
            nods = (rests ? 0 : ChewNod * Mathf.Sin(t * Mathf.PI * 2)) * (1 - drawn) + SpitBack * drawn + SpitOut * spat;
        }

        // --- He dozes (the hare) ---

        /// <summary>His arm at rest: a little up, or the wet stamp would be in the road. On the stamp it is as high as its knob.</summary>
        const float HareArm = -4, RideArm = -19;
        /// <summary>His head sinks and comes up with a start every so many seconds, so many degrees; so long he takes to be awake, and to be asleep again.</summary>
        const float NodEvery = 3.1f, NodDeep = 11, WakesIn = .06f, DozesIn = .3f;
        float awake;
        bool up;
        /// <summary>He is called, but what wakes him has not hit him yet (RoadFxHare.cs): he sleeps on. And that he sleeps.</summary>
        public bool Unaware;
        public bool Sleeps => kind == Hare && fallen <= 0 && awake <= .4f;
        MaskClimbScreen.Spring start;
        /// <summary>The hare: how far he stands up on his stamp, 0 to 1; whether he goes up with it (-1) or comes down (1).</summary>
        public float Rides, Falls;

        /// <summary>He sleeps on his feet, and walks so. Called, his ears are up at once: that is his other head (Laughs).</summary>
        void Dozing(float dt, float cheer, float walks, ref Move m, out float nods)
        {
            bool wakes = up || cheer > 0;
            awake = Mathf.MoveTowards(awake, wakes ? 1 : 0, dt / (wakes ? WakesIn : DozesIn));
            bool was = Laughs;
            Laughs = awake > .4f;
            if (Laughs && !was) start.Speed -= 620;
            float asleep = 1 - awake, t = Mathf.Repeat(time + phase, NodEvery) / NodEvery, sinks = t < .86f ? Smooth(0, .86f, t) : 1 - Smooth(.86f, 1, t);
            nods = start.Step(dt, 0, 26, .34f) + asleep * (2 + NodDeep * sinks);
            // Going along he sways like one who walks in his sleep.
            m.Lean += asleep * (1.5f * Mathf.Sin(time * 1.15f + phase) + 2 * walks);
            // Up he leans back, down he leans over it.
            if (Rides > 0) m = Move.Mix(m, new Move(RideArm, 7 * Falls, 0), Rides);
        }

        // --- He flies (the mosquito) ---

        /// <summary>How he holds himself in the air: every turn as it is seen, not one on top of the other.</summary>
        struct Held
        {
            public float Arm, Lean, Head, Back, Leg, Far, Near, Wide;
            public Held(float arm, float lean, float head, float back, float leg, float far, float near, float wide) { Arm = arm; Lean = lean; Head = head; Back = back; Leg = leg; Far = far; Near = near; Wide = wide; }
            public static Held Mix(Held a, Held b, float u)
            {
                if (u <= 0) return a;
                float M(float x, float y) => x + (y - x) * u;
                return new Held(M(a.Arm, b.Arm), M(a.Lean, b.Lean), M(a.Head, b.Head), M(a.Back, b.Back), M(a.Leg, b.Leg), M(a.Far, b.Far), M(a.Near, b.Near), M(a.Wide, b.Wide));
            }
        }
        // (As scripts/climb_mosquito.py has tried them, WAYS. The straw stands upright in his fist: with it he does not point ahead.)
        static readonly Held Idle = new Held(0, 0, 0, 0, 13, -7, 12, -20), Ahead = new Held(12, 32, 12, 50, 60, 46, 55, 28), Out = new Held(-10, -15, -7, -15, -16, -34, -24, -54),
            Thrusts = new Held(0, 20, 9, 22, 52, 30, 48, 18), Raised = new Held(-70, -6, -7, -4, 18, -4, 14, -26), Seated = new Held(0, 0, 0, 26, -66, -78, -6, -34);
        /// <summary>Wing beats a second at rest and on his way, and so many degrees to each side; how small his belly begins.</summary>
        const float Beats = 12, BeatsFast = 16, Beaten = 24, Least = .33f;

        /// <summary>What RoadFly has him do, each 0 to 1: on his way ahead, and back again; his rapier in one of them (so many degrees down); up (his swarm goes off); he sits on its head.</summary>
        public float Goes, Leaves, Stabs, Aim, Raises, Sits;
        /// <summary>He comes down on it from above, head first, 0 to 1: his body leans so much more, and his picture hangs so many px lower, or the point of his rapier would leave it.</summary>
        public float Dive;
        const float DiveLean = 28, DiveHangs = 64;
        float round;
        MaskClimbScreen.Spring belly;
        /// <summary>His round belly is to be seen, not the thin one.</summary>
        public bool Round => round > .05f;

        /// <summary>His shoulder as he stabs, and the tip of his rapier with the arm turned so, px from the road under him.</summary>
        public Vector2 Shoulder => new Vector2(0, -doll.Hips * unit) + Turned(doll.Of[RoadDoll.Arm].Joint, Thrusts.Lean + DiveLean * Dive) * unit;
        public Vector2 Points(float arm) => Shoulder + Turned(doll.Of[RoadDoll.Arm].Tip, arm) * unit;
        /// <summary>So many degrees his arm goes down until the tip is `down` px under his shoulder. Beside one of them he holds it no steeper than this, from above up to `most`.</summary>
        public float Dips(float down, float most = Beside)
        {
            var tip = doll.Of[RoadDoll.Arm].Tip;
            return Mathf.Clamp((Mathf.Asin(Mathf.Clamp(down / (tip.magnitude * unit), -1, 1)) - Mathf.Atan2(tip.y, tip.x)) * Mathf.Rad2Deg, -14, most);
        }
        /// <summary>The same until the tip is no more than `ahead` px past the spot under him.</summary>
        public float Steep(float ahead)
        {
            var tip = doll.Of[RoadDoll.Arm].Tip;
            return (Mathf.Acos(Mathf.Clamp((ahead - Shoulder.x) / (tip.magnitude * unit), Steepest, 1)) - Mathf.Atan2(tip.y, tip.x)) * Mathf.Rad2Deg;
        }
        public const float Beside = 38, Above = 82;
        const float Steepest = .14f;

        void Hovers(float dt, RoadUnit of, float lit, float cheer, float push, float tilt, float walks, float k)
        {
            bool straw = of.Arm == 1;
            float idle = 1 - Mathf.Max(Goes, Mathf.Max(Leaves, Mathf.Max(Stabs, Sits))), rests = Resting * (1 - walks);
            var m = Idle;
            // At ease he has the point of his rapier down before him, as others lean on a stick. (The straw stands on its own end.)
            m.Arm = (straw ? 0 : 24) * rests - 5 * lit;
            m.Lean = -3 * rests;
            m.Head = -4 * rests;
            // Going along with the others he lies on the air a little, running more.
            m = Held.Mix(m, Ahead, (.24f + .22f * run) * walks);
            m = Held.Mix(m, Ahead, Goes);
            m = Held.Mix(m, Out, Leaves);
            var stab = Thrusts;
            stab.Arm = Aim;
            stab.Lean += DiveLean * Dive;
            stab.Head += 14 * Dive;
            stab.Leg += 18 * Dive;
            stab.Far += 24 * Dive;
            m = Held.Mix(m, stab, Stabs);
            m = Held.Mix(m, Raised, Mathf.Max(Raises, cheer > 0 ? Smooth(0, .3f, cheer) : 0));
            m = Held.Mix(m, Seated, Sits);
            if (straw) m.Arm *= 1 - .7f * Goes;
            // His legs dangle, a little later than the rest of him.
            float sway = Mathf.Sin(time * 2.3f + phase), late = Mathf.Sin(time * 2.3f + phase - .9f);
            m.Lean += idle * 1.6f * sway - tilt;
            m.Head += idle * 1.4f * Mathf.Sin(time * 1.7f + phase) - .4f * tilt;
            m.Leg += 4 * late * (1 - Sits);
            m.Far += 5 * Mathf.Sin(time * 2.3f + phase - 1.5f) * (1 - Sits);
            if (Raises < .5f) m.Arm += idle * 1.8f * late;
            // What he has drunk makes him round, and it wobbles.
            float full = belly.Step(dt, (float)of.Full, 13, .32f);
            round = dt > 0 ? Mathf.Clamp(full, 0, 1.12f) : (float)of.Full;
            laugh = Mathf.Max(0, laugh - dt);
            Laughs = laugh > 0 || cheer > 0 || Sits > .5f;
            // A drinker nods with every gulp.
            float gulps = Sits * Mathf.Sin(time * 34);

            var hips = new Vector2(push, .8f * gulps - doll.Hips * k - Up);
            Set(RoadDoll.Body, hips, m.Lean, k);
            Vector2 Joint(RoadDoll.Piece p) => hips + Turned(p.Joint, m.Lean) * k;
            Set(RoadDoll.Head, Joint(doll.Of[RoadDoll.Head]) + new Vector2(0, 1.6f * gulps), m.Head + 2 * gulps, k);
            Set(RoadDoll.Arm, Joint(doll.Of[RoadDoll.Arm]), m.Arm, k);
            Set(RoadDoll.Leg, Joint(doll.Of[RoadDoll.Leg]), m.Leg, k);
            Set(RoadDoll.FarLeg, Joint(doll.Of[RoadDoll.FarLeg]), m.Far, k);
            // (Full it is heavy: it hangs, and swings after him.)
            float heavy = Mathf.Clamp01(round);
            Set(RoadDoll.Back, Joint(doll.Of[RoadDoll.Back]), tail.Step(dt, m.Back * (1 - .5f * heavy) + 3 * sway, 9, .4f), k * Swells);
            Wings(dt * Mathf.Lerp(Beats, BeatsFast, Mathf.Max(Goes, Mathf.Max(Stabs, Leaves))) * (1 - .4f * Sits), hips, m.Lean, m.Near, m.Wide, k);
        }

        /// <summary>So big the belly is that is drawn, part of its picture.</summary>
        float Swells => Round ? Mathf.LerpUnclamped(Least, 1, round) : 1;

        // How far the beat has come: it gets faster and slower without a jerk.
        float beat;
        void Wings(float goes, Vector2 hips, float lean, float near, float far, float k)
        {
            if (doll.Wing == null) return;
            beat = Mathf.Repeat(beat + goes, 1);
            var pin = hips + Turned(doll.Wing.Joint, lean) * k;
            float up = Mathf.Sin(beat * Mathf.PI * 2);
            Set(RoadDoll.NearWing, pin, near + Beaten * up, k);
            Set(RoadDoll.FarWing, pin, far + Beaten * .9f * up, k);
        }

        void Set(int part, Vector2 where, float turned, float big) { at[part] = where; turn[part] = turned; size[part] = big; }

        // --- His feet ---

        /// <summary>How low the sole is under the pin with the leg turned so, sheet px.</summary>
        static float Under(RoadDoll.Piece p, float turned) => Mathf.Max(Turned(p.Sole, turned).y, Mathf.Max(Turned(p.Heel, turned).y, Turned(p.Toe, turned).y));

        /// <summary>The leg over a foot that stands: his hip is `past` px beyond its spot. The foot rolls on its toes when he is ahead of it,
        /// on its heel when he is behind.</summary>
        static void Stand(RoadDoll.Piece p, float past, float k, out float turned, out float slip)
        {
            slip = Mathf.Clamp(past, -Flat, Flat);
            turned = 0;
            if (past == slip) return;
            var on = past < 0 ? p.Heel : p.Toe;
            turned = (Mathf.Atan2(on.x, on.y) + Mathf.Asin(Mathf.Clamp(((past - slip) / k - on.x) / on.magnitude, -1, 1))) * Mathf.Rad2Deg;
        }

        /// <summary>The other way round: how far his hip is past the foot when the leg is turned so.</summary>
        static float Reach(RoadDoll.Piece p, float turned, float k)
        {
            var on = turned < 0 ? p.Heel : p.Toe;
            float a = turned * Mathf.Deg2Rad;
            return (on.x * (1 - Mathf.Cos(a)) + on.y * Mathf.Sin(a)) * k + Mathf.Sign(turned) * Flat;
        }

        void Lift(int i, bool comesHome)
        {
            air = i;
            home = comesHome;
            var f = feet[i];
            f.Way = 0;
            f.Turn0 = f.Turn;
            f.Slip0 = f.Slip;
            f.Lift0 = f.Lift;
        }

        /// <summary>Sets both legs. Back comes how far his hips must sink so that neither leg shows its upper end under the hem.</summary>
        float Walk(float dt, float moved, bool on, double x, Vector2 hips, float lean, float k)
        {
            float far = Mathf.Lerp(26, 36, run);
            if (anew) air = -1;
            for (int i = 0; i < 2; i++)
            {
                var f = feet[i];
                f.Home = f.Of.Joint.x * k;
                double hip = x + hips.x + Turned(f.Of.Joint, lean).x * k;
                if (time <= dt || anew) f.Spot = x + f.Home;
                f.Past = (float)(hip - f.Spot);
                if (i == air) continue;
                Stand(f.Of, f.Past, k, out f.Turn, out f.Slip);
                f.Lift = 0;
            }
            if (air < 0)
            {
                // Both stand. He goes: the one he has left farther behind comes along. He has stopped: whichever stands off comes home.
                float a = feet[0].Past, b = feet[1].Past;
                if (on && moved > 0) { if (Mathf.Max(a, b) > Flat + 1) Lift(Mathf.Abs(a - b) < 2 ? phase > 1 && phase < 3 ? 1 : 0 : a > b ? 0 : 1, false); }
                else if (!on)
                    for (int i = 0; i < 2 && air < 0; i++)
                        if (Mathf.Abs((float)(x - feet[i].Spot) + feet[i].Home) > 5) Lift(i, true);
            }
            if (air >= 0)
            {
                var f = feet[air];
                var other = feet[1 - air];
                if (home == on) Lift(air, !on);
                float left = home ? 0 : Reach(other.Of, far, k) - other.Past;
                // By the ground: it comes down just when the other has rolled onto its toes. Only the last short step home goes by time.
                f.Way = Mathf.Min(1, f.Way + (home ? dt / .13f : left > 0 ? (1 - f.Way) * moved / (moved + left) : 1));
                // How far past it his hip will be when it comes down.
                float then = home ? hips.x + Turned(f.Of.Joint, lean).x * k - f.Home : Reach(f.Of, -far, k);
                Stand(f.Of, then, k, out float turnTo, out float slipTo);
                float e = Smooth(0, 1, f.Way);
                f.Turn = Mathf.Lerp(f.Turn0, turnTo, e);
                f.Slip = Mathf.Lerp(f.Slip0, slipTo, e);
                f.Lift = f.Lift0 * (1 - f.Way) + Mathf.Sin(f.Way * Mathf.PI) * (home ? 4 : Mathf.Lerp(7, 10, run));
                step = air + f.Way;
                if (f.Way >= .9999f)
                {
                    f.Spot += f.Past - then - Mathf.Max(0, -left);
                    Stand(f.Of, then + Mathf.Max(0, -left), k, out f.Turn, out f.Slip);
                    f.Lift = 0;
                    int next = 1 - air;
                    air = -1;
                    if (!home) Lift(next, false);
                }
            }
            // In a hop they hang from him.
            float hangs = Smooth(0, 16, Up), sinks = 0;
            for (int i = 0; i < 2; i++)
            {
                var f = feet[i];
                var hip = hips + Turned(f.Of.Joint, lean) * k;
                var stands = new Vector2(hip.x - f.Slip, -Under(f.Of, f.Turn) * k - f.Lift - Up);
                Set(f.Part, Vector2.Lerp(stands, hip, hangs), Mathf.Lerp(f.Turn, i == 0 ? 13 : -7, hangs), k);
                sinks = Mathf.Max(sinks, (stands.y - hip.y - (kind == Stone ? 2 : 5)) * (1 - hangs));
            }
            return sinks;
        }

        // --- He falls ---

        float fallen, tip, spin, flat, thrown, sink, dropped;
        bool bounced;
        Vector2 heel;
        readonly Vector2[] from = new Vector2[RoadDoll.Parts];
        readonly float[] fromTurn = new float[RoadDoll.Parts];
        /// <summary>He lies still: nothing moves any more.</summary>
        public bool Lies { get; private set; }
        /// <summary>How much he lies, 0 to 1.</summary>
        public float Down => Smooth(0, 80, -tip);
        /// <summary>He has come down on the road just now.</summary>
        public bool Thud { get; private set; }

        public void Fall()
        {
            dropped = Up;
            Up = 0;
            fallen = .0001f;
            laugh = laughs = 0;
            Laughs = false;
            spin = -70;
            flat = 1;
            Goes = Leaves = Stabs = Raises = Sits = 0;
            for (int i = 0; i < RoadDoll.Parts; i++) { from[i] = at[i]; fromTurn[i] = turn[i]; }
            heel = new Vector2(at[RoadDoll.Leg].x + doll.Of[RoadDoll.Leg].Heel.x * unit, 0);
        }

        /// <summary>He is brought back: he stands as if nothing had been.</summary>
        public void Rise()
        {
            fallen = tip = spin = thrown = sink = dropped = 0;
            flat = 1;
            bounced = Lies = Thud = false;
            anew = true;
            shown = Rest(0);
            cut = 0;
            walked = -1;
            round = 0;
            belly = default;
        }

        // Backwards over his heels; he bounces once and stays on his back, the weapon beside him.
        void Lie(float dt)
        {
            Thud = false;
            if (Lies) return;
            fallen += dt;
            spin -= (220 + 1150 * Mathf.Sin(-tip * Mathf.Deg2Rad)) * dt;
            tip += spin * dt;
            if (tip < -86)
            {
                tip = -86;
                if (!bounced) { bounced = true; Thud = true; spin = -spin * .2f; }
                else { spin = 0; Lies = fallen > .8f; }
            }
            float u = Smooth(0, .42f, fallen);
            var hips = new Vector2(from[RoadDoll.Body].x, -doll.Hips * unit);
            for (int i = 0; i < RoadDoll.Parts; i++)
            {
                if (doll.Of[i] == null) continue;
                float to = i == RoadDoll.Arm ? kind == Stone || kind == Ram ? 122 : kind == Bow ? 172 : 138 : i == RoadDoll.Leg ? 9 : i == RoadDoll.FarLeg ? -5 : i == RoadDoll.Head ? -5 : i == RoadDoll.Back ? 12 : 0;
                Set(i, Vector2.Lerp(from[i], i == RoadDoll.Body ? hips : hips + doll.Of[i].Joint * unit, u), Mathf.Lerp(fromTurn[i], to, i == RoadDoll.Arm ? Smooth(.10f, .56f, fallen) : u), unit);
            }
            if (kind == Mosquito)
            {
                // The air goes out of his belly, and his wings lie still.
                round = Mathf.MoveTowards(round, 0, dt * 4);
                size[RoadDoll.Back] = unit * Swells;
                Wings(0, at[RoadDoll.Body], turn[RoadDoll.Body], 8, -16, unit);
            }
            flat = 1 - .24f * Down;
            thrown = -24 * Smooth(0, .5f, fallen);
            sink = 0;
            float low = -1e9f;
            for (int i = RoadDoll.FarLeg; i <= RoadDoll.Head; i++)
                foreach (var p in doll.Of[i].Rim) low = Mathf.Max(low, Whole(at[i] + Turned(p, turn[i]) * size[i]).y);
            // Felled in the middle of a leap he drops, he is not on the road at once.
            sink = low < 0 ? -low * Smooth(0, .25f, fallen) : -low;
        }

        Vector2 Whole(Vector2 p)
        {
            if (fallen <= 0) return p;
            p = Turned(p - heel, tip);
            return new Vector2(heel.x + thrown + p.x, p.y * flat + sink);
        }

        // --- Where things are ---

        /// <summary>How far his picture goes along with him, pushed back, falling or up in a leap, px: so nothing of him is ever cut off at its edge.</summary>
        public Vector2 Pan => new Vector2(shove - 150 * Mathf.Min(1, 1.15f * Down), DiveHangs * Dive * Stabs - Up - dropped * (1 - Smooth(0, .42f, fallen)) * (1 - Smooth(0, .25f, fallen)));

        /// <summary>Where a point of a piece (sheet px) is now.</summary>
        public Vector2 Put(int part, Vector2 sheet) => Put(part, doll.Of[part], sheet);
        /// <summary>The same for a piece that stands in this one's place (RoadDoll.Laugh).</summary>
        public Vector2 Put(int part, RoadDoll.Piece piece, Vector2 sheet) => Whole(at[part] + Turned(sheet - piece.Pin, turn[part]) * size[part]);

        /// <summary>Where his head sits on him, right under his chin.</summary>
        public Vector2 Neck => Whole(at[RoadDoll.Head]);
        /// <summary>The weapon's tip (the hammer's face, the flame, the bow) and the middle of what he holds.</summary>
        public Vector2 Tip => Whole(at[RoadDoll.Arm] + Turned(doll.Of[RoadDoll.Arm].Tip, turn[RoadDoll.Arm]) * size[RoadDoll.Arm]);
        public Vector2 Middle => Whole(at[RoadDoll.Arm] + Turned(doll.Of[RoadDoll.Arm].Middle, turn[RoadDoll.Arm]) * size[RoadDoll.Arm]);
    }
}
