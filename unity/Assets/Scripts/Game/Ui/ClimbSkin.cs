using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The climb's screens in two looks (2026-12-22): the painted one (dark glass, ivory words, a gold line) and the cut
    /// paper one from before it (F5 in a fight). Every panel, word and button takes its colours here, so a screen is laid
    /// out once and wears either.
    /// </summary>
    internal static class ClimbSkin
    {
        public static bool Paper => MaskClimbScreen.PaperLook;

        static readonly Color PaperSheet = Design.Hex(0xfff4dc), PaperWords = Design.Hex(0x2b1a0c), PaperQuiet = new Color(.36f, .34f, .33f),
            GlassSheet = Design.Hex(0x121722), GlassWords = Design.Hex(0xf4ead6), GlassQuiet = Design.Hex(0xa3a9b6), Dark = Design.Hex(0x120d06);

        /// <summary>A panel's own colour (and the rim of words on the stage).</summary>
        public static Color Sheet => Paper ? PaperSheet : GlassSheet;
        public static Color Words => Paper ? PaperWords : GlassWords;
        public static Color Quiet => Paper ? PaperQuiet : GlassQuiet;
        /// <summary>What is best, won or paid for.</summary>
        public static Color Gold => Paper ? Design.Hex(0xb87a10) : Design.Hex(0xf0bf55);
        /// <summary>What hurts or is missing.</summary>
        public static Color Bad => Paper ? Design.Hex(0xb8321e) : Design.Hex(0xff7a5c);
        public static Color Good => Paper ? Design.Hex(0x2f7d2a) : Design.Hex(0x9fe08a);
        /// <summary>A row card's sheet, and the line and small words on it.</summary>
        public static Color CardSheet => Paper ? Design.Hex(0xfff1c9) : Design.Hex(0x221a10);
        public static Color CardLine => Paper ? RowCardArt.Rim : Design.Hex(0xf0bf55);

        /// <summary>Words on something filled with a colour: dark on a light one, ivory on a dark one.</summary>
        public static Color On(Color fill) => Paper ? PaperSheet : Felt.IsDark(fill) ? GlassWords : Dark;

        /// <summary>A mask's colour for words and lines on a panel.</summary>
        public static Color Of(int kind) => Paper ? Design.Hex(ClimbMask.Darks[kind]) : Color.Lerp(Design.Hex(ClimbMask.Tints[kind]), Color.white, .12f);
        /// <summary>The same, on paper a shade of the block's own colour (the cards and the end panel).</summary>
        public static Color Edge(int kind) => Paper ? PaperPiece.Rim(kind) : Of(kind);
        /// <summary>A mask's colour filled softly behind something.</summary>
        public static Color Wash(int kind, float a) { var c = Design.Hex(ClimbMask.Tints[kind]); c.a = Paper ? a : a * .6f; return c; }

        /// <summary>The corners: paper is cut round, glass nearly square; a true pill or disc stays one.</summary>
        public static float Corner(float radius, float w, float h) =>
            Paper || w > 0 && h > 0 && radius >= Mathf.Min(w, h) * .48f ? radius : Mathf.Min(radius, 4);
        public static float Line(float width) => Paper ? width : Mathf.Min(width, 2);

        // --- Shapes with light in them: vertex colours, so no picture and no steps at any size ---

        /// <summary>A convex outline (clockwise on the screen) filled from one colour at the top to another at the foot.</summary>
        public static void Shade(MeshGenerationContext ctx, Vector2[] pts, int n, Color top, Color foot, float y0, float y1)
        {
            if (n < 3) return;
            var mesh = ctx.Allocate(n + 1, n * 3);
            var mid = Vector2.zero;
            for (int i = 0; i < n; i++) mid += pts[i];
            mid /= n;
            Color At(float y) => Color.Lerp(top, foot, Mathf.InverseLerp(y0, y1, y));
            void Put(Vector2 p) => mesh.SetNextVertex(new Vertex { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = At(p.y) });
            Put(mid);
            for (int i = 0; i < n; i++) Put(pts[i]);
            for (int i = 0; i < n; i++)
            {
                mesh.SetNextIndex(0);
                mesh.SetNextIndex((ushort)(1 + i));
                mesh.SetNextIndex((ushort)(1 + (i + 1) % n));
            }
        }

        /// <summary>A rectangle with a colour in each corner (top left, top right, bottom right, bottom left).</summary>
        public static void Quad(MeshGenerationContext ctx, Rect r, Color a, Color b, Color c, Color d)
        {
            var mesh = ctx.Allocate(4, 6);
            mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMin, r.yMin, Vertex.nearZ), tint = a });
            mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMax, r.yMin, Vertex.nearZ), tint = b });
            mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMax, r.yMax, Vertex.nearZ), tint = c });
            mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMin, r.yMax, Vertex.nearZ), tint = d });
            foreach (ushort i in new ushort[] { 0, 1, 2, 0, 2, 3 }) mesh.SetNextIndex(i);
        }

        static readonly Vector2[] outline = new Vector2[4 * 7];

        /// <summary>A rounded rectangle's outline, clockwise from the top left; how many points.</summary>
        public static Vector2[] Round(Rect box, float r, out int n)
        {
            n = 0;
            r = Mathf.Clamp(r, 0, Mathf.Min(box.width, box.height) * .5f);
            for (int c = 0; c < 4; c++)
            {
                var at = new Vector2(c == 0 || c == 3 ? box.xMin + r : box.xMax - r, c < 2 ? box.yMin + r : box.yMax - r);
                for (int i = 0; i <= 6; i++)
                {
                    float a = (180 + 90 * c + 15 * i) * Mathf.Deg2Rad;
                    outline[n++] = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                }
            }
            return outline;
        }
    }
}
