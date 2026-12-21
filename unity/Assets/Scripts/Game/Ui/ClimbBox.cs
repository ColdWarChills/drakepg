using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // A rounded box (fill, border, corner radius) drawn as a shape, for boxes whose colour, border or size changes every
    // frame: the aim ring, the glow round a joined group (and the Defend button, until Defend left the climb). A box made with Ui.Rect and a radius is baked
    // into a picture per look by UiSmooth, so one that pulses made a new picture every frame (10 to 190 ms a frame, found
    // 2026-12-19). This one has no style radius, so UiSmooth leaves it alone. The border lies inside the box, as in CSS.
    internal sealed class ClimbBox : VisualElement
    {
        Color fill, line;
        float lineWidth, radius;

        public float Radius
        {
            get => radius;
            set { if (radius != value) { radius = value; MarkDirtyRepaint(); } }
        }

        public ClimbBox(VisualElement parent, float x, float y, float w, float h, float cornerRadius)
        {
            radius = cornerRadius;
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, x, y);
            Ui.Size(this, w, h);
            parent.Add(this);
            generateVisualContent += Draw;
        }

        public void Set(Color fillColor, Color lineColor, float width)
        {
            if (fill.Equals(fillColor) && line.Equals(lineColor) && lineWidth == width) return;
            fill = fillColor;
            line = lineColor;
            lineWidth = width;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            var box = contentRect;
            if (box.width <= 0 || box.height <= 0) return;
            var p = ctx.painter2D;
            if (fill.a > 0)
            {
                p.fillColor = fill;
                Path(p, box, 0);
                p.Fill();
            }
            if (line.a > 0 && lineWidth > 0)
            {
                p.strokeColor = line;
                p.lineWidth = lineWidth;
                p.lineJoin = LineJoin.Round;
                Path(p, box, lineWidth * .5f);
                p.Stroke();
            }
        }

        void Path(Painter2D p, Rect box, float inset)
        {
            float x0 = box.xMin + inset, y0 = box.yMin + inset, x1 = box.xMax - inset, y1 = box.yMax - inset;
            float half = Mathf.Min(x1 - x0, y1 - y0) * .5f, r = Mathf.Clamp(radius - inset, 0, half);
            p.BeginPath();
            if (r >= half - .01f && Mathf.Abs((x1 - x0) - (y1 - y0)) < .01f)
            {
                p.Arc(new Vector2((x0 + x1) * .5f, (y0 + y1) * .5f), half, 0, 360);
                p.ClosePath();
                return;
            }
            p.MoveTo(new Vector2(x0 + r, y0));
            p.ArcTo(new Vector2(x1, y0), new Vector2(x1, y1), r);
            p.ArcTo(new Vector2(x1, y1), new Vector2(x0, y1), r);
            p.ArcTo(new Vector2(x0, y1), new Vector2(x0, y0), r);
            p.ArcTo(new Vector2(x0, y0), new Vector2(x1, y0), r);
            p.ClosePath();
        }
    }
}
