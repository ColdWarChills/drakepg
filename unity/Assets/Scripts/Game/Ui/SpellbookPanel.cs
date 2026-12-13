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
    /// The spellbook (K, or the Character panel), his note 10 of 2026-12-07 ("what is equipped into battle and what I can
    /// swap/bring"). First tab, "Yours": the skills he takes into a fight as a row of slots on top (the fight's own buttons,
    /// in the fight's order, with the number key the fight gives each), the ones he knows and leaves at home below, and a
    /// card for the one under the mouse or the key pick. Two clicks swap: pick one up, put it on another. Second tab, "Not
    /// found yet": the skills still to find, with where (Rules/Books.cs builds the hints from data). Which skills may be
    /// carried is the rule's (Player.ToggleCarry); the panel only moves them.
    /// </summary>
    public static class SpellbookPanel
    {
        /// <summary>
        /// "12 MP  ·  cooldown 2  ·  kind": the MP cost is left out while fights are block fights (a block hero has no MP;
        /// the shops hide mana by the same switch).
        /// </summary>
        static string CostLine(SkillDef s)
        {
            var parts = new System.Collections.Generic.List<string>();
            if (!BlockMode.Fights) parts.Add($"{PanelKit.Num(s.MpCost)} MP");
            if (s.Cooldown > 0) parts.Add($"cooldown {s.Cooldown}");
            if (SkillUi.KindWord(s) is string kind) parts.Add(kind);
            return string.Join("  ·  ", parts);
        }

        const float W = 1180, H = 640;

        // "Not found yet": today's list and card.
        const float ListX = 40, ListY = 150, RowH = 36, ListW = 520;
        const int PerPage = 11;
        const float CardX = 600, CardY = 150, CardW = 540;

        // "Yours": five columns (the slots' row and the known grid share them, so the arrows walk one grid).
        public const int Cols = 5;
        const float CellW = 208, CellGap = 14;
        const float GridX = (W - (Cols * CellW + (Cols - 1) * CellGap)) / 2;
        const float SlotY = 146, SlotH = 68;
        const float KnownY = 268, KnownH = 52, KnownStep = 60;
        public const int KnownRows = 3;
        const float StripY = 452, StripH = 168;
        /// <summary>The known pages' &lt; n / m &gt; on the "Known" header row (centre y), clear of the slot and known frames.</summary>
        public const float PagerY = KnownY - 24;

        static readonly Color ActiveButton = Design.Hex(0x6b5320);
        static readonly Color HeldFrame = Design.Hex(0xd9a21b);

        /// <summary>Remembered while one hero is played, so the book reopens on the tab you left (OpeningTab).</summary>
        static string rememberedTab = "yours";
        static Player rememberedHero;

        /// <summary>The tab the book opens on: the last one used with this hero; "yours" for a new or loaded hero (each is a new Player).</summary>
        public static string OpeningTab(Player player)
        {
            if (rememberedHero != player)
            {
                rememberedHero = player;
                rememberedTab = "yours";
            }
            return rememberedTab;
        }

        /// <summary>Use `tab` for this hero (the panel's tab buttons and Tab key; tests).</summary>
        public static void RememberTab(Player player, string tab)
        {
            rememberedHero = player;
            rememberedTab = tab;
        }

        // --- The model: cells and what a click on one does (tests call these; the panel draws them) ---

        /// <summary>A place on the "Yours" tab: a slot of the fight's row (empty: no skill) or a known skill left at home.</summary>
        public struct Cell
        {
            public bool Slot;
            public int Index;
            public string SkillId;
        }

        /// <summary>The slots (as many as BALANCE.skillSlots, the carried skills in the fight's order, then empty ones), then the known skills not carried.</summary>
        public static List<Cell> Cells(Player player)
        {
            var cells = new List<Cell>();
            var carried = player.CarriedSkills;
            var slots = Math.Max(Db.B.SkillSlots, carried.Count);
            for (int i = 0; i < slots; i++) cells.Add(new Cell { Slot = true, Index = i, SkillId = i < carried.Count ? carried[i].Id : null });
            var k = 0;
            foreach (var s in player.KnownSkills)
                if (!player.IsCarried(s.Id)) cells.Add(new Cell { Slot = false, Index = k++, SkillId = s.Id });
            return cells;
        }

        /// <summary>
        /// What a click on `at` does with `held` in hand (null: nothing), in a few words for the card's button, naming the
        /// skill in hand ("Put Spark Chain here", "Swap with Spark Chain"); null when it does nothing (an empty slot with
        /// nothing in hand).
        /// </summary>
        public static string ActionLabel(Player player, string held, Cell at)
        {
            if (held == null)
            {
                if (at.SkillId == null) return null;
                return !at.Slot && player.CarriedSkills.Count < Db.B.SkillSlots ? "Carry" : "Pick up";
            }
            if (at.SkillId == held) return "Drop";
            var heldCarried = player.IsCarried(held);
            var name = ShortName(Db.Skill(held)?.Name ?? held);
            if (at.Slot) return at.SkillId == null ? (heldCarried ? $"Move {name} here" : $"Put {name} here") : heldCarried ? $"Swap with {name}" : $"Put {name} here";
            return heldCarried ? $"Swap with {name}" : "Pick up";
        }

        /// <summary>The longest skill name the button takes whole (today's longest, "Expose Weakness", is 15).</summary>
        public const int ButtonNameMax = 15;

        /// <summary>A skill's name for the button: cut with "..." past ButtonNameMax so the button never wraps.</summary>
        public static string ShortName(string name) => name.Length <= ButtonNameMax ? name : name.Substring(0, ButtonNameMax - 3).TrimEnd() + "...";

        /// <summary>The card's button text size: smaller for a long label (a held skill's name in it), one line on the 230 px button.</summary>
        public static int ButtonFont(string label) => label != null && label.Length > 18 ? 17 : 19;

        /// <summary>
        /// A click on `at` with `held` in hand: (what is in hand after, whether the loadout changed). Nothing in hand: a known
        /// skill goes into the first free slot at once, else it is picked up; a slot's skill is picked up. In hand: a slot
        /// takes it (its skill goes down to Known, or the two carried skills trade places), a free slot takes it last, a known
        /// skill trades places with a carried one in hand; the same skill again drops it. Membership goes through
        /// Player.ToggleCarry, the rule; the order is the loadout's.
        /// </summary>
        public static (string held, bool changed) Act(Player player, string held, Cell at)
        {
            if (held == null)
            {
                if (at.SkillId == null) return (null, false);
                if (!at.Slot && player.CarriedSkills.Count < Db.B.SkillSlots) return (null, player.ToggleCarry(at.SkillId) == "added");
                return (at.SkillId, false);
            }
            if (at.SkillId == held) return (null, false);
            var heldCarried = player.IsCarried(held);
            if (at.Slot && at.SkillId != null) return (null, heldCarried ? Swap(player, held, at.SkillId) : Replace(player, at.SkillId, held));
            if (at.Slot) return (null, heldCarried ? MoveLast(player, held) : player.ToggleCarry(held) == "added");
            return heldCarried ? (null, Replace(player, held, at.SkillId)) : (at.SkillId, false);
        }

        /// <summary>A carried skill back to Known, its slot left free (the rule's toggle).</summary>
        public static bool PutAway(Player player, string skillId) => skillId != null && player.IsCarried(skillId) && player.ToggleCarry(skillId) == "removed";

        /// <summary>Two carried skills trade places in the fight's order.</summary>
        static bool Swap(Player player, string a, string b)
        {
            var list = player.Data.Loadout;
            int ia = list.IndexOf(a), ib = list.IndexOf(b);
            if (ia < 0 || ib < 0 || ia == ib) return false;
            list[ia] = b;
            list[ib] = a;
            return true;
        }

        /// <summary>`taken` (carried) goes down to Known and `put` (known) takes its place in the order; undone when the rule refuses.</summary>
        static bool Replace(Player player, string taken, string put)
        {
            var list = player.Data.Loadout;
            var at = list.IndexOf(taken);
            if (at < 0 || player.ToggleCarry(taken) != "removed") return false;
            if (player.ToggleCarry(put) != "added")
            {
                player.ToggleCarry(taken);
                Move(list, taken, at);
                return false;
            }
            Move(list, put, at);
            return true;
        }

        /// <summary>A carried skill to the last place of the order (a free slot after the carried ones).</summary>
        static bool MoveLast(Player player, string id)
        {
            var list = player.Data.Loadout;
            if (list.Count == 0 || list[list.Count - 1] == id || !list.Remove(id)) return false;
            list.Add(id);
            return true;
        }

        static void Move(List<string> list, string id, int to)
        {
            list.Remove(id);
            list.Insert(Math.Min(Math.Max(0, to), list.Count), id);
        }

        // --- The window ---

        public static UiModal Open(Player player, Action onChange) => new View(player, onChange).Modal;

        class View
        {
            public readonly UiModal Modal;
            readonly Player player;
            readonly Action onChange;
            readonly UiKeys.Grid grid;

            /// <summary>The skill in hand (picked up, marked gold), or null.</summary>
            string held;
            /// <summary>The cell under the key pick or the mouse ("Yours"), the card's skill.</summary>
            int cursor;
            int knownPage;
            // "Not found yet": the picked row and its page.
            int missingAt;

            VisualElement strip;
            readonly Dictionary<int, VisualElement> frames = new Dictionary<int, VisualElement>();
            readonly Battle probe;

            bool Yours => rememberedTab != "missing";

            public View(Player player, Action onChange)
            {
                this.player = player;
                this.onChange = onChange;
                OpeningTab(player);
                probe = SkillUi.Probe(player);
                Modal = new UiModal(W, H, "Spellbook", () => { }, log: "spellbook");
                Modal.EscTag();
                // Esc: the skill in hand is dropped first; the spellbook's own key (K) closes at once.
                Modal.OnEscape = () =>
                {
                    if (held == null || Controls.Pressed("spellbook")) return false;
                    held = null;
                    Render();
                    return true;
                };
                // The arrows walk the cells (slots, then known) or the "Not found yet" list; Tab steps the two tabs.
                grid = UiKeys.MakeGrid(Modal.Root, Cols, () => Yours ? Cells(player).Count : Missing().Count, () => Yours ? cursor : missingAt, KeyPick,
                    d => SetTab(Yours ? "missing" : "yours"), "spellbook");
                Render();
            }

            List<Books.Entry> Missing() => Books.Spellbook(player).Where(e => !e.Known).ToList();

            void SetTab(string tab)
            {
                RememberTab(player, tab);
                held = null;
                Render();
            }

            void KeyPick(int i)
            {
                Sfx.Menu("click");
                if (!Yours)
                {
                    missingAt = i;
                    Render();
                    return;
                }
                var cells = Cells(player);
                if (i < 0 || i >= cells.Count) return;
                cursor = i;
                var page = PageOf(cells[i]);
                if (page >= 0 && page != knownPage)
                {
                    knownPage = page;
                    Render();
                    return;
                }
                Marks();
                Card();
            }

            static int PageOf(Cell c) => c.Slot ? -1 : c.Index / (Cols * KnownRows);

            void Render()
            {
                var c = Modal.Content;
                c.Clear();
                frames.Clear();
                // A click on the paper away from the cells drops the skill in hand.
                var catcher = Ui.Rect(c, 0, 0, W, H, new Color(0, 0, 0, 0), blocksClicks: true);
                catcher.RegisterCallback<PointerUpEvent>(_ =>
                {
                    if (held == null || GameRoot.I.Screen?.InputEnabled == false) return;
                    held = null;
                    Render();
                });

                var missing = Missing();
                var tabs = new[] { ("yours", "Yours"), ("missing", $"Not found yet ({missing.Count})") };
                for (int i = 0; i < tabs.Length; i++)
                {
                    var (id, label) = tabs[i];
                    var active = (Yours ? "yours" : "missing") == id;
                    new UiButton(c, W / 2 - 110 + i * 220, 96, label, () => SetTab(id), 210, 40, 16, null, active ? ActiveButton : Palette.Button);
                }
                grid.Cols = Yours ? Cols : 1;
                if (Yours) RenderYours();
                else RenderMissing(missing);
            }

            // --- "Yours" ---

            static float CellX(int col) => GridX + col * (CellW + CellGap);

            void RenderYours()
            {
                var c = Modal.Content;
                var cells = Cells(player);
                cursor = Mathf.Clamp(cursor, 0, cells.Count - 1);
                if (!cells[cursor].Slot) knownPage = PageOf(cells[cursor]);
                var slots = cells.Count(x => x.Slot);
                var carried = cells.Count(x => x.Slot && x.SkillId != null);

                Ui.Text(c, GridX, SlotY - 32, "In battle", 20, Palette.TextGold, true);
                var hint = held != null ? $"{Db.Skill(held).Name} in hand  ·  click a slot  ·  Esc drops it" : $"{carried} / {slots}  ·  click two to swap";
                Ui.Text(c, W - GridX, SlotY - 30, hint, 15, held != null ? Palette.TextMagic : Palette.TextDim, ax: 1);

                // The fight's row: its buttons, its colors, its number keys, in its order.
                for (int i = 0; i < slots; i++)
                {
                    var cell = cells[i];
                    var x = CellX(i);
                    var key = i < 6 ? Controls.Short("act" + (i + 1)) : null;
                    VisualElement view;
                    if (cell.SkillId != null)
                    {
                        var s = Db.Skill(cell.SkillId);
                        var cloth = Color.Lerp(Felt.Sand, SkillUi.FightColor(s, player), 0.38f);
                        view = new FeltButton(c, x + CellW / 2, SlotY + SlotH / 2, s.Name, Clicker(i), CellW, SlotH, SkillUi.SlotSub(player, s, probe),
                            SkillUi.Icon(s), cloth, 31 + i, 0, key, s.Name.Length > 12 ? 19 : 21, 24, 14);
                    }
                    else view = EmptySlot(c, x, SlotY, key, Clicker(i));
                    Hovers(view, i);
                    Frame(c, i, x, SlotY, CellW, SlotH, key);
                }

                // Known, at home.
                var known = cells.Where(x => !x.Slot).ToList();
                Ui.Text(c, GridX, KnownY - 34, "Known", 20, Palette.TextGold, true);
                var next = Hud.NextUnlock(player);
                if (next != null) Ui.Text(c, W - GridX, KnownY - 32, next, 15, Palette.TextDim, ax: 1);
                var perPage = Cols * KnownRows;
                var pages = Math.Max(1, (known.Count + perPage - 1) / perPage);
                knownPage = Mathf.Clamp(knownPage, 0, pages - 1);
                if (known.Count == 0)
                    Ui.Text(c, W / 2, KnownY + 40, "Every skill you know is in battle.", 17, Palette.TextDim, ax: 0.5f);
                foreach (var cell in known.Skip(knownPage * perPage).Take(perPage))
                {
                    var at = cell.Index - knownPage * perPage;
                    var x = CellX(at % Cols);
                    var y = KnownY + at / Cols * KnownStep;
                    var s = Db.Skill(cell.SkillId);
                    var cloth = Color.Lerp(Felt.Sand, SkillUi.FightColor(s, player), 0.3f);
                    var index = slots + cell.Index;
                    var view = new FeltButton(c, x + CellW / 2, y + KnownH / 2, s.Name, Clicker(index), CellW, KnownH, SkillUi.SlotSub(player, s, probe),
                        SkillUi.Icon(s), cloth, 61 + cell.Index, 0, null, s.Name.Length > 12 ? 17 : 19, 22, 13);
                    Hovers(view, index);
                    Frame(c, index, x, y, CellW, KnownH);
                }
                if (pages > 1)
                {
                    // On the "Known" header row, between its name and the next-book line (under the grid it sat across the card).
                    var py = PagerY;
                    Ui.Text(c, W / 2, py, $"{knownPage + 1} / {pages}", 15, Palette.TextDim, ax: 0.5f, ay: 0.5f);
                    new UiButton(c, W / 2 - 60, py, "<", () => { knownPage--; cursor = Math.Min(cells.Count - 1, slots + knownPage * perPage); Render(); }, 40, 30, 16)
                        .SetEnabled(knownPage > 0);
                    new UiButton(c, W / 2 + 60, py, ">", () => { knownPage++; cursor = Math.Min(cells.Count - 1, slots + knownPage * perPage); Render(); }, 40, 30, 16)
                        .SetEnabled(knownPage < pages - 1);
                }

                strip = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(strip, 0, 0);
                c.Add(strip);
                Marks();
                Card();
            }

            Action Clicker(int index) => () =>
            {
                var cells = Cells(player);
                if (index < 0 || index >= cells.Count) return;
                cursor = index;
                var (now, changed) = Act(player, held, cells[index]);
                held = now;
                if (changed) onChange?.Invoke();
                Render();
            };

            /// <summary>An empty slot: a faint paper outline with "Empty" and its number key.</summary>
            static VisualElement EmptySlot(VisualElement c, float x, float y, string key, Action click)
            {
                var e = Ui.Rect(c, x, y, CellW, SlotH, new Color(0.35f, 0.25f, 0.1f, 0.08f), 10, 2, new Color(0.45f, 0.35f, 0.2f, 0.35f), true);
                Ui.Text(e, CellW / 2, SlotH / 2, "Empty", 17, Palette.TextDim, ax: 0.5f, ay: 0.5f);
                if (key != null) Felt.SewnButton(e, -7, -9, key);
                e.RegisterCallback<PointerUpEvent>(ev =>
                {
                    if (GameRoot.I.Screen?.InputEnabled == false) return;
                    ev.StopPropagation();
                    Sfx.Press(click);
                });
                return e;
            }

            void Hovers(VisualElement view, int index) => view.RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (cursor == index || view.panel == null) return;
                cursor = index;
                Marks();
                Card();
            });

            void Frame(VisualElement c, int index, float x, float y, float w, float h, string key = null)
            {
                var f = Ui.Rect(c, x - 5, y - 5, w + 10, h + 10, new Color(0, 0, 0, 0), 12, 3, Felt.Brown);
                f.pickingMode = PickingMode.Ignore;
                f.Add(HeldMarks(w + 10, key));
                frames[index] = f;
            }

            /// <summary>
            /// What the skill in hand adds to its frame (hidden until then; its own colours, FeltPass.Keep): an ink ring over
            /// the frame with an ochre line inside it, and the game's ink key pill saying "in hand" on the top edge, right
            /// side (the slot's number tag is on the left). `fw`: the frame's width.
            /// </summary>
            static VisualElement HeldMarks(float fw, string key)
            {
                var marks = new VisualElement { pickingMode = PickingMode.Ignore, name = "in hand" };
                marks.AddToClassList(FeltPass.Keep);
                marks.style.position = Position.Absolute;
                marks.style.left = marks.style.top = marks.style.right = marks.style.bottom = 0;
                marks.style.display = DisplayStyle.None;
                VisualElement Ring(float inset, float width, Color color, float round)
                {
                    var r = new VisualElement { pickingMode = PickingMode.Ignore };
                    r.AddToClassList(FeltPass.Keep);
                    r.style.position = Position.Absolute;
                    r.style.left = r.style.top = r.style.right = r.style.bottom = inset;
                    Ui.Round(r, round);
                    Ui.Border(r, width, color);
                    marks.Add(r);
                    return r;
                }
                Ring(-4, 4, Felt.Ink, 12);
                Ring(0, 3, HeldFrame, 8);
                const string word = "in hand";
                var pill = Mathf.Round(word.Length * 15 * 0.62f) + 10;
                // SewnButton centres a pill wider than its dot on the dot's place: its left edge lands at `left`.
                var left = fw - 8 - pill - 14;
                Felt.SewnButton(marks, left + (pill - 26) / 2 + 3, -13, word);
                // A slot's number key again, over the rings (the tile's own sits under them): the tile's spot (-7, -9)
                // seen from inside the held frame (5 px out, a 4 px ring).
                if (key != null) Felt.SewnButton(marks, -7 + 1, -9 + 1, key);
                return marks;
            }

            /// <summary>The frames: the skill in hand in ink with an ochre line and its "in hand" tag; plain ink round the key pick.</summary>
            void Marks()
            {
                var cells = Cells(player);
                foreach (var (index, f) in frames.Select(kv => (kv.Key, kv.Value)))
                {
                    var inHand = held != null && index < cells.Count && cells[index].SkillId == held;
                    f.style.display = inHand || index == cursor ? DisplayStyle.Flex : DisplayStyle.None;
                    Ui.Border(f, inHand ? 4 : 3, inHand ? Felt.Ink : Felt.Brown);
                    var marks = f.Q("in hand");
                    if (marks != null) marks.style.display = inHand ? DisplayStyle.Flex : DisplayStyle.None;
                }
            }

            /// <summary>The strip under the grid: the skill under the pick, its numbers, and the buttons (what a click does; Put away).</summary>
            void Card()
            {
                if (strip == null) return;
                strip.Clear();
                var cells = Cells(player);
                var at = cells[Mathf.Clamp(cursor, 0, cells.Count - 1)];
                var id = at.SkillId ?? held;
                Ui.Rect(strip, GridX - 8, StripY, W - 2 * GridX + 16, StripH, new Color(0, 0, 0, 0.18f), 10);
                const float bx = W - GridX - 128;
                var action = ActionLabel(player, held, at);
                var main = new UiButton(strip, bx, StripY + 50, action ?? "Empty slot", Clicker(cursor), 230, 54, ButtonFont(action));
                main.SetEnabled(action != null);
                UiKeys.Confirm(main);
                if (id == null)
                {
                    Ui.Text(strip, GridX + 12, StripY + 18, "Empty slot", 24, Palette.TextDim, true);
                    Ui.Text(strip, GridX + 12, StripY + 58, "Click a known skill to carry it.", 17, Palette.TextDim);
                    return;
                }
                var s = Db.Skill(id);
                var tint = SkillUi.IconTint(s);
                var icon = Felt.Icon(strip, GridX + 10, StripY + 14, 56, SkillUi.Icon(s), tint != null);
                if (tint is Color t) icon.style.unityBackgroundImageTintColor = Felt.Readable(t);
                Ui.Text(strip, GridX + 80, StripY + 10, s.Name, 24, Palette.Text, true);
                Ui.Text(strip, GridX + 80, StripY + 44, CostLine(s), 17, Palette.TextGold);
                // What it does, then its numbers as the fight writes them (the damage itself waits for the monster).
                var payoff = SkillUi.PayoffLine(s);
                var text = payoff != null ? $"{s.FullDescription} <b>{Ui.Colored(payoff, Palette.TextGold)}</b>" : s.FullDescription;
                Ui.Text(strip, GridX + 80, StripY + 74, text, 17, Palette.Text, wrap: 700);
                var numbers = SkillUi.CardNumbers(player, s, probe).Concat(SkillUi.PerkNotes(player, s)).ToList();
                if (numbers.Count > 0) Ui.Text(strip, GridX + 80, StripY + StripH - 34, string.Join("  ·  ", numbers), 16, Palette.TextMagic, wrap: 700);
                if (player.IsCarried(id))
                {
                    var away = new UiButton(strip, bx, StripY + 118, "Put away", () =>
                    {
                        if (held == id) held = null;
                        if (PutAway(player, id)) onChange?.Invoke();
                        Render();
                    }, 230, 44, 17);
                    UiKeys.Fixed(away, Key.Backspace, "Bksp");
                }
            }

            // --- "Not found yet": today's list and card, the unknown ones only ---

            void RenderMissing(List<Books.Entry> missing)
            {
                var c = Modal.Content;
                var pages = Math.Max(1, (int)Math.Ceiling(missing.Count / (double)PerPage));
                missingAt = Mathf.Clamp(missingAt, 0, Math.Max(0, missing.Count - 1));
                var page = missingAt / PerPage;
                Ui.Rect(c, ListX - 8, ListY - 8, ListW + 16, PerPage * RowH + 16, new Color(0, 0, 0, 0.18f), 10);
                var rows = missing.Skip(page * PerPage).Take(PerPage).ToList();
                for (int i = 0; i < rows.Count; i++)
                {
                    var index = page * PerPage + i;
                    Row(c, ListX, ListY + i * RowH, rows[i], index == missingAt, () =>
                    {
                        missingAt = index;
                        Render();
                    });
                }
                if (missing.Count == 0) Ui.Text(c, ListX + 12, ListY + 12, "Nothing left to find.", 17, Palette.TextDim);
                if (pages > 1)
                {
                    var mid = ListX + ListW / 2;
                    var y = ListY + PerPage * RowH + 34;
                    Ui.Text(c, mid, y, $"{page + 1} / {pages}", 16, Palette.TextDim, ax: 0.5f, ay: 0.5f);
                    new UiButton(c, mid - 64, y, "<", () =>
                    {
                        missingAt = (page - 1) * PerPage;
                        Render();
                    }, 44, 38).SetEnabled(page > 0);
                    new UiButton(c, mid + 64, y, ">", () =>
                    {
                        missingAt = (page + 1) * PerPage;
                        Render();
                    }, 44, 38).SetEnabled(page < pages - 1);
                }
                if (missing.Count > 0) MissingCard(c, missing[missingAt], player);
                strip = null;
            }
        }

        /// <summary>One line of the "Not found yet" list: the drawing, the name, and the level it needs or where it's found.</summary>
        static void Row(VisualElement c, float x, float y, Books.Entry entry, bool picked, Action pick)
        {
            var row = new VisualElement { pickingMode = PickingMode.Position };
            Ui.Place(row, x, y);
            Ui.Size(row, ListW, RowH - 4);
            Ui.Round(row, 6);
            if (picked) row.style.backgroundColor = new Color(1, 0.9f, 0.6f, 0.12f);
            c.Add(row);
            var tint = SkillUi.IconTint(entry.Skill);
            var icon = Felt.Icon(row, 28, 3, 24, SkillUi.Icon(entry.Skill), tint != null);
            if (tint is Color t) icon.style.unityBackgroundImageTintColor = Felt.Readable(t);
            icon.style.opacity = 0.35f;
            Ui.Text(row, 62, RowH / 2 - 2, entry.Skill.Name, 17, Palette.TextDim, ay: 0.5f);
            var state = entry.Group == "level" ? $"Lv {entry.Level}" : entry.Sources[0];
            Ui.Text(row, ListW - 10, RowH / 2 - 2, state, 15, Design.Hex(0x9a8f78), ax: 1, ay: 0.5f);
            row.RegisterCallback<PointerUpEvent>(e =>
            {
                if (GameRoot.I.Screen?.InputEnabled == false) return;
                e.StopPropagation();
                Sfx.Press(pick);
            });
        }

        /// <summary>A skill still to find: what it does and where it is found.</summary>
        static void MissingCard(VisualElement c, Books.Entry entry, Player player)
        {
            var s = entry.Skill;
            Ui.Rect(c, CardX - 8, CardY - 8, CardW + 16, PerPage * RowH + 16, new Color(0, 0, 0, 0.18f), 10);
            var tint = SkillUi.IconTint(s);
            var icon = Felt.Icon(c, CardX + 8, CardY + 6, 64, SkillUi.Icon(s), tint != null);
            if (tint is Color t) icon.style.unityBackgroundImageTintColor = Felt.Readable(t);
            icon.style.opacity = 0.45f;
            Ui.Text(c, CardX + 88, CardY + 4, s.Name, 26, Palette.TextDim, true);
            var who = entry.Group switch
            {
                "level" => $"{player.ClassDef.Name} skill · level {entry.Level}",
                "class" => $"{player.ClassDef.Name} book · read at level {entry.Level}",
                "family" => $"{SkillUi.KindWord(s)} family · read at level {entry.Level}",
                _ => $"Any class · read at level {entry.Level}",
            };
            Ui.Text(c, CardX + 88, CardY + 40, who, 16, Palette.TextDim);
            Ui.Text(c, CardX + 8, CardY + 92, CostLine(s), 18, Palette.TextGold);
            var payoff = SkillUi.PayoffLine(s);
            var text = payoff != null ? $"{s.FullDescription}\n<b>{Ui.Colored(payoff, Palette.TextGold)}</b>" : s.FullDescription;
            Ui.Text(c, CardX + 8, CardY + 124, text, 18, Palette.Text, wrap: CardW - 16);
            var y = CardY + 240;
            var lines = HintLines(entry).Select((l, i) => (l, i == 0 ? Palette.TextDim : Palette.Text)).ToList();
            if (entry.Group != "level" && player.Level < entry.Level) lines.Add(($"Needs level {entry.Level} to read", Design.Hex(0xd9604a)));
            foreach (var (line, color) in lines)
            {
                Ui.Text(c, CardX + 8, y, line, 17, color, wrap: CardW - 16);
                y += 28;
            }
        }

        /// <summary>
        /// A skill still to find, where from: a level skill in the words the first tab and the sheet use ("Level 7: Stone
        /// Skin book", Hub.NextSkill), and its state when it says more ("its book is in your bag"); a book: "Not found yet",
        /// then where.
        /// </summary>
        public static List<string> HintLines(Books.Entry entry)
        {
            if (entry.Group == "level")
            {
                var lines = new List<string> { $"Level {entry.Level}: {entry.Skill.Name} book" };
                var head = $"Level {entry.Level}: ";
                var src = entry.Sources?.FirstOrDefault();
                // Ordinal and invariant: the same words on every system locale (a Turkish one turns "i" into a dotted capital).
                if (src != null && src.Length > head.Length && src.StartsWith(head, System.StringComparison.Ordinal))
                    lines.Add("· " + char.ToUpperInvariant(src[head.Length]) + src.Substring(head.Length + 1));
                return lines;
            }
            return new List<string> { "Not found yet" }.Concat(entry.Sources.Select(s => "· " + s)).ToList();
        }
    }
}
