using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// A hero's tree (2026-12-24, his "maybe have their trees and builds ... I'd make like 5-10 levels"): ten levels, one over the other
    /// along its trunk. What he has reached is cut out of paper in his colour, with a pair of boughs more for every level; what is
    /// still to come is its pale shape behind. It grows by one when he is given a level. Only his own level and the next one have their number, and as long as
    /// he is under it the one the next fight is made for, at which a small flag says "Enough for fight 5"; all others are knots, whose number is there under the pointer.
    /// </summary>
    internal sealed class RoadTree : VisualElement
    {
        public const int Levels = Drakepg.Rules.RoadGains.Levels;
        /// <summary>Its middle and the heights of its levels, the first one lowest, px from its upper left.</summary>
        public const float Mid = 220, Wide = 440, High = 316;
        public static readonly float[] Y = { 288, 249, 185, 156, 129, 102, 76, 50, 26, 3 };
        const float Root = 306;

        /// <summary>`mark`: the level the next fight is made for, from 0. As long as he has not reached it, it is red like the fight's number.</summary>
        readonly int kind, mark;
        readonly Color bark, leaf, dark;
        /// <summary>What is still to come; the rim of its numbers.</summary>
        public static readonly Color Pale = Design.Hex(0xd9c89e), PaleRim = Design.Hex(0xa8946c);
        readonly Label[] numbers = new Label[Levels];
        /// <summary>So many levels are grown: between two whole numbers one is just growing.</summary>
        float grown;
        int aim;
        float drawn = -1;
        /// <summary>The level the pointer is on, from 0 (-1: none).</summary>
        int under = -1;
        /// <summary>The flag at the fight's level.</summary>
        readonly VisualElement flag;
        /// <summary>He is not there yet.</summary>
        bool Wants => flag != null && aim <= mark;
        bool blank;
        /// <summary>His two skills have not come yet: the plate that says when lies on that knot (RoadPage).</summary>
        public bool Blank { set { if (blank == value) return; blank = value; Say(); MarkDirtyRepaint(); } }

        public RoadTree(VisualElement parent, float x, float y, int kind, int level, int mark)
        {
            this.kind = kind;
            this.mark = mark;
            var own = RoadCut.Of(kind);
            // Stone's own colour is the bark's, Frost's block is as pale as the card: both take a little of the other one's.
            leaf = kind == 6 ? Design.Hex(0x9a8c64) : kind == 5 ? Design.Hex(0x6fb4dc) : kind == 8 ? Design.Hex(0xc4483a) : PaperPiece.Fill(kind);
            dark = Color.Lerp(leaf, own, .75f);
            bark = Color.Lerp(own, Design.Hex(0x3b2417), .52f);
            grown = aim = level;
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, x, y);
            Ui.Size(this, Wide, High);
            parent.Add(this);
            generateVisualContent += Draw;
            for (int i = 0; i < Levels; i++)
            {
                numbers[i] = RoadCut.Word(this, Bend(Y[i]), Y[i] - .5f, (i + 1).ToString(), 13, RoadCut.Faint, .5f, false, true);
                numbers[i].usageHints = UsageHints.DynamicTransform;
            }
            if (mark >= 0 && mark < Levels)
            {
                var at = Flag(mark);
                flag = RoadCut.Part(this, at.x, at.y - FlagHigh * .5f, FlagWide, FlagHigh + 4, ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, FlagWide, FlagHigh, 4), 2, .4f));
                RoadCut.Fit(RoadCut.Word(flag, FlagWide * .5f, FlagHigh * .5f - .5f, $"Enough for fight {mark + 1}", 15, RoadCut.Under, .5f, false, true), FlagWide - 6, 15);
            }
            Say();
        }

        const float FlagWide = 138, FlagHigh = 21;
        /// <summary>The middle of the flag's left edge: right of its knot, clear of the two cards that hang at the third level, and at the fourth as well.</summary>
        static Vector2 Flag(int i) => i == 2 ? new Vector2(Mid + 18, 237) : i == 3 ? new Vector2(Mid + 25, 134) : new Vector2(Bend(Y[i]) + 24, Y[i]);

        public int Level => aim;
        /// <summary>The pointer is on this level's number (-1: on none).</summary>
        public void Point(int i) { if (under == i) return; under = i; Say(); MarkDirtyRepaint(); }
        /// <summary>He has this level now: it grows to it.</summary>
        public void Grow(int level) { aim = level; Say(); }

        /// <summary>The trunk sways a little.</summary>
        public static float Bend(float y) => Mid + 3.4f * Mathf.Sin((Root - y) * .031f);
        static float Half(float y) => Mathf.Lerp(8.4f, 2.6f, Mathf.Clamp01((Root - y) / (Root - 8)));
        /// <summary>How far level `i` (from 0) has grown, 0 to 1.</summary>
        float Has(int i) => Mathf.Clamp01(grown - i);
        static float Over(float u) { const float s = 1.9f; u -= 1; return u * u * ((s + 1) * u + s) + 1; }

        /// <summary>This level has its number.</summary>
        bool Told(int i) => (i == aim - 1 || i == aim || i == mark && Wants || i == under) && !(blank && i == Drakepg.Rules.RoadGains.PickAt);

        void Say()
        {
            for (int i = 0; i < Levels; i++)
            {
                bool has = Has(i) > .5f, now = i == aim - 1;
                numbers[i].style.display = Told(i) ? DisplayStyle.Flex : DisplayStyle.None;
                numbers[i].style.color = has ? RoadCut.Cream : i == mark ? RoadCut.Under : RoadCut.Faint;
                numbers[i].style.fontSize = now || i == under ? 16 : 13;
            }
            if (flag != null) flag.style.display = Wants ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Step(float dt)
        {
            if (grown != aim) { grown = Mathf.MoveTowards(grown, aim, dt * 2.8f * Mathf.Max(1, Mathf.Abs(aim - grown))); Say(); }
            if (Mathf.Abs(grown - drawn) > .001f) { drawn = grown; MarkDirtyRepaint(); }
        }

        // --- Boughs ---

        struct Bough { public Vector2 From, Way; public float Long; public int Leaves; public float Size; }

        /// <summary>What grows on either side of a level: nothing at the third, there the two cards hang; on the left of the second his round block.</summary>
        static IEnumerable<(Bough b, int side)> Boughs(int i)
        {
            if (i == 2) yield break;
            float y = Y[i];
            for (int side = -1; side <= 1; side += 2)
            {
                if (i == 1 && side < 0) continue;
                var b = new Bough { From = new Vector2(Bend(y), y) };
                float up, lon;
                // Over the left one hangs his round block.
                if (i == 0) { up = side < 0 ? 6 : 24; lon = 44; b.Leaves = 1; b.Size = 24; }
                // Clear of the card over it.
                else if (i == 1) { up = 9; lon = 52; b.Leaves = 2; b.Size = 22; }
                else if (i == Levels - 1) { up = 36; lon = 14; b.Leaves = 1; b.Size = 18; }
                else
                {
                    // The crown: widest at its foot, over the two cards, round at the top.
                    float u = (i - 3) / 5f;
                    up = Mathf.Lerp(46, 33, u);
                    lon = i == 3 ? 128 : Mathf.Lerp(158, 52, u);
                    b.Leaves = Mathf.RoundToInt(lon / 27);
                    b.Size = Mathf.Lerp(26, 20, u);
                }
                // Not quite the same on both sides.
                lon *= side < 0 ? .94f : 1.04f;
                b.Long = lon;
                float a = up * Mathf.Deg2Rad;
                b.Way = new Vector2(side * Mathf.Cos(a), -Mathf.Sin(a));
                yield return (b, side);
            }
        }

        /// <summary>A place on a bough, 0 to 1: it bends down a little on its way out.</summary>
        static Vector2 On(Bough b, float u) => b.From + b.Way * (b.Long * u) + new Vector2(0, b.Long * .13f * u * u);

        static void Leaf(Painter2D p, Vector2 at, float turn, float size, Color upper, Color lower, Color line)
        {
            Vector2 d = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)), n = new Vector2(-d.y, d.x), tip = at + d * size;
            for (int s = -1; s <= 1; s += 2)
            {
                p.fillColor = s < 0 ? upper : lower;
                p.BeginPath();
                p.MoveTo(at);
                p.BezierCurveTo(at + d * (size * .28f) + n * (s * size * .40f), at + d * (size * .70f) + n * (s * size * .34f), tip);
                p.ClosePath();
                p.Fill();
            }
            if (line.a <= 0) return;
            p.strokeColor = line;
            p.lineWidth = 1.1f;
            p.BeginPath();
            p.MoveTo(at);
            p.LineTo(at + d * (size * .82f));
            p.Stroke();
        }

        /// <summary>The leaves of a bough, the outermost at its tip: where, which way, how big.</summary>
        static IEnumerable<(Vector2 at, float turn, float size, float u)> Leaves(Bough b, int side)
        {
            for (int k = 0; k < b.Leaves; k++)
            {
                float u = b.Leaves == 1 ? 1 : Mathf.Lerp(.34f, 1, k / (b.Leaves - 1f));
                Vector2 at = On(b, u), way = (On(b, u) - On(b, u - .05f)).normalized;
                float along = Mathf.Atan2(way.y, way.x), off = k == b.Leaves - 1 ? 0 : (k % 2 == 0 ? -1 : 1) * side * 52 * Mathf.Deg2Rad;
                yield return (at, along + off, b.Size * (k == b.Leaves - 1 ? 1.1f : 1), u);
            }
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            // The ground it stands on.
            var hill = new Vector2[25];
            for (int i = 0; i < hill.Length; i++) { float a = Mathf.PI * (1 + i / (hill.Length - 1f)); hill[i] = new Vector2(Mid + 118 * Mathf.Cos(a), Root + 7 + 13 * Mathf.Sin(a)); }
            RoadCut.Fill(ctx, hill, Design.Hex(0xc9b283));
            RoadCut.Line(ctx, Design.Hex(0xeedfb9), 1.4f, Array.FindAll(hill, q => q.y < Root + 5));

            // What is still to come, all in one pale colour: one calm shape, wherever its leaves lie over each other.
            float top = Top();
            if (grown < Levels)
            {
                for (int i = Levels - 1; i >= 0; i--)
                {
                    if (Has(i) >= 1) continue;
                    foreach (var (b, side) in Boughs(i))
                    {
                        p.strokeColor = Pale;
                        p.lineWidth = Mathf.Lerp(3.6f, 2f, i / 9f);
                        p.BeginPath();
                        p.MoveTo(b.From);
                        for (int k = 1; k <= 8; k++) p.LineTo(On(b, k / 8f));
                        p.Stroke();
                        foreach (var (at, turn, size, _) in Leaves(b, side)) Leaf(p, at, turn, size, Pale, Pale, Color.clear);
                    }
                }
                Trunk(p, Y[Levels - 1], Vector2.zero, Pale);
            }

            // What he has, out of paper: first its shade, then boughs from the top down, then the trunk over them.
            for (int pass = 0; pass < 2; pass++)
            {
                var off = pass == 0 ? new Vector2(1.2f, 3.4f) : Vector2.zero;
                var shade = new Color(.16f, .09f, .03f, .26f);
                for (int i = Levels - 1; i >= 0; i--)
                {
                    float has = Has(i);
                    if (has <= 0) continue;
                    foreach (var (b, side) in Boughs(i))
                    {
                        float far = Mathf.Clamp01(has * 1.5f), wide = Mathf.Lerp(4.6f, 2.2f, i / 9f);
                        Color c = pass == 0 ? shade : bark;
                        // Thin at its tip: three strokes, one after the other.
                        for (int part = 0; part < 3; part++)
                        {
                            float a = part / 3f * far, z = (part + 1) / 3f * far;
                            p.strokeColor = c;
                            p.lineWidth = wide * (1 - .28f * part);
                            p.BeginPath();
                            p.MoveTo(On(b, a) + off);
                            p.LineTo(On(b, (a + z) * .5f) + off);
                            p.LineTo(On(b, z) + off);
                            p.Stroke();
                        }
                        foreach (var (at, turn, size, u) in Leaves(b, side))
                        {
                            float open = Mathf.Clamp01((has * 1.5f - u * .9f) / .5f);
                            if (open <= 0) continue;
                            float s = size * Over(open);
                            if (pass == 0) Leaf(p, at + off, turn, s, shade, shade, Color.clear);
                            else Leaf(p, at, turn, s, Color.Lerp(leaf, Color.white, .16f), dark, new Color(dark.r * .7f, dark.g * .7f, dark.b * .7f, .55f));
                        }
                    }
                }
                Trunk(p, top, off, pass == 0 ? shade : bark);
            }
            // The light along its left side.
            p.strokeColor = Color.Lerp(bark, leaf, .62f);
            p.lineWidth = 1.8f;
            p.BeginPath();
            bool begun = false;
            for (float y = Root - 4; y >= top; y -= 6)
            {
                var q = new Vector2(Bend(y) - Half(y) * .55f, y);
                if (begun) p.LineTo(q); else p.MoveTo(q);
                begun = true;
            }
            p.Stroke();

            if (Wants) RoadCut.Line(ctx, PaleRim, 2, new Vector2(Bend(Y[mark]), Y[mark]), Flag(mark) + new Vector2(3, 0));
            for (int i = 0; i < Levels; i++) Knot(ctx, i);
        }

        /// <summary>How high it has grown.</summary>
        float Top()
        {
            int i = Mathf.Clamp(Mathf.FloorToInt(grown), 0, Levels);
            float from = i == 0 ? Root : Y[i - 1], to = Y[Mathf.Min(i, Levels - 1)];
            return i >= Levels ? Y[Levels - 1] : Mathf.Lerp(from, to, grown - i);
        }

        static void Trunk(Painter2D p, float top, Vector2 off, Color c)
        {
            p.fillColor = c;
            p.BeginPath();
            // Its foot spreads on the ground.
            p.MoveTo(new Vector2(Bend(Root) - 19, Root + 2) + off);
            p.LineTo(new Vector2(Bend(Root) - 9.5f, Root - 9) + off);
            for (float y = Root - 14; y > top; y -= 6) p.LineTo(new Vector2(Bend(y) - Half(y), y) + off);
            p.LineTo(new Vector2(Bend(top), top - 3) + off);
            for (float y = Mathf.Ceil((top - Root + 14) / 6) * 6 + Root - 14; y < Root - 13; y += 6) if (y > top) p.LineTo(new Vector2(Bend(y) + Half(y), y) + off);
            p.LineTo(new Vector2(Bend(Root) + 9.5f, Root - 9) + off);
            p.LineTo(new Vector2(Bend(Root) + 19, Root + 2) + off);
            p.ClosePath();
            p.Fill();
        }

        void Knot(MeshGenerationContext ctx, int i)
        {
            var at = new Vector2(Bend(Y[i]), Y[i]);
            float has = Has(i);
            bool now = i == aim - 1, told = Told(i);
            float r = now ? 13.5f : told ? 10.5f : 6;
            if (has < .5f)
            {
                float big = i == under ? 13 : told ? 10.5f : 5.5f;
                RoadCut.Fill(ctx, RoadCut.Circle(at, big, 32), i == under ? Design.Hex(0xfdf4da) : Design.Hex(0xefe2c1));
                RoadCut.Rim(ctx, RoadCut.Circle(at, big, 32), i == mark ? RoadCut.Under : PaleRim, i == mark ? 2 : 1.4f);
                return;
            }
            r *= Over(Mathf.Clamp01((has - .5f) * 2));
            RoadCut.Fill(ctx, RoadCut.Circle(at + new Vector2(.6f, 2.4f), r, 40), new Color(.16f, .09f, .03f, .5f));
            RoadCut.Fill(ctx, RoadCut.Circle(at, r, 40), now ? RoadCut.Of(kind) : bark);
            RoadCut.Rim(ctx, RoadCut.Circle(at, r, 40), now ? RoadCut.Cream : Color.Lerp(bark, leaf, .7f), now ? 2.2f : 1.3f);
        }
    }
}
