using System;
using System.Globalization;
using System.Text;

namespace Drakepg.Rules
{
    // All decisions use visible information. The plain bot sometimes banks a single and attempts half the heavy blocks.
    public sealed class BlockBot
    {
        public enum Style { Idle, Plain, Good }
        readonly Style style;
        readonly IRng rng;
        int saw = -1;
        bool defend;
        double focusUntil;

        public BlockBot(Style style, uint seed)
        {
            this.style = style;
            rng = new Mulberry32(seed);
        }

        public bool Slow(BlockFight f) => f.Real < focusUntil;

        public void Act(BlockFight f)
        {
            if (style == Style.Idle || f.Over) return;
            bool good = style == Style.Good;
            if (f.Casts != saw)
            {
                saw = f.Casts;
                defend = good || (f.Heavy && rng.Chance(.5));
            }
            if (f.Hero.MaxHp - f.Hero.Hp >= (good ? 42 : 48) && f.PotionRest <= 0) f.Potion();
            if (good && f.Heavy && f.UntilHit < 1.6 && f.UntilHit > 1.4 && f.Focus > .9 && focusUntil < f.Real - 2)
                focusUntil = f.Real + .75;
            if (!f.Ready) return;
            if (defend && f.Battle.Intent.Power > 0 && f.UntilHit <= .9 && f.Defend()) return;
            if (f.Armed && (good || rng.Chance(.5))) { f.Fire(); return; }
            var row = f.Row;
            int count = row.Count;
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
                bool waste = f.Kit.Kinds[row[i] - 1].Name == "Support" && f.Hero.Hp > f.Hero.MaxHp * .85;
                if (n == 3 && !waste) { f.Play(i); return; }
                if (n == 2 && !waste) pair = i;
                if (n == 1 && i > 0 && i < count - 1 && row[i - 1] == row[i + 1]) join = i;
                int socket = f.Socket(row[i]);
                if (!f.Board && f.PocketRest <= 0 && n == 1 && socket >= 0 && row[i] == f.Kit.Special.Pattern[socket])
                    bank = i;
                i += n;
            }
            if (bank >= 0 && (join < 0 || join == bank)) f.Store(bank);
            else if (join >= 0) f.Play(join);
            else if (count >= f.Rules.Slots - 1 || f.Enemy.Hp <= 22) f.Play(pair >= 0 ? pair : 0);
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
            foreach (string monster in Db.Data.Blocks.Fights.Keys)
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
