using System;
using System.Collections.Generic;
using Drakepg.Rules;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// The great tree in the middle of the town (2026-12-24, his "rebuild the world tree ... just gotta have the direction"): a bare
    /// trunk at first, torn by the monsters (drawn with the town, scripts/climb_day.py). Every scrap that comes home sticks to it as a leaf: clumps of
    /// leaves open round their own pins, one after the other, in the order of Resources/Data/tree.json (scripts/climb_tree.py), and stay there for
    /// good. Its crown moves a little in the wind. From two of its boughs hangs the sign that tells how far it is (RoadTownBud).
    /// </summary>
    internal sealed class RoadTownTree
    {
        /// <summary>Behind whoever stands in the town, over the houses: the clumps behind the wood, the wood, those before it.</summary>
        const int Shade = -31000, Behind = 3000, Wood = 4000, Chain = 4500, Before = 5000;
        const float OpenTime = .55f;

        sealed class Clump
        {
            public Transform Root;
            public SpriteRenderer R;
            public Vector2 Pin;
            public float Size, Turn, At, Phase, Up, Shake;
            public bool Opens, Called;
        }

        readonly List<Clump> clumps = new List<Clump>();
        readonly List<SpriteRenderer> chains = new List<SpriteRenderer>();
        readonly Transform root, shade;
        float time, wind;
        /// <summary>How far it has grown with what is on it now, 0 to 1.</summary>
        public float Grown { get; private set; }

        /// <summary>`grown`: how far it is as he comes in.</summary>
        public RoadTownTree(Transform world, float grown)
        {
            Grown = grown;
            root = new GameObject("great tree").transform;
            root.SetParent(world, false);
            var file = Resources.Load<TextAsset>("Data/tree");
            var bare = Art.Get("ui_tree_bare");
            if (file == null || bare == null) { Debug.LogWarning("The great tree's pictures are missing."); return; }
            var data = JObject.Parse(file.text);
            var foot = RoadTownStage.Tree;
            var wood = data["tree"];
            // The crown was laid out for a bigger tree: its places and its leaves come down to this one.
            float w = (float)wood["w"], h = (float)wood["h"], k = (float)wood["k"];
            Put(root, bare, Wood, w, h, new Vector2((float)wood["footX"], (float)wood["footY"])).transform.parent.position = Design.World(foot.x, foot.y);
            // What it throws on the square, wider with every leaf.
            var dark = Art.Get("ui_tree_shade");
            if (dark != null)
            {
                // The sun stands low on the right: it lies long, and to the left.
                var d = Put(root, dark, Shade, 760, 150, new Vector2(380, 75));
                d.color = new Color(1, 1, 1, .46f);
                shade = d.transform.parent;
                shade.position = Design.World(foot.x - 170, foot.y + 58);
            }
            for (int i = 0; i < 2; i++)
            {
                var link = Art.Get("ui_town_chain_" + (i + 1));
                if (link == null) continue;
                var c = Put(root, link, Chain, 18, i == 0 ? 90 : 54, new Vector2(9, 0));
                c.transform.parent.position = Design.World(i == 0 ? 502 : 626, i == 0 ? 252 : 288);
                chains.Add(c);
            }
            var sprites = new List<(Sprite art, float w, float h, Vector2 pin)>();
            foreach (var s in data["sprites"]) sprites.Add((Art.Get((string)s["key"]), (float)s["w"], (float)s["h"], new Vector2((float)s["pinX"], (float)s["pinY"])));
            int n = 0;
            foreach (var c in data["clumps"])
            {
                var (art, sw, sh, pin) = sprites[(int)c["s"]];
                if (art == null) continue;
                int layer = (int)c["layer"];
                var r = Put(root, art, (layer == 0 ? Behind : Before + 400 * (layer - 1)) + n, sw, sh, pin);
                var tint = c["tint"];
                if (tint != null) r.color = new Color((float)tint[0], (float)tint[1], (float)tint[2]);
                bool flip = c["flip"] != null && c["flip"].Type == JTokenType.Boolean ? (bool)c["flip"] : c["flip"] != null && (int)c["flip"] != 0;
                var one = new Clump
                {
                    Root = r.transform.parent, R = r, Pin = foot + new Vector2((float)c["x"], (float)c["y"]) * k, Size = (float)c["size"] * k, Turn = (float)c["turn"], At = (float)c["at"], Phase = n * 2.4f
                };
                // Turned over first, then turned about its pin, as it is laid in the script.
                one.Root.localScale = new Vector3(flip ? -1 : 1, 1, 1);
                one.Up = one.At <= grown ? 1 : 0;
                one.Called = one.Up > 0;
                clumps.Add(one);
                n++;
            }
            clumps.Sort((a, b) => a.At.CompareTo(b.At));
            Step(0);
        }

        /// <summary>A picture `w` px wide that hangs on its pin: what turns and grows is the pin's own thing over it.</summary>
        public static SpriteRenderer Put(Transform on, Sprite art, int order, float w, float h, Vector2 pin)
        {
            var hold = new GameObject("pin").transform;
            hold.SetParent(on, false);
            var go = new GameObject(art.name);
            go.transform.SetParent(hold, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = art;
            r.sharedMaterial = Fx.AlphaMaterial;
            Fx.BindTexture(r);
            r.sortingOrder = order;
            float k = w / Mathf.Max(1, Art.Size(art).x), unit = 1 / Design.PixelsPerUnit;
            // From the picture's own middle, wherever its pivot lies.
            var mid = art.bounds.center;
            go.transform.localScale = new Vector3(k, k, 1);
            go.transform.localPosition = new Vector3((w * .5f - pin.x) * unit - mid.x * k, (pin.y - h * .5f) * unit - mid.y * k, 0);
            return r;
        }

        /// <summary>So much has come home: the clumps that open with it. Where each hangs is told as its scrap is sent there, `Open` it when it lands.</summary>
        public List<int> Grow(float to)
        {
            var some = new List<int>();
            for (int i = 0; i < clumps.Count; i++)
                if (!clumps[i].Called && clumps[i].At <= to) { clumps[i].Called = true; some.Add(i); }
            goal = Mathf.Max(goal, to);
            return some;
        }
        float goal;

        /// <summary>The middle of this clump on the screen.</summary>
        public Vector2 Where(int clump) => clumps[clump].Pin + new Vector2(0, -8);

        /// <summary>Its scrap is there: it opens round its pin.</summary>
        public void Open(int clump)
        {
            clumps[clump].Opens = true;
            Sfx.Once("paper_light", Random.Range(.92f, 1.25f), .04f);
        }

        /// <summary>Somebody has butted the trunk, or the blossom has opened: it shivers from `at` outward.</summary>
        public void Shiver(Vector2 at, float much)
        {
            foreach (var c in clumps) c.Shake = Mathf.Max(c.Shake, much * Mathf.Clamp01(1.2f - Vector2.Distance(c.Pin, at) / 620));
        }

        /// <summary>What the sign hangs on is there as long as the sign is.</summary>
        public float Chains { set { foreach (var c in chains) { c.enabled = value > 0; c.color = new Color(1, 1, 1, value); } } }

        public void Step(float dt)
        {
            time += dt;
            wind = .55f + .45f * Mathf.Sin(time * .37f);
            if (goal > Grown) Grown = Mathf.MoveTowards(Grown, goal, dt * Mathf.Max(.10f, (goal - Grown) * 1.6f));
            if (shade != null) shade.localScale = new Vector3(.35f + .65f * Grown, .35f + .65f * Grown, 1);
            foreach (var c in clumps)
            {
                if (c.Opens && c.Up < 1) c.Up = Mathf.Min(1, c.Up + dt / OpenTime);
                bool on = c.Up > 0;
                if (c.R.enabled != on) c.R.enabled = on;
                if (!on) continue;
                c.Shake = Mathf.Max(0, c.Shake - dt * 1.1f);
                // Out of its pin, a little too far, and back.
                float u = c.Up >= 1 ? 1 : Over(c.Up), size = c.Size * u;
                float turn = c.Turn + (1.5f * Mathf.Sin(time * .9f + c.Phase) + .7f * Mathf.Sin(time * 2.3f + c.Phase * 1.7f)) * wind + 7 * c.Shake * Mathf.Sin(time * 23 + c.Phase) + 26 * (1 - Mathf.Clamp01(c.Up * 1.4f));
                float side = c.Root.localScale.x < 0 ? -1 : 1;
                c.Root.position = Design.World(c.Pin.x, c.Pin.y);
                c.Root.localRotation = Quaternion.Euler(0, 0, -turn);
                c.Root.localScale = new Vector3(side * size, size, 1);
            }
        }

        static float Over(float u)
        {
            const float s = 2.1f;
            u -= 1;
            return Mathf.Max(.001f, u * u * ((s + 1) * u + s) + 1);
        }
    }
}
