using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    public sealed partial class RoadUnit
    {
        /// <summary>It has its own tail in its mouth and rolls (fooled by the hyena it runs: RunsBack; in its ice, struck by Stone's stick, it slides: Puck).</summary>
        public bool Hoop => Rolls > 0 && !RunsBack && !Puck && Of != null && Of.Hoops > 0;
        /// <summary>How long it has been a hoop, seconds.</summary>
        public double Hooped => Hoop ? rollOf - Rolls : 0;
        // From where it set off, which way round (1: towards us first), and how many it has bowled over.
        internal double hoopFar, hoopTurn;
        internal int hoopWay, hoopMany;
    }

    /// <summary>
    /// The Lurker's trick (2026-12-26, the designer's "do more of those"): what breaks its ring while that is gold, three joined, or a wall up in the last moment
    /// make it snap at the air and catch its own tail. A hoop now, it rolls once right round the three and bowls over all of its own who stand there; on the
    /// road it rolls back along it. Then it lets go and lies there, dizzy. It is always the whole way: what would fell it meanwhile does so at the end. Struck earlier
    /// by less, its ring only breaks, as before.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>Seconds of it: until it has its tail, right round the three with that, back along the road with that; so long it is dizzy.</summary>
        public const double HoopBite = .14, HoopLap = 1.45, HoopRoad = .90, HoopDizzy = 1;
        /// <summary>px: so far back along the road; so far to both sides of its way it bowls them over.</summary>
        const double HoopFar = 640, HoopWide = 80;

        /// <summary>How often one of them has rolled so.</summary>
        public int Hoops { get; private set; }

        /// <summary>Struck while its ring is gold, or by three joined: off it goes.</summary>
        void Loops(RoadUnit f, int by)
        {
            if (f.Rolls > 0 || f.line != null) return;
            // Whatever the blow cost it: it only falls where it comes to lie.
            if (f.Hp <= 1e-6) { f.Hp = .5; f.doomed = true; }
            Break(f);
            f.Ice = f.Shove = f.Air = f.Nailed = f.Daze = f.Itches = 0;
            Loops_(f, by);
            f.Rolls = f.rollOf;
        }

        void Loops_(RoadUnit f, int by)
        {
            Hoops++;
            f.rollOf = Around ? HoopLap : HoopRoad;
            f.rollBy = by;
            f.hoopFar = f.X;
            f.hoopTurn = f.Turn;
            f.hoopWay = Rounds(f);
            f.hoopMany = 0;
            f.rammed.Clear();
            Events.Add(new RoadEvent(RoadCue.Hoop, f.Id, f.X, Around ? 1 : 0, f.rollOf, by));
        }

        /// <summary>Which way round it goes: to where more of its own stand; as many on both sides: towards us.</summary>
        int Rounds(RoadUnit f)
        {
            int more = 0;
            if (Around) foreach (var o in Foes) if (o != f && !o.Down && Math.Abs(o.X - Start - f.Of.Hoops) <= HoopWide + o.Wide) more += Math.Sign(Turned(o.Turn - f.Turn));
            return more >= 0 ? 1 : -1;
        }

        /// <summary>Where it is so many seconds after it set off from there.</summary>
        (double x, double turn) HoopAt(RoadUnit f, double far, double turn, int way, double seconds)
        {
            double of = Around ? HoopLap : HoopRoad, s = Math.Max(0, Math.Min(1, (seconds - HoopBite) / (of - HoopBite)));
            // From a third of its speed to all of it, and at the end back to that.
            const double on = .12, off = .26, low = .35;
            double gone = s < on ? low * s + (1 - low) * s * s / (2 * on) : on * (1 + low) / 2 + Math.Min(s, 1 - off) - on;
            if (s > 1 - off) gone += s - 1 + off - (1 - low) * (s - 1 + off) * (s - 1 + off) / (2 * off);
            gone /= 1 - (1 - low) * (on + off) / 2;
            if (!Around) return (far + HoopFar * gone, turn);
            // In to its circle first, the farther off it was the longer that takes.
            double at = Start + f.Of.Hoops, near = Math.Max(.08, Math.Min(.5, Math.Abs(far - at) / 1100)), u = Math.Min(1, gone / near);
            return (far + (at - far) * u * u * (3 - 2 * u), Turned(turn + way * 2 * Math.PI * gone));
        }

        /// <summary>It goes on rolling, and at the end it lets go.</summary>
        void Laps(RoadUnit f, double dt)
        {
            f.Rolls = Math.Max(0, f.Rolls - dt);
            f.HeavyIn = Math.Max(0, f.HeavyIn - dt);
            double gx = f.Gx, gz = f.Gz, t = f.rollOf - f.Rolls;
            (f.X, f.Turn) = HoopAt(f, f.hoopFar, f.hoopTurn, f.hoopWay, t);
            f.Walked += Around ? Length(f.Gx - gx, f.Gz - gz) : f.X - gx;
            if (!Lost && t > HoopBite) Mows(f);
            if (f.Rolls > 0) return;
            int by = f.rollBy;
            f.rollBy = -1;
            f.rollOf = 0;
            Events.Add(new RoadEvent(RoadCue.Dizzy, f.Id, f.Gx, f.hoopMany, HoopDizzy, by, z: f.Gz));
            if (f.doomed) { Fall(f, by, 3); return; }
            f.Daze = HoopDizzy;
            // Its next ring comes as soon as after any that was broken, but not before it has come to itself.
            f.Cool = HoopDizzy + .5;
            f.HeavyIn = Math.Max(HoopDizzy * .5, Math.Max(f.HeavyIn, f.Of.HeavyEvery * .7 - t) - HoopDizzy);
        }

        /// <summary>Whoever of its own is in its way, once each.</summary>
        void Mows(RoadUnit f)
        {
            foreach (var o in Foes)
            {
                if (o == f || o.Down || o.doomed || o.Rolls > 0 || o.line != null || Between(o, f.Gx, f.Gz) > HoopWide + o.Wide * .5 || !f.rammed.Add(o.Id)) continue;
                f.hoopMany++;
                Sweeps(o, f);
                Hurt(o, o.Of.Small ? o.Hp : o.MaxHp * (o.Of.Boss ? WrongGiant : o.Of.HeavyEvery > 0 ? WrongBig : WrongHalf), f.rollBy, 3, link: 1);
                if (!o.Down && !o.Of.Boss) Throw(o, .5, 150);
            }
        }

        /// <summary>For the preview: whom it would bowl over.</summary>
        void Mown(RoadUnit f, List<RoadUnit> hit)
        {
            int way = Rounds(f);
            const int steps = 40;
            for (int i = 0; i <= steps; i++)
            {
                double of = Around ? HoopLap : HoopRoad;
                var (x, turn) = HoopAt(f, f.X, f.Turn, way, HoopBite + (of - HoopBite) * i / steps);
                var (gx, gz) = Ground(x, turn);
                foreach (var o in Foes) if (o != f && !o.Down && !o.doomed && o.Rolls <= 0 && o.line == null && !hit.Contains(o) && Between(o, gx, gz) <= HoopWide + o.Wide * .5) hit.Add(o);
            }
        }
    }
}
