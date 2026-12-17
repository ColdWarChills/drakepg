using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>Character sheet: Level, Health, Power, Defense and Crit (no stat points to place since 2026-12-13), gear and skills.</summary>
    public static class CharacterPanel
    {
        /// <summary>
        /// The five numbers and the skill loadout. Gear lives in the inventory: the Inventory button closes this and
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

            void Render()
            {
                PanelKit.StopAll(anims);
                modal.Content.Clear();
                var c = modal.Content;

                // --- Stats column ---
                var range = player.AttackRange;
                var element = player.WeaponElement;
                var info = Ui.Text(c, 40, 545, pinned ?? "", 18, Palette.TextDim, wrap: 1020);
                Ui.Text(c, 40, 64, player.Name, 26, bold: true);
                Ui.Text(c, 40, 98, player.ClassDef.Name, 18, Palette.TextDim);
                if (!BlockMode.Fights && player.ClassDef.MpOnHit is double rage && rage != 0)
                    Ui.Text(c, 40, 124, $"Rage: +{PanelKit.Num(rage)} MP whenever an enemy hit lands on you", 15, Palette.TextMagic);

                // The five numbers (2026-12-13: no stat points placed by hand; books and weapons carry the build). Each row
                // says what it is on hover, on the info line.
                var damageType = Db.Data.DamageTypeLabels.TryGetValue(player.WeaponDamageType, out var dt) ? dt : player.WeaponDamageType;
                var hitLine = $"{PanelKit.Num(range[0])}-{PanelKit.Num(range[1])} {damageType} · {(element != null ? PanelKit.ElementLabel(element) : "Neutral")}" +
                              (player.DamageBonus != 0 ? $" · +{PanelKit.Num(JsMath.Round(player.DamageBonus * 100))}%" : "");
                double melee = player.DefenseFor("melee"), pierce = player.DefenseFor("pierce"), magic = player.DefenseFor("magic");
                var defense = melee == pierce && pierce == magic ? PanelKit.Num(melee) : $"{PanelKit.Num(melee)} · {PanelKit.Num(pierce)} · {PanelKit.Num(magic)}";
                var rows = new (string name, string value, string sub, string hover)[]
                {
                    ("Level", PanelKit.Num(player.Level), $"{PanelKit.Num(player.Xp)} / {PanelKit.Num(player.XpNeeded)} XP",
                        "Level: each one raises Health and Power on its own."),
                    ("Health", $"{PanelKit.Num(player.Hp)} / {PanelKit.Num(player.MaxHp)}", BlockMode.Fights ? "" : $"MP {PanelKit.Num(player.Mp)} / {PanelKit.Num(player.MaxMp)}",
                        "Health: at 0 the fight is lost."),
                    ("Power", PanelKit.Num(player.Power), hitLine,
                        "Power: your average weapon hit before the monster's armor. Blocks hit for a share of it."),
                    ("Defense", defense, melee == pierce && pierce == magic ? "against every hit" : "melee · pierce · magic",
                        "Defense: taken off each monster hit, from your armor."),
                    ("Crit", $"{PanelKit.Fixed1(player.CritChance * 100)}%", "chance of a critical hit",
                        "Crit: the chance a hit lands as a critical for extra damage."),
                };
                for (int i = 0; i < rows.Length; i++)
                {
                    var (name, value, sub, hover) = rows[i];
                    var y = 190 + i * 38f;
                    var box = new VisualElement { pickingMode = PickingMode.Position, name = "stat " + name };
                    Ui.Place(box, 34, y - 18);
                    Ui.Size(box, 320, 36);
                    Ui.Text(c, 40, y - 6, name, 20, Palette.Text, true, ay: 0.5f);
                    Ui.Text(c, 130, y - 6, value, 20, Palette.Text, ay: 0.5f);
                    Ui.Text(c, 40, y + 12, sub, 14, Palette.TextDim, ay: 0.5f);
                    c.Add(box); // on top of its texts, so the pointer meets the box
                    box.RegisterCallback<PointerEnterEvent>(_ => { if (pinned == null) info.text = hover; });
                    box.RegisterCallback<PointerLeaveEvent>(_ => { if (box.panel != null && pinned == null) info.text = ""; });
                }
                var resists = PanelKit.ResistText(player.Resists, "Resists  ");
                var lines = new List<string>
                {
                    resists != "" ? resists : "Resists  none",
                    $"Gold  {PanelKit.Num(player.Gold)}",
                };
                // The picked perks, on one line that fits the column (what doesn't fit is "+N"); the Perks page names them all.
                var perkNames = player.Data.Perks.Select(id => Db.Perk(id).Name).ToList();
                if (perkNames.Count > 0) lines.Add(PerksLine(perkNames));
                foreach (var (set, bonus) in Sets.ActiveSetBonuses(player.Data.Equipment)) lines.Add($"{set.Name} ({bonus.Pieces}): {PanelKit.SetBonusText(bonus)}");
                // Perks and two set bonuses together are 5 lines: a little smaller and tighter so the list stays above the info line (y 545).
                var compact = lines.Count > 4;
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

                // --- Books (block fights): the three blocks and the Special he carries, as covers; the button opens the books page ---
                if (BlockMode.Fights)
                {
                    Ui.Text(c, 380, 190, "Books", 22, Palette.TextGold, true);
                    if (openSpellbook != null)
                        UiKeys.Action(new UiButton(c, 960, 196, $"Books ({Controls.Label("spellbook")})", () => modal.Close(openSpellbook), 190, 44, 18), "spellbook", false);
                    var build = BlockMain.Build(player);
                    for (int i = 0; i < 4; i++)
                    {
                        var book = i < 3 ? build.Kinds[i] : build.Special;
                        float h = 150, x = 380 + i * 132 + (i == 3 ? 16 : 0);
                        Ui.Text(c, x + h * BookCovers.Aspect / 2, 236, i < 3 ? $"Slot {i + 1}" : "Special", 14, Palette.TextDim, true, .5f, .5f);
                        var cover = SpellArt.Volume(c, x, 250, h, book, i < 3 ? SpellProgress.Level(player,book.Id) : 0);
                        cover.name = "book " + book.Id;
                        Ui.Text(c, x + h * BookCovers.Aspect / 2, 406, book.Name, 17, Palette.Text, true, .5f, 0);
                        cover.RegisterCallback<PointerEnterEvent>(_ => { if (pinned == null) info.text = $"{book.Name}: {book.Text}"; });
                        cover.RegisterCallback<PointerLeaveEvent>(_ => { if (cover.panel != null && pinned == null) info.text = ""; });
                    }
                    if (DollHero.For(player)) InventoryPanel.DollFigure(c, 960, 515, player.Look, 0.8f);
                    return;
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
