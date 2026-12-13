using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The pieces of the kinds made after Strike, Fire and Knives (BlockKinds.cs): Frost's shards and spikes, Poison's
    /// globs, blots and drips, Wind's torn strips. Drawn in code at first use with soft edges, like BlockArt. A piece whose
    /// pivot must be at one end (a spike's base, a drip's top, a strip's pinned end) is drawn from the canvas middle out.
    /// </summary>
    public static partial class Fx
    {
        // the shard's outline, pointing +x (tip at `tip`)
        static float[] ShardPoly(float tip) => new float[] { tip, 0, -2, -7, -24, -1.5f, -24, 1.5f, -2, 7 };

        // a blot: a middle, lobes round it of seeded sizes, and a few loose drops
        static Func<float, float, float> Blot(int seed, float r, float d, float grow = 0)
        {
            var rnd = new System.Random(seed);
            var parts = new List<Func<float, float, float>> { Disc(0, 0, r + grow, d) };
            int lobes = 7;
            for (int i = 0; i < lobes; i++)
            {
                float a = (i + (float)rnd.NextDouble() * .5f) * Mathf.PI * 2 / lobes;
                float reach = r * (.55f + .5f * (float)rnd.NextDouble()), size = r * (.35f + .22f * (float)rnd.NextDouble());
                parts.Add(Disc(Mathf.Cos(a) * reach, Mathf.Sin(a) * reach, size + grow, d));
                if (i % 2 == 0)
                {
                    float far = r * (1.35f + .35f * (float)rnd.NextDouble());
                    parts.Add(Disc(Mathf.Cos(a + .2f) * far, Mathf.Sin(a + .2f) * far, r * .13f + grow, d));
                }
            }
            return Union(parts.ToArray());
        }

        /// <summary>A kind's piece by its key, or null when the key is none of these.</summary>
        static Canvas KindArt(string key)
        {
            const float d = Density;
            Canvas c;
            switch (key)
            {
                // --- Frost ---
                case "shard":
                case "shard_stuck":
                {
                    // An ice shard flying +x: a pale rim, a light upper face, a deeper lower face, a white edge. Stuck: the
                    // tip is in the body, a little frost star where it went in.
                    bool stuck = key == "shard_stuck";
                    float tip = stuck ? 6 : 30;
                    c = new Canvas(-30, -12, 34, 12);
                    var all = Inside(d, Poly(stuck ? new float[] { tip, -3.5f, -2, -7, -24, -1.5f, -24, 1.5f, -2, 7, tip, 3.5f } : ShardPoly(tip)));
                    c.Fill(Grow(all, 2.2f), 0xf4fbff, 1);
                    c.Fill(all, 0x9fd6fb, 1);
                    c.Fill(Inside(d, Poly(-24, 0, -2, 0, tip, stuck ? 0 : 0, tip, stuck ? 3.5f : 0, -2, 7, -24, 1.5f)), 0x4f8fcc, 1);
                    c.Fill(Segment(-20, -1.2f, stuck ? tip - 1 : 18, -1.2f, 1.3f, d), 0xffffff, 1);
                    if (stuck)
                    {
                        var star = Inside(d, Poly(tip, -9, tip + 2, -2, tip + 8, 0, tip + 2, 2, tip, 9, tip - 2, 2, tip - 8, 0, tip - 2, -2));
                        c.Fill(Grow(star, 1.5f), 0xf4fbff, 1);
                        c.Fill(star, 0xc9ecff, 1);
                    }
                    break;
                }
                case "spikes":
                case "spikes_rim":
                {
                    // The frost burst: eight crystal spikes, long and short in turn, round a small middle.
                    c = new Canvas(-60, -60, 60, 60);
                    var parts = new List<Func<float, float, float>> { Disc(0, 0, 11, d) };
                    for (int i = 0; i < 8; i++)
                    {
                        float a = (i * 45 + 10) * Mathf.Deg2Rad, len = i % 2 == 0 ? 52 : 32, w = i % 2 == 0 ? 8 : 6;
                        float cx = Mathf.Cos(a), sx = Mathf.Sin(a);
                        parts.Add(Inside(d, Poly(cx * len, sx * len, -sx * w + cx * 8, cx * w + sx * 8, -cx * 2, -sx * 2, sx * w + cx * 8, -cx * w + sx * 8)));
                    }
                    var shape = Union(parts.ToArray());
                    c.Fill(key == "spikes_rim" ? Grow(shape, 3.5f) : shape, 0xffffff, 1);
                    break;
                }
                case "spike":
                {
                    // An ice spike standing up from the ground, its base at the pivot: a lit face and a shade face.
                    c = new Canvas(-11, -44, 11, 44);
                    var all = Inside(d, Poly(0, -40, 8, 0, -8, 0));
                    c.Fill(Grow(all, 1.8f), 0xf4fbff, 1);
                    c.Fill(all, 0xb9e3fb, 1);
                    c.Fill(Inside(d, Poly(0, -40, 8, 0, 1, 0)), 0x5f9fd6, 1);
                    break;
                }
                case "ring":
                    c = new Canvas(-62, -62, 62, 62);
                    c.Fill(Minus(Disc(0, 0, 60, d), Disc(0, 0, 51, d)), 0xffffff, 1);
                    break;
                // --- Poison ---
                case "glob":
                {
                    // A flying drop of poison +x: a round head, a tail licking back, a pale rim, two greens and a shine.
                    c = new Canvas(-30, -16, 18, 16);
                    var all = Union(Disc(4, 0, 11, d), Inside(d, Poly(4, -11, -26, 0, 4, 11)));
                    c.Fill(Grow(all, 2.2f), 0xf3ffe2, 1);
                    c.Fill(all, 0x4f9a2a, 1);
                    c.Fill(Union(Disc(5, -2, 8, d), Inside(d, Poly(5, -9, -16, -1, 5, 5))), 0x8fd14a, 1);
                    c.Fill(Disc(8, -5, 2.6f, d), 0xf6ffe8, 1);
                    break;
                }
                case "splat":
                    c = new Canvas(-48, -48, 48, 48);
                    c.Fill(Blot(7, 22, d), 0xffffff, 1);
                    break;
                case "splat_rim":
                    c = new Canvas(-48, -48, 48, 48);
                    c.Fill(Blot(7, 22, d, 3), 0xffffff, 1);
                    break;
                case "splat_hi":
                    c = new Canvas(-48, -48, 48, 48);
                    c.Fill(Blot(11, 13, d), 0xffffff, 1);
                    break;
                case "drip":
                case "drip_rim":
                {
                    // A drip running down from its top (the pivot): a thin stem, a round drop at the end.
                    float g = key == "drip_rim" ? 2 : 0;
                    // short and fat, wider at the top where it leaves the blot, a round drop at its end
                    c = new Canvas(-10, -34, 10, 34);
                    c.Fill(Union(Inside(d, Poly(-5 - g, 0, 5 + g, 0, 3 + g, 20, -3 - g, 20)), Disc(0, 23, 6.5f + g, d)), 0xffffff, 1);
                    break;
                }
                // --- Wind ---
                case "strip":
                case "strip_rim":
                {
                    // A strip of the monster's paper torn half off, pinned at the pivot and flapping out +x: it narrows and
                    // ends ragged.
                    float g = key == "strip_rim" ? 2 : 0;
                    c = new Canvas(-46, -10, 46, 10);
                    var strip = Inside(d, Poly(0, -5, 30, -3.5f, 34, -1, 38, -3, 41, 1, 36, 2.5f, 30, 3.5f, 0, 5));
                    c.Fill(g > 0 ? Grow(strip, g) : strip, 0xffffff, 1);
                    break;
                }
                // --- Guard ---
                case "shield_l":
                case "shield_r":
                {
                    // One half of a paper heater shield, its fold on the pivot (x = 0): the left half lit, the right half in
                    // the fold's shade; a pale rim, an inner band, half a brass boss.
                    bool left = key == "shield_l";
                    float m = left ? 1 : -1;
                    c = new Canvas(-52, -66, 52, 66);
                    var half = Inside(d, Poly(-46 * m, -56, 0, -56, 0, 60, -18 * m, 40, -38 * m, 12, -46 * m, -12));
                    var band = Inside(d, Poly(-36 * m, -46, 0, -46, 0, 46, -14 * m, 30, -30 * m, 8, -36 * m, -10));
                    c.Fill(Grow(half, 3), 0xfff4e2, 1);
                    c.Fill(half, left ? 0x6fa8cc : 0x4f86ad, 1);
                    c.Fill(band, left ? 0x9fcde6 : 0x77aacb, 1);
                    c.Fill(Inside(d, Poly(-36 * m, -46, 0, -46, 0, -40, -36 * m, -40)), 0xffffff, .55f);
                    var boss = Minus(Disc(0, -4, 12, d), Inside(d, Poly(0, -20, 20 * m, -20, 20 * m, 20, 0, 20)));
                    c.Fill(Grow(boss, 1.5f), 0xfff4e2, 1);
                    c.Fill(boss, left ? 0xe0b04a : 0xb98a32, 1);
                    break;
                }
                // --- Support ---
                case "leaf":
                {
                    // A paper leaf along +x: a pale rim, a lit half and a shaded half, the midrib.
                    c = new Canvas(-20, -10, 20, 10);
                    var leaf = Inside(d, (x, y) => { float u = (x + 17) / 34; return u >= 0 && u <= 1 && Mathf.Abs(y) <= 8 * Mathf.Sin(u * Mathf.PI) * (1 - .25f * u); });
                    c.Fill(Grow(leaf, 1.8f), 0xf6ffe8, 1);
                    c.Fill(leaf, 0x5fb85a, 1);
                    c.Fill((x, y) => y < 0 ? leaf(x, y) : 0, 0x8fdc6e, 1);
                    c.Fill(Segment(-15, 0, 14, 0, 1.2f, d), 0xe9ffd6, 1);
                    break;
                }
                case "petal":
                {
                    // A gold petal, round end out (+x).
                    c = new Canvas(-14, -9, 14, 9);
                    var petal = Union(Disc(4, 0, 7, d), Inside(d, Poly(4, -7, -12, 0, 4, 7)));
                    c.Fill(Grow(petal, 1.6f), 0xfff8e0, 1);
                    c.Fill(petal, 0xffc94a, 1);
                    c.Fill(Disc(5, -2, 3.5f, d), 0xffe9a0, 1);
                    break;
                }
                // --- Shout ---
                case "ray":
                case "ray_rim":
                {
                    // A ray going out +x from the pivot: wide at its root, a sharp tip.
                    float g = key == "ray_rim" ? 2.2f : 0;
                    c = new Canvas(-66, -10, 66, 10);
                    var ray = Inside(d, Poly(6, -5, 60, 0, 6, 5));
                    c.Fill(g > 0 ? Grow(ray, g) : ray, 0xffffff, 1);
                    break;
                }
                case "halo":
                {
                    // A sunburst crown of twelve short points round a hole, gold with a pale rim.
                    c = new Canvas(-50, -50, 50, 50);
                    var pts = new List<float>();
                    for (int i = 0; i < 24; i++)
                    {
                        float a = i * Mathf.PI / 12, r = i % 2 == 0 ? 46 : 33;
                        pts.Add(Mathf.Cos(a) * r);
                        pts.Add(Mathf.Sin(a) * r);
                    }
                    var star = Minus(Inside(d, Poly(pts.ToArray())), Disc(0, 0, 24, d));
                    c.Fill(Grow(star, 2.2f), 0xfff6dc, 1);
                    c.Fill(star, 0xffbf3a, 1);
                    c.Fill(Minus(Disc(0, 0, 33, d), Disc(0, 0, 28, d)), 0xffe28a, 1);
                    break;
                }
                // --- Spark ---
                case "zap":
                case "zap_rim":
                {
                    // A jagged paper bolt from the pivot out +x to 100: thin legs that zig and zag, a fork near its end.
                    float w = key == "zap_rim" ? 11 : 5.5f;
                    c = new Canvas(-104, -24, 104, 24);
                    float[] p = { 0, 0, 16, -8, 27, 5, 46, -9, 58, 7, 76, -6, 88, 4, 100, 0 };
                    var legs = new List<Func<float, float, float>>();
                    for (int i = 0; i + 3 < p.Length; i += 2) legs.Add(Segment(p[i], p[i + 1], p[i + 2], p[i + 3], w * (1 - .35f * i / p.Length), d));
                    legs.Add(Segment(76, -6, 90, -17, w * .55f, d));
                    c.Fill(Union(legs.ToArray()), 0xffffff, 1);
                    break;
                }
                // --- Sunder ---
                case "crack":
                case "crack_rim":
                {
                    // A torn crack running down from the pivot (the top) to y = 92: wide at the top, jagged, ending in a hair.
                    float g = key == "crack_rim" ? 3 : 0;
                    c = new Canvas(-26, -96, 26, 96);
                    float[] p = { 0, 0, 7, 14, -4, 30, 6, 46, -5, 62, 3, 78, -1, 92 };
                    var legs = new List<Func<float, float, float>>();
                    for (int i = 0; i + 3 < p.Length; i += 2)
                    {
                        float k = (float)i / p.Length;
                        legs.Add(Segment(p[i], p[i + 1], p[i + 2], p[i + 3], 9 * (1 - k) + 1.5f + 2 * g, d));
                    }
                    legs.Add(Segment(6, 46, 16, 54, 3 + 2 * g, d));
                    legs.Add(Segment(-4, 30, -14, 36, 3.5f + 2 * g, d));
                    c.Fill(Union(legs.ToArray()), 0xffffff, 1);
                    break;
                }
                // --- Bash ---
                case "bump":
                case "bump_rim":
                {
                    // A flat round knock: a ring of paper with a few notches, seen face on.
                    bool rim = key == "bump_rim";
                    c = new Canvas(-64, -64, 64, 64);
                    var ring = Minus(Disc(0, 0, rim ? 58 : 54, d), Disc(0, 0, rim ? 36 : 40, d));
                    if (!rim)
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * Mathf.PI / 3 + .3f;
                            ring = Minus(ring, Disc(Mathf.Cos(a) * 56, Mathf.Sin(a) * 56, 7, d));
                        }
                    c.Fill(ring, 0xffffff, 1);
                    break;
                }
                default:
                    return KindArt2(key);
            }
            return c;
        }
    }
}
