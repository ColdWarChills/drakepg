using System;
using System.Collections.Generic;
using Drakepg.Rules;

namespace Drakepg.EditorTools
{
    /// <summary>Players told apart by how they use the row (2026-12-22), on the rules alone. All click at the same pace and
    /// turn the same share of charges, so what differs is only the choice of piece:
    ///  Masher: the biggest piece, at once. Holder: waits for a piece at its mask's best size (or a join), unless the row is
    ///  nearly full. Planner: looks three casts ahead and plays the best line of joins and chains. Lights: clicks whatever
    ///  the screen marks as keeping the chain, else the biggest piece (a masher who follows the marks). Gold: only ever the
    ///  gold piece, else the biggest (what the one gold mark teaches, if that is all somebody learns). Setter: a Holder who
    ///  first sets the road up: a piece that leaves something there goes before any other while its thing is not standing.
    /// The careless ones (Masher, Any, Lights, Gold) click on an empty road too; the careful ones only what leaves something.</summary>
    public static class ClimbRunBot
    {
        public enum Hand { Masher, Holder, Planner, Lights, Any, Gold, Setter }

        public struct Tally
        {
            public int Wins, Climbs;
            public double Health, Seconds, Links, Best, Pieces, Blocks;
            public override string ToString() => $"wins {Wins}/{Climbs}, health {Health / Climbs:0.0}, {Seconds / Climbs:0} s, " +
                $"blocks a cast {Blocks / Math.Max(1, Pieces):0.00}, links a climb {Links / Climbs:0.0}, longest chain {Best / Climbs:0.0}";
        }

