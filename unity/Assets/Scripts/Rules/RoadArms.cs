using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>Ram's hook on its chain: out along the road and back again.</summary>
    public sealed class RoadHook
    {
        public int Id, By, Size;
        /// <summary>The edge of the one in front, how far out it gets, where its tip is now; seconds since it was thrown. Attacked from all sides: which way it
        /// flies (RoadUnit.Turn); the three are then as far from the middle as X says (RoadUnit.X).</summary>
        public double Edge, Far, Tip, T, Turn;
        /// <summary>Seconds it flies out and seconds it takes back.</summary>
        public const double Out = .11, Back = .33;
        public bool Comes => T >= Out;

        /// <summary>Where its tip is after so many seconds.</summary>
        internal double At(double t)
        {
            if (t <= Out) return Edge + (Far - Edge) * t / Out;
            double u = Math.Min(1, (t - Out) / Back);
            return Far + (Edge - Far) * u * u * (3 - 2 * u);
        }
    }

    /// <summary>Somebody on Frost's line: up in an arc and down on the others. Or too heavy for it: it only jerks him.</summary>
    public sealed class RoadCatch
    {
        public int Id, By, Size;
        public RoadUnit Of;
        /// <summary>He is swung up; else the line only jerks him.</summary>
        public bool Lifts;
        /// <summary>From here to there, so high; seconds since the press. (Attacked from all sides: places on the ground, RoadUnit.Gx and Gz.)</summary>
        public double X0, X1, Z0, Z1, High, T;
        /// <summary>Whom he was going to land on as the block was pressed: they are hit also if they have walked on a little since.</summary>
        internal List<RoadUnit> sure;
        /// <summary>His ring was gold as the hook bit, or it was three joined: what was in his blow turns against his own where he comes down.</summary>
        internal bool ripe;
        /// <summary>Which press of the fight it is (RoadLlama.cs).</summary>
        internal int press;
        /// <summary>Seconds until the hook is in him, until he comes down; a jerked one is let go after so many.</summary>
        public const double Bites = .05, Time = .38, Jerk = .24;

        internal static double Way(double t) => Math.Max(0, Math.Min(1, (t - Bites) / (Time - Bites)));
        internal double At(double t) { double u = Way(t); return X0 + (X1 - X0) * u * u * (3 - 2 * u); }
        internal double AtZ(double t) { double u = Way(t); return Z0 + (Z1 - Z0) * u * u * (3 - 2 * u); }
    }

    /// <summary>A flower of Thorn's beside the heroes: it spits seeds until it withers.</summary>
    public sealed class RoadFlower
    {
        public int Id, By;
        /// <summary>The sunflower of three joined.</summary>
        public bool Big;
        public double X, Z, Lane, Left, Of, Power;
        /// <summary>Seeds it has spat so far.</summary>
        public int Spat;
        /// <summary>It bursts when it withers (Thorn's second card).</summary>
        internal bool bursts;
        internal double cool;
        public bool Bursts => bursts;
        /// <summary>Grown from a chilli seed; set alight by a block of Fire's (RoadChilli.cs).</summary>
        public bool Hot, Lit;
        internal int litBy;
    }

    public sealed partial class RoadUnit
    {
        /// <summary>Dazed by Ram's hook: seconds left in which it does nothing.</summary>
        public double Daze;
        /// <summary>It hangs on Ram's hook, or on Frost's line in the air.</summary>
        public bool Dragged => hook != null && hook.Comes;
        public bool Swung => line != null;
        /// <summary>How much of its way through the air is done, 0 to 1.</summary>
        public double Swing => line == null ? 0 : RoadCatch.Way(line.T);
        /// <summary>It is swung back towards the heroes.</summary>
        public bool SwungBack => line != null && line.X1 < line.X0;
        internal RoadHook hook;
        internal RoadCatch line;
        /// <summary>Where it stood as the hook took it, and where it comes to lie, px before the one in front.</summary>
        internal double was, heaped;
        /// <summary>On the heroes' page: it goes back to its place afterwards (NaN: it stands there).</summary>
        internal double home = double.NaN;
    }

    /// <summary>
    /// The second weapons of the three he takes in (2026-12-24, his "each hero can have an additional weapon or two that they can unlock,
    /// improving their skills"). Each does another thing with the same blocks, bigger with two and three joined; the round block stays:
    ///  - Ram's chain hook: he stays where he is and pulls all of them into one heap right before the heroes. It fells none of the small
    ///    ones, so the heap is always there for whoever strikes next, and for a moment nobody in it does anything.
    ///  - Frost's fishing rod: the biggest one it can lift goes up in an arc and down on the others, and they stand in ice for a moment. One
    ///    block lifts a small or a middle one, two a big one. Whoever is too heavy is only jerked: that stops his blow as the sword does.
    ///  - Thorn's seed bag: no healing; one, two or three flowers beside the heroes spit seeds for some seconds.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>The hook: how far, how hard, how long they are dazed once they lie in the heap; so many px on from where the first one stands.</summary>
        static readonly double[] HookFar = { 380, 660, 1100 }, HookHits = { 1.4, 2.8, 5.5 }, DazeTime = { .8, 1.2, 1.8 };
        const double HookOn = 120;
        /// <summary>The rod: how hard he comes down on the others (he himself no less), how far round him, how high he goes, how long they stand
        /// in ice.</summary>
        static readonly double[] SlamHits = { 3.1, 6.1, 11.7 }, SlamWide = { 60, 110, 220 }, SlamHigh = { 200, 280, 350 }, ChillTime = { .6, .9, 1.3 };
        /// <summary>The flowers: how long they stand, seconds between two seeds, how hard a seed of a small one is (a big monster feels
        /// half, as in the lantern's flames) and of the sunflower; with the second card so many more when they wither.</summary>
        public const double FlowerTime = 5;
        const double SpitEvery = .9, SpitFirst = .1, SeedHits = 3.4, SunSeedHits = 8;
        const int Pods = 3;
        /// <summary>Where they grow, px from the edge of the one in front and lane: between the heroes, nearer to us; the sunflower behind them.</summary>
        static readonly (double x, double lane)[] SmallAt = { (-120, 1), (-272, 1), (-424, 1), (-158, -1.3), (-310, -1.3), (-462, -1.3) }, SunAt = { (-120, -1.4), (-272, -1.4), (-424, -1.4) };

        public readonly List<RoadHook> Hooks = new List<RoadHook>();
        public readonly List<RoadCatch> Lines = new List<RoadCatch>();
        public readonly List<RoadFlower> Flowers = new List<RoadFlower>();

        /// <summary>His block does what the second weapon does (Ram, Frost, Thorn, the hyena: RoadFace.cs).</summary>
        static bool Other(RoadUnit h, int size) => size < Round && (h.Arm == 1 && (h.Kind == Ram || h.Kind == Frost || h.Kind == Thorn || h.Kind == Hyena) || h.Arm == 2 && h.Kind == Thorn);

        /// <summary>Seconds they are dazed in the heap.</summary>
        public static double Dazes(int size) => DazeTime[Math.Min(size, 3) - 1];

        /// <summary>What the second weapon's block does to the one it hits: the hook's tear, the slam on the others, a seed (the sunflower's with three).</summary>
        static double OtherDoes(int kind, int size) => kind == Ram ? HookHits[size - 1] : kind == Frost ? SlamHits[size - 1] : kind == Hyena ? BoxHits[size - 1] : size == 3 ? SunSeedHits : SeedHits;

        void UseOther(RoadUnit h, int size)
        {
            if (h.Kind == Ram) Hook(h, size);
            else if (h.Kind == Frost) Cast(h, size);
            else Sow(h, size);
        }

        /// <summary>Whom it would hit now.</summary>
        List<RoadUnit> OtherAim(RoadUnit h, int size)
        {
            if (h.Kind == Ram) return Hooked(size, Toward(h, size, HookLane[size - 1], Math.Min(Sight, Math.Max(HookFar[size - 1], Off + HookOn))));
            var hit = new List<RoadUnit>();
            if (h.Kind == Frost)
            {
                var f = Fish(size);
                if (f == null) return hit;
                hit.Add(f);
                if (!Lifts(f, size)) return hit;
                var to = Down(f, size);
                // (Not one that still rolls as he comes down.)
                foreach (var o in Foes) if (o != f && !o.Down && !o.Swung && (o.Rolls <= 0 || o.Rolls < RoadCatch.Time && !o.doomed) && Aside(o, to) - o.Wide <= SlamWide[size - 1]) hit.Add(o);
                if (f.Stack > 1) Toppled(f, hit, to.x);
                return hit;
            }
            // The first seed of each; then as if nobody had looked.
            var were = new List<(RoadUnit f, double meant)>();
            for (int i = 0; i < size; i++)
            {
                bool big = size == 3 && i == 0;
                var t = big ? Biggest() : Rained(null);
                if (t == null) break;
                if (!hit.Contains(t)) hit.Add(t);
                were.Add((t, t.meant));
                t.meant += (big ? h.Might * SunSeedHits : Feels(t, h.Might * SeedHits)) * Part(t, h.Seat);
            }
            for (int i = were.Count - 1; i >= 0; i--) were[i].f.meant = were[i].meant;
            return hit;
        }

        // --- Ram's chain hook ---

        List<RoadUnit> Hooked(int size, double turn)
        {
            var all = Within(Math.Min(Sight, Math.Max(HookFar[size - 1], Off + HookOn)));
            all.RemoveAll(f => f.Rolls > 0 || f.doomed || f.Swung || !Along(f, turn, HookLane[size - 1]));
            return all;
        }

        void Hook(RoadUnit h, int size)
        {
            if (Around) Swings(h, Toward(h, size, HookLane[size - 1], Math.Min(Sight, Math.Max(HookFar[size - 1], Off + HookOn))));
            h.outFrom = h.Out;
            h.Tail = .5;
            flung = 0;
            var hook = new RoadHook { Id = ids++, By = h.Seat, Size = size, Edge = Line, Tip = Line, Far = Line + Math.Min(Sight, Math.Max(HookFar[size - 1], Off + HookOn)), Turn = h.Turn };
            Hooks.Add(hook);
            var caught = Hooked(size, h.Turn);
            // Ram's second card: the small ones crash into the big one that lies in the heap with them, or into a giant who stands there.
            RoadUnit big = h.Pick != 2 ? null : caught.Find(f => f.Of.HeavyEvery > 0 && !f.Of.Boss) ?? caught.Find(f => f.Of.Boss && f.X - f.Wide - Line <= f.Of.Reach + 60);
            int n = 0;
            RoadUnit turned = null;
            foreach (var f in caught)
            {
                bool closes = Closes(f, size);
                double hits = h.Might * HookHits[size - 1], twice = Tender(f, h.Seat, size);
                // It drags the small ones along, it fells none of them: a heap of the fallen would be none.
                if (f.Of.Small) hits = Math.Min(hits, (f.Hp - Math.Min(1, f.Hp * .5)) / twice);
                // Those with next to nothing left are only pulled: there is no hit to tell of.
                if (!f.Of.Small || hits >= 1) Hurt(f, hits, h.Seat, size);
                if (closes) Break(f, h.Seat, size);
                // Whoever has something of his own to do is not dragged along: he rolls, he topples, or his helmet sits back to front.
                if (f.Wrong > 0) turned = f;
                if (f.Down || f.Of.Boss || f.Rolls > 0 || f.Topples > 0 || f.Wrong > 0) continue;
                f.Doing = RoadAct.None;
                f.Big = f.Rams = false;
                // Whoever flies just now comes down while it is dragged.
                f.Shove = 0;
                f.hook = hook;
                f.was = f.X;
                if (Yard && double.IsNaN(f.home)) f.home = f.X;
                // They lie on one another right where the first one would stand; whoever stands nearer already stays there.
                f.heaped = Math.Min(f.X - Line, f.Of.Reach + Hidden(h.Turn) + f.Wide + n++ % 4 * 6);
                // From behind one who looks the wrong way they come no farther than his back: there his blow comes down on them (RoadHelmet.cs).
                if (turned != null && f.X > turned.X) f.heaped = Math.Min(f.X - Line, Math.Max(f.heaped, turned.X - Line + 10 + n % 4 * 24));
                f.Daze = DazeTime[size - 1];
                if (big == null || !f.Of.Small || flung >= FlingMost) continue;
                flying.Add((Time + RoadHook.Out + RoadHook.Back + .02 * flung++, big, h.Seat, size, h.Might * FlingHits));
            }
        }

        // --- Frost's fishing rod ---

        /// <summary>So big a block swings him up: one alone a small or a middle one, two a big one; a giant nobody.</summary>
        static bool Lifts(RoadUnit f, int size) => !f.Of.Boss && (size > 1 || f.Of.HeavyEvery <= 0);

        /// <summary>Whom the hook goes for: the one who draws back, if this block stops him; else the biggest it can lift, the nearest first; else
        /// the nearest one there is.</summary>
        RoadUnit Fish(int size)
        {
            var all = Seen();
            all.RemoveAll(f => f.Rolls > 0 || f.doomed || f.Swung);
            if (Closing != null && all.Contains(Closing) && Breaks(Closing, size)) return Closing;
            RoadUnit best = null;
            foreach (var f in all) if (Lifts(f, size) && (best == null || Rate(f) > Rate(best))) best = f;
            return best ?? (all.Count > 0 ? all[0] : null);
        }

        /// <summary>Where he comes down: on the thickest of the others, or where he stands if there are none.</summary>
        (double x, double z) Down(RoadUnit f, int size)
        {
            double wide = SlamWide[size - 1], least = Line + f.Of.Reach + f.Wide, most = 0;
            var best = Ground(Math.Max(least, f.X), f.Turn);
            var all = Within(Sight - 60);
            all.RemoveAll(o => o == f || o.Rolls > 0 || o.doomed || o.Swung);
            foreach (var c in all)
            {
                double sum = 0, mid = 0, midZ = 0;
                var at = Then(c, RoadCatch.Time);
                foreach (var o in all)
                {
                    if (Aside(o, at) - o.Wide > wide) continue;
                    var (x, z) = Then(o, RoadCatch.Time);
                    sum++;
                    mid += x;
                    midZ += z;
                }
                if (sum <= most) continue;
                most = sum;
                best = Around ? Ground(Math.Max(least, Start + Length(mid / sum - Start, midZ / sum)), Math.Atan2(midZ / sum, mid / sum - Start)) : (Math.Max(least, mid / sum), 0);
            }
            return best;
        }

        /// <summary>px from where he comes down to where this one will be then.</summary>
        double Aside(RoadUnit o, (double x, double z) at)
        {
            var (x, z) = Then(o, RoadCatch.Time);
            return Around ? Length(x - at.x, z - at.z) : Math.Abs(x - at.x);
        }

        void Cast(RoadUnit h, int size)
        {
            h.Tail = .5;
            var f = Fish(size);
            if (f == null) return;
            Face(h, f.Gx, f.Gz);
            var c = new RoadCatch { Id = ids++, By = h.Seat, Size = size, Of = f, Lifts = Lifts(f, size), X0 = f.Gx, Z0 = f.Gz, High = SlamHigh[size - 1], press = h.press };
            Lines.Add(c);
            bool closes = Closes(f, size);
            c.ripe = closes && Ripe(f, size);
            if (!c.Lifts)
            {
                Events.Add(new RoadEvent(RoadCue.Jerked, f.Id, f.X, size, by: h.Seat));
                Hurt(f, h.Might * SlamHits[size - 1], h.Seat, size, pulls: h.press);
                if (closes) Break(f, h.Seat, size);
                // It leaves its ice at his feet.
                if (!f.Down) Ice(f, size);
                if (h.Pick == 2) Glaze(h, f.X, size);
                return;
            }
            (c.X1, c.Z1) = Down(f, size);
            c.sure = OtherAim(h, size);
            // It goes up with all that stick on it or are in it, and comes down with them (Slam).
            lifting = true;
            if (closes) Break(f, h.Seat, size);
            lifting = false;
            if (Yard && double.IsNaN(f.home)) f.home = f.X;
            f.Doing = RoadAct.None;
            f.Big = f.Rams = false;
            f.hook = null;
            f.Shove = f.Daze = f.Ice = f.Itches = f.Flat = f.Nailed = 0;
            f.line = c;
            // Off the road: nothing that lies there touches him, and nothing holds him down there.
            f.Air = f.AirOf = 1;
        }

        /// <summary>They stand in ice for a moment. (Whoever still draws back is a giant, and it was not enough for him.)</summary>
        void Ice(RoadUnit f, int size)
        {
            if (f.Down || f.Big && !f.Struck || f.Rolls > 0 || f.Topples > 0 || LastBlow(f)) return;
            f.Doing = RoadAct.None;
            f.Big = f.Rams = false;
            Ices(f, f.deep ? DeepTime : ChillTime[size - 1]);
            f.deep = false;
            Events.Add(new RoadEvent(RoadCue.Frozen, f.Id, f.X, size, by: Heroes.FindIndex(o => o.Kind == Frost)));
        }

        /// <summary>Frost's second card: ice stays on the road round there.</summary>
        void Glaze(RoadUnit h, double at, int size)
        {
            double from = Math.Max(Line + 40, at - SheetLong[size - 1] * .5);
            if (Around) from = Math.Max(Line + 40, Math.Min(from, Start + Rim - 10 - SheetLong[size - 1]));
            Sheets.Add(new RoadPatch { Id = ids++, By = h.Seat, Size = size, X0 = from, X1 = Lies(from + SheetLong[size - 1]), Left = SheetTime, Of = SheetTime });
        }

        /// <summary>He comes down: he and whoever is under him are hurt, and it all freezes.</summary>
        void Slam(RoadCatch c)
        {
            var h = Heroes[c.By];
            var f = c.Of;
            double power = h.Might * SlamHits[c.Size - 1];
            f.line = null;
            f.Air = 0;
            f.Cool = Math.Max(f.Cool, .4);
            Events.Add(new RoadEvent(RoadCue.Slammed, f.Id, f.Gx, c.Size, SlamWide[c.Size - 1], c.By, z: f.Gz));
            // (Raccoons in a coat do not come down on their feet: RoadCoat.cs.)
            if (f.Stack > 1) Topple_(f, c.By);
            var under = Foes.FindAll(o => !o.Down && !o.Swung && o.Rolls <= 0 && (o == f || Between(o, f) - o.Wide <= SlamWide[c.Size - 1] + (c.sure.Contains(o) ? 70 : 0)));
            // (One that will roll from there does so even if this was its end.)
            if (c.ripe && f.Of.Hoops > 0) lasts = f;
            foreach (var o in under)
            {
                Hurt(o, power, c.By, c.Size, pulls: c.press);
                if (o == f) Lets(f, c);
                Ice(o, c.Size);
            }
            lasts = null;
            if (h.Pick == 2) Glaze(h, f.X, c.Size);
        }

        /// <summary>Down with him, and with whatever he brought along: ripe as the hook bit, it rolls or bursts here; else those on its back are flung off.</summary>
        void Lets(RoadUnit f, RoadCatch c)
        {
            if (f.Down || f.Rolls > 0) return;
            if (c.ripe && Spiky(f)) Bowls(f, c.By);
            else if (c.ripe && f.Of.Hoops > 0) Loops(f, c.By);
            else if (c.ripe && f.Swollen) Burst(f, c.By);
            else Sheds(f, c.By);
        }

        // --- Thorn's seed bag ---

        void Sow(RoadUnit h, int size)
        {
            Rescue(h, size);
            for (int i = 0; i < size; i++)
            {
                bool big = size == 3 && i == 0;
                if (Around)
                {
                    var (x, z) = Plot(big);
                    Flowers.Add(new RoadFlower { Id = ids++, By = h.Seat, Big = big, X = x, Z = z, Left = FlowerTime + .06 * i, Of = FlowerTime + .06 * i, Power = h.Might * (big ? SunSeedHits : SeedHits), cool = SpitFirst + .12 * i, bursts = h.Pick == 2, Hot = h.Arm == 2 });
                    continue;
                }
                var spots = big ? SunAt : SmallAt;
                var at = spots[0];
                double out_ = 0;
                // The first place where none stands; with all of them taken a little farther back.
                for (int n = 0; n < 60; n++)
                {
                    at = spots[n % spots.Length];
                    out_ = n / spots.Length * 38;
                    if (!Flowers.Exists(o => o.Big == big && Math.Abs(o.X - (Line + at.x - out_)) < 34 && Math.Abs(o.Lane - at.lane) < .5)) break;
                }
                Flowers.Add(new RoadFlower
                {
                    Id = ids++, By = h.Seat, Big = big, X = Line + at.x - out_, Lane = at.lane, Left = FlowerTime + .06 * i, Of = FlowerTime + .06 * i, Power = h.Might * (big ? SunSeedHits : SeedHits),
                    cool = SpitFirst + .12 * i, bursts = h.Pick == 2, Hot = h.Arm == 2
                });
            }
            Bed(h, size);
        }

        /// <summary>What a seed this hard takes from it.</summary>
        static double Feels(RoadUnit f, double power) => f.Of.HeavyEvery > 0 ? power * .5 : power;
        static double Feels(RoadUnit f, RoadShot s) => (s.Look == RoadLook.Seed || s.Look == RoadLook.Pepper) && !s.whole ? Feels(f, s.Power) : s.Power;

        void Spit(RoadFlower w, RoadUnit t, bool whole, double wait)
        {
            var s = Lob(Heroes[w.By], RoadLook.Seed, w.Big ? 3 : 2, (t.Gx, t.Gz), .08 + Between(t, w.X, w.Z) / 3400, w.Big ? 30 : 46, w.Power, 0);
            s.X0 = s.X = w.X + (Around && t.Gx < w.X ? -1 : 1) * (w.Big ? 26 : 16);
            s.Z0 = s.Z = w.Z;
            s.Y0 = s.Y = w.Big ? 214 : 92;
            s.Wait = wait;
            s.whole = whole;
            s.aim = t;
            t.meant += Feels(t, s) * Part(t, w.By);
        }

        void StepFlowers(double dt)
        {
            for (int i = 0; i < Flowers.Count; i++)
            {
                var w = Flowers[i];
                w.Left -= dt;
                if (w.Left <= 0)
                {
                    Flowers.RemoveAt(i--);
                    if (!w.bursts || Won || Lost) continue;
                    var into = Biggest();
                    for (int n = 0; n < Pods && into != null; n++) if (w.Lit) Flares(w, into, .05 * n); else Spit(w, into, true, .05 * n);
                    continue;
                }
                if (Won || Lost || (w.cool -= dt) > 0) continue;
                // The small ones spit at the nearest, the sunflower at the biggest.
                var t = w.Big ? Biggest() : Rained(null);
                if (t == null) { w.cool = .1; continue; }
                w.cool = SpitEvery;
                w.Spat++;
                if (w.Lit) Flares(w, t, 0); else Spit(w, t, w.Big, 0);
            }
        }

        // --- Time ---

        void StepArms(double dt)
        {
            for (int i = 0; i < Hooks.Count; i++)
            {
                var k = Hooks[i];
                k.T += dt;
                k.Edge = Line;
                k.Tip = k.At(k.T);
                if (k.T < RoadHook.Out + RoadHook.Back) continue;
                Hooks.RemoveAt(i--);
                if (!Won) Events.Add(new RoadEvent(RoadCue.Heaped, x: Ground(Line + 60, k.Turn).x, size: k.Size, amount: Foes.FindAll(f => f.hook == k && !f.Down).Count, by: k.By, z: Ground(Line + 60, k.Turn).z));
                foreach (var f in Foes)
                {
                    if (f.hook != k) continue;
                    f.hook = null;
                    f.X = Math.Min(f.was, Line + f.heaped);
                }
            }
            for (int i = 0; i < Lines.Count; i++)
            {
                var c = Lines[i];
                c.T += dt;
                bool holds = !c.Of.Down && (!c.Lifts || c.Of.line == c);
                if (holds && c.T < (c.Lifts ? RoadCatch.Time : RoadCatch.Jerk)) continue;
                Lines.RemoveAt(i--);
                if (c.Of.line == c) c.Of.line = null;
                if (holds && c.Lifts) { if (Around) Place(c.Of, c.X1, c.Z1); else c.Of.X = c.X1; Slam(c); }
            }
            StepFlowers(dt);
        }

        /// <summary>It is on the hook, on the line or dazed: it does nothing by itself.</summary>
        bool Carried(RoadUnit f, double dt)
        {
            if (f.line != null)
            {
                if (Around) { Place(f, f.line.At(f.line.T), f.line.AtZ(f.line.T)); return true; }
                f.line.X1 = Math.Max(f.line.X1, Line + f.Of.Reach + f.Wide);
                f.X = f.line.At(f.line.T);
                return true;
            }
            if (f.hook != null)
            {
                // Once the hook has passed it on its way back it comes along.
                if (f.hook.Comes) f.X = Math.Min(f.was, f.hook.Tip + f.heaped);
                // Attacked from all sides they come together on the side he threw it to.
                if (Around && f.hook.Comes) f.Turn = Turned(f.Turn + Turned(f.hook.Turn - f.Turn) * (1 - Math.Exp(-dt * 5)));
                f.Ice = Math.Max(0, f.Ice - dt);
                f.Air = Math.Max(0, f.Air - dt);
                return true;
            }
            if (f.Air > 0 || f.Ice > 0) return false;
            if (f.Daze > 0) { f.Daze -= dt; Slide(f, dt); return true; }
            if (!Yard || double.IsNaN(f.home)) return false;
            // On the heroes' page they go back to their places, so that the next block has something to show.
            double step = Math.Min(f.home - f.X, f.Of.Speed * 1.3 * dt);
            if (step <= 0) { f.home = double.NaN; return false; }
            f.X += step;
            f.Walked += step;
            f.Walking = true;
            return true;
        }

        /// <summary>Where one on the hook or the line will be then.</summary>
        static double Ends(RoadUnit t, double seconds)
        {
            if (t.line != null) return t.line.At(t.line.T + seconds);
            double then = t.hook.T + seconds;
            return then < RoadHook.Out ? t.X : Math.Min(t.was, t.hook.At(then) + t.heaped);
        }

        void ClearArms()
        {
            Hooks.Clear();
            Lines.Clear();
            Flowers.Clear();
            foreach (var f in Foes)
            {
                // Whoever was in the air just comes down, from where he is.
                if (f.line != null)
                {
                    double high = f.High;
                    f.AirOf = Math.Max(.3, Math.Sqrt(high / 220));
                    f.Air = f.AirOf * .5 * (1 + Math.Sqrt(Math.Max(0, 1 - high / (220 * f.AirOf * f.AirOf))));
                    if (f.Swing > .5) f.Air = f.AirOf - f.Air;
                }
                f.hook = null;
                f.line = null;
                f.Daze = 0;
            }
        }
    }
}
