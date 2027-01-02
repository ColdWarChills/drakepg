using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>The hyena's dartboard: on the one who was beaten up with it, and where that one fell.</summary>
    public sealed class RoadTarget
    {
        public int Id, By, Size;
        /// <summary>Who wears it (0: it stands on the road).</summary>
        public int On;
        /// <summary>Where it is on the ground (RoadUnit.Gx, Gz); seconds since it began, seconds it lasts.</summary>
        public double X, Z, T, Time;
        /// <summary>So many of Ranger's arrows have struck it.</summary>
        public int Struck;
        internal RoadUnit on;
        /// <summary>The brawl it began with.</summary>
        internal RoadBrawl of;
        /// <summary>A block of Ranger's has gone for it: no other will. So many arrows of that one are on their way.</summary>
        internal bool used;
        internal int flying;
    }

    /// <summary>
    /// The hyena's dartboard, found in a fight (RoadFinds.cs) and made to be used with Ranger: it is his face, and the others beat up whoever wears it. But it stays there when they have done, and
    /// every arrow of Ranger's flies to it and bursts among whoever stands round it. One block of Ranger's uses it up. Without Ranger it comes off with the brawl, as his face does. The one
    /// arrow that is to break a ring still does that, and his great arrow goes through everybody as always.
    /// </summary>
    public sealed partial class RoadFight
    {
        public readonly List<RoadTarget> Boards = new List<RoadTarget>();
        /// <summary>So long it stays after the brawl, seconds.</summary>
        const double BoardStays = 5;
        /// <summary>So far round it an arrow bursts, px; what one does to everybody there, times what he strikes with: of his block, of his rain, of those he shoots by himself, of his crossbow with one to three joined.</summary>
        const double DartWide = 130, DartHits = 5, RainDart = 2.5, OwnDart = 1;
        static readonly double[] BoltDart = { 5, 12, 24 };

        /// <summary>The face has stuck to this one: it is the board.</summary>
        void Hangs(RoadUnit w, RoadBrawl b)
        {
            bool stays = Heroes.Exists(h => h.Kind == Bow && (!h.Down || Yard));
            // (It is slapped over the one that hangs there already. If arrows are on their way to that, it goes with the last of them.)
            Boards.RemoveAll(t => t.on == w && t.flying == 0);
            Boards.Add(new RoadTarget { Id = ids++, By = b.By, Size = b.Size, On = w.Id, on = w, of = b, X = w.Gx, Z = w.Gz, Time = b.Time + (stays ? BoardStays : 0) });
        }

        /// <summary>His face leaps on from this brawl to another one (his second talent): the board goes with it.</summary>
        void LeapsOff(RoadBrawl b) { foreach (var t in Boards) if (t.of == b && t.flying == 0) t.Time = t.T; }

        void StepBoards(double dt)
        {
            for (int i = 0; i < Boards.Count; i++)
            {
                var t = Boards[i];
                t.T += dt;
                if (t.on != null)
                {
                    // Where its wearer falls it stands on the road.
                    if (t.on.Down || t.on.Eaten != null || t.on.Aloft) { t.on = null; t.On = 0; }
                    else (t.X, t.Z) = (t.on.Gx, t.on.Gz);
                }
                if (t.flying > 0 || t.T < t.Time && !t.used) continue;
                Boards.RemoveAt(i--);
                Events.Add(new RoadEvent(RoadCue.Unpinned, t.Id, t.X, t.Size, t.used ? 1 : 0, t.By, z: t.Z));
            }
        }

        /// <summary>It is worth an arrow: somebody stands there.</summary>
        bool Draws(RoadTarget t) => !t.used && t.T > 0 && t.T < t.Time && Foes.Exists(f => ByBoard(f, t));
        bool ByBoard(RoadUnit f, RoadTarget t) => !f.Down && !f.Aloft && Between(f, t.X, t.Z) - f.Wide <= DartWide;
        /// <summary>And it still will in so many seconds, when the arrow is there: whoever walks or is thrown out of the circle by then, or is pushed out of it by the others, is not promised to anybody.</summary>
        bool StaysBy(RoadUnit f, RoadTarget t, double seconds)
        {
            if (!ByBoard(f, t)) return false;
            if (f == t.on) return true;
            var (x, z) = Then(f, seconds);
            return (Around ? Length(x - t.X, z - t.Z) : Math.Abs(x - t.X)) - f.Wide <= DartWide - 20;
        }

        /// <summary>The boards a block of his goes for now, the one most stand round first.</summary>
        List<RoadTarget> Worthy()
        {
            var r = Boards.Count == 0 ? none : Boards.FindAll(Draws);
            if (r.Count > 1)
            {
                int Round_(RoadTarget t) => Foes.FindAll(f => ByBoard(f, t)).Count;
                r.Sort((a, b) => Round_(a) != Round_(b) ? Round_(b) - Round_(a) : a.Id - b.Id);
            }
            return r;
        }
        static readonly List<RoadTarget> none = new List<RoadTarget>();

        /// <summary>The first arrow of this block is for the ring that closes, not for a board.</summary>
        bool ForRing(int size) => Closing != null && !Closing.Down && Breaks(Closing, size);

        /// <summary>Ranger's block while a board hangs: all his arrows go there, in turn if there are more of them. False: there is none, or the one arrow he has is for the ring.</summary>
        bool Volley(RoadUnit h, int size)
        {
            var boards = Worthy();
            bool rain = h.Pick == 2;
            int many = (rain ? RainArrows : Arrows)[size - 1], ring = ForRing(size) ? 1 : 0;
            if (boards.Count == 0 || many <= ring) return false;
            Face(h, boards[0].X, boards[0].Z);
            for (int i = 0; i < many; i++)
            {
                var t = i < ring ? null : boards[(i - ring) % boards.Count];
                var at = t != null ? (t.X, t.Z) : (Closing.Gx, Closing.Gz);
                double power = h.Might * (t == null ? ArrowHits : rain ? RainDart : DartHits);
                var s = rain ? Lob(h, RoadLook.RainArrow, size, at, ByRain(h, at), 150 + 14 * (i % 4), power, 0) : Lob(h, RoadLook.LongArrow, size, at, ByBow(h, at), i % 3 * 16 - (many > 1 ? 12 : 0), power, 0);
                s.Wait = i * (rain ? .022 : .055);
                if (t != null) { s.board = t; t.used = true; t.flying++; continue; }
                s.aim = Closing;
                Closing.meant += power * Part(Closing, h.Seat);
            }
            return true;
        }

        /// <summary>An arrow has struck the board: it bursts there. (`power`: what it does to each.)</summary>
        void Darted(RoadShot s, RoadTarget t, double power)
        {
            if (s.Size > 0) t.flying--;
            t.Struck++;
            Events.Add(new RoadEvent(RoadCue.Pinned, t.Id, t.X, s.Size, DartWide, s.By, s.Look, z: t.Z));
            foreach (var f in Foes.FindAll(f => ByBoard(f, t))) Hurt(f, power, s.By, s.Size, pulls: s.press);
        }

        /// <summary>Whoever stands round the boards this block goes for, and the one whose ring it breaks: null, it goes for none.</summary>
        List<RoadUnit> Volleyed(RoadUnit h, int size)
        {
            var boards = Worthy();
            int many = (h.Pick == 2 ? RainArrows : Arrows)[size - 1], ring = ForRing(size) ? 1 : 0;
            if (boards.Count == 0 || many <= ring) return null;
            var hit = new List<RoadUnit>();
            if (ring > 0) hit.Add(Closing);
            for (int i = 0; i < boards.Count && i < many - ring; i++)
            {
                var t = boards[i];
                double takes = h.Pick == 2 ? ByRain(h, (t.X, t.Z)) : ByBow(h, (t.X, t.Z));
                foreach (var f in Foes) if (StaysBy(f, t, takes) && !hit.Contains(f)) hit.Add(f);
            }
            return hit;
        }

        /// <summary>Which way his crossbow is fired when they come from all sides: at the ring it breaks, else at a board, else to where most of them stand.</summary>
        double BoltTurn(RoadUnit h, int size)
        {
            if (!ForRing(size) && Worthy() is var boards && boards.Count > 0) return Math.Atan2(boards[0].Z, boards[0].X - Start);
            return Toward(h, size, BoltLane, Sight);
        }

        /// <summary>The boards a bolt sent out that way passes.</summary>
        List<RoadTarget> OnWay(double turn)
        {
            var r = Worthy();
            return !Around || r.Count == 0 ? r : r.FindAll(t => Math.Cos(Math.Atan2(t.Z, t.X - Start) - turn) > 0 && Math.Abs(Math.Sin(Math.Atan2(t.Z, t.X - Start) - turn)) * Length(t.X - Start, t.Z) <= BoltLane + 20);
        }

        /// <summary>A bolt comes past the boards on its way: it bursts at each. True: one still lies ahead of it.</summary>
        bool Boarded(RoadShot s)
        {
            if (s.boards == null) return false;
            double at = Around ? Start + (Line + Sight - Start) * Math.Min(1, s.T / s.Time) : s.X;
            for (int i = 0; i < s.boards.Count; i++)
            {
                var t = s.boards[i];
                if (FarOff(t) > at && s.T < s.Time) continue;
                s.boards.RemoveAt(i--);
                Darted(s, t, Heroes[s.By].Might * BoltDart[s.Size - 1]);
            }
            return s.boards.Count > 0;
        }

        /// <summary>One of the arrows he shoots by himself goes there too. It uses nothing up.</summary>
        void Aside(RoadUnit h, RoadTarget t)
        {
            Face(h, t.X, t.Z);
            double far = Math.Abs(t.X - h.X);
            Lob(h, RoadLook.Arrow, 0, (t.X, t.Z), .14 + far / 1900, 20 + far * .06, h.Might * OwnDart, 0).board = t;
        }

        /// <summary>How high it hangs: before the head of the one who wears it, or a little over the road.</summary>
        static double BoardHigh(RoadTarget t) => t.on != null ? t.on.High + t.on.Of.Tall * .62 : 62;

        /// <summary>How far off it stands along the way of a bolt.</summary>
        double FarOff(RoadTarget t) => Around ? Start + Length(t.X - Start, t.Z) : t.X;
    }
}
