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
                default:
                    return null;
            }
            return c;
        }
    }
}
