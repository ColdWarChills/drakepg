using System;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The road's campfire (Briar Wall): the room, the fire the rooms draw on the ground left of centre, the hero walking
    /// in to stand by it in its warm light, and the rest (orange sparkles, the HP bar filling, the heal sound). The card
    /// that lies over the middle is the screen's; the fire and the hero stay left of it.
    /// </summary>
    internal sealed class BlockCamp
    {
        const float Ground = BlockStage.Ground, FireX = 300, FireY = Ground + 18, Stand = 168;
        readonly Transform world;
        readonly RoomLayers layers;
        readonly Figure hero;
        readonly DollHero doll;
        float x = -160;

        public BlockCamp(Transform world, BlockRoad road)
        {
            this.world = world;
            Color light;
            (layers, light) = BlockStage.Room(world, road.Place.Room);
            Props.Campfire(world, FireX, FireY);
            // A wide warm pool of light on the ground round the fire.
            Props.Glow(world, FireX, Ground - 40, Design.Hex(0xff9a4a, .2f), 15, 8, Design.Depth(Ground) - 3);
            var warm = Color.Lerp(light, new Color(1f, .74f, .48f), .38f);
            (hero, doll) = BlockStage.Hero(world, road.Hero, x, warm);
        }

        public void Step(float dt)
        {
            layers?.Tick(640, dt);
            hero.SetFeet(x, Ground);
        }

        /// <summary>He walks in to the fire and rests: `fill` gets 0 to 1 over 0.8 s (the HP bar), then `then` (the card).</summary>
        public void Rest(Action<float> fill, Action then)
        {
            BlockStage.Walk(hero, doll, x, Stand, .85f, Ease.QuadOut, v => x = v, () =>
            {
                Anim.After(.2f, () =>
                {
                    Sfx.Play("heal");
                    Fx.HealSparkles(world, Stand, Ground, 0xffb347);
                    Fx.HealPluses(world, Stand, Ground, 0xffc46a);
                    Anim.After(.3f, () => Fx.HealSparkles(world, Stand, Ground, 0xffd36b));
                    Fx.Aura(world, Stand, Ground, 0xffa04a);
                    Anim.Float(0, 1, .8f, fill, Ease.QuadOut);
                    Anim.After(1.15f, then);
                });
            });
        }

        /// <summary>He walks on to the right, then `then`.</summary>
        public void Leave(Action then) => BlockStage.Walk(hero, doll, x, Design.Width + 160, .9f, Ease.QuadIn, v => x = v, then);
    }
}
