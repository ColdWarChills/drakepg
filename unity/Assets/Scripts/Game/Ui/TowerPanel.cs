using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The Spire's Warden (docs/TOWER_SPEC.md): a tab per flight with its ten floors (monster, level, twists, first-clear
    /// pay; pick one to read its twists, Enter to fight it), and a Trade tab with the vendor (marks plus gold).
    /// </summary>
    public static class TowerPanel
    {
        const float W = 1180, H = 650;
        const float CardW = 545, ListY = 142;
        static readonly Color ActiveButton = Design.Hex(0x142743);

        static string rememberedTab;

        /// <summary>Start a floor: full HP and MP for the fight, the HP you came with afterwards.</summary>
        public static void StartFloor(Player player, int floor)
        {
            if (!Tower.FloorOpen(player, floor)) return;
            var home = player.Data.Location;
            bool town = home != null && Db.HasRoom(home.RoomId) && Db.Room(home.RoomId).Town != null;
            var setup = new BattleSetup
            {
                ZoneId = Tower.FlightOf(floor).Id, MonsterId = Tower.FloorDef(floor).MonsterId, RoomId = town ? home.RoomId : "spire_foot",
                X = town ? (float)home.X : 640, Y = town ? (float)home.Y : 650,
                TowerFloor = floor, EntryHp = player.Hp, EntryMp = player.Mp,
            };
            player.RestoreFull();
            // A block fight while the block fight is on and can play this floor's monster (MapFight.Screen), else the old fight.
            GameRoot.I.Go(MapFight.Screen(setup), 0.2f);
        }

        /// <summary>A twist's icon, or the star while it has none.</summary>
        public static string IconOf(TwistDef tw) => tw.Icon != null && Felt.HasIcon(tw.Icon) ? tw.Icon : "star";

        /// <summary>"Dawn" for dawn.</summary>
        static string SigilName(string tier) => char.ToUpperInvariant(tier[0]) + tier.Substring(1);

        /// <summary>"2 Anchor Stones", "1 Anchor Stone" (the name is the item's).</summary>
        public static string AnchorsText(int n) => $"{n} {Db.Item(Rework.AnchorStone).Name}{(n == 1 ? "" : "s")}";

        /// <summary>"10 marks", "30 marks + Blightthorn Ring" (a named piece), "60 marks + a Dawn Sigil piece + 2 Anchor Stones" (every 10th floor).</summary>
        public static string RewardText(int floor)
        {
            var parts = new List<string> { $"{Tower.MarksFor(floor)} marks" };
            if (floor % 10 == 0)
            {
                var tier = SigilName(Tower.FlightOf(floor).Sigil);
                parts.Add($"{("AEIOU".IndexOf(tier[0]) >= 0 ? "an" : "a")} {tier} Sigil piece");
            }
            var m = Tower.Milestone(floor);
            if (m?.ItemId != null) parts.Add(Db.Item(m.ItemId).Name);
            if (m?.Anchors is int n && n > 0) parts.Add(AnchorsText(n));
            return string.Join(" + ", parts);
        }

        static string LockText(FlightDef flight)
        {
            var quest = Db.Quest(flight.OpensAfter);
            var boss = quest.Objective.MonsterId != null ? Db.Monster(quest.Objective.MonsterId).Name : quest.Name;
            return $"Opens after {boss} is beaten.";
        }

        public static UiModal Open(Player player, NpcDef warden, Action onChange, bool trade = false)
        {
            var modal = new UiModal(W, H, "The Spire", () => { }, log: "tower");
            // What the Warden owed him (a milestone cleared before it paid, or lost to a full bag) is handed over as the panel opens.
            // Once per opening; a piece that still doesn't fit stays owed, and the next opening with room gives it.
            Claimed handed = null;
            if (Tower.Owed(player).Count > 0)
            {
                handed = Tower.ClaimOwed(player);
                onChange?.Invoke();
            }
            var rng = new SystemRng();
            int? selected = null;
            string note = null;
            Color noteColor = Palette.TextDim;
            int page = 0;
            var flights = Db.Data.Flights;
            var next = Tower.NextFloor(player);
            if (trade) rememberedTab = "trade";
            else if (rememberedTab == null || rememberedTab == "trade" || !flights.Any(f => f.Id == rememberedTab && Tower.FlightOpen(player, f)))
                rememberedTab = Tower.FlightOf(next ?? Math.Max(1, player.Data.Tower.Best)).Id;

            void Render()
            {
                var c = modal.Content;
                c.Clear();
                var t = player.Data.Tower;

                // Header: marks, best floor, the Warden's line.
                Felt.Icon(c, 38, 40, 34, "mark");
                Ui.Text(c, 78, 44, $"{t.Marks} marks", 24, Palette.TextGold, true);
                Ui.Text(c, 78, 74, t.Best == 0 ? "No floor cleared yet." : $"Best floor: {t.Best} / {Tower.LastFloor}", 15, Palette.TextDim);
                var line = player.Data.Tower.Best > 0 ? "You can now hunt from the Menu in any town." : "Clear the first floor to hunt from any town.";
                Ui.Text(c, 1140, 54, $"{warden.Name}: \"{line}\"", 15, Palette.TextDim, false, 1, 0, 520, align: TextAnchor.UpperRight);

                // Tabs: a flight each, then Trade.
                var tabs = flights.Select(f => (id: f.Id, label: f.Name)).Concat(new[] { (id: "trade", label: "Trade") }).ToList();
                for (int i = 0; i < tabs.Count; i++)
                {
                    var tab = tabs[i];
                    var active = rememberedTab == tab.id;
                    new UiButton(c, 164 + i * 284, 118, tab.label, () =>
                    {
                        rememberedTab = tab.id;
                        selected = null;
                        note = null;
                        page = 0;
                        Render();
                    }, 268, 40, 18, null, active ? ActiveButton : Palette.Button);
                }

                if (rememberedTab == "trade") RenderTrade(c);
                else RenderFlight(c, flights.First(f => f.Id == rememberedTab));
            }

            void RenderFlight(VisualElement c, FlightDef flight)
            {
                var open = Tower.FlightOpen(player, flight);
                int best = player.Data.Tower.Best;
                int s = selected ?? Mathf.Clamp(next ?? best, flight.First, flight.Last);
                bool can = Tower.FloorOpen(player, s);
                var def = BlockMain.Floor(s);
                var hunt = new SpireHunt(player, s);
                var map = Ui.Rect(c, 28, 158, 690, 415, Felt.NavyDark, 14);
                map.AddToClassList(FeltPass.Keep);
                map.style.overflow = Overflow.Hidden;
                var hall = Ui.Image(map, 0, 0, 690, 415, Art.Pick(flight.Background));
                hall.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
                Ui.Rect(map, 0, 0, 690, 415, Design.Hex(0x121322, .30f));
                var banner = Felt.MakePatch(map, 212, 13, 266, 42, 17, Felt.Patch.Button(Felt.NavyDark), -1).Content;
                Fonts.Title(Ui.Text(banner, 133, 20, flight.Name, 22, Felt.Cream, false, .5f, .5f));
                Route(map, player, flight, s, best, open, floor => { selected = floor; Render(); });

                // The right-hand sheet stays legible even when the hall is bright.
                var sheet = Felt.MakePatch(c, 740, 160, 404, 412, 5, Felt.Patch.Tag()).Content;
                var art = def.Look?.Art?.FirstOrDefault(Art.Has);
                if (art != null) Ui.Image(sheet, 12, 9, 97, 96, art);
                Ui.Text(sheet, 116, 22, $"FLOOR {s:00}    ·    Lv {def.Level}" + (def.IsHeroic ? "    ·    Heroic" : ""), 16, Felt.Gold, true);
                Fonts.Title(Ui.Text(sheet, 116, 49, def.Name, def.Name.Length > 19 ? 19 : 23, Felt.Text, false));
                Ui.Rect(sheet, 16, 106, 372, 1, PanelKit.WithAlpha(Felt.Trim, .45f));
                int row = 0;
                foreach (var tw in def.Tower.Twists.Select(Db.Twist))
                {
                    float y = 116 + 34 * row++;
                    var icon = Felt.Icon(sheet, 20, y, 27, IconOf(tw));
                    var label = Ui.Text(sheet, 56, y + 1, tw.Name, 17, Felt.Intent, true);
                    string effect = BlockMain.TwistText(tw);
                    Tooltip.Attach(icon, tw.Name, effect);
                    Tooltip.Attach(label, tw.Name, effect);
                    if (def.Tower.Twists.Count == 1) Ui.Text(sheet, 23, y + 33, effect, 16, Felt.Brown, wrap: 358);
                }
                if (row > 1) Ui.Text(sheet, 382, 122, "Hover for details", 14, Felt.TextDim, ax: 1);
                var loot = Db.Item(hunt.Featured);
                Ui.Rect(sheet, 15, 225, 374, 82, Design.Hex(0xdac28b, .45f), 9, 1, Felt.Trim);
                Tooltip.Attach(ItemUi.Icon(sheet, 56, 266, 58, loot), () => ItemUi.TipText(loot));
                Ui.Text(sheet, 98, 239, hunt.Chance == 1 ? "Guaranteed choice" : $"Featured drop   ·   {hunt.Chance * 100:0}%", 16, Felt.Gold, true);
                Ui.Text(sheet, 98, 263, loot.Name, 20, Felt.Text, true);
                string xp = hunt.Xp > 0 ? $"{hunt.Xp} XP   ·   " : "";
                Ui.Text(sheet, 202, 330, $"{xp}{hunt.Gold} gold   ·   {hunt.Marks} marks", 19, Felt.Good, true, .5f, .5f);
                string extra = hunt.First && s % 5 == 0 ? "Also   ·   " + RewardText(s).Split(new[] { " + " }, 2, StringSplitOptions.None).Last() :
                    "Pick a weapon, gear or training.";
                Ui.Text(sheet, 202, 371, extra, 16, Felt.Brown, false, .5f, .5f, 372, align: TextAnchor.MiddleCenter);
                string hint = !open ? LockText(flight) : !can ? $"Clear floor {s - 1} first." :
                    $"Start at full HP. No gold lost on defeat. Element resistance caps at {Db.B.Tower.Hunt.ResistCap:0}%.";
                Ui.Text(c, 42, 606, hint, 17, can ? Felt.Text : Felt.Bad, true, ay: .5f);
                var enter = new UiButton(c, 942, 604, !can ? "Locked" : s <= best ? $"Hunt floor {s}" : $"Climb to floor {s}", () =>
                {
                    if (!Tower.FloorOpen(player, s)) return;
                    modal.Close();
                    StartFloor(player, s);
                }, 382, 49, 22, color: Felt.Leaf);
                enter.SetEnabled(can);
                if (can) UiKeys.Confirm(enter);
            }

            void RenderTrade(VisualElement c)
            {
                var rows = Tower.VendorStock(player);
                const int perPage = 12;
                var pages = Math.Max(1, (int)Math.Ceiling(rows.Count / (double)perPage));
                page = Math.Max(0, Math.Min(page, pages - 1));
                var shown = rows.Skip(page * perPage).Take(perPage).ToList();
                for (int i = 0; i < shown.Count; i++)
                {
                    var row = shown[i];
                    var x = 30 + (i / 6) * (CardW + 30);
                    var y = ListY + 22 + (i % 6) * 66;
                    TradeRow(c, x, y, row, player, () =>
                    {
                        PlayLog.Cause("tower");
                        var result = Tower.BuyFromVendor(player, row.Key, rng);
                        note = result switch
                        {
                            "ok" => $"Bought: {RowName(row)}. It's in your bag.",
                            "marks" => "Not enough marks: clear more floors.",
                            "gold" => "Not enough gold.",
                            "full" => "Your bag is full.",
                            _ => "That's gone.",
                        };
                        noteColor = result == "ok" ? Palette.TextGood : Palette.TextBad;
                        if (result == "ok")
                        {
                            Sfx.Menu("coin");
                            onChange?.Invoke();
                        }
                        Render();
                    });
                }
                if (rows.Count == 0) Ui.Text(c, 40, ListY + 40, "Nothing for you yet. Clear floor 5 and come back.", 18, Palette.TextDim);
                if (pages > 1)
                {
                    var y = ListY + 22 + 6 * 66 + 4;
                    Ui.Text(c, W / 2 - 20, y, $"{page + 1} / {pages}", 16, Palette.TextDim, ax: 0.5f, ay: 0.5f);
                    new UiButton(c, W / 2 - 84, y, "<", () =>
                    {
                        page -= 1;
                        Render();
                    }, 44, 38).SetEnabled(page > 0);
                    new UiButton(c, W / 2 + 44, y, ">", () =>
                    {
                        page += 1;
                        Render();
                    }, 44, 38).SetEnabled(page < pages - 1);
                }
                // What opens next.
                var best = player.Data.Tower.Best;
                var coming = Db.Data.Vendor.Where(v => v.MinFloor > best).OrderBy(v => v.MinFloor).FirstOrDefault();
                var hint = coming != null ? $"Clear floor {coming.MinFloor} for {VendorName(coming)}." : "Everything is on sale.";
                Ui.Text(c, 40, 610, note ?? $"Set pieces are rolled when you buy them, like a boss drop.  {hint}", 16, note != null ? noteColor : Palette.TextDim,
                    note != null, wrap: 1080, ay: 0.5f);
            }

            Render();
            if (handed != null && (handed.Prizes.Count > 0 || handed.Anchors > 0 || handed.Lost.Count > 0)) HandOver(handed);
            return modal;
        }

        /// <summary>
        /// The Warden's hand-over, a small sheet over the panel: a row per piece ("The Warden hands you ...", its boon line under
        /// it), the Anchor Stones, and for a piece that did not fit the bag why it is still held.
        /// </summary>
        static void HandOver(Claimed got)
        {
            const float w = 580;
            var rows = new List<(string title, string line, ItemDef icon, Color color)>();
            foreach (var id in got.Prizes)
            {
                var def = Db.Item(id);
                rows.Add(($"The Warden hands you {def.Name}", string.Join("  ", Perks.GearBoonLines(def)), def, Palette.TextGold));
            }
            if (got.Anchors > 0) rows.Add(($"+{AnchorsText(got.Anchors)}", null, Db.Item(Rework.AnchorStone), Palette.TextGood));
            foreach (var id in got.Lost)
                rows.Add(($"Make room in your bag: the Warden holds your {Db.Item(id).Name}.", null, Db.Item(id), Palette.TextBad));
            const float top = 76, step = 74, buttonRoom = 84;
            var h = top + rows.Count * step + buttonRoom;
            UiModal modal = null;
            modal = new UiModal(w, h, "From the Warden", () => { }, log: "tower handover");
            var c = modal.Content;
            for (int i = 0; i < rows.Count; i++)
            {
                var y = top + i * step;
                var r = rows[i];
                ItemUi.Icon(c, 62, y + 30, 52, r.icon);
                Ui.Text(c, 106, y + 2, r.title, 18, r.color, true, wrap: w - 140);
                if (r.line != null) Ui.Text(c, 106, y + 30, r.line, 15, Palette.TextDim, wrap: w - 140);
            }
            new UiButton(c, w / 2, h - 44, "Got it", () => modal.Close(), 180, 48);
        }

        static string VendorName(VendorDef v) => v.Kind switch
        {
            "set" => $"{Db.Set(v.Set).Name} set pieces",
            "cache" => $"a {AreaName(v.LootTable)} Sigil cache",
            _ => "the Light and Dark books",
        };

        /// <summary>"Thornwood" for the thornwood loot table.</summary>
        static string AreaName(string lootTable) => char.ToUpperInvariant(lootTable[0]) + lootTable.Substring(1);

        static string RowName(VendorRow row) => row.ItemId != null ? Db.Item(row.ItemId).Name : $"{AreaName(row.Entry.LootTable)} Sigil cache";

        // Follow the thread across, down, and back. Locked floors can be inspected.
        static void Route(VisualElement map, Player player, FlightDef flight, int selected, int best, bool open, Action<int> pick)
        {
            Vector2 Point(int i) => new Vector2(82 + 130 * (i < 5 ? i : 9 - i),
                (i < 5 ? 139 : 309) + (i % 2 == 0 ? -10 : 10));
            var gold = Design.Hex(0xffcd6e);
            for (int i = 1; i < 10; i++)
            {
                var a = Point(i - 1);
                var b = Point(i);
                bool live = open && flight.First + i <= best + 1;
                for (int d = 2; d <= 10; d++)
                {
                    var p = Vector2.Lerp(a, b, d / 12f);
                    Ui.Rect(map, p.x - 4, p.y - 3, 8, 8, Felt.NavyDark, 4);
                    Ui.Rect(map, p.x - 3, p.y - 3, 6, 6, live ? gold : Felt.Stitch, 3);
                }
            }
            for (int i = 0; i < 10; i++)
            {
                int n = flight.First + i;
                var m = Tower.FloorMonster(n);
                var pos = Point(i);
                bool live = open && n <= best + 1, milestone = n % 5 == 0, chosen = n == selected;
                var edge = chosen ? gold : !live ? Design.Hex(0xb7afac) : n <= best ? Design.Hex(0x9de6bb) : Felt.Cream;
                var node = Ui.Rect(map, pos.x - 53, pos.y - 53, 106, 122, Color.clear, blocksClicks: true);
                node.name = "floor-" + n;
                float r = milestone ? 51 : 45;
                var fill = milestone ? Design.Hex(0x71333a) : Felt.NavyDark;
                Ui.Rect(node, 52 - r, 57 - r, r * 2 + 2, r * 2, Design.Hex(0x161221, .72f), r);
                if (chosen) Ui.Rect(node, 46 - r, 46 - r, r * 2 + 14, r * 2 + 14, Design.Hex(0xffc457, .28f), r + 7, 2, gold);
                Ui.Rect(node, 53 - r, 53 - r, r * 2, r * 2, fill, r, chosen ? 5 : 3, edge);
                var art = m.Look?.Art?.FirstOrDefault(Art.Has);
                if (art != null)
                {
                    var face = Ui.Image(node, 53, 50, r * 1.65f, r * 1.65f, art, .5f, .5f);
                    if (!live) face.style.unityBackgroundImageTintColor = Design.Hex(0x898595);
                }
                Ui.Rect(node, 25, 82, 56, 32, chosen ? gold : fill, 13, 2, edge);
                Fonts.Title(Ui.Text(node, 53, 98, n.ToString(), 22, chosen ? Felt.Ink : Felt.Cream, false, .5f, .5f));
                if (live && n <= best)
                {
                    Ui.Rect(node, 10, 7, 25, 25, Felt.Good, 13, 2, Felt.Cream);
                    Ui.Text(node, 22, 19, "✔", 15, Felt.Cream, true, .5f, .5f);
                }
                if (milestone) Felt.Icon(node, 68, 0, 34, "star", true);
                Tooltip.Attach(node, $"Floor {n}   ·   {m.Name}", $"Lv {m.Level}   ·   " +
                    (live ? n <= best ? "Hunt again" : "Next floor" : "Locked") + "\n" +
                    Db.Item(new SpireHunt(player, n).Featured).Name);
                node.RegisterCallback<PointerUpEvent>(e =>
                {
                    if (e.button != 0 || GameRoot.I.Screen?.InputEnabled == false) return;
                    e.StopPropagation();
                    Sfx.Press(() => pick(n));
                });
            }
        }

        /// <summary>A vendor row: the item's picture, name, what it is, the price and Buy.</summary>
        static void TradeRow(VisualElement c, float x, float y, VendorRow row, Player player, Action buy)
        {
            Ui.Rect(c, x, y, CardW, 62, Design.Hex(0x241e2e), 10, 2, PanelKit.WithAlpha(Palette.PanelBorder, 0.45f));
            var def = row.ItemId != null ? Db.Item(row.ItemId) : null;
            if (def != null) ItemUi.Icon(c, x + 36, y + 31, 48, def);
            else Felt.Icon(c, x + 14, y + 9, 44, "cache");
            var kind = row.Entry.Kind == "set" ? $"{Db.Set(row.Entry.Set).Name} set, rolled like a boss drop"
                : row.Entry.Kind == "cache" ? $"A random weapon of the area with a {SigilName(row.Entry.Sigil)} Sigil"
                : $"Skill book, read at level {Books.ReadLevelOf(Books.BookSkill(def))}";
            Ui.Text(c, x + 70, y + 8, RowName(row), 17, Palette.Text, true);
            Ui.Text(c, x + 70, y + 34, kind, 15, Palette.TextDim, wrap: 300);
            var afford = player.Data.Tower.Marks >= row.Marks && player.Gold >= row.Gold;
            Ui.Text(c, x + CardW - 128, y + 18, $"{row.Marks} marks", 15, player.Data.Tower.Marks >= row.Marks ? Palette.TextGold : Palette.TextBad, ax: 1, ay: 0.5f);
            Ui.Text(c, x + CardW - 128, y + 42, $"{PanelKit.Num(row.Gold)} g", 15, player.Gold >= row.Gold ? Palette.TextGold : Palette.TextBad, ax: 1, ay: 0.5f);
            new UiButton(c, x + CardW - 58, y + 31, "Buy", buy, 96, 44, 18).SetEnabled(afford);
        }
    }
}
