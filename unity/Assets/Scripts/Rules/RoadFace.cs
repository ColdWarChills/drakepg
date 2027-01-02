using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>A heap of them round the one who wears the hyena's face, or round his box on the road.</summary>
    public sealed class RoadBrawl
    {
        public int Id, By, Size;
        /// <summary>Who wears the face (0: they beat the box). It stays the same when that one falls early: the heap goes on where it stood.</summary>
        public int On;
        public bool Box;
        /// <summary>Where it is on the ground (RoadUnit.Gx, Gz); seconds since it began, seconds it lasts.</summary>
        public double X, Z, T, Time;
        /// <summary>So many have run to it in all; so many of them it has thrown out again.</summary>
        public int Many, Out;
        // Who wears the face, as long as the heap is on him; those who run to it or beat there; big ones and coats beside the box, who feel it as it springs up.
        internal RoadUnit on;
        internal readonly List<RoadUnit> ins = new List<RoadUnit>();
        internal List<RoadUnit> near;
        internal double power;
        /// <summary>Which press of the fight it comes from (RoadLlama.cs).</summary>
        internal int press;
        /// <summary>When it is over the face (or the box) jumps on, one size smaller.</summary>
        internal bool passes;
        /// <summary>So many were called away, fell or were knocked out of it by something else: their turn is left out.</summary>
        internal int lost;
    }

    public sealed partial class RoadUnit
    {
        /// <summary>It wears the hyena's face: seconds left, of; the size of the block that brought it (4: the round one).</summary>
        public double Faced, FacedOf;
        public int FacedSize;
        /// <summary>The brawl it runs to or beats in (RoadBrawl.Id; 0: none), its place there (0 the first), and whether it has got there.</summary>
        public int Brawl => brawl?.Id ?? 0;
        public int BrawlAt;
        public bool Brawling;
        internal RoadBrawl brawl;
        /// <summary>A big one that takes its own for the hero: seconds it is still turned to them, of; its blow has come down on them.</summary>
        public double Fooled, FooledOf;
        public bool FoolStruck;
        /// <summary>Fooled in its run it turns and runs back through them (as long as RoadUnit.Rolls).</summary>
        public bool RunsBack;
        // Whose heap it is that it wears the face for; how fast it runs to one.
        internal RoadBrawl worn;
        internal double haste;
        // Fooled: by whose block, how big; so many blows it still owes them, when the next one comes down; at which heap (null: at whoever is near); at itself.
        internal int foolBy, foolSize, foolLeft;
        internal double foolAt;
        internal RoadBrawl foolOn;
        internal bool foolSelf;
    }

    /// <summary>
    /// The hyena (2026-12-26, the designer's "maybe some mask character could something like chaos incarnate sowing madness in the field", then "Build it now").
    /// One rule: he pastes his silly face on a monster, and the others beat that one up. No luck in it, and it never turns on the three.
    ///  - The poster flies at once and hurts whoever gets it. Its own run at it, pile on and are thrown out again one after the other, each hurt by it. Whoever
    ///    the poster would fell stays on its feet and falls last.
    ///  - While a ring closes the striker takes the one with the face for the hero: its ring breaks, and what was in its blow goes against its own.
    ///  - His second weapon is a jack-in-the-box: it lands among them, they beat on it, and it springs up and throws them all.
    /// Whom a block is about is settled at the press (Mocks): so what lights up before it is what it strikes.
    /// </summary>
    public sealed partial class RoadFight
    {
        public const int Hyena = 10;
        public readonly List<RoadBrawl> Brawls = new List<RoadBrawl>();

        /// <summary>His face, for one, two and three joined and the round block: so many run to it, from so far, px; so long they brawl; what it costs the one who wears it and
        /// each who is thrown out again, times his might.</summary>
        static readonly int[] FaceMany = { 4, 9, 20 };
        static readonly double[] FaceFar = { 120, 200, 330 }, FaceTime = { .48, .8, 1.15, 1.4 }, FaceHits = { 2.5, 6, 13, 12 };
        /// <summary>His box: so many come, from so far, for so long; what it costs each as it springs up; seconds it flies; big ones so near feel it too.</summary>
        static readonly int[] BoxMany = { 6, 12, 24 };
        static readonly double[] BoxFar = { 220, 340, 520 }, BoxTime = { .9, 1.4, 2 }, BoxHits = { 3, 6.5, 14 };
        const double BoxFly = .25, BoxNear = 110, BoxBehind = 110;
        /// <summary>What everybody who beats a big one costs it, times his might.</summary>
        const double BeatHits = 1.2;
        /// <summary>px a second they run to it; when the first one flies out, and how long before the end the last one; with nobody there the face is off so soon.</summary>
        const double BrawlRun = 1100, OutFrom = .16, OutTo = .05, Lonely = .4;
        /// <summary>Attacked from all sides only those come who stand no farther round than this, radians. The round block makes so many heaps, each of those so far round it.</summary>
        const double FaceArc = 1.4, HeapFar = 260;
        const int Heaps = 5;
        /// <summary>A ring closes: so near the striker the one who gets the face stands, px. Its blow comes down after so many seconds, so far round; with Turncoat again
        /// after so many more; so long it stands there afterwards. So far off it looks for more of its own.</summary>
        const double FoolNear = 300, FoolIn = .34, FoolNext = .42, FoolTail = .3, FoolSeeks = 420;
        public const double FoolFar = 180;
        const int FoolTimes = 3;

        /// <summary>How many big ones have taken their own for a hero so far.</summary>
        public int Fools { get; private set; }

        // Break is called because of his face just now: at this heap the striker turns to (null: something else broke it). Whom the preview has given a heap already.
        RoadBrawl fooling;
        List<RoadUnit> spoken;

        // --- Whom it is about ---

        /// <summary>One poster or box of a press: who gets it, who is fooled by it, who runs to it, which big ones and coats stand beside the box, where it goes, how long it flies.</summary>
        sealed class Mock
        {
            public RoadUnit On, Fools;
            public List<RoadUnit> With = new List<RoadUnit>(), Near;
            public double X, Z, Time;
        }

        static bool Heavy(RoadUnit f) => f.Of.HeavyEvery > 0;

        /// <summary>In a heap, or wearing the face.</summary>
        static bool Busy(RoadUnit f) => f.brawl != null || f.Faced > 0;

        /// <summary>The face can be pasted on it.</summary>
        static bool Wearable(RoadUnit f) => !f.Down && !f.doomed && !f.Aloft && f.Eaten == null && f.Rolls <= 0 && f.Topples <= 0 && f.line == null;

        /// <summary>It is free to run there. (Ice, nails and a dizzy head do not keep it: it tears loose. `big`: big ones come as well.)</summary>
        static bool Joins(RoadUnit f, bool big) => Wearable(f) && !Busy(f) && f.hook == null && f.helps == null && f.Of.Coat <= 0 && (!Heavy(f) || big && !f.Of.Boss && !f.Big && f.Wrong <= 0 && f.OnBack <= 0 && f.Fooled <= 0);

        /// <summary>Attacked from all sides: on the same side of the three.</summary>
        bool Elsewhere(RoadUnit f, double turn) => Around && Math.Abs(Turned(f.Turn - turn)) > FaceArc;

        /// <summary>The nearest of these to a place, so many at most, from so far.</summary>
        List<RoadUnit> Company(List<RoadUnit> free, RoadUnit but, double x, double z, double turn, double far, int many)
        {
            var some = free.FindAll(o => o != but && !Elsewhere(o, turn) && Between(o, x, z) <= far);
            some.Sort((a, b) => { int c = Between(a, x, z).CompareTo(Between(b, x, z)); return c != 0 ? c : a.Id.CompareTo(b.Id); });
            if (some.Count > many) some.RemoveRange(many, some.Count - many);
            return some;
        }
        List<RoadUnit> Company(List<RoadUnit> free, RoadUnit on, double far, int many) => Company(free, on, on.Gx, on.Gz, on.Turn, far + (on.Of.Small ? 0 : on.Wide), many);

        /// <summary>The one of these with the most of the free ones round it, the nearest to the three first. `most`: how many those are.</summary>
        RoadUnit Middle(List<RoadUnit> some, List<RoadUnit> free, double far, out int most)
        {
            RoadUnit best = null;
            most = -1;
            foreach (var c in some)
            {
                int n = 0;
                double to = far + (c.Of.Small ? 0 : c.Wide);
                foreach (var o in free) if (o != c && !Elsewhere(o, c.Turn) && Between(o, c) <= to) n++;
                if (n > most) { most = n; best = c; }
            }
            return best;
        }

        /// <summary>Held by a hook, or busy helping the Bogmother up: it gets the face only when nobody else is there.</summary>
        static bool Held(RoadUnit f) => f.hook != null || f.helps != null;

        /// <summary>Seconds a poster flies there, in whole steps: so the preview knows whether a ring will be gold by then.</summary>
        double ByFace(double way) => Math.Ceiling((.08 + way / 5000) * 60 - 1e-6) / 60;

        /// <summary>Who is spoken for already: by something of his in the air, or by the first poster of this press.</summary>
        List<RoadUnit> Taken(List<Mock> had)
        {
            var some = new List<RoadUnit>();
            foreach (var s in Shots)
            {
                if (s.sure == null) continue;
                some.AddRange(s.sure);
                if (s.aim != null) some.Add(s.aim);
            }
            if (had != null) foreach (var m in had) { some.AddRange(m.With); if (m.On != null) some.Add(m.On); }
            return some;
        }

        /// <summary>The ring that closes now is one a block this big can stop, and nothing of his is on its way there yet.</summary>
        RoadUnit Foolable(int size, List<Mock> had)
        {
            var f = Closing;
            if (f == null || f.Down || f.Struck || !Breaks(f, size) || f.X - f.Wide - Line > Sight) return null;
            foreach (var s in Shots) if (s.fools == f) return null;
            if (had != null) foreach (var m in had) if (m.Fools == f) return null;
            return f;
        }

        /// <summary>All the posters or boxes a block of his this big sends out now.</summary>
        List<Mock> Mocks(RoadUnit h, int size)
        {
            if (size >= Round) return Riot(h);
            var all = new List<Mock>();
            for (int i = 0; i < (h.Pick == 1 && size == 1 ? 2 : 1); i++)
            {
                var m = Mocked(h, size, all, h.Gx, h.Gz);
                // (The second one only for others than the first: never two on the same.)
                if (m == null || i > 0 && (m.On != null ? Busy(m.On) || Taken(all).Contains(m.On) : m.With.Count == 0)) break;
                all.Add(m);
            }
            return all;
        }

        /// <summary>The next one, sent from that place. Null: nobody is there.</summary>
        Mock Mocked(RoadUnit h, int size, List<Mock> had, double x, double z)
        {
            bool big = h.Fork == 2 && size > 1;
            var seen = Seen();
            var taken = Taken(had);
            var free = seen.FindAll(o => Joins(o, big) && !taken.Contains(o));
            var striker = Foolable(size, had);
            var m = h.Arm == 1 ? Boxed(size, seen, taken, free, striker) : Posted(size, seen, taken, free, striker);
            if (m == null) return null;
            m.Fools = striker;
            if (h.Arm != 1) m.Time = ByFace(Around ? Length(m.X - x, m.Z - z) : Math.Abs(m.X - x));
            return m;
        }

        /// <summary>Whom he marks: one of its own beside a striker, so that this one is fooled; else in the thickest crowd; with three joined the biggest one.</summary>
        Mock Posted(int size, List<RoadUnit> seen, List<RoadUnit> taken, List<RoadUnit> free, RoadUnit striker)
        {
            double far = FaceFar[size - 1];
            RoadUnit on = null;
            if (striker != null)
            {
                // Small ones first, those behind it first, the nearest first; one who is in a heap already only if there is nobody else.
                double best = double.MaxValue;
                foreach (var f in seen)
                {
                    if (f == striker || Heavy(f) || !Wearable(f)) continue;
                    double way = Between(f, striker);
                    if (way > FoolNear) continue;
                    double rate = way + (f.X >= striker.X ? 0 : 1e3) + (f.Of.Small ? 0 : f.Of.Coat > 0 ? 4e3 : 2e3) + (Busy(f) || Held(f) || taken.Contains(f) ? 1e4 : 0);
                    if (rate < best) { best = rate; on = f; }
                }
                on ??= striker;
            }
            else
            {
                var some = seen.FindAll(f => Wearable(f) && !Busy(f) && !Held(f) && !taken.Contains(f));
                on = Middle(some.FindAll(f => !Heavy(f)), free, far, out int most);
                var bigs = some.FindAll(Heavy);
                if (size >= 3)
                {
                    // The giant, or the big one with the most of its own round it. (With nobody there to beat it, while a crowd stands elsewhere: the crowd.)
                    var giant = bigs.Find(f => f.Of.Boss);
                    int round = 0;
                    var great = giant ?? Middle(bigs, free, far, out round);
                    if (great != null && (giant != null || on == null || round >= Math.Min(BigFrom, most))) on = great;
                    // No big one: a middle one before the small ones, by the same rule.
                    else if (great == null && Middle(some.FindAll(f => !Heavy(f) && !f.Of.Small), free, far, out round) is RoadUnit middle && round >= Math.Min(BigFrom, most)) on = middle;
                }
                else on ??= bigs.Count > 0 ? bigs[0] : null;
                // All of them wear one or are in a heap: a new one on the nearest of those.
                on ??= seen.Find(Wearable);
            }
            if (on == null) return null;
            return new Mock { On = on, X = on.Gx, Z = on.Gz, With = Company(free, on, far, FaceMany[size - 1]) };
        }
        /// <summary>So many must be round a big one for three joined to go for it and not for the thickest crowd.</summary>
        const int BigFrom = 5;

        /// <summary>Behind whoever draws back, so many seconds from now. (On the heroes' page not behind the right board.)</summary>
        double BehindHim(RoadUnit f, double seconds)
        {
            double x = Lead(f, seconds) + f.Wide + BoxBehind;
            return Yard ? Math.Min(x, Line + YardBox) : x;
        }

        /// <summary>Where the box goes: behind a striker, else into the thickest crowd; with nobody there who would come, to the feet of the nearest big one or coat.</summary>
        Mock Boxed(int size, List<RoadUnit> seen, List<RoadUnit> taken, List<RoadUnit> free, RoadUnit striker)
        {
            double far = BoxFar[size - 1];
            var m = new Mock { Time = BoxFly };
            double turn;
            if (striker != null)
            {
                turn = striker.Turn;
                (m.X, m.Z) = Ground(BehindHim(striker, BoxFly), turn);
                m.With = Company(free, striker, m.X, m.Z, turn, far, BoxMany[size - 1]);
            }
            else
            {
                var on = Middle(free, free, far, out _);
                if (on != null)
                {
                    turn = on.Turn;
                    m.With = Company(free, null, on.Gx, on.Gz, turn, far, BoxMany[size - 1]);
                    (m.X, m.Z) = Then(on, BoxFly);
                }
                else
                {
                    on = seen.Find(f => Wearable(f) && Heavy(f)) ?? seen.Find(Wearable);
                    if (on == null) return null;
                    turn = on.Turn;
                    (m.X, m.Z) = Ground(Lead(on, BoxFly) - on.Wide * .6, turn);
                }
                (m.X, m.Z) = Around ? Outside((m.X, m.Z), 60, turn) : (Math.Max(Line + 70, m.X), 0);
            }
            if (Yard) m.X = Math.Min(m.X, Line + YardBox);
            m.Near = seen.FindAll(f => (Heavy(f) || f.Of.Coat > 0) && Wearable(f) && f != striker && !m.With.Contains(f) && Beside(f, m.X, m.Z, BoxNear));
            return m;
        }

        /// <summary>The round block: everybody in sight, in at most five heaps. The giant wears one, then the big ones, then those in the thickest spots.</summary>
        List<Mock> Riot(RoadUnit h)
        {
            var seen = Seen();
            var taken = Taken(null);
            var free = seen.FindAll(o => Joins(o, false) && !taken.Contains(o));
            // (One who draws back before the other big ones: his ring must break, also if a smaller face that cannot do it is on its way to him.)
            var striker = Foolable(Round, null);
            var heads = seen.FindAll(f => Wearable(f) && (f == striker || !taken.Contains(f)) && f.Fooled <= 0 && (Heavy(f) || f.Of.Coat > 0));
            int Rank(RoadUnit f) => f.Of.Boss ? 0 : f == Closing ? 1 : Heavy(f) ? 2 : 3;
            heads.Sort((a, b) => Rank(a) != Rank(b) ? Rank(a).CompareTo(Rank(b)) : a.X != b.X ? a.X.CompareTo(b.X) : a.Id.CompareTo(b.Id));
            if (heads.Count > Heaps) heads.RemoveRange(Heaps, heads.Count - Heaps);
            var left = free.FindAll(o => !heads.Exists(w => !Elsewhere(o, w.Turn) && Between(o, w) <= HeapFar + w.Wide));
            while (heads.Count < Heaps && left.Count > 0)
            {
                var on = Middle(left, left, HeapFar, out _);
                heads.Add(on);
                left.RemoveAll(o => o == on || !Elsewhere(o, on.Turn) && Between(o, on) <= HeapFar);
            }
            // Nobody is free: one more face on whoever is there.
            if (heads.Count == 0 && seen.Find(Wearable) is RoadUnit any) heads.Add(any);
            var all = heads.ConvertAll(w => new Mock { On = w, X = w.Gx, Z = w.Gz, Fools = w == Closing && !w.Struck ? w : null, Time = ByFace(To(h, (w.Gx, w.Gz))) });
            foreach (var o in free)
            {
                if (heads.Contains(o)) continue;
                Mock to = null;
                double best = 0;
                foreach (var m in all)
                {
                    // To the nearest heap, attacked from all sides to one on his own side if there is any.
                    double way = Between(o, m.On) + (Elsewhere(o, m.On.Turn) ? 1e4 : 0);
                    if (to == null || way < best) { to = m; best = way; }
                }
                to?.With.Add(o);
            }
            foreach (var m in all) m.With.Sort((a, b) => { int c = Between(a, m.On).CompareTo(Between(b, m.On)); return c != 0 ? c : a.Id.CompareTo(b.Id); });
            return all;
        }

        /// <summary>For the preview: everybody a block of his this big would strike now.</summary>
        List<RoadUnit> Mocking(RoadUnit h, int size)
        {
            var hit = new List<RoadUnit>();
            var all = Mocks(h, size);
            void Add(RoadUnit f) { if (!hit.Contains(f)) hit.Add(f); }
            foreach (var m in all) { if (m.On != null) Add(m.On); foreach (var o in m.With) Add(o); if (m.Near != null) foreach (var o in m.Near) Add(o); }
            // Whoever is in a heap does not come to help the Bogmother up.
            spoken = new List<RoadUnit>(hit);
            bool box = h.Arm == 1 && size < Round;
            foreach (var m in all)
            {
                // What his block bursts, topples or rolls as any other does: only those the press itself strikes.
                var struck = new List<RoadUnit>();
                if (m.On != null) struck.Add(m.On);
                if (box) { struck.AddRange(m.With); struck.AddRange(m.Near); }
                var f = m.Fools;
                double slow = f != null && f.Rams ? Slow(f) : 1;
                bool trick = f != null && Tricks(f) && (size >= 3 || f.Wind - f.T <= Gold + m.Time * slow + 1e-6);
                if (f != null && !struck.Contains(f)) struck.Add(f);
                Bangs(struck, size, trick, m.Time * slow);
                foreach (var o in struck) Add(o);
                if (f == null || trick || m.On == f) continue;
                foreach (var o in Foes) if (o != f && Reached(o) && (f.Rams ? Trodden(o, f, m.Time) : Below(o, m))) Add(o);
            }
            spoken = null;
            return hit;
        }

        /// <summary>For the preview: it will stand where the fooled one strikes; it stands in the way of the one who runs back.</summary>
        bool Below(RoadUnit o, Mock m)
        {
            var (x, z) = Then(o, m.Time + FoolIn);
            return (Around ? Length(x - m.X, z - m.Z) : Math.Abs(x - m.X)) - (o.Of.Small ? 0 : o.Wide * .6) <= FoolFar;
        }
        bool Trodden(RoadUnit o, RoadUnit f, double seconds)
        {
            double from = Lead(f, seconds);
            return (o.Of.Small || !o.Of.Boss && !o.Big && o.Air <= 0) && Along(o, f.Turn, f.Wide * .6) && Lead(o, seconds) >= from - f.Wide - 10 && Lead(o, seconds + BackTime) <= from + f.Wide + BackSpeed * .675 * BackTime;
        }

        /// <summary>A blow of one of its own finds it there. (Whose end is sure falls anyway: only the one with the face is struck down before it.)</summary>
        static bool Reached(RoadUnit o) => !o.Down && !o.Aloft && o.Eaten == null && o.Rolls <= 0 && o.line == null && o.Topples <= 0 && (!o.doomed || o.worn != null);

        // --- The press ---

        void Paste(RoadUnit h, int size)
        {
            var all = Mocks(h, size);
            for (int i = 0; i < all.Count; i++)
            {
                if (i == 0) Face(h, all[i].X, all[i].Z);
                Sends(h, size, all[i], h.Arm == 1 && size < Round, h.Pick == 2 && size > 1 && size < Round);
            }
        }

        RoadShot Sends(RoadUnit h, int size, Mock m, bool box, bool passes)
        {
            var s = Lob(h, box ? RoadLook.Box : RoadLook.Face, size, (m.X, m.Z), m.Time, box ? 190 : 26, h.Might * (box ? BoxHits : FaceHits)[size - 1], 0);
            s.aim = m.On;
            s.fools = m.Fools;
            s.sure = m.With;
            s.near = m.Near;
            s.passes = passes;
            return s;
        }

        /// <summary>The one it was meant for is gone: the poster goes on to another one, from where it is. False: nobody is there.</summary>
        bool Onward(RoadShot s)
        {
            if (Won || Lost) return false;
            var h = Heroes[s.By];
            s.sure = null;
            s.aim = s.fools = null;
            Mock m;
            if (s.Size < Round) m = Mocked(h, s.Size, null, s.X, s.Z);
            else
            {
                // One of many: the nearest who has none yet.
                var taken = Taken(null);
                RoadUnit on = null;
                foreach (var f in Seen()) if (Wearable(f) && !Busy(f) && !taken.Contains(f) && (on == null || Between(f, s.X, s.Z) < Between(on, s.X, s.Z))) on = f;
                m = on == null ? null : new Mock { On = on, X = on.Gx, Z = on.Gz, With = Company(Foes.FindAll(o => Joins(o, false) && !taken.Contains(o)), on, HeapFar, 99) };
            }
            if (m?.On == null) return false;
            s.sure = m.With;
            s.aim = m.On;
            s.fools = m.Fools;
            s.X0 = s.X;
            s.Y0 = s.Y;
            s.Z0 = s.Z;
            s.T = 0;
            s.Time = .03 + Between(m.On, s.X, s.Z) / 2400;
            s.High = 0;
            return true;
        }

        // --- It sticks ---

        RoadBrawl Begins(RoadShot s, double x, double z, double time)
        {
            var b = new RoadBrawl { Id = ids++, By = s.By, Size = s.Size, Box = s.Look == RoadLook.Box, X = x, Z = z, Time = time, power = s.Power, passes = s.passes, near = s.near, press = s.press };
            Brawls.Add(b);
            return b;
        }

        void Pasted(RoadShot s)
        {
            var w = s.aim;
            if (Won || Lost || w == null || !Wearable(w)) return;
            int size = s.Size;
            var b = Begins(s, w.Gx, w.Gz, FaceTime[size - 1]);
            // A new face on the old one: it stays on as long as anybody beats it.
            foreach (var old in Brawls) if (old != b && old.on == w) b.Time = Math.Max(b.Time, old.Time - old.T + .02);
            Leave(w);
            w.helps = null;
            w.Heaves = false;
            b.On = w.Id;
            b.on = w;
            w.worn = b;
            w.FacedSize = size;
            var with = s.sure.FindAll(o => o != w && Joins(o, Heroes[s.By].Fork == 2 && size > 1 && size < Round));
            // It wears it itself, and its ring breaks by it: as long as it slaps itself the face stays on.
            bool own = Closes(w, size), trick = own && Tricks(w) && Ripe(w, size);
            if (with.Count == 0) b.Time = Math.Min(b.Time, Lonely);
            if (own && !trick) b.Time = Math.Max(b.Time, Turned_(s.By) + .02);
            w.Faced = w.FacedOf = b.Time;
            Events.Add(new RoadEvent(RoadCue.Faced, w.Id, w.Gx, size, b.Time, s.By, z: w.Gz));
            Wounds(w, s.Power, s.By, size, 0, s.press);
            Pile(b, with);
            if (Heroes[s.By].Arm == 2 && size < Round) Hangs(w, b);
            if (own) Breaks_(w, b, trick);
            else if (s.fools != null && Closes(s.fools, size)) Breaks_(s.fools, b, Tricks(s.fools) && Ripe(s.fools, size));
            // A giant whose ring this block was too small for goes on with its blow; everybody else stands there and waves.
            if (!w.Big || w.Struck || w.doomed) { w.Doing = RoadAct.None; w.Big = w.Rams = false; }
        }

        void Opened(RoadShot s)
        {
            if (Won || Lost) return;
            var b = Begins(s, s.X1, s.Z1, BoxTime[s.Size - 1]);
            Events.Add(new RoadEvent(RoadCue.Boxed, b.Id, b.X, s.Size, b.Time, s.By, z: b.Z));
            Pile(b, s.sure.FindAll(o => Joins(o, Heroes[s.By].Fork == 2 && s.Size > 1)));
            if (s.fools != null && Closes(s.fools, s.Size)) Breaks_(s.fools, b, Tricks(s.fools) && Ripe(s.fools, s.Size));
        }

        /// <summary>These run to it.</summary>
        void Pile(RoadBrawl b, List<RoadUnit> with)
        {
            b.Many = with.Count;
            for (int i = 0; i < with.Count; i++)
            {
                var o = with[i];
                o.brawl = b;
                o.BrawlAt = i;
                o.Brawling = false;
                o.Doing = RoadAct.None;
                o.Ice = o.Nailed = o.Daze = o.Flat = o.Itches = o.Trip = 0;
                o.Nose = false;
                o.home = double.NaN;
                if (o.Air <= 0) o.Shove = 0;
                // From the other end of the picture faster, or they would come too late.
                o.haste = Math.Max(BrawlRun, Between(o, b.X, b.Z) / (b.Time * .5));
                b.ins.Add(o);
                Events.Add(new RoadEvent(RoadCue.Piles, o.Id, o.Gx, i, b.Id, b.By, z: o.Gz));
            }
        }

        /// <summary>It hurts this one, but whoever it would fell stays on its feet: it falls when the brawl is over.</summary>
        void Wounds(RoadUnit w, double hits, int by, int size, int link, int pulls = 0)
        {
            if (w.Down || w.doomed) return;
            // (A block of his knocks one of the raccoons out of their coat as any other: RoadCoat.cs. And whose face has come off already falls at once.)
            if (w.Of.Coat > 0 || w.worn == null) { Hurt(w, hits, by, size, link, pulls: pulls); return; }
            double feels = Part(w, by) * Tender(w, by, size);
            bool ends = hits * feels >= w.Hp - 1e-6;
            Hurt(w, ends ? Math.Max(w.Hp - .5, w.Hp * .5) / feels : hits, by, size, link, shown: hits * feels, pulls: pulls);
            if (ends && !w.Down) w.doomed = true;
        }

        // --- The brawl ---

        /// <summary>It leaves the heap, or the heap loses it.</summary>
        static void Leave(RoadUnit o)
        {
            if (o.brawl == null) return;
            if (o.brawl.ins.Remove(o)) o.brawl.lost++;
            o.brawl = null;
            o.Brawling = false;
        }

        /// <summary>Nothing has caught, frozen or felled it meanwhile. (Who is thrown leaves in Throw.)</summary>
        static bool Stays(RoadUnit o) => Wearable(o) && o.hook == null && o.helps == null && o.Ice <= 0 && o.Nailed <= 0 && o.Faced <= 0;

        /// <summary>It runs there and hits; true as long as it does. It bites nobody meanwhile.</summary>
        bool Beats(RoadUnit f, double dt)
        {
            var b = f.brawl;
            if (b == null) return false;
            if (!Stays(f)) { Leave(f); return false; }
            f.Cool = Math.Max(f.Cool, .3);
            f.HeavyIn -= dt;
            if (f.Air > 0) { f.Air = Math.Max(0, f.Air - dt); return true; }
            var (x, z) = HeapAt(b, f);
            double way = Between(f, x, z), step = Math.Min(way, f.haste * dt);
            if (step > 1e-6)
            {
                if (Around) Place(f, f.Gx + (x - f.Gx) / way * step, f.Gz + (z - f.Gz) / way * step);
                else f.X += Math.Sign(x - f.X) * step;
            }
            // Never through the three.
            f.X = Math.Max(f.X, Line + f.Wide + 4);
            f.Walked += step;
            f.Walking = step > 1e-6;
            if (Between(f, x, z) < 10) f.Brawling = true;
            return true;
        }

        /// <summary>Its place in the heap: on the road one on this side, one on that; attacked from all sides all round.</summary>
        (double x, double z) HeapAt(RoadBrawl b, RoadUnit f)
        {
            double edge = (b.on != null ? b.on.Wide * .55 : b.Box ? 60 : 24) + 16;
            int i = f.BrawlAt;
            if (!Around) return (Math.Max(Line + f.Wide + 4, b.X + (i % 2 == 0 ? 1 : -1) * (edge + 9 * Math.Min(11, i / 2))), 0);
            double off = edge + 7 * Math.Min(11, i / 3);
            var (x, z) = (b.X + Math.Cos(i * 2.4) * off, b.Z + Math.Sin(i * 2.4) * off);
            double least = Hold + f.Wide + 4, far = Length(x - Start, z);
            return far >= least ? (x, z) : (Start + (x - Start) * least / Math.Max(1, far), z * least / Math.Max(1, far));
        }

        /// <summary>When the so-manieth of them flies out: at even steps, the last one right before the end.</summary>
        static double OutAt(RoadBrawl b, int nth) => b.Many < 2 ? OutFrom : OutFrom + (b.Time - OutTo - OutFrom) * nth / (b.Many - 1);

        void StepFaces(double dt)
        {
            if (Won || Lost) return;
            for (int i = 0; i < Brawls.Count; i++)
            {
                var b = Brawls[i];
                b.T += dt;
                var w = b.on;
                if (w != null)
                {
                    if (w.Down || w.Eaten != null || w.Aloft) { Bares(w, b); b.on = null; }
                    // Rolling, swung or running off it takes the face along, the heap stays where it was.
                    else if (w.Rolls > 0 || w.line != null || w.Topples > 0) b.on = null;
                    else (b.X, b.Z) = (w.Gx, w.Gz);
                }
                for (int n = b.ins.Count - 1; n >= 0; n--) if (!Stays(b.ins[n])) Leave(b.ins[n]);
                if (!b.Box)
                    while (b.Out + b.lost < b.Many && b.T >= OutAt(b, b.Out + b.lost) && b.ins.Find(o => o.Brawling) is RoadUnit next) Tumble(b, next);
                if (b.T < b.Time) continue;
                if (b.Box) Springs(b);
                // Whoever did not get there in time flies all the same.
                foreach (var o in b.ins.ToArray()) if (o.brawl == b) { if (o.Down) Leave(o); else Tumble(b, o); }
                Brawls.RemoveAt(i--);
                Ends(b);
            }
            foreach (var f in Foes) if (f.worn != null) f.Faced = Math.Max(0, f.worn.Time - f.worn.T);
        }

        /// <summary>One is thrown out of the heap again.</summary>
        void Tumble(RoadBrawl b, RoadUnit o)
        {
            b.ins.Remove(o);
            o.brawl = null;
            o.Brawling = false;
            Events.Add(new RoadEvent(RoadCue.Tumbles, o.Id, o.Gx, b.Out++, b.Id, b.By, z: o.Gz));
            // What he did to a big one before that.
            if (b.on != null && Heavy(b.on)) Wounds(b.on, Heroes[b.By].Might * BeatHits, b.By, b.Size, 1);
            // (The box is the block itself, only later: so it bursts and topples what a block bursts and topples.)
            Hurt(o, b.power, b.By, b.Size, link: b.Box ? 0 : 1, pulls: b.Box ? b.press : 0);
            if (o.Down || o.Rolls > 0 || o.Topples > 0) return;
            if (b.Box) Throw(o, .9, 90); else Throw(o, .5, 130);
        }

        /// <summary>The box springs up: they all fly, and the big ones and the coats beside it feel it. (Nobody in a coat runs to a box. But a block is a block: one joined knocks one of them out.)</summary>
        void Springs(RoadBrawl b)
        {
            var near = b.near.FindAll(f => Wearable(f) && Beside(f, b.X, b.Z, BoxNear * 2));
            Events.Add(new RoadEvent(RoadCue.Sprung, b.Id, b.X, b.ins.Count + near.Count, by: b.By, z: b.Z));
            foreach (var f in near)
            {
                if (f.Down) continue;
                Hurt(f, b.power, b.By, b.Size, pulls: b.press);
                if (!f.Down && !f.Of.Boss) Throw(f, .6, 90);
            }
        }

        /// <summary>The face comes off.</summary>
        static void Bares(RoadUnit w, RoadBrawl b)
        {
            if (w.worn != b) return;
            w.worn = null;
            w.Faced = 0;
        }

        /// <summary>It is over: now the one with the face falls, if that was its end.</summary>
        void Ends(RoadBrawl b)
        {
            foreach (var w in Foes)
            {
                if (w.worn != b) continue;
                Bares(w, b);
                // (One that rolls, or has its own blow still to do, falls after that.)
                if (w.doomed && !w.Down && w.Rolls <= 0 && w.Wrong <= 0 && w.Topples <= 0) Fall(w, b.By, b.Size);
                break;
            }
            Events.Add(new RoadEvent(RoadCue.Brawled, b.Id, b.X, b.Size, b.Many, b.By, z: b.Z));
            var h = Heroes[b.By];
            if (!b.passes || h.Down) return;
            var m = Mocked(h, b.Size - 1, null, b.X, b.Z);
            if (m == null) return;
            LeapsOff(b);
            // From the old place it leaps on, a little slower than out of his hand.
            if (!b.Box) m.Time += .1;
            var s = Sends(h, b.Size - 1, m, b.Box, false);
            s.X0 = s.X = b.X;
            s.Z0 = s.Z = b.Z;
            s.Y0 = s.Y = 70;
            s.High = b.Box ? 190 : 110;
        }

        /// <summary>It wears the face and is dazed: it neither walks nor bites. (A ring no block of this size breaks goes on closing.)</summary>
        bool Waves_(RoadUnit f, double dt)
        {
            if (f.Faced <= 0 || f.Big && !f.Struck) return false;
            f.Doing = RoadAct.None;
            f.Big = f.Rams = false;
            f.Cool = Math.Max(f.Cool, .3);
            f.HeavyIn -= dt;
            return true;
        }

        // --- The striker takes its own for the hero ---

        /// <summary>It has something of its own that goes off when its ring breaks in the golden moment, or by three joined.</summary>
        static bool Tricks(RoadUnit f) => Spiky(f) || f.Of.Hoops > 0 || f.Swollen || f.Of.Blunder > 0 || f.Of.Tips > 0;

        /// <summary>So long it stands turned round when he fools it.</summary>
        double Turned_(int by) => FoolIn + FoolNext * (Strikes(by) - 1) + FoolTail;
        int Strikes(int by) => Heroes[by].Fork == 1 ? FoolTimes : 1;

        /// <summary>His face or his box breaks its ring. With its own trick to do it does that; else it turns to the heap.</summary>
        void Breaks_(RoadUnit f, RoadBrawl b, bool trick)
        {
            f.foolBy = b.By;
            f.foolSize = b.Size;
            f.foolOn = b;
            f.foolSelf = !b.Box && b.On == f.Id;
            f.foolLeft = 0;
            fooling = trick ? null : b;
            Break(f, b.By, b.Size);
            fooling = null;
            // Turncoat: after its own trick it goes on striking them.
            if (trick && !f.Down && Heroes[b.By].Fork == 1) { f.foolLeft = FoolTimes; f.foolOn = null; f.foolSelf = false; }
        }

        /// <summary>Its ring is broken and it has no trick of its own: it turns round. In its run it runs back through them (`ran`).</summary>
        void Fool(RoadUnit f, bool ran)
        {
            Fools++;
            f.FoolStruck = false;
            f.Shove = f.Air = 0;
            f.foolLeft = Strikes(f.foolBy);
            f.foolAt = FoolIn;
            f.RunsBack = ran && !f.foolSelf;
            f.Fooled = f.FooledOf = f.RunsBack ? BackTime : Turned_(f.foolBy);
            Events.Add(new RoadEvent(RoadCue.Fooled, f.Id, f.Gx, f.RunsBack ? 1 : 0, f.foolOn.On, f.foolBy, z: f.Gz));
            if (!f.RunsBack) return;
            // (The run is the first of what it does to them.)
            f.foolLeft--;
            f.foolOn = null;
            f.Rolls = BackTime;
            f.rollOf = 0;
            f.rollBy = f.foolBy;
        }

        /// <summary>It stands turned round and strikes; true as long as it does.</summary>
        bool Fooled_(RoadUnit f, double dt)
        {
            if (Won || Lost) { f.Fooled = f.foolLeft = 0; return false; }
            if (f.Fooled <= 0)
            {
                if (f.foolLeft <= 0) return false;
                // After its run or its own trick: is there anybody left to strike?
                var o = Victim(f);
                if (o == null || f.doomed) { f.foolLeft = 0; return false; }
                f.FoolStruck = false;
                f.foolAt = FoolIn;
                f.Fooled = f.FooledOf = FoolIn + FoolNext * (f.foolLeft - 1) + FoolTail;
                Events.Add(new RoadEvent(RoadCue.Fooled, f.Id, f.Gx, 0, o.Id, f.foolBy, z: f.Gz));
            }
            f.Fooled = Math.Max(0, f.Fooled - dt);
            f.Doing = RoadAct.None;
            f.Cool = Math.Max(f.Cool, .3);
            f.HeavyIn = Math.Max(f.HeavyIn - dt, .4);
            if (f.foolLeft <= 0 || f.FooledOf - f.Fooled < f.foolAt - 1e-9) return true;
            f.foolLeft--;
            f.foolAt += FoolNext;
            if (f.foolSelf) Slaps(f);
            else
            {
                // The first blow falls on the heap, the next ones on whoever of them is near then. (So does the first one if a hook or a rod has carried it off from there.)
                var on = f.foolOn;
                f.foolOn = null;
                if (on != null && Beside(f, on.X, on.Z, FoolSeeks)) Slaps(f, on.X, on.Z);
                else if (Victim(f) is RoadUnit o) Slaps(f, o.Gx, o.Gz);
                else { f.foolLeft = 0; f.Fooled = Math.Min(f.Fooled, FoolTail); }
            }
            return true;
        }

        /// <summary>The one of its own near it with the most others round it.</summary>
        RoadUnit Victim(RoadUnit f)
        {
            var near = Foes.FindAll(o => o != f && Reached(o) && Between(o, f) - f.Wide <= FoolSeeks);
            return Middle(near, near, FoolFar, out _);
        }

        /// <summary>Its heavy blow comes down among its own.</summary>
        void Slaps(RoadUnit f, double x, double z)
        {
            f.FoolStruck = true;
            var own = Foes.FindAll(o => o != f && Reached(o) && Beside(o, x, z, FoolFar));
            Events.Add(new RoadEvent(RoadCue.Slaps, f.Id, x, own.Count, FoolFar, f.foolBy, z: z));
            foreach (var o in own)
            {
                if (o.Down) continue;
                Sweeps(o, f);
                Hurt(o, o.Of.Small ? o.Hp : o.MaxHp * (o.Of.Boss ? WrongGiant : Heavy(o) ? WrongBig : WrongHalf), f.foolBy, 3, link: 1);
                // (Who wears the face or beats there stays: the heap throws it out itself.)
                if (!o.Down && !o.Of.Boss && !Busy(o)) Throw(o, .5, 150);
            }
        }

        /// <summary>It wears the face itself, and slaps that.</summary>
        void Slaps(RoadUnit f)
        {
            f.FoolStruck = true;
            Events.Add(new RoadEvent(RoadCue.Slaps, f.Id, f.Gx, 1, 0, f.foolBy, z: f.Gz));
            Wounds(f, Heroes[f.foolBy].Might * FaceHits[f.foolSize - 1], f.foolBy, f.foolSize, 1);
        }

        /// <summary>The fight is over, or on the heroes' page another one stands there: nothing of it stays.</summary>
        void ClearFaces()
        {
            foreach (var b in Brawls) Events.Add(new RoadEvent(RoadCue.Brawled, b.Id, b.X, b.Size, b.Many, b.By, z: b.Z));
            foreach (var f in Foes)
            {
                f.brawl = null;
                f.Brawling = false;
                f.Fooled = f.foolLeft = 0;
                f.foolOn = null;
                if (f.RunsBack) { f.RunsBack = false; f.Rolls = 0; f.rollBy = -1; }
                if (f.worn == null) continue;
                var by = f.worn;
                Bares(f, by);
                if (f.doomed && !f.Down && f.Rolls <= 0 && f.Wrong <= 0) Fall(f, by.By, by.Size);
            }
            Brawls.Clear();
            Boards.Clear();
        }
    }
}
