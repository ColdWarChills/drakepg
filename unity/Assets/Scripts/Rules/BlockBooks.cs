using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>The hero's books in the block fight, as saved (PlayerData.Blocks, save v24).</summary>
    public sealed class BlockSave
    {
        /// <summary>Books kept from a pick of three: kind and Special ids of his class. The start and the sure sources are not listed.</summary>
        public List<string> Found = new List<string>();
        /// <summary>The kinds in slots 1 to 3; empty: his class's starting three.</summary>
        public List<string> Kinds = new List<string>();
        /// <summary>The Special he carries; null: his class's starting one.</summary>
        public string Special;
    }

    /// <summary>
    /// Books as the hero's collection (docs/BOOKS_SPEC.md 1, 5, 6). A book is one kind of block or one Special of his class
    /// (src/data/blocks.ts). He owns his class's starting three kinds and Special, every kind whose book skill he knows
    /// (`BlockMove.Book`: Frost Lance, Shield Bash, Fan of Knives, as before), a Special that comes with a kind he owns
    /// (`BlockMove.With`: Icestorm with Frost) and every book kept from a pick of three (BlockSave.Found). He carries any
    /// three owned kinds in slots 1 to 3 and one owned Special (BlockSave.Kinds, Special); nothing set is the class's
    /// start, so a hero who never changed anything fights as before. The pick of three comes after a won map block fight
    /// against an Elite or a story boss: three books he does not own, he keeps one, the others stay in the pool.
    /// </summary>
    public static class BlockBooks
    {
        static BlockClass Shelf(string classId) => Db.Data.Blocks.Classes[classId];

        /// <summary>His saved books (made empty when missing).</summary>
        public static BlockSave State(Player hero) => hero.Data.Blocks ??= new BlockSave();

        /// <summary>Every book of a class: its kinds, then its Specials.</summary>
        public static IEnumerable<BlockMove> All(string classId) => Shelf(classId).Kinds.Concat(Shelf(classId).Specials);

        /// <summary>A book of the class by id, or null.</summary>
        public static BlockMove Find(string classId, string id) => id == null ? null : All(classId).FirstOrDefault(b => b.Id == id);

        /// <summary>A kind (true) or a Special (false) of the class.</summary>
        public static bool IsKind(string classId, string id) => Shelf(classId).Kinds.Any(k => k.Id == id);

        /// <summary>He owns this book of his class.</summary>
        public static bool Owns(Player hero, BlockMove book)
        {
            if (book == null) return false;
            var cls = Shelf(hero.Data.ClassId);
            if (book.With != null) return Owns(hero, Find(hero.Data.ClassId, book.With));
            if (cls.Start.Kinds.Contains(book.Id) || cls.Start.Special == book.Id) return true;
            if (book.Book != null && hero.KnowsSkill(book.Book)) return true;
            return State(hero).Found.Contains(book.Id);
        }

        public static bool Owns(Player hero, string id) => Owns(hero, Find(hero.Data.ClassId, id));

        /// <summary>The books a pick of three can offer him: his class's that he does not own; one that comes with a kind (Icestorm) never alone.</summary>
        public static List<BlockMove> Pool(Player hero) =>
            All(hero.Data.ClassId).Where(b => b.With == null && !Owns(hero, b)).ToList();

        /// <summary>A pick of three: up to `count` books from the pool, at random; empty when he owns them all.</summary>
        public static List<BlockMove> Roll(Player hero, IRng rng, int count = 3)
        {
            var pool = Pool(hero);
            var picked = new List<BlockMove>();
            while (picked.Count < count && pool.Count > 0)
            {
                int i = Math.Min(pool.Count - 1, (int)(rng.Next() * pool.Count));
                picked.Add(pool[i]);
                pool.RemoveAt(i);
            }
            return picked;
        }

        /// <summary>He keeps this book from a pick (only one in his pool). False: nothing changed. The caller saves.</summary>
        public static bool Take(Player hero, string id)
        {
            if (!Pool(hero).Any(b => b.Id == id)) return false;
            State(hero).Found.Add(id);
            return true;
        }

        /// <summary>A pick of three is due after a won map fight against this monster: an Elite or a story boss (not a road's gate guard).</summary>
        public static bool PickDue(MonsterDef monster, string roomId) => monster.Elite != null || BlockMain.Kind(monster, roomId) == "boss";

        /// <summary>The pool is empty: the pick gives this much gold instead (added here). The caller saves.</summary>
        public static double GiveGold(Player hero)
        {
            var gold = Db.Data.Blocks.PickGold;
            hero.Data.Gold += gold;
            return gold;
        }

        static bool ValidKinds(Player hero, List<string> kinds) =>
            kinds != null && kinds.Count == 3 && kinds.Distinct().Count() == 3
            && kinds.All(id => IsKind(hero.Data.ClassId, id) && Owns(hero, id));

        /// <summary>The three kinds in his slots (the class's start when none are set or the set ones are not all his).</summary>
        public static List<string> Kinds(Player hero)
        {
            var saved = State(hero).Kinds;
            return ValidKinds(hero, saved) ? new List<string>(saved) : new List<string>(Shelf(hero.Data.ClassId).Start.Kinds);
        }

        /// <summary>The Special he carries (the class's start when none is set or it is not his).</summary>
        public static string Special(Player hero)
        {
            var id = State(hero).Special;
            return id != null && !IsKind(hero.Data.ClassId, id) && Owns(hero, id) ? id : Shelf(hero.Data.ClassId).Start.Special;
        }

        /// <summary>The hero's build by ids: his three kinds and Special, the class's starting weapon and charms (a copy).</summary>
        public static BlockLoadout Loadout(Player hero)
        {
            var ids = Shelf(hero.Data.ClassId).Start.Clone();
            ids.Kinds = Kinds(hero);
            ids.Special = Special(hero);
            return ids;
        }

        /// <summary>
        /// Puts an owned kind in slot 1 to 3. When it already sits in another slot, the two swap. False: not a kind he owns,
        /// or no such slot. The caller saves.
        /// </summary>
        public static bool Place(Player hero, string kindId, int slot)
        {
            if (slot < 1 || slot > 3 || !IsKind(hero.Data.ClassId, kindId) || !Owns(hero, kindId)) return false;
            var kinds = Kinds(hero);
            int at = kinds.IndexOf(kindId);
            if (at >= 0) kinds[at] = kinds[slot - 1];
            kinds[slot - 1] = kindId;
            State(hero).Kinds = kinds;
            return true;
        }

        /// <summary>Carries an owned Special. False: not a Special he owns. The caller saves.</summary>
        public static bool SetSpecial(Player hero, string specialId)
        {
            if (specialId == null || IsKind(hero.Data.ClassId, specialId) || !Owns(hero, specialId)) return false;
            State(hero).Special = specialId;
            return true;
        }

        /// <summary>The kind of this class that knowing `skillId` gives (for the words when its book is read), or null.</summary>
        public static BlockMove GivenBy(string classId, string skillId) =>
            skillId == null || !Db.Data.Blocks.Classes.ContainsKey(classId ?? "") ? null : Shelf(classId).Kinds.FirstOrDefault(k => k.Book == skillId);

        /// <summary>Where a book he does not own comes from, in one line.</summary>
        public static string Source(Player hero, BlockMove book)
        {
            if (book.With != null) return $"Comes with {Find(hero.Data.ClassId, book.With)?.Name ?? book.With}.";
            if (book.Book != null && Db.HasSkill(book.Book))
            {
                var skill = Db.Skill(book.Book);
                var byLevel = hero.ClassDef.Skills.FirstOrDefault(s => s.SkillId == skill.Id && s.Level > 1);
                if (byLevel != null) return $"From the {skill.Name} book ({Books.LevelSources(hero, skill, byLevel.Level)[0]}), or a pick of three.";
                if (hero.CountItem(Books.BookId(skill.Id)) > 0) return $"The {skill.Name} book is in your bag: read it.";
                var sources = Books.BookSources(skill.Id);
                return sources.Count > 0 ? $"From the {skill.Name} book ({sources[0]}), or a pick of three." : "From a pick of three.";
            }
            return "From a pick of three: beat an Elite or a story boss.";
        }

        /// <summary>The old save's keys for "the other kind is in the slot" (save v22-v23, one choice per class): the slot and the Special that came with it.</summary>
        static readonly Dictionary<string, (int slot, string kind, string special)> OldChoice = new Dictionary<string, (int, string, string)>
        {
            ["mage"] = (1, "frost", "icestorm"),
            ["warrior"] = (3, "bash", null),
            ["rogue"] = (3, "knives", null),
        };

        /// <summary>
        /// v23 -> v24: the "block:&lt;kind&gt;" prize keys go; the one of his class's old choice becomes his build (the kind in
        /// its slot, the Special that came with it). Sanitize then keeps it only if he owns the kind (a key without its
        /// skill counted for nothing, and still does).
        /// </summary>
        public static void MoveOldKey(PlayerData raw)
        {
            if (raw.Prizes == null) return;
            if (raw.ClassId != null && OldChoice.TryGetValue(raw.ClassId, out var c) && raw.Prizes.Contains("block:" + c.kind)
                && Db.Data.Blocks.Classes.TryGetValue(raw.ClassId, out var cls))
            {
                var kinds = new List<string>(cls.Start.Kinds);
                kinds[c.slot - 1] = c.kind;
                raw.Blocks = new BlockSave { Kinds = kinds, Special = c.special };
            }
            raw.Prizes.RemoveAll(k => k != null && k.StartsWith("block:"));
        }

        /// <summary>
        /// A loaded hero's books cleaned (SaveFile.Sanitize, after his skills are): found ids of his class only, once each,
        /// none he owns another way; the build kept only when every book in it is his (else empty: the class's start).
        /// </summary>
        public static BlockSave Sanitize(BlockSave raw, Player hero)
        {
            var clean = new BlockSave();
            hero.Data.Blocks = clean;
            foreach (var id in (raw?.Found ?? new List<string>()).Where(id => id != null).Distinct())
            {
                var book = Find(hero.Data.ClassId, id);
                if (book != null && book.With == null && !Owns(hero, book)) clean.Found.Add(id);
            }
            if (raw?.Kinds != null && ValidKinds(hero, raw.Kinds)) clean.Kinds = new List<string>(raw.Kinds);
            if (raw?.Special != null && !IsKind(hero.Data.ClassId, raw.Special) && Owns(hero, raw.Special)) clean.Special = raw.Special;
            return clean;
        }
    }
}
