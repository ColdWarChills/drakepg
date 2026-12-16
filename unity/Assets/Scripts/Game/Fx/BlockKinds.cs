using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// The kinds made deep after Strike, Fire and Knives, the same way (BlockHits.cs): the hero's own blow with a wind-up,
    /// an impact in layers that reads as three sizes for runs of 1, 2 and 3 (freeze, shake and throw by the run), and
    /// something left on the monster while the kind's status is on it (Stuck.Until).
    /// Frost: shards gather at his hands as he crouches, he pushes them out in a fan (1, 3, 5), they burst in crystal
    /// spikes and stick in the monster while it is Chilled; a run of 3 rings its feet with ice spikes.
    /// </summary>
    internal sealed partial class BlockEffects
    {
        /// <summary>Whether a monster of the line has `status` now (one going down, or the front walking in, has none).</summary>
        bool FoeHas(Foe t, string status)
        {
            if (t.Down || t.Fallen || t.Battle == null || (t == foe && f.Walking)) return false;
            foreach (var s in t.Battle.Statuses("enemy"))
                if (s.Def.Id == status) return true;
            return false;
        }

        // How many of a kind's leftovers a monster carries at most: the oldest goes first.
        void Cap(Foe t, string until, int most)
        {
            int n = 0;
            foreach (var k in t.Stuck) if (k.Until == until) n++;
            while (n-- > most)
            {
                var oldest = t.Stuck.Find(k => k.Until == until);
                if (oldest == null) return;
                t.Stuck.Remove(oldest);
                if (oldest.Drops) DropKnife(oldest, Design.FromWorld(oldest.R.transform.position).x);
                else { Give(oldest.R); Give(oldest.Under); }
            }
        }

        static float Heading(Vector2 from, Vector2 to) => Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg;

        // ------------------------------------------------------------------ Frost

        static readonly float[] FrostGather = { .14f, .17f, .21f };
        static readonly int[] ShardsOf = { 1, 3, 5 };
        const float FrostRelease = .06f, ShardFlight = .17f;

        // Where the middle shard is aimed (the others fan round it).
        Vector2 FrostAim(Foe t) => new Vector2(t.X - FoeWidth(t) * .2f, t.Aim);

        void FrostHero(Foe t, int n)
        {
            int s = Sz(n);
            float g = FrostGather[s] * gatherScale;
            // down into the knees gathering, then both hands pushed out at the monster; a bigger run deeper and kicked back further
            int id = BlockLooks.Weight
                ? StaffGesture(g + FrostRelease, s, () => Cast(.32f, g, FrostRelease, .14f + .05f * s, .62f, .3f, 1 + s, 10 + 10 * s, 3 + 3 * s, 6 + 4 * s, .04f + .02f * s))
                : Blow2("cast", g, .05f, .08f, -9 - 3 * s);
            // The gather: the run's shards grow at his hands, fanned at the monster, and frost motes are drawn in.
            int count = ShardsOf[s];
            var forming = new List<SpriteRenderer>();
            for (int k = 0; k < count; k++) forming.Add(Take("shard", 0xffffff, 1, Fx.OrderFx + 2));
            var motes = new List<(SpriteRenderer r, float a, float d)>();
            for (int i = 0; i < 4 + 2 * s; i++)
                motes.Add((Take("dot", i % 2 == 0 ? 0xe8f7ff : 0x9fd6fb, 1, Fx.OrderFx + 1), Random.Range(0, 360f), Random.Range(40, 70f)));
            Anim.Float(0, 1, g + FrostRelease * .6f, u =>
            {
                var at = HandNow();
                float aim = Heading(at, FrostAim(t));
                for (int k = 0; k < count; k++)
                {
                    float spread = count > 1 ? (k - (count - 1) / 2f) / ((count - 1) / 2f) : 0;
                    float a = (aim + spread * 22) * Mathf.Deg2Rad, reach = 14 + 16 * u, sc = .25f + .45f * Mathf.Min(1, u * 1.2f);
                    Place(forming[k], at.x + Mathf.Cos(a) * reach, at.y + Mathf.Sin(a) * reach, aim + spread * 22, sc, sc);
                }
                foreach (var (r, a0, d) in motes)
                {
                    float dd = d * (1 - u), aa = (a0 - 200 * u) * Mathf.Deg2Rad;
                    Place(r, at.x + Mathf.Cos(aa) * dd, at.y + Mathf.Sin(aa) * dd, 0, .14f, .14f);
                }
            }, Ease.QuadIn).OnComplete(() =>
            {
                foreach (var r in forming) Give(r);
                foreach (var m in motes) Give(m.r);
            });
        }

        // The run's shards leave his hands together in a fan; the middle one carries the hit, the others stick round it.
        void FrostFly(Foe t, BattleEvent e, Blow b, Action land)
        {
            int s = b.S, count = ShardsOf[s];
            var from = b.From ?? HandNow();
            if (b.From == null) Sfx.Play("whoosh");
            for (int k = 0; k < count; k++)
            {
                float spread = count > 1 ? (k - (count - 1) / 2f) / ((count - 1) / 2f) : 0;
                bool main = spread == 0;
                // inside the body: the fan's edges higher and lower and nearer the middle, where a round body is narrower
                var off = new Vector2(-FoeWidth(t) * (.17f - .07f * Mathf.Abs(spread)) + Random.Range(-5, 5f),
                    spread * Mathf.Min(80, t.Fig.TopY * .28f) + Random.Range(-5, 5f));
                var start = from + new Vector2(0, spread * 16);
                void Go()
                {
                    var shard = Take("shard", 0xffffff, 1, Fx.OrderFx + 3);
                    var rib = TakeRibbon();
                    rib.Look(0xbfe6ff, 0xffffff, 0xf4fbff, -.3f, .3f, .3f, true, Fx.OrderFx + 2);
                    var trail = new List<Vector2>();
                    float heading = 0, sc = 1 + .12f * s;
                    Fly(start, t, off, FlightOf(b, ShardFlight), 10 - spread * 26, (p, h, u) =>
                    {
                        heading = h;
                        Place(shard, p.x, p.y, h, sc, sc);
                        trail.Add(p);
                        // a short tail: the last ~90 px of its way
                        while (trail.Count > 2 && (trail[trail.Count - 1] - trail[1]).magnitude > 90) trail.RemoveAt(0);
                        if (trail.Count >= 2 && (trail[trail.Count - 1] - trail[0]).magnitude > 90)
                            trail[0] = p + (trail[0] - p).normalized * 90;
                        rib.Set(trail, v => 3.6f * sc * v);
                    }, () =>
                    {
                        Give(shard);
                        GiveRibbon(rib);
                        var at = last;
                        if (!t.Fallen && t.Fig != null)
                        {
                            StickShard(t, at, heading);
                            if (!main)
                            {
                                Core(at.x, at.y, .3f, 0xeaf8ff);
                                Scraps(at.x, at.y, new[] { 0xe4f5ffL, 0x9fd3f5L }, 3, heading, 40, 260);
                            }
                        }
                        if (!main) return;
                        lastHeading = heading;
                        lastAt = at;
                        land();
                    });
                }
                // the middle one first and on time (its blow is counted from now); the fan's edges a hair after
                float wait = Mathf.Abs(spread) * .035f;
                if (wait <= 0) Go(); else Anim.After(wait, Go);
            }
        }

        // A shard stuck where it landed: it stays while the monster is Chilled, falls with it when it goes down.
        void StickShard(Foe t, Vector2 at, float heading)
        {
            float rad = heading * Mathf.Deg2Rad;
            var stuck = new Stuck
            {
                R = Take("shard_stuck", 0xffffff, 1, Fx.OrderFx - 1), Angle = heading + Random.Range(-8, 8f),
                Drops = true, Until = "chill", Grace = .45f, Sx = Random.Range(.85f, 1.05f), Sy = Random.Range(.85f, 1.05f),
            };
            // a little way in along its flight, so it reads as driven into the paper
            Stick(t, stuck, at.x + 4 * Mathf.Cos(rad), at.y + 4 * Mathf.Sin(rad));
            Cap(t, "chill", 9);
        }

        void FrostLand(Foe t, BattleEvent e, Blow b)
        {
            AimDefeat(t, e, lastAt, lastHeading);
            int s = b.S;
            float fl = FlashOf[s];
            var at = lastAt;
            float dir = lastHeading;
            t.Paper?.Hit(at.x + 12, at.y, .3f + .25f * s, "ice");
            Core(at.x, at.y, .5f * fl, 0xeaf8ff);
            // The burst: crystal spikes in three layers (a pale rim, the ice, a white middle), popped and gone quick.
            var layers = new[] { Take("spikes_rim", 0xf4fbff, 1, Fx.OrderFx + 1), Take("spikes", 0x6fb6ec, 1, Fx.OrderFx + 2), Take("spikes", 0xffffff, 1, Fx.OrderFx + 3) };
            float[] size = { 1, .9f, .42f }, turn = { 8, 14, -20 };
            float spin = Random.Range(0, 45f), big = (.62f + .3f * s) * (s == 2 ? 1.15f : 1);
            for (int i = 0; i < 3; i++)
            {
                var r = layers[i];
                float sz = size[i] * big, tn = turn[i];
                Play(r, .22f + .05f * s, u =>
                {
                    float sc = u < .12f ? Mathf.Lerp(.7f, 1.08f, u / .12f) : u < .4f ? 1.08f : 1.08f * (1 - (u - .4f) / .6f);
                    Place(r, at.x + 10 * u, at.y, spin + tn * u, sz * sc, sz * sc);
                });
            }
            // Bits: ice chips and the monster's paper thrown on along the shards' way, a few hard white lines.
            Scraps(at.x + 8, at.y, new[] { 0xe4f5ffL, 0x9fd3f5L, 0xffffffL, t.Def.Look.Color }, 5 + 5 * s, dir - 8, 42, 330 + 140 * s);
            Sparks(at.x, at.y, 3 + 3 * s, dir, 26, 0xbfe6ff, 900 + 220 * s, 130);
            if (Printed && e.Damage > 0)
            {
                Buckle(t, .4f + s * .22f, -.2f);
                if (s > 0) Sheet("Crystal", at.x, at.y, 100 + 50 * s, .26f, angle: dir);
            }
            if (s == 2) FrostRing(t);
            Takes(t, b, 0xe6f6ff);
            if (b.Place == 0) Sfx.Play("freeze");
        }

        // A run of 3: a ring of ice spikes shoots up round the monster's feet, stands a moment and sinks.
        void FrostRing(Foe t)
        {
            float cx = t.X, rx = Mathf.Max(80, FoeWidth(t) * .55f), ry = 18;
            var ring = Take("ring", 0xcfeeff, .95f, Design.Depth(Ground) - 2);
            Play(ring, .6f, u =>
            {
                float g = 1 - (1 - u) * (1 - u), w = rx * 2 / 120 * Mathf.Lerp(.45f, 1.12f, g);
                Place(ring, cx, Ground, 0, w, w * ry / rx);
                Alpha(ring, u < .5f ? .95f : .95f * (1 - (u - .5f) / .5f));
            });
            const int n = 11;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n + .15f, c = Mathf.Cos(a), sn = Mathf.Sin(a);
                float px = cx + c * rx, py = Ground + sn * ry, tall = Random.Range(.7f, 1.2f) * (sn > 0 ? 1.1f : .9f), wide = Random.Range(.8f, 1.1f);
                var r = Take("spike", 0xffffff, 1, Design.Depth(Ground) + (sn > 0 ? 3 : -2));
                float lean = c * 16 + Random.Range(-6, 6f);
                Play(r, 1f, u =>
                {
                    float up = u < .1f ? 1.12f * (1 - (1 - u / .1f) * (1 - u / .1f)) : u < .18f ? Mathf.Lerp(1.12f, 1, (u - .1f) / .08f)
                        : u < .78f ? 1 : 1 - (u - .78f) / .22f;
                    Place(r, px, py, lean, wide, tall * up);
                }, i * .014f);
            }
            Fx.Dust(world, cx, Ground, 5, Design.Depth(Ground) + 1);
        }

        // ------------------------------------------------------------------ Poison

        static readonly float[] PoisonWind = { .1f, .12f, .15f };
        const float PoisonStrike = .045f, GlobFlight = .2f;
        static readonly long[] Greens = { 0x2f7a1f, 0x8ee03a, 0xd4f58a };
        // the blots: a pale yellow-green inside a dark rim, so they read on a green monster too
        const long Blot = 0xd9ef6a, BlotRim = 0x22461a;

        // A flick: the dagger hand cocked back low while a glob swells in it, then snapped forward from where he stands.
        void PoisonHero(Foe t, int n)
        {
            int s = Sz(n);
            float w = PoisonWind[s];
            int id = BlockLooks.Weight
                ? Swing(.32f + .05f * s, w, PoisonStrike, .1f + .04f * s, .6f, .3f, 1 + s, 6 + 5 * s, 3 + 2 * s, 6 + 2 * s, .03f + .01f * s)
                : Blow2("attack", w, PoisonStrike, .08f, 14 + 4 * s);
            var glob = Take("glob", 0xffffff, 1, Fx.OrderFx + 2);
            float size = .55f + .15f * s;
            Anim.Float(0, 1, w + PoisonStrike * .7f, u =>
            {
                var at = HandNow();
                float wob = 1 + .1f * Mathf.Sin(u * 50), sc = size * Mathf.Lerp(.25f, 1, Mathf.Min(1, u * 1.4f));
                Place(glob, at.x + 4, at.y - 4, -70 + 40 * u, sc * wob, sc / wob);
            }, Ease.QuadOut).OnComplete(() => Give(glob));
        }

        // The run's globs (1, 2, 3) lobbed at the monster; the first carries the hit, the others splat beside it.
        void PoisonFly(Foe t, BattleEvent e, Blow b, Action land)
        {
            int s = b.S, count = 1 + s;
            var from = b.From ?? HandNow();
            if (b.From == null) Sfx.Play("swish");
            for (int k = 0; k < count; k++)
            {
                bool main = k == 0;
                float side = k == 0 ? 0 : k == 1 ? -1 : 1;
                // inside the body, a little above its middle
                var off = new Vector2(-FoeWidth(t) * (.08f + .03f * Mathf.Abs(side)) + Random.Range(-5, 5f),
                    side * Mathf.Min(50, t.Fig.TopY * .17f) - 10 + Random.Range(-5, 5f));
                void Go()
                {
                    var glob = Take("glob", 0xffffff, 1, Fx.OrderFx + 3);
                    float heading = 0, sc = .8f + .15f * s, lastDrop = 0;
                    Fly(from, t, off, FlightOf(b, GlobFlight), (b.From != null ? 14 : 34 + 8 * s) + 10 * side, (p, h, u) =>
                    {
                        heading = h;
                        float wob = 1 + .12f * Mathf.Sin(u * 30);
                        Place(glob, p.x, p.y, h, sc * wob, sc / wob);
                        if (u - lastDrop > .22f)
                        {
                            lastDrop = u;
                            Fx.BlockBurst(world, p.x, p.y, "dot", 1, new Fx.Emit
                            {
                                SpeedX = Fx.Val.Rand(-60, 0), SpeedY = Fx.Val.Rand(-20, 20), GravityY = 900,
                                Scale = Fx.Val.Life(.2f, .05f), Lifespan = 380, Tints = Greens, Order = Fx.OrderFx + 1,
                            });
                        }
                    }, () =>
                    {
                        Give(glob);
                        var at = last;
                        if (!t.Fallen && t.Fig != null && !main)
                        {
                            Splat(at.x, at.y, .42f, .3f, Fx.OrderFx + 1);
                            StickBlot(t, at, 0);
                        }
                        if (!main) return;
                        lastHeading = heading;
                        lastAt = at;
                        land();
                    });
                }
                float wait = k * .06f;
                if (wait <= 0) Go(); else Anim.After(wait, Go);
            }
        }

        // A splat that pops open and fades: a pale rim, the dark green, the bright green on top.
        void Splat(float x, float y, float size, float seconds, int order, float squash = 1)
        {
            var layers = new[] { Take("splat_rim", BlotRim, 1, order), Take("splat", Blot, 1, order + 1), Take("splat_hi", 0xf6ffd0, 1, order + 2) };
            // flat on the ground: not turned (a turned, squashed blot reads as a slanted strip)
            float spin = squash < 1 ? (Random.value < .5f ? 0 : 180) : Random.Range(0, 360f);
            for (int i = 0; i < 3; i++)
            {
                var r = layers[i];
                float off = i == 2 ? -3 : 0;
                Play(r, seconds, u =>
                {
                    float sc = u < .1f ? Mathf.Lerp(.45f, 1.12f, u / .1f) : u < .2f ? Mathf.Lerp(1.12f, 1, (u - .1f) / .1f) : 1 + .04f * (u - .2f);
                    Place(r, x + off, y + off, spin, size * sc, size * sc * squash);
                    Alpha(r, u < .65f ? 1 : 1 - (u - .65f) / .35f);
                });
            }
        }

        // A blot left on the monster and a drip running down from it, while it is Poisoned.
        void StickBlot(Foe t, Vector2 at, int s)
        {
            var blot = new Stuck
            {
                R = Take("splat", Blot, 1, Fx.OrderFx - 2), Under = Take("splat_rim", BlotRim, 1, Fx.OrderFx - 3),
                Angle = Random.Range(0, 360f), Until = "poison", Grace = .45f, Sx = .4f + .08f * s, Sy = .4f + .08f * s,
            };
            Stick(t, blot, at.x + Random.Range(-4, 4f), at.y + Random.Range(-4, 4f));
            var drip = new Stuck
            {
                R = Take("drip", Blot, 1, Fx.OrderFx - 2), Under = Take("drip_rim", BlotRim, 1, Fx.OrderFx - 3),
                Until = "poison", Grace = .45f, Drip = .9f + .3f * s, DripTo = 1 + .2f * s, Sx = 1, Sy = .85f + .1f * s, Next = .6f + Random.Range(0, .6f),
            };
            Stick(t, drip, at.x + Random.Range(-5, 5f), at.y + 6);
            Cap(t, "poison", 10);
        }

        // Every so often a drop falls off the end of a drip.
        void Drops(Foe t)
        {
            foreach (var s in t.Stuck)
            {
                if (s.Drip <= 0 || s.Life > 0 || s.R == null || s.Clock < s.Next) continue;
                s.Next = s.Clock + Random.Range(.7f, 1.4f);
                var b = s.R.bounds;
                var p = Design.FromWorld(new Vector3(b.center.x, b.min.y + b.size.y * .08f, 0));
                Fx.BlockBurst(world, p.x, p.y, "dot", 1, new Fx.Emit
                {
                    SpeedX = Fx.Val.Rand(-6, 6), SpeedY = Fx.Val.Rand(20, 60), GravityY = 1100,
                    Scale = Fx.Val.Rand(.16f, .22f), Lifespan = 420, Tints = s.Tints ?? Greens, Order = Fx.OrderFx - 1,
                });
            }
        }

        void PoisonLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float fl = FlashOf[s];
            var at = lastAt;
            t.Paper?.Hit(at.x + 10, at.y, .25f + .25f * s, e.Element);
            Core(at.x, at.y, .36f * fl, 0xeaffd0);
            Splat(at.x, at.y, .55f + .28f * s, .38f + .06f * s, Fx.OrderFx + 1);
            // Bits: drops sprayed up and out, falling.
            Fx.BlockBurst(world, at.x, at.y, "dot", 6 + 5 * s, new Fx.Emit
            {
                Speed = Fx.Val.Rand(180, 420 + 120 * s), Angle = Fx.Val.Rand(-165, -15), GravityY = 1300,
                Scale = Fx.Val.Life(.28f, .1f), Lifespan = Fx.Val.Rand(420, 650), Tints = Greens, Order = Fx.OrderFx + 2,
            });
            Scraps(at.x + 6, at.y, BitsOf(t), 2 + 3 * s, lastHeading, 35, 260 + 100 * s);
            // a run of 2 and 3: drops splashed on the ground round its feet; a run of 3: a puddle under it, bubbling
            if (s > 0)
                for (int i = 0; i < 2 + 2 * s; i++)
                {
                    float gx = t.X + Random.Range(-FoeWidth(t) * .6f, FoeWidth(t) * .3f);
                    Anim.After(.12f + Random.Range(0, .15f), () => Splat(gx, Ground + Random.Range(-4, 8f), Random.Range(.22f, .34f), .9f, Design.Depth(Ground) + 2, .32f));
                }
            if (s == 2)
            {
                float px = t.X, pw = Mathf.Max(1.1f, FoeWidth(t) / 80);
                Splat(px, Ground + 2, pw, 1.4f, Design.Depth(Ground) - 3, .2f);
                Fx.BlockBurst(world, px, Ground - 6, "dot", 7, new Fx.Emit
                {
                    X = Fx.Val.Rand(-FoeWidth(t) * .4f, FoeWidth(t) * .4f), SpeedY = Fx.Val.Rand(-90, -40), GravityY = -60,
                    Scale = Fx.Val.Life(.12f, .28f), AlphaOverLife = (u, _) => u < .8f ? .9f : (1 - u) * 4.5f,
                    Lifespan = Fx.Val.Rand(500, 900), Delay = Fx.Val.Rand(100, 600), Tints = new[] { 0xc6ee7aL, 0xe6ffc0L }, Order = Fx.OrderFx - 1,
                });
            }
            StickBlot(t, at, s);
            if (Printed && e.Damage > 0) Buckle(t, .3f + s * .2f, .2f);
            Takes(t, b, 0xdcffc4);
            if (b.Place == 0) Sfx.Play("splat");
        }

        // ------------------------------------------------------------------ Wind

        static readonly float[] WindWind = { .1f, .12f, .15f };
        const float WindStrike = .06f, WindFlight = .16f;
        static readonly long[] Mints = { 0x8fe8c8, 0xd8fff0, 0x5fbf9a };

        // A sweep: scraps of air swirl in to the staff's head as he draws it back, then he steps into a wide swing that
        // leaves a mint arc behind it.
        void WindHero(Foe t, int n)
        {
            int s = Sz(n);
            float w = WindWind[s] * gatherScale;
            int id = BlockLooks.Weight
                ? StaffGesture(w + WindStrike, s, () => Swing(.34f + .04f * s, w, WindStrike, .1f + .04f * s, .62f, .32f, 2 + s, 22 + 14 * s, 4 + 3 * s, 9 + 3 * s, .04f + .015f * s))
                : Blow2("attack", w, WindStrike, .08f, 20 + 8 * s);
            Arc(id, s, w, WindStrike, 0x8fe8c8, 0xffffff, 0xf2fff8);
            var bits = new List<(SpriteRenderer r, float a, float d)>();
            for (int i = 0; i < 4 + 2 * s; i++)
                bits.Add((Take("scrap" + i % 3, Mints[i % 3], 1, Fx.OrderFx + 1), Random.Range(0, 360f), Random.Range(45, 80f)));
            Anim.Float(0, 1, w, u =>
            {
                var at = Ends(out _, out var tip) ? tip : HandNow();
                foreach (var (r, a0, d) in bits)
                {
                    float dd = d * (1 - u * .85f), aa = (a0 + 300 * u) * Mathf.Deg2Rad;
                    Place(r, at.x + Mathf.Cos(aa) * dd, at.y + Mathf.Sin(aa) * dd * .6f, a0 + 500 * u, .7f, .7f);
                }
            }, Ease.QuadIn).OnComplete(() => { foreach (var b in bits) Give(b.r); });
        }

        // The run's crescents (1, 2, 3) leave the staff, pass through the monster and fly on off the right edge. The
        // first lands the hit as it passes the middle of the body; the others cut as they pass.
        void WindFly(Foe t, BattleEvent e, Blow b, Action land)
        {
            int s = b.S, count = 1 + s;
            var from = Ends(out _, out var tip) ? tip : HandNow();
            bool landed = false;
            void Land(Vector2 at)
            {
                if (landed) return;
                landed = true;
                lastAt = at;
                lastHeading = 0;
                land();
            }
            // one behind: the front's crescents fly on through it (they go to the edge); it is cut as they pass
            if (b.From != null)
            {
                Anim.After(LineTravel, () => Land(new Vector2(t.X - FoeWidth(t) * .1f, t.Aim)));
                return;
            }
            Sfx.Play("whoosh");
            for (int k = 0; k < count; k++)
            {
                bool main = k == 0;
                float dy = k == 0 ? 0 : k == 1 ? -1 : 1;
                void Go()
                {
                    var layers = new[] { Take("crescent_rim", 0xf2fff8, 1, Fx.OrderFx + 3), Take("crescent", Mints[0], 1, Fx.OrderFx + 4), Take("crescent_core", 0xffffff, 1, Fx.OrderFx + 5) };
                    var rib = TakeRibbon();
                    rib.Look(Mints[0], 0xffffff, 0xf2fff8, -.3f, .3f, .3f, true, Fx.OrderFx + 2);
                    var trail = new List<Vector2>();
                    float y0 = from.y, yAim = t.Aim + dy * Mathf.Min(60, t.Fig.TopY * .22f), x0 = from.x;
                    float speed = Mathf.Max(1500, (t.X - x0) / WindFlight), end = ViewRight + 160;
                    float seconds = (end - x0) / speed, sc = (.62f + .14f * s) * (main ? 1 : .8f);
                    bool passed = false;
                    Anim.Float(0, 1, seconds, u =>
                    {
                        float x = Mathf.Lerp(x0, end, u);
                        // eased onto its height by the time it reaches the monster, level after
                        float v = Mathf.Clamp01((x - x0) / Mathf.Max(1, t.X - x0));
                        var p = new Vector2(x, Mathf.Lerp(y0, yAim, 1 - (1 - v) * (1 - v)));
                        float bob = 4 * Mathf.Sin(u * 30 + k);
                        foreach (var r in layers) Place(r, p.x, p.y + bob, v < 1 ? (yAim - y0) * .08f * (1 - v) : 0, sc * .9f, sc * 1.25f);
                        trail.Add(p);
                        while (trail.Count > 2 && (trail[trail.Count - 1] - trail[1]).magnitude > 130) trail.RemoveAt(0);
                        if (trail.Count >= 2 && (trail[trail.Count - 1] - trail[0]).magnitude > 130) trail[0] = p + (trail[0] - p).normalized * 130;
                        rib.Set(trail, w => 5 * sc * w);
                        if (!passed && t.Fig != null && x >= t.X - FoeWidth(t) * .1f)
                        {
                            passed = true;
                            if (main) Land(p);
                            else if (!t.Fallen)
                            {
                                t.Paper?.Hit(p.x, p.y, .3f, "wind");
                                Scraps(p.x + 10, p.y, BitsOf(t), 4, -6, 18, 600);
                                StickStrip(t, p);
                            }
                        }
                    }, Ease.Linear).OnComplete(() =>
                    {
                        foreach (var r in layers) Give(r);
                        GiveRibbon(rib);
                        if (main) Land(last);
                    });
                }
                float wait = k * .045f;
                if (wait <= 0) Go(); else Anim.After(wait, Go);
            }
        }

        // A strip of the monster's paper torn half off where the wind went out, flapping downwind while it is Weakened.
        void StickStrip(Foe t, Vector2 at)
        {
            var strip = new Stuck
            {
                R = Take("strip", 0xefe7d2, 1, Fx.OrderFx - 2), Under = Take("strip_rim", 0x5e4b3c, 1, Fx.OrderFx - 3),
                Angle = Random.Range(-18, 10f), Until = "weaken", Grace = .45f, Flutter = Random.Range(12, 18f), FlutterRate = Random.Range(14, 20f),
                Sx = Random.Range(.95f, 1.25f), Sy = Random.Range(.9f, 1.2f),
            };
            Stick(t, strip, t.X + FoeWidth(t) * Random.Range(.18f, .3f), at.y + Random.Range(-10, 10f));
            Cap(t, "weaken", 6);
        }

        void WindLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float fl = FlashOf[s];
            var at = lastAt;
            t.Paper?.Hit(at.x, at.y, .35f + .3f * s, "wind");
            if (t.Fatal?.Hit == e && t.Fatal.Small)
            {
                AimDefeat(t, e, at, lastHeading);
                Core(at.x, at.y, .14f, 0xeafff6);
                Takes(t, b, 0xeafff6);
                if (b.Place == 0) Sfx.Play("gust");
                return;
            }
            Core(at.x, at.y, .42f * fl, 0xeafff6);
            // the cut it leaves on the way through, for a moment
            var mark = new Stuck { R = Take("slit", 0x2c3a30, 1, Fx.OrderFx - 3), Under = Take("slit_rim", 0xf2fff8, 1, Fx.OrderFx - 4), Angle = Random.Range(-6, 2f),
                Life = .5f, Sx = .7f + .25f * s, Sy = 1.2f + .3f * s };
            Stick(t, mark, at.x + 10, at.y);
            AimDefeat(t, e, at + Vector2.right * 10, mark.Angle);
            // Bits: the monster's paper blown off to the right, hard lines along the gust.
            Scraps(at.x + 20, at.y, BitsOf(t), 6 + 6 * s, -6, 16, 620 + 200 * s);
            Sparks(at.x, at.y, 4 + 3 * s, 0, 5, 0xd8fff0, 1300 + 200 * s, 120);
            if (Printed && e.Damage > 0)
            {
                Buckle(t, .4f + s * .22f, .3f);
                if (s > 0) Sheet("Shear", at.x, at.y, 120 + 50 * s, .24f, angle: -8, dye: 0x9ff5d8);
            }
            StickStrip(t, at);
            if (s == 2) Lift(t);
            Takes(t, b, 0xeafff6);
            // the wind carries it further than a blow does
            Push(t, 18 + 16 * s, true);
            if (b.Place == 0) Sfx.Play("gust");
        }

        // A run of 3: the gust lifts scraps and leaves off the ground round its feet and makes its paper flutter.
        void Lift(Foe t)
        {
            float w = FoeWidth(t);
            for (int i = 0; i < 3; i++)
                Fx.BlockBurst(world, t.X - w * .2f, Ground - 4, "scrap" + i, 5, new Fx.Emit
                {
                    X = Fx.Val.Rand(-w * .6f, w * .5f), SpeedY = Fx.Val.Rand(-460, -240), SpeedX = Fx.Val.Rand(40, 200), AccelX = Fx.Val.Rand(200, 420),
                    GravityY = 380, Rotate = Fx.Val.Life(Random.Range(0, 360), Random.Range(-900, 900)), Scale = Fx.Val.Rand(.8f, 1.3f),
                    AlphaOverLife = (u, _) => u < .75f ? 1 : 1 - (u - .75f) / .25f, Lifespan = Fx.Val.Rand(800, 1200), Delay = Fx.Val.Rand(0, 160),
                    Tints = new[] { Mints[0], Mints[2], 0xb7a26aL, t.Def.Look.Color }, Order = Fx.OrderFx - 1,
                });
            Fx.Dust(world, t.X, Ground, 6, Design.Depth(Ground) + 1);
            var bend = t.Fig.Bend;
            if (bend != null)
            {
                bend.Tremble = 2.4f;
                Anim.After(.8f, () => { if (bend != null) bend.Tremble = 0; });
            }
        }

        // ------------------------------------------------------------------ the hero's own kinds (Guard, Support, Shout)

        // His feet now (the body's travel included) and his head.
        float FeetX => HeroAt + (BlockLooks.Weight ? bodyX.Now : 0);
        float HeadY => Ground - hero.TopY * .86f;

        /// <summary>Each frame (Step): what stays on him follows him and goes when its rule is over.</summary>
        void StepKinds(float dt)
        {
            StepShield(dt);
            StepWreath(dt);
            StepHalo(dt);
            StepKinds2(dt);
        }

        // The freeze and shake of a run that hits nothing (Guard's bash has its own through Takes).
        void Beat(int s)
        {
            if (StopOf[s] > 0) Fx.HitStop(StopOf[s] * Anim.Speed);
            if (ShakeOf[s] > 0) GameRoot.I.Shake(.1f + .03f * s, ShakeOf[s]);
        }

        // ------------------------------------------------------------------ Guard

        static readonly float[] GuardWind = { .08f, .1f, .12f };
        const float GuardStrike = .045f;

        SpriteRenderer shieldL, shieldR;
        float shieldAge, shieldSize, shieldOut;
        int shieldGone;

        // He draws the sword back, shoves in behind it (the bash lands), then braces while the shield folds up in front.
        void GuardHero(Foe t, int n)
        {
            int s = Sz(n);
            float w = GuardWind[s];
            int id = BlockLooks.Weight
                ? Swing(.3f, w, GuardStrike, .12f, .64f, .3f, 1 + s, 8 + 12 * s, 2 + 3 * s, 3 + 4 * s, .035f + .026f * s)
                : Blow2("attack", w, GuardStrike, .08f, 20 + 6 * s);
            // His shield opens with the shove, while the foe is recoiling.
            float up = w + GuardStrike - (s == 2 ? .05f : .03f);
            if (BlockLooks.Weight) At(id, up, () => Brace(.32f + .1f * s, .04f + .015f * s));
            Shield(s, up);
        }

        // The shield: its two halves open from the fold in front of him (the lit one first), a bigger run a bigger shield.
        void Shield(int s, float after)
        {
            if (shieldL != null) { Give(shieldL); Give(shieldR); }
            int order = hero.Order + 3;
            shieldL = Take("shield_l", 0xffffff, 1, order);
            shieldR = Take("shield_r", 0xffffff, 1, order);
            shieldAge = -after;
            shieldSize = .72f + .16f * s;
            shieldOut = s;
            shieldGone = 0;
        }

        // low and out in front, so his face shows over its rim
        Vector2 ShieldAt => new Vector2(FeetX + (ranged ? 78 : 96) + 8 * shieldOut, chest + 42 + 2.5f * Mathf.Sin(shieldAge * 3));

        void StepShield(float dt)
        {
            if (shieldL == null) return;
            shieldAge += dt;
            float a = shieldAge;
            // Unfolded with a small overshoot: the right half, then the left.
            float Open(float u) => u <= 0 ? 0 : u >= 1 ? 1 : 1 + 2.2f * Mathf.Pow(u - 1, 3) + 1.2f * Mathf.Pow(u - 1, 2);
            float r = Open(a / .11f), l = Open((a - .05f) / .11f);
            var p = ShieldAt;
            float lean = -4 + (BlockLooks.Weight ? bodyLean.Now * .5f : 0);
            Place(shieldR, p.x, p.y, lean, shieldSize * r, shieldSize * Mathf.Max(.001f, Mathf.Min(1, .4f + r)));
            Place(shieldL, p.x, p.y, lean, shieldSize * l, shieldSize * Mathf.Max(.001f, Mathf.Min(1, .4f + l)));
            if (a > 0 && a - dt <= 0)
            {
                // the moment it stands: a flick of light on its face, the freeze and shake by the run
                Core(p.x - 10, p.y - 20, .3f + .1f * shieldOut, 0xeaf6ff);
                Beat((int)shieldOut);
                Sfx.Play("equip");
            }
            // gone without a blow (the guard ran out, the fight ended): folded shut
            if (a > .3f && (f.Guard <= 0 || f.Over))
            {
                if (++shieldGone >= 2) FoldShield();
            }
            else shieldGone = 0;
        }

        void FoldShield()
        {
            var L = shieldL;
            var R = shieldR;
            shieldL = shieldR = null;
            var p = ShieldAt;
            float size = shieldSize;
            Play(L, .16f, u => { Place(L, p.x, p.y, -4, size * (1 - u), size * (1 - .4f * u)); });
            Play(R, .2f, u => { Place(R, p.x, p.y, -4, size * (1 - u), size * (1 - .4f * u)); Alpha(R, 1 - u * u); });
        }

        /// <summary>The blow the guard softened: the shield cracks along its fold and its halves fly off.</summary>
        void CrackShield()
        {
            if (shieldL == null || shieldAge < 0) return;
            var L = shieldL;
            var R = shieldR;
            shieldL = shieldR = null;
            var p = ShieldAt;
            float size = shieldSize;
            Core(p.x + 6, p.y - 6, .55f, 0xeaf6ff);
            Scraps(p.x + 6, p.y, new[] { 0x6fa8ccL, 0x9fcde6L, 0xfff4e2L, 0x4f86adL }, 10, 200, 50, 420);
            Fx.Dust(world, p.x, Ground, 3, Design.Depth(Ground) + 1);
            Play(L, .55f, u =>
            {
                float t = u * .55f;
                Place(L, p.x - 70 * t, p.y - 120 * t + 900 * t * t, -4 - 80 * u, size * (1 - .35f * u), size * (1 - .35f * u));
                Alpha(L, u < .35f ? 1 : 1 - (u - .35f) / .65f);
            });
            Play(R, .55f, u =>
            {
                float t = u * .55f;
                Place(R, p.x + 30 * t, p.y - 60 * t + 1000 * t * t, -4 + 110 * u, size * (1 - .35f * u), size * (1 - .35f * u));
                Alpha(R, u < .35f ? 1 : 1 - (u - .35f) / .65f);
            });
            Sfx.Play("rip");
        }

        // The bash of the shove: a blunt paper knock, thrown back by the run.
        void GuardLand(Foe t, BattleEvent e, Blow b)
        {
            if (Laddered) { GuardLadder(t, e, b); return; }
            int s = b.S;
            float x = t.X - FoeWidth(t) * .3f, y = t.Aim + 10;
            t.Paper?.Hit(x + 10, y, .25f + .2f * s, null);
            Core(x, y, .45f * FlashOf[s], 0xeaf6ff);
            Scraps(x + 10, y, BitsOf(t), 4 + 3 * s, 0, 30, 320 + 100 * s);
            if (Printed && e.Damage > 0) Buckle(t, .35f + .2f * s, .2f);
            Takes(t, b, 0xeaf6ff);
            Sfx.Play("thud");
        }

        // ------------------------------------------------------------------ Support

        static readonly int[] LeavesOf = { 7, 12, 18 };
        const float SupportRise = .16f;

        // He gathers and pushes his hands out; leaves and petals lift off the ground round him in a spiral.
        void SupportHero(Foe t, int n)
        {
            int s = Sz(n);
            if (BlockLooks.Weight) BodyFor("support", false, n, false, null);
            else Gesture(n == 3);
            Anim.After(SupportRise, () => Bloom(s, n == 3));
        }

        void Bloom(int s, bool wreath)
        {
            float x0 = FeetX;
            Core(x0 + 10, chest, .3f + .12f * s, 0xeaffd8);
            Beat(s);
            int count = LeavesOf[s];
            for (int i = 0; i < count; i++)
            {
                bool petal = i % (s == 2 ? 2 : 3) == 2;
                var r = Take(petal ? "petal" : "leaf", 0xffffff, 1, hero.Order + 2);
                float a0 = i * Mathf.PI * 2 / count + Random.Range(-.2f, .2f);
                float turn = (1.3f + .3f * s) * Mathf.PI * (i % 2 == 0 ? 1 : .8f);
                float rx = 62 + 10 * s + Random.Range(-8, 8), ry = 16;
                float top = Ground - hero.TopY * (.75f + .12f * s) - Random.Range(0, 40);
                float life = .75f + .2f * s + Random.Range(-.08f, .08f);
                float size = (1.25f + .15f * s) * Random.Range(.85f, 1.15f);
                float spin = Random.Range(8f, 14f);
                float delay = i * (.18f / count);
                Play(r, life, u =>
                {
                    float a = a0 + turn * u;
                    float y = Mathf.Lerp(Ground - 8, top, 1 - (1 - u) * (1 - u));
                    float rad = Mathf.Lerp(1, .7f, u);
                    float x = x0 + 8 + Mathf.Cos(a) * rx * rad;
                    y += Mathf.Sin(a) * ry * rad;
                    // round the front of him or behind him
                    r.sortingOrder = Mathf.Sin(a) > 0 ? hero.Order + 2 : hero.Order - 2;
                    float grow = u < .15f ? u / .15f : 1 - Mathf.Max(0, u - .7f) / .3f * .6f;
                    // a paper flip as it turns
                    float flip = Mathf.Cos(u * spin + i);
                    Place(r, x, y, (a * Mathf.Rad2Deg) % 360 + 90, size * grow * (Mathf.Abs(flip) * .8f + .2f), size * grow);
                    Alpha(r, u < .75f ? 1 : 1 - (u - .75f) / .25f);
                }, delay);
            }
            if (s >= 1)
                Fx.BlockBurst(world, x0 + 10, Ground - 6, "scrap1", 6 + 4 * s, new Fx.Emit
                {
                    Speed = Fx.Val.Rand(60, 160), Angle = Fx.Val.Rand(-150, -30), Scale = Fx.Val.Rand(.25f, .45f),
                    Lifespan = Fx.Val.Rand(500, 800), GravityY = -60, Tints = new[] { 0x8ee03aL, 0xffc94aL, 0xd4f58aL },
                    Rotate = Fx.Val.Rand(-300, 300), Order = hero.Order + 2,
                });
            if (wreath) Wreath();
        }

        // Run 3's shield: a ring of leaves turning round his chest while it holds.
        readonly List<SpriteRenderer> wreath = new List<SpriteRenderer>();
        float wreathAge, wreathPulse;
        int wreathGone;
        const int WreathLeaves = 9;

        void Wreath()
        {
            if (wreath.Count == 0)
                for (int i = 0; i < WreathLeaves; i++)
                    wreath.Add(Take(i % 3 == 1 ? "petal" : "leaf", 0xffffff, 1, hero.Order + 2));
            wreathAge = 0;
            wreathGone = 0;
            wreathPulse = 1;
        }

        void StepWreath(float dt)
        {
            if (wreath.Count == 0) return;
            wreathAge += dt;
            wreathPulse = Mathf.MoveTowards(wreathPulse, 0, dt * 3.5f);
            float x0 = FeetX + 8, y0 = chest + 6;
            float open = Mathf.Min(1, wreathAge / .25f);
            open = 1 + 2.2f * Mathf.Pow(open - 1, 3) + 1.2f * Mathf.Pow(open - 1, 2);
            for (int i = 0; i < wreath.Count; i++)
            {
                var r = wreath[i];
                float a = i * Mathf.PI * 2 / wreath.Count + wreathAge * 2.4f;
                float rad = open * (1 + .35f * wreathPulse);
                float x = x0 + Mathf.Cos(a) * 82 * rad, y = y0 + Mathf.Sin(a) * 26 * rad - 8 * Mathf.Sin(wreathAge * 3 + i);
                r.sortingOrder = Mathf.Sin(a) > 0 ? hero.Order + 2 : hero.Order - 2;
                float flip = Mathf.Cos(wreathAge * 6 + i * 1.7f);
                float size = 1.25f * open;
                Place(r, x, y, a * Mathf.Rad2Deg + 90, size * (Mathf.Abs(flip) * .7f + .3f), size);
            }
            if (wreathAge > .3f && (f.Shield <= 0 || f.Over))
            {
                if (++wreathGone >= 2) Scatter();
            }
            else wreathGone = 0;
        }

        // The shield over: its leaves blow off outward and fall.
        void Scatter()
        {
            float x0 = FeetX + 8, y0 = chest + 6;
            for (int i = 0; i < wreath.Count; i++)
            {
                var r = wreath[i];
                float a = i * Mathf.PI * 2 / wreath.Count + wreathAge * 2.4f;
                float x = x0 + Mathf.Cos(a) * 82, y = y0 + Mathf.Sin(a) * 26;
                float vx = Mathf.Cos(a) * 140 + Random.Range(-30, 30), vy = -80 + Random.Range(-30, 30);
                float spin = Random.Range(-400, 400);
                Play(r, .6f, u =>
                {
                    float t = u * .6f;
                    Place(r, x + vx * t, y + vy * t + 500 * t * t, a * Mathf.Rad2Deg + 90 + spin * t, 1.25f * (1 - .4f * u), 1.25f * (1 - .4f * u));
                    Alpha(r, 1 - u * u);
                });
            }
            wreath.Clear();
        }

        /// <summary>A blow the shield (or the cover) held off: the wreath flares out and flashes.</summary>
        void Blocked()
        {
            if (wreath.Count == 0) return;
            wreathPulse = 1;
            Core(FeetX + 70, chest, .45f, 0xeaffd8);
            Scraps(FeetX + 70, chest, new[] { 0x8ee03aL, 0xd4f58aL, 0xffc94aL }, 6, 200, 60, 300);
        }

        // ------------------------------------------------------------------ Shout

        static readonly int[] RaysOf = { 8, 12, 16 };
        const float ShoutRoar = .12f;

        // The middle of his head now (the paper doll's own head piece, so it follows a lunge or a lean).
        Vector2 HeadAt()
        {
            if (doll != null && hero.Body != null && doll.PiecePoint(hero.Body.transform, "head", new Vector2(172, 96), out var m)) return m;
            return new Vector2(FeetX + 10, Ground - hero.TopY * .86f - (BlockLooks.Weight ? bodyHop.Now : 0) + 14);
        }

        // He gathers down and roars up: paper rays burst from his head, the monster flinches, and a sunburst stays behind his head while he hits harder.
        void ShoutHero(Foe t, int n)
        {
            int s = Sz(n);
            if (BlockLooks.Weight) BodyFor("shout", false, n, false, null);
            else Gesture(n == 3);
            Anim.After(ShoutRoar, () => Roar(t, s));
        }

        void Roar(Foe t, int s)
        {
            var head = HeadAt();
            float hx = head.x + 4, hy = head.y;
            int count = RaysOf[s];
            float len = 1 + .35f * s;
            for (int i = 0; i < count; i++)
            {
                // all round his head but the part over his own body
                float deg = -90 + 360f * i / count + Random.Range(-6f, 6f);
                float d = Mathf.DeltaAngle(deg, 90);
                if (Mathf.Abs(d) < 45) continue;
                bool gold = i % 2 == 0;
                var rim = Take("ray_rim", 0xffffff, 1, hero.Order + 1);
                var ray = Take("ray", gold ? 0xffc23a : 0xff8a3a, 1, hero.Order + 1);
                float far = (gold ? 1 : .8f) * len * Random.Range(.9f, 1.1f);
                float life = .32f + .08f * s;
                foreach (var r in new[] { rim, ray })
                {
                    var me = r;
                    Play(me, life, u =>
                    {
                        float out1 = 1 - (1 - u) * (1 - u) * (1 - u);
                        float dist = 30 + 70 * far * out1;
                        float rad = deg * Mathf.Deg2Rad;
                        float x = hx + Mathf.Cos(rad) * dist * .5f, y = hy + Mathf.Sin(rad) * dist * .5f;
                        float sx = far * (u < .25f ? u / .25f : 1 - (u - .25f) / .75f * .8f);
                        float sy = me == rim ? 1.15f : 1;
                        Place(me, x, y, deg, Mathf.Max(.001f, sx), sy * (1 - .5f * u));
                        Alpha(me, u < .7f ? 1 : 1 - (u - .7f) / .3f);
                    });
                }
            }
            Core(hx, hy, .35f + .15f * s, 0xfff3c8);
            if (t != null && !t.Down)
            {
                t.Tilt = -(3 + 3 * s);
                if (s >= 1) Push(t, 6 + 8 * s, true);
            }
            if (s >= 1) Fx.Dust(world, FeetX, Ground, 2 + 3 * s, Design.Depth(Ground) + 1);
            Beat(s);
            Sfx.Play("charge");
            Halo(s);
        }

        // What stays while the war cry holds: a gold sunburst behind his head, turning.
        SpriteRenderer halo;
        float haloAge, haloSize, haloOff;

        void Halo(int s)
        {
            if (halo == null) { halo = Take("halo", 0xffffff, 1, hero.Order - 1); haloAge = 0; }
            else haloAge = Mathf.Min(haloAge, .1f);
            haloSize = .8f + .15f * s;
            haloOff = 0;
        }

        bool WarCry()
        {
            if (f.Walking) return false;
            foreach (var st in f.Battle.Statuses("player")) if (st.Def.Id == "war_cry") return true;
            return false;
        }

        void StepHalo(float dt)
        {
            if (halo == null) return;
            haloAge += dt;
            float pop = Mathf.Min(1, haloAge / .2f);
            pop = 1 + 2.2f * Mathf.Pow(pop - 1, 3) + 1.2f * Mathf.Pow(pop - 1, 2);
            float beat = 1 + .04f * Mathf.Sin(haloAge * 5);
            var head = HeadAt();
            Place(halo, head.x - 6, head.y - 4, haloAge * 25, haloSize * pop * beat, haloSize * pop * beat);
            halo.sortingOrder = hero.Order - 1;
            if (haloAge > .5f && (!WarCry() || f.Over))
            {
                haloOff += dt;
                if (haloOff > .1f)
                {
                    var r = halo;
                    halo = null;
                    float x = head.x - 6, y = head.y - 4, a = haloAge * 25, size = haloSize;
                    Play(r, .3f, u => { Place(r, x, y, a + 40 * u, size * (1 - .7f * u), size * (1 - .7f * u)); Alpha(r, 1 - u); });
                }
            }
            else haloOff = 0;
        }

        // ------------------------------------------------------------------ Spark

        static readonly float[] SparkGather = { .1f, .11f, .13f };
        const float ZapFlight = .05f, ZapGap = .085f;
        Vector2? zapFrom;

        // A flick of the staff; crackles round its head while it gathers, then each hit is a bolt jumping on from the last.
        void SparkHero(Foe t, int n)
        {
            int s = Sz(n);
            float g = SparkGather[s];
            int id = BlockLooks.Weight
                ? Throw(g, .1f + .05f * s, .58f + .03f * s, .26f + .05f * s, 1 + s, 8 + 10 * s, 3 + 3 * s, 4 + 3 * s, .02f + .015f * s)
                : Blow2("attack", g, .05f, .08f, 14 + 6 * s);
            for (int i = 0; i < 2 + s; i++)
                Anim.After(g * i / (2 + s), () =>
                {
                    if (id != gesture) return;
                    var tip = Ends(out _, out var tp) ? tp : HandNow();
                    Zap(tip, tip + Random.insideUnitCircle.normalized * Random.Range(26, 40), .6f, .07f, Fx.OrderFx + 3);
                });
            zapFrom = null;
        }

        /// <summary>A jagged paper bolt from `from` to `to`, gone in `life` seconds (it flickers over once).</summary>
        void Zap(Vector2 from, Vector2 to, float thick, float life, int order)
        {
            // a long way is several short bolts end to end, bent at each joint (one stretched bolt reads as a thin wave)
            float far = (to - from).magnitude;
            if (far > 150)
            {
                int parts = Mathf.CeilToInt(far / 120);
                var n = new Vector2(-(to - from).y, (to - from).x) / far;
                var a = from;
                for (int i = 1; i <= parts; i++)
                {
                    var b = i == parts ? to : Vector2.Lerp(from, to, i / (float)parts) + n * Random.Range(-26f, 26f);
                    ZapPiece(a, b, thick, life, order);
                    a = b;
                }
                return;
            }
            ZapPiece(from, to, thick, life, order);
        }

        void ZapPiece(Vector2 from, Vector2 to, float thick, float life, int order)
        {
            var dv = to - from;
            float len = dv.magnitude / 100, deg = Mathf.Atan2(dv.y, dv.x) * Mathf.Rad2Deg;
            float side = Random.value < .5f ? 1 : -1;
            var rim = Take("zap_rim", 0xfaf4ff, 1, order);
            var body = Take("zap", 0xa57cff, 1, order + 1);
            foreach (var r in new[] { rim, body })
            {
                var me = r;
                Play(me, life, u =>
                {
                    float flip = u < .5f ? side : -side;
                    Place(me, from.x, from.y, deg, len, thick * flip * (u < .5f ? 1 : .8f));
                    Alpha(me, u < .6f ? 1 : 1 - (u - .6f) / .4f);
                });
            }
        }

        void SparkFly(Foe t, BattleEvent e, Blow b, Action land)
        {
            // the first leaves the staff's head, or his hand while the head is still swung back behind him
            var hand = HandNow();
            // one behind: the bolt jumps on from the monster in front of it
            var from = b.From ?? (b.K == 0 || zapFrom == null ? (Ends(out _, out var tp) && tp.x > hand.x ? tp : hand) : zapFrom.Value);
            float w = FoeWidth(t), h = Mathf.Min(80, t.Fig.TopY * .32f);
            // the hits jump about the near half of its body, never twice in one spot
            var to = new Vector2(t.X - w * Random.Range(.06f, .24f), t.Aim + (b.K % 2 == 0 ? -1 : 1) * Random.Range(.2f, 1f) * h);
            Zap(from, to, b.K == 0 || b.From != null ? .9f : .75f, .12f, Fx.OrderFx + 3);
            if (b.Place == 0) zapFrom = to;
            if (b.Place == 0) Sfx.Play("zap");
            Anim.After(FlightOf(b, ZapFlight), () =>
            {
                lastAt = to;
                land();
            });
        }

        void SparkLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            var at = lastAt;
            t.Paper?.Hit(at.x, at.y, b.Last ? .2f + .2f * s : .12f, "energy");
            Core(at.x, at.y, b.Last ? .36f * FlashOf[s] : .24f, 0xf3e8ff);
            // forks off the spot where it bit
            for (int i = 0; i < (b.Last ? 3 + s : 2); i++)
                Zap(at, at + Random.insideUnitCircle.normalized * Random.Range(30, 50 + 15 * s), .5f, .08f, Fx.OrderFx + 3);
            Sparks(at.x, at.y, b.Last ? 4 + 3 * s : 2, 200, 90, 0xe6d6ff, 700);
            Scraps(at.x, at.y, BitsOf(t), b.Last ? 3 + 3 * s : 1, -10, 60, 260 + 80 * s);
            Takes(t, b, 0xf3e8ff, b.Last);
        }

        // ------------------------------------------------------------------ Sunder

        static readonly float[] ChopWind = { .1f, .12f, .15f };
        const float ChopStrike = .055f;

        // Up high and down hard: a heavy chop with a red arc behind it.
        void SunderHero(int n)
        {
            int s = Sz(n);
            float w = ChopWind[s];
            int id = BlockLooks.Weight
                ? Swing(.34f + .05f * s, w, ChopStrike, .12f + .05f * s, .66f + .03f * s, .34f + .04f * s, 2 + s, 14 + 10 * s, 10 + 6 * s, 10 + 4 * s, .05f + .025f * s)
                : Blow2("attack", w, ChopStrike, .08f, 30 + 10 * s);
            Arc(id, s, w, ChopStrike, 0xff7a5c, 0xffffff, 0xfff0e8);
        }

        void SunderLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float w = FoeWidth(t), x = t.X - w * .12f, top = t.Aim - Mathf.Min(70, t.Fig.TopY * .28f);
            t.Paper?.Hit(x, t.Aim, .35f + .25f * s, e.Element);
            Core(x, t.Aim - 10, .5f * FlashOf[s], 0xffe3d0);
            // the chop's crescent, straight down
            const float cut = 78;
            var rim = Take("crescent_rim", 0xfff6e2, 1, Fx.OrderFx + 1);
            var main = Take("crescent", 0xff7a5c, 1, Fx.OrderFx + 2);
            var core = Take("crescent_core", 0xffffff, 1, Fx.OrderFx + 3);
            float f = FlashOf[s];
            foreach (var r in new[] { rim, main, core })
            {
                var rr = r;
                Play(rr, .16f, u =>
                {
                    float thin = u < .35f ? 1 : 1 - (u - .35f) / .65f, slide = 30 * u, sc = f * .62f * (1 + .1f * u);
                    Place(rr, x + 6, t.Aim - 24 + slide, cut - 50 + 22 * Mathf.Min(1, u * 3), sc * thin, sc);
                });
            }
            Scraps(x, t.Aim, BitsOf(t), 6 + 5 * s, 80, 40, 360 + 140 * s);
            Sparks(x, t.Aim, 3 + 3 * s, 70, 30, 0xffc46a, 900);
            if (s >= 1) Fx.Dust(world, t.X, Ground, 3 + 3 * s, Design.Depth(Ground) + 1);
            // the crack: torn down its body from where the blade bit; it stays while it is Exposed
            Cap(t, "expose", 3);
            float sx = .8f + .15f * s, sy = .7f + .25f * s;
            var crack = new Stuck { R = Take("crack", 0x2a1410, 1, Fx.OrderFx - 3), Under = Take("crack_rim", 0xfff0dc, 1, Fx.OrderFx - 4),
                Angle = Random.Range(-8, 8f), Until = "expose", Grace = .5f, Sx = sx, Sy = .1f };
            Stick(t, crack, x + 8, top);
            Anim.Float(.1f, sy, .1f, v => crack.Sy = v, Ease.CubicOut);
            Takes(t, b, 0xffe3d0);
            if (b.Place == 0) Sfx.Play(s == 2 ? "paper_crush" : "slash");
        }

        // Exposed: the crack flares, orange bits jump out of it.
        void ExposeFlare(Foe t)
        {
            float x = t.X - FoeWidth(t) * .1f;
            Core(x, t.Aim, .4f, 0xffb070);
            Scraps(x, t.Aim, new[] { 0xff9a4dL, 0xffd2a0L, 0x2a1410L }, 6, -90, 70, 300);
        }

        // ------------------------------------------------------------------ Bash

        static readonly float[] ShoveWind = { .08f, .1f, .12f };
        const float ShoveStrike = .05f;

        // He shoves in behind a paper shield held out in front of him.
        void BashHero(int n)
        {
            int s = Sz(n);
            float w = ShoveWind[s];
            int id = BlockLooks.Weight
                ? Swing(.28f + .04f * s, w, ShoveStrike, .1f + .05f * s, .64f, .3f + .04f * s, 1 + s, 24 + 14 * s, 2, 4 + 2 * s, .05f + .02f * s)
                : Blow2("attack", w, ShoveStrike, .08f, 30 + 10 * s);
            var L = Take("shield_l", 0xffffff, 1, hero.Order + 3);
            var R = Take("shield_r", 0xffffff, 1, hero.Order + 3);
            float hold = w + ShoveStrike + .14f + .05f * s, size = .5f + .08f * s;
            foreach (var r in new[] { L, R })
            {
                var me = r;
                Play(me, hold + .12f, u =>
                {
                    float t0 = u * (hold + .12f);
                    // drawn back with the wind-up, thrust out on the strike, faded once he is back
                    float push = t0 < w ? -14 * t0 / w : t0 < w + ShoveStrike ? Mathf.Lerp(-14, 34, (t0 - w) / ShoveStrike) : 34;
                    float pop = Mathf.Min(1, t0 / .06f);
                    Place(me, FeetX + 66 + push, chest + 18, -6 + (t0 > w ? -6 : 0), size * pop, size * pop);
                    Alpha(me, t0 < hold ? 1 : 1 - (t0 - hold) / .12f);
                });
            }
        }

        void BashLand(Foe t, BattleEvent e, Blow b)
        {
            if (Laddered) { BashLadder(t, e, b); return; }
            int s = b.S;
            float x = t.X - FoeWidth(t) * .2f, y = t.Aim + 6;
            t.Paper?.Hit(x + 10, y, .3f + .2f * s, null);
            Core(x, y, .5f * FlashOf[s], 0xf0eaff);
            // the flat round knock: a paper ring spreads on its face
            var rim = Take("bump_rim", 0xfff4e2, 1, Fx.OrderFx + 1);
            var ring = Take("bump", 0x9d8fd8, 1, Fx.OrderFx + 2);
            float big = 1 + .35f * s;
            foreach (var r in new[] { rim, ring })
            {
                var me = r;
                Play(me, .24f + .05f * s, u =>
                {
                    float g = (1 - (1 - u) * (1 - u)) * big;
                    // on its face, going back with it
                    Place(me, t.X - FoeWidth(t) * .2f + 8, y, 0, .3f + .55f * g * .8f, .3f + .55f * g);
                    Alpha(me, u < .45f ? 1 : 1 - (u - .45f) / .55f);
                });
            }
            Fx.Dust(world, t.X + 20, Ground, 2 + 3 * s, Design.Depth(Ground) + 1);
            Scraps(x + 10, y, BitsOf(t), 3 + 3 * s, 0, 50, 300 + 80 * s);
            Takes(t, b, 0xf0eaff);
            // rocked back on its heels, the further the bigger the run
            Push(t, 14 + 18 * s, true);
            t.Tilt = -(10 + 8 * s);
            if (b.Place == 0) Sfx.Play(s == 2 ? "quake" : "thud");
        }

        // Its cast pushed back: lavender chevrons blown back off its head, away from him.
        void Rewind(Foe t, int count)
        {
            if (t == null || t.Down) return;
            float x = t.X, y = t.Top + 20;
            for (int i = 0; i < count; i++)
            {
                var rim = Take("ray_rim", 0xffffff, 1, Fx.OrderFx + 2);
                var ray = Take("ray", 0x9d8fd8, 1, Fx.OrderFx + 3);
                float dy = (i - (count - 1) / 2f) * 22, delay = i * .04f;
                foreach (var r in new[] { rim, ray })
                {
                    var me = r;
                    Play(me, .38f, u =>
                    {
                        float out1 = 1 - (1 - u) * (1 - u);
                        Place(me, x - 10 + 120 * out1, y + dy - 30 * out1, -12, .55f * (1 - .4f * u), .9f);
                        Alpha(me, u < .6f ? 1 : 1 - (u - .6f) / .4f);
                    }, delay);
                }
            }
        }

        // ------------------------------------------------------------------ Cut

        const float CutFirst = .05f, CutSecond = .19f;

        // What the cut pays on, its colour: Poisoned (the blots' lime), Exposed (orange), or nothing.
        long CutPays(Foe t) => FoeHas(t, "poison") ? Blot : FoeHas(t, "expose") ? 0xff9a4d : 0;

        // Two fast strokes that cross: the first rises (no hit), the second falls (the hit).
        void CutHero(Foe t, int n)
        {
            int s = Sz(n);
            if (BlockLooks.Weight) BodyFor("cut", false, n, false, null);
            else Blow2("attack", .04f, .04f, .08f, 22 + 8 * s);
            var foe0 = t;
            Anim.After(CutFirst, () =>
            {
                if (foe0 == null || foe0.Down) return;
                long pay = CutPays(foe0);
                Stroke(foe0.X - FoeWidth(foe0) * .16f, foe0.Aim + 4, -36, (pay != 0 ? 1.3f : 1) * .8f, pay != 0 ? pay : 0xfff0c8);
                Sfx.Play("swish");
            });
        }

        void Stroke(float x, float y, float cut, float size, long color)
        {
            var rim = Take("crescent_rim", 0xfff6e2, 1, Fx.OrderFx + 1);
            var main = Take("crescent", color, 1, Fx.OrderFx + 2);
            var core = Take("crescent_core", 0xffffff, 1, Fx.OrderFx + 3);
            foreach (var r in new[] { rim, main, core })
            {
                var rr = r;
                Play(rr, .13f, u =>
                {
                    float thin = u < .35f ? 1 : 1 - (u - .35f) / .65f, slide = 26 * u, sc = .62f * size * (1 + .1f * u);
                    Place(rr, x + 18 + slide * Mathf.Cos(cut * Mathf.Deg2Rad), y + slide * Mathf.Sin(cut * Mathf.Deg2Rad), cut - 50 + 22 * Mathf.Min(1, u * 3), sc * thin, sc);
                });
            }
        }

        void CutLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            // the rules say what it fed on (Payoff on the hit): its colour, or none
            long pay = e.Payoff == "poison" ? Blot : e.Payoff != null ? 0xff9a4d : 0;
            float f = FlashOf[s] * (pay != 0 ? 1.4f : 1);
            float x = t.X - FoeWidth(t) * .16f, y = t.Aim - 4;
            AimDefeat(t, e, new Vector2(x + 26, y + 2), 34);
            t.Paper?.Hit(x + 20, y, (.3f + .2f * s) * (pay != 0 ? 1.4f : 1), e.Element);
            Core(x + 10, y, .5f * f, pay != 0 ? 0xfff0d0 : 0xfff3c8);
            Stroke(x, y, 34, f, pay != 0 ? pay : 0xffb93a);
            Scraps(x + 20, y, BitsOf(t), 5 + 4 * s, 34, 36, 380 + 140 * s);
            if (pay != 0)
            {
                // it paid: the status's own colour bursts out of the cross, and the X stays a moment
                Scraps(x + 20, y, new[] { pay, 0xffffffL, pay }, 8 + 3 * s, -30, 120, 420);
                Sparks(x + 20, y, 6 + 2 * s, -30, 120, pay, 1000);
                for (int k = 0; k < 2; k++)
                {
                    var mark = new Stuck { R = Take("slit", 0x3a1c16, 1, Fx.OrderFx - 3), Under = Take("slit_rim", pay, 1, Fx.OrderFx - 4),
                        Angle = k == 0 ? 34 : -34, Life = .7f, Sx = .6f + .2f * s, Sy = 1.6f + .3f * s };
                    Stick(t, mark, x + 26, y + 2);
                }
                if (b.Place == 0) Sfx.Play("crit");
            }
            else if (b.Place == 0) Sfx.Play("slash");
            var bb = b;
            if (pay != 0) bb.N = Mathf.Min(3, b.N + 1);
            Takes(t, bb, pay != 0 ? 0xfff0d0 : 0xfff4dc);
        }

        // ------------------------------------------------------------------ the table entries

        static void Kinds()
        {
            Kinds2();
            Looks["frost"] = new MoveLook
            {
                Plays = "shards gather at his hands as he crouches, pushed out in a fan (1, 3, 5) that bursts in crystal spikes; they stay stuck while it is Chilled; a run of 3 rings its feet with ice spikes",
                Owns = true, OwnFlight = true,
                LeadOf = n => FrostGather[Sz(n)] + FrostRelease + ShardFlight,
                Flight = ShardFlight,
                Hero = (fx, t, n) => fx.FrostHero(t, n),
                Fly = (fx, t, e, b, land) => fx.FrostFly(t, e, b, land),
                Land = (fx, t, e, b) => fx.FrostLand(t, e, b),
            };
            Looks["poison"] = new MoveLook
            {
                Plays = "a glob swells in his cocked hand, flicked in a lob (1, 2, 3 globs) that splats green and sprays drops; blots stay on it and drip while it is Poisoned; a run of 3 leaves a bubbling puddle",
                Owns = true, OwnFlight = true,
                LeadOf = n => PoisonWind[Sz(n)] + PoisonStrike + GlobFlight,
                Flight = GlobFlight,
                Hero = (fx, t, n) => fx.PoisonHero(t, n),
                Fly = (fx, t, e, b, land) => fx.PoisonFly(t, e, b, land),
                Land = (fx, t, e, b) => fx.PoisonLand(t, e, b),
            };
            Looks["wind"] = new MoveLook
            {
                Plays = "scraps swirl in to the staff's head, a wide stepping sweep with a mint arc; crescents (1, 2, 3) pass through the monster and fly off the right edge; torn strips flap on it while it is Weakened; a run of 3 lifts scraps off the ground and makes it flutter",
                Owns = true, OwnFlight = true,
                LeadOf = n => WindWind[Sz(n)] + WindStrike + WindFlight,
                Flight = WindFlight,
                Hero = (fx, t, n) => fx.WindHero(t, n),
                Fly = (fx, t, e, b, land) => fx.WindFly(t, e, b, land),
                Land = (fx, t, e, b) => fx.WindLand(t, e, b),
            };
            Looks["guard"] = new MoveLook
            {
                Plays = "he draws back and shoves in (a blunt knock): one kite shield stands up at it, two shields for two (a short freeze on the second), a tall shield out of the ground for three (a freeze, the camera in, a blue wash); then he braces as a paper shield unfolds in front of him in two halves; it stays while the guard holds, cracks and flies apart on the blow it softens, folds shut if none comes",
                Owns = true,
                LeadOf = n => GuardWind[Sz(n)] + GuardStrike,
                Hero = (fx, t, n) => fx.GuardHero(t, n),
                Land = (fx, t, e, b) => fx.GuardLand(t, e, b),
            };
            Looks["support"] = new MoveLook
            {
                Plays = "he gathers and pushes his hands out; leaves and petals lift off the ground round him in a spiral (more for a bigger run); run 3's shield is a ring of leaves turning round his chest that flares on a blow it holds off and blows away when it ends",
                Owns = true,
                Hero = (fx, t, n) => fx.SupportHero(t, n),
            };
            Looks["shout"] = new MoveLook
            {
                Plays = "he gathers and roars up: gold and orange paper rays burst from his head (more and longer for a bigger run), the monster flinches; a gold sunburst turns behind his head while the war cry lasts",
                Owns = true,
                Hero = (fx, t, n) => fx.ShoutHero(t, n),
            };
            Looks["spark"] = new MoveLook
            {
                Plays = "a flick of the staff with crackles round its head; one jagged paper bolt per hit, each jumping on from where the last bit, forks off every spot",
                Owns = true, OwnFlight = true,
                LeadOf = n => SparkGather[Sz(n)] + ZapFlight,
                Gap = ZapGap,
                Flight = ZapFlight,
                Hero = (fx, t, n) => fx.SparkHero(t, n),
                Fly = (fx, t, e, b, land) => fx.SparkFly(t, e, b, land),
                Land = (fx, t, e, b) => fx.SparkLand(t, e, b),
            };
            Looks["sunder"] = new MoveLook
            {
                Plays = "up high and down hard with a red arc; a straight-down crescent and a crack torn down its body that stays while it is Exposed (it flares when Expose takes)",
                Owns = true,
                LeadOf = n => ChopWind[Sz(n)] + ChopStrike,
                Hero = (fx, t, n) => fx.SunderHero(n),
                Land = (fx, t, e, b) => fx.SunderLand(t, e, b),
                Status = (fx, t, e) => { if (e.Status == "expose") fx.ExposeFlare(t); },
            };
            Looks["bash"] = new MoveLook
            {
                Plays = "he shoves in behind a paper shield; a flat violet ring races on from its face (two rings and chevrons for two, a short freeze on the second; for three a ring a third of the stage wide on the ground, a freeze, the camera in, a violet wash, it is flung and sits dazed under stars); a cast pushed back blows lavender chevrons off its head",
                Owns = true,
                LeadOf = n => ShoveWind[Sz(n)] + ShoveStrike,
                Hero = (fx, t, n) => fx.BashHero(n),
                Land = (fx, t, e, b) => fx.BashLand(t, e, b),
            };
            Looks["cut"] = new MoveLook
            {
                Plays = "two fast strokes that cross (the first rises, the second falls and hits); on a Poisoned or Exposed foe both are bigger and in the status's colour, it bursts out of the cross and the X stays a moment",
                Owns = true,
                LeadOf = n => CutSecond,
                Hero = (fx, t, n) => fx.CutHero(t, n),
                Land = (fx, t, e, b) => fx.CutLand(t, e, b),
            };
        }
    }
}
