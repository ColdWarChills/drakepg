using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>What happened on the road since the screen last looked (RoadFight.Events; the screen empties the list).</summary>
    public enum RoadCue
    {
        /// <summary>Who strikes by himself, now (X: where it lands; a shooter's shot is in Shots).</summary>
        Blow,
        /// <summary>Who begins his skill of Size; then it happens.</summary>
        Skill, Act,
        /// <summary>Who lost Amount at X. By: the hero's number in the team, -1 a monster. Size: 0 his own blow, 1 to 3 a skill.</summary>
        Hurt,
        /// <summary>A shot of Look (Size, By) came down at X, Amount px over the road.</summary>
        Land,
        /// <summary>Who is out of the fight.</summary>
        Fall,
        /// <summary>A group comes (Size: its number); Amount 1: the last one.</summary>
        Wake,
        /// <summary>A block came into the row (Who: its id); blocks joined (Who: the first one's id, Size).</summary>
        Deal, Grew,
        Won, Lost
    }

    public readonly struct RoadEvent
    {
        public readonly RoadCue Cue;
        public readonly RoadLook Look;
        public readonly int Who, By, Size;
        public readonly double Amount, X;
        public RoadEvent(RoadCue cue, int who = 0, double x = 0, int size = 0, double amount = 0, int by = -1, RoadLook look = RoadLook.Arrow)
        { Cue = cue; Who = who; X = x; Size = size; Amount = amount; By = by; Look = look; }
    }

    public enum RoadAct { None, Blow, Skill }

    /// <summary>A hero or a monster on the road. X is where the feet are, px along the road.</summary>
    public sealed class RoadUnit
    {
        public int Id;
        /// <summary>A hero: his number in the team (0 in front). A monster: -1.</summary>
        public int Seat = -1;
        public bool Foe => Seat < 0;
        /// <summary>A hero: his mask's number. A monster: its number in RoadKits.Foes.</summary>
        public int Kind;
        public RoadKit Kit;
        public RoadFoeKind Of;
        public double X, Wide, Hp, MaxHp, Might;
        /// <summary>How near the eye it walks, -1 to 1 (drawing only).</summary>
        public double Lane;
        /// <summary>px walked so far (the legs go by it) and whether it walks right now.</summary>
        public double Walked;
        public bool Walking, Awake, Down;
        /// <summary>What it is doing: it raises for `Wind` seconds, the blow falls (Struck), it comes back for `Tail` seconds.</summary>
        public RoadAct Doing;
        public double T, Wind, Tail;
        public bool Struck;
        /// <summary>The skill's size, 1 to 3.</summary>
        public int Size;
        public double Cool;
        /// <summary>Thrown up: seconds left, of.</summary>
        public double Air, AirOf;
        /// <summary>He holds a skill up and waits until somebody is near enough for it; the team runs.</summary>
        public bool Holds;
        /// <summary>px still to be pushed (right is over 0).</summary>
        public double Shove;
        public double Dealt;
        public readonly Queue<int> Next = new Queue<int>();

        /// <summary>How far a blow is raised, 0 to 1; how much of its strike is still to be seen, 1 to 0.</summary>
        public double Gather => Doing == RoadAct.None || Struck ? 0 : Math.Min(1, T / Math.Max(.001, Wind));
        public double Strike => Doing == RoadAct.None || !Struck ? 0 : Math.Max(0, 1 - (T - Wind) / Math.Max(.001, Tail));
        /// <summary>How high it is off the road, px.</summary>
        public double High
        {
            get
            {
                if (Air <= 0 || AirOf <= 0) return 0;
                double u = 1 - Air / AirOf;
                return 4 * u * (1 - u) * 220 * AirOf * AirOf;
            }
        }
    }

    public enum RoadLook { Arrow, LongArrow, Spark, FireBall }

    /// <summary>Something in the air. Flat ones fly straight along the road and through everybody; the others go from (X0, Y0) to
    /// (X1, Y1) in Time.</summary>
    public sealed class RoadShot
    {
        public int Id, By, Size;
        public RoadLook Look;
        /// <summary>Where it is: px along the road and over it.</summary>
        public double X, Y;
        public double X0, Y0, X1, Y1, High, T, Time, Speed, Wait;
        public bool Flat;
        public double Power, Radius;
        internal readonly HashSet<int> struck = new HashSet<int>();
        /// <summary>Whom it is meant for: it follows him.</summary>
        internal RoadUnit aim;
    }

    public sealed class RoadBlock
    {
        public int Id;
        /// <summary>Whose it is: his number in the team.</summary>
        public int Seat;
        /// <summary>Seconds until it has slid to its place: before that it joins nobody.</summary>
        public double Slide;
        /// <summary>The finished three it belongs to (0: none): that one stays as it is, whatever comes to lie beside it.</summary>
        internal int three;
    }

    /// <summary>
    /// The road fight (2026-12-23, his "followed crusaders quest and build from it"), cut to its core the same evening (his "the
    /// core is boring and overcomplicated"). All of it: three heroes walk to the right and strike by themselves; every block is
    /// its hero's one skill, two or three joined are the same skill bigger; monsters walk up and strike; the last one is a giant.
    /// Plain rules, no Unity: the screen (Game/Screens/RoadScreen.cs) calls Step, reads the lists and empties Events.
    /// </summary>
    public sealed class RoadFight
    {
        const int Bow = 0, Fire = 1, Stone = 6;

        /// <summary>px between two heroes; px a second they walk, and how much faster they run while one holds a skill up; seconds
        /// between two blocks; places in the row.</summary>
        public const double Gap = 152, Pace = 165, Run = 2, Every = 1.05;
        /// <summary>px before the one in front: how near a group lets them come before it comes too, how far the farthest skill reaches.</summary>
        public const double Sight = 640, Far = 560;
        public const int Places = 9;

        // --- The three skills, for one, two and three joined ---

        /// <summary>Stone strikes the ground: how far it goes, how long they fly, how hard (times his might).</summary>
        static readonly double[] GroundFar = { 170, 340, Far }, GroundUp = { .5, .85, 1.35 }, GroundHits = { 1.6, 3.6, 7.8 };
        /// <summary>Fire throws a ball: how far from its middle it burns, how hard, how long it flies and how high.</summary>
        static readonly double[] BallWide = { 110, 180, 300 }, BallHits = { 3, 7.5, 16.25 }, BallTime = { .24, .30, .38 }, BallHigh = { 70, 105, 150 };
        /// <summary>Ranger shoots through all of them: how many arrows, how hard each.</summary>
        static readonly int[] Arrows = { 1, 3, 9 };
        static readonly double[] ArrowHits = { 2.75, 2.3, 1.85 };

        public readonly List<RoadUnit> Heroes = new List<RoadUnit>(), Foes = new List<RoadUnit>();
        public readonly List<RoadShot> Shots = new List<RoadShot>();
        public readonly List<RoadBlock> Row = new List<RoadBlock>();
        public readonly List<RoadEvent> Events = new List<RoadEvent>();
        public readonly RoadGroup[] Groups;
        /// <summary>The hero half of the blocks belong to.</summary>
        public readonly int Leader;
        public bool Won { get; private set; }
        public bool Lost { get; private set; }
        public double Time { get; private set; }
        /// <summary>Seconds the one in front stood still.</summary>
        public double Stood { get; private set; }
        /// <summary>Seconds until the next block comes, 0 to Every.</summary>
        public double NextBlock { get; private set; } = Every;
        public RoadUnit Boss { get; private set; }
        /// <summary>px at which the last group stands: the road's end.</summary>
        public double End => Groups[Groups.Length - 1].At;
        /// <summary>No damage (cheat).</summary>
        public bool Safe;
        /// <summary>How much each kind of monster took from the team: what to say when it is lost.</summary>
        public readonly double[] Took = new double[RoadKits.Foes.Length];

        readonly Random random;
        readonly List<int> pack = new List<int>();
        readonly Dictionary<int, int> groupOf = new Dictionary<int, int>();
        int ids = 1, woken;

        public RoadFight(RoadKit[] team = null, RoadGroup[] groups = null, int seed = 1, int leader = 1)
        {
            random = new Random(seed);
            Groups = groups ?? RoadKits.Wood;
            var kits = new List<RoadKit>(team ?? RoadKits.First);
            Leader = Math.Min(leader, kits.Count - 1);
            kits.Sort((a, b) => a.Place.CompareTo(b.Place));
            for (int i = 0; i < kits.Count; i++)
            {
                var k = kits[i];
                Heroes.Add(new RoadUnit
                {
                    Id = ids++, Seat = i, Kind = k.Kind, Kit = k, X = 300 - i * Gap, Wide = k.Wide, Hp = k.Hp, MaxHp = k.Hp, Might = k.Might,
                    Awake = true, Cool = .25 * i
                });
            }
            for (int g = 0; g < Groups.Length; g++)
                foreach (var (kind, behind, lane) in Groups[g].Who)
                {
                    var k = RoadKits.Foes[kind];
                    var f = new RoadUnit { Id = ids++, Kind = kind, Of = k, X = Groups[g].At + behind, Lane = lane, Wide = k.Wide, Hp = k.Hp, MaxHp = k.Hp, Might = k.Might, Cool = .2 };
                    Foes.Add(f);
                    groupOf[f.Id] = g;
                    if (k.Boss) Boss = f;
                }
            FirstRow();
        }

        // --- The row ---

        void FirstRow()
        {
            // Seven lie there from the first second, as in the video of Crusaders Quest he sent, three of the leader's joined. Behind
            // them is how three are made: the next one that comes is the leader's too, and taking out the one before it joins them.
            int a = Leader, b = (Leader + 1) % Heroes.Count, c = (Leader + 2) % Heroes.Count;
            Refill();
            foreach (int s in Heroes.Count < 3 ? new[] { a, a, a } : new[] { a, a, a, b, a, a, c })
            {
                if (Row.Count > 2) pack.Remove(s);
                Row.Add(new RoadBlock { Id = ids++, Seat = s });
            }
            Grown(Sizes());
            pack.Remove(a);
            pack.Add(a);
        }

        /// <summary>Twelve blocks, six of them the leader's, shuffled; dealt out before the next twelve come.</summary>
        void Refill()
        {
            for (int s = 0; s < Heroes.Count; s++)
            {
                if (Heroes[s].Down) continue;
                for (int i = 0; i < (s == Leader ? 6 : 3); i++) pack.Add(s);
            }
            for (int i = pack.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (pack[i], pack[j]) = (pack[j], pack[i]);
            }
        }

        void StepRow(double dt)
        {
            Settle(dt);
            if (Row.Count >= Places) { NextBlock = Math.Min(NextBlock, .35); return; }
            NextBlock -= dt;
            if (NextBlock > 0) return;
            NextBlock += Every;
            if (pack.Count == 0) Refill();
            if (pack.Count == 0) return;
            int seat = pack[pack.Count - 1];
            pack.RemoveAt(pack.Count - 1);
            // As long as its way to its place takes on the screen (RoadRow).
            var block = new RoadBlock { Id = ids++, Seat = seat, Slide = .30 + .034 * (Places - Row.Count) };
            Row.Add(block);
            Events.Add(new RoadEvent(RoadCue.Deal, block.Id));
        }

        /// <summary>A block that has come to its place joins there, not while it is still on its way.</summary>
        void Settle(double dt)
        {
            Dictionary<int, int> before = null;
            foreach (var b in Row)
            {
                if (b.Slide <= 0) continue;
                if (b.Slide > dt) { b.Slide -= dt; continue; }
                before ??= Sizes();
                b.Slide = 0;
            }
            if (before != null) Grown(before);
        }

        /// <summary>The piece this place in the row belongs to: neighbours of one hero, counted from the left, never more than three.</summary>
        public (int start, int size) PieceAt(int at)
        {
            int i = 0;
            while (i < Row.Count)
            {
                int n = 1;
                if (Row[i].three != 0) n = 3;
                else while (n < 3 && i + n < Row.Count && Row[i + n].Seat == Row[i].Seat && Row[i + n].three == 0 && Row[i + n].Slide <= 0 && Row[i].Slide <= 0) n++;
                if (at < i + n) return (i, n);
                i += n;
            }
            return (-1, 0);
        }

        public int IndexOf(int blockId)
        {
            for (int i = 0; i < Row.Count; i++) if (Row[i].Id == blockId) return i;
            return -1;
        }

        Dictionary<int, int> Sizes()
        {
            var r = new Dictionary<int, int>();
            for (int i = 0; i < Row.Count;)
            {
                int n = PieceAt(i).size;
                for (int j = i; j < i + n; j++) r[Row[j].Id] = n;
                i += n;
            }
            return r;
        }

        void Grown(Dictionary<int, int> before)
        {
            for (int i = 0; i < Row.Count;)
            {
                int n = PieceAt(i).size;
                if (n == 3 && Row[i].three == 0)
                {
                    int one = ids++;
                    for (int j = i; j < i + n; j++) Row[j].three = one;
                }
                if (n > 1)
                {
                    int old = 0;
                    for (int j = i; j < i + n; j++) old = Math.Max(old, before.TryGetValue(Row[j].Id, out int v) ? v : 1);
                    if (old < n) Events.Add(new RoadEvent(RoadCue.Grew, Row[i].Id, size: n));
                }
                i += n;
            }
        }

        /// <summary>Use the piece this block belongs to: its hero does his skill of that size, now, or right after the one he is
        /// doing. The size, or 0 if nothing happened.</summary>
        public int Play(int blockId)
        {
            int at = IndexOf(blockId);
            if (at < 0 || Won || Lost) return 0;
            var (start, size) = PieceAt(at);
            var h = Heroes[Row[start].Seat];
            if (h.Down) return 0;
            var before = Sizes();
            Row.RemoveRange(start, size);
            Grown(before);
            h.Next.Enqueue(size);
            return size;
        }

        // --- Time ---

        public void Step(double dt)
        {
            if (dt <= 0) return;
            int n = Math.Max(1, (int)Math.Ceiling(dt * 60 - 1e-6));
            for (int i = 0; i < n; i++) Tick(dt / n);
        }

        void Tick(double dt)
        {
            Time += dt;
            if (!Won && !Lost)
            {
                StepRow(dt);
                while (woken < Groups.Length && Groups[woken].At - Line < Sight) WakeGroup(woken);
            }
            foreach (var h in Heroes) StepHero(h, dt);
            foreach (var f in Foes) StepFoe(f, dt);
            StepShots(dt);
            if (Won || Lost) return;
            if (Boss != null ? Boss.Down : Foes.TrueForAll(f => f.Down))
            {
                Won = true;
                foreach (var f in Foes) if (!f.Down) Fall(f, -1);
                Events.Add(new RoadEvent(RoadCue.Won));
                return;
            }
            var front = Front;
            if (front == null)
            {
                Lost = true;
                Shots.Clear();
                Events.Add(new RoadEvent(RoadCue.Lost));
                return;
            }
            if (!front.Walking) Stood += dt;
        }

        /// <summary>The hero who walks in front: the first one still standing.</summary>
        public RoadUnit Front
        {
            get
            {
                foreach (var h in Heroes) if (!h.Down) return h;
                return null;
            }
        }

        /// <summary>The edge of the one in front: how far anybody strikes or shoots is counted from there. (`ahead`: only while Aim
        /// looks at where they will be when a held skill goes off.)</summary>
        double Line { get { var f = Front ?? Heroes[0]; return f.X + f.Wide + ahead; } }
        double ahead;

        void WakeGroup(int g)
        {
            for (int i = woken; i <= g; i++)
            {
                foreach (var f in Foes) if (groupOf[f.Id] == i) f.Awake = true;
                Events.Add(new RoadEvent(RoadCue.Wake, size: i, amount: i == Groups.Length - 1 ? 1 : 0));
            }
            woken = Math.Max(woken, g + 1);
        }

        // --- Heroes ---

        void StepHero(RoadUnit h, double dt)
        {
            h.Walking = false;
            if (h.Down) return;
            h.Cool -= dt;
            if (h.Doing != RoadAct.None)
            {
                h.T += dt;
                if (!h.Struck && h.T >= h.Wind)
                {
                    h.Struck = true;
                    if (h.Doing == RoadAct.Skill) Cast(h, h.Size); else OwnBlow(h);
                }
                if (h.T >= h.Wind + h.Tail) h.Doing = RoadAct.None;
            }
            // A click goes before everything: it cuts his own blow short and follows close on the skill before it. With nobody near
            // enough he holds it up, and they run.
            bool next = h.Next.Count > 0 && (h.Doing != RoadAct.Skill || h.Struck && h.T >= h.Wind + h.Tail * .4) && !Won;
            h.Holds = next && Nearest(Line, h.Kit.Let) == null;
            if (next && !h.Holds)
            {
                int size = h.Next.Dequeue();
                Begin(h, RoadAct.Skill, size == 3 ? .18 : .12, size == 3 ? .46 : .32);
                h.Size = size;
                h.Cool = Math.Max(h.Cool, .35);
                Events.Add(new RoadEvent(RoadCue.Skill, h.Id, h.X, size));
            }
            if (h.Doing == RoadAct.None && h.Cool <= 0 && !Won && Nearest(Line, h.Kit.Reach) != null)
            {
                Begin(h, RoadAct.Blow, h.Kit.Shoots ? .18 : .22, .28);
                h.Cool = h.Kit.Every;
            }
            Walk(h, dt);
        }

        static void Begin(RoadUnit u, RoadAct act, double wind, double tail)
        {
            u.Doing = act;
            u.T = 0;
            u.Wind = wind;
            u.Tail = tail;
            u.Struck = false;
            u.Size = 0;
        }

        void Walk(RoadUnit h, double dt)
        {
            var front = Front;
            double to, pace = Pace * (Heroes.Exists(o => o.Holds) ? Run : 1);
            if (h == front)
            {
                if (h.Doing != RoadAct.None && !h.Kit.Shoots || h.Doing == RoadAct.Skill) return;
                var foe = Nearest(h.X + h.Wide, 1e9);
                // The one in front goes up to them; a shooter left alone in front stops where he can shoot.
                to = foe != null ? foe.X - foe.Wide - h.Wide - (h.Kit.Shoots ? h.Kit.Reach - 30 : 26) : Won ? h.X + 1000 : End;
                if (to < h.X + 1) return;
            }
            else
            {
                // They float: the ones behind keep up while they cast.
                int behind = 0;
                foreach (var o in Heroes) { if (o == h) break; if (!o.Down) behind++; }
                to = front.X - Gap * behind;
                if (to - h.X > 12) pace *= 1.35;
                else if (to - h.X < 1) return;
            }
            double step = Math.Min(to - h.X, pace * dt);
            h.X += step;
            h.Walked += step;
            h.Walking = step > 1e-6;
        }

        /// <summary>The monster nearest to `x` that still stands, awake or not, at most `reach` px ahead.</summary>
        RoadUnit Nearest(double x, double reach)
        {
            RoadUnit best = null;
            foreach (var f in Foes)
                if (!f.Down && f.X - f.Wide - x <= reach && (best == null || f.X - f.Wide < best.X - best.Wide)) best = f;
            return best;
        }

        /// <summary>All of them at most so far before the one in front, nearest first.</summary>
        List<RoadUnit> Within(double reach)
        {
            double line = Line;
            var r = Foes.FindAll(f => !f.Down && f.X - f.Wide - line <= reach);
            r.Sort((a, b) => a.X.CompareTo(b.X));
            return r;
        }

        void OwnBlow(RoadUnit h)
        {
            var t = Nearest(Line, h.Kit.Reach + 60);
            Events.Add(new RoadEvent(RoadCue.Blow, h.Id, t?.X ?? h.X + 100));
            if (t == null) return;
            if (h.Kind == Stone)
            {
                int n = 0;
                foreach (var f in Within(h.Kit.Reach + 30)) if (n++ < 2) { Hurt(f, h.Might, h.Seat, 0); f.Shove += 16 / f.Of.Weight; }
            }
            else if (h.Kind == Fire) Lob(h, RoadLook.Spark, 0, Lead(t, .3), .3, 60, h.Might, 62);
            else
            {
                double far = Math.Abs(t.X - h.X);
                Lob(h, RoadLook.Arrow, 0, t.X, .14 + far / 1900, 20 + far * .06, h.Might, 0).aim = t;
            }
        }

        // --- What a block does ---

        void Cast(RoadUnit h, int size)
        {
            int n = size - 1;
            Events.Add(new RoadEvent(RoadCue.Act, h.Id, h.X + h.Wide, size));
            if (h.Kind == Stone)
            {
                foreach (var f in Within(GroundFar[n]))
                {
                    Hurt(f, h.Might * GroundHits[n], h.Seat, size);
                    if (!f.Down) Throw(f, GroundUp[n], 60 + 50 * size);
                }
            }
            else if (h.Kind == Fire) Lob(h, RoadLook.FireBall, size, Thickest(BallWide[n], BallTime[n]), BallTime[n], BallHigh[n], h.Might * BallHits[n], BallWide[n]);
            else
                for (int i = 0; i < Arrows[n]; i++)
                {
                    double y = 82 + (n == 0 ? 0 : i * 37 % 84 - 34);
                    Shots.Add(new RoadShot
                    {
                        Id = ids++, By = h.Seat, Look = RoadLook.LongArrow, Size = size, Flat = true, Speed = 1750, Power = h.Might * ArrowHits[n], Wait = i * .07,
                        X = h.X + h.Wide, X0 = h.X + h.Wide, Y = y, Y0 = y, X1 = Line + Far + 60
                    });
                }
        }

        /// <summary>Where a ball so wide burns the most, `seconds` from now.</summary>
        double Thickest(double wide, double seconds)
        {
            var all = Within(Far - 100);
            double best = Line + 260, most = 0;
            foreach (var c in all)
            {
                double sum = 0, mid = 0, at = Lead(c, seconds);
                foreach (var f in all)
                {
                    double x = Lead(f, seconds);
                    if (Math.Abs(x - at) - f.Wide > wide) continue;
                    sum++;
                    mid += x;
                }
                if (sum > most) { most = sum; best = mid / sum; }
            }
            return best;
        }

        /// <summary>Whom this block's piece would hit if it were used now (their ids).</summary>
        public List<int> Aim(int blockId)
        {
            var ids = new List<int>();
            int at = IndexOf(blockId);
            if (at < 0) return ids;
            var (start, size) = PieceAt(at);
            var h = Heroes[Row[start].Seat];
            var first = Nearest(Line, 1e9);
            if (h.Down || first == null) return ids;
            // With nobody near they run first: look from where he will let go.
            ahead = Math.Max(0, first.X - first.Wide - Line - h.Kit.Let);
            List<RoadUnit> hit;
            if (h.Kind == Stone) hit = Within(GroundFar[size - 1]);
            else if (h.Kind == Fire)
            {
                double x = Thickest(BallWide[size - 1], BallTime[size - 1]);
                hit = Foes.FindAll(f => !f.Down && Math.Abs(f.X - x) - f.Wide <= BallWide[size - 1]);
            }
            else hit = Within(Far);
            ahead = 0;
            foreach (var f in hit) ids.Add(f.Id);
            return ids;
        }

        // --- Monsters: they walk up and strike ---

        void StepFoe(RoadUnit f, double dt)
        {
            f.Walking = false;
            if (f.Down) return;
            Slide(f, dt);
            if (f.Air > 0) { f.Air = Math.Max(0, f.Air - dt); return; }
            if (!f.Awake || Won || Lost) return;
            var t = Front;
            if (t == null) return;
            f.Cool -= dt;
            double gap = f.X - f.Wide - t.X - t.Wide;
            if (f.Doing != RoadAct.None)
            {
                f.T += dt;
                if (!f.Struck && f.T >= f.Wind)
                {
                    f.Struck = true;
                    Events.Add(new RoadEvent(RoadCue.Blow, f.Id, t.X));
                    // Raised at one who has fallen since: it goes into the empty air.
                    if (gap <= f.Of.Reach + 130)
                    {
                        if (!Safe) Took[f.Kind] += Math.Min(f.Might, t.Hp);
                        Hurt(t, f.Might, -1, 0);
                    }
                }
                if (f.T >= f.Wind + f.Tail) f.Doing = RoadAct.None;
                return;
            }
            // Whoever comes later stands a little behind the ones already there and strikes from there: nobody waits for a turn.
            int before = 0;
            foreach (var o in Foes) if (o != f && !o.Down && o.Awake && o.Air <= 0 && (o.X < f.X || o.X == f.X && o.Id < f.Id)) before++;
            double stop = f.Of.Reach + Math.Min(before, 5) * 22;
            if (gap > stop)
            {
                double step = Math.Min(gap - stop, f.Of.Speed * dt);
                f.X -= step;
                f.Walked += step;
                f.Walking = step > 1e-6;
                if (gap - stop > 14) return;
            }
            if (f.Cool > 0) return;
            Begin(f, RoadAct.Blow, f.Of.Wind, .3);
            f.Cool = f.Of.Every;
        }

        // --- Blows ---

        public RoadUnit Unit(int id)
        {
            foreach (var h in Heroes) if (h.Id == id) return h;
            foreach (var f in Foes) if (f.Id == id) return f;
            return null;
        }

        void Hurt(RoadUnit to, double amount, int by, int size)
        {
            if (to.Down || amount <= 0 || !to.Foe && (Safe || Won)) return;
            if (by >= 0) Heroes[by].Dealt += Math.Min(amount, to.Hp);
            to.Hp -= amount;
            // Struck from afar: the whole group comes.
            if (to.Foe && !to.Awake) WakeGroup(groupOf[to.Id]);
            Events.Add(new RoadEvent(RoadCue.Hurt, to.Id, to.X, size, amount, by));
            if (to.Hp <= 0) Fall(to, by);
        }

        void Fall(RoadUnit u, int by)
        {
            u.Hp = 0;
            u.Down = true;
            u.Doing = RoadAct.None;
            u.Holds = false;
            u.Next.Clear();
            Events.Add(new RoadEvent(RoadCue.Fall, u.Id, u.X, by: by));
            if (u.Foe) return;
            // His blocks leave the row, and none of his comes any more.
            pack.RemoveAll(s => s == u.Seat);
            var before = Sizes();
            Row.RemoveAll(b => b.Seat == u.Seat);
            Grown(before);
        }

        /// <summary>Thrown up and back: it can do nothing until it is down again. The heavier, the less.</summary>
        void Throw(RoadUnit f, double seconds, double px)
        {
            f.Shove += px / f.Of.Weight;
            f.Doing = RoadAct.None;
            f.Cool = Math.Max(f.Cool, .4);
            if (f.Air <= 0) f.Air = f.AirOf = seconds / Math.Sqrt(f.Of.Weight);
        }

        static void Slide(RoadUnit u, double dt)
        {
            if (Math.Abs(u.Shove) < .5) { u.Shove = 0; return; }
            // In the air it goes as far as the flight takes.
            double go = u.Shove * (1 - Math.Exp(-dt * (u.Air > 0 ? 4.5 : 9)));
            u.X += go;
            u.Shove -= go;
        }

        // --- What flies ---

        static double Lead(RoadUnit t, double seconds) => t.X + t.Shove - (t.Awake && t.Air <= 0 && t.Walking ? t.Of.Speed * seconds : 0);

        RoadShot Lob(RoadUnit h, RoadLook look, int size, double to, double seconds, double high, double power, double radius)
        {
            var s = new RoadShot
            {
                Id = ids++, By = h.Seat, Look = look, Size = size, X0 = h.X + h.Wide, Y0 = 100, X = h.X + h.Wide, Y = 100, X1 = to, High = high, Time = seconds,
                Power = power, Radius = radius
            };
            Shots.Add(s);
            return s;
        }

        void StepShots(double dt)
        {
            for (int i = 0; i < Shots.Count; i++)
            {
                var s = Shots[i];
                if (s.Wait > 0) { s.Wait -= dt; continue; }
                if (s.Flat)
                {
                    double from = s.X;
                    s.X += s.Speed * dt;
                    foreach (var f in Foes)
                    {
                        if (f.Down || f.X - f.Wide * .6 > s.X || f.X + f.Wide < from || !s.struck.Add(f.Id)) continue;
                        Hurt(f, s.Power, s.By, s.Size);
                        f.Shove += 14 / f.Of.Weight;
                    }
                    if (s.X >= s.X1) Shots.RemoveAt(i--);
                    continue;
                }
                if (s.aim != null && !s.aim.Down)
                {
                    s.X1 = s.aim.X;
                    s.Y1 = s.aim.High + s.aim.Of.Tall * .42;
                }
                s.T += dt;
                double u = Math.Min(1, s.T / s.Time);
                s.X = s.X0 + (s.X1 - s.X0) * u;
                s.Y = s.Y0 * (1 - u) + s.Y1 * u + s.High * 4 * u * (1 - u);
                if (u < 1) continue;
                Shots.RemoveAt(i--);
                Events.Add(new RoadEvent(RoadCue.Land, s.Id, s.X1, s.Size, s.Y1, s.By, s.Look));
                if (s.aim != null) { Hurt(s.aim, s.Power, s.By, s.Size); continue; }
                foreach (var f in Foes)
                {
                    if (f.Down || Math.Abs(f.X - s.X1) - f.Wide > s.Radius) continue;
                    Hurt(f, s.Power, s.By, s.Size);
                    // Away from the middle of it.
                    if (!f.Down && s.Size > 1) f.Shove += (f.X >= s.X1 ? 30 : -12) * s.Size / f.Of.Weight;
                }
            }
        }
    }
}
