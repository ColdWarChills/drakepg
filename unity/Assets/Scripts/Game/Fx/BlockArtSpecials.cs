using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The pieces of the Specials' own looks (BlockSpecials.cs), drawn in code at first use with soft edges like BlockArt:
    /// Meteor's rock and its flames.
    /// </summary>
    public static partial class Fx
    {
        static Canvas SpecialArt(string key)
        {
            const float d = Density;
            Canvas c;
            switch (key)
            {
                // --- Meteor ---
                case "rock":
                {
                    // A lumpy burning rock: dark brown, a lighter face, two dark cracks, glowing orange seams, a paper rim.
                    c = new Canvas(-64, -64, 64, 64);
                    var body = Inside(d, Poly(-46, -30, -18, -52, 20, -50, 48, -26, 54, 10, 34, 44, -4, 54, -40, 40, -54, 6));
                    c.Fill(Grow(body, 3.5f), 0xffffff, 1);
                    c.Fill(body, 0x4e2c1e, 1);
                    c.Fill(Minus(body, Inside(d, Poly(-70, 0, 70, -30, 70, 70, -70, 70))), 0x7a4630, 1);
                    c.Fill(Union(Segment(-30, -10, -6, 6, 4, d), Segment(-6, 6, 4, 30, 4, d), Segment(14, -30, 26, -6, 4, d)), 0xff8a2e, 1);
                    c.Fill(Union(Segment(-30, -10, -6, 6, 1.6f, d), Segment(-6, 6, 4, 30, 1.6f, d), Segment(14, -30, 26, -6, 1.6f, d)), 0xffe08a, 1);
                    break;
                }
                case "flame":
                case "flame_rim":
                {
                    // A paper flame tongue standing on its foot (the pivot, the canvas middle) 100 px tall: orange, a yellow heart.
                    c = new Canvas(-36, -112, 36, 112);
                    var outer = Union(Disc(0, -24, 24, d), Inside(d, Poly(-22, -30, -10, -70, 0, -104, 8, -74, 22, -30)));
                    if (key == "flame_rim")
                    {
                        c.Fill(Grow(outer, 3), 0xffffff, 1);
                        break;
                    }
                    c.Fill(outer, 0xff6a24, 1);
                    c.Fill(Union(Disc(0, -20, 14, d), Inside(d, Poly(-12, -26, -3, -58, 4, -70, 12, -26))), 0xffc84a, 1);
                    c.Fill(Disc(0, -16, 6, d), 0xfff2c2, 1);
                    break;
                }
                default:
                    return null;
            }
            return c;
        }
    }
}
