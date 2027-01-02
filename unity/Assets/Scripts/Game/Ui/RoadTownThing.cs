using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>A hero as he is shown on a card, as he stands at ease with what he holds, and the one thing to know of him or of his other weapon.</summary>
    internal static class RoadTownThing
    {
        const int Stone = 6, Fire = 1, Thorn = 3, Frost = 5, Ram = 8, Hyena = 10, Hare = 11, Mosquito = 12, Llama = 13;

        /// <summary>What his block does with his first weapon, or what another one makes of it (`arm` from 1 on), by which one chooses.</summary>
        public static string Does(int kind, int arm) => arm > 0
            ? kind == Llama ? "Ties two heroes: press one, both go" : kind == Mosquito ? "Drinks the biggest one dry" : kind == Hare ? "They run off under it" : kind == Hyena ? arm == 2 ? "Ranger's arrows all fly to it and burst" : "A box they all fall for" : kind == Ram ? "Pulls them into a heap" : kind == Frost ? "Throws a monster at them" : kind == Thorn ? arm == 2 ? "Fire's blocks set the plants alight" : "Flowers that shoot" : kind == Stone ? arm == 3 ? "Slides off whoever Frost has frozen" : arm == 2 ? "Tosses them like pancakes" : "Lightning from his wall" : kind == Fire ? "Leaves fire on the road" : "Shoots through many"
            : kind == Llama ? "Ties them up: hit one, hit all" : kind == Mosquito ? "Stings them and heals the team" : kind == Hare ? "Stamps them flat" : kind == Hyena ? "Makes them beat up one of their own" : kind == Ram ? "Storms through them" : kind == Frost ? "Freezes the crowd" : kind == Thorn ? "Heals the others" : kind == Stone ? "A wall that holds them back" : kind == Fire ? "Burns a crowd" : "Arrows that stop a blow";

        /// <summary>What one of those who come from the tree brings along: what his blocks do.</summary>
        public static string Brings(int kind) => kind == Ram ? "His blocks charge through the crowd" : kind == Frost ? "His blocks freeze the crowd" : kind == Hyena ? "They beat up whoever wears his face" :
            kind == Hare ? "Leaps in when others join blocks" : kind == Mosquito ? "His stings steal health for the team" : kind == Llama ? "Ties them up: hit one, hit all" : "His blocks heal the whole team";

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
            if (still == null) return 0;
            var (k, left) = Fits(kind, still.Wide, still.Feet.y, w, h);
            return .4f * (still.Feet.x * k + left);
        }

        /// <summary>How big a figure so `wide`, with so much of it over his `feet`, is in a place `w` wide and `h` high, and how far to the right of the place's middle its left
        /// side is. The hyena is as wide as he is high, from his tail to his brush: in a narrow place he would be by far the smallest of all, so there he stays about as
        /// tall as the others and the frame cuts a little of his tail.</summary>
        internal static (float k, float left) Fits(int kind, float wide, float feet, float w, float h)
        {
            float tall = Mathf.Min(1, h / (feet + 2)), k = Mathf.Min(tall, w / wide);
            if (kind == Hyena) k = Mathf.Max(k, Mathf.Min(tall, .88f));
            return (k, wide * k > w + 2 * Beside ? w * .5f + Beside - wide * k : -wide * k * .5f);
        }
        /// <summary>px beside such a place that still lie within its frame.</summary>
        const float Beside = 4;

        /// <summary>He stands with his feet at (x, foot), as big as he can be in a place `w` wide and `h` high. `dark`: only his shape.</summary>
        public static VisualElement Picture(VisualElement parent, float x, float foot, float w, float h, int kind, int arm, bool dark = false)
        {
            var still = RoadBody.Portrait(kind, arm, h, dark);
            if (still == null) return new ClimbMask(parent, x, foot - h * .5f, Mathf.Min(w, h) * .8f, kind);
            // His feet are not the middle of the picture: a long weapon reaches far to one side.
            var (k, left) = Fits(kind, still.Wide, still.Feet.y, w, h);
            float wide = still.Wide * k, high = still.High * k, cut = Mathf.Max(0, -w * .5f - Beside - left);
            var box = RoadCut.Part(parent, x + left + cut, foot - still.Feet.y * k, wide - cut, high);
            if (cut > 0) box.style.overflow = Overflow.Hidden;
            // The shade under him is flat and as wide as he is, as in the town.
            RoadCut.Part(box, -cut, 0, wide, high, ctx => RoadCut.Oval(ctx, new Vector2(still.Feet.x * k - 4 * k * h / 200, still.Feet.y * k), 62 * k * h / 200, 9 * k * h / 200, RoadKit.Shade));
            RoadCut.Part(box, -cut, 0, wide, high).style.backgroundImage = still.Picture;
            return box;
        }
    }
}
