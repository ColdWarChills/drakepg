using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// A mask's round block (2026-12-23, his wish, as in Crusaders Quest): a disc of folded paper with his face on it, a gold rim and
    /// his light behind it, so it is seen at once among the square ones. In the row and on the card that gives it.
    /// </summary>
    internal sealed class RoadRound : VisualElement
    {
        const float Wide = 99;
        static readonly Color GoldTop = Design.Hex(0xffe7a6), GoldLow = Design.Hex(0xb8791f), Dark = Design.Hex(0x0c0812);
        readonly int kind;
        readonly bool bare;
        bool lit;

        /// <summary>The pointer is on it.</summary>
        public bool Lit { set { if (lit != value) { lit = value; MarkDirtyRepaint(); } } }

        /// <summary>In the box of a block (`w` wide, `h` high). `bare`: without the light behind it, where it lies in its hole on a card.</summary>
        public RoadRound(VisualElement parent, float x, float y, float w, float h, int kind, bool bare = false)
        {
            this.kind = kind;
            this.bare = bare;
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, x, y);
            Ui.Size(this, w, h);
            parent.Add(this);
            generateVisualContent += Draw;
            new ClimbMask(this, w * .5f, h * .5f, 71 * w / Wide, kind);
        }

        void Draw(MeshGenerationContext ctx)
        {
            float w = contentRect.width, u = w / Wide, r = 47.5f * u;
            if (w <= 0) return;
            var mid = new Vector2(w * .5f, contentRect.height * .5f);
            var light = MaskClimbScreen.Light(kind);
            // Ram's is the ivory of his horns, as on his square ones: Fire is red already.
            var paper = kind == 8 ? Design.Hex(0xe0c79a) : PaperPiece.Fill(kind);
            light.a = lit ? .85f : .55f;
            // The painter's edges are smooth at any size, a bare mesh has steps: every outline here is the painter's.
            var round = RoadCut.Circle(mid, r, 72);
            if (!bare)
            {
                ClimbRack.Glow(ctx, mid, r * 1.32f, r * 1.32f, light);
                RoadCut.Fill(ctx, RoadCut.Moved(round, 0, 3.6f * u), Dark);
            }
            RoadCut.Fill(ctx, round, lit ? Color.white : GoldTop, lit ? GoldTop : GoldLow);
            float inner = r - 4.5f * u;
            Folds(ctx, mid, inner, Color.Lerp(paper, Color.white, .55f), Color.Lerp(paper, Color.white, .16f), Color.Lerp(paper, Dark, .34f));
            RoadCut.Rim(ctx, RoadCut.Circle(mid, inner, 72), Color.Lerp(GoldLow, Dark, .45f), 2 * u);
        }

        // Pleats, every second one in the shade, and lighter to the middle.
        static void Folds(MeshGenerationContext ctx, Vector2 mid, float r, Color inner, Color lit, Color shade)
        {
            const int N = 22;
            var mesh = ctx.Allocate(N * 4, N * 6);
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2 / N, b = (i + 1) * Mathf.PI * 2 / N;
                var c = i % 2 == 0 ? lit : shade;
                var core = Color.Lerp(inner, c, .25f);
                Vector2 da = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), db = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                foreach (var (d, far, ink) in new[] { (da, .12f, core), (da, 1f, c), (db, 1f, c), (db, .12f, core) })
                    mesh.SetNextVertex(new Vertex { position = new Vector3(mid.x + d.x * r * far, mid.y + d.y * r * far, Vertex.nearZ), tint = ink });
                foreach (int v in new[] { 0, 1, 2, 0, 2, 3 }) mesh.SetNextIndex((ushort)(i * 4 + v));
            }
        }
    }
}
