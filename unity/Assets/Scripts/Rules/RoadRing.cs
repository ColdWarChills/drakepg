using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    public sealed partial class RoadStop
    {
        /// <summary>Attacked from all sides (RoadRing.cs): the three stand still in the middle of a round deck.</summary>
        public bool Around;
    }

    /// <summary>Which part of the round deck a block strikes: nothing of its own there, all around the three, a part of the ring, a lane out to one side, one right through the middle.</summary>
    public enum RoadSwath { None, All, Arc, Lane, Through }

    public sealed partial class RoadUnit
    {
        /// <summary>Where the three are attacked from all sides (RoadStop.Around), in radians, 0 to the right, a quarter turn on towards us. A monster: the side it
        /// comes from; X is then Start and how far off it is. A hero: the way he faces and strikes. On the road it is 0.</summary>
        public double Turn;
        /// <summary>There: a hero's own place beside the middle, px along and px towards us.</summary>
        public double SpotX, SpotZ;
        internal bool ring;
        /// <summary>It stands there, not on the road.</summary>
        public bool InRing => ring;
        /// <summary>Out there Ram runs along the middle of his way, however far beside it his own place is.</summary>
        double Home => Math.Max(0, 1 - Math.Abs(Out) / 160);
        /// <summary>Where it stands on the ground: px along as the road goes, and px towards us from the line of the road (on the road 0: the lanes are drawing
        /// only).</summary>
        public double Gx => Leap != null ? Leap.X : !ring ? X + Out : Foe ? RoadFight.Start + Math.Cos(Turn) * (X - RoadFight.Start) : RoadFight.Start + SpotX * Home + Math.Cos(Turn) * Out;
        public double Gz => Leap != null ? Leap.Z : !ring ? 0 : Foe ? Math.Sin(Turn) * (X - RoadFight.Start) : SpotZ * Home + Math.Sin(Turn) * Out;
    }

    /// <summary>
    /// Attacked from all sides (2026-12-25, the designer's "additional stage where we stand in the center and we're attacked from all sides, like vampire
    /// survivor, we just stationary. some masks will be more specialized for radial some for moving forward"). The three stand still in the middle of a round
    /// deck in the fen. A monster's X is how far off it is, its Turn the side it comes from: so all that is counted by distance on the road goes round the
    /// three here by itself. What makes the masks differ is the way their skills go:
    ///  - Out to one side: Ram's run and his hook, Ranger's arrows and his bolt, Fire's ball. That is the side of the ring this block breaks, else the one
    ///    where the most of them stand.
    ///  - All around: Stone's wall, Frost's ice, Thorn's roots, the lantern's flames, the rain of arrows, the mosquito, and every round block (Ram's herd: right through the
    ///    middle, from one side to the other).
    /// The small ones swim up from anywhere and climb over the edge, the others come along the four walks. The numbers of the skills are the road's.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>The three stand still in the middle, and they come from all sides.</summary>
        public bool Around => Stop.Around;

        /// <summary>What the blocks of a hero with this weapon and this talent of the third level do: strike all around (true) or out to one side, forward on the
        /// road. The one place that says it: whoever has to choose who goes reads it here. (Every round block strikes all around, but Ranger's: his great arrow finds the strongest
        /// one, wherever that stands.)</summary>
        public static bool AllAround(int kind, int arm, int pick) => kind == Stone || kind == Thorn || kind == Frost && arm == 0 || kind == Fire && arm == 1 || kind == Bow && arm == 0 && pick == 2 || kind == Mosquito || kind == Llama && arm == 0;

        /// <summary>px from the middle: as far as the three take up (blows and skills are counted from there on), the edge of the deck.</summary>
        public const double Hold = 130, Rim = 560;
        /// <summary>So far from the three a skill reaches there; from so far off they come; farther off than this they swim faster; from here on a charging one
        /// draws back.</summary>
        const double RingSight = 720, RingEdge = 1150, RingYonder = 500, RingCharges = 720;
        /// <summary>So many times as fast as on the road: there is less time to see where they come from.</summary>
        const double RingFeet = .85;
        /// <summary>px between two who stand one behind the other, small ones and big ones; the part of their width two side by side take up; px a second they
        /// give way to each other; behind the three they stop so much earlier, or nobody would see them there.</summary>
        const double RingRank = 44, RingBig = 90, RingBeside = .62, RingRoom = 170, RingBack = 64;
        /// <summary>Half as wide as what goes out to one side strikes there, px: Ram's run by the size of his block, his hook, the bolt. Arrows: so far to
        /// both sides, radians.</summary>
        static readonly double[] RamLane = { 70, 95, 130, 150 }, HookLane = { 120, 150, 190 };
        const double BoltLane = 26, ArrowArc = .8;
        /// <summary>What the block he has just pressed strikes there: how, how far from the middle of the three, px, and half as wide as what, px (an arc: radians); the way is his
        /// Turn. `off`: what its event says (RoadCue.Act). Only the drawing asks (RoadFxRound.cs); what is thrown strikes where it comes down (Covers).</summary>
        public (RoadSwath how, double far, double wide) Swath(RoadUnit h, int size, double off)
        {
            int n = Math.Min(size, Round) - 1;
            bool own = size >= Round;
            double all = Hold + Sight;
            switch (h.Kind)
            {
                case Stone: return h.Arm == 1 && !own ? (RoadSwath.None, 0, 0) : (RoadSwath.All, Hold + (h.Arm == 2 && !own ? TossFar : ShoveFar)[n], 0);
                case Thorn: case Frost: return Other(h, size) ? (RoadSwath.None, 0, 0) : (RoadSwath.All, Hold + Math.Min(Sight, off + Far(h.Kind, size)), 0);
                case Ram: return own ? (RoadSwath.Through, all, RamLane[n]) : Other(h, size) ? (RoadSwath.Lane, Hold + Math.Min(Sight, Math.Max(HookFar[n], off + HookOn)), HookLane[n])
                    : (RoadSwath.Lane, Hold + h.outHits - Own(h), RamLane[n]);
                case Fire: return own ? (RoadSwath.All, all, 0) : (RoadSwath.None, 0, 0);
                // (Where he comes down is seen there: RoadLeap.Wide round it.)
                case Hare: return own ? (RoadSwath.All, all, 0) : (RoadSwath.None, 0, 0);
                // (Whom he stings his own line shows. The swarm goes through them all.)
                case Mosquito: return own ? (RoadSwath.All, all, 0) : (RoadSwath.None, 0, 0);
                // (Who gets a hat is seen on their heads.)
                case Llama: return own ? (RoadSwath.All, all, 0) : (RoadSwath.None, 0, 0);
                // (The dartboard shows itself where his arrows go.)
                case Bow: return own || h.Arm == 0 && Shots.Exists(s => s.By == h.Seat && s.Size == size && s.board != null) ? (RoadSwath.None, 0, 0) : h.Arm == 1 ? (RoadSwath.Lane, BoltEnds(h), BoltLane) : h.Pick == 2 ? (RoadSwath.All, RainEnds(h), 0) : (RoadSwath.Arc, all, ArrowArc);
                default: return (RoadSwath.None, 0, 0);
            }
        }

        /// <summary>So far round the place where it comes down a thrown thing burns them all, px: Fire's ball. 0: only the one it hits. (Whom the hyena's face or his box calls lights up himself.)</summary>
        public static double Covers(RoadLook look, int size) => look == RoadLook.FireBall && size >= 1 && size < Round ? BallWide[size - 1] : 0;

        /// <summary>Ranger's rain goes to the nearest ones first: as far off as the last who gets an arrow. (The first may be for the one whose ring closes.)</summary>
        double RainEnds(RoadUnit h)
        {
            double far = 0;
            foreach (var s in Shots) if (s.By == h.Seat && s.Look == RoadLook.RainArrow && s.aim != null && s.aim != Closing) far = Math.Max(far, s.aim.X - Start + s.aim.Wide);
            return far;
        }

        /// <summary>His bolt gets as far as the last one it goes through.</summary>
        double BoltEnds(RoadUnit h)
        {
            var s = Shots.FindLast(o => o.By == h.Seat && o.Look == RoadLook.Bolt);
            if (s == null || s.left < 1) return 0;
            var line = Foes.FindAll(f => !f.Down && !f.doomed && f.Rolls <= 0 && !s.hit.Contains(f.Id) && Along(f, s.Turn, BoltLane));
            if (line.Count < s.left) return Hold + Sight;
            line.Sort((a, b) => a.X.CompareTo(b.X));
            return line[s.left - 1].X - Start + line[s.left - 1].Wide;
        }

        /// <summary>So far before the three his wall throws them back, px.</summary>
        public static double Shoves(int size) => ShoveFar[Math.Min(size, Round) - 1];

        /// <summary>From how many sides at once the small ones of a wave come, wave after wave.</summary>
        static readonly int[] Sides = { 2, 4, 3 };
        /// <summary>Where the three stand.</summary>
        static readonly (double x, double z)[] Spots = { (88, 26), (-88, 26), (0, -62) };
        /// <summary>Where Thorn's flowers grow there; the sunflower.</summary>
        static readonly (double x, double z)[] SmallRound = { (176, 74), (-176, 74), (0, 128), (-140, -88), (140, -88), (0, -166) }, SunRound = { (0, -150), (-196, -10), (196, -10) };

        /// <summary>How far from the three somebody is still seen, aimed at and struck.</summary>
        double Sight => Around ? RingSight : View;

        // Where the small ones of the last wave came from first.
        double whence;

        static double Length(double x, double z) => Math.Sqrt(x * x + z * z);

        /// <summary>The same angle, from half a turn back to half a turn on.</summary>
        public static double Turned(double a)
        {
            a %= 2 * Math.PI;
            return a > Math.PI ? a - 2 * Math.PI : a <= -Math.PI ? a + 2 * Math.PI : a;
        }

        /// <summary>The place on the ground so far along the road; attacked from all sides: so far off on that side.</summary>
        (double x, double z) Ground(double x, double turn) => Around ? (Start + Math.Cos(turn) * (x - Start), Math.Sin(turn) * (x - Start)) : (x, 0);

        /// <summary>px from one of them to the other; from one to a place on the ground.</summary>
        double Between(RoadUnit a, RoadUnit b) => Around ? Length(a.Gx - b.Gx, a.Gz - b.Gz) : Math.Abs(a.X - b.X);
        double Between(RoadUnit a, double x, double z) => Around ? Length(a.Gx - x, a.Gz - z) : Math.Abs(a.X - x);

        /// <summary>Where it will be then (Lead), on the ground.</summary>
        (double x, double z) Then(RoadUnit f, double seconds)
        {
            if (f.Hoop) { var (x, turn) = HoopAt(f, f.hoopFar, f.hoopTurn, f.hoopWay, f.Hooped + seconds); return Ground(x, turn); }
            return !Around ? (Lead(f, seconds), 0) : f.line != null ? (f.line.At(f.line.T + seconds), f.line.AtZ(f.line.T + seconds)) : Ground(Lead(f, seconds), f.Turn);
        }

        /// <summary>There it is now: its side and how far off.</summary>
        static void Place(RoadUnit f, double x, double z)
        {
            f.X = Start + Math.Max(1, Length(x - Start, z));
            f.Turn = Math.Atan2(z, x - Start);
        }

        /// <summary>A ball so wide is thrown at one side: its middle never lies over the three, or it would burn all around them.</summary>
        (double x, double z) Outside((double x, double z) at, double wide, double turn)
        {
            if (!Around) return at;
            double off = Length(at.x - Start, at.z), least = Hold + wide * .8;
            return Ground(Start + Math.Max(least, off), off < 40 ? turn : Math.Atan2(at.z, at.x - Start));
        }

        /// <summary>He turns to that place.</summary>
        void Face(RoadUnit h, double x, double z) { if (Around) h.Turn = Math.Atan2(z - h.SpotZ, x - Start - h.SpotX); }

        /// <summary>What goes out that way, half as wide as this, strikes it. On the road everything goes one way.</summary>
        bool Along(RoadUnit f, double turn, double wide)
        {
            if (!Around) return true;
            double d = Turned(f.Turn - turn);
            return Math.Abs(d) < Math.PI / 2 && Math.Abs(Math.Sin(d)) * (f.X - Start) <= wide + f.Wide * .6;
        }
        /// <summary>It stands on that side: as far round as Ranger's arrows go.</summary>
        static bool OnSide(RoadUnit f, double turn, double arc) => Math.Abs(Turned(f.Turn - turn)) <= arc;

        /// <summary>The way a block goes that strikes one side: to the one whose ring it breaks, else to where it strikes the most of them within `reach`.
        /// `wide`: as in Along; under 0: an arc, as in OnSide.</summary>
        double Toward(RoadUnit h, int size, double wide, double reach, bool breaks = true)
        {
            if (!Around) return 0;
            if (breaks && Closing != null && !Closing.Down && !Closing.Struck && Breaks(Closing, size) && Closing.X - Closing.Wide - Line <= reach) return Closing.Turn;
            var all = Within(reach);
            // (What goes straight out strikes nobody who rolls past; arrows follow him.)
            if (wide > 0) all.RemoveAll(f => f.Rolls > 0);
            // Nobody so near: to the first one who comes.
            if (all.Count == 0) return Nearest(Line, Sight)?.Turn ?? h.Turn;
            double Most(double turn, out double mid)
            {
                double sum = 0;
                mid = 0;
                foreach (var f in all)
                {
                    if (f.doomed || !(wide < 0 ? OnSide(f, turn, -wide) : Along(f, turn, wide))) continue;
                    // The big ones first, and the nearer the better.
                    double much = (f.Of.HeavyEvery > 0 ? 5 : f.Of.Small ? 1 : 2) * (1.2 - .4 * (f.X - Line) / RingSight);
                    sum += much;
                    mid += much * Turned(f.Turn - turn);
                }
                mid = sum > 0 ? turn + mid / sum : turn;
                return sum;
            }
            double best = h.Turn, most = 0;
            foreach (var c in all)
            {
                double sum = Most(c.Turn, out double mid), also = Most(mid, out _);
                if (Math.Max(sum, also) <= most + 1e-9) continue;
                most = Math.Max(sum, also);
                best = also >= sum ? mid : c.Turn;
            }
            return Turned(best);
        }

        /// <summary>Whom a hero's own blow goes to: on the road the nearest one, at most `reach` px ahead; there, of those as near to the three, the one nearest to
        /// himself. So each of them keeps his own side.</summary>
        RoadUnit Own(RoadUnit h, double reach)
        {
            if (!Around) return Nearest(Line, reach);
            RoadUnit best = null;
            double near = double.MaxValue;
            foreach (var f in Foes)
            {
                if (f.Down || f.Rolls > 0 || f.X - f.Wide - Line > reach + Hidden(f.Turn)) continue;
                double far = Length(f.Gx - Start - h.SpotX, f.Gz - h.SpotZ) - f.Wide;
                if (far >= near) continue;
                best = f;
                near = far;
            }
            return best;
        }

        /// <summary>Whom he bites: the one of the three nearest to him.</summary>
        RoadUnit Nearby(RoadUnit f)
        {
            RoadUnit best = null;
            double near = double.MaxValue;
            foreach (var h in Heroes)
            {
                if (h.Down) continue;
                double far = Length(f.Gx - Start - h.SpotX, f.Gz - h.SpotZ);
                if (far >= near) continue;
                best = h;
                near = far;
            }
            return best;
        }

        // --- They come ---

        /// <summary>A wave from all sides: the small ones in as many packs as this wave has sides, the others along the walks, each along the next one.</summary>
        void Surround((int kind, int many)[] who)
        {
            // Never from where the last ones came: the golden share of a turn further on.
            whence = Turned(whence + 2.4);
            int sides = Sides[Math.Max(0, Waves - 1) % Sides.Length], n = 0, walk = random.Next(4);
            foreach (var (kind, many) in who)
            {
                bool big = RoadKits.Foes[kind].HeavyEvery > 0, swims = RoadKits.Foes[kind].Small;
                for (int i = 0; i < many; i++)
                {
                    var f = Fresh(kind);
                    if (swims)
                    {
                        // Four side by side, row after row.
                        int row = n / sides / 4, col = n / sides % 4;
                        f.Turn = Turned(whence + n++ % sides * 2 * Math.PI / sides + (col - 1.5 + (random.NextDouble() - .5) * .5) * .13);
                        f.X = Start + RingEdge + f.Wide + row * 110 + 50 * random.NextDouble();
                    }
                    else
                    {
                        // The big ones come behind the small ones: those are there already when the first ring closes. And never along the walk in front: there
                        // the ring would close behind the row of blocks.
                        if (big && walk % 4 == 1) walk++;
                        f.Turn = Turned(walk++ % 4 * Math.PI / 2 + (random.NextDouble() - .5) * .1);
                        f.X = Start + RingEdge + f.Wide + (big ? 260 + 330 * i : i / 4 * 120);
                    }
                    f.Cool = .1 + .3 * random.NextDouble();
                    f.Fast = (big ? 1 : RingFeet * (.98 + .04 * random.NextDouble())) * (Stop.Fast ? FastFoes : 1);
                    Foes.Add(f);
                }
            }
            Events.Add(new RoadEvent(RoadCue.Wake, size: Waves));
        }

        double Hidden(double turn) => Around ? RingBack * Math.Max(0, -Math.Sin(turn)) : 0;

        /// <summary>How near it gets now, px before the edge of the three: right up to them, or behind those who stand in its way. Side by side they give way to each
        /// other, and whoever stands behind another slips past him: so they close in from all sides. `before`: how many of its kind stand nearer; as many as may
        /// bite if somebody stands in its way.</summary>
        double Nears(RoadUnit f, bool big, double dt, out int before)
        {
            double least = f.Of.Reach + Hidden(f.Turn), stop = least, edge = f.X - f.Wide, push = 0;
            before = 0;
            foreach (var o in Foes)
            {
                if (o == f || o.Down || o.Air > 0 || o.Rolls > 0 || o.line != null || big != o.Of.HeavyEvery > 0) continue;
                double at = o.X - o.Wide, deep = Math.Abs(o.X - f.X), need = (f.Wide + o.Wide) * RingBeside;
                bool nearer = at < edge || at == edge && o.Id < f.Id;
                if (nearer) before++;
                if (deep > 260) continue;
                double beside = Turned(f.Turn - o.Turn) * (Math.Min(f.X, o.X) - Start), off = Math.Abs(beside) / need;
                if (off >= 1) continue;
                if (nearer) stop = Math.Max(stop, at - Line + (big ? RingBig : RingRank) * Math.Sqrt(1 - off * off));
                if (deep < need) push += (beside > 0 || beside == 0 && o.Id < f.Id ? 1 : -1) * (1 - off);
            }
            if (push != 0)
            {
                double go = Math.Max(-1, Math.Min(1, push)) * RingRoom * dt;
                f.Turn = Turned(f.Turn + go / Math.Max(60, f.X - Start));
                f.Walked += Math.Abs(go) * .6;
            }
            if (stop > least + 14) before = Math.Max(before, Biters);
            return stop;
        }

        /// <summary>He is called to another side while he is still out on one: he goes on from where he is, as near to it as his new way passes (the opposite
        /// side: from the very same spot, through the middle). True: it is another way than the one he was on.</summary>
        static bool Swings(RoadUnit h, double turn)
        {
            double by = Turned(turn - h.Turn);
            h.Out *= Math.Cos(by);
            h.Turn = turn;
            return Math.Abs(by) > .3;
        }

        // --- Ram's herd: out to the right through all of them, and in again from the left ---

        /// <summary>On his way in: whom he has not struck yet, from so far off on.</summary>
        void Trample(RoadUnit h, double off)
        {
            foreach (var f in Foes)
            {
                if (f.Down || f.Rolls > 0 || f.X + f.Wide < Start + off || f.X - f.Wide > Line + RingSight || !Along(f, Math.PI, RamLane[Round - 1]) || !h.rammed.Add(f.Id)) continue;
                Horns(h, f);
            }
        }

        /// <summary>Ram is under way to it.</summary>
        bool Meets(RoadUnit h, RoadUnit f)
        {
            if (h.rammed.Contains(f.Id)) return false;
            if (Around && h.Size == Round && Along(f, Math.PI, RamLane[Round - 1])) return true;
            return h.T < h.Tail * .5 && f.X - f.Wide <= h.X + h.Wide + h.outHits && Along(f, h.Turn, RamLane[h.Size - 1]);
        }

        // --- What lies and stands round the three ---

        /// <summary>So many flames wait on the ways of the nearest ones, each on another one's; with more flames than monsters the others all around.</summary>
        void KindleRound(RoadUnit h, int size, int many)
        {
            var all = Within(RingSight);
            all.RemoveAll(f => f.Rolls > 0 || f.doomed);
            for (int n = 0, i = 0; n < many && i < 400; i++)
            {
                double turn = i < all.Count ? all[i].Turn : whence + 2.4 * i, x = 0, z = 0;
                bool free = false;
                // The nearest circle to the three first, where none waits yet.
                for (int ring = 0; ring < 5 && !free; ring++)
                {
                    // (Behind the three they stop farther out: the flames wait there too, or none of them would ever step into one.)
                    (x, z) = Ground(Line + FlameFrom + RingBack * Math.Max(0, -Math.Sin(turn)) + 52 * ring, turn);
                    free = !Waiting.Exists(w => Length(w.X - x, w.Z - z) < 46);
                }
                if (!free) continue;
                Waiting.Add(new RoadFlame { Id = ids++, By = h.Seat, Size = size, X = x, Z = z, Left = FlameTime, Wait = FlameFly + .012 * n, Power = h.Might * FlameHits });
                n++;
            }
        }

        /// <summary>Where the next flower grows: the first place where none stands; with all of them taken a little farther out.</summary>
        (double x, double z) Plot(bool big)
        {
            var spots = big ? SunRound : SmallRound;
            for (int n = 0; n < 60; n++)
            {
                double more = 1 + n / spots.Length * .28;
                var (x, z) = (Start + spots[n % spots.Length].x * more, spots[n % spots.Length].z * more);
                if (!Flowers.Exists(o => Length(o.X - x, o.Z - z) < 34)) return (x, z);
            }
            return (Start + spots[0].x, spots[0].z);
        }
    }
}
