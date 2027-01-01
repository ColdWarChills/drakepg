using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // Under the hare's stamp a monster is as flat as paper: it lies there for a moment and springs up again, and whoever does not get up again stays flat (2026-12-26,
    // Rules/RoadHare.cs). Under his bell nobody sees it: only its legs (RoadFxBell.cs).
    internal sealed partial class RoadFoe
    {
        /// <summary>So much of its height it loses under the stamp; a giant ducks only a little. Seconds down, and up again.</summary>
        const float FlatBy = .83f, DucksBy = .15f, FlatIn = .05f, FlatUp = .24f;
        /// <summary>So long a big one is flat that he did not press down for good: a blink, so that the stamp gets to the ground.</summary>
        const float BlinkFlat = .15f;
        /// <summary>Whoever was felled under the stamp lies there so long.</summary>
        const float FlatStays = .66f;

        float flatFor, flatU, upFor = 9, rings;
        bool belled, spilled, folds;
        // It lay there flat a picture ago (not only squashed for a blink).
        bool lay;

        /// <summary>It has been folded into a plane: there is nothing left of it on the road.</summary>
        bool Folds => folds;
        public void Fold() => folds = true;

        /// <summary>He has come down on it with the stamp. (Whoever stands in ice stays as he is: the block keeps its height.)</summary>
        public void Stamped()
        {
            if (Of.Aloft || Of.Ice > 0 || Fig == null) return;
            flatFor = Mathf.Max(flatFor, BlinkFlat);
            upFor = 0;
        }

        /// <summary>It was under the bell, and that has tipped over.</summary>
        public bool Freed => belled && !Of.Belled;

        /// <summary>Under the bell it is not to be seen; it comes out of it where the bell stands by then.</summary>
        bool Under(bool now)
        {
            if (now == belled) return now;
            belled = now;
            Seen(!now);
            if (now) { White(false); Tint(Color.white); Strip(true); }
            else if (!Of.Down) squash.Speed += 9;
            return now;
        }

        /// <summary>The bell has tipped over and it falls out, dead or alive: from where that stands.</summary>
        public void Spills()
        {
            if (!Made) return;
            Under(false);
            Feet = Ground(0);
            Fig.SetFeet(Feet.x, Feet.y);
            Tall = Fig.TopY;
            spilled = true;
        }

        void StepFlat(float dt, ref float angle, ref float up, ref float crouch, ref float raise, ref float hit)
        {
            spilled = false;
            // Thrown up, frozen or on the line before its time was up: from then on it is itself again, and not as flat as paper in the air or at the foot of its ice.
            if (lay && Of.Flat <= 0) flatFor = 0;
            lay = Of.Flat > 0;
            flatFor = Mathf.Max(flatFor - dt, (float)Of.Flat);
            bool flat = flatFor > 0;
            if (flat) { flatU = Mathf.MoveTowards(flatU, 1, dt / FlatIn); upFor = 0; }
            else if (flatU > 0)
            {
                // Up again like a spring: over its own height and back.
                upFor += dt;
                float u = Mathf.Clamp01(upFor / FlatUp) - 1;
                flatU = u >= 0 ? 0 : 1 - (1 + 2.2f * u * u * u + 1.2f * u * u);
            }
            // The bell on its head: it sees nothing and goes about like a drunk one.
            rings = Mathf.MoveTowards(rings, Of.Hooded > 0 ? 1 : 0, dt * 6);
            if (rings > 0)
            {
                angle += rings * 9 * Mathf.Sin(time * 5.2f + Of.Id);
                crouch += rings * .04f * (1 + Mathf.Sin(time * 10.4f));
            }
            if (flatU == 0) return;
            float much = (Of.Of.Boss ? DucksBy : FlatBy) * flatU, lies = Of.Of.Boss ? 0 : Mathf.Clamp01(flatU);
            crouch = Mathf.Lerp(crouch, 0, Mathf.Clamp01(flatU)) + much;
            angle *= 1 - lies;
            up *= 1 - lies;
            raise *= 1 - lies;
            hit *= 1 - lies;
        }

        /// <summary>The top of its head now, stage px (its own step has been).</summary>
        public Vector2 Crest => Head();
    }
}
