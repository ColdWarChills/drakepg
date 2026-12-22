using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // The name plates of the city's places and the cards that open on them (2026-12-22). Every place he knows has its
    // name on a strip at the lip of its court; one still to buy its price beside it (one press buys it), or the boss whose first
    // win gives it; a lit one the steps taken, the card's own pips, and a price only where his
    // ink is best spent now. The cards: a mask's (ShowMask); an upgrade's three steps; the printer's plates, one of every row
    // card he ever carried; the bell's four curses.
    public sealed partial class MaskClimbRoom
    {
        VisualElement along;
        // What each plate says now, so one is only made again when that changed.
        readonly string[] plateSays = new string[ClimbTown.Places];
        // Its name, gold under the pointer.
        readonly Label[] plateNames = new Label[ClimbTown.Places];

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
                bool seen = SeenNow(place), lit = LitNow(place), mask = ClimbTown.IsMask(place);
                int prize = !lit && mask ? PrizeTier(place) : 0, price = lit ? goal.Price > 0 && goal.At == place ? goal.Price : 0 : prize > 0 ? 0 : P.PlacePrice(place);
                int steps = !lit ? 0 : mask ? P.Mastery[place] : ClimbTown.ThingOf(place) is int s && s >= 0 ? P.Hero[s] : 0;
                bool can = price > 0 && P.Ink >= price;
                string says = seen ? $"{lit} {prize} {prize <= P.Open} {price} {can} {steps}" : "";
                if (plateSays[place] == says) continue;
                plateSays[place] = says;
                h.Tag.Clear();
                if (hover == place) hover = -1;
                if (!seen) continue;
                var colour = PlaceColour(place);
                var plate = new ClimbPlate(h.Tag, 0, 0, 20) { name = "room-name-" + place };
                Hovers(plate, place);
                Click(plate, () => OpenCard(place));
                plateNames[place] = plate.Word(ClimbTown.NameOf(place), 12.5f, lit ? ClimbSkin.Words : ClimbSkin.Quiet);
                if (steps > 0)
                {
                    // The steps taken, the card's own pips.
                    var pips = plate.Room(steps * 10 - 4, 6, 8);
                    for (int i = 0; i < steps; i++)
                    {
                        var pip = new ClimbBox(pips, i * 10, 0, 6, 6, 1) { Plain = true };
                        pip.style.rotate = new Rotate(45);
                        pip.Set(Color.Lerp(colour, Color.white, .15f), Color.clear, 0);
                    }
                    if (prize <= 0) Tooltip.Attach(plate, ClimbTown.NameOf(place), mask ? $"Mastery {steps} of {ClimbGrowth.Steps}" : ClimbGrowth.HeroWords(ClimbTown.ThingOf(place), steps));
                }
                if (prize > 0)
                {
                    var word = plate.Word("Beat " + ShortName(prize), 12.5f, prize <= P.Open ? ClimbSkin.Gold : ClimbSkin.Quiet, 8);
                    word.name = "room-prize-" + place;
                    Tooltip.Attach(plate, ClimbTown.NameOf(place), "The first win over " + ClimbStore.BossName(prize) + " gives this mask.");
                }
                if (price > 0) PlatePrice(plate, place, price, can, lit);
            }
        }

        /// <summary>The price on a plate, a pot and the number: gold when he has it. A press buys the place (a lit place's next step
        /// is bought on its card).</summary>
        void PlatePrice(ClimbPlate plate, int place, int price, bool can, bool lit)
        {
            var b = new VisualElement { name = "room-tag-" + place };
            b.style.flexDirection = FlexDirection.Row;
            b.style.alignItems = Align.Center;
            b.style.height = 20;
            b.style.marginLeft = 9;
            b.style.paddingLeft = 7;
            b.style.paddingRight = 2;
            b.style.borderLeftWidth = 1;
            b.style.borderLeftColor = new Color(1, .90f, .74f, .22f);
            plate.Add(b);
            var colour = can ? ClimbSkin.Gold : ClimbSkin.Quiet;
            new InkPot(plate.Room(14, 14, 0, b), 0, 0, 14).Paint(PotBody, PotLine);
            var number = plate.Word(price.ToString(), 13.5f, colour, 4, b);
            Fonts.Heavy(number);
            string what = lit ? "" : ClimbTown.ThingOf(place) is int t && t >= 0 ? ClimbGrowth.HeroWords(t, 1)
                : ClimbTown.IsShop(place) ? ClimbTown.Words(place) : FirstClause(ClimbBook.LevelWords[place, 0]);
            Tooltip.Attach(b, lit ? ClimbTown.NameOf(place) + ": next step" : "Buy " + ClimbTown.NameOf(place), can ? what : what + $"\n{price - P.Ink} more ink");
            Click(b, () =>
            {
                if (lit) { OpenCard(place); return; }
                if (P.Ink < price || !BuyPlace(place)) { Sfx.Play("denied"); Nudge(b); return; }
                Sfx.Play("coin");
                Refresh();
            });
            b.RegisterCallback<PointerEnterEvent>(_ => number.style.color = Color.Lerp(colour, Color.white, .5f));
            b.RegisterCallback<PointerLeaveEvent>(_ => number.style.color = colour);
        }

        /// <summary>The one way an ink pot looks in the city.</summary>
        static readonly Color PotBody = Design.Hex(0xf4ead6), PotLine = Design.Hex(0x1a2233);

        /// <summary>The curse is not one the picked depth lays on the row anyway.</summary>
        bool TollCounts(int curse) => DepthPicked(tier) < MaskClimb.CurseDepth((ClimbCurse)curse);

        /// <summary>A card's sheet, the bar's own dark card: on the side away from its house, over the bar, clear of the row and
        /// the square.</summary>
        VisualElement CardSheet(int place, float w, float h)
        {
            bool left = TownHouse.Spots[place].Court.x > 640;
            var sheet = card = Ui.Rect(Root, left ? 16 : 1280 - 16 - w, 572 - h, w, h, Color.clear);
            sheet.name = "room-card";
            sheet.pickingMode = PickingMode.Position;
            sheet.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            new ClimbSheet(sheet, w, h, 8);
            return sheet;
        }

        /// <summary>A mask's card in the city: the mask and what it is, one line of what it does; its blocks alone, in pairs and in
        /// threes as they stand in the row, the best size in gold; what it does in a team strike; the way it leads; its mastery with
        /// the next step in words; one button. All its words in a climb are on hover.</summary>
        void ShowMask(int kind)
        {
            bool owned = P.Owns(kind), on = Worn(kind);
            int price = P.MaskPrice(kind), prize = PrizeTier(kind), steps = P.Mastery[kind];
            var tint = ClimbSkin.Of(kind);
            const float W = 340, Pad = 18, Inner = W - 2 * Pad, Cells = 122, Team = 208, Way = 236;
            float Master = Way + (P.CanLead(kind) ? 80 : WayRow + 9);
            float action = Master + (!owned ? 2 : steps < ClimbGrowth.Steps ? 66 : 44), h = action + (owned || price > 0 || prize > 0 ? 56 : 0);
            CardSheet(kind, W, h);
            var face = new ClimbMask(card, 54, 52, 80, kind);
            if (!owned) face.style.opacity = .45f;
            Fonts.Title(Ui.Text(card, 104, 40, Names[kind], 28, tint, false, 0, .5f));
            Ui.Text(card, 105, 66, ClimbBook.JobName(MaskClimb.JobOf[kind]) + (on ? " · worn" : ""), 13.5f, ClimbSkin.Quiet, true, 0, .5f);
            var words = Ui.Text(card, Pad, 96, FirstClause(ClimbBook.LevelWords[kind, 0]), 15, ClimbSkin.Words, false, 0, 0);
            Tooltip.Attach(words, Names[kind] + " in a climb",
                $"{ClimbBook.LevelWords[kind, 0]}\nLv 2 {ClimbBook.LevelNames[kind, 1]}: {ClimbBook.LevelWords[kind, 1]}\nLv 3 {ClimbBook.LevelNames[kind, 2]}: {ClimbBook.LevelWords[kind, 2]}\nLv 4 {ClimbBook.LevelNames[kind, 3]}: {ClimbBook.LevelWords[kind, 3]}");
            BlockCells(kind, Pad, Cells, Inner);
            Ui.Text(card, Pad, Team + 9, "Team strike", 13.5f, ClimbSkin.Gold, true, 0, .5f);
            var answer = Ui.Text(card, Pad + 86, Team + 9, ClimbBook.AnswerWords(kind), 14, ClimbSkin.Words, false, 0, .5f);
            Tooltip.Attach(answer, "Team strike", "When another mask casts a piece with a gold edge, " + Names[kind] + " " + ClimbBook.AnswerWords(kind) + ".");
            WayOn(card, kind, Pad, Way, Inner);
            if (owned)
            {
                Ui.Rect(card, Pad, Master, Inner, 1, new Color(1, .90f, .74f, .18f));
                Ui.Text(card, Pad, Master + 21, "Mastery", 14.5f, ClimbSkin.Words, true, 0, .5f);
                for (int i = 0; i < ClimbGrowth.Steps; i++)
                {
                    var hit = Ui.Rect(card, Pad + 62 + i * 21, Master + 11, 20, 20, Color.clear);
                    hit.name = "room-mastery-" + i;
                    var pip = new ClimbBox(hit, 4, 4, 11, 11, 2) { Plain = true };
                    pip.style.rotate = new Rotate(45);
                    pip.Set(i < steps ? tint : Color.clear, i <= steps ? tint : new Color(tint.r, tint.g, tint.b, .4f), 1.5f);
                    Tooltip.Attach(hit, $"Mastery {i + 1}" + (i < steps ? "" : i == steps ? " (next)" : ""), ClimbGrowth.MasteryWords(kind, i));
                }
                if (steps < ClimbGrowth.Steps)
                {
                    Ui.Text(card, Pad, Master + 45, ClimbGrowth.MasteryWords(kind, steps), 13.5f, ClimbSkin.Quiet, false, 0, .5f);
                    PriceButton(card, W - Pad - 84, Master + 8, 84, 27, P.MasteryPrice(kind), tint, null, "room-master", () => ClimbStore.Master(kind));
                }
                else Ui.Text(card, W - Pad, Master + 21, "All three", 14, tint, true, 1, .5f);
                WearButton(kind, on, W * .5f - 100, action);
            }
            else if (price > 0) PriceButton(card, W * .5f - 100, action, 200, 40, price, tint, "Buy", "room-card-buy", () => ClimbStore.BuyMask(kind));
            else if (prize > 0)
            {
                bool open = prize <= P.Open;
                Fonts.Title(Ui.Text(card, W * .5f, action + 18, "Beat " + ShortName(prize), 19, open ? ClimbSkin.Gold : ClimbSkin.Quiet, false, .5f, .5f));
            }
        }

        /// <summary>One block, two joined, three joined, as they stand in the row; the best size lit with its word, the others quiet.</summary>
        void BlockCells(int kind, float x, float y, float w)
        {
            int best = MaskClimb.BestOf[kind];
            const float Gap = 8, H = 78, BlockW = 27, BlockH = 35.4f;
            float cw = (w - Gap * 2) / 3;
            for (int i = 0; i < 3; i++)
            {
                int n = i + 1;
                bool top = n == best;
                var cell = Ui.Rect(card, x + i * (cw + Gap), y, cw, H, Color.clear);
                cell.name = "room-group-" + n;
                var hole = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(hole, 0, 0);
                Ui.Size(hole, cw, H);
                hole.generateVisualContent += ctx =>
                {
                    ClimbRack.Hole(ctx, new Rect(0, 0, cw, H), 5);
                    if (!top) return;
                    ClimbRack.Glow(ctx, new Vector2(cw * .5f, 27), cw * .5f, 27, new Color(1, .72f, .32f, .5f));
                    var p = ctx.painter2D;
                    p.strokeColor = ClimbSkin.Gold;
                    p.lineWidth = 1.5f;
                    ClimbRack.Outline(p, new Rect(0, 0, cw, H), 5);
                    p.Stroke();
                };
                cell.Add(hole);
                float left = (cw - n * BlockW) * .5f;
                for (int b = 0; b < n; b++)
                {
                    // The row's own block, its edge gold at the best size as it is there.
                    var block = new PaperPiece(cell, left + b * BlockW, 10, BlockW, BlockH, kind);
                    block.Set(kind, b == 0, b == n - 1, top, 2);
                    if (!top) block.style.opacity = .55f;
                }
                string count = n == 1 ? "1 block" : n + " joined";
                Fonts.Heavy(Ui.Text(cell, cw * .5f, 61, top ? "Best: " + count : count, 12.5f, top ? ClimbSkin.Gold : ClimbSkin.Quiet, true, .5f, .5f));
                string groups = best == 1 ? "singles" : best == 2 ? "pairs" : "threes";
                Tooltip.Attach(cell, top ? "Best size" : count, top ? ClimbBook.BestWords(kind) + (best > 1 ? ". The other two masks act too." : ".") : $"Works, but less per block than {groups}.");
            }
        }

        /// <summary>Wear it, take it off, or, with the row full, wait for the place it takes.</summary>
        void WearButton(int kind, bool on, float x, float y)
        {
            bool picking = placing == kind;
            var tint = ClimbSkin.Of(kind);
            var button = Ui.Rect(card, x, y, 200, 40, Color.clear);
            button.name = "room-card-action";
            var box = new ClimbBox(button, 0, 0, 200, 40, 9);
            var word = Ui.Text(button, 100, 20, picking ? "Click a place in the row" : on ? "Take off" : "Wear", picking ? 15 : 19,
                picking ? ClimbSkin.Gold : on ? ClimbSkin.Words : ClimbSkin.On(tint), true, .5f, .5f);
            void Paint(bool hot)
            {
                if (picking) box.Set(new Color(0, 0, 0, .25f), ClimbSkin.Gold, 1.5f);
                else if (on) box.Set(new Color(1, .90f, .74f, hot ? .16f : .05f), new Color(1, .90f, .74f, hot ? .7f : .4f), 1.2f);
                else box.Set(hot ? Color.Lerp(tint, Color.white, .25f) : tint, Color.Lerp(tint, Color.white, .4f), 1.2f);
            }
            Paint(false);
            word.pickingMode = PickingMode.Ignore;
            Click(button, () => Toggle(kind));
            button.RegisterCallback<PointerEnterEvent>(_ => Paint(true));
            button.RegisterCallback<PointerLeaveEvent>(_ => Paint(false));
        }

        void ShowPlace(int place)
        {
            bool lit = P.Lit(place);
            int thing = ClimbTown.ThingOf(place), price = P.PlacePrice(place);
            const float W = 340, Pad = 18, Top = 92, Row = 27, Cell = 40, Gap = 4;
            float body = thing >= 0 ? ClimbGrowth.Steps * Row + 8 : lit && place == ClimbTown.Printer ? 3 * (Cell + Gap) + 30
                : lit && place == ClimbTown.Bell ? ClimbTown.Tolls * CurseLine + 26 : 46;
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
            if (price > 0) PriceButton(card, W * .5f - 100, h - 54, 200, 40, price, colour, "Buy", "room-place-buy", () => BuyPlace(place));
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

        const float CurseLine = 39;

        /// <summary>The bell's curses, a line each: its picture, what it does and what it pays.</summary>
        void Curses(float x, float y, float w)
        {
            int now = P.TollNow;
            const float High = CurseLine - 5;
            for (int i = 0; i < ClimbTown.Tolls; i++)
            {
                int curse = i;
                bool on = now == i, pays = TollCounts(i);
                var c = Ui.Rect(card, x, y + i * CurseLine, w, High, Color.clear);
                c.name = "room-toll-" + i;
                var box = new ClimbBox(c, 0, 0, w, High, 5);
                void Paint(bool hot) => box.Set(on ? new Color(.62f, .16f, .1f, .5f) : new Color(1, .95f, .8f, hot ? .14f : .05f),
                    on ? ClimbSkin.Bad : new Color(1, .95f, .8f, hot ? .5f : .22f), on ? 1.8f : 1);
                Paint(false);
                new RowCardArt(c, 21, High * .5f, 27, (ClimbCurse)i);
                Ui.Text(c, 44, High * .5f, ClimbBook.CurseWords((ClimbCurse)i), 14.5f, pays ? ClimbSkin.Words : ClimbSkin.Quiet, on, 0, .5f);
                Fonts.Heavy(Ui.Text(c, w - 11, High * .5f, $"ink x{ClimbTown.TollPay(i):0.#}", 14, pays ? ClimbSkin.Gold : ClimbSkin.Quiet, true, 1, .5f));
                if (!pays) Tooltip.Attach(c, $"Depth {DepthPicked(tier)} has it already", "");
                Click(c, () =>
                {
                    if (!ClimbStore.PickToll(on ? -1 : curse)) { Sfx.Play("denied"); return; }
                    Sfx.Play(on ? "click" : "stamp", .8f);
                    Refresh();
                });
                c.RegisterCallback<PointerEnterEvent>(_ => Paint(true));
                c.RegisterCallback<PointerLeaveEvent>(_ => Paint(false));
            }
            Ui.Text(card, x + w * .5f, y + ClimbTown.Tolls * CurseLine + 9, now >= 0 ? "Your next runs are cursed." : "Take one along for more ink.", 14,
                now >= 0 ? ClimbSkin.Bad : ClimbSkin.Quiet, now >= 0, .5f, .5f);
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
