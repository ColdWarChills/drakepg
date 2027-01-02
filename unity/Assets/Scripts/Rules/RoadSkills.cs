using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>A flame that waits on the road (Fire with his lantern): it burns the first one who comes to it, and is out.</summary>
    public sealed class RoadFlame
    {
        public int Id, By, Size;
        public double X, Z, Lane, Left, Wait, Power;
    }

    /// <summary>
    /// What the ones he takes in do, and what the other weapon makes of the first three (2026-12-24, his "crusaders quest has a town,
    /// where we recruit, upgrade, equip, inspect things"). Each is one thing to be seen on the road, bigger with two and three
    /// joined:
    ///  - Ram storms along the road, through all of them, and leaps back to his place.
    ///  - Thorn's roots prick the nearest ones, and all three get health back.
    ///  - Frost freezes the nearest ones where they stand; whoever is frozen takes twice as much.
    ///  - Stone's thunder hammer: the wall holds as before, but throws nobody back; lightning strikes the nearest ones.
    ///  - Fire's lantern: small flames wait on the road before them, each burns one who comes and is out.
    ///  - Ranger's crossbow: one bolt straight through the nearest ones. It looks for no ring.
    /// </summary>
    public sealed partial class RoadFight
    {
        const int Thorn = 3, Frost = 5, Ram = 8;

        /// <summary>Ram: how far he storms, how long until he is back, how hard; and so many px on from where the first one stands, however far
        /// that is. His round one: out of the picture and in again behind them.</summary>
        static readonly double[] RamFar = { 300, 480, 800, 1850 }, RamTime = { .42, .52, .7, 1.2 }, RamHits = { 2.4, 5, 10, 15 };
        const double RamOn = 90;
        /// <summary>From where he comes in again after his round one.</summary>
        const double RamBehind = 760;
        /// <summary>Thorn: how far his roots reach from the nearest of them on, how hard they prick, how much each of the three gets back (times his
        /// might).</summary>
        static readonly double[] RootFar = { 130, 220, 370, View }, RootHits = { 2.5, 5.5, 11, 14 }, RootHeals = { 5, 12, 28, 40 };
        /// <summary>Frost: how far from the nearest of them on, how long they stand, how hard. A giant shakes it off sooner.</summary>
        static readonly double[] IceFar = { 290, 430, View, View }, IceTime = { 1.3, 1.9, 2.6, 4 }, IceHits = { 1, 2, 4, 8 };
        const double IceGiant = .4;
        /// <summary>Lightning out of the wall: into how many of the nearest, how hard; and into everybody in sight, when it holds a heavy blow in
        /// the right moment.</summary>
        static readonly int[] StormInto = { 3, 6, 12 };
        const double StormHits = 3, ThunderHits = 6;
        /// <summary>Flames that wait: how many, px from one to the next, how long, how hard each (one of the big ones feels half), seconds until the
        /// same one catches fire again.</summary>
        static readonly int[] Flames = { 4, 9, 20 };
        const double FlameApart = 17, FlameFrom = 74, FlameTime = 7, FlameHits = 3, FlameEvery = .22, FlameFly = .14;
        /// <summary>The bolt: through how many, how hard, px a second.</summary>
        static readonly int[] BoltThrough = { 3, 7, 99 };
        static readonly double[] BoltHits = { 4, 7, 14 };
        const double BoltSpeed = 3000;

        public readonly List<RoadFlame> Waiting = new List<RoadFlame>();

        /// <summary>px that Thorn's roots and Frost's ice go on along the road with so many joined, from the nearest one in sight.</summary>
        public static double Far(int kind, int size) => (kind == Thorn ? RootFar : IceFar)[Math.Min(size, Round) - 1];

        /// <summary>px from the one in front to the nearest in sight; 0: nobody is, or he stands right there. No block goes into the empty road
        /// while somebody comes.</summary>
        double Off
        {
            get
            {
                var first = Nearest(Line, Sight);
                return first == null ? 0 : Math.Max(0, first.X - first.Wide - Line);
            }
        }

        /// <summary>px before the one in front that a block of Ram's, Thorn's or Frost's gets to now.</summary>
        double Gets(int kind, int size) => kind == Ram ? Math.Max(RamFar[size - 1], Off + RamOn) : Math.Min(Sight, Off + Far(kind, size));

        /// <summary>What Thorn's block gives each of the three.</summary>
        public static double Heals(int size, double might) => might * RootHeals[Math.Min(size, Round) - 1];

        /// <summary>Seconds they stand in Frost's ice.</summary>
        public static double Ices(int size) => IceTime[Math.Min(size, Round) - 1];

        /// <summary>How many a block of one to three joined sends: arrows, flames or flowers; into or through how many it goes: lightning, the bolt; how many the pan tosses; how many
        /// beat one up for the hyena, or come to his box; how many run off under the hare's bell; stings of the mosquito's; how many the llama ties together.</summary>
        public static int Count(int kind, int size, int arm)
        {
            int n = Math.Min(size, 3) - 1;
            return kind == Stone ? arm == 1 ? StormInto[n] : arm == 2 ? TossMany[n] : arm == 3 ? PuckMany[n] : 1 : kind == Hare ? arm == 1 ? BellMany[n] : 1 : kind == Mosquito ? Pricks(size, arm) : kind == Llama ? arm == 1 ? 1 : Ties(size) : kind == Fire ? arm == 1 ? Flames[n] : 1 : kind == Bow ? arm == 1 ? BoltThrough[n] : Arrows[n] : kind == Thorn && arm > 0 ? n + 1 : kind == Hyena ? arm == 1 ? BoxMany[n] : FaceMany[n] : 1;
        }

        // --- Ram ---

        /// <summary>How far he walks behind the one in front, px.</summary>
        double Own(RoadUnit h) => Math.Max(0, Line - h.X - h.Wide);

        /// <summary>Which way a block of his goes: attacked from all sides to where he strikes the most of them; his herd always to the right, and in again from the left.</summary>
        double Runs(RoadUnit h, int size) => size == Round ? 0 : Toward(h, size, RamLane[size - 1], Rim - Hold);

        /// <summary>px before the one in front that a block of his strikes: pressed while he is still out on the road, on from there. Attacked from all sides he stops
        /// at the edge of the deck.</summary>
        double Storms(RoadUnit h, int size, double turn)
        {
            if (Around && size != Round)
            {
                var first = Within(Rim - Hold).Find(f => f.Rolls <= 0 && Along(f, turn, RamLane[size - 1]));
                return Math.Min(Rim - Hold - 10, Math.Max(RamFar[size - 1], first == null ? 0 : first.X - first.Wide - Line + RamOn));
            }
            double far = Math.Max(Gets(Ram, size), size == Round ? 0 : Math.Min(RamFar[2], h.Out - Own(h) + 160));
            return Yard && size != Round ? Math.Min(YardRuns, far) : far;
        }

        static double Soft(double u) { u = Math.Max(0, Math.Min(1, u)); return u * u * (3 - 2 * u); }

        /// <summary>`runs`: he was still on his way out, as far as that.</summary>
        void Charge(RoadUnit h, int size, double runs)
        {
            h.Tail = RamTime[size - 1];
            // So far before the one in front, wherever he walks himself. Pressed again while he is out: on from there, and never less far than
            // he was going already; this block strikes only as far as its own way goes.
            if (Around) runs = Swings(h, Runs(h, size)) ? 0 : Math.Min(runs, Own(h) + Rim - Hold);
            h.outFrom = h.Out;
            h.outHits = Own(h) + Storms(h, size, h.Turn);
            h.outTo = Math.Max(h.outHits, runs);
            h.outMost = Math.Min(h.outFrom, h.outHits) - 60;
            h.rammed.Clear();
            flung = 0;
        }

        /// <summary>Whom he has not struck yet, up to there.</summary>
        void Gore(RoadUnit h, double edge)
        {
            foreach (var f in Foes)
            {
                if (f.Down || f.Rolls > 0 || f.X - f.Wide > edge || !Along(f, h.Turn, RamLane[h.Size - 1]) || !h.rammed.Add(f.Id)) continue;
                Horns(h, f);
            }
        }

        void Horns(RoadUnit h, RoadUnit f)
        {
            bool closes = Closes(f, h.Size);
            Hurt(f, h.Might * RamHits[h.Size - 1], h.Seat, h.Size, pulls: h.press);
            if (closes) Break(f, h.Seat, h.Size);
            else if (!f.Down && !f.Of.Boss) Throw(f, .5, 80 + 40 * Math.Min(3, h.Size));
            else if (f.Down && f.Of.Small) Fling(h, f);
        }

        /// <summary>He is out on the road: whomever he reaches he takes on his horns; then he is back in his place.</summary>
        void StepCharge(RoadUnit h)
        {
            double u = Math.Min(1, h.T / h.Tail);
            bool own = h.Size == Round;
            if (u < .5) h.Out = h.outFrom + (h.outTo - h.outFrom) * (own ? u / .5 : 1 - (1 - u / .5) * (1 - u / .5));
            else h.Out = own ? -(Around ? RingEdge : RamBehind) * (1 - (u - .5) / .5) : h.outTo * (1 - Soft((u - .5) / .5));
            // (Called from the left side of a ring he first runs through the middle: there he strikes nobody.)
            if (Around && own && h.Out < 0) { if (u >= .5) Trample(h, -h.Out); return; }
            if (h.Out <= h.outMost) return;
            h.outMost = h.Out;
            Gore(h, h.X + h.Wide + Math.Min(h.Out, h.outHits));
        }

        // --- Thorn ---

        void Roots(RoadUnit h, int size)
        {
            Bed(h, size);
            foreach (var f in Within(Gets(Thorn, size))) Hurt(f, h.Might * RootHits[size - 1], h.Seat, size, pulls: h.press);
            if (size == Round)
            {
                var fallen = Yard ? null : Heroes.Find(o => o.Down);
                if (fallen != null) { Rise(fallen); h.Healed += fallen.Hp; return; }
            }
            foreach (var o in Heroes)
            {
                if (o.Down) continue;
                double gives = Gives(h, o, size), got = Math.Min(o.MaxHp - o.Hp, gives);
                Spike(h, o, size, 1 - got / gives);
                if (got < .5) continue;
                o.Hp += got;
                h.Healed += got;
                Events.Add(new RoadEvent(RoadCue.Healed, o.Id, o.X, size, got, h.Seat));
            }
        }

        /// <summary>One who has fallen gets up again with half his health, in his place among them.</summary>
        void Rise(RoadUnit o)
        {
            var front = Front;
            int before = 0;
            foreach (var h in Heroes) { if (h == o) break; if (!h.Down) before++; }
            o.X = front == null || Around ? o.X : before == 0 ? front.X + Gap * .7 : front.X - Gap * before;
            o.Down = false;
            o.Hp = Math.Round(o.MaxHp * .5);
            o.Doing = RoadAct.None;
            o.Out = 0;
            o.Cool = .4;
            for (int i = 0; i < (o.Seat == Leader ? 6 : 3); i++) pack.Insert(random.Next(pack.Count + 1), o.Seat);
            Events.Add(new RoadEvent(RoadCue.Risen, o.Id, o.X));
            // They make room for him.
            foreach (var f in Within(150)) Throw(f, .5, 240);
        }

        // --- Frost ---

        void Freeze(RoadUnit h, int size)
        {
            foreach (var f in Within(Gets(Frost, size)))
            {
                bool closes = Closes(f, size);
                Hurt(f, h.Might * IceHits[size - 1], h.Seat, size, pulls: h.press);
                if (closes) Break(f, h.Seat, size);
                // Whoever still draws back is a giant, and it was not enough for him. One whose blow has fallen already stands still like the others.
                if (f.Down || f.Big && !f.Struck || f.Rolls > 0 || f.Topples > 0 || LastBlow(f)) continue;
                f.Doing = RoadAct.None;
                f.Big = f.Rams = false;
                Ices(f, IceTime[size - 1]);
                Events.Add(new RoadEvent(RoadCue.Frozen, f.Id, f.X, size, by: h.Seat));
            }
            if (h.Pick == 2) Sheets.Add(new RoadPatch { Id = ids++, By = h.Seat, Size = size, X0 = Line + SheetFrom, X1 = Lies(Line + SheetFrom + SheetLong[size - 1]), Left = SheetTime, Of = SheetTime });
        }

        /// <summary>It stands in ice for at least so long, a giant shorter. Pressed flat before that (RoadHare.cs), it stands up in it and is held no shorter than it would have lain
        /// there.</summary>
        static void Ices(RoadUnit f, double seconds)
        {
            f.Ice = f.IceOf = Math.Max(Math.Max(f.Ice, f.Flat), seconds * (f.Of.Boss ? IceGiant : 1));
            f.Flat = 0;
        }

        // --- Stone's thunder hammer ---

        /// <summary>Lightning jumps out of the wall into the nearest ones.</summary>
        void Storm(RoadUnit h, int size)
        {
            foreach (var f in Struck(size)) Hurt(f, h.Might * StormHits, h.Seat, size, pulls: h.press);
        }

        List<RoadUnit> Struck(int size)
        {
            var near = Seen();
            if (near.Count > StormInto[size - 1]) near.RemoveRange(StormInto[size - 1], near.Count - StormInto[size - 1]);
            return near;
        }

        /// <summary>The wall held a heavy blow in the right moment: it goes into all of them as lightning.</summary>
        void Thunder(RoadUnit from)
        {
            Events.Add(new RoadEvent(RoadCue.Thunder, from.Id, from.X, by: wallSeat));
            foreach (var f in Seen()) Hurt(f, Heroes[wallSeat].Might * ThunderHits, wallSeat, 3);
        }

        // --- Fire's lantern ---

        /// <summary>Where so many flames stand: from right before them on along the road, one a little nearer to us, one further off.</summary>
        double FlameAt(int i) => Line + FlameFrom + FlameApart * i;

        void Kindle(RoadUnit h, int size, int many)
        {
            if (Around) { KindleRound(h, size, many); return; }
            // The nearest places first where none waits any more: whoever stands there already gets them. They never stand in each other.
            for (int i = 0, n = 0; n < many; i++)
            {
                double at = FlameAt(i);
                if (Waiting.Exists(w => Math.Abs(w.X - at) < FlameApart * .5)) continue;
                Waiting.Add(new RoadFlame
                {
                    Id = ids++, By = h.Seat, Size = size, X = at, Lane = Lanes[(n * 5 + size) % Lanes.Length] * .8, Left = FlameTime, Wait = FlameFly + .012 * n, Power = h.Might * FlameHits
                });
                n++;
            }
        }

        /// <summary>Nobody walks into them: so far the one in front can go.</summary>
        double BeforeFire(RoadUnit front)
        {
            double to = double.MaxValue;
            foreach (var w in Waiting) if (w.X > front.X) to = Math.Min(to, w.X - front.Wide - 40);
            return to;
        }

        void StepFlames(double dt)
        {
            foreach (var f in Foes) if (f.burnt > 0) f.burnt -= dt;
            for (int i = 0; i < Waiting.Count; i++)
            {
                var w = Waiting[i];
                if (w.Wait > 0) { w.Wait -= dt; continue; }
                w.Left -= dt;
                RoadUnit on = null;
                if (w.Left > 0)
                    foreach (var f in Foes)
                        if (!f.Down && f.Rolls <= 0 && f.Air <= 0 && f.burnt <= 0 && Between(f, w.X, w.Z) <= f.Wide * .7 + 12 && (on == null || f.X < on.X)) on = f;
                if (w.Left > 0 && on == null) continue;
                Waiting.RemoveAt(i--);
                if (on == null) continue;
                on.burnt = FlameEvery;
                Events.Add(new RoadEvent(RoadCue.Caught, on.Id, w.X, w.Size, w.Lane, w.By, z: w.Z));
                Hurt(on, on.Of.HeavyEvery > 0 ? w.Power * .5 : w.Power, w.By, w.Size, burns: true);
            }
        }

        // --- Ranger's crossbow ---

        void Bolt(RoadUnit h, int size)
        {
            if (Around) h.Turn = BoltTurn(h, size);
            var s = Lob(h, RoadLook.Bolt, size, Ground(Line + Sight, h.Turn), (Line + Sight - h.X) / BoltSpeed, 0, h.Might * BoltHits[size - 1], 0);
            s.Y0 = s.Y = 92;
            s.Y1 = 64;
            s.left = BoltThrough[size - 1];
            foreach (var t in OnWay(h.Turn)) { t.used = true; t.flying++; (s.boards ??= new List<RoadTarget>()).Add(t); }
        }

        /// <summary>A bolt this big gets as far as the one who draws back.</summary>
        bool Reaches(int size)
        {
            if (size >= Round) return true;
            int before = 0;
            foreach (var f in Foes) if (!f.Down && !f.doomed && !(Around && f.Rolls > 0) && f != Closing && f.X < Closing.X && Along(f, Closing.Turn, BoltLane)) before++;
            return before < BoltThrough[size - 1];
        }

        /// <summary>It flies on through whoever stands there, the nearest first; attacked from all sides not through one that rolls past. True: it has gone through all it can.</summary>
        bool Through(RoadShot s)
        {
            while (s.left > 0)
            {
                RoadUnit next = null;
                // Where it ends, at the edge of the picture, it still strikes whoever has come into it.
                double deep = s.T >= s.Time ? 1 : .5, at = Around ? Start + (Line + Sight - Start) * Math.Min(1, s.T / s.Time) : s.X, from = Around ? Start : s.X0;
                foreach (var f in Foes)
                    if (!f.Down && !f.doomed && !(Around && f.Rolls > 0) && f.X - f.Wide * deep <= at && f.X > from && Along(f, s.Turn, BoltLane) && !s.hit.Contains(f.Id) && (next == null || f.X < next.X) && (!Yard || f.X - f.Wide <= Line + YardSees)) next = f;
                if (next == null) return false;
                s.hit.Add(next.Id);
                s.left--;
                bool closes = Closes(next, s.Size);
                Hurt(next, s.Power, s.By, s.Size, pulls: s.press);
                if (closes) Break(next, s.By, s.Size);
                Nail(next, s.By, s.Size);
                Sticks(next, s.By, s.Size);
            }
            return true;
        }
    }
}
