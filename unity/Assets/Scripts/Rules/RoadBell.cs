using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>The hare's old bell where it has come down: some small ones are under it and run off with it, or it sits on a big one's head.</summary>
    public sealed class RoadBell
    {
        public int Id, By;
        /// <summary>As big as so many joined, 1 to 3.</summary>
        public int Size;
        /// <summary>Where it is on the ground (as RoadUnit.Gx and Gz); which way it goes there, radians.</summary>
        public double X, Z, Turn;
        /// <summary>Seconds since it came down, seconds until it tips over; how far it has run, px.</summary>
        public double T, Time, Ran;
        /// <summary>Who runs under it.</summary>
        public IReadOnlyList<RoadUnit> Under => ins;
        /// <summary>On whose head it sits (0: on nobody's).</summary>
        public int On;
        /// <summary>It has tipped over; so long it still lies there.</summary>
        public bool Over;
        internal readonly List<RoadUnit> ins = new List<RoadUnit>();
        internal RoadUnit on;
        internal double x0, turn0, power;
        internal RoadLeap of;
    }

    public sealed partial class RoadUnit
    {
        /// <summary>It is under the hare's bell: nothing reaches it there.</summary>
        public bool Belled { get; internal set; }
        /// <summary>The bell sits on its head: so many seconds more it sees nothing and stands there, of.</summary>
        public double Hooded, HoodedOf;
    }

    /// <summary>
    /// The hare's second weapon (2026-12-26): he comes down in an old bell. The small ones under it lift it up in their fright and run off blindly, right through their own
    /// crowd, on a dozen little legs, until it tips over and spills them. With no small one there it comes down over the biggest one's head, and that one stands
    /// there and sees nothing. Whoever draws back is run past: his ring is not the bell's business, unless a block of the hare's own was meant for him.
    /// Attacked from all sides it runs along the ring, a part of the way round the three.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>With one, two and three joined: how many it catches, half as wide as it is, how hard for whoever it hits, runs over or spills; how far it runs, for how
        /// long; how long a big one stands under it.</summary>
        static readonly int[] BellMany = { 2, 4, 7 };
        static readonly double[] BellWide = { 60, 85, 115 }, BellHits = { 3.2, 5.6, 9.5 }, BellFar = { 380, 470, 620 }, BellTime = { .8, .95, 1.15 }, HoodTime = { 1, 1.4, 1.9 };
        /// <summary>So long until they have it on their feet; so long it lies there after it has tipped over; a giant shakes it off in that part of the time; on a head it costs so
        /// many times as much.</summary>
        public const double BellLifts = .12, BellLies = .5;
        const double HoodGiant = .4, HeadTimes = 2;

        public readonly List<RoadBell> Bells = new List<RoadBell>();

        /// <summary>Those of them who come under it: small ones who are free, the nearest to its middle first.</summary>
        List<RoadUnit> Caught(List<RoadUnit> under, RoadLeap l, RoadUnit but, double seconds)
        {
            var some = under.FindAll(f => f != but && f.Of.Small && !f.doomed && !Busy(f) && f.hook == null && f.helps == null);
            double Off(RoadUnit f)
            {
                var (x, z) = seconds > 0 ? Then(f, seconds) : (f.Gx, f.Gz);
                return Around ? Length(x - l.X1, z - l.Z1) : Math.Abs(x - l.X1);
            }
            some.Sort((a, b) => { int c = Off(a).CompareTo(Off(b)); return c != 0 ? c : a.Id.CompareTo(b.Id); });
            if (some.Count > BellMany[l.As - 1]) some.RemoveRange(BellMany[l.As - 1], some.Count - BellMany[l.As - 1]);
            return some;
        }

        /// <summary>He was called onto the head of the one whose blow has just been stopped ("Well done"): there it sits, and nobody runs off with it.</summary>
        bool Sits(RoadLeap l) => l.headPower > 0 && l.on != null && Stampable(l.on, l.By < 0);

        /// <summary>The bell comes down.</summary>
        void Rings(RoadUnit h, RoadLeap l)
        {
            bool own = l.By < 0;
            var under = Below(l, 0, own);
            if (l.on != null && Stampable(l.on, own) && !under.Contains(l.on)) under.Add(l.on);
            var caught = Sits(l) ? new List<RoadUnit>() : Caught(under, l, l.on, 0);
            var b = new RoadBell { Id = ids++, By = h.Seat, Size = l.As, X = l.X1, Z = l.Z1, x0 = Around ? Start + Length(l.X1 - Start, l.Z1) : l.X1, turn0 = Around ? Math.Atan2(l.Z1, l.X1 - Start) : 0, power = l.power, of = l };
            b.Turn = Around ? b.turn0 + Math.PI / 2 : 0;
            Bells.Add(b);
            Events.Add(new RoadEvent(RoadCue.Rung, b.Id, b.X, b.Size, caught.Count, l.By, RoadLook.Bell, z: b.Z));
            foreach (var f in caught)
            {
                l.had.Add(f.Id);
                Foes.Remove(f);
                f.Belled = true;
                f.Doing = RoadAct.None;
                f.Walking = false;
                f.Air = f.Shove = f.Ice = f.Daze = f.Nailed = f.Flat = f.Itches = f.meant = 0;
                f.home = double.NaN;
                b.ins.Add(f);
            }
            // Nobody small is there: over the head of the biggest one.
            RoadUnit head = null;
            if (caught.Count == 0) foreach (var f in under) if (Heavy(f) && (head == null || f == l.on || head != l.on && f.MaxHp > head.MaxHp)) head = f;
            b.Time = caught.Count > 0 ? BellLifts + BellTime[b.Size - 1] : head != null ? HoodTime[b.Size - 1] * (head.Of.Boss ? HoodGiant : 1) : 0;
            foreach (var f in under)
            {
                if (f.Down || f.Belled || !l.had.Add(f.Id)) continue;
                Presses(h, l, f, f == l.on && l.headPower > 0 ? l.headPower : l.power * (f == head ? HeadTimes : 1));
            }
            if (head == null || head.Down) { if (caught.Count == 0) b.Time = 0; return; }
            // One at a time: the bell that sits there already is knocked off, and he sees nothing for as long as the longer of the two would have sat there.
            double still = head.Hooded;
            for (int i = 0; i < Bells.Count; i++) if (Bells[i] != b && Bells[i].on == head && !Bells[i].Over) Spills(Bells[i], Heroes[Bells[i].By]);
            b.on = head;
            b.On = head.Id;
            // (Whoever has just been stopped does what that makes him do, and whoever still draws back sees enough for his blow: it only rings in his ears.)
            if (head.Big && !head.Struck || Engaged(head) || head.OnBack > 0 || head.Ice > 0 || Busy(head))
            {
                b.Time = Math.Max(still, Math.Min(b.Time, .5));
                head.Hooded = still;
                return;
            }
            head.Hooded = head.HoodedOf = b.Time = Math.Max(b.Time, still);
            head.Doing = RoadAct.None;
            head.Big = head.Rams = false;
            head.Cool = Math.Max(head.Cool, .3);
        }

        void StepBells(double dt)
        {
            for (int i = 0; i < Bells.Count; i++)
            {
                var b = Bells[i];
                b.T += dt;
                if (b.Over) { if (b.T >= b.Time + BellLies) Bells.RemoveAt(i--); continue; }
                var h = Heroes[b.By];
                if (b.on != null)
                {
                    // It stays on that head as long as it can.
                    if (b.on.Down || b.on.Rolls > 0 || b.on.line != null || b.on.Topples > 0) { b.on.Hooded = 0; b.on = null; b.Time = b.T; }
                    else (b.X, b.Z) = (b.on.Gx, b.on.Gz);
                }
                else if (b.ins.Count > 0 && !Won && !Lost) Runs(b, h);
                if (b.T >= b.Time - 1e-9) Spills(b, h);
            }
        }

        /// <summary>It runs on, and whoever stands in its way is run over, once each.</summary>
        void Runs(RoadBell b, RoadUnit h)
        {
            double u = Math.Max(0, Math.Min(1, (b.T - BellLifts) / Math.Max(.01, b.Time - BellLifts))), was = b.Ran, side = BellWide[b.Size - 1];
            // Off with a jerk, slower towards the end.
            b.Ran = BellFar[b.Size - 1] * (1.35 * u - .35 * u * u);
            if (Around)
            {
                double far = b.x0 - Start;
                (b.X, b.Z) = Ground(b.x0, b.turn0 + b.Ran / far);
                b.Turn = Turned(b.turn0 + b.Ran / far + Math.PI / 2);
            }
            else
            {
                b.X = b.x0 + b.Ran;
                if (Yard) b.X = Math.Min(b.X, Line + YardStamp + 60);
            }
            if (b.Ran <= was) return;
            var fallen = new List<RoadUnit>();
            foreach (var f in Foes.FindAll(f => Stampable(f, false) && !(f.Big && !f.Struck) && !b.of.had.Contains(f.Id) && Between(f, b.X, b.Z) - f.Wide * .6 <= side))
            {
                b.of.had.Add(f.Id);
                Spares(f, b.power, h.Seat, b.of.Size);
                if (f.Down) fallen.Add(f); else Flattens(f, b.Size);
            }
            Folds(h, b.of, fallen);
        }

        /// <summary>It tips over, and whoever was under it falls out.</summary>
        void Spills(RoadBell b, RoadUnit h)
        {
            b.Over = true;
            b.T = b.Time = Math.Min(b.T, b.Time);
            Events.Add(new RoadEvent(RoadCue.Tipsover, b.Id, b.X, b.Size, b.ins.Count, b.By, z: b.Z));
            if (b.on != null) b.on.Hooded = 0;
            b.on = null;
            b.On = 0;
            var fallen = new List<RoadUnit>();
            for (int i = 0; i < b.ins.Count; i++)
            {
                var f = b.ins[i];
                f.Belled = false;
                double off = 26 + 20 * (i / 2), side = i % 2 == 0 ? 1 : -.4;
                if (Around) Place(f, b.X + Math.Cos(b.Turn) * off * side, b.Z + Math.Sin(b.Turn) * off * side);
                else f.X = b.X + off * side;
                Foes.Add(f);
                if (Won) { Fall(f, -1, 0); continue; }
                if (Lost) continue;
                Spares(f, b.power, b.By, b.of.Size);
                if (f.Down) fallen.Add(f); else Throw(f, .4, 40);
            }
            b.ins.Clear();
            Folds(h, b.of, fallen);
        }

        /// <summary>For the preview: whom it comes down on, and whom it will run over.</summary>
        List<RoadUnit> Rung(RoadUnit h, RoadLeap l, RoadUnit on)
        {
            var under = Below(l, LeapTime, true);
            if (on != null && !under.Contains(on)) under.Add(on);
            if (Caught(under, l, on, LeapTime).Count == 0) return under;
            double far = BellFar[l.As - 1], side = l.Wide, x0 = Start + Length(l.X1 - Start, l.Z1), turn = Math.Atan2(l.Z1, l.X1 - Start);
            foreach (var f in Foes)
            {
                if (under.Contains(f) || !Stampable(f, false) || f.Big && !f.Struck) continue;
                var (x, z) = Then(f, LeapTime + BellLifts + BellTime[l.As - 1] * .5);
                bool runs;
                if (!Around) runs = x + f.Wide * .6 >= l.X1 && x - f.Wide * .6 <= l.X1 + far + side;
                else
                {
                    double on_ = Turned(Math.Atan2(z, x - Start) - turn), way = far / (x0 - Start), off = Math.Abs(Length(x - Start, z) - (x0 - Start)), ends = (side + f.Wide * .6) / (x0 - Start);
                    runs = off - f.Wide * .6 <= side && on_ >= -ends && on_ <= way + ends;
                }
                if (runs) under.Add(f);
            }
            return under;
        }

        /// <summary>The fight is over: they tip over now.</summary>
        void EndBells()
        {
            foreach (var b in Bells) if (!b.Over) Spills(b, Heroes[b.By]);
        }

        /// <summary>So many are under them, and nobody can reach them there.</summary>
        int Belled
        {
            get
            {
                int n = 0;
                foreach (var b in Bells) n += b.ins.Count;
                return n;
            }
        }

        /// <summary>On the heroes' page another one stands there: whoever is under a bell stands on the road again.</summary>
        void ClearBells()
        {
            foreach (var b in Bells)
            {
                foreach (var f in b.ins) { f.Belled = false; f.X = Around ? b.x0 : b.X; f.Turn = Around ? b.turn0 + b.Ran / Math.Max(1, b.x0 - Start) : 0; Foes.Add(f); }
                b.ins.Clear();
                if (b.on != null) b.on.Hooded = 0;
            }
            Bells.Clear();
        }
    }
}
