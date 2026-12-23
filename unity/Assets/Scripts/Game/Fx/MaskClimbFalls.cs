using Drakepg.Rules;
using UnityEngine;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // How a paper monster goes (2026-12-22): by the mask that finished it. Fire burns it away from the feet up, the hawk and
    // the fang cut it in two, Storm and Thorn tear it, the skull punches it to confetti, Frost breaks it in four, and a blow
    // crumples it into a ball that rolls off. Resources/Fx/PaperGone.cginc draws what is left of it; nothing fades. Nothing
    // here holds the fight. Drawing only.
    public sealed partial class MaskClimbScreen
    {
        /// <summary>Struck by a blow with no mask of its own (a collision, a smash).</summary>
        const int Crushed = 99;
        static readonly int GoneId = Shader.PropertyToID("_CardGone"), MidId = Shader.PropertyToID("_CardMid");

        internal static void GoneOn(SpriteRenderer r, float kind, float u, float seed, float angle, Vector4 mid)
        {
            if (r == null) return;
            r.GetPropertyBlock(cardBlock);
            cardBlock.SetVector(GoneId, new Vector4(kind, u, seed, angle));
            cardBlock.SetVector(MidId, mid);
            r.SetPropertyBlock(cardBlock);
        }

        sealed class Half
        {
            public Transform Pivot;
            public SpriteRenderer R;
            public Vector2 From, Speed;
            public float Spin, Kind, Angle, Grow;
        }

        void PaperEnd(Actor a, Vector2 away, float floor, int order, int by)
        {
            var f = a.Fig;
            if (a.Shadow != null) a.Shadow.gameObject.SetActive(false);
            var body = f.Body;
            float tall = f.TopY, unit = Mathf.Abs(body.transform.lossyScale.y) * Design.PixelsPerUnit;
            // Its middle in the picture's own units (the picture's pivot is at the feet).
            var mid = new Vector4(0, tall * .5f / Mathf.Max(.01f, unit), unit, tall);
            var feet = f.Feet;
            var heart = Design.FromWorld(body.transform.TransformPoint(new Vector3(mid.x, mid.y, 0)));
            float seed = Random.Range(1f, 50f), push = 60 + Mathf.Min(150, a.LastVelocity * .12f);
            f.Order = order;
            // One the blow threw keeps its last tint only as far as the paper goes.
            f.SetTint(Color.white);
            int how = by == Fire ? 1 : by == Bow || by == Fang ? 2 : by == Storm || by == Thorn ? 3 : by == Dead ? 4 : by == Frost ? 6 : 5;
            void Done()
            {
                if (f != null) Object.Destroy(f.gameObject);
                if (a.Shade != null) Object.Destroy(a.Shade.gameObject);
            }
            if (how == 1 || how == 4)
            {
                // It stays where it stood, pushed back a little, and is eaten away.
                if (how == 1)
                {
                    for (int i = 0; i < 3; i++) FlameAt(new Vector2(feet.x + (i - 1) * tall * .22f, floor + 6), tall * Random.Range(.36f, .6f), i * .04f, .55f);
                    PaperLight.Flash(new Vector2(feet.x, floor), Light(Fire), .7f, 220, .6f, 60);
                }
                else PaperLight.Flash(new Vector2(feet.x, floor), Light(Dead), .6f, 200, .5f, 60);
                float next = 0;
                Anim.Float(0, 1, how == 1 ? .78f : .6f, u =>
                {
                    if (f == null) return;
                    float go = 1 - (1 - u) * (1 - u);
                    var at = feet + away * push * go;
                    f.transform.position = Design.World(at.x, at.y);
                    if (body != null)
                    {
                        CardOn(body, at.x, floor + away.y * push * go);
                        GoneOn(body, how, how == 1 ? u : Mathf.Min(1, u * 1.08f), seed, 0, mid);
                    }
                    if (a.Shade != null) LayShade(a.Shade, body.sprite, at, 0, unit * Mathf.Sign(body.transform.lossyScale.x), unit, tall, .8f * (1 - Smooth(.35f, .9f, u)));
                    // What was punched out of it rains down; what burns throws a few embers up.
                    if (u < next) return;
                    next = u + (how == 1 ? .16f : .09f);
                    if (how == 4) Confetti(at.x, heart.y + Random.Range(-.3f, .3f) * tall, 5, floor);
                    else Shed(at.x + Random.Range(-.25f, .25f) * tall, floor - tall * Mathf.Min(.9f, u), 1, 0, 360, Embers, true, floor);
                }, Ease.Linear).OnComplete(Done);
                return;
            }
            if (how == 5)
            {
                Crumple(a, body, mid, heart, away, floor, order, seed, push, Done);
                return;
            }
            // Cut, torn or broken: copies of its last pose, each keeping its own part.
            float line = how == 2 ? Mathf.Atan2(-away.y, away.x) + Random.Range(.25f, .6f) * (Random.value < .5f ? -1 : 1) : Random.Range(-.45f, .45f);
            int n = how == 6 ? 4 : 2;
            var parts = new Half[n];
            for (int i = 0; i < n; i++)
            {
                float side = i == 0 ? 1 : -1;
                var h = parts[i] = new Half { Kind = how == 6 ? 6 : how * side, Angle = how == 6 ? i : line };
                Vector2 out_;
                if (how == 6)
                {
                    float a3 = seed * 2.1f;
                    var x = new Vector2(Mathf.Cos(a3), Mathf.Sin(a3));
                    out_ = x * (i < 2 ? 1 : -1) + new Vector2(-x.y, x.x) * (i % 2 == 0 ? 1 : -1);
                    out_ = out_.normalized;
                }
                else out_ = new Vector2(-Mathf.Sin(line), Mathf.Cos(line)) * side;
                bool mirrored = body.transform.lossyScale.x < 0;
                var way = new Vector2(mirrored ? -out_.x : out_.x, -out_.y);
                h.From = heart + way * tall * .16f;
                h.Pivot = new GameObject("paper half").transform;
                h.Pivot.SetParent(World, false);
                h.Pivot.position = Design.World(h.From.x, h.From.y);
                var go = new GameObject("half");
                go.transform.SetParent(h.Pivot, false);
                h.R = go.AddComponent<SpriteRenderer>();
                h.R.sprite = body.sprite;
                h.R.flipX = body.flipX;
                h.R.sharedMaterial = CardMaterial;
                body.GetPropertyBlock(cardBlock);
                h.R.SetPropertyBlock(cardBlock);
                go.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
                var s = body.transform.lossyScale;
                var p = h.Pivot.lossyScale;
                go.transform.localScale = new Vector3(s.x / p.x, s.y / p.y, 1);
                h.R.sortingOrder = order + i;
                // The upper part flies on with the blow, the lower one topples the other way.
                h.Speed = way * (how == 6 ? 330 : 150) + away * (i == 0 || how == 6 ? push * 2.4f : push * .5f) + new Vector2(0, -(i == 0 ? 330 : 170));
                h.Spin = (way.x + away.x * .5f >= 0 ? -1 : 1) * Random.Range(150f, 330f) * (i == 0 ? 1 : .55f);
            }
            foreach (var r in f.Renderers) if (r != null) r.enabled = false;
            if (a.Shade != null) a.Shade.enabled = false;
            Shed(heart.x, heart.y, how == 6 ? 8 : 5, 260, 420, how == 6 ? Ice : null, true, floor);
            const float life = .62f, gravity = 1700;
            Anim.Float(0, 1, life, u =>
            {
                float t = u * life;
                foreach (var h in parts)
                {
                    if (h.R == null) continue;
                    float ground = floor - tall * .10f;
                    var at = h.From + h.Speed * t + new Vector2(0, .5f * gravity * t * t);
                    bool down = at.y > ground;
                    if (down) at.y = ground;
                    // On the floor it lies down flat and slips under the top sheet.
                    h.Grow = down ? Mathf.Min(1, h.Grow + Time.deltaTime * 6) : h.Grow;
                    float gone = Smooth(.72f, 1, u);
                    h.Pivot.position = Design.World(at.x, at.y);
                    h.Pivot.localRotation = Quaternion.Euler(0, 0, h.Spin * Mathf.Min(t, .5f));
                    h.Pivot.localScale = new Vector3(1 - gone, (1 - .45f * h.Grow) * (1 - gone), 1);
                    CardOn(h.R, at.x, floor);
                    GoneOn(h.R, h.Kind, u, seed, h.Angle, mid);
                }
            }, Ease.Linear).OnComplete(() =>
            {
                foreach (var h in parts) if (h.Pivot != null) Object.Destroy(h.Pivot.gameObject);
                Done();
            });
        }

        /// <summary>The blow folds it over and over into a ball, which is thrown on, bounces once and rolls out of the light.</summary>
        void Crumple(Actor a, SpriteRenderer body, Vector4 mid, Vector2 heart, Vector2 away, float floor, int order, float seed, float push, System.Action done)
        {
            var f = a.Fig;
            float tall = mid.w, ball = tall * .36f;
            var pivot = new GameObject("paper ball").transform;
            pivot.SetParent(World, false);
            pivot.position = Design.World(heart.x, heart.y);
            f.ArtRoot.SetParent(pivot, true);
            // Out of the figure's own sorting group.
            body.sortingOrder = order;
            var start = pivot.localScale;
            float vx = push * 2.6f + 90, vy = 260, spin = (away.x >= 0 ? -1 : 1) * 420;
            Vector2 at = heart, speed = away * vx + new Vector2(0, -vy);
            float turn = 0, drift = 0;
            bool bounced = false;
            const float life = .85f;
            float last = 0;
            Anim.Float(0, 1, life, u =>
            {
                if (pivot == null || body == null) return;
                float dt = (u - last) * life;
                last = u;
                float fold = Smooth(0, .26f, u), gone = Smooth(.80f, 1, u);
                speed.y += 1900 * dt;
                at += speed * dt;
                drift += away.y * vx * dt;
                float size = Mathf.Lerp(1, .62f, fold), rest = floor + Mathf.Clamp(drift, -60, 60) - ball * size * .9f;
                if (at.y > rest)
                {
                    at.y = rest;
                    if (!bounced) { bounced = true; speed = new Vector2(speed.x * .62f, -Mathf.Abs(speed.y) * .34f); PaperLight.Ripple(new Vector2(at.x, floor), .45f, 110, 30, .36f, 8); }
                    else speed.y = 0;
                }
                turn += spin * dt * (bounced ? .7f : 1);
                pivot.position = Design.World(at.x, at.y);
                pivot.localRotation = Quaternion.Euler(0, 0, turn);
                pivot.localScale = start * size * (1 - gone);
                CardOn(body, at.x, floor);
                GoneOn(body, 5, fold, seed, 0, mid);
                if (a.Shade != null)
                {
                    float r = ball * size * (1 - gone);
                    LayShade(a.Shade, BallSprite(), new Vector2(at.x, floor + drift), Mathf.Max(0, floor + drift - at.y), r * 2.2f, r * 2.2f, r * 2, .8f * Smooth(.05f, .3f, u));
                }
            }, Ease.Linear).OnComplete(() =>
            {
                if (pivot != null) Object.Destroy(pivot.gameObject);
                done();
            });
        }

        static Sprite ballSprite;
        /// <summary>A round piece of paper one unit across (a crumpled ball's shadow, a punched-out dot).</summary>
        static Sprite BallSprite()
        {
            if (ballSprite != null) return ballSprite;
            var made = MakeSprite(64, 64, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(28.5f - Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(32, 32)))));
            ballSprite = Sprite.Create(made.texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 57, 0, SpriteMeshType.FullRect);
            ballSprite.hideFlags = HideFlags.DontSave;
            return ballSprite;
        }

        static readonly long[] PunchedOut = { 0xcbaeff, 0x9060f2, 0xf6ead3, 0xf8f1ff };
        /// <summary>Round punched-out dots raining down.</summary>
        void Confetti(float x, float y, int count, float floor) => Shed(x, y, count, 140, 330, PunchedOut, true, floor, BallSprite(), .15f);
    }
}
