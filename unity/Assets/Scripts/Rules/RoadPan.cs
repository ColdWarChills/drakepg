using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    public sealed partial class RoadUnit
    {
        /// <summary>Stone's pan has tossed it: so many seconds more it is in the air (0: it is not), and how many it was in all.</summary>
        public double Tossed, TossedOf;
        /// <summary>On whose head it comes down, or lies (its id; -1: on nobody's, it comes down on the road).</summary>
        public int On = -1;
        /// <summary>Its place in the pile on that head, from below (0 the lowest; -1: it lies in none).</summary>
        public int Pile = -1;
        /// <summary>It is in the air or lies on a head, or runs under the hare's bell (RoadBell.cs): not on the road's own list, and nothing reaches it there.</summary>
        public bool Aloft => Tossed > 0 || Pile >= 0 || Belled;
        // Whose head that is; seconds it still lies there; whose block tossed it, how big that was, and as which of them.
        internal RoadUnit onto;
        internal double lies;
        internal int tossBy, tossSize, tossNth, tossPress;
    }

    /// <summary>
    /// Stone's frying pan (2026-12-26, after the designer's "some weapons like fishing rod also is really funny ... we should have those"): his wall is a huge pan
    /// that comes down before them. It holds as long as the wall of his hammer and stops the same blows. Whoever is small and stands near it is tossed up, turns
    /// over in the air and comes down flat on the head of the biggest one there, one on the other like pancakes.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>Seconds they are in the air, and lie on that head before they slide off.</summary>
        public const double TossIn = .45, PileTime = 1;
        /// <summary>So many lie on one head at most.</summary>
        public const int PileMost = 12;
        /// <summary>So many one, two and three joined toss, from so far before the wall, px.</summary>
        internal static readonly int[] TossMany = { 3, 6, 12 };
        internal static readonly double[] TossFar = { 130, 180, 240 };
        /// <summary>What the toss costs each of them, and what each that comes down costs the one under it, times his might; seconds from one to the next.</summary>
        const double TossHits = 3, SplatHits = 1.2, TossNext = .035;
        /// <summary>With nobody big there they come down so much further off, px: at least, and up to so much more.</summary>
        const double TossOff = 120, TossOffMore = 80;

        // All that are in the air or on a head, in the order they were tossed.
        internal readonly List<RoadUnit> aloft = new List<RoadUnit>();

        /// <summary>What each one that comes down on a head costs the one under it.</summary>
        public static double Splats(double might) => might * SplatHits;

        /// <summary>Whom a pan this big tosses now, the nearest first.</summary>
        List<RoadUnit> Tossable(int size)
        {
            var up = Within(TossFar[size - 1]);
            up.RemoveAll(f => !f.Of.Small || f.doomed || f.Rolls > 0 || f.line != null);
            if (up.Count > TossMany[size - 1]) up.RemoveRange(TossMany[size - 1], up.Count - TossMany[size - 1]);
            return up;
        }

        /// <summary>On whose head they come down: a giant's, else the one's with the most health it can have, the nearest first. Null: nobody big is in sight.</summary>
        RoadUnit Bearer()
        {
            RoadUnit best = null;
            foreach (var f in Seen())
                if (!f.Of.Small && !f.doomed && !Gone(f) && (best == null || f.Of.Boss && !best.Of.Boss || f.Of.Boss == best.Of.Boss && f.MaxHp > best.MaxHp)) best = f;
            return best;
        }

        /// <summary>Nothing lies on its head any more: it fell, flies back along the road, goes over or hangs on the rod.</summary>
        static bool Gone(RoadUnit head) => head.Down || head.Rolls > 0 || head.Topples > 0 || head.line != null;

        /// <summary>Where the so-manieth of them comes down if nobody big is there.</summary>
        (double x, double z) Beyond(RoadUnit o, int nth) => Ground(o.X + Further(nth), o.Turn);
        static double Further(int nth) => TossOff + TossOffMore * (nth * 5 % 12) / 11;

        /// <summary>The small one nearest to that place that is in sight and none of these.</summary>
        RoadUnit Beneath((double x, double z) at, List<RoadUnit> but = null)
        {
            RoadUnit best = null;
            foreach (var f in Seen())
                if (f.Of.Small && !f.doomed && (but == null || !but.Contains(f)) && (best == null || Between(f, at.x, at.z) < Between(best, at.x, at.z))) best = f;
            return best;
        }

        /// <summary>The pan is there, and the small ones before it fly up.</summary>
        void Toss(RoadUnit h, int size)
        {
            var up = Tossable(size);
            var onto = Bearer();
            Events.Add(new RoadEvent(RoadCue.Toss, h.Id, Line, size, up.Count, h.Seat));
            for (int i = 0; i < up.Count; i++)
            {
                var o = up[i];
                // What it costs him is seen at once, but he only falls where he comes to lie. (Ice counts twice, as ever.)
                double feels = Part(o, h.Seat) * Tender(o, h.Seat, size), hits = h.Might * TossHits;
                o.doomed = hits * feels >= o.Hp - 1e-6;
                Hurt(o, o.doomed ? Math.Max(o.Hp - .5, o.Hp * .5) / feels : hits, h.Seat, size, shown: hits * feels, pulls: h.press);
                Foes.Remove(o);
                o.Doing = RoadAct.None;
                o.Walking = false;
                o.Air = o.Shove = o.Ice = o.Daze = o.Nailed = o.Flat = o.Itches = o.meant = 0;
                o.hook = null;
                o.home = double.NaN;
                o.Tossed = o.TossedOf = TossIn + TossNext * i;
                o.tossBy = h.Seat;
                o.tossSize = size;
                o.tossPress = h.press;
                o.tossNth = i;
                o.onto = onto;
                o.On = onto?.Id ?? -1;
                o.Pile = -1;
                aloft.Add(o);
                Events.Add(new RoadEvent(RoadCue.Tossed, o.Id, o.Gx, i, o.On, h.Seat, z: o.Gz));
            }
        }

        void StepPan(double dt)
        {
            for (int i = 0; i < aloft.Count; i++)
            {
                var o = aloft[i];
                if (o.Tossed <= 0) continue;
                // The one it was to come down on is gone: the next biggest.
                if (o.onto != null && (o.onto.doomed || Gone(o.onto)))
                {
                    o.onto = Bearer();
                    o.On = o.onto?.Id ?? -1;
                }
                o.Tossed -= dt;
                if (o.Tossed > 1e-9) continue;
                o.Tossed = 0;
                Splat(o);
                if (!o.Aloft) i--;
            }
            for (int i = 0; i < aloft.Count; i++)
            {
                var o = aloft[i];
                if (o.Pile < 0) continue;
                var head = o.onto;
                if (Gone(head)) { Leaves(o, BeforeIt(o, head)); i--; continue; }
                o.X = head.X;
                o.Turn = head.Turn;
                o.lies -= dt;
                if (o.lies <= 1e-9) { Leaves(o, AfterIt(o, head)); i--; }
            }
        }

        /// <summary>Pulled away from under them: they come down where it stood, on this side of it, or it would roll right over them. Not in the wall.</summary>
        double BeforeIt(RoadUnit o, RoadUnit head)
        {
            double x = o.X - head.Wide - 12;
            return Math.Max(Math.Min(x, Line + 8), x - 9 * (o.Id % 4));
        }

        /// <summary>Slid down behind it, one a little farther than the other.</summary>
        static double AfterIt(RoadUnit o, RoadUnit head) => head.X + head.Wide + o.Wide * .5 + 14 * (o.Id % 4);

        /// <summary>It comes down flat: on that head, on top of those who lie there already, or on the road.</summary>
        void Splat(RoadUnit o)
        {
            var head = o.onto;
            double power = Splats(Heroes[o.tossBy].Might);
            if (head == null)
            {
                o.X += Further(o.tossNth);
                Events.Add(new RoadEvent(RoadCue.Splat, o.Id, o.Gx, -1, -1, o.tossBy, z: o.Gz));
                var under = Beneath((o.Gx, o.Gz));
                Leaves(o, o.X);
                if (under != null) Hurt(under, power, o.tossBy, o.tossSize, pulls: o.tossPress);
                return;
            }
            int pile = 0;
            foreach (var p in aloft) if (p.onto == head && p.Pile >= 0) pile++;
            o.X = head.X;
            o.Turn = head.Turn;
            o.Pile = pile < PileMost ? pile : -1;
            o.lies = PileTime;
            Events.Add(new RoadEvent(RoadCue.Splat, o.Id, o.Gx, o.Pile, head.Id, o.tossBy, z: o.Gz));
            Hurt(head, power, o.tossBy, o.tossSize, pulls: o.tossPress);
            // No room on that head any more: it slides off at once.
            if (o.Pile < 0) Leaves(o, AfterIt(o, head));
        }

        /// <summary>It lies there no longer. Alive it gets up on the road, else that was its end; whoever lay on it comes down a step.</summary>
        void Leaves(RoadUnit o, double x)
        {
            var head = o.onto;
            if (o.Pile >= 0) foreach (var p in aloft) if (p.onto == head && p.Pile > o.Pile) p.Pile--;
            aloft.Remove(o);
            o.Tossed = 0;
            o.Pile = o.On = -1;
            o.onto = null;
            if (o.doomed) { Fall(o, o.tossBy, o.tossSize); return; }
            if (Won) { Fall(o, -1, 0); return; }
            o.X = x;
            if (head != null) Events.Add(new RoadEvent(RoadCue.Slides, o.Id, o.Gx, amount: head.Id, by: o.tossBy, z: o.Gz));
            Lands(o, .3, .5);
        }

        /// <summary>The fight is over, or on the heroes' page another one stands there: all of them come down now.</summary>
        void ClearPan()
        {
            while (aloft.Count > 0)
            {
                var o = aloft[0];
                double x = o.Pile >= 0 ? AfterIt(o, o.onto) : o.X;
                if (o.Pile < 0) o.onto = null;
                Leaves(o, x);
            }
        }

        /// <summary>For the preview: whom it tosses, and whom they come down on.</summary>
        List<RoadUnit> Flips(int size)
        {
            var hit = Tossable(size);
            int up = hit.Count;
            var onto = up > 0 ? Bearer() : null;
            if (onto != null) hit.Add(onto);
            else for (int i = 0; i < up; i++) if (Beneath(Beyond(hit[i], i), hit) is RoadUnit under) hit.Add(under);
            return hit;
        }
    }
}
