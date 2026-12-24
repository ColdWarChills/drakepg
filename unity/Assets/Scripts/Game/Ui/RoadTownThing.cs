using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>What hangs in a bud or lies in the shop (RoadThing), as it is shown in the town: its picture, its name and the one thing to know of it.</summary>
    internal static class RoadTownThing
    {
        const int Stone = 6, Fire = 1, Thorn = 3, Frost = 5, Ram = 8;

        public static string Name(int thing) =>
            thing == RoadThing.Pile ? $"{RoadGains.PileIs} paper" : RoadThing.IsArm(thing) ? RoadTold.Weapon(RoadThing.Kind(thing), 1) : ClimbBook.MaskNames[RoadThing.Kind(thing)];

        /// <summary>What it is: a weapon says whose; paper says it all with its name.</summary>
        public static string Line(int thing) => thing == RoadThing.Pile ? "" : RoadThing.IsArm(thing) ? "For " + ClimbBook.MaskNames[RoadThing.Kind(thing)] : "New hero";

        /// <summary>And what it does, by which he chooses.</summary>
        public static string Does(int thing)
        {
            if (thing == RoadThing.Pile) return "";
            int kind = RoadThing.Kind(thing);
            if (RoadThing.IsArm(thing))
                return kind == Ram ? "Pulls them into a heap" : kind == Frost ? "Slams one on the rest" : kind == Thorn ? "Flowers that shoot" : kind == Stone ? "Lightning from his wall" : kind == Fire ? "Flames wait on the road" : "Bolts through many";
            return kind == Ram ? "Storms through them" : kind == Frost ? "Freezes the crowd" : kind == Thorn ? "Heals the others" : kind == Stone ? "Holds them back" : kind == Fire ? "Burns the crowd" : "Shoots them";
        }

        public static Color Ink(int thing) => thing < 0 ? RoadCut.Ink : RoadCut.Of(RoadThing.Kind(thing));

        /// <summary>Its picture, as big as it can be in a place `w` wide and `h` high round (x, y). `dark`: only its shape.</summary>
        public static VisualElement Picture(VisualElement parent, float x, float y, float w, float h, int thing, bool dark = false)
        {
            if (thing == RoadThing.Pile)
            {
                var pile = RoadCut.Part(parent, x - w * .5f, y - h * .5f, w, h);
                float s = Mathf.Min(w, h) * .42f;
                foreach (var (px, py, size) in new[] { (-.34f, .22f, .9f), (.32f, .24f, .95f), (0f, .30f, 1.1f), (-.16f, -.12f, .9f), (.18f, -.10f, 1f) })
                    new PaperScrap(pile, w * .5f + px * h * .8f, h * .5f + py * h * .8f, s * size).style.opacity = dark ? .3f : 1;
                return pile;
            }
            int kind = RoadThing.Kind(thing);
            const float air = RoadBody.CutAir;
            if (RoadThing.IsArm(thing))
            {
                string key = RoadTold.WeaponArt(kind, 1);
                var art = Art.Has(key) ? Art.Get(key) : null;
                float slim = art != null ? art.rect.width / art.rect.height : 1, tall = Mathf.Min(h - 2 * air, (w - 2 * air) / slim);
                return Card(parent, x, y, tall * slim + 2 * air, tall + 2 * air, 1, RoadBody.Cut(key, tall, false, dark), dark);
            }
            var still = RoadBody.Portrait(kind, 0, h * .86f, dark);
            if (still == null)
            {
                var face = new ClimbMask(parent, x, y, Mathf.Min(w, h) * .9f, kind);
                if (dark) face.style.opacity = .35f;
                return face;
            }
            return Card(parent, x, y, still.Wide, still.High, Mathf.Min(1, w / still.Wide, h / still.High), still.Picture, dark);
        }

        /// <summary>The card's thickness, then its face.</summary>
        static VisualElement Card(VisualElement parent, float x, float y, float w, float h, float k, Texture2D face, bool dark)
        {
            w *= k;
            h *= k;
            var box = RoadCut.Part(parent, x - w * .5f, y - h * .5f, w, h);
            for (int i = dark ? 1 : 0; i < 2; i++)
            {
                var e = RoadCut.Part(box, 0, i == 0 ? 2.2f : 0, w, h);
                if (face != null) e.style.backgroundImage = face;
                e.style.unityBackgroundImageTintColor = i == 0 ? new Color(.36f, .30f, .27f) : Color.white;
            }
            return box;
        }
    }
}
