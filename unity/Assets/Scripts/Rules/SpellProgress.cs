using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    // Only wins and the selected effect are saved. Old characters start with an empty dictionary.
    public sealed class SpellRecord
    {
        public int Wins;
        public string Path;
    }

    public sealed class SpellGift
    {
        public string Effect, Text;
        public double Value;
        public string Describe(int level) => $"{Text}  {Value * SpellProgress.Data.Scale[level - 1]:0.#%}";
    }

    public sealed class SpellLesson
    {
        public SpellGift Passive;
        public SpellGift[] Paths;
    }

    public sealed class SpellTraining
    {
        public int[] Wins;
        public double[] Scale;
        public int PathLevel, SpreadTurns;
        public double Burst, GaleDelay;
        public Dictionary<string, SpellLesson> Books;
    }

    // One snapshot shared by the whole encounter. Moving a book to another slot never moves its XP.
    public sealed class SpellProgress
    {
        public static SpellTraining Data => Db.Data.Blocks.Training;
        public static int MaxLevel => Data.Wins.Length;
        public static SpellRecord Record(Player p, string id) =>
            BlockBooks.State(p).Progress.TryGetValue(id, out var saved) ? saved : new SpellRecord();
        public static int Level(int wins) => Array.FindLastIndex(Data.Wins, n => wins >= n) + 1;
        public static int Level(Player p, string id) => Level(Record(p, id).Wins);
        public static bool InTown(Player p)
        {
            string room = p.Data.Location?.RoomId;
            return room != null && Db.HasRoom(room) && Db.Room(room).Town != null;
        }

        public static bool Choose(Player p, string id, string effect)
        {
            if (id == null || !InTown(p) || !Data.Books.TryGetValue(id, out var lesson) ||
                !BlockBooks.Owns(p,id) || Level(p,id) < Data.PathLevel ||
                !lesson.Paths.Any(g => g.Effect == effect)) return false;
            BlockBooks.State(p).Progress[id].Path = effect;
            return true;
        }

        internal static void Restore(Player p, Dictionary<string, SpellRecord> saved)
        {
            if (saved == null || Data == null) return;
            foreach (var kv in saved)
            {
                if (kv.Value == null || !Data.Books.TryGetValue(kv.Key, out var lesson) ||
                    !BlockBooks.Owns(p,kv.Key)) continue;
                int wins = Math.Min(Data.Wins.Last(), kv.Value.Wins);
                if (wins <= 0) continue;
                string path = kv.Value.Path;
                if (Level(wins) < Data.PathLevel || !lesson.Paths.Any(g => g.Effect == path)) path = null;
                BlockBooks.State(p).Progress[kv.Key] = new SpellRecord { Wins = wins, Path = path };
            }
        }

        readonly Dictionary<string, double> bonuses = new Dictionary<string, double>();
        readonly Dictionary<string, int> levels = new Dictionary<string, int>();
        readonly HashSet<string> played = new HashSet<string>();
        bool paid;
        public string Result { get; private set; }

        public SpellProgress(Player p, IEnumerable<string> kinds)
        {
            foreach (string id in kinds)
            {
                if (!Data.Books.TryGetValue(id, out var lesson) || levels.ContainsKey(id)) continue;
                var record = Record(p,id);
                int level = Level(record.Wins);
                levels[id] = level;
                void Add(SpellGift gift) => bonuses[gift.Effect] = Bonus(gift.Effect) + gift.Value * Data.Scale[level-1];
                Add(lesson.Passive);
                if (level >= Data.PathLevel)
                    foreach (var gift in lesson.Paths) if (record.Path == gift.Effect) Add(gift);
            }
        }

        public bool Equipped(string id) => levels.ContainsKey(id);
        public bool Mastered(string id) => levels.TryGetValue(id, out var level) && level == MaxLevel;
        internal void Used(string id) => played.Add(id);
        public double Bonus(string effect) => bonuses.TryGetValue(effect, out var amount) ? amount : 0;

        // A regular win or first stage clear only. Turn encounters have no row and train the three equipped passives.
        internal void Award(Player player, bool turns = false)
        {
            if (paid) return;
            paid = true;
            var gained = new List<string>();
            foreach (string id in levels.Keys)
            {
                if ((!turns && !played.Contains(id)) || !BlockBooks.Owns(player,id)) continue;
                var r = Record(player,id);
                if (r.Wins >= Data.Wins.Last()) continue;
                int before = Level(r.Wins);
                r.Wins++;
                BlockBooks.State(player).Progress[id] = r;
                int after = Level(r.Wins);
                string name = BlockBooks.Find(player.Data.ClassId,id).Name;
                gained.Add(after > before ? $"{name} Lv {after}" : $"{name} +1");
            }
            Result = string.Join("   ·   ", gained);
        }

        internal double Hit(Battle b, bool hero, string element, bool crit, bool opener)
        {
            double bonus = 0;
            var p = b.Player;
            if (hero)
            {
                if (opener) bonus += Bonus("opening");
                if (b.Enemy.Hp <= b.Enemy.MaxHp / 2) bonus += Bonus("finish");
                if (p.Hp <= p.MaxHp / 2) bonus += Bonus("rally");
                if (crit) bonus += Bonus("critical");
                if (element != null) bonus += Bonus("element:" + element);
            }
            else
            {
                bonus -= Bonus("guard");
                if (p.Hp <= p.MaxHp / 2) bonus -= Bonus("ward");
            }
            foreach (var status in b.Statuses("enemy"))
            {
                string id = status.Def.Id;
                bonus += hero ? Bonus("vs:" + id) : -Bonus("resist:" + id);
                if (hero && crit && id == "chill") bonus += Bonus("coldCrit");
            }
            return Math.Max(0, 1 + bonus);
        }
    }
}
