using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Who takes next to nothing from whom (2026-12-25, RoadStop.Dull): from the eighth fight on the big one resists two of the six heroes. Said with one word
    /// and the faces of those it resists: on the map, on the Fight banner and over the monster itself, there only of those who go.
    /// </summary>
    internal static class RoadResist
    {
        /// <summary>Those of these heroes its big one resists.</summary>
        public static List<int> Of(RoadStop stop, IEnumerable<int> kinds)
        {
            var r = new List<int>();
            foreach (int k in kinds) if (stop.Shrugs(k)) r.Add(k);
            return r;
        }

        /// <summary>"Lurkers resist", "Bogmother resists".</summary>
        public static string Words(RoadStop stop)
        {
            string who = RoadDock.Foes[stop.Hard];
            return who + (who.EndsWith("s") ? " resist" : " resists");
        }

        /// <summary>A small plate of slate with a line of bronze: the sign (over a monster it would be too small to be read), a word, and their faces. Its middle is at
        /// `cx`, its top at `y`.</summary>
        public static VisualElement Plate(VisualElement on, float cx, float y, string words, List<int> kinds, float s = 26, bool sign = true)
        {
            var row = RoadKit.Row(on, cx - 180, y, 360, s + 6);
            row.usageHints = UsageHints.DynamicTransform;
            var plate = new VisualElement { pickingMode = PickingMode.Ignore };
            var st = plate.style;
            st.flexDirection = FlexDirection.Row;
            st.alignItems = Align.Center;
            st.height = s + 6;
            st.paddingLeft = st.paddingRight = 7;
            plate.generateVisualContent += ctx =>
            {
                float w = plate.layout.width, h = s + 6;
                RoadCut.Fill(ctx, RoadCut.Box(0, 0, w, h, 5.4f), RoadKit.Ink);
                RoadCut.Fill(ctx, RoadCut.Box(1.2f, 1.2f, w - 2.4f, h - 2.4f, 5), RoadKit.Bronze);
                RoadCut.Fill(ctx, RoadCut.Box(2.5f, 2.5f, w - 5, h - 5, 4.4f), RoadKit.Panel);
            };
            row.Add(plate);
            if (sign) plate.Add(RoadKit.SignIn("resist", s - 3));
            plate.Add(RoadKit.In(words, 17, RoadKit.Text, false, sign ? 6 : 1));
            Faces(plate, kinds, s, 7);
            return row;
        }

        /// <summary>Their faces in a row.</summary>
        public static void Faces(VisualElement row, List<int> kinds, float s, float off = 3)
        {
            foreach (int k in kinds)
            {
                var hold = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Size(hold, s, s);
                hold.style.flexShrink = 0;
                hold.style.marginLeft = off;
                RoadKit.Face(hold, k, 0, 0, s);
                row.Add(hold);
                off = 3;
            }
        }
    }
}
