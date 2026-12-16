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

    /// <summary>One book a won fight trained: its wins and level before and after (the screens draw it: Game/Ui/SpellGainRow.cs).</summary>
    public sealed class SpellGain
    {
        public string Id, Name;
        public int WinsBefore, WinsAfter, LevelBefore, LevelAfter;
        public bool LevelUp => LevelAfter > LevelBefore;
        /// <summary>This win reached the level that opens the book's two paths.</summary>
        public bool PathOpens => LevelBefore < SpellProgress.Data.PathLevel && LevelAfter >= SpellProgress.Data.PathLevel;
        public bool Mastered => LevelAfter >= SpellProgress.MaxLevel;
    }

    public sealed class SpellGift
    {
        /// <summary>Text: the gift's number line. Detail: the sentence for a gift that does more than its number (null: none).</summary>
        public string Effect, Text, Detail;
        public double Value;
        public string Describe(int level) => $"{Text}  {Value * SpellProgress.Data.Scale[level - 1]:0%}";
    }

    public sealed class SpellLesson
    {
        public SpellGift Passive;
        public SpellGift[] Paths;
        /// <summary>A book with a behaviour of its own (the mage's three): its level 1 line, and the training numbers that grow with its level.</summary>
        public string First;
        public string[] Grows;
    }

    public sealed class SpellTechnique
    {
        public string Learn, Master, Combo;
        public double Value;
    }

    public sealed class SpellTraining
    {
        public int TechniqueLevel;
        public Dictionary<string, SpellTechnique> Techniques;
        public int[] Wins;
        public double[] Scale;
        public int PathLevel, SpreadTurns;
        public double GaleDelay;
        /// <summary>By the book's level (index level - 1): Fire's explosion as a share of a hit; how many more foes Wind carries Burn or Chill to.</summary>
        public double[] Burst;
        public int[] Spread;
        /// <summary>The level each unlock starts at: Fire's explosions set Burn; a Chilled foe's death Chills the next.</summary>
        public int Ignite, Frostbite;
        /// <summary>Short lines for SpellProgress.Steps ({0}: the number at that level).</summary>
        public Dictionary<string, string> Words;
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
            var progress = BlockBooks.State(p).Progress;
            if (!progress.TryGetValue(id, out var record)) progress[id] = record = new SpellRecord();
            record.Path = effect;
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

        /// <summary>
        /// Five short lines, one per level, of what each level of a book gives: level 1 its passive (a behaviour book's own
        /// line), the path level "Choose a path", the others what grows there (an unlock first, then a grown number), else
        /// the passive's number at that level.
        /// </summary>
        public static string[] Steps(string classId, string bookId)
        {
            if (BlockBooks.Find(classId, bookId) == null || !Data.Books.TryGetValue(bookId, out var lesson))
                return new string[0];
            var lines = new string[MaxLevel];
            for (int level = 1; level <= MaxLevel; level++)
            {
                string line = null;
                if (level == 1) line = lesson.First ?? lesson.Passive.Describe(1);
                else if (level == Data.PathLevel) line = Word("path");
                else if (Data.Techniques.TryGetValue(bookId, out var technique) && level == Data.TechniqueLevel)
                    line = technique.Learn;
                else if (level == MaxLevel && Data.Techniques.TryGetValue(bookId, out technique))
                    line = technique.Master;
                else
                {
                    var grows = lesson.Grows ?? new string[0];
                    line = grows.Where(k => Unlock(k) == level).Select(Word).FirstOrDefault();
                    foreach (string key in grows)
                    {
                        if (line != null) break;
                        string now = Grown(key, level);
                        if (now != null) line = Word(key).Replace("{0}", now);
                    }
                    line ??= lesson.Passive.Describe(level);
                }
                lines[level - 1] = line;
            }
            return lines;
        }

        static string Word(string key) => Data.Words != null && Data.Words.TryGetValue(key, out var w) ? w : key;
        static int Unlock(string key) => key == "ignite" ? Data.Ignite : key == "frostbite" ? Data.Frostbite : 0;

        // The number a behaviour has at this level, when it differs from the level before (null: unchanged or not a number).
        static string Grown(string key, int level)
        {
            if (key == "burst" && Data.Burst[level - 1] != Data.Burst[level - 2]) return $"{Data.Burst[level - 1]:0%}";
            if (key == "spread" && Data.Spread[level - 1] != Data.Spread[level - 2]) return Data.Spread[level - 1].ToString();
            return null;
        }

        readonly Dictionary<string, double> bonuses = new Dictionary<string, double>();
        readonly Dictionary<string, int> levels = new Dictionary<string, int>();
        readonly HashSet<string> played = new HashSet<string>();
        bool paid;
        public string Result { get; private set; }
        /// <summary>What the win trained, one entry per book, in the order of Result (empty before Award and when nothing trained).</summary>
        public List<SpellGain> Gains { get; } = new List<SpellGain>();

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
        public bool Learned(string id) => LevelOf(id) >= Data.TechniqueLevel && Data.Techniques.ContainsKey(id);
        /// <summary>A carried book's level (0: not carried in this fight).</summary>
        public int LevelOf(string id) => levels.TryGetValue(id, out var level) ? level : 0;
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
                Gains.Add(new SpellGain { Id = id, Name = name, WinsBefore = r.Wins - 1, WinsAfter = r.Wins, LevelBefore = before, LevelAfter = after });
            }
            Result = string.Join("   ·   ", gained);
        }

        /// <param name="shatter">A crit on a Chilled foe with Frost's gift (the screen says "Shatter": BattleEvent.Shatter).</param>
        internal double Hit(Battle b, bool hero, string element, bool crit, bool opener, out bool shatter)
        {
            double bonus = 0;
            shatter = false;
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
                if (hero && crit && id == "chill" && Bonus("coldCrit") > 0)
                {
                    bonus += Bonus("coldCrit");
                    shatter = true;
                }
            }
            return Math.Max(0, 1 + bonus);
        }
    }
}
