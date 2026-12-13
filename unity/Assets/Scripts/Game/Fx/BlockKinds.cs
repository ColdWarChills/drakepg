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
        /// <summary>Whether the monster in front has `status` now (a monster going down or walking in has none).</summary>
        bool FoeHas(Foe t, string status)
        {
            if (t != foe || t.Down || t.Fallen || f.Walking) return false;
            foreach (var s in f.Battle.Statuses("enemy"))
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
            float g = FrostGather[s];
            // down into the knees gathering, then both hands pushed out at the monster; a bigger run deeper and kicked back further
            int id = BlockLooks.Weight
                ? Cast(.32f, g, FrostRelease, .14f + .05f * s, .62f, .3f, 1 + s, 10 + 10 * s, 3 + 3 * s, 6 + 4 * s, .04f + .02f * s)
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
            var from = HandNow();
            Sfx.Play("whoosh");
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
                    Fly(start, t, off, ShardFlight, 10 - spread * 26, (p, h, u) =>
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
            Sfx.Play("freeze");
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

        // ------------------------------------------------------------------ the table entries

        static void Kinds()
        {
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
        }
    }
}
