using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// Where he stands and what the weapon in hand adds, whoever holds it: a caster's weapon or a thrown one keeps him at
    /// the far spot, and a block struck by hand (Strike, Cut, Bash) is played at the monster all the same: a quick leap in to the
    /// melee spot, the blow, a leap back home, inside the block's own time. The Maul's swing is a heavy overhead thump
    /// that shakes the ground; the Orb's ball pulses as each bolt leaves it.
    /// </summary>
    internal sealed partial class BlockEffects
    {
        /// <summary>Where a melee weapon stands (a caster's or a thrower's stands at 280).</summary>
        const float MeleeSpot = 500;

        readonly bool farStand, maul, orb;
        /// <summary>The leap in for a near block from the far spot: px forward of home, and how high off the ground now.</summary>
        float dash, dashLift;
        int dashId;
        /// <summary>The farthest leap in so far (px), for the stage's log.</summary>
        public static float DashPeak;

        /// <summary>Where his feet are now, before the body's own sway (home, the walk in or out, a near block's leap).</summary>
        float HeroAt => home + heroShift + dash;

        // Kinds whose own look takes him to the monster and back (Assassinate's smoke): no leap added.
        static readonly HashSet<string> OwnTravel = new HashSet<string> { "assassinate", "shadowstep" };
        // Kinds struck by his own hand though their hits reach on down the line (Strike's cut goes through): he steps in
        // for these too. A block that flies (a thrown sun, a bolt) or is through or far by any other means stays put.
        static readonly HashSet<string> HandStruck = new HashSet<string> { "strike" };

        /// <summary>
        /// A kind's run or a Special begins (events[i]): if he stands far and it is a near one that strikes, he leaps in to the melee
        /// spot before its first blow lands (at most 0.12 s, less if the blow comes sooner). True when he did.
        /// </summary>
        bool StepIn(List<BattleEvent> events, int i, string kindId, MoveLook look, int runN)
        {
            float by = MeleeSpot - home;
            if (!farStand || by <= 0 || kindId == null || OwnTravel.Contains(kindId) || f.Kit == null) return false;
            // a kind of the build, or its Special (a near Special is played at the monster as a near kind is)
            var kind = f.Kit.Kinds?.FirstOrDefault(x => x != null && x.Id == kindId)
                ?? (f.Kit.Special != null && f.Kit.Special.Id == kindId ? f.Kit.Special : null);
            if (kind == null || look?.OwnFlight == true) return false;
            if ((kind.Reach ?? "near") != "near" && !HandStruck.Contains(kindId)) return false;
            if (!Strikes(events, i)) return false;
            float lead = look?.LeadOf?.Invoke(runN) ?? look?.Lead ?? 0;
            float t = Mathf.Clamp(lead * .6f, .04f, .12f);
            int id = ++dashId;
            float from = dash, up = Mathf.Min(14, by * .06f);
            Anim.Float(0, 1, t, u =>
            {
                if (id != dashId) return;
                dash = Mathf.Lerp(from, by, 1 - (1 - u) * (1 - u));
                DashPeak = Mathf.Max(DashPeak, dash);
                dashLift = up * Mathf.Sin(u * Mathf.PI);
            }, Ease.Linear);
            Fx.Dust(world, home + heroShift + from, Ground + 2, 3, Design.Depth(Ground) + 1);
            Sfx.Play("swish");
            return true;
        }

        // Whether the run at events[i] has blows of his own (a heal or a shield doesn't take him in).
        static bool Strikes(List<BattleEvent> events, int i)
        {
            for (int j = i + 1; j < events.Count; j++)
            {
                var e = events[j];
                if (e.Kind == "run" || e.Kind == "special") break;
                if ((e.Kind == "hit" || e.Kind == "miss") && e.Source == "player" && e.MoveId != "swing") return true;
            }
            return false;
        }

        /// <summary>Home again on a leap back once the batch's last blow has landed (`after` s from now); a later leap in
        /// takes over from it.</summary>
        void LeapHome(float after)
        {
            int id = dashId;
            Anim.After(Mathf.Max(.15f, after + .12f), () =>
            {
                if (id != dashId || dash <= 0) return;
                int back = ++dashId;
                float from = dash, up = Mathf.Min(12, from * .05f);
                Anim.Float(0, 1, .22f, u =>
                {
                    if (back != dashId) return;
                    dash = Mathf.Lerp(from, 0, u * u * (3 - 2 * u));
                    dashLift = up * Mathf.Sin(u * Mathf.PI);
                }, Ease.Linear).OnComplete(() => { if (back == dashId) { dash = 0; dashLift = 0; } });
            });
        }

        // ------------------------------------------------------------------ the Maul

        // Up high and held a beat longer than a sword, then down hard: a deep sink into it, slow to recover.
        void MaulSwing(bool wound)
        {
            Swing(.3f, wound ? 0 : .08f, .06f, .16f, .62f, .38f, 2, 18, 2, 11, .08f, wound);
        }

        // The head comes down: the ground shakes a little and dust jumps at the monster's feet.
        void MaulThump(Foe t)
        {
            GameRoot.I.Shake(.1f, 3);
            Fx.Dust(world, t.X - FoeWidth(t) * .3f, Ground + 2, 5, Design.Depth(Ground) + 1);
            Fx.Shockwave(world, t.X - FoeWidth(t) * .2f, Ground, 0xe8d6b0, 1.4f, .22f);
            Sfx.Play("thud");
        }

        // ------------------------------------------------------------------ the Orb

        /// <summary>The middle of the Orb's ball now (design px): a third of the way from the art's top to the grip.</summary>
        bool OrbBall(out Vector2 at)
        {
            at = default;
            if (!Ends(out var grip, out var tip)) return false;
            at = Vector2.Lerp(tip, grip, .31f);
            return true;
        }

        /// <summary>When the Orb's own swing has snapped down far enough for a bolt to leave the ball (s after the hit).</summary>
        const float OrbRelease = .05f;

        // The ball swells with light as a bolt leaves it: a soft ring of the bolt's colour and a white core.
        void OrbPulse(Vector2 at, string element)
        {
            var colors = Fx.Colors(element);
            // a plain bolt (no element) is white: the ball's own pale blue then
            long tint = element != null && colors != null && colors.Length > 0 ? colors[0] : 0xa8c8ff;
            var ring = Take("ring", tint, 1, Fx.OrderFx + 2);
            var core = Take("dot", 0xeef4ff, 1, Fx.OrderFx + 3);
            Place(ring, at.x, at.y, 0, .15f, .15f);
            Place(core, at.x, at.y, 0, .4f, .4f);
            // it rides on the ball while it fades (the arm still moving after the snap)
            Play(ring, .28f, u =>
            {
                if (OrbBall(out var now)) at = now;
                float g = .15f + .3f * (1 - (1 - u) * (1 - u));
                Place(ring, at.x, at.y, 0, g, g);
                Alpha(ring, 1 - u);
            });
            Play(core, .18f, u =>
            {
                float g = 1.1f * (1 - u) + .4f;
                Place(core, at.x, at.y, 0, g, g);
                Alpha(core, 1 - u);
            });
        }
    }
}
