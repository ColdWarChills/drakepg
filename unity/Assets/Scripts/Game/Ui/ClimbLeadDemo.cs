using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    /// <summary>
    /// A way to lead, played on six small blocks in a loop (2026-12-22): what the row does under that leader, seen before a
    /// word of it is read. Drawn flat, 420 x 96; it stands still when nothing moves in it.
    /// </summary>
    internal sealed class ClimbLeadDemo : VisualElement
    {
        const float W = 420, H = 96, B = 46, Step = 52, Top = 40;
        readonly int kind;
        float clock;
        Painter2D p;
        MeshGenerationContext ctx;

        public ClimbLeadDemo(VisualElement parent, float cx, float y, int shown)
        {
            kind = shown;
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, cx - W * .5f, y);
            Ui.Size(this, W, H);
            parent.Add(this);
            generateVisualContent += c => { ctx = c; p = c.painter2D; Play(); };
            schedule.Execute(t => { clock += Mathf.Min(.05f, t.deltaTime / 1000f); MarkDirtyRepaint(); }).Every(16);
        }

        static float Seg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Ease(float u) => u * u * (3 - 2 * u);
        static float Pop(float u) => u <= 0 || u >= 1 ? 0 : Mathf.Sin(u * Mathf.PI);
        // The six blocks stand in the middle of the box.
        static float X(float slot) => (W - 6 * Step) * .5f + slot * Step + 3;

        static Color Of(int k) => Color.Lerp(PaperPiece.Fill(k), Color.white, .1f);

        void Rect(float x, float y, float w, float h, float r, Color fill, Color line = default, float width = 0)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) * .5f);
            p.BeginPath();
            p.MoveTo(new Vector2(x + r, y));
            p.ArcTo(new Vector2(x + w, y), new Vector2(x + w, y + h), r);
            p.ArcTo(new Vector2(x + w, y + h), new Vector2(x, y + h), r);
            p.ArcTo(new Vector2(x, y + h), new Vector2(x, y), r);
            p.ArcTo(new Vector2(x, y), new Vector2(x + w, y), r);
            p.ClosePath();
            if (fill.a > 0) { p.fillColor = fill; p.Fill(); }
            if (width > 0) { p.strokeColor = line; p.lineWidth = width; p.Stroke(); }
        }

        /// <summary>One block of `k` at a slot (fractions between), `n` joined, lit by `glow`, `a` seen.</summary>
        void Block(float slot, int k, int n = 1, float a = 1, float glow = 0, float lift = 0, float size = 1)
        {
            var c = Color.Lerp(Of(k), Color.white, glow * .7f);
            c.a = a;
            float w = n * Step - 6, x = X(slot), y = Top - lift;
            float cx = x + w * .5f, cy = y + B * .5f;
            w *= size;
            float h = B * size;
            if (glow > 0) Rect(cx - w * .5f - 7 * glow, cy - h * .5f - 7 * glow, w + 14 * glow, h + 14 * glow, 10, new Color(c.r, c.g, c.b, .3f * glow * a));
            if (a <= 0) return;
            if (!PaperPiece.Painted(k)) { Rect(cx - w * .5f, cy - h * .5f, w, h, 5, c, new Color(0, 0, 0, .55f * a), 1.5f); return; }
            // The mask's own painting on every block of it, one frame round the whole piece.
            float l = cx - w * .5f, t = cy - h * .5f, one = w / n;
            for (int i = 0; i < n; i++) Picture(k, new UnityEngine.Rect(l + i * one, t, one, h), a);
            if (glow > 0) Rect(l, t, w, h, 3, new Color(1, 1, 1, .55f * glow * a));
            for (int i = 1; i < n; i++) Stroke(new Color(0, 0, 0, .55f * a), 1.2f, new Vector2(l + i * one, t + 1), new Vector2(l + i * one, t + h - 1));
            var edge = Color.Lerp(ClimbSkin.Of(k), Color.white, .25f + .6f * glow);
            Rect(l, t, w, h, 3, default, new Color(edge.r, edge.g, edge.b, a), 2);
        }

        // The middle of a block's painting: the face.
        void Picture(int k, UnityEngine.Rect box, float a)
        {
            var art = Art.Get(PaperPiece.Key(k));
            var tex = art.texture;
            var from = art.textureRect;
            float wide = from.width * .92f, high = Mathf.Min(from.height * .92f, wide * box.height / box.width);
            float x0 = from.center.x - wide * .5f, y0 = from.center.y - high * .5f;
            var mesh = ctx.Allocate(4, 6, tex);
            var region = mesh.uvRegion;
            void Put(float x, float y, float u, float v) => mesh.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ),
                uv = region.min + Vector2.Scale(new Vector2(u / tex.width, v / tex.height), region.size), tint = new Color(1, 1, 1, a) });
            Put(box.xMin, box.yMin, x0, y0 + high);
            Put(box.xMax, box.yMin, x0 + wide, y0 + high);
            Put(box.xMax, box.yMax, x0 + wide, y0);
            Put(box.xMin, box.yMax, x0, y0);
            foreach (ushort i in new ushort[] { 0, 1, 2, 0, 2, 3 }) mesh.SetNextIndex(i);
        }

        void Spark(Vector2 at, float r, Color c)
        {
            p.fillColor = new Color(c.r, c.g, c.b, .35f * c.a);
            p.BeginPath(); p.Arc(at, r * 2, 0, 360); p.Fill();
            p.fillColor = c;
            p.BeginPath(); p.Arc(at, r, 0, 360); p.Fill();
        }

        void Stroke(Color c, float width, params Vector2[] pts)
        {
            p.strokeColor = c;
            p.lineWidth = width;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(pts[0]);
            for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
            p.Stroke();
        }

        // A ring closing on a block: the click.
        void Tap(float slot, float u, int n = 1)
        {
            if (u <= 0 || u >= 1) return;
            p.strokeColor = new Color(1, 1, 1, 1 - u);
            p.lineWidth = 3;
            p.BeginPath();
            p.Arc(new Vector2(X(slot) + (n * Step - 6) * .5f, Top + B * .5f), 12 + 26 * u, 0, 360);
            p.Stroke();
        }

        void Play()
        {
            float t = clock % 3.2f;
            switch (kind)
            {
                case Bow:
                {
                    // Five of one colour close up into one long piece, which goes off.
                    float close = Ease(Seg(t, .3f, 1.2f)), cast = Seg(t, 1.9f, 2.4f), back = 1 - Seg(t, 2.1f, 2.4f);
                    if (close < 1)
                        for (int i = 0; i < 5; i++) Block(i * Mathf.Lerp(1.12f, 1, close) - .3f * (1 - close), Bow);
                    else Block(0, Bow, 5, back, Pop(Seg(t, 1.2f, 1.6f)) * .7f + cast);
                    Tap(0, Seg(t, 1.75f, 2.1f), 5);
                    break;
                }
                case Fire:
                {
                    int[] row = { Fire, Bow, Dead, Fire, Bow };
                    float[] at = { .6f, 1.05f, 1.5f, 1.95f, 2.4f };
                    for (int i = 0; i < 5; i++)
                    {
                        float u = Seg(t, at[i], at[i] + .3f);
                        Block(i + .5f, row[i], 1, 1 - Seg(t, at[i] + .15f, at[i] + .35f), u, 0, 1 + (.12f + .1f * i) * Pop(u));
                    }
                    Tap(.5f, Seg(t, .4f, .75f));
                    if (t > .6f && t < 2.5f) Spark(new Vector2(X(.5f + (t - .6f) / .45f) + B * .5f, Top + B + 7), 4, Design.Hex(0xffc060));
                    break;
                }
                case Dead:
                {
                    // A monster falls and its block flies into the row.
                    Block(1, Bow); Block(2, Fire);
                    float die = Seg(t, .7f, 1.0f), fly = Ease(Seg(t, .9f, 1.7f));
                    var foe = new Vector2(X(5) + 20, 18);
                    p.fillColor = new Color(.92f, .36f, .3f, 1 - die);
                    p.BeginPath(); p.Arc(foe, 14 * (1 + .5f * die), 0, 360); p.Fill();
                    if (fly > 0)
                    {
                        var to = new Vector2(X(3), Top);
                        var from = foe - new Vector2(B * .5f, B * .5f);
                        float x = Mathf.Lerp(from.x, to.x, fly), y = Mathf.Lerp(from.y, to.y, fly) - 26 * Pop(fly);
                        if (fly < 1) Block((x - X(0)) / Step, Fire, 1, 1, 0, Top - y);
                        else Block(2, Fire, 2, 1, Pop(Seg(t, 1.7f, 2.1f)));
                    }
                    break;
                }
                case Thorn:
                {
                    int n = t < 1.0f ? 1 : t < 2.0f ? 2 : 3;
                    float turn = (t % 1.0f);
                    Block(0, Bow); Block(1, Thorn, n, 1, Pop(Seg(t, n - 1, n - .7f)) * (n > 1 ? 1 : 0)); Block(1 + n, Fire);
                    if (n < 3)
                    {
                        var at = new Vector2(X(1 + n) - 3, Top - 10);
                        p.strokeColor = new Color(1, 1, 1, .25f); p.lineWidth = 3;
                        p.BeginPath(); p.Arc(at, 9, 0, 360); p.Stroke();
                        p.strokeColor = Design.Hex(0x9fe86a);
                        p.BeginPath(); p.Arc(at, 9, -90, -90 + 360 * turn); p.Stroke();
                    }
                    break;
                }
                case Storm:
                {
                    // A block is lifted over two others and set beside its own.
                    float up = Ease(Seg(t, .4f, .7f)), go = Ease(Seg(t, .7f, 1.4f)), down = Ease(Seg(t, 1.4f, 1.6f));
                    bool set = t >= 1.6f;
                    Block(0, Storm);
                    Block(1 + go, Fire); Block(2 + go, Bow);
                    if (set) Block(0, Storm, 2, 1, Pop(Seg(t, 1.6f, 2.1f)));
                    else Block(Mathf.Lerp(3, 1, go), Storm, 1, 1, .3f * up, 26 * (up - down));
                    break;
                }
                case Frost:
                {
                    // A pair goes off, freezes, thaws, goes off again.
                    float a = t % 1.6f, cast = Pop(Seg(a, .25f, .6f)), ice = Seg(a, .45f, .6f) * (1 - Seg(a, 1.45f, 1.55f));
                    Block(1, Fire); Block(2, Frost, 2, 1, cast); Block(4, Bow);
                    Tap(2, Seg(a, .1f, .4f), 2);
                    if (ice > 0)
                    {
                        float w = 2 * Step - 6, left = 1 - Seg(a, .6f, 1.5f);
                        Rect(X(2) - 3, Top - 3, w + 6, B + 6, 4, new Color(.55f, .8f, 1, .45f * ice), new Color(.9f, .97f, 1, ice), 2.5f);
                        Rect(X(2), Top + B + 8, w * left, 4, 2, new Color(.7f, .9f, 1, ice));
                    }
                    break;
                }
                case Stone:
                {
                    // A blow lands; two blocks fall in for it.
                    float hit = Seg(t, .5f, .8f), jolt = Pop(Seg(t, .8f, 1.0f)), fall = Ease(Seg(t, .95f, 1.35f));
                    Block(.12f * jolt + 1, Stone, 1, 1, jolt * .6f); Block(2, Bow);
                    if (hit > 0 && hit < 1) { float x = Mathf.Lerp(X(-1.2f), X(1) - 6, hit); Stroke(new Color(1, .45f, .35f), 5, new Vector2(x - 26, Top + 23), new Vector2(x, Top + 23)); }
                    if (fall > 0) Block(3, Bow, 1, fall, Pop(Seg(t, 1.35f, 1.7f)), 40 * (1 - fall));
                    float two = Ease(Seg(t, 1.2f, 1.6f));
                    if (two > 0) Block(4, Fire, 1, two, Pop(Seg(t, 1.6f, 1.95f)), 40 * (1 - two));
                    break;
                }
                case Shell:
                {
                    // A three stands guard: the blow stops at it and goes back.
                    float inn = Seg(t, .5f, 1.1f), stop = Pop(Seg(t, 1.1f, 1.5f)), back = Seg(t, 1.15f, 1.7f);
                    Block(0, Fire); Block(1, Shell, 3, 1 - Seg(t, 1.6f, 1.9f), stop); Block(4, Bow);
                    var foe = new Vector2(X(5) + 26, 14);
                    var wall = new Vector2(X(4) - 4, Top + 4);
                    p.fillColor = new Color(.92f, .36f, .3f, 1); p.BeginPath(); p.Arc(foe, 11 * (1 + .5f * Pop(Seg(t, 1.7f, 2.0f))), 0, 360); p.Fill();
                    if (inn > 0 && inn < 1) { var at = Vector2.Lerp(foe, wall, inn); Stroke(new Color(1, .45f, .35f), 5, at, at + (foe - wall).normalized * 20); }
                    if (inn >= 1 && back < 1) { var at = Vector2.Lerp(wall, foe, back); Stroke(Design.Hex(0x8ff0d8), 5, at, at + (wall - foe).normalized * 20); }
                    break;
                }
                case Ram:
                {
                    // One, another, one: each hits harder.
                    int[] row = { Ram, Bow, Ram, Fire, Ram };
                    for (int i = 0; i < 5; i++)
                    {
                        float at = .35f + .45f * i, u = Seg(t, at, at + .3f);
                        Block(i + .5f, row[i], 1, 1 - Seg(t, at + .15f, at + .35f), u, 0, 1 + (.05f + .11f * i) * Pop(u));
                        Tap(i + .5f, Seg(t, at - .15f, at + .15f));
                        if (t > at) Rect(X(1) + i * 42, 12 - 2 * i, 34, 8 + 4 * i, 2, Color.Lerp(Design.Hex(0xffb070), Design.Hex(0xff5a2a), i / 4f));
                    }
                    break;
                }
                default:
                {
                    // Two of the pack with another between them go off together.
                    float u = Seg(t, 1.0f, 1.35f), shut = Ease(Seg(t, 1.6f, 2.0f));
                    float gone = 1 - Seg(t, 1.2f, 1.4f);
                    Block(1, Fang, 1, gone, u); Block(2, Fire); Block(3, Fang, 1, gone, u); Block(4 - shut, Bow);
                    Tap(1, Seg(t, .8f, 1.15f));
                    float arc = Seg(t, .3f, .7f) * gone;
                    if (arc > 0)
                    {
                        var c = new Color(1, .82f, .4f, arc);
                        p.strokeColor = c; p.lineWidth = 3; p.lineCap = LineCap.Round;
                        p.BeginPath();
                        p.MoveTo(new Vector2(X(1) + B * .5f, Top - 5));
                        p.BezierCurveTo(new Vector2(X(1.6f) + 10, Top - 34), new Vector2(X(2.4f) + 30, Top - 34), new Vector2(X(3) + B * .5f, Top - 5));
                        p.Stroke();
                    }
                    break;
                }
            }
        }
    }
}
