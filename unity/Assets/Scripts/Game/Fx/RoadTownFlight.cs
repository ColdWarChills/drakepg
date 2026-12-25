using System;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// Somebody of the town goes to another place, through the air and slow enough to be followed (2026-12-24, his "I just pressed swap now, don't know
    /// what I did even"): out of the tree's blossom to the road, from the road to his work at the trunk, or one place on in the row. He belongs to
    /// his new place from the first moment, this only says how far from it he still is: whatever else moves him goes on, and is set (RoadHero.Off) before
    /// this takes its step.
    /// </summary>
    internal sealed class RoadTownFlight
    {
        /// <summary>Who flies.</summary>
        public readonly RoadHero Of;
        readonly Vector2 off;
        readonly float air, small, big, high, wait, time;
        readonly int? layer;
        readonly Action lands;
        float t;

        /// <summary>`hero` stands at his new place already. `feet`: where he comes from, `air` px over that line and `small` as big; `high`: px he goes up over the
        /// straight way there; it begins in `wait` seconds and takes `time`.</summary>
        public RoadTownFlight(RoadHero hero, Vector2 feet, float air, float small, float high, float wait, float time, Action lands = null)
        {
            Of = hero;
            this.air = air;
            this.small = small;
            this.high = high;
            this.wait = wait;
            this.time = time;
            this.lands = lands;
            off = feet - new Vector2((float)hero.Of.X, hero.Stands ?? feet.y);
            big = hero.Big;
            layer = hero.Layer;
            // Nobody stands before him on his way.
            hero.Layer = RoadHero.Top + 60;
            Put(0);
        }

        void Put(float u)
        {
            float s = MaskClimbScreen.Smooth(0, 1, u);
            Of.Off = Vector2.Lerp(off, Of.Off, s);
            Of.Big = Mathf.Lerp(small, big, s);
            Of.Air = air * (1 - u * u) + 4 * high * u * (1 - u);
        }

        /// <summary>One frame. True: he is there.</summary>
        public bool Step(float dt)
        {
            t += dt;
            float u = Mathf.Clamp01((t - wait) / time);
            Put(u);
            if (u < 1) return false;
            End();
            Sfx.Play("paper_land", 1.15f);
            lands?.Invoke();
            return true;
        }

        /// <summary>He is there now, wherever he was: he sets out again.</summary>
        public void End()
        {
            Put(1);
            Of.Layer = layer;
        }
    }
}
