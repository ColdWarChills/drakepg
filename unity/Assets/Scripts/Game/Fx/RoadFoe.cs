using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg
{
    /// <summary>A monster on the road (2026-12-23): its cut-out figure walks by the ground it covers, raises its blow and strikes
    /// when the rules count it, flies when it is thrown and goes over when it falls.</summary>
    internal sealed class RoadFoe
    {
        public readonly RoadUnit Of;
        /// <summary>Where it stands and how high its head is now, stage px.</summary>
        public Vector2 Feet { get; private set; }
        public float Tall { get; private set; }
        /// <summary>How high it is off the road.</summary>
        public float Lift { get; private set; }
        public Vector2 Heart => new Vector2(Feet.x, Feet.y - Lift - Tall * .5f);
        public Figure Fig { get; private set; }
        /// <summary>The block under the pointer will hit it.</summary>
        public bool Lit;
        readonly Transform world;
        readonly RoadFx fx;
        readonly bool small;
        SpriteRenderer shade;
        MaskClimbScreen.Spring turn, squash, give;
        float time, walk, flash, hurt, wasAir, lit, bright, sinceWhite = 9;
        double walked;
        bool white;
        readonly List<Material> kept = new List<Material>();

        public RoadFoe(Transform world, RoadUnit of, RoadFx fx)
        {
            this.world = world;
            this.fx = fx;
            Of = of;
            small = of.Of.Tall < 100;
            Tall = (float)of.Of.Tall;
            Feet = new Vector2((float)of.X, RoadStage.Y(of.Lane));
        }

        /// <summary>Its figure is made while it is still far off.</summary>
        public bool Made => Fig != null;
        public void Make()
        {
            if (Made) return;
            // The small ones are painted looking left already, the big ones to the right.
            Fig = Figure.Create(world, Feet.x, Feet.y, new Look { Shape = "blob", Color = 0x6a8a4a, Accent = 0xf2e6c8, Art = new List<string> { Of.Of.Art } }, small ? 1 : -1);
            Fig.SetScale((float)Of.Of.Tall / Mathf.Max(1, Fig.TopY));
            Fig.SetLight(Color.white);
            // It throws its own shape as a shadow, not the soft round one.
            foreach (var r in Fig.Renderers) if (r != null && r.name == "shadow") r.enabled = false;
            shade = MaskClimbScreen.MakeShade(world, "foe");
            Step(0, true);
        }

        /// <summary>It lost this much: a white blink and a shudder, harder the more it was.</summary>
        public void Struck(double amount, int size)
        {
            float hard = Mathf.Clamp01((float)(amount / Of.MaxHp) * 2.2f);
            // A small one blinks white; a big one only brightens, or ten small hits make a white hole of it.
            if (Of.Of.Tall < 130 || !Of.Of.Boss && size >= 3 && sinceWhite > .5f) { flash = Mathf.Max(flash, size >= 2 ? .07f : .045f); sinceWhite = 0; }
            bright = 1;
            hurt = 1;
            turn.Speed -= 60 + 260 * hard;
            give.Speed += 40 + 220 * hard;
            squash.Speed += 1.2f + 3 * hard;
        }

        static float Smooth(float a, float b, float x) => MaskClimbScreen.Smooth(a, b, x);

        public void Step(float dt, bool seen)
        {
            if (!Made) return;
            time += dt;
            hurt = Mathf.Max(0, hurt - dt * 5);
            bright = Mathf.Max(0, bright - dt * 7);
            sinceWhite += dt;
            float travel = (float)(Of.Walked - walked);
            walked = Of.Walked;
            walk = Mathf.MoveTowards(walk, Of.Walking ? 1 : 0, dt * 6);
            float w = (float)Of.Walked, bob = small ? Mathf.Abs(Mathf.Sin(w * .055f + Of.Id)) * 17 : Mathf.Abs(Mathf.Sin(w * .032f + Of.Id)) * 8;
            bob *= Smooth(0, 1, walk);

            float g = (float)Of.Gather, s = (float)Of.Strike;
            // The big blow: up in half a second, there he stands and shakes, and down in a tenth.
            float low = Of.Big ? .94f : .78f, raise = Smooth(0, Of.Big ? .3f : .7f, g) * (1 - Smooth(low, 1, g)), hit = Of.Struck ? s * s * (3 - 2 * s) : Smooth(low, 1, g);
            float x = (float)Of.X + give.Step(dt, 0, 26, .6f), angle = turn.Step(dt, 0, 26, .55f), up = bob, crouch = squash.Step(dt, 0, 30, .5f) * .05f, grow = 1;
            if (Of.Big)
            {
                x += 64 * raise - 120 * hit + Mathf.Sin(time * 58) * 4 * raise * g;
                // Back as he rears up, forward as it comes down.
                angle += 20 * hit - 25 * raise;
                grow += .20f * raise + .06f * hit;
                up += 48 * raise;
                crouch += .15f * hit;
            }
            else if (Of.Doing == RoadAct.Blow)
            {
                // The giant takes all of himself up and comes down with it.
                bool boss = Of.Of.Boss;
                x += (boss ? 34 : 20) * raise - (boss ? 80 : 46) * hit;
                angle += (boss ? 13 : 15) * hit - (boss ? 17 : 9) * raise;
                grow += boss ? .08f * raise : 0;
                up += boss ? 26 * raise : 0;
                crouch += .07f * raise + (boss ? .10f * hit : 0);
            }
            else if (!Of.Walking && Of.Air <= 0) angle += Mathf.Sin(time * 2.1f + Of.Id * 1.7f) * 2.4f * (1 - walk);

            Lift = (float)Of.High;
            if (Of.Air > 0)
            {
                float u = 1 - (float)(Of.Air / Of.AirOf);
                angle += small ? -360 * Smooth(0, 1, u) : -34 * Mathf.Sin(u * Mathf.PI);
            }
            else if (wasAir > 0)
            {
                squash.Speed += 7;
                fx.Dust(x, RoadStage.Y(Of.Lane), small ? 2 : Of.Of.Boss ? 7 : 4);
            }
            wasAir = (float)Of.Air;

            float floor = RoadStage.Y(Of.Lane);
            Feet = new Vector2(x, floor);
            Fig.SetFeet(x, floor);
            Tall = Fig.TopY;
            // A mirrored one's own turn goes the other way round. In the air it turns about its middle.
            float own = small ? angle : -angle, pivot = Tall * .48f * Mathf.Clamp01(Lift / 40), rad = own * Mathf.Deg2Rad;
            var art = Fig.ArtRoot;
            art.localPosition = new Vector3(pivot * Mathf.Sin(rad), up + Lift + pivot * (1 - Mathf.Cos(rad)), 0) / (Design.PixelsPerUnit * Fig.transform.localScale.y);
            art.localRotation = Quaternion.Euler(0, 0, own);
            grow += .05f * lit;
            art.localScale = new Vector3(grow * (1 + crouch * .7f), grow * (1 - crouch), 1);
            if (!seen) return;
            Fig.Monster?.Pose(dt, travel, Tall, raise, hit, hurt, false);
            if (flash > 0) { flash -= dt; White(true); } else White(false);
            if (!white)
            {
                lit = Mathf.MoveTowards(lit, Lit ? 1 : 0, dt * 9);
                // Whom the block under the pointer will hit: they glow and swell in one beat.
                var tint = Color.white * (1 + (.34f + .26f * Mathf.Sin(Time.unscaledTime * 9)) * lit + .55f * bright);
                // Reared up he burns red, faster and faster.
                if (Of.Big) tint = Color.Lerp(tint, new Color(2, .62f, .46f, 1), raise * (.5f + .3f * g + .25f * Mathf.Sin(time * (13 + 12 * g))));
                Fig.SetTint(tint);
                foreach (var r in Fig.Renderers) if (r != null && r.name != "shadow") MaskClimbScreen.CardOn(r, x, floor);
            }
            Shade(1);
        }

        void Shade(float strength)
        {
            var body = Fig.Body;
            if (body == null) return;
            var at = Design.FromWorld(body.transform.position);
            var k = body.transform.lossyScale * Design.PixelsPerUnit;
            MaskClimbScreen.LayShade(shade, body.sprite, Feet, Feet.y - at.y, k.x, k.y, Tall, .84f * strength);
        }

        // The whole figure in the pale of the card's back for a blink.
        void White(bool on)
        {
            if (on == white) return;
            white = on;
            if (on) kept.Clear();
            for (int i = 0; i < Fig.Renderers.Count; i++)
            {
                var r = Fig.Renderers[i];
                if (on) kept.Add(r != null ? r.sharedMaterial : null);
                if (r == null || r.name == "shadow") continue;
                if (on) { r.sharedMaterial = Fx.FillMaterial; r.color = Color.white; }
                else if (i < kept.Count && kept[i] != null) r.sharedMaterial = kept[i];
            }
        }

        /// <summary>It is out of the fight: a small one is flung away, a big one burns or goes over.</summary>
        public void Fall(bool burnt, float push)
        {
            if (!Made) return;
            White(false);
            Fig.SetTint(Color.white);
            if (small && !(burnt && Random.value < .5f)) Fling(push);
            else GoOver(burnt);
        }

        void Fling(float push)
        {
            var body = Fig.Body;
            if (fx.Flung > 14 || body == null) { Drop(); return; }
            fx.Flung++;
            float floor = Feet.y, unit = Mathf.Abs(body.transform.lossyScale.y) * Design.PixelsPerUnit, tall = Tall;
            var at = Heart;
            var pivot = new GameObject("flung").transform;
            pivot.SetParent(world, false);
            pivot.position = Design.World(at.x, at.y);
            Fig.ArtRoot.SetParent(pivot, true);
            var start = pivot.localScale;
            bool near = Random.value < .55f;
            body.sortingOrder = near ? Design.Depth(floor) + 700 : Design.Depth(floor) - 200;
            var speed = new Vector2(Random.Range(170f, 430f) + push, -Random.Range(480f, 800f));
            float spin = -Random.Range(280f, 640f), flip = Random.Range(8f, 15f), phase = Random.Range(-.5f, .5f), life = Random.Range(.8f, 1f), last = 0, angle = 0;
            Anim.Float(0, 1, life, u =>
            {
                if (pivot == null || body == null) return;
                float dt = (u - last) * life;
                last = u;
                speed.y += 2000 * dt;
                at += speed * dt;
                angle += spin * dt;
                float over = Mathf.Cos(phase + u * life * flip), size = Mathf.Lerp(1, near ? 1.35f : .7f, u);
                pivot.position = Design.World(at.x, at.y);
                pivot.localRotation = Quaternion.Euler(0, 0, angle);
                pivot.localScale = new Vector3(start.x * size * (Mathf.Abs(over) < .12f ? .12f : over), start.y * size, 1);
                MaskClimbScreen.CardOn(body, at.x, floor, dark: Smooth(floor + 20, floor + 190, at.y) * .92f);
                MaskClimbScreen.LayShade(shade, body.sprite, new Vector2(at.x, floor), Mathf.Max(0, floor - at.y), unit, unit * .6f, tall, .5f * (1 - Smooth(.12f, .5f, u)));
            }, Ease.Linear).OnComplete(() =>
            {
                fx.Flung--;
                if (pivot != null) Object.Destroy(pivot.gameObject);
                Drop();
            });
        }

        // Burnt away from its feet, or over it goes, a cut-out that is only card, and is gone in shreds.
        void GoOver(bool burnt)
        {
            var body = Fig.Body;
            if (body == null) { Drop(); return; }
            bool boss = Of.Of.Boss;
            float unit = Mathf.Abs(body.transform.lossyScale.y) * Design.PixelsPerUnit, tall = Tall, seed = Random.Range(1f, 50f), from = Lift;
            var mid = new Vector4(0, tall * .5f / Mathf.Max(.01f, unit), unit, tall);
            var art = Fig.ArtRoot;
            // As it stands right now: leaning, reared up and bigger. From there it goes over.
            var rest = art.localPosition;
            var grown = art.localScale;
            float lean = Mathf.DeltaAngle(0, art.localEulerAngles.z);
            float thick = body.sprite.bounds.size.x * .17f * Mathf.Abs(body.transform.lossyScale.x) / Mathf.Max(.01f, Mathf.Abs(Fig.transform.localScale.y) * Mathf.Abs(grown.x));
            float life = burnt ? .75f : boss ? 1.9f : .95f, down = burnt ? 2 : boss ? .52f : .36f;
            bool landed = false;
            if (!burnt) Fig.Order -= 160;
            Anim.Float(0, 1, life, u =>
            {
                if (Fig == null || body == null) return;
                if (!burnt)
                {
                    // Slow off its feet, then faster and faster, and one small bounce.
                    float t = Mathf.Clamp01(u / down), fall = t * t * t, bounce = u > down ? Mathf.Sin(Mathf.Clamp01((u - down) / .16f) * Mathf.PI) * 6 : 0;
                    float shake = boss && t < .5f ? Mathf.Sin(u * life * 70) * 3 * (1 - t * 2) : 0;
                    art.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(lean, 84, fall) - bounce + shake);
                    art.localPosition = Vector3.Lerp(rest, new Vector3(0, thick, 0), t);
                    art.localScale = Vector3.Lerp(grown, Vector3.one, t);
                    if (!landed && t >= 1)
                    {
                        landed = true;
                        fx.Dust(Feet.x + tall * .45f, Feet.y, boss ? 9 : 4);
                        Sfx.Play("thud", boss ? .7f : .95f);
                        if (boss) GameRoot.I?.Kick(0, 9);
                    }
                }
                float gone = burnt ? u : Smooth(down + .2f, 1, u);
                foreach (var r in Fig.Renderers)
                {
                    if (r == null || r.name == "shadow") continue;
                    MaskClimbScreen.CardOn(r, Feet.x, Feet.y);
                    if (gone > 0) MaskClimbScreen.GoneOn(r, burnt ? 1 : 4, gone, seed, 0, mid);
                }
                Shade(burnt ? 1 - Smooth(.35f, .9f, u) : (1 - .8f * Smooth(0, down, u)) * (1 - gone));
            }, Ease.Linear).OnComplete(Drop);
        }

        void Drop()
        {
            if (Fig != null) Object.Destroy(Fig.gameObject);
            if (shade != null) Object.Destroy(shade.gameObject);
            Fig = null;
            shade = null;
        }
    }
}
