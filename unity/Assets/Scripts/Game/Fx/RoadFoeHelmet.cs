using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // The Revenant's trick as one sees it (2026-12-25, the designer's "do more of those"; its rules: Rules/RoadHelmet.cs). The knock spins its helmet, and there it
    // sits, back to front. It turns round after it, brings its blade down on its own crowd and stands there, very pleased. Then the helmet slips round again, it sees
    // the three behind it, starts, and turns back. Drawing only: nobody is held for it.
    internal sealed partial class RoadFoe
    {
        // How it stands: 1 as always, -1 turned round (in between it is as narrow as a card seen from the side); which way its helmet looks.
        float about = 1, looks = 1;
        int sweptAt = -9;
        float sweptTo, sweptIn;
        bool skittled, blown;

        /// <summary>One of its own knocks it out of the way: if it falls to that now, it flies clean out of the picture, away from `by`.</summary>
        public void Sweep(RoadFoe by)
        {
            sweptAt = Time.frameCount;
            sweptTo = by == null ? Aside : Feet.x >= by.Feet.x ? 1 : -1;
            // (In its first moment it does not look like a wheel yet, in its last it is none any more.)
            skittled = by != null && (by.Wheels || by.Of.Hoop);
            // (The Mammoth's sneeze gets there a moment after it: RoadFxSneeze.cs.)
            blown = by != null && by.Of.Of.Sneezes;
            sweptIn = blown ? RoadFx.Arrives(Mathf.Abs(Feet.x - by.Feet.x), (float)by.Of.Of.Blunder) : 0;
            // (Back from a wall it goes the one way over all of them, first over whoever stands nearest to that.)
            if (blown && by.Of.Wrong <= 0 && by.Of.Fooled <= 0) (sweptTo, sweptIn) = (1, fx.GustComes(by, Feet.x));
            else if (blown && by.Of.Fooled > 0) sweptTo = by.SneezesTo;
        }
        bool Swept => Time.frameCount - sweptAt <= 1;
        /// <summary>A wheel has just run into it.</summary>
        public bool Skittled => Swept && skittled;

        /// <summary>So far off as it stands `off` px behind itself, stage px.</summary>
        public Vector2 Spot(float off) => Ground(off);

        void StepWrong(float dt, ref float x, ref float angle, ref float up, ref float crouch, ref float grow, ref float raise, ref float hit)
        {
            var m = Fig.Monster;
            // (The Mammoth's head turns round, not all of it: RoadFoeSneeze.cs.)
            if (m == null || Of.Of.Blunder <= 0 || Of.Of.Sneezes) return;
            if (Of.Wrong <= 0)
            {
                // Over, or it was called off in the middle of it.
                about = Mathf.MoveTowards(about, 1, dt * 18);
                looks = 1;
            }
            else
            {
                float t = (float)(RoadFight.WrongTime - Of.Wrong), strike = (float)RoadFight.WrongStrike;
                float spin = Mathf.Clamp01(t / .24f), after = Smooth(.50f, .62f, t - strike), turned = Smooth(.20f, .32f, t) * (1 - Smooth(.68f, .80f, t - strike));
                about = Mathf.Cos(Mathf.PI * turned);
                looks = after > 0 ? Mathf.Cos(Mathf.PI * (1 - after)) : Mathf.Cos(Mathf.PI * 3 * (1 - (1 - spin) * (1 - spin)));
                float high = Smooth(.26f, .42f, t) * (1 - Smooth(-.04f, 0, t - strike)), down = Smooth(-.04f, .03f, t - strike) * (1 - Smooth(.20f, .36f, t - strike));
                float proud = Smooth(.26f, .36f, t - strike) * (1 - after), way = about < 0 ? -1 : 1, start = Mathf.Clamp01((t - strike - .56f) / .16f);
                raise = Mathf.Max(raise, high);
                hit = Mathf.Max(hit, down);
                // It reels under the knock, rears up the wrong way round, and down.
                angle += 9 * Mathf.Sin(t * 42) * (1 - Smooth(.10f, .26f, t)) + way * (26 * down - 24 * high - 9 * proud);
                x += way * (46 * high - 96 * down);
                up += 34 * high + 17 * 4 * start * (1 - start);
                grow += .16f * high + .10f * down + .04f * proud;
                crouch += .16f * down;
            }
            m.Nod = looks * (about < 0 ? -1 : 1);
        }

        /// <summary>As wide as it is seen now: turning round it is a card, and never quite nothing.</summary>
        float About => Mathf.Abs(about) < .08f ? about < 0 ? -.08f : .08f : about;
    }
}
