using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>One leap of the hare's: out to where he comes down on his great stamp (or his bell), or home again.</summary>
    public sealed class RoadLeap
    {
        public int Id;
        /// <summary>So many joined it stands for, 1 to 3 (4: his round block); as big as so many it comes down.</summary>
        public int Size, As;
        /// <summary>Whose blocks have woken him for it (his number in the team); -1: a block of his own was pressed.</summary>
        public int By = -1;
        /// <summary>Home again, nothing comes down; one of the two little ones that leap along; with his bell in place of the stamp.</summary>
        public bool Home, Little, Bell;
        /// <summary>It has come down.</summary>
        public bool Landed;
        /// <summary>From where to where on the ground (as RoadUnit.Gx and Gz), from how high, how high in between; seconds since it began, seconds until it comes down.</summary>
        public double X0, Z0, Y0, X1, Z1, Peak, T, Time;
        /// <summary>Half as wide as what it flattens, px.</summary>
        public double Wide;

        internal double power;
        /// <summary>Whose ring it breaks, or on whose head he was called (then with `headPower`): it goes along with him.</summary>
        internal RoadUnit on;
        internal double headPower;
        /// <summary>His round block: all the places, the so-manieth of them this is.</summary>
        internal (double x, double z, double turn)[] all;
        internal int nth;
        /// <summary>A block of his own: which press of the fight it is (RoadLlama.cs).</summary>
        internal int press;
        /// <summary>Whom this press has struck already; how many of them have flown on as planes.</summary>
        internal HashSet<int> had = new HashSet<int>();
        internal int folded;
        /// <summary>It came down before its time: his next block was pressed while he was up there. (The picture lets him go on from where he is seen.)</summary>
        public bool Cut { get; internal set; }
        /// <summary>The call he is answering with it.</summary>
        internal RoadFight.Call call;
        /// <summary>Hardly anybody is there any more: he goes for others (RoadFight.Steers), there.</summary>
        internal bool turns;
        internal double goX, goZ;

        /// <summary>So much of the time, and he is over the place; so much of it, and he is as high as he gets. From there it falls on them from above.</summary>
        const double Over = .62, Top = .45;
        double Done => Time <= 0 ? 1 : Math.Min(1, T / Time);
        double Way
        {
            get
            {
                double u = Done, left = 1 - Math.Min(1, u / Over);
                return Home ? u * u * (3 - 2 * u) : 1 - left * left;
            }
        }
        public double X => X0 + (X1 - X0) * Way;
        public double Z => Z0 + (Z1 - Z0) * Way;
        /// <summary>px over the ground.</summary>
        public double High
        {
            get
            {
                double u = Done;
                if (u >= 1) return 0;
                if (Home) return Y0 * (1 - u) + Peak * 4 * u * (1 - u);
                double up = 1 - u / Top, down = (u - Top) / (1 - Top);
                return u < Top ? Y0 + (Peak - Y0) * (1 - up * up) : Peak * (1 - down * down);
            }
        }
    }

    public sealed partial class RoadUnit
    {
        /// <summary>The hare: so many seconds more his ears stand up (0: he sleeps on his feet).</summary>
        public double Ears;
        /// <summary>Somebody has called him, and he has not gone yet.</summary>
        public bool Called { get; internal set; }
        /// <summary>His leap, as long as he is away from his place (null: he is there).</summary>
        public RoadLeap Leap { get; internal set; }
        /// <summary>A monster: pressed flat it lies there for so many seconds more, of.</summary>
        public double Flat, FlatOf;
    }

    /// <summary>
    /// The hare (2026-12-26, the designer's "if we have a chaser mask - it could glow when it was activated by some ones 2 block chain", then "Build the chaser").
    /// He sleeps on his feet, even as he walks, and strikes nobody by himself. One rule wakes him: another hero's two or three joined blocks go off. Then his ears
    /// shoot up, he leaps to where those struck and comes down on his great stamp: whoever is under it is flat for a while, or for good.
    ///  - A chase is nobody's press. It breaks no ring, sets off no trick and fells nobody who draws back: that stays for whoever waits for the right moment.
    ///  - His own block is the same leap, at once, by the law of every block: onto the one whose ring it can break, else where the most of them stand.
    ///  - Never two at a time: whatever calls him while he is out he answers from there, landing after landing.
    /// Round blocks and what comes once more by itself wake nobody. With his second weapon he comes down in an old bell (RoadBell.cs).
    /// </summary>
    public sealed partial class RoadFight
    {
        public const int Hare = 11;

        /// <summary>His stamp with one, two and three joined and for each of the four of his round block: how hard, times his might; half as wide as what it flattens; how
        /// long whoever is left lies there.</summary>
        static readonly double[] StampHits = { 3, 7, 14, 11 }, StampWide = { 75, 125, 200, 190 }, FlatTime = { .8, 1, 1.2, 1.4 };
        /// <summary>The same when another one's two or three joined have woken him.</summary>
        static readonly double[] ChaseHits = { 0, 3.5, 4.7 }, ChaseWide = { 0, 110, 170 };
        /// <summary>Seconds he is in the air for a block of his own, when he is woken, from one of his round block's four to the next, on his way home.</summary>
        public const double LeapTime = 16 / 60.0, ChaseTime = 18 / 60.0, NextTime = 9 / 60.0, HomeTime = 18 / 60.0;
        /// <summary>Woken he is off after so long at the soonest, once the other one's blocks have done what they do, and after so long at the latest.</summary>
        public const double WakeIn = .22, WakeMost = .5;
        /// <summary>So long he stands on his stamp before he goes home; so long he waits out there for somebody to come; so long he stays awake at home.</summary>
        const double Stays_ = .1, Waits_ = .5;
        public const double Dozes = 1.2;
        const double LeapHigh = 330, NextHigh = 210, HomeHigh = 110;
        /// <summary>In the air he still gets so far to one side, px a second.</summary>
        const double Veers = 2400;
        /// <summary>And he does as soon as another place is worth so many times as much.</summary>
        const double Better = 1.4;
        /// <summary>If all those are gone whom the other one's blocks were about, he goes for whoever has come so near, px (not for the first ones at the edge of the picture),
        /// and is so near to where they were. (It was 640: then he had called out that he comes and stood there for a second, until somebody was near.)</summary>
        const double Eager = 1000, About = 420;
        /// <summary>So many calls wait for him at most; the newest takes the place of the one before it.</summary>
        const int CallsMost = 2;
        /// <summary>"Paper planes": so many of a landing at most, how hard each.</summary>
        const int PlaneMost = 6;
        const double PlaneHits = 3;
        /// <summary>"Well done": how hard on that one's head; so long he waits at most until it has done what it does to its own (Frost's ice holds it up for a while first).
        /// `AfterMost`: so long for one the wall has thrown back.</summary>
        const double WellHits = 12, WellMost = 5.5, AfterMost = 2;
        /// <summary>"Little ones": half as wide, how hard, so long after his own.</summary>
        const double LittleWide = 80, LittleHits = 2.5, LittleAfter = 5 / 60.0;

        /// <summary>He is among the three (on the heroes' page always).</summary>
        readonly RoadUnit hare;
        /// <summary>The two little ones on their way.</summary>
        public readonly List<RoadLeap> Littles = new List<RoadLeap>();
        /// <summary>How often he has been woken, and how often he has come down for it.</summary>
        public int Woken { get; private set; }
        public int Chased { get; private set; }

        /// <summary>Somebody's blocks call him: whose, how many joined, when; whom they were about and where that was; onto whose head; after whose blow on their wall.</summary>
        internal sealed class Call
        {
            public int By, Size;
            public double At, X, Z;
            public List<int> Aimed;
            public RoadUnit On, After;
            public bool Well;
        }
        readonly List<Call> calls = new List<Call>();

        /// <summary>What a chase of his costs each it comes down on, after two or three joined.</summary>
        public static double Chases(int size, double might) => might * ChaseHits[Math.Max(2, Math.Min(size, 3)) - 1];

        /// <summary>As how big a block of his comes down: with "Wide awake" a single one as big as three, as long as his ears are up. (The law of rings counts the blocks.)</summary>
        static int Grows(RoadUnit h, int size) => size == 1 && h.Pick == 1 && h.Ears > 0 ? 3 : size;

        /// <summary>The stamp can come down on it. When he comes by himself he leaves alone whoever is busy with something of its own: turned round, going over, or at its
        /// end already.</summary>
        static bool Stampable(RoadUnit f, bool own) => !f.Down && !f.Aloft && f.Eaten == null && f.Rolls <= 0 && f.line == null && (own || !f.doomed && f.Topples <= 0 && f.Wrong <= 0 && f.Fooled <= 0 && f.foolLeft <= 0);

        // --- Where he comes down ---

        /// <summary>Never on the three themselves.</summary>
        (double x, double z) Clear((double x, double z) at, double wide, double turn)
        {
            if (Around) return Outside(at, wide, turn);
            double x = Math.Max(at.x, Line + wide * .8);
            return (Yard ? Math.Min(x, Line + YardStamp) : x, 0);
        }

        /// <summary>Where it strikes the most of `all` so many seconds from now, round one of `mids`; a middle one counts for two, a big one for three.</summary>
        (double x, double z) Crowded(List<RoadUnit> mids, List<RoadUnit> all, double wide, double seconds)
        {
            var best = (Line + 260, 0.0);
            double most = 0;
            foreach (var c in mids)
            {
                var at = Then(c, seconds);
                double sum = 0, mid = 0, midZ = 0;
                foreach (var f in all)
                {
                    var (x, z) = Then(f, seconds);
                    if ((Around ? Length(x - at.x, z - at.z) : Math.Abs(x - at.x)) - f.Wide > wide) continue;
                    double much = Much(f);
                    sum += much;
                    mid += much * x;
                    midZ += much * z;
                }
                if (sum <= most + 1e-9) continue;
                most = sum;
                best = Clear((mid / sum, midZ / sum), wide, c.Turn);
            }
            return best;
        }

        static double Much(RoadUnit f) => Heavy(f) ? 3 : f.Of.Small ? 1 : 2;

        /// <summary>So much stands under it there so many seconds from now, counted in the same way.</summary>
        double Worth(double px, double pz, List<RoadUnit> all, double wide, double seconds)
        {
            double sum = 0;
            foreach (var f in all)
            {
                var (x, z) = Then(f, seconds);
                if ((Around ? Length(x - px, z - pz) : Math.Abs(x - px)) - f.Wide <= wide) sum += Much(f);
            }
            return sum;
        }

        /// <summary>Where a block of his own comes down: on the one whose ring it breaks (`on`), else on the most of them.</summary>
        (double x, double z) Falls(RoadUnit h, int size, double wide, out RoadUnit on)
        {
            var f = Closing;
            on = f != null && !f.Down && !f.Struck && Breaks(f, size) && f.X - f.Wide - Line <= Sight ? f : null;
            if (on != null) return Clear(Then(on, LeapTime), wide, on.Turn);
            var all = Seen().FindAll(o => Stampable(o, true));
            return all.Count == 0 ? Clear(Ground(Line + 260, h.Turn), wide, h.Turn) : Crowded(all, all, wide, LeapTime);
        }

        /// <summary>On both sides of him; before the heroes, where there is no room on this side of him, both beyond him.</summary>
        (double x, double z) Aside(RoadLeap l, int nth)
        {
            double off = l.Wide + LittleWide * .7;
            if (Around)
            {
                double far = Math.Max(1, Length(l.X1 - Start, l.Z1));
                return Ground(Start + far, Math.Atan2(l.Z1, l.X1 - Start) + (nth == 0 ? -1 : 1) * off / far);
            }
            if (nth == 1) return (l.X1 + off, 0);
            return l.X1 - off >= Line + LittleWide * .8 ? (l.X1 - off, 0) : (l.X1 + off + LittleWide * 1.6, 0);
        }

        /// <summary>For the preview: everybody a block of his this big would strike now.</summary>
        List<RoadUnit> Stamped(RoadUnit h, int size)
        {
            if (size >= Round) return Seen().FindAll(f => Stampable(f, true));
            int big = Grows(h, size);
            var l = new RoadLeap { Size = size, As = big, Wide = h.Arm == 1 ? BellWide[big - 1] : StampWide[big - 1] };
            (l.X1, l.Z1) = Falls(h, size, l.Wide, out var on);
            var hit = h.Arm == 1 ? Rung(h, l, on) : Below(l, LeapTime, true);
            if (on != null && !hit.Contains(on)) hit.Add(on);
            if (h.Fork == 2 && size == 3)
                for (int i = 0; i < 2; i++)
                {
                    var s = new RoadLeap { Wide = LittleWide };
                    (s.X1, s.Z1) = Aside(l, i);
                    foreach (var f in Below(s, LeapTime + LittleAfter, false)) if (!hit.Contains(f)) hit.Add(f);
                }
            return hit;
        }

        /// <summary>Who stands under it so many seconds from now.</summary>
        List<RoadUnit> Below(RoadLeap l, double seconds, bool own) => Foes.FindAll(f =>
        {
            if (!Stampable(f, own)) return false;
            var (x, z) = seconds > 0 ? Then(f, seconds) : (f.Gx, f.Gz);
            return (Around ? Length(x - l.X1, z - l.Z1) : Math.Abs(x - l.X1)) - f.Wide <= l.Wide;
        });

        // --- His own block ---

        void Stamps(RoadUnit h, int size)
        {
            int big = Grows(h, size);
            // He is in the air already. If somebody else has called him, that waits until this is done, and he turns to it in the air; a block of his own comes down now, where he
            // was going, and from there he goes on.
            if (h.Leap?.call != null && !h.Leap.Landed) Later(h.Leap);
            else Hastens(h);
            h.Ears = Dozes;
            if (size >= Round) { Stampede(h); return; }
            bool bell = h.Arm == 1;
            var l = new RoadLeap { Size = size, As = big, Bell = bell, Wide = (bell ? BellWide : StampWide)[big - 1], power = h.Might * (bell ? BellHits : StampHits)[big - 1] };
            (l.X1, l.Z1) = Falls(h, size, l.Wide, out l.on);
            Goes(h, l, LeapTime, LeapHigh);
        }

        /// <summary>His round block: four of them one after the other, on the road from near to far, attacked from all sides once round the three. Everybody in sight is under
        /// one of them.</summary>
        void Stampede(RoadUnit h)
        {
            const int Many = 4;
            double wide = StampWide[Round - 1];
            var go = new (double x, double z, double turn)[Many];
            var all = Seen().FindAll(f => Stampable(f, true));
            if (Around)
            {
                // The side where a ring closes first, else where the most of them stand.
                double from = Toward(h, Round, -Math.PI / 4, Sight);
                for (int i = 0; i < Many; i++)
                {
                    double turn = Turned(from + i * Math.PI / 2);
                    var (x, z) = Ground(Start + Hold + wide, turn);
                    go[i] = (x, z, turn);
                }
            }
            else
            {
                double from = Line, to = Line + 900;
                for (int i = 0; i < all.Count; i++)
                {
                    double x = Lead(all[i], LeapTime + NextTime);
                    from = i == 0 ? x : Math.Min(from, x);
                    to = i == 0 ? x : Math.Max(to, x);
                }
                double first = Math.Max(Line + wide * .8, from + wide * .7), last = Math.Max(first + (Many - 1) * wide * .7, to - wide * .7);
                if (Yard) last = Math.Min(last, Math.Max(first, Line + YardStamp));
                for (int i = 0; i < Many; i++) go[i] = (first + (last - first) * i / (Many - 1), 0, 0);
            }
            Goes(h, new RoadLeap { Size = Round, As = Round, Wide = wide, power = h.Might * StampHits[Round - 1], all = go, X1 = go[0].x, Z1 = go[0].z }, LeapTime, LeapHigh);
        }

        /// <summary>Whom the so-manieth of his round block's four strikes: all up to there, attacked from all sides the quarter it comes down in; the last one whoever is left.</summary>
        List<RoadUnit> Trampled(RoadLeap l) => Seen().FindAll(f => Stampable(f, true) && !l.had.Contains(f.Id) &&
            (l.nth == l.all.Length - 1 || (Around ? OnSide(f, l.all[l.nth].turn, Math.PI / 4 + 1e-6) : f.X - f.Wide <= l.X1 + l.Wide)));

        // --- He is woken ---

        /// <summary>Another one's joined blocks have gone off. `aimed`: whom they were about (Aim).</summary>
        void Wakes(RoadUnit by, int size, List<int> aimed)
        {
            // (They have broken a ring in the right moment, and "Well done" has called him onto that one's head.)
            foreach (var o in calls) if (o.Well && o.By == by.Seat && o.At == Time) return;
            var c = new Call { By = by.Seat, Size = size, At = Time, Aimed = aimed };
            int n = 0;
            foreach (int id in aimed)
            {
                var f = Unit(id);
                if (f == null) continue;
                n++;
                c.X += f.Gx;
                c.Z += f.Gz;
            }
            if (n > 0) { c.X /= n; c.Z /= n; }
            else (c.X, c.Z) = Ground(Line + 100, by.Turn);
            Called(c);
        }

        void Called(Call c)
        {
            if (hare == null || hare.Down || Won || Lost) return;
            if (calls.Count >= CallsMost) calls.RemoveAt(calls.Count - 1);
            calls.Add(c);
            hare.Ears = Dozes;
            hare.Called = true;
            Woken++;
            Events.Add(new RoadEvent(RoadCue.Woken, hare.Id, hare.Gx, c.Size, by: c.By, z: hare.Gz));
        }

        /// <summary>"Well done": a blow was turned against its own, by whomever. He waits until that is over and comes down on the striker's head.</summary>
        void Cheers(RoadUnit f, int by)
        {
            if (hare == null || hare.Fork != 1 || hare.Down || Won || Lost) return;
            // If its blocks have called him already it is this call.
            var c = calls.Find(o => o.By == by && !o.Well && Time - o.At < 1);
            if (c != null) { c.On = f; c.Well = true; c.Size = 3; return; }
            Called(new Call { By = by, Size = 3, At = Time, Aimed = new List<int>(), X = f.Gx, Z = f.Gz, On = f, Well = true });
        }

        /// <summary>It is still at what the broken ring makes it do, or has not come down again.</summary>
        static bool Engaged(RoadUnit f) => f.Rolls > 0 || f.Wrong > 0 || f.Fooled > 0 || f.foolLeft > 0 || f.Topples > 0 || f.line != null || f.Air > 0;

        /// <summary>The blocks that called him have done what they do, so that he comes down on whoever is left: nothing of them is in the air any more, and he who cast them is
        /// half through.</summary>
        bool Settled(Call c)
        {
            var by = Heroes[c.By];
            if (by.Doing == RoadAct.Skill && by.T < by.Tail * .5) return false;
            foreach (var s in Shots) if (s.By == c.By && s.Size == c.Size && s.Look != RoadLook.Seed) return false;
            // Flames that are not lit yet, the fallen who still set off the next ones, a chain on its way back, one who is swung over, a wall that rolls along, what comes once more.
            if (by.Kind == Fire && pops.Count > 0 || Waiting.Exists(o => o.By == c.By && o.Wait > 0)) return false;
            return !Hooks.Exists(o => o.By == c.By) && !Lines.Exists(o => o.By == c.By) && !Rolling.Exists(o => o.By == c.By) && !again.Exists(o => o.seat == c.By);
        }

        /// <summary>He goes for this call now, if it is time and somebody is there.</summary>
        bool Answered(RoadUnit h, Call c)
        {
            double since = Time - c.At;
            if (since < WakeIn - 1e-9) return false;
            if (c.On != null)
            {
                if (c.On.Down || c.On.doomed || c.On.X - c.On.Wide - Line > Sight) c.On = null;
                else if (Engaged(c.On)) { if (since < WellMost) return false; c.On = null; }
            }
            if (c.On == null && since < WakeMost && !Settled(c)) return false;
            // A blow is about to fall on the wall those blocks have put up, and it will throw them all about: he waits for it, and until the striker is through with its own.
            if (c.On == null && Wall > 0 && c.By == wallSeat && Closing != null && !Closing.Down && Closing.Wind * (1 - Closing.Gather) <= Wall + 1e-9) { c.After = Closing; return false; }
            if (c.After != null && !c.After.Down && Engaged(c.After) && since < AfterMost) return false;
            var all = Seen().FindAll(f => Stampable(f, false));
            if (all.Count == 0) return false;
            var l = new RoadLeap { Size = c.Size, As = c.Size, By = c.By, Bell = h.Arm == 1, Wide = ChaseWide[c.Size - 1], power = h.Might * ChaseHits[c.Size - 1] };
            if (l.Bell) { l.As = c.Size - 1; l.Wide = BellWide[l.As - 1]; l.power = h.Might * BellHits[l.As - 1]; }
            if (c.On != null)
            {
                l.on = c.On;
                l.headPower = h.Might * WellHits;
                (l.X1, l.Z1) = Clear(Then(c.On, ChaseTime), l.Wide, c.On.Turn);
            }
            else
            {
                // Those they were about and who still stand, and whoever is about there: among them where the most are. If there is nobody, the nearest one and those with it.
                var near = all.FindAll(f => f.X - f.Wide - Line <= Eager);
                var some = all.FindAll(f => c.Aimed.Contains(f.Id));
                if (some.Count == 0 && near.Count == 0) return false;
                foreach (var f in near) if (Between(f, c.X, c.Z) <= About && !some.Contains(f)) some.Add(f);
                if (some.Count == 0)
                {
                    near.Sort((a, b) => Between(a, c.X, c.Z).CompareTo(Between(b, c.X, c.Z)));
                    var first = near[0];
                    some = near.FindAll(f => Between(f, first.Gx, first.Gz) <= About);
                }
                (l.X1, l.Z1) = Crowded(some, all, l.Wide, ChaseTime);
            }
            calls.Remove(c);
            l.call = c;
            Chased++;
            Events.Add(new RoadEvent(RoadCue.Act, h.Id, h.X + h.Wide, c.Size, Off, c.By));
            Goes(h, l, ChaseTime, LeapHigh);
            return true;
        }

        // --- In the air ---

        void Goes(RoadUnit h, RoadLeap l, double seconds, double peak)
        {
            var was = h.Leap;
            l.Id = ids++;
            // (Another one's blocks have woken him: that is nobody's press, and pulls at no thread.)
            l.press = l.call != null ? 0 : h.press;
            (l.X0, l.Z0) = (h.Gx, h.Gz);
            l.Y0 = was != null ? was.High : 0;
            l.Time = seconds;
            l.Peak = Math.Max(peak, l.Y0);
            if (Around && !l.Home && Length(l.X1 - l.X0, l.Z1 - l.Z0) > 1) h.Turn = Math.Atan2(l.Z1 - l.Z0, l.X1 - l.X0);
            h.Leap = l;
            Events.Add(new RoadEvent(RoadCue.Leaps, h.Id, l.X1, l.Home ? 0 : l.As, l.Time, l.By, l.Bell ? RoadLook.Bell : RoadLook.Stamp, z: l.Z1));
            // "Little ones": with three joined, his own or another one's.
            if (h.Fork != 2 || l.Size != 3 || l.Home) return;
            for (int i = 0; i < 2; i++)
            {
                var s = new RoadLeap
                {
                    Id = ids++, Size = 3, As = 1, By = l.By, Little = true, X0 = l.X0, Z0 = l.Z0, Y0 = l.Y0, Peak = Math.Max(l.Y0, LeapHigh * (.72 + .16 * i)), Time = seconds + LittleAfter + i / 60.0,
                    Wide = LittleWide, power = h.Might * LittleHits, had = l.had
                };
                (s.X1, s.Z1) = Aside(l, i);
                Littles.Add(s);
            }
        }

        void Homes(RoadUnit h)
        {
            var l = new RoadLeap { Home = true };
            (l.X1, l.Z1) = Place(h);
            Goes(h, l, HomeTime, HomeHigh);
        }

        /// <summary>His own place on the ground.</summary>
        (double x, double z) Place(RoadUnit h) => Around ? (Start + h.SpotX, h.SpotZ) : (h.X, 0);

        /// <summary>He is wanted elsewhere first: who has called him waits for him once more, before all others, and the little ones come along then.</summary>
        void Later(RoadLeap l)
        {
            calls.Insert(0, l.call);
            if (calls.Count > CallsMost) calls.RemoveAt(calls.Count - 1);
            Littles.RemoveAll(s => s.had == l.had);
            Chased--;
        }

        /// <summary>All that is still in the air comes down now.</summary>
        void Hastens(RoadUnit h)
        {
            while (h.Leap != null && !h.Leap.Home && !h.Leap.Landed)
            {
                h.Leap.Cut = h.Leap.T < h.Leap.Time - 1.5 / 60;
                Lands(h, h.Leap);
                if (!Onward(h)) break;
            }
            foreach (var s in Littles) if (!s.Landed) Lands(h, s);
        }

        /// <summary>The next of his round block's four. False: that was the last one.</summary>
        bool Onward(RoadUnit h)
        {
            var l = h.Leap;
            if (l.all == null || l.nth + 1 >= l.all.Length || Won || Lost) return false;
            int n = l.nth + 1;
            Goes(h, new RoadLeap { Size = l.Size, As = l.As, Wide = l.Wide, power = l.power, all = l.all, nth = n, had = l.had, X1 = l.all[n].x, Z1 = l.all[n].z }, NextTime, NextHigh);
            return true;
        }

        void StepHare(double dt)
        {
            var h = hare;
            if (h == null) return;
            StepBells(dt);
            if (h.Down)
            {
                calls.Clear();
                Littles.Clear();
                h.Ears = 0;
                h.Called = false;
                if (h.Leap == null) return;
                // He falls where he is and slides back to his place (StepHero).
                double x = h.Gx, z = h.Gz;
                h.Leap = null;
                if (Around) { h.Turn = Math.Atan2(z, x - Start); h.Out = Length(x - Start, z); }
                else h.Out = x - h.X;
                return;
            }
            bool over = Won || Lost;
            if (over) { calls.Clear(); Littles.Clear(); }
            var l = h.Leap;
            if (l != null)
            {
                l.T += dt;
                if (l.Home)
                {
                    (l.X1, l.Z1) = Place(h);
                    if (l.T >= l.Time - 1e-9) h.Leap = null;
                }
                else if (!l.Landed)
                {
                    if (over) Homes(h);
                    else
                    {
                        if (l.on != null && Stampable(l.on, true)) (l.X1, l.Z1) = Clear((l.on.Gx, l.on.Gz), l.Wide, l.on.Turn);
                        else Steers(l, dt);
                        if (l.T >= l.Time - 1e-9) Lands(h, l);
                    }
                }
            }
            for (int i = 0; i < Littles.Count; i++)
            {
                var s = Littles[i];
                s.T += dt;
                if (!s.Landed && s.T >= s.Time - 1e-9) Lands(h, s);
                else if (s.Landed && s.T >= s.Time + LittleStays) Littles.RemoveAt(i--);
            }
            l = h.Leap;
            if (over) { if (l != null && l.Landed) Homes(h); }
            else if (l == null || l.Home || l.Landed)
            {
                // The next of his round block's four; else whoever has called him; else home. (While the one on whose head he is to land is still busy, he answers another.)
                bool on = l != null && l.Landed && Onward(h) || calls.Count > 0 && Answered(h, calls[0]) || calls.Count > 1 && calls[0].On != null && Answered(h, calls[1]);
                if (!on && l != null && l.Landed && l.T >= l.Time + (calls.Count > 0 ? Waits_ : Stays_) - 1e-9) Homes(h);
            }
            h.Called = calls.Count > 0;
            h.Ears = h.Called || h.Leap != null ? Dozes : Math.Max(0, h.Ears - dt);
            h.Out = h.Leap == null ? 0 : Around ? Length(h.Gx - Start - h.SpotX, h.Gz - h.SpotZ) : h.Gx - h.X;
        }

        /// <summary>Whoever he was coming down on is gone, or most of them (the others strike too, and push them about): in the air he turns to where the most of those stand
        /// whom he still gets to, and the little ones go along.</summary>
        void Steers(RoadLeap l, double dt)
        {
            if (l.all != null) return;
            double left = Math.Max(0, l.Time - l.T);
            bool own = l.By < 0;
            var near = Seen().FindAll(f =>
            {
                if (!Stampable(f, own)) return false;
                var (x, z) = Then(f, left);
                return Length(x - l.X1, z - l.Z1) - f.Wide - l.Wide * .5 <= left * Veers;
            });
            if (near.Count == 0) return;
            var to = Crowded(near, near, l.Wide, left);
            double worth = Worth(to.x, to.z, near, l.Wide, left);
            // Once he has turned he goes there, and does not change his mind for one or two more.
            if (l.turns && Worth(l.goX, l.goZ, near, l.Wide, left) * Better >= worth) to = (l.goX, l.goZ);
            else if (!l.turns && Worth(l.X1, l.Z1, near, l.Wide, left) * Better >= worth) return;
            l.turns = true;
            (l.goX, l.goZ) = to;
            double x0 = l.X1, z0 = l.Z1, far = Length(to.x - x0, to.z - z0);
            if (far < 1e-6) return;
            double part = Math.Min(1, Veers * dt / far);
            (l.X1, l.Z1) = Past(x0 + (to.x - x0) * part, z0 + (to.z - z0) * part, l.Wide);
            foreach (var s in Littles) if (!s.Landed && s.had == l.had) (s.X1, s.Z1) = Past(s.X1 + l.X1 - x0, s.Z1 + l.Z1 - z0, s.Wide);
        }

        /// <summary>There, but never on the three.</summary>
        (double x, double z) Past(double x, double z, double wide) => Clear((x, z), wide, Around ? Math.Atan2(z, x - Start) : 0);

        /// <summary>So long a little one is still seen on its stamp.</summary>
        public const double LittleStays = .22;

        /// <summary>A block of his that will break this ring is on its way (RoadFight.Comes).</summary>
        bool Pounces(RoadUnit f)
        {
            var l = hare?.Leap;
            return l != null && !l.Home && l.By < 0 && Breaks(f, l.Size) && (l.all != null ? !l.had.Contains(f.Id) && !(l.Landed && l.nth == l.all.Length - 1) : !l.Landed && l.on == f);
        }

        // --- It comes down ---

        /// <summary>What comes down right now is a stamp: whoever it strikes is told so (RoadLook.Stamp) and lies there flat. With the bell in his hand his round block and his
        /// little ones are stamps all the same.</summary>
        bool stamps;

        void Lands(RoadUnit h, RoadLeap l)
        {
            l.T = Math.Max(l.T, l.Time);
            l.Landed = true;
            if (l.Bell) { Rings(h, l); return; }
            Events.Add(new RoadEvent(RoadCue.Stamped, h.Id, l.X1, l.As, l.Wide, l.By, l.Little ? RoadLook.Little : RoadLook.Stamp, z: l.Z1));
            var under = l.all != null ? Trampled(l) : Below(l, 0, l.By < 0 && !l.Little);
            if (l.on != null && Stampable(l.on, l.By < 0) && !under.Contains(l.on)) under.Add(l.on);
            var fallen = new List<RoadUnit>();
            stamps = true;
            foreach (var f in under)
            {
                if (f.Down || !l.had.Add(f.Id)) continue;
                Presses(h, l, f, l.on == f && l.headPower > 0 ? l.headPower : l.power);
                if (f.Down) fallen.Add(f);
            }
            stamps = false;
            Folds(h, l, fallen);
        }

        /// <summary>It comes down on this one.</summary>
        void Presses(RoadUnit h, RoadLeap l, RoadUnit f, double power)
        {
            if (l.By < 0 && !l.Little)
            {
                bool closes = Closes(f, l.Size);
                Hurt(f, power, h.Seat, l.Size, pulls: l.press);
                if (closes) Break(f, h.Seat, l.Size);
            }
            else Spares(f, power, h.Seat, l.Size);
            if (!f.Down) Flattens(f, l.As);
        }

        /// <summary>A blow nobody has pressed: it sets off nothing, and whoever draws back is left a little health. Its ring is for whoever waits for the right moment.</summary>
        void Spares(RoadUnit f, double power, int by, int size)
        {
            double feels = Part(f, by) * Tender(f, by, size);
            bool ends = f.Big && !f.Struck && power * feels >= f.Hp - 1e-6;
            Hurt(f, ends ? Math.Max(f.Hp - .5, f.Hp * .5) / feels : power, by, size, link: 1, shown: ends ? power * feels : 0);
        }

        /// <summary>Whoever is left lies there as flat as paper: he neither walks nor bites until he pops up again. The big ones are only squashed for a moment (that is drawing
        /// only). Whoever is in a heap, in ice or on a hook has something else to do.</summary>
        void Flattens(RoadUnit f, int size)
        {
            if (Heavy(f) || f.Stack > 1 || Busy(f) || f.hook != null || f.helps != null || f.Ice > 0 || f.Rolls > 0 || f.Topples > 0 || f.doomed) return;
            f.Flat = f.FlatOf = Math.Max(f.Flat, FlatTime[size - 1]);
            f.Air = f.Shove = 0;
            f.Doing = RoadAct.None;
            f.Cool = Math.Max(f.Cool, .3);
        }

        /// <summary>"Paper planes": whoever fell under two or three joined, his own or another one's, flies on into one who still stands, the nearest ones first, each into
        /// another one. Whom a plane fells makes none.</summary>
        void Folds(RoadUnit h, RoadLeap l, List<RoadUnit> fallen)
        {
            if (h.Pick != 2 || l.Size < 2 || l.Size >= Round || fallen.Count == 0) return;
            var into = Seen().FindAll(f => Stampable(f, false) && f != Closing);
            if (into.Count == 0) return;
            into.Sort((a, b) =>
            {
                // Whoever lies flat already comes last.
                int c = (a.Flat > 0).CompareTo(b.Flat > 0);
                if (c == 0) c = Between(a, l.X1, l.Z1).CompareTo(Between(b, l.X1, l.Z1));
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });
            int n = 0;
            foreach (var f in fallen)
            {
                if (!f.Of.Small || l.folded >= PlaneMost) continue;
                var to = into[n % into.Count];
                l.folded++;
                var s = Lob(h, RoadLook.Plane, 0, (to.Gx, to.Gz), .3 + .03 * n + Between(to, f.Gx, f.Gz) / 2600, 120 + 14 * (n % 4), h.Might * PlaneHits, 0);
                s.X0 = s.X = f.Gx;
                s.Z0 = s.Z = f.Gz;
                s.Y0 = s.Y = 20;
                s.aim = to;
                Events.Add(new RoadEvent(RoadCue.Folded, f.Id, f.Gx, n++, s.Id, h.Seat, z: f.Gz));
            }
        }

        /// <summary>The one a paper plane was meant for is gone: from where it is it turns to whoever stands nearest.</summary>
        void Flutters(RoadShot s)
        {
            RoadUnit near = null;
            foreach (var f in Seen()) if (Stampable(f, false) && f != Closing && (near == null || Between(f, s.X, s.Z) < Between(near, s.X, s.Z))) near = f;
            if (near == null) return;
            s.aim = near;
            (s.X0, s.Y0, s.Z0) = (s.X, s.Y, s.Z);
            s.T = 0;
            s.Time = .08 + Between(near, s.X, s.Z) / 1700;
            s.High = 24;
        }

        /// <summary>On whose head he comes down, for the picture: with the stamp a giant's, when that one stands in the middle of the place; with the bell the biggest one's, when nobody small is there
        /// to get under it. Everybody else is pressed flat, and nobody's head is where he lands (null).</summary>
        public RoadUnit HeadUnder(RoadLeap l)
        {
            if (l == null || l.Home || l.Little || l.Landed) return null;
            bool own = l.By < 0;
            var under = Below(l, 0, own);
            if (l.on != null && Stampable(l.on, own) && !under.Contains(l.on)) under.Add(l.on);
            if (l.Bell && !Sits(l) && Caught(under, l, l.on, 0).Count > 0) return null;
            RoadUnit head = null;
            foreach (var f in under)
                if (l.Bell ? Heavy(f) : f.Of.Boss && Between(f, l.X1, l.Z1) <= l.Wide * .5 + 40)
                    if (head == null || f == l.on || head != l.on && f.MaxHp > head.MaxHp) head = f;
            return head;
        }

        /// <summary>On the heroes' page another one stands there.</summary>
        void ClearHare()
        {
            calls.Clear();
            Littles.Clear();
            ClearBells();
            foreach (var f in Foes) f.Flat = f.Hooded = 0;
            if (hare == null) return;
            hare.Leap = null;
            hare.Ears = 0;
        }
    }
}
