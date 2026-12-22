using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// A strip of dark card behind words on the stage (2026-12-22), so they read on any floor and hide no more of the fight than
    /// they need: its ends cut at a slant, the light along its upper cut, the card's thickness under it and its own shade on what
    /// it lies on. The same card as the row's rack. Drawn with lines and fills only.
    /// </summary>
    internal sealed class ClimbStrip : VisualElement
    {
        static readonly Color Card = Design.Hex(0x261d2f, .95f), Cut = Design.Hex(0x0f0a15, .95f), Lit = new Color(1, .90f, .74f, .62f), Low = new Color(1, .90f, .74f, .16f);
        float slant = 10;
        readonly Vector2[] pts = new Vector2[4];

        /// <summary>How far its ends lean, px (0: cut straight).</summary>
        public float Slant
        {
            get => slant;
            set { if (slant != value) { slant = value; MarkDirtyRepaint(); } }
        }

        public ClimbStrip(VisualElement parent)
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            parent.Add(this);
            generateVisualContent += Draw;
        }

        void Shape(Painter2D p, float w, float h, float x, float y, float grow)
        {
            pts[0] = new Vector2(slant - grow, -grow);
            pts[1] = new Vector2(w + grow, -grow);
            pts[2] = new Vector2(w - slant + grow, h + grow);
            pts[3] = new Vector2(-grow, h + grow);
            p.BeginPath();
            p.MoveTo(pts[0] + new Vector2(x, y));
            for (int i = 1; i < 4; i++) p.LineTo(pts[i] + new Vector2(x, y));
            p.ClosePath();
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = layout.width, h = layout.height;
            if (!(w > 2) || !(h > 2)) return;
            var p = ctx.painter2D;
            p.lineJoin = LineJoin.Round;
            for (int i = 3; i > 0; i--)
            {
                p.fillColor = new Color(.03f, .01f, .04f, .13f);
                Shape(p, w, h, 2, 5, i * 2.2f - 2);
                p.Fill();
            }
            p.fillColor = Cut;
            Shape(p, w, h, 0, 2.6f, 0);
            p.Fill();
            p.fillColor = Card;
            Shape(p, w, h, 0, 0, 0);
            p.Fill();
            // The light on the cut: along the top and the end that leans up to it.
            p.lineCap = LineCap.Round;
            p.strokeColor = Lit;
            p.lineWidth = 1.2f;
            p.BeginPath();
            p.MoveTo(new Vector2(.6f, h - .6f));
            p.LineTo(new Vector2(slant + .6f, .6f));
            p.LineTo(new Vector2(w - .6f, .6f));
            p.Stroke();
            p.strokeColor = Low;
            p.BeginPath();
            p.MoveTo(new Vector2(w - .6f, .6f));
            p.LineTo(new Vector2(w - slant - .6f, h - .6f));
            p.LineTo(new Vector2(.6f, h - .6f));
            p.Stroke();
        }
    }
}
