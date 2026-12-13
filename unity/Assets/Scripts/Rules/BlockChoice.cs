using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>
    /// One choice per hero: one slot of his class's starting block build holds its starting kind or one other, the other
    /// one earned by reading its skill's book (BlockMove.Book: Frost Lance, Shield Bash, Fan of Knives). Owning is read
    /// from the skills he knows, never stored. Which of the two he fights with is a key in PlayerData.Prizes
    /// ("block:frost": the other kind is in the slot), so it is saved with the hero and needs no save field; a key
    /// without its skill counts for nothing. Not in the class data, not in PlayerData.Loadout.
    /// </summary>
    public static class BlockChoice
    {
        /// <summary>A class's choice: the slot (1 to 3), the kind it starts with, the other one, and the trade in one line.</summary>
        public sealed class Option
        {
            public int Slot;
            public string Default, Alt, Trade;
            /// <summary>The Special that comes with the other kind, when the class's own is named for the one it replaces (Firestorm without Fire); null: the Special stays.</summary>
            public string AltSpecial;
        }

        static readonly Dictionary<string, Option> options = new Dictionary<string, Option>
        {
            ["mage"] = new Option { Slot = 1, Default = "fire", Alt = "frost", AltSpecial = "icestorm",
                Trade = "Fire burns for damage. Frost is ice and slows the foe's casts." },
            ["warrior"] = new Option { Slot = 3, Default = "shout", Alt = "bash",
                Trade = "Shout: you hit harder, and a run of 3 heals. Bash pushes the foe's cast back." },
            ["rogue"] = new Option { Slot = 3, Default = "trick", Alt = "knives",
                Trade = "Trick can make you Evasive. Knives hit several times and bring blocks sooner." },
        };

        /// <summary>The class's choice, or null when it has none.</summary>
        public static Option For(string classId) => classId != null && options.TryGetValue(classId, out var o) ? o : null;

        /// <summary>The save's key for "the other kind is in the slot" (in PlayerData.Prizes).</summary>
        public static string Key(string kindId) => "block:" + kindId;

        /// <summary>The other kind of this hero's class (its data), or null.</summary>
        public static BlockMove AltKind(Player hero)
        {
            var o = For(hero.Data.ClassId);
            return o == null ? null : Db.Data.Blocks.Classes[hero.Data.ClassId].Kind(o.Alt);
        }

        /// <summary>The skill whose book gives the other kind, or null (the class has no choice, or the kind needs no book).</summary>
        public static SkillDef Book(Player hero) => AltKind(hero)?.Book is string id ? Db.Skill(id) : null;

        /// <summary>The hero owns the other kind: he knows its book's skill (a kind with no book is owned from the start).</summary>
        public static bool Unlocked(Player hero)
        {
            var kind = AltKind(hero);
            return kind != null && (kind.Book == null || hero.KnowsSkill(kind.Book));
        }

        /// <summary>The kind of this class that knowing `skillId` gives (for the words when its book is read), or null.</summary>
        public static BlockMove GivenBy(string classId, string skillId)
        {
            var o = For(classId);
            if (o == null || skillId == null) return null;
            var kind = Db.Data.Blocks.Classes[classId].Kind(o.Alt);
            return kind.Book == skillId ? kind : null;
        }

        /// <summary>This hero fights with the other kind: he owns it and has switched to it.</summary>
        public static bool Alt(Player hero) => Unlocked(hero) && hero.Data.Prizes.Contains(Key(For(hero.Data.ClassId).Alt));

        /// <summary>Switch to the other kind (only once it is owned) or back. False: nothing changed. The caller saves.</summary>
        public static bool Set(Player hero, bool alt)
        {
            var o = For(hero.Data.ClassId);
            if (o == null || (alt && !Unlocked(hero))) return false;
            var key = Key(o.Alt);
            hero.Data.Prizes.RemoveAll(k => k == key);
            if (alt) hero.Data.Prizes.Add(key);
            return true;
        }

        /// <summary>Switch to the other kind, or back. Returns what is now in the slot.</summary>
        public static string Toggle(Player hero)
        {
            Set(hero, !Alt(hero));
            return Current(hero);
        }

        /// <summary>The kind id in the choice's slot now (null: the class has no choice).</summary>
        public static string Current(Player hero)
        {
            var o = For(hero.Data.ClassId);
            return o == null ? null : Alt(hero) ? o.Alt : o.Default;
        }

        /// <summary>The hero's build by ids: his class's starting one (a copy), with the choice's slot (and the Special that comes with it) as he set it.</summary>
        public static BlockLoadout Loadout(Player hero)
        {
            var ids = Db.Data.Blocks.Classes[hero.Data.ClassId].Start.Clone();
            var o = For(hero.Data.ClassId);
            if (o != null && Alt(hero))
            {
                ids.Kinds[o.Slot - 1] = o.Alt;
                if (o.AltSpecial != null) ids.Special = o.AltSpecial;
            }
            return ids;
        }
    }
}
