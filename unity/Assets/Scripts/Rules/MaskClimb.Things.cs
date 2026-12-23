using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    // Things on the road (2026-12-23, his "Some masks should have like setup skills, where I place something if used a certain
    // block count" and "Waiting for cards suck"). Four masks leave something behind when they are cast at the size they are best
    // in; the cast does all it did, the thing comes on top:
    //  - Fire, three: a bonfire. Whoever walks through it burns, and one of a pack is down before it reaches the masks.
    //  - Thorn, three: a hedge. It holds them up; the more of them push, the sooner it gives.
    //  - Storm, two: a cloud. It strikes again and again (the pair's one bolt at the click is gone for it).
    //  - Frost, two: a sheet of ice. Whoever is on it creeps, and stays cold a while after.
    // Each stands at its own spot on the road the cast went down, for a few seconds; the same again makes it new. All four spots
    // lie together: whoever the hedge holds stands in the fire and under the cloud, and the ice is just before them.
    // Whatever is thrown through a thing takes it along: an arrow that flies through the fire burns from there on.
    // The same day blocks may be pressed at every moment: with nobody in the light yet, what they throw waits at its edge and
    // strikes with the first one's step into it, and what they leave stands ready.
    public sealed partial class MaskClimb
    {
        /// <summary>One thing on the road.</summary>
        public sealed class Thing
        {
            /// <summary>The mask that left it, and the road it stands on (as a shot's: -1 where there is only one).</summary>
            public int Kind, Road;
            /// <summary>Where along the lane, the seconds it still stands and how many it was given.</summary>
            public float X, Left, Full;
            /// <summary>Seconds since it stands there, or was made new; under 0 what the mask threw is still on its way.</summary>
            public float Age;
            public bool Stands => Age >= 0;
            /// <summary>How many it has done something to, and how many push against it now (a hedge).</summary>
            public int Caught, Pushing;
            internal float Beat;
            internal readonly HashSet<int> Met = new HashSet<int>();
        }

        public readonly List<Thing> Things = new List<Thing>();
        internal static bool Leaving = true;
        // Joined blocks a mask needs to leave its thing (0: it leaves none), the thing's middle on the lane and half its width.
        static readonly int[] ThingNeeds = { 0, 3, 0, 3, 2, 2, 0, 0, 0, 0 };
        // Far out, where a good hand's fight is (counted 2026-12-23: at 600 to 900, in the middle of the road, so few came that far
        // that the things were worth nothing).
        internal static float[] ThingSpots = { 0, 950, 0, 860, 960, 1090, 0, 0, 0, 0 }, ThingHalves = { 0, 95, 0, 12, 130, 100, 0, 0, 0, 0 };
        // Seconds a thing stands, more for each block past its number and for each level of its mask.
        internal static float StandFor = 10, StandBlock = 3, StandLevel = 1.5f;
        // From the click until it stands.
        internal const float ThingFlies = .3f;
        // The fire's burn a tick, and more a level: one of a pack falls to one tick.
        internal static int FireHeat = 18, FireHeatLevel = 6;
        // The ice's pace; how much of its time a hedge loses a second to each one that pushes, small and bigger; the cloud's beat.
        internal static float IcePace = .5f, PushSmall = .12f, PushBig = .4f, CloudBeat = 1.5f;

        /// <summary>The joined blocks it takes for this mask to leave its thing on the road (0: it leaves none).</summary>
        public static int LeavesAt(int kind) => Leaving && kind >= 0 && kind < Kinds ? ThingNeeds[kind] : 0;
        /// <summary>Where on the lane this mask's thing stands, and half its width.</summary>
        public static float ThingAt(int kind) => ThingSpots[kind];
        public static float ThingHalf(int kind) => ThingHalves[kind];
        /// <summary>A cast of `blocks` of this mask leaves its thing (setup climbs, while shots leap).</summary>
        public bool Leaves(int kind, int blocks) => Jumps && LeavesAt(kind) > 0 && blocks >= LeavesAt(kind);

        /// <summary>The thing of this mask that stands on this road (null: none).</summary>
        public Thing ThingOf(int kind, int road)
        {
            foreach (var t in Things) if (t.Kind == kind && t.Road == road) return t;
            return null;
        }

        // The blocks a run begins with, as slots of the worn masks: the piece that leaves something first, then two that a click on
        // the one between them joins.
        int[] Opening()
        {
            int s = Jumps ? Array.FindIndex(worn, k => LeavesAt(k) > 0) : -1;
            if (s < 0) return new[] { 0, 0, 1, 0, 2, 2 };
            int a = s == 0 ? 1 : 0, b = 3 - s - a;
            return LeavesAt(worn[s]) == 3 ? new[] { s, s, s, a, a, b, a } : new[] { s, s, a, a, b, a, a };
        }

        void Leave(int kind, int blocks, int road)
        {
            if (!Leaves(kind, blocks)) return;
            if (TwoSided && road < 0) road = 0;
            float stands = StandFor + StandBlock * (blocks - LeavesAt(kind)) + StandLevel * (Levels[kind] - 1);
            var t = ThingOf(kind, road);
            if (t == null) Things.Add(t = new Thing { Kind = kind, Road = road, X = ThingSpots[kind], Age = -ThingFlies });
            else t.Age = Math.Min(t.Age, 0);
            t.Left = Math.Max(t.Left, stands);
            t.Full = t.Left;
            t.Beat = 0;
            t.Met.Clear();
            Events.Add((Effect.Leave, null, kind));
        }

        bool At(Thing t, Foe e) => e.Hp > 0 && e.Delay <= 0 && OnRoad(t.Road, e) && !e.Airborne && !e.Aimed && e.Impact <= 0 && e.Velocity <= 0 && e.Height <= 0;

        // Where the hedge stops this one: a crowd stands scattered before it, a bigger one behind the reach of the masks.
        static float StopAt(Thing t, Foe e) => t.X + (e.Small ? 14 + e.Id * 37 % 118 : 72 + e.Id * 53 % 96);
        bool HeldBy(Thing t, Foe e, float x) => t.Kind == Thorn && t.Left > 0 && !e.Rushing && !e.Pulling && x <= StopAt(t, e) + .5f && x > t.X - 6;

        // What the things on its road make of a monster's pace at lane x (the walk and the preview ask the same).
        float Drag(Foe e, float x)
        {
            float pace = 1;
            for (int i = 0; i < Things.Count; i++)
            {
                var t = Things[i];
                if (!t.Stands || !OnRoad(t.Road, e)) continue;
                if (HeldBy(t, e, x)) return 0;
                if (t.Kind == Frost && Math.Abs(x - t.X) <= ThingHalves[Frost]) pace *= IcePace;
            }
            return pace;
        }

        void StepThings(float dt)
        {
            for (int i = Things.Count - 1; i >= 0; i--)
            {
                var t = Things[i];
                if ((t.Age += dt) < 0) continue;
                float wear = 1;
                t.Pushing = 0;
                foreach (var e in Pack)
                {
                    if (!At(t, e)) continue;
                    if (t.Kind == Thorn)
                    {
                        // A charge goes right through and takes much of it along.
                        if (e.Rushing && e.Winding > 0 && Math.Abs(e.X - t.X) < 30 && t.Met.Add(e.Id)) { t.Left -= t.Full * .5f; continue; }
                        if (!HeldBy(t, e, e.X)) continue;
                        t.Pushing++;
                        wear += e.Small ? PushSmall : PushBig;
                        if (!t.Met.Add(e.Id)) continue;
                        if (!e.Armored) e.Thorns = Math.Min(ThornCap, e.Thorns + 2);
                    }
                    else if (t.Kind == Storm) continue;
                    else
                    {
                        if (Math.Abs(e.X - t.X) > ThingHalves[t.Kind] || e.Armored) continue;
                        if (t.Kind == Fire)
                        {
                            e.Heat = Math.Max(e.Burn > 0 ? e.Heat : 0, FireHeat + FireHeatLevel * (Levels[Fire] - 1));
                            if (e.Burn <= 0) e.Tick = .45f;
                            e.Burn = 3.1f;
                        }
                        else e.Chill = Math.Max(e.Chill, ChillTime);
                        if (!t.Met.Add(e.Id)) continue;
                    }
                    t.Caught++;
                    Events.Add((Effect.Caught, e, t.Kind));
                }
                if (t.Kind == Storm && (t.Beat -= dt) <= 0)
                {
                    bool any = BoltEnd(t.Road, false) >= 0;
                    t.Beat = any ? CloudBeat : .1f;
                    if (any)
                    {
                        int bolts = (Levels[Storm] >= 4 ? 2 : 1) + (Sig(Storm) ? 1 : 0);
                        t.Caught += bolts;
                        Events.Add((Effect.Caught, null, Storm));
                        Bolts(bolts, t.Road);
                    }
                }
                if ((t.Left -= dt * wear) > 0) continue;
                Things.RemoveAt(i);
                Events.Add((Effect.Gone, null, t.Kind));
            }
        }

        // A shot on its way from lane x `from` to `to`: what stands between goes along with it.
        void Through(Shot s, float from, float to)
        {
            if (Things.Count == 0) return;
            float near = Math.Min(from, to), far = Math.Max(from, to);
            foreach (var t in Things)
            {
                if (!t.Stands || t.Kind == Thorn && s.Kind == Thorn || Has(s.Effects, t.Kind) || t.X <= near || t.X > far || s.Road != t.Road && s.Road >= 0 && t.Road >= 0) continue;
                s.Effects |= 1 << t.Kind;
                Events.Add((Effect.Through, null, t.Kind));
                s.Passed = t;
            }
        }

        // The preview's share of it: a hit chills from the ice on.
        bool Chilled(int road, float from, float to)
        {
            var ice = ThingOf(Frost, road);
            return ice != null && ice.X > Math.Min(from, to) && ice.X <= Math.Max(from, to);
        }

        // --- With nobody in the light ---

        /// <summary>Nobody stands in the light. Blocks are cast all the same: what they throw waits at the light's end (Hang).</summary>
        public bool Quiet
        {
            get
            {
                if (!Jumps || State != Phase.Fighting) return false;
                foreach (var e in Pack) if (e.Hp > 0 && e.Delay <= 0 && e.Visible) return false;
                return true;
            }
        }
        /// <summary>Where a shot waits for the first one to step into the light.</summary>
        public const float HangAt = 1172;

        // It has flown to the light's end and met nobody: it hangs there until somebody comes, and goes for the first.
        void Hang(Shot s, float dt)
        {
            s.X = HangAt;
            s.Hung += dt;
            int j = NextFrom(s.X, null, s.Road, s.Struck, s.Kind, s.Size, null, 0);
            if (j < 0) return;
            s.To = Pack[j];
            s.U = 0;
            s.Took = Math.Max(JumpFirst, Math.Abs(s.To.X - s.X) / JumpSpeed);
        }
    }
}
