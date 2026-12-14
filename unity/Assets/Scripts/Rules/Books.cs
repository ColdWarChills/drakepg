using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>
    /// Skill books (docs/BUILD_VARIETY_SPEC.md), a port of src/game/Books.ts: every skill but the class's level 1 one is a
    /// book. A level skill's book is handed over once its level is reached, one at a time (HandOverLevelBook, save v23).
    /// Towns sell element books, story bosses teach class skills, Elites, guild promotions, Heroic wins and sure chests
    /// are extras. A book is used up when read.
    /// </summary>
    public static class Books
    {
        static Balance B => Db.B;

        public static string BookId(string skillId) => "book_" + skillId;

        /// <summary>The skill a book teaches, or null for any other item.</summary>
        public static SkillDef BookSkill(ItemDef def) => def.Type == "book" ? Db.Skill(def.SkillId) : null;

        /// <summary>The level a book can be read from: a class's level skill (a level book, Player.IsLevelBook) at its level, else ReadLevel.</summary>
        public static int ReadLevelOf(SkillDef skill)
        {
            var levels = Db.Data.Classes.SelectMany(c => c.Skills).Where(s => s.SkillId == skill.Id && s.Level > 1).Select(s => s.Level).ToList();
            return levels.Count > 0 ? levels.Min() : skill.ReadLevel ?? 1;
        }

        /// <summary>Class books teach only their class; generic ones anyone.</summary>
        public static bool ReadableBy(SkillDef skill, string classId) => skill.ClassId == null || skill.ClassId == classId;

        /// <summary>ok, class (another class's book), level (too low yet) or known.</summary>
        public static string CanRead(Player player, SkillDef skill)
        {
            if (!ReadableBy(skill, player.Data.ClassId)) return "class";
            if (player.KnowsSkill(skill.Id)) return "known";
            if (player.Level < ReadLevelOf(skill)) return "level";
            return "ok";
        }

        /// <summary>
        /// Read a book from the bag: learn its skill and use the book up. Returns what CanRead said. A level skill's book
        /// starts the wait before the next one (Balance.Books.LevelWait won fights).
        /// </summary>
        public static string ReadBook(Player player, string itemId)
        {
            var skill = BookSkill(Db.Item(itemId));
            if (skill == null || player.CountItem(itemId) == 0) return "class";
            var check = CanRead(player, skill);
            if (check != "ok") return check;
            player.RemoveItem(itemId);
            player.Data.Learned.Add(skill.Id);
            if (Player.IsLevelBook(itemId)) player.Data.BookWait = B.Books.LevelWait;
            return "ok";
        }

        /// <summary>Known, or its book is in the bag: drops and chests skip it.</summary>
        public static bool KnowsOrHolds(Player player, string skillId) => player.KnowsSkill(skillId) || player.CountItem(BookId(skillId)) > 0;

        // --- Level skills: their books come one at a time (save v23), a port of the same part of Books.ts ---

        public static bool IsLevelBook(string itemId) => Player.IsLevelBook(itemId);

        /// <summary>
        /// The class's level skills above level 1, in level order: the books HandOverLevelBook gives. `blocks` (map fights
        /// are block fights, BlockMode.Fights): only those that give him a block book he has not got another way
        /// (BlockBooks.LevelBlock, docs/BOOKS_SPEC.md 6); the others bring no card and hold nothing up.
        /// </summary>
        static IEnumerable<ClassSkill> LevelBookSkills(Player player, bool blocks = false) =>
            player.ClassDef.Skills.Where(s => s.Level > 1 && (!blocks || BlockBooks.LevelBlock(player, s.SkillId) != null));

        /// <summary>A level book in the bag or the bank, not read yet: it holds back the next one (`blocks`: LevelBookSkills).</summary>
        public static SkillDef HeldLevelBook(Player player, bool blocks = false)
        {
            bool Banked(string id) => player.Data.Bank.Items.Any(e => e.ItemId == id && e.Qty > 0);
            var held = LevelBookSkills(player, blocks).FirstOrDefault(s => !player.KnowsSkill(s.SkillId)
                && (player.CountItem(BookId(s.SkillId)) > 0 || Banked(BookId(s.SkillId))));
            return held != null ? Db.Skill(held.SkillId) : null;
        }

        /// <summary>The first level skill the hero has reached but neither knows nor holds.</summary>
        static ClassSkill NextLevelSkill(Player player, bool blocks = false) =>
            LevelBookSkills(player, blocks).FirstOrDefault(s => s.Level <= player.Level && !player.KnowsSkill(s.SkillId));

        /// <summary>
        /// The level skill whose book is due now, or null: its level reached, no level book unread (bag or bank), and
        /// BookWait won fights passed since the last one was read (the first needs none).
        /// </summary>
        public static SkillDef LevelBookDue(Player player, bool blocks = false)
        {
            if (player.Data.BookWait > 0 || HeldLevelBook(player, blocks) != null) return null;
            var next = NextLevelSkill(player, blocks);
            return next != null ? Db.Skill(next.SkillId) : null;
        }

        /// <summary>
        /// Hand over the level book that is due (into the bag, even a full one): its skill, or null when none is due.
        /// `blocks`: a block hero's, only the level books that give a block book (the mage's first is Frost Lance at 3).
        /// </summary>
        public static SkillDef HandOverLevelBook(Player player, bool blocks = false)
        {
            var skill = LevelBookDue(player, blocks);
            if (skill != null) player.AddItem(BookId(skill.Id));
            return skill;
        }

        /// <summary>A fight won: one less to wait for the next level book.</summary>
        public static void WonFight(Player player)
        {
            if (player.Data.BookWait > 0) player.Data.BookWait -= 1;
        }

        /// <summary>A fight ended (Battle.State): only a win counts toward the next level book (a loss, flight or escape doesn't).</summary>
        public static void FightOver(Player player, string state)
        {
            if (state == "victory") WonFight(player);
        }

        /// <summary>
        /// Bots and chapter starts: every level skill up to `upTo` (default the hero's level) learned in the class's order,
        /// as a player who read every book at once. Known ones are skipped; their books in the bag go. Each one learned is
        /// carried while a battle slot is free (Player.CarryNew), as reading its book does.
        /// </summary>
        public static void LearnLevelSkills(Player player, int? upTo = null)
        {
            var cap = upTo ?? player.Level;
            foreach (var s in LevelBookSkills(player).ToList())
            {
                if (s.Level > cap || player.KnowsSkill(s.SkillId)) continue;
                player.RemoveItem(BookId(s.SkillId));
                player.Data.Learned.Add(s.SkillId);
                player.CarryNew(s.SkillId);
            }
        }

        /// <summary>When a skill is worth pressing, in a few plain words built from its kind (the read card says it).</summary>
        public static string WhenToPress(SkillDef skill) => skill.Kind switch
        {
            "damage" => "Press it any turn it is ready: it hits harder than Attack.",
            "heal" => "Press it when your HP falls under half.",
            "buff" => "Press it on a fight's first turn.",
            "mana" => "Press it when your MP runs low.",
            _ => "Press it to get away from a fight.",
        };

        /// <summary>
        /// A new skill's "New" glow on its battle button (Data.FreshSkills, until pressed once) shows only when pressing it
        /// now is worth it, so it never invites a wasted press: it can be used, and a damage skill hurts this monster, a
        /// heal finds the hero under half HP, a buff is on the fight's first turn, a mana skill finds MP under half.
        /// </summary>
        public static bool GlowsNow(Battle battle, SkillDef skill)
        {
            var p = battle.Player;
            if (!p.Data.FreshSkills.Contains(skill.Id) || !battle.CanUseSkill(skill.Id)) return false;
            switch (skill.Kind)
            {
                case "damage":
                    var hit = battle.ExpectedSkillHit(skill);
                    return hit != null && !hit.Absorbed && hit.PerHit > 0;
                case "heal": return p.Hp < p.MaxHp * 0.5;
                case "buff": return battle.Turn == 0;
                case "mana": return p.Mp < p.MaxMp * 0.5;
                default: return false;
            }
        }

        /// <summary>The family book and the Ward of an element that this class can read (skill ids).</summary>
        public static List<string> ElementBooks(string classId, string element) =>
            new[] { element + "_" + Db.Class(classId).Family, element + "_ward" }
                .Where(id => Db.HasSkill(id) && Db.HasItem(BookId(id))).ToList();

        /// <summary>What a shop shows this hero: its stock plus its elements' books, minus books the class can't read or knows.</summary>
        public static List<string> ShopStock(Player player, NpcRole role)
        {
            var books = (role.Books ?? new List<string>()).SelectMany(e => ElementBooks(player.Data.ClassId, e)).Select(BookId);
            return role.Stock.Concat(books).Where(id =>
            {
                var skill = BookSkill(Db.Item(id));
                return skill == null || (ReadableBy(skill, player.Data.ClassId) && !player.KnowsSkill(skill.Id));
            }).ToList();
        }

        /// <summary>
        /// An Elite's book: one of its area's element books you neither know nor hold. Balance.Books.Drop.Chance per Elite,
        /// sure on the SureAfter-th Elite without one (PlayerData.BookPity, per loot table). Null when nothing is missing.
        /// </summary>
        public static string EliteBook(Player player, string tableId, IRng rng)
        {
            var elements = Db.LootTable(tableId).Books ?? new List<string>();
            var missing = elements.SelectMany(e => ElementBooks(player.Data.ClassId, e)).Where(id => !KnowsOrHolds(player, id)).ToList();
            if (missing.Count == 0) return null;
            var pity = player.Data.BookPity;
            var d = B.Books.Drop;
            var dry = pity.TryGetValue(tableId, out var n) ? n : 0;
            if (dry + 1 >= d.SureAfter || rng.Chance(Cheats.Boosted(d.Chance)))
            {
                pity.Remove(tableId);
                return BookId(missing[rng.RandInt(0, missing.Count - 1)]);
            }
            pity[tableId] = dry + 1;
            return null;
        }

        /// <summary>A side room's sure chest may hold a book (RoomDef.Chest.Book) until you know or hold it.</summary>
        public static string ChestBook(Player player, RoomDef room)
        {
            var id = room.Chest?.Book;
            return id != null && !KnowsOrHolds(player, id) ? BookId(id) : null;
        }

        /// <summary>The first Heroic win's book (ClassDef.HeroicBook), until you know or hold it.</summary>
        public static string HeroicBook(Player player)
        {
            var id = player.ClassDef.HeroicBook;
            return id != null && !KnowsOrHolds(player, id) ? BookId(id) : null;
        }

        // --- Spellbook ---

        public class Entry
        {
            public SkillDef Skill;
            public bool Known;
            /// <summary>level (a level skill), class (a class book), family (an element family book) or generic.</summary>
            public string Group;
            /// <summary>Level skills: the level that teaches it. Books: the level to read it.</summary>
            public int Level;
            /// <summary>Where to get it, the likeliest first.</summary>
            public List<string> Sources;
        }

        /// <summary>Every skill this class can get, in spellbook order: level skills, class books, the element family, generic books.</summary>
        public static List<Entry> Spellbook(Player player)
        {
            var cls = player.ClassDef;
            Entry Make(SkillDef skill, string group, int level) => new Entry
            {
                Skill = skill,
                Known = player.KnowsSkill(skill.Id),
                Group = group,
                Level = level,
                Sources = group == "level" ? LevelSources(player, skill, level) : BookSources(skill.Id),
            };
            var levelIds = new HashSet<string>(cls.Skills.Select(s => s.SkillId));
            var list = new List<Entry>();
            list.AddRange(cls.Skills.Select(s => Make(Db.Skill(s.SkillId), "level", s.Level)));
            list.AddRange(cls.Books.Select(id => Make(Db.Skill(id), "class", ReadLevelOf(Db.Skill(id)))));
            list.AddRange(Db.Data.Elements.Select(e => Db.Skill(e + "_" + cls.Family)).Where(s => !levelIds.Contains(s.Id))
                .Select(s => Make(s, "family", ReadLevelOf(s))));
            // The data's read level as before: level skills sit here too, and their class level would move the hint's "Level N".
            list.AddRange(Db.Data.Skills.Where(s => s.ClassId == null).Select(s => Make(s, "generic", s.ReadLevel ?? 1)));
            return list;
        }

        /// <summary>
        /// Where a level skill comes from for this hero: "Level 6" (its book comes then); "its book is in your bag" when
        /// held; once the level is reached but the book isn't out yet, what it waits for (a book to read, or won fights).
        /// </summary>
        public static List<string> LevelSources(Player player, SkillDef skill, int level, bool blocks = false)
        {
            string Line()
            {
                if (level <= 1 || player.KnowsSkill(skill.Id)) return $"Level {level}";
                var book = BookId(skill.Id);
                if (player.CountItem(book) > 0) return $"Level {level}: its book is in your bag";
                if (player.Data.Bank.Items.Any(e => e.ItemId == book)) return $"Level {level}: its book is in your bank";
                if (level > player.Level) return $"Level {level}";
                var held = HeldLevelBook(player, blocks);
                if (held != null) return $"Level {level}: after you read {held.Name}";
                var next = NextLevelSkill(player, blocks);
                if (next != null && next.SkillId != skill.Id) return $"Level {level}: after {Db.Skill(next.SkillId).Name}";
                var wait = player.Data.BookWait;
                return wait > 0 ? $"Level {level}: in {wait} more won fight{(wait > 1 ? "s" : "")}" : $"Level {level}: on your way";
            }
            return new List<string> { Line() };
        }

        static Dictionary<string, List<string>> sourceIndex;
        static GameData indexedData;

        /// <summary>Where a skill's book comes from, read from the data (shops, quests, promotions, Heroic, chests, Elites).</summary>
        public static List<string> BookSources(string skillId)
        {
            if (sourceIndex == null || indexedData != Db.Data) BuildSources();
            if (sourceIndex.TryGetValue(skillId, out var found) && found.Count > 0) return found;
            return new List<string> { ReadLevelOf(Db.Skill(skillId)) >= 20 ? "A class quest at level 20" : "Later in the story" };
        }

        static void BuildSources()
        {
            var output = new Dictionary<string, List<string>>();
            void Add(string skillId, string text)
            {
                if (!output.TryGetValue(skillId, out var list)) output[skillId] = list = new List<string>();
                if (!list.Contains(text)) list.Add(text);
            }
            IEnumerable<string> FamilyAndWard(string e) => Db.Data.Classes.Select(c => e + "_" + c.Family).Append(e + "_ward");
            foreach (var room in Db.Data.Rooms)
            {
                foreach (var npc in room.Npcs)
                {
                    if (npc.Role?.Kind != "shop") continue;
                    foreach (var id in npc.Role.Stock)
                    {
                        var def = Db.Item(id);
                        if (def.Type == "book") Add(def.SkillId, $"Sold in {room.Name}");
                    }
                    foreach (var e in npc.Role.Books ?? new List<string>())
                        foreach (var id in FamilyAndWard(e)) Add(id, $"Sold in {room.Name}");
                }
            }
            foreach (var q in Db.Data.Quests)
            {
                if (q.Objective.Kind != "kill" || q.Objective.MonsterId == null) continue;
                var name = Db.Monster(q.Objective.MonsterId).Name;
                foreach (var id in (q.Rewards.ClassBooks ?? new Dictionary<string, string>()).Values) Add(id, $"{name}'s first defeat");
            }
            foreach (var kv in Db.Data.Promotions)
                foreach (var id in (kv.Value?.ClassBooks ?? new Dictionary<string, string>()).Values) Add(id, $"Guild promotion to Rank {kv.Key}");
            foreach (var c in Db.Data.Classes)
                if (c.HeroicBook != null) Add(c.HeroicBook, "First Heroic boss win");
            foreach (var room in Db.Data.Rooms)
                if (room.Chest?.Book != null) Add(room.Chest.Book, $"The chest in {room.Name}");
            foreach (var t in Db.Data.LootTables)
            {
                var area = Db.Data.MapAreas.FirstOrDefault(a => a.Id == t.Id)?.Name ?? t.Id;
                foreach (var e in t.Books ?? new List<string>())
                    foreach (var id in FamilyAndWard(e)) Add(id, $"Elites in {area}");
            }
            foreach (var v in Db.Data.Vendor)
                foreach (var e in v.Elements ?? new List<string>())
                    foreach (var id in FamilyAndWard(e)) Add(id, $"The Spire's vendor, from floor {v.MinFloor}");
            sourceIndex = output;
            indexedData = Db.Data;
        }
    }
}
