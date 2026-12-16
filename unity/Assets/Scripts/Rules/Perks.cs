using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>What a perk touches among the things the hero carries (Perks.WorksWith).</summary>
    public class PerkWorksWith
    {
        /// <summary>The perk needs nothing in particular (crit, opener, max HP).</summary>
        public bool Always;
        /// <summary>Carried skills it works with.</summary>
        public List<string> Skills = new List<string>();
        public List<BlockMove> Blocks = new List<BlockMove>();
        /// <summary>Worn items it works with (the weapon, a status ring).</summary>
        public List<string> Items = new List<string>();
    }

    /// <summary>
    /// Level-up perks, a port of src/game/Perks.ts: at each of the class's pair levels the hero picks one of two perks
    /// (ClassDef.Perks), and may swap to the pair's other one later. A perk carries one boon (BoonDef), which Player reads.
    /// </summary>
    public static class Perks
    {
        /// <summary>The class's perk pairs.</summary>
        public static List<PerkPair> Pairs(Player player) => player.ClassDef.Perks;

        /// <summary>Which option of the pair the hero has, if any.</summary>
        public static string Picked(Player player, PerkPair pair) => pair.Options.FirstOrDefault(id => player.Data.Perks.Contains(id));

        /// <summary>The lowest-level pair that is reached (its level is at most the hero's) and has nothing picked yet.</summary>
        public static PerkPair Pending(Player player) =>
            Pairs(player).OrderBy(p => p.Level).FirstOrDefault(p => p.Level <= player.Level && Picked(player, p) == null);

        /// <summary>How many reached pairs are still waiting for a pick.</summary>
        public static int PendingCount(Player player) => Pairs(player).Count(p => p.Level <= player.Level && Picked(player, p) == null);

        /// <summary>Pick `perkId`: only an option of the pending pair. False if it is not.</summary>
        public static bool Pick(Player player, string perkId)
        {
            var pair = Pending(player);
            if (pair == null || !pair.Options.Contains(perkId)) return false;
            player.Data.Perks.Add(perkId);
            // Hero HP follows the new max HP down (Bulwark can go away), never up: picking heals nothing.
            player.ClampVitals();
            return true;
        }

        /// <summary>Swap a picked perk for its pair's other option (in place). Returns the new perk's id, null if `perkId` is not picked.</summary>
        public static string Swap(Player player, string perkId)
        {
            var at = player.Data.Perks.IndexOf(perkId);
            var pair = Pairs(player).FirstOrDefault(p => p.Options.Contains(perkId));
            if (at < 0 || pair == null) return null;
            var other = pair.Options[0] == perkId ? pair.Options[1] : pair.Options[0];
            player.Data.Perks[at] = other;
            player.ClampVitals();
            return other;
        }

        /// <summary>Does this skill put (or, for `chancy`, may put) a status that `match` accepts on the enemy?</summary>
        static bool AppliesTo(List<Apply> applies, Func<string, bool> match, bool chancy) =>
            applies != null && applies.Any(a => !a.Self && match(a.Status) && (!chancy || (a.Chance ?? 1) < 1));

        public static List<BlockMove> EquippedBlocks(Player player)
        {
            var kit = BlockMain.Build(player);
            return kit.Kinds.Append(kit.Special).ToList();
        }

        public static bool Helps(BlockMove move, BoonDef boon)
        {
            bool Match(string status, bool chancy) => status != null && (boon.Kind switch
            {
                "heal" => status == "regen",
                "dot" => Db.Status(status).Dot != null,
                "applyChance" => chancy && (boon.Status == "any" || status == boon.Status),
                "statusTurns" or "payoff" => boon.Status == "any" || status == boon.Status,
                _ => false
            });
            if (boon.Kind == "heal" && move.Heal?.Any(h => h > 0) == true) return true;
            if (Match(move.Status, move.Odds?.Any(o => o > 0 && o < 1) == true)) return true;
            return move.Extra != null && Match(move.Extra.Status, (move.Extra.Chance ?? 1) < 1);
        }

        public static PerkWorksWith WorksWith(Player player, PerkDef perk, bool blocks = false)
        {
            var boon = perk.Boon;
            var output = new PerkWorksWith();
            if (boon.Kind == "crit" || boon.Kind == "opener" || boon.Kind == "hpPct") return new PerkWorksWith { Always = true };
            var carried = player.CarriedSkills;
            var weapon = player.Weapon;
            void SkillIf(Func<SkillDef, bool> test) => output.Skills = carried.Where(test).Select(s => s.Id).ToList();
            void WeaponIf(Func<List<Apply>, bool> test)
            {
                if (weapon != null && test(weapon.Proc?.Applies)) output.Items.Add(weapon.Id);
            }
            switch (boon.Kind)
            {
                case "payoff":
                case "statusTurns":
                case "applyChance":
                {
                    var chancy = boon.Kind == "applyChance";
                    Func<string, bool> is_ = status => boon.Status == "any" || status == boon.Status;
                    SkillIf(s => AppliesTo(s.Applies, is_, chancy));
                    WeaponIf(applies => AppliesTo(applies, is_, chancy));
                    // Status rings add to a payoff (they add up with it).
                    if (boon.Kind == "payoff")
                        foreach (var (def, _) in player.WornPieces)
                            if (def.IsAccessory && def.Payoff != null && def.Payoff.Status == boon.Status) output.Items.Add(def.Id);
                    break;
                }
                case "dot":
                {
                    Func<string, bool> dot = status => Db.Status(status).Dot != null;
                    SkillIf(s => AppliesTo(s.Applies, dot, false));
                    WeaponIf(applies => AppliesTo(applies, dot, false));
                    break;
                }
                case "comboMp":
                    SkillIf(s => s.Payoff != null);
                    break;
                case "heal":
                    SkillIf(s => s.Kind == "heal" || (s.Lifesteal.HasValue && s.Lifesteal.Value != 0) || (s.Applies != null && s.Applies.Any(a => a.Self && a.Status == "regen")));
                    break;
            }
            if (blocks)
            {
                output.Skills.Clear();
                output.Blocks = EquippedBlocks(player).Where(m => Helps(m, boon)).ToList();
            }
            return output;
        }

        static string Plural(double n, string word) => $"{JsMath.Str(n)} {word}{(n == 1 ? "" : "s")}";

        static string Names(List<string> list) =>
            list.Count < 2 ? string.Join("", list) : $"{string.Join(", ", list.Take(list.Count - 1))} and {list[list.Count - 1]}";

        static string Pct(double x) => JsMath.Str(JsMath.Round(x * 100));

        /// <summary>The one line of text a perk shows, built from its boon's numbers (perkLine in Perks.ts).</summary>
        public static string Line(PerkDef perk) => BoonLine(perk.Boon);

        /// <summary>
        /// The line of text for one boon (boonLine in Perks.ts). Worn pieces pass the boon already scaled (ScaleBoon). Status
        /// "any" reads as "your statuses" (every status the hero puts on an enemy).
        /// </summary>
        public static string BoonLine(BoonDef b)
        {
            switch (b.Kind)
            {
                case "payoff": return $"+{Pct(b.Bonus)}% damage on a target with {Db.Status(b.Status).Name}.";
                case "applyChance": return b.Status == "any" ? $"+{Pct(b.Add)}% chance to apply your statuses." : $"+{Pct(b.Add)}% chance to apply {Db.Status(b.Status).Name}.";
                case "statusTurns": return b.Status == "any" ? $"Statuses you put on an enemy last {Plural(b.Add, "turn")} longer." : $"Your {Db.Status(b.Status).Name} lasts {Plural(b.Add, "turn")} longer.";
                case "dot": return $"Your {Names(DotStatuses())} deal {Pct(b.Bonus)}% more.";
                case "crit": return $"+{Pct(b.Add)}% crit chance.";
                case "comboMp": return $"A COMBO hit gives back {JsMath.Str(b.Mp)} MP.";
                case "opener": return $"Your first hit of a fight deals +{Pct(b.Bonus)}%.";
                case "heal": return $"Your skills and Regen heal {Pct(b.Bonus)}% more.";
                case "hpPct": return $"+{Pct(b.Pct)}% max HP.";
                default: return b.Kind;
            }
        }

        /// <summary>
        /// A boon at this worn piece's Power roll and Sigil (Items.AccessoryValue, whole percents): the percent kinds grow,
        /// the whole-number ones (turns, MP) stay as written (scaleBoon in Perks.ts). Player.Boons and the item card
        /// (GearBoonLines) both read it.
        /// </summary>
        public static BoonDef ScaleBoon(BoonDef boon, GearTraits gear)
        {
            double Grow(double x) => Items.AccessoryValue(x * 100, gear) / 100;
            switch (boon.Kind)
            {
                case "payoff":
                case "dot":
                case "opener":
                case "heal":
                    return new BoonDef { Kind = boon.Kind, Status = boon.Status, Bonus = Grow(boon.Bonus) };
                case "applyChance":
                case "crit":
                    return new BoonDef { Kind = boon.Kind, Status = boon.Status, Add = Grow(boon.Add) };
                case "hpPct":
                    return new BoonDef { Kind = boon.Kind, Pct = Grow(boon.Pct) };
                default:
                    return boon;
            }
        }

        /// <summary>The boon lines of a ring or necklace for its card: at this instance's roll (gear), or as written for a piece nobody holds (gear null). Empty for anything else.</summary>
        public static List<string> GearBoonLines(ItemDef def, GearTraits gear = null)
        {
            var lines = new List<string>();
            if (!def.IsAccessory || def.Boons == null) return lines;
            foreach (var b in def.Boons) lines.Add(BoonLine(gear != null ? ScaleBoon(b, gear) : b));
            return lines;
        }

        /// <summary>
        /// The names of the damage-over-time statuses the hero can put on an enemy, in data order: a skill (any class,
        /// books and generated families included) or a weapon's special applies it, not only to himself.
        /// </summary>
        public static List<string> DotStatuses()
        {
            var puts = new HashSet<string>();
            void Add(List<Apply> applies)
            {
                foreach (var a in applies ?? new List<Apply>()) if (!a.Self) puts.Add(a.Status);
            }
            foreach (var s in Db.Data.Skills) Add(s.Applies);
            foreach (var i in Db.Data.Items) if (i.Type == "weapon") Add(i.Proc?.Applies);
            return Db.Statuses().Where(s => s.Dot != null && puts.Contains(s.Id)).Select(s => s.Name).ToList();
        }
    }
}
