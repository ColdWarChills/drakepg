using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.EditorTools;
using Drakepg.Rules;
using static Drakepg.Rules.MaskClimb;

// Bots on the rules class. Time is real time; the climb advances at the screen's rate
// (the floor 1 teaching slow-downs), like MaskClimbScreen.Tick. Frames of 5 ms.
public static class Bots
{
    public static int RushPlay; public static float Dt = .005f;

    public sealed class Result { public bool Won; public int Floor; public int[] EndHp = { -1, -1, -1, -1 }; public string Why = ""; public int Hurts, HurtRush, HurtLand, Hurt, Smash, Rev, Breaks, Left, Bolts, BoltDmg; public float Secs, Empty, Fight, GapMax, GapSum, PickMax, PickSum; public int Gaps, Picks;
        // click100: clicks refused while the row held blocks, by cause (rest between waves, no leader, leader off screen, other).
        public int Clicks; public readonly int[] Refused = new int[4]; }

    // "Name:1,2,3" or "Name:.5": a static number of the rules, for a sweep.
    // The runs of one hand, cut into parts of 25 seeds that play side by side.
    // pace=1.3 on the command line: seconds between two clicks (his own climb of 2026-12-22 had 1.3).
    static float pace = .6f;
    // depth=3 on the command line: whole runs begin that deep.
    static int depth = 1;
    static ClimbRunBot.Runs InParts(ClimbRunBot.Hand hand, int runs, int acts, int card, int[] worn = null, int lead = -1) =>
        Enumerable.Range(0, (runs + 24) / 25).AsParallel().Select(i => ClimbRunBot.PlayRuns(hand, worn ?? new[] { 0, 1, 2 }, Math.Min(25, runs - 25 * i), acts, pace, force: card, depth: depth, from: 1 + 25 * i, lead: lead))
            .ToArray().Aggregate((a, b) => a.With(b));

