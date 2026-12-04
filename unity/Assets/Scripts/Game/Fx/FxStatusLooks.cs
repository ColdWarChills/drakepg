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

        /// <summary>Which Burn look (a testing knob): 0 flat flame tongues, 1 embers and smoke only.</summary>
        public static int BurnStyle;

        static Sprite flameSprite, bubbleSprite, dotSprite, boltSprite;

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
            public void Sync(string side, IList<(string id, bool harmful, long color)> statuses, float x, float feetY, float w, float h, int facing)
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
                    now.Add(Start(s.id, s.harmful, s.color, x, feetY, w, h, facing));
                }
            }

            /// <summary>Moves `side`'s looks with its fighter (feet at x, feetY). Call once a frame.</summary>
            public void Follow(string side, float x, float feetY)
            {
                if (!looks.TryGetValue(side, out var now)) return;
                foreach (var l in now)
                {
                    foreach (var f in l.Flows) f.SetPosition(x, feetY);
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
            }

            static bool LosesTurn(string id) => id == "stun" || id == "freeze";

            /// <summary>Whether a status has a look (the rest show only as chips): all but Thawed.</summary>
            static bool HasLook(string id, bool harmful) => id != "thawed";

            Look Start(string id, bool harmful, long color, float x, float feetY, float w, float h, int facing)
            {
                // A small body gets a smaller look: the streams are drawn scaled down from the feet, so the shapes are laid out
                // on the body as it would be at full size.
                var k = Mathf.Clamp(h / 200f, 0.55f, 1);
                var l = new Look { Id = id, Top = -h, Scale = k };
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
                        var low = new Rect(-w * 0.26f, -h * 0.6f, w * 0.52f, h * 0.45f);
                        if (BurnStyle == 0)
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
                            Frequency = BurnStyle == 0 ? 170 : 55,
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
                            Frequency = BurnStyle == 0 ? 220 : 160,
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
