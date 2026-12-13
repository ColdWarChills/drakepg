using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>What the Menu page's buttons run: the room's own openers, so each does exactly what its HUD button or key does.</summary>
    public class HubHooks
    {
        public Action Character, Inventory, Skills, Map, Save, Options, Quit;
        /// <summary>A service kind's person in this room: how talking to them opens it, and their name; null when nobody here.</summary>
        public Func<string, (Action open, string person)?> ServiceHere;
    }

    /// <summary>
    /// The Menu page (rules: Rules/Hub.cs): the hero's pages, the town services and where they stand, the "What opens"
    /// row (the first town, then the five bosses, each with what it opens and its class book), and Save / Options / Save
    /// and quit. One layer deep: every button closes the page and opens its own.
    /// </summary>
    public static class HubPanel
    {
        const float W = 1200, H = 680;
        const float Left = 30, Inner = W - 2 * Left;
        const float RowY = 286, CardH = 270, CardGap = 12;
        // The top two blocks: two hero columns, three town columns, one row height (two lines fit under a card's title).
        const float BtnH = 64, HeroW = 200, TownW = 215, ColGap = 14, RowGap = 12;

        static readonly Color CardFill = Design.Hex(0x241e2e);
        static readonly Color DoneRim = Design.Hex(0x7ddc7d);
        static readonly Color DoneDisc = Design.Hex(0x5fae5f);

        /// <summary>A feature's picture on the page: one of the drawn UI icons (the star when none fits).</summary>
        static string IconOf(FeatureDef f)
        {
            var name = f.Id switch
            {
                "elites" => "star",
                "chests" => "cache",
                "weapon_swap" => "swap",
                "tower" => "spire",
                "coach" => "boot",
                "bank" => "bag",
                "mimics" => "claw",
                "sigils" or "sigils_dusk" or "sigils_eclipse" => "spark",
                _ => "star",
            };
            return Felt.HasIcon(name) ? name : "star";
        }

        static string ServiceTitle(string kind) => kind switch
        {
            "shop" => "Shop",
            "guild" => "Guild",
            "coach" => "Coach",
            "bank" => "Bank",
            _ => "The Spire",
        };

        public static UiModal Open(Player player, HubHooks hooks)
        {
            var modal = new UiModal(W, H, "Menu", () => { }, log: "menu");
            var c = modal.Content;

            void Then(Action run) => modal.Close(run);

            // Hero: the four pages, each with its key.
            Section(c, Left + 10, 70, "Hero");
            var hero = new (string label, string key, Action run)[]
            {
                ("Character", "character", hooks.Character),
                ("Inventory", "bag", hooks.Inventory),
                // While map fights are block fights, Skills shows the blocks and the one choice; the spellbook is a button there.
                ("Skills", "spellbook", BlockMode.Fights ? () => BlockChoicePanel.Open(player, hooks.Skills) : hooks.Skills),
                ("Map", "map", hooks.Map),
            };
            const float bw = HeroW, bh = BtnH;
            for (int i = 0; i < hero.Length; i++)
            {
                var h = hero[i];
                var x = Left + 10 + (i % 2) * (bw + ColGap) + bw / 2;
                var y = 102 + (i / 2) * (bh + RowGap) + bh / 2;
                // The Skills button also names the next skill the class learns by level.
                var side = h.key == "spellbook" ? With(Controls.Label(h.key), Hub.NextSkill(player, BlockMode.Fights)) : Controls.Label(h.key);
                // The letter under the name works here too (C, I, K, M: the same keys as in the room).
                UiKeys.Action(new UiButton(c, x, y, h.label, () => Then(h.run), bw, bh, 20, side), h.key, false);
            }

            // In town: where each service's person stands, or what opens it, as a plain card (it opens nothing from here).
            // Three columns, right edge on the page's (Shop, Guild, Bank; Coach, The Spire).
            const float tw = TownW, th = BtnH, tx = Left + Inner - 3 * TownW - 2 * ColGap;
            Section(c, tx, 70, "In town");
            var services = Hub.Services(player);
            for (int i = 0; i < services.Count; i++)
            {
                var s = services[i];
                var x = tx + (i % 3) * (tw + ColGap);
                var y = 102 + (i / 3) * (th + RowGap);
                // Its person is in this room (the bank: this is a town): a real button that opens it as talking to them does.
                var here = s.Open ? hooks.ServiceHere?.Invoke(s.Kind) : null;
                if (here is (Action open, var person))
                {
                    new UiButton(c, x + tw / 2, y + th / 2, ServiceTitle(s.Kind), () => Then(open), tw, th, 20, With(person, s.Mark));
                    continue;
                }
                var card = Ui.Rect(c, x, y, tw, th, CardFill, 8, 2, PanelKit.WithAlpha(Palette.PanelBorder, 0.5f));
                Ui.Text(card, 14, 6, ServiceTitle(s.Kind), 18, Palette.Text, true);
                // The Guild rank right-aligned on the title line; the Spire's longer best floor goes under the rooms.
                var markBelow = s.Kind == "tower";
                if (s.Mark != null && !markBelow) Ui.Text(card, tw - 14, 8, s.Mark, 15, Palette.TextGold, true, 1);
                var rooms = s.Rooms.Count == 0 ? "Any town" : string.Join(", ", s.Rooms.Select(r => r.Name));
                var where = s.Open ? (markBelow ? With(rooms, s.Mark) : rooms) : s.Lock;
                // Two lines at 15 fill the 64 card: they start 2 px higher than one line did at 14, so the second keeps off the edge.
                Ui.Text(card, 14, 27, where, 15, s.Open ? Palette.TextDim : Palette.TextBad, !s.Open, wrap: tw - 24);
            }

            // What opens: the first town, then the bosses in story order.
            var label = Ui.Text(c, Left + 10, RowY - 36, "What opens", 24, Palette.Text, false);
            Fonts.Title(label);
            // The Guild's Bosses list as its own page, anywhere (it only reads the save).
            new UiButton(c, Left + Inner - 75, RowY - 26, "Bosses", () => Then(() => GuildPanel.OpenBosses(player)), 150, 30, 16);
            var steps = Hub.Steps(player);
            var cw = (Inner - CardGap * (steps.Count - 1)) / steps.Count;
            for (int i = 0; i < steps.Count; i++) StepCard(c, Left + i * (cw + CardGap), RowY, cw, steps[i]);

            // Save, Options, Save and quit: the old Menu's three.
            var by = 608f;
            const float sw = 220, qw = 330, gap = 30;
            var bx = W / 2 - (2 * sw + qw + 2 * gap) / 2;
            // Keys: Save is the main button (E / Space / Enter); O for Options and Q for Save and quit, unless the hero's
            // four page keys were moved onto them in Options (then the mouse's only).
            MenuKeys(new UiButton(c, bx + sw / 2, by, "Save", hooks.Save, sw, 52, 19),
                new UiButton(c, bx + sw + gap + sw / 2, by, "Options", () => Then(hooks.Options), sw, 52, 19),
                new UiButton(c, bx + 2 * (sw + gap) + qw / 2, by, "Save and quit to title", () => Then(hooks.Quit), qw, 52, 19));
            return modal;
        }

        /// <summary>The Menu page's three keys: Save on E / Space / Enter, O for Options, Q for Save and quit (each left to the mouse when a page key, or for Quit a quick bar key, is on it).</summary>
        public static void MenuKeys(UiButton save, UiButton options, UiButton quit)
        {
            UiKeys.Confirm(save);
            UiKeys.Fixed(options, UnityEngine.InputSystem.Key.O, live: PageKeys);
            UiKeys.Fixed(quit, UnityEngine.InputSystem.Key.Q, live: QuitLive);
        }

        /// <summary>The Controls actions the Menu page answers to besides its own letters.</summary>
        static readonly string[] PageKeys = { "character", "bag", "spellbook", "map" };

        /// <summary>Quit also stays off the room's quick bar keys (moved onto Q in Options): Esc then Q out of a room's habit must not quit.</summary>
        static readonly string[] QuitLive = PageKeys.Concat(QuickBar.Actions).ToArray();

        static void Section(VisualElement c, float x, float y, string text) => Ui.Text(c, x, y, text, 17, Palette.TextDim, true);

        /// <summary>A button's small second line with a mark after it ("K  ·  Lv 6: Sunder"); just the line when there is no mark.</summary>
        static string With(string line, string mark) => mark == null ? line : string.IsNullOrEmpty(line) ? mark : $"{line}  ·  {mark}";

        /// <summary>A "What opens" card: the boss (picture, name, level, a tick when beaten) or the first town, then what it opens and the class book.</summary>
        static void StepCard(VisualElement c, float x, float y, float w, HubStep step)
        {
            var card = Ui.Rect(c, x, y, w, CardH, CardFill, 10, 2.5f, step.Done ? DoneRim : PanelKit.WithAlpha(Palette.PanelBorder, 0.5f));
            var inner = w - 24;
            if (step.Boss != null)
            {
                var m = step.Boss.Monster;
                var art = m.Look?.Art?.FirstOrDefault(Art.Has);
                if (art != null) Ui.Image(card, w / 2, 8, 92, 84, art, 0.5f);
                Ui.Text(card, w / 2, 98, m.Name, 18, Palette.Text, true, 0.5f, 0, inner, align: TextAnchor.UpperCenter);
                Ui.Text(card, w / 2, 122, $"Lv {m.Level}", 15, Palette.TextGold, true, 0.5f, 0);
            }
            else
            {
                var room = Db.Room(Hub.FirstTown);
                var town = room.Name;
                // The town's own picture (its room background), framed like a boss's portrait.
                var bg = room.Background?.FirstOrDefault(Art.Has);
                if (bg != null)
                {
                    var pic = Ui.Image(card, w / 2, 14, w - 84, 76, bg, 0.5f);
                    pic.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
                    Ui.Round(pic, 6);
                    pic.style.overflow = Overflow.Hidden;
                }
                Ui.Text(card, w / 2, 98, "First town", 18, Palette.Text, true, 0.5f, 0, inner, align: TextAnchor.UpperCenter);
                Ui.Text(card, w / 2, 122, town, 15, Palette.TextGold, true, 0.5f, 0);
            }
            Mark(card, w - 22, 22, step.Done);
            Ui.Rect(card, 12, 150, w - 24, 1.5f, PanelKit.WithAlpha(Palette.PanelBorder, 0.6f));

            // The rows stack by their real height: a name that wraps to two lines gets a taller row.
            var rows = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(rows, 12, 160);
            rows.style.width = inner;
            rows.style.flexDirection = FlexDirection.Column;
            card.Add(rows);
            foreach (var f in step.Features)
            {
                var row = Line(rows, inner, IconOf(f.Def), f.Def.Name);
                var body = f.Open ? f.Def.Short : $"{f.Def.Short}\n{f.Lock}";
                Tooltip.Attach(row, f.Def.Name, body);
            }
            if (step.Book != null)
            {
                var book = Db.Item(Books.BookId(step.Book.Id));
                var row = Line(rows, inner, SkillUi.Icon(step.Book), book.Name);
                // The skill's own line, as the spellbook shows it.
                Tooltip.Attach(row, book.Name, step.Book.Description ?? "");
            }
        }

        /// <summary>An icon and a name on one row of a column (the name wraps at the card's width; the row is as tall as its name), hoverable.</summary>
        static VisualElement Line(VisualElement rows, float w, string icon, string text)
        {
            var row = new VisualElement { pickingMode = PickingMode.Position };
            row.style.width = w;
            row.style.minHeight = 30;
            row.style.marginBottom = 4;
            row.style.paddingLeft = 34;
            row.style.justifyContent = Justify.Center;
            Felt.Icon(row, 0, 2, 26, icon);
            var name = Ui.Text(row, 0, 0, text, 15, Palette.Text, true, wrap: w - 34);
            name.style.position = Position.Relative;
            rows.Add(row);
            return row;
        }

        /// <summary>Top-right of a card: a green disc with a drawn tick when beaten; nothing when not.</summary>
        static void Mark(VisualElement card, float cx, float cy, bool done)
        {
            const float size = 28;
            var mark = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(mark, cx - size / 2, cy - size / 2);
            Ui.Size(mark, size, size);
            Ui.Round(mark, size / 2);
            if (done)
            {
                mark.style.backgroundColor = DoneDisc;
                Ui.Border(mark, 2, new Color(0, 0, 0, 0.5f));
                mark.generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    p.strokeColor = Color.white;
                    p.lineWidth = 4f;
                    p.lineCap = LineCap.Round;
                    p.lineJoin = LineJoin.Round;
                    p.BeginPath();
                    p.MoveTo(new Vector2(7, 13.5f));
                    p.LineTo(new Vector2(11.5f, 18.5f));
                    p.LineTo(new Vector2(19.5f, 8.5f));
                    p.Stroke();
                };
            }
            else return; // Not beaten: no mark (an empty ring would read as a checkbox).
            card.Add(mark);
        }
    }
}
