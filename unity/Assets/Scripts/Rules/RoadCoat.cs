using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    public sealed partial class RoadUnit
    {
        /// <summary>So many stand on each other in this coat just now, the lowest first.</summary>
        public int Stack => Of != null && Of.Coat > 0 && fed != null ? fed.Count : 0;
        /// <summary>Who they are (whoever is in a coat is not on the road's own list).</summary>
        public IReadOnlyList<RoadUnit> Wears => Of != null && Of.Coat > 0 ? fed : null;
        /// <summary>It goes over backwards: so many seconds more until it lies there.</summary>
        public double Topples;
        // Until the rest has come down after one was knocked out from under them; whose blow it was last, and how big.
        internal double settles;
        internal int knockBy = -1, knockSize;
    }

    /// <summary>
    /// The raccoons' trick (2026-12-25, the designer's "do more of those"): three Bandits come standing on each other's shoulders in one long coat, and hope that
    /// nobody notices. They run, bite and have the health of three. A block knocks out the lowest, and the rest comes down a step; two joined knock out two. The
    /// last one steps out of the coat, alive. Three joined topple all of them: over they go, away from the heroes, on whoever stands behind them. The rod swings
    /// them through the air as they are, and they topple where they come down.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>Seconds until a toppled one lies there, and until the rest has come down when one is knocked out.</summary>
        public const double TopplesIn = .5, SettlesIn = .26;
        /// <summary>So far it falls, px: two on each other, three.</summary>
        static readonly double[] TopplesFar = { 280, 380 };

        /// <summary>How many coats have been toppled so far.</summary>
        public int Timbers { get; private set; }

        /// <summary>Several coats come one behind the other like people in a queue, so far apart on the way, and stand so close before the three, px.</summary>
        const double CoatApart = 190, CoatRoom = 78;
        /// <summary>So many of them reach the one in front.</summary>
        const int CoatsBite = 3;
        // Not one before the other's face: each a step further back or nearer than the one before it. Whom a giant calls stand nearer than he does (0), or he would hide them.
        static readonly double[] CoatLanes = { 1.1, -.2, .7, -.6 }, BeforeGiant = { 1.2, .1, .65 };

        /// <summary>The so-manieth coat of its wave: its place behind the others.</summary>
        void Queues(RoadUnit coat, int nth)
        {
            coat.X += nth * CoatApart * Hurry;
            // It goes on from whoever came last, also in an earlier wave or call: the giant calls them one by one. And never as far back as the one before it or
            // the one behind it: a wave that comes early runs into the end of the last one.
            RoadUnit last = null, before = null, behind = null;
            foreach (var o in Foes)
            {
                if (o.Down || o.doomed || o.Stack <= 1) continue;
                last = o;
                if (o.X > coat.X) { if (behind == null || o.X < behind.X) behind = o; }
                else if (before == null || o.X > before.X) before = o;
            }
            var lanes = Stop.Help != null ? BeforeGiant : CoatLanes;
            int lane = last == null ? 0 : Array.IndexOf(lanes, last.Lane) + 1;
            while (before?.Lane == lanes[lane % lanes.Length] || behind?.Lane == lanes[lane % lanes.Length]) lane++;
            coat.Lane = lanes[lane % lanes.Length];
        }

        /// <summary>How far behind the front it stands with so many before it, so many of them in coats: a coat needs more room than whoever else stands there.</summary>
        static double InQueue(int before, int coats) => Math.Min(before - coats, 15) * Rank + Math.Min(coats, 15) * CoatRoom;

        /// <summary>From so far off its own small blow still reaches the one in front, px: from the last place anybody strikes from.</summary>
        static double Reaches(RoadUnit f) => f.Of.Reach + (f.Of.Coat > 0 ? (CoatsBite - 1) * CoatRoom + (Biters - CoatsBite) * Rank : Biters * Rank);

        /// <summary>So many coats stand there now with somebody in them.</summary>
        int Coats { get { int n = 0; foreach (var f in Foes) if (!f.Down && !f.doomed && f.Stack > 1) n++; return n; } }

        /// <summary>Three of the raccoons of this wave, in one coat.</summary>
        RoadUnit Dressed()
        {
            var coat = Fresh(RoadKits.Coat);
            coat.fed = new List<RoadUnit>();
            for (int i = 0; i < coat.Of.Coat; i++)
            {
                var o = Fresh(RoadKits.Bandit);
                o.Eaten = coat;
                coat.fed.Add(o);
            }
            return coat;
        }

        /// <summary>What a blow does to a coat; false: it is none.</summary>
        bool Knocks(RoadUnit coat, int by, int size, bool press)
        {
            if (coat.Of == null || coat.Of.Coat <= 0) return false;
            if (press && size >= 3) { Topple_(coat, by); return true; }
            coat.knockBy = by;
            coat.knockSize = size;
            // However weak: each block knocks out one. (While the rest is coming down it only costs them its health: five arrows of one press are one knock.)
            if (press && size > 0 && coat.settles <= 0) coat.Hp = Math.Min(coat.Hp, Math.Max(0, coat.Stack - size) * coat.MaxHp / coat.Of.Coat);
            if (coat.Hp > 1e-6) Smoulders(coat, by, size);
            else coat.Hp = 0;
            return true;
        }

        void Topple_(RoadUnit coat, int by)
        {
            if (coat.doomed || coat.line != null) return;
            coat.doomed = true;
            coat.knockBy = by;
            coat.hook = null;
            coat.Doing = RoadAct.None;
            coat.Shove = coat.Air = coat.Ice = coat.Nailed = coat.Daze = coat.Itches = 0;
            coat.Topples = TopplesIn;
            Events.Add(new RoadEvent(RoadCue.Topples, coat.Id, coat.X, coat.Stack, TopplesFar[coat.Stack - 2], by));
        }

        void StepCoats(double dt)
        {
            for (int i = 0; i < Foes.Count; i++)
            {
                var coat = Foes[i];
                if (coat.Of.Coat <= 0 || coat.Down) continue;
                foreach (var o in coat.fed) { o.X = coat.X; o.Lane = coat.Lane; }
                if (coat.Topples > 0)
                {
                    coat.Topples = Math.Max(0, coat.Topples - dt);
                    if (coat.Topples <= 0) Timber(coat);
                    continue;
                }
                coat.settles = Math.Max(0, coat.settles - dt);
                if (coat.settles > 0 || coat.line != null || Won || Lost) continue;
                if (coat.Stack > Math.Ceiling(coat.Hp / coat.MaxHp * coat.Of.Coat - 1e-6)) Knock(coat);
            }
        }

        /// <summary>The lowest is out from under them, and the rest comes down a step.</summary>
        void Knock(RoadUnit coat)
        {
            var o = coat.fed[0];
            coat.fed.RemoveAt(0);
            coat.settles = SettlesIn;
            Out(o, coat);
            Events.Add(new RoadEvent(RoadCue.Knocked, coat.Id, coat.X, coat.Stack, o.Id, coat.knockBy));
            Fall(o, coat.knockBy, Math.Min(2, coat.knockSize));
            if (coat.Stack > 1) return;
            // Nobody left to stand on: he steps out of it.
            var last = coat.fed[0];
            coat.fed.Clear();
            coat.Down = true;
            coat.fell = Time;
            Out(last, coat);
            Events.Add(new RoadEvent(RoadCue.Undressed, coat.Id, coat.X, amount: last.Id));
            if (coat.Hp <= 1e-6) { Fall(last, coat.knockBy, Math.Min(2, coat.knockSize)); return; }
            last.Hp = Math.Min(last.MaxHp, Math.Max(1, coat.Hp));
            last.Fast = coat.Fast;
            Lands(last, .26, .5);
        }

        /// <summary>Under it: from its feet as far as its hat.</summary>
        static bool Under(RoadUnit o, RoadUnit coat, double x) => o != coat && !o.Down && !o.doomed && o.Rolls <= 0 && o.line == null && o.Of.Coat <= 0 && o.Of.HeavyEvery <= 0 && o.X > x && o.X - o.Wide <= x + TopplesFar[coat.Stack - 2];

        /// <summary>It lies there. Those in it are out of it for good, and so are the small ones it fell on; a loose one of their own loses half of what he has.</summary>
        void Timber(RoadUnit coat)
        {
            int by = coat.knockBy;
            double far = TopplesFar[coat.Stack - 2];
            Timbers++;
            var under = Foes.FindAll(o => Under(o, coat, coat.X));
            Events.Add(new RoadEvent(RoadCue.Timber, coat.Id, coat.X, under.Count, far, by));
            var in_ = new List<RoadUnit>(coat.fed);
            coat.fed.Clear();
            coat.Hp = 0;
            coat.Down = true;
            coat.fell = Time;
            for (int i = 0; i < in_.Count; i++)
            {
                Out(in_[i], coat);
                in_[i].X = coat.X + far * (i + .5) / in_.Count;
                Fall(in_[i], by, 3);
            }
            foreach (var o in under)
            {
                if (o.Down) continue;
                if (o.Of.Small) Events.Add(new RoadEvent(RoadCue.Flat, o.Id, o.X));
                Hurt(o, o.Of.Small ? o.Hp : o.MaxHp * .5, by, 3, link: 1);
                if (!o.Down) Throw(o, .5, 90);
            }
        }

        /// <summary>For the preview: on whom three joined would topple it.</summary>
        void Toppled(RoadUnit coat, List<RoadUnit> hit, double x)
        {
            foreach (var o in Foes) if (Under(o, coat, x) && !hit.Contains(o)) hit.Add(o);
        }
    }
}
