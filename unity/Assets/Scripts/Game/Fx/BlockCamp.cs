using System;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The road's campfire (Briar Wall): the room as the rooms draw it (not lifted: there is no row here, so its own ground
    /// reaches the bottom of the screen), a flame lit on the fire ring painted into the room (its campfire spot), the hero
    /// walking in to stand by it in its warm light, and the rest (orange sparkles, the HP bar filling, the heal sound). The
    /// card is the screen's and lies to the right of the fire.
    /// </summary>
    internal sealed class BlockCamp
    {
        readonly Transform world;
        readonly RoomLayers layers;
        readonly Figure hero;
        readonly DollHero doll;
        // The ground the hero stands on and the fire's spot, from the room's own data (the rooms' walk band and campfire).
        readonly float ground, fireX, fireY, stand;
        float x = -160;

        public BlockCamp(Transform world, BlockRoad road)
        {
            this.world = world;
            var room = Db.Room(road.Place.Room);
            Color light;
            (layers, light) = BlockStage.Room(world, road.Place.Room, 0);
            var spot = room.Campfire;
            fireX = spot != null ? (float)spot.X : 380;
            fireY = spot != null ? (float)spot.Y : 640;
            ground = fireY;
            stand = fireX - 140;
            Flame(world, fireX, fireY - 6);
            // A wide warm pool of light on the ground round the fire.
            Props.Glow(world, fireX, ground - 40, Design.Hex(0xff9a4a, .2f), 15, 8, Design.Depth(ground) - 3);
            var warm = Color.Lerp(light, new Color(1f, .74f, .48f), .38f);
            (hero, doll) = BlockStage.Hero(world, road.Hero, x, warm);
            hero.SetFeet(x, ground);
        }

        // The fire itself (the room's picture has the stones and logs): the props' flame, glow and rising embers.
        static void Flame(Transform parent, float x, float y)
        {
            var root = new GameObject("camp flame").transform;
            root.SetParent(parent, false);
            var order = Design.Depth(y) + 1;
            var glow = Props.Glow(root, x, y - 30, Design.Hex(0xff8a3d, .35f), 7, 5, order - 1);
            var flame = Shapes.Create(root, x, y, order, "flame");
            flame.Tri(Design.Hex(0xff5a1a), -24, 0, 24, 0, 0, -72);
            flame.Tri(Design.Hex(0xff9f2e), -16, 0, 16, 0, 2, -52);
            flame.Tri(Design.Hex(0xffe27a), -8, 0, 8, 0, 0, -28);
            Anim.Float(0, 1, .18f, t => flame.transform.localScale = new Vector3(1 - .1f * t, 1 + .18f * t, 1), Ease.SineInOut, repeat: -1, yoyo: true);
            Anim.Float(.35f, .5f, .42f, a => glow.color = Design.Hex(0xff8a3d, a), Ease.SineInOut, repeat: -1, yoyo: true);
            for (int i = 0; i < 8; i++)
            {
                var ember = Props.Glow(root, x, y - 40, Design.Hex(i % 3 == 0 ? 0xffe27a : i % 3 == 1 ? 0xffb347 : 0xff7a1a), .35f, .35f, order + 2);
                float drift = UnityEngine.Random.Range(-18f, 18f), rise = UnityEngine.Random.Range(60f, 120f);
                Anim.Float(0, 1, 1.4f, t =>
                {
                    if (ember == null) return;
                    ember.transform.position = Design.World(x + drift * t, y - 40 - rise * t, 1);
                    var c = ember.color;
                    c.a = 1 - t;
                    ember.color = c;
                    ember.transform.localScale = Vector3.one * .175f * (1 - t);
                }, Ease.Linear, i * .175f, -1);
            }
        }

        public void Step(float dt)
        {
            layers?.Tick(640, dt);
            hero.SetFeet(x, ground);
        }

        /// <summary>He walks in to the fire and rests: `fill` gets 0 to 1 over 0.8 s (the HP bar), then `then` (the card).</summary>
        public void Rest(Action<float> fill, Action then)
        {
            BlockStage.Walk(hero, doll, x, stand, .85f, Ease.QuadOut, v => x = v, () =>
            {
                Anim.After(.2f, () =>
                {
                    Sfx.Play("heal");
                    Fx.HealSparkles(world, stand, ground, 0xffb347);
                    Fx.HealPluses(world, stand, ground, 0xffc46a);
                    Anim.After(.3f, () => Fx.HealSparkles(world, stand, ground, 0xffd36b));
                    Fx.Aura(world, stand, ground, 0xffa04a);
                    Anim.Float(0, 1, .8f, fill, Ease.QuadOut);
                    Anim.After(1.15f, then);
                });
            });
        }

        /// <summary>He walks on to the right, then `then`.</summary>
        public void Leave(Action then) => BlockStage.Walk(hero, doll, x, Design.Width + 160, .9f, Ease.QuadIn, v => x = v, then);
    }
}
