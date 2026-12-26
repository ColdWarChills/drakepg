using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>The shapes of Resources/Fx/PaperStack.shader, by its numbers. From Slit on they are cut into the floor. From Spikes on they are the
    /// heroes' road's own, drawn with ink (Resources/Fx/RoadInk.shader): solid things with a dark line, from Blast on plain power without one.</summary>
    public enum PaperShape
    {
        Flame = 0, Comet = 1, Burst = 2, Star = 3, Moon = 4, Bolt = 5, Thorns = 6, Crystals = 7, Slabs = 8, Fan = 9, Ghost = 10, Claws = 11, Crease = 12,
        Zap = 13, Streamers = 14, Sight = 15, Cloud = 16, Briar = 17,
        Slit = 20, Trail = 21, Burn = 22, Lace = 23, Tear = 24, Flake = 25, Wings = 26, Dots = 27, Shafts = 30,
        Spikes = 40, Rocks = 41, Horns = 42, Bramble = 43, Boulder = 44, Shards = 45, Card = 46, Sheet = 47, IceBlock = 48, Ring = 49, Dart = 50, Wreath = 51,
        Puff = 52, Scorch = 53, Patch = 54, Torn = 55, Gale = 56, Reach = 57,
        Blast = 60, Tongue = 61, Ball = 62, Streak = 63, Pow = 64, Zigzag = 65, Wave = 66, Brow = 67, Slash = 68
    }

    /// <summary>One stack of cut sheets on the stage: what it is, where, and how it changes.</summary>
    public sealed class CutPiece
    {
        public PaperShape Shape;
        /// <summary>Stage px: the middle of a burst, the foot of a flame, the spot on the floor of a cut.</summary>
        public Vector2 At;
        /// <summary>Px; how many lobes, thorns or px of width; degrees counter-clockwise (a cut turns in the floor's own plane).</summary>
        public float Size = 100, Count = 5, Turn;
        public float Seed, Age, Life = .5f, Wait;
        /// <summary>Opens in `Up` seconds, shuts in the last `Down` ones; `Open` is how far it is now.</summary>
        public float Up = .07f, Down = .25f, Open = 1;
        public Vector4 More;
        /// <summary>The sheets from the outermost in. A of the first: how much of the place's own light a raised piece takes.</summary>
        public Color[] Inks;
        public Color Glow = Color.clear;
        public float Thick = 3, Flat = 1;
        /// <summary>The road's own: how wide its ink line is, stage px.</summary>
        public float Line = 3.7f;
        public int Sheets = 4, Order;
        /// <summary>Burns until Drop (a shot in flight).</summary>
        public bool Held;
        /// <summary>Called every frame it lives, after its age moved on.</summary>
        public Action<CutPiece, float> Move;
        internal MeshRenderer R;
        internal bool Live;
        public bool Alive => Live;
        public float U => Mathf.Clamp01(Age / Mathf.Max(.001f, Life));

        /// <summary>Let go of a held piece: it shuts in `seconds`.</summary>
        public void Drop(float seconds)
        {
            if (!Held) return;
            Held = false;
            Life = Age + seconds;
            Down = seconds;
        }

        /// <summary>It shuts in `seconds` from now, if it would have stood longer; what has not opened yet never does.</summary>
        public void End(float seconds)
        {
            if (Wait > 0) { Kill(); return; }
            Held = false;
            if (Life - Age <= seconds) return;
            Life = Age + seconds;
            Down = seconds;
        }

        /// <summary>Gone at once.</summary>
        public void Kill()
        {
            Held = false;
            Age = Life = 1;
        }
    }

    /// <summary>
    /// Everything the masks do to the paper (2026-12-22): a small pool of quads drawn by one shader, moved on the fight's own
    /// time (so the player's slow motion slows them too). Drawing only.
    /// </summary>
    public sealed class PaperStack
    {
        const int Sheets = 5;
        /// <summary>So many pieces there are at most at once.</summary>
        public const int Most = 160;
        // One material for each of the shader's three smaller programs: what burns, what is card, what is cut into the floor.
        static readonly string[] Sets = { "BURN_SET", "CARD_SET", "CUT_SET" };
        static readonly Material[] materials = new Material[3];
        // The road's two: what is solid, what is power.
        static readonly string[] InkSets = { "INK_SOLID", "INK_POWER" };
        static readonly Material[] inkMaterials = new Material[2];
        static Mesh quad;
        static readonly int OfId = Shader.PropertyToID("_Of"), GoId = Shader.PropertyToID("_Go"), BoxId = Shader.PropertyToID("_Box"),
            HowId = Shader.PropertyToID("_How"), GlowId = Shader.PropertyToID("_Glow"), MoreId = Shader.PropertyToID("_More"), LampId = Shader.PropertyToID("_Lamp"), InkId = Shader.PropertyToID("_Ink");
        readonly Transform root;
        readonly List<CutPiece> live = new List<CutPiece>();
        readonly Stack<MeshRenderer> free = new Stack<MeshRenderer>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector4[] inks = new Vector4[Sheets];

        public static bool Ready
        {
            get
            {
                if (materials[0] != null && quad != null) return true;
                var shader = Resources.Load<Shader>("Fx/PaperStack");
                if (shader == null || !shader.isSupported) return false;
                for (int i = 0; i < Sets.Length; i++)
                {
                    materials[i] = new Material(shader) { name = "paper stack " + i, hideFlags = HideFlags.DontSave };
                    foreach (var word in Sets) materials[i].DisableKeyword(word);
                    materials[i].EnableKeyword(Sets[i]);
                }
                var ink = Resources.Load<Shader>("Fx/RoadInk");
                for (int i = 0; ink != null && i < InkSets.Length; i++)
                {
                    inkMaterials[i] = new Material(ink) { name = "road ink " + i, hideFlags = HideFlags.DontSave };
                    foreach (var word in InkSets) inkMaterials[i].DisableKeyword(word);
                    inkMaterials[i].EnableKeyword(InkSets[i]);
                }
                quad = new Mesh { name = "paper stack", hideFlags = HideFlags.DontSave };
                quad.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) };
                quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                quad.RecalculateBounds();
                return true;
            }
        }

        /// <summary>`ahead`: so many pieces are made now, so that none has to be in the middle of a blow.</summary>
        public PaperStack(Transform world, int ahead = 0)
        {
            root = new GameObject("paper stacks").transform;
            root.SetParent(world, false);
            if (ahead <= 0 || !Ready) return;
            var made = new MeshRenderer[ahead];
            for (int i = 0; i < ahead; i++)
            {
                made[i] = Make();
                made[i].enabled = false;
            }
            // The first one made is the first one taken, as if they were made one after the other.
            for (int i = ahead - 1; i >= 0; i--) free.Push(made[i]);
        }

        MeshRenderer Make()
        {
            var go = new GameObject("piece");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            return go.AddComponent<MeshRenderer>();
        }

        public int Count => live.Count;

        /// <summary>Put a piece on the stage; its first frame is drawn at once.</summary>
        public CutPiece Add(CutPiece p)
        {
            if (!Ready || root == null) return p;
            // A long chain keeps its newest.
            if (live.Count >= Most)
                for (int i = 0; i < live.Count; i++)
                    if (!live[i].Held) { Free(live[i]); live.RemoveAt(i); break; }
            if (p.Seed == 0) p.Seed = Random.Range(1f, 60f);
            p.R = free.Count > 0 ? free.Pop() : null;
            if (p.R == null) p.R = Make();
            p.R.sharedMaterial = p.Shape >= PaperShape.Spikes ? inkMaterials[p.Shape >= PaperShape.Blast ? 1 : 0] : materials[p.Shape >= PaperShape.Slit ? 2 : p.Shape >= PaperShape.Crystals ? 1 : 0];
            p.Live = true;
            live.Add(p);
            Show(p, 0);
            return p;
        }

        void Free(CutPiece p)
        {
            p.Live = false;
            if (p.R == null) return;
            p.R.enabled = false;
            free.Push(p.R);
            p.R = null;
        }

        public void Clear()
        {
            foreach (var p in live) Free(p);
            live.Clear();
        }

        public void Step(float dt)
        {
            for (int i = 0; i < live.Count; i++)
            {
                var p = live[i];
                if (p.Wait > 0)
                {
                    p.Wait -= dt;
                    if (p.Wait > 0) continue;
                    p.Wait = 0;
                }
                else p.Age += dt;
                if (!p.Held && p.Age >= p.Life || p.R == null)
                {
                    Free(p);
                    live.RemoveAt(i--);
                    continue;
                }
                Show(p, dt);
            }
        }

        static float Ease(float x) => 1 - (1 - x) * (1 - x) * (1 - x);

        void Show(CutPiece p, float dt)
        {
            if (p.R == null) return;
            if (p.Wait > 0) { p.R.enabled = false; return; }
            p.Move?.Invoke(p, dt);
            float up = p.Up > 0 ? Mathf.Clamp01(p.Age / p.Up) : 1;
            float down = p.Held || p.Down <= 0 ? 0 : Mathf.Clamp01((p.Age - (p.Life - p.Down)) / p.Down);
            p.Open = Ease(up) * (1 - down * down * (3 - 2 * down));
            bool inked = p.Shape >= PaperShape.Spikes, cut = p.Shape >= PaperShape.Slit && !inked;
            float S = p.Size, w, h, ox = 0, oy = 0, turn = p.Turn * Mathf.Deg2Rad;
            // The box the shape is drawn in, and its middle from the shape's own origin (y up).
            switch (p.Shape)
            {
                case PaperShape.Flame: w = S * 1.5f + 24; h = S * 1.2f + 30; oy = S * .52f; break;
                case PaperShape.Comet: w = S * 7.2f + 24; h = S * 4 + 24; ox = -S * 2.2f; break;
                case PaperShape.Moon: w = S * 1.5f + 24; h = S * 2.2f + 24; break;
                case PaperShape.Bolt: w = S + 70; h = S * p.More.x * 2.8f + p.Count * 4.6f + 50; ox = S * .5f; break;
                case PaperShape.Zap: w = S * 1.36f + 30; h = S * .66f + 30; break;
                case PaperShape.Streamers: w = S * 1.25f + 40; h = S * .62f + 30; ox = -S * .56f; break;
                case PaperShape.Sight: w = h = S * 2 + p.More.y * 2 + 30; break;
                case PaperShape.Briar: w = S * 1.95f + 24; h = S * .8f + 24; oy = S * .3f; break;
                case PaperShape.Cloud: w = S * 1.9f + 24; h = S * 1.05f + 24; oy = S * .16f; break;
                case PaperShape.Thorns: w = S * 1.8f + 24; h = S * 1.3f + 24; oy = S * .5f; break;
                case PaperShape.Crystals: w = S * 2 + 24; h = S * 1.3f + 24; oy = S * .5f; break;
                case PaperShape.Slabs: w = S * 2.4f + 24; h = S * 1.35f + 24; oy = S * .5f; break;
                case PaperShape.Fan:
                {
                    // Past a half round it hangs down on both sides.
                    float low = Mathf.Max(.2f, -Mathf.Cos(Mathf.Min(Mathf.PI, p.More.x)));
                    w = S * 2.15f + 24; h = S * (1.06f + low) + 24; oy = S * (1.06f - low) * .5f; break;
                }
                case PaperShape.Ghost: w = S + 24; h = S * 1.25f + 24; oy = S * .5f; break;
                case PaperShape.Shafts: w = p.Count * 2.1f; h = S * 1.04f + p.Count * .56f; oy = (S * 1.04f - p.Count * .56f) * .5f; break;
                case PaperShape.Slit: case PaperShape.Tear: Lying(S * .5f, p.Count + (p.Shape == PaperShape.Tear ? S * .12f : 0), 0, out w, out h, out ox, out oy); break;
                case PaperShape.Trail: Lying(Mathf.Min(p.More.x, p.More.w) * .5f + 10, p.Count + 18, Mathf.Min(p.More.x, p.More.w) * .5f, out w, out h, out ox, out oy); break;
                case PaperShape.Burn: w = S * 2.9f + 112; h = w * p.Flat; break;
                case PaperShape.Lace: case PaperShape.Flake: case PaperShape.Wings: case PaperShape.Dots: w = S * 2.1f + 112; h = w * p.Flat; break;
                case PaperShape.Spikes: case PaperShape.Rocks: case PaperShape.Horns: case PaperShape.Bramble: w = S * 2.2f + 30; h = S * 1.35f + 30; oy = S * .55f; break;
                case PaperShape.Boulder: w = h = S * 2 + 24; break;
                case PaperShape.Shards: w = h = S * 2.2f + 24; break;
                case PaperShape.Card: w = p.Count + 40; h = S + 40; break;
                case PaperShape.IceBlock: w = p.Count * 1.4f + 36; h = S * 1.2f + 36; oy = S * .5f; break;
                case PaperShape.Ring: w = h = S * 2 + p.More.y * 2 + 24; break;
                case PaperShape.Dart: w = S * 1.2f + 20; h = S * .6f + 20; break;
                case PaperShape.Wreath: w = h = S * 2.9f + 24; break;
                case PaperShape.Puff: w = S * 2.6f + 20; h = S * 1.5f + 20; oy = S * .15f; break;
                case PaperShape.Torn: Lying(S * .5f, p.Count * 2.5f, 0, out w, out h, out ox, out oy); break;
                case PaperShape.Reach: w = S * 2 + 24; h = w * p.Flat; break;
                case PaperShape.Gale: w = S * 1.04f + p.More.w * .5f + 40; h = p.More.w * 3 + 40; ox = S * .5f; break;
                case PaperShape.Blast: w = h = S * 2.7f + 16; oy = S * .1f; break;
                case PaperShape.Tongue: w = S * 1.8f + 16; h = S * 1.2f + 24; oy = S * .52f; break;
                case PaperShape.Ball: w = S * 6; h = S * 4; ox = -S * 1.5f; break;
                case PaperShape.Streak: w = p.More.x + S * 4 + 20; h = S * 5 + 16; ox = -p.More.x * .5f; break;
                case PaperShape.Pow: w = h = S * 2.1f + 10; break;
                case PaperShape.Zigzag: w = S + 70; h = S * p.More.x * 2.8f + p.Count * 4.6f + 50; ox = S * .5f; break;
                case PaperShape.Wave: w = S * 2 * (1 + p.More.x * .6f) + 16; h = w * p.Flat; break;
                case PaperShape.Brow: w = S * 3.7f; h = S * 2.4f + 10; ox = -S * 1.35f; break;
                case PaperShape.Slash: w = h = S * 1.5f + 24; break;
                default: w = S * 2.3f + 24; h = w * p.Flat; break;
            }
            // Room for its glow, which ends inside the box.
            if (!cut && !inked && p.Glow.a > 0) { w += 56; h += 56; }
            void Lying(float along, float across, float mid, out float bw, out float bh, out float bx, out float by)
            {
                float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
                bw = 2 * (Mathf.Abs(c) * along + Mathf.Abs(s) * across + 56);
                bh = 2 * (Mathf.Abs(s) * along + Mathf.Abs(c) * across + 56) * p.Flat;
                bx = c * mid;
                by = s * mid * p.Flat;
            }
            var t = p.R.transform;
            // A cut turns in the floor's plane (the shader does that); a raised piece turns on the screen. A sight turns in the
            // shader too, so its shade stays where it falls.
            // (Neither the stack nor the screen's world is ever moved: a place under them is a place in the world.)
            bool lies = cut && p.Shape != PaperShape.Shafts || p.Flat < 1 || p.Shape == PaperShape.Sight;
            if (lies || p.Turn == 0)
            {
                t.SetLocalPositionAndRotation(Design.World(p.At.x + ox, p.At.y - oy), Quaternion.identity);
            }
            else
            {
                float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
                t.SetLocalPositionAndRotation(Design.World(p.At.x + ox * c - oy * s, p.At.y - (ox * s + oy * c)), Quaternion.Euler(0, 0, p.Turn));
            }
            t.localScale = new Vector3(w, h, 1) / Design.PixelsPerUnit;
            for (int i = 0; i < Sheets; i++) inks[i] = p.Inks != null && p.Inks.Length > 0 ? (Vector4)p.Inks[Mathf.Min(i, p.Inks.Length - 1)] : Vector4.one;
            block.SetVector(OfId, new Vector4((int)p.Shape, S, p.Age, p.U));
            block.SetVector(GoId, new Vector4(p.Seed, p.Count, p.Open, lies ? turn : 0));
            block.SetVector(BoxId, new Vector4(w, h, ox, oy));
            if (inked)
            {
                // The light stays where it is, whichever way the piece is turned.
                float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
                block.SetVector(LampId, new Vector4(.64f * c + .77f * s, .77f * c - .64f * s, 0, 0));
                block.SetVector(HowId, new Vector4(0, Sheets, p.Line, p.Flat));
            }
            else block.SetVector(HowId, new Vector4(cut ? 1 : 0, Mathf.Clamp(p.Sheets, 1, cut ? 3 : Sheets), p.Thick, p.Flat));
            block.SetVector(GlowId, p.Glow);
            block.SetVector(MoreId, p.More);
            block.SetVectorArray(InkId, inks);
            p.R.SetPropertyBlock(block);
            p.R.sortingOrder = p.Order;
            if (!p.R.enabled) p.R.enabled = true;
        }
    }
}
