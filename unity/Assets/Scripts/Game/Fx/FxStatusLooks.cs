using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// Statuses shown on the body for as long as they last (the battle's chips say which; this shows it): Burn keeps
    /// flat flames and a thread of smoke on the fighter, Poison bubbles, Spores drift, Bleed drips, Chill and Freeze
    /// shed frost, Shock crackles, Blind clouds the head, Stun circles it with stars; buffs rise in their color (War Cry
    /// streaks, Regen pluses, hides glint). Flat shapes like the rest of the battle's effects, no soft glows. At most two
    /// looks per fighter, harmful ones first, so a pile of wards doesn't turn to mush. Off in the cheat menu brings back
    /// the chips alone.
    /// </summary>
    public static partial class Fx
    {
        /// <summary>The cheat menu's switch (until reload): off = statuses show only as chips, like before.</summary>
        public static bool StatusLooksOn = true;

        /// <summary>Which Burn look (a testing knob): 0 flame tongues with embers and smoke, 1 cut-paper flames.</summary>
        public static int BurnStyle;

        /// <summary>Which War Cry look (a testing knob): 0 rising chevrons, 1 a cut-paper sunburst behind the fighter.</summary>
        public static int WarCryStyle;

        /// <summary>How often the cut-paper looks change pose (a held pose per beat, like stop motion).</summary>
        public static float PaperBeatsPerSecond = 7;

        /// <summary>The pale edge round a paper cutout, and the shadow it casts.</summary>
        const long PaperRim = 0xfff3dc, PaperShadow = 0x2a140c;

        static Sprite flameSprite, bubbleSprite, dotSprite, boltSprite;
        static Sprite[] paperFlames;
        static Vector2 paperFlameOffset;
        static readonly Dictionary<long, Sprite> paperSuns = new Dictionary<long, Sprite>();

        /// <summary>The layers of a cut-paper flame, outer to core: red, orange, yellow (each the one before, smaller).</summary>
        static readonly long[] PaperFlameFills = { 0xd9432a, 0xf4892c, 0xffd451 };
        static readonly float[] PaperFlameSizes = { 1, 0.7f, 0.42f };
        const int PaperFlameLayers = 3;

        /// <summary>
        /// A flame tongue: round at the bottom (a circle at cx, cy, radius r), narrowing to a point `height` above its
        /// middle, the point curling `lean` (a share of the height) to one side.
        /// </summary>
        static Func<float, float, bool> Tongue(float cx, float cy, float r, float height, float lean) => (x, y) =>
        {
            if (y >= cy) return (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
            var t = (cy - y) / height;
            if (t > 1) return false;
            var mid = cx + lean * height * t * t;
            var half = r * Mathf.Sqrt(1 - t) * (1 - 0.3f * t);
            return Mathf.Abs(x - mid) <= half;
        };

        /// <summary>A whole flame in a 60 x 110 box, its base at (30, 104): a tall middle tongue and two shorter ones curling out.</summary>
        static readonly Func<float, float, bool> FlameShape = (x, y) =>
            Tongue(30, 78, 21, 72, 0.05f)(x, y) || Tongue(18, 86, 13, 50, -0.3f)(x, y) || Tongue(42, 84, 14, 56, 0.26f)(x, y);

        /// <summary>`inside` shrunk by r px all round (a cutout's face inside its pale edge).</summary>
        static Func<float, float, bool> Eroded(Func<float, float, bool> inside, float r)
        {
            var d = r * 0.7071f;
            return (x, y) => inside(x, y) && inside(x - r, y) && inside(x + r, y) && inside(x, y - r) && inside(x, y + r)
                && inside(x - d, y - d) && inside(x + d, y - d) && inside(x - d, y + d) && inside(x + d, y + d);
        }

        /// <summary>A shape cut from colored paper: a pale edge, the color inside it, a soft shadow down and to the right.</summary>
        static void PaperCutout(Canvas c, Func<float, float, bool> shape, long fill)
        {
            c.Fill(Inside(c.D, (x, y) => shape(x - 2.5f, y - 2.5f)), PaperShadow, 0.28f);
            c.Fill(Inside(c.D, shape), PaperRim, 1);
            c.Fill(Inside(c.D, Eroded(shape, 1.8f)), fill, 1);
        }

        /// <summary>One layer of a cut-paper flame (0 red outer, 1 orange, 2 yellow core), drawn the first time.</summary>
        static Sprite PaperFlame(int layer)
        {
            if (paperFlames == null) paperFlames = new Sprite[PaperFlameLayers];
            if (paperFlames[layer] != null) return paperFlames[layer];
            var c = new Canvas(-4, -4, 66, 114);
            var s = PaperFlameSizes[layer];
            PaperCutout(c, (x, y) => FlameShape(30 + (x - 30) / s, 104 + (y - 104) / s), PaperFlameFills[layer]);
            paperFlameOffset = c.Center - new Vector2(30, 104);
            return paperFlames[layer] = c.ToSprite("fx_paper_flame" + layer);
        }

        /// <summary>A cut-paper sunburst: 16 rays round a middle, the long ones in `color`, the short ones lighter. Radius 60.</summary>
        static Sprite PaperSun(long color)
        {
            if (paperSuns.TryGetValue(color, out var s) && s != null) return s;
            const float inner = 18, sector = Mathf.PI * 2 / 16;
            Func<bool, Func<float, float, bool>> rays = longOnes => (x, y) =>
            {
                float dx = x - 64, dy = y - 64, r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r < inner) return longOnes;
                var a = Mathf.Atan2(dy, dx);
                var i = Mathf.RoundToInt(a / sector);
                var isLong = ((i % 2) + 2) % 2 == 0;
                if (isLong != longOnes) return false;
                var tip = isLong ? 60f : 44f;
                if (r > tip) return false;
                return Mathf.Abs(a - i * sector) <= sector * 0.5f * (tip - r) / (tip - inner);
            };
            var c = new Canvas(0, 0, 128, 128);
            PaperCutout(c, rays(false), Lighter(color));
            PaperCutout(c, rays(true), color);
            return paperSuns[color] = c.ToSprite("fx_paper_sun");
        }

        static long Lighter(long c)
        {
            long r = (c >> 16) & 0xff, g = (c >> 8) & 0xff, b = c & 0xff;
            return ((r + (255 - r) * 45 / 100) << 16) | ((g + (255 - g) * 45 / 100) << 8) | (b + (255 - b) * 45 / 100);
        }

        /// <summary>A little lightning bolt (the zigzag sign), white (tinted when drawn).</summary>
        static Sprite BoltSprite()
        {
            if (boltSprite != null) return boltSprite;
            var c = new Canvas(0, 0, 14, 26);
            c.Fill(Inside(c.D, Poly(7, 0, 13, 0, 9, 10, 13, 10, 3, 26, 6, 14, 1, 14)), 0xffffff, 1);
            return boltSprite = c.ToSprite("fx_bolt");
        }

        /// <summary>A flame tongue: a teardrop pointing up, white (tinted when drawn), drawn the first time.</summary>
        static Sprite FlameSprite()
        {
            if (flameSprite != null) return flameSprite;
            var c = new Canvas(0, 0, 16, 28);
            c.Fill(Inside(c.D, Poly(8, 0, 10.5f, 6, 13.5f, 12, 15, 18, 14, 23, 11, 26.5f, 8, 27.5f, 5, 26.5f, 2, 23, 1, 18, 2.5f, 13, 5, 9, 6.5f, 5)), 0xffffff, 1);
            return flameSprite = c.ToSprite("fx_flame");
        }

        /// <summary>A bubble: a thick ring with a fleck of shine, all white (tinted when drawn).</summary>
        static Sprite BubbleSprite()
        {
            if (bubbleSprite != null) return bubbleSprite;
            var c = new Canvas(0, 0, 18, 18);
            c.Fill(Annulus(9, 9, 5.6f, 8.6f, c.D), 0xffffff, 1);
            c.Fill(Disc(6.4f, 6.4f, 1.6f, c.D), 0xffffff, 1);
            return bubbleSprite = c.ToSprite("fx_bubble");
        }

        /// <summary>A small hard dot (spores, the specks of Blind).</summary>
        static Sprite DotSprite()
        {
            if (dotSprite != null) return dotSprite;
            var c = new Canvas(0, 0, 10, 10);
            c.Fill(Disc(5, 5, 4, c.D), 0xffffff, 1);
            return dotSprite = c.ToSprite("fx_dot");
        }

        /// <summary>Fades in over the first `inT` of a life and out over the last `outT`, at most `max`.</summary>
        static Func<float, float, float> InOut(float max, float inT, float outT) =>
            (t, _) => max * Mathf.Min(1, Mathf.Min(t / inT, (1 - t) / outT));

        /// <summary>
        /// The looks of every status on the two fighters. Sync with the statuses shown after every change; Follow every
        /// frame with where each fighter stands; Clear a fighter that is gone (it stays clear for the rest of the fight).
        /// </summary>
        public sealed class StatusLooks
        {
            public const int MaxPerFighter = 2;

            sealed class Look
            {
                public string Id;
                public readonly List<Flow> Flows = new List<Flow>();
                /// <summary>Stun's stars, circling the head (moved by Follow).</summary>
                public SpriteRenderer[] Stars;
                public float Top;
                /// <summary>How big the look is drawn: 1 on a body the hero's size, smaller on a small one (a rat, a pixie).</summary>
                public float Scale = 1;
                /// <summary>Cut-paper pieces pinned to the body (moved and posed by Follow).</summary>
                public readonly List<Piece> Pieces = new List<Piece>();
                public int Facing = 1;
                public float Born;
                public int Beat = -1;
                /// <summary>The look drawn round the fighter's own outline (a shader), if it has one.</summary>
                public Outline Edge;
            }

            /// <summary>
            /// A look drawn round the fighter's own outline by Fx/StatusOutline.shader: a copy of its body picture just
            /// behind it (same sprite, same bend), grown so the edge or the flames have room. Re-pinned when the body
            /// picture changes (key poses); it hides while the body does.
            /// </summary>
            sealed class Outline
            {
                public SpriteRenderer R;
                public SpriteRenderer On;
                public int Mode;
                public float Width, Reach;
                public Color Fill;
            }

            /// <summary>
            /// A cut-paper piece of a look: held at a spot on the body (relative to the feet, facing right, at full size),
            /// standing on its pivot, taking a new pose every beat (a flame flickers by flipping, leaning and stretching; a
            /// sunburst turns a notch). Drawn just behind or just in front of its fighter.
            /// </summary>
            sealed class Piece
            {
                public Transform Holder;
                public SpriteRenderer R;
                public float Bx, By, Sx, Sy, Wobble;
                public bool Behind, Spin;
                /// <summary>Its layer in a stack (0 the back one): drawn in this order.</summary>
                public int Layer;
                public float Angle, Kx = 1, Ky = 1;
                public bool Flip;
            }

            readonly Transform parent;
            readonly Dictionary<string, List<Look>> looks = new Dictionary<string, List<Look>>();
            readonly HashSet<string> gone = new HashSet<string>();
            float clock;

            public StatusLooks(Transform parent) => this.parent = parent;

            /// <summary>
            /// The looks `side` should show for its statuses (id, harmful, color), in the order shown: harmful first,
            /// then helpful, the first MaxPerFighter that have a look. Standing at (x, feetY), body w x h, facing 1 = right.
            /// </summary>
            public void Sync(string side, IList<(string id, bool harmful, long color)> statuses, float x, float feetY, float w, float h, int facing,
                Figure fig = null)
            {
                if (!looks.TryGetValue(side, out var now)) looks[side] = now = new List<Look>();
                var want = new List<(string id, bool harmful, long color)>();
                if (StatusLooksOn && !gone.Contains(side))
                {
                    // A lost turn (Stun, Freeze) always shows; then the other harmful ones, then the helpful ones.
                    foreach (var s in statuses)
                        if (LosesTurn(s.id) && want.Count < MaxPerFighter) want.Add(s);
                    foreach (var s in statuses)
                        if (s.harmful && !LosesTurn(s.id) && HasLook(s.id, true) && want.Count < MaxPerFighter) want.Add(s);
                    foreach (var s in statuses)
                        if (!s.harmful && HasLook(s.id, false) && want.Count < MaxPerFighter) want.Add(s);
                }
                for (int i = now.Count - 1; i >= 0; i--)
                {
                    if (want.Exists(s => s.id == now[i].Id)) continue;
                    Stop(now[i]);
                    now.RemoveAt(i);
                }
                foreach (var s in want)
                {
                    if (now.Exists(l => l.Id == s.id)) continue;
                    now.Add(Start(s.id, s.harmful, s.color, x, feetY, w, h, facing, fig));
                }
            }

            /// <summary>
            /// Moves `side`'s looks with its fighter (feet at x, feetY; `order` its sorting order, so paper pieces go just
            /// behind or in front of it). Call once a frame.
            /// </summary>
            public void Follow(string side, float x, float feetY, Figure fig = null)
            {
                if (!looks.TryGetValue(side, out var now)) return;
                int? order = fig != null ? fig.Order : (int?)null;
                foreach (var l in now)
                {
                    foreach (var f in l.Flows) f.SetPosition(x, feetY);
                    if (l.Pieces.Count > 0) Pose(l, x, feetY, order);
                    if (l.Edge != null) Trace(l, fig);
                    if (l.Stars == null) continue;
                    for (int i = 0; i < l.Stars.Length; i++)
                    {
                        var star = l.Stars[i];
                        if (star == null) continue;
                        var a = clock * 4.2f + i / (float)l.Stars.Length * Mathf.PI * 2;
                        star.transform.localPosition = P(x + Mathf.Cos(a) * 46 * l.Scale, feetY + l.Top - 4 + Mathf.Sin(a) * 12 * l.Scale);
                        // Nearer (lower on the ring) is bigger.
                        var s = Mathf.Lerp(0.75f, 1.15f, (Mathf.Sin(a) + 1) / 2) * Mathf.Max(0.7f, l.Scale);
                        ScaleTo(star, s, s);
                    }
                }
            }

            /// <summary>Moves the stars' clock on (game time, so hit-stops and x2 speed reach it). Once a frame.</summary>
            public void Step() => clock += Time.deltaTime * Anim.TimeScale * Anim.Speed;

            /// <summary>Takes `side`'s looks off for good (it was defeated, or the fight is over).</summary>
            public void Clear(string side)
            {
                gone.Add(side);
                if (!looks.TryGetValue(side, out var now)) return;
                foreach (var l in now) Stop(l);
                now.Clear();
            }

            static void Stop(Look l)
            {
                foreach (var f in l.Flows) f?.Stop();
                if (l.Stars != null)
                    foreach (var s in l.Stars)
                        Kill(s);
                // Paper pieces fold down onto their pivots and go.
                foreach (var p in l.Pieces)
                {
                    var h = p.Holder;
                    if (h == null) continue;
                    var s0 = h.localScale;
                    Tw(150, CubicIn, t =>
                    {
                        if (h != null) h.localScale = new Vector3(s0.x * (1 - 0.3f * t), s0.y * (1 - t), 1);
                    }, () =>
                    {
                        if (h != null) UnityEngine.Object.Destroy(h.gameObject);
                    });
                }
                l.Pieces.Clear();
                if (l.Edge != null && l.Edge.R != null) UnityEngine.Object.Destroy(l.Edge.R.gameObject);
                l.Edge = null;
            }

            static Shader outlineShader;
            static Material outlineMaterial;
            static readonly MaterialPropertyBlock outlineBlock = new MaterialPropertyBlock();

            /// <summary>Starts a look round the fighter's outline (mode 0 edge, 1 flames); none if the shader is missing.</summary>
            void AddOutline(Look l, int mode, Color fill, float width, float reach)
            {
                if (outlineMaterial == null)
                {
                    if (outlineShader == null) outlineShader = Resources.Load<Shader>("Fx/StatusOutline");
                    if (outlineShader == null || !outlineShader.isSupported) return;
                    outlineMaterial = new Material(outlineShader) { name = "status outline", hideFlags = HideFlags.DontSave };
                }
                var go = new GameObject(mode == 0 ? "status edge" : "status flames");
                var r = go.AddComponent<SpriteRenderer>();
                r.sharedMaterial = outlineMaterial;
                r.enabled = false;
                l.Edge = new Outline { R = r, Mode = mode, Fill = fill, Width = width, Reach = reach };
            }

            /// <summary>Keeps `l`'s outline look on the fighter's current body picture, posed and bent like it.</summary>
            void Trace(Look l, Figure fig)
            {
                var o = l.Edge;
                if (o.R == null) return;
                var body = fig != null ? fig.Body : null;
                var sprite = body != null ? body.sprite : null;
                if (sprite == null || sprite.texture == null)
                {
                    o.R.enabled = false;
                    return;
                }
                if (o.On != body)
                {
                    o.R.transform.SetParent(body.transform, false);
                    o.R.transform.localPosition = Vector3.zero;
                    o.R.transform.localRotation = Quaternion.identity;
                    o.R.transform.localScale = Vector3.one;
                    o.On = body;
                }
                o.R.sprite = sprite;
                o.R.flipX = body.flipX;
                o.R.flipY = body.flipY;
                // Just behind the body and whatever it holds behind it; an edge in front of flames.
                o.R.sortingOrder = body.sortingOrder - 6 - o.Mode;
                o.R.color = new Color(1, 1, 1, body.color.a);
                o.R.enabled = body.enabled && body.gameObject.activeInHierarchy;
                if (!o.R.enabled) return;
                // The picture in uv, and one design px on screen in uv (the body's own scale counted).
                var tex = sprite.texture;
                var rect = sprite.textureRect;
                var scale = body.transform.lossyScale;
                var root = parent != null ? parent.lossyScale : Vector3.one;
                float sx = Mathf.Abs(scale.x / Mathf.Max(1e-5f, Mathf.Abs(root.x))), sy = Mathf.Abs(scale.y / Mathf.Max(1e-5f, Mathf.Abs(root.y)));
                var ppu = sprite.pixelsPerUnit;
                float wPx = rect.width / ppu * Design.PixelsPerUnit * sx, hPx = rect.height / ppu * Design.PixelsPerUnit * sy;
                var t = Mathf.Clamp01((clock - l.Born) / 0.18f);
                var grow = 1 - (1 - t) * (1 - t) * (1 - t);
                var beat = Mathf.FloorToInt(clock * PaperBeatsPerSecond);
                // Room round the picture: the most the look reaches past it, over the picture's half width and its height.
                var room = o.Mode == 0 ? o.Width + 2 : o.Reach + 4;
                var g = 1 + Mathf.Max(room / Mathf.Max(8, wPx * 0.5f), room / Mathf.Max(8, hPx));
                body.GetPropertyBlock(outlineBlock);
                outlineBlock.SetVector("_UvRect", new Vector4(rect.xMin / tex.width, rect.yMin / tex.height, rect.xMax / tex.width, rect.yMax / tex.height));
                outlineBlock.SetVector("_PivotUv", new Vector4((rect.x + sprite.pivot.x) / tex.width, (rect.y + sprite.pivot.y) / tex.height, 0, 0));
                outlineBlock.SetVector("_Px", new Vector4(rect.width / tex.width / Mathf.Max(1, wPx), rect.height / tex.height / Mathf.Max(1, hPx), 0, 0));
                outlineBlock.SetFloat("_Grow", g);
                outlineBlock.SetFloat("_Mode", o.Mode);
                // The edge breathes a little each beat; both pop out at the start.
                outlineBlock.SetFloat("_Width", o.Width * grow * (beat % 2 == 0 ? 1 : 1.12f));
                outlineBlock.SetFloat("_Reach", o.Reach * grow);
                outlineBlock.SetFloat("_Beat", beat);
                outlineBlock.SetColor("_FillColor", o.Fill);
                outlineBlock.SetColor("_RimColor", Design.Hex(PaperRim));
                outlineBlock.SetTexture("_MainTex", tex);
                o.R.SetPropertyBlock(outlineBlock);
            }

            /// <summary>Places and poses `l`'s paper pieces on the fighter: a new pose each beat, popping up at the start.</summary>
            void Pose(Look l, float x, float feetY, int? order)
            {
                var beat = Mathf.FloorToInt(clock * PaperBeatsPerSecond);
                var newBeat = beat != l.Beat;
                l.Beat = beat;
                var t = Mathf.Clamp01((clock - l.Born) / 0.18f);
                var grow = 1 - (1 - t) * (1 - t) * (1 - t);
                foreach (var p in l.Pieces)
                {
                    if (p.Holder == null) continue;
                    if (newBeat)
                    {
                        if (p.Spin)
                        {
                            // A notch round each beat, breathing out and in.
                            p.Angle = beat * 3.5f % 360;
                            p.Kx = p.Ky = beat % 2 == 0 ? 1 : 1.035f;
                        }
                        else if (Random.value < 0.65f)
                        {
                            p.Flip = Random.value < 0.5f;
                            p.Angle = Random.Range(-1f, 1f) * p.Wobble;
                            p.Kx = Random.Range(0.92f, 1.06f);
                            p.Ky = Random.Range(0.86f, 1.1f);
                        }
                    }
                    p.Holder.localPosition = P(x + p.Bx * l.Scale * l.Facing, feetY + p.By * l.Scale);
                    p.Holder.localRotation = Quaternion.Euler(0, 0, -p.Angle * l.Facing);
                    var sx = p.Sx * p.Kx * l.Scale * l.Facing * (p.Flip ? -1 : 1) * grow;
                    p.Holder.localScale = new Vector3(sx, p.Sy * p.Ky * l.Scale * grow, 1);
                    // Behind: layers just under the fighter (the back one lowest); in front: just over it.
                    if (p.R != null)
                        p.R.sortingOrder = order.HasValue
                            ? p.Behind ? order.Value - 3 + p.Layer : order.Value + 1 + p.Layer
                            : (p.Behind ? OrderFx - 4 : OrderFx) + p.Layer;
                }
            }

            /// <summary>Pins a paper piece on `l` (see Piece): `offset` is where the sprite's middle sits from its pivot.</summary>
            void AddPiece(Look l, Sprite sprite, Vector2 offset, float bx, float by, float sx, float sy, bool behind, float wobble, bool spin = false,
                int layer = 0)
            {
                var root = Root(parent);
                if (root == null || sprite == null) return;
                var holder = Holder(root, 0, 0, "status look piece");
                holder.localScale = Vector3.zero;
                var r = Img(holder, sprite, offset.x, offset.y, 0xffffff, 1, behind ? OrderFx - 3 : OrderFx, false);
                l.Pieces.Add(new Piece { Holder = holder, R = r, Bx = bx, By = by, Sx = sx, Sy = sy, Behind = behind, Wobble = wobble, Spin = spin, Layer = layer });
            }

            /// <summary>
            /// Burn in cut paper: one wide flame behind the body, licking out round its sides and over the shoulders, and a
            /// small one in front at the hip; each three layers (red, orange, yellow) that flicker on their own.
            /// </summary>
            void PaperFire(Look l, float w, float h)
            {
                // Behind: one rising past each shoulder. In front: a small one at the hip.
                void Flame(float bx, float by, float height, bool behind, float wobble)
                {
                    var s = height / 110;
                    for (int i = 0; i < PaperFlameLayers; i++)
                        AddPiece(l, PaperFlame(i), paperFlameOffset, bx, by, s, s, behind, wobble, false, i);
                }
                Flame(-w * 0.3f, -h * 0.42f, h * 0.55f, true, 5);
                Flame(w * 0.28f, -h * 0.5f, h * 0.48f, true, 5);
                Flame(-w * 0.08f, -h * 0.2f, h * 0.36f, false, 7);
            }

            static bool LosesTurn(string id) => id == "stun" || id == "freeze";

            /// <summary>Whether a status has a look (the rest show only as chips): all but Thawed.</summary>
            static bool HasLook(string id, bool harmful) => id != "thawed";

            Look Start(string id, bool harmful, long color, float x, float feetY, float w, float h, int facing, Figure fig)
            {
                // A small body gets a smaller look: the streams are drawn scaled down from the feet, so the shapes are laid out
                // on the body as it would be at full size.
                var k = Mathf.Clamp(h / 200f, 0.55f, 1);
                var l = new Look { Id = id, Top = -h, Scale = k, Facing = facing >= 0 ? 1 : -1, Born = clock };
                w /= k;
                h /= k;
                void Add(Sprite sprite, Emit e, float prewarmMs = 0)
                {
                    var f = StreamOf(sprite, e, x, feetY, prewarmMs, k);
                    if (f != null) l.Flows.Add(f);
                }
                // The body, relative to the feet: the middle three fifths of its width, from the knees to the shoulders.
                var body = new Rect(-w * 0.3f, -h * 0.85f, w * 0.6f, h * 0.65f);
                switch (id)
                {
                    case "burn":
                    {
                        if (BurnStyle == 2 && fig != null)
                        {
                            AddOutline(l, 1, Color.white, 0, 46 * k);
                            if (l.Edge != null) break;
                        }
                        if (BurnStyle == 1)
                        {
                            PaperFire(l, w, h);
                            break;
                        }
                        var low = new Rect(-w * 0.26f, -h * 0.6f, w * 0.52f, h * 0.45f);
                        {
                            // Fire on two spots of the body (a hip and the other side's chest): tongues born at the spot,
                            // licking up and shrinking, overlapping into one flickering flame; a yellow core in a red-orange
                            // outer flame.
                            var spots = new[] { new Vector2(-w * 0.1f, -h * 0.4f), new Vector2(w * 0.12f, -h * 0.62f) };
                            Func<Vector2> at = () =>
                            {
                                var s = spots[Random.Range(0, spots.Length)];
                                return new Vector2(s.x + Random.Range(-7f, 7f), s.y + Random.Range(-4f, 4f));
                            };
                            Add(FlameSprite(), new Emit
                            {
                                ZoneFn = at,
                                SpeedY = Val.Rand(-150, -95),
                                SpeedX = Val.Rand(-12, 12),
                                ScaleX = Val.Life(1.5f, 0.35f),
                                ScaleY = Val.Life(1.6f, 0.9f),
                                Rotate = Val.Rand(-10, 10),
                                AlphaOverLife = InOut(1, 0.08f, 0.25f),
                                Colors = new[] { 0xffa23aL, 0xf0602aL, 0xc23a22L },
                                Lifespan = Val.Rand(380, 560),
                                Frequency = 38,
                            }, 600);
                            Add(FlameSprite(), new Emit
                            {
                                ZoneFn = at,
                                SpeedY = Val.Rand(-120, -80),
                                SpeedX = Val.Rand(-8, 8),
                                ScaleX = Val.Life(0.95f, 0.2f),
                                ScaleY = Val.Life(1.05f, 0.5f),
                                Rotate = Val.Rand(-8, 8),
                                AlphaOverLife = InOut(1, 0.08f, 0.3f),
                                Colors = new[] { 0xfff3a6L, 0xffd24aL, 0xffa23aL },
                                Lifespan = Val.Rand(300, 440),
                                Frequency = 48,
                                Order = OrderFx + 1,
                            }, 600);
                        }
                        // Embers drifting up off it.
                        Add(Get(Tex.Spark), new Emit
                        {
                            Zone = low,
                            SpeedX = Val.Rand(-35, 35),
                            SpeedY = Val.Rand(-170, -80),
                            Scale = Val.Life(0.5f, 0.1f),
                            Alpha = Val.Life(1, 0),
                            Lifespan = Val.Rand(650, 1100),
                            Tints = new[] { 0xffb347L, 0xff7a1aL, 0xffd27aL },
                            Add = true,
                            Frequency = 170,
                        }, 600);
                        // A thread of dark smoke off the top.
                        Add(Get(Tex.Soft), new Emit
                        {
                            Zone = new Rect(-w * 0.14f, -h * 0.9f, w * 0.28f, h * 0.15f),
                            SpeedX = Val.Rand(-14, 14),
                            SpeedY = Val.Rand(-70, -35),
                            Scale = Val.Life(1.1f, 2.6f),
                            Alpha = Val.Life(0.34f, 0),
                            Lifespan = Val.Rand(1000, 1500),
                            Tint = 0x3a3330,
                            Frequency = 220,
                            Order = OrderFx - 2,
                        }, 800);
                        break;
                    }
                    case "poison":
                        // Bubbles rising off the body and popping; now and then a drip.
                        Add(BubbleSprite(), new Emit
                        {
                            Zone = body,
                            SpeedX = Val.Rand(-16, 16),
                            SpeedY = Val.Rand(-75, -35),
                            Scale = Val.Life(0.75f, 1.25f),
                            AlphaOverLife = InOut(0.95f, 0.1f, 0.12f),
                            Lifespan = Val.Rand(700, 1200),
                            Tints = new[] { color, 0x5fbf3aL, 0xc3f2a6L },
                            Frequency = 170,
                        }, 800);
                        Add(Get(Tex.Drop), Drip(w, h, color, 650));
                        break;
                    case "spores":
                        // Specks drifting off it every which way, slowly.
                        Add(DotSprite(), new Emit
                        {
                            Zone = new Rect(-w * 0.4f, -h * 0.95f, w * 0.8f, h * 0.8f),
                            SpeedX = Val.Rand(-30, 30),
                            SpeedY = Val.Rand(-45, -8),
                            Scale = Val.Life(0.55f, 1.05f),
                            AlphaOverLife = InOut(0.9f, 0.2f, 0.35f),
                            Lifespan = Val.Rand(1200, 1900),
                            Tints = new[] { color, Darker(color), 0xe8d9a8L },
                            Frequency = 130,
                        }, 1200);
                        break;
                    case "bleed":
                        // Drops running off a wound on the chest, a steady drip to the ground.
                        Add(Get(Tex.Drop), new Emit
                        {
                            Zone = new Rect(w * 0.02f, -h * 0.62f, w * 0.12f, h * 0.06f),
                            SpeedY = Val.Rand(20, 60),
                            SpeedX = Val.Rand(-6, 6),
                            FaceVelocity = 90,
                            Scale = Val.Rand(0.75f, 1.05f),
                            Alpha = Val.Life(1, 0.7f),
                            Lifespan = Val.Rand(430, 560),
                            Tints = new[] { color, Darker(color) },
                            Frequency = 210,
                            GravityY = 900,
                        });
                        break;
                    case "chill":
                    case "windchill":
                        Add(Get(Tex.Star), Flakes(w, h, color, 150));
                        break;
                    case "freeze":
                        // Frost glinting on it, flakes falling off.
                        Add(Get(Tex.Star), Glints(body, new[] { 0xffffffL, color, 0xd6f6ffL }, 0.75f, 110));
                        Add(Get(Tex.Star), Flakes(w, h, color, 200));
                        break;
                    case "shock":
                        // Little lightning bolts snapping on and off over the body.
                        Add(BoltSprite(), new Emit
                        {
                            Zone = new Rect(-w * 0.38f, -h * 0.95f, w * 0.76f, h * 0.85f),
                            Scale = Val.Rand(0.8f, 1.25f),
                            Rotate = Val.Rand(-35, 35),
                            Alpha = Val.Life(1, 0.6f),
                            Lifespan = Val.Rand(110, 190),
                            Tints = new[] { color, 0xfff6b0L, 0xffffffL },
                            Frequency = 95,
                        });
                        break;
                    case "blind":
                        // Dark specks clouding the head.
                        Add(DotSprite(), new Emit
                        {
                            Zone = new Rect(-w * 0.3f, -h - 34, w * 0.6f, 48),
                            SpeedX = Val.Rand(-34, 34),
                            SpeedY = Val.Rand(-12, 12),
                            Scale = Val.Rand(0.6f, 1),
                            AlphaOverLife = InOut(0.9f, 0.25f, 0.3f),
                            Lifespan = Val.Rand(700, 1100),
                            Tints = new[] { color, 0x4a3f63L, 0x2e2740L },
                            Frequency = 90,
                        }, 800);
                        break;
                    case "stun":
                    {
                        // Stars circling the head (Follow moves them).
                        var root = Root(parent);
                        if (root == null) break;
                        l.Stars = new SpriteRenderer[3];
                        for (int i = 0; i < 3; i++) l.Stars[i] = Img(root, Get(Tex.Star), x, feetY + l.Top, color, 1, Depth(902), true);
                        break;
                    }
                    case "war_cry":
                        if (WarCryStyle == 2 && fig != null)
                        {
                            AddOutline(l, 0, Design.Hex(color), 7 * Mathf.Max(0.7f, k), 0);
                            if (l.Edge != null) break;
                        }
                        if (WarCryStyle == 1)
                        {
                            // A paper sunburst behind the chest, turning a notch at a time.
                            AddPiece(l, PaperSun(color), Vector2.zero, 0, -h * 0.6f, h * 0.5f / 60, h * 0.5f / 60, true, 0, true);
                            break;
                        }
                        // Chevrons surging up from the feet, the stronger for it.
                        Add(Get(Tex.Chevron), new Emit
                        {
                            Zone = new Rect(-w * 0.42f, -h * 0.25f, w * 0.84f, h * 0.2f),
                            SpeedY = Val.Rand(-170, -120),
                            Scale = Val.Life(0.75f, 0.45f),
                            AlphaOverLife = InOut(1, 0.12f, 0.35f),
                            Lifespan = Val.Rand(520, 700),
                            Tints = new[] { color, 0xff7a3aL },
                            Frequency = 210,
                        }, 700);
                        break;
                    case "regen":
                        // Green pluses floating up.
                        Add(Get(Tex.Plus), new Emit
                        {
                            Zone = body,
                            SpeedY = Val.Rand(-60, -35),
                            Scale = Val.Life(0.85f, 0.6f),
                            AlphaOverLife = InOut(0.95f, 0.2f, 0.3f),
                            Lifespan = Val.Rand(900, 1200),
                            Tints = new[] { color, 0xc8ffd4L },
                            Frequency = 260,
                        }, 1000);
                        break;
                    case "bark_hide":
                    case "stone_skin":
                    case "iron_skin":
                        // The hide glints.
                        Add(Get(Tex.Star), Glints(body, new[] { color, 0xffffffL }, 0.8f, 260));
                        break;
                    case "focus":
                        Add(Get(Tex.Star), Glints(new Rect(-w * 0.22f, -h - 14, w * 0.44f, 34), new[] { color, 0xffffffL }, 0.85f, 420));
                        break;
                    case "evasive":
                        // Wind lines streaming past it, backward.
                        Add(Get(Tex.Streak), new Emit
                        {
                            Zone = new Rect(-w * 0.4f, -h * 0.9f, w * 0.8f, h * 0.8f),
                            SpeedX = facing >= 0 ? Val.Rand(-240, -170) : Val.Rand(170, 240),
                            FaceVelocity = 0,
                            ScaleX = Val.Life(0.45f, 0.1f),
                            ScaleY = 0.9f,
                            Alpha = Val.Life(0.85f, 0),
                            Lifespan = Val.Rand(260, 360),
                            Tint = color,
                            Frequency = 150,
                        });
                        break;
                    default:
                        if (harmful)
                        {
                            // Chevrons sinking by the head.
                            Add(Get(Tex.Chevron), new Emit
                            {
                                Zone = new Rect(-w * 0.45f, -h - 26, w * 0.9f, 30),
                                SpeedY = Val.Rand(22, 40),
                                ScaleX = 0.55f,
                                ScaleY = -0.55f,
                                AlphaOverLife = InOut(0.85f, 0.2f, 0.4f),
                                Lifespan = Val.Rand(800, 1000),
                                Tint = color,
                                Frequency = 480,
                            }, 1000);
                        }
                        else
                        {
                            // Chevrons rising from the feet.
                            Add(Get(Tex.Chevron), new Emit
                            {
                                Zone = new Rect(-w * 0.45f, -26, w * 0.9f, 20),
                                SpeedY = Val.Rand(-75, -45),
                                Scale = 0.5f,
                                AlphaOverLife = InOut(0.85f, 0.2f, 0.4f),
                                Lifespan = Val.Rand(900, 1100),
                                Tint = color,
                                Frequency = 520,
                            }, 1000);
                        }
                        break;
                }
                return l;
            }

            Flow StreamOf(Sprite sprite, Emit e, float x, float y, float prewarmMs, float scale)
            {
                var p = parent != null ? parent : DefaultParent();
                if (p == null || sprite == null) return null;
                var go = new GameObject("status look");
                go.transform.SetParent(p, false);
                go.transform.SetPositionAndRotation(Design.World(x, y), Quaternion.identity);
                go.transform.localScale = new Vector3(scale, scale, 1);
                var sys = new FxSystem(go.transform) { Temporary = true };
                var f = sys.AddFlow(e, sprite);
                if (prewarmMs > 0) sys.Prewarm(f, prewarmMs);
                return f;
            }

            /// <summary>Drops falling off the middle of the body to the feet.</summary>
            static Emit Drip(float w, float h, long color, float every) => new Emit
            {
                Zone = new Rect(-w * 0.22f, -h * 0.6f, w * 0.44f, h * 0.25f),
                SpeedY = Val.Rand(10, 50),
                SpeedX = Val.Rand(-8, 8),
                FaceVelocity = 90,
                Scale = Val.Rand(0.45f, 0.65f),
                Alpha = Val.Life(1, 0.5f),
                Lifespan = Val.Rand(380, 520),
                Tints = new[] { color, Darker(color) },
                Frequency = every,
                GravityY = 900,
            };

            /// <summary>Frost flakes falling slowly around the body, turning.</summary>
            static Emit Flakes(float w, float h, long color, float every) => new Emit
            {
                Zone = new Rect(-w * 0.45f, -h * 1.05f, w * 0.9f, h * 0.75f),
                SpeedX = Val.Rand(-16, 16),
                SpeedY = Val.Rand(18, 42),
                Scale = Val.Rand(0.28f, 0.48f),
                Rotate = Val.Life(0, 160),
                AlphaOverLife = InOut(0.95f, 0.15f, 0.35f),
                Lifespan = Val.Rand(1000, 1500),
                Tints = new[] { 0xffffffL, color },
                Frequency = every,
            };

            /// <summary>Glints popping up and away in `zone`: grow and shrink in place.</summary>
            static Emit Glints(Rect zone, long[] tints, float size, float every) => new Emit
            {
                Zone = zone,
                ScaleOverLife = (t, _) => size * Mathf.Sin(t * Mathf.PI),
                Rotate = Val.Life(0, 45),
                Alpha = 1,
                Lifespan = Val.Rand(380, 520),
                Tints = tints,
                Add = true,
                Frequency = every,
            };

            static long Darker(long c)
            {
                long r = (c >> 16) & 0xff, g = (c >> 8) & 0xff, b = c & 0xff;
                return ((r * 7 / 10) << 16) | ((g * 7 / 10) << 8) | (b * 7 / 10);
            }
        }
    }
}
