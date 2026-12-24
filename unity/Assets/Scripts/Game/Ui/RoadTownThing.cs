using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>A hero as he is shown where he is chosen, or his other weapon in his hand: the picture, and the one thing to know.</summary>
    internal static class RoadTownThing
    {
        const int Stone = 6, Fire = 1, Thorn = 3, Frost = 5, Ram = 8;

        /// <summary>What he does (one of the three who come from the tree), or what his other weapon makes of it (`arm` 1), by which one chooses.</summary>
        public static string Does(int kind, int arm) => arm > 0
            ? kind == Ram ? "Pulls them into a heap" : kind == Frost ? "Throws a monster at them" : kind == Thorn ? "Flowers that shoot" : kind == Stone ? "Lightning from his wall" : kind == Fire ? "Leaves fire on the road" : "Shoots through many"
            : kind == Ram ? "Storms through them" : kind == Frost ? "Freezes the crowd" : "Heals the others";

        /// <summary>He is only a shape of dark paper at first (RoadShape): `wait` seconds from now he turns over.</summary>
        public static void Turns(VisualElement parent, float x, float foot, float w, float h, int kind, int arm, float wait, float pitch)
        {
            var on = RoadCut.Part(parent, x - w * .5f, foot - h, w, h);
            RoadShape.Turn(on, Picture(on, w * .5f, h, w, h, kind, arm, true), Picture(on, w * .5f, h, w, h, kind, arm), wait, "equip", pitch);
        }

        /// <summary>He stands with his feet at (x, foot), as big as he can be in a place `w` wide and `h` high. `dark`: only his shape.</summary>
        public static VisualElement Picture(VisualElement parent, float x, float foot, float w, float h, int kind, int arm, bool dark = false)
        {
            var still = RoadBody.Portrait(kind, arm, h, dark);
            if (still == null) return new ClimbMask(parent, x, foot - h * .5f, Mathf.Min(w, h) * .8f, kind);
            // His feet are not the middle of the picture: a long weapon reaches far to one side.
            float k = Mathf.Min(1, w / still.Wide, h / (still.Feet.y + 2)), wide = still.Wide * k, high = still.High * k;
            var box = RoadCut.Part(parent, x - wide * .5f, foot - still.Feet.y * k, wide, high);
            RoadCut.Part(box, 0, 0, wide, high, ctx => RoadCut.Oval(ctx, new Vector2(still.Feet.x * k - 8 * k * h / 200, still.Feet.y * k), 50 * k * h / 200, 6.5f * k * h / 200, new Color(.24f, .14f, .10f, .42f)));
            // The card's thickness, then its face.
            foreach (var (down, ink) in new[] { (2.4f, dark ? new Color(.05f, .05f, .12f) : new Color(.36f, .30f, .27f)), (0f, Color.white) })
            {
                var e = RoadCut.Part(box, 0, down, wide, high);
                e.style.backgroundImage = still.Picture;
                e.style.unityBackgroundImageTintColor = ink;
            }
            return box;
        }
    }
}
