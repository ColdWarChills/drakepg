using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// Switches for the block fight's hit looks (job 6): which version of each of the three deep hits plays, and how an
    /// ordinary monster goes down. `Old` plays the looks of before (job 4) for the same moves, for clips side by side.
    /// </summary>
    public static class BlockLooks
    {
        public static bool Old;
        /// <summary>Versions tried: the warrior's Strike, the mage's Fire, the rogue's Knives (1 = the one kept).</summary>
        public static int Slash = 1, Bolt = 1, Throw = 1;
        /// <summary>How an ordinary monster falls: 1 cut, 2 knocked away, 3 folded on the last blow.</summary>
        public const int DefaultKill = 3;
        public static int Kill = DefaultKill;
        public static bool Paper = true;
        /// <summary>Dev switch for clips of the bodies alone: every blow effect drawn in the fight's world (sheets, ribbons,
        /// bolts, sparks, scraps, stuck knives, auras) is left undrawn; the room, the fighters, the hero's afterimages and
        /// the UI (the damage numbers) stay. Screen shake and screen flashes go by the options (BlockDrive sets them).</summary>
        public static bool NoFx;
        /// <summary>The hero moves with weight (BlockEffects: the moves played in parts, the card hopping and tipping);
        /// off: his blows as before (for clips side by side).</summary>
        public static bool Weight = true;
    }

    /// <summary>
    /// Three hits made deep (job 6): the warrior's Strike, the mage's Fire and the rogue's Knives. Each in three beats (the
    /// hero's wind-up, a peak of a frame or two, a quick fade that leaves something behind) and in layers at the peak (a
    /// bright core, a flash shaped by what hit, bits thrown along the blow, something that lingers on the body or the
    /// ground). The run's size (1, 2, 3) scales the flash, the throw, the shake, the freeze and the number. Knives and the
    /// bolt are objects with a path (Flyer) aimed at a monster, never at "the right side of the stage". Pieces are pooled.
    /// </summary>
    internal sealed partial class BlockEffects
    {
        // --- size by the run: 1, 2, 3 ---
        static readonly float[] FlashOf = { 1, 1.35f, 1.85f }, KnockOf = { 18, 44, 96 }, ShakeOf = { 0, 3, 7 }, StopOf = { 0, 33, 55 }, NumberOf = { 31, 38, 48 };
        static int Sz(int run) => Mathf.Clamp(run, 1, 3) - 1;

        internal struct Blow
        {
            public float ExtraFlight;
            public int N, K, Count;
            /// <summary>Where in the line the monster it lands on stands (0 the front).</summary>
            public int Place;
            /// <summary>For one behind: where the blow passes on from (the monster in front of it), in LineTravel seconds.</summary>
            public Vector2? From;
            public bool Big, Special;
            public string Kind;
            public double Bonus;
            public bool Last => K >= Count - 1;
            public int S => Sz(N);
        }

        /// <summary>Damage the rules took that the stage has not shown landing yet (the monster's bar holds it back).</summary>
        public double Held => held;
        /// <summary>The monster the front's held damage was last taken from (the old front's, while its killing blows still fly).</summary>
        public Battle HeldFor { get; private set; }
        double held, heldShown = -1;
        bool syncHeld;
        /// <summary>Blows that arrived after their monster began to fall and drew nothing (counted for the editor checks).</summary>
        public static int LateBlows;

        /// <summary>True once each time Held changed (the screen redraws the bar after the fight is over).</summary>
        public bool HeldChanged()
        {
            if (heldShown == held) return false;
            heldShown = held;
            return true;
        }

        // ------------------------------------------------------------------ pool

        Transform pieces;
        readonly Stack<SpriteRenderer> free = new Stack<SpriteRenderer>();
        readonly Stack<Ribbon> freeRibbons = new Stack<Ribbon>();

        SpriteRenderer Take(string art, long color, float alpha = 1, int order = Fx.OrderFx, bool add = false) =>
            Take(Fx.BlockArt(art), color, alpha, order, add ? Fx.AdditiveMaterial : Fx.AlphaMaterial);

        SpriteRenderer Take(Sprite sprite, long color, float alpha, int order, Material mat)
        {
            if (pieces == null)
            {
                pieces = new GameObject("block hits").transform;
                pieces.SetParent(world, false);
            }
            SpriteRenderer r = null;
            while (free.Count > 0 && r == null) r = free.Pop();
            if (r == null)
            {
                var go = new GameObject("piece");
                go.transform.SetParent(pieces, false);
                r = go.AddComponent<SpriteRenderer>();
            }
            r.gameObject.SetActive(true);
            r.sprite = sprite;
            if (mat != null) r.sharedMaterial = mat;
            Fx.BindTexture(r);
            r.sortingOrder = order;
            r.color = Design.Hex(color, alpha);
            // Unseen until its first placing (a piece from the pool would show a frame where it was last used).
            r.transform.localScale = Vector3.zero;
            r.transform.localRotation = Quaternion.identity;
            return r;
        }

        void Give(SpriteRenderer r)
        {
            if (r == null) return;
            r.gameObject.SetActive(false);
            // a cut half carries the monster's picture and its cut in its block: not into the next use
            r.SetPropertyBlock(null);
            free.Push(r);
        }

        static void Place(SpriteRenderer r, float x, float y, float deg = 0, float sx = 1, float sy = 1)
        {
            if (r == null) return;
            r.transform.position = Design.World(x, y, r.transform.position.z);
            r.transform.localRotation = Quaternion.Euler(0, 0, -deg);
            r.transform.localScale = new Vector3(sx, sy, 1);
        }

        static void Alpha(SpriteRenderer r, float a)
        {
            if (r == null) return;
            var c = r.color;
            c.a = Mathf.Clamp01(a);
            r.color = c;
        }

        /// <summary>Run `step` (0 to 1 over `seconds` of game time) on a piece, then give it back.</summary>
        void Play(SpriteRenderer r, float seconds, Action<float> step, float delay = 0)
        {
            if (r == null) return;
            if (delay > 0) r.gameObject.SetActive(false);
            // placed now, so a piece is seen in the frame it starts (a freeze right after holds it there)
            else step(0);
            Anim.Float(0, 1, seconds, u =>
            {
                if (r == null) return;
                if (!r.gameObject.activeSelf) r.gameObject.SetActive(true);
                step(u);
            }, Ease.Linear, delay).OnComplete(() => Give(r));
        }

        /// <summary>
        /// Made as the fight is set up, not on the first blow: the hit pieces' pictures, the two shaders' materials and a
        /// few pooled pieces (the first run of a session hitched ~90 ms in the editor without it; warm, the longest frame
        /// over three runs of three knives was 19 ms).
        /// </summary>
        internal static readonly string[] Pieces = new[] { "dot", "star4", "crescent", "crescent_rim", "crescent_core", "slit", "slit_rim", "lens", "petals", "puff",
                         "scrap0", "scrap1", "scrap2", "knife", "knife_stuck", "bolt", "shard", "shard_stuck", "spikes", "spikes_rim", "spike", "ring",
                "glob", "splat", "splat_rim", "splat_hi", "drip", "drip_rim", "strip", "strip_rim",
                "sweep", "sweep_rim", "sweep_core", "gash", "gash_rim", "kite", "kite_rim", "kite_line", "flat", "flat_rim", "chev", "sq",
                "shield_l", "shield_r", "leaf", "petal", "ray", "ray_rim", "halo",
                "zap", "zap_rim", "crack", "crack_rim", "bump", "bump_rim",
                "ribbon", "ribbon_rim", "tear", "tear_rim", "rock", "flame", "flame_rim", "rift", "slab", "slab_rim", "cloud", "mound", "sun", "banner", "dart", "dart_stuck" };

        void Warm()
        {
            Fx.LoadBlockPieces();
            CutMat();
            if (Printed) foreach (var sheet in sheets) Book(sheet);
            var warm = new List<SpriteRenderer>();
            for (int i = 0; i < 24; i++) warm.Add(Take("dot", 0xffffff));
            foreach (var r in warm) Give(r);
            var ribs = new List<Ribbon>();
            for (int i = 0; i < 3; i++) ribs.Add(TakeRibbon());
            foreach (var r in ribs) GiveRibbon(r);
        }

        // ------------------------------------------------------------------ ribbons

        static Material ribbonMat;
        static readonly int ColorA = Shader.PropertyToID("_ColorA"), ColorB = Shader.PropertyToID("_ColorB"), ColorC = Shader.PropertyToID("_ColorC"),
            CoreLo = Shader.PropertyToID("_CoreLo"), CoreHi = Shader.PropertyToID("_CoreHi"), RimW = Shader.PropertyToID("_Rim"),
            Sym = Shader.PropertyToID("_Sym"), AlphaId = Shader.PropertyToID("_Alpha");

        /// <summary>A flat cut-paper strip along points (design px): a sword's arc, a bolt's or a knife's trail.</summary>
        sealed class Ribbon
        {
            public GameObject Go;
            Mesh mesh;
            MeshRenderer mr;
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            readonly List<Vector3> verts = new List<Vector3>();
            readonly List<Vector2> uvs = new List<Vector2>();
            readonly List<int> tris = new List<int>();

            public Ribbon(Transform parent)
            {
                if (ribbonMat == null)
                {
                    var sh = Resources.Load<Shader>("Fx/BlockRibbon");
                    if (sh != null) ribbonMat = new Material(sh) { name = "Block ribbon" };
                }
                Go = new GameObject("ribbon");
                Go.transform.SetParent(parent, false);
                Go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                mesh = new Mesh { name = "ribbon" };
                mesh.MarkDynamic();
                Go.AddComponent<MeshFilter>().sharedMesh = mesh;
                mr = Go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ribbonMat;
            }

            public void Look(long fill, long band, long rim, float bandLo, float bandHi, float rimWidth, bool sym, int order)
            {
                mr.sortingOrder = order;
                block.SetColor(ColorA, Design.Hex(fill));
                block.SetColor(ColorB, Design.Hex(band));
                block.SetColor(ColorC, Design.Hex(rim));
                block.SetFloat(CoreLo, bandLo);
                block.SetFloat(CoreHi, bandHi);
                block.SetFloat(RimW, rimWidth);
                block.SetFloat(Sym, sym ? 1 : 0);
                block.SetFloat(AlphaId, 1);
                mr.SetPropertyBlock(block);
            }

            public void SetAlpha(float a)
            {
                block.SetFloat(AlphaId, a);
                mr.SetPropertyBlock(block);
            }

            /// <summary>
            /// The strip along `pts` (design px), `half(u)` px each side at u (0 tail, 1 head). `outer` +1: the rim is on the
            /// left of the way it runs (y down), -1 on its right.
            /// </summary>
            public void Set(IList<Vector2> pts, Func<float, float> half, int outer = 1)
            {
                verts.Clear();
                uvs.Clear();
                tris.Clear();
                int n = pts.Count;
                if (n >= 2)
                {
                    for (int i = 0; i < n; i++)
                    {
                        var a = pts[Mathf.Max(0, i - 1)];
                        var b = pts[Mathf.Min(n - 1, i + 1)];
                        var tan = (b - a).normalized;
                        var nor = new Vector2(tan.y, -tan.x) * outer;
                        float u = i / (float)(n - 1), w = Mathf.Max(0, half(u));
                        var p = pts[i];
                        verts.Add(Design.World(p.x + nor.x * w, p.y + nor.y * w));
                        verts.Add(Design.World(p.x - nor.x * w, p.y - nor.y * w));
                        uvs.Add(new Vector2(u, 1));
                        uvs.Add(new Vector2(u, -1));
                        if (i > 0)
                        {
                            int k = i * 2;
                            tris.Add(k - 2); tris.Add(k - 1); tris.Add(k);
                            tris.Add(k - 1); tris.Add(k + 1); tris.Add(k);
                        }
                    }
                }
                mesh.Clear();
                mesh.SetVertices(verts);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
            }
        }

        Ribbon TakeRibbon()
        {
            if (pieces == null)
            {
                pieces = new GameObject("block hits").transform;
                pieces.SetParent(world, false);
            }
            Ribbon r = null;
            while (freeRibbons.Count > 0 && (r == null || r.Go == null)) r = freeRibbons.Pop();
            if (r == null || r.Go == null) r = new Ribbon(pieces);
            r.Go.SetActive(true);
            return r;
        }

        void GiveRibbon(Ribbon r)
        {
            if (r?.Go == null) return;
            r.Go.SetActive(false);
            freeRibbons.Push(r);
        }

        // ------------------------------------------------------------------ flyers

        /// <summary>
        /// A thing in flight (a knife, a bolt): from a point to a spot on a monster (followed while it flies, so a monster
        /// knocked back is still hit where aimed), along a slight arc, in `seconds`; `draw` places it each frame (position,
        /// heading in degrees, 0-1); `arrive` lands the hit. Later a flyer may go on to the next monster in a line.
        /// </summary>
        void Fly(Vector2 from, Foe target, Vector2 offset, float seconds, float arc, Action<Vector2, float, float> draw, Action arrive)
        {
            Vector2 aim = from;
            Vector2 To() => aim = target != null && target.Fig != null ? new Vector2(target.X + offset.x, target.Aim + offset.y) : aim;
            Vector2 prev = from;
            bool broke = false;
            To();
            Anim.Float(0, 1, seconds, u =>
            {
                var to = To();
                var p = Vector2.Lerp(from, to, u) + new Vector2(0, -arc * 4 * u * (1 - u));
                var d = p - prev;
                float heading = d.sqrMagnitude > .01f ? Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg : Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg;
                prev = p;
                // A drawing that throws must not stop the flight (the tween would end without landing its blow).
                try { draw(p, heading, u); }
                catch (Exception e)
                {
                    if (!broke) Debug.LogException(e);
                    broke = true;
                }
            }, Ease.Linear).OnComplete(() =>
            {
                last = To();
                arrive();
            });
        }

        /// <summary>Where the last flyer landed.</summary>
        Vector2 last;

        // ------------------------------------------------------------------ things that stay on a monster

        /// <summary>A knife stuck in a monster, or a mark on it: placed relative to its feet, following it.</summary>
        sealed class Stuck
        {
            public SpriteRenderer R, Under;
            public float Dx, Dy, Angle, Wobble, Clock, Life = -1, Age, Sx = 1, Sy = 1;
            public bool Knife;
            /// <summary>Its spot on the picture (figure space at rest, as Bend.At takes it), and the picture's own turn
            /// there when it stuck (design degrees): it turns with the paper from then on.</summary>
            public Vector2 Spot;
            public float Turn;
            public bool OnPicture;
            // --- the kinds' leftovers (BlockKinds.cs) ---
            /// <summary>Stays while the monster has this status (a grace of `Grace` s first, as the status lands after the
            /// hit), then shrinks away; null: by Life as before.</summary>
            public string Until;
            public float Grace = .7f;
            /// <summary>Falls to the ground like a knife when the monster goes down (an ice shard).</summary>
            public bool Drops;
            /// <summary>Grows down its picture over this many seconds to `DripTo` times its length (a poison drip).</summary>
            public float Drip, DripTo = 1, Next;
            /// <summary>A Bleed ribbon (one drops off at each tick).</summary>
            public bool Ribbon;
            /// <summary>The drops' colours (null: Poison's greens).</summary>
            public long[] Tints;
            /// <summary>Flaps in the wind: degrees each way and how fast (a torn strip).</summary>
            public float Flutter, FlutterRate = 17;
        }

        // A spot's next point up the picture, to read how the picture is turned there.
        static readonly Vector2 Up = new Vector2(0, .05f);

        // Where the monster draws a spot of its picture now (design px): its soft bones, then a recoil's fold.
        static Vector2 Drawn(Foe t, Vector2 spot)
        {
            var art = t.Fig.ArtRoot;
            var bend = t.Fig.Bend;
            Vector2 q = bend != null ? bend.At(spot, out _) : spot;
            var w = art.TransformPoint(new Vector3(q.x, q.y, 0));
            if (t.Stock != null)
            {
                var s = t.Stock.Shift(spot);
                w += new Vector3(s.x, s.y, 0);
            }
            return Design.FromWorld(w);
        }

        static float TurnAt(Foe t, Vector2 spot)
        {
            var d = Drawn(t, spot + Up) - Drawn(t, spot);
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        // The picture's spot drawn at design point (x, y) now: undo the bones and fold by a few corrections.
        static Vector2 SpotAt(Foe t, float x, float y)
        {
            var art = t.Fig.ArtRoot;
            var target = new Vector2(x, y);
            var p = (Vector2)art.InverseTransformPoint(Design.World(x, y));
            for (int i = 0; i < 6; i++)
            {
                var miss = target - Drawn(t, p);
                if (miss.sqrMagnitude < .01f) break;
                var step = art.InverseTransformVector(new Vector3(miss.x, -miss.y, 0) / Design.PixelsPerUnit);
                p += new Vector2(step.x, step.y);
            }
            return p;
        }

        const int MaxKnives = 6;

        void Stick(Foe t, Stuck s, float x, float y)
        {
            float rel = t.Fig.transform.localScale.y / Mathf.Max(.001f, t.Scale);
            s.Dx = (x - t.X) / rel;
            s.Dy = (y - Ground) / rel;
            // On its printed spot from now on (through the monster's lean, squash and breath and a recoil's fold).
            if (t.Fig.ArtRoot != null)
            {
                s.Spot = SpotAt(t, x, y);
                s.Turn = TurnAt(t, s.Spot);
                s.OnPicture = true;
            }
            t.Stuck.Add(s);
            // placed at once: a monster that dies on this blow drops it from here, not from where the piece was last used
            Place(s.R, x, y, s.Angle, s.Sx, s.Sy);
            Place(s.Under, x, y, s.Angle, s.Sx, s.Sy);
            if (!s.Knife) return;
            int knives = 0;
            foreach (var k in t.Stuck) if (k.Knife) knives++;
            if (knives <= MaxKnives) return;
            var oldest = t.Stuck.Find(k => k.Knife);
            t.Stuck.Remove(oldest);
            DropKnife(oldest, x: oldest.R != null ? Design.FromWorld(oldest.R.transform.position).x : t.X);
        }

        // Each frame: knives wobble after a blow, marks fade, and all of them are placed on the monster.
        void FollowStuck(Foe t, float dt)
        {
            if (t.Stuck.Count == 0 || t.Fig == null) return;
            for (int i = t.Stuck.Count - 1; i >= 0; i--)
            {
                var s = t.Stuck[i];
                s.Clock += dt;
                s.Wobble *= Mathf.Exp(-dt * 7);
                // a status-bound piece: once its grace is over and the status is not on, it goes
                if (s.Until != null && s.Life <= 0 && s.Clock > s.Grace && !FoeHas(t, s.Until))
                {
                    s.Life = .01f;
                    s.Age = 0;
                }
                if (s.Life > 0)
                {
                    s.Age += dt;
                    if (s.Age >= s.Life + .22f)
                    {
                        Give(s.R);
                        Give(s.Under);
                        t.Stuck.RemoveAt(i);
                    }
                }
            }
            PlaceStuck(t);
            Drops(t);
        }

        // The stuck things on their spots of the picture as it is drawn now; again after a recoil frame is drawn (the
        // paper's Drawn), as it moves after this frame's Step.
        void PlaceStuck(Foe t)
        {
            if (t.Stuck.Count == 0 || t.Fig == null) return;
            float rel = t.Fig.transform.localScale.y / Mathf.Max(.001f, t.Scale);
            float relX = Mathf.Abs(t.Fig.transform.localScale.x) / Mathf.Max(.001f, t.Scale);
            foreach (var s in t.Stuck)
            {
                float deg = s.Angle + s.Wobble * Mathf.Sin(s.Clock * 38) + s.Flutter * Mathf.Sin(s.Clock * s.FlutterRate + s.Dx);
                float x, y;
                if (s.OnPicture)
                {
                    var at = Drawn(t, s.Spot);
                    x = at.x;
                    y = at.y;
                    deg += Mathf.DeltaAngle(s.Turn, TurnAt(t, s.Spot));
                }
                else
                {
                    x = t.X + s.Dx * relX;
                    y = Ground + s.Dy * rel;
                }
                float shrink = s.Life > 0 ? 1 - Mathf.Clamp01((s.Age - s.Life) / .22f) : 1;
                float sy = s.Sy * shrink, sx = s.Sx;
                // a drip runs down from where it landed, quick then slow
                if (s.Drip > 0)
                {
                    float u = Mathf.Clamp01(s.Clock / s.Drip);
                    sy *= Mathf.Lerp(.25f, s.DripTo, 1 - (1 - u) * (1 - u));
                    sx *= Mathf.Lerp(1.15f, 1, u);
                }
                // a strip in the wind: its free end beats in and out
                if (s.Flutter > 0) sx *= 1 + .14f * Mathf.Sin(s.Clock * s.FlutterRate * 1.7f + s.Dy);
                Place(s.R, x, y, deg, sx, sy);
                if (s.Under != null) Place(s.Under, x, y, deg, sx, sy);
            }
        }

        // Knives fall to the ground as the monster goes down (spinning a little, lying a moment, fading); marks fade.
        void DropStuck(Foe t)
        {
            foreach (var s in t.Stuck)
            {
                if ((s.Knife || s.Drops) && s.R != null) DropKnife(s, Design.FromWorld(s.R.transform.position).x);
                else
                {
                    var r = s.R;
                    var u = s.Under;
                    Play(r, .12f, v => Alpha(r, 1 - v));
                    if (u != null) Play(u, .12f, v => Alpha(u, 1 - v));
                }
            }
            t.Stuck.Clear();
        }

        void DropKnife(Stuck s, float x)
        {
            var r = s.R;
            if (r == null) return;
            var p0 = Design.FromWorld(r.transform.position);
            float a0 = s.Angle, spin = Random.Range(-260f, 260f), vx = Random.Range(-60f, 40f), vy = Random.Range(-160f, -60f);
            float floor = Ground - 4 + Random.Range(-6f, 6f);
            // short: gone before the next monster walks over the spot
            Play(r, .55f, u =>
            {
                float t = u * .55f, y = p0.y + vy * t + 1100 * t * t, xx = p0.x + vx * t;
                bool down = y >= floor;
                float ang = down ? 180 * Mathf.Round((a0 + spin * Mathf.Min(t, .3f)) / 180f) + 8 : a0 + spin * t;
                Place(r, xx, Mathf.Min(y, floor), ang, s.Sx, s.Sy);
                Alpha(r, u < .6f ? 1 : 1 - (u - .6f) / .4f);
            });
        }

        // ------------------------------------------------------------------ the hero's blow

        float lungeAge = 9, lungeWind = .1f, lungeStrike = .06f, lungeAmp;

        // The hero's body along the blow: back a little in the wind-up, forward at the impact, home after (design px).
        float LungeX(float dt)
        {
            lungeAge += dt;
            float a = lungeAge, w = lungeWind, s = lungeStrike;
            float pull = Printed ? .32f : .14f;
            if (a < w) return -lungeAmp * pull * Mathf.Sin(a / w * Mathf.PI * .5f);
            if (a < w + s)
            {
                float u = (a - w) / s;
                return lungeAmp * Mathf.Lerp(-pull, 1, u * u * (3 - 2 * u));
            }
            float b = a - w - s;
            if (b < .08f) return lungeAmp;
            float r = Mathf.Clamp01((b - .08f) / .32f);
            // A small overshoot as the front foot takes the body's weight.
            float follow = Printed ? .095f * Mathf.Sin(Mathf.PI * 2 * r) : 0;
            return lungeAmp * (1 - r * r * (3 - 2 * r) + follow);
        }

        /// <summary>The doll's own move on new timing: wind-up, a quick strike, held at the impact, then recover.</summary>
        int Blow2(string move, float wind, float strike, float hold, float amp)
        {
            int id = ++gesture;
            lungeAge = 0;
            lungeWind = wind;
            lungeStrike = strike;
            lungeAmp = amp;
            doll?.Wind(move, wind);
            hero.Bend?.Pose(12, .13f, wind + strike);
            Anim.After(wind, () => { if (id == gesture) doll?.Strike(strike); });
            Anim.After(wind + strike, () => { if (id == gesture) doll?.Impact(); });
            Anim.After(wind + strike + hold, () => { if (id == gesture) doll?.Recover(.24f); });
            return id;
        }

        bool Ends(out Vector2 grip, out Vector2 tip)
        {
            grip = tip = default;
            return doll != null && hero.Body != null && doll.WeaponEnds(hero.Body.transform, out grip, out tip);
        }

        Vector2 HandNow()
        {
            if (doll != null && hero.Body != null && doll.HandAt(hero.Body.transform, out var at)) return at;
            return Hand;
        }

        // ------------------------------------------------------------------ the monster takes it

        void Push(Foe t, float px, bool add)
        {
            t.ShoveFrom = t.ShoveNow;
            t.ShoveTo = add ? Mathf.Min(120, Mathf.Max(0, t.ShoveNow) + px) : Mathf.Max(t.ShoveNow, px);
            t.ShoveAge = 0;
        }

        static float ShoveAt(Foe t)
        {
            float a = t.ShoveAge;
            if (a < .06f)
            {
                float u = a / .06f;
                return Mathf.Lerp(t.ShoveFrom, t.ShoveTo, 1 - (1 - u) * (1 - u));
            }
            if (a < .14f) return t.ShoveTo;
            float r = Mathf.Clamp01((a - .14f) / .42f);
            return t.ShoveTo * (1 - r * r * (3 - 2 * r));
        }

        // The peak on the monster: thrown back by the run's size, squashed, a frame of colour, a freeze and a shake.
        void Takes(Foe t, Blow b, long flash, bool full = true)
        {
            int s = b.S;
            Push(t, full ? KnockOf[s] : 7, !full);
            t.Squash = full ? 1 + .55f * s : .5f;
            t.Tilt = full ? -(4 + 5 * s) : -3;
            foreach (var k in t.Stuck) if (k.Knife) k.Wobble += full ? 9 + 4 * s : 6;
            if (!full) return;
            // A finisher takes the camera once, on its last primary hit. The number of
            // knives, or the number of enemies in the line, never multiplies the stop.
            if (Laddered && b.Place == 0 && b.Last && s > 0 && HasAccent(b))
            {
                FinishAccent(t, b, flash);
                return;
            }
            if (StopOf[s] > 0 && b.Place == 0)
            {
                Fx.HitStop(StopOf[s] * Anim.Speed);
                Flash(t.Fig, 1, flash);
            }
            else Flash(t.Fig, 20, flash);
            if (ShakeOf[s] > 0 && b.Place == 0) GameRoot.I.Shake(.1f + .03f * s, ShakeOf[s]);
            if (s >= 1) Fx.Dust(world, t.X + 30, Ground, 2 + 3 * s, Design.Depth(Ground) + 1);
        }

        long[] BitsOf(Foe t) => new[] { t.Def.Look.Color, t.Def.Look.Accent, 0xefe7d2L, t.Def.Look.Color };

        // Paper scraps in the monster's own colours, thrown along the blow (`dir` degrees, y down), falling and spinning.
        void Scraps(float x, float y, long[] colors, int count, float dir, float spread, float speed)
        {
            for (int i = 0; i < 3; i++)
                Fx.BlockBurst(world, x, y, "scrap" + i, Mathf.CeilToInt(count / 3f), new Fx.Emit
                {
                    Speed = Fx.Val.Rand(speed * .45f, speed),
                    Angle = Fx.Val.Rand(dir - spread, dir + spread),
                    Rotate = Fx.Val.Life(Random.Range(0, 360), Random.Range(-720, 720)),
                    Scale = Fx.Val.Rand(.8f, 1.3f),
                    AlphaOverLife = (u, _) => u < .7f ? 1 : 1 - (u - .7f) / .3f,
                    GravityY = 1100,
                    Lifespan = Fx.Val.Rand(420, 700),
                    Tints = colors,
                    Order = Fx.OrderFx - 1,
                });
        }

        // Hard spark lines flying along the blow.
        void Sparks(float x, float y, int count, float dir, float spread, long color, float speed = 1000, float life = 150)
        {
            Fx.BlockBurst(world, x, y, "lens", count, new Fx.Emit
            {
                Speed = Fx.Val.Rand(speed * .55f, speed),
                Angle = Fx.Val.Rand(dir - spread, dir + spread),
                FaceVelocity = 0,
                ScaleX = Fx.Val.Life(1.1f, .2f),
                ScaleY = 1,
                Lifespan = life,
                Tints = new[] { color, 0xffffffL },
                Order = Fx.OrderFx + 2,
            });
        }

        // A bright core: a white star that pops and is gone in a few frames, over a cream disc.
        void Core(float x, float y, float size, long under = 0xfff3c8)
        {
            var d = Take("dot", under, 1, Fx.OrderFx + 3);
            var st = Take("star4", 0xffffff, 1, Fx.OrderFx + 4);
            float spin = Random.Range(0, 45f);
            Play(d, .09f, u =>
            {
                float s = size * Mathf.Lerp(1.3f, 2.2f, Mathf.Min(1, u * 2.5f));
                Place(d, x, y, 0, s, s);
                Alpha(d, u < .5f ? 1 : 1 - (u - .5f) * 2);
            });
            Play(st, .1f, u =>
            {
                float s = size * (u < .3f ? Mathf.Lerp(1.4f, 2.4f, u / .3f) : Mathf.Lerp(2.4f, .6f, (u - .3f) / .7f));
                Place(st, x, y, spin + 30 * u, s, s);
            });
        }

        // ------------------------------------------------------------------ the slash (the warrior's Strike)

        static readonly float[] SlashWind = { .09f, .1f, .12f };
        const float SlashStrike = .06f;
        // The weight's parts by the run (clip times of the attack move, seconds): how far into its draw-back, how long the
        // contact is held, how deep the lunge sinks meanwhile, the way home.
        static readonly float[] SlashPull = { .25f, .34f, .43f }, SlashHold = { .09f, .15f, .24f }, SlashSink = { .6f, .65f, .7f },
            SlashBack = { .3f, .36f, .44f };

        void SlashHero(int n)
        {
            int s = Sz(n);
            float w = SlashWind[s];
            // a bigger run: deeper into the draw-back, a longer contact, further on a higher hop, tipped and squashed more
            int id = BlockLooks.Weight
                ? Swing(SlashPull[s], w, SlashStrike, SlashHold[s], SlashSink[s], SlashBack[s], s == 0 ? 0 : 3, s == 2 ? 80 : 11 + 24 * s, s == 2 ? 32 : 4 + 8 * s, s == 2 ? 19 : 3 + 5 * s, .022f + .04f * s)
                : Blow2("attack", w, SlashStrike, Printed ? .046f + .015f * s : .07f, 34 + 12 * s);
            if (Printed && s > 0) Anim.After(w, () =>
            {
                if (id == gesture) Fx.Dust(world, home - 27, Ground, 3 + s);
            });
            // A glint on the blade as it is raised: the wind-up the eye catches.
            Anim.After(w * .6f, () =>
            {
                if (id != gesture || !Ends(out _, out var tip0)) return;
                var g = Take("star4", 0xffffff, 1, Fx.OrderFx + 4);
                var tip = tip0;
                Play(g, .09f, u =>
                {
                    if (id == gesture && Ends(out _, out var now)) tip = now;
                    float sc = (.3f + .5f * Mathf.Sin(u * Mathf.PI)) * (1 + .25f * s);
                    Place(g, tip.x, tip.y, 45 * u, sc, sc);
                });
            });
            // the run ladder: a tap is the cut alone, no arc behind the blade
            if (!(Laddered && s == 0)) Arc(id, s, w, SlashStrike);
        }

        // The cut-paper arc behind the blade: the tip's way from the raised sword down to the blow, drawn as it goes
        // (round the hand), then eaten from its tail.
        void Arc(int id, int s, float wind, float strike, long fill = 0xffcf55, long band = 0xffffff, long rim = 0xfff8ea)
        {
            if (BlockLooks.Slash == 2) return;
            // The blade's tip where the strike begins (the top of the wind-up) and where it is now, round the hand: the
            // arc runs the way a forward blow goes (clockwise on screen), a true circle, so a few samples draw it smooth.
            Vector2 a0 = default;
            bool have = false;
            Ribbon rib = null;
            float half = 9 + 5 * s;
            List<Vector2> pts = null;
            List<Vector2> Circle(Vector2 grip, Vector2 tip)
            {
                var p = new List<Vector2>();
                var da = a0 - grip;
                var db = tip - grip;
                float angA = Mathf.Atan2(da.y, da.x) * Mathf.Rad2Deg, angB = Mathf.Atan2(db.y, db.x) * Mathf.Rad2Deg;
                float sweep = Mathf.Repeat(angB - angA, 360);
                if (sweep > 250) sweep -= 360;
                float rA = da.magnitude * 1.04f, rB = db.magnitude * 1.04f;
                for (int k = 0; k <= 16; k++)
                {
                    float u = k / 16f, ang = (angA + sweep * u) * Mathf.Deg2Rad, r = Mathf.Lerp(rA, rB, u);
                    p.Add(grip + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r);
                }
                return p;
            }
            Func<float, float> width = u => half * Mathf.Pow(u, 1.3f) * (u > .85f ? 1 - (u - .85f) / .15f * .5f : 1);
            Anim.After(wind, () =>
            {
                if (id != gesture || !Ends(out _, out var tip)) return;
                a0 = tip;
                have = true;
            });
            Anim.Float(0, 1, strike + .017f, u =>
            {
                if (!have || id != gesture || !Ends(out var g, out var tip)) return;
                rib ??= TakeRibbon();
                rib.Look(fill, band, rim, -.95f, -.4f, .28f, false, Fx.OrderFx + 1);
                pts = Circle(g, tip);
                rib.Set(pts, width, ArcOuter(pts));
            }, Ease.Linear, wind + .017f).OnComplete(() =>
            {
                if (rib == null || pts == null) return;
                int outer = ArcOuter(pts);
                var r = rib;
                var p = pts;
                // Eaten from the tail and thinned in a few frames: it leaves no glow.
                Anim.Float(0, 1, .1f, v =>
                {
                    if (r.Go == null) return;
                    float tail = v;
                    r.Set(p, u => u < tail ? 0 : width(u) * (1 - v * .6f), outer);
                }, Ease.Linear).OnComplete(() => GiveRibbon(r));
            });
        }

        // The rim goes on the outside of the swing (away from the hand).
        static int ArcOuter(List<Vector2> pts)
        {
            if (pts.Count < 3) return 1;
            var a = pts[0];
            var b = pts[pts.Count / 2];
            var c = pts[pts.Count - 1];
            float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            return cross > 0 ? -1 : 1;
        }

        void SlashLand(Foe t, BattleEvent e, Blow b)
        {
            // the run ladder (BlockLadder.cs) on the front; the ones behind take the sweep carried on as before
            if (Laddered && b.Place == 0)
            {
                StrikeLadder(t, e, b);
                if (b.K == 0) StrikeCarry(t, b);
                return;
            }
            int s = b.S;
            float f = FlashOf[s];
            float x = t.X - FoeWidth(t) * .16f, y = t.Aim - 6;
            // the cut runs down and forward, the way the blade went
            const float cut = 32;
            t.Paper?.Hit(x + 20, y, .3f + .25f * s, e.Element);
            Core(x, y, .55f * f);
            if (Printed && e.Damage > 0) StrikePaper(t, x, y, s);
            else ClassicCut(x, y, cut, f);
            // Bits along the blow: paper scraps in its colours and a few hard sparks.
            Scraps(x + 20, y, BitsOf(t), 6 + 5 * s, cut, 34, 380 + 140 * s);
            Sparks(x + 10, y, 4 + 3 * s, cut, 22, 0xffe08a, 900 + 250 * s);
            MarkCut(t, e, b, x, y, cut, s);
            // Strike goes through: the sweep carries on down the line from the front's cut
            if (b.Place == 0 && b.K == 0) StrikeCarry(t, b);
        }

        void ClassicCut(float x, float y, float cut, float f)
        {
            var rim = Take("crescent_rim", 0xfff6e2, 1, Fx.OrderFx + 1);
            var main = Take("crescent", BlockLooks.Slash == 2 ? 0xfff0c8 : 0xffb93a, 1, Fx.OrderFx + 2);
            var core = Take("crescent_core", 0xffffff, 1, Fx.OrderFx + 3);
            float deg0 = cut - 50;
            foreach (var r in new[] { rim, main, core })
            {
                var rr = r;
                Play(rr, .15f, u =>
                {
                    float grow = u < .25f ? Mathf.Lerp(.92f, 1.06f, u / .25f) : 1.06f + .08f * (u - .25f);
                    float thin = u < .35f ? 1 : 1 - (u - .35f) / .65f;
                    float slide = 22 * u;
                    float sc = f * .62f * grow;
                    Place(rr, x + 20 + slide * Mathf.Cos(cut * Mathf.Deg2Rad), y + slide * Mathf.Sin(cut * Mathf.Deg2Rad), deg0 + 22 * Mathf.Min(1, u * 3),
                        sc * thin, sc);
                });
            }
        }

        void MarkCut(Foe t, BattleEvent e, Blow b, float x, float y, float cut, int s)
        {
            // What lingers: the cut left on the body for a moment.
            var mark = new Stuck { R = Take("slit", 0x3a1c16, 1, Fx.OrderFx - 3), Under = Take("slit_rim", 0xfff3dc, 1, Fx.OrderFx - 4), Angle = cut + Random.Range(-6, 6f),
                Life = .55f, Sx = .55f + .2f * s, Sy = 1.5f + .3f * s };
            Stick(t, mark, x + 26, y + 4);
            AimDefeat(t, e, new Vector2(x + 26, y + 4), mark.Angle);
            Takes(t, b, 0xfff4dc);
        }

        // ------------------------------------------------------------------ the bolt (the mage's Fire)

        static readonly float[] Gather = { .13f, .15f, .19f };
        const float BoltFlight = .222f;

        void BoltHero(Foe t, int n)
        {
            int s = Sz(n);
            float g = Gather[s] * gatherScale;
            // the bolt leaves at the end of the gather: the staff swung down to point at the monster then, the card pushed back by it
            int id = BlockLooks.Weight
                ? StaffGesture(g, s, () => Throw(g, .13f + .08f * s, .6f + .05f * s, .3f + .06f * s, 1 + s, s == 2 ? 69 : 8 + 22 * s, s == 2 ? 36 : 3 + 8 * s, 3 + 6 * s, .02f + .034f * s))
                : Blow2("cast", g, .05f, .08f, -9 - 3 * s);
            // The gather at the staff's head: a flame that grows there and embers pulled in.
            var rim = Take("dot", 0xfff3dc, 1, Fx.OrderFx + 1);
            var outer = Take("dot", 0xff5f1f, 1, Fx.OrderFx + 2);
            var inner = Take("dot", 0xffc23a, 1, Fx.OrderFx + 3);
            float size = .8f + .28f * s;
            var embers = new List<(SpriteRenderer r, float a, float d)>();
            for (int i = 0; i < 5 + 2 * s; i++)
                embers.Add((Take("dot", i % 2 == 0 ? 0xffb347 : 0xff6a1f, 1, Fx.OrderFx + 1), Random.Range(0, 360f), Random.Range(42, 74f)));
            Vector2 at = Ends(out _, out var tip0) ? tip0 : Hand;
            Anim.Float(0, 1, g, u =>
            {
                // the staff's head (a reading far from the hand, as the doll changes pose, is skipped)
                if (Ends(out _, out var tip) && (tip - HandNow()).sqrMagnitude < 160 * 160) at = tip;
                float wob = 1 + .08f * Mathf.Sin(u * 40);
                float sc = size * Mathf.Lerp(.15f, 1, u) * wob;
                Place(rim, at.x, at.y, 0, sc * 1.25f, sc * 1.25f);
                Place(outer, at.x, at.y, 0, sc, sc);
                Place(inner, at.x, at.y, 0, sc * .55f, sc * .55f);
                foreach (var (r, a, d) in embers)
                {
                    float dd = d * (1 - u), aa = (a + 160 * u) * Mathf.Deg2Rad;
                    Place(r, at.x + Mathf.Cos(aa) * dd, at.y + Mathf.Sin(aa) * dd, 0, .16f, .16f);
                }
            }, Ease.QuadIn).OnComplete(() =>
            {
                Give(rim);
                Give(outer);
                Give(inner);
                foreach (var em in embers) Give(em.r);
            });
        }

        // One fire bolt for the run (its one hit): it leaves the staff's head once the gather is done and lands the hit.
        void BoltFly(Foe t, BattleEvent e, Blow b, Action land)
        {
            int s = b.S;
            var from = b.From ?? (Ends(out _, out var tip) ? tip : Hand);
            if (LabBolt(t, b, from, land)) return;
            var bird = Printed ? Book("Crane") : null;
            var bolt = bird == null ? Take("bolt", 0xffffff, 1, Fx.OrderFx + 3)
                : Take(bird[0], 0xffffff, 1, Fx.OrderFx + 3, Fx.AlphaMaterial);
            var rib = TakeRibbon();
            rib.Look(0xff6a1f, 0xffbf3a, 0xfff3dc, -.45f, .45f, .22f, true, Fx.OrderFx + 2);
            var trail = new List<Vector2>();
            float sc = (1 + .3f * s) * (b.From != null ? .8f : 1), lastEmber = 0;
            float exitAngle = 0;
            if (b.From == null) Sfx.Play("fireball");
            Fly(from, t, new Vector2(-FoeWidth(t) * .2f, 0), FlightOf(b, BoltFlight + b.ExtraFlight), b.From != null ? 8 : Printed ? 33 + s * 12 : 16, (p, heading, u) =>
            {
                exitAngle = heading;
                float flick = 1 + .07f * Mathf.Sin(u * 60);
                if (bird != null)
                {
                    bolt.sprite = bird[Mathf.Min(15, (int)(u * 16))];
                    float scale = .94f + .44f * s;
                    var tangent = new Vector2(Mathf.Cos(heading * Mathf.Deg2Rad), Mathf.Sin(heading * Mathf.Deg2Rad));
                    var center = p - tangent * (36 * scale);
                    Place(bolt, center.x, center.y, heading + 5, scale * flick, scale / flick);
                    p = center - tangent * 12;
                }
                else Place(bolt, p.x, p.y, heading, sc * flick, sc / flick);
                trail.Add(p);
                // a short tail: the last ~120 px of its way
                while (trail.Count > 2 && (trail[trail.Count - 1] - trail[1]).magnitude > 120) trail.RemoveAt(0);
                if (trail.Count >= 2 && (trail[trail.Count - 1] - trail[0]).magnitude > 120)
                {
                    var head = trail[trail.Count - 1];
                    trail[0] = head + (trail[0] - head).normalized * 120;
                }
                rib.Set(trail, v => 11 * sc * v);
                if (u - lastEmber > .2f)
                {
                    lastEmber = u;
                    Fx.BlockBurst(world, p.x, p.y, "dot", 2, new Fx.Emit
                    {
                        SpeedX = Fx.Val.Rand(-90, -20), SpeedY = Fx.Val.Rand(-40, 30), GravityY = 300,
                        Scale = Fx.Val.Life(.22f, 0), Lifespan = 260, Tints = new[] { 0xffb347L, 0xff6a1fL }, Order = Fx.OrderFx + 1,
                    });
                }
            }, () =>
            {
                Give(bolt);
                AimDefeat(t, e, last, exitAngle);
                var r = rib;
                var pts = new List<Vector2>(trail);
                Anim.Float(0, 1, .08f, v => { if (r.Go != null) r.Set(pts, w => w < v ? 0 : 11 * sc * w * (1 - v)); }, Ease.Linear).OnComplete(() => GiveRibbon(r));
                land();
            });
        }

        void BoltLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float f = FlashOf[s];
            float x = t.X - FoeWidth(t) * .2f, y = t.Aim;
            t.Paper?.Hit(x + 15, y, .3f + .25f * s, "fire");
            if (t.Fatal?.Hit == e)
            {
                // Light the torn edge from behind. A full-size burst hides the hole on a pixie.
                float span = Mathf.Min(FoeWidth(t), t.Fig.TopY);
                Core(x, y, t.Fatal.Small ? .14f : .28f, 0xfff0a8);
                Sheet("Blaze", x, y, span, .2f, Design.Depth(Ground) - 1, -13);
                Takes(t, b, 0xffe9b0);
                return;
            }
            Core(x, y, (Printed ? .47f : .6f) * f, 0xfff0a8);
            if (Printed && e.Damage > 0) BurstPaper(t, x, y, s);
            else ClassicFlame(x, y, f);
            Embers(t, b, s, x, y);
        }

        void ClassicFlame(float x, float y, float f)
        {
            var layers = new[] { Take("petals", 0xfff3dc, 1, Fx.OrderFx + 1), Take("petals", 0xff5f1f, 1, Fx.OrderFx + 2), Take("petals", 0xffb52e, 1, Fx.OrderFx + 3) };
            float[] size = { 1.16f, 1, .62f }, turn = { 12, 18, -30 };
            float spin0 = Random.Range(0, 45f);
            for (int i = 0; i < 3; i++)
            {
                var r = layers[i];
                float sz = size[i] * f * (BlockLooks.Bolt == 2 ? 1.25f : 1), tn = turn[i];
                Play(r, .26f, u =>
                {
                    // near full size from its first frame (the freeze holds that frame), a small pop, then shrinking away
                    float sc = u < .14f ? Mathf.Lerp(.9f, 1.08f, u / .14f) : u < .38f ? 1.08f : 1.08f * (1 - (u - .38f) / .62f);
                    Place(r, x + 18 * u, y - 10 * u, spin0 + tn * u, sz * sc, sz * sc);
                });
            }
        }

        void Embers(Foe t, Blow b, int s, float x, float y)
        {
            // Bits: embers and scraps thrown on along the bolt's way.
            Fx.BlockBurst(world, x, y, "dot", 7 + 5 * s, new Fx.Emit
            {
                Speed = Fx.Val.Rand(220, 520 + 160 * s), Angle = Fx.Val.Rand(-55, 30), GravityY = 500,
                Scale = Fx.Val.Life(.3f, 0), Lifespan = Fx.Val.Rand(300, 520), Tints = new[] { 0xffb347L, 0xff6a1fL, 0xfff0a0L }, Order = Fx.OrderFx + 2,
            });
            Scraps(x + 15, y, new[] { t.Def.Look.Color, 0x3b2a22L, 0xefe7d2L }, 4 + 3 * s, -10, 45, 340 + 120 * s);
            // What lingers: flat puffs of smoke rising off the scorch.
            for (int i = 0; i < 2 + s; i++)
            {
                var p = Take("puff", i % 2 == 0 ? 0x5d5048 : 0x8a7a6e, .9f, Fx.OrderFx - 2);
                float px = x + Random.Range(-22, 30f), py = y + Random.Range(-14, 12f), rise = Random.Range(55, 95f), sz = Random.Range(.45f, .7f) * (1 + .3f * s);
                float drift = Random.Range(-14, 24f), spin = Random.Range(-40, 40f);
                Play(p, .95f, u =>
                {
                    float e2 = 1 - (1 - u) * (1 - u);
                    Place(p, px + drift * e2, py - rise * e2, spin * u, sz * (.6f + .6f * e2), sz * (.6f + .6f * e2));
                    Alpha(p, u < .55f ? .9f : .9f * (1 - (u - .55f) / .45f));
                }, .05f + i * .05f);
            }
            if (s == 2) Fx.Shockwave(world, t.X, Ground, 0xff8a3a, 2.6f, .3f);
            Takes(t, b, 0xffe9b0);
            if (b.Place == 0) Sfx.Play("burn");
        }

        // ------------------------------------------------------------------ the throw (the rogue's Knives)

        const float ThrowWind = .08f, ThrowStrike = .05f, KnifeFlight = .07f, KnifeGap = .045f;

        void ThrowHero(int n)
        {
            int s = Sz(n);
            if (!BlockLooks.Weight)
            {
                Blow2("attack", ThrowWind, ThrowStrike, .1f + .03f * s, 16 + 5 * s);
                return;
            }
            // One throw per run size, each on a knife's way out (the 1st, 3rd and 5th): a run of 3 is three snaps of the
            // arm, stepping in on each.
            float first = ThrowWind + .02f, last = first + 2 * s * KnifeGap;
            int id = Swing(.2f + .05f * s, .065f, first - .065f, last - first + .06f + .04f * s, .6f + .03f * s, .3f + .04f * s, 1, 8, 4, 6, .03f);
            for (int k = 1; k <= s; k++)
            {
                float at = first + 2 * k * KnifeGap;
                int kk = k;
                At(id, at - .052f, () =>
                {
                    doll?.Go("attack", .43f, .03f);
                    bodyLean.Set(.03f, 2);
                    bodySq.Set(.03f, .02f);
                });
                At(id, at - .035f, () =>
                {
                    doll?.Span(doll.ImpactOf("attack"), .035f, 2, true);
                    bodyX.Set(.035f, 8 + 17 * kk);
                    bodyHop.Set(.018f, 4 + 7 * kk, .065f, 0);
                    bodyLean.Set(.035f, 6 + 3 * kk);
                    bodySq.Set(.02f, -.02f, .04f, .03f + .015f * kk);
                });
                Ghosts(id, at - .035f, .035f, 1);
                At(id, at, () => doll?.Span(.6f + .03f * kk, .06f, 1));
            }
        }

        void KnifeFly(Foe t, BattleEvent e, Blow b, Action land)
        {
            var from = b.From ?? HandNow();
            float spread = b.Count > 1 ? (b.K - (b.Count - 1) / 2f) / Mathf.Max(1, b.Count - 1) : 0;
            // spread over the near half of the body, top to bottom, a little in and out (not one stack of handles)
            var off = new Vector2(-FoeWidth(t) * (.18f + Random.Range(-.08f, .08f)) + Mathf.Abs(spread) * FoeWidth(t) * .12f,
                spread * Mathf.Min(110, t.Fig.TopY * .55f) + Random.Range(-9, 9f));
            var knife = Take("knife", 0xffffff, 1, Fx.OrderFx + 3);
            var rib = TakeRibbon();
            rib.Look(0xdfe8f0, 0xffffff, 0xffffff, -.3f, .3f, .3f, true, Fx.OrderFx + 2);
            var trail = new List<Vector2>();
            float heading = 0;
            if (b.From == null) Sfx.Play("whoosh");
            // Version 2 (tried): knives spun end over end on a higher arc, instead of flat darts.
            bool spun = BlockLooks.Throw == 2;
            Fly(from, t, off, FlightOf(b, KnifeFlight), spun ? 34 : 10, (p, h, u) =>
            {
                heading = h;
                Place(knife, p.x, p.y, spun ? h - 540 * u + 180 : h, 1, 1);
                trail.Add(p);
                if (trail.Count > 4) trail.RemoveAt(0);
                rib.Set(trail, v => 3.2f * v);
            }, () =>
            {
                Give(knife);
                GiveRibbon(rib);
                lastHeading = heading;
                lastAt = last;
                land();
            });
        }

        float lastHeading;
        Vector2 lastAt;

        void KnifeLand(Foe t, BattleEvent e, Blow b)
        {
            AimDefeat(t, e, lastAt, lastHeading);
            int s = b.S;
            var at = lastAt;
            float dir = lastHeading;
            t.Paper?.Hit(at.x + 10, at.y, .15f + (b.Last ? .2f * s : 0), e.Element);
            Core(at.x, at.y, b.Last ? .4f * FlashOf[s] : .32f);
            // The shaped flash: thin streaks shooting through along the knife's way.
            for (int i = 0; i < 3; i++)
            {
                var l = Take("lens", i == 1 ? 0xffffff : 0xcfe6ff, 1, Fx.OrderFx + 3);
                float off = (i - 1) * 7, len = (i == 1 ? 1.7f : 1.1f) * (b.Last ? 1 + .25f * s : 1);
                Play(l, .1f, u =>
                {
                    float push = 30 * u;
                    Place(l, at.x + push * Mathf.Cos(dir * Mathf.Deg2Rad) - off * Mathf.Sin(dir * Mathf.Deg2Rad),
                        at.y + push * Mathf.Sin(dir * Mathf.Deg2Rad) + off * Mathf.Cos(dir * Mathf.Deg2Rad), dir, len * (1 - .5f * u), 1 - u);
                });
            }
            Scraps(at.x + 6, at.y, BitsOf(t), b.Last ? 4 + 4 * s : 2, dir, 30, 300 + (b.Last ? 120 * s : 0));
            // What lingers: the knife, stuck where it landed.
            var stuck = new Stuck { R = Take("knife_stuck", 0xffffff, 1, Fx.OrderFx - 1), Angle = dir + Random.Range(-9, 9f), Knife = true };
            Stick(t, stuck, at.x - 8 * Mathf.Cos(dir * Mathf.Deg2Rad), at.y - 8 * Mathf.Sin(dir * Mathf.Deg2Rad));
            if (Printed && b.Last && e.Damage > 0)
            {
                Buckle(t, .44f + s * .22f, -.21f);
                if (s > 0) Sheet("Crystal", at.x, at.y, 98 + 44 * s, .23f, angle: dir, dye: 0xe9caff);
            }
            Takes(t, b, 0xf2f8ff, b.Last);
            if (b.Place == 0 && (!Printed || !b.Last)) Sfx.Play(b.Last ? "slash" : "hit");
        }

        // ------------------------------------------------------------------ the table entries

        static MoveLook oldKnives;

        static BlockEffects()
        {
            oldKnives = Looks.TryGetValue("knives", out var k) ? k : null;
            Looks["strike"] = new MoveLook
            {
                Plays = "a glint on the raised blade; one: a small crescent cut; two: an arc behind the swing and two parallel cuts, a short freeze on the second; three: a long gold sweep a third of the stage wide, a freeze, the camera in, a gold wash, a burning scar and a gash on the ground (BlockLadder.cs)",
                Owns = true,
                LeadOf = n => SlashWind[Sz(n)] + SlashStrike,
                Hero = (fx, t, n) => fx.SlashHero(n),
                Land = (fx, t, e, b) => fx.SlashLand(t, e, b),
            };
            Looks["fire"] = new MoveLook
            {
                Plays = "a flame gathers at the staff's head and launches a folded bird into a burst of fire, embers and scorched paper",
                Owns = true, OwnFlight = true,
                LeadOf = n => Gather[Sz(n)] + BoltFlight,
                Flight = BoltFlight,
                Hero = (fx, t, n) => fx.BoltHero(t, n),
                Fly = (fx, t, e, b, land) => fx.BoltFly(t, e, b, land),
                Land = (fx, t, e, b) => fx.BoltLand(t, e, b),
            };
            Looks["knives"] = new MoveLook
            {
                Plays = "the arm snaps, knives leave the hand one after another and stick where they land (up to six), falling with it",
                Owns = true, OwnFlight = true,
                LeadOf = n => ThrowWind + .02f + KnifeFlight,
                Gap = KnifeGap,
                Flight = KnifeFlight,
                Hero = (fx, t, n) => fx.ThrowHero(n),
                Fly = (fx, t, e, b, land) => fx.KnifeFly(t, e, b, land),
                Land = (fx, t, e, b) => fx.KnifeLand(t, e, b),
            };
            Kinds();
        }

        /// <summary>The look of a move, the old one when the switch says so.</summary>
        static MoveLook LookOf(string id)
        {
            if (id == null) return null;
            if (BlockLooks.Old && (id == "strike" || id == "fire" || id == "knives")) return id == "knives" ? oldKnives : null;
            return Looks.TryGetValue(id, out var l) ? l : null;
        }
    }
}
