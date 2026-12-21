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

        /// <summary>
        /// Which Burn look (a testing knob): 0 flame tongues with embers and smoke, 1 cut-paper flames, 2 flames off the
        /// outline, 3 the paper itself singed (a charred patch eaten in from the feet, ash scraps peeling off), 4 a bed of
        /// flames it stands in, 5 lit by embers at its feet (the shadow turned to a glowing pool, the body lit from below), 6 a
        /// pre-made flipbook (a test, Resources/FxTest), 7 holes burnt right through the fighter (the designer's pick of
        /// 2026-12-04, the default).
        /// </summary>
        public static int BurnStyle = 7;

        /// <summary>Which War Cry look (a testing knob): 0 rising chevrons, 1 a cut-paper sunburst, 2 a sticker edge, 3 two
        /// paper copies of the fighter fanning out behind it, 4 a pre-made flipbook aura (a test, Resources/FxTest), 5 red paper
        /// blades shouted out of the mouth toward the foe (the designer's pick of 2026-12-04, the default).</summary>
        public static int WarCryStyle = 5;

        /// <summary>
        /// Where Focus's glint sits (a testing knob; his note 2, 2026-12-07: "focus effect looks like a stun on character face"):
        /// 0 at the eye (the old place), 1 at the weapon's far end (a staff's head, a blade's tip; the hand when it is empty),
        /// 2 at the weapon hand, 3 in front of the chest.
        /// </summary>
        public static int FocusSpot = 1;

        /// <summary>
        /// The paper looks for every status but Burn and War Cry (which have their own switches): painted on the paper body
        /// (Poison's stains, Bleed's cut, Shadow Rot, Chill's frost, Freeze's ice, Shock's lightning, Weaken's folds, the
        /// skins, Expose's cracks, Marked's target, Spores' mould) or paper marks at the head, eye or chest (Stun's stars,
        /// Blind's scribble, Focus's glint, Regen's pluses), Evasive's paper copies and the wards' coloured edge. Off: the
        /// drifting looks from before (2026-12-04 night, his "do all of them and implement your choices").
        /// </summary>
        public static bool PaperStatusLooks = true;

        /// <summary>
        /// Iron Skin, Stone Skin, Freeze and Bark Hide drawn to follow the fighter's own forms (its shape map, BodyShape):
        /// shaded round every limb, plates and chips sized and turned to the part they sit on, frost growing in from every
        /// edge; Chill, Shadow Rot, Shock and Weaken too (frost and rot from every edge, bolts along each part, a fold down
        /// its middle), Poison and Bleed fitted to the part they sit on. Off: the flat looks of 2026-12-05 (modes 5-14). The
        /// designer's ask of 2026-12-05: "They should follow forms and shapes".
        /// </summary>
        public static bool ShapeLooks = true;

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
                /// <summary>A number of this look's own, so the same status never looks quite the same twice (its noise
                /// and its spots' shapes).</summary>
                public readonly float Seed = UnityEngine.Random.Range(0f, 97f);
                public int Beat = -1;
                /// <summary>The looks drawn from the fighter's own picture (a shader), if it has any.</summary>
                public readonly List<Outline> Edges = new List<Outline>();
                /// <summary>The body's size on screen (design px) when the look began.</summary>
                public float W, H;
                /// <summary>A figure part the look hid (Burn's pool hides the shadow), and its color to give back.</summary>
                public SpriteRenderer Hidden;
                public Color HiddenColor;
                /// <summary>Where the fighter stood when the look began, and how much of a fire on the ground shows (1 at
                /// home; it sinks while the fighter dashes off, so the fire doesn't slide along under it).</summary>
                public float HomeX, HomeY, Here = 1;
                /// <summary>Burn's holes on a body other than the hero's: the body picture they were placed on, and their
                /// cells on its map (see HoleCells).</summary>
                public Sprite HolesOn;
                public Vector2Int[] HoleCells;
                /// <summary>Which set of spots it uses: 0, or 1 when another look on the fighter already sits on the first
                /// set (Burn's holes and Poison's stains side by side, not on top of each other). HolesSlot: the set
                /// HoleCells was worked out for.</summary>
                public int Slot, HolesSlot = -1;
            }

            /// <summary>
            /// A look drawn round the fighter's own outline by Fx/StatusOutline.shader: a copy of its body picture just
            /// behind it (same sprite, same bend), grown so the edge or the flames have room. Re-pinned when the body
            /// picture changes (key poses); it hides while the body does.
            /// </summary>
            sealed class Outline
            {
                public SpriteRenderer R;
                /// <summary>Its own property block (every value set each frame, the spots' array always), so two looks on
                /// one fighter never pass values to each other.</summary>
                public readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
                public SpriteRenderer On;
                public int Mode;
                public float Width, Reach;
                public Color Fill;
                /// <summary>Drawn just in front of the body (modes 2 and 3) instead of just behind it.</summary>
                public bool Front;
                /// <summary>Moved off the body: x px backward (away from where it faces), y px up; leaning `Turn` degrees
                /// backward about the feet. Both breathe in and out (the echoes).</summary>
                public Vector2 Offset;
                public float Turn;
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
                /// <summary>A shader quad (Fx/StatusFire.shader) that moves on its own, smoothly: no beat poses. Sx, Sy are
                /// its size in px.</summary>
                public bool Smooth;
                public float Seed;
                public int FireMode;
                /// <summary>A bed's roots: 1 on a ring's near edge (in front), -1 its far edge (behind).</summary>
                public float Curve = 1;
                /// <summary>A flipbook's frames (a test of pre-made effects, Resources/FxTest): played at Fps from frame
                /// FrameStart, Sx the size of one frame (px).</summary>
                public Sprite[] Frames;
                public float Fps = 30, FrameStart;
                /// <summary>War Cry's shout (Fx/StatusShout.shader): held at the mouth, blowing toward the foe.</summary>
                public bool Mouth;
                /// <summary>A paper mark (Fx/StatusMark.shader, this mode; -1 none) held at a spot of the fighter.</summary>
                public int Mark = -1;
                /// <summary>A mark's colour (a ward's shield: its element's).</summary>
                public Color Tint = Color.white;
                /// <summary>A ward's element (its place in WardGlyphs; -1 none), drawn as a shape on its shield.</summary>
                public int Glyph = -1;
            }

            readonly Transform parent;
            readonly Dictionary<string, List<Look>> looks = new Dictionary<string, List<Look>>();
            readonly HashSet<string> gone = new HashSet<string>();
            float clock;

            public StatusLooks(Transform parent) => this.parent = parent;

            /// <summary>War Cry draws nothing here: the block fight's Shout has its own look (BlockKinds.cs); the turn fight keeps this one.</summary>
            public bool OwnWarCry;

            /// <summary>Evasive and Regen draw nothing here: the block fight draws its own on the hero (BlockKinds2.cs).</summary>
            public bool OwnEvasive, OwnRegen, OwnIronSkin;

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
                var dt = Time.deltaTime * Anim.TimeScale * Anim.Speed;
                // Picture looks are counted across all of this fighter's looks, so two never share a sorting order; looks
                // at spots on the body take the sets of spots in turn.
                int edges = 0, spotted = 0;
                foreach (var l in now)
                {
                    l.Slot = 0;
                    if (l.Edges.Exists(o => SpotsOf(o.Mode).doll != null) || l.Pieces.Exists(p => p.Mark == 3)) l.Slot = spotted++;
                    // A fire on the ground stays at home: it sinks while the fighter is away and rises when it is back.
                    l.Here = Mathf.MoveTowards(l.Here, Mathf.Abs(x - l.HomeX) > 14 ? 0 : 1, dt * 7);
                    if (l.Hidden != null)
                    {
                        var c = l.HiddenColor;
                        l.Hidden.color = new Color(c.r, c.g, c.b, c.a * (1 - l.Here));
                    }
                    foreach (var f in l.Flows) f.SetPosition(x, feetY);
                    if (l.Pieces.Count > 0) Pose(l, x, feetY, order, fig);
                    for (int i = 0; i < l.Edges.Count; i++) Trace(l, l.Edges[i], edges++, fig);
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
                foreach (var o in l.Edges)
                    if (o.R != null)
                        UnityEngine.Object.Destroy(o.R.gameObject);
                l.Edges.Clear();
                if (l.Hidden != null) l.Hidden.color = l.HiddenColor;
                l.Hidden = null;
            }

            static Shader outlineShader;
            static Material outlineMaterial;
            static readonly Vector4[] noHoles = new Vector4[4];

            /// <summary>
            /// Starts a look drawn from the fighter's picture (mode 0 edge, 1 flames, 2 singed, 3 lit from below, 4 burnt holes, 5-17 painted on the body); null if
            /// the shader is missing.
            /// </summary>
            Outline AddOutline(Look l, int mode, Color fill, float width, float reach, bool front = false)
            {
                if (outlineMaterial == null)
                {
                    if (outlineShader == null) outlineShader = Resources.Load<Shader>("Fx/StatusOutline");
                    if (outlineShader == null || !outlineShader.isSupported) return null;
                    outlineMaterial = new Material(outlineShader) { name = "status outline", hideFlags = HideFlags.DontSave };
                }
                var go = new GameObject("status picture look " + mode);
                var r = go.AddComponent<SpriteRenderer>();
                r.sharedMaterial = outlineMaterial;
                r.enabled = false;
                var o = new Outline { R = r, Mode = mode, Fill = fill, Width = width, Reach = reach, Front = front };
                l.Edges.Add(o);
                return o;
            }

            /// <summary>Keeps one of `l`'s picture looks (the `index`th) on the fighter's current body picture, posed and bent like it.</summary>
            void Trace(Look l, Outline o, int index, Figure fig)
            {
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
                // Just behind the body and whatever it holds behind it (an edge in front of flames, the first echo in front of
                // the second); or just in front of the body, under what it holds in front.
                o.R.sortingOrder = o.Front ? body.sortingOrder + 1 + index : body.sortingOrder - 6 - o.Mode - index;
                // The light from a fire at the feet goes with the fire.
                o.R.color = new Color(1, 1, 1, body.color.a * (o.Mode == 3 ? l.Here : 1));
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
                // Moved off the body (the echoes), breathing in and out; px on screen into the body's own space.
                var signedX = scale.x / (Mathf.Abs(root.x) < 1e-5f ? 1 : root.x);
                if (o.Offset != Vector2.zero || o.Turn != 0)
                {
                    var breath = 0.72f + 0.28f * Mathf.Sin((clock - l.Born) * 4.2f - index * 0.9f);
                    var ox = -l.Facing * o.Offset.x * breath / (Design.PixelsPerUnit * signedX);
                    var oy = o.Offset.y * breath / (Design.PixelsPerUnit * Mathf.Max(1e-5f, sy));
                    o.R.transform.localPosition = new Vector3(ox, oy, 0);
                    o.R.transform.localRotation = Quaternion.Euler(0, 0, o.Turn * breath * l.Facing * Mathf.Sign(signedX));
                }
                // Room round the picture: the most the look reaches past it, over the picture's half width and its height.
                var room = o.Mode == 0 ? o.Width + 2 : o.Mode == 1 ? o.Reach + 4 : 0;
                var g = 1 + Mathf.Max(room / Mathf.Max(8, wPx * 0.5f), room / Mathf.Max(8, hPx));
                var blk = o.Block;
                body.GetPropertyBlock(blk);
                blk.SetVector("_UvRect", new Vector4(rect.xMin / tex.width, rect.yMin / tex.height, rect.xMax / tex.width, rect.yMax / tex.height));
                blk.SetVector("_PivotUv", new Vector4((rect.x + sprite.pivot.x) / tex.width, (rect.y + sprite.pivot.y) / tex.height, 0, 0));
                blk.SetVector("_Px", new Vector4(rect.width / tex.width / Mathf.Max(1, wPx), rect.height / tex.height / Mathf.Max(1, hPx), 0, 0));
                blk.SetFloat("_Grow", g);
                blk.SetFloat("_Mode", o.Mode);
                // The edge breathes a little each beat; both pop out at the start.
                blk.SetFloat("_Width", o.Width * grow * (beat % 2 == 0 ? 1 : 1.12f));
                blk.SetFloat("_Reach", o.Reach * grow);
                blk.SetFloat("_Beat", beat);
                blk.SetColor("_FillColor", o.Fill);
                blk.SetColor("_RimColor", Design.Hex(PaperRim));
                blk.SetTexture("_MainTex", tex);
                var age = clock - l.Born;
                blk.SetFloat("_T", age);
                if (o.Mode == 2)
                {
                    // The singed patch: eaten in from a point by the back foot (in the picture's own x, which a mirror
                    // flips), growing over its first second, then creeping a little.
                    var uvRight = (signedX >= 0) != body.flipX;
                    var back = -l.Facing * (uvRight ? 1 : -1);
                    var spread = 1 - Mathf.Pow(1 - Mathf.Clamp01(age / 1.1f), 3);
                    var r = l.H * 0.3f * spread * (1 + 0.05f * Mathf.Sin(age * 1.3f));
                    blk.SetVector("_P", new Vector4(back * l.W * 0.24f, l.H * 0.03f, r, 3.7f));
                }
                else if (o.Mode == 3) blk.SetVector("_P", new Vector4(l.H * grow, 0, 0, 0));
                if (o.Mode >= 5) blk.SetVector("_P", new Vector4(l.H, l.Seed, 0, 0));
                if (o.Mode >= 18)
                {
                    // The shape map: rebuilt each frame for the paper hero (drawn anew each frame), once for any other picture.
                    var live = DollHero.Shown != null && DollHero.Shown.Sprite == sprite;
                    var map = BodyShape.Of(sprite, live, out var mapSize, live ? DollHero.Shown.Parts : null);
                    if (map != null)
                    {
                        blk.SetTexture("_Shape", map);
                        var uvRight = (signedX >= 0) != body.flipX;
                        blk.SetVector("_ShapeInfo", new Vector4(wPx / mapSize.x, uvRight ? 1 : -1, 1f / mapSize.x, 1f / mapSize.y));
                    }
                }
                blk.SetVectorArray("_Holes", SpotsOf(o.Mode).doll != null ? Spots(l, o.Mode, body, sprite, wPx, hPx, signedX, age) : noHoles);
                o.R.SetPropertyBlock(blk);
            }

            /// <summary>Burn's holes on the hero (the paper doll): a spot on a piece's drawing (px, y down) and how big, the
            /// first burnt through first. Chest, the sword arm's shoulder, its forearm, the near thigh.</summary>
            static readonly (string piece, Vector2 at, float size)[] DollHoles =
            {
                ("chest", new Vector2(124, 118), 1f),
                ("arm_near_upper", new Vector2(68, 100), 0.9f),
                ("arm_near_lower", new Vector2(43, 112), 0.72f),
                ("leg_near_upper", new Vector2(70, 135), 0.85f),
                // The second set (Look.Slot 1): belly, the other side of the chest, shin, hips.
                ("chest", new Vector2(85, 182), 0.95f),
                ("chest", new Vector2(55, 72), 0.8f),
                ("leg_near_lower", new Vector2(55, 105), 0.75f),
                ("hips", new Vector2(95, 82), 0.85f),
            };

            /// <summary>Burn's holes on any other fighter: shares of its width (forward) and height (up) from the feet, and
            /// how big.</summary>
            static readonly Vector3[] BodyHoles = { new Vector3(0.1f, 0.6f, 1f), new Vector3(-0.15f, 0.74f, 0.85f), new Vector3(0.03f, 0.36f, 0.8f) },
                BodyHoles2 = { new Vector3(-0.22f, 0.45f, 1f), new Vector3(0.28f, 0.8f, 0.85f), new Vector3(-0.3f, 0.66f, 0.8f) };

            /// <summary>A hole's opening (radius) as a share of the fighter's height; its char reaches about 1.7 times as far.</summary>
            public static float BurnHoleSize = 0.034f;

            static readonly Vector4[] holes = new Vector4[4];

            static readonly int[] FourSpots = { 0, 1, 2, 3 }, ChestShoulderThigh = { 0, 1, 3 }, ChestThigh = { 0, 3 }, ChestOnly = { 0 };

            /// <summary>
            /// The looks painted at spots on the body (Fx/StatusOutline.shader `_Holes`): the hero's spots (DollHoles), how
            /// many on others (BodyHoles), their size (a share of the body's height) and how far apart they appear (s). Null
            /// spots: the mode has none.
            /// </summary>
            static (int[] doll, int others, float size, float stagger) SpotsOf(int mode)
            {
                switch (mode)
                {
                    case 4: return (FourSpots, 3, BurnHoleSize, 0.22f);
                    case 5: case 26: return (ChestShoulderThigh, 3, 0.058f, 0.15f);
                    case 6: case 27: return (ChestThigh, 2, 0.04f, 0.3f);
                    case 13: case 21: return (FourSpots, 3, 0.062f, 0.12f);
                    case 15: case 16: return (ChestOnly, 1, 0.04f, 0);
                    case 17: return (ChestShoulderThigh, 3, 0.05f, 0.2f);
                    default: return (null, 0, 0, 0);
                }
            }

            /// <summary>
            /// Where a look's spots are on the body picture now: px from the feet in the picture's own space, radius, a seed.
            /// Each opens in turn over its first moments. On the hero they sit on his pieces and move with them; on others
            /// they are moved onto the solid part of the picture (HoleCells).
            /// </summary>
            Vector4[] Spots(Look l, int mode, SpriteRenderer body, Sprite sprite, float wPx, float hPx, float signedX, float age)
            {
                var (dollSpots, others, size, stagger) = SpotsOf(mode);
                var doll = DollHero.Shown;
                var onDoll = doll != null && doll.Sprite == sprite;
                var uvRight = (signedX >= 0) != body.flipX;
                var fwd = l.Facing * (uvRight ? 1 : -1);
                var rect = sprite.textureRect;
                var r = Mathf.Max(4.5f, l.H * size);
                for (int i = 0; i < holes.Length; i++)
                {
                    holes[i] = Vector4.zero;
                    var open = 1 - Mathf.Pow(1 - Mathf.Clamp01((age - i * stagger) / 0.35f), 3);
                    if (onDoll)
                    {
                        if (i >= dollSpots.Length) continue;
                        var spot = DollHoles[dollSpots[i] + (l.Slot > 0 ? 4 : 0)];
                        if (!doll.PieceTexel(spot.piece, spot.at, out var t)) continue;
                        var at = new Vector2((t.x - sprite.pivot.x) * wPx / rect.width, (t.y - sprite.pivot.y) * hPx / rect.height);
                        holes[i] = new Vector4(at.x, at.y, r * spot.size * open, i * 1.37f + 0.4f + l.Seed);
                    }
                    else if (i < others && i < BodyHoles.Length)
                    {
                        var table = l.Slot > 0 ? BodyHoles2 : BodyHoles;
                        var b = table[i];
                        var at = new Vector2(fwd * b.x * l.W, b.y * l.H);
                        if (l.HolesOn != sprite || l.HolesSlot != l.Slot)
                        {
                            l.HolesOn = sprite;
                            l.HolesSlot = l.Slot;
                            l.HoleCells = HoleCells(sprite, l, fwd, wPx, hPx, r, table);
                        }
                        if (l.HoleCells != null) at = CellAt(sprite, l.HoleCells[i], wPx, hPx);
                        holes[i] = new Vector4(at.x, at.y, r * b.z * open, i * 1.37f + 0.4f + l.Seed);
                    }
                }
                return holes;
            }

            /// <summary>The body map's size (cells a side).</summary>
            const int MapCells = 48;

            /// <summary>Per body picture: how deep inside the body each cell of a MapCells x MapCells map of it is (0 outside,
            /// then cells to the nearest outside one; rows from the bottom), read once from the GPU; null when it can't be.</summary>
            static readonly Dictionary<Sprite, byte[]> bodyMaps = new Dictionary<Sprite, byte[]>();

            static byte[] BodyMap(Sprite sprite)
            {
                if (sprite == null || sprite.texture == null) return null;
                if (bodyMaps.TryGetValue(sprite, out var got)) return got;
                byte[] map = null;
                const int n = MapCells;
                var rt = RenderTexture.GetTemporary(n, n, 0, RenderTextureFormat.ARGB32);
                var was = RenderTexture.active;
                var read = new Texture2D(n, n, TextureFormat.RGBA32, false);
                try
                {
                    var tex = sprite.texture;
                    var r = sprite.textureRect;
                    Graphics.Blit(tex, rt, new Vector2(r.width / tex.width, r.height / tex.height), new Vector2(r.x / tex.width, r.y / tex.height));
                    RenderTexture.active = rt;
                    read.ReadPixels(new Rect(0, 0, n, n), 0, 0);
                    read.Apply(false);
                    var px = read.GetPixels32();
                    map = new byte[n * n];
                    for (int i = 0; i < map.Length; i++) map[i] = px[i].a > 140 ? (byte)255 : (byte)0;
                    // Cells to the nearest outside cell (the map's edge counts as outside): a pass each way.
                    int At(int x, int y) => x < 0 || y < 0 || x >= n || y >= n ? 0 : map[y * n + x];
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                            if (map[y * n + x] > 0)
                                map[y * n + x] = (byte)Mathf.Min(map[y * n + x], 1 + Mathf.Min(Mathf.Min(At(x - 1, y), At(x, y - 1)), Mathf.Min(At(x - 1, y - 1), At(x + 1, y - 1))));
                    for (int y = n - 1; y >= 0; y--)
                        for (int x = n - 1; x >= 0; x--)
                            if (map[y * n + x] > 0)
                                map[y * n + x] = (byte)Mathf.Min(map[y * n + x], 1 + Mathf.Min(Mathf.Min(At(x + 1, y), At(x, y + 1)), Mathf.Min(At(x + 1, y + 1), At(x - 1, y + 1))));
                }
                catch (Exception)
                {
                    map = null;
                }
                finally
                {
                    RenderTexture.active = was;
                    RenderTexture.ReleaseTemporary(rt);
                    UnityEngine.Object.Destroy(read);
                }
                bodyMaps[sprite] = map;
                return map;
            }

            /// <summary>The middle of a cell of a body picture's map, in px from the feet in the picture's own space.</summary>
            static Vector2 CellAt(Sprite sprite, Vector2Int cell, float wPx, float hPx)
            {
                var rect = sprite.textureRect;
                float tx = (cell.x + 0.5f) * rect.width / MapCells, ty = (cell.y + 0.5f) * rect.height / MapCells;
                return new Vector2((tx - sprite.pivot.x) * wPx / rect.width, (ty - sprite.pivot.y) * hPx / rect.height);
            }

            /// <summary>
            /// Burn's holes on a body other than the hero's: each from where BodyHoles puts it, moved to the nearest cell deep
            /// enough inside the body for the whole hole (or the deepest there is, on a thin one) and clear of the holes
            /// before it, so a slug or an eel shows them as well as a troll. Null if the picture can't be read.
            /// </summary>
            static Vector2Int[] HoleCells(Sprite sprite, Look l, float fwd, float wPx, float hPx, float r, Vector3[] table)
            {
                var map = BodyMap(sprite);
                if (map == null) return null;
                int deepest = 0;
                foreach (var d in map) deepest = Mathf.Max(deepest, d);
                if (deepest == 0) return null;
                var cell = Mathf.Max(0.5f, Mathf.Min(wPx, hPx) / MapCells);
                var cells = new Vector2Int[table.Length];
                var placed = new List<(Vector2 at, float rad)>();
                for (int h = 0; h < table.Length; h++)
                {
                    var b = table[h];
                    var target = new Vector2(fwd * b.x * l.W, b.y * l.H);
                    var rad = r * b.z;
                    var need = Mathf.Min(deepest, Mathf.Max(1, Mathf.CeilToInt(rad * 1.7f / cell)));
                    int best = -1;
                    float bestD = float.MaxValue;
                    for (int pass = 0; pass < 2 && best < 0; pass++)
                        for (int i = 0; i < map.Length; i++)
                        {
                            if (map[i] < need) continue;
                            var at = CellAt(sprite, new Vector2Int(i % MapCells, i / MapCells), wPx, hPx);
                            // First pass: clear of the holes already placed; second: anywhere deep enough.
                            if (pass == 0 && placed.Exists(p => (p.at - at).magnitude < (p.rad + rad) * 1.7f)) continue;
                            var d = (at - target).sqrMagnitude;
                            if (d < bestD)
                            {
                                bestD = d;
                                best = i;
                            }
                        }
                    cells[h] = new Vector2Int(best % MapCells, best / MapCells);
                    placed.Add((CellAt(sprite, cells[h], wPx, hPx), rad));
                }
                return cells;
            }

            /// <summary>Where the hero's mouth, eye and the top of his head are on his head's drawing, and the middle of his
            /// chest on its own (px, y down).</summary>
            static readonly Vector2 MouthOnHead = new Vector2(200, 163), EyeOnHead = new Vector2(207, 132), TopOfHead = new Vector2(170, 22),
                ChestMiddle = new Vector2(115, 130);

            enum Spot { Mouth, Eye, HeadTop, Chest, Back, Tip, Hand, Front }

            /// <summary>The body picture's size on screen (design px) and its x scale's sign, as Trace works them out.</summary>
            void Measure(SpriteRenderer body, Sprite sprite, out float wPx, out float hPx, out float signedX)
            {
                var rect = sprite.textureRect;
                var scale = body.transform.lossyScale;
                var root = parent != null ? parent.lossyScale : Vector3.one;
                float sx = Mathf.Abs(scale.x / Mathf.Max(1e-5f, Mathf.Abs(root.x))), sy = Mathf.Abs(scale.y / Mathf.Max(1e-5f, Mathf.Abs(root.y)));
                wPx = rect.width / sprite.pixelsPerUnit * Design.PixelsPerUnit * sx;
                hPx = rect.height / sprite.pixelsPerUnit * Design.PixelsPerUnit * sy;
                signedX = scale.x / (Mathf.Abs(root.x) < 1e-5f ? 1 : root.x);
            }

            /// <summary>
            /// A spot on a body other than the hero's, in the picture's own px from the feet, from its map: the mouth is the
            /// most forward solid cell in the top fifth of the body (a step back in from it); the head's top the highest cell
            /// in the front third of its width (a boar's head, not its hump), the eye the most forward cell a little below
            /// that, a step and a half back in; the back the highest cell in the back third; the chest a share of its
            /// height. Shares of its size if the map can't be read.
            /// </summary>
            static Vector2 BodySpot(Sprite sprite, Spot spot, float fwd, float wPx, float hPx, Look l)
            {
                var guess = spot == Spot.Chest ? new Vector2(0, 0.55f * l.H) : spot == Spot.HeadTop ? new Vector2(0, l.H)
                    : spot == Spot.Back ? new Vector2(-fwd * 0.35f * l.W, 0.8f * l.H) : new Vector2(fwd * 0.2f * l.W, 0.8f * l.H);
                if (spot == Spot.Chest) return guess;
                var map = BodyMap(sprite);
                if (map == null) return guess;
                int top = -1, bottom = MapCells;
                for (int i = 0; i < map.Length; i++)
                    if (map[i] > 0)
                    {
                        top = Mathf.Max(top, i / MapCells);
                        bottom = Mathf.Min(bottom, i / MapCells);
                    }
                if (top < 0) return guess;
                if (spot != Spot.Mouth)
                {
                    int left = MapCells, right = -1;
                    for (int i = 0; i < map.Length; i++)
                        if (map[i] > 0) { left = Mathf.Min(left, i % MapCells); right = Mathf.Max(right, i % MapCells); }
                    int cols = Mathf.Max(2, Mathf.RoundToInt((right - left + 1) * 0.3f));
                    // The front (or, for the back, the rear) third's columns, and the highest solid cell among them.
                    bool front = spot != Spot.Back, ahead = fwd > 0 == front;
                    int from = ahead ? right - cols + 1 : left, to = ahead ? right : left + cols - 1;
                    int hx = -1, hy = -1;
                    for (int x = from; x <= to; x++)
                        for (int y = top; y >= bottom; y--)
                            if (map[y * MapCells + x] > 0)
                            {
                                if (y > hy) { hy = y; hx = x; }
                                break;
                            }
                    if (hx < 0) return guess;
                    if (spot != Spot.Eye) return CellAt(sprite, new Vector2Int(hx, hy), wPx, hPx);
                    // The eye: the most forward cell in the rows just under the head's top.
                    int ex = -1, ey = hy, deep = Mathf.Max(2, Mathf.RoundToInt((top - bottom) * 0.12f));
                    for (int y = hy - 1; y >= hy - deep && y >= 0; y--)
                        for (int x = from; x <= to; x++)
                            if (map[y * MapCells + x] > 0 && (ex < 0 || (fwd > 0 ? x > ex : x < ex)))
                            {
                                ex = x;
                                ey = y;
                            }
                    if (ex < 0) { ex = hx; ey = hy; }
                    var eye = CellAt(sprite, new Vector2Int(ex, ey), wPx, hPx);
                    eye.x -= Mathf.Sign(fwd) * wPx * 1.5f / MapCells;
                    return eye;
                }
                int band = Mathf.Max(1, Mathf.RoundToInt((top - bottom) * 0.2f)), bx = -1, by = top;
                for (int y = top; y >= top - band && y >= 0; y--)
                    for (int x = 0; x < MapCells; x++)
                        if (map[y * MapCells + x] > 0 && (bx < 0 || (fwd > 0 ? x > bx : x < bx)))
                        {
                            bx = x;
                            by = y;
                        }
                return CellAt(sprite, new Vector2Int(Mathf.Clamp(bx - (fwd > 0 ? 2 : -2), 0, MapCells - 1), by), wPx, hPx);
            }

            /// <summary>Where a spot of the fighter is now, in design px: the hero's own (moving with his pieces), on others from
            /// its picture (BodySpot) through its body's transform; a guess from where it stands without a picture.</summary>
            Vector2 Anchor(Look l, Spot spot, float x, float feetY, Figure fig)
            {
                var body = fig != null ? fig.Body : null;
                var sprite = body != null ? body.sprite : null;
                var doll = DollHero.Shown;
                if (spot == Spot.Tip || spot == Spot.Hand || spot == Spot.Front)
                {
                    // The paper hero's weapon (its far end) or weapon hand, moving with him; else in front of the chest.
                    if (spot != Spot.Front && sprite != null && doll != null && doll.Sprite == sprite)
                    {
                        if (spot == Spot.Tip && doll.WeaponEnds(body.transform, out _, out var tip)) return tip;
                        if (doll.HandAt(body.transform, out var hand)) return hand;
                    }
                    return Anchor(l, Spot.Chest, x, feetY, fig) + new Vector2(l.Facing * Mathf.Max(l.W * 0.35f, 20), 0);
                }
                if (sprite != null && doll != null && doll.Sprite == sprite)
                {
                    var piece = spot == Spot.Chest || spot == Spot.Back ? "chest" : "head";
                    var at = spot == Spot.Mouth ? MouthOnHead : spot == Spot.Eye ? EyeOnHead : spot == Spot.HeadTop ? TopOfHead : ChestMiddle;
                    if (doll.PiecePoint(body.transform, piece, at, out var m))
                        return spot == Spot.Back ? m + new Vector2(-l.Facing * Mathf.Max(l.W * 0.4f, 24), -l.H * 0.12f) : m;
                }
                if (sprite != null && sprite.texture != null)
                {
                    Measure(body, sprite, out var wPx, out var hPx, out var signedX);
                    var uvRight = (signedX >= 0) != body.flipX;
                    var pos = BodySpot(sprite, spot, l.Facing * (uvRight ? 1 : -1), wPx, hPx, l);
                    var rect = sprite.textureRect;
                    var local = new Vector2(pos.x * rect.width / Mathf.Max(1, wPx), pos.y * rect.height / Mathf.Max(1, hPx)) / sprite.pixelsPerUnit;
                    if (body.flipX) local.x = -local.x;
                    if (body.flipY) local.y = -local.y;
                    return Design.FromWorld(body.transform.TransformPoint(local));
                }
                return spot == Spot.Chest ? new Vector2(x, feetY - l.H * 0.55f) : spot == Spot.HeadTop ? new Vector2(x, feetY - l.H)
                    : spot == Spot.Back ? new Vector2(x - l.Facing * l.W * 0.35f, feetY - l.H * 0.8f)
                    : new Vector2(x + l.Facing * l.W * 0.2f, feetY - l.H * 0.8f);
            }

            static Shader markShader;
            static Material markMaterial;
            static Sprite markSprite;
            static readonly MaterialPropertyBlock markBlock = new MaterialPropertyBlock();
            /// <summary>The elements in the order StatusMark.shader draws their shapes (src/data/elements.ts's order).</summary>
            static readonly List<string> WardGlyphs = new List<string> { "fire", "water", "ice", "wind", "earth", "energy", "light", "dark" };

            /// <summary>A paper mark (Piece.Mark: 0 Stun's stars, 1 Blind's scribble, 2 Focus's glint, 3 Regen's cross, 4 a
            /// ward's shield in `tint`, 5 Bark Hide's leaves) on `l`. False if the shader is missing.</summary>
            bool AddMark(Look l, int mode, Color? tint = null, int glyph = -1)
            {
                if (markMaterial == null)
                {
                    if (markShader == null) markShader = Resources.Load<Shader>("Fx/StatusMark");
                    if (markShader == null || !markShader.isSupported) return false;
                    markMaterial = new Material(markShader) { name = "status mark", hideFlags = HideFlags.DontSave };
                }
                if (markSprite == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "fx_mark", wrapMode = TextureWrapMode.Clamp };
                    var white = new Color[16];
                    for (int i = 0; i < white.Length; i++) white[i] = Color.white;
                    tex.SetPixels(white);
                    tex.Apply(false, true);
                    // One design px, its pivot in the middle.
                    markSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4 * Design.PixelsPerUnit, 0, SpriteMeshType.FullRect);
                    markSprite.name = "fx_mark";
                }
                var root = Root(parent);
                if (root == null) return false;
                var holder = Holder(root, 0, 0, "status mark");
                holder.localScale = Vector3.zero;
                var r = Img(holder, markSprite, 0, 0, 0xffffff, 1, OrderFx, false);
                r.sharedMaterial = markMaterial;
                l.Pieces.Add(new Piece { Holder = holder, R = r, Mark = mode, Seed = Random.value, Tint = tint ?? Color.white, Glyph = glyph });
                return true;
            }

            /// <summary>A mark at its spot now: Stun's stars over the head, Blind's scribble at the eye, Focus's glint at FocusSpot,
            /// Regen's cross on the chest, in front of the fighter; a ward's shield behind its back shoulder.</summary>
            void PoseMark(Look l, Piece p, float x, float feetY, int? order, Figure fig)
            {
                var size = Mathf.Max(l.H, 120);
                // Focus's glint where FocusSpot says (off the face: there it read as a stun); Blind's scribble stays at the eye.
                var focusSpot = FocusSpot == 1 ? Spot.Tip : FocusSpot == 2 ? Spot.Hand : FocusSpot == 3 ? Spot.Front : Spot.Eye;
                var spot = p.Mark == 0 || p.Mark == 5 ? Spot.HeadTop : p.Mark == 3 ? Spot.Chest : p.Mark == 4 ? Spot.Back : p.Mark == 2 ? focusSpot : Spot.Eye;
                var at = Anchor(l, spot, x, feetY, fig);
                float w, h;
                bool behind = false;
                switch (p.Mark)
                {
                    case 0: w = size * 0.62f; h = size * 0.26f; at.y -= size * 0.05f; break;
                    case 1: w = size * 0.3f; h = size * 0.13f; break;
                    case 2: w = h = size * (spot == Spot.Eye ? 0.28f : 0.24f); break;
                    case 3: w = h = size * 0.21f; if (l.Slot > 0) at.y += size * 0.15f; break;
                    case 5:
                        // Growing up out of the head from behind it.
                        w = size * 0.24f; h = size * 0.2f;
                        at.y -= size * 0.07f;
                        behind = true;
                        break;
                    default:
                        // Behind the fighter, poking out over its back (the hero's back shoulder).
                        w = size * 0.3f; h = size * 0.37f;
                        at.y -= size * 0.1f;
                        behind = true;
                        break;
                }
                p.Holder.localPosition = P(at.x, at.y);
                p.Holder.localRotation = Quaternion.identity;
                p.Holder.localScale = new Vector3(w * l.Facing, h, 1);
                if (p.R == null) return;
                var body = fig != null ? fig.Body : null;
                p.R.enabled = body == null || (body.enabled && body.gameObject.activeInHierarchy && body.color.a > 0.05f);
                p.R.sortingOrder = order.HasValue ? order.Value + (behind ? -1 : 2) : OrderFx;
                p.R.GetPropertyBlock(markBlock);
                markBlock.SetTexture("_MainTex", markSprite.texture);
                markBlock.SetColor("_Color", p.Tint);
                markBlock.SetVector("_Size", new Vector4(w, h, 0, 0));
                markBlock.SetFloat("_T", clock - l.Born);
                markBlock.SetFloat("_Seed", p.Seed);
                markBlock.SetFloat("_Mode", p.Mark);
                markBlock.SetFloat("_Glyph", p.Glyph);
                markBlock.SetFloat("_Beat", Mathf.FloorToInt(clock * PaperBeatsPerSecond));
                p.R.SetPropertyBlock(markBlock);
            }

            /// <summary>
            /// A status's paper look (see PaperStatusLooks), if it has one: painted on the body, a mark at a spot, paper copies
            /// or a coloured edge. False: none (Burn and War Cry, Thawed, or no picture to paint on), the old look then.
            /// </summary>
            bool PaperLook(Look l, string id, long color, float k, Figure fig)
            {
                int mode;
                var shaped = ShapeLooks && BodyShape.Supported;
                switch (id)
                {
                    case "poison": mode = shaped ? 26 : 5; break;
                    case "bleed": mode = shaped ? 27 : 6; break;
                    case "shadow_rot": mode = shaped ? 23 : 7; break;
                    case "chill":
                    case "windchill": mode = shaped ? 22 : 8; break;
                    case "freeze": mode = shaped ? 20 : 9; break;
                    case "shock": mode = shaped ? 24 : 10; break;
                    case "weaken": mode = shaped ? 25 : 11; break;
                    case "stone_skin": mode = shaped ? 19 : 12; break;
                    case "bark_hide": mode = shaped ? 21 : 13; break;
                    case "iron_skin": mode = shaped ? 18 : 14; break;
                    case "expose": mode = 15; break;
                    case "marked": mode = 16; break;
                    case "spores": mode = 17; break;
                    case "stun": return AddMark(l, 0);
                    case "blind": return AddMark(l, 1);
                    case "focus": return AddMark(l, 2);
                    case "regen": return AddMark(l, 3);
                    case "evasive":
                    {
                        // Two pale paper copies of the fighter just behind it, breathing out and back: there and not there.
                        if (fig == null) return false;
                        var near = AddOutline(l, 0, Design.Hex(0x9fd0ff), 2.4f, 0);
                        var far = AddOutline(l, 0, Design.Hex(0xd2ebff), 2.4f, 0);
                        if (near == null || far == null) return false;
                        near.Offset = new Vector2(22, 3) * k;
                        far.Offset = new Vector2(42, 6) * k;
                        return true;
                    }
                    default:
                        // A ward: a paper shield in its element's colour, with the element's shape on it, behind the fighter's
                        // back shoulder.
                        if (!id.EndsWith("_ward")) return false;
                        return AddMark(l, 4, Design.Hex(color), WardGlyphs.IndexOf(id.Substring(0, id.Length - 5)));
                }
                if (fig == null) return false;
                // Freeze: the block of ice's edge round the fighter, behind it.
                if ((mode == 9 || mode == 20) && AddOutline(l, 0, Design.Hex(0xd6f3ff), 5 * Mathf.Max(0.7f, k), 0) == null) return false;
                if (AddOutline(l, mode, Color.white, 0, 0, true) == null) return false;
                return true;
            }

            static Shader shoutShader;
            static Material shoutMaterial;
            static Sprite shoutSprite;
            static readonly MaterialPropertyBlock shoutBlock = new MaterialPropertyBlock();

            /// <summary>War Cry's shout: a quad held at the mouth (see Piece.Mouth). False if the shader is missing.</summary>
            bool AddShout(Look l)
            {
                if (shoutMaterial == null)
                {
                    if (shoutShader == null) shoutShader = Resources.Load<Shader>("Fx/StatusShout");
                    if (shoutShader == null || !shoutShader.isSupported) return false;
                    shoutMaterial = new Material(shoutShader) { name = "status shout", hideFlags = HideFlags.DontSave };
                }
                if (shoutSprite == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "fx_shout", wrapMode = TextureWrapMode.Clamp };
                    var white = new Color[16];
                    for (int i = 0; i < white.Length; i++) white[i] = Color.white;
                    tex.SetPixels(white);
                    tex.Apply(false, true);
                    // One design px, its pivot at the left middle (the mouth).
                    shoutSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0, 0.5f), 4 * Design.PixelsPerUnit, 0, SpriteMeshType.FullRect);
                    shoutSprite.name = "fx_shout";
                }
                var root = Root(parent);
                if (root == null) return false;
                var holder = Holder(root, 0, 0, "status shout");
                holder.localScale = Vector3.zero;
                var r = Img(holder, shoutSprite, 0, 0, 0xffffff, 1, OrderFx, false);
                r.sharedMaterial = shoutMaterial;
                l.Pieces.Add(new Piece { Holder = holder, R = r, Mouth = true, Seed = Random.value });
                return true;
            }

            /// <summary>The shout at the fighter's mouth now (the hero's own, moving with his head; on others a guess from
            /// its size), blowing the way it faces, in front of it.</summary>
            void PoseShout(Look l, Piece p, float x, float feetY, int? order, Figure fig)
            {
                var body = fig != null ? fig.Body : null;
                var mouth = Anchor(l, Spot.Mouth, x, feetY, fig);
                var size = Mathf.Max(l.H, 120);
                float len = size * 1.6f, tall = size * 2f;
                p.Holder.localPosition = P(mouth.x, mouth.y);
                p.Holder.localRotation = Quaternion.identity;
                p.Holder.localScale = new Vector3(len * l.Facing, tall, 1);
                if (p.R == null) return;
                p.R.enabled = body == null || (body.enabled && body.gameObject.activeInHierarchy && body.color.a > 0.05f);
                p.R.sortingOrder = order.HasValue ? order.Value + 2 : OrderFx;
                p.R.GetPropertyBlock(shoutBlock);
                shoutBlock.SetTexture("_MainTex", shoutSprite.texture);
                shoutBlock.SetVector("_Size", new Vector4(len, tall, 0, 0));
                shoutBlock.SetFloat("_T", clock - l.Born);
                shoutBlock.SetFloat("_Seed", p.Seed);
                shoutBlock.SetFloat("_Beat", Mathf.FloorToInt(clock * PaperBeatsPerSecond));
                p.R.SetPropertyBlock(shoutBlock);
            }

            /// <summary>Places and poses `l`'s paper pieces on the fighter: a new pose each beat, popping up at the start.</summary>
            void Pose(Look l, float x, float feetY, int? order, Figure fig)
            {
                var beat = Mathf.FloorToInt(clock * PaperBeatsPerSecond);
                var newBeat = beat != l.Beat;
                l.Beat = beat;
                var t = Mathf.Clamp01((clock - l.Born) / 0.18f);
                var grow = 1 - (1 - t) * (1 - t) * (1 - t);
                foreach (var p in l.Pieces)
                {
                    if (p.Holder == null) continue;
                    if (p.Frames != null)
                    {
                        PoseFlipbook(l, p, x, feetY, order, grow);
                        continue;
                    }
                    if (p.Mouth)
                    {
                        PoseShout(l, p, x, feetY, order, fig);
                        continue;
                    }
                    if (p.Mark >= 0)
                    {
                        PoseMark(l, p, x, feetY, order, fig);
                        continue;
                    }
                    if (p.Smooth)
                    {
                        PoseFire(l, p, x, feetY, order, grow * l.Here);
                        continue;
                    }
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

            static Shader fireShader;
            static Material fireMaterial;
            static Sprite unitSprite;
            static readonly MaterialPropertyBlock fireBlock = new MaterialPropertyBlock();

            /// <summary>A fire quad (see Piece.Smooth): placed, sized and its clock moved on.</summary>
            void PoseFire(Look l, Piece p, float x, float feetY, int? order, float grow)
            {
                // At the fighter's home spot: a fire on the ground doesn't travel with it.
                p.Holder.localPosition = P(l.HomeX + p.Bx * l.Scale * l.Facing, l.HomeY + p.By * l.Scale);
                p.Holder.localRotation = Quaternion.identity;
                float w = p.Sx * l.Scale, h = p.Sy * l.Scale * grow;
                p.Holder.localScale = new Vector3(w * l.Facing, Mathf.Max(0.01f, h), 1);
                if (p.R == null) return;
                p.R.sortingOrder = order.HasValue
                    ? p.Behind ? order.Value - 3 + p.Layer : order.Value + 1 + p.Layer
                    : (p.Behind ? OrderFx - 4 : OrderFx) + p.Layer;
                p.R.GetPropertyBlock(fireBlock);
                fireBlock.SetTexture("_MainTex", unitSprite.texture);
                fireBlock.SetVector("_Size", new Vector4(w, Mathf.Max(1, h), 0, 0));
                fireBlock.SetFloat("_T", clock - l.Born);
                fireBlock.SetFloat("_Seed", p.Seed);
                fireBlock.SetFloat("_Mode", p.FireMode);
                fireBlock.SetFloat("_Curve", p.Curve);
                p.R.SetPropertyBlock(fireBlock);
            }

            /// <summary>
            /// Pins a fire quad on `l` (Fx/StatusFire.shader, mode 0 a bed of flames, 1 a pool of embers): w x h px, its
            /// bottom middle at (bx, by) from the feet. Nothing if the shader is missing.
            /// </summary>
            void AddFire(Look l, int mode, float bx, float by, float w, float h, bool behind, float seed, int layer = 0, float curve = 1)
            {
                if (fireMaterial == null)
                {
                    if (fireShader == null) fireShader = Resources.Load<Shader>("Fx/StatusFire");
                    if (fireShader == null || !fireShader.isSupported) return;
                    fireMaterial = new Material(fireShader) { name = "status fire", hideFlags = HideFlags.DontSave };
                }
                if (unitSprite == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "fx_unit", wrapMode = TextureWrapMode.Clamp };
                    var white = new Color[16];
                    for (int i = 0; i < white.Length; i++) white[i] = Color.white;
                    tex.SetPixels(white);
                    tex.Apply(false, true);
                    // One design px, its pivot at the bottom middle.
                    unitSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0), 4 * Design.PixelsPerUnit, 0, SpriteMeshType.FullRect);
                    unitSprite.name = "fx_unit";
                }
                var root = Root(parent);
                if (root == null) return;
                var holder = Holder(root, 0, 0, "status fire");
                holder.localScale = Vector3.zero;
                var r = Img(holder, unitSprite, 0, 0, 0xffffff, 1, behind ? OrderFx - 3 : OrderFx, false);
                r.sharedMaterial = fireMaterial;
                l.Pieces.Add(new Piece { Holder = holder, R = r, Bx = bx, By = by, Sx = w, Sy = h, Behind = behind, Layer = layer, Smooth = true, Seed = seed, FireMode = mode, Curve = curve });
            }

            /// <summary>A flipbook piece: on the body (it goes where the fighter goes), its frame from the look's clock.</summary>
            void PoseFlipbook(Look l, Piece p, float x, float feetY, int? order, float grow)
            {
                p.Holder.localPosition = P(x + p.Bx * l.Scale * l.Facing, feetY + p.By * l.Scale);
                p.Holder.localRotation = Quaternion.identity;
                var k = p.Sx * l.Scale * grow;
                p.Holder.localScale = new Vector3(k * l.Facing * (p.Flip ? -1 : 1), k, 1);
                if (p.R == null) return;
                var i = Mathf.FloorToInt((clock - l.Born) * p.Fps + p.FrameStart);
                p.R.sprite = p.Frames[((i % p.Frames.Length) + p.Frames.Length) % p.Frames.Length];
                p.R.sortingOrder = order.HasValue
                    ? p.Behind ? order.Value - 3 + p.Layer : order.Value + 1 + p.Layer
                    : (p.Behind ? OrderFx - 4 : OrderFx) + p.Layer;
            }

            static readonly Dictionary<string, Sprite[]> flipbooks = new Dictionary<string, Sprite[]>();

            /// <summary>
            /// An 8 x 8 sheet in Resources (frames row by row from the top left), each frame drawn 128 px big, standing on
            /// `pivotY` (a share of the frame from its bottom). Null when the sheet isn't there.
            /// </summary>
            static Sprite[] Flipbook(string path, float pivotY)
            {
                if (flipbooks.TryGetValue(path, out var got) && got != null && got.Length > 0 && got[0] != null) return got;
                var tex = Resources.Load<Texture2D>(path);
                LoadTrace.Note(path, tex != null);
                if (tex == null) return null;
                int cw = tex.width / 8, ch = tex.height / 8;
                var frames = new Sprite[64];
                for (int r = 0; r < 8; r++)
                    for (int c = 0; c < 8; c++)
                    {
                        var s = Sprite.Create(tex, new Rect(c * cw, tex.height - (r + 1) * ch, cw, ch), new Vector2(0.5f, pivotY),
                            Design.PixelsPerUnit * cw / 128f, 0, SpriteMeshType.FullRect);
                        s.name = path + "_" + (r * 8 + c);
                        frames[r * 8 + c] = s;
                    }
                return flipbooks[path] = frames;
            }

            /// <summary>Pins a flipbook on `l`: its foot at (bx, by) from the fighter's feet, `size` times the frame's 128 px.</summary>
            void AddFlipbook(Look l, Sprite[] frames, float bx, float by, float size, bool behind, bool add, float start, int layer = 0,
                bool flip = false, float alpha = 1)
            {
                var root = Root(parent);
                if (root == null || frames == null) return;
                var holder = Holder(root, 0, 0, "status flipbook");
                holder.localScale = Vector3.zero;
                var r = Img(holder, frames[0], 0, 0, 0xffffff, alpha, behind ? OrderFx - 3 : OrderFx, add);
                l.Pieces.Add(new Piece { Holder = holder, R = r, Bx = bx, By = by, Sx = size, Sy = size, Behind = behind, Layer = layer, Frames = frames, FrameStart = start, Flip = flip });
            }

            /// <summary>A scrap of burnt paper: char with a glowing edge along one side.</summary>
            static Sprite ashSprite;

            static Sprite AshSprite()
            {
                if (ashSprite != null) return ashSprite;
                var c = new Canvas(0, 0, 16, 12);
                // A curled scrap: char, its upper edge still glowing.
                c.Fill(Inside(c.D, Poly(0.5f, 5, 5, 2, 10, 1, 15, 3.5f, 12, 7, 13, 11, 7, 10, 3, 11.5f, 1.5f, 8.5f)), 0xff8a2a, 1);
                c.Fill(Inside(c.D, Poly(0.5f, 6.5f, 5, 3.6f, 10, 2.6f, 15, 5, 12, 7.5f, 13, 11, 7, 10, 3, 11.5f, 1.5f, 8.5f)), 0x24160f, 1);
                return ashSprite = c.ToSprite("fx_ash");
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

            /// <summary>Hides the fighter's soft shadow while `l` lasts (a fire on the ground takes its place).</summary>
            static void HideShadow(Look l, Figure fig)
            {
                foreach (var r in fig.Renderers)
                    if (r != null && r.name == "shadow")
                    {
                        l.Hidden = r;
                        l.HiddenColor = r.color;
                        r.color = new Color(r.color.r, r.color.g, r.color.b, 0);
                        return;
                    }
            }

            static bool LosesTurn(string id) => id == "stun" || id == "freeze";

            /// <summary>Whether a status has a look (the rest show only as chips): all but Thawed.</summary>
            static bool HasLook(string id, bool harmful) => id != "thawed";

            Look Start(string id, bool harmful, long color, float x, float feetY, float w, float h, int facing, Figure fig)
            {
                // A small body gets a smaller look: the streams are drawn scaled down from the feet, so the shapes are laid out
                // on the body as it would be at full size.
                var k = Mathf.Clamp(h / 200f, 0.55f, 1);
                var l = new Look { Id = id, Top = -h, Scale = k, Facing = facing >= 0 ? 1 : -1, Born = clock, W = w, H = h, HomeX = x, HomeY = feetY };
                w /= k;
                h /= k;
                void Add(Sprite sprite, Emit e, float prewarmMs = 0)
                {
                    var f = StreamOf(sprite, e, x, feetY, prewarmMs, k);
                    if (f != null) l.Flows.Add(f);
                }
                // The body, relative to the feet: the middle three fifths of its width, from the knees to the shoulders.
                var body = new Rect(-w * 0.3f, -h * 0.85f, w * 0.6f, h * 0.65f);
                if (OwnEvasive && id == "evasive" || OwnRegen && id == "regen" || OwnIronSkin && id == "iron_skin") return l;
                if (PaperStatusLooks && PaperLook(l, id, color, k, fig)) return l;
                switch (id)
                {
                    case "burn":
                    {
                        if (BurnStyle == 7 && fig != null && AddOutline(l, 4, Color.white, 0, 0, true) != null) break;
                        if (BurnStyle == 2 && fig != null && AddOutline(l, 1, Color.white, 0, 46 * k) != null) break;
                        if (BurnStyle == 3 && fig != null && AddOutline(l, 2, Color.white, 0, 0, true) != null)
                        {
                            // Scraps of burnt paper peeling off the singed patch by the back foot, drifting up.
                            var back = -l.Facing;
                            Add(AshSprite(), new Emit
                            {
                                Zone = new Rect(back > 0 ? w * 0.0f : -w * 0.45f, -h * 0.42f, w * 0.45f, h * 0.32f),
                                SpeedX = Val.Rand(-18, 18),
                                SpeedY = Val.Rand(-75, -40),
                                Scale = Val.Life(1.0f, 0.55f),
                                Rotate = Val.Life(0, 220),
                                AlphaOverLife = InOut(1, 0.1f, 0.4f),
                                Lifespan = Val.Rand(1300, 1800),
                                Frequency = 420,
                            }, 1200);
                            break;
                        }
                        if (BurnStyle == 6)
                        {
                            // A pre-made flipbook (vinish.dev "Burning Status Loop", CC BY 4.0; a test): a big fire behind the
                            // body, a smaller one in front of its legs, glowing (added light).
                            var fire = Flipbook("FxTest/burning_status_loop_sheet_1024", 20 / 128f);
                            if (fire != null)
                            {
                                AddFlipbook(l, fire, 0, 4, w * 1.9f / 62, true, true, 0);
                                AddFlipbook(l, fire, -w * 0.12f, 6, w * 1.15f / 62, false, true, 29, 0, true);
                                AddFlipbook(l, fire, w * 0.16f, -h * 0.42f, w * 0.7f / 62, false, true, 47);
                                break;
                            }
                        }
                        if (BurnStyle == 4)
                        {
                            // A ring of fire it stands in: tall flames behind the legs, rooted on a pool of embers that takes the
                            // shadow's place, low ones in front of the feet; the body lit warm from below.
                            AddFire(l, 0, 0, -4, w * 1.45f, h * 0.58f, true, 1.3f, 0, -1);
                            AddFire(l, 1, 0, 12, w * 1.3f, 24, true, 2.2f, 1);
                            AddFire(l, 0, w * 0.03f, 14, w * 1.25f, h * 0.22f, false, 4.1f, 0, 1);
                            if (fig != null)
                            {
                                AddOutline(l, 3, Color.white, 0, 0, true);
                                HideShadow(l, fig);
                            }
                            break;
                        }
                        if (BurnStyle == 5)
                        {
                            // Embers at its feet: the shadow turned to a glowing pool, the body lit from below by it, a few
                            // sparks rising.
                            AddFire(l, 1, 0, 13, w * 1.15f, 26, true, 2.2f);
                            if (fig != null)
                            {
                                AddOutline(l, 3, Color.white, 0, 0, true);
                                HideShadow(l, fig);
                            }
                            Add(DotSprite(), new Emit
                            {
                                Zone = new Rect(-w * 0.45f, -10, w * 0.9f, 12),
                                SpeedX = Val.Rand(-14, 14),
                                SpeedY = Val.Rand(-95, -55),
                                Scale = Val.Life(0.4f, 0.15f),
                                AlphaOverLife = InOut(1, 0.1f, 0.4f),
                                Lifespan = Val.Rand(700, 1100),
                                Tints = new[] { 0xffd24aL, 0xff9a3aL, 0xff6a2aL },
                                Frequency = 230,
                            }, 800);
                            break;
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
                        if (OwnWarCry) break;
                        if (WarCryStyle == 5 && AddShout(l)) break;
                        if (WarCryStyle == 2 && fig != null && AddOutline(l, 0, Design.Hex(color), 7 * Mathf.Max(0.7f, k), 0) != null) break;
                        if (WarCryStyle == 4)
                        {
                            // A pre-made flipbook (vinish.dev "Rage Aura Loop", CC BY 4.0; a test): red flames rising round
                            // the fighter in an oval, a ring on the ground, glowing (added light), behind it.
                            var aura = Flipbook("FxTest/rage_aura_loop_sheet_1024", 16 / 128f);
                            if (aura != null)
                            {
                                AddFlipbook(l, aura, 0, 2, h * 1.18f / 100, true, true, 0);
                                break;
                            }
                        }
                        if (WarCryStyle == 3 && fig != null)
                        {
                            // Two paper copies of the fighter fanning out behind it, leaning back, breathing open and shut.
                            var near = AddOutline(l, 0, Design.Hex(0xd9432a), 2.4f, 0);
                            var far = AddOutline(l, 0, Design.Hex(0xf2c14e), 2.4f, 0);
                            if (near != null && far != null)
                            {
                                near.Offset = new Vector2(11, 3) * k;
                                near.Turn = 3;
                                far.Offset = new Vector2(21, 6) * k;
                                far.Turn = 6;
                                break;
                            }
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
