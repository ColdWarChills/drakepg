using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // What hangs on the town's places and the cards of those that are no mask's (2026-12-22). On a ruin: its price, or the
    // pennant of the boss whose first win gives the mask; on a lit place: its steps taken as small lamps, an ink pot on the
    // one step his ink is best spent on now, the printer's card and the bell's curse. The cards: an upgrade's three steps; the printer's plates, one of
    // every row card he ever carried; the bell's four curses. What goes along on the next run stands beside the Climb sign.
    public sealed partial class MaskClimbRoom
    {
        VisualElement along;

        static Color PlaceColour(int place) => ClimbTown.IsMask(place) ? ClimbSkin.Of(place) : Color.Lerp(Design.Hex(TownHouse.Spots[place].Light), Color.white, .15f);

        static bool BuyPlace(int place) => ClimbTown.IsMask(place) ? ClimbStore.BuyMask(place)
            : ClimbTown.ThingOf(place) is int t && t >= 0 ? ClimbStore.HeroStep(t) : ClimbStore.LightPlace(place);

        void RefreshTownTags()
        {
            var goal = P.Goal(true);
            foreach (var h in houses)
            {
                if (h?.Tag == null) continue;
                int place = h.Place;
                var tag = h.Tag;
                tag.Clear();
                if (!SeenNow(place)) continue;
                var colour = PlaceColour(place);
                if (!LitNow(place))
                {
                    int prize = ClimbTown.IsMask(place) ? PrizeTier(place) : 0, price = P.PlacePrice(place);
                    if (prize > 0)
                    {
                        var pen = new Pennant(tag, -15, -30, prize, 1) { name = "room-prize-" + place };
                        pen.style.opacity = prize <= P.Open ? 1 : .6f;
                        Tooltip.Attach(pen, "Win " + ClimbStore.BossName(prize), "Its first win gives the " + ClimbTown.NameOf(place) + " mask.");
                        Click(pen, () => OpenCard(place));
                    }
                    else if (price > 0)
                    {
                        var b = PriceButton(tag, -40, -13, 80, 26, price, colour, null, "room-tag-" + place, () => BuyPlace(place), false);
                        string what = ClimbTown.ThingOf(place) is int t && t >= 0 ? ClimbGrowth.HeroWords(t, 1)
                            : ClimbTown.IsShop(place) ? ClimbTown.Words(place) : FirstClause(ClimbBook.LevelWords[place, 0]);
                        Tooltip.Attach(b, ClimbTown.NameOf(place), P.Ink >= price ? what : what + $"\n{price - P.Ink} more ink");
                    }
                    continue;
                }
                int steps = ClimbTown.IsMask(place) ? P.Mastery[place] : ClimbTown.ThingOf(place) is int s && s >= 0 ? P.Hero[s] : 0;
                bool ready = goal.Price > 0 && goal.At == place;
                float x = -(steps * 12 + (ready ? 20 : 0)) * .5f;
                for (int i = 0; i < steps; i++, x += 12)
                {
                    new ClimbBox(tag, x, -7, 12, 12, 6) { Plain = true }.Set(new Color(colour.r, colour.g, colour.b, .3f), Color.clear, 0);
                    new ClimbBox(tag, x + 2.5f, -4.5f, 7, 7, 3.5f) { Plain = true }.Set(Color.Lerp(colour, Color.white, .35f), Design.Hex(0x120d06, .7f), 1);
                }
                if (ready) new InkPot(tag, x + 2, -11, 18).Paint(Design.Hex(0xf4ead6), Design.Hex(0x1a2233));
                if (place == ClimbTown.Printer && P.PrintNow >= 0) new RowCardArt(tag, 0, -6, 34, (RowCard)P.PrintNow);
                if (place == ClimbTown.Bell && P.TollNow >= 0) new RowCardArt(tag, 0, -6, 34, (ClimbCurse)P.TollNow);
            }
        }

        /// <summary>The card the next run starts with and the curse it takes along, beside the Climb sign.</summary>
        void RefreshAlong()
        {
            if (!Town) return;
            if (along == null)
            {
                along = Ui.Rect(Root, Sign.x + 90, Sign.y - 18, 84, 36, Color.clear);
                along.pickingMode = PickingMode.Ignore;
            }
            along.Clear();
            float x = 0;
            VisualElement Chip(int place, Color line)
            {
                var chip = Ui.Rect(along, x, 0, 36, 36, Color.clear);
                chip.name = "room-along-" + place;
                new ClimbBox(chip, 0, 0, 36, 36, 6).Set(new Color(Cream.r, Cream.g, Cream.b, .85f), line, 1.6f);
                Click(chip, () => OpenCard(place));
                x += 42;
                return chip;
            }
            if (P.PrintNow is int print && print >= 0)
            {
                var chip = Chip(ClimbTown.Printer, RowCardArt.Fill);
                new RowCardArt(chip, 18, 18, 28, (RowCard)print);
                Tooltip.Attach(chip, "Starts with " + RowCards.Names[print], RowCards.Words((RowCard)print, 1));
            }
            if (P.TollNow is int toll && toll >= 0)
            {
                bool counts = TollCounts(toll);
                var chip = Chip(ClimbTown.Bell, counts ? ClimbSkin.Bad : Graphite);
                new RowCardArt(chip, 18, 18, 28, (ClimbCurse)toll);
                chip.style.opacity = counts ? 1 : .5f;
                Tooltip.Attach(chip, counts ? $"Ink x{ClimbTown.TollPay(toll):0.#}" : $"Depth {DepthPicked(tier)} has it already", ClimbBook.CurseWords((ClimbCurse)toll) + ".");
            }
        }

        /// <summary>The curse is not one the picked depth lays on the row anyway.</summary>
        bool TollCounts(int curse) => DepthPicked(tier) < MaskClimb.CurseDepth((ClimbCurse)curse);

        /// <summary>A card's sheet: in the town always at the bottom right, clear of the row, the houses and the Climb sign
        /// (at the left for a house that stands there); on paper beside its stand.</summary>
        VisualElement CardSheet(int place, float w, float h)
        {
            var spot = TownHouse.Spots[place];
            bool under = spot.Feet.x + spot.Wide * .5f > 1280 - 14 - w;
            var sheet = card = Ui.Rect(Root, under ? 14 : 1280 - 14 - w, 720 - 14 - h, w, h, Color.clear);
            sheet.name = "room-card";
            sheet.pickingMode = PickingMode.Position;
            sheet.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            var ink = inkNow.Ink;
            new ClimbBox(sheet, 0, 0, w, h, 14).Set(Cream, new Color(ink.r, ink.g, ink.b, .8f), 2);
            return sheet;
        }

        void ShowPlace(int place)
        {
            bool lit = P.Lit(place);
            int thing = ClimbTown.ThingOf(place), price = P.PlacePrice(place);
            const float W = 340, Pad = 18, Top = 92, Row = 27, Cell = 40, Gap = 4;
            float body = thing >= 0 ? ClimbGrowth.Steps * Row + 8 : lit && place == ClimbTown.Printer ? 3 * (Cell + Gap) + 30
                : lit && place == ClimbTown.Bell ? 122 : 46;
            float h = Top + body + (price > 0 ? 56 : 8);
            CardSheet(place, W, h);
            var ink = inkNow.Ink;
            var colour = PlaceColour(place);
            TownHouse.Picture(card, 52, 48, 76, place, lit);
            Fonts.Title(Ui.Text(card, 100, lit && place == ClimbTown.Printer ? 38 : 48, ClimbTown.NameOf(place), 27, colour, false, 0, .5f));
            if (thing >= 0)
            {
                int steps = P.Hero[thing];
                for (int i = 0; i < ClimbGrowth.Steps; i++)
                {
                    bool taken = i < steps, next = i == steps;
                    float y = Top + 4 + i * Row;
                    var pip = new ClimbBox(card, Pad + 4, y + 5, 11, 11, 2) { Plain = true };
                    pip.style.rotate = new Rotate(45);
                    pip.Set(taken ? colour : Color.clear, taken || next ? colour : new Color(ink.r, ink.g, ink.b, .4f), 1.5f);
                    Ui.Text(card, Pad + 28, y + 11, ClimbGrowth.HeroWords(thing, i + 1), 15, taken ? ink : next ? colour : Graphite, next, 0, .5f);
                }
            }
            else if (lit && place == ClimbTown.Printer) Plates(Pad, Top, Cell, Gap);
            else if (lit && place == ClimbTown.Bell) Curses(Pad, Top, W - 2 * Pad);
            else Ui.Text(card, Pad, Top + 2, ClimbTown.Words(place), 15.5f, ink, false, 0, 0, W - 2 * Pad);
            if (price > 0) PriceButton(card, W * .5f - 100, h - 54, 200, 40, price, colour, lit ? "Buy" : "Rebuild", "room-place-buy", () => BuyPlace(place));
        }

        /// <summary>The printer's plates: a card he has carried in colour (a click puts it on the press or takes it off), any
        /// other dark with how it gets here.</summary>
        void Plates(float x, float y, float cell, float gap)
        {
            Ui.Text(card, 100, 62, $"{P.PlateCount} of {RowCards.Count} plates", 14, Graphite, false, 0, .5f);
            int now = P.PrintNow;
            for (int i = 0; i < RowCards.Count; i++)
            {
                int plate = i;
                var which = (RowCard)i;
                bool has = P.HasPlate(which), on = now == i;
                var c = Ui.Rect(card, x + i % 7 * (cell + gap), y + i / 7 * (cell + gap), cell, cell, Color.clear);
                c.name = "room-plate-" + i;
                var box = new ClimbBox(c, 0, 0, cell, cell, 6);
                void Paint(bool hot) => box.Set(on ? new Color(RowCardArt.Fill.r, RowCardArt.Fill.g, RowCardArt.Fill.b, .4f) : new Color(1, .95f, .8f, has ? hot ? .16f : .07f : .02f),
                    on ? RowCardArt.Fill : new Color(1, .95f, .8f, has ? .45f : .14f), on ? 2.4f : 1.2f);
                Paint(false);
                var art = new RowCardArt(c, cell * .5f, cell * .5f, cell * .78f, which);
                if (!has) art.style.opacity = .18f;
                Tooltip.Attach(c, has ? RowCards.Names[i] : P.Found(which) ? "Carry it once" : RowCards.FeatWords(which), has ? RowCards.Words(which, 1) : "");
                Click(c, () =>
                {
                    if (!has || !ClimbStore.PickPrint(on ? -1 : plate)) { Sfx.Play("denied"); Nudge(c); return; }
                    Sfx.Play(on ? "click" : "stamp");
                    Refresh();
                });
                if (!has) continue;
                c.RegisterCallback<PointerEnterEvent>(_ => Paint(true));
                c.RegisterCallback<PointerLeaveEvent>(_ => Paint(false));
            }
            string words = now >= 0 ? "Your next run starts with " + RowCards.Names[now] + "." : P.PlateCount > 0 ? "Pick the card your next run starts with." : "A run leaves a plate of each card it carries.";
            Ui.Text(card, 170, y + 3 * (cell + gap) + 11, words, 14, now >= 0 ? ClimbSkin.Gold : inkNow.Ink, now >= 0, .5f, .5f);
        }

        void Curses(float x, float y, float w)
        {
            int now = P.TollNow;
            const float Cell = 64;
            float gap = (w - Cell * ClimbTown.Tolls) / (ClimbTown.Tolls - 1);
            for (int i = 0; i < ClimbTown.Tolls; i++)
            {
                int curse = i;
                bool on = now == i;
                var c = Ui.Rect(card, x + i * (Cell + gap), y, Cell, Cell, Color.clear);
                c.name = "room-toll-" + i;
                var box = new ClimbBox(c, 0, 0, Cell, Cell, 8);
                void Paint(bool hot) => box.Set(on ? new Color(.62f, .16f, .1f, .5f) : new Color(1, .95f, .8f, hot ? .14f : .06f), on ? ClimbSkin.Bad : new Color(1, .95f, .8f, .4f), on ? 2.4f : 1.2f);
                Paint(false);
                new RowCardArt(c, Cell * .5f, Cell * .5f, Cell * .74f, (ClimbCurse)i);
                Fonts.Heavy(Ui.Text(card, x + i * (Cell + gap) + Cell * .5f, y + Cell + 13, $"ink x{ClimbTown.TollPay(i):0.#}", 14, TollCounts(i) ? ClimbSkin.Gold : Graphite, true, .5f, .5f));
                Tooltip.Attach(c, ClimbBook.CurseWords((ClimbCurse)i) + ".", TollCounts(i) ? $"Every climb pays x{ClimbTown.TollPay(i):0.#} ink" : $"Depth {DepthPicked(tier)} has it already");
                Click(c, () =>
                {
                    if (!ClimbStore.PickToll(on ? -1 : curse)) { Sfx.Play("denied"); return; }
                    Sfx.Play(on ? "click" : "stamp", .8f);
                    Refresh();
                });
                c.RegisterCallback<PointerEnterEvent>(_ => Paint(true));
                c.RegisterCallback<PointerLeaveEvent>(_ => Paint(false));
            }
            Ui.Text(card, x + w * .5f, y + Cell + 38, now >= 0 ? ClimbBook.CurseWords((ClimbCurse)now) + "." : "Take one along for more ink.", 14,
                now >= 0 ? ClimbSkin.Bad : inkNow.Ink, now >= 0, .5f, .5f, w, align: TextAnchor.MiddleCenter);
        }

        // --- For the driver ---

        /// <summary>How alive a place looks now, 0 (a ruin) to 1; how far out of the dark.</summary>
        public float LitShown(int place) => houses[place]?.Lit ?? 0;
        public float SeenShown(int place) => houses[place]?.Seen ?? 0;
        public int CardShown => shown;
        public void Over(int place) => hover = place;
        public bool Light(int place) { bool done = BuyPlace(place); Refresh(); return done; }
        public bool Press(int card) { bool done = ClimbStore.PickPrint(card); Refresh(); return done; }
        public bool Toll(int curse) { bool done = ClimbStore.PickToll(curse); Refresh(); return done; }
    }
}