        public static Tally Play(Hand hand, int tier, int[] worn, bool twoSided, int seeds = 160, float pace = .6f, double turns = .33, int depth = 1)
        {
            var t = new Tally { Climbs = seeds };
            for (int seed = 1; seed <= seeds; seed++)
            {
                var c = new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = (int[])worn.Clone(), Depth = depth });
                c.TwoSided = twoSided;
                Climb(c, hand, new Random(seed * 7919 + 17), pace, turns);
                Count(ref t, c);
            }
            return t;
        }

        /// <summary>Climb 1 of a run at a person's pace: how often the row's events happen, and the wins.</summary>
        public static string First(Hand hand, float pace, int seeds, int[] w)
        {
            double t1 = 0, t2 = 0, t3 = 0, links = 0, answers = 0, sec = 0, health = 0; int won = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                var c = new MaskClimb(seed, new ClimbSetup { Tier = 1, Worn = (int[])w.Clone(), Run = true });
                Climb(c, hand, new Random(seed * 7919 + 17), pace, 0);
                t1 += c.Casts[1]; t2 += c.Casts[2]; t3 += c.Casts[3]; links += c.LinksCast; answers += c.Answered; sec += c.ClimbTime;
                if (c.State == MaskClimb.Phase.Won) { won++; health += c.Health / (double)c.FullHealth; }
            }
            return $"{string.Join("-", w),-6} {hand,-7} {pace:0.0} s: won {100 * won / seeds,3}%, health {100 * health / Math.Max(1, won),3:0}%, casts {t1 / seeds:0}/{t2 / seeds:0}/{t3 / seeds:0}, links {links / seeds:0.0}, answers {answers / seeds:0}, {sec / seeds:0} s";
        }

        // --- Whole runs ---
        public sealed class Runs
        {
            public int Count;
            // By act (0 = the first climb): started, won, the health share left at the boss's fall, seconds.
            public int[] Started = new int[12], Won = new int[12];
            public double[] Health = new double[12], Seconds = new double[12];
            // Lost on floor 1 to 4, by act.
            public int[,] LostOn = new int[12, 5];
            // By row card: runs that held it when act 3 ended or the run was lost, and acts they won in all.
            public int[] Held = new int[RowCards.Count];
            public double[] HeldActs = new double[RowCards.Count];
            public double Ink, Taken, Best, Acts, Bigs;

            public Runs With(Runs o)
            {
                Count += o.Count; Ink += o.Ink; Taken += o.Taken; Best += o.Best; Acts += o.Acts; Bigs += o.Bigs;
                for (int i = 0; i < Started.Length; i++) { Started[i] += o.Started[i]; Won[i] += o.Won[i]; Health[i] += o.Health[i]; Seconds[i] += o.Seconds[i]; }
                for (int i = 0; i < 12; i++) for (int f = 0; f < 5; f++) LostOn[i, f] += o.LostOn[i, f];
                for (int i = 0; i < Held.Length; i++) { Held[i] += o.Held[i]; HeldActs[i] += o.HeldActs[i]; }
                return this;
            }
            static double Sum(int[] a) { double s = 0; foreach (int x in a) s += x; return s; }
            public override string ToString()
            {
                var b = new System.Text.StringBuilder($"  acts won {Acts / Count:0.00}, row cards {Taken / Count:0.0}, ink found {Ink / Count:0}, big blocks {Bigs / Math.Max(1, Sum(Started)):0.0} a climb, longest chain {Best / Count:0.0}\n");
                for (int a = 0; a < Started.Length && Started[a] > 0; a++)
                    b.Append($"    act {a + 1}: {Won[a]}/{Started[a]} won, health left {100 * Health[a] / Math.Max(1, Won[a]):0}%, {Seconds[a] / Started[a]:0} s, lost on floors 1 to 4: {LostOn[a, 1]},{LostOn[a, 2]},{LostOn[a, 3]},{LostOn[a, 4]}\n");
                return b.ToString();
            }
        }

        /// <summary>A run from the first climb for up to `acts` climbs, cards and doors taken at random. `force` is a row card
        /// (or -1) every run starts with, to weigh the cards one by one.</summary>
        public static Runs PlayRuns(Hand hand, int[] worn, int seeds, int acts = 3, float pace = .6f, double turns = .33, int force = -1, int depth = 1, int from = 1, int lead = -1)
        {
            var t = new Runs { Count = seeds };
            for (int seed = from; seed < from + seeds; seed++)
            {
                var rng = new Random(seed * 7919 + 17);
                var setup = new ClimbSetup { Tier = 1, Worn = (int[])worn.Clone(), Depth = depth, Run = true, Lead = lead };
                if (force >= 0) { setup.Kept = new ClimbKept(); setup.Kept.Cards[force] = 1; }
                MaskClimb c = null;
                int won = 0;
                for (int a = 0; a < acts; a++)
                {
                    c = new MaskClimb(seed * 31 + a, setup);
                    Climb(c, hand, rng, pace, turns);
                    t.Started[a]++;
                    t.Seconds[a] += c.ClimbTime;
                    t.Ink += c.FoundInk;
                    t.Bigs += c.BigCasts;
                    t.Best = Math.Max(t.Best, 0) + (a == 0 ? c.BestChain : 0);
                    if (c.State != MaskClimb.Phase.Won) { t.LostOn[Math.Min(11, a), Math.Min(4, c.Floor)]++; break; }
                    won++;
                    t.Won[a]++;
                    t.Health[a] += c.Health / (double)c.FullHealth;
                    c.DealSpoils();
                    while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                    setup = c.After();
                }
                t.Acts += won;
                t.Taken += c.CardsTaken;
                for (int i = 0; i < RowCards.Count; i++) if (c.RankOf((RowCard)i) > 0) { t.Held[i]++; t.HeldActs[i] += won; }
            }
            return t;
        }

        /// <summary>How long there is something new (2026-12-22): a new progress file played run after run from the first climb
        /// (as deep as the night is), nothing bought. Returns the minute each thing was first
        /// met: row card i offered (0 to 20), then the six twists, three bosses, four curses. Play time is the fight, 5 s for
        /// every choice and 25 s between two runs. -1: not within `hours`.</summary>
        public static double[] FirstMet(Hand hand, int seed, float hours, float pace)
        {
            var met = new double[RowCards.Count + 13];
            for (int i = 0; i < met.Length; i++) met[i] = -1;
            var rng = new Random(seed * 7919 + 17);
            var p = new ClimbProgress();
            double clock = 0;
            void Meet(int i) { if (met[i] < 0) met[i] = clock / 60; }
            void See(MaskClimb c) { foreach (var o in c.Offer) if (o.IsRow) Meet((int)o.Row); }
            for (int run = 0; clock < hours * 3600; run++)
            {
                var setup = Next(p, new[] { 0, 1, 2 }, null, rng);
                for (int act = 0; act < 40 && clock < hours * 3600; act++)
                {
                    var c = new MaskClimb(seed * 1009 + run * 41 + act, setup);
                    double began = clock;
                    for (int i = 0; i < 4; i++) if (c.Under((ClimbCurse)i)) Meet(RowCards.Count + 9 + i);
                    Climb(c, hand, rng, pace, .33, x =>
                    {
                        clock = began + x.ClimbTime + 5 * (x.Floor - 1) * 2;
                        See(x);
                        if (x.CurrentTwist != ClimbTwist.None) Meet(RowCards.Count + (int)x.CurrentTwist - 1);
                        if (x.Floor == 4) Meet(RowCards.Count + 6 + x.Tier - 1);
                    });
                    clock = began + c.ClimbTime + 5 * 8;
                    p.Finish(c);
                    if (c.State != MaskClimb.Phase.Won) break;
                    c.DealSpoils();
                    See(c);
                    while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                    setup = Next(p, setup.Worn, c.After(), rng);
                }
                clock += 25;
            }
            return met;
        }

        /// <summary>When each mask's way to lead is earned (2026-12-22): a new progress file played run after run, always
        /// with the masks whose way is still open and the way earned
        /// last leading. The minute each was earned by mask id (-1: not within `hours`); play time as in FirstMet. `deeds`,
        /// when given, sums each mask's deeds a climb it was worn in: [k, 0] the deeds, [k, 1] the climbs.</summary>
        public static double[] Earned(Hand hand, int seed, float hours, float pace, double[,] deeds = null)
        {
            var at = new double[MaskClimb.Kinds];
            for (int i = 0; i < at.Length; i++) at[i] = -1;
            var rng = new Random(seed * 7919 + 17);
            var p = new ClimbProgress();
            double clock = 0;
            for (int run = 0; clock < hours * 3600 && p.Leads.Count < MaskClimb.Kinds; run++)
            {
                var worn = new List<int>();
                int lead = p.Leads.Count > 0 ? p.Leads[p.Leads.Count - 1] : -1;
                foreach (int k in p.Owned) if (worn.Count < 3 && !p.CanLead(k)) worn.Add(k);
                if (worn.Count > 2 && lead >= 0) worn.RemoveAt(2);
                if (lead >= 0) worn.Add(lead);
                foreach (int k in p.Owned) if (worn.Count < 3 && !worn.Contains(k)) worn.Add(k);
                var setup = p.FightFor(-1, worn.ToArray(), p.Setup(1, worn.ToArray(), p.NightDepth, lead));
                for (int act = 0; act < 40 && clock < hours * 3600; act++)
                {
                    var c = new MaskClimb(seed * 1009 + run * 41 + act, setup);
                    Climb(c, hand, rng, pace, .33);
                    clock += c.ClimbTime + 5 * 8;
                    if (deeds != null) lock (deeds) foreach (int k in c.Worn) { deeds[k, 0] += c.Deeds[k]; deeds[k, 1]++; }
                    var reward = p.Finish(c);
                    if (reward.Leads != null) foreach (int k in reward.Leads) at[k] = clock / 60;
                    if (c.State != MaskClimb.Phase.Won) break;
                    c.DealSpoils();
                    while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                    setup = Next(p, setup.Worn, c.After(), rng, lead);
                }
                clock += 25;
            }
            return at;
        }

        /// <summary>The fight after this one as the city gives it: one of the open places at random, everything won and paid for
        /// since counting; `after`: the run so far (null: a new one).</summary>
        public static ClimbSetup Next(ClimbProgress p, int[] worn, ClimbSetup after, Random rng, int lead = -1)
        {
            var open = p.OpenPlaces();
            int place = open[rng.Next(open.Count)];
            if (after == null) return p.FightFor(place, worn);
            var s = p.Setup(after.Tier, after.Worn, after.Depth, lead);
            s.Kept = after.Kept;
            return p.FightFor(place, worn, s);
        }

        /// <summary>One evening's city, run after run (2026-12-23): how many of its places are free, the dots his ink has bought
        /// (the cheapest first, his three masks before the rest), the fights won, and how long he has played.</summary>
        public struct Evening { public int Free, Dots, Won, Ink, Nights; public double Minutes; }

        /// <summary>`runs` runs of a new progress file, each until it is lost or the tower falls. He clicks every `from` seconds
        /// at first and every `to` from his tenth run on. Play time: the fight, 40 s for its choices and the city, 25 s a run.</summary>
        public static Evening[] City(Hand hand, int seed, int runs, float from, float to)
        {
            var days = new Evening[runs];
            var rng = new Random(seed * 7919 + 17);
            var p = new ClimbProgress();
            var mine = new[] { 0, 1, 2 };
            double clock = 0;
            for (int run = 0; run < runs; run++)
            {
                float beat = from + (to - from) * Math.Min(1, run / 10f);
                int was = p.Earned, won = 0, dots = 0;
                var setup = Next(p, mine, null, rng);
                for (int act = 0; act < 20; act++)
                {
                    var c = new MaskClimb(seed * 1009 + run * 41 + act, setup);
                    Climb(c, hand, rng, beat, .33);
                    clock += c.ClimbTime + 40;
                    var reward = p.Finish(c);
                    if (!reward.Won) break;
                    won++;
                    if (reward.Place == ClimbTown.Tower) break;
                    c.DealSpoils();
                    while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                    setup = Next(p, setup.Worn, c.After(), rng);
                }
                clock += 25;
                for (int at = Cheapest(p, mine); at >= 0; at = Cheapest(p, mine)) if (!p.AddDot(at)) break;
                for (int i = 0; i < ClimbTown.Places; i++) dots += Math.Max(0, p.Dots(i).Lit - 1);
                int free = 0;
                foreach (int place in ClimbTown.Order) if (p.Free(place)) free++;
                days[run] = new Evening { Free = free, Dots = dots, Won = won, Ink = p.Earned - was, Nights = p.Nights, Minutes = clock / 60 };
            }
            return days;
        }

        // The place whose next dot he can pay for (-1: none).
        static int Cheapest(ClimbProgress p, int[] mine)
        {
            int best = -1, least = int.MaxValue;
            for (int i = 0; i < ClimbTown.Places; i++)
            {
                int price = p.DotPrice(i);
                // Dearer dots of his own three come before cheaper ones of masks he does not wear.
                int rank = price + (Array.IndexOf(mine, i) >= 0 ? 0 : 1000);
                if (price > 0 && price <= p.Ink && rank < least) { least = rank; best = i; }
            }
            return best;
        }

        /// <summary>What a curse from the bell costs and pays: climbs won, minutes and ink of runs from the first climb.</summary>
        public static (double Acts, double Minutes, double Ink) Tolled(Hand hand, int curse, int seeds, float pace, int from = 1, int print = -1)
        {
            double acts = 0, time = 0, ink = 0;
            for (int seed = from; seed < from + seeds; seed++)
            {
                var rng = new Random(seed * 7919 + 17);
                var setup = new ClimbSetup { Tier = 1, Worn = new[] { 0, 1, 2 }, Run = true, Toll = curse, Print = print };
                for (int a = 0; a < 6; a++)
                {
                    var c = new MaskClimb(seed * 31 + a, setup);
                    Climb(c, hand, rng, pace, .33);
                    bool won = c.State == MaskClimb.Phase.Won;
                    time += c.ClimbTime + 40;
                    ink += c.Pays(won, false);
                    if (!won) break;
                    acts++;
                    c.DealSpoils();
                    while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                    setup = c.After();
                }
            }
            return (acts / seeds, time / 60 / seeds, ink / seeds);
        }

        // A card at random, then a door at random.
        static void ChooseAny(MaskClimb c, Random rng)
        {
            if (c.Doors.Count > 0) { c.PickDoor(rng.Next(c.Doors.Count)); return; }
            int n = c.Offer.Count, at = n > 0 ? rng.Next(n) : 0;
            for (int i = 0; i < n; i++) if (c.Pick((at + i) % n)) return;
            c.Choose(c.Worn[c.Floor % 3]);
        }

        static void Count(ref Tally t, MaskClimb c)
        {
            if (c.State == MaskClimb.Phase.Won) t.Wins++;
            t.Health += c.Health;
            t.Seconds += c.ClimbTime;
            t.Links += c.LinksCast;
            t.Best += c.BestChain;
            t.Pieces += c.Casts[1] + c.Casts[2] + c.Casts[3];
            t.Blocks += c.Casts[1] + 2 * c.Casts[2] + 3 * c.Casts[3];
        }

        /// <summary>Called after every tick of Climb on this thread, with the tick's events still in the climb (the `punch` count).</summary>
        [ThreadStatic] public static Action<MaskClimb> Ticked;
        /// <summary>Called right before a click on the piece at this slot (the `feel` count).</summary>
        [ThreadStatic] public static Action<MaskClimb, int> Picking;

        public static void Climb(MaskClimb c, Hand hand, Random rng, float pace, double turns, Action<MaskClimb> look = null)
        {
            float next = 0, turnAt = -1;
            MaskClimb.Foe charge = null;
            bool tryTurn = false;
            float Gap() => pace + (float)(rng.NextDouble() - .5) * .3f;
            int floor = c.Floor;
            for (int steps = 0; steps < 150 * 60 * 14; steps++)
            {
                if (c.State == MaskClimb.Phase.Won || c.State == MaskClimb.Phase.Lost) return;
                // Its clock starts again with every floor.
                if (c.Floor != floor) { floor = c.Floor; next = 0; turnAt = -1; charge = null; }
                if (look != null && (steps % 150 == 0 || c.State == MaskClimb.Phase.Choosing)) look(c);
                if (c.State == MaskClimb.Phase.Choosing) { if (c.InRun) ChooseAny(c, rng); else c.Choose(c.Worn[c.Floor % 3]); next = 0; turnAt = -1; charge = null; continue; }
                bool keep = false;
                if (c.State == MaskClimb.Phase.Fighting)
                {
                    var r = c.Charger;
                    bool coming = r != null && r.Rushing && !r.Aimed;
                    if (coming && r != charge) { charge = r; tryTurn = rng.NextDouble() < turns; turnAt = -1; }
                    if (!coming) tryTurn = false;
                    keep = tryTurn;
                    bool charging = coming && r.Winding > 0;
                    if (charging && tryTurn && r.InReach && turnAt < 0) turnAt = c.Time + .1f + (float)rng.NextDouble() * .15f;
                    if (charging && tryTurn && turnAt >= 0 && c.Time >= turnAt)
                    {
                        tryTurn = false;
                        int g = Biggest(c, c.BigSlot);
                        if (g >= 0 && c.Span(g) >= c.SmashSize) { c.Play(g); next = c.Time + Gap(); }
                    }
                }
                bool inSight = false;
                foreach (var e in c.Pack) if (e.Hp > 0 && e.Visible) { inSight = true; break; }
                if (c.State == MaskClimb.Phase.Waiting) { c.Play(Biggest(c, -1)); next = c.Time + Gap(); }
                else if (c.Time >= next && (inSight || !(hand == Hand.Holder || hand == Hand.Planner) || Sets(c, -1) >= 0) && c.Row.Count > 0)
                {
                    int saved = keep ? Biggest(c, c.BigSlot) : -1;
                    if (saved >= 0 && c.Span(saved) < c.SmashSize) saved = -1;
                    if (c.MovesLeft > 0 && hand != Hand.Masher && Sort(c)) { next = c.Time + pace * .45f; c.Advance(1f / 150, false); continue; }
                    int p = NextCast(c, hand, saved, rng);
                    if (p >= 0) Picking?.Invoke(c, p);
                    if (p >= 0 && c.Play(p)) next = c.Time + Gap();
                    // Nothing worth it: looks again in a moment.
                    else if (p < 0) next = c.Time + .1f;
                }
                CountIdle(c);
                c.Advance(1f / 150, false);
                Ticked?.Invoke(c);
                c.Events.Clear();
            }
        }

        /// <summary>The slot this player would click now (-1: wait), for the editor's driver.</summary>
        public static int NextCast(MaskClimb c, Hand hand, int saved = -1, Random rng = null) => hand == Hand.Masher ? Biggest(c, saved) :
            hand == Hand.Gold ? Golden(c, saved) :
            hand == Hand.Any ? Whatever(c, saved, rng) :
            hand == Hand.Setter ? SetUp(c, saved) :
            hand == Hand.Holder ? Hold(c, saved) : hand == Hand.Lights ? Lit(c, saved) : Think(c, saved);

        // The piece that leaves a thing on the road which is not standing there (or nearly gone); -1: none.
        static int Sets(MaskClimb c, int saved)
        {
            int road = c.RoadNow();
            for (int k = 0; k < c.Row.Count; k += c.Span(k))
                if (k != saved && c.Row[k].Ice <= 0 && !c.Row[k].Big && c.Leaves(c.Row[k].Kind, c.Span(k)) && !(c.ThingOf(c.Row[k].Kind, road)?.Left > 2)) return k;
            return -1;
        }

        static int SetUp(MaskClimb c, int saved)
        {
            int at = Sets(c, saved);
            if (at >= 0) return at;
            // A click that joins such a piece.
            for (int k = 0; k < c.Row.Count; k += c.Span(k))
                if (k != saved && c.Row[k].Ice <= 0 && !c.Row[k].Big && c.Bridges(k, c.Span(k)))
                {
                    int kind = c.Row[k - 1].Kind;
                    if (!(c.ThingOf(kind, c.RoadNow())?.Left > 2) && MaskClimb.LeavesAt(kind) > 0) return k;
                }
            if (c.Quiet) return c.Row.Count >= MaskClimb.Slots - 1 ? Hold(c, saved) : -1;
            return Hold(c, saved);
        }

        // Storm leading: a lone block goes to another piece of its mask that has room. False: nothing worth moving.
        static bool Sort(MaskClimb c) => NextMove(c, out int from, out int to) && c.MoveBlock(from, to);

        public static bool NextMove(MaskClimb c, out int from, out int to)
        {
            from = to = -1;
            for (int i = 0; i < c.Row.Count; i += c.Span(i))
            {
                if (c.Row[i].Big || c.Row[i].Ice > 0 || c.Span(i) != 1) continue;
                for (int k = 0; k < c.Row.Count; k += c.Span(k))
                {
                    if (k == i || c.Row[k].Kind != c.Row[i].Kind || c.Row[k].Big || c.Row[k].Ice > 0 || c.Span(k) >= 3) continue;
                    from = i;
                    to = k > i ? k - 1 : k + c.Span(k);
                    return true;
                }
            }
            return false;
        }

        // Any: a piece at random, the bigger the likelier (a careless person, not a machine).
        static int Whatever(MaskClimb c, int saved, Random rng)
        {
            int all = 0;
            // The big block draws the eye like a triple.
            int Pull(int k) => c.Row[k].Big ? Seen(c) > 0 ? 9 : 0 : c.SizeAt(k) * c.SizeAt(k);
            for (int k = 0; k < c.Row.Count; k += c.Span(k)) if (c.Row[k].Ice <= 0 && k != saved) all += Pull(k);
            if (all == 0) return -1;
            int at = rng.Next(all);
            for (int k = 0; k < c.Row.Count; k += c.Span(k)) if (c.Row[k].Ice <= 0 && k != saved && (at -= Pull(k)) < 0) return k;
            return -1;
        }

        static int Lit(MaskClimb c, int saved)
        {
            for (int k = 0; k < c.Row.Count; k += c.Span(k))
                if (k != saved && c.Row[k].Ice <= 0 && (c.LinksOf(k, c.Span(k)) > 0 || c.Marked(k, c.Span(k)))) return k;
            return Biggest(c, saved);
        }

        static int Golden(MaskClimb c, int saved)
        {
            int at = c.BestPiece, big = c.BigSlot;
            if (big >= 0 && Seen(c) > 0) return big;
            return at >= 0 && at != saved ? at : Biggest(c, saved);
        }

        static int Biggest(MaskClimb c, int saved)
        {
            int p = -1, best = 0;
            for (int k = 0; k < c.Row.Count; k += c.Span(k))
            {
                if (c.Row[k].Ice > 0 || k == saved) continue;
                int n = c.SizeAt(k);
                // The big block is the best piece there is, once somebody is near enough to be worth it.
                if (c.Row[k].Big) n = Seen(c) > 0 ? 9 : 0;
                if (n > best) { best = n; p = k; }
            }
            return p;
        }

        static int Seen(MaskClimb c) { int n = 0; foreach (var e in c.Pack) if (MaskClimb.InSight(e)) n += e.Boss ? 9 : e.Elite ? 3 : 1; return n; }

        // Careful hands hold the big block for a crowd, a boss, or a bad moment.
        static bool BigNow(MaskClimb c, int saved, out int at)
        {
            at = c.BigSlot;
            return at >= 0 && (Seen(c) >= 4 || Seen(c) > 0 && c.Health < c.FullHealth * .45f);
        }

        // How near the row is to wasting a draw, and whether the masks are being hit: both make waiting dear.
        static bool Pressed(MaskClimb c) => c.Row.Count >= MaskClimb.Slots - 1 || c.Row.Count >= 6 && c.LandsIn(c.Striker) < .8f;

        static int Hold(MaskClimb c, int saved)
        {
            if (BigNow(c, saved, out int big)) return big;
            int p = -1;
            float best = 0;
            for (int k = 0; k < c.Row.Count; k += c.Span(k))
            {
                if (c.Row[k].Ice > 0 || k == saved || c.Row[k].Big) continue;
                int n = c.SizeAt(k), kind = c.Row[k].Kind;
                float v = n >= MaskClimb.BestOf[kind] ? 3 + n : c.Bridges(k, n) ? 4 : Pressed(c) ? n * .5f : 0;
                v = Led(c, k, n, v);
                if (c.LinksOf(k, n) > 0) v += 2;
                if (v > best) { best = v; p = k; }
            }
            return p;
        }

        // How much of a fight there is nothing to click (no block, or every block frozen), over all runs since the last reset;
        // and how full the roads are: the monsters in the light and in the dark behind it, summed over the ticks, and the ticks
        // with fewer than ten in sight.
        public static long IdleTicks, FightTicks, CrowdSum, DarkSum, SparseTicks, MiddleSum, FrontSum;
        static void CountIdle(MaskClimb c)
        {
            if (!c.CanPlay || c.Break > 0) return;
            System.Threading.Interlocked.Increment(ref FightTicks);
            int crowd = 0, dark = 0, middle = 0;
            float front = MaskClimb.Edge;
            foreach (var e in c.Pack)
                if (e.Hp <= 0 || e.Aimed || e.Delay > 0) continue;
                else if (e.Visible) { crowd++; if (e.X < 1000) middle++; front = Math.Min(front, e.X); }
                else dark++;
            System.Threading.Interlocked.Add(ref CrowdSum, crowd);
            System.Threading.Interlocked.Add(ref DarkSum, dark);
            System.Threading.Interlocked.Add(ref MiddleSum, middle);
            System.Threading.Interlocked.Add(ref FrontSum, (long)front);
            if (crowd + dark < 10) System.Threading.Interlocked.Increment(ref SparseTicks);
            for (int i = 0; i < c.Row.Count; i++) if (c.Row[i].Ice <= 0) return;
            System.Threading.Interlocked.Increment(ref IdleTicks);
        }

        // How many blocks the careful hands let the row fill to before they light Fire's fuse, and the piece they freeze.
        public static int FuseAt = 3, KeepAt = 2;

        // What a leader makes of a choice, for the two careful hands.
        static float Led(MaskClimb c, int k, int n, float v)
        {
            int kind = c.Row[k].Kind;
            switch (c.Lead)
            {
                case MaskClimb.Bow: return n < 4 && n > 1 && !Pressed(c) && !c.Bridges(k, n) ? v * .3f : v * c.LeadTimes(k, n);
                // Lights the row where most of it burns, once there is something to burn.
                case MaskClimb.Fire: return c.Fusing ? 0 : c.Row.Count >= FuseAt ? 3 + c.Row.Count - k : 0;
                // The beat wants quick, different casts, whatever their size.
                case MaskClimb.Ram: return kind != c.LastCast ? 4 + n + v : 0;
                case MaskClimb.Frost: return n >= KeepAt || n == 2 && c.Row.Count >= 8 ? 6 + n * c.LeadTimes(k, n) : n == 2 ? 0 : 1 + Math.Min(3, v * .5f) + (k > 0 && c.Row[k - 1].Kept || k + 1 < c.Row.Count && c.Row[k + 1].Kept ? 2 : 0);
                // The three on guard stays while there is anything else to cast.
                case MaskClimb.Shell: return k == c.GuardAt && c.Row.Count < 9 ? 0 : v + (c.GuardAt < 0 && n < 3 && Pressed(c) ? .1f : 0);
                default: return v;
            }
        }

        // --- The planner: the row as kinds and marks, three casts deep ---
        static readonly float[][] Size = { new[] { 1, 1.25f, 1.5f, 1.8f, 2.1f }, new[] { 1, 3.4f, 3.65f, 5.6f, 7 }, new[] { 1, 2, 4.2f, 6.4f, 8.8f } };
        static float Worth(int kind, int n, int links) => 22 * Size[MaskClimb.BestOf[kind] - 1][Math.Min(5, n) - 1] * MaskClimb.ChainTimes(links) * (1 + .25f * (n + links - 1));

        static int Think(MaskClimb c, int saved)
        {
            if (BigNow(c, saved, out int big)) return big;
            var kinds = new List<int>();
            foreach (var t in c.Row) kinds.Add(t.Ice > 0 || t.Big ? 100 + kinds.Count : t.Kind);
            int mark = -1;
            for (int i = 0; i < c.Row.Count && mark < 0; i++) if (c.Row[i].Link) mark = i;
            int cap = c.PieceCap;
            float bestValue = 0;
            int bestAt = -1;
            for (int k = 0; k < kinds.Count;)
            {
                int n = Run(kinds, k, cap);
                if (kinds[k] < 100 && k != saved)
                {
                    float v = Line(kinds, k, n, mark, c.Chain, cap, 3, out float now);
                    // A weak cast now is worth it only when the row must move or when it opens a line.
                    // Otherwise it waits for the piece's best size, as the holder does.
                    if (!Pressed(c) && n < MaskClimb.BestOf[kinds[k]] && !c.Bridges(k, n) && c.LinksOf(k, n) == 0) v = 0;
                    v = Led(c, k, n, v);
                    if (v > bestValue) { bestValue = v; bestAt = k; }
                }
                k += n;
            }
            return bestAt;
        }

        static int Run(List<int> r, int at, int cap)
        {
            int n = 1;
            while (n < cap && at + n < r.Count && r[at + n] == r[at] && r[at] < 100) n++;
            return n;
        }

        // The worth of casting the piece at `at` now and the best two casts after it.
        static float Line(List<int> r, int at, int n, int mark, int chain, int cap, int deep, out float now)
        {
            bool joins = at > 0 && at + n < r.Count && r[at - 1] == r[at + n] && r[at] != r[at - 1];
            int links = chain > 0 && (joins || mark >= at && mark < at + n) ? chain : 0;
            now = Worth(r[at], n, links);
            // What a chain up after the last cast looked at is still worth, and what one thrown away was.
            if (deep == 1) return now + (joins || links > 0 ? 14 * Math.Min(MaskClimb.ChainTop, links + 1) : -10 * Math.Min(MaskClimb.ChainTop, chain));
            var rest = new List<int>(r);
            rest.RemoveRange(at, n);
            int nextMark = joins ? at - 1 : -1, nextChain = joins || links > 0 ? links + 1 : 0;
            float best = 0;
            for (int k = 0; k < rest.Count;)
            {
                int m = Run(rest, k, cap);
                // The marked piece may start before the mark.
                if (rest[k] < 100) best = Math.Max(best, Line(rest, k, m, nextMark >= k && nextMark < k + m ? nextMark : nextMark, nextChain, cap, deep - 1, out _));
                k += m;
            }
            return now + .85f * best;
        }
    }
}
