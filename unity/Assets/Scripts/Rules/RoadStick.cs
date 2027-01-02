using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    public sealed partial class RoadUnit
    {
        /// <summary>It slides off in its ice after a blow of Stone's hockey stick: upright, without turning, as long as it Rolls.</summary>
        public bool Puck { get; internal set; }
        /// <summary>Whom it has slid into already, and how many blocks were joined.</summary>
        internal List<RoadUnit> slid;
        internal int slaps;
    }

    /// <summary>
    /// Stone's hockey stick, found in a fight (RoadFinds.cs) and made to be used with Frost: his wall breaks out of the road as with the hammer, and the nearest who stand in Frost's ice
    /// slide off like pucks, right through the others. A small one that is slid into falls, a bigger one is hurt and knocked up. A giant and raccoons in a coat do not slide, they only feel
    /// the blow. Where nobody is frozen it is the hammer: no press of it is ever lost. His round block does what it always does.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>So many of them with one to three joined, wherever they stand in the picture (Frost's ice mostly lies far off).</summary>
        static readonly int[] PuckMany = { 1, 3, 8 };
        /// <summary>What the blow does to the one that is struck (it stands in ice: twice as much), and what it does to a bigger one it slides into: times what he strikes with.</summary>
        static readonly double[] PuckHits = { 8, 10, 12 }, PuckKnock = { 4, 6, 8 };
        /// <summary>So long each slides, seconds: 230, 310 and 390 px.</summary>
        static readonly double[] PuckTime = { .3, .4, .5 };
        /// <summary>px it goes: as fast at first as one the wall throws back, and a third of that at the end (Roll).</summary>
        static double PuckWay(int size) => BackSpeed * .675 * PuckTime[size - 1];

        /// <summary>It stands there in its ice, and nothing else has hold of it.</summary>
        bool Loose(RoadUnit f) => !f.Down && f.Ice > 0 && f.Air <= 0 && f.Rolls <= 0 && f.Topples <= 0 && !f.doomed && !f.Aloft && f.Eaten == null && f.hook == null && f.line == null && !Busy(f)
            && f.Wrong <= 0 && f.OnBack <= 0 && f.Hooded <= 0 && !f.Big && !f.Rams;

        /// <summary>It slides: no giant, no coat, and no swollen one that three joined burst.</summary>
        static bool Slips(RoadUnit f, int size) => !f.Of.Boss && f.Stack <= 1 && !(f.Swollen && size >= 3);

        /// <summary>Whom a block of this size strikes: the nearest first.</summary>
        List<RoadUnit> Pucks(int size)
        {
            var r = Within(View).FindAll(Loose);
            if (r.Count > PuckMany[size - 1]) r.RemoveRange(PuckMany[size - 1], r.Count - PuckMany[size - 1]);
            return r;
        }

        void Slaps(RoadUnit h, int size)
        {
            foreach (var f in Pucks(size))
            {
                double feels = Part(f, h.Seat) * Tender(f, h.Seat, size), hits = h.Might * PuckHits[size - 1];
                bool slides = Slips(f, size);
                // What it costs it is seen at once, but it only falls where it comes to lie.
                f.doomed = slides && hits * feels >= f.Hp;
                Hurt(f, f.doomed ? (f.Hp - .5) / feels : hits, h.Seat, size, shown: f.doomed ? hits * feels : 0, pulls: h.press);
                if (!slides || f.Down || f.Rolls > 0 || f.Topples > 0) continue;
                f.Puck = true;
                f.Rolls = f.rollOf = PuckTime[size - 1];
                f.rollBy = h.Seat;
                f.slaps = size;
                f.slid = new List<RoadUnit>();
                f.Doing = RoadAct.None;
                f.Shove = f.Nailed = 0;
                Events.Add(new RoadEvent(RoadCue.Pucked, f.Id, f.Gx, size, f.Rolls, h.Seat, z: f.Gz));
            }
        }

        /// <summary>A puck on its way (instead of Roll).</summary>
        void Glides(RoadUnit f, double dt)
        {
            f.Rolls = Math.Max(0, f.Rolls - dt);
            double step = BackSpeed * (.35 + .65 * f.Rolls / f.rollOf) * dt, from = f.X - f.Wide - 10, to = f.X + f.Wide + step;
            f.X += step;
            if (Lost) { f.Puck = f.Rolls > 0; return; }
            int by = f.rollBy;
            foreach (var o in Foes)
            {
                if (o == f || o.Down || o.Aloft || o.Rolls > 0 || o.X < from || o.X > to || !Along(o, f.Turn, f.Wide * .6) || f.slid.Contains(o)) continue;
                f.slid.Add(o);
                if (o.Of.Small) { Hurt(o, o.Hp, by, f.slaps); continue; }
                Hurt(o, Heroes[by].Might * PuckKnock[f.slaps - 1], by, f.slaps);
                if (!o.Down && !o.Of.Boss && o.Rolls <= 0 && o.Topples <= 0 && o.Air <= 0) Throw(o, .5, 160);
            }
            if (f.Rolls > 0) return;
            f.Puck = false;
            f.slid = null;
            f.rollBy = -1;
            f.rollOf = 0;
            if (!f.doomed || f.Down) return;
            Shatters(f, by, f.slaps);
            Fall(f, by, f.slaps);
        }

        /// <summary>For the preview: whom the wall throws back, whom the stick strikes, and whoever stands where those slide.</summary>
        List<RoadUnit> Skittles(int size)
        {
            var hit = Within(ShoveFar[size - 1]).FindAll(f => f.Rolls <= 0);
            var struck = Pucks(size);
            double way = PuckWay(size);
            for (int i = 0, pucks = struck.Count; i < pucks; i++)
            {
                var p = struck[i];
                if (!Slips(p, size)) continue;
                foreach (var o in Foes)
                    if (!o.Down && !o.Aloft && o.Rolls <= 0 && o.X >= p.X - p.Wide - 10 && o.X <= p.X + p.Wide + way && Along(o, p.Turn, p.Wide * .6) && !struck.Contains(o)) struck.Add(o);
            }
            Bangs(struck, size, false, 0);
            foreach (var f in struck) if (!hit.Contains(f)) hit.Add(f);
            return hit;
        }
    }
}
