using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Level-up perks on screen: the picker (a modal with the two options of the pair that is owed) and the Perks page of the
    /// Character sheet (every pair, swap for free). Each card says what the perk does and what it works with among the skills and
    /// rings the hero carries; a "You carry" strip marks those under the card the pointer is on. Rules: Rules/Perks.cs.
    /// </summary>
    public static class PerkPanel
    {
        // The picker: 980 x 612. Cards 430 x 290 side by side, the "You carry" strip under them, Take at the bottom (its
        // key tag clear of the strip, UiModal.TextGap).
        const float PickW = 980, PickH = 612, CardW = 430, CardH = 290, CardY = 92, StripY = 390, StripH = 142, TakeY = 577;
        // The Perks page: 980 x 600. A Level label and two cards per pair, the strip at the bottom.
        const float AllW = 980, AllH = 600, AllTop = 94, AllStripY = 440;

        static readonly Color Shade = new Color(0, 0, 0, 0.14f);

        static bool ShowBlocks(Player p) => BlockMode.Fights && OpeningRun.Wood.Cleared(p);
        static PerkWorksWith Matches(Player p, PerkDef perk) => Perks.WorksWith(p, perk, ShowBlocks(p));

        // --- Keys (the room's HandleKeys calls this while the picker is on top) ---

        static UiModal pickModal;
        static Action<int> pickSelect;

        /// <summary>1 and 2 select an option (Take is the main button: E, Space, Enter, by UiKeys). True when the picker took the key press.</summary>
        public static bool HandleKeys()
        {
            var m = pickModal;
            if (m == null || m.Closed || UiModal.Top != m) return false;
            if (Controls.Pressed("act1")) { pickSelect?.Invoke(0); return true; }
            if (Controls.Pressed("act2")) { pickSelect?.Invoke(1); return true; }
            return false;
        }

        // --- The picker ---

        /// <summary>
        /// "Pick a perk" for the lowest pair still owed. `onDone` runs after each pick (the room saves and redraws); with `more`
        /// another picker opens at once while a pair is still owed. X and Esc pick nothing (the pick stays owed) and run `onCancel`.
        /// </summary>
        public static UiModal OpenPick(Player player, Action onDone, Action onCancel = null, bool more = true)
        {
            var pair = Perks.Pending(player);
            if (pair == null) return null;
            var modal = new UiModal(PickW, PickH, "Pick a perk", () => onCancel?.Invoke(), log: "perks pick");
            var c = modal.Content;
            Ui.Text(c, PickW / 2, 66, $"Level {pair.Level} perk. Free to change later on the Character sheet.", 17, Palette.TextDim, false, 0.5f, 0.5f);

            var perks = pair.Options.Select(Db.Perk).ToList();
            var selected = -1;
            var hovered = -1;
            var views = new List<CardView>();
            Action<PerkWorksWith> mark = StripView(c, player, 40, StripY, PickW - 80, StripH);
            UiButton take = null;

            void Refresh()
            {
                var shown = hovered >= 0 ? hovered : selected;
                mark(shown >= 0 ? Matches(player, perks[shown]) : null);
                for (int i = 0; i < views.Count; i++)
                {
                    views[i].SetSelected(i == selected);
                    views[i].SetHover(i == hovered && i != selected);
                }
            }

            void Select(int i)
            {
                if (i < 0 || i >= perks.Count) return;
                selected = i;
                take.SetText($"Take {perks[i].Name}");
                take.SetEnabled(true);
                Refresh();
            }

            const float gap = PickW - 2 * 40 - 2 * CardW;
            for (int i = 0; i < perks.Count; i++)
            {
                var index = i;
                var view = BigCard(c, 40 + i * (CardW + gap), CardY, perks[i], player, Controls.Label("act" + (i + 1)));
                view.Root.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    hovered = index;
                    Refresh();
                });
                view.Root.RegisterCallback<PointerLeaveEvent>(_ =>
                {
                    if (hovered == index) hovered = -1;
                    Refresh();
                });
                PanelKit.OnClick(view.Root, () =>
                {
                    Sfx.Menu("click");
                    Select(index);
                });
                views.Add(view);
            }

            void Take()
            {
                if (selected < 0 || !Perks.Pick(player, perks[selected].Id)) return;
                Sfx.Play("quest");
                modal.Close(() =>
                {
                    onDone?.Invoke();
                    if (more && Perks.Pending(player) != null) OpenPick(player, onDone, onCancel, more);
                });
            }

            take = UiKeys.Confirm(new UiButton(c, PickW / 2, TakeY, "Take a perk", Take, 340, 44, 22).SetEnabled(false));
            pickModal = modal;
            pickSelect = Select;
            return modal;
        }

        // --- The Perks page ---

        /// <summary>
        /// Every pair of the hero's class: the picked option has the gold border and a "Picked" mark, clicking the other swaps for
        /// free. `onChange` refreshes the room (HUD, save); `onClosed` runs when X or Esc closes the page (the sheet reopens).
        /// </summary>
        public static UiModal OpenAll(Player player, Action onChange, Action onClosed = null)
        {
            var modal = new UiModal(AllW, AllH, "Perks", () => onClosed?.Invoke(), log: "perks");

            void Again() => OpenAll(player, onChange, onClosed);

            void Render()
            {
                modal.Content.Clear();
                var c = modal.Content;
                Ui.Text(c, AllW / 2, 66, "Swapping is free, any time outside a fight.", 17, Palette.TextDim, false, 0.5f, 0.5f);
                var pairs = Perks.Pairs(player).OrderBy(p => p.Level).ToList();
                var pending = Perks.Pending(player);
                var step = Mathf.Min(114f, 330f / Mathf.Max(1, pairs.Count));
                var h = step - 10;
                var hovered = (PerkDef)null;
                Action<PerkWorksWith> mark = StripView(c, player, 40, AllStripY, AllW - 80, StripH);
                void Hover(PerkDef perk)
                {
                    hovered = perk;
                    mark(perk != null ? Matches(player, perk) : null);
                }

                for (int row = 0; row < pairs.Count; row++)
                {
                    var pair = pairs[row];
                    var y = AllTop + row * step;
                    var reached = pair.Level <= player.Level;
                    var pickedId = Perks.Picked(player, pair);
                    Ui.Text(c, 100, y + 26, $"Level {pair.Level}", 20, reached ? Palette.TextGold : Palette.TextDim, true, 0.5f, 0.5f);
                    if (reached && pickedId == null)
                    {
                        if (pair == pending)
                        {
                            new UiButton(c, 100, y + 72, "Pick", () => modal.Close(() => OpenPick(player,
                                () =>
                                {
                                    onChange?.Invoke();
                                    Again();
                                }, Again, false)), 84, 36, 18);
                        }
                        else Ui.Text(c, 54, y + 50, "Pick the earlier perk first", 15, Palette.TextDim, wrap: 92, align: TextAnchor.UpperCenter);
                    }
                    for (int i = 0; i < pair.Options.Count; i++)
                    {
                        var perk = Db.Perk(pair.Options[i]);
                        var isPicked = perk.Id == pickedId;
                        var swappable = reached && pickedId != null && !isPicked;
                        var view = SmallCard(c, 150 + i * 395, y, 385, h, perk, isPicked);
                        if (!reached) view.Root.style.opacity = 0.45f;
                        view.Root.RegisterCallback<PointerEnterEvent>(_ =>
                        {
                            Hover(perk);
                            if (swappable) view.SetHover(true);
                        });
                        view.Root.RegisterCallback<PointerLeaveEvent>(_ =>
                        {
                            if (hovered == perk) Hover(null);
                            view.SetHover(false);
                        });
                        if (swappable)
                        {
                            PanelKit.OnClick(view.Root, () =>
                            {
                                if (Perks.Swap(player, pickedId) == null) return;
                                Sfx.Menu("equip");
                                onChange?.Invoke();
                                Render();
                            });
                        }
                    }
                }
            }

            Render();
            return modal;
        }

        // --- Cards ---

        /// <summary>A card with its two overlays: the gold border of the selected (or picked) one and a fainter one for the pointer.</summary>
        class CardView
        {
            public VisualElement Root;
            public Action<bool> SetSelected, SetHover;
        }

        static CardView NewCard(VisualElement parent, float x, float y, float w, float h, float selectedWidth)
        {
            var root = Ui.Rect(parent, x, y, w, h, Shade, 10, 2, Palette.PanelBorder, true);
            var hover = Ui.Rect(root, 0, 0, w - 4, h - 4, Color.clear, 10, 2, new Color(Palette.Gold.r, Palette.Gold.g, Palette.Gold.b, 0.55f));
            var sel = Ui.Rect(root, 0, 0, w - 4, h - 4, Color.clear, 10, selectedWidth, Palette.Gold);
            hover.style.display = sel.style.display = DisplayStyle.None;
            return new CardView
            {
                Root = root,
                SetSelected = on => sel.style.display = on ? DisplayStyle.Flex : DisplayStyle.None,
                SetHover = on => hover.style.display = on ? DisplayStyle.Flex : DisplayStyle.None,
            };
        }

        /// <summary>The picker's card: the key, the name, its line, then what it works with.</summary>
        static CardView BigCard(VisualElement parent, float x, float y, PerkDef perk, Player player, string key)
        {
            var view = NewCard(parent, x, y, CardW, CardH, 4);
            var card = view.Root;
            Ui.Rect(card, 14, 14, 30, 30, new Color(0, 0, 0, 0.18f), 6);
            Ui.Text(card, 29, 29, key, 18, Palette.TextDim, true, 0.5f, 0.5f);
            var name = Ui.Text(card, CardW / 2 - 2, 34, perk.Name, 28, Palette.Text, false, 0.5f, 0.5f);
            Fonts.Title(name);
            Fit(Ui.Text(card, 23, 62, Perks.Line(perk), 18, Palette.Text, wrap: 380, align: TextAnchor.UpperCenter), 380, 68, true);
            Ui.Rect(card, 23, 136, 380, 2, new Color(0, 0, 0, 0.16f));

            var works = Matches(player, perk);
            if (works.Always)
            {
                Ui.Text(card, CardW / 2 - 2, 196, "Always on", 22, Palette.TextGood, true, 0.5f, 0.5f);
                return view;
            }
            var rows = new List<Action<VisualElement, float, float, float>>();
            foreach (var id in works.Skills)
            {
                var skill = Db.Skill(id);
                rows.Add((p, rx, ry, rw) => WorksRow(p, rx, ry, rw, skill.Name, (q, ix, iy, size) => SkillIcon(q, ix, iy, size, skill)));
            }
            foreach (var move in works.Blocks)
                rows.Add((p, rx, ry, rw) => WorksRow(p, rx, ry, rw, move.Name,
                    (q, ix, iy, size) => Felt.Icon(q, ix, iy, size, BlockRow.IconOf(move))));
            foreach (var id in works.Items)
            {
                var def = Db.Item(id);
                rows.Add((p, rx, ry, rw) => WorksRow(p, rx, ry, rw, def.Name, (q, ix, iy, size) => ItemUi.DrawItemIcon(q, ix + size / 2, iy + size / 2, size, def)));
            }
            if (rows.Count == 0)
            {
                Ui.Text(card, CardW / 2 - 2, 176, "Nothing you carry yet", 18, Palette.TextDim, false, 0.5f, 0.5f);
                var needs = Needs(perk);
                if (ShowBlocks(player))
                {
                    var match = BlockBooks.All(player.Data.ClassId).FirstOrDefault(m =>
                        BlockBooks.Owns(player, m) && Perks.Helps(m, perk.Boon));
                    if (match != null) needs = $"Equip {match.Name} in Spellbooks to use this perk.";
                }
                if (needs != null) Fit(Ui.Text(card, 23, 200, needs, 16, Palette.TextDim, wrap: 380, align: TextAnchor.UpperCenter), 380, 44, true);
                return view;
            }
            Ui.Text(card, 24, 144, "Works with", 15, Palette.TextDim);
            if (rows.Count <= 3)
            {
                for (int i = 0; i < rows.Count; i++) rows[i](card, 24, 168 + i * 36, 380);
            }
            else
            {
                // Four or more: two columns of four.
                for (int i = 0; i < rows.Count && i < 8; i++) rows[i](card, 24 + i / 4 * 200, 168 + i % 4 * 30, 190);
            }
            return view;
        }

        /// <summary>One "works with" row: a drawing about 26 px, then the name on one line.</summary>
        static void WorksRow(VisualElement parent, float x, float y, float w, string name, Action<VisualElement, float, float, float> icon)
        {
            icon(parent, x, y, 26);
            Fit(Ui.Text(parent, x + 34, y + 3, name, w > 200 ? 18 : 16, Palette.Text), w - 34, 22, false);
        }

        /// <summary>What a perk needs when nothing carried fits it, by the kind of boon it carries.</summary>
        static string Needs(PerkDef perk)
        {
            var b = perk.Boon;
            switch (b.Kind)
            {
                case "payoff":
                case "statusTurns":
                case "applyChance": return $"Needs a way to apply {Db.Status(b.Status).Name}";
                case "dot": return "Needs a damage-over-time status";
                case "comboMp": return "Needs a COMBO skill";
                case "heal": return "Needs a healing skill";
                default: return null;
            }
        }

        /// <summary>The Perks page's card: name and line, the gold border and a "Picked" mark on the one the hero has.</summary>
        static CardView SmallCard(VisualElement parent, float x, float y, float w, float h, PerkDef perk, bool picked)
        {
            var view = NewCard(parent, x, y, w, h, 3);
            var card = view.Root;
            var name = Ui.Text(card, 16, 10, perk.Name, 24, Palette.Text);
            Fonts.Title(name);
            Fit(Ui.Text(card, 16, 46, Perks.Line(perk), 17, Palette.Text, wrap: w - 34), w - 34, Mathf.Max(24, h - 54), true);
            if (picked)
            {
                view.SetSelected(true);
                Ui.Rect(card, w - 88, 10, 74, 24, Palette.Gold, 6);
                Ui.Text(card, w - 51, 22, "Picked", 15, Felt.Brown, true, 0.5f, 0.5f);
            }
            return view;
        }

        // --- The "You carry" strip ---

        /// <summary>
        /// The strip under the cards: each carried skill (its drawing, name and what it does with statuses) and each worn status
        /// ring (`+N% on Status`) and each worn named piece (its boon line). Returns what marks the ones a perk works with (gold outline, the rest dimmed); null clears it.
        /// </summary>
        static Action<PerkWorksWith> StripView(VisualElement parent, Player player, float x, float y, float w, float h)
        {
            var box = Ui.Rect(parent, x, y, w, h, Shade, 10, 2, Palette.PanelBorder);
            Ui.Text(box, 14, 6, "You carry", 15, Palette.TextDim, true);
            var cells = new List<(VisualElement cell, VisualElement outline, string id, bool item)>();
            var skills = player.CarriedSkills;
            var blocks = ShowBlocks(player) ? Perks.EquippedBlocks(player) : null;
            int slots = blocks?.Count ?? skills.Count;
            var rings = player.WornPieces.Where(p => p.def.IsAccessory && p.def.Payoff != null).ToList();
            // Worn named pieces (their boons count like a perk's); a status ring that is also named keeps its one cell above.
            var named = player.WornPieces.Where(p => ItemUi.IsNamed(p.def) && p.def.Payoff == null).ToList();
            var count = slots + rings.Count + named.Count;
            if (count == 0)
            {
                Ui.Text(box, 14, 52, "No skills carried yet.", 17, Palette.TextDim);
                return _ => { };
            }
            var cw = Mathf.Min(170f, (w - 16) / count);

            (VisualElement cell, VisualElement outline) Cell(int i)
            {
                var cell = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(cell, 8 + i * cw, 28);
                Ui.Size(cell, cw, h - 32);
                box.Add(cell);
                var outline = Ui.Rect(cell, 2, -2, cw - 4, h - 32, Color.clear, 8, 2, Palette.Gold);
                outline.style.display = DisplayStyle.None;
                return (cell, outline);
            }

            for (int i = 0; i < slots; i++)
            {
                var (cell, outline) = Cell(i);
                if (blocks != null)
                {
                    var move = blocks[i];
                    Felt.Icon(cell, cw / 2 - 20, 0, 40, BlockRow.IconOf(move));
                    Fit(Ui.Text(cell, 4, 44, move.Name, 15, Palette.Text, true, align: TextAnchor.UpperCenter), cw - 8, 20, false);
                    string role = i == slots - 1 ? "Special" : $"Block {i + 1}";
                    Ui.Text(cell, cw / 2, 74, role, 15, Palette.TextDim, false, .5f, .5f);
                    cells.Add((cell, outline, move.Id, false));
                    continue;
                }
                var skill = skills[i];
                SkillIcon(cell, cw / 2 - 20, 0, 40, skill);
                Fit(Ui.Text(cell, 4, 44, skill.Name, 15, Palette.Text, true, align: TextAnchor.UpperCenter), cw - 8, 20, false);
                var tag = SkillTag(skill);
                if (tag != null) Fit(Ui.Text(cell, 4, 64, tag, 15, Palette.TextDim, wrap: cw - 8, align: TextAnchor.UpperCenter), cw - 8, 36, true);
                cells.Add((cell, outline, skill.Id, false));
            }
            for (int i = 0; i < rings.Count; i++)
            {
                var (def, gear) = rings[i];
                var (cell, outline) = Cell(slots + i);
                ItemUi.DrawItemIcon(cell, cw / 2, 20, 40, def);
                Fit(Ui.Text(cell, 4, 44, def.Name, 15, Palette.Text, true, align: TextAnchor.UpperCenter), cw - 8, 20, false);
                var value = JsMath.Str(Items.AccessoryValue(def.Payoff.Bonus * 100, gear));
                Fit(Ui.Text(cell, 4, 64, $"+{value}% on {Db.Status(def.Payoff.Status).Name}", 15, Palette.TextDim, wrap: cw - 8, align: TextAnchor.UpperCenter), cw - 8, 36, true);
                cells.Add((cell, outline, def.Id, true));
            }
            for (int i = 0; i < named.Count; i++)
            {
                var (def, gear) = named[i];
                var (cell, outline) = Cell(slots + rings.Count + i);
                ItemUi.DrawItemIcon(cell, cw / 2, 20, 40, def);
                // A named piece's name and boon line are longer than a skill's tag: set a little smaller, and three lines tall, so both
                // read whole even with eight cells in the row (the full card is on hover).
                Fit(Ui.Text(cell, 4, 42, def.Name, cw >= 165 ? 15 : 13, Palette.Text, true, align: TextAnchor.UpperCenter), cw - 8, 18, false);
                Fit(Ui.Text(cell, 4, 60, string.Join(" ", Perks.GearBoonLines(def, gear)), 13, Palette.TextDim, wrap: cw - 8, align: TextAnchor.UpperCenter), cw - 8, h - 32 - 60, true);
                Tooltip.Attach(cell, () => ItemUi.TipText(def, gear));
                cells.Add((cell, outline, def.Id, true));
            }

            return works =>
            {
                // Nothing to mark for no perk or one that works with everything: all stand plain.
                var on = works != null && !works.Always;
                foreach (var (cell, outline, id, item) in cells)
                {
                    var hit = on && (item ? works.Items.Contains(id) : blocks != null ? works.Blocks.Any(m => m.Id == id) : works.Skills.Contains(id));
                    outline.style.display = hit ? DisplayStyle.Flex : DisplayStyle.None;
                    cell.style.opacity = on && !hit ? 0.5f : 1;
                }
            };
        }

        /// <summary>What a carried skill does with statuses, in two short parts at most: "applies X", "COMBO on X", "heals".</summary>
        static string SkillTag(SkillDef skill)
        {
            var parts = new List<string>();
            var put = skill.Applies?.FirstOrDefault(a => !a.Self);
            if (put != null) parts.Add($"applies {Db.Status(put.Status).Name}");
            if (skill.Payoff != null) parts.Add($"COMBO on {Db.Status(skill.Payoff.Status).Name}");
            if (skill.Kind == "heal") parts.Add("heals");
            return parts.Count > 0 ? string.Join(" · ", parts.Take(2)) : null;
        }

        // --- Small helpers ---

        /// <summary>A skill's drawing at (x, y), `size` px (a borrowed drawing wears its element's color).</summary>
        static VisualElement SkillIcon(VisualElement parent, float x, float y, float size, SkillDef skill)
        {
            var tint = SkillUi.IconTint(skill);
            var icon = Felt.Icon(parent, x, y, size, SkillUi.Icon(skill), tint != null);
            if (tint is Color t) icon.style.unityBackgroundImageTintColor = Felt.Readable(t);
            return icon;
        }

        /// <summary>A label held to a box: wrapped text is cut at the box's height, one-line text ends in an ellipsis.</summary>
        static Label Fit(Label l, float w, float h, bool wrap)
        {
            l.style.width = w;
            l.style.height = h;
            l.style.overflow = Overflow.Hidden;
            if (!wrap) l.style.textOverflow = TextOverflow.Ellipsis;
            return l;
        }
    }
}
