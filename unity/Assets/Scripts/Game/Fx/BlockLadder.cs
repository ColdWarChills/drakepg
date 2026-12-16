using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// The run ladder: a run of one, two or three of a block looks different in kind, not only in size. One is a tap (one
    /// small shape, no freeze, no shake). Two is a double (the block's shape twice, the second answering the first, a short
    /// freeze, the monster shoved, a small shake). Three is a finisher (the block's own shape about a third of the screen
    /// wide, a long freeze, the camera punched in, a wash of the block's colour over the stage, the monster thrown back or
    /// squashed, and something left behind on it or on the ground for seconds).
    /// Each block keeps its own direction at every size: Strike cuts on the diagonal (down and forward), Guard stands up
    /// planted (upright slabs, a wall), Bash goes flat and forward (rings racing along the ground, skids).
    /// The rules give one hit per run: the second and third beats are the stage's alone and never delay the hit.
    /// </summary>
    internal sealed partial class BlockEffects
    {
        /// <summary>0: the old looks (one effect scaled by the run). 1: the run counted in the block's own shapes. (A second
        /// direction, the size carried by a darkened stage and a razor line across it, was tried on Strike and dropped: the
        /// dark stage hid the monster and read the same for every block.)</summary>
        public static int LadderLook = 1;

        bool Laddered => LadderLook > 0 && !BlockLooks.Old;

        // by the run: the shove (px), the freeze (ms)
        static readonly float[] LadKnock = { 10, 46, 112 }, LadStop = { 0, 45, 115 };

        const long StrikeGold = 0xffb93a, GuardIce = 0x8fd4ff, BashViolet = 0xa996ff;

        // ------------------------------------------------------------------ the size on the stage

        /// <summary>
        /// What the run's size does to the stage and the monster, once per run (the front, the first hit): `dir` the way
        /// the blow goes (the camera is knocked that way), `wash` the block's colour.
        /// </summary>
        void Peak(Foe t, Blow b, long flash, Vector2 at, Vector2 dir, long wash, float squash = 1, float tilt = 1)
        {
            int s = b.S;
            bool front = b.Place == 0 && b.K == 0;
            Push(t, LadKnock[s], false);
            t.Squash = (s == 0 ? .3f : s == 1 ? 1f : 2.3f) * squash;
            t.Tilt = -(s == 0 ? 2 : s == 1 ? 8 : 17) * tilt;
            foreach (var k in t.Stuck) if (k.Knife) k.Wobble += 6 + 5 * s;
            // a double's freeze waits for its second beat (Beat2), so the frozen frame holds both shapes
            if (!front || s < 2)
            {
                Flash(t.Fig, s == 0 ? 18 : 30, flash);
                return;
            }
            Fx.HitStop(LadStop[s] * Anim.Speed);
            Flash(t.Fig, 1, flash);
            GameRoot.I.Shake(.26f, 7);
            GameRoot.I.Kick(dir.x * 18, dir.y * 18);
            Punch(at);
            Wash(wash, .34f, .3f);
        }

        /// <summary>A double's second beat landing: the short freeze, a small shake, the camera knocked the blow's way
        /// (the front only). False when the monster is gone (nothing more is drawn on it).</summary>
        bool Beat2(Foe t, Blow b, long flash, Vector2 dir)
        {
            if (t.Fig == null || t.Fallen) return false;
            if (b.Place != 0 || b.K != 0) return true;
            Fx.HitStop(LadStop[1] * Anim.Speed);
            Flash(t.Fig, 1, flash);
            GameRoot.I.Shake(.1f, 3);
            GameRoot.I.Kick(dir.x * 7, dir.y * 7);
            return true;
        }

        /// <summary>The camera punched in toward the blow for the freeze, then eased back out (unless the fight's own
        /// camera has taken over meanwhile: a last blow's slow motion).</summary>
        void Punch(Vector2 at)
        {
            // Keep the entire crowd in frame. A return to zoom 1 would also undo the wider view.
            if (f.FastHand) return;
            const float z = 1.09f;
            var cam = GameRoot.I.Camera;
            if (cam == null) return;
            float halfW = Design.Width / 2f / z, halfH = Design.Height / 2f / z;
            float cx = Mathf.Clamp(Mathf.Lerp(HeroAt, at.x, .62f), halfW, Design.Width - halfW);
            float cy = Mathf.Clamp(at.y, halfH, Design.Height - halfH);
            float mine = -1;
            GameRoot.I.View(cx, cy, z, .0001f, Ease.Linear).OnComplete(() => mine = cam.orthographicSize);
            Anim.After(.1f, () =>
            {
                if (cam == null || mine < 0 || Mathf.Abs(cam.orthographicSize - mine) > 1e-4f) return;
                GameRoot.I.View(Design.Width / 2f, Design.Height / 2f, 1, .32f, Ease.CubicOut);
            });
        }

        /// <summary>A wash of colour over the stage, under the figures, gone in `seconds`.</summary>
        void Wash(long color, float seconds, float alpha)
        {
            // the options' soft or no flashes
            alpha *= Saves.FlashScale;
            if (alpha <= 0) return;
            var r = Take("sq", color, alpha, Design.Depth(Ground) - 200);
            Play(r, seconds, u =>
            {
                Place(r, RoadX(Design.Width / 2), viewTop + Design.Height / (2 * viewScale), 0,
                    ViewWidth / 8f * 1.4f, Design.Height / viewScale / 8f * 1.4f);
                Alpha(r, alpha * (1 - u) * (1 - u));
            });
        }

        // A piece that plays once: placed by `at` (0 to 1) and faded out over its last part.
        void Once(string art, long color, int order, float seconds, Func<float, (float x, float y, float deg, float sx, float sy)> at,
            float fadeFrom = .45f, float delay = 0, float alpha = 1)
        {
            var r = Take(art, color, alpha, order);
            Play(r, seconds, u =>
            {
                var p = at(u);
                Place(r, p.x, p.y, p.deg, p.sx, p.sy);
                Alpha(r, alpha * (u < fadeFrom ? 1 : 1 - (u - fadeFrom) / (1 - fadeFrom)));
            }, delay);
        }

        // ------------------------------------------------------------------ what stays behind

        sealed class Mark
        {
            public SpriteRenderer R;
            public Foe Owner;
            public float Age, Life, A0;
            /// <summary>Placed each frame (u 0 to 1 of its life); null: it stays where it was put.</summary>
            public Action<Mark, float> Step;
        }

        readonly List<Mark> ladMarks = new List<Mark>();

        // A mark on the ground or over a monster for `life` s: it goes early (in a quarter second) when its monster falls,
        // the next one walks in or the fight ends.
        Mark Leave(SpriteRenderer r, Foe owner, float life, Action<Mark, float> step = null)
        {
            var m = new Mark { R = r, Owner = owner, Life = life, A0 = r.color.a, Step = step };
            ladMarks.Add(m);
            return m;
        }

        void StepLadder(float dt)
        {
            for (int i = ladMarks.Count - 1; i >= 0; i--)
            {
                var m = ladMarks[i];
                m.Age += dt;
                bool gone = f == null || f.Over || m.Owner == null || m.Owner.Fallen || m.Owner.Down || m.Owner != foe;
                if (gone && m.Life - m.Age > .25f) m.Life = m.Age + .25f;
                float u = m.Age / Mathf.Max(.01f, m.Life);
                if (u >= 1 || m.R == null)
                {
                    Give(m.R);
                    ladMarks.RemoveAt(i);
                    continue;
                }
                m.Step?.Invoke(m, u);
                Alpha(m.R, m.A0 * (u < .7f ? 1 : 1 - (u - .7f) / .3f));
            }
        }

        // A torn mark on the ground at `x` (its colour, a pale rim under it).
        void GroundGash(Foe t, float x, float len, long color, long rim, float life, float deg = -3, float dy = 0)
        {
            int order = Design.Depth(Ground) - 1;
            var under = Take("gash_rim", rim, .9f, order - 1);
            var top = Take("gash", color, 1, order);
            float y = Ground - 4 + dy;
            Place(under, x, y, deg, len * 1.02f, 1);
            Place(top, x, y, deg, len, 1);
            // torn open in a few frames
            Play(Take("dot", 0xffffff, 0, order), .08f, u =>
            {
                Place(top, x, y, deg, len * Mathf.Min(1, .3f + u * 1.2f), 1);
                Place(under, x, y, deg, len * 1.02f * Mathf.Min(1, .3f + u * 1.2f), 1);
            });
            Leave(under, t, life);
            Leave(top, t, life);
        }

        // ------------------------------------------------------------------ Strike: the diagonal

        const float StrikeCut = 32;

        void StrikeLadder(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float x = t.X - FoeWidth(t) * .16f, y = t.Aim - 6;
            var dir = new Vector2(Mathf.Cos(StrikeCut * Mathf.Deg2Rad), Mathf.Sin(StrikeCut * Mathf.Deg2Rad));
            t.Paper?.Hit(x + 20, y, .25f + .3f * s, e.Element);
            Buckle(t, .4f + .28f * s, -.46f);
            switch (s)
            {
                case 0:
                    // a tap: one thin sliver, gone in a blink
                    Core(x + 10, y, .32f);
                    Sliver(x + 18, y, .5f, 0xffd27a, 0);
                    Scraps(x + 20, y, BitsOf(t), 4, StrikeCut, 30, 320);
                    Sparks(x + 10, y, 3, StrikeCut, 20, 0xffe08a, 800);
                    Slit(t, e, x + 22, y + 2, .45f, 1.1f, .35f, 0x3a1c16);
                    break;
                case 1:
                    // a double: the cut, then a second one answering it, parallel and lower
                    // two parallel cuts a hand apart across the line of the blow (the second lower, brighter)
                    Core(x + 30, y - 19, .5f);
                    Sliver(x + 30, y - 19, .8f, StrikeGold, 0);
                    Slit(t, e, x + 34, y - 17, .62f, 1.6f, 1.2f, 0x3a1c16);
                    Scraps(x + 20, y, BitsOf(t), 8, StrikeCut, 34, 420);
                    Sparks(x + 10, y, 5, StrikeCut, 22, 0xffe08a, 1000);
                    Anim.After(.075f, () =>
                    {
                        if (!Beat2(t, b, 0xfff4dc, dir)) return;
                        Core(x + 6, y + 19, .55f, 0xffffff);
                        Sliver(x + 6, y + 19, .95f, 0xfff2c4, 0);
                        Slit(t, e, x + 10, y + 21, .7f, 1.8f, 1.2f, 0x3a1c16);
                        Sparks(x + 6, y + 19, 6, StrikeCut, 18, 0xffffff, 1150);
                        Sfx.Play("slash");
                    });
                    break;
                default:
                    // a finisher: one long sweep a third of the screen wide through it, a gold scar and a gash left
                    Core(x + 10, y, .95f);
                    Sweep(x + 30, y + 6);
                    Scraps(x + 20, y, BitsOf(t), 18, StrikeCut, 40, 620);
                    Sparks(x + 10, y, 12, StrikeCut, 26, 0xffe08a, 1400, 200);
                    Slit(t, e, x + 22, y + 4, 1.25f, 2.4f, 2.6f, 0xc4561a, glow: true);
                    GroundGash(t, t.X - 10, 1.05f, 0x5a2a12, 0xffc04a, 2.4f, -4);
                    Sfx.Play("rip");
                    break;
            }
            Peak(t, b, 0xfff4dc, new Vector2(x + 20, y), dir, 0xffc04a);
        }

        // One cut: the crescent in gold over its pale rim and white core, down and forward, quick.
        void Sliver(float x, float y, float size, long color, float turn)
        {
            float deg0 = StrikeCut - 50 + turn;
            foreach (var (art, c, o) in new[] { ("crescent_rim", 0xfff6e2L, 1), ("crescent", color, 2), ("crescent_core", 0xffffffL, 3) })
            {
                float sc0 = size * .62f;
                Once(art, c, Fx.OrderFx + o, .12f + .04f * size, u =>
                {
                    float grow = u < .25f ? Mathf.Lerp(.9f, 1.06f, u / .25f) : 1.06f + .08f * (u - .25f);
                    float thin = u < .35f ? 1 : 1 - (u - .35f) / .65f;
                    float slide = 26 * u;
                    return (x + slide * Mathf.Cos(StrikeCut * Mathf.Deg2Rad), y + slide * Mathf.Sin(StrikeCut * Mathf.Deg2Rad),
                        deg0 + 20 * Mathf.Min(1, u * 3), sc0 * grow * thin, sc0 * grow);
                }, 1);
            }
        }

        // The finisher's sweep: a long thin arc laid along the cut, sliding on through it and thinning out.
        void Sweep(float x, float y)
        {
            float deg = StrikeCut - 6;
            foreach (var (art, c, o) in new[] { ("sweep_rim", 0xfff6e2L, 1), ("sweep", StrikeGold, 2), ("sweep_core", 0xffffffL, 3) })
                Once(art, c, Fx.OrderFx + o, .3f, u =>
                {
                    float grow = u < .18f ? Mathf.Lerp(.72f, 1.02f, u / .18f) : 1.02f + .05f * (u - .18f);
                    float thin = u < .4f ? 1 : 1 - (u - .4f) / .6f;
                    float slide = 60 * u;
                    return (x + slide * Mathf.Cos(StrikeCut * Mathf.Deg2Rad), y + slide * Mathf.Sin(StrikeCut * Mathf.Deg2Rad), deg, grow, grow * Mathf.Max(.05f, thin));
                }, .5f);
        }

        // A cut left on its body for `life` s: dark (or, `glow`, a burning gold with a pale rim).
        void Slit(Foe t, BattleEvent e, float x, float y, float sx, float sy, float life, long color, bool glow = false)
        {
            var mark = new Stuck
            {
                R = Take("slit", color, 1, Fx.OrderFx - 3),
                Under = Take("slit_rim", glow ? 0xffd36aL : 0xfff3dcL, 1, Fx.OrderFx - 4),
                Angle = StrikeCut + Random.Range(-4, 4f), Life = life, Sx = sx, Sy = sy,
            };
            Stick(t, mark, x, y);
            AimDefeat(t, e, new Vector2(x, y), mark.Angle);
        }

        // ------------------------------------------------------------------ Guard: upright, planted

        void GuardLadder(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float x = t.X - FoeWidth(t) * .34f, y = t.Aim + 10;
            t.Paper?.Hit(x + 10, y, .25f + .2f * s, null);
            if (Printed && e.Damage > 0) Buckle(t, .3f + .22f * s, .2f);
            var up = new Vector2(.35f, -1).normalized;
            switch (s)
            {
                case 0:
                    // a tap: one slab stands up against it
                    Core(x, y, .3f, 0xeaf6ff);
                    Kite(x - 8, .51f);
                    Scraps(x + 10, y, BitsOf(t), 3, -60, 30, 300);
                    break;
                case 1:
                    // a double: a slab, then a taller one a step further, answering it
                    Core(x, y, .45f, 0xeaf6ff);
                    Kite(x - 26, .62f);
                    Fx.Dust(world, x - 16, Ground, 2, Design.Depth(Ground) + 1);
                    Anim.After(.075f, () =>
                    {
                        if (!Beat2(t, b, 0xeaf6ff, up)) return;
                        Kite(x + 25, .79f);
                        Core(x + 20, y - 30, .4f, 0xeaf6ff);
                        Fx.Dust(world, x + 20, Ground, 3, Design.Depth(Ground) + 1);
                        Sfx.Play("thud");
                    });
                    Scraps(x + 10, y, BitsOf(t), 7, -70, 40, 380);
                    break;
                default:
                    // a finisher: a shield as tall as a third of the stage springs up out of the ground at it
                    Core(x, y - 20, .8f, 0xeaf6ff);
                    Wall(t, x - 4);
                    Scraps(x + 10, y, BitsOf(t), 14, -75, 45, 560);
                    Fx.Dust(world, x - 30, Ground, 6, Design.Depth(Ground) + 1);
                    Fx.Dust(world, x + 30, Ground, 6, Design.Depth(Ground) + 1);
                    GroundGash(t, x - 2, .7f, 0x2c5f86, 0xdff4ff, 2.2f, 0, 2);
                    Sfx.Play("quake");
                    break;
            }
            Peak(t, b, 0xeaf6ff, new Vector2(x, y), up, GuardIce, 1.2f, .5f);
            Sfx.Play("thud");
        }

        // A smaller echo of the full shield on short runs.
        void Kite(float x, float size)
        {
            foreach (var (art, color, order) in new[] { ("kite_rim", 0xf2fbffL, 1), ("kite", GuardIce, 2), ("kite_line", 0xffffffL, 3) })
                Once(art, color, Fx.OrderFx + order, .34f, u =>
                {
                    float open = Mathf.Min(1, u * 5);
                    float angle = open * Mathf.PI * .5f;
                    return (x + 12 * open, Ground - 22 - 18 * u, -9 + 12 * u, size * (.64f + .42f * Mathf.Sin(angle)),
                        size * (.85f + .2f * Mathf.Sin(angle)));
                }, .5f);
        }

        // The finisher's wall: a tall kite shield springing up out of the ground, a shaft of light up it, then left
        // standing faintly for a moment before it sinks back.
        void Wall(Foe t, float x)
        {
            int order = Fx.OrderFx;
            var rim = Take("kite_rim", 0xf2fbff, 1, order + 1);
            var face = Take("kite", GuardIce, .92f, order + 2);
            var line = Take("kite_line", 0xffffff, .9f, order + 3);
            float y = Ground + 6;
            void At(float h, float a)
            {
                Place(rim, x, y, -3, 1.02f, h);
                Place(face, x, y, -3, 1, h);
                Place(line, x, y, -3, 1, h);
                Alpha(face, .92f * a);
                Alpha(line, .9f * a);
                Alpha(rim, a);
            }
            // up at once, so the freeze holds it standing (the peak is the frozen frame), then it settles
            At(1.12f, 1);
            Anim.Float(0, 1, .12f, u => At(Mathf.Lerp(1.12f, 1, u), 1), Ease.QuadOut).OnComplete(() =>
            {
                // left standing, faint, for a second, sinking at the end (the gash at its foot stays longer)
                foreach (var r in new[] { rim, face, line }) Alpha(r, r == rim ? .4f : .28f);
                foreach (var r in new[] { rim, face, line })
                {
                    var me = r;
                    Leave(me, t, 1.1f, (m, u) =>
                    {
                        float h = u < .75f ? 1 : 1 - (u - .75f) / .25f;
                        Place(me, x, y, -3, me == rim ? 1.02f : 1, Mathf.Max(.01f, h));
                    });
                }
            });
        }

        // ------------------------------------------------------------------ Bash: flat and forward

        void BashLadder(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float x = t.X - FoeWidth(t) * .2f, y = t.Aim + 6;
            t.Paper?.Hit(x + 10, y, .3f + .2f * s, null);
            if (Printed && e.Damage > 0) Buckle(t, .35f + .25f * s, -.3f);
            float feet = Ground - 6;
            switch (s)
            {
                case 0:
                    // a tap: one flat ring racing on from its middle
                    Core(x, y, .32f, 0xf0eaff);
                    FlatRing(x, y, .32f, 0, 40, 0);
                    Scraps(x + 10, y, BitsOf(t), 3, 0, 40, 300);
                    break;
                case 1:
                    // a double: a ring, then a bigger one further on; two chevrons out the back
                    Core(x, y, .48f, 0xf0eaff);
                    FlatRing(x, y, .42f, 0, 60, 0);
                    Anim.After(.075f, () =>
                    {
                        if (!Beat2(t, b, 0xf0eaff, new Vector2(1, 0))) return;
                        FlatRing(x + 30, y + 6, .6f, 0, 90, 0);
                        Chevrons(x + 50, y, 2, .7f);
                        Sfx.Play("thud");
                    });
                    Fx.Dust(world, t.X + 20, Ground, 3, Design.Depth(Ground) + 1);
                    Scraps(x + 10, y, BitsOf(t), 6, 0, 45, 400);
                    break;
                default:
                    // a finisher: rings a third of the stage wide racing forward along the ground, it is flung, skids,
                    // and sits dazed under turning stars
                    Core(x, y, .9f, 0xf0eaff);
                    // one ring a third of the stage wide flat on the ground under it, two more racing on from its middle
                    FlatRing(x + 30, feet + 4, 2.4f, 0, 160, 0);
                    FlatRing(x, y, 1.1f, 0, 140, .03f);
                    FlatRing(x + 20, (y + feet) / 2, 1.5f, 0, 190, .07f);
                    Chevrons(x + 60, y, 4, 1);
                    Fx.Dust(world, t.X + 30, Ground, 7, Design.Depth(Ground) + 1);
                    Scraps(x + 10, y, BitsOf(t), 14, 0, 50, 560);
                    GroundGash(t, t.X + 30, .9f, 0x3b2a5c, 0xd9ccff, 2.4f, 0, -6);
                    GroundGash(t, t.X + 50, .8f, 0x3b2a5c, 0xd9ccff, 2.4f, 0, 6);
                    Dazed(t);
                    Sfx.Play("quake");
                    break;
            }
            Peak(t, b, 0xf0eaff, new Vector2(x, y), new Vector2(1, 0), BashViolet, s == 2 ? 1.3f : 1, s == 2 ? 1.4f : 1);
            if (s == 2) Push(t, 120, true);
            if (b.Place == 0) Sfx.Play(s == 2 ? "quake" : "thud");
        }

        // A flat ring on the ground plane racing forward `travel` px and widening (violet on a pale rim).
        void FlatRing(float x, float y, float size, float deg, float travel, float delay)
        {
            foreach (var (art, c, o) in new[] { ("flat_rim", 0xfaf6ffL, 1), ("flat", BashViolet, 2) })
                Once(art, c, Fx.OrderFx + o, .26f + .08f * size, u =>
                {
                    float g = 1 - (1 - u) * (1 - u);
                    float sc = size * (.7f + .6f * g);
                    return (x + travel * g, y, deg, sc, sc * (1 - .25f * g));
                }, .4f, delay);
        }

        // Chevrons (>) flying on past it, one after another.
        void Chevrons(float x, float y, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                float dy = (i % 2 == 0 ? -1 : 1) * (6 + 10 * (i / 2)), delay = i * .035f;
                Once("chev", i % 2 == 0 ? 0xfaf6ffL : BashViolet, Fx.OrderFx + 3, .26f, u =>
                {
                    float g = 1 - (1 - u) * (1 - u);
                    return (x + 40 + 220 * g, y + dy, 0, size * (1 - .3f * u), size * (1 - .3f * u));
                }, .4f, delay);
            }
        }

        // Stars turning over its head for two seconds (a heavy knock leaves it dazed).
        void Dazed(Foe t)
        {
            for (int i = 0; i < 3; i++)
            {
                float a0 = i * 120;
                var r = Take("star4", i == 1 ? 0xffe27aL : 0xd9ccffL, 1, Fx.OrderFx + 4);
                Leave(r, t, 2.4f, (m, u) =>
                {
                    if (t.Fig == null) return;
                    float a = (a0 + m.Age * 260) * Mathf.Deg2Rad, pop = Mathf.Min(1, m.Age / .12f);
                    float cx = t.X - FoeWidth(t) * .05f, cy = t.Top + 6;
                    Place(m.R, cx + Mathf.Cos(a) * 46, cy + Mathf.Sin(a) * 12, m.Age * 200, .42f * pop, .42f * pop);
                });
            }
        }
    }
}
