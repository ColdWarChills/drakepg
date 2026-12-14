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
                // --- Earthshaker ---
                case "mound":
                {
                    // A hump of turf heaving up from the ground, its foot on the pivot (the canvas middle), 140 wide, 70 tall: dark
                    // earth, a green grass cap with a few blades, a paper rim.
                    c = new Canvas(-80, -80, 80, 80);
                    var hump = Union(Oval(0, 0, 70, 62, 0, d), Inside(d, Poly(-78, 4, 78, 4, 78, 0, -78, 0)));
                    var body = Minus(hump, Inside(d, Poly(-90, 2, 90, 2, 90, 90, -90, 90)));
                    c.Fill(Grow(body, 3.5f), 0xffffff, 1);
                    c.Fill(body, 0x6b4a2e, 1);
                    c.Fill(Minus(body, Oval(0, 6, 62, 46, 0, d)), 0x7fae4a, 1);
                    c.Fill(Union(Segment(-30, -40, -36, -58, 3, d), Segment(-8, -54, -6, -72, 3, d), Segment(22, -46, 30, -64, 3, d)), 0x7fae4a, 1);
                    c.Fill(Union(Disc(-24, -14, 5, d), Disc(18, -20, 4, d), Disc(2, -6, 3, d)), 0x4e3420, 1);
                    break;
                }
                // --- Sunburst ---
                case "sun":
                {
                    // A paper sun: twelve pointed rays round a disc, a gold rim, a pale heart.
                    c = new Canvas(-70, -70, 70, 70);
                    var rays = new List<Func<float, float, float>>();
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30 * Mathf.Deg2Rad, b1 = a - .16f, b2 = a + .16f, r = i % 2 == 0 ? 64 : 52;
                        rays.Add(Inside(d, Poly(Mathf.Cos(b1) * 30, Mathf.Sin(b1) * 30, Mathf.Cos(a) * r, Mathf.Sin(a) * r, Mathf.Cos(b2) * 30, Mathf.Sin(b2) * 30)));
                    }
                    rays.Add(Disc(0, 0, 36, d));
                    var all = Union(rays.ToArray());
                    c.Fill(Grow(all, 3.5f), 0xd89a2a, 1);
                    c.Fill(all, 0xffd25a, 1);
                    c.Fill(Disc(0, 0, 30, d), 0xfff2c2, 1);
                    c.Fill(Disc(-6, -6, 12, d), 0xffffff, 1);
                    break;
                }
                // --- Rallying Roar ---
                case "banner":
                {
                    // A war banner: a pole from its foot (the pivot, the canvas middle) up 150 px, a swallowtail pennant off its
                    // top, red with a gold border and a gold chevron.
                    c = new Canvas(-20, -160, 120, 160);
                    c.Fill(Grow(Segment(0, 0, 0, -150, 3.5f, d), 3), 0xffffff, 1);
                    c.Fill(Segment(0, 0, 0, -150, 3.5f, d), 0x6b4a2e, 1);
                    c.Fill(Disc(0, -152, 6, d), 0xffc24a, 1);
                    var flag = Inside(d, Poly(3, -146, 104, -140, 84, -116, 104, -92, 3, -86));
                    c.Fill(Grow(flag, 3.5f), 0xffffff, 1);
                    c.Fill(flag, 0xffc24a, 1);
                    c.Fill(Inside(d, Poly(6, -141, 92, -136, 76, -116, 92, -96, 6, -91)), 0xc8323c, 1);
                    c.Fill(Inside(d, Poly(18, -128, 40, -116, 62, -128, 62, -120, 40, -106, 18, -120)), 0xffc24a, 1);
                    break;
                }
                // --- Darts (BlockDarts.cs) ---
                case "dart":
                case "dart_stuck":
                {
                    // One dart pointing +x, as wpn_darts draws them: a red three-feather tail, a wooden shaft with a dark
                    // wrap, a dark steel barbed head; a cream rim. Stuck: the head is in, a dark slot where it went.
                    bool stuck = key == "dart_stuck";
                    float tip = stuck ? 14 : 40;
                    c = new Canvas(-40, -13, stuck ? 18 : 44, 13);
                    var tail = Union(Inside(d, Poly(-36, -10, -18, -2, -14, 0, -18, 2, -36, 10, -30, 0)),
                        Inside(d, Poly(-38, -2, -16, -1.5f, -16, 1.5f, -38, 2)));
                    var shaft = Inside(d, RoundRect(-20, -2.2f, stuck ? 34 : 40, 4.4f, 2));
                    var wrap = Inside(d, RoundRect(-17, -3.2f, 6, 6.4f, 1.5f));
                    var head = stuck ? Inside(d, Poly(12, -3, tip, -3, tip, 3, 12, 3))
                        : Inside(d, Poly(18, -6.5f, 24, -3, 22, -2.5f, tip, 0, 22, 2.5f, 24, 3, 18, 6.5f, 20, 0));
                    var all = Union(tail, shaft, wrap, head);
                    c.Fill(Grow(all, 2.4f), 0xfff4e2, 1);
                    c.Fill(tail, 0xe0261d, 1);
                    c.Fill(Inside(d, Poly(-34, -7, -20, -1.5f, -30, -1)), 0xff5a3a, 1);
                    c.Fill(shaft, 0xc58a4a, 1);
                    c.Fill(Segment(-16, -1.2f, stuck ? 12 : 18, -1.2f, 1, d), 0xe7b77a, 1);
                    c.Fill(wrap, 0x4a2c1e, 1);
                    c.Fill(head, 0x3b3f44, 1);
                    if (!stuck) c.Fill(Inside(d, Poly(20, -5, tip - 2, -.5f, 22, -1)), 0x6d747c, 1);
                    if (stuck) c.Fill(Inside(d, RoundRect(tip - 3, -6, 5, 12, 2.5f)), 0x2a1c16, 1);
                    break;
                }
                default:
                    return LadderArt(key);
            }
            return c;
        }
    }
}
