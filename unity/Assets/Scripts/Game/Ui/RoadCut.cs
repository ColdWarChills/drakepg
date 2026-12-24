using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The light card the road's furniture is cut from (2026-12-23, his "connect the progression and UI revamp"): cream sheets with
    /// their thickness and a soft shade, gold where he can press for something now, dark holes for what is not there yet. A shape is
    /// its outline, clockwise on the screen; edges are the painter's, so they are smooth at any size.
    /// </summary>
    internal static class RoadCut
    {
        public static readonly Color Ink = Design.Hex(0x2b2033), Brown = Design.Hex(0x2b1c10), Cream = Design.Hex(0xf6ead3), Night = Design.Hex(0x070b16),
            Deep = Design.Hex(0x150e1d), Dim = Design.Hex(0xa99bab), Quiet = Design.Hex(0x5a4d5c), Green = Design.Hex(0x2f7d2b), Red = Design.Hex(0xe8593c), Gold = Design.Hex(0xf0bf55);
        static readonly Color SheetTop = Design.Hex(0xf3e6ca), SheetFoot = Design.Hex(0xe8d7b1), SheetSide = Design.Hex(0x8f7750), Light = Design.Hex(0xfffaf0),
            GoldTop = Design.Hex(0xffdc85), GoldFoot = Design.Hex(0xf0bb52), GoldSide = Design.Hex(0xa87526),
            PlateTop = Design.Hex(0x40376b), PlateLit = Design.Hex(0x584c8e), PlateSide = Design.Hex(0x221b3f),
            Floor = Design.Hex(0xcbb68c), FloorGold = Design.Hex(0xe9b94f);
        /// <summary>Words on what is pressed into the card: not to be had yet.</summary>
        public static readonly Color Faint = Design.Hex(0x503f2d);
        /// <summary>A small line that asks to be pressed: there is enough paper for it, or something waits to be chosen.</summary>
        public static readonly Color Calls = Design.Hex(0x9a5d00);
        /// <summary>A level under the next fight's, on his page and in his tree. No red: that read as an error.</summary>
        public static readonly Color Under = Design.Hex(0xb2440c);
        /// <summary>A price one can pay, on the darker card of something not his yet: Calls was too weak there.</summary>
        public static readonly Color Dear = Design.Hex(0x6b3d00);

        /// <summary>A mask's colour for its name on cream card.</summary>
        public static Color Of(int kind) => kind == 0 ? Design.Hex(0x1c7cad) : kind == 1 ? Design.Hex(0xc23f1c) : kind == 3 ? Design.Hex(0x3f7a22) : kind == 5 ? Design.Hex(0x2a6fa6) :
            kind == 6 ? Design.Hex(0x6f6144) : kind == 8 ? Design.Hex(0xa62c26) : Design.Hex(ClimbMask.Darks[kind]);

        // --- Outlines ---

        /// <summary>A rectangle with its corners cut off.</summary>
        public static Vector2[] Box(float x, float y, float w, float h, float cut) => new[]
        {
            new Vector2(x + cut, y), new Vector2(x + w - cut, y), new Vector2(x + w, y + cut), new Vector2(x + w, y + h - cut),
            new Vector2(x + w - cut, y + h), new Vector2(x + cut, y + h), new Vector2(x, y + h - cut), new Vector2(x, y + cut)
        };

        public static Vector2[] Circle(Vector2 at, float r, int n = 56)
        {
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; pts[i] = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
            return pts;
        }

        public static Vector2[] Moved(Vector2[] pts, float x, float y)
        {
            var to = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++) to[i] = pts[i] + new Vector2(x, y);
            return to;
        }

        static void Path(Painter2D p, Vector2[] pts)
        {
            p.BeginPath();
            p.MoveTo(pts[0]);
            for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
            p.ClosePath();
        }

        // --- Paint ---

        public static void Fill(MeshGenerationContext ctx, Vector2[] pts, Color c)
        {
            var p = ctx.painter2D;
            p.fillColor = c;
            Path(p, pts);
            p.Fill();
        }

        /// <summary>One colour at its top, another at its foot. The colours stand in the mesh's corners: the painter's own gradient leaves
        /// a small picture behind with every drawing that nothing frees before the game is shut (Unity 6000.3).</summary>
        public static void Fill(MeshGenerationContext ctx, Vector2[] pts, Color top, Color foot)
        {
            float y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var q in pts) { y0 = Mathf.Min(y0, q.y); y1 = Mathf.Max(y1, q.y); }
            Spread(ctx, pts, 0, 0, .55f, 2, y => Color.Lerp(top, foot, Mathf.InverseLerp(y0, y1, y)));
        }

        public static void Rim(MeshGenerationContext ctx, Vector2[] pts, Color c, float width)
        {
            var p = ctx.painter2D;
            p.strokeColor = c;
            p.lineWidth = width;
            p.lineJoin = LineJoin.Round;
            Path(p, pts);
            p.Stroke();
        }

        public static void Line(MeshGenerationContext ctx, Color c, float width, params Vector2[] pts)
        {
            var p = ctx.painter2D;
            p.strokeColor = c;
            p.lineWidth = width;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(pts[0]);
            for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
            p.Stroke();
        }

        /// <summary>The hard shade a card throws, `far` px down and to the left: the lamp hangs up on the right, here as on the road (RoadStage.Fall).</summary>
        public static void Cast(MeshGenerationContext ctx, Vector2[] pts, float far) => Soft(ctx, pts, -.55f * far, far, 1.8f, Shade);
        static readonly Color Shade = new Color(.055f, .035f, .13f, .52f);

        /// <summary>A flat oval, `rx` px to each side of `at`: the shade of what stands there.</summary>
        public static void Oval(MeshGenerationContext ctx, Vector2 at, float rx, float ry, Color c)
        {
            var pts = new Vector2[40];
            for (int i = 0; i < pts.Length; i++) { float t = i * 2 * Mathf.PI / pts.Length; pts[i] = at + new Vector2(rx * Mathf.Cos(t), ry * Mathf.Sin(t)); }
            Fill(ctx, pts, c);
        }

        /// <summary>The shape as a soft spot of shade or light: full `spread` px inside its edge, gone `spread` px outside.</summary>
        public static void Soft(MeshGenerationContext ctx, Vector2[] pts, float x, float y, float spread, Color c) => Spread(ctx, pts, x, y, spread, 9, _ => c);

        /// <summary>The shape moved by (x, y), its colour asked at every height, solid `spread` px inside its edge and gone `spread` px outside
        /// it, in `Rings` steps. Every corner must be seen from its middle.</summary>
        static void Spread(MeshGenerationContext ctx, Vector2[] pts, float x, float y, float spread, int Rings, Func<float, Color> ink)
        {
            int n = pts.Length;
            var off = new Vector2[n];
            var mid = Vector2.zero;
            for (int i = 0; i < n; i++)
            {
                mid += pts[i];
                Vector2 a = (pts[i] - pts[(i + n - 1) % n]).normalized, b = (pts[(i + 1) % n] - pts[i]).normalized;
                // Outward, for an outline that runs clockwise with y down.
                Vector2 na = new Vector2(a.y, -a.x), nb = new Vector2(b.y, -b.x), m = (na + nb).normalized;
                off[i] = m / Mathf.Max(.6f, Vector2.Dot(m, na));
            }
            mid = mid / n + new Vector2(x, y);
            var mesh = ctx.Allocate(1 + n * Rings, n * 3 + n * 6 * (Rings - 1));
            mesh.SetNextVertex(new Vertex { position = new Vector3(mid.x, mid.y, Vertex.nearZ), tint = ink(mid.y) });
            for (int k = 0; k < Rings; k++)
            {
                float u = k / (Rings - 1f), left = 1 - u * u * (3 - 2 * u);
                for (int i = 0; i < n; i++)
                {
                    var at = pts[i] + new Vector2(x, y) + off[i] * Mathf.Lerp(-spread, spread, u);
                    var tint = ink(at.y);
                    tint.a *= left;
                    mesh.SetNextVertex(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = tint });
                }
            }
            void Index(int v) => mesh.SetNextIndex((ushort)v);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Index(0); Index(1 + i); Index(1 + j);
                for (int k = 0; k + 1 < Rings; k++)
                {
                    int a = 1 + k * n, b = a + n;
                    Index(a + i); Index(b + i); Index(b + j);
                    Index(a + i); Index(b + j); Index(a + j);
                }
            }
        }

        /// <summary>A sheet of cream card lying on the picture: its shade, its thickness, the light along its cut. `piece`: a small one
        /// lying on another sheet, close to it, with little shade.</summary>
        public static void Sheet(MeshGenerationContext ctx, Vector2[] pts, float thick = 4, float lit = 0, bool piece = false)
        {
            Cast(ctx, pts, piece ? 3 + thick : 5 + thick);
            Fill(ctx, Moved(pts, 0, thick), SheetSide);
            Fill(ctx, pts, Color.Lerp(SheetTop, Color.white, .45f * lit), Color.Lerp(SheetFoot, SheetTop, .7f * lit));
            Rim(ctx, pts, new Color(Light.r, Light.g, Light.b, .7f), 1.4f);
        }

        /// <summary>A piece of gold card: it can be pressed now. `lit`: the pointer is on it.</summary>
        public static void GoldPiece(MeshGenerationContext ctx, float x, float y, float w, float h, float cut, float lit)
        {
            var slot = Box(x, y, w, h, cut);
            Cast(ctx, slot, 4);
            Fill(ctx, slot, GoldSide);
            var top = Box(x, y - 1.4f, w, h - 1.6f, cut);
            Fill(ctx, top, Color.Lerp(GoldTop, Color.white, .5f * lit), Color.Lerp(GoldFoot, GoldTop, .75f * lit));
            Line(ctx, Design.Hex(0xfff6d8), 1.4f, new Vector2(x + cut + 1, y - .8f), new Vector2(x + w - cut - 1, y - .8f));
        }

        /// <summary>The same slot pressed into the card: not to be had yet, or chosen already. `part`: how far gold fills it from the left, 0 to 1.</summary>
        public static void Slot(MeshGenerationContext ctx, float x, float y, float w, float h, float cut, float part = 0)
        {
            var slot = Box(x, y, w, h, cut);
            Fill(ctx, slot, Floor);
            if (part > .005f)
            {
                float to = Mathf.Max(2 * cut + 1, w * Mathf.Min(1, part));
                Fill(ctx, Box(x, y, to, h, cut), FloorGold);
                if (part < 1) Line(ctx, new Color(1, .97f, .85f, .75f), 1.4f, new Vector2(x + to - .4f, y + cut), new Vector2(x + to - .4f, y + h - cut));
            }
            // The sheet's own shade falls into it, hard, from where the lamp hangs: from above and from the right.
            float deep = Mathf.Min(3.4f, h * .16f), side = deep * .55f, in_ = cut * .5f;
            Fill(ctx, new[]
            {
                new Vector2(x + cut, y), new Vector2(x + w - cut, y), new Vector2(x + w, y + cut), new Vector2(x + w, y + h - cut), new Vector2(x + w - in_, y + h - in_),
                new Vector2(x + w - side, y + h - cut), new Vector2(x + w - side, y + cut + deep * .6f), new Vector2(x + w - cut - side * .4f, y + deep), new Vector2(x + cut * .6f, y + deep), new Vector2(x + in_, y + in_)
            }, new Color(.25f, .15f, .07f, .42f));
            Rim(ctx, slot, new Color(.42f, .32f, .20f, .55f), 1);
        }

        /// <summary>A small piece of night paper with its thickness: one can press it, and nothing says that it is the one to press.</summary>
        public static void NightPiece(MeshGenerationContext ctx, float x, float y, float w, float h, float cut, float lit)
        {
            var box = Box(x, y, w, h, cut);
            Cast(ctx, box, 5);
            Fill(ctx, Moved(box, 0, 2.5f), PlateSide);
            Fill(ctx, box, Color.Lerp(PlateTop, PlateLit, lit));
        }

        /// <summary>Two sheets of night paper come in from one side, under the last words, and leave the other side to be seen, a little darker.</summary>
        public static void Side(MeshGenerationContext ctx, bool left)
        {
            Vector2[] Sheet(float top, float foot)
            {
                // Clockwise with y down, as Soft wants it.
                if (left) return new[] { new Vector2(-30, -30), new Vector2(top, -30), new Vector2(foot, 750), new Vector2(-30, 750) };
                return new[] { new Vector2(1280 - top, -30), new Vector2(1310, -30), new Vector2(1310, 750), new Vector2(1280 - foot, 750) };
            }
            Fill(ctx, new[] { new Vector2(-4, -4), new Vector2(1284, -4), new Vector2(1284, 724), new Vector2(-4, 724) }, new Color(Night.r, Night.g, Night.b, .30f));
            var under = Sheet(640, 560);
            Fill(ctx, Moved(under, left ? 9 : -9, 0), Shade);
            Fill(ctx, under, NightEdge);
            var over = Sheet(588, 520);
            Fill(ctx, Moved(over, left ? 8 : -8, 0), Shade);
            Fill(ctx, over, NightSheet);
        }

        /// <summary>Two sheets of the same night paper right across the picture, from y0 to y1: what is written on them stands clear of the road. `down`:
        /// they hang from the top (else they rise from the foot).</summary>
        public static void Sheets(MeshGenerationContext ctx, float y0, float y1, bool down)
        {
            void Lay(float a, float b, Color c) => Fill(ctx, new[] { new Vector2(-4, a), new Vector2(1284, a), new Vector2(1284, b), new Vector2(-4, b) }, c);
            if (down) Lay(y0, y1 + 7, Shade);
            Lay(y0, y1, NightEdge);
            if (down) Lay(y0, y1 - 2, Shade);
            Lay(down ? y0 : y0 + 7, down ? y1 - 7 : y1, NightSheet);
        }
        static readonly Color NightSheet = Design.Hex(0x1d1a3d), NightEdge = Design.Hex(0x352d63);

        // --- Pieces of a sheet ---

        /// <summary>A piece that is only seen: `draw` paints it (null: it only holds others).</summary>
        public static VisualElement Part(VisualElement parent, float x, float y, float w, float h, Action<MeshGenerationContext> draw = null)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(e, x, y);
            Ui.Size(e, w, h);
            if (draw != null) e.generateVisualContent += draw;
            parent.Add(e);
            return e;
        }

        /// <summary>A place that feels the pointer and the left button, and is not seen itself: what is seen may move, this stays.</summary>
        public static VisualElement Feels(VisualElement parent, float x, float y, float w, float h, string id, Action<bool> over, Action down)
        {
            var hit = Ui.Rect(parent, x, y, w, h, Color.clear);
            hit.name = id;
            hit.pickingMode = PickingMode.Position;
            if (over != null)
            {
                hit.RegisterCallback<PointerEnterEvent>(_ => over(true));
                hit.RegisterCallback<PointerLeaveEvent>(_ => over(false));
            }
            hit.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                down?.Invoke();
            });
            return hit;
        }

        // --- Words ---

        /// <summary>Words that would run over their place are set a little smaller. New words begin at the full size again; the same words only ever
        /// become smaller: letters are cut to whole pixels, so a size that is a little too small and one a little too big would else take turns for ever.</summary>
        public static Label Fit(Label l, float wide, float size)
        {
            string last = null;
            void Set()
            {
                float w = l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x, now = l.resolvedStyle.fontSize;
                if (w <= 0 || now <= 0) return;
                if (l.text != last)
                {
                    last = l.text;
                    if (now < size - .1f) { l.style.fontSize = size; return; }
                }
                if (w > wide && now > 6) l.style.fontSize = Mathf.Floor(Mathf.Min(now - .25f, now * wide / w) * 4) / 4;
            }
            l.RegisterCallback<GeometryChangedEvent>(_ => Set());
            return l;
        }

        /// <summary>The arrow between what is and what will be, `long` px and as high as the letters beside it: the fonts have none.</summary>
        public static VisualElement Arrow(VisualElement parent, float size, Color c)
        {
            float s = size / 17.5f;
            var arrow = new VisualElement { pickingMode = PickingMode.Ignore };
            arrow.style.width = 30 * s;
            arrow.style.height = 14 * s;
            arrow.generateVisualContent += ctx =>
            {
                float at = 8 * s;
                Line(ctx, c, 2 * s, new Vector2(6 * s, at), new Vector2(22 * s, at));
                Line(ctx, c, 2 * s, new Vector2(17.5f * s, at - 4.3f * s), new Vector2(23 * s, at), new Vector2(17.5f * s, at + 4.3f * s));
            };
            parent.Add(arrow);
            return arrow;
        }

        /// <summary>Words, arrows and signs side by side, their middle at `y`: put them in with Beside and Arrow.</summary>
        public static VisualElement Row(VisualElement parent, float x, float y, float w, float h, Justify how)
        {
            var row = Part(parent, x, y - h * .5f, w, h);
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = how;
            row.style.alignItems = Align.Center;
            return row;
        }

        /// <summary>A word in such a row, `off` px from the one before it.</summary>
        public static Label Beside(VisualElement row, string text, float size, Color c, float off = 0, bool title = false)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.color = c;
            l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
            l.style.marginLeft = off;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            if (title) Fonts.Title(l); else Fonts.Heavy(l);
            row.Add(l);
            return l;
        }

        /// <summary>Words on card, `y` their middle. `title`: the face of names and prices; else the plain one, `heavy` or bold.</summary>
        public static Label Word(VisualElement parent, float x, float y, string text, float size, Color c, float ax = 0, bool title = false, bool heavy = false)
        {
            var l = Ui.Text(parent, x, y, text, size, c, !title && !heavy, ax, .5f);
            if (title) Fonts.Title(l); else if (heavy) Fonts.Heavy(l);
            // Unity forgets the middle of a word that becomes longer or shorter: it is found again whenever its size changes.
            l.RegisterCallback<GeometryChangedEvent>(_ => l.style.translate = new Translate(-ax * l.layout.width, -.5f * l.layout.height));
            return l;
        }

        /// <summary>The same on the picture, with the night behind the letters.</summary>
        public static Label Lamp(VisualElement parent, float x, float y, string text, float size, Color c, float ax = 0, bool title = false)
        {
            var l = Word(parent, x, y, text, size, c, ax, title, !title);
            l.style.textShadow = new TextShadow { offset = new Vector2(0, 1), blurRadius = 4, color = new Color(.02f, .03f, .06f, 1) };
            return l;
        }

        /// <summary>The same on a small card of night paper, where leaves and lights lie under it. `all`: the card with its words.</summary>
        public static Label Strip(VisualElement parent, float x, float y, string text, float size, Color c, out VisualElement all, bool title = false)
        {
            const float wide = 420;
            float high = size * 2.6f;
            Label l = null;
            var strip = all = Part(parent, x - wide * .5f, y - high * .5f, wide, high, ctx =>
            {
                float w = l == null ? 0 : l.layout.width;
                if (w <= 1) return;
                var card = Box((wide - w) * .5f - 11, (high - size) * .5f - 4, w + 22, size + 10, 5);
                Cast(ctx, card, 4);
                Fill(ctx, Moved(card, 0, 2), PlateSide);
                Fill(ctx, card, PlateTop);
            });
            l = Lamp(all, wide * .5f, high * .5f, text, size, c, .5f, title);
            l.RegisterCallback<GeometryChangedEvent>(_ => strip.MarkDirtyRepaint());
            return l;
        }

        /// <summary>A small card of night paper, for what is always there and seldom pressed. `word`: what stands on it.</summary>
        public static VisualElement Plate(VisualElement parent, float cx, float cy, float w, float h, string text, float size, Action act, string id, out Label word)
        {
            var hit = Ui.Rect(parent, cx - w * .5f, cy - h * .5f, w, h, Color.clear);
            hit.name = id;
            hit.pickingMode = PickingMode.Position;
            float lit = 0;
            hit.generateVisualContent += ctx => NightPiece(ctx, 0, 0, w, h - 2, 5, lit);
            var l = word = Word(hit, w * .5f, h * .5f, text, size, Cream, .5f, false, true);
            void Over(bool on) { lit = on ? 1 : 0; l.style.color = on ? Color.white : Cream; hit.MarkDirtyRepaint(); }
            hit.RegisterCallback<PointerEnterEvent>(_ => Over(true));
            hit.RegisterCallback<PointerLeaveEvent>(_ => Over(false));
            hit.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                act();
            });
            return hit;
        }

        /// <summary>A button cut from the same card, cream or gold. What feels the pointer stays; what is seen lifts.</summary>
        public static VisualElement Button(VisualElement parent, float cx, float cy, float w, float h, string text, float size, bool gold, Action act, string id)
        {
            var hit = Ui.Rect(parent, cx - w * .5f, cy - h * .5f, w, h, Color.clear);
            hit.name = id;
            hit.pickingMode = PickingMode.Position;
            var seen = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(seen, 0, 0);
            Ui.Size(seen, w, h);
            hit.Add(seen);
            float lit = 0;
            seen.generateVisualContent += ctx => { if (gold) GoldPiece(ctx, 0, 0, w, h, 6, lit); else Sheet(ctx, Box(0, 0, w, h, 6), 3, lit, true); };
            Word(seen, w * .5f, h * .5f - 1, text, size, gold ? Brown : Ink, .5f, true);
            void Over(bool on) { lit = on ? 1 : 0; seen.style.translate = new Translate(0, on ? -2 : 0); seen.MarkDirtyRepaint(); if (on) Sfx.Once("tap", 1.2f, .05f); }
            hit.RegisterCallback<PointerEnterEvent>(_ => Over(true));
            hit.RegisterCallback<PointerLeaveEvent>(_ => Over(false));
            hit.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                Sfx.Play("click");
                act();
            });
            return hit;
        }
    }
}
