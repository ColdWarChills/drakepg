using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Drakepg.Rules
{
    // All decisions use visible information. The plain bot sometimes banks a single and attempts half the heavy blocks.
    // The good bot reads what a found thing does from its data, never its name: a weapon that rewards runs of 2 gets its
    // pairs at once, a kind that pushes the cast back is saved for a cast about to land, a Special stronger on a hurt
    // foe waits for half HP, and a heal that only heals (or adds Regen) is not spent at high HP. Job 2b: a Special with a
    // payoff waits for its status when a kind of the build sets that status on the foe (not when the Special sets it
    // itself, like Ambush; let go on a nearly full row), and a Special that pushes the cast back is saved for a cast about to
    // land. None of these touches a starting build, so the starting builds play exactly as before.
    public sealed class BlockBot
    {
        public enum Style { Idle, Plain, Good }
        readonly Style style;
        readonly IRng rng;
        int saw = -1;
        bool defend;
        double focusUntil;
        BlockFight last;

        public BlockBot(Style style, uint seed)
        {
            this.style = style;
            rng = new Mulberry32(seed);
        }

        /// <summary>Drinks below this share of max HP (0: the road's rule, 42 / 48 HP missing, made for a level 5 hero).</summary>
        public double DrinkBelow;

        public bool Slow(BlockFight f) => f.Real < focusUntil;

        public void Act(BlockFight f)
        {
            if (style == Style.Idle || f.Over) return;
            if (f != last)
            {
                last = f;
                saw = -1;
                focusUntil = 0;
            }
            bool good = style == Style.Good;
            if (f.Casts != saw)
            {
                saw = f.Casts;
                defend = good || (f.Heavy && rng.Chance(.5));
            }
            bool low = DrinkBelow > 0 ? f.Hero.Hp < f.Hero.MaxHp * DrinkBelow : f.Hero.MaxHp - f.Hero.Hp >= (good ? 42 : 48);
            if (low && f.PotionRest <= 0) f.Potion();
            if (good && f.Heavy && f.UntilHit < 1.6 && f.UntilHit > 1.4 && f.Focus > .9 && focusUntil < f.Real - 2)
                focusUntil = f.Real + .75;
            if (!f.Ready) return;
            if (good && f.Battle.Intent.Power > 0 && !f.Walking && f.UntilHit <= 1.1 && Interrupt(f)) return;
            if (defend && f.Battle.Intent.Power > 0 && f.UntilHit <= .9 && f.Defend()) return;
            var row = f.Row;
            int count = row.Count;
            bool hold = good && (f.Kit.Special.Low > 0 && f.Enemy.Hp > f.Enemy.MaxHp / 2
                || Waits(f) && count < f.Rules.Slots - 1 || Pushes(f.Kit.Special) > 0);
            if (f.Armed && !hold && (good || rng.Chance(.5)) && f.Fire()) return;
            if (count == 0) return;
            if (!good)
            {
                if (count < 2) return;
                int socket = f.Socket(row[0]);
                if (!f.Board && socket >= 0 && row[0] == f.Kit.Special.Pattern[socket] && rng.Chance(.5) && f.Store(0)) return;
                f.Play(0);
                return;
            }
            int pair = -1, join = -1, bank = -1;
            for (int i = 0; i < count;)
            {
                int n = f.Run(i);
                var kind = f.Kit.Kinds[row[i] - 1];
                // A heal with nothing else to it (or only a Regen) is wasted at high HP.
                bool waste = OnlyHeals(kind) && f.Hero.Hp > f.Hero.MaxHp * .85;
                if (n == 3 && !waste && f.Play(i)) return;
                if (n == 2 && !waste && f.Kit.Weapon.Run == 2 && f.Play(i)) return;
                if (n == 2 && !waste && f.CanPlay(i)) pair = i;
                if (n == 1 && i > 0 && i < count - 1 && row[i - 1] == row[i + 1] && f.CanPlay(i)) join = i;
                int socket = f.Socket(row[i]);
                if (!f.Board && f.PocketRest <= 0 && n == 1 && socket >= 0 && row[i] == f.Kit.Special.Pattern[socket])
                    bank = i;
                i += n;
            }
            if (bank >= 0 && (join < 0 || join == bank)) f.Store(bank);
            else if (join >= 0) f.Play(join);
            else if (count >= f.Rules.Slots - 1 || f.Enemy.Hp <= 22) f.Play(pair >= 0 ? pair : 0);
        }

        static bool OnlyHeals(BlockMove k) => k.Power == null && k.Extra == null
            && (k.Status == null || (k.Self && (Db.Status(k.Status).Regen ?? 0) > 0));

        // A Special with a payoff the build can set up, on a foe that does not carry it yet.
        static bool Waits(BlockFight f)
        {
            var s = f.Kit.Special;
            if (s.Payoff == null || s.Status == s.Payoff.Status) return false;
            foreach (var st in f.Battle.Statuses("enemy")) if (st.Def.Id == s.Payoff.Status) return false;
            foreach (var k in f.Kit.Kinds)
                if (!k.Self && (k.Status == s.Payoff.Status || k.Extra != null && !k.Extra.Self && k.Extra.Status == s.Payoff.Status))
                    return true;
            return false;
        }

        static double Pushes(BlockMove special) => special.Delay != null && special.Delay.Length > 0 ? special.Delay[0] : 0;

        // A cast about to land: fire a Special that pushes it back, or play the group that pushes it back the most (2 or more
        // blocks), whichever pushes more.
        static bool Interrupt(BlockFight f)
        {
            int best = -1;
            double most = 0;
            for (int i = 0; i < f.Row.Count;)
            {
                int n = f.Run(i);
                var d = f.Kit.Kinds[f.Row[i] - 1].Delay;
                if (n >= 2 && d != null && d[n - 1] > most && f.CanPlay(i)) { best = i; most = d[n - 1]; }
                i += n;
            }
            if (f.Armed && Pushes(f.Kit.Special) > most && f.Fire()) return true;
            return best >= 0 && f.Play(best);
        }

        /// <summary>One whole road played by a bot; the session must have the tier open.</summary>
        public static BlockRoad PlayRoad(BlockSession session, string road, int tier, Style style, uint seed)
        {
            var r = session.Start(road, tier, new Mulberry32(seed)) ?? throw new InvalidOperationException("Road not open");
            var bot = new BlockBot(style, seed + 17);
            while (!r.Over)
            {
                var f = r.Fight;
                if (r.Stage == "fight")
                    while (!f.Over && f.Real < 900)
                    {
                        bot.Act(f);
                        f.Advance(.1, bot.Slow(f));
                    }
                if (r.Stage == "fight" && !f.Over) throw new InvalidOperationException("Block fight timed out");
                r.Continue();
            }
            return r;
        }

        /// <summary>A session for a class with the road's tiers up to `tier` open, wearing `build` (null: the start).</summary>
        public static BlockSession Session(string cls, string road, int tier, BlockLoadout build = null)
        {
            var s = new BlockSession(cls);
            if (tier > 1) s.Cleared[road] = tier - 1;
            if (build != null)
            {
                foreach (var k in build.Kinds) s.Give(new BlockDrop { Type = "kind", Id = k });
                s.Give(new BlockDrop { Type = "special", Id = build.Special });
                s.Give(new BlockDrop { Type = "weapon", Id = build.Weapon });
                foreach (var k in build.Charms) s.Give(new BlockDrop { Type = "charm", Id = k });
                if (!s.SetBuild(build)) throw new ArgumentException("Bad build: " + s.Check(build));
            }
            return s;
        }

        /// <summary>
        /// Roads per row, seeded (seed + i * 37 for the road, + 17 for the bot). A row's columns, averaged over its roads:
        /// Won% roads won; Fight s real seconds of fighting a road (losses too, walk-ins in); Lap s the same for won roads;
        /// Mon s seconds a stop monster, from its arrival to its death (walk-in left out); End s the same for the end fight;
        /// HP1 / HP2 / HPe the hero's HP at the end of each stop and of the end fight (roads that got there);
        /// Pots potions drunk; R1 R2 R3 runs of that size played; Spec Specials; Def Defends; Lost blocks lost to a full row.
        /// </summary>
        public static string RoadReport(int roads = 200, string road = "thornwood", string onlyClass = null, int onlyTier = 0,
            string onlyBot = null, BlockLoadout build = null, uint seedBase = 30000)
        {
            var text = new StringBuilder();
            var data = Db.Data.Blocks;
            var def = data.Roads[road];
            text.Append(FormattableString.Invariant(
                $"Road {road}: {roads} roads a row, seeds {seedBase} + i*37. Feed {data.Slots} slots, {data.Drop}s ({data.FastDrop}s), {data.Opening} to start. Play x{data.Play}.")).Append('\n');
            for (int t = 0; t < def.Tiers.Count; t++)
                text.Append(FormattableString.Invariant(
                    $"Tier {t + 1}: level +{def.Tiers[t].Level}, HP x{def.Tiers[t].Hp}, twists [{string.Join(",", def.Tiers[t].Twists)}]")).Append('\n');
            text.Append("Class    T Bot     Won%  Fight s  Lap s  Mon s  End s   HP1   HP2   HPe  Pots    R1    R2    R3  Spec   Def  Lost").Append('\n');
            foreach (string cls in data.Classes.Keys)
            {
                if (onlyClass != null && cls != onlyClass) continue;
                for (int tier = 1; tier <= def.Tiers.Count; tier++)
                {
                    if (onlyTier != 0 && tier != onlyTier) continue;
                    foreach (Style style in Enum.GetValues(typeof(Style)))
                    {
                        if (onlyBot != null && !string.Equals(style.ToString(), onlyBot, StringComparison.OrdinalIgnoreCase)) continue;
                        double won = 0, fight = 0, lap = 0, pots = 0, specials = 0, defends = 0, lost = 0;
                        var runs = new double[4];
                        var mon = new List<double>();
                        var end = new List<double>();
                        var hp = new List<double>[def.Stops.Count + 1];
                        for (int k = 0; k < hp.Length; k++) hp[k] = new List<double>();
                        for (uint i = 0; i < roads; i++)
                        {
                            uint seed = seedBase + i * 37;
                            var s = Session(cls, road, tier, build);
                            var r = PlayRoad(s, road, tier, style, seed);
                            double secs = r.Fights.Sum(f => f.Real);
                            fight += secs;
                            if (r.Stage == "won") { won++; lap += secs; }
                            for (int k = 0; k < r.StopHp.Count; k++) hp[k].Add(r.StopHp[k]);
                            for (int k = 0; k < r.Fights.Count; k++)
                            {
                                var f = r.Fights[k];
                                (k < def.Stops.Count ? mon : end).AddRange(f.MonsterSeconds);
                                pots += f.Drunk;
                                for (int n = 1; n <= 3; n++) runs[n] += f.Runs[n];
                                specials += f.Specials;
                                defends += f.Defends;
                                lost += f.Lost;
                            }
                        }
                        string avg(List<double> v) => v.Count == 0 ? "-" : v.Average().ToString("F1", CultureInfo.InvariantCulture);
                        string avg0(List<double> v) => v.Count == 0 ? "-" : v.Average().ToString("F0", CultureInfo.InvariantCulture);
                        text.AppendFormat(CultureInfo.InvariantCulture,
                            "{0,-8} {1} {2,-6} {3,5:F1} {4,8:F1} {5,6} {6,6} {7,6} {8,5} {9,5} {10,5} {11,5:F2} {12,5:F1} {13,5:F1} {14,5:F1} {15,5:F1} {16,5:F1} {17,5:F1}\n",
                            cls, tier, style, 100 * won / roads, fight / roads, won > 0 ? (lap / won).ToString("F1", CultureInfo.InvariantCulture) : "-",
                            avg(mon), avg(end), avg0(hp[0]), avg0(hp[1]), avg0(hp[def.Stops.Count]), pots / roads,
                            runs[1] / roads, runs[2] / roads, runs[3] / roads, specials / roads, defends / roads, lost / roads);
                    }
                }
            }
            return text.ToString();
        }

        public static string Report(int samples = 200)
        {
            var text = new StringBuilder();
            foreach (string cls in Db.Data.Blocks.Classes.Keys)
            {
                var p = BlockFight.Starter(cls);
                double hit = (p.WeaponDamage[0] + p.WeaponDamage[1]) / 2 + Math.Floor(p.StatForType(p.WeaponDamageType) * Db.B.StatDamageScale);
                text.AppendLine(FormattableString.Invariant($"{cls}  HP {p.MaxHp}  hit {hit}  armor {p.DefenseFor("melee")}"));
            }
            text.AppendLine($"\n{samples} fights per row. Times include losses. HP is for wins.");
            text.AppendLine("Mode    Enemy            Class    Bot      Win%  Real s  Game s  HP   Slow%  Specials  Clean");
            foreach (bool board in new[] { false, true })
            foreach (string monster in Db.Data.Blocks.Singles)
            foreach (string cls in Db.Data.Blocks.Classes.Keys)
            foreach (Style style in Enum.GetValues(typeof(Style)))
            {
                double wins = 0, real = 0, time = 0, hp = 0, slow = 0, specials = 0, clean = 0;
                for (uint i = 0; i < samples; i++)
                {
                    uint seed = 20000 + i * 37;
                    var f = new BlockFight(cls, monster, board, new Mulberry32(seed));
                    var bot = new BlockBot(style, seed + 17);
                    while (!f.Over && f.Real < 360)
                    {
                        bot.Act(f);
                        f.Advance(.1, bot.Slow(f));
                    }
                    if (!f.Over) throw new InvalidOperationException("Block fight timed out");
                    if (f.Won) { wins++; hp += f.Hero.Hp; }
                    real += f.Real;
                    time += f.Time;
                    slow += f.SlowTime;
                    specials += f.Specials;
                    clean += f.Clean;
                }
                text.AppendFormat(CultureInfo.InvariantCulture,
                    "{0,-7} {1,-16} {2,-8} {3,-6} {4,6:F1} {5,7:F1} {6,7:F1} {7,4:F0} {8,6:F1} {9,9:F1} {10,6:F1}\n",
                    board ? "Board" : "Pocket", monster, cls, style, 100 * wins / samples, real / samples, time / samples,
                    hp / Math.Max(1, wins), 100 * slow / real, specials / samples, clean / samples);
            }
            return text.ToString();
        }
    }
}
