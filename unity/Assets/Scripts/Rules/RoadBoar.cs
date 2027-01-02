using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    public sealed partial class RoadUnit
    {
        /// <summary>A small one that sticks on a Boar: which one it was, 0 the first.</summary>
        public int Stuck;
        /// <summary>So many small ones stick on it just now.</summary>
        public int Spiked => Of.Spikes > 0 && fed != null ? fed.Count : 0;
        // It rolls back along the road: who sent it, and how long it takes in all (0: as from the wall).
        internal int rollBy = -1;
        internal double rollOf;
    }

    /// <summary>
    /// The Boar's trick (2026-12-25, the designer's "frogs eating small frogs is super cool touch, make a list of such mechanics and do more of those"): it
    /// charges right through its own small ones, and they stick on the spikes of its back. Three joined, or anything that stops it while its ring is gold (a wall
    /// too), throw it back over its own crowd: it rolls, whoever it rolls over sticks to it too, and where it comes to lie the whole ball flies apart. Stopped
    /// earlier by less it brakes, and those on its back fly on: they are gone. Not stopped, its blow throws them over its head at the three. Felled by less while
    /// it runs, it drops them alive. As with the Toad: seen on its body alone, nothing slows down, and what stopped it before still stops it.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>The ball: so many are on it at most, seconds it rolls, the part of its own health each of them costs it at the end; so far round it everybody goes
        /// down with it there, px.</summary>
        const int ClumpMost = 14;
        const double ClumpTime = .66, ClumpSelf = .08, ClumpFar = 130;

        /// <summary>How many Boars have rolled back over their own so far.</summary>
        public int Bowled { get; private set; }
        // The rod swings it up with all that stick on it: they stay on until it comes down. The wall sends it back just now: it rolls by that.
        bool lifting, backing;

        static bool Spiky(RoadUnit f) => f.Of != null && f.Of.Spikes > 0;

        /// <summary>It runs or rolls through them: whoever is under it now sticks to it.</summary>
        void StepBoars()
        {
            if (Won || Lost) return;
            for (int i = 0; i < Foes.Count; i++)
            {
                var boar = Foes[i];
                // (In its ice it slides on its feet, and fells them: RoadStick.cs.)
                if (!Spiky(boar) || boar.Down || boar.RunsBack || boar.Puck) continue;
                bool rolls_ = boar.Rolls > 0;
                if (!rolls_ && (!boar.Rams || boar.Struck)) continue;
                int most = rolls_ ? ClumpMost : boar.Of.Spikes, on = boar.fed?.Count ?? 0;
                // In its run they come up behind its head, in its roll from all round it.
                double from = boar.X - boar.Wide * (rolls_ ? 1 : .55), to = boar.X + boar.Wide * (rolls_ ? 1.25 : 1);
                for (int n = Foes.Count - 1; n >= 0 && on < most; n--)
                {
                    var o = Foes[n];
                    if (!Tasty(o) || o.X < from || o.X > to || !Along(o, boar.Turn, boar.Wide * .6)) continue;
                    Foes.RemoveAt(n);
                    if (n < i) i--;
                    o.Eaten = boar;
                    o.Stuck = on++;
                    o.Doing = RoadAct.None;
                    o.Air = o.Shove = o.Daze = o.Itches = 0;
                    (boar.fed ??= new List<RoadUnit>()).Add(o);
                    Events.Add(new RoadEvent(RoadCue.Spiked, boar.Id, o.X, on, o.Id));
                }
            }
        }

        /// <summary>Struck by three joined with some of them on its back, or while its ring is gold: it goes over backwards, and back over its own crowd.</summary>
        void Bowls(RoadUnit boar, int by)
        {
            if (boar.Rolls > 0 || boar.line != null) return;
            // Whatever the blow cost it: it only falls where it comes to lie.
            if (boar.Hp <= 1e-6) { boar.Hp = .5; boar.doomed = true; }
            Break(boar);
            boar.Ice = boar.Shove = boar.Air = boar.Nailed = 0;
            Rolls_(boar, by);
            boar.Rolls = boar.rollOf;
            boar.Cool = 1;
            boar.HeavyIn = Math.Max(boar.HeavyIn, 1.5);
            Events.Add(new RoadEvent(RoadCue.Sent, boar.Id, boar.X, by: by));
        }

        void Rolls_(RoadUnit boar, int by)
        {
            Bowled++;
            boar.rollOf = ClumpTime;
            boar.rollBy = by;
        }

        /// <summary>Where the ball comes to lie it flies apart, and takes whoever stands there along.</summary>
        void Strews(RoadUnit boar, int by)
        {
            int many = boar.fed.Count;
            Events.Add(new RoadEvent(RoadCue.Strewn, boar.Id, boar.X, many, ClumpFar, by));
            foreach (var o in boar.fed) { Out(o, boar); Fall(o, by, 3); }
            Empty(boar);
            if (!boar.doomed) Hurt(boar, boar.MaxHp * ClumpSelf * many, by, 3, link: 1);
            foreach (var f in Foes.FindAll(f => f != boar && !f.Down && f.Rolls <= 0 && !f.Of.Boss && f.Of.HeavyEvery <= 0 && Between(f, boar) <= boar.Wide * .5 + ClumpFar))
            {
                Sweeps(f, boar);
                Hurt(f, f.Of.Small ? f.Hp : f.MaxHp * .5, by, 3, link: 1);
                if (!f.Down) Throw(f, .5, 90);
            }
        }

        /// <summary>It stumbles in its run: those on its back are flung off, and that is their end.</summary>
        void Sheds(RoadUnit boar, int by)
        {
            if (!Spiky(boar) || !boar.Swollen || lifting) return;
            foreach (var o in boar.fed) { Out(o, boar); Fall(o, by, 2); }
            Empty(boar);
        }

        /// <summary>For the preview: whom it would roll over.</summary>
        void Rolled(RoadUnit boar, List<RoadUnit> hit)
        {
            double far = boar.X + boar.Wide * 1.25 + BackSpeed * .675 * ClumpTime;
            int left = ClumpMost - boar.Spiked;
            foreach (var f in Foes)
                if (left > 0 && Tasty(f) && f.X >= boar.X - boar.Wide && f.X <= far && !hit.Contains(f) && Along(f, boar.Turn, boar.Wide * .6)) { hit.Add(f); left--; }
        }
    }
}
