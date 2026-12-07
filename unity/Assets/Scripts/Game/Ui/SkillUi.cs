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

        /// <summary>
        /// The color a skill's fight button is dyed toward (BattleScreen's skill buttons, the spellbook's slots): heals green,
        /// MP blue, flee grey, a buff its Ward's element or gold, damage its element (a weapon-element skill the weapon's),
        /// poison green-yellow, plain attacks steel.
        /// </summary>
        public static Color FightColor(SkillDef skill, Player player)
        {
            if (skill.Kind == "heal") return Design.Hex(0x5cc85c);
            if (skill.Kind == "mana") return Design.Hex(0x4d8fe0);
            if (skill.Kind == "flee") return Design.Hex(0x9a9a9a);
            if (skill.Kind == "buff" && ElementOf(skill) is string ward) return ElementColor(ward);
            if (skill.Kind == "buff") return Design.Hex(0xe0b040);
            var element = skill.Element == "weapon" ? player.WeaponElement : skill.Element;
            if (element != null) return ElementColor(element);
            if (skill.Applies?.Any(a => a.Status == "poison" && !a.Self) == true) return Design.Css("#8fe36b");
            return Design.Hex(0x9fb4c8);
        }

        /// <summary>
        /// A fight out of a fight, for the numbers that don't depend on the monster (a heal's HP, an MP skill's MP, the
        /// weapon match): the hero against the first plain monster. Building it changes nothing on the hero.
        /// </summary>
        public static Battle Probe(Player player) =>
            new Battle(player, Db.Data.Monsters.FirstOrDefault(m => m.Tower == null && (m.Shell == null)) ?? Db.Data.Monsters[0]);

        /// <summary>
        /// The small line under a skill's name on its spellbook slot, as the fight's button writes it before the monster
        /// counts ("6 MP · Light", a heal's "+82 HP", a weapon-element skill's element in hand): the heal is the rule's whole
        /// amount (Battle.HealAmount), which the fight's button shows when the hero is hurt by at least that much.
        /// </summary>
        public static string SlotSub(Player player, SkillDef skill, Battle probe = null)
        {
            string kind;
            if (skill.Element == "weapon")
            {
                var element = player.WeaponElement;
                kind = element != null ? Db.Data.ElementLabels[element] : "Neutral";
            }
            else if (skill.Kind == "heal")
            {
                probe ??= Probe(player);
                kind = $"+{JsMath.Str(probe.HealAmount(skill))} HP";
            }
            else kind = KindWord(skill);
            // The weapon match, as the fight's button adds it (" · +20%").
            probe ??= Probe(player);
            var match = probe.Matched(skill) ? $" · +{JsMath.Round(Db.B.Books.Match * 100)}%" : "";
            return $"{JsMath.Str(skill.MpCost)} MP{(kind != null ? $" · {kind}" : "")}{match}";
        }

        /// <summary>
        /// The skill's numbers that don't wait on a monster, through the fight's own rules and the words of its hover: what a
        /// heal or MP skill gives (Battle.HealAmount, ManaAmount, before the cap at max), a status's odds on the enemy with
        /// the hero's perks (as the fight's hover adds them; Freeze's odds depend on the monster and stay the skill's own),
        /// crit, lifesteal, and the weapon match. The damage itself depends on the monster and is the fight's to show.
        /// </summary>
        public static List<string> CardNumbers(Player player, SkillDef skill, Battle probe = null)
        {
            probe ??= Probe(player);
            var lines = new List<string>();
            if (skill.Kind == "heal") lines.Add($"heals {JsMath.Str(probe.HealAmount(skill))} HP");
            if (skill.Kind == "mana") lines.Add($"restores {JsMath.Str(probe.ManaAmount(skill))} MP");
            if (skill.Kind == "damage")
            {
                if ((skill.Hits ?? 1) > 1) lines.Add($"{skill.Hits} hits");
                if ((skill.CritBonus ?? 0) > 0) lines.Add($"+{JsMath.Round(skill.CritBonus.Value * 100)}% crit");
                if ((skill.Lifesteal ?? 0) > 0) lines.Add($"heals you {JsMath.Round(skill.Lifesteal.Value * (1 + player.HealBonus) * 100)}% of it");
                if (probe.Matched(skill)) lines.Add($"+{JsMath.Round(Db.B.Books.Match * 100)}% with your weapon");
            }
            foreach (var a in skill.Applies ?? new List<Apply>())
            {
                var def = Db.Status(a.Status);
                var chance = def.Freeze || a.Self ? a.Chance ?? 1 : Math.Min(1, (a.Chance ?? 1) + player.ApplyBonus(def.Id));
                lines.Add($"{def.Name}{(a.Self ? " on you" : "")}{(chance < 1 ? $" {JsMath.Round(chance * 100)}%" : "")}");
            }
            return lines;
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
