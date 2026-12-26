using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>A hero as he is shown on a card, as he stands at ease with what he holds, and the one thing to know of him or of his other weapon.</summary>
    internal static class RoadTownThing
    {
        const int Stone = 6, Fire = 1, Thorn = 3, Frost = 5, Ram = 8, Hyena = 10;

        /// <summary>What his block does with his first weapon, or what another one makes of it (`arm` from 1 on), by which one chooses.</summary>
        public static string Does(int kind, int arm) => arm > 0
            ? kind == Hyena ? "A box they all fall for" : kind == Ram ? "Pulls them into a heap" : kind == Frost ? "Throws a monster at them" : kind == Thorn ? "Flowers that shoot" : kind == Stone ? arm == 2 ? "Tosses them like pancakes" : "Lightning from his wall" : kind == Fire ? "Leaves fire on the road" : "Shoots through many"
            : kind == Hyena ? "Makes them beat up one of their own" : kind == Ram ? "Storms through them" : kind == Frost ? "Freezes the crowd" : kind == Thorn ? "Heals the others" : kind == Stone ? "A wall that holds them back" : kind == Fire ? "Burns a crowd" : "Arrows that stop a blow";

        /// <summary>What one of those who come from the tree brings along: what his blocks do.</summary>
        public static string Brings(int kind) => kind == Ram ? "His blocks charge through the crowd" : kind == Frost ? "His blocks freeze the crowd" : kind == Hyena ? "They beat up whoever wears his face" : "His blocks heal the whole team";

        /// <summary>He is only a dark shape at first (RoadShape): `wait` seconds from now he turns over.</summary>
        public static void Turns(VisualElement parent, float x, float foot, float w, float h, int kind, int arm, float wait, float pitch)
        {
            var on = RoadCut.Part(parent, x - w * .5f, foot - h, w, h);
            RoadShape.Turn(on, Picture(on, w * .5f, h, w, h, kind, arm, true), Picture(on, w * .5f, h, w, h, kind, arm), wait, "equip", pitch);
        }

        /// <summary>How far to the right of that picture's middle the light behind him lies: two fifths of the way to his feet. Right over them it would be cut at the
        /// frame's side when his weapon reaches far.</summary>
        public static float Light(int kind, int arm, float w, float h)
        {
            var still = RoadBody.Portrait(kind, arm, h);
            return still == null ? 0 : .4f * (still.Feet.x - still.Wide * .5f) * Mathf.Min(1, w / still.Wide, h / (still.Feet.y + 2));
        }

        /// <summary>He stands with his feet at (x, foot), as big as he can be in a place `w` wide and `h` high. `dark`: only his shape.</summary>
        public static VisualElement Picture(VisualElement parent, float x, float foot, float w, float h, int kind, int arm, bool dark = false)
        {
            var still = RoadBody.Portrait(kind, arm, h, dark);
            if (still == null) return new ClimbMask(parent, x, foot - h * .5f, Mathf.Min(w, h) * .8f, kind);
            // His feet are not the middle of the picture: a long weapon reaches far to one side.
            float k = Mathf.Min(1, w / still.Wide, h / (still.Feet.y + 2)), wide = still.Wide * k, high = still.High * k;
            var box = RoadCut.Part(parent, x - wide * .5f, foot - still.Feet.y * k, wide, high);
            // The shade under him is flat and as wide as he is, as in the town.
            RoadCut.Part(box, 0, 0, wide, high, ctx => RoadCut.Oval(ctx, new Vector2(still.Feet.x * k - 4 * k * h / 200, still.Feet.y * k), 62 * k * h / 200, 9 * k * h / 200, RoadKit.Shade));
            RoadCut.Part(box, 0, 0, wide, high).style.backgroundImage = still.Picture;
            return box;
        }
    }
}
