using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // Whoever hangs on the llama's thread wears one of his woollen hats (2026-12-27; the rules: Rules/RoadLlama.cs, the thread from hat to hat and the hats that fly: RoadFxLlama.cs).
    // The hat sits on the head as the drawing has it and goes with it, wherever that goes: over and over, flat on its nose, into the ice. When another hero's block strikes one of
    // them all the others are jerked up by their hats. Drawing only: nobody is held for it.
    internal sealed partial class RoadFoe
    {
        /// <summary>Where a hat sits on their pictures as painted: the middle of its brim's lower edge, in parts of the picture's width from the middle and of its height from the feet; how
        /// wide the brim is there, as a part of the width; how far it leans, degrees clockwise. The small hat or the big one. (Measured on them one by one: scripts/climb_llama_things.py.)</summary>
        readonly struct HatSpot
        {
            public readonly Vector2 At;
            public readonly float Wide, Turn;
            public readonly bool Small;
            public HatSpot(float x, float y, float wide, float turn, bool small = false) { At = new Vector2(x, y); Wide = wide; Turn = turn; Small = small; }
        }
        static readonly Dictionary<string, HatSpot> Hats = new Dictionary<string, HatSpot>
        {
            { "mini_cut_sprout", new HatSpot(-.090f, .633f, .616f, -8, true) }, { "mini_cut_tadpole", new HatSpot(-.228f, .828f, .353f, -8, true) },
            { "mon_cut_mossling", new HatSpot(.179f, .750f, .498f, 8) }, { "mon_cut_bramble_bandit", new HatSpot(-.021f, .833f, .395f, -4, true) },
            { "mon_cut_thornback_boar", new HatSpot(.287f, .633f, .209f, 18, true) }, { "mon_cut_thornheart", new HatSpot(.037f, .831f, .362f, -5) },
            { "mon_cut_mire_toad", new HatSpot(.195f, .797f, .407f, 4) }, { "mon_cut_mire_toad_full", new HatSpot(.225f, .792f, .327f, 8) },
            { "mon_cut_bog_lurker", new HatSpot(.187f, .854f, .206f, 0) }, { "mon_cut_bog_lurker_hoop", new HatSpot(.027f, .933f, .342f, 5) },
            { "mon_cut_sunken_revenant", new HatSpot(-.069f, .883f, .247f, -4) }, { "mon_cut_bogmother", new HatSpot(.095f, .752f, .436f, 3) },
            { "mon_cut_long_coat", new HatSpot(.108f, .912f, .365f, -12) }, { "mon_cut_long_coat_two", new HatSpot(-.033f, .891f, .324f, -10) },
            { "mon_cut_mammoth", new HatSpot(.235f, .785f, .262f, 3) },
            { "mini_cut_penguin", new HatSpot(-.059f, .688f, .420f, -5, true) }, { "mini_cut_penguin_slide", new HatSpot(-.121f, .467f, .381f, -3, true) },
            { "mini_cut_penguin_fly", new HatSpot(-.016f, .746f, .391f, 6, true) }, { "mini_cut_penguin_hold", new HatSpot(.016f, .683f, .400f, -6, true) },
            { "mini_cut_penguin_b", new HatSpot(-.105f, .829f, .361f, -6, true) }, { "mini_cut_penguin_b_slide", new HatSpot(-.188f, .404f, .352f, -5, true) },
            { "mini_cut_penguin_b_fly", new HatSpot(-.105f, .754f, .332f, 2, true) }, { "mini_cut_penguin_b_hold", new HatSpot(.137f, .733f, .352f, -2, true) },
            { "mini_cut_penguin_c", new HatSpot(-.137f, .683f, .391f, -6, true) }, { "mini_cut_penguin_c_slide", new HatSpot(-.137f, .454f, .391f, -3, true) },
            { "mini_cut_penguin_c_fly", new HatSpot(-.020f, .729f, .371f, 8, true) }, { "mini_cut_penguin_c_hold", new HatSpot(-.012f, .708f, .381f, -3, true) }
        };
        public const string SmallHat = "road_hat", BigHat = "road_hat_big";

        /// <summary>One of the two hats as it is painted, px of its picture: how wide it is and how wide its brim; from the spot it sits on up to its middle and to the middle of its bobble,
        /// that one's half width.</summary>
        internal readonly struct HatArt
        {
            public readonly float Wide, Brim, Middle, Bobble, Aside, Half;
            public HatArt(float wide, float brim, float middle, float bobble, float aside, float half) { Wide = wide; Brim = brim; Middle = middle; Bobble = bobble; Aside = aside; Half = half; }
        }
        static readonly HatArt SmallArt = new HatArt(104, 96.4f, 52, 80, 1, 20), BigArt = new HatArt(232, 203, 114, 178, 2, 44);

        /// <summary>Over the body, under the poster on its face.</summary>
        const int HatOver = 3;

        SpriteRenderer hat;
        HatArt hatArt;
        MaskClimbScreen.Spring hatTilt, hatUp;
        // Seconds since it was put on; its spot, turn and size now (px of the road for one of its picture); how much of it is over the eyes.
        float hatAge, hatTurn, hatSize, hatLow;
        /// <summary>So far the hat stands up over its head (Bare), px, a little late and without its swinging: its bar goes up over it and comes down again (Crown).</summary>
        float hatOver;
        Vector2 hatAt;
        /// <summary>It wears a hat now, and which thread that belongs to (0: to none, it only sits over its eyes).</summary>
        public bool Hatted => hat != null;
        public int HatOf { get; private set; }
        /// <summary>The middle of the hat's bobble, stage px, and half its width: there the thread is tied. (Without a hat: where it was last.)</summary>
        public Vector2 Bobble { get; private set; }
        public float BobbleHalf { get; private set; }

        /// <summary>The picture it is drawn with right now: a penguin has four poses.</summary>
        string Drawing => Penguin ? gangArt[Of.Id % GangBuilds * GangPoses + (int)does] : Fig.Look.Art[0];
        HatSpot HatSits => Hats.TryGetValue(Drawing, out var h) ? h : new HatSpot(0, .84f, .40f, 0, small);

        /// <summary>A hat comes down on its head. (One of an older thread flies off first.)</summary>
        public void PutHat(int thread)
        {
            if (!Made || on != null || Of.Down) return;
            if (hat != null) { if (thread != 0) HatOf = thread; return; }
            var h = HatSits;
            hat = fx.Hat(h.Small);
            if (hat == null) return;
            HatOf = thread;
            hatArt = h.Small ? SmallArt : BigArt;
            hatAge = hatLow = 0;
            hatTilt = hatUp = default;
            hatTilt.Speed = Of.Id % 2 == 0 ? 260 : -260;
            squash.Speed += 2.6f * Weight(this);
            StepHat(0);
        }

        /// <summary>After its own step: the hat goes with the head.</summary>
        void StepHat(float dt)
        {
            if (hat == null)
            {
                if (hatOver > 0) hatOver = hatOver < .5f ? 0 : hatOver * Mathf.Exp(-dt * 13);
                hatLow = Mathf.MoveTowards(hatLow, 0, dt * 8);
                return;
            }
            hatAge += dt;
            var h = HatSits;
            hatLow = Mathf.MoveTowards(hatLow, Of.Blind > 0 ? 1 : 0, dt * 8);
            // Over the eyes: down to the middle of its face.
            float low = hatLow * hatLow * (3 - 2 * hatLow);
            var face = FaceOf();
            var sits = Vector2.Lerp(h.At, new Vector2(Mathf.Lerp(h.At.x, face.x, .8f), Mathf.Min(h.At.y, face.y - .02f)), low);
            var art = Fig.ArtRoot;
            var on = Design.FromWorld(art.TransformPoint(new Vector3(sits.x * Fig.DrawnWidth, sits.y * Fig.DrawnHeight, 0) / Design.PixelsPerUnit));
            var k = art.lossyScale;
            float side = Fig.transform.localScale.x < 0 ? -1 : 1, body = Mathf.DeltaAngle(0, art.localEulerAngles.z) * side;
            hatTurn = body - side * h.Turn * (1 - .6f * low) + hatTilt.Step(dt, 0, 24, .24f);
            // It slaps on, too big for a blink, and lies still.
            float slap = 1 + .42f * Mathf.Exp(-hatAge * 24) * Mathf.Cos(hatAge * 36), wide = h.Wide * (1 + .14f * low) * Fig.DrawnWidth / hatArt.Brim * slap * Peeks;
            float across = wide * Mathf.Max(.3f, Mathf.Abs(k.x)), high = wide * Mathf.Max(.3f, Mathf.Abs(k.y));
            float rad = hatTurn * Mathf.Deg2Rad;
            Vector2 up = new Vector2(-Mathf.Sin(rad), -Mathf.Cos(rad)), right = new Vector2(Mathf.Cos(rad), -Mathf.Sin(rad));
            hatOver = Mathf.Lerp(Mathf.Max(0, Bare.y - on.y + (hatArt.Bobble + hatArt.Half) * high / slap * Mathf.Cos(rad)), hatOver, Mathf.Exp(-dt * 13));
            on += up * Mathf.Max(-4, hatUp.Step(dt, 0, 25, .34f));
            hatSize = high;
            hatAt = on + up * (hatArt.Middle * high);
            Bobble = on + up * (hatArt.Bobble * high) + right * (hatArt.Aside * across);
            BobbleHalf = hatArt.Half * high;
            fx.Hangs(hat, hatAt, hatTurn, hatArt.Wide * across, HatHigh * high, Fig.Order + HatOver);
        }
        float HatHigh => hatArt.Middle > 60 ? 236 : 108;

        /// <summary>How near this spot, stage px, is to the middle of what one sees of it, its body or the hat on it: 0 in the middle, 1 at the edge. What is there behind it one does not see.</summary>
        public float Before(Vector2 at)
        {
            float body = Oval(at, Heart, (float)Of.Wide, .5f * Tall);
            return hat == null ? body : Mathf.Min(body, Oval(at, hatAt, .5f * hatArt.Wide * hatSize, .5f * HatHigh * hatSize));
        }
        public static float Oval(Vector2 at, Vector2 middle, float wide, float high) => new Vector2((at.x - middle.x) / Mathf.Max(1, wide), (at.y - middle.y) / Mathf.Max(1, high)).magnitude;

        /// <summary>So much higher than without a hat its bar stands now, px.</summary>
        public float Raised => hatOver;

        /// <summary>The hat comes off: it flies (`hard`: how fast up, px a second), or it is gone at once.</summary>
        void Unhat(float hard)
        {
            if (hat == null) return;
            var r = hat;
            hat = null;
            HatOf = 0;
            if (hard > 0) fx.HatFlies(this, r, hatAt, hatTurn, hatSize, new Vector2(hatArt.Wide, HatHigh), hard); else fx.PutAway(r);
        }

        /// <summary>The thread is torn, and it still sits over its eyes: it belongs to no thread any more.</summary>
        public void Keeps() => HatOf = 0;

        /// <summary>The thread is torn: off with it.</summary>
        public void LosesHat(float hard) => Unhat(hard);

        /// <summary>What it wears comes off it: his hat, and the hyena's poster (`falls`: it flutters down; else both are gone at once), and a sack.</summary>
        void Strip(bool falls)
        {
            Unhat(falls ? 420 : 0);
            if (!falls) hatOver = 0;
            Unface(falls);
            Unsack();
        }

        // --- The jerk ---

        /// <summary>Thrown up by the thread and not by a blow: it hangs from its hat, long and thin, and turns no somersault.</summary>
        bool yanked;

        /// <summary>The thread is drawn tight: the hat jumps on its head, and it is pulled up by it.</summary>
        public void Jerked(float hard)
        {
            if (!Made) return;
            // (The one that was struck itself stays on the ground.)
            if (wasAir <= 0) yanked = Of.Air > 0;
            hatUp.Speed = Mathf.Max(hatUp.Speed, (190 + 90 * Own(11)) * hard);
            hatTilt.Speed += (Own(12) - .5f) * 700 * hard;
        }

        void HangsUp(float u, ref float angle, ref float crouch)
        {
            float much = Mathf.Sin(u * Mathf.PI);
            crouch -= (small ? .17f : .08f) * much;
            angle += (small ? 15 : 6) * Mathf.Sin(u * 2 * Mathf.PI) * (Of.Id % 2 == 0 ? 1 : -1);
        }

        // --- Over the thread, and on its nose ---

        /// <summary>Down in so many seconds, up again as a spring in so many; so far over it goes, degrees; so much of its width it lies high then.</summary>
        const float NoseIn = .10f, NoseUp = .24f, NoseTurn = 84, NoseHigh = .40f;
        float trips, noseU, riseFor = 9;
        bool nosed;

        /// <summary>It stumbles over the thread, or falls right on its nose; a giant only totters. Then it is up again like a spring.</summary>
        void StepTrip(float dt, ref float x, ref float angle, ref float up, ref float crouch, ref float raise, ref float hit)
        {
            bool down = Of.Trip > 0 && Of.Air <= 0 && Of.Flat <= 0;
            float t = (float)(Of.TripOf - Of.Trip), k = Weight(this);
            // A stumble: two quick steps with its head first.
            float u = down && !Of.Nose ? Mathf.Clamp01(t / Mathf.Max(.01f, (float)Of.TripOf)) : 1, reels = Mathf.Sin(Mathf.PI * Mathf.Sqrt(u)) * k;
            trips = Mathf.Lerp(reels, trips, Mathf.Exp(-dt * 34));
            if (trips > .004f)
            {
                angle += 27 * trips;
                x -= 15 * trips;
                up += 9 * trips * Mathf.Abs(Mathf.Sin(t * 19));
            }
            bool over = down && Of.Nose && Of.Trip > (Of.TripOf > .4 ? NoseUp * .5 : 0);
            if (over)
            {
                if (!nosed) { nosed = true; noseU = 0; }
                float was = noseU;
                noseU = Mathf.MoveTowards(noseU, 1, dt / NoseIn);
                riseFor = 0;
                if (noseU >= 1 && was < 1)
                {
                    squash.Speed += 8 * k;
                    fx.Nosed(this);
                }
            }
            else if (nosed)
            {
                riseFor += dt;
                float v = Mathf.Clamp01(riseFor / NoseUp) - 1;
                noseU = v >= 0 ? 0 : 1 - (1 + 2.2f * v * v * v + 1.2f * v * v);
                if (v >= 0) nosed = false;
            }
            if (noseU == 0) return;
            float far = noseU > 0 ? noseU * noseU : noseU, turns = NoseTurn * (Of.Of.Boss ? .24f : small ? 1 : .86f);
            // (What it was about is over; it kicks a little with its legs.)
            float still = 1 - Mathf.Clamp01(noseU);
            raise *= still;
            hit *= still;
            angle = angle * still + turns * far + (noseU >= 1 ? 3.5f * k * Mathf.Sin(time * 31 + Of.Id) : 0);
            up += NoseHigh * Mathf.Max(0, Mathf.Sin(turns * far * Mathf.Deg2Rad)) * Fig.DrawnWidth * Mathf.Abs(Fig.transform.localScale.x) * (Of.Of.Boss ? .3f : 1);
        }

        /// <summary>The hat is over its eyes: it feels its way.</summary>
        void StepBlind(ref float x, ref float angle)
        {
            if (hatLow <= 0) return;
            float k = hatLow * Weight(this);
            angle += 7 * k * Mathf.Sin(time * 4.6f + Of.Id * 1.9f);
            x += 8 * k * Mathf.Sin(time * 3.1f + Of.Id * 2.3f);
        }
    }
}
