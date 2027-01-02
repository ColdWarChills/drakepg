using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>The llama's thread (RoadLlama.cs): whoever hangs on it wears one of his hats, and it runs from hat to hat.</summary>
    public sealed class RoadThread
    {
        public int Id, By;
        /// <summary>The biggest block it was laid with, 1 to 3 (0: only his round one).</summary>
        public int Size;
        /// <summary>Who hangs on it, as they were tied.</summary>
        public readonly List<RoadUnit> On = new List<RoadUnit>();
        /// <summary>So many hats belong to it, those that are worn and those that still wait for whoever comes; so many blocks of the others it holds yet.</summary>
        public int Hats, Holds;
        /// <summary>His round block's: for so many seconds more it ties everybody there is, and holds whatever comes. 0: a thread like any other.</summary>
        public double Great;
        /// <summary>Seconds since it was laid; since it was last drawn tight (under 0: not yet), and by whom (his number in the team).</summary>
        public double T, Pulled = -1;
        public int PulledBy = -1;
        public int Free => Math.Max(0, Hats - On.Count);

        /// <summary>Which press of the fight laid it: only what is pressed after that pulls at it. "Tight knot".</summary>
        internal int press;
        internal bool tight;
        internal readonly List<RoadTug> tugs = new List<RoadTug>();
    }

    /// <summary>One press that pulls at the thread: how hard it has struck those who hang on it, one by one.</summary>
    internal sealed class RoadTug
    {
        public int Press, By, Size;
        /// <summary>When it struck one of them for the first time and for the last; what the one has had whom it struck hardest, and who that is.</summary>
        public double First, Last, Most;
        public RoadUnit On;
        /// <summary>Somebody else has felt it.</summary>
        public bool Passed;
        // By their ids: what it has done to each of them itself, and what each has had of it in all, also along the thread.
        readonly Dictionary<int, double> own = new Dictionary<int, double>(), had = new Dictionary<int, double>();

        public void Strikes(RoadUnit f, double hits)
        {
            double sum = (own.TryGetValue(f.Id, out double o) ? o : 0) + hits;
            own[f.Id] = sum;
            had[f.Id] = (had.TryGetValue(f.Id, out double h) ? h : 0) + hits;
            if (sum <= Most) return;
            Most = sum;
            On = f;
        }
        /// <summary>So much this one has not felt yet.</summary>
        public double Owes(RoadUnit f) => Most - (had.TryGetValue(f.Id, out double h) ? h : 0);
        /// <summary>Now it has had as much as whoever had most.</summary>
        public void Evens(RoadUnit f) { if (Owes(f) > 0) had[f.Id] = Most; }
    }

    public sealed partial class RoadUnit
    {
        /// <summary>A monster: it hangs on the llama's thread and wears one of his hats. Null: it does not.</summary>
        public RoadThread Tied { get; internal set; }
        /// <summary>It stumbles over the thread, or lies on its nose over it (Nose): seconds more, of. It neither walks nor bites.</summary>
        public double Trip, TripOf;
        public bool Nose;
        internal int tripBy;
        /// <summary>The hat has slipped down over its eyes: for so many seconds more it bites past them. Wool is round its hands: so long one still sees that.</summary>
        public double Blind, Bound;
        /// <summary>The llama: so many seconds more he stands there without his wool.</summary>
        public double Shorn;
        /// <summary>A hero: which press of the fight his last one was. A monster: which one has jerked it up along the thread, and nobody else held it then.</summary>
        internal int press, jerked;
    }

    /// <summary>
    /// The llama (2026-12-27, the designer's "it's often about the combination", then "do the next"): he knits. By himself he does next to nothing. His block puts woollen hats on so many
    /// of them, the big ones first, then the nearest, and one thread runs from hat to hat. Then another hero's block strikes ONE of them, and they all feel it.
    ///  - One law, once a press: all who hang on it feel as much of this press as the one who was struck hardest. Whoever was struck in the same moment gets only what is missing to that
    ///    (whom the block itself reaches only afterwards, the Ram's horns or a bolt on its way, feels that besides). So it pays for whoever strikes one, arrows, the straw, the pan, and
    ///    nothing for whoever strikes them all at once; a thread that had nothing to pass on is not used up.
    ///  - Only what a hero's own block does runs along it, and only the harm of it: no ice, no broken ring, no trick, and nothing that lies about on the road afterwards. His wall throws
    ///    them all up together, and the thread holds.
    ///  - It goes off at once, blow by blow; when the press has done all it does the thread is torn and the hats fly.
    ///  - Hats nobody wears yet wait for whoever comes. There is never more than one thread: one more block of his adds hats to it.
    ///  - Only one is left on it: that one falls over it, and feels half as much again.
    /// His round block takes all the wool he has: for some seconds everybody there is wears a hat, and every block goes to all of them. With his second weapon he ties the other two heroes
    /// together (RoadScarf.cs).
    /// </summary>
    public sealed partial class RoadFight
    {
        public const int Llama = 13;

        /// <summary>So many get a hat with one, two and three joined; what the thread costs each as he draws it tight, times his might; so long they stumble then; so long they lie on their
        /// noses. A giant half as long.</summary>
        static readonly int[] TieMany = { 8, 14, 20 };
        const double TieHits = 1, StumbleTime = .5;
        public const double NoseTime = 1;
        /// <summary>His round block: so many seconds they all hang on it.</summary>
        public const double GreatTime = 6;
        /// <summary>The thread is torn so long after a block's last blow; if more of it comes all the time, so long after its first. How long the jerk throws them up, seconds.</summary>
        const double TearsIn = .12, TearsLate = 2.5, JerkUp = .24;
        /// <summary>Whoever hangs on it alone feels this part of the block once more.</summary>
        const double LonelyPart = .5;
        /// <summary>"Over the eyes": seconds after two and three joined. "Tied hands": seconds one still sees the wool.</summary>
        static readonly double[] BlindTime = { 0, 3, 4.5 };
        public const double BoundTime = 1.8;

        /// <summary>He is among the three (null: he is not).</summary>
        readonly RoadUnit llama;
        /// <summary>The thread that lies there now, null: none.</summary>
        public RoadThread Thread { get; private set; }
        /// <summary>So many hats he has put on them so far; so many of them have felt a blow along the thread; so many blocks were passed on.</summary>
        public int Hatted { get; private set; }
        public int Jerked { get; private set; }
        public int Passed { get; private set; }
        // How many blocks have been pressed so far.
        int presses;

        /// <summary>So many a block of one to three joined ties; so long the hats sit over their eyes after it.</summary>
        public static int Ties(int size) => TieMany[Math.Min(size, 3) - 1];
        public static double Blinds(int size) => BlindTime[Math.Min(size, 3) - 1];

        // --- Who hangs on it ---

        /// <summary>A hat stays on it: it neither rolls nor has it been swallowed, tossed up or caught under a bell, and it is not at its end.</summary>
        static bool Tieable(RoadUnit f) => !f.Down && !f.doomed && !f.Aloft && f.Eaten == null && f.Rolls <= 0 && f.Topples <= 0;

        /// <summary>Whom the next hats are for: the big ones in sight, then whoever is nearest.</summary>
        List<RoadUnit> Hatless(int many)
        {
            var some = Seen();
            some.RemoveAll(f => f.Tied != null || !Tieable(f));
            for (int i = 0, big = 0; i < some.Count; i++)
            {
                var f = some[i];
                if (Rate(f) < 2) continue;
                some.RemoveAt(i);
                some.Insert(big++, f);
            }
            if (some.Count > many) some.RemoveRange(many, some.Count - many);
            return some;
        }

        /// <summary>For the preview: whom a block of his is about.</summary>
        List<RoadUnit> Knitted(RoadUnit h, int size)
        {
            List<RoadUnit> some;
            if (h.Arm == 1 && size < Round) some = h.Fork == 2 && size > 1 ? Foremost(Ties(size)) : new List<RoadUnit>();
            else
            {
                some = Thread != null && !Thread.tugs.Exists(g => g.Passed) ? Thread.On.FindAll(Tieable) : new List<RoadUnit>();
                some.AddRange(Hatless(size == Round || Thread?.Great > 0 ? int.MaxValue : Ties(size) + (some.Count > 0 ? Thread.Free : 0)));
            }
            if (Binds(h, size) && !some.Contains(Closing)) some.Add(Closing);
            return some;
        }

        /// <summary>So many of those who could wear one, the nearest first.</summary>
        List<RoadUnit> Foremost(int many)
        {
            var some = Seen();
            some.RemoveAll(f => !Tieable(f));
            if (some.Count > many) some.RemoveRange(many, some.Count - many);
            return some;
        }

        /// <summary>For the preview: whom a block of his this big would hit now, and who feels it along the thread.</summary>
        List<RoadUnit> Strung(RoadUnit h, int size)
        {
            var hit = Hits(h, size);
            if (Thread == null || h == llama || size < Round && !Carries(h)) return hit;
            // (Whoever runs off under the hare's bell feels nothing of it. The bell comes down on the big ones.)
            bool bell = h.Kind == Hare && h.Arm == 1 && size < Round;
            if (hit.Exists(f => f.Tied != null && !(bell && f.Of.Small))) foreach (var o in Thread.On) if (Tieable(o) && !hit.Contains(o)) hit.Add(o);
            return hit;
        }

        /// <summary>What his joined blocks do runs along the thread. (Not flowers, nor flames that wait on the road, nor the chain hook, which drags them alive into one heap.)</summary>
        static bool Carries(RoadUnit h) => h.Arm != 1 && !(h.Arm == 2 && h.Kind == Thorn) || h.Kind != Thorn && h.Kind != Ram && h.Kind != Fire;

        /// <summary>Whose single block strikes the fewest of them: behind a new llama's first two his lies in the row, and one sees what the thread is for.</summary>
        int Marksman()
        {
            foreach (int kind in new[] { Bow, Fire, Ram, Mosquito, Hyena, Hare, Frost, Thorn, Stone })
                if (Heroes.Find(h => h.Kind == kind) is RoadUnit h) return h.Seat;
            return llama.Seat;
        }

        // --- He ties them ---

        /// <summary>His block with the needle, and his round one with either weapon.</summary>
        void Knits(RoadUnit h, int size)
        {
            if (Binds(h, size)) Bind(h);
            // (One that is just being torn is nobody's any more.)
            if (Thread != null && Thread.Great <= 0 && Thread.tugs.Find(g => g.Passed) is RoadTug last) Tear(Thread, last.By);
            var t = Thread ??= new RoadThread { Id = ids++, By = h.Seat, press = h.press };
            if (size == Round)
            {
                t.Great = GreatTime;
                Events.Add(new RoadEvent(RoadCue.Shorn, h.Id, h.Gx, Round, GreatTime, h.Seat, z: h.Gz));
            }
            else
            {
                t.Hats += Ties(size);
                t.Size = Math.Max(t.Size, size);
                t.Holds = Math.Max(t.Holds, h.Pick == 2 && size > 1 ? 2 : 1);
                t.tight |= h.Pick == 1 && size == 1;
            }
            foreach (var f in Hatless(t.Great > 0 ? int.MaxValue : t.Free)) Hat(t, f);
            foreach (var f in t.On.ToArray()) Tightens(t, f);
            if (h.Fork == 2 && size > 1 && size < Round) foreach (var f in t.On) Blindfolds(f, size);
        }

        void Hat(RoadThread t, RoadUnit f)
        {
            t.On.Add(f);
            f.Tied = t;
            Hatted++;
            // What runs along it at this moment was not for whoever comes to it now.
            foreach (var g in t.tugs) g.Evens(f);
            Events.Add(new RoadEvent(RoadCue.Tied, f.Id, f.Gx, t.Great > 0 ? Round : t.Size, t.On.Count - 1, t.By, z: f.Gz));
        }

        /// <summary>He draws it tight: it stumbles, and feels it a little. (No block strikes it: that knocks nobody out of a coat.)</summary>
        void Tightens(RoadThread t, RoadUnit f)
        {
            Hurt(f, Heroes[t.By].Might * TieHits, t.By, Math.Max(1, t.Size), link: 1);
            if (!f.Down) Trips(f, StumbleTime, false);
        }

        /// <summary>It stumbles, or it falls on its nose. Whoever draws back stands firm, and whoever has something of his own to do goes on with it.</summary>
        void Trips(RoadUnit f, double seconds, bool nose)
        {
            if (f.Down || f.doomed || f.Big && !f.Struck || Busy(f) || f.Wrong > 0 || f.Fooled > 0 || f.foolLeft > 0 || f.OnBack > 0 || f.line != null || f.hook != null || f.helps != null) return;
            if (f.Of.Boss) seconds *= .5;
            // (Three on each other's shoulders only stagger.)
            nose &= f.Stack <= 1;
            if (seconds <= f.Trip && (f.Nose || !nose)) return;
            f.Trip = f.TripOf = Math.Max(f.Trip, seconds);
            f.tripBy = llama.Seat;
            f.Nose |= nose;
            f.Doing = RoadAct.None;
            f.Big = f.Rams = false;
            f.Cool = Math.Max(f.Cool, .3);
            Events.Add(new RoadEvent(RoadCue.Tripped, f.Id, f.Gx, nose ? 1 : 0, f.Trip, llama.Seat, z: f.Gz));
        }

        /// <summary>It gets up again, or finds its feet.</summary>
        static bool Stumbles(RoadUnit f, double dt)
        {
            if (f.Trip <= 0) return false;
            f.Trip = Math.Max(0, f.Trip - dt);
            if (f.Trip <= 0) f.Nose = false;
            return true;
        }

        // --- Another one's block pulls at it ---

        /// <summary>A blow of the block that was pressed as the so-manieth has struck one who hangs on it. (What runs along it comes at the end of this moment: Passes.)</summary>
        void Tugs(RoadUnit f, double hits, int by, int size, int press)
        {
            var t = f.Tied;
            if (size <= 0 || press <= t.press || Heroes[by] == llama) return;
            var g = t.tugs.Find(o => o.Press == press);
            if (g == null) t.tugs.Add(g = new RoadTug { Press = press, By = by, First = Time });
            g.Size = Math.Max(g.Size, size);
            g.Last = Time;
            g.Strikes(f, hits);
        }

        void StepLlama(double dt)
        {
            if (llama == null) return;
            StepScarf();
            foreach (var f in Foes)
            {
                f.Blind = Math.Max(0, f.Blind - dt);
                f.Bound = Math.Max(0, f.Bound - dt);
            }
            var t = Thread;
            llama.Shorn = t == null ? 0 : Math.Max(0, t.Great - dt);
            if (t == null || Won || Lost) return;
            t.T += dt;
            if (t.Pulled >= 0) t.Pulled += dt;
            if (t.Great > 0 && (t.Great = Math.Max(0, t.Great - dt)) <= 1e-9) Ebbs(t);
            if (Thread != t) return;
            Loosens(t);
            for (int i = 0; i < t.tugs.Count; i++)
            {
                var g = t.tugs[i];
                bool late = Time > g.First + TearsLate;
                // (The hyena's heap beats first. Whoever felt it before that would never run there.)
                if (!late && Heroes[g.By].Kind == Hyena && Brawls.Exists(b => b.By == g.By && !b.Box)) continue;
                Passes(t, g);
                Loosens(t);
                if (!late && !Over(g)) continue;
                t.tugs.RemoveAt(i--);
                if (!g.Passed && t.On.Count == 1 && t.On[0] == g.On) Tangles(t, g);
                if (!g.Passed) continue;
                Passed++;
                if (t.Great > 0 || --t.Holds > 0) continue;
                Tear(t, g.By);
                return;
            }
            if ((t.Great > 0 || t.Free > 0) && !t.tugs.Exists(g => g.Passed)) foreach (var f in Hatless(t.Great > 0 ? int.MaxValue : t.Free)) { Hat(t, f); Tightens(t, f); }
            // Every hat of it is gone with whoever wore it.
            if (t.On.Count == 0 && t.Great <= 0 && t.Hats <= 0) Tear(t, -1);
        }

        /// <summary>All who hang on it feel as much of this block now as the one it has struck hardest so far.</summary>
        void Passes(RoadThread t, RoadTug g)
        {
            // (It holds no more than so many: the others it lets by.)
            if (!g.Passed && t.Great <= 0 && t.tugs.FindAll(o => o.Passed).Count >= t.Holds) return;
            var some = t.On.FindAll(o => Tieable(o) && g.Owes(o) > 1e-6);
            if (some.Count == 0) return;
            bool first = !g.Passed;
            g.Passed = true;
            t.Pulled = 0;
            t.PulledBy = g.By;
            Jerked += some.Count;
            Events.Add(new RoadEvent(RoadCue.Tugged, g.On.Id, g.On.Gx, g.Size, some.Count, g.By, z: g.On.Gz));
            foreach (var o in some)
            {
                double much = g.Owes(o);
                g.Evens(o);
                Jerks(t, g, o, much);
                if (first && t.tight) Trips(o, NoseTime, true);
            }
        }

        /// <summary>The thread jerks at it.</summary>
        void Jerks(RoadThread t, RoadTug g, RoadUnit o, double much)
        {
            RoadUnit by = Heroes[g.By], his = Heroes[t.By];
            double was = by.Dealt;
            // From here on it is this press that keeps it from hitting back, unless something else did already.
            if (!Helpless(o)) o.jerked = g.Press;
            // (Who shrugs the llama off shrugs off what comes along his thread.)
            Hurt(o, much * Part(o, t.By), g.By, g.Size, link: 1);
            // After the fight it is told as the llama's: without his thread nobody else would have felt it.
            his.Dealt += by.Dealt - was;
            by.Dealt = was;
            if (o.Down || o.doomed) return;
            // (Whom this press has laid on its nose lies there: its next arrow would have it on its feet again.)
            if (!Busy(o) && o.hook == null && o.line == null && o.helps == null && o.Ice <= 0 && o.Flat <= 0 && !o.Nose) Throw(o, JerkUp, 0, t.By);
        }

        /// <summary>Nobody else hangs on it: it winds itself round this one's legs.</summary>
        void Tangles(RoadThread t, RoadTug g)
        {
            var o = t.On[0];
            g.Passed = true;
            t.Pulled = 0;
            t.PulledBy = g.By;
            Events.Add(new RoadEvent(RoadCue.Tugged, o.Id, o.Gx, g.Size, 0, g.By, z: o.Gz));
            Jerks(t, g, o, g.Most * LonelyPart);
            Trips(o, NoseTime, true);
            Loosens(t);
        }

        /// <summary>This block has done all it does: its last blow is a moment ago, and nothing of it is on its way any more.</summary>
        bool Over(RoadTug g)
        {
            if (Time < g.Last + TearsIn - 1e-9) return false;
            var h = Heroes[g.By];
            foreach (var s in Shots) if (s.press == g.Press && s.Size > 0 && s.Look != RoadLook.Seed && s.Look != RoadLook.Plane) return false;
            if (h.press == g.Press && h.Kind == Ram && h.Doing == RoadAct.Skill && h.T < h.Tail * .5 || h == hare && h.Leap != null && !h.Leap.Home && h.Leap.press == g.Press) return false;
            return !(h.press == g.Press && again.Exists(o => o.seat == g.By)) && !Flurries.Exists(o => o.press == g.Press) && !Lines.Exists(o => o.press == g.Press) && !aloft.Exists(o => o.tossPress == g.Press && o.Tossed > 0);
        }

        /// <summary>Stone's wall has thrown these up: whoever hangs on the thread with one of them goes along. It holds.</summary>
        void Yanks(List<RoadUnit> these, double seconds, double px, int by)
        {
            var f = Thread == null ? null : these.Find(o => o.Tied != null);
            if (f == null) return;
            var some = Thread.On.FindAll(o => Tieable(o) && !these.Contains(o));
            if (some.Count == 0) return;
            Thread.Pulled = 0;
            Thread.PulledBy = by;
            Events.Add(new RoadEvent(RoadCue.Tugged, f.Id, f.Gx, 0, some.Count, by, z: f.Gz));
            foreach (var o in some) if (!Busy(o)) Throw(o, seconds, px, by);
        }

        // --- It ends ---

        /// <summary>Whoever can wear it no longer is off it, and that hat is lost.</summary>
        void Loosens(RoadThread t)
        {
            for (int i = t.On.Count - 1; i >= 0; i--)
            {
                var o = t.On[i];
                if (Tieable(o)) continue;
                t.On.RemoveAt(i);
                if (t.Great <= 0) t.Hats--;
                Bared(o);
            }
        }

        void Bared(RoadUnit o)
        {
            o.Tied = null;
            if (!o.Down) Events.Add(new RoadEvent(RoadCue.Untied, o.Id, o.Gx, z: o.Gz));
        }

        /// <summary>His wool is out: it grows again. A thread he had laid with his other blocks holds those it is long enough for.</summary>
        void Ebbs(RoadThread t)
        {
            t.Great = llama.Shorn = 0;
            Events.Add(new RoadEvent(RoadCue.Shorn, llama.Id, llama.Gx, by: llama.Seat, z: llama.Gz));
            Loosens(t);
            if (t.Hats <= 0) { Tear(t, -1); return; }
            for (int i = t.On.Count - 1; i >= t.Hats; i--)
            {
                Bared(t.On[i]);
                t.On.RemoveAt(i);
            }
        }

        /// <summary>It is torn, and the hats fly.</summary>
        void Tear(RoadThread t, int by)
        {
            Events.Add(new RoadEvent(RoadCue.Torn, t.Id, Line, t.Size, t.On.Count, by));
            foreach (var o in t.On) o.Tied = null;
            t.On.Clear();
            Thread = null;
        }

        /// <summary>The fight is over, or on the heroes' page another one stands there.</summary>
        void ClearLlama()
        {
            foreach (var f in Foes) { f.Trip = f.Blind = f.Bound = 0; f.Nose = false; }
            if (Thread != null) { Loosens(Thread); Tear(Thread, -1); }
            if (llama != null) llama.Shorn = 0;
            Scarf = null;
            drags.Clear();
        }

        // --- His second talent ---

        /// <summary>"Tied hands": a single block while the ring of a big one closes, whenever that is. No giants: their hands are too big.</summary>
        bool Binds(RoadUnit h, int size) => h == llama && h.Fork == 1 && size == 1 && Closing != null && !Closing.Down && !Closing.Struck && !Closing.Of.Boss && Closing.X - Closing.Wide - Line <= Sight;

        void Bind(RoadUnit h)
        {
            var f = Closing;
            bool closes = Closes(f, 1);
            f.Bound = BoundTime;
            Events.Add(new RoadEvent(RoadCue.Bound, f.Id, f.Gx, 1, BoundTime, h.Seat, z: f.Gz));
            if (closes) Break(f, h.Seat, 1);
        }

        /// <summary>"Over the eyes": for so long it bites into the empty air. (A heavy blow comes down all the same.)</summary>
        void Blindfolds(RoadUnit f, int size)
        {
            if (f.Down) return;
            if (f.Blind <= 0) Events.Add(new RoadEvent(RoadCue.Blinded, f.Id, f.Gx, size, Blinds(size), llama.Seat, z: f.Gz));
            f.Blind = Math.Max(f.Blind, Blinds(size));
        }
    }
}
