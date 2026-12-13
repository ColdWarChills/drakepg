using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// The Specials' own looks, in the cut-paper way of the kinds (BlockKinds2.cs): each the loudest thing on screen, free
    /// to use the whole line. Their pieces are drawn in BlockArtSpecials.cs. Sounds, freezes and shakes are the front's.
    /// </summary>
    internal sealed partial class BlockEffects
    {
        // ------------------------------------------------------------------ Meteor

        const float MeteorFall = .6f;
        static readonly long[] MeteorFire = { 0xff6a24, 0xffa53a, 0xffd25a, 0xfff2c2 };

        // He calls it down: a burning paper rock falls from the upper left with its flames streaming behind, its shadow
        // growing on the ground under the monster.
        void MeteorHero(Foe t, int n)
        {
            if (BlockLooks.Weight) BodyFor("meteor", true, n, true, null);
            else Gesture(true);
            var from = new Vector2(t.X - 560, -110);
            var to = new Vector2(t.X - FoeWidth(t) * .1f, t.Aim + 6);
            var v = (to - from).normalized;
            float tail = Mathf.Atan2(-v.x, v.y) * Mathf.Rad2Deg;
            var rock = Take("rock", 0xffffff, 1, Fx.OrderFx + 6);
            var flames = new List<SpriteRenderer>();
            var rims = new List<SpriteRenderer>();
            for (int i = 0; i < 3; i++)
            {
                rims.Add(Take("flame_rim", 0xffffff, 1, Fx.OrderFx + 4 - i));
                flames.Add(Take("flame", 0xffffff, 1, Fx.OrderFx + 5 - i));
            }
            var shadow = Take("dot", 0x2a2018, .0f, Design.Depth(Ground) + 1);
            float lastEmber = 0;
            Sfx.Play("fireball");
            Anim.Float(0, 1, MeteorFall, u =>
            {
                float e = u * u;
                var p = Vector2.Lerp(from, to, e);
                Place(rock, p.x, p.y, -540 * u, 1.45f, 1.45f);
                for (int i = 0; i < 3; i++)
                {
                    // the tongues stream back from the rock, flickering
                    float fl = 1 + .12f * Mathf.Sin(u * 60 + i * 2.1f);
                    float sz = (1.9f - .45f * i) * fl, back = 20 + 34 * i;
                    var q = p - v * back;
                    Place(flames[i], q.x, q.y, tail + 6 * Mathf.Sin(u * 40 + i), sz * .9f, sz);
                    Place(rims[i], q.x, q.y, tail + 6 * Mathf.Sin(u * 40 + i), sz * .9f, sz);
                }
                Place(shadow, to.x, Ground + 4, 0, 1 + 3.5f * e, (1 + 3.5f * e) * .22f);
                Alpha(shadow, .35f * e);
                if (u - lastEmber > .07f)
                {
                    lastEmber = u;
                    Scraps(p.x - v.x * 60, p.y - v.y * 60, MeteorFire, 2, Mathf.Atan2(-v.y, -v.x) * Mathf.Rad2Deg, 40, 160);
                }
            }, Ease.Linear).OnComplete(() =>
            {
                Give(rock);
                Give(shadow);
                foreach (var r in flames) Give(r);
                foreach (var r in rims) Give(r);
            });
        }

        // The rock bursts on it: a flash, rock and fire scraps thrown up, a fan of flames from the spot, and a wall of paper
        // flames running out along the ground both ways down the whole line. Later hits flare smaller on it.
        void MeteorLand(Foe t, BattleEvent e, Blow b)
        {
            float x = t.X - FoeWidth(t) * .1f, y = t.Aim + 6;
            t.Paper?.Hit(x, y, b.K == 0 ? .9f : .35f, "fire");
            if (b.K > 0)
            {
                float fx = x + Random.Range(-30, 30f), fy = y + Random.Range(-30, 20f);
                Core(fx, fy, .45f, 0xfff0c8);
                FlameAt(fx, Ground - 20, .9f, 0, .35f, Random.Range(-25, 25f));
                Scraps(fx, fy, MeteorFire, 4, -90, 60, 380);
                Takes(t, b, 0xfff0c8);
                return;
            }
            Core(x, y, 1.6f, 0xfff0c8);
            Scraps(x, y, new[] { 0x4e2c1eL, 0x7a4630L, 0xff8a2eL }, 14, -90, 75, 760);
            Scraps(x, y, MeteorFire, 12, -90, 60, 620);
            // a fan of tongues out of the spot
            for (int i = 0; i < 7; i++)
            {
                float a = -60 + 20 * i + Random.Range(-6, 6f);
                FlameAt(x + a * .8f, Ground - 16, 2.1f - Mathf.Abs(a) / 60f * .7f, .02f * Mathf.Abs(i - 3), .55f, a * .7f);
            }
            // the wall of flames running out along the ground
            for (float dx = 60; dx < 1400; dx += 52)
                foreach (int side in new[] { 1, -1 })
                {
                    float fx = x + side * dx;
                    if (side < 0 && dx > 170) continue;
                    if (fx > Design.Width + 40) continue;
                    float k = Mathf.Max(.45f, 1.5f - dx / 900f);
                    FlameAt(fx + Random.Range(-10, 10f), Ground + 6, k, dx / 1100f, .5f, Random.Range(-12, 12f));
                }
            var ring = Take("ring", 0xffb347, 1, Design.Depth(Ground) + 2);
            Play(ring, .45f, u =>
            {
                float sc = 1 + 5 * (1 - (1 - u) * (1 - u));
                Place(ring, x, Ground, 0, sc * 1.4f, sc * .28f);
                Alpha(ring, 1 - u);
            });
            Push(t, 30, true);
            t.Tilt = 10;
            Takes(t, b, 0xfff0c8);
            if (b.Place == 0)
            {
                Fx.HitStop(80 * Anim.Speed);
                GameRoot.I.Shake(.3f, 11);
                Sfx.Play("explode");
            }
        }

        // A paper flame popping up from its foot at (x, y), `size` its height scale, after `delay`, lasting `life`.
        void FlameAt(float x, float y, float size, float delay, float life, float deg)
        {
            var rim = Take("flame_rim", 0xffffff, 1, Design.Depth(y) + 3);
            var fl = Take("flame", 0xffffff, 1, Design.Depth(y) + 4);
            float spin = Random.Range(-1f, 1f);
            foreach (var r in new[] { rim, fl })
            {
                var rr = r;
                Play(rr, life, u =>
                {
                    float up = u < .2f ? 1 - (1 - u / .2f) * (1 - u / .2f) : 1;
                    float down = u < .55f ? 1 : 1 - (u - .55f) / .45f;
                    float flick = 1 + .1f * Mathf.Sin(u * 50 + spin * 9);
                    Place(rr, x, y, deg + 8 * spin * u, size * .8f * Mathf.Lerp(1, .6f, 1 - down), size * up * down * flick);
                }, delay);
            }
        }

        // ------------------------------------------------------------------ Warbreaker

        const float BreakWind = .17f, BreakStrike = .07f;
        static readonly long[] Rubble = { 0x6e6152, 0x9c8b74, 0xffc24a, 0x4a4036 };

        // He leaps with the blade raised high and slams it into the ground in front of the monster.
        void BreakHero(Foe t, int n)
        {
            if (!BlockLooks.Weight || doll == null)
            {
                Blow2("attack", BreakWind, BreakStrike, .1f, 60);
                return;
            }
            Swing(.43f, BreakWind, BreakStrike, .36f, .74f, .48f, 3, 62, 26, 15, .13f);
            // up into the leap as he raises it (this replaces Swing's settle), down with the blow
            bodyHop.Set(BreakWind, 48);
            Sfx.Play("whoosh");
        }

        // The front: the ground breaks where the blade went in and a crack runs out along it under the whole line. Each
        // monster as the crack reaches it: stone slabs burst up under it, rubble thrown up, a jolt. Later hits are sparks.
        void BreakLand(Foe t, BattleEvent e, Blow b)
        {
            float x = t.X, y = t.Aim;
            t.Paper?.Hit(x, y, b.K == 0 ? .6f : .3f, "earth");
            if (b.K > 0)
            {
                Sparks(x + Random.Range(-20, 20f), y + Random.Range(-20, 20f), 5, -60, 90, 0xffd27a);
                Takes(t, b, 0xfff0c8);
                return;
            }
            float w = FoeWidth(t);
            if (b.Place == 0)
            {
                float x0 = x - w * .5f - 70;
                Rift(x0, lineUp.Count > 1 ? lineUp[lineUp.Count - 1].X + 90 : x + w * .6f, (lineUp.Count - 1) * LineTravel);
                Core(x0, Ground - 10, 1.2f, 0xfff0c8);
                Scraps(x0, Ground - 10, Rubble, 12, -90, 70, 640);
                Fx.HitStop(90 * Anim.Speed);
                GameRoot.I.Shake(.3f, 11);
                Sfx.Play("explode");
                if (b.Bonus > 0)
                {
                    // the bonus at half HP or less: a brighter flare, so he learns when to fire it
                    Fx.CritFlare(world, x, y, 0xffffff);
                    GameRoot.I.Flash(.16f, new Color(1, .95f, .8f, .3f));
                    Ui.FloatText(x, t.Top - 30, "Wounded: +35%", Design.Hex(0xfff0b0), 25, jitterX: 0);
                }
            }
            float k = b.Place == 0 ? 1 : .85f;
            Slabs(t, x, w, k);
            Scraps(x, Ground - 20, Rubble, 8, -90, 55, 520 * k);
            Push(t, 22 * k, true);
            t.Tilt = 8 * k;
            Takes(t, b, 0xfff0c8);
        }

        // Three slabs jut up around a monster `w` wide, behind it (it stays seen in front), fast, hold, sink back.
        void Slabs(Foe t, float x, float w, float k)
        {
            float[] at = { -.42f, .05f, .44f }, tall = { .85f, 1.3f, .95f }, lean = { -20, 3, 22 };
            int behind = t.Fig != null ? t.Fig.Order - 3 : Design.Depth(Ground);
            for (int i = 0; i < 3; i++)
            {
                float sx = x + w * at[i] + Random.Range(-8, 8f), h = tall[i] * k * Mathf.Clamp(w / 150, .8f, 1.6f), dg = lean[i];
                bool flip = i == 2;
                var rim = Take("slab_rim", 0xffffff, 1, behind);
                var sl = Take("slab", 0xffffff, 1, behind + 1);
                foreach (var r in new[] { rim, sl })
                {
                    var rr = r;
                    Play(rr, .62f, u =>
                    {
                        float up = u < .12f ? 1 - (1 - u / .12f) * (1 - u / .12f) * (1 - u / .12f) : u < .62f ? 1 : 1 - (u - .62f) / .38f;
                        float over = u < .12f ? 1 : 1 + .08f * Mathf.Sin((u - .12f) * 40) * Mathf.Max(0, 1 - (u - .12f) * 6);
                        Place(rr, sx, Ground + 8, dg, (flip ? -1 : 1) * h * .9f, h * up * over);
                    }, .015f * i);
                }
            }
        }

        // The crack runs from x0 to x1 along the ground in `seconds`, stays, fades.
        void Rift(float x0, float x1, float seconds)
        {
            var r = Take("rift", 0xffffff, 1, Design.Depth(Ground) + 1);
            float len = Mathf.Max(80, x1 - x0) / 600f, run = Mathf.Max(.06f, seconds);
            Play(r, run + .9f, u =>
            {
                float tt = u * (run + .9f);
                float grow = Mathf.Clamp01(tt / run);
                // the canvas runs from its middle to the right: place its middle at x0
                Place(r, x0, Ground + 6, 0, len * grow, 1.6f);
                Alpha(r, tt < run + .5f ? 1 : 1 - (tt - run - .5f) / .4f);
            });
        }

        // ------------------------------------------------------------------ the table entries

        static void Specials()
        {
            Looks["meteor"] = new MoveLook
            {
                Plays = "he calls it down: a burning paper rock falls from the upper left trailing flames, its shadow growing under the monster; it bursts on it (rock and fire scraps, a fan of flames) and a wall of paper flames runs out along the ground down the whole line; later hits flare smaller",
                Owns = true,
                OwnFlight = true,
                LeadOf = n => MeteorFall,
                Hero = (fx, t, n) => fx.MeteorHero(t, n),
                Land = (fx, t, e, b) => fx.MeteorLand(t, e, b),
            };
            Looks["warbreaker"] = new MoveLook
            {
                Plays = "he leaps and slams the blade into the ground; a gold-edged crack runs along the ground under the whole line and stone slabs burst up under each monster as it reaches it (rubble, a jolt); a white flare and \"Wounded: +35%\" when its bonus applies",
                Owns = true,
                LeadOf = n => BreakWind + BreakStrike,
                Hero = (fx, t, n) => fx.BreakHero(t, n),
                Land = (fx, t, e, b) => fx.BreakLand(t, e, b),
            };
        }
    }
}
