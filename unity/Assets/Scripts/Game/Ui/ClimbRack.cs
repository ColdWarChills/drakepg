using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The dark card the climb's furniture is cut from (2026-12-22): sheets that lie on the stage with their shade and their
    /// thickness, and holes cut into them for what stands inside. The light catches every cut from above. The fight's row, the
    /// bar at the foot of the city and the cards that open there.
    /// </summary>
    internal static class ClimbRack
    {
        static readonly Color Card = Design.Hex(0x2f2436), Foot = Design.Hex(0x1d1626), Cut = Design.Hex(0x120d18), Lit = new Color(1, .90f, .74f, .42f),
            Deep = Design.Hex(0x0a0710), Low = Design.Hex(0x140e1c);

        static void Fill(MeshGenerationContext ctx, Rect r, float c, Color top, Color low)
        {
            var pts = ClimbSkin.Round(r, c, out int n);
            ClimbSkin.Shade(ctx, pts, n, top, low, r.yMin, r.yMax);
        }

        /// <summary>The line of light along one side of a cut: its two corners and the way between them.</summary>
        static void Lip(MeshGenerationContext ctx, Rect r, float c, bool upper, Color line, float width)
        {
            var p = ctx.painter2D;
            p.strokeColor = line;
            p.lineWidth = width;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            float y = upper ? r.yMin : r.yMax, k = upper ? 1 : -1;
            p.MoveTo(new Vector2(r.xMin, y + k * c * 1.6f));
            p.ArcTo(new Vector2(r.xMin, y), new Vector2(r.xMin + c, y), c);
            p.LineTo(new Vector2(r.xMax - c, y));
            p.ArcTo(new Vector2(r.xMax, y), new Vector2(r.xMax, y + k * c * 1.6f), c);
            p.Stroke();
        }

        /// <summary>The ground falls away in the dark under the furniture: `soft` px of dusk, then to the foot of the screen.</summary>
        public static void Fall(MeshGenerationContext ctx, float top, float soft, float foot)
        {
            Color none = new Color(.02f, .027f, .043f, 0), mid = new Color(.02f, .027f, .043f, .78f), end = new Color(.02f, .027f, .043f, .95f);
            ClimbSkin.Quad(ctx, new Rect(-4, top, 1288, soft), none, none, mid, mid);
            ClimbSkin.Quad(ctx, new Rect(-4, top + soft, 1288, foot - top - soft), mid, mid, end, end);
        }

        /// <summary>A sheet: its shade on the ground, the thickness of its card, the sheet, the light on its upper cut.</summary>
        public static void Sheet(MeshGenerationContext ctx, Rect r, float corner)
        {
            var shade = new Color(0, 0, 0, .16f);
            for (int i = 3; i > 0; i--) Fill(ctx, new Rect(r.x - i * 2, r.y - i + 4, r.width + i * 4, r.height + i * 3), corner + i * 2, shade, shade);
            Fill(ctx, new Rect(r.x, r.y + 3.5f, r.width, r.height), corner, Cut, Cut);
            Fill(ctx, r, corner, Card, Foot);
            Lip(ctx, r, corner, true, Lit, 1.3f);
        }

        /// <summary>A hole cut into a sheet: the sheet's own shade falls into it from above, its lower cut catches the light.</summary>
        public static void Hole(MeshGenerationContext ctx, Rect r, float corner)
        {
            Fill(ctx, r, corner, Deep, Low);
            ClimbSkin.Quad(ctx, new Rect(r.x + 1, r.y + 1, r.width - 2, 16), new Color(0, 0, 0, .75f), new Color(0, 0, 0, .75f), Color.clear, Color.clear);
            Lip(ctx, r, corner, false, new Color(1, .90f, .74f, .24f), 1.2f);
        }

        /// <summary>A window in a sheet with a light burning behind it, as the tower's gate: what stands on it reads as cut out in
        /// front of the light. `light`: 0 dark, 1 burning, a little more under the pointer.</summary>
        public static void Lantern(MeshGenerationContext ctx, Rect r, float corner, float light)
        {
            Hole(ctx, r, corner);
            if (light <= 0) return;
            float k = Mathf.Min(1, light);
            Fill(ctx, r, corner, new Color(.42f, .20f, .05f, k), new Color(.56f, .28f, .07f, k));
            Glow(ctx, r.center, r.width * .5f, r.height * .5f, new Color(1, .62f, .20f, .95f * k));
            Glow(ctx, r.center + new Vector2(0, r.height * .04f), r.width * .40f, r.height * .42f, new Color(1, .90f, .62f, Mathf.Min(1, .80f * light)));
            ClimbSkin.Quad(ctx, new Rect(r.x + 1, r.y + 1, r.width - 2, 9), new Color(.16f, .05f, .02f, .55f * k), new Color(.16f, .05f, .02f, .55f * k), Color.clear, Color.clear);
            var p = ctx.painter2D;
            p.lineJoin = LineJoin.Round;
            p.strokeColor = new Color(1, .84f, .48f, .9f * k);
            p.lineWidth = 1.5f;
            Outline(p, r, corner);
            p.Stroke();
        }

        /// <summary>A rounded rectangle as the painter's path.</summary>
        public static void Outline(Painter2D p, Rect r, float corner)
        {
            var pts = ClimbSkin.Round(r, corner, out int n);
            p.BeginPath();
            p.MoveTo(pts[0]);
            for (int i = 1; i < n; i++) p.LineTo(pts[i]);
            p.ClosePath();
        }

        /// <summary>A soft round light: full in its middle, gone at its edge.</summary>
        public static void Glow(MeshGenerationContext ctx, Vector2 at, float rx, float ry, Color c)
        {
            const int N = 48, Rings = 7;
            var mesh = ctx.Allocate(1 + N * Rings, N * 3 + N * 6 * (Rings - 1));
            mesh.SetNextVertex(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = c });
            for (int ring = 1; ring <= Rings; ring++)
            {
                float k = ring / (float)Rings, fade = 1 - k * k * (3 - 2 * k);
                var tint = c; tint.a = c.a * fade;
                for (int i = 0; i < N; i++)
                {
                    float a = i * Mathf.PI * 2 / N;
                    mesh.SetNextVertex(new Vertex { position = new Vector3(at.x + Mathf.Cos(a) * rx * k, at.y + Mathf.Sin(a) * ry * k, Vertex.nearZ), tint = tint });
                }
            }
            void Index(int v) => mesh.SetNextIndex((ushort)v);
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                Index(0); Index(1 + i); Index(1 + j);
                for (int ring = 1; ring < Rings; ring++)
                {
                    int inner = 1 + (ring - 1) * N, outer = 1 + ring * N;
                    Index(inner + i); Index(outer + i); Index(outer + j);
                    Index(inner + i); Index(outer + j); Index(inner + j);
                }
            }
        }
    }

    /// <summary>A sheet of that dark card as an element of its own (a card that opens, a small one beside the bar).</summary>
    internal sealed class ClimbSheet : VisualElement
    {
        public ClimbSheet(VisualElement parent, float w, float h, float corner = 7)
        {
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, 0, 0);
            Ui.Size(this, w, h);
            parent.Add(this);
            generateVisualContent += ctx => ClimbRack.Sheet(ctx, new Rect(0, 0, w, h), corner);
        }
    }
}
