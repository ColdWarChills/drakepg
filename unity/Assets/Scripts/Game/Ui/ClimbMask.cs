using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // One crease down the middle. Separate silhouettes so the six masks also read without colour.
    internal sealed class ClimbMask : VisualElement
    {
        // Per mask id (Ranger, Fire, Necromancer, Thorn, Storm, Frost): its light colour, its dark, its name.
        public static readonly long[] Tints = { 0x62dcff, 0xff956b, 0xc3acff, 0x8ade5e, 0xffd23c, 0xeaf4ff };
        public static readonly long[] Darks = { 0x0f4a63, 0x932f32, 0x503472, 0x2c5a22, 0x6e5210, 0x4f5f70 };
        public static readonly string[] Names = Drakepg.Rules.ClimbBook.MaskNames;
        int kind;
        bool painted;
        public int Kind
        {
            get => kind;
            set { if (kind != value) { kind = value; Picture(); } }
        }

        public ClimbMask(VisualElement parent, float x, float y, float side, int type)
        {
            kind = type;
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, x, y, .5f, .5f);
            Ui.Size(this, side, side);
            parent.Add(this);
            style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            generateVisualContent += Draw;
            Picture();
        }

        /// <summary>The painted mask when its picture exists (scripts/climb_art.py), else the cut crest below.</summary>
        void Picture()
        {
            var art = MaskClimbScreen.MaskPainted(kind) ? Art.Get(MaskClimbScreen.MaskArtKeys[kind]) : null;
            painted = art != null;
            style.backgroundImage = painted ? new StyleBackground(art) : new StyleBackground(StyleKeyword.None);
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (painted) return;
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
                else if (kind == Thorn)
                {
                    // A green bark face with a crown of thorns growing up and a thorn out of each cheek.
                    Paper(bone,s, 0,95, 25,85, 40,64, 53,57, 45,46, 53,24, 41,34, 38,9, 29,30, 18,5, 11,28, 0,10);
                    Paper(lit?0x5fb84a:0x347f2e,s, 0,90, 23,81, 36,62, 46,56, 41,46, 46,31, 38,38, 35,18, 28,35, 18,14, 12,33, 0,18);
                    Paper(lit?0xb9ee88:0x79c656,s, 0,50, 31,40, 21,57, 0,63);
                    Paper(0x1f4a1c,s, 33,58, 44,55, 35,66);
                    Paper(ink,s, 3,58, 31,47, 26,61, 9,67);
                    Paper(bone,s, 9,58, 24,52, 20,59, 12,61);
                    Paper(ink,s, 0,77, 11,80, 0,86);
                    Paper(gold,s, 0,23, 5,35, 0,43);
                }
                else if (kind == Storm)
                {
                    // A yellow hood with zigzag lightning edges down both sides and a dark cloud band across the eyes.
                    Paper(bone,s, 0,96, 20,90, 30,72, 43,66, 35,53, 49,41, 39,31, 47,9, 26,21, 0,13);
                    Paper(lit?0xffd84a:0xd99a1c,s, 0,91, 18,86, 27,70, 37,64, 30,53, 42,41, 33,32, 39,17, 25,27, 0,19);
                    Paper(0x3b3450,s, 0,41, 38,33, 33,46, 25,56, 0,58);
                    Paper(0xfff4b8,s, 5,49, 29,41, 24,51, 9,53);
                    Paper(ink,s, 12,48, 22,45, 19,50, 13,51);
                    Paper(lit?0xfffbe6:0xffe788,s, 0,21, 8,29, 3,31, 9,40, 0,36);
                    Paper(ink,s, 0,74, 10,72, 4,81);
                }
                else if (kind == Frost)
                {
                    // A pale ice face cut in facets: crystal shards standing up off the brow and out of the temples, a pointed chin.
                    Paper(bone,s, 0,99, 24,81, 36,60, 52,52, 39,42, 50,16, 30,28, 22,1, 11,24, 0,13);
                    Paper(lit?0xeef8ff:0xa9c4da,s, 0,93, 22,78, 33,58, 46,53, 35,43, 45,22, 29,33, 22,8, 12,30, 0,19);
                    Paper(lit?0xffffff:0xc9dcea,s, 0,62, 26,55, 18,74, 0,86);
                    Paper(lit?0xc8e2f4:0x7f9fba,s, 22,8, 29,33, 18,30);
                    Paper(0x1d3550,s, 2,52, 28,44, 22,58, 6,60);
                    Paper(0x9fe8ff,s, 8,52, 22,48, 18,55, 10,56);
                    Paper(0xb9a8ff,s, 0,26, 6,34, 0,42);
                    Paper(0x1d3550,s, 0,80, 8,79, 0,84);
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
