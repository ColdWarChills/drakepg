using UnityEngine;

namespace Drakepg
{
    // What the masks room (Screens/MaskClimbRoom.cs) borrows from the climb, read only: each climb's inks, the masks'
    // pictures (drawn once off the main thread, shared with the fight's payoffs), the paper's small sprites, and where
    // the all-around view puts the hero and his masks on screen, so the room and the fight line up at the door.
    public sealed partial class MaskClimbScreen
    {
        /// <summary>One climb's paper colours: the wash ramp (dark to pale), its ink and its accent.</summary>
        internal struct Inks
        {
            public Color Dark, Low, High, Pale, Ink, Accent;
        }

        internal static Inks InksOf(int tier)
        {
            var t = ToneOf(tier);
            return new Inks { Dark = t.Dark, Low = t.Low, High = t.High, Pale = t.Pale, Ink = t.Ink, Accent = t.Accent };
        }

        /// <summary>The mask's picture, or null while it is still being drawn (call every frame until all six are in).</summary>
        internal static Sprite MaskPicture(int kind)
        {
            PrepareArt();
            FinishArt();
            return ghostSprites != null && kind >= 0 && kind < ghostSprites.Length ? ghostSprites[kind] : null;
        }

        internal static void PaperBits(out Sprite dot, out Sprite scrap, out Sprite feather)
        {
            MakePaperSprites();
            dot = dotSprite;
            scrap = scrapSprite;
            feather = featherSprite;
        }

        internal static Color FigureLight => StageLight;

        /// <summary>
        /// The view a climb opens in, on screen (design px at its zoom): the floor under the middle of the row, the three
        /// masks' centres in worn order and their size, all as the fight draws them, so the masks room's row stands exactly
        /// where the fight's starts (the cream look: the all-around view's).
        /// </summary>
        internal static void RowOnScreen(out Vector2 feet, out Vector2[] masksAt, out float maskSide)
        {
            StageView v = PaperLook ? new RingView() : new FieldView(FieldPlan.Pair);
            Vector2 Screen(Vector2 p) => new Vector2(v.HudX(p.x), v.HudY(p.y));
            feet = Screen(v.Hero);
            masksAt = new[] { Screen(v.MaskHome(0)), Screen(v.MaskHome(1)), Screen(v.MaskHome(2)) };
            maskSide = MaskSide * v.Zoom;
        }
    }
}
