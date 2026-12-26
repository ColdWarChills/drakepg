using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    public sealed partial class RoadUnit
    {
        /// <summary>It lies on its back: so many seconds more until it stands again (0: it stands), and how long it has been down there already.</summary>
        public double OnBack, Lain;
        /// <summary>The big one it helps up (0: nobody), and that it is at its side and pushes.</summary>
        public int Helps => helps?.Id ?? 0;
        public bool Heaves;
        internal RoadUnit helps;
        internal int heavePlace;
        internal int backBy;
        internal bool cameDown;
    }

    /// <summary>
    /// The Bogmother's trick (2026-12-26, the designer's "do more of those"): what breaks her ring (three joined, a round block, a wall of three up in the last
    /// moment) tips her over. She lies on her back and paddles; her small ones leave everything, run to her side and push, and as she gets up at last she rolls
    /// over all of them. It costs her nothing but the time, and her next ring comes no later than after any broken one. As she draws back she calls her small ones
    /// (RoadFight.Rear): so there are some to help her when it is broken.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>So long she tips over; so long before she stands she begins to roll back, and is on top of those who pushed.</summary>
        public const double TipsIn = .35, RollsUpIn = .34, FlatAt = .16;
        /// <summary>Out of the ice she needs so long to get up, and with it she is never down longer than that.</summary>
        const double AfterIce = .9, DownMost = 2.4;
        /// <summary>So far her small ones hear her, and where they push: so far before her middle the first of them, every two one place farther out.</summary>
        const double HelpFar = 700, HeaveAt = 104, HeaveRank = 26;
        static double HeavesAt(int place) => HeaveAt + HeaveRank * (place / 2);

        /// <summary>How often she has been on her back.</summary>
        public int Tipped { get; private set; }

        /// <summary>The knock has tipped her over (true), or it is one that keeps its feet.</summary>
        bool Tips(RoadUnit f, int by)
        {
            if (f.Of.Tips <= 0 || f.Down || f.OnBack > 0 || Won || Lost) return false;
            Tipped++;
            f.OnBack = f.Of.Tips;
            f.Lain = 0;
            f.backBy = by;
            f.cameDown = false;
            f.Big = f.Rams = false;
            f.Doing = RoadAct.None;
            f.Shove = f.Air = 0;
            Events.Add(new RoadEvent(RoadCue.Tipped, f.Id, f.X, Calls(f), f.OnBack, by));
            return true;
        }

        /// <summary>Every place at her side that is free is for one more of them; how many come now.</summary>
        int Calls(RoadUnit f)
        {
            var near = Helpers(f);
            int come = 0;
            for (int i = 0; i < f.Of.Helpers && come < near.Count; i++)
            {
                int place = i;
                if (Foes.Exists(o => o.helps == f && !o.Down && o.heavePlace == place)) continue;
                var o_ = near[come++];
                o_.helps = f;
                o_.heavePlace = place;
                o_.Doing = RoadAct.None;
            }
            return come;
        }

        /// <summary>Who would come to help her up: the small ones nearest to where they will push.</summary>
        List<RoadUnit> Helpers(RoadUnit f)
        {
            var near = Foes.FindAll(o => o != f && Free_(o) && (spoken == null || !spoken.Contains(o)) && Math.Abs(o.X - f.X) <= HelpFar);
            near.Sort((a, b) => Math.Abs(a.X - f.X + HeaveAt).CompareTo(Math.Abs(b.X - f.X + HeaveAt)));
            if (near.Count > f.Of.Helpers) near.RemoveRange(f.Of.Helpers, near.Count - f.Of.Helpers);
            return near;
        }

        /// <summary>A small one on its own feet, whom nobody has caught and who helps nobody yet.</summary>
        static bool Free_(RoadUnit o) => o.Of.Small && !o.Down && !o.doomed && o.Eaten == null && o.Rolls <= 0 && o.line == null && o.hook == null && o.helps == null && !Busy(o);

        /// <summary>She goes on lying there; true as long as she does. Blows count as ever.</summary>
        bool Paddles(RoadUnit f, double dt)
        {
            if (f.OnBack <= 0) return false;
            f.Lain += dt;
            f.OnBack = Math.Max(0, f.OnBack - dt);
            f.Cool = Math.Max(f.Cool, .3);
            f.HeavyIn -= dt;
            if (f.Ice > 0)
            {
                // In ice she lies still, and the others push in vain.
                f.Ice = Math.Max(0, f.Ice - dt);
                f.OnBack = Math.Max(f.OnBack, Math.Min(f.Ice + AfterIce, DownMost - f.Lain));
                if (f.OnBack <= RollsUpIn) f.Ice = 0;
            }
            // (Whoever comes along meanwhile helps too, as long as there is time for it.)
            if (!Won && !Lost && f.OnBack > RollsUpIn + .3 && (int)(f.Lain * 5) != (int)((f.Lain - dt) * 5)) Calls(f);
            if (!f.cameDown && f.OnBack <= FlatAt) { f.cameDown = true; ComesDown(f); }
            return f.OnBack > 0;
        }

        /// <summary>Back over all who pushed.</summary>
        void ComesDown(RoadUnit f)
        {
            var under = Foes.FindAll(o => o.helps == f && !o.Down && Math.Abs(o.X - (f.X - HeavesAt(o.heavePlace))) < 40);
            Events.Add(new RoadEvent(RoadCue.Upright, f.Id, f.X, under.Count, by: f.backBy));
            foreach (var o in Foes) if (o.helps == f) { o.helps = null; o.Heaves = false; }
            if (Won || Lost) return;
            foreach (var o in under)
            {
                Events.Add(new RoadEvent(RoadCue.Flat, o.Id, o.X, amount: f.Id));
                Hurt(o, o.Hp, f.backBy, 3, link: 1);
            }
        }

        /// <summary>It runs to her side and pushes, away from the three; true as long as it has that to do.</summary>
        bool Helps(RoadUnit f, double dt)
        {
            var big = f.helps;
            if (big == null) return false;
            if (big.Down || big.OnBack <= 0 || Won || Lost) { f.helps = null; f.Heaves = false; return false; }
            double go = big.X - HeavesAt(f.heavePlace) - f.X, step = Math.Min(Math.Abs(go), f.Of.Speed * f.Fast * Hurry * Slow(f) * dt);
            f.X += Math.Sign(go) * step;
            f.Walked += step;
            f.Walking = step > 1e-6;
            f.Heaves = Math.Abs(go) - step < 4;
            f.Cool = Math.Max(f.Cool, .3);
            return true;
        }
    }
}
