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

        /// <summary>He stands with his feet at (x, foot), as big as he can be in a place `w` wide and `h` high.</summary>
        public static VisualElement Picture(VisualElement parent, float x, float foot, float w, float h, int kind, int arm)
        {
            var still = RoadBody.Portrait(kind, arm, h);
            if (still == null) return new ClimbMask(parent, x, foot - h * .5f, Mathf.Min(w, h) * .8f, kind);
            // His feet are not the middle of the picture: a long weapon reaches far to one side.
            float k = Mathf.Min(1, w / still.Wide, h / (still.Feet.y + 2)), wide = still.Wide * k, high = still.High * k;
            var box = RoadCut.Part(parent, x - wide * .5f, foot - still.Feet.y * k, wide, high);
            RoadCut.Part(box, 0, 0, wide, high, ctx => ClimbRack.Glow(ctx, new Vector2(still.Feet.x * k + 3, still.Feet.y * k), 58 * k * h / 200, 9 * k * h / 200, new Color(.20f, .12f, .05f, .55f)));
            // The card's thickness, then its face.
            foreach (var (down, ink) in new[] { (2.4f, new Color(.36f, .30f, .27f)), (0f, Color.white) })
            {
                var e = RoadCut.Part(box, 0, down, wide, high);
                e.style.backgroundImage = still.Picture;
                e.style.unityBackgroundImageTintColor = ink;
            }
            return box;
        }
    }
}
