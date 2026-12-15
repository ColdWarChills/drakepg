using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    internal sealed partial class BlockEffects
    {
        float closing, strideStart;
        bool marching, repelled, inContact, enteringWave;
        SpriteRenderer landscape;
        int shownWave = 1;
        float span, centreY;

        Color OpeningLandscape()
        {
            var stage = f.RunStage;
            var sprite = Resources.Load<Sprite>("Opening/" + stage.Art);
            if (sprite == null)
            {
                Debug.LogError("Missing opening landscape: " + stage.Art);
                return BlockStage.Room(world, f.Room ?? f.Encounter.Room).light;
            }
            var go = new GameObject(stage.Name);
            go.transform.SetParent(world, false);
            landscape = go.AddComponent<SpriteRenderer>();
            landscape.sprite = sprite;
            landscape.sortingOrder = -32000;
            var size = Art.Size(sprite);
            float scale = Design.Height / size.y;
            go.transform.localScale = new Vector3(scale, scale, 1);
            span = size.x * scale - Design.Width;
            bool wood = stage == OpeningRun.Wood;
            centreY = wood ? 239 : 360;
            Scroll(0);
            Fx.Ambient(world, wood ? new[] { "leaves", "fireflies" } : new[] { "dust" }, -30000);
            return Design.Hex(wood ? 0xfff3d9 : 0xffebdc);
        }

        void Scroll(float fraction)
        {
            if (landscape != null)
                landscape.transform.position = Design.World(Design.Width / 2 + span * (.5f - fraction), centreY, 5);
        }

        void PromoteOpening()
        {
            repelled = inContact = false;
            strideStart = closing;
            enteringWave = f.Wave != shownWave;
            if (!enteringWave) return;
            shownWave = f.Wave;
            closing = strideStart = 0;
            // Follow the hero as the next group walks on. The hand, cooldowns and HP stay live.
            float part = 1f / (f.RunStage.Waves - 1);
            float from = (shownWave - 2) * part;
            float duration = (float)f.Rules.WalkIn;
            doll?.Walk(BlockStage.Pace(hero, span * part / duration));
            Anim.Float(0, 1, duration, u =>
            {
                Scroll(from + part * u);
                heroShift = 34 * Mathf.Sin(Mathf.PI * u);
            }, Ease.SineInOut).OnComplete(() => { heroShift = 0; doll?.Stand(); });
        }

        void StepOpening(float dt)
        {
            marching = false;
            if (f.Over || dt <= 0) return;
            if (f.Walking)
            {
                // The follower is already partway down the road. It takes over in place.
                closing = strideStart * Mathf.SmoothStep(.45f, 1, (float)(f.WalkIn / f.WalkDuration));
                return;
            }
            enteringWave = false;
            if (repelled)
            {
                inContact = false;
                strideStart = 0;
                closing = Mathf.MoveTowards(closing, 0, dt * 1050);
                if (closing <= 0) repelled = false;
                return;
            }
            // Frost, Focus and delays all change the same clock that controls the attack.
            float progress = Mathf.Clamp01((float)(f.Cast / f.CastTime) * 1.12f);
            if (progress >= 1) inContact = true;
            float contact = Target - home - 215;
            float goal = inContact ? contact : Mathf.Lerp(strideStart * .45f, contact, progress);
            float was = closing;
            closing = Mathf.MoveTowards(closing, goal, dt * 300);
            marching = Mathf.Abs(was - closing) > .01f;
        }
    }
}
