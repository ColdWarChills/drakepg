using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// Where those who stay at home go about (2027-01-02, the designer on the town: "just show squad and what is important, those other heroes, could be jast roaming n stuff
    /// somehwere far away"): on the pavement between the great tree and the houses behind it. Each goes to a free spot, stands there for a while and goes on, past the trunk
    /// or behind the shop, where nobody sees him. Only a few stand in sight at a time, or they would be a row of seven again, a small one. Sums only: RoadTownWork stands
    /// the figures there.
    /// </summary>
    internal sealed class RoadStroll
    {
        public sealed class One
        {
            /// <summary>Where his feet are, px of the town's picture; which way he looks, 1 to the right, -1 to the left.</summary>
            public Vector2 At { get; internal set; }
            public int Way { get; internal set; } = 1;
            /// <summary>px he has gone by now, as if he were as big as on the road: his feet go by that.</summary>
            public double Gone { get; internal set; }
            /// <summary>He is not on his way.</summary>
            public bool Stands { get; internal set; } = true;
            internal int Side = Shop, Spot;
            internal float Rests, Pace, Hid;
            internal Vector2 From;
        }

        /// <summary>The town's own horizon (scripts/climb_day.py, HY). And the lines their feet keep to: over the one the houses begin, under the other the stones round the tree.</summary>
        const float Horizon = 236;
        public const float Back = 391, Front = 410;
        /// <summary>How big somebody is whose feet are on this line: a little higher than the doors back there, and bigger the nearer he comes.</summary>
        public static float Size(float y) => (y - Horizon) * .00172f;

        const int Left = 0, Right = 1, Shop = 2;
        /// <summary>Where one can stand: left of the trunk, right of it, behind the shop. (Between the first and the front one of the three who fight there is air.)</summary>
        static readonly Vector2[][] Spots =
        {
            new[] { new Vector2(532, 405), new Vector2(579, 393), new Vector2(625, 407) },
            new[] { new Vector2(778, 394), new Vector2(824, 407), new Vector2(869, 392), new Vector2(912, 404) },
            new[] { new Vector2(1012, 400), new Vector2(1026, 406), new Vector2(1040, 395), new Vector2(1054, 403), new Vector2(1068, 397), new Vector2(1082, 406), new Vector2(1096, 400) }
        };
        /// <summary>From here on the shop hides him.</summary>
        public const float Hides = 950;
        /// <summary>So many at most have a spot on one side of the trunk, and so many are in sight altogether, those on their way too; so far it is at least to the next spot; two who stand no
        /// farther apart than this look at each other; whoever walks behind another one stays so far behind him.</summary>
        public const int Most = 2, InSight = 3;
        const float Least = 80, Near = 56, Apart = 64;
        /// <summary>His pace, px a second as `Gone` counts them, and so much more for one or the other; seconds he stands, and so many more; seconds behind the shop; how often he
        /// goes there although there is room elsewhere, and how often if others wait there for their turn.</summary>
        const float Pace = 90, Paces = 24, Rest = 3.5f, Rests = 5, Away = 2, Aways = 4, Shy = .25f, Gives = .6f;

        readonly List<One> all = new List<One>();
        readonly System.Random dice;
        readonly bool left;
        public IReadOnlyList<One> All => all;

        /// <summary>`many` of them. `sign`: the sign "Next hero" hangs on the left side of the tree: then nobody goes there. They are on their way already.</summary>
        public RoadStroll(int many, bool sign, System.Random dice)
        {
            left = !sign;
            this.dice = dice;
            for (int i = 0; i < many; i++) all.Add(new One { Spot = i % Spots[Shop].Length, At = Spots[Shop][i % Spots[Shop].Length], Pace = Pace + Dice(Paces), Rests = Dice(Away + Aways) });
            for (int i = 0; i < 600; i++) Step(.1f);
        }

        float Dice(float much) => (float)dice.NextDouble() * much;

        public void Step(float dt)
        {
            foreach (var o in all)
            {
                if (o.Stands)
                {
                    if (o.Side == Shop) o.Hid += dt;
                    if ((o.Rests -= dt) <= 0) Sets(o);
                    continue;
                }
                var to = Spots[o.Side][o.Spot];
                float pace = o.Pace;
                foreach (var p in all)
                    if (!p.Stands && p.Way == o.Way && Ahead(o, p) is float gap && gap > 0 && gap < Apart) pace = Mathf.Min(pace, p.Pace * gap / Apart);
                float x = Mathf.MoveTowards(o.At.x, to.x, pace * Size(o.At.y) * dt);
                o.At = new Vector2(x, Mathf.Lerp(o.From.y, to.y, Mathf.InverseLerp(o.From.x, to.x, x)));
                o.Gone += pace * dt;
                if (x != to.x) continue;
                o.Stands = true;
                o.Rests = o.Side == Shop ? Away + Dice(Aways) : Rest + Dice(Rests);
            }
            foreach (var o in all)
                if (o.Stands && Beside(o) is One other) o.Way = other.At.x > o.At.x ? 1 : -1;
        }

        /// <summary>So many px `p` is ahead of him, the way he looks.</summary>
        static float Ahead(One o, One p) => (p.At.x - o.At.x) * o.Way;

        /// <summary>Who stands right beside him.</summary>
        One Beside(One o)
        {
            One next = null;
            foreach (var p in all)
                if (p != o && p.Stands && p.Side == o.Side && Mathf.Abs(p.At.x - o.At.x) <= (next == null ? Near : Mathf.Abs(next.At.x - o.At.x))) next = p;
            return next;
        }

        /// <summary>He goes on: to a free spot in sight, now and then behind the shop. Where there is no room in sight he stays behind it a little longer; whoever has been there longest is the
        /// next to come out. And nobody sets out right beside another one who goes the same way.</summary>
        void Sets(One o)
        {
            if (o.Side == Shop && (all.Exists(p => p != o && p.Stands && p.Side == Shop && p.Hid > o.Hid) || all.FindAll(p => p.Side != Shop || p.At.x < Hides).Count >= InSight)) { o.Rests = .5f; return; }
            var free = new List<(int side, int spot)>();
            for (int side = left ? Left : Right; side <= Right; side++)
                if (all.FindAll(p => p != o && p.Side == side).Count < Most) Free(o, side, free);
            if (o.Side != Shop && (free.Count == 0 || Dice(1) < (all.Exists(p => p != o && p.Side == Shop) ? Gives : Shy))) { free.Clear(); Free(o, Shop, free); }
            if (free.Count == 0) { o.Rests = 1 + Dice(2); return; }
            var (to, spot) = free[dice.Next(free.Count)];
            int way = Spots[to][spot].x > o.At.x ? 1 : -1;
            if (all.Exists(p => !p.Stands && p.Way == way && Mathf.Abs(p.At.x - o.At.x) < Apart)) { o.Rests = .5f; return; }
            (o.Side, o.Spot, o.Way, o.From, o.Stands) = (to, spot, way, o.At, false);
            o.Hid = 0;
        }

        /// <summary>The spots on this side nobody has, far enough from where he is.</summary>
        void Free(One o, int side, List<(int, int)> into)
        {
            for (int i = 0; i < Spots[side].Length; i++)
                if (Mathf.Abs(Spots[side][i].x - o.At.x) >= Least && !all.Exists(p => p != o && p.Side == side && p.Spot == i)) into.Add((side, i));
        }
    }
}
