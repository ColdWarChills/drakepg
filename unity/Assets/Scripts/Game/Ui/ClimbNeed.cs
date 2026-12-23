using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The sign over a monster only a joined piece stops (2026-12-23, the second critic: "I can't aim for what I can't read"):
    /// so many blocks, joined, as they stand in the row. As many are filled as the longest piece in the row has; all of them,
    /// and it is lit: that piece stops it now. One sign for a shield and for a charge, each in its own colour, the same the
    /// answering piece in the row has round it until that has been done once. Drawn with fills and lines only.
    /// </summary>
    internal sealed class ClimbNeed : VisualElement
    {
        public const float Cell = 15, High = 17;
        static readonly Color Hole = Design.Hex(0x120c18, .9f);
        int need, have;
        Color tint = Color.white;
        float beat;

        public ClimbNeed(VisualElement parent)
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.height = High;
            parent.Add(this);
            generateVisualContent += Draw;
        }

        /// <summary>Joined blocks it takes, how many the row has, its colour, and a beat (0 to 1) while it is urgent.</summary>
        public void Set(int need, int have, Color tint, float beat)
        {
            beat = Mathf.Round(beat * 12) / 12;
            have = Mathf.Min(have, need);
            if (need == this.need && have == this.have && tint == this.tint && beat == this.beat) return;
            if (need != this.need) style.width = WidthOf(need);
            this.need = need;
            this.have = have;
            this.tint = tint;
            this.beat = beat;
            MarkDirtyRepaint();
        }

        public static float WidthOf(int need) => need * Cell + 2;

        void Draw(MeshGenerationContext ctx)
        {
            if (need <= 0) return;
            var p = ctx.painter2D;
            bool all = have >= need;
            float w = WidthOf(need), grow = all ? beat * 1.5f : 0;
            var full = all ? Color.Lerp(tint, Color.white, .35f + .4f * beat) : tint;
            // One piece: a single outline round all of it, thin seams between its blocks.
            Block(p, -grow, -grow, w + 2 * grow, High + 2 * grow, 4);
            p.fillColor = Hole;
            p.Fill();
            for (int i = 0; i < have; i++)
            {
                Block(p, 2.5f + i * Cell, 2.5f, Cell - 3, High - 5, 1.5f);
                p.fillColor = full;
                p.Fill();
            }
            p.lineWidth = all ? 2.2f : 1.6f;
            p.strokeColor = full;
            Block(p, -grow + .8f, -grow + .8f, w + 2 * grow - 1.6f, High + 2 * grow - 1.6f, 3.6f);
            p.Stroke();
            p.lineWidth = 1.2f;
            p.strokeColor = new Color(tint.r, tint.g, tint.b, .55f);
            for (int i = 1; i < need; i++)
            {
                if (all) break;
                p.BeginPath();
                p.MoveTo(new Vector2(1 + i * Cell, 3));
                p.LineTo(new Vector2(1 + i * Cell, High - 3));
                p.Stroke();
            }
        }

        static void Block(Painter2D p, float x, float y, float w, float h, float r)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(x + r, y));
            p.LineTo(new Vector2(x + w - r, y));
            p.ArcTo(new Vector2(x + w, y), new Vector2(x + w, y + r), r);
            p.LineTo(new Vector2(x + w, y + h - r));
            p.ArcTo(new Vector2(x + w, y + h), new Vector2(x + w - r, y + h), r);
            p.LineTo(new Vector2(x + r, y + h));
            p.ArcTo(new Vector2(x, y + h), new Vector2(x, y + h - r), r);
            p.LineTo(new Vector2(x, y + r));
            p.ArcTo(new Vector2(x, y), new Vector2(x + r, y), r);
            p.ClosePath();
        }
    }
}
