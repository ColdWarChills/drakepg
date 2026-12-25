using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Who takes next to nothing from whom (2026-12-25, RoadStop.Dull): from the eighth fight on the big one resists two of the six heroes. Said with one sign, a
    /// monster's shield, and the faces of those it resists: on the map, on the red button and over the monster itself, there only of those who go.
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

        /// <summary>A small dark plate: the sign, maybe words, and their faces. Its middle is at `cx`, its top at `y`.</summary>
        public static VisualElement Plate(VisualElement on, float cx, float y, string words, List<int> kinds, float s = 26)
        {
            var row = RoadKit.Row(on, cx - 180, y, 360, s + 6);
            row.usageHints = UsageHints.DynamicTransform;
            var plate = new VisualElement { pickingMode = PickingMode.Ignore };
            var st = plate.style;
            st.flexDirection = FlexDirection.Row;
            st.alignItems = Align.Center;
            st.height = s + 6;
            st.paddingLeft = st.paddingRight = 5;
            st.backgroundColor = Design.Hex(0x5a2230);
            st.borderTopWidth = st.borderBottomWidth = st.borderLeftWidth = st.borderRightWidth = 2;
            st.borderTopColor = st.borderBottomColor = st.borderLeftColor = st.borderRightColor = RoadKit.Ink;
            st.borderTopLeftRadius = st.borderTopRightRadius = st.borderBottomLeftRadius = st.borderBottomRightRadius = 6;
            row.Add(plate);
            plate.Add(RoadKit.SignIn("resist", s - 3));
            if (words != null) plate.Add(RoadKit.In(words, 17, RoadKit.Text, true, 6));
            Faces(plate, kinds, s, words != null ? 7 : 3);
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
