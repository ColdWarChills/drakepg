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
        public Dictionary<string, SpellRecord> Progress = new Dictionary<string, SpellRecord>();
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
    /// against an Elite or a story boss's first defeat: three books he does not own, he keeps one, the others stay in the
    /// pool; a pick he leaves the game on stays owed (a "bookpick:" key in Prizes) and comes back in the next room.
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

        /// <summary>
        /// The skill whose book gives this book of the class (its `book` in src/data/blocks.ts: a level book, a story boss's
        /// sure book, a Guild rank's, the first Heroic win's); null: none, it comes from a pick or with another book.
        /// </summary>
        public static string SkillOf(string classId, BlockMove book) => book?.Book;

        /// <summary>He owns this book of his class.</summary>
        public static bool Owns(Player hero, BlockMove book)
        {
            if (book == null) return false;
            var cls = Shelf(hero.Data.ClassId);
            if (book.With != null) return Owns(hero, Find(hero.Data.ClassId, book.With));
            if (cls.Start.Kinds.Contains(book.Id) || cls.Start.Special == book.Id) return true;
            var skill = SkillOf(hero.Data.ClassId, book);
            if (skill != null && hero.KnowsSkill(skill)) return true;
            return State(hero).Found.Contains(book.Id);
        }

        public static bool Owns(Player hero, string id) => Owns(hero, Find(hero.Data.ClassId, id));

        /// <summary>The books a pick of three can offer him: his class's that he does not own; one that comes with a kind (Icestorm) never alone.</summary>
        public static List<BlockMove> Pool(Player hero) =>
            All(hero.Data.ClassId).Where(b => b.With == null && !Owns(hero, b)).ToList();

        /// <summary>
        /// The books a sure source is about to give him in this chapter, held back from a pick (docs/BOOKS_SPEC.md 5): the
        /// sure books of this chapter's story bosses not beaten yet, the level books up to this chapter's last boss's level,
        /// and the next Guild rank's book when that rank opens by then. This chapter: the story quests after the last one
        /// that ended a chapter and was beaten, through the next one that ends a chapter. Every chapter done: none. (The
        /// first Heroic win's book is not held: Heroic rematches are a choice, not the road.)
        /// </summary>
        public static HashSet<string> HeldBack(Player hero)
        {
            var held = new HashSet<string>();
            var cls = hero.Data.ClassId;
            var chapter = new List<QuestDef>();
            foreach (var q in Db.Quests())
            {
                chapter.Add(q);
                if (q.EndsChapter == null) continue;
                if (!Quests.Beaten(hero, q.Id)) break;
                chapter.Clear();
            }
            if (chapter.Count == 0 || chapter.All(q => Quests.Beaten(hero, q.Id))) return held;
            void Add(string skillId)
            {
                var book = GivenBy(cls, skillId);
                if (book != null && !Owns(hero, book)) held.Add(book.Id);
            }
            int top = 0;
            foreach (var q in chapter)
            {
                if (q.Objective?.Kind == "kill" && q.Objective.MonsterId != null && Db.Data.Monsters.Any(m => m.Id == q.Objective.MonsterId))
                    top = Math.Max(top, Db.Monster(q.Objective.MonsterId).Level);
                if (!Quests.Beaten(hero, q.Id) && q.Rewards?.ClassBooks != null && q.Rewards.ClassBooks.TryGetValue(cls, out var sk)) Add(sk);
            }
            foreach (var s in hero.ClassDef.Skills.Where(s => s.Level > 1 && s.Level <= top && !hero.KnowsSkill(s.SkillId))) Add(s.SkillId);
            var next = hero.Data.Guild.Rank + 1;
            if (next <= Guild.MaxRank && Db.B.Guild.Ranks[next].MinLevel <= top
                && Db.Data.Promotions.TryGetValue(Guild.RankId(next), out var promo) && promo?.ClassBooks != null
                && promo.ClassBooks.TryGetValue(cls, out var rankSkill)) Add(rankSkill);
            return held;
        }

        /// <summary>What a pick can show him now: the pool without the books a sure source is about to give (HeldBack).</summary>
        public static List<BlockMove> Offered(Player hero)
        {
            var held = HeldBack(hero);
            return Pool(hero).Where(b => !held.Contains(b.Id)).ToList();
        }

        /// <summary>A pick of three: up to `count` books he can be offered (Offered), at random; empty when none is left.</summary>
        public static List<BlockMove> Roll(Player hero, IRng rng, int count = 3)
        {
            var pool = Offered(hero);
            var picked = new List<BlockMove>();
            // Always teach at least one regular spell if any are available. The rest may be Specials.
            var spells = pool.Where(b => b.Pattern == null).ToList();
            while (picked.Count < count && pool.Count > 0)
            {
                var choices = picked.Count == 0 && spells.Count > 0 ? spells : pool;
                int i = Math.Min(choices.Count - 1, (int)(rng.Next() * choices.Count));
                var chosen = choices[i];
                picked.Add(chosen);
                pool.Remove(chosen);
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

        /// <summary>
        /// A pick of three is due after a won map fight against this monster: every Elite, and a story boss on its first
        /// defeat only (`firstDefeat`: this kill finished its quest, FirstKill). A rematch, a Heroic rematch and a road's
        /// gate guard give none.
        /// </summary>
        public static bool PickDue(MonsterDef monster, string roomId, bool firstDefeat) =>
            monster.Elite != null || (firstDefeat && !monster.IsHeroic && BlockMain.Kind(monster, roomId) == "boss");

        /// <summary>
        /// The gold a pick gives when he owns every book it could offer: the monster's own gold once more (the middle of
        /// its range, an Elite's already x3), times Blocks.PickGold (src/data/blocks.ts), times the cheat rates. A chapter 1
        /// Elite gives about 15, the Thornheart about 70, a chapter 3 Elite about 100: worth one more kill, never a farm.
        /// </summary>
        public static double PickGold(MonsterDef monster)
        {
            var g = monster?.Gold;
            double mid = g != null && g.Length >= 2 ? (g[0] + g[1]) / 2 : 0;
            return Math.Max(1, JsMath.Round(mid * Db.Data.Blocks.PickGold * Cheats.Rates));
        }

        /// <summary>The pool is empty: the pick gives this much gold instead (added here). The caller saves.</summary>
        public static double GiveGold(Player hero, double gold)
        {
            hero.Data.Gold += gold;
            return gold;
        }

        // --- An owed pick: earned and not kept yet (he left the game on it). A key in Prizes, no save field. ---

        const string OwedKey = "bookpick:";

        /// <summary>
        /// A pick he has earned: a key "bookpick:&lt;n&gt;:&lt;gold&gt;" in Prizes (n keeps keys apart, since Prizes holds each
        /// once; gold is what it gives if no book is left by then). Made before the pick shows, taken away when he keeps a
        /// book (Paid). Returns the key. The caller saves.
        /// </summary>
        public static string Owe(Player hero, double gold)
        {
            var used = hero.Data.Prizes.Where(k => k != null && k.StartsWith(OwedKey))
                .Select(k => int.TryParse(k.Substring(OwedKey.Length).Split(':')[0], out var n) ? n : 0).DefaultIfEmpty(0).Max();
            var key = $"{OwedKey}{used + 1}:{JsMath.Round(gold).ToString(System.Globalization.CultureInfo.InvariantCulture)}";
            hero.Data.Prizes.Add(key);
            return key;
        }

        /// <summary>The oldest pick still owed (its key), or null.</summary>
        public static string Owed(Player hero) => hero.Data.Prizes.FirstOrDefault(k => k != null && k.StartsWith(OwedKey));

        /// <summary>The gold an owed pick gives when no book is left.</summary>
        public static double OwedGold(string key)
        {
            var parts = key?.Split(':');
            return parts != null && parts.Length >= 3 && double.TryParse(parts[2], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var g) ? g : 0;
        }

        /// <summary>The pick is settled (a book kept, or its gold given): the key goes. The caller saves.</summary>
        public static void Paid(Player hero, string key) => hero.Data.Prizes.Remove(key);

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

        /// <summary>Only books that replace this slot. Equipped spells move by swapping, never by duplication.</summary>
        public static List<BlockMove> Replacements(Player hero, int slot)
        {
            if (slot < 1 || slot > 4) return new List<BlockMove>();
            var ids = Kinds(hero);
            var special = Special(hero);
            var shelf = Shelf(hero.Data.ClassId);
            return (slot == 4 ? shelf.Specials : shelf.Kinds).Where(b =>
                b.Id != special && !ids.Contains(b.Id) && Owns(hero, b)).ToList();
        }

        /// <summary>Settle an earned choice once. Slot zero learns the book without changing the loadout.</summary>
        public static bool Learn(Player hero, string key, string id, int slot)
        {
            if (key == null || !key.StartsWith(OwedKey) || !hero.Data.Prizes.Contains(key) || slot < 0 || slot > 4) return false;
            if (slot != 0 && (slot <= 3) != IsKind(hero.Data.ClassId, id)) return false;
            if (!Take(hero, id)) return false;
            if (slot != 0 && !(slot == 4 ? SetSpecial(hero,id) : Place(hero,id,slot)))
            {
                State(hero).Found.Remove(id);
                return false;
            }
            Paid(hero,key);
            return true;
        }

        /// <summary>Carries an owned Special. False: not a Special he owns. The caller saves.</summary>
        public static bool SetSpecial(Player hero, string specialId)
        {
            if (specialId == null || IsKind(hero.Data.ClassId, specialId) || !Owns(hero, specialId)) return false;
            State(hero).Special = specialId;
            return true;
        }

        /// <summary>The book (kind or Special) of this class that knowing `skillId` gives (for the words when its book is read), or null.</summary>
        public static BlockMove GivenBy(string classId, string skillId) =>
            skillId == null || !Db.Data.Blocks.Classes.ContainsKey(classId ?? "") ? null : All(classId).FirstOrDefault(b => b.With == null && SkillOf(classId, b) == skillId);

        /// <summary>
        /// A level book's block book for a block hero (BOOKS_SPEC 6): the book this level skill gives, while it is worth a
        /// card (he does not own the book another way, a pick). Null: the level book brings no card and holds nothing up.
        /// </summary>
        public static BlockMove LevelBlock(Player hero, string skillId)
        {
            var book = GivenBy(hero.Data.ClassId, skillId);
            return book != null && (hero.KnowsSkill(skillId) || !Owns(hero, book)) ? book : null;
        }

        /// <summary>
        /// What a book plays well with, by name (BOOKS_SPEC "Plays well with"): his class's books that hit harder on what it
        /// sets, and those that set what it hits harder on. Kinds first, three at most; empty for a book with neither.
        /// </summary>
        public static List<string> PlaysWellWith(string classId, BlockMove book)
        {
            string Sets(BlockMove b) => b.Self ? null : b.Status;
            string Extra(BlockMove b) => b.Extra != null && !b.Extra.Self ? b.Extra.Status : null;
            bool PaysOn(BlockMove b, string status) => status != null && (b.Payoff?.Status == status || (b.Also?.Contains(status) ?? false));
            bool SetsIt(BlockMove b, string status) => status != null && (Sets(b) == status || Extra(b) == status);
            bool Fits(BlockMove other) => other.Id != book.Id
                && (PaysOn(other, Sets(book)) || PaysOn(other, Extra(book)) || SetsIt(other, book.Payoff?.Status)
                    || (book.Also ?? new string[0]).Any(s => SetsIt(other, s)));
            return All(classId).Where(Fits).Select(b => b.Name).Distinct().Take(3).ToList();
        }

        /// <summary>Where a book he does not own comes from, in one line.</summary>
        public static string Source(Player hero, BlockMove book)
        {
            if (book.With != null) return $"Comes with {Find(hero.Data.ClassId, book.With)?.Name ?? book.With}.";
            var skillId = SkillOf(hero.Data.ClassId, book);
            if (skillId != null && Db.HasSkill(skillId))
            {
                var skill = Db.Skill(skillId);
                var byLevel = hero.ClassDef.Skills.FirstOrDefault(s => s.SkillId == skill.Id && s.Level > 1);
                // Don't advertise a random pick for a book reserved for this chapter.
                string where = HeldBack(hero).Contains(book.Id) ? "." : ", or a pick.";
                if (byLevel != null) return Books.LevelSources(hero, skill, byLevel.Level, blocks: true)[0] + where;
                if (hero.CountItem(Books.BookId(skill.Id)) > 0) return "Read the book in your bag.";
                var sources = Books.BookSources(skill.Id);
                return sources.Count > 0 ? sources[0] + where : "A pick of three.";
            }
            return "A pick of three: Elites and bosses.";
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
            SpellProgress.Restore(hero, raw?.Progress);
            return clean;
        }
    }
}
