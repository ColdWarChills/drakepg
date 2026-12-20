using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // A block in the climb's row as a full card (the look pass of 2026-12-19). Each mask owns a hue, a direction and a
    // silhouette, so the row reads at a glance: Fire a horizontal blast to the right, Ranger a volley of arrows straight
    // down, Necromancer a sweeping arc around a skull, Thorn a bramble growing up, Storm a bolt coming down from the far
    // side, Frost ice shards bursting out from the middle. Flat cut paper, drawn in code.
    internal sealed class ClimbCard : VisualElement
    {
        static readonly long[] Backs = { 0x0a2c44, 0x55101a, 0x260c46, 0x0f2e16, 0x2f2606, 0x1a2636, 0x2a2218, 0x0c2a24, 0x3a1206, 0x0e1a2e };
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
            else if (kind == Thorn)
            {
                // A bramble growing straight up out of the ground: a thick stem that bends, two side shoots, thorns all
                // along them, a pointed bud at the top.
                Poly(0x1f4a1c, 1, 6, H - 4, 94, H - 4, 80, H - 12, 62, H - 9, 50, H - 15, 36, H - 9, 20, H - 12);
                float[] stem = { 50, H - 10, 44, H * .72f, 56, H * .5f, 46, H * .3f, 52, 14 };
                for (int i = 0; i + 3 < stem.Length; i += 2)
                {
                    Line(0x2f7a2a, 1, 11, stem[i], stem[i + 1], stem[i + 2], stem[i + 3]);
                    Line(0x8fe06a, 1, 3.2f, stem[i] - 1.5f, stem[i + 1], stem[i + 2] - 1.5f, stem[i + 3]);
                }
                Line(0x2f7a2a, 1, 7, 46, H * .62f, 22, H * .44f);
                Line(0x2f7a2a, 1, 7, 53, H * .42f, 80, H * .26f);
                Line(0x8fe06a, 1, 2.2f, 45, H * .62f, 23, H * .45f);
                Line(0x8fe06a, 1, 2.2f, 53, H * .41f, 79, H * .27f);
                Poly(0x2f7a2a, 1, 22, H * .44f - 10, 30, H * .44f + 2, 14, H * .44f + 4);
                Poly(0x2f7a2a, 1, 80, H * .26f - 10, 88, H * .26f + 2, 72, H * .26f + 4);
                Poly(0xc8f59a, 1, 52, 2, 59, 18, 52, 24, 45, 18);
                foreach (var (x, y, d) in new[] { (39f, H * .78f, -1f), (49f, H * .64f, 1f), (61f, H * .5f, 1f), (40f, H * .38f, -1f),
                             (58f, H * .3f, 1f), (45f, H * .16f, -1f), (32f, H * .52f, 1f), (68f, H * .34f, -1f) })
                    Poly(0xe9ffd0, 1, x, y - 4, x + 12 * d, y - 9, x, y + 4);
                Poly(0x5fb85a, 1, 60, H * .74f, 82, H * .64f, 92, H * .7f, 74, H * .8f);
                Poly(0xb9ee88, 1, 63, H * .73f, 82, H * .66f, 76, H * .74f);
            }
            else if (kind == Storm)
            {
                // A jagged bolt coming down from the far side: a dark cloud at the top right, the bolt zigzags to the
                // bottom left, a white-hot core, sparks where it lands.
                Poly(0x3b3450, 1, 40, 4, 58, 0, 74, 6, 92, 2, 100, 10, 100, 26, 84, 30, 64, 24, 46, 26, 36, 16);
                Poly(0x5a5272, 1, 52, 6, 70, 9, 88, 7, 96, 14, 82, 20, 60, 16);
                float[] bolt = { 78, 22, 58, H * .36f, 72, H * .42f, 40, H * .64f, 54, H * .68f, 14, H - 8 };
                for (int i = 0; i + 3 < bolt.Length; i += 2)
                    Line(0xffb020, 1, 15, bolt[i], bolt[i + 1], bolt[i + 2], bolt[i + 3]);
                for (int i = 0; i + 3 < bolt.Length; i += 2)
                    Line(0xffd84a, 1, 9, bolt[i], bolt[i + 1], bolt[i + 2], bolt[i + 3]);
                for (int i = 0; i + 3 < bolt.Length; i += 2)
                    Line(0xfffbe6, 1, 3.2f, bolt[i], bolt[i + 1], bolt[i + 2], bolt[i + 3]);
                Line(0xffd84a, .8f, 3, 58, H * .36f, 34, H * .4f);
                Line(0xffd84a, .8f, 3, 40, H * .64f, 22, H * .58f);
                foreach (var (x, y) in new[] { (8f, H - 20), (26f, H - 6), (4f, H - 4), (30f, H - 18) })
                    Poly(0xfff1a8, 1, x, y - 4, x + 4, y, x, y + 4, x - 4, y);
                foreach (var x in new[] { 18f, 34f, 62f, 86f })
                    Line(0xb7aee0, .3f, 1.4f, x, 30, x - 8, 30 + H * .2f);
            }
            else if (kind == Frost)
            {
                // Ice shards bursting out from the middle: six angular crystals with a lit face and a shade face, round a
                // white core, snow specks between them.
                var c = new Vector2(50, m);
                for (int i = 0; i < 6; i++)
                {
                    float a = (i * 60 - 90) * Mathf.Deg2Rad, len = i % 2 == 0 ? 44 : 34, w = i % 2 == 0 ? 9 : 7;
                    Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), n = new Vector2(-d.y, d.x);
                    Vector2 tip = c + d * len, mid = c + d * (len * .62f), root = c + d * 8;
                    Vector2 l = mid + n * w, r = mid - n * w;
                    Poly(0xf4fbff, 1, root.x + n.x * 4, root.y + n.y * 4, l.x + n.x * 2, l.y + n.y * 2, tip.x + d.x * 3, tip.y + d.y * 3,
                        r.x - n.x * 2, r.y - n.y * 2, root.x - n.x * 4, root.y - n.y * 4);
                    Poly(0xb9e3fb, 1, root.x, root.y, l.x, l.y, tip.x, tip.y);
                    Poly(0x6f9fc8, 1, root.x, root.y, tip.x, tip.y, r.x, r.y);
                }
                Poly(0xffffff, 1, 50, m - 11, 59, m - 5, 59, m + 5, 50, m + 11, 41, m + 5, 41, m - 5);
                Poly(0xa9d6f6, 1, 50, m - 6, 54, m, 50, m + 6, 46, m);
                foreach (var (x, y) in new[] { (12f, 12f), (88f, 16f), (16f, H - 14), (86f, H - 18), (30f, m + 30), (72f, m - 32) })
                    Poly(0xe6f4ff, .8f, x, y - 2.5f, x + 2.5f, y, x, y + 2.5f, x - 2.5f, y);
            }
            else if (kind == Stone)
            {
                // A wall of cut stone, three rows, a green mend cross on the middle block.
                float bh = (H - 16) / 3f;
                for (int r = 0; r < 3; r++)
                {
                    float y0 = 8 + r * bh, off = r % 2 == 0 ? 0 : 24;
                    for (float x0 = -24 + off; x0 < 100; x0 += 48)
                    {
                        float a0 = Mathf.Max(4, x0 + 2), a1 = Mathf.Min(96, x0 + 46);
                        if (a1 - a0 < 8) continue;
                        Poly(0x4a3f33, 1, a0, y0 + 2, a1, y0 + 2, a1, y0 + bh - 2, a0, y0 + bh - 2);
                        Poly(r == 1 ? 0xc9b89a : 0xa8987c, 1, a0 + 2, y0 + 3, a1 - 2, y0 + 3, a1 - 4, y0 + bh - 6, a0 + 2, y0 + bh - 5);
                    }
                }
                Poly(0x86e07c, 1, 46, m - 13, 54, m - 13, 54, m - 4, 63, m - 4, 63, m + 4, 54, m + 4, 54, m + 13, 46, m + 13, 46, m + 4, 37, m + 4, 37, m - 4, 46, m - 4);
            }
            else if (kind == Shell)
            {
                // A sea-green shell dome over the ground, its plates outlined, a pale rim.
                Poly(0x0f3a30, 1, 6, m + 30, 14, m - 6, 32, m - 30, 50, m - 36, 68, m - 30, 86, m - 6, 94, m + 30);
                Poly(0x2fa58a, 1, 11, m + 26, 18, m - 4, 34, m - 25, 50, m - 31, 66, m - 25, 82, m - 4, 89, m + 26);
                Poly(0x8fe3c8, 1, 40, m - 16, 60, m - 16, 66, m + 2, 50, m + 14, 34, m + 2);
                Poly(0x5cc4a8, 1, 20, m + 2, 32, m - 10, 36, m + 8, 26, m + 22, 14, m + 22);
                Poly(0x5cc4a8, 1, 80, m + 2, 68, m - 10, 64, m + 8, 74, m + 22, 86, m + 22);
                Poly(0xe8fff4, 1, 4, m + 28, 96, m + 28, 92, m + 36, 8, m + 36);
            }
            else if (kind == Ram)
            {
                // A curled horn driving left to right, speed streaks behind it.
                foreach (var (y, w) in new[] { (m - 26f, 30f), (m, 40f), (m + 26f, 26f) })
                    Line(0xff9a6a, .7f, 3, 4, y, 4 + w, y);
                Poly(0x3a1308, 1, 30, m - 34, 70, m - 30, 94, m - 6, 92, m + 18, 74, m + 34, 52, m + 30, 62, m + 14, 70, m - 2, 58, m - 14, 34, m - 12);
                Poly(0xd8602f, 1, 34, m - 29, 68, m - 25, 88, m - 5, 86, m + 15, 72, m + 28, 58, m + 26, 66, m + 13, 74, m - 3, 60, m - 19, 36, m - 17);
                Poly(0xffd0b0, 1, 40, m - 26, 66, m - 22, 80, m - 8, 66, m - 12);
            }
            else if (kind == Fang)
            {
                // A bite: two rows of white fangs closing on the middle, dark steel jaws.
                Poly(0x1d2f4a, 1, 4, 6, 96, 6, 96, m - 4, 4, m - 4);
                Poly(0x1d2f4a, 1, 4, m + 4, 96, m + 4, 96, H - 6, 4, H - 6);
                Poly(0x4e6f96, 1, 4, 6, 96, 6, 96, 14, 4, 14);
                Poly(0x4e6f96, 1, 4, H - 14, 96, H - 14, 96, H - 6, 4, H - 6);
                foreach (var x in new[] { 14f, 38f, 62f, 86f })
                    Poly(0xf4f8ff, 1, x - 9, m - 6, x + 9, m - 6, x, m + (x == 38f || x == 62f ? 16 : 8));
                foreach (var x in new[] { 26f, 50f, 74f })
                    Poly(0xdfe8f5, 1, x - 8, m + 6, x + 8, m + 6, x, m - (x == 50f ? 14 : 8));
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
