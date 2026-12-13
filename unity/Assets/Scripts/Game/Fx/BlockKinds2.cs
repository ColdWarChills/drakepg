using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// The second batch of the kinds' own looks (the first is BlockKinds.cs): Shadow Hex, Tidal Wave, Trick, Bandage,
    /// Expose. Their pieces are drawn in BlockArtKinds2.cs. Down the line every blow follows BlockEffects' rules: a blow on
    /// one behind flies on from the one in front (Blow.From), and sounds, freezes and shakes are the front's.
    /// </summary>
    internal sealed partial class BlockEffects
    {
        void StepKinds2(float dt)
        {
        }

        // ------------------------------------------------------------------ Shadow Hex

        static readonly float[] HexGather = { .13f, .15f, .19f };
        const float HexFlight = .2f;
        static readonly long[] Rot = { 0x3b2350, 0x5a3d78, 0x1c1028 };

        // A dark seal grows at the staff's head, spinning, with scraps of shadow drawn in; then it is thrown.
        void HexHero(Foe t, int n)
        {
            int s = Sz(n);
            float g = HexGather[s];
            int id = BlockLooks.Weight
                ? Throw(g, .13f + .08f * s, .6f + .05f * s, .3f + .06f * s, 1 + s, 12 + 18 * s, 4 + 6 * s, 5 + 4 * s, .03f + .03f * s)
                : Blow2("cast", g, .05f, .08f, -9 - 3 * s);
            var rim = Take("hex_rim", 0xf3ecff, 1, Fx.OrderFx + 1);
            var hex = Take("hex", 0xffffff, 1, Fx.OrderFx + 2);
            float size = .42f + .1f * s;
            var bits = new List<(SpriteRenderer r, float a, float d)>();
            for (int i = 0; i < 4 + 2 * s; i++)
                bits.Add((Take("scrap" + i % 3, Rot[i % 3], 1, Fx.OrderFx + 1), Random.Range(0, 360f), Random.Range(40, 70f)));
            Vector2 at = Ends(out _, out var tip0) ? tip0 : Hand;
            Anim.Float(0, 1, g, u =>
            {
                if (Ends(out _, out var tip) && (tip - HandNow()).sqrMagnitude < 160 * 160) at = tip;
                float sc = size * Mathf.Lerp(.2f, 1, u);
                Place(rim, at.x, at.y, -400 * u, sc, sc);
                Place(hex, at.x, at.y, -400 * u, sc, sc);
                foreach (var (r, a, d) in bits)
                {
                    float dd = d * (1 - u), aa = (a - 220 * u) * Mathf.Deg2Rad;
                    Place(r, at.x + Mathf.Cos(aa) * dd, at.y + Mathf.Sin(aa) * dd * .7f, a + 300 * u, .55f, .55f);
                }
            }, Ease.QuadIn).OnComplete(() =>
            {
                Give(rim);
                Give(hex);
                foreach (var b in bits) Give(b.r);
            });
        }

        // The seal flies spinning on a short arc, a dark tail behind it; on to the ones behind from the one in front.
        void HexFly(Foe t, BattleEvent e, Blow b, Action land)
        {
            int s = b.S;
            var from = b.From ?? (Ends(out _, out var tip) ? tip : Hand);
            var rim = Take("hex_rim", 0xf3ecff, 1, Fx.OrderFx + 3);
            var hex = Take("hex", 0xffffff, 1, Fx.OrderFx + 4);
            var rib = TakeRibbon();
            rib.Look(0x5a3d78, 0xb79ce0, 0xf3ecff, -.3f, .3f, .25f, true, Fx.OrderFx + 2);
            var trail = new List<Vector2>();
            float sc = (.5f + .1f * s) * (b.From != null ? .8f : 1);
            if (b.From == null) Sfx.Play("swish");
            Fly(from, t, new Vector2(-FoeWidth(t) * .14f, -Mathf.Min(30, t.Fig.TopY * .1f)), FlightOf(b, HexFlight), b.From != null ? 6 : 24 + 6 * s, (p, h, u) =>
            {
                float spin = -900 * u;
                Place(rim, p.x, p.y, spin, sc, sc);
                Place(hex, p.x, p.y, spin, sc, sc);
                trail.Add(p);
                while (trail.Count > 2 && (trail[trail.Count - 1] - trail[1]).magnitude > 100) trail.RemoveAt(0);
                rib.Set(trail, v => 7 * sc * v);
            }, () =>
            {
                Give(rim);
                Give(hex);
                GiveRibbon(rib);
                lastAt = last;
                lastHeading = 0;
                land();
            });
        }

        // It slaps flat on to the body and stays there while it rots, a dark drip running down from it; shadow puffs off it.
        void HexLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float fl = FlashOf[s], k = b.Place > 0 ? .8f : 1;
            var at = lastAt;
            t.Paper?.Hit(at.x + 10, at.y, .25f + .25f * s, e.Element);
            Core(at.x, at.y, .36f * fl * k, 0xe9dcff);
            // a dark ring out from where it struck
            var ring = Take("ring", 0x5a3d78, 1, Fx.OrderFx + 1);
            Play(ring, .22f, u =>
            {
                float sc = (.35f + .7f * u) * fl * k;
                Place(ring, at.x, at.y, 0, sc, sc * .9f);
                Alpha(ring, 1 - u);
            });
            Sparks(at.x, at.y, 3 + 2 * s, -20, 60, 0xd9c8f5, 700);
            Scraps(at.x + 6, at.y, new[] { 0x3b2350L, 0xb79ce0L, t.Def.Look.Color }, 3 + 3 * s, -10, 50, 280 + 100 * s);
            // shadow puffs, rising slowly
            for (int i = 0; i < 2 + s; i++)
            {
                var p = Take("puff", i % 2 == 0 ? 0x3b2350 : 0x5a3d78, .85f, Fx.OrderFx - 1);
                float px = at.x + Random.Range(-20, 24f), py = at.y + Random.Range(-10, 10f), rise = Random.Range(40, 80f), sz = Random.Range(.4f, .6f) * (1 + .25f * s) * k;
                float drift = Random.Range(-10, 20f);
                Play(p, .9f, u =>
                {
                    float e2 = 1 - (1 - u) * (1 - u);
                    Place(p, px + drift * e2, py - rise * e2, 30 * u, sz * (.6f + .6f * e2), sz * (.6f + .6f * e2));
                    Alpha(p, u < .5f ? .85f : .85f * (1 - (u - .5f) / .5f));
                }, .04f + i * .05f);
            }
            StickHex(t, at, s, k);
            if (Printed && e.Damage > 0) Buckle(t, .25f + s * .15f, .2f);
            Takes(t, b, 0xe9dcff);
            if (b.Place == 0) Sfx.Play("void");
        }

        // The seal stuck flat where it struck, popping down to its size, and a drip of rot under it, while Shadow Rot holds.
        void StickHex(Foe t, Vector2 at, int s, float k)
        {
            float size = (.42f + .06f * s) * k, ang = Random.Range(-14, 14f);
            var seal = new Stuck
            {
                R = Take("hex", 0xffffff, 1, Fx.OrderFx - 2), Under = Take("hex_rim", 0xf3ecff, 1, Fx.OrderFx - 3),
                Angle = ang, Until = "shadow_rot", Grace = .5f, Sx = size * 1.6f, Sy = size * 1.6f,
            };
            Stick(t, seal, at.x + Random.Range(-4, 4f), at.y + Random.Range(-4, 4f));
            Anim.Float(1.6f, 1, .12f, v => { seal.Sx = seal.Sy = size * v; }, Ease.QuadOut);
            var drip = new Stuck
            {
                R = Take("drip", 0x4a2d66, 1, Fx.OrderFx - 4), Under = Take("drip_rim", 0x1c1028, 1, Fx.OrderFx - 5),
                Until = "shadow_rot", Grace = .5f, Drip = 1.1f + .3f * s, DripTo = 1 + .25f * s, Sx = .9f * k, Sy = .9f * k,
                Next = .7f + Random.Range(0, .6f), Tints = new[] { 0x4a2d66L, 0x2a1838L },
            };
            Stick(t, drip, at.x + Random.Range(-3, 3f), at.y + 12 * k);
            // at most two seals (and their drips) on one monster
            Cap(t, "shadow_rot", 4);
        }

        // ------------------------------------------------------------------ the table entries

        static void Kinds2()
        {
            Looks["shadow_hex"] = new MoveLook
            {
                Plays = "a dark paper seal grows spinning at the staff's head and is thrown; it slaps flat on the monster with a dark ring and shadow puffs and stays there, a drip of rot running from it, while Shadow Rot lasts; a run of 2 or 3 sends smaller seals on down the line",
                Owns = true, OwnFlight = true,
                LeadOf = n => HexGather[Sz(n)] + HexFlight,
                Flight = HexFlight,
                Hero = (fx, t, n) => fx.HexHero(t, n),
                Fly = (fx, t, e, b, land) => fx.HexFly(t, e, b, land),
                Land = (fx, t, e, b) => fx.HexLand(t, e, b),
            };
        }
    }
}
