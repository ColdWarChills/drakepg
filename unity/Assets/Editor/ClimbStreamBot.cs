using System.Collections.Generic;
using System.Text;
using Drakepg.Rules;

namespace Drakepg.EditorTools
{
    /// <summary>Seeded headless climbs on the rules alone (no Play), for the stream's load (2026-12-21): the frame log's bot
    /// taught several attackers. Play/Table: the skilled bot beside two clumsy players (masher, learner). Nobody defends (2026-12-21:
    /// Defend left the climb): a pair or a triple saved for a charger at its gate, singles and groups at the nearest otherwise. Run with execute_code:
    /// <c>return Drakepg.EditorTools.ClimbStreamBot.Run(1, new[] { 5, 2, 7 }, false, false, .46f, 160);</c></summary>
    public static class ClimbStreamBot
    {
        public static string Run(int tier, int[] worn, bool twoSided, bool lessons, float castGap, int seeds, int firstSeed = 1)
        {
            int wins = 0;
            long kills = 0, smashes = 0, floors = 0, reversals = 0;
            double time = 0, windingSum = 0;
            long windingN = 0;
            int windingMax = 0;
            var health = new List<double>();
            var lostOn = new int[MaskClimb.Last + 1];
            // His note (2026-12-21): "they come near and then wait for their turn". Who stands waiting behind the places,
            // how many stop more than once before they fight, and how long a fighter stands at its place not winding.
            double waitSum = 0, holdSec = 0;
            long waitN = 0, swings = 0, arrivals = 0, stoppedOnce = 0, stoppedTwice = 0;
            int waitMax = 0;
            for (int seed = firstSeed; seed < firstSeed + seeds; seed++)
            {
                var c = new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = (int[])worn.Clone(), Lessons = lessons });
                c.TwoSided = twoSided;
                float next = 0;
                int killed = 0;
                var track = new Dictionary<MaskClimb.Foe, Track>();
                for (int steps = 0; steps < 150 * 60 * 14; steps++)
                {
                    if (c.State == MaskClimb.Phase.Won || c.State == MaskClimb.Phase.Lost) break;
                    if (c.State == MaskClimb.Phase.Choosing) { killed += c.Kills; c.Choose(c.Worn[c.Floor % 3]); next = 0; continue; }
                    if (c.State == MaskClimb.Phase.Waiting) { c.Play(2); next = c.Time + castGap; }
                    else
                    {
                        var r = c.Charger;
                        bool charging = r != null && r.Rushing && !r.Aimed && r.Winding > 0;
                        if (charging && r.InReach && r.X < MaskClimb.Front + 85) { int g = Pick(c, true); if (g >= 0) c.Play(g); }
                        else if (c.Time >= next && c.Row.Count > 0 && c.Attacker != null && c.Attacker.Visible)
                        {
                            int p = Pick(c, !charging);
                            if (p >= 0) { c.Play(p); next = c.Time + castGap; }
                        }
                    }
                    c.Advance(1f / 150, false);
                    c.Events.Clear();
                    if (c.State == MaskClimb.Phase.Fighting)
                    {
                        int waiting = 0;
                        foreach (var e in c.Pack)
                        {
                            if (!track.TryGetValue(e, out var t)) track[e] = t = new Track { X = e.X };
                            bool moving = e.X < t.X - 1e-4f;
                            bool free = e.Hp > 0 && e.Delay <= 0 && !e.Rushing && !e.Pulling && !e.Airborne && e.Velocity <= 0 &&
                                e.Height <= 0 && e.Recover <= 0 && e.Stun <= 0 && e.Impact == 0;
                            bool atPlace = e.Place >= 0 && e.X <= MaskClimb.Front + e.Place * MaskClimb.PlaceGap + .01f;
                            if (!t.Arrived)
                            {
                                if (atPlace) { t.Arrived = true; arrivals++; if (t.Stops >= 1) stoppedOnce++; if (t.Stops >= 2) stoppedTwice++; }
                                else if (t.Moving && !moving && free) t.Stops++;
                            }
                            if (free && !moving && e.Place < 0 && e.X > MaskClimb.Reach + 1 && e.Visible) waiting++;
                            if (atPlace && free && (e.Settle > 0 || e.Winding >= MaskClimb.Windup)) holdSec += 1f / 150;
                            if (!e.Rushing && t.Wind > 1f && e.Winding < .1f) swings++;
                            t.X = e.X;
                            t.Moving = moving;
                            t.Wind = e.Winding;
                        }
                        waitSum += waiting;
                        waitN++;
                        if (waiting > waitMax) waitMax = waiting;
                    }
                    if (steps % 15 == 0)
                    {
                        int f = 0;
                        foreach (var e in c.Pack) if (e.Hp > 0 && e.Winding > 0 && !e.Rushing) f++;
                        windingSum += f;
                        windingN++;
                        if (f > windingMax) windingMax = f;
                    }
                }
                int h = 0;
                foreach (int k in c.Worn) h += c.Masks[k];
                health.Add(h);
                kills += killed + c.Kills;
                floors += c.Floor;
                smashes += c.Smashes;
                reversals += c.Reversals;
                time += c.ClimbTime;
                if (c.State == MaskClimb.Phase.Won) wins++;
                else if (c.State == MaskClimb.Phase.Lost) lostOn[c.Floor]++;
            }
            double mean = 0, sd = 0;
            foreach (var v in health) mean += v;
            mean /= health.Count;
            foreach (var v in health) sd += (v - mean) * (v - mean);
            sd = System.Math.Sqrt(sd / System.Math.Max(1, health.Count - 1));
            var sb = new StringBuilder();
            sb.Append($"tier {tier} worn {string.Join("/", worn)}{(twoSided ? " two-sided" : "")}{(lessons ? " lessons" : "")} cast {castGap}: ");
            sb.Append($"wins {wins}/{seeds}, health mean {mean:0.0} sd {sd:0.0}, lost on floors 1-4 {lostOn[1]},{lostOn[2]},{lostOn[3]},{lostOn[4]}, ");
            sb.Append($"kills {kills}, smashes {smashes}, reversals {reversals}, mean climb {time / seeds:0.0} s, winding mean {windingSum / System.Math.Max(1, windingN):0.00} max {windingMax}; ");
            sb.Append($"waiting behind mean {waitSum / System.Math.Max(1, waitN):0.00} max {waitMax}, stopped before their place {stoppedOnce}/{arrivals} (twice+ {stoppedTwice}), ");
            sb.Append($"standing still at the place {holdSec / System.Math.Max(1, swings):0.00} s a swing");
            return sb.ToString();
        }

        sealed class Track { public float X, Wind; public bool Moving, Arrived; public int Stops; }

        // --- Three players for the tuning of 2026-12-21 (he lost every climb; the skilled bot won 160 of 160). Nobody
        //     defends: Defend left the climb the same day. ---
        //  Skilled: the bot above (every charge turned at its gate, the crest smashed), casting every .46 s.
        //  Masher: clicks the biggest group in the row about every .6 s while a monster is in sight; never times anything
        //    (a pair clicked while a charger is in reach turns it by luck).
        //  Learner: clicks the biggest group a little slower (about every .75 s), and on about one charge in three keeps
        //    a group big enough back and plays it once the charger is in reach (a short reaction inside the gate).
        // Each climb's own seeded Random makes a run repeatable; cards are taken as the skilled bot takes them.
        public enum Who { Skilled, Masher, Learner }

        public struct Result
        {
            public int Wins, Seeds;
            public int[] LostOn;
            public double Health, Length, WonLength, Floor;
            // Over all its climbs: plain swings landed and warded, charges turned and taken.
            public long Landed, Warded, Turned, Taken;
            public override string ToString() =>
                $"wins {Wins}/{Seeds}, lost on floors 1-4 {LostOn[1]},{LostOn[2]},{LostOn[3]},{LostOn[4]}, health {Health:0.0}, " +
                $"length {Length:0} s (won {WonLength:0} s), floor reached {Floor:0.00}; swings landed {Landed / (double)Seeds:0.0} a climb " +
                $"(warded {Share(Warded, Landed)}), turned {Share(Turned, Taken)} of charges";
            static string Share(long a, long b) => a + b == 0 ? "-" : $"{100.0 * a / (a + b):0}%";
        }

        /// <summary>One player over `seeds` climbs. Pure rules, no Unity: safe off the main thread.</summary>
        public static Result Play(Who who, int tier, int[] worn, bool twoSided, bool lessons = false, int seeds = 160, int firstSeed = 1, int depth = 1)
        {
            var r = new Result { Seeds = seeds, LostOn = new int[MaskClimb.Last + 1] };
            double health = 0, length = 0, wonLength = 0, floor = 0;
            for (int seed = firstSeed; seed < firstSeed + seeds; seed++)
            {
                var c = new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = (int[])worn.Clone(), Lessons = lessons, Depth = depth });
                c.TwoSided = twoSided;
                var rng = new System.Random(seed * 7919 + (int)who * 104729);
                if (who == Who.Skilled) Skilled(c, .46f); else Clumsy(c, who == Who.Learner, rng);
                int h = 0;
                foreach (int k in c.Worn) h += c.Masks[k];
                health += h;
                length += c.ClimbTime;
                r.Landed += c.SwingsLanded; r.Warded += c.SwingsWarded;
                r.Turned += c.ChargesTurned; r.Taken += c.ChargesTaken;
                floor += c.Floor;
                if (c.State == MaskClimb.Phase.Won) { r.Wins++; wonLength += c.ClimbTime; }
                else r.LostOn[c.Floor]++;
            }
            r.Health = health / seeds;
            r.Length = length / seeds;
            r.WonLength = r.Wins > 0 ? wonLength / r.Wins : 0;
            r.Floor = floor / seeds;
            return r;
        }

        static void Skilled(MaskClimb c, float castGap)
        {
            float next = 0;
            for (int steps = 0; steps < 150 * 60 * 14; steps++)
            {
                if (c.State == MaskClimb.Phase.Won || c.State == MaskClimb.Phase.Lost) return;
                if (c.State == MaskClimb.Phase.Choosing) { c.Choose(c.Worn[c.Floor % 3]); next = 0; continue; }
                if (c.State == MaskClimb.Phase.Waiting) { c.Play(2); next = c.Time + castGap; }
                else
                {
                    var r = c.Charger;
                    bool charging = r != null && r.Rushing && !r.Aimed && r.Winding > 0;
                    if (charging && r.InReach && r.X < MaskClimb.Front + 85) { int g = Pick(c, true); if (g >= 0) c.Play(g); }
                    else if (c.Time >= next && c.Row.Count > 0 && c.Attacker != null && c.Attacker.Visible)
                    {
                        int p = Pick(c, !charging);
                        if (p >= 0) { c.Play(p); next = c.Time + castGap; }
                    }
                }
                Step(c);
            }
        }

        // One tick, adding what hit the masks to Hurt while it is not null.
        static void Step(MaskClimb c)
        {
            if (Hurt != null)
            {
                rushing.Clear();
                foreach (var e in c.Pack) if (e.Rushing) rushing.Add(e);
            }
            c.Advance(1f / 150, false);
            Watch?.Invoke(c);
            if (Hurt != null)
                foreach (var ev in c.Events)
                    if (ev.effect == MaskClimb.Effect.Hurt)
                        Hurt[c.Floor, (ev.foe.Boss ? 2 : 0) + (rushing.Contains(ev.foe) ? 1 : 0)] += ev.amount;
            c.Events.Clear();
        }

        static void Clumsy(MaskClimb c, bool learner, System.Random rng)
        {
            float next = 0, turnAt = -1;
            MaskClimb.Foe charge = null;
            bool tryTurn = false, keep = false;
            for (int steps = 0; steps < 150 * 60 * 14; steps++)
            {
                if (c.State == MaskClimb.Phase.Won || c.State == MaskClimb.Phase.Lost) return;
                if (c.State == MaskClimb.Phase.Choosing) { c.Choose(c.Worn[c.Floor % 3]); next = 0; turnAt = -1; charge = null; continue; }
                if (learner && c.State == MaskClimb.Phase.Fighting)
                {
                    // One charge in three: from when it shows, he keeps a group big enough back; once it is in reach, he
                    // plays it after a short reaction.
                    var r = c.Charger;
                    bool coming = r != null && r.Rushing && !r.Aimed;
                    bool charging = coming && r.Winding > 0;
                    if (coming && r != charge) { charge = r; tryTurn = rng.NextDouble() < 1 / 3.0; turnAt = -1; }
                    if (!coming) tryTurn = false;
                    keep = tryTurn;
                    if (charging && tryTurn && r.InReach && turnAt < 0) turnAt = c.Time + .1f + (float)rng.NextDouble() * .15f;
                    if (charging && tryTurn && turnAt >= 0 && c.Time >= turnAt)
                    {
                        tryTurn = false;
                        int g = Biggest(c);
                        if (g >= 0 && c.Span(g) >= c.SmashSize) { c.Play(g); next = c.Time + Gap(rng, learner); }
                    }
                }
                bool inSight = false;
                foreach (var e in c.Pack) if (e.Hp > 0 && e.Visible) { inSight = true; break; }
                if (c.State == MaskClimb.Phase.Waiting) { c.Play(Biggest(c)); next = c.Time + Gap(rng, learner); }
                else if (c.Time >= next && inSight && c.Row.Count > 0)
                {
                    int p = Biggest(c);
                    if (p >= 0 && keep) p = Spare(c, p);
                    if (p >= 0 && c.Play(p)) next = c.Time + Gap(rng, learner);
                }
                Step(c);
            }
        }

        /// <summary>Diagnosis (one thread only): called after every tick with the tick's events, while not null.</summary>
        public static System.Action<MaskClimb> Watch;

        /// <summary>Diagnosis (one thread only): health lost by floor and by what hit, [floor, 0 a swing / 1 a charge /
        /// 2 the boss's swing / 3 its charge], summed over every bot's climbs while not null.</summary>
        public static long[,] Hurt;
        static readonly HashSet<MaskClimb.Foe> rushing = new HashSet<MaskClimb.Foe>();

        // While a group is kept back for a charge: the biggest other group (-1: nothing else to click, he waits).
        static int Spare(MaskClimb c, int biggest)
        {
            if (c.Span(biggest) < c.SmashSize) return biggest;
            int p = -1, best = 0;
            for (int k = 0; k < c.Row.Count; k += c.Span(k))
            {
                if (k == biggest || c.Row[k].Ice > 0) continue;
                int n = c.Span(k);
                if (n > best) { best = n; p = k; }
            }
            return p;
        }

        // The masher's click about every .6 s, the learner's about every .75 s (each give or take .15 s).
        static float Gap(System.Random rng, bool learner) => (learner ? .75f : .6f) + (float)(rng.NextDouble() - .5) * .3f;

        // The biggest group in the row, the leftmost of equals (no frozen block).
        static int Biggest(MaskClimb c)
        {
            int p = -1, best = 0;
            for (int k = 0; k < c.Row.Count; k += c.Span(k))
            {
                if (c.Row[k].Ice > 0) continue;
                int n = c.Span(k);
                if (n > best) { best = n; p = k; }
            }
            return p;
        }

        /// <summary>Tuning: climb 1's way-in numbers at depth 1 (MaskClimb.Ease.cs; internal statics of the rules).</summary>
        public static void Ease(float[] wind, float[] hp, float bossHit, float bossHp)
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            void Set(string name, object v) => typeof(MaskClimb).GetField(name, flags).SetValue(null, v);
            Set("EaseWind", wind);
            Set("EaseHp", hp);
            Set("EaseBossHit", bossHit);
            Set("EaseBossHp", bossHp);
        }

        /// <summary>Neutral way-in numbers: climb 1 at depth 1 as it was before 2026-12-21 (the before table).</summary>
        public static void Neutral() => Ease(new[] { 1f, 1f, 1f, 1f }, new[] { 1f, 1f, 1f, 1f }, 1, 1);

        /// <summary>The way-in numbers the game ships with (after a sweep or a before table).</summary>
        public static void Ship() => typeof(MaskClimb).GetMethod("ShipEase", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);

        /// <summary>Sweeps (a background thread, one config at a time): each `configs` entry is set by `apply`, then the 12
        /// tier-1 cells (three players, two sets, two views) run at `seeds`; a block of lines per config appended to `path`.
        /// The shipped numbers are put back at the end.</summary>
        public static void Sweep(string path, IList<(string label, System.Action apply)> configs, int seeds = 80)
        {
            System.IO.File.WriteAllText(path, "");
            var thread = new System.Threading.Thread(() =>
            {
                try
                {
                    foreach (var (label, apply) in configs)
                    {
                        apply();
                        var cells = new List<(Who who, int[] worn, bool two)>();
                        foreach (var who in new[] { Who.Skilled, Who.Learner, Who.Masher })
                            foreach (var worn in new[] { new[] { 0, 1, 2 }, new[] { 5, 2, 7 } })
                                foreach (bool two in new[] { false, true }) cells.Add((who, worn, two));
                        var lines = new string[cells.Count];
                        System.Threading.Tasks.Parallel.For(0, cells.Count, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 }, i =>
                        {
                            var j = cells[i];
                            lines[i] = $"  {j.who,-8} {string.Join("/", j.worn)} {(j.two ? "all-around" : "one-sided ")}: {Play(j.who, 1, j.worn, j.two, false, seeds)}";
                        });
                        System.IO.File.AppendAllText(path, label + "\n" + string.Join("\n", lines) + "\n");
                    }
                }
                catch (System.Exception e) { System.IO.File.AppendAllText(path, "error " + e + "\n"); }
                finally { Ship(); System.IO.File.AppendAllText(path, "done\n"); }
            }) { IsBackground = true };
            thread.Start();
        }

        /// <summary>The before/after table: every player, tier 1 with both sets of masks, one-sided and all-around; tiers 2
        /// and 3 with the starting three one-sided. On a background thread; each line is appended to `path` as it finishes
        /// (a last line "done"). Run with execute_code: <c>Drakepg.EditorTools.ClimbStreamBot.Table(@"C:\...\table.txt");</c></summary>
        public static void Table(string path, int seeds = 160)
        {
            var jobs = new List<(Who who, int tier, int[] worn, bool two, int depth)>();
            foreach (var who in new[] { Who.Skilled, Who.Learner, Who.Masher })
            {
                foreach (var worn in new[] { new[] { 0, 1, 2 }, new[] { 5, 2, 7 } })
                    foreach (bool two in new[] { false, true }) jobs.Add((who, 1, worn, two, 1));
                jobs.Add((who, 1, new[] { 0, 1, 2 }, false, 2));
                jobs.Add((who, 2, new[] { 0, 1, 2 }, false, 1));
                jobs.Add((who, 3, new[] { 0, 1, 2 }, false, 1));
            }
            System.IO.File.WriteAllText(path, "");
            var gate = new object();
            int left = jobs.Count;
            var thread = new System.Threading.Thread(() =>
            {
                System.Threading.Tasks.Parallel.ForEach(jobs, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 }, j =>
                {
                    string line;
                    try { line = Play(j.who, j.tier, j.worn, j.two, false, seeds, 1, j.depth).ToString(); }
                    catch (System.Exception e) { line = "error " + e.Message; }
                    lock (gate)
                    {
                        System.IO.File.AppendAllText(path, $"{j.who,-8} tier {j.tier}{(j.depth > 1 ? " depth " + j.depth : "")} {string.Join("/", j.worn)} {(j.two ? "all-around" : "one-sided ")}: {line}\n");
                        if (--left == 0) System.IO.File.AppendAllText(path, "done\n");
                    }
                });
            }) { IsBackground = true };
            thread.Start();
        }

        /// <summary>Tuning sweeps from execute_code (2026-12-21). Each `configs` entry is "Name=v;Name=a,b,c" (a MaskClimb
        /// internal static, float or float[]; SwingGap and OpenPlaces too); each cell "S2" (Skilled, Learner, Masher; tier),
        /// "S1:527" (masks 5/2/7), "S1a" (all-around), "S1d2" (depth 2). After each config the shipped numbers are put back;
        /// on a background thread, a block of lines per config appended to `path`, then "done".</summary>
        public static void Grid(string path, string[] configs, string cells, int seeds = 80)
        {
            System.IO.File.WriteAllText(path, "");
            var thread = new System.Threading.Thread(() =>
            {
                try
                {
                    foreach (string config in configs)
                    {
                        Apply(config);
                        var list = cells.Split(' ');
                        var lines = new string[list.Length];
                        System.Threading.Tasks.Parallel.For(0, list.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 }, i =>
                        {
                            string cell = list[i];
                            var who = cell[0] == 'S' ? Who.Skilled : cell[0] == 'L' ? Who.Learner : Who.Masher;
                            int tier = cell[1] - '0';
                            int[] worn = cell.Contains(":527") ? new[] { 5, 2, 7 } : new[] { 0, 1, 2 };
                            bool two = cell.Contains("a");
                            int depth = cell.Contains("d2") ? 2 : 1;
                            lines[i] = $"  {cell,-8}: {Play(who, tier, worn, two, false, seeds, 1, depth)}";
                        });
                        System.IO.File.AppendAllText(path, config + "\n" + string.Join("\n", lines) + "\n");
                        Reset();
                    }
                }
                catch (System.Exception e) { System.IO.File.AppendAllText(path, "error " + e + "\n"); }
                finally { Reset(); System.IO.File.AppendAllText(path, "done\n"); }
            }) { IsBackground = true };
            thread.Start();
        }

        static readonly System.Collections.Generic.Dictionary<string, object> shipped = new System.Collections.Generic.Dictionary<string, object>();

        static void Apply(string config)
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
            foreach (string part in config.Split(';'))
            {
                if (part.Trim() == "") continue;
                var kv = part.Split('=');
                string name = kv[0].Trim();
                var values = System.Array.ConvertAll(kv[1].Split(','), v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture));
                var field = typeof(MaskClimb).GetField(name, flags);
                if (field != null)
                {
                    if (!shipped.ContainsKey(name)) shipped[name] = field.FieldType.IsArray ? ((System.Array)field.GetValue(null)).Clone() : field.GetValue(null);
                    if (field.FieldType == typeof(float[])) field.SetValue(null, values);
                    else if (field.FieldType == typeof(int)) field.SetValue(null, (int)values[0]);
                    else field.SetValue(null, values[0]);
                    continue;
                }
                var prop = typeof(MaskClimb).GetProperty(name, flags);
                if (!shipped.ContainsKey(name)) shipped[name] = prop.GetValue(null);
                prop.SetValue(null, prop.PropertyType == typeof(int) ? (object)(int)values[0] : values[0]);
            }
        }

        static void Reset()
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
            foreach (var kv in shipped)
            {
                var field = typeof(MaskClimb).GetField(kv.Key, flags);
                if (field != null) field.SetValue(null, kv.Value is System.Array a ? a.Clone() : kv.Value);
                else typeof(MaskClimb).GetProperty(kv.Key, flags).SetValue(null, kv.Value);
            }
            Ship();
        }

        /// <summary>Tuning: the least time between two swings landing.</summary>
        public static void SwingGap(float gap) => typeof(MaskClimb).GetProperty("SwingGap").SetValue(null, gap);

        static int Pick(MaskClimb c, bool groupsOk)
        {
            var e = c.Attacker;
            if (e == null) return -1;
            var r = c.Charger;
            bool gate = r != null && r.InReach && !r.Aimed;
            bool crest = e.Airborne && e.AtCrest && e.Lift <= 48;
            if (e.Airborne && !crest && !gate) return -1;
            bool timed = crest || gate;
            if (!timed && (e.Impact > 0 || e.Height > 0 || (c.Row.Count < 4 && e.Winding < .62f))) return -1;
            int p = -1, best = -1;
            for (int k = 0; k < c.Row.Count; k += c.Span(k))
            {
                int n = c.Span(k);
                if (timed && n < (gate ? c.SmashSize : 2)) continue;
                if (!timed && !groupsOk && n > 1) continue;
                int value = timed ? n * 20 : n + (c.Bridges(k, n) ? 7 : 0) + (n == 1 && e.CanLift ? 6 : 0);
                if (c.Row[k].Gift != 0) value += 4;
                if (value > best) { best = value; p = k; }
            }
            return p;
        }

        /// <summary>Tuning: set the stream's gap scale and the boss wave's gap (internal statics of the rules).</summary>
        public static void Gaps(float scale, float bossWave)
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            typeof(MaskClimb).GetField("GapScale", flags).SetValue(null, scale);
            typeof(MaskClimb).GetField("BossWaveGap", flags).SetValue(null, bossWave);
        }

        /// <summary>Tuning: the next wave sets off when the ones in front are down to `left`.</summary>
        public static void NextWaveAt(int left) =>
            typeof(MaskClimb).GetField("NextWaveAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, left);
    }
}
