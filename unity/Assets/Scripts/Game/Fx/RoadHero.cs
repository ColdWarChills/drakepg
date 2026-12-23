using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// A hero on the road. The first three have a body and walk (RoadBody). A mask without one floats (2026-12-23, his "they can
    /// float, no?"): it leans into its way and bobs by the ground it covers, never by a clock; Stone strikes with himself, Fire
    /// breathes in and spits, Ranger kicks back. What he does comes from the rules (RoadUnit.Gather and Strike), so what is seen
    /// lands when it counts.
    /// </summary>
    internal sealed class RoadHero
    {
        const int Bow = 0, Fire = 1, Stone = 6;
        const float High = 94;
        /// <summary>The heroes stand in front of everything on the road, the one in front over the ones behind.</summary>
        public const int Top = 20950;
        public int Order => Top + Mathf.RoundToInt(lane * 20);

        public readonly RoadUnit Of;
        /// <summary>His middle now, stage px, and the floor under him; how high he is drawn.</summary>
        public Vector2 At { get; private set; }
        public float Floor { get; private set; }
        public readonly float Side;
        readonly Transform root;
        readonly SpriteRenderer face, shade, sole, edge;
        readonly RoadBody body;
        readonly float lane, phase, breath;
        MaskClimbScreen.Spring push, tilt, pop;
        float time, walk, lift, hold, flash, sore, fallen, cheer, gold = -1;
        Vector2 fallAt, fallSpeed;
        float fallTurn, fallSpin;
        bool bounced;

        public RoadHero(Transform world, RoadUnit of)
        {
            Of = of;
            lane = of.Seat == 0 ? .10f : of.Seat == 1 ? -.55f : .40f;
            phase = of.Seat * 1.9f;
            breath = 2.1f + .33f * of.Seat;
            root = new GameObject("hero " + of.Kind).transform;
            root.SetParent(world, false);
            face = root.gameObject.AddComponent<SpriteRenderer>();
            shade = MaskClimbScreen.MakeShade(world, "hero");
            body = RoadBody.Make(of.Kind, of.Seat, root.gameObject);
            if (body != null) { sole = MaskClimbScreen.MakeShade(world, "hero sole"); edge = body.Edge(root); }
            Side = body != null ? body.Pose.Tall : of.Kind == Stone ? 172 : 146;
        }

        /// <summary>The paper that makes him stronger is still on its way: no gold edge yet.</summary>
        public bool Waits;

        /// <summary>He has a body: what he does starts at his weapon, not at a mask's middle.</summary>
        public bool Bodied => body != null;

        /// <summary>The middle of what he holds now (a mask: its own middle).</summary>
        public Vector2 Weapon => body != null ? new Vector2((float)Of.X, Floor) + body.Pose.Middle : At;

        /// <summary>Where his weapon is when a blow of this size lands (0: his own): the hammer on the road, the flame, the bow.</summary>
        public Vector2 Lands(int size) => body != null ? new Vector2((float)Of.X, Floor) + body.Pose.Lands(size) : At;

        public void Skill(int size)
        {
            // His own round block (4) is as big as three.
            size = Mathf.Min(size, 3);
            pop.Speed += .9f + .5f * size;
            PaperLight.Flash(new Vector2(At.x, Floor), MaskClimbScreen.Light(Of.Kind), .55f + .25f * size, 190 + 70 * size, .45f, 110);
        }

        /// <summary>Paper has come to him between two fights: he swells for a moment in his own light.</summary>
        public void Paid()
        {
            pop.Speed += 2.4f;
            PaperLight.Flash(new Vector2(At.x, Floor), MaskClimbScreen.Light(Of.Kind), 1, 380, .7f, 110);
        }

        public void Hurt(double amount)
        {
            sore = 1;
            // Only a heavy blow blinks.
            if (amount > Of.MaxHp * .12) flash = .05f;
            push.Speed -= 90 + Mathf.Min(420, (float)amount * 12);
            tilt.Speed += 90 + Mathf.Min(300, (float)amount * 9);
        }

        public void Fall()
        {
            body?.Pose.Fall();
            fallAt = At;
            fallSpeed = new Vector2(-95, -330);
            fallTurn = root.localEulerAngles.z;
            fallSpin = 210;
            fallen = .001f;
            flash = 0;
        }

        /// <summary>The road is theirs: they hop.</summary>
        public void Cheer() => cheer = .001f;

        static float Smooth(float a, float b, float x) => MaskClimbScreen.Smooth(a, b, x);

        public void Step(float dt, bool lit)
        {
            if (body != null) { StepBody(dt, lit); return; }
            if (face.sprite == null)
            {
                face.sprite = MaskClimbScreen.MaskPicture(Of.Kind);
                if (face.sprite == null) return;
                Fx.BindTexture(face);
            }
            time += dt;
            Floor = RoadStage.Y(lane);
            if (fallen > 0) { Lie(dt); return; }
            walk = Mathf.MoveTowards(walk, Of.Walking ? 1 : 0, dt * 4.5f);
            lift = Mathf.MoveTowards(lift, lit ? 1 : 0, dt * 8);
            hold = Mathf.MoveTowards(hold, Of.Holds ? 1 : 0, dt * 7);
            sore = Mathf.Max(0, sore - dt * 4.5f);
            float go = Smooth(0, 1, walk), stride = (float)Of.Walked * .036f + phase;
            float x = (float)Of.X + push.Step(dt, 0, 17, .55f);
            float up = High + Mathf.Sin(time * breath + phase) * 4.5f * (1 - .5f * go) + Mathf.Abs(Mathf.Sin(stride)) * 15 * go;
            float turn = -7 * go + Mathf.Sin(stride) * 3.4f * go + Mathf.Sin(time * 1.45f + phase) * 1.8f * (1 - go) + tilt.Step(dt, 0, 17, .42f);
            float size = 1 + pop.Step(dt, 0, 24, .42f) * .06f + .06f * Smooth(0, 1, lift), wide = 1, tall = 1;
            up += 13 * Smooth(0, 1, lift) + 34 * Smooth(0, 1, hold);
            size += .14f * Smooth(0, 1, hold);

            // He raises it, and the last third of that is the blow: it lands as the rules count it, then he comes back.
            float g = (float)Of.Gather, s = (float)Of.Strike;
            float raise = Smooth(0, .60f, g) * (1 - Smooth(.68f, 1, g)), hit = Of.Struck ? s * s * (3 - 2 * s) : Smooth(.68f, 1, g);
            if (Of.Doing == RoadAct.Blow)
            {
                if (Of.Kind == Stone) { x += 74 * hit - 26 * raise; turn += 16 * raise - 21 * hit; up += 12 * raise - 22 * hit; wide += .05f * hit; }
                else if (Of.Kind == Fire) { x += 24 * hit - 13 * raise; turn += 11 * raise - 13 * hit; size += .10f * raise; }
                else { x -= 9 * raise + 20 * hit; turn += 5 * raise + 10 * hit; }
            }
            else if (Of.Doing == RoadAct.Skill)
            {
                float big = Of.Size;
                if (Of.Kind == Stone)
                {
                    up += (34 + 30 * big) * raise - 34 * hit; x += 30 * hit; turn += 15 * raise - 9 * hit;
                    size += .06f * big * raise; wide += .14f * hit; tall -= .15f * hit;
                }
                else if (Of.Kind == Fire)
                {
                    size += (.10f + .05f * big) * raise; x += 32 * hit - 18 * raise; up += (10 + 12 * big) * raise; turn += 13 * raise - 17 * hit;
                }
                else { up += (26 + 24 * big) * Mathf.Max(raise, hit); turn += 17 * raise - 7 * hit; size += .04f * big * raise; x -= 12 * hit; }
            }
            if (cheer > 0) { cheer += dt; up += Mathf.Abs(Mathf.Sin(cheer * 6.5f + phase)) * 40 * Smooth(0, .4f, cheer); turn += Mathf.Sin(cheer * 6.5f + phase) * 7; }

            At = new Vector2(x, Floor - up);
            float k = Side * size / Design.PixelsPerUnit;
            root.position = Design.World(At.x, At.y);
            root.localRotation = Quaternion.Euler(0, 0, turn);
            root.localScale = new Vector3(k * wide, k * tall, 1);
            face.sortingOrder = Order;
            if (flash > 0)
            {
                flash -= dt;
                face.sharedMaterial = Fx.FillMaterial;
                face.color = new Color(1, .84f, .74f);
            }
            else
            {
                face.color = Color.Lerp(Color.white, new Color(1.25f, .50f, .42f), sore * .8f);
                MaskClimbScreen.CardOn(face, At.x, Floor, 3.5f, 6, 0, 1, .25f);
            }
            Shade(up, k * Design.PixelsPerUnit, 1);
        }

        // --- With a body ---

        void StepBody(float dt, bool lit)
        {
            time += dt;
            Floor = RoadStage.Y(lane);
            lift = Mathf.MoveTowards(lift, lit ? 1 : 0, dt * 8);
            hold = Mathf.MoveTowards(hold, Of.Holds ? 1 : 0, dt * 7);
            sore = Mathf.Max(0, sore - dt * 4.5f);
            if (cheer > 0) cheer += dt;
            // A mask made stronger wears a gold edge, wider with every step; it grows on him when the paper comes, and goes when he falls.
            float made = Waits ? Of.Steps - 1 : Of.Steps;
            gold = gold < 0 ? made : Mathf.MoveTowards(gold, made, dt * 1.8f);
            body.Shine(edge, 2.5f + .5f * Mathf.Clamp(gold, 1, 8), Smooth(0, 1, gold) * (1 - Mathf.Clamp01(fallen * 3)));
            var pose = body.Pose;
            float shoved = push.Step(dt, 0, 17, .55f);
            pose.Step(dt, Of, Smooth(0, 1, lift), hold, cheer, shoved, tilt.Step(dt, 0, 17, .42f), pop.Step(dt, 0, 24, .42f) * .25f);
            body.Paint();
            if (face.sprite != body.Picture) { face.sprite = body.Picture; Fx.BindTexture(face); }
            float x = (float)Of.X;
            At = new Vector2(x + shoved, Floor - pose.Up - Side * .5f);
            root.position = Design.World(x + pose.Pan.x, Floor);
            face.sortingOrder = fallen > 0 ? Design.Depth(Floor) - 400 : Order;
            if (edge != null) edge.sortingOrder = face.sortingOrder - 1;
            var tint = Color.Lerp(Color.white, new Color(1.25f, .50f, .42f), sore * .8f);
            if (fallen > 0)
            {
                fallen += dt;
                if (pose.Thud) Sfx.Play("thud", .9f);
                tint = Color.Lerp(tint, new Color(.46f, .43f, .50f), Smooth(.25f, .8f, fallen));
            }
            if (flash > 0)
            {
                flash -= dt;
                face.sharedMaterial = Fx.FillMaterial;
                face.color = new Color(1, .84f, .74f);
            }
            else
            {
                face.color = tint;
                MaskClimbScreen.CardOn(face, x, Floor, 3, 5);
            }
            // It begins a little under his soles, and right under them it is darkest, or he seems to hover.
            MaskClimbScreen.LayShade(shade, body.Picture, new Vector2(x + pose.Pan.x, Floor - 6), 0, Design.PixelsPerUnit, Design.PixelsPerUnit, Side, .8f);
            float on = (1 - Mathf.Clamp01(pose.Up / 26)) * (1 - Mathf.Clamp01(fallen * 4));
            MaskClimbScreen.LayShade(sole, Spot(), new Vector2(x + pose.Pan.x, Floor), 0, 112, 26, 26, .85f * on, 1.5f, new Vector2(0, 1));
        }

        static Sprite spot;
        /// <summary>A soft round spot one unit across.</summary>
        static Sprite Spot()
        {
            if (spot != null) return spot;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "soft spot", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var ink = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    ink[y * n + x] = new Color(1, 1, 1, Smooth(1, .12f, new Vector2(x + .5f - n * .5f, y + .5f - n * .5f).magnitude / (n * .5f)));
            tex.SetPixels32(ink);
            tex.Apply(true, true);
            spot = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n, 0, SpriteMeshType.FullRect);
            spot.hideFlags = HideFlags.DontSave;
            return spot;
        }

        // --- A floating mask ---

        void Shade(float up, float side, float strength) =>
            MaskClimbScreen.LayShade(shade, face.sprite, new Vector2(At.x, Floor), Mathf.Max(20, up), side, side, up + side * .5f, .5f * strength, 14, new Vector2(0, .34f));

        // It drops, bounces once and stays lying on the road, grey.
        void Lie(float dt)
        {
            fallen += dt;
            float ground = Floor - 30;
            fallSpeed.y += 1750 * dt;
            fallAt += fallSpeed * dt;
            fallTurn += fallSpin * dt;
            if (fallAt.y >= ground)
            {
                fallAt.y = ground;
                if (!bounced) { bounced = true; fallSpeed = new Vector2(-42, -250); fallSpin = 90; Sfx.Play("thud", .9f); }
                else { fallSpeed = Vector2.zero; fallSpin = 0; }
            }
            At = fallAt;
            float k = Side / Design.PixelsPerUnit, down = Smooth(.25f, .8f, fallen);
            root.position = Design.World(At.x, At.y);
            root.localRotation = Quaternion.Euler(0, 0, fallTurn);
            root.localScale = new Vector3(k, k * (1 - .25f * down), 1);
            face.sortingOrder = Design.Depth(Floor) - 400;
            var grey = Color.Lerp(Color.white, new Color(.46f, .43f, .50f), down);
            face.color = grey;
            MaskClimbScreen.CardOn(face, At.x, Floor, 3, 5);
            Shade(Floor - At.y, k * Design.PixelsPerUnit, 1);
        }
    }
}
