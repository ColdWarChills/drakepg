using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Drakepg.Rules
{
    /// <summary>
    /// The opening's numbers, measured from the rules (run through the Unity MCP's execute_code or a test): what the fixed
    /// mage's plays deal at each place of the line, and a bot table over both stages.
    /// </summary>
    public static class OpeningReport
    {
        /// <summary>
        /// Damage a play deals at each place of the line (min-max over `reps` rolls, no statuses on the monster): Fire, Wind and
        /// Frost runs of 1, 2 and 3, a gold single (a single that fires as a triple), and the staff's swing.
        /// </summary>
        public static string Damage(string monsters = "hedge_pixie,mossling,ash_imp,thornback_boar,bramble_bandit,barkshell_beetle,hedge_troll", int reps = 30)
        {
            var text = new StringBuilder();
            var stream = Db.Data.Blocks.Stream;
            text.AppendLine("Damage min-max at places 0 1 2 3 4 (the front, then those on the way). Reach shares: through "
                + string.Join("/", stream.Reach.Through) + ", far by run " + string.Join(" ", stream.Reach.Far.Select(a => string.Join("/", a))));
            var plays = new List<(string name, int kind, int size, bool gold)>();
            string[] kinds = { "Fire", "Wind", "Frost" };
            for (int k = 1; k <= 3; k++)
                for (int n = 1; n <= 3; n++) plays.Add(($"{kinds[k - 1]} x{n}", k, n, false));
            for (int k = 1; k <= 3; k++) plays.Add(($"{kinds[k - 1]} gold", k, 1, true));
            plays.Add(("Swing", 0, 0, false));
            foreach (string id in monsters.Split(','))
            {
                text.AppendLine(id);
                foreach (var p in plays)
                {
                    var lo = new double[5];
                    var hi = new double[5];
                    for (int i = 0; i < 5; i++) lo[i] = double.MaxValue;
                    for (int r = 0; r < reps; r++)
                    {
                        var f = Bench(id, (uint)(100 + r * 7));
                        var got = new double[5];
                        if (p.kind == 0)
                        {
                            f.Swing = f.Kit.Swing;
                            var events = f.Advance(1e-4, false);
                            foreach (var e in events) if (e.Kind == "hit" && e.Source == "player" && e.MoveId == "swing") got[e.Place] += e.Damage;
                        }
                        else
                        {
                            var row = (List<int>)f.Row;
                            row.Clear();
                            if (p.gold)
                            {
                                // Deep Roots: a pair played, then a different single at the left edge fires as a triple.
                                int other = p.kind == 1 ? 2 : 1;
                                row.AddRange(new[] { other, other });
                                f.Play(0);
                                f.Lock = 0;
                                foreach (var b in f.Line) b.Enemy.Hp = b.Enemy.MaxHp;
                                row.Clear();
                                row.Add(p.kind);
                                row.Add(p.kind == 1 ? 2 : 1);
                            }
                            else for (int i = 0; i < p.size; i++) row.Add(p.kind);
                            f.Events.Clear();
                            f.Play(0);
                            foreach (var e in f.Events) if (e.Kind == "hit" && e.Source == "player") got[e.Place] += e.Damage;
                        }
                        for (int i = 0; i < 5; i++)
                        {
                            lo[i] = Math.Min(lo[i], got[i]);
                            hi[i] = Math.Max(hi[i], got[i]);
                        }
                    }
                    text.Append("  ").Append(p.name.PadRight(11));
                    for (int i = 0; i < 5; i++)
                        text.Append(hi[i] <= 0 ? "      -" : lo[i] == hi[i] ? $" {lo[i],6:0}" : $" {lo[i],3:0}-{hi[i],-2:0}");
                    text.AppendLine();
                }
            }
            return text.ToString();
        }

        // The opening's hero against a full line of one monster with HP to spare (no clock sets anyone else out).
        static BlockFight Bench(string id, uint seed)
        {
            var hero = BlockFight.Starter("mage");
            hero.Data.Equipment["weapon"] = hero.MakeGear("heartwood_staff");
            var book = BlockBooks.Find("mage", "frost");
            if (!BlockBooks.Owns(hero, book)) BlockBooks.State(hero).Found.Add(book.Id);
            BlockBooks.Place(hero, book.Id, 3);
            hero.RestoreFull();
            var chain = Enumerable.Range(0, 5).Select(i => { var m = Db.Monster(id).Clone(); m.Hp = 10000; return m; }).ToArray();
            var f = new BlockFight(hero, BlockMain.Build(hero), chain, new Mulberry32(seed), board: true, openingRun: OpeningRun.Wood);
            f.Advance(0, false);
            // capped: an endless wait here freezes whatever runs it (the editor, through execute_code)
            for (int i = 0; f.Line.Count < 5; i++)
            {
                if (i > 4000) throw new InvalidOperationException($"OpeningReport.Bench: the line of {id} never reached 5 (stuck at {f.Line.Count})");
                f.Advance(.05, false);
            }
            f.Advance(0, false);
            f.Lock = 0;
            f.Swing = 0;
            return f;
        }

        /// <summary>One stage played by a bot: the fight, the hero's HP lost to big and small ones.</summary>
        public sealed class Run
        {
            public BlockFight Fight;
            public double BigHurt, SmallHurt;
            /// <summary>Small ones that took the front alive.</summary>
            public int SmallFronts;
        }

        /// <summary>
        /// Play a stage with a bot whose reactions are jittered by `seed` (it acts every 0.1-0.25 s; the deal is the stage's own).
        /// </summary>
        public static Run Play(OpeningRun stage, BlockBot.Style style, uint seed, bool neverDefend = false, double limit = 400)
        {
            var f = stage.Start();
            var bot = new BlockBot(style, seed) { NeverDefend = neverDefend };
            var jitter = new Mulberry32(seed * 31 + 7);
            var run = new Run { Fight = f };
            f.Advance(0, false);
            Battle seen = null;
            for (int steps = 0; !f.Over && f.Real < limit; steps++)
            {
                if (steps > 20000) throw new InvalidOperationException($"OpeningReport.Play: {stage.Name} did not end in 20000 steps (real {f.Real:0.0}s)");
                if (f.Battle != seen) { seen = f.Battle; if (f.IsSmall(seen.Enemy.Def)) run.SmallFronts++; }
                double step = .1 + .15 * jitter.Next();
                var front = f.Enemy.Def;
                foreach (var e in f.Advance(step, bot.Slow(f)))
                    if (e.Source == "enemy" && e.Kind == "hit" && e.Damage > 0)
                    {
                        if (f.IsSmall(front)) run.SmallHurt += e.Damage;
                        else run.BigHurt += e.Damage;
                    }
                bot.Act(f);
            }
            return run;
        }

        static double Median(List<double> v)
        {
            if (v.Count == 0) return double.NaN;
            var s = v.OrderBy(x => x).ToList();
            return s.Count % 2 == 1 ? s[s.Count / 2] : (s[s.Count / 2 - 1] + s[s.Count / 2]) / 2;
        }

        /// <summary>
        /// The bot table: per stage and bot, `runs` runs (bot seeds seedBase + i). Won% runs won; Sec median seconds of a won run;
        /// HP median HP left of a won run (of max); Big / Small mean HP lost to big and to small ones; Hurt mean arrived hurt;
        /// OnWay mean fell on the way; 1-shot early / late: share of the small ones in the first and last third of the roster
        /// that fell to the first single block that touched them (a single, not gold, with nothing before it); first-touch: the
        /// same share for anything that killed them with nothing before it (a spill, a swing, a pair).
        /// </summary>
        public static string Table(int runs = 40, uint seedBase = 1000)
        {
            var text = new StringBuilder();
            var s = Db.Data.Blocks.Stream;
            text.AppendLine(FormattableString.Invariant(
                $"Stream: cap {s.Cap}, least {s.Least}, every {s.Every}s, pack gap {s.PackGap}s, drop {s.Drop}s, through {string.Join("/", s.Reach.Through)}. {runs} runs a row."));
            text.AppendLine("Stage       Bot          Won%   Sec      HP   Big Small Sm>0%  Hurt OnWay PastEdge InFront SmFront SmBehind  1-shot e/l   1st-touch e/l   Smalls by: 1 / 2 / 3 / gold / special / swing / tick");
            foreach (var stage in new[] { OpeningRun.Wood, OpeningRun.Bridge })
                foreach (var (style, never, label) in new[] { (BlockBot.Style.Plain, false, "Plain"), (BlockBot.Style.Good, false, "Good"),
                    (BlockBot.Style.Good, true, "Good no-def") })
                {
                    double won = 0, big = 0, small = 0, hurt = 0, onWay = 0, past = 0, smFront = 0, smBehind = 0, smallRuns = 0, fronts = 0;
                    var secs = new List<double>();
                    var hps = new List<double>();
                    int earlyN = 0, earlyOne = 0, lateN = 0, lateOne = 0, earlyFirst = 0, lateFirst = 0;
                    var by = new Dictionary<string, int>();
                    double maxHp = 0;
                    for (uint i = 0; i < runs; i++)
                    {
                        var r = Play(stage, style, seedBase + i, never);
                        var f = r.Fight;
                        maxHp = f.Hero.MaxHp;
                        if (f.Won) { won++; secs.Add(f.Real); hps.Add(f.Hero.Hp); }
                        big += r.BigHurt;
                        small += r.SmallHurt;
                        if (r.SmallHurt > 0) smallRuns++;
                        fronts += r.SmallFronts;
                        hurt += f.ArrivedHurt;
                        onWay += f.FellOnWay;
                        int n = f.Chain.Count;
                        foreach (var k in f.Kills)
                        {
                            if (!k.seen) past++;
                            if (k.index < 0 || !f.IsSmall(f.Chain[k.index])) continue;
                            if (k.seen && k.place == 0) smFront++;
                            else if (k.seen) smBehind++;
                            by[k.cause] = (by.TryGetValue(k.cause, out int c) ? c : 0) + 1;
                            bool one = k.cause == "1" && k.touches == 1, first = k.touches <= 1;
                            if (k.index < n / 3) { earlyN++; if (one) earlyOne++; if (first) earlyFirst++; }
                            else if (k.index >= n - n / 3) { lateN++; if (one) lateOne++; if (first) lateFirst++; }
                        }
                    }
                    string pct(int a, int b) => b == 0 ? "-" : (100.0 * a / b).ToString("F0", CultureInfo.InvariantCulture) + "%";
                    string causes = string.Join(" / ", new[] { "1", "2", "3", "gold", "special", "swing", "tick" }.Select(c => by.TryGetValue(c, out int v) ? v : 0));
                    string med(List<double> v, string f) => v.Count == 0 ? "none" : Median(v).ToString(f, CultureInfo.InvariantCulture);
                    text.AppendFormat(CultureInfo.InvariantCulture, "{0,-11} {1,-12} {2,4:F0} {3,5} {4,4}/{5:F0} {6,5:F0} {7,5:F1} {8,5:F0} {9,5:F1} {10,5:F1} {11,8:F2} {19,7:F1} {12,7:F1} {13,8:F1}  {14,4}/{15,-4}   {16,4}/{17,-4}    {18}\n",
                        stage.Name, label, 100 * won / runs, med(secs, "F1"), med(hps, "F0"), maxHp, big / runs, small / runs, 100 * smallRuns / runs,
                        hurt / runs, onWay / runs, past / runs, smFront / runs, smBehind / runs,
                        pct(earlyOne, earlyN), pct(lateOne, lateN), pct(earlyFirst, earlyN), pct(lateFirst, lateN), causes, fronts / runs);
                }
            return text.ToString();
        }
    }
}
