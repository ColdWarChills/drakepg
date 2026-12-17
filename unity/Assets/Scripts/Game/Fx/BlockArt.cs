using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The block fight's hit pieces, drawn in code at first use like the other effect textures (no art): flat cut-paper
    /// shapes with soft (anti-aliased) edges. White ones are tinted when drawn; the knife and the bolt are baked in their
    /// own two or three tones with a pale sticker rim. Scale 1 draws a piece at its design size.
    /// </summary>
    public static partial class Fx
    {
        static readonly Dictionary<string, Sprite> blockArt = new Dictionary<string, Sprite>();

        /// <summary>A block-fight piece by its name (dot, star4, crescent, crescent_rim, crescent_core, slit, slit_rim, petals,
        /// puff, lens, scrap0-2, knife, knife_stuck, bolt).</summary>
        internal static Sprite BlockArt(string key)
        {
            if (blockArt.TryGetValue(key, out var s) && s != null) return s;
            s = DrawBlockArt(key);
            blockArt[key] = s;
            return s;
        }

        /// <summary>A pooled particle burst with a block-fight piece (Burst for the textures of FxArt).</summary>
        internal static void BlockBurst(Transform parent, float x, float y, string piece, int count, Emit cfg)
        {
            var sys = WorldSystem(parent);
            if (sys == null || cfg == null) return;
            var sprite = BlockArt(piece);
            for (int i = 0; i < count; i++) sys.Spawn(cfg, sprite, x, y, i, null);
        }

        static Func<float, float, float> Union(params Func<float, float, float>[] parts) => (x, y) =>
        {
            float a = 0;
            foreach (var p in parts) a = Mathf.Max(a, p(x, y));
            return a;
        };

        static Func<float, float, float> Minus(Func<float, float, float> a, Func<float, float, float> b) => (x, y) => Mathf.Min(a(x, y), 1 - b(x, y));

        static Func<float, float, float> Grow(Func<float, float, float> a, float r) => (x, y) =>
        {
            float v = a(x, y);
            for (int k = 0; k < 12; k++)
            {
                float an = k * Mathf.PI / 6;
                v = Mathf.Max(v, a(x + Mathf.Cos(an) * r, y + Mathf.Sin(an) * r));
            }
            return v;
        };

        // A soft-edged ellipse turned by `deg` (coverage from its normalised distance).
        static Func<float, float, float> Oval(float cx, float cy, float rx, float ry, float deg, float d) => (x, y) =>
        {
            float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            float dx = x - cx, dy = y - cy, u = dx * c + dy * s, v = -dx * s + dy * c;
            float q = Mathf.Sqrt(u * u / (rx * rx) + v * v / (ry * ry));
            return Mathf.Clamp01((1 - q) * Mathf.Min(rx, ry) * d + .5f);
        };

        static Sprite DrawBlockArt(string key, bool readable = false)
        {
            Canvas c = KindArt(key);
            if (c != null) return c.ToSprite("block_" + key, readable);
            const float d = Density;
            switch (key)
            {
                case "ranger_arrow":
                    c = new Canvas(-50,-13,50,13);
                    c.Fill(Inside(d,Poly(-46,-3,26,-3,22,-11,48,0,22,11,26,3,-46,3)),0x302728,1);
                    c.Fill(Inside(d,Poly(-44,-1,30,-1,30,1,-44,1)),0xffda85,1);
                    c.Fill(Inside(d,Poly(26,-7,44,0,26,7,30,0)),0xfff9d1,1);
                    c.Fill(Inside(d,Poly(-48,-10,-29,-10,-17,0,-29,10,-48,10,-40,0)),0x15382e,1);
                    c.Fill(Inside(d,Poly(-44,-8,-30,-8,-21,0,-30,8,-44,8,-36,0)),0x80e7a4,1);
                    break;
                case "dot":
                    c = new Canvas(-17, -17, 17, 17);
                    c.Fill(Disc(0, 0, 16, d), 0xffffff, 1);
                    break;
                case "star4":
                {
                    c = new Canvas(-25, -25, 25, 25);
                    var star = Inside(d, Poly(0, -24, 6, -6, 24, 0, 6, 6, 0, 24, -6, 6, -24, 0, -6, -6));
                    c.Fill(Union(star, Disc(0, 0, 8, d)), 0xffffff, 1);
                    break;
                }
                // The moon-shaped cut flash, its bulge toward +x: the cut tone, a pale rim round it, a white line inside.
                case "crescent":
                    c = new Canvas(-66, -66, 66, 66);
                    c.Fill(Minus(Disc(0, 0, 60, d), Disc(-18, 0, 54, d)), 0xffffff, 1);
                    break;
                case "crescent_rim":
                    c = new Canvas(-66, -66, 66, 66);
                    c.Fill(Minus(Disc(0, 0, 64, d), Disc(-18, 0, 51, d)), 0xffffff, 1);
                    break;
                case "crescent_core":
                    c = new Canvas(-66, -66, 66, 66);
                    c.Fill(Minus(Disc(0, 0, 57, d), Disc(-12, 0, 54, d)), 0xffffff, 1);
                    break;
                // A thin lens (a cut left on the body), and a fatter one for its pale rim.
                case "slit":
                    c = new Canvas(-44, -6, 44, 6);
                    c.Fill(Lens(40, 2.6f, d), 0xffffff, 1);
                    break;
                case "slit_rim":
                    c = new Canvas(-46, -8, 46, 8);
                    c.Fill(Lens(44, 5.5f, d), 0xffffff, 1);
                    break;
                // A spark line: long and hard-edged (not a glow).
                case "lens":
                    c = new Canvas(-34, -4, 34, 4);
                    c.Fill(Lens(32, 2.6f, d), 0xffffff, 1);
                    break;
                // Eight round petals round a middle: a fire burst.
                case "petals":
                {
                    c = new Canvas(-50, -50, 50, 50);
                    var parts = new List<Func<float, float, float>> { Disc(0, 0, 19, d) };
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45, r = i % 2 == 0 ? 27 : 21;
                        parts.Add(Oval(Mathf.Cos(a * Mathf.Deg2Rad) * r, Mathf.Sin(a * Mathf.Deg2Rad) * r, i % 2 == 0 ? 21 : 16, 10, a, d));
                    }
                    c.Fill(Union(parts.ToArray()), 0xffffff, 1);
                    break;
                }
                // A flat puff of smoke: four discs run together.
                case "puff":
                    c = new Canvas(-38, -32, 38, 32);
                    c.Fill(Union(Disc(0, 2, 20, d), Disc(17, 6, 14, d), Disc(-16, 7, 13, d), Disc(4, -12, 14, d)), 0xffffff, 1);
                    break;
                case "scrap0":
                    c = new Canvas(-11, -10, 11, 10);
                    c.Fill(Inside(d, Poly(-9, -6, 9, -8, 7, 8, -8, 5)), 0xffffff, 1);
                    break;
                case "scrap1":
                    c = new Canvas(-11, -10, 11, 10);
                    c.Fill(Inside(d, Poly(-9, -4, 9, -8, 2, 9)), 0xffffff, 1);
                    break;
                case "scrap2":
                    c = new Canvas(-11, -10, 11, 10);
                    c.Fill(Inside(d, Poly(-7, -9, 9, -3, 6, 8, -9, 4)), 0xffffff, 1);
                    break;
                case "knife":
                case "knife_stuck":
                    c = Knife(key == "knife_stuck");
                    break;
                case "bolt":
                {
                    // A fire bolt flying toward +x: a round head, a tail that licks back, two tongues; a cream rim, three tones.
                    c = new Canvas(-48, -24, 30, 24);
                    var outer = Union(Disc(8, 0, 15, d), Inside(d, Poly(8, -15, -42, 0, 8, 15)),
                        Inside(d, Poly(0, -12, -26, -17, -10, -4)), Inside(d, Poly(0, 12, -26, 17, -10, 4)));
                    var mid = Union(Disc(10, 0, 10.5f, d), Inside(d, Poly(10, -10, -24, 0, 10, 10)));
                    c.Fill(Grow(outer, 2.5f), 0xfff3dc, 1);
                    c.Fill(outer, 0xff5f1f, 1);
                    c.Fill(mid, 0xffad2e, 1);
                    c.Fill(Disc(13, 0, 5.5f, d), 0xfff4c0, 1);
                    break;
                }
                default:
                    c = new Canvas(-4, -4, 4, 4);
                    c.Fill(Disc(0, 0, 3, d), 0xffffff, 1);
                    break;
            }
            return c.ToSprite("block_" + key, readable);
        }

        // A lens `half` long each way and `thick` thick in the middle (two arcs).
        static Func<float, float, float> Lens(float half, float thick, float d)
        {
            float r = (half * half + thick * thick) / (2 * thick);
            return (x, y) => Mathf.Min(Disc(0, thick - r, r, d)(x, y), Disc(0, r - thick, r, d)(x, y));
        }

        // A throwing knife pointing +x: a cream sticker rim, a wrapped handle, a brass guard, a steel blade with its edge.
        // Stuck: the blade ends where it went in, with a dark slot.
        static Canvas Knife(bool stuck)
        {
            const float d = Density;
            var c = new Canvas(-32, -11, stuck ? 16 : 34, 11);
            float tip = stuck ? 10 : 31;
            var handle = Inside(d, RoundRect(-28, -3.5f, 21, 7, 3));
            var guard = Inside(d, RoundRect(-8, -7, 4, 14, 1.5f));
            var blade = stuck ? Inside(d, Poly(-5, -5, tip, -4, tip, 4, -5, 5)) : Inside(d, Poly(-5, -5, 14, -5.5f, tip, 0, 14, 5.5f, -5, 5));
            var all = Union(handle, guard, blade);
            c.Fill(Grow(all, 2.4f), 0xfff4e2, 1);
            c.Fill(handle, 0x5b3a26, 1);
            for (int i = 0; i < 4; i++) c.Fill(Segment(-25 + i * 5, -3.5f, -23 + i * 5, 3.5f, 1.3f, d), 0x3a2418, 1);
            c.Fill(guard, 0xc99a3c, 1);
            c.Fill(blade, 0xd5dde6, 1);
            c.Fill(stuck ? Inside(d, Poly(-5, 1, tip, 1, tip, 4, -5, 5)) : Inside(d, Poly(-5, 1, 14, 1.5f, tip, 0, 14, 5.5f, -5, 5)), 0x8a98a8, 1);
            c.Fill(Segment(-3, -2.5f, stuck ? tip - 1 : 18, -2.5f, 1.2f, d), 0xf6fafd, 1);
            if (stuck) c.Fill(Inside(d, RoundRect(tip - 2, -6, 4, 12, 2)), 0x2a1c16, 1);
            return c;
        }
    }
}
