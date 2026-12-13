using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The pieces of the second batch of kinds (BlockKinds2.cs): Shadow Hex's seal, Tidal Wave's crest, Expose's seam,
    /// Bandage's cloth. Drawn in code at first use with soft edges, like BlockArt and BlockArtKinds.
    /// </summary>
    public static partial class Fx
    {
        // a hexagon of radius r, a corner straight up
        static Func<float, float, float> Hexagon(float r, float d)
        {
            var p = new float[12];
            for (int i = 0; i < 6; i++)
            {
                float a = (-90 + 60 * i) * Mathf.Deg2Rad;
                p[2 * i] = Mathf.Cos(a) * r;
                p[2 * i + 1] = Mathf.Sin(a) * r;
            }
            return Inside(d, Poly(p));
        }

        static Canvas KindArt2(string key)
        {
            const float d = Density;
            Canvas c;
            switch (key)
            {
                // --- Shadow Hex ---
                case "hex":
                case "hex_rim":
                {
                    // A seal of dark paper: a hexagon with a thorn at each corner, a lilac ring inside, an open eye in the
                    // middle. The rim: the same, grown, for its pale sticker edge.
                    c = new Canvas(-44, -44, 44, 44);
                    var thorns = new List<Func<float, float, float>> { Hexagon(28, d) };
                    for (int i = 0; i < 6; i++)
                    {
                        float a = (-90 + 60 * i) * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                        thorns.Add(Inside(d, Poly(ca * 38, sa * 38, ca * 24 - sa * 7, sa * 24 + ca * 7, ca * 24 + sa * 7, sa * 24 - ca * 7)));
                    }
                    var all = Union(thorns.ToArray());
                    if (key == "hex_rim")
                    {
                        c.Fill(Grow(all, 3.2f), 0xffffff, 1);
                        break;
                    }
                    c.Fill(all, 0x3b2350, 1);
                    c.Fill(Minus(Hexagon(22, d), Hexagon(18, d)), 0xb79ce0, 1);
                    c.Fill(Lens(13, 6.5f, d), 0xd9c8f5, 1);
                    c.Fill(Disc(0, 0, 3.8f, d), 0x1c1028, 1);
                    break;
                }
                // --- Tidal Wave ---
                case "wave":
                case "wave_rim":
                {
                    // A breaking wave standing on its foot (the pivot, the canvas middle), rolling +x: a long back slope, a
                    // crest, the lip curling over a hollow open to the front, foam scallops along the top. The rim: grown.
                    c = new Canvas(-110, -120, 110, 120);
                    var body = Union(Inside(d, Poly(-100, 0, -72, -22, -38, -56, -4, -86, 26, -104, 56, -106, 82, -96, 97, -76, 97, -56,
                        89, -44, 80, -41, 75, -50, 65, -57, 54, -51, 50, -36, 58, -18, 80, -6, 102, 0)), Disc(80, -40, 5.5f, d));
                    var foam = new List<Func<float, float, float>>();
                    float[] fp = { -84, -12, -64, -29, -44, -48, -22, -66, 0, -84, 24, -98, 50, -104, 74, -98, 92, -82 };
                    for (int i = 0; i < fp.Length; i += 2) foam.Add(Disc(fp[i], fp[i + 1], 6 + 1.5f * (i / 2 % 2), d));
                    var all = Union(body, Union(foam.ToArray()));
                    if (key == "wave_rim")
                    {
                        c.Fill(Grow(all, 4), 0xffffff, 1);
                        break;
                    }
                    c.Fill(body, 0x2a6cb8, 1);
                    Func<float, float, float> low = (x, y) => body(x + 6, y - 22);
                    c.Fill(Minus(body, low), 0x5aa8e6, 1);
                    // the hollow's shade under the lip
                    c.Fill(Minus(Inside(d, Poly(52, -52, 66, -58, 76, -50, 70, -38, 56, -34)), (x, y) => 1 - body(x, y)), 0x1b4a86, 1);
                    c.Fill(Union(foam.ToArray()), 0xf4fbff, 1);
                    break;
                }
                case "wash":
                {
                    // A low tongue of water sliding -x along the ground: a round nose with foam, a long thin tail.
                    c = new Canvas(-96, -28, 96, 28);
                    var body = Union(Oval(10, 0, 80, 10, 0, d), Disc(-64, -3, 12, d));
                    c.Fill(Grow(body, 3), 0xffffff, 1);
                    c.Fill(body, 0x3a88cc, 1);
                    c.Fill(Union(Oval(14, -4, 66, 3.5f, 0, d), Disc(-62, -6, 6, d)), 0x9ddcf7, 1);
                    c.Fill(Union(Disc(-74, -10, 5, d), Disc(-62, -14, 4, d), Disc(-50, -10, 3.5f, d)), 0xf4fbff, 1);
                    break;
                }
                // --- Bandage ---
                case "wrap":
                {
                    // One turn of a bandage seen from the front: a band bowed down in the middle (round his body), cream with a
                    // pale rim, a stitched line along it.
                    c = new Canvas(-48, -18, 48, 20);
                    var band = new List<Func<float, float, float>>();
                    var stitch = new List<Func<float, float, float>>();
                    float Bow(float x) => -5 + 10 * (1 - x * x / (40f * 40f));
                    for (int i = 0; i < 8; i++)
                    {
                        float xa = -40 + 10 * i, xb = xa + 10;
                        band.Add(Segment(xa, Bow(xa), xb, Bow(xb), 9, d));
                        if (i > 0 && i < 7) stitch.Add(Segment(xa, Bow(xa) - 1, xb, Bow(xb) - 1, 1.4f, d));
                    }
                    var b = Union(band.ToArray());
                    c.Fill(Grow(b, 2.5f), 0xffffff, 1);
                    c.Fill(b, 0xf0e4c8, 1);
                    c.Fill(Union(stitch.ToArray()), 0xc9b48e, 1);
                    break;
                }
                case "plus":
                {
                    // A round-armed paper plus with a pale rim.
                    c = new Canvas(-18, -18, 18, 18);
                    var p = Union(Segment(-10, 0, 10, 0, 9, d), Segment(0, -10, 0, 10, 9, d));
                    c.Fill(Grow(p, 2.5f), 0xffffff, 1);
                    c.Fill(p, 0x6fd06a, 1);
                    c.Fill(Union(Segment(-8, -1.5f, 2, -1.5f, 3, d), Segment(-1.5f, -8, -1.5f, 2, 3, d)), 0xb9f0a0, 1);
                    break;
                }
                // --- Expose ---
                case "seam":
                case "seam_rim":
                {
                    // An open seam, long along x: a dark slit torn open, the orange stitches across it cut, their ends splayed.
                    c = new Canvas(-40, -22, 40, 22);
                    var slit = Lens(28, 7, d);
                    var stitches = new List<Func<float, float, float>>();
                    for (int i = -2; i <= 2; i++)
                    {
                        float x = i * 10.5f;
                        stitches.Add(Segment(x - 3, -15, x + 1, -6, 2.8f, d));
                        stitches.Add(Segment(x + 3, 15, x - 1, 6, 2.8f, d));
                    }
                    var st = Union(stitches.ToArray());
                    if (key == "seam_rim")
                    {
                        c.Fill(Grow(Union(slit, st), 3), 0xffffff, 1);
                        break;
                    }
                    c.Fill(slit, 0x2a1410, 1);
                    c.Fill(Lens(18, 2.4f, d), 0x6a2a18, 1);
                    c.Fill(st, 0xff9a4d, 1);
                    break;
                }
                // --- Bleed (Rend, Hemorrhage) ---
                case "ribbon":
                case "ribbon_rim":
                {
                    // A thin torn red paper ribbon hanging from its top (the pivot, the canvas middle) 92 px down: a slight S,
                    // a V cut at the end.
                    float g = key == "ribbon_rim" ? 2.2f : 0;
                    c = new Canvas(-14, -100, 14, 100);
                    float wd = 6.5f + 2 * g;
                    var body = Union(Segment(0, 0, 3, 30, wd, d), Segment(3, 30, -2, 60, wd, d), Segment(-2, 60, 1, 86, wd, d));
                    var cut = Inside(d, Poly(-7, 96, 1, 82, 9, 96));
                    var shape = Minus(body, cut);
                    if (g > 0)
                    {
                        c.Fill(Minus(body, Inside(d, Poly(-5, 98, 1, 86, 7, 98))), 0xffffff, 1);
                        break;
                    }
                    c.Fill(shape, 0xc8323c, 1);
                    // the knot where it hangs on
                    c.Fill(Inside(d, Poly(-5, -3, 5, -3, 4, 6, -4, 6)), 0x8a1e28, 1);
                    break;
                }
                // --- Iron Skin's plates ---
                case "plate_arm":
                {
                    // A curved grey arm plate, long along y: a lighter top band, two rivets, a white paper rim.
                    c = new Canvas(-20, -30, 20, 30);
                    var body = Union(Oval(0, 0, 13, 24, 0, d), Inside(d, Poly(-13, -10, 13, -10, 12, 12, -12, 12)));
                    c.Fill(Grow(body, 2.6f), 0xffffff, 1);
                    c.Fill(body, 0x7d8794, 1);
                    c.Fill(Minus(body, Inside(d, Poly(-20, -9, 20, -9, 20, 40, -20, 40))), 0xb0b9c3, 1);
                    c.Fill(Segment(-11, 6, 11, 6, 1.6f, d), 0x6c7682, 1);
                    c.Fill(Disc(-7, 14, 2.2f, d), 0x55606c, 1);
                    c.Fill(Disc(7, 14, 2.2f, d), 0x55606c, 1);
                    break;
                }
                case "plate_chest":
                {
                    // A breastplate: wide shoulders, a pointed foot, a light ridge down the middle, rivets at the shoulders.
                    c = new Canvas(-36, -40, 36, 40);
                    var body = Inside(d, Poly(-26, -30, -8, -34, 8, -34, 26, -30, 28, 2, 16, 24, 0, 34, -16, 24, -28, 2));
                    c.Fill(Grow(body, 2.8f), 0xffffff, 1);
                    c.Fill(body, 0x7d8794, 1);
                    c.Fill(Minus(body, Inside(d, Poly(-40, -18, 40, -18, 40, 50, -40, 50))), 0xa4adb8, 1);
                    c.Fill(Segment(0, -30, 0, 28, 3.2f, d), 0xd6dde5, 1);
                    c.Fill(Disc(-18, -24, 2.4f, d), 0x55606c, 1);
                    c.Fill(Disc(18, -24, 2.4f, d), 0x55606c, 1);
                    break;
                }
                case "tear":
                case "tear_rim":
                {
                    // A jagged tear rising from its foot (the pivot, the canvas middle) 90 px up: dark inside, a red edge.
                    c = new Canvas(-20, -96, 20, 96);
                    float[] ys = { 0, -12, -24, -36, -48, -60, -72, -84, -92 }, cx = { 0, 5, -3, 6, -2, 5, -3, 3, 0 },
                        hw = { 0, 3, 5, 6.5f, 7, 6.5f, 5, 3, 0 };
                    var pts = new List<float>();
                    for (int i = 0; i < ys.Length; i++) { pts.Add(cx[i] + hw[i]); pts.Add(ys[i]); }
                    for (int i = ys.Length - 2; i >= 1; i--) { pts.Add(cx[i] - hw[i]); pts.Add(ys[i]); }
                    var slit = Inside(d, Poly(pts.ToArray()));
                    if (key == "tear_rim")
                    {
                        c.Fill(Grow(slit, 5.5f), 0xffffff, 1);
                        break;
                    }
                    c.Fill(Grow(slit, 2.5f), 0xd83a44, 1);
                    c.Fill(slit, 0x2a1014, 1);
                    break;
                }
                default:
                    return SpecialArt(key);
            }
            return c;
        }
    }
}
