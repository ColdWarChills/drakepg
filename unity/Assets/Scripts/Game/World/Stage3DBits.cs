using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The paper theatre's loose bits (World/Stage3D.cs): torn paper scraps that tumble and flutter down, and coins that
    /// spin, bounce and settle, all in the stage's 3D space, landing flat on its ground plane, lying a moment and fading.
    /// Its own small simulation on the battle clock (Anim's speed and hit pauses), a fixed pool (no garbage, nothing
    /// left behind: it lives under the screen's World).
    /// </summary>
    public class Stage3DBits
    {
        const int Max = 90;
        const float Gravity = 13f;

        class Bit
        {
            public Transform T;
            public SpriteRenderer R;
            public Vector3 Pos, Vel, Spin;
            public Quaternion Rot;
            public Color Color;
            public float Age, RestAt, Phase, Drag, Size;
            public bool Coin, Resting, Live;
            public Quaternion Flat;
        }

        readonly Stage3D stage;
        readonly Transform root;
        readonly List<Bit> bits = new List<Bit>();
        static Sprite[] scraps;

        public Stage3DBits(Stage3D stage, Transform world)
        {
            this.stage = stage;
            root = new GameObject("stage bits").transform;
            root.SetParent(world, false);
            stage.TickBits = Tick;
        }

        /// <summary>Torn paper pieces with soft edges (64 px, a few shapes), made once.</summary>
        static Sprite[] Scraps()
        {
            if (scraps != null) return scraps;
            scraps = new Sprite[4];
            var rng = new System.Random(7);
            for (int s = 0; s < scraps.Length; s++)
            {
                // A lopsided 5-7 sided piece.
                var n = 5 + s % 3;
                var pts = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    var a = (i + (float)rng.NextDouble() * 0.6f) / n * Mathf.PI * 2;
                    var r = 20 + (float)rng.NextDouble() * 10;
                    pts[i] = new Vector2(32 + Mathf.Cos(a) * r, 32 + Mathf.Sin(a) * r * (0.65f + 0.1f * s));
                }
                scraps[s] = Art.Make(64, 64, (x, y) =>
                {
                    // Signed distance inside the polygon (convex: the nearest edge), 1.2 px soft edge.
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    var inside = float.MaxValue;
                    for (int i = 0; i < n; i++)
                    {
                        var a = pts[i];
                        var b = pts[(i + 1) % n];
                        var e = (b - a).normalized;
                        var normal = new Vector2(e.y, -e.x);
                        // Counter-clockwise points: the inside is to the left of each edge.
                        inside = Mathf.Min(inside, -Vector2.Dot(p - a, normal));
                    }
                    return Mathf.Clamp01(inside / 1.2f + 0.5f);
                }, 1, new Vector2(0.5f, 0.5f));
                scraps[s].texture.wrapMode = TextureWrapMode.Clamp;
            }
            return scraps;
        }

        Bit Take()
        {
            foreach (var b in bits)
                if (!b.Live) return b;
            if (bits.Count >= Max)
            {
                // The oldest resting one makes way.
                Bit oldest = null;
                foreach (var b in bits) if (oldest == null || b.Age > oldest.Age) oldest = b;
                return oldest;
            }
            var go = new GameObject("bit");
            go.transform.SetParent(root, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = Fx.AlphaMaterial;
            var bit = new Bit { T = go.transform, R = r };
            bits.Add(bit);
            return bit;
        }

        /// <summary>Scraps in `colors` (cream paper when none) and coins, from `at` (stage world), thrown the way `dir` points.</summary>
        public void Burst(Vector3 at, Color[] colors, int scrapCount, int coinCount, int dir)
        {
            var shapes = Scraps();
            for (int i = 0; i < scrapCount + coinCount; i++)
            {
                var coin = i >= scrapCount;
                var b = Take();
                b.Live = true;
                b.Coin = coin;
                b.Resting = false;
                b.Age = 0;
                b.RestAt = 0;
                b.Phase = Random.value * 10;
                b.Pos = at + new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(-0.2f, 0.2f), Random.Range(-0.1f, 0.1f));
                if (coin)
                {
                    b.R.sprite = Fx.Get(Fx.Tex.Coin);
                    b.Size = Random.Range(0.75f, 0.95f);
                    b.Color = Color.white;
                    b.Vel = new Vector3(dir * Random.Range(0.6f, 2.4f), Random.Range(4.2f, 6.5f), Random.Range(-1.8f, 1.2f));
                    // Spins on edge about its upright axis, a little wobble.
                    b.Spin = new Vector3(Random.Range(-60, 60), Random.Range(500, 900) * (Random.value < 0.5f ? -1 : 1), Random.Range(-40, 40));
                    b.Drag = 0.25f;
                }
                else
                {
                    b.R.sprite = shapes[Random.Range(0, shapes.Length)];
                    b.Size = Random.Range(10f, 22f);
                    var c = colors != null && colors.Length > 0 && Random.value < 0.7f ? colors[Random.Range(0, colors.Length)] : Felt.Cream;
                    b.Color = c;
                    b.Vel = new Vector3(dir * Random.Range(0.8f, 4.2f), Random.Range(2.5f, 6f), Random.Range(-2.2f, 2.6f));
                    b.Spin = new Vector3(Random.Range(-720, 720), Random.Range(-720, 720), Random.Range(-540, 540));
                    b.Drag = Random.Range(2.2f, 3.4f);
                }
                b.Rot = Random.rotation;
                b.Flat = Quaternion.Euler(0, Random.Range(0, 360f), 0) * Quaternion.Euler(90, 0, 0);
                b.T.localScale = coin ? Vector3.one * b.Size : new Vector3(b.Size, b.Size * Random.Range(0.6f, 1f), 1);
                b.R.color = b.Color;
                b.R.enabled = true;
                Place(b);
            }
        }

        void Place(Bit b)
        {
            b.T.SetPositionAndRotation(b.Pos, b.Rot);
            // Sorted by its depth, like the figures (a hair in front of what stands at the same depth).
            var k = (b.Pos.z - stage.Eye.z) / -stage.Eye.z;
            b.R.sortingOrder = Design.Depth(stage.RowOf(k)) + (b.Resting ? -20 : 3);
        }

        /// <summary>One step of game time (already scaled by battle speed and hit pauses).</summary>
        void Tick(float dt)
        {
            if (dt <= 0) return;
            var ground = stage.GroundWorldY;
            foreach (var b in bits)
            {
                if (!b.Live) continue;
                b.Age += dt;
                if (b.Resting)
                {
                    // Lie still, then fade.
                    var left = b.Age - b.RestAt;
                    var fade = Mathf.Clamp01((left - (b.Coin ? 1.6f : 1.1f)) / 0.6f);
                    var c = b.R.color;
                    c.a = b.Color.a * (1 - fade);
                    b.R.color = c;
                    b.Rot = Quaternion.Slerp(b.Rot, b.Flat, 1 - Mathf.Exp(-18 * dt));
                    Place(b);
                    if (fade >= 1)
                    {
                        b.Live = false;
                        b.R.enabled = false;
                    }
                    continue;
                }
                // Air: gravity, drag, and paper flutters side to side as it falls.
                b.Vel.y -= Gravity * dt;
                b.Vel *= Mathf.Exp(-b.Drag * dt);
                if (!b.Coin)
                {
                    var f = Mathf.Sin(b.Age * 9 + b.Phase);
                    b.Vel.x += f * 5.5f * dt;
                    b.Vel.z += Mathf.Cos(b.Age * 7 + b.Phase) * 3f * dt;
                    // Falling paper sails: its fall slows to a drift.
                    if (b.Vel.y < -1.6f) b.Vel.y = Mathf.Lerp(b.Vel.y, -1.6f, 1 - Mathf.Exp(-6 * dt));
                }
                b.Pos += b.Vel * dt;
                b.Rot = Quaternion.Euler(b.Spin * dt) * b.Rot;
                if (b.Pos.y <= ground + 0.004f)
                {
                    b.Pos.y = ground + 0.004f;
                    if (b.Coin && b.Vel.y < -1.4f)
                    {
                        // Bounce, losing most of it; the spin slows.
                        b.Vel = new Vector3(b.Vel.x * 0.6f, -b.Vel.y * 0.42f, b.Vel.z * 0.6f);
                        b.Spin *= 0.55f;
                    }
                    else
                    {
                        b.Resting = true;
                        b.RestAt = b.Age;
                        b.Vel = Vector3.zero;
                    }
                }
                // Paper catches the light as it turns.
                if (!b.Coin)
                {
                    var face = Mathf.Abs(Vector3.Dot(b.Rot * Vector3.forward, new Vector3(-0.3f, 0.6f, -0.75f).normalized));
                    var shade = 0.72f + 0.28f * face;
                    b.R.color = new Color(b.Color.r * shade, b.Color.g * shade, b.Color.b * shade, b.Color.a);
                }
                Place(b);
            }
        }

        public void Clear()
        {
            foreach (var b in bits) if (b.T != null) Object.Destroy(b.T.gameObject);
            bits.Clear();
        }
    }
}
