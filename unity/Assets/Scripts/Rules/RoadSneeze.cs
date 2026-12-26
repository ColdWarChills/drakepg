using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    public sealed partial class RoadUnit
    {
        /// <summary>The big one in whose lee it walks (null: it goes for itself), and its place there, from 0.</summary>
        public RoadUnit Herd { get; internal set; }
        internal int herdAt;
    }

    /// <summary>
    /// The Mammoth's trick (2026-12-26, the designer's "Build it"): it has a cold. While its ring closes it breathes in and its trunk swells; too late, and it sneezes the three over. The
    /// one law of all tricks turns it (RoadHelmet.cs): struck while the ring is gold, or by three joined, its head is knocked round and it sneezes its own crowd off the road. So does a wall
    /// that goes up in the last moment: there the sneeze comes back, over those before it too. Struck earlier by less, only the air goes out of its trunk.
    /// Part of its wave walks in its lee, so there is always somebody behind it whom the sneeze can blow away.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>So far those fly whom its sneeze only throws over, px (each by his weight).</summary>
        const double Gust = 420;
        /// <summary>The first of its gang walks so far behind its middle, each next one so much farther, px.</summary>
        const double LeeFrom = 40, LeeApart = 27;

        /// <summary>Its sneeze has met the wall and comes back: from the wall on, over whoever stands there, over itself and all behind it.</summary>
        void Blown(RoadUnit f, int by)
        {
            var own = Foes.FindAll(o => InTheWind(o, f));
            Events.Add(new RoadEvent(RoadCue.Blown, f.Id, f.X, own.Count, f.Of.Blunder, by));
            Mows(f, own, by, Gust);
        }

        /// <summary>The sneeze that comes back from the wall reaches this one.</summary>
        bool InTheWind(RoadUnit o, RoadUnit f) => o.X <= f.X - 20
            ? o != f && !o.Down && !o.doomed && o.Eaten == null && o.Rolls <= 0 && o.line == null && Along(o, f.Turn, WrongLane)
            : BehindIt(o, f);

        /// <summary>The last small ones of the wave that has just set out walk behind its big ones who have a gang, as many as each one takes. `from`: where the wave begins in Foes.</summary>
        void Gathers(int from)
        {
            var big = Foes.FindAll(f => f.Of.Gang > 0 && Foes.IndexOf(f) >= from);
            if (big.Count == 0) return;
            for (int i = Foes.Count - 1, n = 0; i >= from; i--)
            {
                var o = Foes[i];
                if (!o.Of.Small) continue;
                var to = big[n % big.Count];
                int at = n++ / big.Count;
                if (at >= to.Of.Gang) return;
                (o.Herd, o.herdAt) = (to, at);
                o.X = to.X + Lee(o);
            }
        }

        static double Lee(RoadUnit o) => LeeFrom + LeeApart * o.herdAt;

        /// <summary>How near to the one in front it may go: whoever walks in the lee of a big one not past it, as long as that one stands. (Dragged or thrown before it he goes for
        /// himself from then on.)</summary>
        double Sheltered(RoadUnit f, double stop)
        {
            var to = f.Herd;
            if (to == null) return stop;
            if (to.Down || to.doomed || to.Rolls > 0 || f.X < to.X - to.Wide) { f.Herd = null; return stop; }
            return Math.Max(stop, to.X + Lee(f) - f.Wide - Line);
        }
    }
}