    static readonly System.Collections.Generic.List<(int Tier, double Taken, double Bumps, double Swings, double Nows, double Had, double Could)> Charges = new System.Collections.Generic.List<(int, double, double, double, double, double, double)>();
    static void SetRule(string text)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
        var kv = text.Split(':');
        var v = Array.ConvertAll(kv[1].Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture));
        var own = typeof(MaskClimb).GetProperty(kv[0], flags);
        if (own != null) { own.SetValue(null, own.PropertyType == typeof(int) ? (object)(int)v[0] : v[0]); return; }
        var f = typeof(MaskClimb).GetField(kv[0], flags) ?? typeof(ClimbRunBot).GetField(kv[0], flags) ?? throw new ArgumentException("no rule named " + kv[0]);
        f.SetValue(null, f.FieldType == typeof(float[]) ? v : f.FieldType == typeof(int[]) ? Array.ConvertAll(v, x => (int)x) : f.FieldType == typeof(int) ? (object)(int)v[0] : f.FieldType == typeof(bool) ? (object)(v[0] != 0) : v[0]);
    }

    static float Rate(MaskClimb c)
    {
        bool teach = c.Floor == 1 && c.Wave == 1 && c.Attacker?.Airborne == true && !c.Attacker.Aimed;
        bool teachRush = c.Floor == 1 && c.Attacker?.Rushing == true && c.Attacker.Stride > .42f;
        return teach ? .55f : teachRush ? .66f : 1;
    }

    static int Largest(MaskClimb c, bool singles)
    {
        int pick = -1, best = 0;
        for (int k = 0; k < c.Row.Count; k += c.Span(k))
        {
            int n = c.Span(k);
            if (n == 1 && !singles) continue;
            if (n > best) { best = n; pick = k; }
        }
        return pick;
    }

    // Null: the old fixed climb, new MaskClimb(seed). Set by tier=, worn= and twist= on the command line.
    public static ClimbSetup Setup;
    // pick=<mask id>: strengthen that mask after every floor (setup climbs only), so it reaches level 4.
    public static int Strengthen = -1;

    public static Result Run(string bot, int seed)
    {
        var c = Setup == null ? new MaskClimb(seed) : new MaskClimb(seed, Setup);
        var r = new Result();
        float clock = 0, next = 0, delay = .9f, floorClock = 0;
        int floor = 1, wave = 1;
        float fell = -1, picked = -1;
        for (long frame = 0; frame < 4_000_000; frame++)
        {
            if (c.State == Phase.Won) { r.Won = true; r.Floor = 4; r.EndHp[3] = c.Health; r.Left = c.Masks.Count(m => m > 0); return r; }
            if (c.State == Phase.Lost) { r.Floor = c.Floor; r.Why = "lost"; return r; }
            if (c.State == Phase.Choosing)
            {
                r.EndHp[c.Floor - 1] = c.Health;
                c.Choose(Strengthen >= 0 ? Strengthen : c.Worn[c.Floor % 3]);
                continue;
            }
            if (c.Floor != floor) { floor = c.Floor; delay = .9f; next = 0; floorClock = 0; wave = 1; fell = -1; picked = r.Secs; }
            // A pick to the next floor's leader on screen.
            if (picked >= 0 && c.Attacker?.Visible == true) { float g = r.Secs - picked; r.Picks++; r.PickSum += g; r.PickMax = Math.Max(r.PickMax, g); picked = -1; }
            // The front wave's last kill to the next leader on screen (the old climb's rest included).
            if (c.Wave != wave) { wave = c.Wave; if (fell < 0) fell = r.Secs; }
            if (fell >= 0 && c.Attacker?.Visible == true) { float g = r.Secs - fell; r.Gaps++; r.GapSum += g; r.GapMax = Math.Max(r.GapMax, g); fell = -1; }
            if (c.Break > 0 && fell < 0 && c.Pack.Count == 0) fell = r.Secs;
            if (floorClock > 600) { r.Floor = c.Floor; var a=c.Attacker; r.Why = $"stuck wave {c.Wave} kills {c.Kills}/{c.Total} hp {c.Health} row {string.Join("",c.Row.Select(t=>t.Kind))} pack {c.Pack.Count} att x{a?.X:0} hp{a?.Hp} wind{a?.Winding:0.00} air{a?.Airborne} rush{a?.Rushing} vis{a?.Visible} allies {c.Allies.Count} shots {c.Shots.Count}"; return r; }
            if (bot == "click100") { Click100(c, r, clock, ref next); }
            else Act(bot, c, clock, ref next, ref delay);
            float rate = bot == "mashT" ? 1 : Rate(c);
            c.Advance(Dt * rate, false);
            foreach (var ev in c.Events)
            {
                if (ev.effect == Effect.Hurt) { r.Hurts++; r.Hurt += ev.amount; }
                if (ev.effect == Effect.Break) r.Breaks++;
                if (ev.effect == Effect.Bolt || ev.effect == Effect.Arc) { r.Bolts++; r.BoltDmg += ev.amount; }
                if (ev.effect == Effect.Smash) r.Smash++;
                if (ev.effect == Effect.Reverse) r.Rev++;
            }
            c.Events.Clear();
            if (c.State == Phase.Fighting) { r.Fight += Dt; if (c.Row.Count == 0) r.Empty += Dt; }
            r.Secs += Dt;
            clock += Dt; floorClock += Dt;
            if (delay > 0) delay -= Dt;
        }
        r.Floor = c.Floor; r.Why = "timeout";
        return r;
    }

    static void Act(string bot, MaskClimb c, float clock, ref float next, ref float delay)
    {
        // In a setup climb the mashers click on through a wave's walk-in, like a player would; the others wait for a leader.
        bool mash = bot.StartsWith("mash") && Setup != null;
        if (!mash && c.Attacker?.Visible != true) return;
        switch (bot)
        {
            case "mashA":
                if (clock >= next) { c.Play(Largest(c, true)); next = clock + .2f; }
                break;
            case "mashT":
                if (clock >= next - 1e-4f) { c.Play(Largest(c, true)); next = clock + .2f; }
                break;
            case "mashB":
                if (clock >= next) { c.Play(0); next = clock + .12f; }
                break;
            case "plain":
                int g = Largest(c, false);
                if (g >= 0) c.Play(g);
                else if (c.Row.Count == Slots || c.State == Phase.Waiting) c.Play(0);
                break;
            case "timing":
                if (delay > 0) return;
                var a = c.Attacker;
                // A floor that opens on a charger (Stampede) waits for a first click: spend the smallest group.
                if (a.Rushing && c.State == Phase.Waiting)
                {
                    int single = -1;
                    for (int k = 0; k < c.Row.Count; k += c.Span(k)) if (single < 0 || c.Span(k) < c.Span(single)) single = k;
                    c.Play(single);
                }
                else if (a.Rushing)
                {
                    if (a.InReach && a.X < Front + 85)
                    {
                        int group = Pick(c);
                        if (group >= 0 && c.Play(group)) System.Threading.Interlocked.Increment(ref RushPlay);
                    }
                }
                else if (c.Time >= next)
                {
                    int pick = Pick(c);
                    if (pick >= 0) { c.Play(pick); next = c.Time + .46f; }
                }
                break;
        }
    }

    // Clicks the largest group every 100 ms of real time on any floor being fought, and counts each refused click
    // made with blocks in the row. Causes: 0 the rest between waves, 1 no leader, 2 the leader off screen, 3 other.
    static void Click100(MaskClimb c, Result r, float clock, ref float next)
    {
        if (clock < next || (c.State != Phase.Fighting && c.State != Phase.Waiting) || c.Row.Count == 0) return;
        next = clock + .1f;
        r.Clicks++;
        if (c.Play(Largest(c, true))) return;
        r.Refused[c.Break > 0 ? 0 : c.Attacker == null ? 1 : c.Attacker.Visible != true ? 2 : 3]++;
    }

    // Copy of MaskClimbDrive.Pick.
    static int Pick(MaskClimb c)
    {
        var e = c.Attacker;
        if (e.Airborne && (!e.AtCrest || e.Lift > 48)) return -1;
        bool timed = e.Airborne || e.InReach;
        if (!timed && (e.Impact > 0 || e.Height > 0 || (c.Row.Count < 4 && e.Winding < .62f))) return -1;
        int pick = -1, best = -1;
        for (int k = 0; k < c.Row.Count; k += c.Span(k))
        {
            int n = c.Span(k);
            if (timed && n == 1) continue;
            int value = timed ? n * 20 : n + (c.Bridges(k, n) ? 7 : 0) + (n == 1 && e.CanLift ? 6 : 0);
            if (c.Row[k].Gift != 0) value += 4;
            if (value > best) { best = value; pick = k; }
        }
        return pick;
    }

    static string Med(IEnumerable<int> xs)
    {
        var a = xs.OrderBy(x => x).ToArray();
        return a.Length == 0 ? "-" : a[a.Length / 2].ToString();
    }

    public static void Main(string[] args)
    {
        // tier=1..3, worn=3,1,2 (mask ids) and twist=Swarm (forced on floors 2-4) make a setup climb.
        var flags = args.Where(a => a.Contains('=')).ToDictionary(a => a.Split('=')[0], a => a.Split('=')[1]);
        args = args.Where(a => !a.Contains('=')).ToArray();
        if (flags.Count > 0)
        {
            Setup = new ClimbSetup();
            if (flags.TryGetValue("tier", out var tier)) Setup.Tier = int.Parse(tier);
            if (flags.TryGetValue("worn", out var worn)) Setup.Worn = worn.Split(',').Select(int.Parse).ToArray();
            if (flags.TryGetValue("pick", out var pick)) Strengthen = int.Parse(pick);
            if (flags.TryGetValue("refill", out var refill)) MaskClimb.Refill = refill == "1";
            if (flags.TryGetValue("hp", out var hp)) MaskClimb.Tougher = float.Parse(hp, System.Globalization.CultureInfo.InvariantCulture);
            if (flags.TryGetValue("twist", out var twist) && twist != "drawn")
            {
                var t = (ClimbTwist)Enum.Parse(typeof(ClimbTwist), twist);
                Setup.Twists = new[] { t, t, t };
            }
            Console.Error.WriteLine($"setup: refill {MaskClimb.Refill}, tier {Setup.Tier}, worn {string.Join(",", Setup.Worn)}, twist {(Setup.Twists == null ? "drawn" : Setup.Twists[0].ToString())}");
        }
        if (flags.ContainsKey("depth")) depth = int.Parse(flags["depth"]);
        if (flags.ContainsKey("pace")) pace = float.Parse(flags["pace"], System.Globalization.CultureInfo.InvariantCulture);
        if (args.Length > 0 && args[0] == "stream")
        {
            // The editor's bots (unity/Assets/Editor/ClimbStreamBot.cs, compiled in): the starting three, one-sided.
            int seeds = args.Length > 1 ? int.Parse(args[1]) : 160;
            var cells = from who in new[] { ClimbStreamBot.Who.Skilled, ClimbStreamBot.Who.Learner, ClimbStreamBot.Who.Masher }
                        from t in new[] { 1, 2, 3 } select (who, t);
            foreach (var line in cells.AsParallel().AsOrdered().Select(x =>
                $"{x.who,-8} climb {x.t}: {ClimbStreamBot.Play(x.who, x.t, new[] { 0, 1, 2 }, false, false, seeds)}")) Console.WriteLine(line);
            return;
        }
        if (args.Length > 0 && args[0] == "hands")
        {
            // How the row is used, all else equal (unity/Assets/Editor/ClimbRunBot.cs). Name:value sets a rules number first.
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            var tiers = new[] { 1, 2, 3 };
            var cells = from who in new[] { ClimbRunBot.Hand.Masher, ClimbRunBot.Hand.Holder, ClimbRunBot.Hand.Planner }
                        from t in tiers select (who, t);
            foreach (var line in cells.AsParallel().AsOrdered().Select(x =>
                $"{x.who,-8} climb {x.t}: {ClimbRunBot.Play(x.who, x.t, new[] { 0, 1, 2 }, false)}")) Console.WriteLine(line);
            return;
        }
        if (args.Length > 0 && args[0] == "first")
        {
            // `first [seeds]`: climb 1 at a person's pace, with five sets of masks.
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            int each = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).FirstOrDefault();
            var cells = from w in new[] { new[] { 0, 1, 2 }, new[] { 5, 2, 7 }, new[] { 5, 4, 3 }, new[] { 6, 0, 1 }, new[] { 8, 9, 1 } }
                from h in new[] { ClimbRunBot.Hand.Masher, ClimbRunBot.Hand.Any, ClimbRunBot.Hand.Holder } from pc in new[] { .6f, 1f, 1.3f, 1.6f } select (w, h, pc);
            foreach (var line in cells.AsParallel().AsOrdered().Select(x => ClimbRunBot.First(x.h, x.pc, each == 0 ? 100 : each, x.w))) Console.WriteLine(line);
            return;
        }
        if (args.Length > 0 && args[0] == "runs")
        {
            // Whole runs: `runs [seeds] [acts]` for the five hands (hand=Any,Masher: only these), `cards [seeds]` for each row card alone (three acts).
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            var nums = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).ToArray();
            int runs = nums.Length > 0 ? nums[0] : 160, acts = nums.Length > 1 ? nums[1] : 6;
            var hands = flags.TryGetValue("hand", out var only) ? only.Split(',').Select(x => (ClimbRunBot.Hand)Enum.Parse(typeof(ClimbRunBot.Hand), x)).ToArray() :
                new[] { ClimbRunBot.Hand.Any, ClimbRunBot.Hand.Masher, ClimbRunBot.Hand.Lights, ClimbRunBot.Hand.Holder, ClimbRunBot.Hand.Planner };
            foreach (var h in hands)
            {
                ClimbRunBot.FightTicks = ClimbRunBot.CrowdSum = ClimbRunBot.MiddleSum = ClimbRunBot.FrontSum = ClimbRunBot.DarkSum = ClimbRunBot.SparseTicks = 0;
                Console.Write($"{h}\n{InParts(h, runs, acts, -1)}");
                double ticks = Math.Max(1, ClimbRunBot.FightTicks);
                Console.WriteLine($"    on the roads {ClimbRunBot.CrowdSum / ticks:0.0} in the light and {ClimbRunBot.DarkSum / ticks:0.0} behind it, fewer than ten in sight {100 * ClimbRunBot.SparseTicks / ticks:0}% of the fight; {ClimbRunBot.MiddleSum / ticks:0.0} in the middle, the first at {ClimbRunBot.FrontSum / ticks:0}");
            }
            return;
        }
        // punch 40 pace=1.3: what one click does, floor by floor through whole runs: hits, monsters felled and damage a
        // cast, hits a second, the most of them in half a second, shots in the air (2026-12-23, "that umpf").
        if (args.Length > 0 && args[0] == "punch")
        {
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            int runs = args.Length > 1 ? int.Parse(args[1]) : 40;
            foreach (ClimbRunBot.Hand hand in new[] { ClimbRunBot.Hand.Any, ClimbRunBot.Hand.Holder, ClimbRunBot.Hand.Planner })
            {
                var sum = new double[3, 5, 8];
                System.Threading.Tasks.Parallel.For(1, runs + 1, seed =>
                {
                    var rng = new Random(seed * 7919 + 17);
                    var setup = new ClimbSetup { Tier = 1, Worn = Setup?.Worn ?? new[] { 0, 1, 2 }, Depth = depth, Run = true };
                    for (int a2 = 0; a2 < 3; a2++)
                    {
                        var c = new MaskClimb(seed * 31 + a2, setup);
                        var mine = new double[5, 8];
                        var times = new Queue<float>();
                        int was = 0; float last = 0;
                        ClimbRunBot.Ticked = m =>
                        {
                            int f = Math.Min(4, m.Floor);
                            mine[f, 0] += m.ClimbTime - last; last = m.ClimbTime;
                            int made = m.Casts[1] + m.Casts[2] + m.Casts[3];
                            mine[f, 1] += made - was; was = made;
                            foreach (var (effect, foe, amount) in m.Events)
                            {
                                if (foe == null) continue;
                                if (effect == Effect.Death && !foe.Routed) mine[f, 3]++;
                                else if (amount > 0 && (effect == Effect.Hit || effect == Effect.Jump || effect == Effect.Burn || effect == Effect.Burst || effect == Effect.Bolt || effect == Effect.Arc || effect == Effect.Crash))
                                { mine[f, 2]++; mine[f, 4] += amount; times.Enqueue(m.ClimbTime); }
                            }
                            while (times.Count > 0 && times.Peek() < m.ClimbTime - .5f) times.Dequeue();
                            mine[f, 5] = Math.Max(mine[f, 5], times.Count);
                            mine[f, 6] = Math.Max(mine[f, 6], m.Shots.Count);
                        };
                        ClimbRunBot.Climb(c, hand, rng, pace, .33);
                        ClimbRunBot.Ticked = null;
                        lock (sum) for (int f = 1; f < 5; f++) if (mine[f, 0] > 0) { for (int k = 0; k < 7; k++) sum[a2, f, k] += mine[f, k]; sum[a2, f, 7]++; }
                        if (c.State != Phase.Won) break;
                        c.DealSpoils();
                        while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                        setup = c.After();
                    }
                });
                Console.WriteLine($"{hand}, a cast every {pace:0.0#} s: climb.floor | hits a cast | felled a cast | damage a cast | hits a second | most in half a second | most shots up");
                for (int a2 = 0; a2 < 3; a2++) for (int f = 1; f < 5; f++)
                {
                    double met = sum[a2, f, 7], casts = Math.Max(1, sum[a2, f, 1]);
                    if (met == 0) continue;
                    Console.WriteLine($"  {a2 + 1}.{f} ({met:0}) | {sum[a2, f, 2] / casts:0.0} | {sum[a2, f, 3] / casts:0.0} | {sum[a2, f, 4] / casts:0} | {sum[a2, f, 2] / sum[a2, f, 0]:0.0} | {sum[a2, f, 5] / met:0} | {sum[a2, f, 6] / met:0}");
                }
            }
            return;
        }
        // boss 24: how long each climb's boss stands once it is in the light, what its moves came to, and the masks' health it cost.
        if (args.Length > 0 && args[0] == "boss")
        {
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            int runs = args.Length > 1 ? int.Parse(args[1]) : 30;
            var stood = new List<double>[3]; var moves = new double[3]; var cost = new double[3]; var fast = new double[3];
            for (int i = 0; i < 3; i++) stood[i] = new List<double>();
            System.Threading.Tasks.Parallel.For(1, runs + 1, seed =>
            {
                var rng = new Random(seed * 7919 + 17);
                var setup = new ClimbSetup { Tier = 1, Worn = Setup?.Worn ?? new[] { 0, 1, 2 }, Depth = depth, Run = true };
                for (int a2 = 0; a2 < 3; a2++)
                {
                    var c = new MaskClimb(seed * 31 + a2, setup);
                    float from = -1, to = -1; int health = 0, left = 0;
                    ClimbRunBot.Ticked = m =>
                    {
                        var b = m.BossFoe;
                        if (from < 0 && b != null && b.Visible && b.Delay <= 0) { from = m.ClimbTime; health = m.Health; }
                        if (from >= 0 && to < 0 && b == null) { to = m.ClimbTime; left = m.Health; }
                    };
                    ClimbRunBot.Climb(c, ClimbRunBot.Hand.Any, rng, pace, .33);
                    ClimbRunBot.Ticked = null;
                    lock (stood) if (from >= 0 && to >= 0) { stood[a2].Add(to - from); moves[a2] += c.MovesMade; cost[a2] += 100.0 * (health - left) / MaskClimb.MaxHealth; }
                    if (c.State != Phase.Won) break;
                    c.DealSpoils();
                    while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                    setup = c.After();
                }
            });
            for (int i = 0; i < 3; i++)
            {
                if (stood[i].Count == 0) continue;
                stood[i].Sort();
                int met = stood[i].Count;
                Console.WriteLine($"  climb {i + 1} ({met}): the boss stands {stood[i][met / 10]:0.0} / {stood[i][met / 2]:0.0} / {stood[i][met * 9 / 10]:0.0} s (a tenth, half, nine tenths), {moves[i] / met:0.0} moves, costs {cost[i] / met:0}% of the health");
            }
            return;
        }
        // nan 40: no place, height or wind-up of a monster ever stops being a number.
        if (args.Length > 0 && args[0] == "nan")
        {
            int runs = args.Length > 1 ? int.Parse(args[1]) : 40, bad = 0;
            System.Threading.Tasks.Parallel.For(1, runs + 1, seed =>
            {
                var rng = new Random(seed * 7919 + 17);
                var setup = new ClimbSetup { Tier = 1, Worn = Setup?.Worn ?? new[] { 0, 1, 2 }, Depth = depth, Run = true };
                for (int a2 = 0; a2 < 3; a2++)
                {
                    var c = new MaskClimb(seed * 31 + a2, setup);
                    float next = 0;
                    for (int i = 0; i < 40000 && c.State != MaskClimb.Phase.Won && c.State != MaskClimb.Phase.Lost; i++)
                    {
                        if (c.State == MaskClimb.Phase.Choosing) { c.Pick(rng.Next(c.Offer.Count)); continue; }
                        if (c.State == MaskClimb.Phase.Waiting || c.Time >= next && c.Row.Count > 0) { c.Play(rng.Next(Math.Max(1, c.Row.Count))); next = c.Time + 1; }
                        c.Advance(1 / 60f, false);
                        foreach (var e in c.Pack)
                            if (float.IsNaN(e.X + e.Height + e.Winding + e.Lift + e.Velocity + e.Recover + e.Stun + e.Chill))
                            {
                                Console.WriteLine($"seed {seed} climb {c.Tier} floor {c.Floor} wave {c.Wave} at {c.Time:0.00} s: monster {e.Source} small {e.Small} x {e.X} height {e.Height} winding {e.Winding} lift {e.Lift} velocity {e.Velocity} speed {e.Speed} mass {e.Mass} rushing {e.Rushing}");
                                System.Threading.Interlocked.Increment(ref bad);
                                i = 40000;
                                break;
                            }
                        c.Events.Clear();
                    }
                    if (c.State != MaskClimb.Phase.Won) return;
                    if (c.DealSpoils()) c.TakeSpoil(0);
                    setup = c.After();
                }
            });
            Console.WriteLine($"{runs} runs, {bad} with a bad number");
            return;
        }
        // out 40: how long a monster in the light can stand there and no hit may land on it (in the air, or a shot on its way).
        if (args.Length > 0 && args[0] == "out")
        {
            int runs = args.Length > 1 ? int.Parse(args[1]) : 40, long1 = 0, all = 0;
            float most = 0;
            string worst = "";
            System.Threading.Tasks.Parallel.For(1, runs + 1, seed =>
            {
                var rng = new Random(seed * 7919 + 17);
                var setup = new ClimbSetup { Tier = 1, Worn = seed % 3 == 0 ? new[] { 8, 3, 9 } : seed % 3 == 1 ? new[] { 0, 1, 2 } : new[] { 4, 5, 6 }, Depth = depth, Run = true };
                for (int a2 = 0; a2 < 3; a2++)
                {
                    var c = new MaskClimb(seed * 31 + a2, setup);
                    float next = 0;
                    var since = new Dictionary<int, float>();
                    for (int i = 0; i < 40000 && c.State != MaskClimb.Phase.Won && c.State != MaskClimb.Phase.Lost; i++)
                    {
                        if (c.State == MaskClimb.Phase.Choosing) { c.Pick(rng.Next(c.Offer.Count)); since.Clear(); continue; }
                        if (c.State == MaskClimb.Phase.Waiting || c.Time >= next && c.Row.Count > 0) { c.Play(rng.Next(Math.Max(1, c.Row.Count))); next = c.Time + 1.1f; }
                        c.Advance(1 / 60f, false);
                        foreach (var e in c.Pack)
                        {
                            if (e.Hp <= 0 || !e.Visible || !e.Aimed && e.Impact <= 0) { since.Remove(e.Id); continue; }
                            since[e.Id] = (since.TryGetValue(e.Id, out float t) ? t : 0) + 1 / 60f;
                            if (t < 1 && since[e.Id] >= 1) System.Threading.Interlocked.Increment(ref long1);
                            if (t == 0) System.Threading.Interlocked.Increment(ref all);
                            if (since[e.Id] > most) lock (since) { most = since[e.Id]; worst = $"seed {seed} climb {c.Tier} floor {c.Floor} at {c.Time:0.0} s: monster {e.Source} aimed {e.Aimed} thrown {e.Impact} x {e.X:0} height {e.Height:0} speed {e.Velocity:0}"; }
                        }
                        c.Events.Clear();
                    }
                    if (c.State != MaskClimb.Phase.Won) return;
                    if (c.DealSpoils()) c.TakeSpoil(0);
                    setup = c.After();
                }
            });
            Console.WriteLine($"{runs} runs: {all} times out of reach, {long1} of them for a second or more; the longest {most:0.0} s, {worst}");
            return;
        }
        // row 30 pace=1.1: what there is to choose from at a click (blocks and pieces in the row, the size cast), and where the
        // crowd's front stands (0: at the masks, 1: at the gate; only while somebody is in the light), how long nobody is in the light.
        if (args.Length > 0 && args[0] == "row")
        {
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            int runs = args.Length > 1 ? int.Parse(args[1]) : 30;
            foreach (ClimbRunBot.Hand hand in new[] { ClimbRunBot.Hand.Any, ClimbRunBot.Hand.Masher, ClimbRunBot.Hand.Holder })
            {
                var sum = new double[3, 5, 12];
                System.Threading.Tasks.Parallel.For(1, runs + 1, seed =>
                {
                    var rng = new Random(seed * 7919 + 17);
                    var setup = new ClimbSetup { Tier = 1, Worn = Setup?.Worn ?? new[] { 0, 1, 2 }, Depth = depth, Run = true };
                    for (int a2 = 0; a2 < 3; a2++)
                    {
                        var c = new MaskClimb(seed * 31 + a2, setup);
                        var mine = new double[5, 12];
                        int was = 0, rowWas = 0, piecesWas = 0, blocksWas = 0; float last = 0;
                        ClimbRunBot.Ticked = m =>
                        {
                            int f = Math.Min(4, m.Floor);
                            float dt = m.ClimbTime - last; last = m.ClimbTime;
                            int made = m.Casts[1] + m.Casts[2] + m.Casts[3], blocks = m.Casts[1] + 2 * m.Casts[2] + 3 * m.Casts[3];
                            if (made > was) { mine[f, 0] += made - was; mine[f, 1] += rowWas; mine[f, 2] += piecesWas; mine[f, 3] += blocks - blocksWas; }
                            was = made; blocksWas = blocks;
                            rowWas = m.Row.Count; piecesWas = 0;
                            for (int i = 0; i < m.Row.Count; i += Math.Max(1, m.SizeAt(i))) piecesWas++;
                            if (m.State != Phase.Fighting) return;
                            mine[f, 4] += dt;
                            float front = float.MaxValue; int near = 0, light = 0;
                            foreach (var e in m.Pack)
                            {
                                if (e.Hp <= 0 || !e.Visible || e.Delay > 0) continue;
                                light++;
                                front = Math.Min(front, e.X);
                                if (e.X < Front + (Edge - Front) * .25f) near++;
                            }
                            // The tail: nothing of this floor is still to set off.
                            if (light == 0 && m.Kills + m.Pack.Count >= m.Total && !m.Pack.Any(e => e.Delay > 0)) mine[f, 10] += dt;
                            if (light == 0) mine[f, 5] += dt; else { mine[f, 6] += dt; mine[f, 7] += dt * (front - Front) / (Edge - Front); mine[f, 8] += dt * light; if (near > 0) mine[f, 9] += dt; }
                        };
                        int health = c.Health;
                        ClimbRunBot.Climb(c, hand, rng, pace, .33);
                        ClimbRunBot.Ticked = null;
                        lock (sum) for (int f = 1; f < 5; f++) if (mine[f, 4] > 0) { for (int k = 0; k < 11; k++) sum[a2, f, k] += mine[f, k]; sum[a2, f, 11]++; }
                        if (c.State != Phase.Won) break;
                        c.DealSpoils();
                        while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                        setup = c.After();
                    }
                });
                Console.WriteLine($"{hand}, a cast every {pace:0.0#} s: climb.floor (met) | blocks in the row | pieces to choose from | blocks cast | nobody in the light % (at its end) | seconds | the front | in the light | somebody near the masks %");
                for (int a2 = 0; a2 < 3; a2++) for (int f = 1; f < 5; f++)
                {
                    double met = sum[a2, f, 11], casts = Math.Max(1, sum[a2, f, 0]), lit = Math.Max(.01, sum[a2, f, 6]);
                    if (met == 0) continue;
                    Console.WriteLine($"  {a2 + 1}.{f} ({met:0}) | {sum[a2, f, 1] / casts:0.0} | {sum[a2, f, 2] / casts:0.0} | {sum[a2, f, 3] / casts:0.00} | {100 * sum[a2, f, 5] / sum[a2, f, 4]:0} ({100 * sum[a2, f, 10] / sum[a2, f, 4]:0}) | {sum[a2, f, 4] / met:0} s | {sum[a2, f, 7] / lit:0.00} | {sum[a2, f, 8] / lit:0.0} | {100 * sum[a2, f, 9] / sum[a2, f, 4]:0}");
                }
            }
            return;
        }
        // shield 40: the shield bearers (MaskClimb.Shield.cs): how many a climb, how long one walks in the light until its shield
        // breaks, how many stand at the masks with it, and whether the row held a piece of three when it stepped into the light.
        if (args.Length > 0 && args[0] == "shield")
        {
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            int runs = args.Length > 1 ? int.Parse(args[1]) : 40;
            foreach (ClimbRunBot.Hand hand in new[] { ClimbRunBot.Hand.Any, ClimbRunBot.Hand.Masher, ClimbRunBot.Hand.Holder })
            {
                var times = new List<float>[3] { new List<float>(), new List<float>(), new List<float>() };
                var sum = new double[3, 6];
                System.Threading.Tasks.Parallel.For(1, runs + 1, seed =>
                {
                    var rng = new Random(seed * 7919 + 17);
                    var setup = new ClimbSetup { Tier = 1, Worn = Setup?.Worn ?? new[] { 0, 1, 2 }, Depth = depth, Run = true };
                    for (int a2 = 0; a2 < 3; a2++)
                    {
                        var c = new MaskClimb(seed * 31 + a2, setup);
                        var mine = new double[6];
                        var since = new Dictionary<Foe, float>();
                        var took = new List<float>();
                        var there = new HashSet<Foe>();
                        ClimbRunBot.Ticked = m =>
                        {
                            foreach (var e in m.Pack)
                            {
                                if (e.Needs <= 2 || !e.Visible || e.Hp <= 0) continue;
                                if (e.Armored && !since.ContainsKey(e)) { since[e] = m.ClimbTime; mine[0]++; if (m.Longest >= e.Needs) mine[1]++; }
                                if (e.Armored && e.Place >= 0 && e.X <= Front + e.Place * PlaceGap + 2 && there.Add(e)) mine[2]++;
                            }
                            foreach (var e in since.Keys.ToList())
                                if (!e.Armored || e.Hp <= 0 || !m.Pack.Contains(e)) { took.Add(m.ClimbTime - since[e]); since.Remove(e); }
                        };
                        ClimbRunBot.Climb(c, hand, rng, pace, .33);
                        ClimbRunBot.Ticked = null;
                        lock (sum) { for (int k = 0; k < 3; k++) sum[a2, k] += mine[k]; sum[a2, 5]++; times[a2].AddRange(took); }
                        if (c.State != Phase.Won) break;
                        c.DealSpoils();
                        while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                        setup = c.After();
                    }
                });
                for (int a2 = 0; a2 < 3; a2++)
                {
                    if (times[a2].Count == 0) continue;
                    times[a2].Sort();
                    var t = times[a2];
                    Console.WriteLine($"{hand} {pace:0.0#} s, climb {a2 + 1}: {sum[a2, 0] / sum[a2, 5]:0.0} bearers; a piece of {ShieldNeeds} in the row as it comes {100 * sum[a2, 1] / Math.Max(1, sum[a2, 0]):0}%; shield up {t[t.Count / 2]:0.0} s (median), {t[t.Count * 9 / 10]:0.0} s (one in ten longer); at the masks with it {100 * sum[a2, 2] / Math.Max(1, sum[a2, 0]):0}%");
                }
            }
            return;
        }
        // honest 30: how true the hover is. For every cast: who it said falls and did not (within 2.5 s of the click), and hits that
        // landed on somebody it did not show.
        if (args.Length > 0 && args[0] == "honest")
        {
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            int runs = args.Length > 1 ? int.Parse(args[1]) : 30;
            var sum = new double[3, 6];
            // By floor: hits the shots were given, hits that found somebody.
            var given = new double[3, 5, 2];
            // Hits that found nobody: those that came back to the big block's gauge, and those nothing came of.
            var lost = new double[3, 2];
            System.Threading.Tasks.Parallel.For(1, runs + 1, seed =>
            {
                var rng = new Random(seed * 7919 + 17);
                var setup = new ClimbSetup { Tier = 1, Worn = Setup?.Worn ?? new[] { 0, 1, 2 }, Depth = depth, Run = true };
                for (int a2 = 0; a2 < 3; a2++)
                {
                    var c = new MaskClimb(seed * 31 + a2, setup);
                    var waits = new List<(float Until, Foe[] Fall)>();
                    var mine = new double[6];
                    var known = new HashSet<Shot>();
                    var first = new List<(Shot Shot, int Hits, int Floor)>();
                    int on = c.Floor;
                    ClimbRunBot.Ticked = m =>
                    {
                        if (m.Floor != on) { on = m.Floor; waits.Clear(); }
                        foreach (var s in m.Shots)
                            if (s.Way != null && known.Add(s)) { mine[0]++; mine[1] += s.Way.Count; if (s.Landed == 0) first.Add((s, s.Left, m.Floor)); }
                        if (m.LastPlan != null)
                        {
                            var fall = new List<Foe>();
                            for (int i = 0; i < m.LastPlan.Count; i++) if ((m.LastPlan.Marks[i] & CastPreview.Mark.Kill) != 0) fall.Add(m.LastPlan.Hits[i]);
                            waits.Add((m.Time + 2.5f, fall.ToArray()));
                            m.LastPlan = null;
                        }
                        for (int i = waits.Count - 1; i >= 0; i--)
                            if (m.Time >= waits[i].Until || m.State != Phase.Fighting)
                            {
                                if (m.State == Phase.Fighting) foreach (var e in waits[i].Fall) { mine[2]++; if (e.Hp > 0) mine[3]++; else if (e.Through) mine[5]++; }
                                waits.RemoveAt(i);
                            }
                    };
                    ClimbRunBot.Climb(c, ClimbRunBot.Hand.Any, rng, pace, .33);
                    ClimbRunBot.Ticked = null;
                    mine[4] = c.OffWay;
                    lock (lost) { lost[a2, 0] += c.HitsBack; lost[a2, 1] += c.HitsLost; }
                    lock (given) foreach (var (s, h, f) in first) { given[a2, f, 0] += h; given[a2, f, 1] += Math.Min(h, s.Landed); }
                    lock (sum) for (int k = 0; k < 6; k++) sum[a2, k] += mine[k];
                    if (c.State != Phase.Won) break;
                    c.DealSpoils();
                    while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                    setup = c.After();
                }
            });
            for (int a2 = 0; a2 < 3; a2++)
                Console.WriteLine($"climb {a2 + 1}: {sum[a2, 0]:0} shots, {sum[a2, 1]:0} hits shown; {sum[a2, 4] / sum[a2, 1]:0.0%} of them went to somebody else; of {sum[a2, 2]:0} shown to fall {sum[a2, 3] / sum[a2, 2]:0.0%} still stood 2.5 s later, {sum[a2, 5] / sum[a2, 2]:0.0%} reached the masks first");
            for (int a2 = 0; a2 < 3; a2++)
                Console.WriteLine($"climb {a2 + 1}, hits a block says that find somebody, by floor: " + string.Join(", ", Enumerable.Range(1, 4).Select(f => $"{given[a2, f, 1] / Math.Max(1, given[a2, f, 0]):0%}")) +
                    $"; {lost[a2, 0] / runs:0} a climb came back to the gauge, {lost[a2, 1] / runs:0} lost, of {Enumerable.Range(1, 4).Sum(f => given[a2, f, 0]) / runs:0}");
            return;
        }
        if (args.Length > 0 && args[0] == "road")
        {
            // `road [climb] [seed]`: one climb second by second: wave, in the light small+bigger, behind it small+bigger, still to set off.
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            var nums = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).ToArray();
            var c = new MaskClimb(nums.Length > 1 ? nums[1] : 1, new ClimbSetup { Tier = nums.Length > 0 ? nums[0] : 1, Worn = new[] { 0, 1, 2 }, Run = true });
            var hand = flags.TryGetValue("hand", out var one) ? (ClimbRunBot.Hand)Enum.Parse(typeof(ClimbRunBot.Hand), one) : ClimbRunBot.Hand.Holder;
            int floor = 0;
            ClimbRunBot.Climb(c, hand, new Random(7), pace, .33, x =>
            {
                if (x.Floor != floor) { floor = x.Floor; Console.Write($"\nfloor {floor}:"); }
                int Count(bool small, bool lit) => x.Pack.Count(e => e.Small == small && e.Visible == lit && e.Hp > 0 && e.Delay <= 0);
                Console.Write($" {x.Wave}:{Count(true, true)}+{Count(false, true)}|{Count(true, false)}+{Count(false, false)}/{x.Pack.Count(e => e.Delay > 0)}");
            });
            Console.WriteLine($"\n{c.State}, {c.ClimbTime:0} s");
            return;
        }
        if (args.Length > 0 && args[0] == "leads")
        {
            // `leads [runs] [from] [to]`: each mask leading against the same three with no leader, for three hands (four acts).
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            var nums = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).ToArray();
            int runs = nums.Length > 0 ? nums[0] : 50, lo = nums.Length > 1 ? nums[1] : 0, hi = nums.Length > 2 ? nums[2] : MaskClimb.Kinds;
            for (int k = lo; k < hi; k++)
            {
                var w = k < 3 ? new[] { 0, 1, 2 } : new[] { k, 0, 1 };
                if (k == 6 || k == 7) w = new[] { k, 0, 1 };
                string One(ClimbRunBot.Hand h)
                {
                    float Idle() { float s = 100f * ClimbRunBot.IdleTicks / Math.Max(1, ClimbRunBot.FightTicks); ClimbRunBot.IdleTicks = ClimbRunBot.FightTicks = 0; return s; }
                    var none = InParts(h, runs, 7, -1, w); float idle = Idle();
                    var with = InParts(h, runs, 7, -1, w, k); float idleWith = Idle();
                    return $"{h}: acts {none.Acts / runs:0.00} -> {with.Acts / runs:0.00}, climb 1 {100 * none.Won[0] / runs}% -> {100 * with.Won[0] / runs}%, health {100 * none.Health[0] / Math.Max(1, none.Won[0]):0} -> {100 * with.Health[0] / Math.Max(1, with.Won[0]):0}, {none.Seconds[0] / runs:0} -> {with.Seconds[0] / runs:0} s, nothing to click {idle:0}% -> {idleWith:0}%";
                }
                Console.WriteLine($"{ClimbLeads.Names[k],-12} {One(ClimbRunBot.Hand.Any)}\n{"",13}{One(ClimbRunBot.Hand.Holder)}\n{"",13}{One(ClimbRunBot.Hand.Planner)}");
            }
            return;
        }
        if (args.Length > 0 && args[0] == "ways")
        {
            // `ways [players] [hours]`: the minute each way to lead is earned, by mask and by order (medians), and the deeds a climb.
            var nums = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).ToArray();
            int players = nums.Length > 0 ? nums[0] : 24, hours = nums.Length > 1 ? nums[1] : 6;
            foreach (var h in new[] { ClimbRunBot.Hand.Any, ClimbRunBot.Hand.Holder })
            {
                var deeds = new double[MaskClimb.Kinds, 2];
                var all = Enumerable.Range(1, players).AsParallel().Select(i => ClimbRunBot.Earned(h, i, hours, pace, deeds)).ToArray();
                string Mid(IEnumerable<double> x) { var v = x.Select(a => a < 0 ? 9999 : a).OrderBy(a => a).ToArray(); double m = v[v.Length / 2]; return m > 9000 ? "-" : $"{m:0}"; }
                Console.WriteLine($"{h}: in order, minutes {string.Join(" ", Enumerable.Range(0, MaskClimb.Kinds).Select(n => Mid(all.Select(a => a.Select(x => x < 0 ? 9999 : x).OrderBy(x => x).ElementAt(n)))))}");
                for (int k = 0; k < MaskClimb.Kinds; k++) Console.WriteLine($"   {ClimbBook.MaskNames[k],-12} {Mid(all.Select(a => a[k])),4} min, {deeds[k, 0] / Math.Max(1, deeds[k, 1]):0.0} a climb of {ClimbLeads.DeedAt[k]}");
            }
            return;
        }
        if (args.Length > 0 && args[0] == "feel")
        {
            // `feel [runs]`: does the row give a choice, and is a wave seen coming? By climb: the pieces and blocks in the row at a
            // click and how many are cast; how many each piece would fell (the best one, the middle one); the share of the fight with
            // nobody in the light, a lull's length and the blocks it leaves; the blocks in the row over time while somebody is there
            // and the share of it with two or fewer; where they fall (0 the masks, 100 the light's end), small ones and bigger ones,
            // and the share that falls in the near half; the health lost; clicks a wave. `lesson`: climb 1 as a first climb; `master=1`: every mask with that many of its lasting steps,
            // `start=3`: the run begins with all three at that level.
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            int runs = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).FirstOrDefault();
            if (runs == 0) runs = 16;
            foreach (var h in flags.TryGetValue("hand", out var one) ? one.Split(',').Select(x => (ClimbRunBot.Hand)Enum.Parse(typeof(ClimbRunBot.Hand), x)).ToArray() : new[] { ClimbRunBot.Hand.Masher, ClimbRunBot.Hand.Any, ClimbRunBot.Hand.Holder })
            {
                var sum = new double[3, 30];
                System.Threading.Tasks.Parallel.For(1, runs + 1, seed =>
                {
                    var rng = new Random(seed * 7919 + 17);
                    var setup = new ClimbSetup { Tier = 1, Worn = flags.TryGetValue("worn", out var on) ? on.Split(',').Select(int.Parse).ToArray() : new[] { 0, 1, 2 }, Run = true, Lessons = flags.ContainsKey("lesson"),
                        Mastery = flags.TryGetValue("master", out var steps) ? Enumerable.Repeat(int.Parse(steps), MaskClimb.Kinds).ToArray() : null };
                    var see = new CastPreview();
                    for (int act = 0; act < 3; act++)
                    {
                        var c = new MaskClimb(seed * 31 + act, setup);
                        if (act == 0 && flags.TryGetValue("start", out var begins)) foreach (int k in c.Worn) c.Levels[k] = int.Parse(begins);
                        var n = new double[30];
                        double lull = 0, low = 1; float last = 0; bool lit = false;
                        ClimbRunBot.Picking = (m, at) =>
                        {
                            var fells = new System.Collections.Generic.List<int>();
                            int mine = 0;
                            for (int k = 0; k < m.Row.Count; k += m.Span(k))
                            {
                                if (m.Row[k].Ice > 0) continue;
                                int f = 0;
                                if (m.Preview(k, see)) for (int j = 0; j < see.Count; j++) if ((see.Marks[j] & CastPreview.Mark.Kill) != 0) f++;
                                fells.Add(f);
                                if (k == at) mine = f;
                            }
                            fells.Sort();
                            n[0]++; n[1] += fells.Count; n[2] += m.Row.Count; n[3] += m.Row[at].Big ? 0 : m.SizeAt(at);
                            n[4] += fells.Count > 0 ? fells[fells.Count - 1] : 0; n[5] += fells.Count > 0 ? fells[fells.Count / 2] : 0; n[6] += mine;
                            if (fells.Count > 1) n[7]++;
                        };
                        ClimbRunBot.Ticked = m =>
                        {
                            double dt = Math.Max(0, m.ClimbTime - last); last = m.ClimbTime;
                            if (m.State != Phase.Fighting) return;
                            float near = MaskClimb.Lit;
                            foreach (var e in m.Pack) if (e.Hp > 0 && e.Visible) near = Math.Min(near, e.X);
                            bool now = near < MaskClimb.Lit;
                            n[8] += dt;
                            if (!now) { n[9] += dt; lull += dt; }
                            else
                            {
                                if (!lit && lull > 1.5) { n[10]++; n[11] += lull; n[12] += m.Row.Count; }
                                lull = 0;
                                n[13] += dt * m.Row.Count; n[14] += dt; if (m.Row.Count <= 2) n[15] += dt;
                            }
                            lit = now;
                            foreach (var (effect, foe, _) in m.Events)
                                if (effect == Effect.Death && foe != null && !foe.Routed && !foe.Boss)
                                {
                                    double way = Math.Max(0, foe.X - MaskClimb.Front) / (MaskClimb.Lit - MaskClimb.Front);
                                    int at = foe.Small ? 19 : 22;
                                    n[at]++; n[at + 1] += Math.Min(1.3, way); if (way < .5) n[at + 2]++;
                                }
                            double have = 0, all = 0; foreach (int k in m.Worn) have += m.Masks[k];
                            all = m.FullHealth; low = Math.Min(low, have / Math.Max(1, all));
                        };
                        ClimbRunBot.Climb(c, h, rng, pace, .33);
                        ClimbRunBot.Ticked = null; ClimbRunBot.Picking = null;
                        n[16] = 1; n[17] = c.State == Phase.Won ? 1 : 0; n[18] = (c.Floor - 1) * 3 + c.Wave;
                        n[25] = low;
                        lock (sum) for (int k = 0; k < 30; k++) sum[act, k] += n[k];
                        if (c.State != Phase.Won) break;
                        if (act == 0 && flags.TryGetValue("wear", out var puton)) c.TradeIn(int.Parse(puton), 2);
                        c.DealSpoils();
                        while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                        setup = c.After();
                    }
                });
                for (int t = 0; t < 3; t++)
                {
                    double S(int k) => sum[t, k]; double D(double a, double b) => b > 0 ? a / b : 0;
                    if (S(16) == 0) continue;
                    Console.WriteLine($"  {h,-7} {t + 1}: won {S(17):0}/{S(16):0} {D(S(8), S(16)):0}s | at a click {D(S(1), S(0)):0.0} pieces of {D(S(2), S(0)):0.0} blocks, casts {D(S(3), S(0)):0.0} | fells best {D(S(4), S(0)):0.0} middle {D(S(5), S(0)):0.0} his {D(S(6), S(0)):0.0} | dark {100 * D(S(9), S(8)):0}%, lull {D(S(11), S(10)):0.0}s x{D(S(10), S(16)):0} leaves {D(S(12), S(10)):0.0} | row {D(S(13), S(14)):0.0}, {100 * D(S(15), S(14)):0}% at 2 or fewer | small fall at {100 * D(S(20), S(19)):0} ({100 * D(S(21), S(19)):0}% near), big at {100 * D(S(23), S(22)):0} ({100 * D(S(24), S(22)):0}% near) | low {100 * D(S(25), S(16)):0}% | {D(S(0), S(18)):0.0} clicks a wave");
                }
            }
            return;
        }
        if (args.Length > 0 && args[0] == "loss")
        {
            // `loss [runs]`: how climbs are lost: seconds from 70% and from 40% of the health to the end, who broke the masks, and
            // how low the health went in those won. Rules as `Name:value`.
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            int runs = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).FirstOrDefault();
            if (runs == 0) runs = 40;
            var hands = flags.TryGetValue("hand", out var one) ? new[] { (ClimbRunBot.Hand)Enum.Parse(typeof(ClimbRunBot.Hand), one) } : new[] { ClimbRunBot.Hand.Any, ClimbRunBot.Hand.Holder };
            foreach (var h in hands)
            {
                var all = Enumerable.Range(1, runs).AsParallel().Select(seed =>
                {
                    var got = new System.Collections.Generic.List<(int Tier, bool Won, double Low, double From70, double From40, double Hurt, string Who, double Time, double Bumps, double Left, double Lone, bool Told)>();
                    var rng = new Random(seed * 7919 + 17);
                    var setup = new ClimbSetup { Tier = 1, Worn = flags.TryGetValue("worn", out var set) ? set.Split(',').Select(int.Parse).ToArray() : new[] { 0, 1, 2 }, Run = true, Depth = flags.TryGetValue("depth", out var dp) ? int.Parse(dp) : 1 };
                    for (int act = 0; act < 3; act++)
                    {
                        var c = new MaskClimb(seed * 31 + act, setup);
                        float full = 0; foreach (int k in c.Worn) full += c.Masks[k];
                        double low = 1, at70 = 0, at40 = 0, hurt = 0, was = 1;
                        // At the moment a charge can be stopped: is there a joined piece in the row, and was there one while it ran in?
                        var seen = new System.Collections.Generic.HashSet<MaskClimb.Foe>(); int nows = 0, had = 0, could = 0; bool Pair(MaskClimb x) { for (int i = 0; i < x.Row.Count; i += x.Span(i)) if (x.Span(i) >= x.SmashSize && x.Row[i].Ice <= 0 && !x.Row[i].Big) return true; return false; }
                        var ran = new System.Collections.Generic.HashSet<MaskClimb.Foe>();
                        ClimbRunBot.Ticked = x =>
                        {
                            if (!(x.Charger is MaskClimb.Foe e) || !e.Rushing || e.Aimed || e.Winding <= 0) return;
                            if (Pair(x)) ran.Add(e);
                            if (!e.InReach || !seen.Add(e)) return;
                            nows++; if (Pair(x)) had++; if (ran.Contains(e)) could++;
                        };
                        ClimbRunBot.Climb(c, h, rng, pace, flags.TryGetValue("turns", out var tn) ? double.Parse(tn, System.Globalization.CultureInfo.InvariantCulture) : .33, x =>
                        {
                            float now = 0; foreach (int k in x.Worn) now += x.Masks[k];
                            double share = now / full;
                            if (share < was - .005) hurt++;
                            was = share;
                            low = Math.Min(low, share);
                            if (share >= .7) at70 = x.ClimbTime;
                            if (share >= .4) at40 = x.ClimbTime;
                        });
                        bool won = c.State == MaskClimb.Phase.Won;
                        string who = string.Join(" ", c.Breaks.Where(b => b.Floor == c.Floor).Select(b => (b.Charge ? "charge" : b.Boss ? "boss" : "swing")));
                        got.Add((act + 1, won, low, c.ClimbTime - at70, c.ClimbTime - at40, hurt, $"f{c.Floor}w{c.Wave} {who}", c.ClimbTime, c.Bumps, was, (double)c.Lone.Sum() / Math.Max(1, c.Casts.Sum()), c.MostlyLone));
                        lock (Charges) { ClimbRunBot.Ticked = null; Charges.Add((act + 1, c.ChargesTaken, c.Bumps, c.SwingsLanded, nows, had, could)); }
                        if (!won) break;
                        c.DealSpoils();
                        while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                        setup = c.After();
                    }
                    return got;
                }).SelectMany(x => x).ToArray();
                for (int t = 1; t <= 3 && flags.ContainsKey("turns"); t++) { var z = Charges.Where(a => a.Tier == t).ToArray(); if (z.Length > 0) Console.WriteLine($"   climb {t}: charges taken {z.Average(a => a.Taken):0.0}, thrown back {z.Average(a => a.Bumps):0.0}, swings landed {z.Average(a => a.Swings):0.0}, charges in reach {z.Average(a => a.Nows):0.0}, a pair in the row then {100 * z.Sum(a => a.Had) / Math.Max(1, z.Sum(a => a.Nows)):0}%, or while it ran in {100 * z.Sum(a => a.Could) / Math.Max(1, z.Sum(a => a.Nows)):0}%"); }
                Charges.Clear();
                double Mid(System.Collections.Generic.IEnumerable<double> x) { var v = x.OrderBy(a => a).ToArray(); return v.Length == 0 ? 0 : v[v.Length / 2]; }
                for (int t = 1; t <= 3; t++)
                {
                    var w = all.Where(a => a.Tier == t && a.Won).ToArray(); var l = all.Where(a => a.Tier == t && !a.Won).ToArray();
                    Console.WriteLine($"{h} climb {t}: won {w.Length}/{w.Length + l.Length}, lowest health in those {100 * Mid(w.Select(a => a.Low)):0}%, left {100 * w.Select(a => a.Left).DefaultIfEmpty().Average():0}%, seconds with a loss of health {Mid(w.Select(a => a.Hurt)):0} of {Mid(w.Select(a => a.Time)):0}, {Mid(w.Select(a => a.Bumps)):0} small ones got through; " +
                        $"lost: from 70% to the end {Mid(l.Select(a => a.From70)):0.0} s, from 40% {Mid(l.Select(a => a.From40)):0.0} s; " +
                        $"lone blocks of masks best joined: {100 * Mid(l.Select(a => a.Lone)):0}% of the clicks in those lost ({l.Count(a => a.Told)} told so), {100 * Mid(w.Select(a => a.Lone)):0}% in those won");
                    foreach (var g in l.GroupBy(a => a.Who).OrderByDescending(g => g.Count()).Take(4)) Console.WriteLine($"     {g.Count()}x {g.Key}");
                }
            }
            return;
        }
        if (args.Length > 0 && args[0] == "far")
        {
            // `far [runs] [climbs] lit=6 depth=1 worn=0,1,2 pace= hand=`: how far a run goes with so many lights of the road lit.
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            var nums = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).ToArray();
            int runs = nums.Length > 0 ? nums[0] : 40, most = nums.Length > 1 ? nums[1] : 9;
            int lit = flags.TryGetValue("lit", out var ls) ? int.Parse(ls) : 0, deep = flags.TryGetValue("depth", out var ds) ? int.Parse(ds) : 1;
            var hand = flags.TryGetValue("hand", out var hs) ? (ClimbRunBot.Hand)Enum.Parse(typeof(ClimbRunBot.Hand), hs) : ClimbRunBot.Hand.Any;
            var set = flags.TryGetValue("worn", out var ws) ? ws.Split(',').Select(int.Parse).ToArray() : new[] { 0, 1, 2 };
            var won = new int[most + 1]; var low = new List<double>[most]; for (int i = 0; i < most; i++) low[i] = new List<double>();
            var boss = new double[most]; var tried = new int[most]; var time = new double[most];
            System.Threading.Tasks.Parallel.For(1, runs + 1, seed =>
            {
                var rng = new Random(seed * 7919 + 17); var p = new ClimbProgress { Ink = 99999 };
                for (int i = 0; i < lit; i++) p.TakeLight(p.NextLight());
                var setup = p.Setup(1, set, 1); setup.Run = true; setup.Depth = deep;
                int act = 0;
                for (; act < most; act++)
                {
                    var c = new MaskClimb(seed * 31 + act, setup);
                    double least = 1;
                    ClimbRunBot.Ticked = m => { double h = m.Worn.Sum(k => m.Masks[k]) / (double)m.Worn.Sum(k => m.Full(k)); if (h < least) least = h; };
                    ClimbRunBot.Climb(c, hand, rng, pace, .33); ClimbRunBot.Ticked = null;
                    lock (won) { tried[act]++; time[act] += c.ClimbTime; if (c.State == Phase.Won) low[act].Add(least); }
                    if (c.State != Phase.Won) break;
                    c.DealSpoils(); while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                    setup = c.After();
                }
                lock (won) won[act]++;
            });
            Console.WriteLine($"{hand} {pace:0.0} s, {lit} lit, depth {deep}: climbs won " + string.Join(" ", Enumerable.Range(1, most).Select(i => $"{100 * low[i - 1].Count / (double)runs:0}%")) +
                "; lowest health " + string.Join(" ", low.Select(l => l.Count == 0 ? "-" : $"{100 * l.OrderBy(x => x).ElementAt(l.Count / 2):0}%")) + "; s " + string.Join(" ", Enumerable.Range(0, most).Select(i => tried[i] == 0 ? "-" : $"{time[i] / tried[i]:0}")));
            return;
        }
        if (args.Length > 0 && args[0] == "lights")
        {
            // `lights [players] [runs]`: the road of lights run after run, each player at his own pace of clicking (the learner
            // starts at 2 s a click and ends at 1.2 s). A run goes on until it is lost. who= learner, steady or good alone.
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            var nums = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).ToArray();
            int players = nums.Length > 0 ? nums[0] : 12, runs = nums.Length > 1 ? nums[1] : 24;
            foreach (var (who, hand, from, to) in new[] { ("learner", ClimbRunBot.Hand.Any, 2.0, 1.2), ("steady", ClimbRunBot.Hand.Any, 1.4, 1.1), ("good", ClimbRunBot.Hand.Holder, 1.2, 1.0) })
            {
                if (flags.TryGetValue("who", out var only) && only != who) continue;
                var lit = new double[runs]; var ink = new double[runs]; var min = new double[runs]; var acts = new double[runs]; var dry = new double[runs];
                System.Threading.Tasks.Parallel.For(1, players + 1, seed =>
                {
                    var rng = new Random(seed * 7919 + 17); var p = new ClimbProgress(); double clock = 0;
                    for (int run = 0; run < runs; run++)
                    {
                        float beat = (float)(from + (to - from) * Math.Min(1, run / 10.0));
                        var setup = p.Setup(1, new[] { 0, 1, 2 }, 1); setup.Run = true; int won = 0, was = p.Earned;
                        for (int act = 0; act < 12; act++)
                        {
                            var c = new MaskClimb(seed * 1009 + run * 41 + act, setup);
                            ClimbRunBot.Climb(c, hand, rng, beat, .33); clock += c.ClimbTime + 40; p.Finish(c);
                            if (c.State != Phase.Won) break;
                            won++; c.DealSpoils(); while (c.SpoilsUp) c.TakeSpoil(rng.Next(c.Offer.Count));
                            setup = c.After(); setup.Locked = p.LockedCards;
                        }
                        clock += 30; int had = p.Lights().Lit;
                        for (int i = 0; i < 40; i++) { var n = p.NextLight(); if (n.Mastery || !p.TakeLight(n)) break; }
                        lock (lit) { lit[run] += p.Lights().Lit; ink[run] += p.Earned - was; min[run] += clock / 60; acts[run] += won; if (p.Lights().Lit == had) dry[run]++; }
                    }
                });
                string Row(double[] v, string f = "0") => string.Join(" ", v.Select(x => (x / players).ToString(f).PadLeft(4)));
                Console.WriteLine($"{who}\n  lights  {Row(lit, "0.0")}\n  ink     {Row(ink)}\n  climbs  {Row(acts, "0.0")}\n  minutes {Row(min)}\n  nothing {Row(dry, "0.0")}");
            }
            return;
        }
        if (args.Length > 0 && args[0] == "town")
        {
            // `town [players] [runs]`: how the town fills, run after run; a player who never wins (55 ink a run) first.
            var nums = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).ToArray();
            int players = nums.Length > 0 ? nums[0] : 16, runs = nums.Length > 1 ? nums[1] : 20;
            foreach (int pay in new[] { 40, 55, 70 })
                foreach (bool lights in new[] { true, false })
                {
                    var t = ClimbRunBot.Town(ClimbRunBot.Hand.Any, 1, 40, pace, pay, lights);
                    Console.WriteLine($"never wins, {pay} ink a run, {(lights ? "lights first" : "cheapest first")}: lit {string.Join(" ", t.After)}, first mask after run {t.Bought}");
                }
            foreach (var h in new[] { ClimbRunBot.Hand.Any, ClimbRunBot.Hand.Masher, ClimbRunBot.Hand.Holder })
            {
                var all = Enumerable.Range(1, players).AsParallel().Select(i => ClimbRunBot.Town(h, i, runs, pace)).ToArray();
                double Mid(IEnumerable<double> x) { var v = x.OrderBy(a => a).ToArray(); return v[v.Length / 2]; }
                Console.WriteLine($"{h}: lit after each run {string.Join(" ", Enumerable.Range(0, runs).Select(r => Mid(all.Select(a => (double)a.After[r]))))}; runs with nothing new of the first ten {all.Average(a => a.New.Take(10).Count(n => n == 0)):0.0}; first mask after run {Mid(all.Select(a => a.Bought < 0 ? 99.0 : a.Bought))}; all lit at {Mid(all.Select(a => a.Full < 0 ? 9999 : a.Full)):0} min");
            }
            return;
        }
        if (args.Length > 0 && args[0] == "tolls")
        {
            // `tolls [runs]`: each curse of the bell against none, for three hands: climbs won, minutes, ink, ink a minute.
            int runs = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).FirstOrDefault();
            if (runs == 0) runs = 64;
            int parts = Math.Min(16, runs), each = runs / parts;
            foreach (var h in new[] { ClimbRunBot.Hand.Any, ClimbRunBot.Hand.Holder, ClimbRunBot.Hand.Planner })
                for (int curse = -1; curse < ClimbTown.Tolls; curse++)
                {
                    int which = curse;
                    var t = Enumerable.Range(0, parts).AsParallel().Select(i => ClimbRunBot.Tolled(h, which, each, pace, 1 + i * each)).ToArray();
                    double acts = t.Average(x => x.Acts), min = t.Average(x => x.Minutes), ink = t.Average(x => x.Ink);
                    Console.WriteLine($"{h,-8} {(curse < 0 ? "none" : ((ClimbCurse)curse).ToString()),-10} acts {acts:0.00}, {min:0.0} min, ink {ink:0} a run, {ink / min:0.0} a minute");
                }
            return;
        }
        if (args.Length > 0 && args[0] == "find")
        {
            // `find [players] [hours]`: the minutes of play at which half, 9 in 10 and all of the things to meet were met.
            var nums = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).ToArray();
            int players = nums.Length > 0 ? nums[0] : 24, hours = nums.Length > 1 ? nums[1] : 6;
            foreach (var h in new[] { ClimbRunBot.Hand.Any, ClimbRunBot.Hand.Holder })
            {
                var all = Enumerable.Range(1, players).AsParallel().Select(i => ClimbRunBot.FirstMet(h, i, hours, pace)).ToArray();
                // Before 2026-12-22's second hand: the first 13 cards, twists and bosses.
                foreach (bool old in new[] { true, false })
                {
                    double At(double[] m, double share)
                    {
                        var t = m.Where((_, i) => !old || i < 13 || i >= RowCards.Count && i < RowCards.Count + 9).Select(x => x < 0 ? hours * 60 : x).OrderBy(x => x).ToArray();
                        return t[Math.Min(t.Length - 1, (int)Math.Ceiling(share * t.Length) - 1)];
                    }
                    string Mid(double share) { var v = all.Select(m => At(m, share)).OrderBy(x => x).ToArray(); double x = v[v.Length / 2]; return x >= hours * 60 ? $"over {hours * 60}" : $"{x:0}"; }
                    Console.WriteLine($"{h,-7} {(old ? "what there was" : "with the new  ")}: half met at {Mid(.5)} min, 9 in 10 at {Mid(.9)}, all at {Mid(1)}");
                }
            }
            return;
        }
        if (args.Length > 0 && args[0] == "cards")
        {
            foreach (var a in args.Skip(1).Where(x => x.Contains(':'))) SetRule(a);
            int runs = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).FirstOrDefault();
            if (runs == 0) runs = 160;
            // `cards 200 0 6` weighs only the cards 0 to 5 beside none, so the list can run in parts at the same time.
            var span = args.Skip(1).Where(x => int.TryParse(x, out _)).Select(int.Parse).ToArray();
            int lo = span.Length > 2 ? span[1] : -1, hi = span.Length > 2 ? span[2] : RowCards.Count;
            for (int i = lo; i < hi; i++)
            {
                var m = InParts(ClimbRunBot.Hand.Masher, runs, 3, i);
                var p = InParts(ClimbRunBot.Hand.Planner, runs, 7, i);
                Console.WriteLine($"{(i < 0 ? "(none)" : RowCards.Names[i]),-14} acts won: masher {m.Acts / runs:0.00} (climb 3 {100 * m.Won[2] / runs}%), planner {p.Acts / runs:0.00} (climb 3 {100 * p.Won[2] / runs}%), chain {p.Best / runs:0.0}");
            }
            return;
        }
        if (args.Length > 0 && args[0] == "dump")
        {
            // One line per seed and bot, to diff the rules against an earlier build.
            int count = int.Parse(args[1]);
            foreach (var bot in args[2].Split(','))
                foreach (var (s, x) in Enumerable.Range(1, count).AsParallel().AsOrdered().Select(s => (s, Run(bot, s))))
                    Console.WriteLine($"{bot} {s} {x.Won} {x.Floor} {string.Join(",", x.EndHp)} {x.Secs:0.000} {x.Hurts} {x.Hurt} {x.Smash} {x.Rev} {x.Breaks} {x.Left} {x.Why}");
            return;
        }
        int n = args.Length > 0 ? int.Parse(args[0]) : 512; var dtEnv = Environment.GetEnvironmentVariable("DT"); if (dtEnv != null) Dt = 1f/float.Parse(dtEnv);
        var bots = args.Length > 1 ? args[1].Split(',') : new[] { "mashA", "mashB", "plain", "timing" };
        if (args.Length > 2) { var r = Run(bots[0], int.Parse(args[2])); Console.WriteLine($"won {r.Won} floor {r.Floor} hp {string.Join(",", r.EndHp)} {r.Why}"); return; }
        Console.WriteLine("| Bot | Climbs won | Clear F1 | F2 | F3 | Reached 1/2/3/4 | Median HP end F1 | F2 | F3 | F4 | stuck |");
        Console.WriteLine("|---|---:|---:|---:|---:|---|---:|---:|---:|---:|---:|");
        foreach (var bot in bots)
        {
            var rs = Enumerable.Range(1, n).AsParallel().Select(s => Run(bot, s)).ToList();
            int won = rs.Count(x => x.Won);
            string pct(int k) => $"{100.0 * k / n:0}%";
            int clear(int f) => rs.Count(x => x.EndHp[f] >= 0);
            var reached = string.Join("/", Enumerable.Range(1, 4).Select(f => rs.Count(x => x.Floor == f && !x.Won) + (f == 4 ? 0 : 0)));
            Console.WriteLine($"| {bot} | {won}/{n} ({pct(won)}) | {pct(clear(0))} | {pct(clear(1))} | {pct(clear(2))} | lost on {reached} | {Med(rs.Where(x => x.EndHp[0] >= 0).Select(x => x.EndHp[0]))} | {Med(rs.Where(x => x.EndHp[1] >= 0).Select(x => x.EndHp[1]))} | {Med(rs.Where(x => x.EndHp[2] >= 0).Select(x => x.EndHp[2]))} | {Med(rs.Where(x => x.EndHp[3] >= 0).Select(x => x.EndHp[3]))} | {rs.Count(x => x.Why != "lost" && !x.Won)} |");
            if (bot=="timing") Console.Error.WriteLine($"   rush answered by group {RushPlay}");
            Console.Error.WriteLine($"   {bot}: wins with 3/2/1 masks left {rs.Count(x=>x.Won&&x.Left==3)}/{rs.Count(x=>x.Won&&x.Left==2)}/{rs.Count(x=>x.Won&&x.Left==1)}, masks broken per climb {rs.Average(x=>x.Breaks):0.0}");
            Console.Error.WriteLine($"   {bot}: row empty {100*rs.Sum(x=>x.Empty)/Math.Max(1e-6f,rs.Sum(x=>x.Fight)):0.0}% of fight time, {rs.Average(x=>x.Empty):0.0} s per climb");
            Console.Error.WriteLine($"   {bot}: wave gap (last kill to next leader on screen) mean {rs.Sum(x=>x.GapSum)/Math.Max(1,rs.Sum(x=>x.Gaps)):0.00} s, worst {rs.Max(x=>x.GapMax):0.00} s; pick to the next floor's leader on screen mean {rs.Sum(x=>x.PickSum)/Math.Max(1,rs.Sum(x=>x.Picks)):0.00} s, worst {rs.Max(x=>x.PickMax):0.00} s");
            if (bot=="click100") Console.Error.WriteLine($"   click100: {rs.Average(x=>x.Clicks):0} clicks per climb; refused per climb: rest {rs.Average(x=>x.Refused[0]):0.0} ({rs.Average(x=>x.Refused[0])*.1:0.0} s), no leader {rs.Average(x=>x.Refused[1]):0.0}, leader off screen {rs.Average(x=>x.Refused[2]):0.0}, other {rs.Average(x=>x.Refused[3]):0.0}; climbs with any refusal {rs.Count(x=>x.Refused.Sum()>0)}/{n}");
            Console.Error.WriteLine($"   {bot}: mean hits taken {rs.Average(x=>x.Hurts):0.0} dmg {rs.Average(x=>x.Hurt):0} smashes {rs.Average(x=>x.Smash):0.0} reversals {rs.Average(x=>x.Rev):0.0} bolts {rs.Average(x=>x.Bolts):0.0} bolt dmg {rs.Average(x=>x.BoltDmg):0} minutes {rs.Average(x=>x.Secs)/60:0.0}");
        }
    }
}
