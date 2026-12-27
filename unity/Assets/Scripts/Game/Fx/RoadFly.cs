using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// How the mosquito flies (2026-12-27; the rules: Rules/RoadMosquito.cs, RoadStraw.cs). He hovers at his place. By himself he is at one of them in a blink, his rapier in it as the
    /// rules count it, and in a small arc home again; if the next one is due before he is there he goes straight on, so among those another one holds for him he stays out. With a block
    /// he is wherever the rules have him sting right now, the straw has him sit on its head until it is over, and while his swarm is out he stays at home, his rapier up. Sums only: RoadHero
    /// has him there, RoadPose holds him so, RoadFxMosquito.cs draws what stays in the air behind him.
    /// </summary>
    internal sealed class RoadFly
    {
        /// <summary>Somebody he flies at: the middle of it and the top of its head, the line under its feet (stage px), half as wide as it is.</summary>
        public struct Mark { public Vector2 Heart, Crest; public float Feet, Wide; }

        /// <summary>px his soles hang over the ground at home, and so much to and fro.</summary>
        public const float High = 20;
        const float Bobs = 5, Drifts = 3;
        /// <summary>Among them he is never lower than this, and with a tall one so far under its middle; the point of his rapier is so far in it, px.</summary>
        const float Low = 50, Under = 100, Sinks = 12;
        /// <summary>So far he keeps off the others of the three: at one that is nearer to them he comes from above, and no higher over the ground than this.</summary>
        const float Off = 54, Ceiling = 185;
        /// <summary>On a head: so far his soles hang under the top of it, and so far behind its middle he sits; seconds to get from one to the next.</summary>
        const float SitsBy = 52, Behind = 26, HopTime = .085f;
        /// <summary>Seconds home, from a blow of his own and from a block.</summary>
        const float HomeTime = .22f, BlockHome = .30f;

        readonly RoadUnit of;
        readonly float phase;
        public RoadFly(RoadUnit of) { this.of = of; phase = of.Seat * 1.7f; }

        // --- What RoadScene says before each picture ---
        /// <summary>Whom he is at, or flies to (null: nobody).</summary>
        public Mark? Goal;
        /// <summary>A block of his goes off, and he is out with it; the straw's; the swarm's, for which he stays at home.</summary>
        public bool Block, Straw, Swarm;
        /// <summary>He has another goal than a picture ago.</summary>
        public int GoalId;
        /// <summary>Where the others of the three stand who are about on that one's line, the first and the last of them (Right less than Left: nobody).</summary>
        public float Left = float.MaxValue, Right = float.MinValue;

        // --- What comes of it ---
        /// <summary>Where he is: px beside his own place and over the ground there (less than 0: nearer to us than that); and the spot of the ground he is over, stage px.</summary>
        public float Beside { get; private set; }
        public float Soles { get; private set; } = High;
        public Vector2 Shade { get; private set; }
        /// <summary>He is not at home. Which side he looks to then, 1 or -1.</summary>
        public bool Out => mode != Mode.Home;
        /// <summary>He sits on somebody's head.</summary>
        public bool Sits => mode == Mode.Seat;
        public int Way { get; private set; } = 1;
        /// <summary>He is on his way at more than so many px a second: copies of him stay behind for a moment (RoadFxMosquito).</summary>
        public float Speed { get; private set; }

        enum Mode { Home, Dart, Block, Seat, Back }
        Mode mode;
        Vector2 at, from;
        float time, t, takes, arch, floor, floorFrom;
        int goal, darts;
        // He hops from one head to the next: he sits all the while.
        bool begun, seated;
        double doneAt;

        static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3 - 2 * u); }
        static float To(float x, float goal, float dt, float seconds) => Mathf.MoveTowards(x, goal, dt / seconds);

        void Sets(Mode to, float seconds, float high)
        {
            seated = mode == Mode.Seat && to == Mode.Seat;
            mode = to;
            from = at;
            floorFrom = floor;
            t = 0;
            takes = seconds;
            arch = high;
        }

        /// <summary>From where he set out to there, in an arc.</summary>
        Vector2 Along(Vector2 to, float u, float e) => Vector2.Lerp(from, to, e) - new Vector2(0, arch * 4 * u * (1 - u));

        /// <summary>Where he is as his rapier is in it, and how far down he points it.</summary>
        Vector2 Stabs(Mark m, RoadPose pose, float big)
        {
            pose.Dive = 0;
            // (Into a wide one from its side, not right through it.)
            float high = m.Feet - m.Heart.y, over = Mathf.Max(Low, high - Under), shoulder = -pose.Shoulder.y * big, into = Sinks - Mathf.Min(60, .35f * m.Wide);
            float aim = pose.Dips((shoulder - (high - over)) / big);
            var tip = pose.Points(aim) * big;
            float x = m.Heart.x + Way * (into - tip.x);
            // Right before the others he would be in the midst of them, his rapier through the first one: there he comes from above, as steeply as it takes.
            float line = Way > 0 ? Right + Off * big : Left - Off * big;
            if (Right >= Left && Way * (x - line) < 0)
            {
                aim = Mathf.Max(aim, Mathf.Min(pose.Steep((Way * (m.Heart.x - line) + into) / big), pose.Dips((shoulder + Ceiling * big - high) / big, RoadPose.Above)));
                if (of.Arm == 0) pose.Dive = Mathf.InverseLerp(RoadPose.Beside, RoadPose.Above, aim);
                tip = pose.Points(aim) * big;
                x = m.Heart.x + Way * (into - tip.x);
                if (Way * (x - line) < 0) x = line;
            }
            pose.Aim = aim;
            return new Vector2(x, m.Heart.y - tip.y);
        }

        /// <summary>`home`: where he stands on the ground by the rules, stage px; `big`: how big he is drawn.</summary>
        public void Step(float dt, Vector2 home, RoadPose pose, float big)
        {
            time += dt;
            var seat = home + new Vector2(Drifts * Mathf.Sin(time * 1.3f + phase), -High - Bobs * Mathf.Sin(time * 2.6f + phase)) * big;
            if (!begun) { begun = true; at = seat; floor = home.y; }
            var was = at;
            bool blow = of.Doing == RoadAct.Blow, anew = blow && (mode != Mode.Dart || of.T < doneAt);
            doneAt = of.T;
            if (of.Down)
            {
                // Felled out there he drops at his own place.
                mode = Mode.Home;
                at = Vector2.Lerp(home, at, Mathf.Exp(-dt * 16));
                floor = home.y;
                Beside = at.x - home.x;
                Soles = Mathf.Max(0, home.y - at.y);
                Shade = new Vector2(at.x, floor);
                Speed = 0;
                return;
            }
            if (Goal is Mark m)
            {
                float side = m.Heart.x - home.x;
                if (of.InRing && Mathf.Abs(side) > 14) Way = side > 0 ? 1 : -1;
                if (Block)
                {
                    if (Straw && (mode != Mode.Seat || goal != GoalId)) Sets(Mode.Seat, HopTime, 46);
                    else if (!Straw) mode = Mode.Block;
                }
                else if (anew) Sets(Mode.Dart, 0, Mathf.Clamp(.11f * (m.Heart - at).magnitude, 10, 44) * (darts++ % 2 == 0 ? 1 : .3f));
                goal = GoalId;
            }
            if (mode == Mode.Block && !Block || mode == Mode.Seat && !Block || mode == Mode.Dart && !blow) Sets(Mode.Back, mode == Mode.Dart ? HomeTime : BlockHome, mode == Mode.Seat ? 40 : 18);
            t += dt;
            switch (mode)
            {
                case Mode.Home: at = seat; floor = home.y; break;
                case Mode.Dart when Goal is Mark to:
                {
                    // Faster and faster, and in it when it counts; then he springs back a little.
                    float u = of.Struck ? 1 : (float)of.Gather, e = Mathf.Pow(u, 1.5f), back = of.Struck ? 1 - (float)of.Strike : 0;
                    at = Along(Stabs(to, pose, big), u, e) + new Vector2(-34 * Way, -12) * (Mathf.Sin(back * Mathf.PI * .5f) * big);
                    floor = Mathf.Lerp(floorFrom, to.Feet, e);
                    break;
                }
                case Mode.Block when Goal is Mark to:
                    at = Vector2.Lerp(Stabs(to, pose, big), at, Mathf.Exp(-dt * 42));
                    floor = Mathf.Lerp(to.Feet, floor, Mathf.Exp(-dt * 42));
                    break;
                case Mode.Seat when Goal is Mark to:
                {
                    float u = Mathf.Clamp01(t / takes);
                    at = Along(to.Crest + new Vector2(-Behind * Way, SitsBy) * big, u, Smooth(u));
                    floor = Mathf.Lerp(floorFrom, to.Feet, u);
                    break;
                }
                case Mode.Back:
                {
                    float u = Mathf.Clamp01(t / takes);
                    at = Along(seat, u, Smooth(u));
                    floor = Mathf.Lerp(floorFrom, home.y, Smooth(u));
                    if (u >= 1) mode = Mode.Home;
                    break;
                }
            }
            Beside = at.x - home.x;
            Soles = home.y - at.y;
            Shade = new Vector2(at.x, floor);
            var speed = dt > 0 ? (at - was) / dt : Vector2.zero;
            Speed = speed.magnitude;

            // How he holds himself goes by the way he flies.
            float ahead = Way * speed.x;
            bool stabs = mode == Mode.Block || mode == Mode.Dart && (of.Struck ? of.Strike > .35 : of.Gather > .5);
            pose.Goes = To(pose.Goes, Out && !stabs && ahead > 260 ? 1 : 0, dt, .05f);
            pose.Leaves = To(pose.Leaves, mode == Mode.Back && t < .6f * takes ? 1 : 0, dt, .07f);
            pose.Stabs = To(pose.Stabs, stabs ? 1 : 0, dt, stabs ? .035f : .09f);
            pose.Sits = To(pose.Sits, mode == Mode.Seat && (seated || t > .5f * takes) ? 1 : 0, dt, .05f);
            // (Out among them with another block he needs it there.)
            pose.Raises = To(pose.Raises, Swarm && !Out ? 1 : 0, dt, .08f);
        }
    }
}
