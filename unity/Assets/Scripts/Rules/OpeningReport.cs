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
        public static BlockFight PlayMap(Player hero, MonsterDef monster, string zone, string room, BlockBot.Style style, uint seed, double drinkBelow) =>
            PlayMap(hero, monster, zone, room, style, seed, drinkBelow, out _);

        /// <summary>PlayMap; `most`: the most monsters in the line at once.</summary>
        public static BlockFight PlayMap(Player hero, MonsterDef monster, string zone, string room, BlockBot.Style style, uint seed, double drinkBelow,
            out int most)
        {
            var f = BlockMain.Start(hero, monster, zone, room, new Mulberry32(seed), true, out _);
            var bot = new BlockBot(style, seed + 17) { DrinkBelow = drinkBelow };
            var jitter = new Mulberry32(seed * 31 + 7);
            f.Advance(0, false);
            most = f.Line.Count;
            for (int steps = 0; !f.Over && f.Real < 600; steps++)
            {
                if (steps > 20000) throw new InvalidOperationException($"OpeningReport.PlayMap: {monster.Id} did not end");
                f.Advance(.1 + .15 * jitter.Next(), bot.Slow(f));
                most = Math.Max(most, f.Line.Count);
                bot.Act(f);
            }
            if (f.Over && !f.Battle.BlockEnd()) throw new InvalidOperationException($"{monster.Id}: BlockEnd left the fight open");
            return f;
        }

        /// <summary>His carried books at exactly `wins` won fights each (paths kept).</summary>
        public static void SetBookWins(Player p, int wins)
        {
            var progress = BlockBooks.State(p).Progress;
            foreach (string id in BlockBooks.State(p).Kinds)
            {
                progress.TryGetValue(id, out var old);
                progress[id] = new SpellRecord { Wins = wins, Path = old?.Path };
            }
        }

        static List<Player> Pool(BlockBot.Style style, uint seed, int pool, bool bridge, int bookLevel, int path, bool noPatrol = false)
        {
            var heroes = new List<Player>();
            for (uint k = 0; k < pool; k++)
            {
                var h = RouteHero(style, seed + k * 13, bridge);
                if (bookLevel > 0) SetBookLevel(h, bookLevel);
                SetPaths(h, path);
                if (noPatrol) h.Data.Prizes.Remove("opening:" + OpeningRun.Wood.Key);
                heroes.Add(h);
            }
            return heroes;
        }

        static MonsterDef Met(string zone, uint seed) => Db.Monster(new Mulberry32(seed + 3).WeightedPick(Db.Zone(zone).Encounters, e => e.Weight).MonsterId);

        /// <summary>
        /// The first map fights after the opening, as patrols (BlockMain.Start with the opening cleared): each patrol zone's
        /// monsters met by their weights, the route hero (Thornwood and, with `bridge`, the bridge cleared by the same bot; a
        /// pool of `pool` used in turn) at full HP with the potions he has. `bookLevel` > 0 sets his three books to that level;
        /// `path` chooses paths. `noPatrol`: the same fights with the opening prize taken away (the line before patrols).
        /// Won%, seconds a fight (mean, shortest), HP lost a fight (% of max, wins and losses), potions, monsters a fight, the
        /// most in the line at once, the leader's seconds in front, the longest single monster in front (a fight's, averaged;
        /// and the longest of all), XP a win.
        /// </summary>
        public static string Patrols(int runs = 200, uint seedBase = 60000, int bookLevel = 0, int path = 0, int pool = 10, bool noPatrol = false,
            string onlyZone = null, string onlyBot = null, bool bridge = true)
        {
            var text = new StringBuilder();
            var stream = Db.Data.Blocks.Stream;
            text.AppendLine(FormattableString.Invariant($"Patrol fights: {runs} a row, seeds {seedBase} + i*37, bots drink below {DrinkBelow * 100:0}% HP; books {(bookLevel > 0 ? "all at level " + bookLevel : "as the route leaves them")}, paths {(path == 0 ? "none" : path.ToString())}{(bridge ? "" : "; bridge skipped")}{(noPatrol ? "; NO PATROL (opening prize removed)" : "")}."));
            text.AppendLine("Zone             Bot    Hero                                       Won%   Sec  min s  HPlost%  Pots  Mons  Most  Lead s  Max s (all)  XP/win");
            foreach (string zone in stream.Patrols.Keys)
            {
                if (onlyZone != null && zone != onlyZone) continue;
                string room = RoomOf(zone);
                foreach (var (style, label) in Bots)
                {
                    if (onlyBot != null && label != onlyBot) continue;
                    var heroes = Pool(style, seedBase + 9000, pool, bridge, bookLevel, path, noPatrol);
                    double won = 0, secs = 0, minSecs = double.MaxValue, lostHp = 0, pots = 0, xp = 0, mons = 0, lead = 0, maxMon = 0, worstMon = 0;
                    int most = 0;
                    string who = $"L{heroes[0].Level} {heroes[0].MaxHp}hp {heroes[0].CountItem("health_potion")}pot {Books(heroes[0])}";
                    for (uint i = 0; i < runs; i++)
                    {
                        uint seed = seedBase + i * 37;
                        var hero = Copy(heroes[(int)(i % heroes.Count)]);
                        hero.RestoreFull();
                        var f = PlayMap(hero, Met(zone, seed), zone, room, style, seed, DrinkBelow, out int m);
                        most = Math.Max(most, m);
                        mons += f.Chain.Count;
                        secs += f.Real;
                        minSecs = Math.Min(minSecs, f.Real);
                        lostHp += Math.Max(0, hero.MaxHp - hero.Hp) / hero.MaxHp;
                        pots += f.Drunk;
                        if (f.MonsterSeconds.Count > 0)
                        {
                            lead += f.MonsterSeconds[0];
                            maxMon += f.MonsterSeconds.Max();
                            worstMon = Math.Max(worstMon, f.MonsterSeconds.Max());
                        }
                        if (f.Won)
                        {
                            won++;
                            xp += f.Battle.Rewards?.Xp ?? 0;
                        }
                    }
                    text.AppendFormat(CultureInfo.InvariantCulture, "{0,-16} {1,-6} {2,-42} {3,5} {4,5:F1} {5,6:F1} {6,8} {7,5:F2} {8,5:F1} {9,5} {10,7:F1} {11,5:F1} ({12,4:F1}) {13,6:F1}\n",
                        zone, label, who, Pct(won, runs, "F1"), secs / runs, minSecs, Pct(lostHp, runs), pots / runs, mons / runs, most,
                        lead / runs, maxMon / runs, worstMon, won > 0 ? xp / won : 0);
                }
            }
            return text.ToString();
        }

        /// <summary>
        /// A room's monsters fought back to back (no rest; HP and potions carried), `count` patrols in `zone`, the plain bot,
        /// `runs` rooms: rooms cleared, HP left after the last (mean, lowest), potions and seconds a room.
        /// </summary>
        public static string Rooms(string zone, int count, int runs = 200, uint seedBase = 70000, bool bridge = true, int pool = 10)
        {
            var heroes = Pool(BlockBot.Style.Plain, 69000, pool, bridge, 0, 0);
            string room = RoomOf(zone);
            int won = 0;
            double left = 0, pots = 0, secs = 0, worst = 1;
            for (uint i = 0; i < runs; i++)
            {
                var h = Copy(heroes[(int)(i % heroes.Count)]);
                h.RestoreFull();
                bool ok = true;
                for (uint j = 0; j < count && ok; j++)
                {
                    uint seed = seedBase + i * 37 + j * 7919;
                    var f = PlayMap(h, Met(zone, seed), zone, room, BlockBot.Style.Plain, seed, DrinkBelow);
                    secs += f.Real;
                    pots += f.Drunk;
                    ok = f.Won;
                }
                if (!ok) continue;
                won++;
                left += h.Hp / h.MaxHp;
                worst = Math.Min(worst, h.Hp / h.MaxHp);
            }
            return string.Format(CultureInfo.InvariantCulture, "{0} room of {1}{2}: cleared {3}%, HP left {4}% (lowest {5}%), potions {6:F2}, {7:F0} s a room\n",
                zone, count, bridge ? "" : " (bridge skipped)", Pct(won, runs, "F1"), Pct(left, won), won > 0 ? Pct(worst, 1) : "-", pots / runs, secs / runs);
        }

        /// <summary>
        /// The hero as he meets the Thornheart on the shortest walk (8 fights, 195 XP: Thornwood Path 3, Fallen Oak 2, Deep
        /// Thornwood 3): with the bridge, its hero plus 195 XP and books at 10 wins (level 5); without it, the Thornwood hero
        /// plus 195 XP and books at 9 wins (level 4). `gear`: "own" (his Heartwood Staff and robe), "armor" (the chapter 1 shop
        /// set but his own staff), "shop" (the whole shop set, its oak staff in place of his).
        /// </summary>
        public static Player Arrival(BlockBot.Style style, uint seed, bool bridge, string gear = "own")
        {
            var h = RouteHero(style, seed, bridge);
            h.AddXp(195);
            SetBookWins(h, bridge ? 10 : 9);
            if (gear != "own")
            {
                var staff = h.Data.Equipment["weapon"];
                BlockMainBots.WearShopSet(h);
                if (gear == "armor") h.Data.Equipment["weapon"] = staff;
            }
            h.Data.Location = Db.Data.TownStart.Clone();
            h.RestoreFull();
            return h;
        }

        /// <summary>
        /// The Thornheart for the hero as he arrives (Arrival: level 4 with the bridge skipped, level 5 with it), by the plain
        /// and the good bot (Board, as the mage's game). Won%, seconds, HP left of a win, potions.
        /// </summary>
        public static string Thornheart(int runs = 200, uint seedBase = 40000, string gear = "own", string onlyBot = null, string only = null)
        {
            var text = new StringBuilder();
            var fast = Db.Data.Blocks.Stream.Fast;
            text.AppendLine(FormattableString.Invariant($"The Thornheart as he arrives: {runs} a row, seeds {seedBase} + i*37, bots drink below {DrinkBelow * 100:0}% HP, gear {gear}; quick-feed boss scale {(fast == null ? "none" : $"HP x{fast.BossHp}, damage x{fast.BossDamage}")}."));
            text.AppendLine("Arrival        Bot    Hero                                         Won%    Sec  HPleft%  Pots");
            var boss = Db.Monster("thornheart");
            foreach (var (style, label) in Bots)
            {
                if (onlyBot != null && label != onlyBot) continue;
                foreach (bool bridge in new[] { false, true })
                {
                    if (only == "4" && bridge || only == "5" && !bridge) continue;
                    var start = Arrival(style, seedBase + 9000, bridge, gear);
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
                    text.AppendFormat(CultureInfo.InvariantCulture, "{0,-14} {1,-6} {2,-44} {3,5} {4,6:F1} {5,8} {6,5:F2}\n",
                        bridge ? "bridge played" : "bridge skipped", label, $"L{start.Level} {start.MaxHp}hp {start.CountItem("health_potion")}pot {Books(start)}",
                        Pct(won, runs, "F1"), secs / runs, Pct(left, won), pots / runs);
                }
            }
            return text.ToString();
        }

        /// <summary>
        /// Chapter 1's Elites and mimics on the quick feed (not patrols), plain bot: for each zone an Elite of each affix on the
        /// zone's monsters met by their weights (only those `Monsters.EliteAllowed` lets the hero meet), then the zone's mimic.
        /// `bridge`: the arrival hero with the bridge (level 5) or without it (level 4), own gear. Won%, seconds, HP lost a
        /// fight (% of max), potions, monsters; `byMonster` adds one row per met monster (all affixes together). The Lucky
        /// Impling stays on the turn-based fight (BlockMain.OldFightReason, "it runs away").
        /// </summary>
        public static string Others(int runs = 100, uint seedBase = 80000, string onlyZone = null, bool bridge = true, bool byMonster = false,
            bool mimic = true, Player hero = null)
        {
            var text = new StringBuilder();
            var start = hero ?? Arrival(BlockBot.Style.Plain, 49000, bridge);
            var fast = Db.Data.Blocks.Stream.Fast;
            text.AppendLine(FormattableString.Invariant($"Elites and mimics on the quick feed: the arrival hero L{start.Level} {start.MaxHp}hp {Books(start)}, own gear, plain bot, {runs} a row, seeds {seedBase}; eliteHp {fast?.EliteHp ?? 1}."));
            text.AppendLine("Zone             Fight                              Won%    Sec  HPlost%  Pots  Mons  Front s");
            foreach (string zone in Db.Data.Blocks.Stream.Patrols.Keys)
            {
                if (onlyZone != null && zone != onlyZone) continue;
                string room = RoomOf(zone);
                var allowed = Db.Zone(zone).Encounters.Where(e => Monsters.EliteAllowed(Db.Monster(e.MonsterId), start.Level)).ToList();
                if (allowed.Count < Db.Zone(zone).Encounters.Count)
                    text.AppendLine($"{zone}: no Elite at L{start.Level} for {string.Join(", ", Db.Zone(zone).Encounters.Except(allowed).Select(e => e.MonsterId))}");
                var fights = new List<(string name, Func<uint, MonsterDef> make)>();
                if (allowed.Count > 0)
                    foreach (var a in Db.Data.Affixes)
                        fights.Add(($"Elite ({a.Id})", sd => Monsters.MakeElite(Db.Monster(new Mulberry32(sd + 3).WeightedPick(allowed, e => e.Weight).MonsterId), a.Id)));
                if (mimic) fights.Add(("Mimic", sd => Monsters.MakeMimic(Db.Zone(zone), new Mulberry32(sd))));
                var per = new Dictionary<string, double[]>();
                foreach (var (name, make) in fights)
                {
                    double won = 0, secs = 0, lost = 0, mons = 0, pots = 0, front = 0;
                    for (uint i = 0; i < runs; i++)
                    {
                        uint seed = seedBase + i * 37;
                        var h = Copy(start);
                        var m = make(seed);
                        var f = PlayMap(h, m, zone, room, BlockBot.Style.Plain, seed, DrinkBelow);
                        double l = Math.Max(0, h.MaxHp - h.Hp) / h.MaxHp;
                        if (f.Won) won++;
                        secs += f.Real;
                        lost += l;
                        pots += f.Drunk;
                        mons += f.Chain.Count;
                        double first = f.MonsterSeconds.Count > 0 ? f.MonsterSeconds[0] : f.Real;
                        front += first;
                        if (m.Elite != null)
                        {
                            string id = m.Name.Substring(m.Name.IndexOf(' ') + 1);
                            if (!per.TryGetValue(id, out var row)) per[id] = row = new double[6];
                            row[0]++; row[1] += f.Won ? 1 : 0; row[2] += f.Real; row[3] += l; row[4] += f.Drunk; row[5] += first;
                        }
                    }
                    text.AppendFormat(CultureInfo.InvariantCulture, "{0,-16} {1,-34} {2,5} {3,6:F1} {4,8} {5,5:F2} {6,5:F1} {7,7:F1}\n",
                        zone, name, Pct(won, runs, "F1"), secs / runs, Pct(lost, runs), pots / runs, mons / runs, front / runs);
                }
                if (byMonster)
                    foreach (var kv in per.OrderBy(kv => kv.Key))
                        text.AppendFormat(CultureInfo.InvariantCulture, "{0,-16} {1,-34} {2,5} {3,6:F1} {4,8} {5,5:F2}   n {6}  front {7:F1}\n",
                            zone, "  Elite " + kv.Key, Pct(kv.Value[1], kv.Value[0], "F1"), kv.Value[2] / kv.Value[0], Pct(kv.Value[3], kv.Value[0]),
                            kv.Value[4] / kv.Value[0], kv.Value[0], kv.Value[5] / kv.Value[0]);
            }
            return text.ToString();
        }
    }
}
