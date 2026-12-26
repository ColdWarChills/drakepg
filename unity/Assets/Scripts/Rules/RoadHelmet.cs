using System;

namespace Drakepg.Rules
{
    public sealed partial class RoadUnit
    {
        /// <summary>Its helmet sits back to front: so many seconds more it is turned the wrong way (0: it looks where it should).</summary>
        public double Wrong;
        /// <summary>Its blow has come down on its own already.</summary>
        public bool Blundered;
        internal int wrongBy;
    }

    /// <summary>
    /// The Revenant's trick (2026-12-25, the designer's "do more of those"): struck while its ring is gold, or by three joined, its helmet spins round and sits back
    /// to front. It turns with it, and the blow it had ready comes down on its own crowd. Then it feels for the window and turns round again. Struck earlier by less,
    /// its ring only breaks, as before. The same moment counts for the Boar (RoadBoar.cs), and it is the one in which the wall sends a blow back.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>The ring is gold for its last so many seconds: whatever breaks it now turns what was in the blow against its own, and three joined always do.</summary>
        public const double Gold = .5;
        static bool Ripe(RoadUnit f, int size) => size >= 3 || f.Wind - f.T <= Gold + 1e-6;

        /// <summary>So long it is turned the wrong way in all; its blow comes down after so many seconds of it.</summary>
        public const double WrongTime = 1.35, WrongStrike = .5;
        /// <summary>What the blow costs its own: the small ones fall; of their health those in between, the big ones, a giant.</summary>
        const double WrongHalf = .5, WrongBig = .12, WrongGiant = .02, WrongLane = 210;
        // The knock that comes now would fell it: it stays on its feet until its own blow is done.
        RoadUnit lasts;

        /// <summary>How often one of them has struck its own.</summary>
        public int Blunders { get; private set; }

        /// <summary>The knock has turned its helmet (true), or it has none that turns.</summary>
        bool Turns(RoadUnit f, int by)
        {
            if (f.Of.Blunder <= 0 || f.Down) return false;
            f.Wrong = WrongTime;
            f.Blundered = false;
            f.wrongBy = by;
            f.Cool = WrongTime + .4;
            f.HeavyIn = Math.Max(f.HeavyIn, f.Of.HeavyEvery * .7);
            Events.Add(new RoadEvent(RoadCue.Wrong, f.Id, f.X, by: by));
            return true;
        }

        /// <summary>Its end is sure and only its own blow is still to come: nothing freezes or nails it any more, or ice upon ice would keep it standing there, untouchable.</summary>
        static bool LastBlow(RoadUnit f) => f.doomed && f.Wrong > 0;

        /// <summary>It goes on being the wrong way round; true as long as it does.</summary>
        bool Wrongs(RoadUnit f, double dt)
        {
            if (f.Wrong <= 0) return false;
            f.Wrong = Math.Max(0, f.Wrong - dt);
            if (!f.Blundered && f.Wrong <= WrongTime - WrongStrike)
            {
                f.Blundered = true;
                if (!Won && !Lost) Blunder(f);
            }
            // That was the last thing it did.
            if (f.doomed && f.Blundered && f.Wrong <= WrongTime - WrongStrike - .2) { f.Wrong = 0; Fall(f, f.wrongBy, 3); }
            return true;
        }

        void Blunder(RoadUnit f)
        {
            var own = Foes.FindAll(o => BehindIt(o, f));
            Events.Add(new RoadEvent(RoadCue.Blunder, f.Id, f.X, own.Count, f.Of.Blunder, f.wrongBy));
            Mows(f, own, f.wrongBy, f.Of.Sneezes ? Gust : 150);
        }

        /// <summary>Its blow comes down on these of its own; whoever does not fall flies so far, px.</summary>
        void Mows(RoadUnit f, System.Collections.Generic.List<RoadUnit> own, int by, double far)
        {
            Blunders++;
            foreach (var o in own)
            {
                if (o.Down) continue;
                Sweeps(o, f);
                Hurt(o, o.Of.Small ? o.Hp : o.MaxHp * (o.Of.Boss ? WrongGiant : o.Of.HeavyEvery > 0 ? WrongBig : WrongHalf), by, 3, link: 1);
                if (!o.Down && !o.Of.Boss) Throw(o, .5, far);
            }
        }

        /// <summary>Its blow reaches this one, once it looks the wrong way.</summary>
        bool BehindIt(RoadUnit o, RoadUnit f) => o != f && !o.Down && !o.doomed && o.Eaten == null && o.Rolls <= 0 && o.line == null && o.X > f.X - 20 && o.X - o.Wide <= f.X + f.Wide + f.Of.Blunder && Along(o, f.Turn, WrongLane);

        /// <summary>However it goes now, it is knocked clean away: by its own, not by one of the three.</summary>
        void Sweeps(RoadUnit o, RoadUnit by) => Events.Add(new RoadEvent(RoadCue.Swept, o.Id, o.X, amount: by.Id));
    }
}
