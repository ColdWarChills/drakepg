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
            var t = Tones[Mathf.Clamp(tier, 1, 3) - 1];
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
        /// The all-around view on screen (design px at zoom 1): the hero's feet, his height, the three masks' centres in
        /// worn order and their size, all as the fight draws them.
        /// </summary>
        internal static void RingOnScreen(out Vector2 feet, out float height, out Vector2[] masksAt, out float maskSide)
        {
            var v = new RingView();
            Vector2 Screen(Vector2 p) => new Vector2(v.HudX(p.x), v.HudY(p.y));
            feet = Screen(v.Hero);
            // MakeStage sizes the hero to 221 stage px.
            height = 221 * v.Zoom;
            masksAt = new[] { Screen(RingView.RoomMaskHome(0)), Screen(RingView.RoomMaskHome(1)), Screen(RingView.RoomMaskHome(2)) };
            maskSide = MaskSide * v.Zoom;
        }
    }
}
