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
                // --- Warbreaker ---
                case "rift":
                {
                    // A jagged crack in the ground running right from its left end (the pivot, the canvas middle) 600 px: dark
                    // inside, a gold edge, a few short branches.
                    c = new Canvas(-610, -30, 610, 30);
                    var pts = new List<float>();
                    float[] xs = { 0, 40, 85, 130, 180, 225, 275, 320, 370, 420, 465, 515, 560, 600 };
                    float[] ys = { 0, -5, 4, -6, 3, -4, 6, -3, 5, -6, 2, -5, 3, 0 };
                    float[] hw = { 1, 5, 7, 8, 8, 7.5f, 7, 6.5f, 6, 5, 4, 3, 2, .5f };
                    for (int i = 0; i < xs.Length; i++) { pts.Add(xs[i]); pts.Add(ys[i] - hw[i]); }
                    for (int i = xs.Length - 1; i >= 0; i--) { pts.Add(xs[i]); pts.Add(ys[i] + hw[i]); }
                    var line = Union(Inside(d, Poly(pts.ToArray())), Segment(130, -6, 150, -22, 3, d), Segment(275, 6, 296, 20, 3, d),
                        Segment(420, -6, 438, -20, 2.5f, d));
                    c.Fill(Grow(line, 3), 0xffc24a, 1);
                    c.Fill(line, 0x2a1a10, 1);
                    break;
                }
                case "slab":
                case "slab_rim":
                {
                    // A jagged stone slab jutting up from its foot (the pivot, the canvas middle) 130 px: a lit face, a dark side.
                    c = new Canvas(-46, -140, 46, 140);
                    var body = Inside(d, Poly(-32, 0, -26, -70, -8, -132, 10, -96, 22, -112, 34, 0));
                    if (key == "slab_rim")
                    {
                        c.Fill(Grow(body, 3.5f), 0xffffff, 1);
                        break;
                    }
                    c.Fill(body, 0x6e6152, 1);
                    c.Fill(Minus(body, Inside(d, Poly(-8, -140, 4, 0, 60, 0, 60, -140))), 0x9c8b74, 1);
                    c.Fill(Union(Segment(-18, -40, -10, -58, 2.2f, d), Segment(14, -30, 20, -52, 2.2f, d)), 0x4a4036, 1);
                    break;
                }
                // --- Firestorm / Icestorm ---
                case "cloud":
                {
                    // A flat storm cloud about 300 px wide, drawn in greys to be tinted: a lit top, a darker belly, a paper rim.
                    c = new Canvas(-170, -70, 170, 70);
                    var all = Union(Disc(-100, 14, 44, d), Disc(-40, -8, 58, d), Disc(30, -18, 54, d), Disc(96, 6, 46, d),
                        Inside(d, Poly(-140, 20, 140, 20, 140, 52, -140, 52)), Disc(-128, 34, 20, d), Disc(128, 34, 20, d));
                    c.Fill(Grow(all, 3.5f), 0xffffff, 1);
                    c.Fill(all, 0xc8c8c8, 1);
                    c.Fill(Union(Disc(-40, -14, 46, d), Disc(30, -24, 42, d), Disc(-100, 8, 32, d), Disc(96, 0, 34, d)), 0xf0f0f0, 1);
                    c.Fill(Inside(d, Poly(-140, 34, 140, 34, 140, 52, -140, 52)), 0x9a9a9a, 1);
                    break;
                }
                default:
                    return null;
            }
            return c;
        }
    }
}
