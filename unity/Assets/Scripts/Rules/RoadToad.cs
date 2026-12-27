using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>A Toad's tongue on its way out to a small one and back again.</summary>
    public sealed class RoadTongue
    {
        public int Id;
        public RoadUnit Of, Prey;
        /// <summary>Seconds since it shot out; it has him: he comes along to its mouth.</summary>
        public double T;
        public bool Has;
        /// <summary>Seconds it flies out and seconds it takes back.</summary>
        public const double Out = .07, Back = .15;
    }

    public sealed partial class RoadUnit
    {
        /// <summary>A Toad: how many of them are in its belly by now.</summary>
        public int Belly;
        /// <summary>A small one: whose tongue or belly it is in. Nothing reaches it there.</summary>
        public RoadUnit Eaten;
        /// <summary>A Toad: all it has caught, also the one still on its tongue; seconds until its tongue shoots out again; since when it finds nobody.</summary>
        internal List<RoadUnit> fed;
        internal double lick, hungry;
        /// <summary>One more and it is as full as it gets.</summary>
        public bool Crammed => Of != null && Of.Gulps > 0 && Belly >= Of.Gulps;
        internal bool Swollen => fed != null && fed.Count > 0 && Of.Coat <= 0;
    }

    /// <summary>
    /// The Toad's trick (his "build the toad", 2026-12-25): it shoots its tongue out and swallows the small ones that run beside it, one after the other,
    /// and its belly swells. A block of three joined bursts it: whoever was in it is gone, and so is the crowd round it. Too late, and it spits them at the
    /// three: that is its heavy blow, as hard as before, and whatever stopped it before still stops it. Felled by anything less, it falls and they come out
    /// alive. It is seen on its body alone: no sign, no word, nothing slows down, no block is locked.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>From where on it eats, px before the one in front (it is in the picture then), how long its tongue is, seconds between two.</summary>
        const double GulpFrom = 1250, GulpFar = 430, GulpEvery = .28;
        /// <summary>Seconds it stands there as full as it gets before it can draw back; so long it looks for more before it draws back with fewer.</summary>
        const double Digests = 1, Looks = .9;
        /// <summary>The burst: px round it and more for each one in it; the part of its own health each of them costs it, of another big one's, of a giant's;
        /// seconds until the next full one beside it goes up as well.</summary>
        const double BurstFar = 120, BurstMore = 35, BurstSelf = .25, BurstBig = .06, BurstGiant = .012, BurstNext = .12;

        public readonly List<RoadTongue> Tongues = new List<RoadTongue>();
        /// <summary>How many it has burst so far.</summary>
        public int Bursts { get; private set; }
        // Who comes out again at the end of this step; the full ones a burst has reached.
        readonly List<RoadUnit> outs = new List<RoadUnit>();
        readonly List<(double at, RoadUnit of, int by)> bursting = new List<(double, RoadUnit, int)>();
        // A seed of the sunflower's is as big as three, but no press of his.
        bool seeds;

        /// <summary>So far the burst of one with so many in it reaches, px.</summary>
        public static double Bang(int many) => BurstFar + BurstMore * many;

        static bool Tasty(RoadUnit f) => !f.Down && !f.doomed && !f.Aloft && f.Of.Small && f.Eaten == null && f.Rolls <= 0 && f.Ice <= 0 && f.Flat <= 0 && f.hook == null && f.line == null;

        void StepToads(double dt)
        {
            for (int i = 0; i < Tongues.Count; i++)
            {
                var t = Tongues[i];
                t.T += dt;
                if (t.Of.Down || !t.Has && (t.T >= RoadTongue.Out && (!Tasty(t.Prey) || Busy(t.Prey) || Won || Lost))) { Tongues.RemoveAt(i--); continue; }
                if (!t.Has && t.T >= RoadTongue.Out)
                {
                    t.Has = true;
                    t.Prey.Eaten = t.Of;
                    t.Prey.Doing = RoadAct.None;
                    t.Prey.Air = t.Prey.Shove = t.Prey.Daze = t.Prey.Itches = 0;
                    Foes.Remove(t.Prey);
                    (t.Of.fed ??= new List<RoadUnit>()).Add(t.Prey);
                    Events.Add(new RoadEvent(RoadCue.Licked, t.Of.Id, t.Prey.X, amount: t.Prey.Id));
                }
                if (t.T < RoadTongue.Out + RoadTongue.Back) continue;
                Tongues.RemoveAt(i--);
                t.Of.Belly++;
                if (t.Of.Crammed) t.Of.HeavyIn = Math.Max(t.Of.HeavyIn, Digests);
                Events.Add(new RoadEvent(RoadCue.Gulped, t.Of.Id, t.Of.X, t.Of.Belly));
            }
            for (int i = 0; i < bursting.Count; i++)
            {
                var (at, of, by) = bursting[i];
                if (Time < at) continue;
                bursting.RemoveAt(i--);
                if (!of.Down && of.Swollen) Burst(of, by);
            }
            if (!Won && !Lost)
                for (int i = 0; i < Foes.Count; i++)
                {
                    var f = Foes[i];
                    if (f.Of.Gulps <= 0 || f.Down) continue;
                    f.lick -= dt;
                    if (f.lick > 0 || f.Big || f.Rolls > 0 || f.Air > 0 || f.Ice > 0 || f.Nailed > 0 || f.Daze > 0 || f.Hooded > 0 || f.Itches > 0 || f.Trip > 0 || f.hook != null || f.line != null) continue;
                    if (f.fed != null && f.fed.Count >= f.Of.Gulps || f.X - f.Wide - Line > (Around ? Rim - Hold : GulpFrom)) continue;
                    var prey = Licks(f);
                    if (prey == null) { f.hungry += dt; continue; }
                    f.hungry = 0;
                    f.lick = GulpEvery;
                    Tongues.Add(new RoadTongue { Id = ids++, Of = f, Prey = prey });
                }
            // Whoever comes out stands among them again. (Not at once: somebody may be going through the list just then.)
            foreach (var o in outs) Foes.Add(o);
            outs.Clear();
        }

        /// <summary>Where the ones it is to swallow set out, px behind the first of the big ones of a wave: so far behind their own Toad that they pass it where it
        /// comes into the picture.</summary>
        static double FoodAt(int i)
        {
            int gulps = RoadKits.Foes[RoadKits.Toad].Gulps;
            return i / gulps * 330 * Hurry + 480 + i % gulps * 70;
        }

        /// <summary>The one nearest to it that its tongue reaches and no other tongue goes for.</summary>
        RoadUnit Licks(RoadUnit toad)
        {
            RoadUnit best = null;
            double near = GulpFar;
            foreach (var f in Foes)
            {
                if (!Tasty(f) || Busy(f) || f.X - Line > Sight) continue;
                double far = Between(f, toad);
                if (far > near || Tongues.Exists(t => t.Prey == f)) continue;
                best = f;
                near = far;
            }
            return best;
        }

        /// <summary>It would rather eat than strike: as long as somebody is in its reach, and a moment longer.</summary>
        static bool Eats(RoadUnit f) => f.Of.Gulps > 0 && !f.Crammed && f.hungry < Looks;

        /// <summary>Three joined struck a swollen one.</summary>
        void Burst(RoadUnit toad, int by)
        {
            if (Spiky(toad)) { if (!backing) Bowls(toad, by); return; }
            int many = toad.fed.Count;
            double far = Bang(many);
            Bursts++;
            Events.Add(new RoadEvent(RoadCue.Burst, toad.Id, toad.X, many, far, by));
            foreach (var o in toad.fed) { Out(o, toad); Fall(o, by, 3); }
            Empty(toad);
            // It itself: with four in it that is its end, however strong it was.
            if (toad.Hp > 0) Hurt(toad, toad.MaxHp * BurstSelf * many, by, 3, link: 1);
            if (!toad.Down && toad.Hp <= 1e-6) Fall(toad, by, 3);
            if (!toad.Down) { Break(toad); Throw(toad, .5, 120); }
            foreach (var f in Foes.FindAll(f => f != toad && !f.Down && f.Eaten == null && Between(f, toad) - (f.Of.Small ? 0 : f.Wide * .6) <= far))
            {
                if (f.Swollen) { if (!bursting.Exists(b => b.of == f)) bursting.Add((Time + BurstNext, f, by)); continue; }
                Hurt(f, f.Of.Small ? f.Hp : f.MaxHp * many * (f.Of.Boss ? BurstGiant : f.Of.HeavyEvery > 0 ? BurstBig : BurstSelf), by, 3, link: 1);
                if (!f.Down && !f.Of.Boss) Throw(f, .5, 90);
            }
        }

        /// <summary>Its blow does not come: it has burst while it drew back.</summary>
        static void Break(RoadUnit f)
        {
            f.Big = f.Rams = false;
            f.Doing = RoadAct.None;
        }

        static void Empty(RoadUnit toad)
        {
            toad.fed.Clear();
            toad.Belly = 0;
            toad.hungry = 0;
        }

        static void Out(RoadUnit o, RoadUnit toad)
        {
            o.Eaten = null;
            o.X = toad.X;
            o.Turn = toad.Turn;
        }

        /// <summary>Its heavy blow: they fly out of its mouth at the three. Against a wall that holds it whole each of them is flat.</summary>
        void Spits(RoadUnit toad, bool held)
        {
            if (!toad.Swollen) return;
            var fed = new List<RoadUnit>(toad.fed);
            Empty(toad);
            toad.lick = 1.2;
            for (int i = 0; i < fed.Count; i++)
            {
                var o = fed[i];
                Out(o, toad);
                Events.Add(new RoadEvent(RoadCue.Spat, o.Id, toad.X, i, toad.Id));
                if (held) { o.X = Line + 24 + 9 * i; Fall(o, wallSeat, 3); continue; }
                Lands(o, .30 + .035 * i, .5);
                o.X = Math.Min(toad.X, Line + o.Of.Reach + o.Wide + 7 * i);
                o.Shove = 26 + 12 * (i % 3);
            }
        }

        /// <summary>It fell to something less than three joined: they come out alive.</summary>
        void Spills(RoadUnit toad)
        {
            if (!toad.Swollen) return;
            int n = 0;
            foreach (var o in toad.fed)
            {
                Out(o, toad);
                Events.Add(new RoadEvent(RoadCue.Spilt, o.Id, toad.X, n, toad.Id));
                if (Won) { Fall(o, -1, 0); n++; continue; }
                Lands(o, .36 + .03 * n, .7);
                o.Shove = (n % 2 == 0 ? 1 : -.5) * (40 + 16 * n);
                n++;
            }
            Empty(toad);
        }

        /// <summary>He is among them again, in the air at first.</summary>
        void Lands(RoadUnit o, double air, double cool)
        {
            o.Air = o.AirOf = air;
            o.Cool = cool;
            o.Doing = RoadAct.None;
            o.Walking = false;
            outs.Add(o);
        }

        /// <summary>For the preview: whom the full ones among these would take with them as a block of three bursts them, and whom a big one would strike or roll over if
        /// this block turned its own blow against them. `breaks`: it can break a ring (only Ranger's, Ram's and Frost's can); `there`: seconds until it does.</summary>
        void Bangs(List<RoadUnit> hit, int size, bool breaks, double there)
        {
            for (int i = 0; i < hit.Count; i++)
            {
                var toad = hit[i];
                if (toad.Stack > 1) { if (size >= 3) Toppled(toad, hit, toad.X); continue; }
                // (The ring goes on closing while something flies to it.)
                bool ripe = breaks && toad == Closing && !toad.Struck && Breaks(toad, size) && (size >= 3 || toad.Wind - toad.T <= Gold + there + 1e-6);
                if (Spiky(toad)) { if (ripe || size >= 3 && toad.Swollen) Rolled(toad, hit); continue; }
                if (ripe && toad.Of.Blunder > 0) foreach (var f in Foes) if (BehindIt(f, toad) && !hit.Contains(f)) hit.Add(f);
                if (ripe && toad.Of.Hoops > 0) Mown(toad, hit);
                if (ripe && toad.Of.Tips > 0) foreach (var f in Helpers(toad)) if (!hit.Contains(f)) hit.Add(f);
                if (size < 3 && !ripe || !toad.Swollen) continue;
                double far = Bang(toad.fed.Count);
                foreach (var f in Foes) if (!f.Down && !hit.Contains(f) && Between(f, toad) - (f.Of.Small ? 0 : f.Wide * .6) <= far) hit.Add(f);
            }
        }
    }
}
