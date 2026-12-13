using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// The room dash's own look (RoomScreen's dash): paper scraps kicked back from the push-off foot, and speed streaks
    /// that trail from the hero's back while the burst lasts. Flat cut-paper shapes with soft (anti-aliased) edges, no
    /// glow; both sort by feet depth like everything in a room, so nothing is drawn over a figure standing in front.
    /// </summary>
    public static partial class Fx
    {
        /// <summary>The scraps' paper: light fronts (a few tones) and a darker kraft back that shows as they tumble.</summary>
        static readonly long[] DashScrapFronts = { 0xe2cfaa, 0xd3bb92, 0xc8ad82 };
        const long DashScrapBack = 0x8c7252;

        /// <summary>
        /// A few paper scraps kicked back from the feet at (x, feetY): `back` is the way behind the dash on the ground
        /// (design px, y down; height already squashed). Each hops a little, tumbles, lands near the feet and is gone
        /// within about 0.4 s.
        /// </summary>
        public static void DashScraps(Transform parent, float x, float feetY, Vector2 back)
        {
            var root = Root(parent);
            if (root == null) return;
            back = back.sqrMagnitude > 0.0001f ? back.normalized : Vector2.left;
            var side = new Vector2(-back.y, back.x);
            var count = Random.Range(6, 9);
            for (int i = 0; i < count; i++)
            {
                // where on the ground it sets off (just behind the push-off foot) and its slide along the ground
                var ground = new Vector2(x, feetY) + back * Random.Range(6f, 22f) + side * Random.Range(-10f, 10f);
                // straight up or down the screen they fly out to his sides instead, or his own legs would hide them
                var upDown = Mathf.Abs(back.x) < 0.5f;
                var dir = upDown ? (back * 0.45f + side * (i % 2 == 0 ? 1 : -1) * Random.Range(0.7f, 1.2f)).normalized
                    : (back + side * Random.Range(-0.5f, 0.5f)).normalized;
                var v = dir * (upDown ? Random.Range(220f, 400f) : Random.Range(160f, 340f));
                v.y *= 0.7f;
                DashScrap(root, ground, v, Random.Range(3f, 10f), Random.Range(220f, 400f), Random.Range(0.75f, 1.2f), Random.Range(0.38f, 0.46f));
            }
        }

        static void DashScrap(Transform root, Vector2 ground, Vector2 v, float h, float vh, float size, float life)
        {
            var holder = Holder(root, ground.x, ground.y - h, "dash scrap");
            var r = Img(holder, DashScrapSprite(), 0, 0, DashScrapFronts[Random.Range(0, DashScrapFronts.Length)], 1, Design.Depth(ground.y) - 1, false);
            var front = r.color;
            var backColor = Design.Hex(DashScrapBack);
            var spin = Random.Range(-720f, 720f);
            var turnRate = Random.Range(14f, 24f) * (Random.value < 0.5f ? -1 : 1);
            var phase = Random.Range(0f, Mathf.PI * 2);
            float angle = Random.Range(0, 360f), last = 0;
            var landed = false;
            const float step = 1 / 120f;
            Anim.Float(0, life, life, time =>
            {
                if (holder == null) return;
                while (last + step <= time)
                {
                    last += step;
                    // the slide along the ground dies quickly; the hop falls back down
                    v *= 1 - 5f * step;
                    ground += v * step;
                    if (!landed)
                    {
                        vh -= 1900 * step;
                        h += vh * step;
                        angle += spin * step;
                        if (h <= 0)
                        {
                            h = 0;
                            landed = true;
                        }
                    }
                }
                holder.localPosition = P(ground.x, ground.y - h);
                r.sortingOrder = Design.Depth(ground.y) - 1;
                AngleTo(r, angle);
                if (!landed)
                {
                    // tumbling: squashed as it turns edge-on, the darker back showing half the time
                    var c = Mathf.Cos(last * turnRate + phase);
                    ScaleTo(r, size, size * Mathf.Max(0.2f, Mathf.Abs(c)));
                    r.color = c >= 0 ? front : backColor;
                }
                else
                {
                    // lying on the ground, seen at a slant
                    holder.localScale = new Vector3(1, 0.5f, 1);
                    ScaleTo(r, size, size);
                }
                // gone over the last third of its life
                SetAlpha(r, Mathf.Clamp01((life - time) / (life * 0.35f)));
            }, Ease.Linear).OnComplete(() =>
            {
                if (holder != null) Object.Destroy(holder.gameObject);
            });
        }

        static Sprite streakSprite;
        static Sprite[] dashScrapSprites;

        /// <summary>
        /// The torn shapes of the battle's paper scraps (FxPaper), each with a darker cut edge about a pixel wide so a
        /// scrap reads on ground of its own colour (white inside, tinted when drawn).
        /// </summary>
        static Sprite DashScrapSprite()
        {
            if (dashScrapSprites == null)
            {
                var shapes = new[]
                {
                    new float[] { 1, 3, 9, 1, 15, 4, 13, 10, 5, 11, 2, 8 },
                    new float[] { 2, 1, 14, 3, 11, 9, 1, 7 },
                    new float[] { 1, 5, 6, 1, 12, 2, 15, 7, 9, 11, 3, 10 },
                    new float[] { 3, 1, 13, 2, 15, 6, 8, 10, 1, 9 },
                };
                dashScrapSprites = new Sprite[shapes.Length];
                for (int i = 0; i < shapes.Length; i++)
                {
                    var pts = shapes[i];
                    float cx = 0, cy = 0;
                    for (int k = 0; k < pts.Length; k += 2)
                    {
                        cx += pts[k];
                        cy += pts[k + 1];
                    }
                    cx /= pts.Length / 2f;
                    cy /= pts.Length / 2f;
                    var inner = new float[pts.Length];
                    for (int k = 0; k < pts.Length; k += 2)
                    {
                        inner[k] = cx + (pts[k] - cx) * 0.8f;
                        inner[k + 1] = cy + (pts[k + 1] - cy) * 0.74f;
                    }
                    var c = new Canvas(0, 0, 16, 12);
                    c.Fill(Inside(c.D, Poly(pts)), 0x6a6a6a, 1);
                    c.Fill(Inside(c.D, Poly(inner)), 0xffffff, 1);
                    dashScrapSprites[i] = c.ToSprite("fx_dash_scrap" + i);
                }
            }
            return dashScrapSprites[Random.Range(0, dashScrapSprites.Length)];
        }

        /// <summary>
        /// A paper streak 66 px long, its head (right end) round and about 5 px thick, narrowing to 2 px at the tail where it
        /// also fades out, so the thin end never shimmers; a darker cut edge all round and a faint shadow under it keep it
        /// readable on pale ground.
        /// </summary>
        static Sprite StreakSprite()
        {
            if (streakSprite != null) return streakSprite;
            var c = new Canvas(0, 0, 66, 10);
            // `grow`: px added all round (the darker cut edge)
            System.Func<float, float, float> Strip(float cy, float grow) => (x, y) =>
            {
                var t = Mathf.Clamp01(x / 61f);
                var half = Mathf.Lerp(1, 2.6f, t) + grow;
                // round head
                var cover = x > 61 ? Mathf.Clamp01((2.6f + grow - Mathf.Sqrt((x - 61) * (x - 61) + (y - cy) * (y - cy))) * c.D + 0.5f)
                    : Mathf.Clamp01((half - Mathf.Abs(y - cy)) * c.D + 0.5f);
                return cover * Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.7f));
            };
            c.Fill(Strip(6.2f, 0.9f), 0x4a3826, 0.3f);
            c.Fill(Strip(4.8f, 0.9f), 0x6e6e6e, 1);
            c.Fill(Strip(4.8f, 0), 0xffffff, 1);
            return streakSprite = c.ToSprite("fx_dash_streak");
        }

        /// <summary>
        /// The streaks of one burst: a few strips trailing from the hero's back the way he came, moved with him every
        /// frame (`Follow`), sorted just behind him, and never longer than the way he has covered since the burst began,
        /// so they can't reach back over whoever stands where it started. `Fade` thins them out once the burst ends.
        /// </summary>
        public sealed class DashTrail
        {
            readonly SpriteRenderer[] parts;
            readonly float[] heights, lengths, alphas;
            /// <summary>How far behind his middle the heads sit (design px): just off his back.</summary>
            const float behind = 30;
            const float spriteLength = 66;
            float fade = 1;

            /// <summary>Three paper streaks in `color`, hidden until the first `Follow`.</summary>
            public DashTrail(Transform parent, long color)
            {
                var root = Root(parent);
                // share of his height each one trails at, its longest length (share of the most) and how opaque it is
                heights = new[] { 0.34f, 0.55f, 0.74f };
                lengths = new[] { 0.8f, 1f, 0.65f };
                alphas = new[] { 0.8f, 0.9f, 0.75f };
                var sprite = StreakSprite();
                parts = new SpriteRenderer[heights.Length];
                if (root == null) return;
                for (int i = 0; i < parts.Length; i++)
                {
                    parts[i] = Img(root, sprite, 0, 0, color, 0, OrderFx, false);
                    parts[i].name = "dash streak";
                }
            }

            /// <summary>
            /// Place the streaks for a hero with feet at (x, feetY), `height` tall, moving along `way` (screen px, y down,
            /// any length), `covered` px from where the burst began, at sorting order `order` (his own). `size` 0-1 grows
            /// them in at the start.
            /// </summary>
            public void Follow(float x, float feetY, float height, Vector2 way, float covered, int order, float size)
            {
                if (way.sqrMagnitude < 0.0001f) return;
                way.Normalize();
                var deg = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
                for (int i = 0; i < parts.Length; i++)
                {
                    var r = parts[i];
                    if (r == null) continue;
                    // its head just behind his back, at its height on his body; its tail no further back than his start
                    var len = Mathf.Min(125 * lengths[i] * size, covered - behind - 6 * i);
                    if (len < 4)
                    {
                        SetAlpha(r, 0);
                        continue;
                    }
                    var head = new Vector2(x, feetY - height * heights[i]) - way * (behind + 4 * (i % 2));
                    var mid = head - way * (len / 2);
                    r.transform.localPosition = P(mid.x, mid.y);
                    r.transform.localRotation = Quaternion.Euler(0, 0, -deg);
                    r.transform.localScale = new Vector3(len / spriteLength, 1, 1);
                    r.sortingOrder = order - 1;
                    SetAlpha(r, alphas[i] * fade);
                }
            }

            /// <summary>Thin the streaks out (1 = full, 0 = gone). At 0 they are removed.</summary>
            public void Fade(float k)
            {
                fade = Mathf.Clamp01(k);
                if (fade > 0) return;
                Remove();
            }

            public bool Gone => fade <= 0;

            public void Remove()
            {
                fade = 0;
                foreach (var r in parts) Kill(r);
            }
        }
    }
}
