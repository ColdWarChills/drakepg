using UnityEngine;

namespace Drakepg
{
    internal sealed partial class BlockEffects
    {
        // Read the same seconds as Defend. The last part of the cast carries the
        // figure INTO contact. A delay lets the monster ease back out of its pose.
        // On contact, freeze that move's reach before the next intent takes over.
        static float EaseBeat(float v) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(v));

        void Approach(Foe t, float dt, ref float x, ref float y, ref float sq)
        {
            if (!landed)
            {
                float u = Mathf.Clamp01(t.Off / 440);
                y -= Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2)) * 14;
                return;
            }
            var b = t.Fig.Bend;
            var actor = Opening ? t.Battle : f.Battle;
            // The stage steps once before it consumes a death from the rules.
            if (Opening && actor.Enemy.Hp <= 0) return;
            var move = actor.Intent;
            bool loading = !f.Over && !f.Walking && t.Lunge <= 0;
            bool cast = move.Power <= 0 || move.DamageType == "magic";
            bool heavyMove = move.Windup != null || move.Power >= 1.4;
            float seconds = (float)f.SecondsTo(actor);
            float lead = heavyMove ? 1.12f : cast ? .98f : .76f;
            float release = heavyMove ? .21f : .15f;
            float desired = loading ? EaseBeat((lead - seconds) / (lead - release)) : 0;
            float launch = loading ? EaseBeat(1 - seconds / release) : 0;
            t.Gather = Mathf.MoveTowards(t.Gather, desired * (1 - launch), dt * (loading ? 9 : 14));
            if (t.Lunge <= 0)
            {
                t.Magic = cast;
                t.Strong = heavyMove;
                t.Reach = cast ? 15 : Mathf.Clamp((Target - HeroAt) * .32f, 56, heavyMove ? 111 : 82);
                if (heavyMove && !cast) t.Reach += 14;
                if (Opening && !cast)
                    t.Reach = Mathf.Max(30, t.W - cam - home - 46 - FoeWidth(t) * .36f);
            }
            float recovery = 1 - t.Lunge;
            float rebound = Mathf.Sin(Mathf.PI * EaseBeat((recovery - .17f) / .77f));
            float forward = t.Lunge > 0 ? 1 - EaseBeat((recovery - .17f) / .7f) : launch;
            float gather = t.Gather;
            float air = t.Magic ? gather * 15 : 4 * launch * (1 - launch) * (t.Strong ? 18 : 10);
            float plant = t.Lunge > 0 ? 1 - EaseBeat(recovery / .35f) : 0;
            x += gather * (t.Magic ? 6 : 17) - forward * t.Reach + rebound * 5;
            y -= air + rebound * (t.Magic ? 4 : 11);
            sq += gather * (t.Magic ? -.04f : .062f) + plant * .065f - rebound * .024f;
            if (b == null) return;
            b.Lean = (t == foe ? windLean : 0) * (1 - forward) + t.Lean + t.Tilt - gather * (t.Strong ? 9 : 13)
                + forward * (t.Magic ? 10 : 16) - rebound * 5;
            b.Crouch = gather * (t.Magic ? .12f : .52f) + plant * .33f;
            b.Hurt = Mathf.Clamp01((.4f - (float)(actor.Enemy.Hp / actor.Enemy.MaxHp)) * 2.5f);
        }

        // A miss gets a separate quick backstep, compression and return. Leave a
        // player-started attack alone when it overlaps the dodge.
        void Sidestep()
        {
            if (!BlockLooks.Weight || bodyClock - lastBlow < .23f || braceId == gesture) return;
            int id = BodyStart();
            float away = ranged ? 30 : 51;
            bodyX.Set(.09f, -away, .18f, -away + 3, .36f, 0);
            bodyHop.Set(.06f, 13, .14f, 0, .26f, 7, .36f, 0);
            bodySq.Set(.06f, -.04f, .15f, .075f, .29f, -.016f, .37f, 0);
            bodyLean.Set(.085f, -14, .2f, -6, .32f, 4, .44f, 0);
            Ghosts(id, 0, .1f, 2, .24f);
            Fx.Dust(world, HeroAt, Ground, 3, Design.Depth(Ground) + 1);
        }

        // A linked book opens three gold paper leaves behind the doll. The centre
        // crease is shared, but each half catches a different side of the light.
        void LinkFan()
        {
            var fan = Shapes.Create(world, HeroAt, Ground - 81, hero.Order - 2, "Link fan");
            var gold = Design.Hex(0xffcb50);
            var shade = Design.Hex(0xbd641e);
            var edge = Design.Hex(0xfffbd6);
            void Draw(float u)
            {
                if (fan == null) return;
                fan.Clear();
                float spread = 1 - Mathf.Pow(1 - u, 4);
                float close = EaseBeat((u - .38f) / .62f);
                for (int j = -1; j <= 1; j++)
                {
                    float a = -2.52f + .5f * j * spread + .52f * u;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var side = new Vector2(-d.y, d.x) * (25 * (1 - close));
                    float r = (j == 0 ? 189 : 155) * (.44f + spread * .66f);
                    var root = d * (22 + 105 * close);
                    var tip = d * r;
                    var fold = d * (r * .62f + close * 39);
                    var l = fold + side;
                    var h = fold - side;
                    fan.Tri(gold, root.x, root.y, l.x, l.y, tip.x, tip.y);
                    fan.Tri(shade, root.x, root.y, tip.x, tip.y, h.x, h.y);
                    fan.Line(edge, 2, root.x, root.y, tip.x, tip.y);
                }
                fan.Alpha = 1 - close;
            }
            Draw(0);
            Anim.Float(0, 1, .53f, Draw, Ease.Linear)
                .OnComplete(() => { if (fan != null) Object.Destroy(fan.gameObject); });
        }
    }
}
