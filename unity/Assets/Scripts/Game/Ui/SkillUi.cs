using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// How skills are drawn in menus (spellbook, Character panel, battle buttons). Skills without their own drawing
    /// (element families, Wards, generic books) borrow a related one, tinted with their element's color.
    /// </summary>
    public static class SkillUi
    {
        /// <summary>The element a skill sits under in the spellbook: its own, a Ward's, else null (weapon or neutral).</summary>
        public static string ElementOf(SkillDef s)
        {
            if (s.Element != null && s.Element != "weapon") return s.Element;
            foreach (var e in Db.Data.Elements) if (s.Id == e + "_ward") return e;
            return null;
        }

        /// <summary>The skill's drawing: its own (scripts/ui_icons.py), else its family's or a related one, else one by kind.</summary>
        public static string Icon(SkillDef s)
        {
            if (Felt.HasIcon("skill_" + s.Id)) return "skill_" + s.Id;
            var borrowed = s.Family switch
            {
                "strike" => "skill_heavy_strike",
                "knives" => "skill_fan_of_knives",
                "bolt" => "skill_ember_bolt",
                _ => s.Id.EndsWith("_ward") ? "shield"
                    : s.Id switch { "field_dressing" => "skill_bandage", "play_dead" => "skill_smoke_bomb", "meditate" => "spark", _ => null },
            };
            if (borrowed != null && Felt.HasIcon(borrowed)) return borrowed;
            return s.Kind == "heal" ? "cross" : s.Kind == "buff" ? "rise" : s.DamageType == "magic" ? "spark" : s.DamageType == "pierce" ? "arrow" : "sword";
        }

        /// <summary>Tint for a borrowed drawing (an element's color), or null when the skill has its own.</summary>
        public static Color? IconTint(SkillDef s)
        {
            if (Felt.HasIcon("skill_" + s.Id)) return null;
            var e = ElementOf(s);
            return e != null ? ElementColor(e) : (Color?)null;
        }

        public static Color ElementColor(string element) =>
            Design.Hex(Db.Data.ElementColors.TryGetValue(element, out var c) ? c[1] : Db.Data.NeutralColors[1]);

        /// <summary>A status chip's drawing: its own, else a related one (Freeze and Thawed: Chill, Wards: the shield).</summary>
        public static string StatusIcon(StatusDef d)
        {
            if (Felt.HasIcon("status_" + d.Id)) return "status_" + d.Id;
            if (d.Freeze || d.Id == "thawed") return "status_chill";
            if (d.Id.EndsWith("_ward")) return "shield";
            return null;
        }

        /// <summary>A status payoff's size: "x2" for double damage, else "+N%".</summary>
        public static string PayoffSize(Payoff p) => BonusSize(p.Bonus);

        /// <summary>A damage bonus's size (0.65 = +65%): "x2" when it is exactly double, else "+N%".</summary>
        public static string BonusSize(double bonus) => bonus == 1 ? "x2" : $"+{JsMath.Round(bonus * 100)}%";

        /// <summary>The skill's payoff as one short line ("Double damage on a target with Poison."), or null without one.</summary>
        public static string PayoffLine(SkillDef s)
        {
            if (s.Payoff == null) return null;
            var status = Db.Status(s.Payoff.Status).Name;
            return s.Payoff.Bonus == 1 ? $"Double damage on a target with {status}." : $"{PayoffSize(s.Payoff)} damage on a target with {status}.";
        }

        /// <summary>
        /// What the hero's bonuses (his picked perks and the named pieces he wears) change on this skill, as short notes built from
        /// the same numbers the battle uses (Battle.PushApply, HealAmount, UseSkill): a status it puts on the enemy lasts longer,
        /// lands more often (not Freeze, not on yourself) or ticks harder; a heal, lifesteal or Regen heals more; a COMBO gives MP
        /// back. Empty when nothing touches it.
        /// </summary>
        public static List<string> PerkNotes(Player player, SkillDef skill, bool inFight = false)
        {
            var notes = ApplyNotes(player, skill.Applies, inFight);
            var heals = skill.Kind == "heal" || (skill.Lifesteal ?? 0) != 0 || (skill.Applies?.Any(a => a.Self && a.Status == "regen") ?? false);
            if (heals && player.HealBonus > 0) notes.Add($"heals +{JsMath.Round(player.HealBonus * 100)}%");
            if (skill.Payoff != null && player.ComboMp > 0) notes.Add($"COMBO gives back {JsMath.Str(player.ComboMp)} MP");
            return notes;
        }

        /// <summary>
        /// What the same bonuses change on a weapon's special (Battle.Attack puts its statuses on through the same PushApply):
        /// the status it puts on the enemy lasts longer, lands more often or ticks harder. Its own chance to fire is not touched.
        /// </summary>
        public static List<string> ProcNotes(Player player, ProcDef proc) => proc == null ? new List<string>() : ApplyNotes(player, proc.Applies, false);

        static List<string> ApplyNotes(Player player, List<Apply> applies, bool inFight)
        {
            var notes = new List<string>();
            foreach (var a in applies ?? new List<Apply>())
            {
                if (a.Self) continue;
                var def = Db.Status(a.Status);
                var turns = (int)player.TurnsBonus(a.Status);
                if (turns > 0) notes.Add($"{def.Name} lasts {a.Turns + turns} turn{(a.Turns + turns == 1 ? "" : "s")}");
                var chance = a.Chance ?? 1;
                var odds = player.ApplyBonus(a.Status);
                // In a fight the hover already names the raised chance ("+ Chill 75%"), so it is not said twice.
                if (!inFight && chance < 1 && odds > 0 && !def.Freeze) notes.Add($"{def.Name} chance {JsMath.Round(Math.Min(1, chance + odds) * 100)}%");
                if (def.Dot != null && player.DotBonus > 0) notes.Add($"{def.Name} ticks +{JsMath.Round(player.DotBonus * 100)}%");
            }
            return notes;
        }

        /// <summary>" · Bonus: a, b" for a skill's text, or "" when nothing touches it.</summary>
        public static string PerkSuffix(Player player, SkillDef skill, bool inFight = false)
        {
            var notes = PerkNotes(player, skill, inFight);
            return notes.Count > 0 ? " · Bonus: " + string.Join(", ", notes) : "";
        }

        /// <summary>One short word for what a skill is: its element, Blunt, Poison, Heal, Buff, MP or Flee.</summary>
        public static string KindWord(SkillDef s)
        {
            var element = s.Element != null && s.Element != "weapon" ? Db.Data.ElementLabels[s.Element] : null;
            var poisons = s.Applies?.Exists(a => a.Status == "poison" && !a.Self) == true;
            return element ?? (s.Blunt ? "Blunt" : poisons ? "Poison" : s.Kind switch
            {
                "heal" => "Heal",
                "buff" => "Buff",
                "mana" => "Recover MP",
                "flee" => "Flee",
                _ => null,
            });
        }
    }
}
