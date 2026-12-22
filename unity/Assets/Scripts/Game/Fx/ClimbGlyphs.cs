using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Drakepg
{
    // The mask climb's small drawn marks (2026-12-21): the round paper chip a monster's status sits on, one ink glyph per
    // status (flame, skull, snowflake, ice, thorn sprig, charge), and the brush-stroke ring that shows a monster's aim.
    // Each is a white picture with soft (anti-aliased) edges and mipmaps, tinted where it is used; made once per session
    // (Warm), never per frame. Shapes are signed distances in a -1..1 square, y up.
    internal static class ClimbGlyphs
    {
        // Shield, Blade and Spark (2026-12-21): a mask's job (tank, physical, magic), wherever the job is shown.
        // Pair (2026-12-21): two blocks joined as one, the chip of an armoured monster (a single will not do). Mouse: a mouse
        // with its right button filled, beside the slow meter.
        // Triple and Bolt (2026-12-21, the bosses' moves): three blocks joined as one (only a triple turns the Thornheart's
        // charge), a lightning bolt (the Stormcoil's call and its haste).
        public enum Glyph { Flame, Skull, Snow, Ice, Thorn, Charge, Shield, Blade, Spark, Pair, Mouse, Triple, Bolt }

        static Texture2D disc, rim, band;
        /// <summary>One straight brush stroke, left to right, for the charge's lane.</summary>
        public static Texture2D Band { get { Make(); return band; } }
        static readonly Texture2D[] glyphs = new Texture2D[Enum.GetValues(typeof(Glyph)).Length];

        /// <summary>The glyph of a mask's job: shield (tank), blade (physical), spark (magic).</summary>
        public static Glyph JobGlyph(Rules.MaskClimb.Job j) =>
            j == Rules.MaskClimb.Job.Tank ? Glyph.Shield : j == Rules.MaskClimb.Job.Physical ? Glyph.Blade : Glyph.Spark;

        public static float JobChipWidth(string text, float h) => text.Length > 0 ? h + 4 + text.Length * h * .42f : h + 2;

        /// <summary>A small mask chip, one grammar everywhere (the fight, the cards, the end, the room): a rounded tag in the
        /// mask's own block colour and rim, its job's glyph (shield, blade, spark), and `text` (a best size such as "x2", or
        /// nothing) after it; cream marks on the dark colours, the rim's ink on the light ones (Storm, Frost, Stone). Its top
        /// left at (x, y), `h` tall; returns the chip (its width set).</summary>
        public static UnityEngine.UIElements.VisualElement JobChip(UnityEngine.UIElements.VisualElement parent, float x, float y,
            int kind, string text, float h, float alpha = 1)
        {
            float g = h - 4, w = JobChipWidth(text, h);
            var job = Rules.MaskClimb.JobOf[kind];
            var fill = PaperPiece.Fill(kind);
            var rim = PaperPiece.Rim(kind);
            bool light = kind == Rules.MaskClimb.Storm || kind == Rules.MaskClimb.Frost || kind == Rules.MaskClimb.Stone;
            var markColour = light ? rim : Design.Hex(0xfff4dc);
            markColour.a = alpha;
            fill.a = alpha;
            rim.a = alpha;
            if (!ClimbSkin.Paper)
            {
                // The dark look: a small dark plate with the mask's colour in its mark and its edge.
                markColour = ClimbSkin.Of(kind);
                markColour.a = alpha;
                rim = new Color(markColour.r, markColour.g, markColour.b, .55f * alpha);
                fill = Design.Hex(0x0b0e15, .9f * alpha);
            }
            var c = Ui.Rect(parent, x, y, w, h, fill, ClimbSkin.Paper ? h * .32f : 3, ClimbSkin.Paper ? 1.5f : 1.2f, rim);
            c.pickingMode = UnityEngine.UIElements.PickingMode.Ignore;
            var mark = new UnityEngine.UIElements.VisualElement { pickingMode = UnityEngine.UIElements.PickingMode.Ignore };
            mark.style.position = UnityEngine.UIElements.Position.Absolute;
            mark.style.left = text.Length > 0 ? 3 : (w - g) * .5f - 1;
            mark.style.top = 1;
            mark.style.width = mark.style.height = g;
            mark.style.backgroundImage = new UnityEngine.UIElements.StyleBackground(Of(JobGlyph(job)));
            mark.style.unityBackgroundImageTintColor = markColour;
            c.Add(mark);
            if (text.Length > 0)
            {
                var l = Ui.Text(c, g + 4 + (w - g - 6) * .5f, h * .5f - 1, text, h * .7f, markColour, true, .5f, .5f);
                Fonts.Heavy(l);
                l.pickingMode = UnityEngine.UIElements.PickingMode.Ignore;
            }
            return c;
        }
        static Sprite ringThin, ringBold;

        public static Texture2D Disc { get { Make(); return disc; } }
        public static Texture2D Rim { get { Make(); return rim; } }
        public static Texture2D Of(Glyph g) { Make(); return glyphs[(int)g]; }
        public static Sprite RingThin { get { Make(); return ringThin; } }
        public static Sprite RingBold { get { Make(); return ringBold; } }

        static Task<Color32[][]> job;

        /// <summary>Start drawing on a worker thread (the title does it): drawing them all takes about 270 ms, which the town
        /// or a first fight would stand still for.</summary>
        public static void Prepare() { if (disc == null && job == null) job = Task.Run(DrawAll); }

        /// <summary>Make every picture, once: from what the worker drew, or drawn now; later calls do nothing.</summary>
        public static void Make()
        {
            if (disc != null) return;
            var drawn = job != null ? job.Result : DrawAll();
            job = null;
            const int R = 256;
            int marks = glyphs.Length;
            for (int i = 0; i < marks; i++) glyphs[i] = Picture(S, S, drawn[i], "climb glyph");
            rim = Picture(S, S, drawn[marks], "climb glyph");
            ringThin = Sprite.Create(Picture(R, R, drawn[marks + 1], "climb brush ring"), new Rect(0, 0, R, R), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            ringBold = Sprite.Create(Picture(R, R, drawn[marks + 2], "climb brush ring"), new Rect(0, 0, R, R), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            band = Picture(256, 48, drawn[marks + 3], "climb brush band");
            ringThin.name = "climb brush ring thin";
            ringBold.name = "climb brush ring bold";
            disc = Picture(S, S, drawn[marks + 4], "climb glyph");
        }

        const int S = 128;

        static Texture2D Picture(int w, int h, Color32[] px, string name)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave, name = name };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>The pixels of every picture (no Unity objects here: it runs on a worker): the glyphs by number, then the
        /// chip's rim, the two rings, the band, the disc.</summary>
        static Color32[][] DrawAll()
        {
            int marks = glyphs.Length;
            var all = new Color32[marks + 5][];
            // The chip: a hand-cut paper disc, its edge wandering a little.
            all[marks + 4] = Bake(S, p =>
            {
                float a = Mathf.Atan2(p.y, p.x);
                float r = .9f + .018f * Mathf.Sin(a * 5 + 1.3f) + .01f * Mathf.Sin(a * 11);
                return p.magnitude - r;
            });
            all[marks] = Bake(S, p =>
            {
                float a = Mathf.Atan2(p.y, p.x);
                float r = .9f + .018f * Mathf.Sin(a * 5 + 1.3f) + .01f * Mathf.Sin(a * 11);
                // An ink line just inside the edge, a little heavier at the bottom right like a pressed pen.
                float w = .055f + .025f * Mathf.Max(0, Mathf.Sin(a + 2.4f));
                return Mathf.Abs(p.magnitude - (r - w)) - w;
            });
            all[(int)Glyph.Flame] = Bake(S, Flame);
            all[(int)Glyph.Skull] = Bake(S, Skull);
            all[(int)Glyph.Snow] = Bake(S, Snow);
            all[(int)Glyph.Ice] = Bake(S, Ice);
            all[(int)Glyph.Thorn] = Bake(S, Thorn);
            all[(int)Glyph.Charge] = Bake(S, Charge);
            all[(int)Glyph.Shield] = Bake(S, Shield);
            all[(int)Glyph.Blade] = Bake(S, Blade);
            all[(int)Glyph.Spark] = Bake(S, Spark);
            all[(int)Glyph.Pair] = Bake(S, Pair);
            all[(int)Glyph.Mouse] = Bake(S, Mouse);
            all[(int)Glyph.Triple] = Bake(S, Triple);
            all[(int)Glyph.Bolt] = Bake(S, Bolt);
            all[marks + 1] = BrushRing(256, .075f, 3);
            all[marks + 2] = BrushRing(256, .13f, 7);
            all[marks + 3] = BrushBand(256, 48, 5);
            return all;
        }

        // --- Baking ---

        /// <summary>A white picture whose alpha is 1 inside the shape, with an edge about 1.4 texels soft.</summary>
        static Color32[] Bake(int size, Func<Vector2, float> sdf)
        {
            var px = new Color32[size * size];
            float texel = 2f / size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + .5f) * texel - 1, (y + .5f) * texel - 1);
                    float d = sdf(p) / texel;
                    byte a = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(.5f - d / 1.4f));
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            return px;
        }

        /// <summary>One brush stroke round a circle (an ensō): pressed on thick, thinning as it goes, its dry tail
        /// overlapping the start with the bristles showing; ragged at the edges.</summary>
        static Color32[] BrushRing(int size, float width, int seed)
        {
            var px = new Color32[size * size];
            float texel = 2f / size;
            const float R = .8f, Start = 1.9f, Sweep = 1.09f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + .5f) * texel - 1, (y + .5f) * texel - 1);
                    float r = p.magnitude;
                    float a0 = Mathf.Repeat(Mathf.Atan2(p.y, p.x) - Start, Mathf.PI * 2);
                    float alpha = 0;
                    for (int k = 0; k < 2; k++)
                    {
                        float s = (a0 + k * Mathf.PI * 2) / (Mathf.PI * 2 * Sweep);
                        if (s > 1) continue;
                        // Thick where the brush lands, thinner toward the tail; the line wanders a little.
                        float w = width * (.75f + .25f * Mathf.SmoothStep(0, .06f, s)) * (1 - .55f * Mathf.Pow(s, 1.6f));
                        float rough = Mathf.PerlinNoise(s * 60 + seed, seed * 1.7f) - .5f;
                        w *= 1 + .22f * rough;
                        float rc = R * (1 + .018f * Mathf.Sin(s * 11 + seed) + .008f * Mathf.Sin(s * 31));
                        float d = (Mathf.Abs(r - rc) - w) / texel;
                        float a = Mathf.Clamp01(.5f - d / 1.4f);
                        // Soft ends along the stroke: a rounded press at the start, a lift at the tail.
                        float along = s * Mathf.PI * 2 * Sweep * R / texel;
                        float tail = (1 - s) * Mathf.PI * 2 * Sweep * R / texel;
                        a *= Mathf.Clamp01(along / 3) * Mathf.Clamp01(tail / 10);
                        // Dry brush: bristle lines along the stroke open up toward the tail.
                        float across = (r - rc) / Mathf.Max(1e-4f, w);
                        float bristle = Mathf.PerlinNoise(across * 7.5f + seed * 3.1f, s * 3);
                        float dry = Mathf.SmoothStep(.45f, 1, s) * .75f;
                        a *= Mathf.Lerp(1, Mathf.SmoothStep(dry - .12f, dry + .12f, bristle), Mathf.Clamp01(dry * 2));
                        alpha = Mathf.Max(alpha, a);
                    }
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * alpha));
                }
            return px;
        }

        /// <summary>A straight stroke across the picture: a firm press on the left, ragged sides, dry bristles at the right
        /// end.</summary>
        static Color32[] BrushBand(int w, int h, int seed)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float s = (x + .5f) / w, v = (y + .5f) / h * 2 - 1;
                    float half = .72f * (1 + .12f * (Mathf.PerlinNoise(s * 14 + seed, 0) - .5f)) * (1 - .25f * s * s);
                    float d = (Mathf.Abs(v - .06f * Mathf.Sin(s * 5 + seed)) - half) * h * .5f;
                    float a = Mathf.Clamp01(.5f - d / 1.4f);
                    a *= Mathf.Clamp01((x + .5f) / 4) * Mathf.Clamp01((w - x - .5f) / 10);
                    float bristle = Mathf.PerlinNoise(v * 6 + seed, s * 4);
                    float dry = Mathf.SmoothStep(.7f, 1, s) * .7f;
                    a *= Mathf.Lerp(1, Mathf.SmoothStep(dry - .12f, dry + .12f, bristle), Mathf.Clamp01(dry * 2));
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * a));
                }
            return px;
        }

        // --- Shapes ---

        static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        static float Capsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }

        static float Box(Vector2 p, Vector2 c, Vector2 half, float round)
        {
            var d = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(round, round);
            return new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0) - round;
        }

        /// <summary>A rhombus with half diagonals b (iq's sdRhombus).</summary>
        static float Rhombus(Vector2 p, Vector2 b)
        {
            p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            float ndot(Vector2 u, Vector2 v) => u.x * v.x - u.y * v.y;
            float h = Mathf.Clamp(ndot(b - 2 * p, b) / Vector2.Dot(b, b), -1, 1);
            float d = (p - .5f * b * new Vector2(1 - h, 1 + h)).magnitude;
            return d * Mathf.Sign(p.x * b.y + p.y * b.x - b.x * b.y);
        }

        static Vector2 Turn(Vector2 p, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(c * p.x + s * p.y, -s * p.x + c * p.y);
        }

        static float Teardrop(Vector2 p, float bottom, float round, float top, float curl)
        {
            // A round base of radius `round` centred `bottom + round`, narrowing to a curled point at `top`.
            float cy = bottom + round;
            if (p.y <= cy) return Circle(p, new Vector2(0, cy), round);
            float s = Mathf.Clamp01((p.y - cy) / (top - cy));
            float w = round * Mathf.Pow(1 - s, 1.35f);
            float off = curl * s * s;
            float d = Mathf.Abs(p.x - off) - w;
            return p.y > top ? Mathf.Max(d, p.y - top) : d * .85f;
        }

        static float Flame(Vector2 p)
        {
            float outer = Teardrop(p, -.86f, .6f, .9f, .18f);
            // Two side tongues licking up, and a small inner tongue cut out, so it reads as fire and not a drop.
            outer = Mathf.Min(outer, Teardrop(Turn(p - new Vector2(-.42f, -.2f), 22), -.4f, .2f, .42f, -.05f));
            outer = Mathf.Min(outer, Teardrop(Turn(p - new Vector2(.44f, -.28f), -20), -.35f, .17f, .34f, .05f));
            float inner = Teardrop(new Vector2(p.x + .02f, p.y), -.6f, .16f, .05f, -.06f);
            return Mathf.Max(outer, -inner);
        }

        static float Skull(Vector2 p)
        {
            float head = Circle(p, new Vector2(0, .14f), .62f);
            float jaw = Box(p, new Vector2(0, -.45f), new Vector2(.36f, .26f), .1f);
            float d = Mathf.Min(head, jaw);
            d = Mathf.Max(d, -Circle(p, new Vector2(-.25f, .08f), .17f));
            d = Mathf.Max(d, -Circle(p, new Vector2(.25f, .08f), .17f));
            d = Mathf.Max(d, -Rhombus(p - new Vector2(0, -.2f), new Vector2(.07f, .1f)));
            for (int i = -1; i <= 1; i += 2) d = Mathf.Max(d, -Capsule(p, new Vector2(i * .12f, -.7f), new Vector2(i * .12f, -.42f), .035f));
            return d;
        }

        static float Snow(Vector2 p)
        {
            float d = Circle(p, Vector2.zero, .16f);
            for (int arm = 0; arm < 6; arm++)
            {
                float ang = arm * 60 + 90;
                var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                d = Mathf.Min(d, Capsule(p, Vector2.zero, dir * .82f, .075f));
                var mid = dir * .48f;
                foreach (int side in new[] { -1, 1 })
                {
                    float b = (ang + side * 50) * Mathf.Deg2Rad;
                    d = Mathf.Min(d, Capsule(p, mid, mid + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * .26f, .06f));
                }
            }
            return d;
        }

        static float Ice(Vector2 p)
        {
            // A cluster of three ice shards, filling the chip: the frozen mark, heavier than the snowflake.
            float d = Rhombus(p - new Vector2(0, .02f), new Vector2(.3f, .9f));
            d = Mathf.Min(d, Rhombus(Turn(p - new Vector2(-.42f, -.22f), -34), new Vector2(.2f, .58f)));
            d = Mathf.Min(d, Rhombus(Turn(p - new Vector2(.42f, -.22f), 34), new Vector2(.2f, .58f)));
            // A crack of light down the big one.
            return Mathf.Max(d, -Capsule(p, new Vector2(-.04f, .45f), new Vector2(.05f, -.3f), .035f));
        }

        static float Thorn(Vector2 p)
        {
            var a = new Vector2(-.5f, -.78f);
            var b = new Vector2(.42f, .7f);
            float d = Capsule(p, a, b, .11f);
            var along = (b - a).normalized;
            var normal = new Vector2(-along.y, along.x);
            // Thorns along the stem, alternating sides, pointing up and out: broad at the stem, sharp at the tip.
            for (int i = 0; i < 4; i++)
            {
                float t = .14f + i * .22f;
                int side = i % 2 == 0 ? 1 : -1;
                var at = a + (b - a) * t;
                var tip = (normal * side * .9f + along * .55f).normalized;
                var mid = at + tip * .2f;
                float ang = Mathf.Atan2(-tip.x, tip.y) * Mathf.Rad2Deg;
                d = Mathf.Min(d, Rhombus(Turn(p - mid, ang), new Vector2(.13f, .27f)));
            }
            // A leaf at the top.
            d = Mathf.Min(d, Rhombus(Turn(p - b - new Vector2(-.16f, .1f), -55), new Vector2(.16f, .3f)) - .02f);
            return d;
        }

        static float Charge(Vector2 p)
        {
            // Two chevrons pointing on: a monster coming at a run.
            float d = 9;
            foreach (float x in new[] { -.32f, .22f })
            {
                d = Mathf.Min(d, Capsule(p, new Vector2(x - .22f, .52f), new Vector2(x + .24f, 0), .13f));
                d = Mathf.Min(d, Capsule(p, new Vector2(x + .24f, 0), new Vector2(x - .22f, -.52f), .13f));
            }
            return d;
        }

        static float Shield(Vector2 p)
        {
            // A heater shield: a flat top, its sides curving in to a point; a groove down the middle.
            float d = Box(p, new Vector2(0, .06f), new Vector2(.68f, .86f), .1f);
            d = Mathf.Max(d, Mathf.Max(Circle(p, new Vector2(.75f, .45f), 1.45f), Circle(p, new Vector2(-.75f, .45f), 1.45f)));
            return Mathf.Max(d, -Capsule(p, new Vector2(0, .66f), new Vector2(0, -.5f), .07f));
        }

        static float Blade(Vector2 p)
        {
            // A sword pointing up and right: a pointed blade, the cross guard, the grip and its pommel.
            var q = Turn(p, -45);
            float d = Mathf.Min(Rhombus(q - new Vector2(0, .32f), new Vector2(.16f, .64f)), Box(q, new Vector2(0, .1f), new Vector2(.15f, .42f), .02f));
            d = Mathf.Min(d, Box(q, new Vector2(0, -.36f), new Vector2(.42f, .08f), .05f));
            d = Mathf.Min(d, Box(q, new Vector2(0, -.6f), new Vector2(.08f, .2f), .03f));
            return Mathf.Min(d, Circle(q, new Vector2(0, -.84f), .11f));
        }

        static float Pair(Vector2 p)
        {
            // Two square blocks side by side, joined by a band into one piece, each with a window like the row's pieces.
            float a = Box(p, new Vector2(-.45f, 0), new Vector2(.4f, .4f), .1f);
            float b = Box(p, new Vector2(.45f, 0), new Vector2(.4f, .4f), .1f);
            float d = Mathf.Min(Mathf.Min(a, b), Box(p, Vector2.zero, new Vector2(.2f, .2f), .03f));
            d = Mathf.Max(d, -Box(p, new Vector2(-.45f, 0), new Vector2(.17f, .17f), .05f));
            return Mathf.Max(d, -Box(p, new Vector2(.45f, 0), new Vector2(.17f, .17f), .05f));
        }

        static float Triple(Vector2 p)
        {
            // Three square blocks in a row, joined by bands into one piece, each with a window: the Pair's grammar, one more.
            float d = 9;
            for (int i = -1; i <= 1; i++) d = Mathf.Min(d, Box(p, new Vector2(i * .62f, 0), new Vector2(.28f, .3f), .07f));
            d = Mathf.Min(d, Box(p, Vector2.zero, new Vector2(.6f, .14f), .03f));
            for (int i = -1; i <= 1; i++) d = Mathf.Max(d, -Box(p, new Vector2(i * .62f, 0), new Vector2(.12f, .13f), .04f));
            return d;
        }

        static float Bolt(Vector2 p)
        {
            // A lightning bolt: a thick zigzag from the top right to a point at the bottom left.
            var a = new Vector2(.34f, .9f);
            var b = new Vector2(-.18f, .08f);
            var c = new Vector2(.22f, .04f);
            var d = new Vector2(-.3f, -.9f);
            float s = Mathf.Min(Capsule(p, a, b, .15f), Capsule(p, b, c, .13f));
            return Mathf.Min(s, Capsule(p, c, d, .1f));
        }

        static float Mouse(Vector2 p)
        {
            // A mouse seen from above: its outline, the line between its buttons, and the right button filled in.
            float body = Box(p, Vector2.zero, new Vector2(.56f, .86f), .5f);
            float d = Mathf.Abs(body) - .085f;
            d = Mathf.Min(d, Capsule(p, new Vector2(0, .1f), new Vector2(0, .8f), .06f));
            d = Mathf.Min(d, Capsule(p, new Vector2(-.5f, .1f), new Vector2(.5f, .1f), .06f));
            float right = Mathf.Max(body, Mathf.Max(-(p.x - .02f), -(p.y - .08f)));
            return Mathf.Min(d, right);
        }

        static float Spark(Vector2 p)
        {
            // A four-point star, a small one twinkling at its top right.
            var c = p + new Vector2(.1f, .1f);
            float d = Mathf.Min(Rhombus(c, new Vector2(.24f, .82f)), Rhombus(c, new Vector2(.82f, .24f)));
            var s = p - new Vector2(.6f, .6f);
            return Mathf.Min(d, Mathf.Min(Rhombus(s, new Vector2(.09f, .3f)), Rhombus(s, new Vector2(.3f, .09f))));
        }
    }
}
