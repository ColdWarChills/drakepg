using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// A row card's picture (2026-12-22): what it does to the blocks, drawn with the row's own cut paper blocks, so the card
    /// and the small sign beside the row are one picture. In a 100-wide box, y down; flat colour, an ink edge, nothing else.
    /// </summary>
    internal sealed class RowCardArt : VisualElement
    {
        // Ink lines and cream windows on paper; ivory lines and dark windows on the dark cards.
        static Color Ink => ClimbSkin.Paper ? Design.Hex(0x2b1a0c) : Design.Hex(0xf0e6d0);
        static Color Cream => ClimbSkin.Paper ? Design.Hex(0xfff4dc) : Design.Hex(0x141a26);
        static readonly Color Gold = Design.Hex(0xf2b51c),
            Blue = PaperPiece.Fill(0), Red = PaperPiece.Fill(1), Violet = PaperPiece.Fill(2), Leaf = PaperPiece.Fill(3);
        /// <summary>The chain's one colour, wherever a chain shows.</summary>
        public static readonly Color Chain = Design.Hex(0xcf2f74);
        /// <summary>The same for words and thin rings: lighter on the dark row.</summary>
        public static Color ChainInk => ClimbSkin.Paper ? Chain : Design.Hex(0xff6fae);
        /// <summary>The row cards' colour: a warm gold with a brown rim.</summary>
        public static readonly Color Fill = Design.Hex(0xd9971c), Rim = Design.Hex(0x7a4a08);
        /// <summary>A card at work, and what it is waiting for once that is there.</summary>
        public static readonly Color Shine = Design.Hex(0xffcf52);

        RowCard card;
        /// <summary>The card drawn (the mark on a strong piece changes it).</summary>
        public RowCard Card { set { if (card != value) { card = value; MarkDirtyRepaint(); } } }
        float unit = 1;

        public RowCardArt(VisualElement parent, float cx, float cy, float side, RowCard shown)
        {
            card = shown;
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, cx - side * .5f, cy - side * .5f);
            Ui.Size(this, side, side);
            parent.Add(this);
            generateVisualContent += Draw;
        }

        Vector2 At(float x, float y) => new Vector2(x, y) * unit;

        void Shape(Painter2D p, Color fill, float line, params float[] xy)
        {
            p.BeginPath();
            p.MoveTo(At(xy[0], xy[1]));
            for (int i = 2; i < xy.Length; i += 2) p.LineTo(At(xy[i], xy[i + 1]));
            p.ClosePath();
            p.fillColor = fill;
            p.Fill();
            if (line <= 0) return;
            p.strokeColor = Ink;
            p.lineWidth = line * unit;
            p.Stroke();
        }

        // A block of the row: cut corners, an ink edge, a cream window. Turned by `turn` degrees about its middle.
        void Block(Painter2D p, float cx, float cy, float w, float h, Color fill, float turn = 0, bool window = true, float line = 3.5f)
        {
            float c = Mathf.Min(w, h) * .18f, s = Mathf.Sin(turn * Mathf.Deg2Rad), k = Mathf.Cos(turn * Mathf.Deg2Rad);
            float[] Box(float hw, float hh, float cut)
            {
                var pts = new[] { (-hw + cut, -hh), (hw - cut, -hh), (hw, -hh + cut), (hw, hh - cut), (hw - cut, hh), (-hw + cut, hh), (-hw, hh - cut), (-hw, -hh + cut) };
                var xy = new float[16];
                for (int i = 0; i < 8; i++)
                {
                    xy[2 * i] = cx + pts[i].Item1 * k - pts[i].Item2 * s;
                    xy[2 * i + 1] = cy + pts[i].Item1 * s + pts[i].Item2 * k;
                }
                return xy;
            }
            Shape(p, fill, line, Box(w * .5f, h * .5f, c));
            if (window) Shape(p, Cream, 0, Box(w * .27f, h * .27f, c * .5f));
        }

        void Line(Painter2D p, Color color, float width, params float[] xy)
        {
            p.strokeColor = color;
            p.lineWidth = width * unit;
            p.BeginPath();
            p.MoveTo(At(xy[0], xy[1]));
            for (int i = 2; i < xy.Length; i += 2) p.LineTo(At(xy[i], xy[i + 1]));
            p.Stroke();
        }

        void Ring(Painter2D p, float x, float y, float r, float from, float to, Color color, float width)
        {
            p.strokeColor = color;
            p.lineWidth = width * unit;
            p.BeginPath();
            p.Arc(At(x, y), r * unit, from, to);
            p.Stroke();
        }

        void Disc(Painter2D p, float x, float y, float r, Color fill, float line = 3.5f)
        {
            p.BeginPath();
            p.Arc(At(x, y), r * unit, 0, 360);
            p.ClosePath();
            p.fillColor = fill;
            p.Fill();
            if (line <= 0) return;
            p.strokeColor = Ink;
            p.lineWidth = line * unit;
            p.Stroke();
        }

        void Star(Painter2D p, float x, float y, float r, Color fill, float line = 3)
        {
            var xy = new List<float>();
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45 * Mathf.Deg2Rad, d = i % 2 == 0 ? r : r * .38f;
                xy.Add(x + Mathf.Sin(a) * d);
                xy.Add(y - Mathf.Cos(a) * d);
            }
            Shape(p, fill, line, xy.ToArray());
        }

        // A curse's picture in place of a card's (the signs beside the row, the masks room).
        readonly ClimbCurse? curse;
        public RowCardArt(VisualElement parent, float cx, float cy, float side, ClimbCurse shown) : this(parent, cx, cy, side, RowCard.Sandwich) => curse = shown;

        void DrawCurse(Painter2D p)
        {
            var ice = Design.Hex(0x9fd3f2);
            switch (curse)
            {
                case ClimbCurse.Frozen:
                    Block(p, 50, 50, 72, 84, ice, 0, false, 4);
                    foreach (float a in new[] { 0f, 60f, 120f })
                    {
                        float x = Mathf.Cos(a * Mathf.Deg2Rad) * 27, y = Mathf.Sin(a * Mathf.Deg2Rad) * 27;
                        Line(p, Ink, 5, 50 - x, 50 - y, 50 + x, 50 + y);
                    }
                    break;
                case ClimbCurse.Blind:
                    // A shut eye.
                    Line(p, Ink, 7, 12, 40, 30, 57, 50, 63, 70, 57, 88, 40);
                    foreach (var (x, y, u, v) in new[] { (22f, 52f, 12f, 66f), (40f, 62f, 35f, 80f), (60f, 62f, 65f, 80f), (78f, 52f, 88f, 66f) }) Line(p, Ink, 6, x, y, u, v);
                    break;
                case ClimbCurse.HardDoors:
                    // Three red floors, one on the other.
                    for (int i = 0; i < 3; i++) Shape(p, Design.Hex(0xb3261e), 4, 8 + 13 * i, 90 - 26 * i, 8 + 13 * i, 68 - 26 * i, 92 - 13 * i, 68 - 26 * i, 92 - 13 * i, 90 - 26 * i);
                    break;
                default:
                    // A row with its end cut off.
                    Block(p, 20, 50, 28, 46, Blue, 0, false, 3.5f);
                    Block(p, 50, 50, 28, 46, Red, 0, false, 3.5f);
                    Block(p, 82, 50, 26, 46, Color.Lerp(Cream, Ink, .25f), 0, false, 2);
                    Line(p, Chain, 7, 68, 24, 96, 76);
                    Line(p, Chain, 7, 96, 24, 68, 76);
                    break;
            }
        }

        void Draw(MeshGenerationContext ctx)
        {
            unit = contentRect.width / 100;
            if (unit <= 0) return;
            var p = ctx.painter2D;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            if (curse != null) { DrawCurse(p); return; }
            switch (card)
            {
                case RowCard.Sandwich:
                    // One between two of a kind.
                    Block(p, 20, 50, 32, 62, Blue, -4);
                    Block(p, 80, 50, 32, 62, Blue, 4);
                    Block(p, 50, 50, 28, 46, Red, 0);
                    break;
                case RowCard.LongPieces:
                    // Four joined into one.
                    Block(p, 50, 50, 94, 46, Red, 0, false);
                    for (int i = 0; i < 4; i++) Block(p, 15.5f + 23 * i, 50, 24, 24, Cream, 0, false, 0);
                    foreach (float x in new[] { 27f, 50f, 73f }) Line(p, Ink, 2.5f, x, 32, x, 68);
                    break;
                case RowCard.Ripen:
                    // A block grown ripe: a leaf on top, a shine on its side.
                    Disc(p, 50, 58, 33, Red);
                    Shape(p, Leaf, 3.5f, 52, 26, 62, 8, 84, 10, 74, 26);
                    Line(p, Ink, 5, 50, 30, 47, 14);
                    Ring(p, 50, 58, 22, 190, 250, Cream, 6);
                    break;
                case RowCard.Refill:
                    // A block dropping into the row.
                    foreach (var (x, c) in new[] { (18f, Blue), (82f, Red) }) Block(p, x, 74, 28, 38, c, 0, false, 3);
                    Block(p, 50, 34, 30, 40, Violet, 0, true, 4);
                    Shape(p, Chain, 3.5f, 38, 66, 62, 66, 50, 88);
                    foreach (float x in new[] { 40f, 60f }) Line(p, Ink, 3.5f, x, 2, x, 9);
                    break;
                case RowCard.Echo:
                    Block(p, 30, 52, 40, 58, Violet);
                    Ring(p, 40, 52, 28, -48, 48, Violet, 7);
                    Ring(p, 40, 52, 42, -46, 46, Color.Lerp(Violet, Cream, .35f), 6);
                    Ring(p, 40, 52, 55, -42, 42, Color.Lerp(Violet, Cream, .6f), 5);
                    break;
                case RowCard.Gold:
                    Block(p, 46, 56, 56, 70, Gold);
                    Star(p, 76, 24, 21, Cream);
                    Star(p, 20, 82, 11, Cream, 2.5f);
                    break;
                case RowCard.SecondLife:
                    // Out, and round back into the row.
                    Block(p, 50, 66, 40, 50, Leaf);
                    Ring(p, 50, 44, 36, 180, 335, Ink, 9);
                    Ring(p, 50, 44, 36, 180, 335, Cream, 3.5f);
                    Shape(p, Cream, 3.5f, 72, 40, 96, 40, 84, 60);
                    break;
                case RowCard.BothBarrels:
                    foreach (var (y, c) in new[] { (32f, Blue), (70f, Red) })
                        Shape(p, c, 3.5f, 6, y - 10, 56, y - 10, 56, y - 23, 94, y, 56, y + 23, 56, y + 10, 6, y + 10);
                    break;
                case RowCard.FullSet:
                    Line(p, Ink, 5, 50, 26, 24, 72, 76, 72, 50, 26);
                    Block(p, 50, 26, 38, 38, Blue, 0, true, 3);
                    Block(p, 24, 74, 38, 38, Red, 0, true, 3);
                    Block(p, 76, 74, 38, 38, Violet, 0, true, 3);
                    break;
                case RowCard.Stitches:
                    Block(p, 50, 50, 70, 78, Color.Lerp(Leaf, Cream, .15f), 0, false);
                    Line(p, Ink, 4.5f, 30, 78, 46, 58, 44, 44, 68, 22);
                    foreach (var (x, y) in new[] { (36f, 70f), (45f, 52f), (55f, 34f) }) Line(p, Cream, 5, x - 10, y - 8, x + 10, y + 8);
                    break;
                case RowCard.Knot:
                    foreach (var (w, c) in new[] { (15f, Ink), (8.5f, Chain) })
                    {
                        Ring(p, 36, 50, 24, 0, 360, c, w);
                        Ring(p, 64, 50, 24, 0, 360, c, w);
                    }
                    // The first ring's near side again, over the second: linked.
                    Ring(p, 36, 50, 24, -70, 10, Ink, 15);
                    Ring(p, 36, 50, 24, -76, 16, Chain, 8.5f);
                    break;
                case RowCard.Domino:
                    Block(p, 80, 50, 18, 66, Violet, 0, false, 3);
                    Block(p, 57, 53, 18, 66, Red, 18, false, 3);
                    Block(p, 29, 62, 18, 66, Blue, 42, false, 3);
                    break;
                case RowCard.Twins:
                    // Two alike falling side by side.
                    foreach (float x in new[] { 29f, 71f })
                    {
                        Block(p, x, 60, 36, 54, Blue);
                        Line(p, Ink, 3.5f, x - 9, 10, x - 9, 22);
                        Line(p, Ink, 3.5f, x + 9, 10, x + 9, 22);
                    }
                    break;
                case RowCard.Loner:
                    // One between two of another mask, a star over it.
                    Block(p, 16, 68, 24, 40, Violet, 0, false, 3);
                    Block(p, 84, 68, 24, 40, Violet, 0, false, 3);
                    Block(p, 50, 62, 34, 56, Red, 0, true, 4);
                    Star(p, 50, 17, 16, Gold);
                    break;
                case RowCard.Packed:
                {
                    // Nine blocks, no gap, out of a full box.
                    int n = 0;
                    foreach (var c in new[] { Blue, Red, Violet, Violet, Blue, Red, Red, Violet, Blue })
                    {
                        Block(p, 20 + 30 * (n % 3), 20 + 30 * (n / 3), 27, 27, c, 0, false, 3);
                        n++;
                    }
                    break;
                }
                case RowCard.Afterglow:
                    // Gold blocks out of the big one.
                    foreach (var (x, y, t) in new[] { (20f, 72f, -16f), (50f, 80f, 0f), (80f, 72f, 16f) }) Block(p, x, y, 26, 34, Gold, t, true, 3);
                    foreach (var (x, y, c) in new[] { (50f, 22f, Blue), (35f, 42f, Red), (65f, 42f, Violet) }) Disc(p, x, y, 14, c);
                    break;
                case RowCard.Boomerang:
                    Shape(p, Leaf, 4, 14, 84, 22, 30, 50, 8, 84, 16, 88, 28, 58, 30, 42, 44, 32, 84);
                    Block(p, 72, 70, 32, 42, Leaf);
                    break;
                case RowCard.Grudge:
                    // A cracked mask's block, struck.
                    Block(p, 44, 58, 50, 62, Red, -6);
                    Line(p, Ink, 4.5f, 34, 30, 44, 46, 36, 58, 48, 84);
                    Shape(p, Gold, 3.5f, 68, 6, 74, 22, 92, 20, 80, 33, 92, 46, 75, 42, 66, 56, 63, 40, 46, 36, 62, 27);
                    break;
                case RowCard.Trophies:
                    // A gold cup.
                    Ring(p, 28, 34, 14, 90, 270, Ink, 8);
                    Ring(p, 72, 34, 14, -90, 90, Ink, 8);
                    Shape(p, Gold, 4, 24, 12, 76, 12, 72, 46, 58, 62, 42, 62, 28, 46);
                    Shape(p, Gold, 4, 44, 62, 56, 62, 58, 78, 42, 78);
                    Shape(p, Ink, 0, 28, 78, 72, 78, 76, 92, 24, 92);
                    break;
                case RowCard.Ladder:
                {
                    // One, two, three: steps of blocks.
                    int step = 0;
                    foreach (var c in new[] { Blue, Red, Violet })
                    {
                        for (int i = 0; i <= step; i++) Block(p, 20 + 30 * step, 80 - 27 * i, 27, 25, step == 2 ? Gold : c, 0, false, 3);
                        step++;
                    }
                    break;
                }
                case RowCard.Split:
                    // One shot that parts in two.
                    foreach (var (w, c) in new[] { (15f, Ink), (8f, Blue) })
                    {
                        Line(p, c, w, 8, 50, 42, 50);
                        Line(p, c, w, 42, 50, 78, 22);
                        Line(p, c, w, 42, 50, 78, 78);
                    }
                    Star(p, 42, 50, 17, Gold);
                    Disc(p, 82, 19, 12, Red);
                    Disc(p, 82, 81, 12, Red);
                    break;
                case RowCard.Hungry:
                {
                    // Two small eyes over a mouth as wide as the face, all teeth.
                    Color dark = ClimbSkin.Paper ? Ink : Cream, light = ClimbSkin.Paper ? Cream : Ink;
                    Disc(p, 50, 50, 40, Red, 4);
                    var mouth = new List<float>();
                    for (int i = 0; i <= 14; i++)
                    {
                        float a = i * Mathf.PI / 14;
                        mouth.Add(50 + Mathf.Cos(a) * 32);
                        mouth.Add(46 + Mathf.Sin(a) * 34);
                    }
                    Shape(p, dark, 0, mouth.ToArray());
                    for (int i = 0; i < 4; i++) Shape(p, light, 0, 20 + i * 15.5f, 47, 33.5f + i * 15.5f, 47, 26.75f + i * 15.5f, 60);
                    Shape(p, light, 0, 31, 70, 42, 70, 36.5f, 60);
                    Shape(p, light, 0, 44, 77.5f, 56, 77.5f, 50, 62);
                    Shape(p, light, 0, 58, 70, 69, 70, 63.5f, 60);
                    Disc(p, 36, 28, 7.5f, light, 0);
                    Disc(p, 64, 28, 7.5f, light, 0);
                    Disc(p, 38, 30, 3.5f, dark, 0);
                    Disc(p, 62, 30, 3.5f, dark, 0);
                    break;
                }
                case RowCard.Finish:
                    // The last of its leaps bursts.
                    foreach (var (w, c) in new[] { (12f, Ink), (6f, Violet) }) Line(p, c, w, 6, 78, 20, 58, 32, 76, 46, 54);
                    Disc(p, 20, 58, 6, Cream, 3);
                    Disc(p, 32, 76, 6, Cream, 3);
                    Star(p, 66, 38, 34, Gold, 4);
                    Disc(p, 66, 38, 8, Cream, 3);
                    break;
                default: // Set table: three pieces of three.
                {
                    int row = 0;
                    foreach (var c in new[] { Blue, Red, Violet })
                    {
                        float y = 20 + 30 * row++;
                        Block(p, 50, y, 88, 24, c, 0, false, 3);
                        Line(p, Ink, 2.5f, 35, y - 10, 35, y + 10);
                        Line(p, Ink, 2.5f, 65, y - 10, 65, y + 10);
                    }
                    break;
                }
            }
        }
    }
}
