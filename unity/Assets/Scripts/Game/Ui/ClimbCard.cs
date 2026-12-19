using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // A block in the climb's row as a full card (the look pass of 2026-12-19). Each mask owns a hue, a direction and a
    // silhouette, so the row reads at a glance: Fire a horizontal blast to the right, Ranger a volley of arrows straight
    // down, Necromancer a sweeping arc around a skull. Flat cut paper, drawn in code.
    internal sealed class ClimbCard : VisualElement
    {
        static readonly long[] Backs = { 0x0a2c44, 0x55101a, 0x260c46 };
        int kind;
        public int Kind
        {
            get => kind;
            set { if (kind != value) { kind = value; MarkDirtyRepaint(); } }
        }

        public ClimbCard(VisualElement parent, float x, float y, float w, float h, int type)
        {
            kind = type;
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, x, y);
            Ui.Size(this, w, h);
            parent.Add(this);
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float k = contentRect.width / 100, H = contentRect.height / k;
            Vector2 P(float x, float y) => new Vector2(x, y) * k;
            void Poly(long color, float alpha, params float[] xy)
            {
                p.fillColor = Design.Hex(color, alpha);
                p.BeginPath();
                p.MoveTo(P(xy[0], xy[1]));
                for (int i = 2; i < xy.Length; i += 2) p.LineTo(P(xy[i], xy[i + 1]));
                p.ClosePath();
                p.Fill();
            }
            void Line(long color, float alpha, float width, float ax, float ay, float bx, float by)
            {
                p.strokeColor = Design.Hex(color, alpha);
                p.lineWidth = width * k;
                p.lineCap = LineCap.Round;
                p.BeginPath();
                p.MoveTo(P(ax, ay));
                p.LineTo(P(bx, by));
                p.Stroke();
            }
            Poly(Backs[kind], 1, 0, 0, 100, 0, 100, H, 0, H);
            float m = H / 2;
            if (kind == Fire)
            {
                // A blast that runs left to right: wide red tongues, orange, gold, a white-hot core, a hard point.
                Poly(0x8c1c22, 1, 0, m - 40, 40, m - 30, 70, m - 14, 98, m, 70, m + 14, 40, m + 30, 0, m + 40, 14, m);
                Poly(0xe8452a, 1, 0, m - 30, 34, m - 24, 64, m - 10, 94, m, 64, m + 10, 34, m + 24, 0, m + 30, 18, m + 8, 10, m);
                Poly(0xff8a2a, 1, 6, m - 19, 40, m - 14, 66, m - 6, 92, m, 66, m + 6, 40, m + 14, 6, m + 19, 22, m);
                Poly(0xffc43d, 1, 16, m - 10, 50, m - 7, 90, m, 50, m + 7, 16, m + 10, 30, m);
                Poly(0xfff4d6, 1, 30, m - 3.5f, 66, m - 2, 88, m, 66, m + 2, 30, m + 3.5f);
                foreach (var (y, w) in new[] { (m - 47f, 22f), (m + 46f, 28f), (m - 34f, 12f) })
                    Line(0xffd9a0, .8f, 2.2f, 4, y, 4 + w, y);
                foreach (var (x, y) in new[] { (78f, m - 32f), (86f, m + 27f), (58f, m + 38f), (62f, m - 41f) })
                    Poly(0xffc43d, 1, x, y - 3.5f, x + 3.5f, y, x, y + 3.5f, x - 3.5f, y);
            }
            else if (kind == Bow)
            {
                // A volley falling straight down: three arrows, the middle one lower, rain streaks behind.
                foreach (var x in new[] { 12f, 38f, 63f, 88f })
                    Line(0x5fd6ff, .35f, 1.6f, x, 4, x, H * .55f);
                foreach (var (x, y0) in new[] { (25f, 8f), (50f, 22f), (75f, 8f) })
                {
                    float y1 = y0 + H * .62f;
                    Poly(0x7fe8ff, 1, x - 9, y0, x - 2, y0 + 12, x - 2, y0 + 20, x - 9, y0 + 9);
                    Poly(0x7fe8ff, 1, x + 9, y0, x + 2, y0 + 12, x + 2, y0 + 20, x + 9, y0 + 9);
                    Poly(0xe6fbff, 1, x - 2.2f, y0 + 4, x + 2.2f, y0 + 4, x + 2.2f, y1, x - 2.2f, y1);
                    Poly(0x1d8fc4, 1, x - 11, y1 - 2, x, y1 - 7, x, y1 + 17);
                    Poly(0xffffff, 1, x + 11, y1 - 2, x, y1 - 7, x, y1 + 17);
                }
                Poly(0x3fd0ff, .55f, 8, H - 9, 92, H - 9, 84, H - 4, 16, H - 4);
            }
            else
            {
                // A sweeping arc around a skull: violet sweep with a pale inner edge, its head pointing on round.
                var c = P(50, m);
                p.lineCap = LineCap.Butt;
                p.strokeColor = Design.Hex(0x8a52ff);
                p.lineWidth = 15 * k;
                p.BeginPath();
                p.Arc(c, 36 * k, 200, 470);
                p.Stroke();
                p.strokeColor = Design.Hex(0xd8c4ff);
                p.lineWidth = 4.5f * k;
                p.BeginPath();
                p.Arc(c, 31 * k, 215, 465);
                p.Stroke();
                float a = 470 * Mathf.Deg2Rad;
                Vector2 tip = new Vector2(50 + 36 * Mathf.Cos(a), m + 36 * Mathf.Sin(a));
                Vector2 tangent = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)), normal = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 front = tip + tangent * 17, outer = tip + normal * 14, inner = tip - normal * 14;
                Poly(0x8a52ff, 1, front.x, front.y, outer.x, outer.y, inner.x, inner.y);
                // The skull.
                Poly(0xf1e8ff, 1, 36, m - 6, 38, m - 18, 50, m - 24, 62, m - 18, 64, m - 6, 59, m + 4, 58, m + 12, 42, m + 12, 41, m + 4);
                Poly(0x2a0f4a, 1, 40, m - 8, 47, m - 11, 48, m - 2, 42, m);
                Poly(0x2a0f4a, 1, 60, m - 8, 53, m - 11, 52, m - 2, 58, m);
                Poly(0xffcf4a, 1, 44, m - 7, 46, m - 5, 44, m - 3, 42, m - 5);
                Poly(0xffcf4a, 1, 56, m - 7, 58, m - 5, 56, m - 3, 54, m - 5);
                Poly(0x2a0f4a, 1, 48.5f, m + 2, 51.5f, m + 2, 50, m + 6);
                for (int i = 0; i < 6; i++)
                {
                    float b = (30 + i * 60) * Mathf.Deg2Rad;
                    float x = 50 + 46 * Mathf.Cos(b), y = m + 46 * Mathf.Sin(b);
                    Poly(0xffcf4a, 1, x, y - 3, x + 3, y, x, y + 3, x - 3, y);
                }
            }
        }
    }
}
