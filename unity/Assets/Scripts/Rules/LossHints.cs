using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>What the loss card says about the weapon in hand: its element resisted (or shrugged off, or absorbed) and what the monster is weak to.</summary>
    public class WeaponHint
    {
        /// <summary>The weapon's element.</summary>
        public string Element;
        /// <summary>"resisted" (25 to 99), "no effect" (100) or "absorbed" (over 100), as the battle counts a hit.</summary>
        public string Effect;
        /// <summary>The elements it is weak to (resist -25 or less), in the data's order.</summary>
        public List<string> Weak = new List<string>();
        public bool WeakBlunt, WeakPoison;
    }

    /// <summary>The loss card's hint about the weapon's element (pure: the result screen only draws it).</summary>
    public static class LossHints
    {
        /// <summary>The battle's lines: a hit is resisted from 25, weak from -25 (Battle.EffectOn, the sheet's "Weak" icons).</summary>
        public const double ResistedFrom = 25, WeakFrom = -25;

        /// <summary>The monster's resist to an element, its "all" resist added.</summary>
        public static double ResistOf(MonsterDef m, string element)
        {
            var resists = m?.Resists;
            double R(string e) => resists != null && e != null && resists.TryGetValue(e, out var v) ? v : 0;
            return R(element) + R("all");
        }

        /// <summary>
        /// Null unless the monster resists the weapon's element (a neutral weapon: null). Else the effect and what it is
        /// weak to: elements (`elements`, the data's order), then Blunt and Poison.
        /// </summary>
        public static WeaponHint Weapon(MonsterDef monster, string weaponElement, IEnumerable<string> elements)
        {
            if (monster == null || weaponElement == null) return null;
            var r = ResistOf(monster, weaponElement);
            if (r < ResistedFrom) return null;
            return new WeaponHint
            {
                Element = weaponElement,
                Effect = r > 100 ? "absorbed" : r >= 100 ? "no effect" : "resisted",
                Weak = (elements ?? Enumerable.Empty<string>()).Where(e => e != weaponElement && ResistOf(monster, e) <= WeakFrom).ToList(),
                WeakBlunt = (monster.WeakTo?.Blunt ?? 0) > 0,
                WeakPoison = (monster.WeakTo?.Poison ?? 0) > 0,
            };
        }

        /// <summary>The line in words: "Earth weapon: resisted. Weak to Energy".</summary>
        public static string Text(WeaponHint hint, IDictionary<string, string> labels)
        {
            if (hint == null) return null;
            string L(string e) => labels != null && labels.TryGetValue(e, out var l) ? l : e;
            var weak = hint.Weak.Select(L).ToList();
            if (hint.WeakBlunt) weak.Add("Blunt");
            if (hint.WeakPoison) weak.Add("Poison");
            return $"{L(hint.Element)} weapon: {hint.Effect}." + (weak.Count > 0 ? $" Weak to {string.Join(", ", weak)}" : "");
        }
    }
}
