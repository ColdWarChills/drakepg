using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // One crease down the middle. Separate silhouettes so the three moves also read without colour.
    internal sealed class ClimbMask : VisualElement
    {
        public static readonly long[] Tints = { 0x62dcff, 0xff956b, 0xc3acff };
        public static readonly long[] Darks = { 0x0f4a63, 0x932f32, 0x503472 };
        public static readonly string[] Names = { "Ranger", "Fire", "Necromancer" };
        int kind;
        public int Kind
        {
            get => kind;
            set { if (kind != value) { kind = value; MarkDirtyRepaint(); } }
        }

        public ClimbMask(VisualElement parent, float x, float y, float side, int type)
        {
            kind = type;
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, x, y, .5f, .5f);
            Ui.Size(this, side, side);
            parent.Add(this);
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float k = contentRect.width / 100;
            Shapes(kind, (ink, side, xy) =>
            {
                p.fillColor = Design.Hex(ink);
                p.BeginPath();
                p.MoveTo(new Vector2(50 + xy[0]*side, xy[1])*k);
                for (int i = 2; i < xy.Length; i += 2)
                    p.LineTo(new Vector2(50 + xy[i]*side, xy[i+1])*k);
                p.ClosePath();
                p.Fill();
            });
        }

        /// <summary>
        /// The mask's cut pieces in drawing order, in a 100 x 100 box: `paper(ink, side, xy)` gets each piece once per
        /// half (side -1 left, 1 right; x is measured out from the crease at 50). The icon draws them; the climb also
        /// prints them into a picture for the big mask behind the hero (MaskClimbPayoff.cs).
        /// </summary>
        internal static void Shapes(int kind, System.Action<long, int, float[]> paper)
        {
            void Paper(long ink, int side, params float[] xy) => paper(ink, side, xy);
            const long ink = 0x152535, bone = 0xfff0cc, gold = 0xffca53;
            for (int s = -1; s <= 1; s += 2)
            {
                bool lit = s < 0;
                if (kind == Bow)
                {
                    Paper(bone,s, 0,95, 29,78, 40,51, 49,13, 19,25, 0,12);
                    Paper(lit?0x2fa8d8:0x16729e,s, 0,90, 26,74, 37,47, 45,18, 19,31, 0,18);
                    Paper(lit?0xaeeeff:0x5cc4ea,s, 0,49, 42,25, 24,50, 0,60);
                    Paper(ink,s, 0,55, 33,41, 28,63, 10,73, 0,68);
                    Paper(bone,s, 7,57, 25,50, 21,59, 12,62);
                    Paper(lit?gold:0xe37c35,s, 0,54, 9,66, 0,96);
                    Paper(gold,s, 0,21, 6,34, 0,41);
                }
                else if (kind == Fire)
                {
                    Paper(bone,s, 0,96, 42,63, 36,53, 47,14, 19,29, 0,2);
                    Paper(lit?0xff6542:0xc53530,s, 0,91, 36,62, 31,53, 42,20, 17,35, 0,9);
                    Paper(lit?gold:0xf08637,s, 0,56, 13,38, 0,13);
                    Paper(0x671f34,s, 41,24, 21,39, 31,47);
                    Paper(bone,s, 0,91, 14,60, 33,58, 21,75);
                    Paper(ink,s, 5,60, 31,49, 22,63, 12,66);
                    Paper(ink,s, 0,76, 8,76, 0,85);
                }
                else
                {
                    Paper(bone,s, 0,92, 17,92, 20,76, 36,70, 32,47, 45,31, 39,5, 28,27, 21,24, 0,16);
                    Paper(lit?0xb69ce6:0x8660c0,s, 0,89, 15,88, 17,73, 32,67, 29,45, 40,30, 38,15, 29,34, 20,29, 0,20);
                    Paper(lit?bone:0xddd2ef,s, 0,85, 13,85, 15,70, 27,65, 24,44, 0,29);
                    Paper(ink,s, 3,56, 25,45, 22,62, 9,66);
                    Paper(0xb78bff,s, 8,57, 19,53, 14,60);
                    Paper(ink,s, 0,62, 5,72, 0,71);
                    Paper(ink,s, 5,86, 6,75, 9,87);
                    Paper(gold,s, 0,24, 6,36, 0,46);
                }
            }
        }
    }
}
