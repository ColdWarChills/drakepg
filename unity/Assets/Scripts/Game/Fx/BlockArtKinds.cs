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
                default:
                    return null;
            }
            return c;
        }
    }
}
