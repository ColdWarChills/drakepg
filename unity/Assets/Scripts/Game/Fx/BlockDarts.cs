using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// The Darts' own swing, whoever holds them: a flick from the shoulder for each strike, a dart off the fan in his
    /// near fist to every monster the strike reaches (the front one, and the next one with far reach), sticking a moment
    /// where it went in; a green puff where it is when one Poisons. The pieces are drawn in BlockArtSpecials.cs.
    /// </summary>
    internal sealed partial class BlockEffects
    {
        /// <summary>When the first dart leaves the hand, the time between the two flicks, and a dart's flight to the
        /// front monster (one further back flies a LineTravel longer).</summary>
        const float DartRelease = .06f, DartGap = .15f, DartFlight = .16f;

        static readonly MoveLook DartLook = new MoveLook
        {
            Plays = "two flicks from the shoulder, a dart to each monster struck, stuck a moment; a green puff when one Poisons",
            Owns = true, OwnFlight = true, FromHand = true,
            Lead = DartRelease + DartFlight,
            Gap = DartGap,
            Flight = DartFlight,
            Fly = (fx, t, e, b, land) => fx.DartFly(t, e, b, land),
            Land = (fx, t, e, b) => fx.DartLand(t, e, b),
        };

        // Up over the shoulder (or already there, the swing's wind-up), then a short snap down for each strike, the
        // darts leaving at the snap; a little forward on each, home after the last.
        void DartsHero(bool wound)
        {
            int id = BodyStart();
            if (doll == null) return;
            float impact = doll.ImpactOf("attack"), len = doll.Length("attack");
            if (!wound) doll.Go("attack", .3f, .03f);
            int n = Mathf.Max(1, f.Kit.Strikes);
            float lastAt = DartRelease;
            for (int k = 0; k < n; k++)
            {
                float at = DartRelease + k * DartGap;
                lastAt = at;
                int kk = k;
                if (k > 0)
                    At(id, at - .075f, () =>
                    {
                        doll?.Go("attack", .36f, .04f);
                        bodyLean.Set(.04f, -2);
                        bodySq.Set(.04f, .02f);
                    });
                // the snap is half done when the dart leaves: it goes from up by the shoulder, not from the hip
                At(id, Mathf.Max(0, at - .018f), () =>
                {
                    doll?.Span(impact, .035f, 2, true);
                    bodyX.Set(.035f, 5 + 4 * kk);
                    bodyHop.Set(.018f, 3, .035f, 0);
                    bodyLean.Set(.035f, 5 + 2 * kk);
                    bodySq.Set(.02f, -.02f, .04f, .02f);
                });
                Ghosts(id, Mathf.Max(0, at - .018f), .035f, 1);
                At(id, at + .017f, () => doll?.Span(.6f, .06f, 1));
            }
            // the fan is thrown from: gone from his hand at the first dart, drawn again as he comes back (the next set)
            fanId = id;
            fanBack = bodyClock + lastAt + .3f;
            At(id, DartRelease, () => { if (doll != null) doll.WeaponOff = true; });
            At(id, lastAt + .12f, () =>
            {
                doll?.Span(len, .3f, 3);
                bodyX.Set(.16f, 0);
                bodyHop.Set(.08f, 3, .16f, 0);
                bodyLean.Set(.2f, 0);
                bodySq.Set(.1f, 0);
            });
        }

        int fanId = -1;
        float fanBack;

        // Each frame: the fan comes back once he is home, or at once when another move takes over or the fight ends.
        void StepFan()
        {
            if (doll == null || !doll.WeaponOff) return;
            if (fanId != gesture || bodyClock >= fanBack || f == null || f.Over) doll.WeaponOff = false;
        }

        // A dart from his hand to its monster, a slight arc, a short pale streak behind it.
        void DartFly(Foe t, BattleEvent e, Blow b, Action land)
        {
            var from = HandNow();
            // the near half of the body, the two strikes a little apart (not one stack)
            var off = new Vector2(-FoeWidth(t) * (.16f + Random.Range(-.05f, .05f)),
                (b.K % 2 == 0 ? -1 : 1) * Mathf.Min(36, t.Fig.TopY * .14f) + Random.Range(-10, 10f));
            var dart = Take("dart", 0xffffff, 1, Fx.OrderFx + 3);
            var rib = TakeRibbon();
            rib.Look(0xffe2d6, 0xffffff, 0xffffff, -.3f, .3f, .3f, true, Fx.OrderFx + 2);
            var trail = new List<Vector2>();
            float heading = 0;
            if (b.Place == 0) Sfx.Play("whoosh");
            Fly(from, t, off, DartFlight + b.Place * LineTravel, 12 + 10 * b.Place, (p, h, u) =>
            {
                heading = h;
                Place(dart, p.x, p.y, h, 1, 1);
                trail.Add(p);
                if (trail.Count > 4) trail.RemoveAt(0);
                rib.Set(trail, v => 2.6f * v);
            }, () =>
            {
                Give(dart);
                GiveRibbon(rib);
                lastHeading = heading;
                lastAt = last;
                land();
            });
        }

        // It goes in: a small flash and a few scraps, the monster nudged; the dart stays a moment, quivering.
        void DartLand(Foe t, BattleEvent e, Blow b)
        {
            AimDefeat(t, e, lastAt, lastHeading);
            var at = lastAt;
            float dir = lastHeading, c = Mathf.Cos(dir * Mathf.Deg2Rad), s = Mathf.Sin(dir * Mathf.Deg2Rad);
            t.Paper?.Hit(at.x + 8, at.y, .12f, e.Element);
            Core(at.x, at.y, .26f);
            Scraps(at.x + 6, at.y, BitsOf(t), 2, dir, 30, 260);
            var stuck = new Stuck { R = Take("dart_stuck", 0xffffff, 1, Fx.OrderFx - 1), Angle = dir + Random.Range(-8, 8f), Life = .6f, Wobble = 10 };
            var spot = new Vector2(at.x - 10 * c, at.y - 10 * s);
            Stick(t, stuck, spot.x, spot.y);
            t.DartAt = spot;
            Takes(t, b, 0xfff2e6, b.Last);
            if (b.Place == 0) Sfx.Play("hit");
        }

        // Poisoned by a dart: a green puff swells and drifts up off where it went in.
        void DartPoison(Foe t)
        {
            if (t.Fig == null || t.Fallen) return;
            var at = t.DartAt ?? new Vector2(t.X - FoeWidth(t) * .15f, t.Aim);
            for (int i = 0; i < 3; i++)
            {
                var r = Take("puff", i == 1 ? 0xc6f27a : 0x7fd34e, 1, Fx.OrderFx + 2);
                float dx = (i - 1) * 16 + Random.Range(-4, 4f), dy = Random.Range(-6, 6f), size = i == 1 ? .55f : .42f, delay = .05f * i;
                Place(r, at.x + dx, at.y + dy, 0, size * .5f, size * .5f);
                Alpha(r, 0);
                Play(r, .55f, u =>
                {
                    float e = 1 - (1 - u) * (1 - u);
                    Place(r, at.x + dx * (1 + .6f * e), at.y + dy - 26 * e, 0, size * (.5f + .7f * e), size * (.5f + .7f * e));
                    Alpha(r, u < .55f ? 1 : 1 - (u - .55f) / .45f);
                }, delay);
            }
        }
    }
}
