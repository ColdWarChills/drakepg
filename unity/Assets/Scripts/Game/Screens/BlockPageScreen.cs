using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The block build's page: on the left the build (three kinds in slots 1 to 3, the Special with its pattern in the kinds
    /// now in those slots, the weapon, two charms) and what he owns besides; on the right the road, a card a tier, and Set
    /// out. Picking works like the Spellbook: click a thing to hold it (gold frame), click a place to put it there or swap.
    /// The build is a draft checked by BlockSession.Check: a build that can't be worn keeps Set out off and says why.
    /// </summary>
    public sealed class BlockPageScreen : GameScreen
    {
        const float BuildX = 18, SheetY = 18, BuildW = 620, SheetH = 684, RoadX = 652, RoadW = 610;
        const float SlotY = 104, SlotW = 120, SlotH = 106, SlotStep = 132;
        const float SpareX = 428, SpareW = 56, SpareH = 58, SpareStep = 62;
        const float CardW = 280, CardX2 = 312, SpecialY = 268, SpecialH = 92, WeaponY = 404, WeaponH = 104;
        const float CharmY = 546, CharmW = 132, CharmH = 72, CharmStep = 140, CharmSpareX = 312, CharmSpareW = 92, CharmSpareStep = 98;
        const float TierY = 118, TierH = 214, TierStep = 228, TierW = 562;

        readonly BlockSession s;
        readonly BlockLoadout draft;
        BlockDrop held;
        int tier;
        VisualElement build, road;
        UiButton setOut;
        /// <summary>Every clickable thing by name, with what a click does (the drive helper clicks through these).</summary>
        public readonly Dictionary<string, Action> Clicks = new Dictionary<string, Action>();
        public readonly Dictionary<string, VisualElement> Targets = new Dictionary<string, VisualElement>();

        BlockClass Cls => s.Class;
        string Road => BlockMode.RoadId;
        BlockRoadDef RoadDef => Db.Data.Blocks.Roads[Road];

        public BlockPageScreen(BlockSession session, BlockDrop hold = null)
        {
            s = session;
            draft = s.Loadout.Clone();
            held = hold != null && s.Owns(hold) ? hold : null;
            int tiers = RoadDef.Tiers.Count;
            tier = Math.Min(tiers, s.Best(Road) + 1);
        }

        public BlockLoadout Draft => draft;
        public BlockDrop Held => held;
        public int Tier => tier;

        public override void Enter()
        {
            Backdrop.Draw(World, new[] { "bg_title" });
            Backdrop.Rect(World, 640, 360, 1280, 720, Design.Hex(0x0d231f, .55f), -30000);
            Fx.Embers(World);
            build = Felt.MakePatch(Root, BuildX, SheetY, BuildW, SheetH, 71, Felt.Patch.Menu()).Content;
            road = Felt.MakePatch(Root, RoadX, SheetY, RoadW, SheetH, 72, Felt.Patch.Menu()).Content;
            // A click on the paper away from any thing drops the thing in hand.
            build.RegisterCallback<PointerUpEvent>(_ => { if (held != null && InputEnabled) { held = null; Render(); } });
            Render();
        }

        void Render()
        {
            Tooltip.Hide(null);
            Clicks.Clear();
            Targets.Clear();
            build.Clear();
            road.Clear();
            RenderBuild();
            RenderRoad();
        }

        // --- Clicks ---

        void Clickable(VisualElement e, string name, Action run, string title, string body, BlockDrop thing = null,
            VisualElement tagOn = null, float tagRight = 0, float tagTop = 0)
        {
            e.name = name;
            Targets[name] = e;
            Clicks[name] = run;
            PanelKit.OnClick(e, run);
            if (title != null) Tooltip.Attach(e, title, body);
            if (thing != null && BlockMode.IsNew(s.ClassId, thing))
            {
                // On the sheet beside the thing when it is given (a patch's content clips what sticks out).
                var tag = tagOn != null ? BlockUi.NewTag(tagOn, tagRight, tagTop) : BlockUi.NewTag(e, e.style.width.value.value + 6, -12);
                e.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    BlockMode.Seen(s.ClassId, thing);
                    tag.RemoveFromHierarchy();
                });
            }
        }

        static BlockDrop D(string type, string id) => id == null ? null : new BlockDrop { Type = type, Id = id };
        static bool Same(BlockDrop a, BlockDrop b) => a != null && b != null && a.Type == b.Type && a.Id == b.Id;

        /// <summary>
        /// A click on a thing of `type` (`id` null: an empty charm slot) at carried place `slot` (-1: one he owns and does not
        /// carry). Nothing in hand: pick it up. The same thing again: put it down. Another type: pick that up instead. The
        /// same type: a carried place takes the thing in hand (two carried ones trade places); a spare one trades places with
        /// a carried thing in hand, or is picked up instead of a spare in hand.
        /// </summary>
        void Pick(string type, string id, int slot)
        {
            var d = D(type, id);
            if (d != null) BlockMode.Seen(s.ClassId, d);
            if (held == null || held.Type != type) { held = d; Render(); return; }
            if (held.Id == id) { held = null; Render(); return; }
            if (Put(held, slot, id))
            {
                BlockMode.Seen(s.ClassId, held);
                held = null;
                Commit();
            }
            else held = d;
            Render();
        }

        // The thing in hand goes to carried place `slot` (holding `at`), or trades places with spare `at` (slot -1). False: nothing moved.
        bool Put(BlockDrop h, int slot, string at)
        {
            switch (h.Type)
            {
                case "kind":
                {
                    var list = draft.Kinds;
                    int from = list.IndexOf(h.Id);
                    if (slot >= 0)
                    {
                        if (from >= 0) (list[from], list[slot]) = (list[slot], list[from]);
                        else list[slot] = h.Id;
                        return true;
                    }
                    if (from < 0) return false;
                    list[from] = at;
                    return true;
                }
                case "special":
                case "weapon":
                {
                    string now = h.Type == "special" ? draft.Special : draft.Weapon;
                    string put = slot >= 0 ? h.Id : now == h.Id ? at : null;
                    if (put == null || put == now) return false;
                    if (h.Type == "special") draft.Special = put;
                    else draft.Weapon = put;
                    return true;
                }
                default:
                {
                    var list = draft.Charms;
                    int from = list.IndexOf(h.Id);
                    if (slot >= 0)
                    {
                        if (from >= 0)
                        {
                            if (slot >= list.Count) return false;
                            (list[from], list[slot]) = (list[slot], list[from]);
                        }
                        else if (slot < list.Count) list[slot] = h.Id;
                        else list.Add(h.Id);
                        return true;
                    }
                    if (from < 0) return false;
                    list[from] = at;
                    return true;
                }
            }
        }

        void TakeOff(string charm)
        {
            draft.Charms.Remove(charm);
            if (held != null && held.Type == "charm" && held.Id == charm) held = null;
            Commit();
            Render();
        }

        /// <summary>Wear the draft when it may be worn (the drive helper also sets a draft directly to prove the "why" line).</summary>
        public void Commit()
        {
            if (s.Check(draft) == null) s.SetBuild(draft);
        }

        /// <summary>Why the draft can't be worn, in a few words (null: it can).</summary>
        string Why() => s.Check(draft) switch
        {
            null => null,
            "kinds" => "Carry three different blocks",
            "special" => "Pick a Special",
            "weapon" => "Pick a weapon",
            _ => "Two different charms at most",
        };

        // --- The build ---

        void Label(VisualElement c, float x, float y, string text) => Ui.Text(c, x, y, text, 19, Felt.Gold, true, 0, .5f);

        void RenderBuild()
        {
            var c = build;
            Fonts.Title(Ui.Text(c, 28, 46, Db.Class(s.ClassId).Name, 40, Felt.Text, false, 0, .5f));
            string hint = held != null ? $"{BlockUi.Name(Cls, held)} in hand: click where it goes" : "Click a thing, then where it goes";
            Ui.Text(c, BuildW - 26, 48, hint, 16, held != null ? Felt.Magic : Felt.TextDim, held != null, 1, .5f);

            // Kinds: three slots, then the ones he owns and leaves out. Each slot shows how many of it the bag holds for
            // this build (a charm can change the counts), as a small bag and a number.
            Label(c, 28, 88, "Blocks");
            int[] bag = null;
            try { bag = BlockBuild.Of(s.ClassId, draft).Bag; } catch (Exception) { }
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                string id = i < draft.Kinds.Count ? draft.Kinds[i] : null;
                float x = 28 + SlotStep * i;
                if (id == null) { Ui.Rect(c, x, SlotY, SlotW, SlotH, new Color(0, 0, 0, .08f), 8, 2, Felt.Trim); continue; }
                var k = BlockUi.Kind(Cls, id);
                var tile = Felt.MakePatch(c, x, SlotY, SlotW, SlotH, 80 + i, Felt.Patch.Button(BlockRow.Dye(k)));
                Felt.Icon(tile.Content, SlotW / 2 - 27, 8, 54, BlockRow.IconOf(k));
                Fonts.Title(Ui.Text(tile.Content, SlotW / 2, 82, k.Name, 23, Felt.Text, false, .5f, .5f));
                Felt.SewnButton(tile.Content, -8, -10, (i + 1).ToString());
                if (bag != null && i < bag.Length)
                {
                    // In the strip right of the kind's icon: the bag over its count.
                    var icon = Felt.Icon(tile.Content, SlotW - 29, 7, 18, "bag");
                    icon.pickingMode = PickingMode.Ignore;
                    var count = Ui.Text(tile.Content, SlotW - 20, 37, bag[i].ToString(), 17, Felt.TextDim, true, .5f, .5f);
                    count.pickingMode = PickingMode.Ignore;
                }
                Clickable(tile.Content, "slot-kind-" + i, () => Pick("kind", id, slot), k.Name,
                    bag != null && i < bag.Length ? $"{k.Text}\nThe bag holds {bag[i]} of it." : k.Text, D("kind", id), c, x + SlotW + 6, SlotY - 14);
                if (Same(held, D("kind", id))) BlockUi.Frame(c, x, SlotY, SlotW, SlotH);
            }
            var spare = Cls.Kinds.Where(k => s.Kinds.Contains(k.Id) && !draft.Kinds.Contains(k.Id)).ToList();
            Ui.Text(c, SpareX, 88, "Owned", 16, Felt.TextDim, true, 0, .5f);
            if (spare.Count == 0 && Cls.Kinds.Any(k => !s.Kinds.Contains(k.Id))) Ui.Text(c, SpareX, SlotY + 40, "Chests hold more", 15, Felt.TextDim, false, 0, .5f);
            for (int j = 0; j < spare.Count; j++)
            {
                var k = spare[j];
                float x = SpareX + SpareStep * j, y = SlotY + (SlotH - SpareH) / 2;
                var b = BlockRow.Badge(c, x, y, k, true, SpareW, SpareH, 90 + j);
                var content = b.Children().Last();
                Clickable(content, "own-kind-" + k.Id, () => Pick("kind", k.Id, -1), k.Name, k.Text, D("kind", k.Id),
                    c, x + SpareW + 8, y - 14);
                if (Same(held, D("kind", k.Id))) BlockUi.Frame(c, x, y, SpareW, SpareH);
            }

            // The Special: its pattern in the kinds now in those slots.
            Label(c, 28, SpecialY - 18, "Special");
            var specials = Cls.Specials.Where(m => s.Specials.Contains(m.Id)).OrderBy(m => m.Id == draft.Special ? 0 : 1).ToList();
            for (int j = 0; j < specials.Count; j++)
            {
                var m = specials[j];
                bool worn = m.Id == draft.Special;
                float x = worn ? 28 : CardX2;
                var card = Felt.MakePatch(c, x, SpecialY, CardW, SpecialH, 100 + j, Felt.Patch.Button(worn ? BlockUi.SpecialCloth : Felt.Paper));
                var e = card.Content;
                var tile = Felt.MakePatch(e, 10, 10, 66, 66, 110 + j, Felt.Patch.Button(Felt.Sand), blocksClicks: false);
                if (Felt.HasIcon(m.Icon)) Felt.Icon(tile.Content, 8, 8, 50, m.Icon);
                Fonts.Title(Ui.Text(e, 88, 26, m.Name, 23, Felt.Text, false, 0, .5f));
                for (int p = 0; p < 3; p++)
                {
                    int n = m.Pattern[p];
                    var kind = n - 1 < draft.Kinds.Count && draft.Kinds[n - 1] != null ? BlockUi.Kind(Cls, draft.Kinds[n - 1]) : null;
                    if (kind == null) continue;
                    var mini = Felt.MakePatch(e, 92 + 48 * p, 48, 38, 34, 120 + p + 3 * j, Felt.Patch.Button(BlockRow.Dye(kind)), blocksClicks: false);
                    Felt.Icon(mini.Content, 6, 2, 27, BlockRow.IconOf(kind));
                    // The slot it asks for, as the slots' own number dots.
                    Felt.SewnButton(mini.Content, -9, -8, n.ToString(), 18, 12);
                }
                Ui.Text(e, CardW - 12, 26, worn ? "" : "Owned", 14, Felt.TextDim, true, 1, .5f);
                Clickable(e, worn ? "slot-special" : "own-special-" + m.Id, () => Pick("special", m.Id, worn ? 0 : -1),
                    m.Name, m.Text, D("special", m.Id), c, x + CardW + 4, SpecialY - 12);
                if (Same(held, D("special", m.Id))) BlockUi.Frame(c, x, SpecialY, CardW, SpecialH);
            }

            // The weapon: its item's picture, its name and line.
            Label(c, 28, WeaponY - 18, "Weapon");
            var weapons = Cls.Weapons.Where(w => s.Weapons.Contains(w.Id)).OrderBy(w => w.Id == draft.Weapon ? 0 : 1).ToList();
            for (int j = 0; j < weapons.Count; j++)
            {
                var w = weapons[j];
                bool worn = w.Id == draft.Weapon;
                float x = worn ? 28 : CardX2;
                var card = Felt.MakePatch(c, x, WeaponY, CardW, WeaponH, 130 + j, Felt.Patch.Button(worn ? BlockUi.WeaponCloth : Felt.Paper));
                var e = card.Content;
                var item = BlockUi.Item(w);
                if (item != null) ItemUi.DrawItemIcon(e, 48, WeaponH / 2, 78, item);
                Fonts.Title(Ui.Text(e, 96, 20, w.Name, 22, Felt.Text, false, 0, .5f));
                Ui.Text(e, 96, 36, w.Text, 14, Felt.Text, false, 0, 0, CardW - 106);
                Clickable(e, worn ? "slot-weapon" : "own-weapon-" + w.Id, () => Pick("weapon", w.Id, worn ? 0 : -1),
                    item != null ? $"{w.Name}: {item.Name}" : w.Name, w.Text, D("weapon", w.Id), c, x + CardW + 4, WeaponY - 12);
                if (Same(held, D("weapon", w.Id))) BlockUi.Frame(c, x, WeaponY, CardW, WeaponH);
            }
            if (weapons.Count < 2 && Cls.Weapons.Count > weapons.Count) Ui.Text(c, CardX2 + 14, WeaponY + WeaponH / 2, "Chests hold more", 15, Felt.TextDim, false, 0, .5f);

            // Charms: two slots, then the ones he owns.
            Label(c, 28, CharmY - 18, "Charms");
            for (int i = 0; i < 2; i++)
            {
                int slot = i;
                string id = i < draft.Charms.Count ? draft.Charms[i] : null;
                float x = 28 + CharmStep * i;
                if (id == null)
                {
                    var empty = Ui.Rect(c, x, CharmY, CharmW, CharmH, new Color(.35f, .25f, .1f, .08f), 9, 2, new Color(.45f, .35f, .2f, .35f));
                    Ui.Text(empty, CharmW / 2, CharmH / 2, "Empty", 16, Felt.TextDim, false, .5f, .5f);
                    Clickable(empty, "slot-charm-" + i, () => Pick("charm", null, slot), null, null);
                    continue;
                }
                var ch = BlockUi.Charm(id);
                var card = Felt.MakePatch(c, x, CharmY, CharmW, CharmH, 140 + i, Felt.Patch.Button(BlockUi.CharmCloth));
                var e = card.Content;
                Felt.Icon(e, 8, (CharmH - 40) / 2, 40, ch.Icon);
                Ui.Text(e, 54, CharmH / 2, ch.Name, 15, Felt.Text, true, 0, .5f, 74);
                Clickable(e, "slot-charm-" + i, () => Pick("charm", id, slot), ch.Name, ch.Text, D("charm", id), c, x + 60, CharmY - 14);
                var off = Ui.Rect(c, x + CharmW - 18, CharmY - 8, 24, 24, Felt.Bad, 12, 2, Felt.Cream);
                Ui.Text(off, 12, 11, "X", 14, Felt.Cream, true, .5f, .5f);
                Clickable(off, "charm-off-" + id, () => TakeOff(id), "Take off", null);
                if (Same(held, D("charm", id))) BlockUi.Frame(c, x, CharmY, CharmW, CharmH);
            }
            var charms = Db.Data.Blocks.Charms.Where(ch => s.Charms.Contains(ch.Id) && !draft.Charms.Contains(ch.Id)).ToList();
            if (charms.Count == 0 && s.Charms.Count == 0) Ui.Text(c, CharmSpareX + 14, CharmY + CharmH / 2, "Chests hold charms", 15, Felt.TextDim, false, 0, .5f);
            for (int j = 0; j < charms.Count; j++)
            {
                var ch = charms[j];
                float x = CharmSpareX + CharmSpareStep * j;
                var card = Felt.MakePatch(c, x, CharmY, CharmSpareW, CharmH, 150 + j, Felt.Patch.Button(Felt.Paper));
                var e = card.Content;
                Felt.Icon(e, CharmSpareW / 2 - 17, 4, 34, ch.Icon);
                Ui.Text(e, CharmSpareW / 2, 55, ch.Name, 13, Felt.Text, true, .5f, .5f);
                Clickable(e, "own-charm-" + ch.Id, () => Pick("charm", ch.Id, -1), ch.Name, ch.Text, D("charm", ch.Id), c, x + CharmSpareW + 4, CharmY - 14);
                if (Same(held, D("charm", ch.Id))) BlockUi.Frame(c, x, CharmY, CharmSpareW, CharmH);
            }
            // What each worn charm does, readable without hovering, a line each under the slots.
            for (int i = 0; i < draft.Charms.Count && i < 2; i++)
            {
                var ch = BlockUi.Charm(draft.Charms[i]);
                if (ch == null) continue;
                Ui.Text(c, 28, CharmY + CharmH + 18 + 18 * i, $"{ch.Name}: {ch.Text}", 14, Felt.Text, false, 0, .5f, BuildW - 56);
            }

        }

        // --- The road ---

        void RenderRoad()
        {
            var c = road;
            var def = RoadDef;
            Fonts.Title(Ui.Text(c, 28, 46, def.Name, 40, Felt.Text, false, 0, .5f));
            Ui.Text(c, RoadW - 26, 48, $"Level 5   ·   {def.Potions} potions a road   ·   nothing is saved", 16, Felt.TextDim, false, 1, .5f);
            for (int t = 1; t <= def.Tiers.Count; t++) TierCard(c, t, TierY + (t - 1) * TierStep);

            string why = Why();
            bool open = s.TierOpen(Road, tier) && why == null;
            setOut = new UiButton(c, RoadW - 160, SheetH - 72, "Set out", SetOut, 230, 62, 27, $"{def.Name} {Roman(tier)}",
                Design.Hex(0x2f5d2f));
            setOut.name = "set-out";
            setOut.SetEnabled(open);
            UiKeys.Confirm(setOut, .35f);
            Clicks["set-out"] = () => { if (setOut.Enabled) SetOut(); };
            var back = UiKeys.Cancel(new UiButton(c, 112, SheetH - 72, "Back", () => BlockMode.Menu(), 150, 52, 21));
            back.name = "back";
            Clicks["back"] = () => BlockMode.Menu();
            if (why != null) Ui.Text(c, RoadW - 160, SheetH - 24, why, 16, Felt.Bad, true, .5f, .5f);
        }

        static string Roman(int n) => n == 1 ? "I" : n == 2 ? "II" : n == 3 ? "III" : n.ToString();

        void TierCard(VisualElement c, int t, float y)
        {
            var def = RoadDef;
            var td = def.Tiers[t - 1];
            bool open = s.TierOpen(Road, t), picked = t == tier;
            int won = BlockMode.Wins(s.ClassId, t);
            var card = Felt.MakePatch(c, 24, y, TierW, TierH, 160 + t, Felt.Patch.Button(picked ? Design.Hex(0xf3e6c4) : Felt.Paper));
            var e = card.Content;
            if (!open) card.Root.style.opacity = .6f;
            Fonts.Title(Ui.Text(e, 18, 26, $"{def.Name} {Roman(t)}", 26, Felt.Text, false, 0, .5f));
            string state = !open ? $"Clear {def.Name} {Roman(t - 1)} first" : won > 0 ? $"Cleared {won} time{(won == 1 ? "" : "s")}" : "Open";
            Ui.Text(e, TierW - 18, 26, state, 16, !open ? Felt.Bad : won > 0 ? Felt.Good : Felt.Gold, true, 1, .5f);

            // The monsters in order: the two stops, the campfire, the end fight (larger).
            float x = 16;
            const float py = 50, pw = 56, ph = 74;
            foreach (var stop in def.Stops)
            {
                float x0 = x;
                foreach (var m in BlockRoad.Foes(stop, td))
                {
                    Monster(e, x, py, pw, ph, m);
                    x += pw + 2;
                }
                Ui.Text(e, (x0 + x - 2) / 2, py + ph + 10, stop.Name, 13, Felt.TextDim, true, .5f, .5f);
                x += 12;
            }
            var fire = Felt.Icon(e, x, py + 22, 34, "flame");
            Tooltip.Attach(fire, def.Camp.Name, "A campfire: HP back to full.");
            Ui.Text(e, x + 17, py + ph + 10, "Rest", 13, Felt.TextDim, true, .5f, .5f);
            x += 46;
            var end = BlockRoad.Foes(td.End, td)[0];
            Monster(e, x, py - 16, 104, 92, end);
            Ui.Text(e, x + 52, py + ph + 10, end.Name, 13, Felt.Bad, true, .5f, .5f);

            // The chest's next thing, the twist.
            float ly = TierH - 36;
            var next = s.ChestFor(t);
            if (next != null)
            {
                var pic = BlockUi.Picture(e, 18, ly - 17, 34, Cls, next, 170 + t);
                Tooltip.Attach(pic, BlockUi.Name(Cls, next), BlockUi.Line(Cls, next));
                Ui.Text(e, 60, ly, $"Chest: {BlockUi.Name(Cls, next)}", 17, Felt.Text, true, 0, .5f);
            }
            else Ui.Text(e, 18, ly, "Chest: nothing new here", 17, Felt.TextDim, true, 0, .5f);
            float tx = TierW - 18;
            foreach (var id in Enumerable.Reverse(td.Twists))
            {
                var tw = Db.Twist(id);
                var name = Ui.Text(e, tx, ly, tw.Name, 17, Felt.Gold, true, 1, .5f);
                Tooltip.Attach(name, tw.Name, tw.Text);
                tx -= tw.Name.Length * 8.5f + 8;
                var icon = Felt.Icon(e, tx - 26, ly - 13, 26, TowerPanel.IconOf(tw));
                Tooltip.Attach(icon, tw.Name, tw.Text);
                tx -= 40;
            }
            if (td.Level != 0) Ui.Text(e, tx, ly, $"Foes +{td.Level} levels", 15, Felt.TextDim, true, 1, .5f);

            int tier1 = t;
            Clickable(e, "tier-" + t, () =>
            {
                if (!s.TierOpen(Road, tier1)) { Sfx.Play("denied"); return; }
                tier = tier1;
                Render();
            }, null, null);
            if (picked && open) BlockUi.Frame(c, 24, y, TierW, TierH);
        }

        static void Monster(VisualElement e, float x, float y, float w, float h, MonsterDef m)
        {
            var art = m.Look?.Art?.FirstOrDefault(Art.Has);
            var box = new VisualElement();
            Ui.Place(box, x, y);
            Ui.Size(box, w, h);
            e.Add(box);
            if (art != null) Ui.Image(box, 0, 0, w, h, art);
            else Ui.Rect(box, 4, 4, w - 8, h - 8, new Color(0, 0, 0, .1f), 6);
            Tooltip.Attach(box, m.Name, $"Level {m.Level}");
        }

        void SetOut()
        {
            if (s.Check(draft) != null) return;
            s.SetBuild(draft);
            var r = s.Start(Road, tier, BlockMode.NextRolls, BlockMode.Board);
            BlockMode.NextRolls = null;
            if (r == null) { Sfx.Play("denied"); return; }
            GameRoot.I.Go(new BlockBattleScreen(r), .25f);
        }

        public override void Tick(float dt)
        {
            if (!InputEnabled) return;
            UiKeys.Handle();
        }
    }
}
