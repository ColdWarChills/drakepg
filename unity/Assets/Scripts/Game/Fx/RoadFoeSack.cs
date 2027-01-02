using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The raccoon who carries a weapon through the fight (2027-01-02; the rules: Rules/RoadFinds.cs, how the sack falls open and what flies out of it: RoadFxFinds.cs): a full sack hangs over
    // his shoulder, sways with every step and glints, and it jingles as he comes into the picture. And whoever Stone's hockey stick has sent off (Rules/RoadStick.cs): upright in the ice,
    // leaning back a little, it slides. Drawing only.
    internal sealed partial class RoadFoe
    {
        // --- The sack ---

        /// <summary>Where his shoulder is on his picture as it is painted (parts of its width from the middle, of its height from the feet), and how wide the sack is, as a part of that width. (Measured
        /// where he was drawn with it: scripts/climb_finds_more.py.)</summary>
        static readonly Vector2 Shoulder = new Vector2(-.216f, .524f);
        const float SackWide = .743f;
        /// <summary>The sack's own picture, px: how big it is, and from its middle to the spot on his shoulder (up is more).</summary>
        static readonly Vector2 SackArt = new Vector2(620, 764), SackHangs = new Vector2(237, 59);
        /// <summary>Seconds from one glint to the next.</summary>
        const float SackGlints = .55f;

        SpriteRenderer sack;
        MaskClimbScreen.Spring sackSwing;
        float sackGlint;
        bool sackHeard;

        /// <summary>After its own step: the sack goes with his shoulder. (Where he is not stepped like the others, in a belly or under the bell, it is not seen.)</summary>
        void StepSack(float dt, float travel, bool seen)
        {
            if (!Of.Sack) return;
            if (sack == null) sack = fx.Sack();
            if (sack == null) return;
            sack.enabled = true;
            var art = Fig.ArtRoot;
            var on = Design.FromWorld(art.TransformPoint(new Vector3(Shoulder.x * Fig.DrawnWidth, Shoulder.y * Fig.DrawnHeight, 0) / Design.PixelsPerUnit));
            var k = art.lossyScale;
            float side = Fig.transform.localScale.x < 0 ? -1 : 1, body = Mathf.DeltaAngle(0, art.localEulerAngles.z) * side;
            // It is heavy: it lags behind his step and behind every blow he takes.
            sackSwing.Speed += travel * 1.5f * Mathf.Sin((float)Of.Walked * .026f + Of.Id);
            if (hurt > .99f) sackSwing.Speed += 260 * side;
            float turned = body * .7f + side * (4 + sackSwing.Step(dt, 0, 15, .28f)), px = SackWide * Fig.DrawnWidth / SackArt.x;
            float across = px * Mathf.Abs(k.x), high = px * Mathf.Abs(k.y), rad = turned * Mathf.Deg2Rad;
            var off = new Vector2(-side * SackHangs.x * across, SackHangs.y * high);
            // (The stage counts down the picture, a turn against the clock.)
            var at = on + new Vector2(off.x * Mathf.Cos(rad) + off.y * Mathf.Sin(rad), off.y * Mathf.Cos(rad) - off.x * Mathf.Sin(rad));
            fx.Hangs(sack, at, turned, side * SackArt.x * across * Peeks, SackArt.y * high * Peeks, Fig.Order - 1);
            sack.color = Color.Lerp(Color.white, new Color(.60f, .88f, 1.2f), .8f * frost);
            if (!seen || Peeks < .9f) return;
            if (!sackHeard)
            {
                sackHeard = true;
                fx.Jingles(at);
            }
            sackGlint += dt;
            if (sackGlint < SackGlints) return;
            sackGlint = 0;
            fx.Glints(at + new Vector2(Random.Range(-.30f, .30f) * SackArt.x * across, Random.Range(-.30f, .24f) * SackArt.y * high), Fig.Order + 1);
        }

        /// <summary>He has let go of it, or he is taken off the road.</summary>
        void Unsack()
        {
            if (sack == null) return;
            sack.color = Color.white;
            fx.PutAway(sack);
            sack = null;
        }

        // --- On the ice ---

        float glides;
        /// <summary>How far it leans as it slides, degrees against the clock: the block of ice leans with it.</summary>
        public float Leans => 7 * glides * Side;

        /// <summary>Sent off by the hockey stick: it does not turn over, it slides as it stands.</summary>
        void StepGlide(float dt, ref float angle)
        {
            glides = Mathf.MoveTowards(glides, Of.Puck ? 1 : 0, dt * (Of.Puck ? 20 : 7));
            angle += 7 * glides;
        }
    }
}
