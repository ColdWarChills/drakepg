using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // One crease down the middle. Separate silhouettes so the six masks also read without colour.
    internal sealed class ClimbMask : VisualElement
    {
        // Per mask id (Ranger, Fire, Necromancer, Thorn, Storm, Frost): its light colour, its dark, its name.
        public static readonly long[] Tints = { 0x62dcff, 0xff956b, 0xc3acff, 0x8ade5e, 0xffd23c, 0xeaf4ff, 0xd6c6a8, 0x5fe0bc, 0xff7a4a, 0x9cc0ee };
        public static readonly long[] Darks = { 0x0f4a63, 0x932f32, 0x503472, 0x2c5a22, 0x6e5210, 0x4f5f70, 0x5a4a38, 0x1a5a4a, 0x7a2a14, 0x23385a };
        public static readonly string[] Names = Drakepg.Rules.ClimbBook.MaskNames;
        int kind;
        bool painted, onBlock;
        /// <summary>The face on a block of the row: where the block carries its own painting there is nothing more to draw.</summary>
        public bool OnBlock { set { if (onBlock != value) { onBlock = value; Picture(); } } }
        bool Hidden => onBlock && PaperPiece.Painted(kind);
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
            var art = FusedFace.Is(kind) ? FusedFace.Now : null;
            if (art == null && MaskClimbScreen.MaskPainted(kind)) art = Art.Get(MaskClimbScreen.MaskArtKeys[kind]);
            painted = art != null;
            style.backgroundImage = painted && !Hidden ? new StyleBackground(art) : new StyleBackground(StyleKeyword.None);
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (painted || Hidden) return;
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
                else if (kind == Stone)
                {
                    // A carved block of grey-brown rock: a heavy brow, slot eyes, a crack, a moss stone on the forehead.
                    Paper(bone,s, 0,96, 30,92, 44,74, 48,40, 40,10, 0,6);
                    Paper(lit?0xb8a88c:0x7d6c56,s, 0,91, 27,87, 40,71, 43,40, 36,14, 0,11);
                    Paper(lit?0xd8cbb0:0xa08e74,s, 0,40, 30,34, 38,44, 0,50);
                    Paper(0x3a3128,s, 6,56, 28,52, 26,62, 8,64);
                    Paper(0x3a3128,s, 20,18, 33,29, 27,31);
                    Paper(ink,s, 0,77, 15,77, 15,82, 0,82);
                    Paper(0x86e07c,s, 0,20, 5,28, 0,35);
                }
                else if (kind == Shell)
                {
                    // A sea-green turtle shell face, cut in plates, with a small beak.
                    Paper(bone,s, 0,97, 30,88, 47,62, 48,30, 30,8, 0,3);
                    Paper(lit?0x3fc6a0:0x1f8a70,s, 0,92, 27,84, 42,60, 43,31, 27,12, 0,8);
                    Paper(lit?0x9ff0d8:0x5cc4a8,s, 0,14, 16,22, 16,40, 0,46);
                    Paper(lit?0x7fe0c4:0x3fa88c,s, 20,24, 36,32, 36,47, 20,43);
                    Paper(0x0f3a30,s, 4,58, 26,52, 24,62, 8,65);
                    Paper(0xe8fff4,s, 10,57, 20,55, 17,60);
                    Paper(0x0f3a30,s, 0,77, 10,75, 0,85);
                }
                else if (kind == Ram)
                {
                    // A rust-red ram: a long face and a pale horn curling out of each side.
                    Paper(bone,s, 0,96, 18,90, 30,60, 52,62, 56,40, 44,16, 22,14, 0,10);
                    Paper(lit?0xe0663a:0xa8401e,s, 0,91, 16,86, 26,58, 30,30, 20,18, 0,15);
                    Paper(lit?0xffd0b0:0xd89a70,s, 30,58, 49,58, 52,40, 42,22, 26,20, 32,32, 40,36, 40,48, 32,50);
                    Paper(ink,s, 4,50, 22,44, 20,54, 8,56);
                    Paper(0xffd0b0,s, 10,50, 18,48, 15,52);
                    Paper(ink,s, 0,81, 8,79, 0,88);
                    Paper(gold,s, 0,20, 5,30, 0,38);
                }
                else if (kind == Fang)
                {
                    // A steel-blue wolf: tall ears, a pale muzzle, gold eyes and bared fangs.
                    Paper(bone,s, 0,97, 22,90, 40,66, 48,40, 46,2, 30,22, 0,18);
                    Paper(lit?0x5e86b8:0x34547e,s, 0,92, 20,86, 36,64, 43,40, 42,10, 29,28, 0,24);
                    Paper(lit?0xdfe8f5:0xa9bcd6,s, 0,64, 22,64, 18,84, 0,90);
                    Paper(ink,s, 4,48, 26,40, 24,52, 8,54);
                    Paper(0xffd23c,s, 10,47, 20,44, 18,49);
                    Paper(0x1d2f4a,s, 0,73, 18,71, 14,80, 0,82);
                    Paper(0xffffff,s, 5,73, 10,73, 8,81);
                    Paper(0xffffff,s, 13,72, 16,72, 15,78);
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
