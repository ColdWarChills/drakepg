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
            // a ring of flames round its feet, only under the one it hit (Meteor hits the front alone)
            float fw = FoeWidth(t);
            for (float dx = -fw * .7f; dx <= fw * .7f; dx += 30)
            {
                float k = Mathf.Lerp(1.5f, .7f, Mathf.Abs(dx) / (fw * .7f));
                FlameAt(x + dx + Random.Range(-6, 6f), Ground + 6, k, Mathf.Abs(dx) / 1200f, .55f, Random.Range(-12, 12f));
            }
            float rw = Mathf.Max(1, fw / 110f);
            var ring = Take("ring", 0xffb347, 1, Design.Depth(Ground) + 2);
            Play(ring, .45f, u =>
            {
                float sc = (.6f + 1.6f * (1 - (1 - u) * (1 - u))) * rw;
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

        // ------------------------------------------------------------------ Firestorm / Icestorm

        const float StormGather = .3f, StormFall = .17f, StormGap = .1f;

        sealed class StormKit
        {
            public long Cloud, Belly;
            public long[] Bits;
            public bool Ice, Bolt;
        }

        static readonly StormKit FireStorm = new StormKit
        {
            Cloud = 0x6a3a3a, Belly = 0x3e2026, Bits = new[] { 0xff6a24L, 0xffa53aL, 0xffd25aL, 0xfff2c2L },
        };
        static readonly StormKit IceStorm = new StormKit
        {
            Cloud = 0x8fb4d4, Belly = 0x4f7398, Bits = new[] { 0x9fd6fbL, 0xd6f1ffL, 0xffffffL, 0x4f8fccL }, Ice = true,
        };

        // He casts it: storm clouds roll out over the whole line from above him, then fire (or ice) rains onto each monster,
        // one piece arriving with each of its hits, a few more onto the ground between them.
        void StormHero(Foe t, int n, StormKit kit)
        {
            if (BlockLooks.Weight) BodyFor(kit.Bolt ? "thunderstorm" : kit.Ice ? "icestorm" : "firestorm", true, n, true, null);
            else Gesture(true);
            var foes = new List<Foe>();
            for (int p = 0; p < lineUp.Count && p < countAt.Length; p++)
                if (p == 0 || countAt[p] > 0) foes.Add(lineUp[p]);
                else break;
            if (foes.Count == 0 && t != null) foes.Add(t);
            if (foes.Count == 0) return;
            float left = foes[0].X - FoeWidth(foes[0]) * .7f, right = foes[foes.Count - 1].X + FoeWidth(foes[foes.Count - 1]) * .6f;
            float end = StormGather + StormFall + (foes.Count - 1) * LineTravel + 3 * StormGap;
            // the clouds: rolling in from above him, spread over the line, gone after the last strike
            int clouds = Mathf.Clamp(Mathf.CeilToInt((right - left) / 230f), 2, 5);
            for (int i = 0; i < clouds; i++)
            {
                float cx = Mathf.Lerp(left, right, clouds == 1 ? .5f : i / (clouds - 1f)), cy = 196 + 14 * (i % 2);
                float sc = 1.05f + .15f * ((i + 1) % 2), delay = i * .04f;
                var cl = Take("cloud", kit.Cloud, 1, Fx.OrderFx + 3 + i % 2);
                float startX = home + 40;
                Play(cl, end + .4f, u =>
                {
                    float tt = u * (end + .4f);
                    float in1 = Mathf.Clamp01(tt / StormGather), e = 1 - (1 - in1) * (1 - in1) * (1 - in1);
                    float outU = Mathf.Clamp01((tt - end) / .4f);
                    float x = Mathf.Lerp(startX, cx, e) + 6 * Mathf.Sin(tt * 5 + i);
                    Place(cl, x, cy - 30 * outU, 0, sc * Mathf.Lerp(.4f, 1, e), sc * Mathf.Lerp(.4f, 1, e) * (1 - .3f * outU));
                    Alpha(cl, 1 - outU);
                }, delay);
            }
            Sfx.Play(kit.Bolt ? "charge" : kit.Ice ? "freeze" : "fireball");
            // what falls: one per hit on each monster, timed to land with it (a thunderstorm's bolts come at the hit)
            if (kit.Bolt) return;
            for (int p = 0; p < foes.Count; p++)
            {
                var f2 = foes[p];
                int hits = Mathf.Max(1, p < countAt.Length ? countAt[p] : 1);
                for (int k = 0; k < hits; k++)
                {
                    float land = StormGather + StormFall + k * StormGap + p * LineTravel;
                    float tx = f2.X + Random.Range(-.22f, .22f) * FoeWidth(f2), ty = f2.Aim + Random.Range(-10, 30f);
                    Falling(kit, tx, ty, land - StormFall, p == 0 && k == 0 ? 1.25f : 1);
                }
            }
            // a few more onto the ground between and around them
            for (int i = 0; i < 8; i++)
            {
                float gx = Mathf.Lerp(left - 40, right + 40, (i + .5f) / 8f) + Random.Range(-30, 30f);
                Falling(kit, gx, Ground - 4, StormGather + Random.Range(0, end - StormGather - StormFall), .8f, true);
            }
        }

        // One fire comet or ice shard dropping from the clouds onto (x, y), starting after `delay`.
        void Falling(StormKit kit, float x, float y, float delay, float size, bool ground = false)
        {
            float fromX = x - 60, fromY = 225;
            if (kit.Ice)
            {
                var sh = Take("shard", 0xffffff, 1, Fx.OrderFx + 6);
                Play(sh, StormFall, u =>
                {
                    float e = u * u;
                    // the shard points +x: turned to point down its fall
                    Place(sh, Mathf.Lerp(fromX, x, e), Mathf.Lerp(fromY, y, e), 90 - Mathf.Atan2(x - fromX, y - fromY) * Mathf.Rad2Deg + 0, 2.6f * size, 2.6f * size);
                }, delay);
            }
            else
            {
                var rim = Take("flame_rim", 0xffffff, 1, Fx.OrderFx + 5);
                var fl = Take("flame", 0xffffff, 1, Fx.OrderFx + 6);
                foreach (var r in new[] { rim, fl })
                {
                    var rr = r;
                    // the flame's foot is its round head: falling head first, the tongue streams up behind
                    Play(rr, StormFall, u =>
                    {
                        float e = u * u;
                        Place(rr, Mathf.Lerp(fromX, x, e), Mathf.Lerp(fromY, y, e) + 24 * size, -18, .75f * size, .95f * size);
                    }, delay);
                }
            }
            if (ground)
                Anim.After(delay + StormFall, () =>
                {
                    if (kit.Ice) Scraps(x, Ground - 6, kit.Bits, 4, -90, 60, 320);
                    else FlameAt(x, Ground + 4, .7f * size, 0, .4f, Random.Range(-15, 15f));
                });
        }

        // Each strike bursts on the monster: fire leaves a flare of flames at its feet, ice a crown of shards.
        void StormLand(Foe t, BattleEvent e, Blow b, StormKit kit)
        {
            if (kit.Bolt) { BoltDown(t, b, kit); return; }
            float k = b.K == 0 ? 1 : .7f;
            float x = t.X + Random.Range(-.15f, .15f) * FoeWidth(t), y = t.Aim + Random.Range(-10, 20f);
            t.Paper?.Hit(x, y, .45f * k, kit.Ice ? "ice" : "fire");
            Core(x, y, .8f * k, kit.Ice ? 0xeaf8ff : 0xfff0c8);
            Scraps(x, y, kit.Bits, (int)(8 * k), -90, 70, 520 * k);
            if (kit.Ice)
            {
                for (int i = 0; i < 3; i++)
                {
                    var sh = Take("shard", 0xffffff, 1, Design.Depth(Ground) + 4);
                    float a = -90 + (i - 1) * 32 + Random.Range(-8, 8f), sx = x + (i - 1) * 26;
                    Play(sh, .45f, u =>
                    {
                        float up = u < .15f ? u / .15f : 1, fade = u < .6f ? 1 : 1 - (u - .6f) / .4f;
                        Place(sh, sx, Ground - 8 - 26 * up, a, 1.8f * k * up, 1.8f * k);
                        Alpha(sh, fade);
                    }, .02f * i);
                }
            }
            else
                for (int i = 0; i < 3; i++)
                    FlameAt(x + (i - 1) * 30 + Random.Range(-8, 8f), Ground + 4, (1.1f - .2f * Mathf.Abs(i - 1)) * k, .02f * i, .45f, (i - 1) * 14);
            Push(t, 10 * k, true);
            Takes(t, b, kit.Ice ? 0xeaf8ff : 0xfff0c8);
            if (b.Place == 0 && b.K == 0)
            {
                Fx.HitStop(55 * Anim.Speed);
                GameRoot.I.Shake(.22f, 8);
                Sfx.Play(kit.Ice ? "freeze" : "explode");
            }
        }

        // ------------------------------------------------------------------ Death Mark

        const float MarkLead = .09f;
        static readonly long[] Ink = { 0x2c1a40, 0x4a2a66, 0x7a3aa0, 0xc8323c };

        // His strike: the biggest of his cuts (the Special's own blow).
        void MarkHero(Foe t, int n)
        {
            if (BlockLooks.Weight) BodyFor("death_mark", true, n, true, null);
            else Gesture(true);
        }

        // The stage goes dark for a beat and a giant dark scythe sweeps across the monster, leaving a deep X cut; ink and
        // red slivers fly. Later hits are small cuts. The Marked sign (large, with the omen) comes from its Status.
        void MarkLand(Foe t, BattleEvent e, Blow b)
        {
            float x = t.X, y = t.Aim;
            float w = Mathf.Clamp(FoeWidth(t) / 130f, .9f, 1.8f);
            if (b.K > 0)
            {
                Cut(x + Random.Range(-25, 25f), y + Random.Range(-25, 25f), .9f, Random.Range(20, 70f), 0x4a2a66);
                Scraps(x, y, Ink, 3, -60, 80, 300);
                Takes(t, b, 0xe8d8ff);
                return;
            }
            t.Paper?.Hit(x, y, .6f, "dark");
            // the Special's knock carries it back: the marks go where it ends up
            x += FoeWidth(t) * .3f;
            GameRoot.I.Flash(.32f, new Color(.12f, .04f, .2f, .45f));
            // the scythe: a huge crescent swinging down through it, kept in front of him (its back tip short of his chest)
            // (the crescent reaches ~64 px a scale from its middle: its tips stay short of his front)
            float room = x + 10 - (HeroAt + bodyX.Now + 70);
            float scy = Mathf.Clamp(room / 64f, .8f, 2.4f * w);
            var rim = Take("crescent_rim", 0xb070ff, 1, Fx.OrderFx + 5);
            var blade = Take("crescent", 0x2c1a40, 1, Fx.OrderFx + 6);
            var edge = Take("crescent_core", 0xe8d8ff, 1, Fx.OrderFx + 7);
            foreach (var r in new[] { rim, blade, edge })
            {
                var rr = r;
                Play(rr, .34f, u =>
                {
                    float sw = 1 - (1 - Mathf.Min(1, u / .5f)) * (1 - Mathf.Min(1, u / .5f));
                    float deg = Mathf.Lerp(-10, 25, sw), fade = u < .55f ? 1 : 1 - (u - .55f) / .45f;
                    Place(rr, x + 10, y - 10, deg, scy, scy * (.7f + .3f * fade));
                    Alpha(rr, fade);
                });
            }
            // the X it leaves
            Cut(x, y, 1.15f * w, 40, 0x5b2a7a);
            Anim.After(.06f, () => Cut(x + 4, y + 2, 1.15f * w, 140, 0xc8323c));
            Core(x, y, 1.1f, 0xe8d8ff);
            Scraps(x, y, Ink, 14, -40, 120, 640);
            t.Tilt = 9;
            Takes(t, b, 0xe8d8ff);
            if (b.Place == 0)
            {
                Fx.HitStop(80 * Anim.Speed);
                GameRoot.I.Shake(.24f, 9);
                Sfx.Play("void");
            }
        }

        // ------------------------------------------------------------------ Breaker

        const float BreakerWind = .12f, BreakerStrike = .07f;
        static readonly long[] Gold = { 0xffc24a, 0xffe08a, 0xfff6d8, 0x9c8b74 };

        // He charges in behind the big kite shield and slams it into the monster.
        void BreakerHero(Foe t, int n)
        {
            int id = BlockLooks.Weight
                ? Swing(.3f, BreakerWind, BreakerStrike, .24f, .64f, .4f, 3, 110, 6, 10, .1f)
                : Blow2("attack", BreakerWind, BreakerStrike, .1f, 60);
            var L = Take("shield_l", 0xffffff, 1, hero.Order + 3);
            var R = Take("shield_r", 0xffffff, 1, hero.Order + 3);
            float w = BreakerWind, hold = w + BreakerStrike + .26f;
            foreach (var r in new[] { L, R })
            {
                var me = r;
                Play(me, hold + .14f, u =>
                {
                    float t0 = u * (hold + .14f);
                    float push = t0 < w ? -18 * t0 / w : t0 < w + BreakerStrike ? Mathf.Lerp(-18, 46, (t0 - w) / BreakerStrike) : 46;
                    float pop = Mathf.Min(1, t0 / .06f);
                    Place(me, FeetX + 70 + push, chest + 14, -8 + (t0 > w ? -8 : 0), .95f * pop, .95f * pop);
                    Alpha(me, t0 < hold ? 1 : 1 - (t0 - hold) / .14f);
                });
            }
            Sfx.Play("whoosh");
        }

        // The slam: a bolt of paper lightning cracks down onto it, a gold star bursts on its face, a gold ring runs out
        // along the ground, it is thrown back. Later hits are gold sparks on its face.
        void BreakerLand(Foe t, BattleEvent e, Blow b)
        {
            float x = t.X - FoeWidth(t) * .25f, y = t.Aim + 4;
            t.Paper?.Hit(x + 10, y, b.K == 0 ? .6f : .3f, "energy");
            if (b.K > 0)
            {
                Sparks(x + 10, y + Random.Range(-25, 25f), 6, 0, 70, 0xffd27a);
                Push(t, 12, true);
                Takes(t, b, 0xfff0c8);
                return;
            }
            // the bolt from above, two layers: a white rim and gold
            float tx = t.X + 10, top = 170, len = Mathf.Max(60, t.Aim - top);
            var rim = Take("zap_rim", 0xffffff, 1, Fx.OrderFx + 6);
            var bolt = Take("zap", 0xffc24a, 1, Fx.OrderFx + 7);
            foreach (var r in new[] { rim, bolt })
            {
                var me = r;
                Play(me, .26f, u =>
                {
                    float draw = Mathf.Min(1, u / .12f);
                    // the bolt points +x from its pivot: turned straight down
                    Place(me, tx, top, 90 + 4 * Mathf.Sin(u * 60), len / 100f * draw, 2.2f);
                    Alpha(me, u < .55f ? 1 : 1 - (u - .55f) / .45f);
                });
            }
            var star = Take("star4", 0xfff6d8, 1, Fx.OrderFx + 5);
            Play(star, .3f, u =>
            {
                float g = 1 - (1 - u) * (1 - u);
                Place(star, x, y, 20 * u, .6f + 2.6f * g, .6f + 2.6f * g);
                Alpha(star, 1 - u);
            });
            var ring = Take("ring", 0xffc24a, 1, Design.Depth(Ground) + 2);
            Play(ring, .45f, u =>
            {
                float sc = 1 + 4.5f * (1 - (1 - u) * (1 - u));
                Place(ring, t.X, Ground, 0, sc * 1.4f, sc * .28f);
                Alpha(ring, 1 - u);
            });
            Core(x, y, 1.3f, 0xfff0c8);
            Scraps(x, y, Gold, 12, 0, 80, 620);
            Fx.Dust(world, t.X + 20, Ground, 8, Design.Depth(Ground) + 1);
            Push(t, 40, true);
            t.Tilt = -16;
            Takes(t, b, 0xfff0c8);
            if (b.Bonus > 0) Fx.CritFlare(world, x, y, 0xffffff);
            if (b.Place == 0)
            {
                // the Shield it gives him: on his arm once the charge's shield has gone
                armWant = true;
                armFrom = kindClock + .3f;
                Fx.HitStop(80 * Anim.Speed);
                GameRoot.I.Shake(.26f, 10);
                Sfx.Play("quake");
                Sfx.Play("zap");
            }
        }

        // --- Breaker's Shield: a paper kite shield on his forearm while it lasts, cracked by each blow it takes ---

        SpriteRenderer armL, armR;
        readonly List<SpriteRenderer> armCracks = new List<SpriteRenderer>();
        bool armWant;
        float armFrom, armPop, armKick;

        void StepSpecials(float dt)
        {
            StepFan();
            StepLadder(dt);
            if (f == null) return;
            if (armL == null)
            {
                if (!armWant) return;
                if (kindClock >= armFrom && f.Shield > 0 && !f.Over) ArmUp();
                else if (kindClock > armFrom + .6f) armWant = false;
                return;
            }
            if (f.Shield <= 0 || f.Over) { ArmDown(); return; }
            armKick = Mathf.MoveTowards(armKick, 0, dt * 4);
            PlaceArm();
        }

        void ArmUp()
        {
            armWant = false;
            armL = Take("shield_l", 0xffffff, 1, hero.Order + 3);
            armR = Take("shield_r", 0xffffff, 1, hero.Order + 3);
            armPop = 0;
            Anim.Float(0, 1, .2f, v => armPop = v, Ease.BackOut);
            Sfx.Play("equip");
            PlaceArm();
        }

        bool ArmAt(out Vector2 p, out float deg)
        {
            p = new Vector2(FeetX + 70, chest + 10);
            deg = -6;
            if (!PlateAt(2, out var m, out var d, out _)) return doll == null;
            p = m + new Vector2(14, 4);
            deg = -6 + d * .15f;
            return true;
        }

        void PlaceArm()
        {
            // hidden while Guard's big shield stands in front of him (one shield at a time)
            bool seen = ArmAt(out var p, out var deg) && shieldL == null;
            float size = .58f * armPop, kick = armKick;
            foreach (var r in new[] { armL, armR })
            {
                Place(r, p.x - 8 * kick, p.y, deg - 10 * kick, size, size);
                Alpha(r, seen ? 1 : 0);
            }
            for (int i = 0; i < armCracks.Count; i++)
            {
                Place(armCracks[i], p.x - 8 * kick + (i == 0 ? -6 : 9), p.y - 34 * armPop, deg - 10 * kick + (i == 0 ? 8 : -14), size * 1.1f, size * .9f);
                Alpha(armCracks[i], seen ? 1 : 0);
            }
        }

        /// <summary>A blow his Shield took: the shield is knocked into his arm and cracks (up to twice), still held.</summary>
        void ArmHit()
        {
            if (armL == null || shieldL != null) return;
            armKick = 1;
            if (armCracks.Count < 2) armCracks.Add(Take("crack", 0x2e3c4c, 1, hero.Order + 4));
            ArmAt(out var p, out _);
            Core(p.x + 8, p.y - 10, .45f, 0xeaf6ff);
            Scraps(p.x + 8, p.y, new[] { 0x6fa8ccL, 0x9fcde6L, 0xfff4e2L, 0x4f86adL }, 7, 200, 50, 380);
            Sfx.Play("block");
            PlaceArm();
        }

        // The Shield over: its halves and cracks drop off his arm and fall.
        void ArmDown()
        {
            ArmAt(out var p, out var deg);
            var all = new List<SpriteRenderer> { armL, armR };
            all.AddRange(armCracks);
            armL = armR = null;
            armCracks.Clear();
            float size = .58f * armPop;
            for (int i = 0; i < all.Count; i++)
            {
                var r = all[i];
                float dir = i % 2 == 0 ? -1 : 1, spin = (i % 2 == 0 ? -70 : 90);
                Play(r, .5f, u =>
                {
                    float tt = u * .5f;
                    Place(r, p.x + dir * 40 * tt, p.y - 80 * tt + 1100 * tt * tt, deg + spin * u, size * (1 - .3f * u), size * (1 - .3f * u));
                    Alpha(r, u < .4f ? 1 : 1 - (u - .4f) / .6f);
                });
            }
            Sfx.Play("rip");
        }

        // ------------------------------------------------------------------ Strike through the line

        // From the front's cut the sweep carries on: a crescent travels down the line, reaching each one behind as its
        // hit lands (LineTravel apart), smaller past each (the 100 / 60 / 35% of the rules).
        void StrikeCarry(Foe t, Blow b)
        {
            int n = Mathf.Min(lineUp.Count, 3);
            if (n < 2 || lineUp[0] != t) return;
            float f = FlashOf[b.S], x0 = t.X - FoeWidth(t) * .16f + 30, y0 = t.Aim - 6;
            var xs = new float[n];
            var ys = new float[n];
            for (int p = 0; p < n; p++) { xs[p] = p == 0 ? x0 : lineUp[p].X - FoeWidth(lineUp[p]) * .16f + 20; ys[p] = p == 0 ? y0 : lineUp[p].Aim - 6; }
            float[] size = { 1, .6f, .35f };
            float run = (n - 1) * LineTravel, life = run + .12f;
            var rim = Take("crescent_rim", 0xfff6e2, 1, Fx.OrderFx + 1);
            var main = Take("crescent", 0xffb93a, 1, Fx.OrderFx + 2);
            var core = Take("crescent_core", 0xffffff, 1, Fx.OrderFx + 3);
            foreach (var r in new[] { rim, main, core })
            {
                var rr = r;
                Play(rr, life, u =>
                {
                    float tt = u * life, k = Mathf.Clamp(tt / LineTravel, 0, n - 1);
                    int i = Mathf.Min((int)k, n - 2);
                    float v = k - i;
                    float x = Mathf.Lerp(xs[i], xs[i + 1], v), y = Mathf.Lerp(ys[i], ys[i + 1], v);
                    float sc = Mathf.Lerp(size[i], size[i + 1], v) * f * .7f;
                    float fade = tt < run ? 1 : 1 - (tt - run) / .12f;
                    Place(rr, x, y, -18 + 8 * Mathf.Sin(tt * 30), sc * (.6f + .4f * fade), sc * 1.15f);
                    Alpha(rr, fade);
                });
            }
        }

        // ------------------------------------------------------------------ Thunderstorm

        static readonly StormKit ThunderKit = new StormKit
        {
            Cloud = 0x4a5068, Belly = 0x2e3344, Bits = new[] { 0xffe066L, 0xfff6c2L, 0xffffffL, 0x8fa4d4L }, Bolt = true,
        };

        // Each of its bolts: a jagged paper bolt cracks down from the cloud onto it, a forked spark at the end.
        void BoltDown(Foe t, Blow b, StormKit kit)
        {
            float x = t.X + Random.Range(-.18f, .18f) * FoeWidth(t), y = t.Aim + Random.Range(-15, 20f), top = 228;
            float len = Mathf.Max(60, y - top), lean = Random.Range(-10, 10f);
            var rim = Take("zap_rim", 0xffffff, 1, Fx.OrderFx + 6);
            var bolt = Take("zap", 0xffd84a, 1, Fx.OrderFx + 7);
            foreach (var r in new[] { rim, bolt })
            {
                var me = r;
                Play(me, .22f, u =>
                {
                    float draw = Mathf.Min(1, u / .08f);
                    Place(me, x - lean, top, 90 + lean * .5f + 3 * Mathf.Sin(u * 70), len / 100f * draw, 2.4f);
                    Alpha(me, u < .5f ? 1 : 1 - (u - .5f) / .5f);
                });
            }
            Core(x, y, b.K == 0 ? 1 : .6f, 0xfff6c2);
            Scraps(x, y, kit.Bits, b.K == 0 ? 8 : 4, -90, 120, 420);
            Sparks(x, y, 5, -90, 160, 0xffe066, 900);
            t.Paper?.Hit(x, y, b.K == 0 ? .5f : .3f, "energy");
            Push(t, 6, true);
            Takes(t, b, 0xfff6c2);
            if (b.Place == 0) Sfx.Play("zap");
            if (b.Place == 0 && b.K == 0)
            {
                GameRoot.I.Flash(.12f, new Color(1, 1, .85f, .3f));
                Fx.HitStop(55 * Anim.Speed);
                GameRoot.I.Shake(.2f, 8);
            }
        }

        // ------------------------------------------------------------------ Earthshaker

        const float QuakeWind = .14f, QuakeStrike = .07f, QuakeRun = .2f;
        static readonly long[] Turf = { 0x6b4a2e, 0x8a6440, 0x7fae4a, 0x4e3420 };

        // He brings the blade down into the ground and a hump of turf heaves up at his feet and rolls along the ground,
        // reaching each monster as its hit lands, lifting it.
        void QuakeHero(Foe t, int n)
        {
            if (!BlockLooks.Weight || doll == null) Blow2("attack", QuakeWind, QuakeStrike, .1f, 50);
            else Swing(.43f, QuakeWind, QuakeStrike, .34f, .74f, .48f, 3, 40, 10, 18, .14f);
            var foes = new List<Foe>();
            for (int p = 0; p < lineUp.Count && p < countAt.Length; p++) foes.Add(lineUp[p]);
            if (foes.Count == 0 && t != null) foes.Add(t);
            if (foes.Count == 0) return;
            float start = QuakeWind + QuakeStrike, lead = start + QuakeRun, end = lead + (foes.Count - 1) * LineTravel;
            float x0 = FeetX + 90;
            var xs = new float[foes.Count];
            for (int p = 0; p < foes.Count; p++) xs[p] = foes[p].X - FoeWidth(foes[p]) * .1f;
            var mound = Take("mound", 0xffffff, 1, Design.Depth(Ground) + 6);
            float life = end + .25f;
            float lastBit = 0;
            Play(mound, life, u =>
            {
                float tt = u * life;
                if (tt < start) { Alpha(mound, 0); return; }
                float x, h;
                if (tt < lead) { float v = (tt - start) / QuakeRun; x = Mathf.Lerp(x0, xs[0], v); h = .55f + .45f * v; }
                else if (tt < end) { float k = (tt - lead) / LineTravel; int i = Mathf.Min((int)k, foes.Count - 2); x = Mathf.Lerp(xs[i], xs[i + 1], k - i); h = 1; }
                else { x = xs[foes.Count - 1] + 120 * (tt - end) / .25f; h = 1 - (tt - end) / .25f; }
                float wob = 1 + .08f * Mathf.Sin(tt * 40);
                Place(mound, x, Ground + 6, 4 * Mathf.Sin(tt * 30), 1.4f * wob, 1.7f * h);
                Alpha(mound, 1);
                if (tt - lastBit > .04f)
                {
                    lastBit = tt;
                    Scraps(x - 30, Ground - 8, Turf, 2, -120, 40, 260);
                }
            });
            Anim.After(start, () =>
            {
                Core(x0 - 20, Ground - 10, .9f, 0xfff0d8);
                Scraps(x0 - 20, Ground - 10, Turf, 8, -90, 70, 420);
                Fx.Dust(world, x0, Ground, 6, Design.Depth(Ground) + 1);
                GameRoot.I.Shake(.2f, 8);
                Sfx.Play("quake");
            });
        }

        // The hump reaches it: thrown up off its feet a moment (a jolt and a tilt), turf and earth burst round it.
        void QuakeLand(Foe t, BattleEvent e, Blow b)
        {
            float x = t.X, y = t.Aim;
            t.Paper?.Hit(x, y, b.K == 0 ? .55f : .3f, "earth");
            if (b.K > 0)
            {
                Scraps(x, Ground - 20, Turf, 4, -90, 60, 320);
                Takes(t, b, 0xfff0d8);
                return;
            }
            float k = b.Place == 0 ? 1 : .8f;
            Core(x, Ground - 30, .9f * k, 0xfff0d8);
            Scraps(x, Ground - 20, Turf, (int)(12 * k), -90, 80, 600 * k);
            Fx.Dust(world, x, Ground, 6, Design.Depth(Ground) + 1);
            Push(t, 14 * k, true);
            t.Tilt = -14 * k;
            Takes(t, b, 0xfff0d8);
            if (b.Place == 0)
            {
                Fx.HitStop(70 * Anim.Speed);
                GameRoot.I.Shake(.3f, 12);
                Sfx.Play("thud");
            }
        }

        // ------------------------------------------------------------------ Shadowstep

        const float StepSink = .12f, StepRun = .12f, StepRise = .08f, StepHold = .14f, StepBack = .12f;

        // A dark pool opens at his feet and he sinks into it; a shadow runs along the ground to the monster; he rises out
        // of the pool under its front with a cut upward, sinks again and comes back up out of his own.
        void StepHero(Foe t, int n)
        {
            int id = BodyStart();
            assId = id;
            float rise = StepSink + StepRun, total = rise + StepRise + StepHold + StepBack;
            assBack = kindClock + total + .1f;
            // the Evasive copy (Trick's) waits until he is back
            evadeHold = kindClock + total + .05f;
            float hx = HeroAt;
            float tx = t.X - FoeWidth(t) * .45f, dx = tx - hx;
            Pool(hx + 4, StepSink + .1f, 0);
            Pool(tx, StepRun + StepRise + StepHold + .1f, StepSink);
            Pool(hx + 4, StepBack + .2f, rise + StepRise + StepHold);
            bodyHop.Set(StepSink, -40);
            bodySq.Set(StepSink, .08f);
            Sfx.Play("void");
            At(id, StepSink, () =>
            {
                HideHero(true);
                // the shadow running along the ground
                var run = Take("dot", 0x1a1024, .9f, Design.Depth(Ground) + 2);
                Play(run, StepRun, u =>
                {
                    float head = Mathf.Lerp(hx, tx, u), tail = Mathf.Lerp(hx, tx, Mathf.Max(0, u - .4f) / .6f);
                    Place(run, (head + tail) / 2, Ground + 4, 0, Mathf.Max(.4f, (head - tail) / 34f), .35f);
                });
            });
            At(id, rise, () =>
            {
                bodyX.Set(.01f, dx);
                bodyHop.Set(.01f, -50, StepRise, 6);
                bodySq.Set(.01f, -.06f, StepRise, 0);
                bodyLean.Set(.01f, -12, StepRise, 10);
                if (doll != null) { doll.Go("attack", doll.ImpactOf("attack") * .5f, .01f); doll.Span(doll.ImpactOf("attack"), StepRise, 2, true); }
                HideHero(false);
                Scraps(tx, Ground - 10, Ink, 6, -90, 50, 380);
            });
            At(id, rise + StepRise + StepHold, () =>
            {
                bodyHop.Set(.08f, -40);
                At(id, .08f, () => HideHero(true));
            });
            At(id, total, () =>
            {
                bodyX.Set(.01f, 0);
                bodyLean.Set(.01f, 0);
                bodySq.Set(.01f, 0);
                bodyHop.Set(.01f, -40, .12f, 0);
                if (doll != null) doll.Go("attack", doll.Length("attack"), .06f);
                HideHero(false);
            });
        }

        // A flat dark pool on the ground at x, opening after `delay`, gone after `life`.
        void Pool(float x, float life, float delay)
        {
            var pool = Take("dot", 0x1a1024, .92f, Design.Depth(Ground) + 1);
            var rim = Take("dot", 0x6e3aa0, .8f, Design.Depth(Ground));
            foreach (var r in new[] { rim, pool })
            {
                var me = r;
                bool isRim = me == rim;
                Play(me, life, u =>
                {
                    float open = Mathf.Min(1, u / .25f), close = u < .7f ? 1 : 1 - (u - .7f) / .3f;
                    float w = (isRim ? 3.9f : 3.4f) * open * close;
                    Place(me, x, Ground + 4, 0, w, w * .26f);
                }, delay);
            }
        }

        void StepLand(Foe t, BattleEvent e, Blow b)
        {
            float x = t.X - FoeWidth(t) * .25f, y = t.Aim + 10;
            t.Paper?.Hit(x, y, .5f, "dark");
            Cut(x, y, b.K == 0 ? 1.7f : 1.1f, -68, 0x4a2a66);
            Core(x, y, b.K == 0 ? 1 : .5f, 0xe8d8ff);
            Scraps(x, y, Ink, b.K == 0 ? 12 : 5, -70, 60, 560);
            Takes(t, b, 0xe8d8ff);
            if (b.K == 0 && b.Place == 0)
            {
                GameRoot.I.Flash(.2f, new Color(.12f, .04f, .2f, .35f));
                Fx.HitStop(70 * Anim.Speed);
                GameRoot.I.Shake(.22f, 9);
                Sfx.Play("slash");
            }
        }

        // ------------------------------------------------------------------ Sunburst

        static readonly float[] SunLead = { .2f, .22f, .26f };

        // A paper sun gathers at his hand and is thrown, turning, onto the monster.
        void SunHero(Foe t, int n)
        {
            int s = Sz(n);
            if (BlockLooks.Weight) BodyFor("fire", false, n, n == 3, null);
            else Gesture(n == 3);
            var from = Hand;
            var to = new Vector2(t.X - FoeWidth(t) * .2f, t.Aim);
            float size = (.55f + .2f * s) * 1.33f, fly = SunLead[s];
            var sun = Take("sun", 0xffffff, 1, Fx.OrderFx + 6);
            Play(sun, fly, u =>
            {
                float grow = Mathf.Min(1, u / .35f);
                var p = Vector2.Lerp(from, to, u * u) + new Vector2(0, -40 * Mathf.Sin(u * Mathf.PI));
                Place(sun, p.x, p.y, 360 * u, size * (.4f + .6f * grow), size * (.4f + .6f * grow));
            });
            Sfx.Play("charge");
        }

        // It bursts: a flash, its rays thrown out all round, gold scraps.
        void SunLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float x = t.X - FoeWidth(t) * .2f, y = t.Aim;
            t.Paper?.Hit(x, y, .3f + .2f * s, "light");
            Core(x, y, (.6f + .3f * s) * 1.33f * (b.K == 0 ? 1 : .6f), 0xfff6d8);
            int rays = b.K == 0 ? 6 + 2 * s : 4;
            for (int i = 0; i < rays; i++)
            {
                float a = i * 360f / rays + Random.Range(-8, 8f);
                var rim = Take("ray_rim", 0xffffff, 1, Fx.OrderFx + 4);
                var ray = Take("ray", 0xffd25a, 1, Fx.OrderFx + 5);
                foreach (var r in new[] { rim, ray })
                {
                    var me = r;
                    Play(me, .34f, u =>
                    {
                        float o = 1 - (1 - u) * (1 - u), rad = a * Mathf.Deg2Rad, dist = 26 + (93 + 40 * s) * o;
                        Place(me, x + Mathf.Cos(rad) * dist, y + Mathf.Sin(rad) * dist, a, .6f * (1 - .5f * u), (.7f + .2f * s) * 1.33f);
                        Alpha(me, u < .5f ? 1 : 1 - (u - .5f) / .5f);
                    });
                }
            }
            Scraps(x, y, Gold, 6 + 4 * s, -90, 120, 500 + 130 * s);
            Takes(t, b, 0xfff6d8);
            if (b.Place == 0 && b.K == 0) Sfx.Play(s == 2 ? "holy" : "glint");
        }

        // ------------------------------------------------------------------ Rallying Roar

        // He plants a war banner beside him and roars: it springs up and flutters, green pluses rise round him (the heal),
        // the bigger the run the bigger the banner.
        void RallyHero(Foe t, int n)
        {
            int s = Sz(n);
            if (BlockLooks.Weight) BodyFor("shout", false, n, n == 3, null);
            else Gesture(n == 3);
            float bx = HeroAt - 150, size = .8f + .2f * s, life = 1.1f + .3f * s;
            var banner = Take("banner", 0xffffff, 1, hero.Order - 1);
            Play(banner, life, u =>
            {
                float tt = u * life, up = Mathf.Min(1, tt / .16f);
                up = 1 + 2.2f * Mathf.Pow(up - 1, 3) + 1.2f * Mathf.Pow(up - 1, 2);
                float wave = 4 * Mathf.Sin(tt * 14), fade = tt < life - .25f ? 1 : 1 - (tt - life + .25f) / .25f;
                Place(banner, bx, Ground + 4, wave * .4f, size * (1 + .03f * Mathf.Sin(tt * 20)), size * up);
                Alpha(banner, fade);
            });
            Anim.After(.1f, () =>
            {
                Core(bx, Ground - 150 * size, .5f + .15f * s, 0xfff6d8);
                Scraps(bx + 30, Ground - 130 * size, new[] { 0xc8323cL, 0xffc24aL, 0xfff6d8L }, 5 + 3 * s, -90, 80, 300);
                Sfx.Play("charge");
            });
            for (int i = 0; i < 3 + 2 * s; i++)
            {
                var plus = Take("plus", 0x8ee03a, 1, hero.Order + 3);
                float px = HeroAt + Random.Range(-50, 50f), py = chest + Random.Range(-20, 40f), d = .15f + .08f * i;
                Play(plus, .7f, u =>
                {
                    Place(plus, px + 6 * Mathf.Sin(u * 8 + i), py - 90 * u, 0, .5f * Mathf.Min(1, u * 5), .5f * Mathf.Min(1, u * 5));
                    Alpha(plus, u < .6f ? 1 : 1 - (u - .6f) / .4f);
                }, d);
            }
        }

        // ------------------------------------------------------------------ Sand Toss

        static readonly long[] Sand = { 0xd9c08a, 0xc9a66b, 0xb08a52, 0xf2e2b8 };

        // A low flick of the hand: a spray of sand fans out down the line.
        void SandHero(Foe t, int n)
        {
            int s = Sz(n);
            if (BlockLooks.Weight) BodyFor("sand_toss", false, n, n == 3, null);
            else Gesture(n == 3);
            var h = Hand;
            Fx.BlockBurst(world, h.x, h.y + 10, "dot", 19 + 11 * s, new Fx.Emit
            {
                Speed = Fx.Val.Rand(500, 900 + 200 * s), Angle = Fx.Val.Rand(-24, 8), GravityY = 500,
                Scale = Fx.Val.Life(.29f, .1f), Lifespan = Fx.Val.Rand(300, 520 + 100 * s), Tints = Sand, Order = Fx.OrderFx + 2,
            });
            Sfx.Play("swish");
        }

        // It reaches each one: sand puffs round its eyes, a few grains falling.
        void SandLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float k = b.Place == 0 ? 1 : .8f;
            float x = t.X - FoeWidth(t) * .2f, y = t.Top + Mathf.Max(30, t.Fig.TopY * .3f);
            t.Paper?.Hit(x, y, .25f, null);
            for (int i = 0; i < 2 + s; i++)
            {
                var p = Take("puff", Sand[i % 3], 1, Fx.OrderFx + 3 - i);
                float ox = Random.Range(-26, 40f), oy = Random.Range(-18, 18f), sz = (.6f + .15f * s) * 1.33f * k * Random.Range(.85f, 1.15f);
                Play(p, .55f, u =>
                {
                    float o = 1 - (1 - u) * (1 - u);
                    Place(p, x + ox + 26 * o, y + oy - 10 * o, 20 * u, sz * (.6f + .6f * o), sz * (.6f + .5f * o));
                    Alpha(p, u < .35f ? .95f : .95f * (1 - (u - .35f) / .65f));
                }, .03f * i);
            }
            Fx.BlockBurst(world, x, y, "dot", 7 + 4 * s, new Fx.Emit
            {
                Speed = Fx.Val.Rand(50, 210), Angle = Fx.Val.Rand(-30, 60), GravityY = 900,
                Scale = Fx.Val.Life(.21f, .08f), Lifespan = Fx.Val.Rand(400, 700), Tints = Sand, Order = Fx.OrderFx + 2,
            });
            Takes(t, b, 0xfff3dc);
            if (b.Place == 0 && b.K == 0) Sfx.Play("crinkle");
        }

        // ------------------------------------------------------------------ Ambush

        static readonly long[] Venom = { 0x2f7a1f, 0x8ee03a, 0xd4f58a, 0x4a3d5c };

        void AmbushHero(Foe t, int n)
        {
            if (BlockLooks.Weight) BodyFor("ambush", true, n, true, null);
            else Gesture(true);
            SmokePuff(HeroAt + 6, chest + 10, .9f);
        }

        // Out of the smoke on every side: each hit comes from a new side (a smoke puff there, a long green cut from it);
        // the first darkens the stage a beat, the last bursts it with poison (a splash of blots and drops, a puddle).
        void AmbushLand(Foe t, BattleEvent e, Blow b)
        {
            float w = FoeWidth(t), x = t.X + w * .15f, y = t.Aim;
            float[] side = { -.55f, .6f, 0 }, hgt = { .1f, -.25f, -.75f }, ang = { 20, 150, 95 };
            // the first hit comes from all three sides one after another (one hit can be all the rules give); later ones
            // from the next side
            for (int j = b.K == 0 ? 0 : b.K % 3; j < (b.K == 0 ? 3 : b.K % 3 + 1); j++)
            {
                int k = j;
                float top = Mathf.Max(80, t.Fig.TopY);
                Anim.After(b.K == 0 ? .07f * k : 0, () =>
                {
                    // where it is now (the knock carries it back), a little ahead of it
                    float cx = t.X + w * .3f, cy = t.Aim;
                    SmokePuff(cx + side[k] * w, cy + hgt[k] * top * .5f, .7f);
                    Cut(cx, cy, 1.6f, ang[k] + Random.Range(-8, 8f), k == 1 ? 0x8ee03a : 0x4a2a66);
                    if (k > 0) Sfx.Play("swish");
                });
            }
            int ka = b.K % 3;
            t.Paper?.Hit(x, y, .4f, null);
            Scraps(x, y, Venom, 5, ang[ka] - 180, 60, 420);
            Takes(t, b, 0xeaffd0);
            if (b.K == 0 && b.Place == 0)
            {
                GameRoot.I.Flash(.22f, new Color(.08f, .12f, .06f, .3f));
                // one freeze a hit: a lone hit freezes on its poison burst
                if (!b.Last) Fx.HitStop(55 * Anim.Speed);
                GameRoot.I.Shake(.18f, 7);
                Sfx.Play("rip");
            }
            if (b.Last)
                Anim.After(b.K == 0 ? .16f : 0, () => AmbushBurst(t, b, t.X + w * .3f, t.Aim, w));
        }

        void AmbushBurst(Foe t, Blow b, float x, float y, float w)
        {
            {
                Core(x, y, 1.1f, 0xeaffd0);
                Splat(x, y, 1.3f, .55f, Fx.OrderFx + 1);
                Fx.BlockBurst(world, x, y, "dot", 18, new Fx.Emit
                {
                    Speed = Fx.Val.Rand(220, 640), Angle = Fx.Val.Rand(-170, -10), GravityY = 1300,
                    Scale = Fx.Val.Life(.32f, .1f), Lifespan = Fx.Val.Rand(420, 700), Tints = Greens, Order = Fx.OrderFx + 2,
                });
                for (int i = 0; i < 5; i++)
                {
                    float gx = t.X + Random.Range(-w * .7f, w * .5f);
                    Anim.After(.12f + Random.Range(0, .15f), () => Splat(gx, Ground + Random.Range(-4, 8f), Random.Range(.25f, .4f), 1f, Design.Depth(Ground) + 2, .32f));
                }
                Splat(t.X, Ground + 2, Mathf.Max(1.2f, w / 75), 1.5f, Design.Depth(Ground) - 3, .2f);
                if (!t.Down) Push(t, 22, true);
                if (b.Place == 0)
                {
                    Fx.HitStop(70 * Anim.Speed);
                    GameRoot.I.Shake(.24f, 9);
                    Sfx.Play("splat");
                }
            }
        }

        // ------------------------------------------------------------------ the table entries

        static MoveLook Storm2(StormKit kit, string element) => new MoveLook
        {
            Plays = $"storm clouds roll out over the whole line from above him and {element} rains onto each monster, one piece landing with each of its hits, a few more onto the ground between; each strike bursts on it ({(kit.Ice ? "a crown of ice shards" : "flames at its feet")})",
            Owns = true,
            OwnFlight = true,
            LeadOf = n => StormGather + StormFall,
            Gap = StormGap,
            Hero = (fx, t, n) => fx.StormHero(t, n, kit),
            Land = (fx, t, e, b) => fx.StormLand(t, e, b, kit),
        };

        static void Specials()
        {
            Looks["meteor"] = new MoveLook
            {
                Plays = "he calls it down: a burning paper rock falls from the upper left trailing flames, its shadow growing under the monster; it bursts on it (rock and fire scraps, a fan of flames) and a ring of paper flames stands up round its feet (only the front is hit); later hits flare smaller",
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
            Looks["firestorm"] = Storm2(FireStorm, "fire");
            Looks["icestorm"] = Storm2(IceStorm, "ice");
            Looks["breaker"] = new MoveLook
            {
                Plays = "he charges in behind the big kite shield and slams it into the monster: a paper lightning bolt cracks down onto it, a gold star bursts on its face, a gold ring runs along the ground, it is thrown back; later hits are gold sparks; then a paper shield on his forearm while his Shield lasts, cracked by each blow it takes, dropping off when it ends",
                Owns = true,
                LeadOf = n => BreakerWind + BreakerStrike,
                Hero = (fx, t, n) => fx.BreakerHero(t, n),
                Land = (fx, t, e, b) => fx.BreakerLand(t, e, b),
            };
            Looks["ambush"] = new MoveLook
            {
                Plays = "he throws smoke and every hit comes out of a smoke puff on a new side of the monster with a long cut from there; the first darkens the stage a beat, the last bursts it with poison (blots, drops, a puddle)",
                Owns = true,
                LeadOf = n => .1f,
                Gap = .11f,
                Hero = (fx, t, n) => fx.AmbushHero(t, n),
                Land = (fx, t, e, b) => fx.AmbushLand(t, e, b),
            };
            Looks["thunderstorm"] = new MoveLook
            {
                Plays = "storm clouds roll out over the whole line from above him, then a jagged paper bolt cracks down onto a monster with each of its hits (a flash and a freeze on the first), sparks and scraps",
                Owns = true,
                OwnFlight = true,
                LeadOf = n => StormGather + .05f,
                Gap = .11f,
                Hero = (fx, t, n) => fx.StormHero(t, n, ThunderKit),
                Land = (fx, t, e, b) => fx.StormLand(t, e, b, ThunderKit),
            };
            Looks["earthshaker"] = new MoveLook
            {
                Plays = "he drives the blade into the ground and a hump of turf heaves up at his feet and rolls along the ground under the whole line, throwing each monster up as it reaches it (turf, earth, dust); its cast is pushed back",
                Owns = true,
                LeadOf = n => QuakeWind + QuakeStrike + QuakeRun,
                Hero = (fx, t, n) => fx.QuakeHero(t, n),
                Land = (fx, t, e, b) => fx.QuakeLand(t, e, b),
            };
            Looks["shadowstep"] = new MoveLook
            {
                Plays = "a dark pool opens at his feet and he sinks into it; a shadow runs along the ground to the monster and he rises out of a pool under its front with an upward cut, sinks again and comes back up out of his own; then his Evasive copy",
                Owns = true,
                LeadOf = n => StepSink + StepRun + StepRise,
                Hero = (fx, t, n) => fx.StepHero(t, n),
                Land = (fx, t, e, b) => fx.StepLand(t, e, b),
            };
            Looks["sunburst"] = new MoveLook
            {
                Plays = "a paper sun gathers at his hand and is thrown turning onto the monster, where it bursts into a ring of gold rays and scraps, bigger by the run",
                Owns = true,
                OwnFlight = true,
                LeadOf = n => SunLead[Sz(n)],
                Hero = (fx, t, n) => fx.SunHero(t, n),
                Land = (fx, t, e, b) => fx.SunLand(t, e, b),
            };
            Looks["rally"] = new MoveLook
            {
                Plays = "he roars and a war banner springs up beside him and flutters, green pluses rising round him (the heal); bigger by the run",
                Owns = true,
                Hero = (fx, t, n) => fx.RallyHero(t, n),
            };
            Looks["sand_toss"] = new MoveLook
            {
                Plays = "a low flick of the hand throws a spray of sand down the line; sand puffs burst round each monster's eyes, grains falling",
                Owns = true,
                LeadOf = n => .12f,
                Hero = (fx, t, n) => fx.SandHero(t, n),
                Land = (fx, t, e, b) => fx.SandLand(t, e, b),
            };
            Looks["death_mark"] = new MoveLook
            {
                Plays = "the stage goes dark for a beat and a giant dark scythe sweeps across the monster, leaving a deep purple and red X cut, ink and slivers flying; later hits are small cuts; then the Marked sign large over it shrinking to its place, the omen sound",
                Owns = true,
                LeadOf = n => MarkLead,
                Hero = (fx, t, n) => fx.MarkHero(t, n),
                Land = (fx, t, e, b) => fx.MarkLand(t, e, b),
                Status = (fx, t, e) =>
                {
                    if (e.Status != "marked") return;
                    Sfx.Play("omen");
                    fx.BigSign(t, "marked", 0xff4d4d, true);
                },
            };
        }
    }
}
