using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// A crowd that has a name and a picture of its own (2026-12-27, the designer's "Build them"; the fights: Rules/RoadClimbs.cs, Own): who comes is seen before he decides who goes. Its
    /// name on the red banner, its picture beside the board after a fight, at the end of a climb and on the map. It says who comes and never what to do about it.
    /// </summary>
    internal static class RoadCrowd
    {
        static readonly string[] Names = { null, "Raccoons in coats", "Boars from all sides", "Giant calls raccoons" }, Pictures = { null, "coats", "boars", "giant" };

        /// <summary>What it is called; null: a fight like the others, named after the one who waits there.</summary>
        public static string Name(RoadStop stop) => Names[stop.Named];
        static string Key(RoadStop stop) => "ui_deed_crowd_" + Pictures[stop.Named];
        public static void Ahead(RoadStop stop) { if (stop.Named > 0) Art.Preload(Key(stop)); }

        /// <summary>How high its whole picture is, so wide.</summary>
        public static float High(float w) => Mathf.Round(w * 214 / 352);

        /// <summary>Its picture inside a thin line of ink; lower than it is, it loses as much above as below.</summary>
        public static void Picture(VisualElement on, RoadStop stop, float x, float y, float w, float h)
        {
            const float ink = 1.6f;
            RoadCut.Part(on, x, y, w, h, ctx => RoadKit.Flat(ctx, 0, 0, w, h, RoadKit.Ink));
            RoadKit.Pic(on, Key(stop), x + ink, y + ink, w - 2 * ink, h - 2 * ink).style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
        }

        /// <summary>The small board beside the one after a fight, its right edge at `right`: who comes next. `left`: after a lost one, what was left of them.</summary>
        public static void Board(VisualElement on, RoadStop stop, float right, float y, string left)
        {
            const float pad = 15, w = 300, wide = w + 2 * pad;
            float high = High(w);
            var box = RoadKit.Frame(on, right - wide, y, wide, pad + high + (left != null ? 72 : 48));
            box.name = "road-crowd";
            Picture(box, stop, pad, pad, w, high);
            RoadKit.Name(box, pad, pad + high + 6, Name(stop), 24, RoadKit.Text);
            if (left != null) RoadKit.Say(box, pad, pad + high + 38, left, 17, RoadKit.Dim);
            else new RoadKit.Tag(box, wide * .5f, -12).Word = "Next";
        }
    }
}
