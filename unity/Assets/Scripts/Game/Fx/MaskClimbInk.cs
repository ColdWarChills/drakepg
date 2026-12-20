using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The mask climb's ink pot: a squat pot, its brass lip and a quill, in flat shapes. Shown beside every ink number
    /// (the room's count, the prices, the end of a climb). Drawn as shapes, so it costs no picture and no first-use load.
    /// </summary>
    public sealed class InkPot : VisualElement
    {
        public Color Body = Design.Hex(0x22303a), Line = Design.Hex(0xfff3dc), Lip = Design.Hex(0xd9a650);

        public InkPot(VisualElement parent, float x, float y, float size)
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = x;
            style.top = y;
            style.width = size;
            style.height = size;
            parent?.Add(this);
            generateVisualContent += Draw;
        }

        public void Paint(Color body, Color line)
        {
            Body = body;
            Line = line;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float k = resolvedStyle.width / 30f;
            if (float.IsNaN(k) || k <= 0) return;
            Vector2 P(float x, float y) => new Vector2(x * k, y * k);
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            // The quill, behind the pot: its shaft and a vane.
            p.strokeColor = Line;
            p.lineWidth = 1.6f * k;
            p.BeginPath();
            p.MoveTo(P(15, 12));
            p.LineTo(P(27, 1));
            p.Stroke();
            p.fillColor = Line;
            p.BeginPath();
            p.MoveTo(P(27, 1));
            p.BezierCurveTo(P(23, 1), P(19, 4), P(18, 9));
            p.BezierCurveTo(P(21, 8), P(25, 6), P(27, 1));
            p.ClosePath();
            p.Fill();
            // The pot: a round belly under a short neck.
            p.fillColor = Body;
            p.BeginPath();
            p.MoveTo(P(10, 11));
            p.LineTo(P(20, 11));
            p.LineTo(P(20, 14));
            p.BezierCurveTo(P(26, 15), P(28, 18), P(28, 22));
            p.LineTo(P(28, 25));
            p.BezierCurveTo(P(28, 28), P(26, 29), P(23, 29));
            p.LineTo(P(7, 29));
            p.BezierCurveTo(P(4, 29), P(2, 28), P(2, 25));
            p.LineTo(P(2, 22));
            p.BezierCurveTo(P(2, 18), P(4, 15), P(10, 14));
            p.ClosePath();
            p.Fill();
            p.strokeColor = Line;
            p.lineWidth = 1.4f * k;
            p.Stroke();
            // The lip.
            p.fillColor = Lip;
            p.BeginPath();
            p.MoveTo(P(8.5f, 8.5f));
            p.LineTo(P(21.5f, 8.5f));
            p.LineTo(P(21.5f, 12));
            p.LineTo(P(8.5f, 12));
            p.ClosePath();
            p.Fill();
            // A shine on the belly.
            p.strokeColor = new Color(Line.r, Line.g, Line.b, .55f);
            p.lineWidth = 1.6f * k;
            p.BeginPath();
            p.MoveTo(P(6.5f, 20));
            p.LineTo(P(6.5f, 24.5f));
            p.Stroke();
        }
    }
}
