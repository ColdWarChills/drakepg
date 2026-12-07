using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>Character sheet, a port of openCharacterPanel in src/ui/panels.ts: stats, stat points and skills.</summary>
    public static class CharacterPanel
    {
        /// <summary>
        /// Stats, stat points and the skill loadout. Gear lives in the inventory: the Inventory button closes this and
        /// calls `openInventory`; the skills still to find are in the spellbook (`openSpellbook`). `onChange` refreshes the
        /// room (HUD, save).
        /// </summary>
        public static UiModal OpenCharacterPanel(Player player, Action onChange, Action openInventory, Action openSpellbook = null)
        {
            var modal = new UiModal(1100, 600, "Character", () => { }, log: "character");
            var anims = new List<Anim.Handle>();
            PanelKit.StopOnClose(modal, anims);
            // What a skill click said; it stays on the info line (through the re-render) until the pointer leaves.
            string pinned = null;

            // Reset points: every placed point back for gold. The first click asks (its label names the price), the second
            // pays; a re-render (a new button) or closing the panel forgets the first click.
            void ResetButton(VisualElement c, Label info)
            {
                var price = player.StatResetPrice;
                var short_ = price - player.Gold;
                var asked = false;
                var label = $"Reset  {PanelKit.Num(price)} gold";
                UiButton button = null;
                string Hover() => short_ > 0 ? $"Need {PanelKit.Num(short_)} more gold" : asked ? "Click again to pay" : "Take back every placed point";
                button = new UiButton(c, 290, 188, label, () =>
                {
                    if (short_ > 0) return;
                    if (!asked)
                    {
                        asked = true;
                        button.SetText($"Pay {PanelKit.Num(price)} gold?");
                        info.text = Hover();
                        return;
                    }
                    if (!player.ResetStatPoints()) return;
                    Sfx.Menu("coin");
                    onChange?.Invoke();
                    Render();
                }, 130, 26, 15);
                if (short_ > 0) button.SetEnabled(false);
                button.RegisterCallback<PointerEnterEvent>(_ => info.text = Hover());
                button.RegisterCallback<PointerLeaveEvent>(_ =>
                {
                    if (button.panel != null) info.text = pinned ?? "";
                });
            }

            void Render()
            {
                PanelKit.StopAll(anims);
                modal.Content.Clear();
                var c = modal.Content;
                var s = player.Stats;

                // --- Stats column ---
                var range = player.AttackRange;
                var info = Ui.Text(c, 40, 545, pinned ?? "", 18, Palette.TextDim, wrap: 1020);
                Ui.Text(c, 40, 64, player.Name, 26, bold: true);
                Ui.Text(c, 40, 98, $"Level {player.Level} {player.ClassDef.Name}   ·   {PanelKit.Num(player.Xp)} / {PanelKit.Num(player.XpNeeded)} XP", 18, Palette.TextDim);
                Ui.Text(c, 40, 130, $"HP  {PanelKit.Num(player.Hp)} / {PanelKit.Num(player.MaxHp)}      MP  {PanelKit.Num(player.Mp)} / {PanelKit.Num(player.MaxMp)}", 20);
                if (player.ClassDef.MpOnHit is double rage && rage != 0)
                    Ui.Text(c, 40, 152, $"Rage: +{PanelKit.Num(rage)} MP whenever an enemy hit lands on you", 15, Palette.TextMagic);

                var points = player.Data.StatPoints;
                if (points > 0)
                {
                    var label = Ui.Text(c, 40, 176, $"{points} stat point{(points > 1 ? "s" : "")} to spend", 19, Palette.TextGold, true);
                    anims.Add(Anim.Float(1, 0.55f, 0.6f, v => label.style.opacity = v, Ease.Linear, repeat: -1, yoyo: true));
                }
                if (player.PlacedTotal > 0) ResetButton(c, info);
                // Each stat: its name and value, what it does under them, then "+" (the class's main stat tagged Recommended).
                for (int i = 0; i < Stat.Keys.Length; i++)
                {
                    var k = Stat.Keys[i];
                    var y = 226 + i * 41f;
                    var purpose = LevelUpPage.StatPurpose(player, k);
                    var ink = purpose == null ? Palette.TextDim : Palette.Text;
                    Ui.Text(c, 40, y - 6, Player.StatLabels[k], 21, ink, true, ay: 0.5f);
                    Ui.Text(c, 100, y - 6, PanelKit.Num(s[k]), 21, ink, ay: 0.5f);
                    Ui.Text(c, 40, y + 13, purpose ?? LevelUpPage.NoUse, 15, Palette.TextDim, ay: 0.5f);
                    if (points > 0)
                    {
                        // 1-4 (the fight's first four buttons) place a point, as on the level page; drawn left of the "+".
                        UiKeys.Action(new UiButton(purpose == null ? LevelUpPage.Dimmed(c) : c, 215, y - 6, "+", () =>
                        {
                            player.SpendStatPoint(k);
                            onChange?.Invoke();
                            Render();
                        }, 36, 28, 20), "act" + (i + 1), true, true, "bag", "spellbook");
                        if (k == player.ClassDef.MainStat) LevelUpPage.RecommendedMark(c, 292, y - 6);
                    }
                }
                var element = player.WeaponElement;
                var damageType = Db.Data.DamageTypeLabels.TryGetValue(player.WeaponDamageType, out var dt) ? dt : player.WeaponDamageType;
                var damageBonus = player.DamageBonus != 0 ? $"  ·  Damage +{PanelKit.Num(JsMath.Round(player.DamageBonus * 100))}%" : "";
                var resists = PanelKit.ResistText(player.Resists, "Resists  ");
                var lines = new List<string>
                {
                    $"Attack  {PanelKit.Num(range[0])}-{PanelKit.Num(range[1])} {damageType} · {(element != null ? PanelKit.ElementLabel(element) : "Neutral")}",
                    $"Crit  {PanelKit.Fixed1(player.CritChance * 100)}%{damageBonus}",
                    PanelKit.DefenseText(player.DefenseFor("melee"), player.DefenseFor("pierce"), player.DefenseFor("magic")),
                    resists != "" ? resists : "Resists  none",
                    $"Gold  {PanelKit.Num(player.Gold)}",
                };
                // The picked perks, on one line that fits the column (what doesn't fit is "+N"); the Perks page names them all.
                var perkNames = player.Data.Perks.Select(id => Db.Perk(id).Name).ToList();
                if (perkNames.Count > 0) lines.Add(PerksLine(perkNames));
                foreach (var (set, bonus) in Sets.ActiveSetBonuses(player.Data.Equipment)) lines.Add($"{set.Name} ({bonus.Pieces}): {PanelKit.SetBonusText(bonus)}");
                // Perks and a set bonus together are 7 lines: a little smaller and tighter so the list stays above the info line (y 545).
                var compact = perkNames.Count > 0 && lines.Count > 6;
                PanelKit.Lines(c, 40, 380, lines, compact ? 16 : 17, Palette.Text, compact ? 2 : 6);

                // --- Equipped (details and changes in the inventory) ---
                Ui.Text(c, 380, 70, "Equipped", 22, Palette.TextGold, true);
                // The weapon by name; the other 7 slots as a count, plus the sets being worn.
                var weapon = player.Data.Equipment.TryGetValue(player.HandSlot, out var wg) ? wg : null;
                Ui.Text(c, 380, 108, "Weapon", 17, Palette.TextDim);
                if (weapon != null)
                {
                    var def = Items.GearDef(weapon);
                    Ui.Text(c, 470, 108, PanelKit.LootName(def, weapon), 17, PanelKit.GradeInfo(def, weapon).NameColor, true);
                }
                else Ui.Text(c, 470, 108, "(none)", 17, Palette.TextDim);
                var worn = Items.EquipSlots.Count(slot => slot != player.HandSlot && player.Data.Equipment.TryGetValue(slot, out var piece) && piece != null);
                var sets = Sets.SetCounts(player.Data.Equipment).Select(sc => $"{Db.Set(sc.id).Name} {sc.count}/{Db.Set(sc.id).Pieces.Count}");
                // The Perks button sits left of Inventory once the class's first perk level is reached: the gear line wraps short of it.
                var perksOn = Perks.Pairs(player).Count > 0 && player.Level >= Perks.Pairs(player).Min(p => p.Level);
                Ui.Text(c, 380, 138, string.Join("  ·  ", new[] { $"Gear  {worn}/{Items.EquipSlots.Length - 1} slots" }.Concat(sets)), 17, Palette.TextDim, wrap: perksOn ? 315 : 0);
                // The letters in their names work here (I and K, as in the room).
                UiKeys.Action(new UiButton(c, 960, 122, $"Inventory ({Controls.Label("bag")})", () => modal.Close(openInventory), 190, 48, 19), "bag", false);
                if (perksOn)
                {
                    // Hands over to the Perks page and comes back to the sheet when it closes. A pick owed: gold, with the slow pulse of the stat points.
                    void OpenPerks() => modal.Close(() => PerkPanel.OpenAll(player, onChange, () => OpenCharacterPanel(player, onChange, openInventory, openSpellbook)));
                    if (Perks.Pending(player) != null)
                    {
                        var pulse = new VisualElement { pickingMode = PickingMode.Ignore, name = "perk pulse" };
                        Ui.Place(pulse, 0, 0);
                        c.Add(pulse);
                        new UiButton(pulse, 778, 122, "Pick a perk", OpenPerks, 150, 48, 19, null, Palette.Gold);
                        anims.Add(Anim.Float(1, 0.55f, 0.6f, v => pulse.style.opacity = v, Ease.Linear, repeat: -1, yoyo: true));
                    }
                    else new UiButton(c, 778, 122, "Perks", OpenPerks, 150, 48, 19);
                }

                // --- Skills ---
                // Known skills (level skills, then books read); carried ones (filled diamond) go into battle. Click one to
                // carry it or put it away. The ones still to find, and where, are in the spellbook.
                var slots = Db.B.SkillSlots;
                Ui.Text(c, 380, 190, "Skills", 22, Palette.TextGold, true);
                Ui.Text(c, 460, 194, $"carried {player.Data.Loadout.Count} / {slots}  ·  click to swap", 15, Palette.TextDim);
                if (openSpellbook != null)
                    UiKeys.Action(new UiButton(c, 960, 196, $"Spellbook ({Controls.Label("spellbook")})", () => modal.Close(openSpellbook), 190, 44, 18), "spellbook", false);
                var skills = player.KnownSkills;
                var perColumn = Math.Max(8, (skills.Count + 2) / 3);
                // The paper hero (when it is on) stands in the third skill column while the skills leave it free (16 or fewer).
                if (skills.Count <= 16 && DollHero.For(player)) InventoryPanel.DollFigure(c, 960, 515, player.Look, 0.8f);
                for (int i = 0; i < skills.Count && i < perColumn * 3; i++)
                {
                    var skill = skills[i];
                    var known = true;
                    var carried = player.IsCarried(skill.Id);
                    var x = 380 + (i / perColumn) * 230;
                    var y = 236 + (i % perColumn) * 32;
                    var row = SkillRow(c, x, y, known, carried, skill.Name, SkillUi.Icon(skill), SkillUi.IconTint(skill));
                    var cd = skill.Cooldown > 0 ? $", cooldown {skill.Cooldown}" : "";
                    var payoff = SkillUi.PayoffLine(skill);
                    var describe = $"{skill.Name} ({PanelKit.Num(skill.MpCost)} MP{cd}): {skill.FullDescription}{(payoff != null ? " " + payoff : "")}{SkillUi.PerkSuffix(player, skill)}";
                    row.pickingMode = PickingMode.Position;
                    row.RegisterCallback<PointerEnterEvent>(_ =>
                    {
                        if (pinned == null) info.text = describe;
                    });
                    row.RegisterCallback<PointerLeaveEvent>(_ =>
                    {
                        // A row taken away by a re-render doesn't count as the pointer leaving.
                        if (row.panel == null) return;
                        pinned = null;
                        info.text = "";
                    });
                    if (!known) continue;
                    row.RegisterCallback<PointerUpEvent>(e =>
                    {
                        if (GameRoot.I.Screen?.InputEnabled == false) return;
                        e.StopPropagation();
                        var result = player.ToggleCarry(skill.Id);
                        onChange?.Invoke();
                        // The new info line (Render makes one) starts with this.
                        pinned = result == "full" ? $"All {slots} skill slots are full: click a carried skill (filled diamond) to put it away first." : describe;
                        Render();
                    });
                }
            }

            Render();
            return modal;
        }

        /// <summary>"Perks  A · B · C"; names that don't fit the stats column are left out and counted ("Perks  A · B +2").</summary>
        static string PerksLine(List<string> names)
        {
            // The longest three names of any class ("Biting Cold · Lingering Frost · First Blood") fit the column at 50 characters.
            const int room = 50;
            var line = "Perks  " + string.Join(" · ", names);
            if (line.Length <= room) return line;
            for (int n = names.Count - 1; n >= 1; n--)
            {
                var cut = "Perks  " + string.Join(" · ", names.Take(n)) + $" +{names.Count - n}";
                if (cut.Length <= room) return cut;
            }
            return $"Perks  {names.Count} picked";
        }

        /// <summary>
        /// One skill line: a diamond (filled = carried, hollow = learned; none when not learned yet) and the name.
        /// The TS uses the ◆/◇ glyphs, which the default font may not have, so the diamond is drawn.
        /// </summary>
        static VisualElement SkillRow(VisualElement c, float x, float y, bool known, bool carried, string text, string icon = null, Color? tint = null)
        {
            var color = carried ? Palette.TextMagic : known ? Palette.Text : Palette.TextDim;
            var row = new VisualElement();
            Ui.Place(row, x, y);
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            if (known)
            {
                var gem = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Size(gem, 9, 9);
                gem.style.flexShrink = 0;
                gem.style.marginLeft = 3;
                gem.style.marginRight = 9;
                gem.style.rotate = new Rotate(Angle.Degrees(45));
                if (carried) gem.style.backgroundColor = color;
                else Ui.Border(gem, 1.5f, color);
                row.Add(gem);
            }
            // The skill's drawing (faded until it's learned).
            if (Felt.HasIcon(icon))
            {
                var ic = Felt.Icon(null, 0, 0, 22, icon, tint != null);
                if (tint is Color t) ic.style.unityBackgroundImageTintColor = Felt.Readable(t);
                ic.style.position = Position.Relative;
                ic.style.flexShrink = 0;
                ic.style.marginLeft = known ? 0 : 21;
                ic.style.marginRight = 7;
                ic.style.opacity = known ? 1 : 0.4f;
                row.Add(ic);
            }
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.fontSize = 17;
            label.style.color = color;
            label.style.unityFontStyleAndWeight = carried ? FontStyle.Bold : FontStyle.Normal;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0;
            label.style.paddingLeft = label.style.paddingRight = label.style.paddingTop = label.style.paddingBottom = 0;
            row.Add(label);
            c.Add(row);
            return row;
        }
    }
}
