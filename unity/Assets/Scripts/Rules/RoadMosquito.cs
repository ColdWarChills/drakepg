using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>A block of the mosquito's while it goes off: one sting after the other, each at somebody.</summary>
    public sealed class RoadFlurry
    {
        public int Id, By, Size;
        /// <summary>With his straw (RoadStraw.cs); his round block, a whole swarm of him.</summary>
        public bool Straw, Swarm;
        /// <summary>Seconds since the press, seconds it takes.</summary>
        public double T, Time;
        /// <summary>So many have landed; a swarm: of this round, and which one that is.</summary>
        public int Done, Turn;
        /// <summary>Whom each of them is for, in this order (a swarm: in this round).</summary>
        internal List<RoadUnit> at;
        /// <summary>Whom he has stung last.</summary>
        internal RoadUnit last;
        /// <summary>Which press of the fight it is (RoadLlama.cs).</summary>
        internal int press;
        /// <summary>Those who had one for nothing: if they are gone by then, that one is not for anybody else.</summary>
        internal readonly HashSet<int> free = new HashSet<int>();
        /// <summary>Who could not hit back when it was pressed: that counts for all of it. Whom it has struck already: only the first sting on each is the press.</summary>
        internal readonly HashSet<int> held = new HashSet<int>(), had = new HashSet<int>();
        internal double power, gives, got;

        public int Many => at.Count;
        /// <summary>Whom the next one is for (null: that was the last). Whoever is down by now he flies past.</summary>
        public RoadUnit Next
        {
            get
            {
                for (int i = Done; i < at.Count; i++) if (!at[i].Down) return at[i];
                return null;
            }
        }
    }

    public sealed partial class RoadUnit
    {
        /// <summary>The mosquito: what he has drunk and has no need of himself.</summary>
        public double Carries;
        /// <summary>So much he can carry, and how full he is, 0 to 1.</summary>
        public double CarriesMost => Foe || Kind != RoadFight.Mosquito ? 0 : MaxHp * RoadFight.BellyPart;
        public double Full => CarriesMost > 0 ? Math.Min(1, Carries / CarriesMost) : 0;
        /// <summary>A monster: so many seconds more it has to scratch itself, of. Until then it neither walks nor bites, and a block of one of the others hits it twice as hard there.</summary>
        public double Itches, ItchesOf;
        /// <summary>Its blow has just been stopped: so many seconds more it reels, and by whom (his number in the team).</summary>
        public double Reels;
        internal int reelBy = -1;
        /// <summary>The mosquito: whom he is flying at by himself; whom he stung last.</summary>
        internal RoadUnit goal;
        internal int stung;
        /// <summary>A monster: who struck or threw it last (his number in the team).</summary>
        internal int lastBy = -1;
    }

    /// <summary>
    /// The mosquito (2026-12-27, the designer's "it's often about the combination. Also I'd like one speedy hero, with life steal on hits"): a fencer who flies from one
    /// to the next, twice as fast as anybody else. Every sting of his gives health: first to himself, what he has no need of goes into his belly, and from there to
    /// whoever of the three has the smallest share of his left.
    /// One rule makes him somebody for a team: WHOEVER CANNOT HIT BACK IS FREE. A block of his stings every one of those in sight once, on top of all its other stings, and a small
    /// one is empty at that, a raccoon at three. By himself he is with them at once and before all others, twice as fast, and every sting there is twice as hard. He holds nobody
    /// himself: in Frost's ice, on Ram's hook, thrown up by Stone's wall they are the others' work, and so is a big one that reels because its blow has just been stopped.
    ///  - He breaks no ring: somebody else has to (or his own card of the seventh level, "Slap"). And whoever scratches himself because of him ("Itch") is not free for him: that is
    ///    for the others, whose blocks hit twice as hard there. He must never be his own partner.
    ///  - Whoever beats another one up for the hyena, or beats on his box, belongs to the hyena: the mosquito leaves those for the end.
    ///  - Whom a block is about is settled at the press (Pricked): what lights up before it is what it stings. He flies through them once, from the nearest to the farthest, on the
    ///    round deck once all the way round (Flight).
    /// </summary>
    public sealed partial class RoadFight
    {
        public const int Mosquito = 12;

        /// <summary>So many stings with one, two and three joined, in so many seconds, that hard, times his might; what each gives, times his might. Every one more than that (those who
        /// are free, "Still thirsty") takes so many seconds, up to so many in all.</summary>
        static readonly int[] StingMany = { 5, 12, 26 };
        static readonly double[] StingTime = { .22, .32, .46 };
        const double StingHits = 1.5, StingGives = .75, StingMore = .016, StingLongest = .7;
        /// <summary>His round block: so many times through everybody in sight, in so many seconds, that hard each time.</summary>
        public const int SwarmTurns = 4;
        const double SwarmTime = 1, SwarmHits = 5;
        /// <summary>By himself: so long he is on his way to the next one at most, and stays with it; never more often than so many seconds apart, whatever makes him faster.</summary>
        const double DartIn = .1, DartStays = .12, DartLeast = .11;
        /// <summary>So many stings of a block a raccoon that cannot hit back has in it.</summary>
        const int Swigs = 3;
        /// <summary>So much of his own health he can carry in his belly; he gives of it when that is so much of a full one, never sooner than so many seconds after the last time.
        /// Whoever is nearly down gets less than that too.</summary>
        internal const double BellyPart = .5;
        const double PourFrom = .3, PourBadly = .15, PourEvery = .6, YardHolds = .55;
        /// <summary>"Itch": so long whoever a single block has stung scratches himself. "Still thirsty": one sting more for each it empties, so many times as many at most.</summary>
        public const double ItchTime = 1.2;
        const int ThirstMost = 2;
        /// <summary>"Slap": the part of its whole health it knocks off itself. "Drinks for all": seconds after two and three joined; how often what the others have drunk is
        /// given to them.</summary>
        const double SlapPart = .25, TreatEvery = .3;
        /// <summary>So long whoever strikes a heavy blow reels when it is stopped: it does nothing in that time anyway.</summary>
        internal const double ReelTime = .9;
        static readonly double[] TreatTime = { 0, 3.5, 5 };

        /// <summary>He is among the three (null: he is not).</summary>
        readonly RoadUnit mosquito;
        /// <summary>His blocks that are going off now.</summary>
        public readonly List<RoadFlurry> Flurries = new List<RoadFlurry>();
        /// <summary>Seconds left in which every hit of all three gives health.</summary>
        public double Treat { get; private set; }
        /// <summary>How much health he has drunk so far, and how much of it went to the others; how many he has emptied with one sting; slaps.</summary>
        public double Drunk { get; private set; }
        public double Shared { get; private set; }
        public int Emptied { get; private set; }
        public int Slapped { get; private set; }

        // Until he can give again; a block has just ended (its size): what he has goes out now. What the others have drunk and not got yet; when they get it.
        double pour, treats;
        int pours;
        readonly double[] owed = new double[RoadKits.All.Length];
        // A sting after the first one of the same press: it topples no coat and bursts no Toad a second time.
        bool pricks;
        /// <summary>Somebody he gets to by himself cannot hit back.</summary>
        internal bool feasts;

        /// <summary>So many stings a block of one to three joined has, with this weapon; what one gives; how long all three drink after it.</summary>
        public static int Pricks(int size, int arm) => (arm == 1 ? DrinkMany : StingMany)[Math.Min(size, 3) - 1];
        public static double Gives(int arm, double might) => might * (arm == 1 ? DrinkGives : StingGives);
        public static double Treats(int size) => TreatTime[Math.Min(size, 3) - 1];

        // --- Whoever cannot hit back ---

        /// <summary>It cannot hit back now: in ice, dizzy or on a hook, flat, nailed down, in the air, on its back, on its nose, with a bell over its head; or its blow has just been stopped; or it is
        /// busy with its own: in a heap, made a fool of, turned the wrong way. (A ring that closes all the same is a blow to come. And whoever only scratches himself, that is his own
        /// doing.)</summary>
        public static bool Helpless(RoadUnit f) => !f.Down && (f.Air > 0 || f.Trip > 0 || Pinned(f));
        /// <summary>By more than being in the air or tripped up: that is all the llama's thread does.</summary>
        static bool Pinned(RoadUnit f) => f.Ice > 0 || f.Flat > 0 || f.Daze > 0 || f.hook != null || f.line != null || f.Nailed > 0 || f.OnBack > 0 || f.Hooded > 0
            || (!f.Big || f.Struck) && (f.Reels > 0 || Busy(f) || f.Fooled > 0 || f.Wrong > 0);

        /// <summary>"Itch": a block of one of the others finds the spot where he has stung it.</summary>
        bool Sore(RoadUnit f, int by, int size) => f.Itches > 0 && size > 0 && by >= 0 && Heroes[by] != mosquito;
        /// <summary>So many times as much it feels of this blow: twice in ice, and twice where it itches, never both.</summary>
        double Tender(RoadUnit f, int by, int size) => f.Ice > 0 || Sore(f, by, size) ? 2 : 1;

        /// <summary>Whose doing that is: his number in the team, -1: nobody's but its own or the mosquito's.</summary>
        int Holder(RoadUnit f)
        {
            int Seat(int kind) => Heroes.FindIndex(h => h.Kind == kind);
            int by = f.Ice > 0 || f.line != null ? Seat(Frost) : f.Flat > 0 || f.Hooded > 0 ? Seat(Hare) : f.hook != null || f.Daze > 0 && Seat(Ram) >= 0 ? Seat(Ram) : f.Nailed > 0 ? Seat(Bow) : f.Trip > 0 ? f.tripBy
                : Busy(f) || f.Fooled > 0 ? Seat(Hyena) : f.Wrong > 0 ? f.wrongBy : f.Reels > 0 ? f.reelBy : f.lastBy;
            return by >= 0 && Heroes[by] != mosquito ? by : -1;
        }

        /// <summary>Who of the others holds some of them with a single block of his (his number in the team), -1: nobody does. A new mosquito's first row begins with it.</summary>
        int Held()
        {
            // The longest first. (Frost's rod slams them, Ram's horns throw them about, Stone's hammer and pan hold nobody he could sting.)
            foreach (int kind in new[] { Frost, Ram, Hyena, Stone })
            {
                int i = Heroes.FindIndex(h => h.Kind == kind && (kind == Hyena || h.Arm == (kind == Ram ? 1 : 0) || kind == Stone && h.Arm == 3));
                if (i >= 0) return i;
            }
            return -1;
        }

        /// <summary>He can get at it.</summary>
        static bool Stingable(RoadUnit f) => !f.Down && !f.Aloft && !f.doomed && f.Eaten == null && f.Rolls <= 0 && f.Topples <= 0 && f.line == null;

        // --- By himself ---

        /// <summary>So many times as fast as usual somebody strikes by himself now.</summary>
        double Hands(RoadUnit h) => (Sap > 0 ? 2 : 1) * (Stop.Fast ? FastHands : 1) * (h == mosquito && feasts ? 2 : 1);

        /// <summary>By himself: he looks for the next one, and as soon as one cannot hit back he is there, whatever he was about to do.</summary>
        void Hunts(RoadUnit h, double dt)
        {
            var next = Won || Lost ? null : Nips(h, h.Kit.Reach);
            bool easy = next != null && Helpless(next);
            if (easy && !feasts)
            {
                h.Cool = Math.Min(h.Cool, 0);
                if (h.Doing == RoadAct.Blow && h.Struck) h.Doing = RoadAct.None;
            }
            feasts = easy;
            h.Cool -= Hands(h) * dt;
            if (next != null && h.Doing == RoadAct.None && h.Cool <= 0) Darts(h, next);
        }

        /// <summary>Whom he stings next by himself: the nearest who cannot hit back, else the nearest of them all; never the same one twice running while there is another.</summary>
        RoadUnit Nips(RoadUnit h, double reach)
        {
            if (Yard) reach = Math.Min(reach, YardSees);
            RoadUnit best = null, same = null;
            double near = double.MaxValue;
            bool easy = false;
            foreach (var f in Foes)
            {
                if (!Stingable(f) || f.X - f.Wide - Line > reach + Hidden(f.Turn)) continue;
                bool held = Helpless(f);
                if (easy && !held) continue;
                if (held && !easy) { easy = true; best = same = null; near = double.MaxValue; }
                if (f.Id == h.stung) { same = f; continue; }
                double far = (Around ? Length(f.Gx - Start - h.SpotX, f.Gz - h.SpotZ) : f.X) - f.Wide;
                if (far >= near) continue;
                near = far;
                best = f;
            }
            return best ?? same;
        }

        /// <summary>He sets out for this one: there in a blink.</summary>
        void Darts(RoadUnit h, RoadUnit to)
        {
            double every = Math.Max(DartLeast, h.Kit.Every / Hands(h));
            Begin(h, RoadAct.Blow, Math.Min(DartIn, every * .42), Math.Min(DartStays, every * .48));
            h.Cool = Math.Max(h.Kit.Every, DartLeast * Hands(h));
            h.goal = to;
            Events.Add(new RoadEvent(RoadCue.Darts, h.Id, to.Gx, Helpless(to) ? 1 : 0, to.Id, h.Seat, z: to.Gz));
        }

        /// <summary>And there he is.</summary>
        void Nip(RoadUnit h)
        {
            var f = h.goal != null && Stingable(h.goal) ? h.goal : Nips(h, h.Kit.Reach + 60);
            h.goal = null;
            if (f == null) return;
            Face(h, f.Gx, f.Gz);
            h.stung = f.Id;
            Sting(h, f, 0, h.Might, h.Might * StingGives, Helpless(f), RoadLook.Sting, 0);
        }

        /// <summary>Neither one of the crowd nor a big one: a raccoon by itself.</summary>
        static bool Swigged(RoadUnit f) => !f.Of.Small && !Heavy(f) && f.Stack <= 1;

        /// <summary>One sting lands. `held`: this one cannot hit back; `of`: which block of his it belongs to, 0: none.</summary>
        /// <returns>What he has drunk from it that he had need of himself.</returns>
        double Sting(RoadUnit h, RoadUnit f, int size, double power, double gives, bool held, RoadLook look, int of, int pulls = 0)
        {
            // (What is in ice feels twice as much of everything: that is the double for him as well, or it would be four times as much.)
            double feels = Part(f, h.Seat) * (f.Ice > 0 ? 2 : 1);
            bool block = held && size > 0;
            if (held && f.Ice <= 0) power *= 2;
            if (block && f.Of.Small) { power = Math.Max(power, f.Hp / feels); Emptied++; }
            else if (block && Swigged(f)) power = Math.Max(power, f.MaxHp / Swigs / feels);
            Events.Add(new RoadEvent(RoadCue.Stung, f.Id, f.Gx, size, held ? 1 : 0, h.Seat, look, z: f.Gz, block: of));
            Hurt(f, power, h.Seat, size, pulls: pulls);
            return Swallows(h, gives);
        }

        // --- What he drinks ---

        /// <summary>First himself; what he has no need of goes into his belly.</summary>
        double Swallows(RoadUnit h, double much)
        {
            if (h.Down) return 0;
            // (On the heroes' page nobody loses any: there it all goes into his belly, and one sees it go down again.)
            double own = Yard ? 0 : Math.Min(much, h.MaxHp - h.Hp);
            h.Hp += own;
            h.Healed += own;
            Drunk += much;
            h.Carries = Math.Min(h.CarriesMost, h.Carries + much - own);
            return own;
        }

        /// <summary>Out of his belly to whoever of the three has the smallest share of his health left: in gulps one can see, right after a block at once.</summary>
        void StepBelly(RoadUnit h, double dt)
        {
            pour -= dt;
            if (h.Carries <= 0 || pour > 0 || Flurries.Count > 0) return;
            if (Yard)
            {
                // There he keeps it himself, a moment after his block or when he is as good as full, and one reads how much it was.
                if (pours == 0 && h.Full < .9) return;
                if (pours > 0) { pour = YardHolds; pours = -pours; return; }
                Events.Add(new RoadEvent(RoadCue.Fed, h.Id, h.Gx, -pours, h.Carries, h.Seat, z: h.Gz));
                h.Carries = pours = 0;
                return;
            }
            RoadUnit to = null;
            foreach (var o in Heroes) if (!o.Down && o.Hp < o.MaxHp && (to == null || o.Hp / o.MaxHp < to.Hp / to.MaxHp)) to = o;
            if (to == null) { pours = 0; return; }
            double got = Math.Min(h.Carries, to.MaxHp - to.Hp);
            if (got < h.CarriesMost * (pours > 0 || to.Hp < to.MaxHp * NearlyDown ? PourBadly : PourFrom)) return;
            h.Carries -= got;
            to.Hp += got;
            h.Healed += got;
            if (to != h) Shared += got;
            pour = PourEvery;
            Events.Add(new RoadEvent(RoadCue.Fed, to.Id, to.Gx, pours, got, h.Seat, z: to.Gz));
            pours = 0;
        }

        // --- His block ---

        /// <summary>The arrows that will fell it are on their way already: it needs none of his (Needs).</summary>
        const int Spoken = int.MaxValue;

        /// <summary>So many stings it takes until this one is down: with three joined the first bursts a full Toad and topples a coat, one block takes one raccoon out of it.</summary>
        int Needs(RoadUnit h, RoadUnit f, int size, double power, bool held)
        {
            if (size >= 3 && (f.Swollen || f.Stack > 1)) return 1;
            double hp = f.Hp - f.meant, each = power * Part(f, h.Seat) * (held || f.Ice > 0 ? 2 : 1);
            if (hp <= 0) return Spoken;
            if (held && f.Of.Small) return 1;
            if (held && Swigged(f)) return Math.Min((int)Math.Ceiling(hp / each - 1e-6), (int)Math.Ceiling(hp / (f.MaxHp / Swigs) - 1e-6));
            int first = 0;
            if (f.Stack > 1) { first = 1; hp = Math.Min(hp - each, Math.Max(0, f.Stack - size) * f.MaxHp / f.Of.Coat); }
            return first + (hp <= 1e-6 ? 0 : (int)Math.Ceiling(hp / each - 1e-6));
        }

        /// <summary>Whom a block with so many stings is about, one after the other as he flies. Whoever cannot hit back gets one for nothing (`free`). All the others are for whoever is
        /// down with the fewest, those who cannot hit back first; what is left over goes into the one with the most health. Whoever is in the hyena's heap already comes last: it
        /// has something to do there, and falls anyway.
        /// `held`: who could not hit back when it was pressed; `but`: whom others of them are for already; `free` null: nothing is for nothing any more.</summary>
        List<RoadUnit> Pricked(RoadUnit h, int size, int many, double power, HashSet<int> held, List<RoadUnit> but, HashSet<int> free)
        {
            var go = new List<RoadUnit>();
            var all = Seen().FindAll(f => Stingable(f) && (but == null || !but.Contains(f)));
            bool Easy(RoadUnit f) => Helpless(f) || held != null && held.Contains(f.Id);
            // "Still thirsty": one more for each it empties.
            int most = h.Pick == 2 && size > 1 && size < Round ? many * ThirstMost : many;
            if (free != null)
                foreach (var f in all)
                {
                    if (!Easy(f) || f.brawl != null) continue;
                    go.Add(f);
                    free.Add(f.Id);
                    if (f.Of.Small && many < most) many++;
                }
            int given = go.Count;
            many += given;
            most += given;
            var left = all.FindAll(f => !(f.Of.Small && go.Contains(f)));
            // "Itch": a single block stings as many different ones as it can, whoever does not scratch himself yet first.
            if (h.Pick == 1 && size == 1)
            {
                foreach (var f in left) if (go.Count < many && Scratchy(f) && f.Itches <= 0 && !go.Contains(f)) go.Add(f);
                foreach (var f in left) if (go.Count < many && !go.Contains(f)) go.Add(f);
            }
            if (go.Count >= many || left.Count == 0) return Flight(go);
            var need = new Dictionary<RoadUnit, int>();
            foreach (var f in left) need[f] = Needs(h, f, size, power, Easy(f)) - (go.Contains(f) ? 1 : 0);
            left.RemoveAll(f => need[f] <= 0);
            // (All of them fall at what they have already: the rest is for whoever comes out of them.)
            if (left.Count == 0) { while (go.Count < many) go.Add(all[0]); return Flight(go); }
            left.Sort((a, b) =>
            {
                int c = (a.brawl != null).CompareTo(b.brawl != null);
                // (Whom arrows on their way will fell comes after all the others, held or not.)
                if (c == 0) c = (a.Hp - a.meant <= 0).CompareTo(b.Hp - b.meant <= 0);
                if (c == 0) c = Easy(b).CompareTo(Easy(a));
                if (c == 0) c = need[a].CompareTo(need[b]);
                if (c == 0) c = (a.X - a.Wide).CompareTo(b.X - b.Wide);
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });
            var share = new int[left.Count];
            int sum = go.Count;
            for (int i = 0; i < left.Count && sum < many; i++)
            {
                share[i] = Math.Min(need[left[i]], many - sum);
                sum += share[i];
                if (share[i] == need[left[i]] && many < most) many++;
            }
            if (sum < many)
            {
                int big = 0;
                for (int i = 1; i < left.Count; i++) if (left[i].Hp > left[big].Hp) big = i;
                share[big] += many - sum;
            }
            for (int i = 0; i < left.Count; i++) for (; share[i] > 0; share[i]--) go.Add(left[i]);
            return Flight(go);
        }

        /// <summary>The way he flies: once through them all, whoever gets several has them one after the other. On the road from the nearest to the farthest; on the round deck from the
        /// nearest once all the way round the three. `from`: he is on his way already, at that one: from there on to the farthest, and whoever is behind him on the way back.</summary>
        List<RoadUnit> Flight(List<RoadUnit> go, RoadUnit from = null)
        {
            if (go.Count < 2) return go;
            var first = from ?? go[0];
            if (from == null) foreach (var f in go) if (f.X - f.Wide < first.X - first.Wide || f.X - f.Wide == first.X - first.Wide && f.Id < first.Id) first = f;
            double Far(RoadUnit f)
            {
                if (f == first) return -1;
                if (Around) return (Turned(f.Turn - first.Turn) + Math.PI * 2) % (Math.PI * 2);
                double on = f.X - f.Wide - (first.X - first.Wide);
                return on >= 0 ? on : 1e6 - on;
            }
            go.Sort((a, b) => { int c = Far(a).CompareTo(Far(b)); return c != 0 ? c : a.Id.CompareTo(b.Id); });
            return go;
        }

        /// <summary>For the preview: everybody a block of his this big would sting now.</summary>
        List<RoadUnit> Pricked(RoadUnit h, int size)
        {
            if (size >= Round) return Seen().FindAll(Stingable);
            var hit = new List<RoadUnit>();
            if (Baits(h, size)) hit.Add(Closing);
            foreach (var f in Targets(h, size, Pricks(size, h.Arm), h.Might * (h.Arm == 1 ? DrinkHits : StingHits), null, null, new HashSet<int>())) if (!hit.Contains(f)) hit.Add(f);
            return hit;
        }

        List<RoadUnit> Targets(RoadUnit h, int size, int many, double power, HashSet<int> held, List<RoadUnit> but, HashSet<int> free) =>
            h.Arm == 1 ? Drains(h, size, many, power, held, but) : Pricked(h, size, many, power, held, but, free);

        /// <summary>A block of his is pressed: the first sting lands in this very moment.</summary>
        void Stings(RoadUnit h, int size)
        {
            bool swarm = size >= Round, straw = !swarm && h.Arm == 1;
            int n = Math.Min(size, 3) - 1;
            var f = new RoadFlurry
            {
                Id = ids++, By = h.Seat, Size = size, Straw = straw, Swarm = swarm, Time = swarm ? SwarmTime : (straw ? DrinkTime : StingTime)[n],
                power = h.Might * (swarm ? SwarmHits : straw ? DrinkHits : StingHits), gives = h.Might * (straw ? DrinkGives : StingGives), press = h.press
            };
            var whose = new int[Heroes.Count];
            foreach (var o in Foes) if (Helpless(o)) f.held.Add(o.Id);
            f.at = swarm ? Seen().FindAll(Stingable) : Targets(h, size, Pricks(size, h.Arm), f.power, f.held, null, f.free);
            // (Only now: reeling from its own slap it could not hit back, and drew all the others to itself. What lights up is what is stung.)
            if (Baits(h, size)) Slap(h);
            int fed = 0, by = -1;
            var had = new HashSet<int>();
            foreach (var o in f.at)
            {
                if (!f.held.Contains(o.Id) || !had.Add(o.Id)) continue;
                fed++;
                int seat = Holder(o);
                if (seat >= 0 && (++whose[seat] > (by < 0 ? 0 : whose[by]) || by < 0)) by = seat;
            }
            if (straw) f.Time *= Math.Max(1, f.Many / (double)Pricks(size, 1));
            else if (!swarm) f.Time = Math.Min(StingLongest, f.Time + StingMore * Math.Max(0, f.Many - Pricks(size, 0)));
            h.Tail = Math.Max(h.Tail, f.Time);
            if (h.Fork == 2 && size > 1 && !swarm)
            {
                Treat = Math.Max(Treat, Treats(size));
                Events.Add(new RoadEvent(RoadCue.Treat, h.Id, h.Gx, size, Treat, h.Seat, z: h.Gz));
            }
            h.goal = null;
            Flurries.Add(f);
            var to = f.Next;
            if (to != null) Face(h, to.Gx, to.Gz);
            Events.Add(new RoadEvent(RoadCue.Flurry, h.Id, to?.Gx ?? h.Gx, size, f.Time, h.Seat, straw ? RoadLook.Straw : swarm ? RoadLook.Swarm : RoadLook.Sting, z: to?.Gz ?? h.Gz));
            // (Told only when it is worth a word: the others have held them for him.)
            if (fed > 0) Events.Add(new RoadEvent(RoadCue.Feast, h.Id, h.Gx, size, fed, by, z: h.Gz));
            StepFlurry(h, f, 0);
        }

        /// <summary>It goes on. False: it is over.</summary>
        bool StepFlurry(RoadUnit h, RoadFlurry f, double dt)
        {
            f.T += dt;
            if (!f.Swarm)
            {
                double apart = f.Time / Math.Max(1, f.Many);
                while (f.Done < f.Many && f.T >= f.Done * apart - 1e-9) { Aims(h, f); Lands(h, f); }
                return f.Done < f.Many || f.T < f.Time - 1e-9;
            }
            double turn = SwarmTime / SwarmTurns;
            while (true)
            {
                double apart = turn * .9 / Math.Max(1, f.Many);
                while (f.Done < f.Many && f.T >= f.Turn * turn + f.Done * apart - 1e-9) Lands(h, f);
                if (f.Turn + 1 >= SwarmTurns || f.T < (f.Turn + 1) * turn - 1e-9) break;
                f.Turn++;
                f.Done = 0;
                f.at = Seen().FindAll(Stingable);
            }
            return f.T < f.Time - 1e-9;
        }

        /// <summary>Somebody it was still to sting is gone (another one has felled it, or thrown it off): from this moment on those stings are for others, and he is on his way to them, not
        /// to an empty place. What that one was to have for nothing is for nobody. They come where they stand on his way, not in the place of whoever is gone: he does not fly to and fro.</summary>
        void Aims(RoadUnit h, RoadFlurry f)
        {
            if (f.Swarm) return;
            aimless.Clear();
            for (int i = f.Done; i < f.at.Count; i++)
                if (!Stingable(f.at[i]) && !(f.free.Contains(f.at[i].Id) && f.at.IndexOf(f.at[i], f.Done) == i)) aimless.Add(i);
            if (aimless.Count == 0) return;
            // (Whom he is on his way to is the next one all the same.)
            var from = f.Next is RoadUnit to && Stingable(to) ? to : f.last;
            var rest = f.at.GetRange(f.Done, f.Many - f.Done);
            var next = Targets(h, f.Size, aimless.Count, f.power, f.held, rest, null);
            if (next.Count == 0) next = Targets(h, f.Size, aimless.Count, f.power, f.held, null, null);
            if (next.Count == 0) return;
            for (int i = aimless.Count - 1; i >= 0; i--) f.at.RemoveAt(aimless[i]);
            for (int i = 0; i < aimless.Count; i++) f.at.Add(next[Math.Min(i, next.Count - 1)]);
            if (f.Straw) return;
            var left = Flight(f.at.GetRange(f.Done, f.at.Count - f.Done), from);
            for (int i = 0; i < left.Count; i++) f.at[f.Done + i] = left[i];
        }
        readonly List<int> aimless = new List<int>();

        /// <summary>The next sting of this block lands on whom it is meant for (nobody is there any more: on nobody).</summary>
        void Lands(RoadUnit h, RoadFlurry f)
        {
            var to = f.at[f.Done++];
            f.free.Remove(to.Id);
            if (!Stingable(to)) return;
            bool first = f.had.Add(to.Id);
            f.last = to;
            pricks = !first;
            // (Whom this very block has jerked up along the llama's thread nobody else holds for him.)
            bool held = f.held.Contains(to.Id) || (to.jerked == f.press ? Pinned(to) : Helpless(to));
            f.got += Sting(h, to, f.Size, f.power, f.gives, held, f.Straw ? RoadLook.Straw : f.Swarm ? RoadLook.Swarm : RoadLook.Sting, f.Id, f.press);
            pricks = false;
            if (first && h.Pick == 1 && f.Size == 1) Itchy(to, h);
        }

        /// <summary>At the end of every step, when whoever came out of a coat or a Toad stands among them too: whom he flies to next.</summary>
        void StepAims() { foreach (var f in Flurries) Aims(mosquito, f); }

        void StepMosquito(double dt)
        {
            var h = mosquito;
            if (h == null) return;
            foreach (var f in Foes) if (f.Reels > 0) f.Reels = Math.Max(0, f.Reels - dt);
            if (h.Down || Won || Lost)
            {
                Flurries.Clear();
                Treat = 0;
                h.goal = null;
                if (h.Down) h.Carries = 0;
                return;
            }
            for (int i = 0; i < Flurries.Count; i++)
            {
                var f = Flurries[i];
                if (StepFlurry(h, f, dt)) continue;
                Flurries.RemoveAt(i--);
                if (f.got >= .5) Events.Add(new RoadEvent(RoadCue.Fed, h.Id, h.Gx, f.Size, f.got, h.Seat, z: h.Gz));
                pours = f.Size;
                pour = Math.Min(pour, 0);
            }
            StepTreat(h, dt);
            StepBelly(h, dt);
        }

        // --- "Itch" ---

        /// <summary>It has to scratch itself where it is stung, and a block of one of the others hits it twice as hard there: whoever draws back does not let himself be disturbed, nor
        /// does whoever is about to strike its own (turned the wrong way, made a fool of): that blow must not wait. And a giant feels nothing.</summary>
        static bool Scratchy(RoadUnit f) => !f.Of.Boss && (!f.Big || f.Struck) && !f.Swollen && f.Wrong <= 0 && f.Fooled <= 0 && f.foolLeft <= 0;

        void Itchy(RoadUnit f, RoadUnit h)
        {
            if (f.Down || f.doomed || !Scratchy(f)) return;
            f.Itches = f.ItchesOf = ItchTime;
            Events.Add(new RoadEvent(RoadCue.Itchy, f.Id, f.Gx, 1, ItchTime, h.Seat, z: f.Gz));
        }

        /// <summary>True as long as it scratches itself.</summary>
        bool Scratches(RoadUnit f, double dt)
        {
            if (f.Itches <= 0) return false;
            f.Itches = Math.Max(0, f.Itches - dt);
            if (f.Big && !f.Struck) return false;
            f.Doing = RoadAct.None;
            f.Big = f.Rams = false;
            f.Cool = Math.Max(f.Cool, .25);
            f.HeavyIn -= dt;
            return true;
        }

        // --- "Slap" ---

        /// <summary>A single block, while the ring of a big one is gold: it slaps at him and hits itself.</summary>
        bool Baits(RoadUnit h, int size) => h == mosquito && h.Fork == 1 && size == 1 && Closing != null && !Closing.Down && !Closing.Struck && !Closing.Of.Boss && Ripe(Closing, 1) && Closing.X - Closing.Wide - Line <= Sight;

        void Slap(RoadUnit h)
        {
            var f = Closing;
            bool closes = Closes(f, 1);
            Slapped++;
            Events.Add(new RoadEvent(RoadCue.Slapped, f.Id, f.Gx, 1, by: h.Seat, z: f.Gz));
            // (Its own blow: nobody shrugs that off.)
            Hurt(f, f.MaxHp * SlapPart / Part(f, h.Seat), h.Seat, 1);
            if (closes) Break(f, h.Seat, 1);
        }

        // --- "Drinks for all" ---

        /// <summary>A hit of one of the others, as long as he stands treat.</summary>
        void Sips(int by)
        {
            if (Treat <= 0 || mosquito == null || Heroes[by] == mosquito || by >= owed.Length) return;
            owed[by] += mosquito.Might * StingGives;
        }

        void StepTreat(RoadUnit h, double dt)
        {
            Treat = Math.Max(0, Treat - dt);
            treats -= dt;
            if (treats > 0) return;
            treats = TreatEvery;
            for (int i = 0; i < owed.Length && i < Heroes.Count; i++)
            {
                var o = Heroes[i];
                double much = owed[i];
                owed[i] = 0;
                // (On the heroes' page he is alone: there what his partner's block has drunk is his, all of it.)
                if (Yard) o = h;
                if (much <= 0 || o.Down) continue;
                double got = Yard ? much : Math.Min(much, o.MaxHp - o.Hp);
                o.Hp = Math.Min(o.MaxHp, o.Hp + got);
                Drunk += much;
                Shared += got;
                if (!Yard) h.Healed += got;
                h.Carries = Math.Min(h.CarriesMost, h.Carries + much - got);
                if (got >= .5) Events.Add(new RoadEvent(RoadCue.Fed, o.Id, o.Gx, 0, got, h.Seat, z: o.Gz));
            }
        }

        /// <summary>The fight is over, or on the heroes' page another one stands there: nothing of it stays.</summary>
        void ClearMosquito()
        {
            Flurries.Clear();
            Treat = pour = treats = 0;
            pours = 0;
            Array.Clear(owed, 0, owed.Length);
            foreach (var f in Foes) f.Itches = f.Reels = 0;
            if (mosquito == null) return;
            mosquito.Carries = 0;
            mosquito.goal = null;
        }
    }
}
