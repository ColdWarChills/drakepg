using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Drakepg.Rules
{
    /// <summary>
    /// One choice per hero for the playtest of 2026-12-13: one slot of his class's starting block build holds its starting
    /// kind or one other. Kept with the Player object while he is played (rooms and fights keep it; a new or loaded hero is
    /// a new Player and starts on the default). Not saved, not in the class data, not in PlayerData.Loadout.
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

        sealed class Pick { public bool Alt; }
        static readonly ConditionalWeakTable<Player, Pick> picks = new ConditionalWeakTable<Player, Pick>();

        /// <summary>The class's choice, or null when it has none.</summary>
        public static Option For(string classId) => classId != null && options.TryGetValue(classId, out var o) ? o : null;

        /// <summary>This hero has switched to the other kind.</summary>
        public static bool Alt(Player hero) => For(hero.Data.ClassId) != null && picks.TryGetValue(hero, out var p) && p.Alt;

        public static void Set(Player hero, bool alt)
        {
            if (For(hero.Data.ClassId) == null) return;
            picks.GetOrCreateValue(hero).Alt = alt;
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
