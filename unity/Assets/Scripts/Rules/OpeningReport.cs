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
            /// <summary>Enemy hits that hurt him.</summary>
            public int Hits;
            /// <summary>A lost run: the monster in front when he fell, and its place in the roster.</summary>
            public string DiedTo;
            public int DiedAt = -1;
        }

        /// <summary>
        /// Play a stage with a bot whose reactions are jittered by `seed` (it acts every 0.1-0.25 s; the deal is the stage's own).
        /// `hero`: the player it starts from (the stage runs on a copy, as in the game); null: OpeningRun.Start's own.
        /// `drinkBelow`: the bot drinks below this share of max HP (0: its own rule, 42 / 48 HP missing).
        /// </summary>
        public static Run Play(OpeningRun stage, BlockBot.Style style, uint seed, bool neverDefend = false, double limit = 400,
            Player hero = null, double drinkBelow = 0)
        {
            var f = stage.Start(hero);
            var bot = new BlockBot(style, seed) { NeverDefend = neverDefend, DrinkBelow = drinkBelow };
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
                        run.Hits++;
                        if (f.IsSmall(front)) run.SmallHurt += e.Damage;
                        else run.BigHurt += e.Damage;
                    }
                bot.Act(f);
            }
            if (f.Hero.IsDead)
            {
                run.DiedTo = f.Enemy.Def.Id;
                run.DiedAt = f.IndexOf(f.Enemy.Def);
            }
            return run;
        }

        // --- The route: the mage as the opening leaves him, and the fights after it (measured 2026-12-16) ---

        /// <summary>The route tables' bots drink below this share of max HP (their own 48 HP missing was set for a 130 HP hero; the level 1 mage has 74).</summary>
        public static double DrinkBelow = .4;

        static Player Copy(Player p) => SaveFile.Read(SaveFile.Write(p));

        static readonly (BlockBot.Style style, string label)[] Bots = { (BlockBot.Style.Plain, "Plain"), (BlockBot.Style.Good, "Good") };

        /// <summary>
        /// The hero as the opening leaves him: OpeningRun.NewMage, Thornwood won by the bot (tried again with the next seed until
        /// won, as a player retries) and collected; with `bridge`, the bridge the same way. He is in Brindlemoor after it.
        /// </summary>
        public static Player RouteHero(BlockBot.Style style, uint seed, bool bridge)
        {
            var hero = OpeningRun.NewMage();
            foreach (var stage in bridge ? new[] { OpeningRun.Wood, OpeningRun.Bridge } : new[] { OpeningRun.Wood })
                for (uint k = 0; ; k++)
                {
                    if (k > 40) throw new InvalidOperationException($"RouteHero: {stage.Name} not won in 40 tries");
                    var r = Play(stage, style, seed + k * 101, hero: hero, drinkBelow: DrinkBelow);
                    if (!r.Fight.Won) continue;
                    stage.Collect(hero, r.Fight);
                    break;
                }
            hero.RestoreFull();
            return hero;
        }

        /// <summary>His carried books (Fire, Wind, Frost for the opening's mage) at `level` (their won fights set to that level's first).</summary>
        public static void SetBookLevel(Player p, int level)
        {
            var progress = BlockBooks.State(p).Progress;
            foreach (string id in BlockBooks.State(p).Kinds)
            {
                progress.TryGetValue(id, out var old);
                progress[id] = new SpellRecord { Wins = SpellProgress.Data.Wins[level - 1], Path = old?.Path };
            }
        }

        /// <summary>Choose path 1 or 2 (in the data's order) on every carried book that has reached the path level (0: leave them).</summary>
        public static void SetPaths(Player p, int path)
        {
            if (path <= 0) return;
            var at = p.Data.Location;
            p.Data.Location = Db.Data.TownStart.Clone();
            foreach (string id in BlockBooks.State(p).Kinds)
                if (SpellProgress.Data.Books.TryGetValue(id, out var lesson)) SpellProgress.Choose(p, id, lesson.Paths[path - 1].Effect);
            p.Data.Location = at;
        }

        static string Books(Player p) => string.Join(" ", BlockBooks.State(p).Kinds.Select(id =>
            $"{id} L{SpellProgress.Level(p, id)}{(SpellProgress.Record(p, id).Path != null ? "(" + SpellProgress.Record(p, id).Path + ")" : "")}"));

        static string Pct(double a, double b, string format = "F0") => b == 0 ? "-" : (100 * a / b).ToString(format, CultureInfo.InvariantCulture);

        /// <summary>
        /// The opening as a new player meets it: Thornwood with the new level 1 mage, the bridge with the hero a first Thornwood
        /// clear leaves (a pool of `pool` heroes made by the same bot, used in turn). Per stage and bot over `runs` runs: Won%,
        /// mean seconds of a won run, mean and lowest HP left of a won run (% of max), runs hit at least once, hits a run,
        /// potions a run, and where the lost runs fell (roster place:monster x times).
        /// </summary>
        public static string Stages(int runs = 200, uint seedBase = 1000, int path = 0, int pool = 10, string only = null, string onlyBot = null)
        {
            var text = new StringBuilder();
            text.AppendLine(FormattableString.Invariant($"Opening stages: {runs} runs a row, bot seeds {seedBase} + i, bots drink below {DrinkBelow * 100:0}% HP, paths {(path == 0 ? "none" : path.ToString())}."));
            text.AppendLine("Stage       Bot    Hero                                   Won%   Sec  HPleft%  min%  Hit%  Hits  Pots  Lost to");
            foreach (var stage in new[] { OpeningRun.Wood, OpeningRun.Bridge })
            {
                if (only != null && stage.Key != only) continue;
                foreach (var (style, label) in Bots)
                {
                    if (onlyBot != null && label != onlyBot) continue;
                    var heroes = new List<Player>();
                    if (stage == OpeningRun.Bridge)
                        for (uint k = 0; k < pool; k++)
                        {
                            var h = RouteHero(style, seedBase + 7000 + k * 13, false);
                            SetPaths(h, path);
                            heroes.Add(h);
                        }
                    double won = 0, secs = 0, left = 0, minLeft = 1, hitRuns = 0, hits = 0, pots = 0;
                    var lost = new Dictionary<string, int>();
                    string who = "";
                    for (uint i = 0; i < runs; i++)
                    {
                        var start = heroes.Count > 0 ? heroes[(int)(i % heroes.Count)] : null;
                        var r = Play(stage, style, seedBase + i, hero: start, drinkBelow: DrinkBelow);
                        var f = r.Fight;
                        if (i == 0) who = $"L{f.Hero.Level} {f.Hero.MaxHp}hp {Books(f.Hero)}";
                        if (f.Won)
                        {
                            won++;
                            secs += f.Real;
                            double l = f.Hero.Hp / f.Hero.MaxHp;
                            left += l;
                            minLeft = Math.Min(minLeft, l);
                        }
                        else
                        {
                            string k = $"{r.DiedAt}:{r.DiedTo ?? "timeout"}";
                            lost[k] = (lost.TryGetValue(k, out int c) ? c : 0) + 1;
                        }
                        if (r.Hits > 0) hitRuns++;
                        hits += r.Hits;
                        pots += f.Drunk;
                    }
                    text.AppendFormat(CultureInfo.InvariantCulture, "{0,-11} {1,-6} {2,-38} {3,4} {4,5:F1} {5,7} {6,5} {7,5} {8,5:F1} {9,5:F2}  {10}\n",
                        stage.Name, label, who, Pct(won, runs, "F1"), won > 0 ? secs / won : 0, Pct(left, won), won > 0 ? Pct(minLeft, 1) : "-",
                        Pct(hitRuns, runs), hits / runs, pots / runs,
                        string.Join(", ", lost.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} x{kv.Value}")));
                }
            }
            return text.ToString();
        }

        /// <summary>The map room each patrol zone is fought in (the first room of the zone with monsters).</summary>
        static string RoomOf(string zone) => Db.Data.Rooms.First(r => r.ZoneId == zone && (r.MonsterCount ?? 0) > 0).Id;

        /// <summary>One map fight from BlockMain.Start (Board, as the mage's game sets it), the bot jittered as in Play; ended with BlockEnd.</summary>
        public static BlockFight PlayMap(Player hero, MonsterDef monster, string zone, string room, BlockBot.Style style, uint seed, double drinkBelow)
        {
            var f = BlockMain.Start(hero, monster, zone, room, new Mulberry32(seed), true, out _);
            var bot = new BlockBot(style, seed + 17) { DrinkBelow = drinkBelow };
            var jitter = new Mulberry32(seed * 31 + 7);
            f.Advance(0, false);
            for (int steps = 0; !f.Over && f.Real < 600; steps++)
            {
                if (steps > 20000) throw new InvalidOperationException($"OpeningReport.PlayMap: {monster.Id} did not end");
                f.Advance(.1 + .15 * jitter.Next(), bot.Slow(f));
                bot.Act(f);
            }
            if (f.Over && !f.Battle.BlockEnd()) throw new InvalidOperationException($"{monster.Id}: BlockEnd left the fight open");
            return f;
        }

        /// <summary>
        /// The first map fights after the opening, as patrols (BlockMain.Start with the opening cleared): each patrol zone's
        /// monsters met by their weights, the route hero (both stages cleared by the same bot, a pool of `pool` used in turn)
        /// at full HP with the potions he has. `bookLevel` > 0 sets his three books to that level; `path` chooses paths.
        /// `noPatrol`: the same fights with the opening prize taken away (the line a map fight brought before patrols).
        /// Won%, seconds a fight (mean, shortest), HP lost a fight (% of max, wins and losses), potions, the line, XP a win.
        /// </summary>
        public static string Patrols(int runs = 200, uint seedBase = 60000, int bookLevel = 0, int path = 0, int pool = 10, bool noPatrol = false,
            string onlyZone = null, string onlyBot = null)
        {
            var text = new StringBuilder();
            var stream = Db.Data.Blocks.Stream;
            text.AppendLine(FormattableString.Invariant($"Patrol fights: {runs} a row, seeds {seedBase} + i*37, bots drink below {DrinkBelow * 100:0}% HP; books {(bookLevel > 0 ? "all at level " + bookLevel : "as the route leaves them")}, paths {(path == 0 ? "none" : path.ToString())}{(noPatrol ? "; NO PATROL (opening prize removed)" : "")}."));
            text.AppendLine("Zone             Bot    Hero                                            Won%   Sec  min s  HPlost%  Pots  Line          XP/win");
            foreach (string zone in stream.Patrols.Keys)
            {
                if (onlyZone != null && zone != onlyZone) continue;
                string room = RoomOf(zone);
                var encounters = Db.Zone(zone).Encounters;
                foreach (var (style, label) in Bots)
                {
                    if (onlyBot != null && label != onlyBot) continue;
                    var heroes = new List<Player>();
                    for (uint k = 0; k < pool; k++)
                    {
                        var h = RouteHero(style, seedBase + 9000 + k * 13, true);
                        if (bookLevel > 0) SetBookLevel(h, bookLevel);
                        SetPaths(h, path);
                        if (noPatrol) h.Data.Prizes.Remove("opening:" + OpeningRun.Wood.Key);
                        heroes.Add(h);
                    }
                    double won = 0, secs = 0, minSecs = double.MaxValue, lostHp = 0, pots = 0, xp = 0;
                    var lines = new Dictionary<int, int>();
                    string who = $"L{heroes[0].Level} {heroes[0].MaxHp}hp {heroes[0].CountItem("health_potion")}pot {Books(heroes[0])}";
                    for (uint i = 0; i < runs; i++)
                    {
                        uint seed = seedBase + i * 37;
                        var hero = Copy(heroes[(int)(i % heroes.Count)]);
                        hero.RestoreFull();
                        var monster = Db.Monster(new Mulberry32(seed + 3).WeightedPick(encounters, e => e.Weight).MonsterId);
                        var f = PlayMap(hero, monster, zone, room, style, seed, DrinkBelow);
                        lines[f.Chain.Count] = (lines.TryGetValue(f.Chain.Count, out int c) ? c : 0) + 1;
                        secs += f.Real;
                        minSecs = Math.Min(minSecs, f.Real);
                        lostHp += Math.Max(0, hero.MaxHp - hero.Hp) / hero.MaxHp;
                        pots += f.Drunk;
                        if (f.Won)
                        {
                            won++;
                            xp += f.Battle.Rewards?.Xp ?? 0;
                        }
                    }
                    text.AppendFormat(CultureInfo.InvariantCulture, "{0,-16} {1,-6} {2,-47} {3,4} {4,5:F1} {5,6:F1} {6,8} {7,5:F2}  {8,-12}  {9,5:F1}\n",
                        zone, label, who, Pct(won, runs, "F1"), secs / runs, minSecs, Pct(lostHp, runs), pots / runs,
                        string.Join("/", lines.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}x{kv.Value}")), won > 0 ? xp / won : 0);
                }
            }
            return text.ToString();
        }

        /// <summary>
        /// The Thornheart for the route hero (both stages cleared by the plain bot) raised to each of `levels`, his books at
        /// `bookLevel` (0: as the route leaves them), in the chapter 1 shop set, with the potions he has, by the plain and the
        /// good bot (Board, as the mage's game). Won%, seconds, HP left of a win, potions.
        /// </summary>
        public static string Thornheart(int runs = 200, uint seedBase = 40000, string levels = "4,5,6", int bookLevel = 0, int path = 0,
            bool shop = true, string onlyBot = null)
        {
            var text = new StringBuilder();
            text.AppendLine(FormattableString.Invariant($"The Thornheart: {runs} a row, seeds {seedBase} + i*37, bots drink below {DrinkBelow * 100:0}% HP, {(shop ? "chapter 1 shop set" : "his own gear")}, books {(bookLevel > 0 ? "at level " + bookLevel : "as the route leaves them")}, paths {(path == 0 ? "none" : path.ToString())}."));
            text.AppendLine("Lv  Bot    Hero                                         Won%    Sec  HPleft%  Pots");
            var boss = Db.Monster("thornheart");
            foreach (var (style, label) in Bots)
            {
                if (onlyBot != null && label != onlyBot) continue;
                var route = RouteHero(style, seedBase + 9000, true);
                foreach (int level in levels.Split(',').Select(int.Parse))
                {
                    var start = Copy(route);
                    if (level > start.Level) DevTools.AddLevels(start, level - start.Level);
                    if (shop) BlockMainBots.WearShopSet(start);
                    if (bookLevel > 0) SetBookLevel(start, bookLevel);
                    SetPaths(start, path);
                    start.RestoreFull();
                    double won = 0, secs = 0, left = 0, pots = 0;
                    for (uint i = 0; i < runs; i++)
                    {
                        uint seed = seedBase + i * 37;
                        var hero = Copy(start);
                        var f = PlayMap(hero, boss, "thornheart_hollow", "thornheart_hollow", style, seed, DrinkBelow);
                        secs += f.Real;
                        pots += f.Drunk;
                        if (f.Won) { won++; left += hero.Hp / hero.MaxHp; }
                    }
                    text.AppendFormat(CultureInfo.InvariantCulture, "{0,2}  {1,-6} {2,-44} {3,4} {4,6:F1} {5,8} {6,5:F2}\n",
                        level, label, $"L{start.Level} {start.MaxHp}hp {start.CountItem("health_potion")}pot {Books(start)}", Pct(won, runs, "F1"), secs / runs, Pct(left, won), pots / runs);
                }
            }
            return text.ToString();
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
