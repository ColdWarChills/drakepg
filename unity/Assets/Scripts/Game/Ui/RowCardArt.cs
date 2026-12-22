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
        static readonly Color Ink = Design.Hex(0x2b1a0c), Cream = Design.Hex(0xfff4dc), Gold = Design.Hex(0xf2b51c),
            Blue = PaperPiece.Fill(0), Red = PaperPiece.Fill(1), Violet = PaperPiece.Fill(2), Leaf = PaperPiece.Fill(3);
        /// <summary>The chain's one colour, wherever a chain shows.</summary>
        public static readonly Color Chain = Design.Hex(0xcf2f74);
        /// <summary>The row cards' colour: a warm gold with a brown rim.</summary>
        public static readonly Color Fill = Design.Hex(0xd9971c), Rim = Design.Hex(0x7a4a08);

        readonly RowCard card;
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

        void Draw(MeshGenerationContext ctx)
        {
            unit = contentRect.width / 100;
            if (unit <= 0) return;
            var p = ctx.painter2D;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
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
