using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Who takes next to nothing from whom (2026-12-25, RoadStop.Dull): from the eighth fight on the big one resists two of the heroes. Said with one word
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

        /// <summary>Those of the heroes who are his.</summary>
        public static List<int> His(RoadStop stop, RoadGains gains) => new List<int>(stop.Dull).FindAll(gains.Owns);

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

    /// <summary>
    /// Which way his blocks strike, forward or all around (2026-12-25, RoadFight.AllAround): it counts where they come from all sides, so nothing of it is said before
    /// that fight is the next one. The words are RoadTold.Strikes.
    /// </summary>
    internal static class RoadStrikes
    {
        static readonly int First = Array.FindIndex(RoadKits.Road, s => s.Around);

        /// <summary>It is said from now on: the fight from all sides is his next one, or he has been there.</summary>
        public static bool Shown(RoadGains gains) => First >= 0 && (gains.Won >= First || gains.Climb > 0);

        /// <summary>His heroes whose blocks strike all around with the weapon and the talent they have now, those who go first.</summary>
        public static List<int> Round(RoadGains gains)
        {
            var r = new List<int>();
            void Add(int k) { if (gains.Owns(k) && RoadFight.AllAround(k, gains.Holds[k], gains.Picks[k])) r.Add(k); }
            foreach (var k in gains.Three()) Add(k.Kind);
            foreach (int k in gains.Rest) Add(k);
            return r;
        }

        /// <summary>The line sign for a row, `s` px, `top` px lower than the row puts it.</summary>
        public static VisualElement Sign(VisualElement row, bool around, float s, Color c, float off = 0, float top = 0)
        {
            var e = RoadKit.Mark(row, around ? "around" : "forward", 0, 0, s, c);
            e.style.position = Position.Relative;
            e.style.flexShrink = 0;
            e.style.marginLeft = off;
            e.style.marginTop = top;
            return e;
        }
    }
}
