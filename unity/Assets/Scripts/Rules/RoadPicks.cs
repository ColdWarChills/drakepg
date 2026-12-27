using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>A piece of the road where something lies for a while: Thorn's roots that stay, Frost's ice.</summary>
    public sealed class RoadPatch
    {
        public int Id, By, Size;
        /// <summary>From here to there; seconds left, of.</summary>
        public double X0, X1, Left, Of, Power;
        /// <summary>Who has slipped on it already.</summary>
        internal readonly HashSet<int> had = new HashSet<int>();
    }

    /// <summary>Stone's wall on its way down the road.</summary>
    public sealed class RoadRoller
    {
        public int Id, By;
        public double X0, X, X1, Power;
        internal readonly HashSet<int> hit = new HashSet<int>();
    }

    /// <summary>
    /// The two cards of a hero's third level (2026-12-24, his "maybe have their trees and builds if it fits"). He wears one of them and
    /// may change it whenever he is in the town. One pays for blocks pressed at once or in the right moment, the other for joined
    /// ones or for a full road (his "some better as a single block spam, some better as 2 block spam"), and each is seen on the road:
    ///  - Stone: a heavy blow stopped with one block brings that block back / a wall of three joined rolls down the road.
    ///  - Ram: a run right after another counts one more / the small ones he fells fly into the big one.
    ///  - Frost: who falls frozen bursts / ice stays on the road and they slip on it.
    ///  - Fire: one block throws two balls / two and three joined go off twice.
    ///  - Thorn: the roots stay / health nobody needs flies off as spikes.
    ///  - Ranger: five arrows in one burst / twice the arrows, into the crowd.
    ///  - The hyena: a single block marks two of them / after two and three joined the face jumps on, a size smaller (both in RoadFace.cs).
    /// </summary>
    public sealed partial class RoadFight
    {
        // --- The numbers ---

        /// <summary>Ram: so soon after his last run a block counts one more than that one did; after a three it begins anew.</summary>
        public const double FuryTime = 2.5;
        /// <summary>Ram: how far off a big one may be for the small ones to fly into it, how long they fly, how hard, how many in one run.</summary>
        const double FlingFar = 700, FlingTime = .3, FlingHits = 1.25;
        const int FlingMost = 8;
        /// <summary>Stone's wall: how far it rolls, px a second, how hard (a small one falls whatever it has).</summary>
        const double RollFar = 520, RollFast = 820, RollHits = 8;
        /// <summary>Fire and the crossbow: seconds until the second one of a pair; until two and three joined go off once more.</summary>
        const double TwinIn = .16, OnceIn = .75;
        /// <summary>Flames a single block of the lantern lays the second time: with the first four a little more than a block of two is worth.</summary>
        const int TwinFlames = 2;
        /// <summary>Ranger's arrows in the rain; so many in one burst, that hard.</summary>
        static readonly int[] RainArrows = { 2, 6, 16 };
        public const int QuillsIn = 5;
        const double QuillHits = 16;
        /// <summary>Thorn's roots that stay: how long the piece of road is, how long they stay, how hard they prick once a second, how much slower one
        /// goes in them. The spikes: how hard each, if none of the health was needed.</summary>
        static readonly double[] BedLong = { 170, 270, 420, 1200 }, SpikeHits = { 4, 7, 11, 16 };
        const double BedTime = 4, BedHits = 1.7, BedSlow = .35;
        /// <summary>Frost: how far round a frozen one that bursts, how hard; the ice on the road: from where on, how long, how many seconds, what a fall
        /// costs.</summary>
        const double ShardFar = 105, ShardHits = 3, ShardIn = .06, SheetFrom = 100, SheetTime = 6, SlipHits = 1.25;
        static readonly double[] SheetLong = { 220, 340, 520, 1200 };

        /// <summary>What lies on the road: roots that stay, ice; the wall that rolls.</summary>
        public readonly List<RoadPatch> Beds = new List<RoadPatch>(), Sheets = new List<RoadPatch>();
        public readonly List<RoadRoller> Rolling = new List<RoadRoller>();

        // Fire's and the crossbow's second ones; who bursts next; small ones on their way into a big one.
        readonly List<(double at, int seat, int size)> again = new List<(double, int, int)>();
        readonly List<(double at, double x, double z, int by, int size)> shards = new List<(double, double, double, int, int)>();
        readonly List<(double at, RoadUnit into, int by, int size, double power)> flying = new List<(double, RoadUnit, int, int, double)>();
        // The wall that stands came from one block alone; it rolls when it ends. Small ones thrown in this run of Ram's.
        bool alone, rolls;
        int flung;

        /// <summary>A blow falls on the wall of one single block that may come back: its place in the row stays free for it. (The first blow of a fight
        /// finds any wall in time. A giant's no single block stops, so nothing comes back and the row fills up.)</summary>
        bool Awaits => alone && Closing != null && !Closing.Of.Boss && (wall > 0 || Smashes == 0 && waits != null) && Heroes[wallSeat].Kind == Stone && Heroes[wallSeat].Pick == 1;

        /// <summary>His card is about blocks pressed one by one.</summary>
        static bool Singles(RoadUnit h) => h.Pick == 1 && (h.Kind == Stone || h.Kind == Ram || h.Kind == Fire || h.Kind == Hyena || h.Kind == Mosquito || h.Kind == Llama);

        void ClearPicks()
        {
            again.Clear();
            shards.Clear();
            flying.Clear();
            Rolling.Clear();
            Beds.Clear();
            ClearPan();
            ClearFaces();
            ClearLlama();
            ClearArms();
            ClearForks();
        }

        void StepPicks(double dt)
        {
            for (int i = 0; i < again.Count; i++)
            {
                var (at, seat, size) = again[i];
                if (Time < at) continue;
                var h = Heroes[seat];
                // Another block of Ram's is under way: his second run comes behind that one.
                if (h.Kind == Ram && !h.Down && h.Doing == RoadAct.Skill && !Won && !Lost) continue;
                again.RemoveAt(i--);
                if (h.Down || Won || Lost) continue;
                Begin(h, RoadAct.Skill, 0, size >= 3 ? .46 : .32);
                h.Struck = true;
                h.Size = size;
                Events.Add(new RoadEvent(RoadCue.Act, h.Id, h.X + h.Wide, size, Off, h.Seat));
                if (h.Kind == Bow) Bolt(h, size);
                else if (h.Kind == Ram) { if (Other(h, size)) UseOther(h, size); else Charge(h, size, 0); }
                else if (h.Arm == 1 && h.Pick == 1) Kindle(h, size, TwinFlames);
                else Burns(h, size);
            }
            for (int i = 0; i < flying.Count; i++)
            {
                var (at, into, by, size, power) = flying[i];
                if (Time < at) continue;
                flying.RemoveAt(i--);
                Events.Add(new RoadEvent(RoadCue.Struck, into.Id, into.X, size, by: by));
                Hurt(into, power, by, size);
            }
            for (int i = 0; i < shards.Count; i++)
            {
                var (at, x, z, by, size) = shards[i];
                if (Time < at) continue;
                shards.RemoveAt(i--);
                Events.Add(new RoadEvent(RoadCue.Shards, x: x, size: size, by: by, z: z));
                double power = Heroes[by].Might * ShardHits;
                foreach (var f in Foes.FindAll(f => !f.Down && Beside(f, x, z, ShardFar))) Hurt(f, f.Of.Small ? power : power * .5, by, Math.Max(1, size), shard: true);
            }
            StepRolling(dt);
            StepBeds(dt);
            StepSheets(dt);
        }

        // --- Stone ---

        /// <summary>He stopped the blow in the right moment with one block: it lies in the row again.</summary>
        void Returns(RoadUnit h)
        {
            if (h.Kind != Stone || h.Pick != 1 || h.Down) return;
            alone = false;
            if (Yard) { Events.Add(new RoadEvent(RoadCue.Back, 0, Line)); return; }
            if (Row.Count >= Places) return;
            var block = new RoadBlock { Id = ids++, Seat = h.Seat, Slide = .30 + .034 * (Places - Row.Count) };
            Row.Add(block);
            Events.Add(new RoadEvent(RoadCue.Deal, block.Id, size: 1));
            Events.Add(new RoadEvent(RoadCue.Back, block.Id, Line));
        }

        /// <summary>The wall has ended, by its time or under a blow: it rolls.</summary>
        void RollOff()
        {
            rolls = false;
            if (Won || Lost) return;
            Rolling.Add(new RoadRoller { Id = ids++, By = wallSeat, X0 = Line + 30, X = Line + 30, X1 = Around ? Math.Min(Start + Rim, Line + 30 + RollFar) : Line + 30 + RollFar, Power = Heroes[wallSeat].Might * RollHits });
            Events.Add(new RoadEvent(RoadCue.Rolls, x: Line + 30, by: wallSeat));
        }

        void StepRolling(double dt)
        {
            for (int i = 0; i < Rolling.Count; i++)
            {
                var r = Rolling[i];
                r.X = Math.Min(r.X1, r.X + RollFast * dt);
                foreach (var f in Foes.FindAll(f => !f.Down && f.Rolls <= 0 && f.X - f.Wide <= r.X && f.X + f.Wide >= r.X0 && !r.hit.Contains(f.Id)))
                {
                    r.hit.Add(f.Id);
                    Hurt(f, f.Of.Small ? Math.Max(f.Hp, r.Power) : r.Power, r.By, 3);
                    if (!f.Down && !f.Of.Boss) Throw(f, .5, 140);
                }
                if (r.X >= r.X1) Rolling.RemoveAt(i--);
            }
        }

        // --- Ram ---

        /// <summary>As how big this block counts: right after another run of his one more than that one did.</summary>
        int Counts(RoadUnit h, int size) => size < Round && Furious(h) ? Math.Max(size, h.fury + 1) : size;

        /// <summary>Ram is still at it: his next block counts one more.</summary>
        public bool Furious(RoadUnit h) => h.Kind == Ram && h.Pick == 1 && !h.Down && h.fury > 0 && h.fury < 3 && Time - h.furyAt <= FuryTime;

        /// <summary>A small one he felled flies into the nearest big one that is in the picture.</summary>
        void Fling(RoadUnit h, RoadUnit f)
        {
            if (h.Pick != 2 || flung >= FlingMost) return;
            RoadUnit into = null;
            foreach (var o in Foes)
                if (!o.Down && !o.doomed && o.Of.HeavyEvery > 0 && o.X - o.Wide < Line + Sight && Between(o, f) - o.Wide <= FlingFar && (into == null || Between(o, f) < Between(into, f))) into = o;
            if (into == null) return;
            double wait = .02 * flung++;
            flying.Add((Time + FlingTime + wait, into, h.Seat, h.Size, h.Might * FlingHits));
            Events.Add(new RoadEvent(RoadCue.Thrown, f.Id, f.X, h.Size, into.Id, h.Seat));
        }

        /// <summary>Seconds a small one flies into the big one.</summary>
        public const double Flies = FlingTime;

        // --- Fire ---

        void Burns(RoadUnit h, int size)
        {
            int n = size - 1;
            if (h.Arm == 1) Kindle(h, size, Flames[n]);
            else
            {
                var at = Thickest(BallWide[n], BallTime[n], h.Turn);
                Face(h, at.x, at.z);
                Lob(h, RoadLook.FireBall, size, at, BallTime[n], BallHigh[n], h.Might * BallHits[n], BallWide[n]);
            }
        }

        // --- Ranger ---

        /// <summary>Twice the arrows, each into another one, the nearest first; the first goes for the ring that closes if it can break it.</summary>
        void Rain(RoadUnit h, int size)
        {
            double power = h.Might * ArrowHits;
            var had = new List<RoadUnit>();
            for (int i = 0; i < RainArrows[size - 1]; i++)
            {
                var t = i == 0 && Closing != null && !Closing.Down && Breaks(Closing, size) ? Closing : Rained(had) ?? Rained(null);
                if (i == 0 && t != null) Face(h, t.Gx, t.Gz);
                var at = t != null ? (t.Gx, t.Gz) : Ground(Line + 260 + 40 * i, h.Turn);
                var s = Lob(h, RoadLook.RainArrow, size, at, ByRain(h, at), 150 + 14 * (i % 4), power, 0);
                s.Wait = i * .022;
                s.aim = t;
                if (t == null) continue;
                t.meant += power * Part(t, h.Seat);
                had.Add(t);
            }
        }

        /// <summary>The nearest one in sight whom the arrows in the air leave standing and who is not among these.</summary>
        RoadUnit Rained(List<RoadUnit> but)
        {
            foreach (var f in Seen()) if (!f.doomed && f.Hp - f.meant > 0 && (but == null || !but.Contains(f))) return f;
            return null;
        }

        /// <summary>So many arrows rain with this many joined; so many flames a single block of the lantern lays the second time.</summary>
        public static int Rains(int size) => RainArrows[Math.Min(size, 3) - 1];
        public static int Twice => TwinFlames;

        /// <summary>Whom the rain of a block this big would meet now: those the arrows in the air leave standing.</summary>
        List<RoadUnit> Rained(int size)
        {
            var hit = Seen();
            hit.RemoveAll(f => f.doomed || f.Hp - f.meant <= 0);
            if (Closing != null && !Closing.Down && Breaks(Closing, size)) { hit.Remove(Closing); hit.Insert(0, Closing); }
            if (hit.Count > RainArrows[size - 1]) hit.RemoveRange(RainArrows[size - 1], hit.Count - RainArrows[size - 1]);
            return hit;
        }

        /// <summary>An arrow of his block stays in it; the fifth makes them burst.</summary>
        void Sticks(RoadUnit f, int by, int many)
        {
            var h = Heroes[by];
            if (h.Kind != Bow || h.Pick != 1 || f.Down || f.doomed) return;
            f.Quills += many;
            Events.Add(new RoadEvent(RoadCue.Sticks, f.Id, f.X, amount: Math.Min(f.Quills, QuillsIn), by: by));
            if (f.Quills < QuillsIn) return;
            f.Quills -= QuillsIn;
            Events.Add(new RoadEvent(RoadCue.Quills, f.Id, f.X, by: by));
            Hurt(f, h.Might * QuillHits, by, 3);
        }

        // --- Thorn ---

        /// <summary>The roots stay where they broke out.</summary>
        void Bed(RoadUnit h, int size)
        {
            if (h.Pick != 1) return;
            double from = Line + Math.Max(40, Off - 20);
            if (Around) from = Math.Max(Line + 40, Math.Min(from, Start + Rim - 10 - BedLong[size - 1]));
            Beds.Add(new RoadPatch { Id = ids++, By = h.Seat, Size = size, X0 = from, X1 = Lies(from + BedLong[size - 1]), Left = BedTime, Of = BedTime, Power = h.Might * BedHits });
            if (Other(h, size)) return;
            // The block itself pricks these just now.
            foreach (var f in Within(Gets(Thorn, size))) f.pricked = Math.Max(f.pricked, Time + 1);
        }

        /// <summary>How far on something lies on the road: on the heroes' page not to where the next ones come from, on the round deck not over its edge.</summary>
        double Lies(double to) => Yard ? Math.Min(to, Line + YardFrom - 60) : Around ? Math.Min(to, Start + Rim - 10) : to;

        /// <summary>He stands in what lies there.</summary>
        static bool In(RoadPatch p, RoadUnit f) => f.X + f.Wide * .4 >= p.X0 && f.X - f.Wide * .4 <= p.X1;

        /// <summary>How fast it goes: in the roots a third as fast. A giant tears them up.</summary>
        double Slow(RoadUnit f)
        {
            if (!f.Of.Boss) foreach (var b in Beds) if (In(b, f)) return BedSlow;
            return 1;
        }

        void StepBeds(double dt)
        {
            for (int i = 0; i < Beds.Count; i++)
            {
                var b = Beds[i];
                b.Left -= dt;
                if (b.Left <= 0) { Beds.RemoveAt(i--); continue; }
                foreach (var f in Foes.FindAll(f => !f.Down && f.Air <= 0 && f.Rolls <= 0 && Time >= f.pricked && In(b, f)))
                {
                    f.pricked = Time + 1;
                    Hurt(f, b.Power, b.By, 1);
                }
            }
        }

        /// <summary>The biggest of them in sight: a giant before a big one before the others, the nearest first.</summary>
        RoadUnit Biggest()
        {
            RoadUnit best = null;
            foreach (var f in Seen()) if (!f.doomed && (best == null || f.Of.Boss && !best.Of.Boss || f.Of.Boss == best.Of.Boss && Rate(f) > Rate(best))) best = f;
            return best;
        }

        /// <summary>The part of the health this one had no need of flies off him into the biggest of them.</summary>
        void Spike(RoadUnit h, RoadUnit from, int size, double part)
        {
            if (h.Pick != 2 || part < .2) return;
            var t = Biggest();
            if (t == null) return;
            var s = Lob(from, RoadLook.Spike, size, (t.Gx, t.Gz), .14 + To(from, (t.Gx, t.Gz)) / 2000, 46, h.Might * SpikeHits[size - 1] * part, 0);
            s.By = h.Seat;
            s.Wait = .05 * from.Seat;
            s.aim = t;
        }

        // --- Frost ---

        /// <summary>One that falls in the ice, or by a block of Frost's, bursts. Whoever a burst fells does not burst.</summary>
        void Shatters(RoadUnit f, int by, int size)
        {
            int seat = Heroes.FindIndex(h => h.Kind == Frost && h.Pick == 1 && !h.Down);
            if (seat < 0 || f.Ice <= 0 && !(by == seat && size > 0)) return;
            shards.Add((Time + ShardIn, f.Gx, f.Gz, seat, Math.Min(3, size)));
        }

        void StepSheets(double dt)
        {
            for (int i = 0; i < Sheets.Count; i++)
            {
                var s = Sheets[i];
                s.Left -= dt;
                if (s.Left <= 0) { Sheets.RemoveAt(i--); continue; }
                // Whoever runs onto it slips, once on each; a giant does not.
                foreach (var f in Foes.FindAll(f => !f.Down && f.Walking && !f.Of.Boss && f.Air <= 0 && f.Ice <= 0 && f.Rolls <= 0 && In(s, f) && s.had.Add(f.Id)))
                {
                    Events.Add(new RoadEvent(RoadCue.Slips, f.Id, f.X, s.Size, by: s.By));
                    bool closes = f.Rams && Closes(f, 1);
                    Hurt(f, Heroes[s.By].Might * SlipHits, s.By, 1);
                    if (closes) Break(f, s.By, 1);
                    else if (!f.Down) Throw(f, .55, 30);
                }
            }
        }
    }
}
