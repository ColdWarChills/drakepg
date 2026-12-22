using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // A mask's card in the masks room (2026-12-21) and the tags on the stands. The card: the mask, its name and one line
    // of what it does; its three group sizes as blocks (1, 2, 3 joined) with the best one marked; its three mastery steps
    // as pips with the next step's price; one button (Buy, Wear, Take off). Every other word is on hover. The stands: a
    // mask not owned shows on its stand either its price (an ink pot and the number: bright when the ink is there, dimmed
    // with what is missing when not; one click buys it) or the pennant of the climb whose first win gives it, in that
    // climb's banner colour with its numeral; a worn mask's stand shows three pips with its place in the row filled.
    public sealed partial class MaskClimbRoom
    {
        readonly VisualElement[] standTags = new VisualElement[Kinds];

        void MakeTags()
        {
            for (int k = 0; k < Kinds; k++)
            {
                var s = stands[k];
                // On the stand's column, a little above its foot: every stand has one spot for its sign.
                var tag = standTags[k] = new VisualElement { name = "room-tag-box-" + k, pickingMode = PickingMode.Ignore };
                tag.style.position = Position.Absolute;
                tag.style.left = s.Feet.x;
                tag.style.top = s.Feet.y - 44 * s.Scale;
                Root.Add(tag);
            }
        }

        void RefreshTags()
        {
            if (Town) { RefreshTownTags(); return; }
            bool priced = false;
            for (int k = 0; k < Kinds; k++)
            {
                int kind = k;
                var tag = standTags[k];
                tag.Clear();
                bool owned = P.Owns(k);
                int at = SlotOf(k);
                if (owned && at >= 0)
                {
                    // Its place in the row, as the row stands from left to right (worn[2], worn[1], worn[0]).
                    for (int i = 0; i < 3; i++)
                    {
                        bool mine = 2 - i == at;
                        var pip = new ClimbBox(tag, -21 + i * 14 - 4.5f, -4.5f, 9, 9, 4.5f);
                        var dark = ClimbSkin.Of(k);
                        pip.Set(mine ? dark : new Color(Cream.r, Cream.g, Cream.b, .8f), mine ? dark : new Color(dark.r, dark.g, dark.b, .6f), 1.5f);
                    }
                }
                else if (!owned && PrizeTier(k) > 0)
                {
                    int t = PrizeTier(k);
                    var pen = new Pennant(tag, -15, -22, t, 1);
                    pen.name = "room-prize-" + k;
                    pen.style.opacity = t <= P.Open ? 1 : .6f;
                    Tooltip.Attach(pen, "Win " + ClimbStore.BossName(t), "Its first win gives the " + Names[k] + " mask.");
                    Click(pen, () => OpenCard(kind));
                }
                else if (!owned)
                {
                    int price = P.MaskPrice(k);
                    // They all cost the same: with too little ink one price says it for all.
                    if (price <= 0 || priced && P.Ink < price) continue;
                    priced = true;
                    var b = PriceButton(tag, -40, -13, 80, 26, price, ClimbSkin.Of(k), null, "room-tag-" + k, () => ClimbStore.BuyMask(kind));
                    Tooltip.Attach(b, "Buy " + Names[k], P.Ink >= price ? "" : $"{price - P.Ink} more ink");
                }
            }
        }

        /// <summary>A small swallowtail pennant on a pole in a climb's banner colour, its numeral on it: the climb whose
        /// first win gives the mask.</summary>
        sealed class Pennant : VisualElement
        {
            readonly Color fill, line;

            public Pennant(VisualElement parent, float x, float y, int t, float scale)
            {
                var inks = MaskClimbScreen.InksOf(t);
                fill = inks.Accent;
                line = inks.Ink;
                pickingMode = PickingMode.Position;
                Ui.Place(this, x, y);
                Ui.Size(this, 30 * scale, 40 * scale);
                parent.Add(this);
                generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    float k = scale;
                    p.fillColor = fill;
                    p.strokeColor = line;
                    p.lineWidth = 1.5f;
                    p.lineJoin = LineJoin.Round;
                    p.BeginPath();
                    p.MoveTo(new Vector2(3, 3) * k);
                    p.LineTo(new Vector2(28, 3) * k);
                    p.LineTo(new Vector2(28, 37) * k);
                    p.LineTo(new Vector2(15.5f, 29) * k);
                    p.LineTo(new Vector2(3, 37) * k);
                    p.ClosePath();
                    p.Fill();
                    p.Stroke();
                    // The pole across its top, as the tower's banners hang.
                    p.lineWidth = 2.5f;
                    p.lineCap = LineCap.Round;
                    p.BeginPath();
                    p.MoveTo(new Vector2(0, 2.5f) * k);
                    p.LineTo(new Vector2(31, 2.5f) * k);
                    p.Stroke();
                };
                var n = Ui.Text(this, 15.5f * scale, 17 * scale, Numerals[t - 1], 15 * scale, Cream, false, .5f, .5f);
                Fonts.Title(n);
                n.pickingMode = PickingMode.Ignore;
            }
        }

        // --- The card ---

        /// <summary>The first clause of a mask's words (to the first full stop, semicolon or colon): the card's one line. A colon
        /// after a word or two only names what follows ("Hits chill: ..."), so it does not end one.</summary>
        static string FirstClause(string words)
        {
            int cut = words.IndexOfAny(new[] { '.', ';', ':' }, Mathf.Min(12, words.Length));
            return cut > 0 ? words.Substring(0, cut) + "." : words;
        }

        void CloseCard()
        {
            card?.RemoveFromHierarchy();
            card = null;
            shown = -1;
            if (placing >= 0) CancelPlacing();
        }

        /// <summary>A click on a stand, a worn mask or the fire: its card, with a page turn when it is a new one.</summary>
        void OpenCard(int kind)
        {
            if (kind != shown) Sfx.Once("page");
            if (placing >= 0 && placing != kind) placing = -1;
            ShowCard(kind);
            RefreshRow();
        }

        void ShowCard(int kind)
        {
            card?.RemoveFromHierarchy();
            card = null;
            shown = kind;
            if (kind == CampCard) { ShowCamp(); return; }
            if (kind < 0) return;
            if (kind >= Kinds) { ShowPlace(kind); return; }
            if (Town) { ShowMask(kind); return; }
            bool owned = P.Owns(kind), on = Worn(kind);
            int price = P.MaskPrice(kind), prize = PrizeTier(kind);
            var ink = inkNow.Ink;
            var dark = ClimbSkin.Of(kind);
            const float W = 340, Pad = 18;
            string effect = FirstClause(ClimbBook.LevelWords[kind, 0]);
            float answerY = 92 + 18 + 8;
            float groupsY = answerY + 18 + 12;
            float wayY = groupsY + 64;
            float masteryY = wayY + WayRow + 4;
            float actionY = masteryY + (owned ? 62 : 0);
            float h = actionY + (owned || price > 0 || prize > 0 ? 54 : 8);
            PaperSheet(kind, on, W, h);
            // The mask, its name, its job.
            var face = new ClimbMask(card, 52, 48, 72, kind);
            if (!owned) face.style.opacity = .4f;
            var name = Ui.Text(card, 98, 34, Names[kind], 28, dark, false, 0, .5f);
            Fonts.Title(name);
            var job = ClimbGlyphs.JobChip(card, 99, 58, kind, "", 20, owned ? 1 : .55f);
            Tooltip.Attach(job, ClimbBook.JobName(MaskClimb.JobOf[kind]), "");
            if (on)
            {
                // Its place in the row: the same three pips as on its stand.
                for (int i = 0; i < 3; i++)
                {
                    bool mine = 2 - i == SlotOf(kind);
                    new ClimbBox(card, 130 + i * 13, 63, 9, 9, 4.5f).Set(mine ? dark : Color.clear, mine ? dark : new Color(dark.r, dark.g, dark.b, .5f), 1.5f);
                }
            }
            // One line: what it does. All of it, and its four in-climb levels, on hover.
            var words = Ui.Text(card, Pad, 92, effect, 14, Color.Lerp(ink, Graphite, .35f), false, 0, 0);
            Tooltip.Attach(words, Names[kind] + " in a climb",
                $"{ClimbBook.LevelWords[kind, 0]}\nLv 2 {ClimbBook.LevelNames[kind, 1]}: {ClimbBook.LevelWords[kind, 1]}\nLv 3 {ClimbBook.LevelNames[kind, 2]}: {ClimbBook.LevelWords[kind, 2]}\nLv 4 {ClimbBook.LevelNames[kind, 3]}: {ClimbBook.LevelWords[kind, 3]}");
            // Its answer when another mask casts a gold piece: a joined piece of nobody's colour with the row's gold edge, and
            // what it does then.
            var plain = new Color(ink.r, ink.g, ink.b, .5f);
            new ClimbBox(card, Pad, answerY + 1, 36, 17, 4).Set(Cream, Design.Hex(0xd99a1c), 2.5f);
            for (int i = 0; i < 2; i++) new ClimbBox(card, Pad + 6 + i * 14, answerY + 5, 10, 9, 2).Set(Color.clear, plain, 1.5f);
            var answer = Ui.Text(card, Pad + 46, answerY, ClimbBook.AnswerWords(kind), 14, dark, true, 0, 0);
            Tooltip.Attach(answer, "Team strike", "When another mask casts a piece with a gold edge, " + Names[kind] + " " + ClimbBook.AnswerWords(kind) + ".");
            Groups(card, kind, Pad, groupsY, W - 2 * Pad, owned);
            WayOn(card, kind, Pad, wayY, W - 2 * Pad);
            if (owned) MasteryRow(card, kind, Pad, masteryY, W - 2 * Pad);
            // The one button.
            if (!owned && price > 0)
                PriceButton(card, W * .5f - 100, actionY, 200, 40, price, dark, "Buy", "room-card-buy", () => ClimbStore.BuyMask(kind));
            else if (!owned && prize > 0)
            {
                var pen = new Pennant(card, W * .5f - 96, actionY - 2, prize, 1);
                Tooltip.Attach(pen, "Win " + ClimbStore.BossName(prize), "");
                var boss = Ui.Text(card, W * .5f - 58, actionY + 18, "Win " + ClimbStore.BossName(prize), 19, MaskClimbScreen.InksOf(prize).Ink, false, 0, .5f);
                Fonts.Title(boss);
            }
            else if (owned)
            {
                bool picking = placing == kind;
                var button = Ui.Rect(card, W * .5f - 100, actionY, 200, 40, Color.clear);
                button.name = "room-card-action";
                var box = new ClimbBox(button, 0, 0, 200, 40, 9);
                var accent = inkNow.Accent;
                Color Fill(bool hot) => picking ? new Color(Cream.r, Cream.g, Cream.b, 0) : on ? (hot ? Color.Lerp(Cream, dark, .12f) : Cream) : hot ? Color.Lerp(dark, Color.black, .25f) : dark;
                Color Line() => picking ? accent : on ? new Color(dark.r, dark.g, dark.b, .8f) : ink;
                box.Set(Fill(false), Line(), picking ? 3 : 2);
                string text = picking ? "Click a place in the row" : on ? "Take off" : "Wear";
                Ui.Text(button, 100, 20, text, picking ? 15 : 19, picking ? Color.Lerp(accent, Color.black, .3f) : on ? dark : Cream, true, .5f, .5f);
                Click(button, () => Toggle(kind));
                button.RegisterCallback<PointerEnterEvent>(_ => box.Set(Fill(true), Line(), picking ? 3 : 2));
                button.RegisterCallback<PointerLeaveEvent>(_ => box.Set(Fill(false), Line(), picking ? 3 : 2));
            }
        }

        /// <summary>The card beside its stand on paper, never over the row: from the right of it right of the row, any other left.</summary>
        void PaperSheet(int kind, bool on, float w, float h)
        {
            var ink = inkNow.Ink;
            Vector2 at = on ? wornAt[SlotOf(kind)] : stands[kind].Top;
            float leftmost = wornAt[2].x - wornSide * .62f - 18, rightmost = wornAt[0].x + wornSide * .62f + 18;
            float left = at.x > rowFeet.x + 1 ? rightmost + (on ? 30 : 0) : leftmost - w - (on ? 30 : 0);
            left = Mathf.Clamp(left, 14, 1280 - w - 14);
            card = Ui.Rect(Root, left, Mathf.Clamp(at.y - 90, 14, 720 - h - 14), w, h, Color.clear);
            card.name = "room-card";
            card.pickingMode = PickingMode.Position;
            card.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            new ClimbBox(card, 5, 6, w, h, 14).Set(new Color(ink.r, ink.g, ink.b, .16f), Color.clear, 0);
            new ClimbBox(card, 0, 0, w, h, 14).Set(Cream, new Color(ink.r, ink.g, ink.b, .8f), 2);
        }

        /// <summary>Its three group sizes: 1, 2 and 3 blocks of its colour joined, the best one in a frame with a star.</summary>
        void Groups(VisualElement card, int kind, float x, float y, float w, bool owned)
        {
            int best = MaskClimb.BestOf[kind];
            var dark = ClimbSkin.Of(kind);
            var tint = Design.Hex(Tints[kind]);
            var ink = inkNow.Ink;
            float gap = 8, cw = (w - gap * 2) / 3, ch = 52;
            for (int i = 0; i < 3; i++)
            {
                int n = i + 1;
                bool top = n == best;
                var cell = Ui.Rect(card, x + i * (cw + gap), y, cw, ch, Color.clear);
                cell.name = "room-group-" + n;
                var frame = new ClimbBox(cell, 0, 0, cw, ch, 9);
                frame.Set(top ? new Color(tint.r, tint.g, tint.b, .28f) : new Color(ink.r, ink.g, ink.b, .04f),
                    top ? dark : new Color(ink.r, ink.g, ink.b, .2f), top ? 2 : 1);
                float a = top ? 1 : .45f;
                // The blocks, joined as the row joins a group.
                const float B = 17, G = 3;
                float bw = n * B + (n - 1) * G, bx = (cw - bw) * .5f, by = 9;
                if (n > 1) new ClimbBox(cell, bx + 4, by + B * .5f - 3, bw - 8, 6, 2).Set(new Color(dark.r, dark.g, dark.b, a), Color.clear, 0);
                for (int b = 0; b < n; b++)
                    new ClimbBox(cell, bx + b * (B + G), by, B, B, 4).Set(new Color(tint.r, tint.g, tint.b, a), new Color(dark.r, dark.g, dark.b, a), 1.5f);
                var size = Ui.Text(cell, cw * .5f, 40, "x" + n, 14, top ? dark : new Color(Graphite.r, Graphite.g, Graphite.b, .6f), true, .5f, .5f);
                Fonts.Heavy(size);
                if (top)
                {
                    // A gold star in the corner: its best.
                    var star = new VisualElement { pickingMode = PickingMode.Ignore };
                    star.style.position = Position.Absolute;
                    star.style.left = cw - 19;
                    star.style.top = 3;
                    star.style.width = star.style.height = 16;
                    star.style.backgroundImage = new StyleBackground(ClimbGlyphs.Of(ClimbGlyphs.Glyph.Spark));
                    star.style.unityBackgroundImageTintColor = Design.Hex(0xd99a1c);
                    cell.Add(star);
                }
                string groups = best == 1 ? "singles" : best == 2 ? "pairs" : "threes";
                Tooltip.Attach(cell, top ? "Best: x" + n : "x" + n, top ? ClimbBook.BestWords(kind) + (best > 1 ? ". The other two masks act too." : ".") : $"Works, but less per block than {groups}.");
                if (!owned) cell.style.opacity = .75f;
            }
        }

        /// <summary>Its three mastery steps as diamonds (filled when taken), the next one's price on its button.</summary>
        void MasteryRow(VisualElement card, int kind, float x, float y, float w)
        {
            int steps = P.Mastery[kind];
            var ink = inkNow.Ink;
            var dark = ClimbSkin.Of(kind);
            Ui.Rect(card, x, y, w, 1.5f, new Color(ink.r, ink.g, ink.b, .2f));
            for (int s = 0; s < ClimbGrowth.Steps; s++)
            {
                bool taken = s < steps, next = s == steps;
                var hit = Ui.Rect(card, x + 4 + s * 30, y + 10, 26, 26, Color.clear);
                hit.name = "room-mastery-" + s;
                var pip = new ClimbBox(hit, 6, 6, 14, 14, 2);
                pip.style.rotate = new Rotate(new Angle(45, AngleUnit.Degree));
                pip.Set(taken ? dark : next ? new Color(dark.r, dark.g, dark.b, .12f) : Color.clear,
                    taken ? dark : new Color(ink.r, ink.g, ink.b, next ? .8f : .4f), 1.5f);
                Tooltip.Attach(hit, $"Mastery {s + 1}" + (taken ? "" : next ? " (next)" : ""), ClimbGrowth.MasteryWords(kind, s));
            }
            if (steps < ClimbGrowth.Steps)
            {
                var b = PriceButton(card, x + w - 110, y + 10, 110, 28, P.MasteryPrice(kind), dark, null, "room-master", () => ClimbStore.Master(kind));
                Tooltip.Attach(b, $"Mastery {steps + 1}", ClimbGrowth.MasteryWords(kind, steps));
            }
            else Ui.Text(card, x + w, y + 24, "Mastered", 15, dark, true, 1, .5f);
        }
    }
}
