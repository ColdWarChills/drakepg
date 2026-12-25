using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The brush all of the road's menus and signs are painted with: outlines, clockwise on the screen, filled or drawn along by the painter, so their edges
    /// are smooth at any size; and the plain pieces a page is made of. Their colours and forms are RoadKit's.
    /// </summary>
    internal static class RoadCut
    {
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

        /// <summary>A flat oval, `rx` px to each side of `at`: the shade of what stands there.</summary>
        public static void Oval(MeshGenerationContext ctx, Vector2 at, float rx, float ry, Color c)
        {
            var pts = new Vector2[40];
            for (int i = 0; i < pts.Length; i++) { float t = i * 2 * Mathf.PI / pts.Length; pts[i] = at + new Vector2(rx * Mathf.Cos(t), ry * Mathf.Sin(t)); }
            Fill(ctx, pts, c);
        }

        /// <summary>A rectangle of one colour at its top and another at its foot. The colours stand in the mesh's corners: the painter's own gradient leaves
        /// a small picture behind with every drawing that nothing frees before the game is shut (Unity 6000.3).</summary>
        public static void Fade(MeshGenerationContext ctx, float w, float h, Color top, Color foot)
        {
            var mesh = ctx.Allocate(4, 6);
            for (int i = 0; i < 4; i++) mesh.SetNextVertex(new Vertex { position = new Vector3(i == 1 || i == 2 ? w : 0, i < 2 ? 0 : h, Vertex.nearZ), tint = i < 2 ? top : foot });
            foreach (int i in new[] { 0, 1, 2, 0, 2, 3 }) mesh.SetNextIndex((ushort)i);
        }

        // --- Pieces of a page ---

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

        /// <summary>Words on card, `y` their middle. `title`: the face of names and prices; else the plain one, `heavy` or bold.</summary>
        public static Label Word(VisualElement parent, float x, float y, string text, float size, Color c, float ax = 0, bool title = false, bool heavy = false)
        {
            var l = Ui.Text(parent, x, y, text, size, c, !title && !heavy, ax, .5f);
            if (title) Fonts.Title(l); else if (heavy) Fonts.Heavy(l);
            // Unity forgets the middle of a word that becomes longer or shorter: it is found again whenever its size changes.
            l.RegisterCallback<GeometryChangedEvent>(_ => l.style.translate = new Translate(-ax * l.layout.width, -.5f * l.layout.height));
            return l;
        }
    }
}
