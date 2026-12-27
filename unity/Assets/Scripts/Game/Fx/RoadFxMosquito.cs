using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The mosquito at work (2026-12-27, the designer's "one speedy hero, with life steal on hits"; his rules: Rules/RoadMosquito.cs, RoadStraw.cs, how he flies: RoadFly.cs, whoever he
    // has emptied: RoadFoeDry.cs). One thing is to be seen of a block: one line in his colour right through all of them, a corner of it at each one stung. It stays until he is home
    // and goes from its start on. What he drinks flies to him in drops, a few of a block, and what he hands on is one drop, bigger, from his belly to whoever gets it.
    internal sealed partial class RoadFx
    {
        const int Mosquito = RoadFight.Mosquito;
        static readonly Color[] VioletInk = Inks(0x5e0a94, 0xc300ff, 0xefb4ff, 0xffffff), PrickInk = Inks(0x8a0fc0, 0xffe2c0, 0xfff6e8, 0xffffff);
        static readonly string[] MosquitoArts = { "road_drop", "road_gnat_1", "road_gnat_2", "road_bump" };

        /// <summary>He is among those who go.</summary>
        bool Thirsty
        {
            get
            {
                foreach (var h in fight.Heroes) if (h.Kind == Mosquito) return true;
                return false;
            }
        }

        static void PaintMosquito()
        {
            foreach (string key in MosquitoArts) Drawn(key);
            foreach (string key in RoadFoe.DryArts) Drawn(key);
        }

        void FirstMosquito(Vector2 at)
        {
            if (!Thirsty) return;
            void Once(string key)
            {
                if (!(Drawn(key) is Sprite art)) return;
                var r = Put(art, Over);
                Set(r, at, 0, .03f, .03f);
                firstFaces.Add(r);
            }
            foreach (string key in MosquitoArts) Once(key);
            foreach (string key in RoadFoe.DryArts) Once(key);
            if (threads.Count == 0) threads.Add(new Thread(world));
            var l = threads[0];
            l.Begin(null, at, 1);
            l.Add(at + new Vector2(5, 0));
            l.Draw(null, Over);
            firstThread = true;
        }
        bool firstThread;

        void AheadMosquito()
        {
            if (!Thirsty) return;
            while (snips.Count < 64) Stow(NewSnip());
            while (threads.Count < 3) threads.Add(new Thread(world));
            while (dropsReady.Count < 24) dropsReady.Push(new Drop());
            while (gnats.Count < Gnats) gnats.Add(new Gnat());
        }

        // --- The line right through them ---

        /// <summary>A strip with sharp corners, stage px; it is eaten up from its start.</summary>
        sealed class Thread
        {
            const int Most = 76;
            static Material material;
            static readonly int ColorA = Shader.PropertyToID("_ColorA"), ColorB = Shader.PropertyToID("_ColorB"), ColorC = Shader.PropertyToID("_ColorC"), CoreLo = Shader.PropertyToID("_CoreLo"),
                CoreHi = Shader.PropertyToID("_CoreHi"), Rim = Shader.PropertyToID("_Rim"), Sym = Shader.PropertyToID("_Sym"), AlphaId = Shader.PropertyToID("_Alpha");
            readonly Mesh mesh;
            readonly MeshRenderer view;
            readonly List<Vector3> verts = new List<Vector3>(4 * Most);
            readonly List<Vector2> uvs = new List<Vector2>(4 * Most), at = new List<Vector2>(Most), line = new List<Vector2>(Most + 1);
            /// <summary>No line comes to this corner from the one before: there only he flew.</summary>
            readonly List<bool> cuts = new List<bool>(Most), cut = new List<bool>(Most + 1);
            readonly List<int> tris = new List<int>(6 * Most);

            public RoadFlurry Of;
            /// <summary>Half as wide as it is, px; seconds since his block was over (under 0: it goes on); whom the last corner is at, how often he has been there running.</summary>
            public float Half, Ended;
            public int At, Again;

            public Thread(Transform world)
            {
                if (material == null && Resources.Load<Shader>("Fx/BlockRibbon") is Shader shader)
                {
                    material = new Material(shader) { name = "mosquito's line", hideFlags = HideFlags.DontSave };
                    material.SetColor(ColorA, Design.Hex(0xc300ff));
                    material.SetColor(ColorB, Design.Hex(0xfbe6ff));
                    material.SetColor(ColorC, Design.Hex(0x4a0878));
                    material.SetFloat(CoreLo, -.30f);
                    material.SetFloat(CoreHi, .30f);
                    material.SetFloat(Rim, .26f);
                    material.SetFloat(Sym, 1);
                    material.SetFloat(AlphaId, 1);
                }
                var go = new GameObject("mosquito's line");
                go.transform.SetParent(world, false);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                mesh = new Mesh { name = "mosquito's line", hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                view = go.AddComponent<MeshRenderer>();
                view.sharedMaterial = material;
                view.enabled = false;
            }

            public bool On => view != null && view.enabled;
            public Vector2 Last => at[at.Count - 1];

            public void Begin(RoadFlurry of, Vector2 from, float half)
            {
                Of = of;
                Half = half;
                Ended = -1;
                At = Again = 0;
                at.Clear();
                cuts.Clear();
                at.Add(from);
                cuts.Add(true);
                view.enabled = material != null;
            }

            public void Add(Vector2 p, bool anew = false)
            {
                if (!anew && (p - Last).sqrMagnitude < 9) return;
                if (at.Count >= Most) { at.RemoveAt(0); cuts.RemoveAt(0); }
                at.Add(p);
                cuts.Add(anew);
            }

            public void Stop() { view.enabled = false; Of = null; }

            /// <summary>The screen is left: what was made in code does not go with it by itself.</summary>
            public void Drop() { if (mesh != null) UnityEngine.Object.Destroy(mesh); }

            /// <summary>`head`: where he is with his rapier right now; `gone`: so much of its length is eaten up, 0 to 1.</summary>
            public void Draw(Vector2? head, int order, float gone = 0)
            {
                view.sortingOrder = order;
                line.Clear();
                cut.Clear();
                line.AddRange(at);
                cut.AddRange(cuts);
                if (head is Vector2 h && (h - Last).sqrMagnitude > 9) { line.Add(h); cut.Add(false); }
                verts.Clear();
                uvs.Clear();
                tris.Clear();
                float all = 0;
                for (int i = 1; i < line.Count; i++) if (!cut[i]) all += (line[i] - line[i - 1]).magnitude;
                // (`thin`: where this piece of it begins.)
                float from = gone * all, s = 0, thin = from;
                bool joined = false;
                void Pair(Vector2 p, Vector2 side)
                {
                    int k = verts.Count;
                    verts.Add(Design.World(p.x + side.x, p.y + side.y));
                    verts.Add(Design.World(p.x - side.x, p.y - side.y));
                    uvs.Add(new Vector2(0, 1));
                    uvs.Add(new Vector2(0, -1));
                    if (joined)
                    {
                        tris.Add(k - 2); tris.Add(k - 1); tris.Add(k);
                        tris.Add(k - 1); tris.Add(k + 1); tris.Add(k);
                    }
                    joined = true;
                }
                for (int i = 0; i < line.Count && line.Count > 1; i++)
                {
                    bool ends = i + 1 == line.Count || cut[i + 1], begins = i == 0 || cut[i];
                    if (begins) { joined = false; thin = Mathf.Max(s, from); }
                    if (begins && ends) continue;
                    float far = ends ? 0 : (line[i + 1] - line[i]).magnitude;
                    if (s + far <= from) { s += far; continue; }
                    var next = ends ? (line[i] - line[i - 1]).normalized : (line[i + 1] - line[i]) / far;
                    bool first = !joined;
                    var p = first && s < from ? line[i] + next * (from - s) : line[i];
                    // It begins thin.
                    float wide = Half * Mathf.Clamp01(.1f + (Mathf.Max(s, from) - thin) / 64);
                    Vector2 n1 = new Vector2(next.y, -next.x) * wide;
                    s += far;
                    if (first) { Pair(p, n1); continue; }
                    var was = (line[i] - line[i - 1]).normalized;
                    Vector2 n0 = new Vector2(was.y, -was.x) * wide, mid = (n0 + n1) * .5f;
                    float close = wide > 0 ? mid.magnitude / wide : 1;
                    // A sharp corner is as sharp as it is; one that goes right back on itself is two ends.
                    if (close > .3f) { Pair(p, mid / (close * close)); continue; }
                    Pair(p, n0);
                    joined = false;
                    Pair(p, n1);
                }
                mesh.Clear();
                mesh.SetVertices(verts);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(tris, 0, false);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000);
            }
        }
        readonly List<Thread> threads = new List<Thread>();

        /// <summary>The screen is left.</summary>
        public void Left()
        {
            foreach (var l in threads) l.Drop();
            foreach (var y in new[] { yarn, rear, knit }) y?.Drop();
        }
        /// <summary>Seconds after a block the line still stands whole, and until it is eaten up.</summary>
        const float LineStays = .10f, LineGoes = .30f;

        void StepThreads(RoadHero h, float dt)
        {
            // (Two blocks at once: he goes with the later one, RoadScene.Seeks.)
            RoadFlurry now = null;
            foreach (var f in fight.Flurries) if (!f.Swarm) now = f;
            foreach (var l in threads)
            {
                if (!l.On || firstThread) continue;
                bool goes = l.Of != null && fight.Flurries.Contains(l.Of) && h != null && !h.Of.Down;
                l.Ended = goes ? -1 : Mathf.Max(0, l.Ended) + dt;
                float gone = Mathf.Clamp01((l.Ended - LineStays) / LineGoes);
                if (gone >= 1) { l.Stop(); continue; }
                l.Draw(goes && l.Of == now && !Far(l, h.Tip) ? h.Tip : (Vector2?)null, Over + 3, gone * gone * (3 - 2 * gone));
            }
        }

        /// <summary>On the round deck there is no line from one side to the other: it went across the faces of the three, and nobody stands on the way. A new one begins right before whom he
        /// stings there; the way there are only the pale copies of him.</summary>
        bool Far(Thread l, Vector2 to) => Around && (l.At == 0 || (to - l.Last).sqrMagnitude > LineMost * LineMost);
        const float LineMost = 250, LineLeads = 90;

        /// <summary>One more corner of it: with a peak between two of them, and in the same one round and round.</summary>
        void Stitch(Thread l, RoadFoe f)
        {
            var heart = f.Heart;
            if (l.At != f.Of.Id && Far(l, heart))
            {
                l.Add(heart + (l.Last - heart).normalized * LineLeads, true);
                l.At = f.Of.Id;
                l.Again = 0;
                l.Add(heart);
                return;
            }
            if (l.At == f.Of.Id)
            {
                float a = ++l.Again * 2.513f + l.Of.Id;
                l.Add(heart + new Vector2(Mathf.Cos(a) * Mathf.Clamp(.62f * (float)f.Of.Of.Wide, 16, 80), Mathf.Sin(a) * Mathf.Clamp(.27f * f.Tall, 14, 80)));
                return;
            }
            if (l.At != 0)
            {
                var mid = (l.Last + heart) * .5f;
                mid.y -= Mathf.Clamp(.9f * (heart - l.Last).magnitude, 24, 88);
                // (Never across the faces of the three.)
                if (Around && Mathf.Abs(mid.x - Heart.x) < 150 && mid.y > Heart.y - 310 && mid.y < Heart.y + 70) mid.y = Heart.y - 310;
                l.Add(mid);
            }
            l.At = f.Of.Id;
            l.Again = 0;
            l.Add(heart);
        }

        // --- His block, and every sting ---

        // So many stings of a block have landed, and how many it has: the last few blocks, each by itself.
        struct Count { public int Of, Done, All; }
        readonly Count[] counts = new Count[8];
        int counted;

        /// <summary>A block of his goes off.</summary>
        public void Flurries(RoadHero h, RoadEvent e)
        {
            RoadFlurry of = null;
            foreach (var f in fight.Flurries) if (f.By == h.Of.Seat && f.Size == e.Size) of = f;
            if (of != null) counts[counted++ % counts.Length] = new Count { Of = of.Id, All = Mathf.Max(1, of.Many * (of.Swarm ? RoadFight.SwarmTurns : 1)) };
            int big = Mathf.Min(e.Size, 3);
            Sfx.Play("buzzes", 1.2f - .1f * big);
            if (of == null) return;
            if (of.Swarm) { Swarms(h); return; }
            if (of.Straw) return;
            Thread l = null;
            foreach (var t in threads) if (!t.On || l == null || l.On && t.Ended > l.Ended) l = t;
            l?.Begin(of, h.Tip, (2.9f + .6f * big) * h.Fine);
        }

        /// <summary>He stings this one: a small pale star, and a tone higher each time; a fifth up if it could not hit back.</summary>
        public void Pricked(RoadHero h, RoadFoe f, RoadEvent e)
        {
            var at = f.Heart;
            bool held = e.Amount > 0, block = e.Size > 0;
            // Which one of its block this is, 0 to 1; at most eight drops of a block.
            float nth = 0;
            bool drips = true;
            for (int i = 0; i < counts.Length && block; i++)
                if (counts[i].Of == e.Block)
                {
                    nth = Mathf.Clamp01(counts[i].Done / (float)counts[i].All);
                    drips = counts[i].Done % Mathf.Max(1, Mathf.CeilToInt(counts[i].All / 8f)) == 0;
                    counts[i].Done++;
                }
            if (e.Look == RoadLook.Straw)
            {
                f.Sips();
                Drips(f.Crest, h, 1.5f);
                Sfx.Once("slurps", (.85f + .5f * nth) * (held ? 1.25f : 1), .04f);
                return;
            }
            if (e.Look == RoadLook.Swarm) Calls(f);
            else if (block)
                foreach (var l in threads)
                    if (l.On && l.Of != null && l.Of.Id == e.Block && l.Ended < 0) { Stitch(l, f); at = l.Last; break; }
            float size = (block ? held ? 58 : 44 : held ? 40 : 30) * (f.Of.Of.Small ? .85f : 1);
            Raise(PaperShape.Pow, at.x, at.y, size, PrickInk, block ? .19f : .15f, Level(f.Feet, Over, 5), 4, Random.Range(0, 90f), more: new Vector4(.16f, .74f), down: 0);
            Sfx.Once("stings", (.9f + .55f * nth) * (held ? 1.5f : 1) * (block ? 1 : .85f), block ? .022f : .05f);
            if (drips) Drips(at, h, block ? 1.15f : .9f);
        }

        // --- What he drinks, and what he hands on ---

        sealed class Drop { public SpriteRenderer R; public Vector2 From, Bow; public RoadHero To; public float T, Time, Big; public double Amount; public bool Gift; }
        readonly List<Drop> drops = new List<Drop>();
        readonly Stack<Drop> dropsReady = new Stack<Drop>();
        /// <summary>What a hero gets is there: it is written over him (RoadScene).</summary>
        public Action<RoadHero, double> Gets;
        /// <summary>Where each of the three has struck last, while all of them drink.</summary>
        readonly Vector2[] struckAt = new Vector2[3];

        void Drips(Vector2 from, RoadHero to, float big, float time = .24f, double amount = 0, bool gift = false)
        {
            if (!(Drawn("road_drop") is Sprite art)) { if (gift) Gets?.Invoke(to, amount); return; }
            var d = dropsReady.Count > 0 ? dropsReady.Pop() : new Drop();
            d.R = Put(art, Before + 4);
            d.From = from;
            d.To = to;
            d.T = 0;
            d.Time = time * Random.Range(.9f, 1.15f);
            d.Big = big;
            d.Amount = amount;
            d.Gift = gift;
            d.Bow = new Vector2(Random.Range(-34f, 34f), -Random.Range(30f, 74f)) * (gift ? 1.3f : 1);
            drops.Add(d);
        }

        /// <summary>His mouth, and the middle of anybody else.</summary>
        static Vector2 Mouth(RoadHero h) => h.Of.Kind == Mosquito ? h.At + new Vector2(14 * h.Way, -34) : h.At + new Vector2(0, 14);

        void StepDrops(float dt)
        {
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.T += dt;
                float u = Mathf.Clamp01(d.T / d.Time), e = u * u * (3 - 2 * u);
                var to = Mouth(d.To);
                Vector2 at = Vector2.Lerp(d.From, to, e) + d.Bow * (4 * u * (1 - u)), on = Vector2.Lerp(d.From, to, Mathf.Min(1, e + .05f)) + d.Bow * (4 * Mathf.Min(1, u + .04f) * (1 - Mathf.Min(1, u + .04f)));
                // (Its point is behind, as a drop flies.)
                Fit(d.R, at, Points(on - at) + 90, 15 * d.Big * Mathf.Lerp(.7f, 1, Mathf.Clamp01(u * 5)));
                d.R.sortingOrder = Around ? Mathf.Max(Before, d.To.Order + 6) : Before + 4;
                if (u < 1) continue;
                drops.RemoveAt(i);
                Stow(d.R);
                d.R = null;
                if (d.Gift && !d.To.Of.Down)
                {
                    Raise(PaperShape.Pow, to.x, to.y, 54 * Mathf.Min(1.3f, d.Big * .5f), VioletInk, .2f, Before + 5, 6, Random.Range(0, 60f), more: new Vector4(.2f, .6f), down: 0);
                    Gets?.Invoke(d.To, d.Amount);
                    Sfx.Once("gulp", 1.3f, .08f);
                }
                dropsReady.Push(d);
            }
        }

        /// <summary>Somebody gets health of him: he himself, all of a block at once, or another one, out of his belly; as long as all three drink, from whom that one has struck.</summary>
        public void Feeds(RoadHero from, RoadHero to, int size, double amount)
        {
            if (from == null || from == to) { Gets?.Invoke(to, amount); return; }
            bool treat = size == 0 && fight.Treat > 0 && struckAt[to.Of.Seat % 3] != Vector2.zero;
            Drips(treat ? struckAt[to.Of.Seat % 3] : from.At + new Vector2(-30 * from.Way, 22), to, treat ? 1.3f : 2.2f, treat ? .2f : .26f, amount, true);
        }

        // --- The swarm ---

        const int Gnats = 14;
        sealed class Gnat { public SpriteRenderer R; public Vector2 At; public RoadFoe To; public float Age, Phase, Used, Big; public int Way; }
        readonly List<Gnat> gnats = new List<Gnat>();
        bool swarming;

        void Swarms(RoadHero h)
        {
            if (!(Drawn("road_gnat_1") is Sprite art)) return;
            swarming = true;
            for (int i = 0; i < gnats.Count; i++)
            {
                var g = gnats[i];
                g.R ??= Put(art, Over + 7);
                g.At = h.At;
                g.To = null;
                g.Age = -.012f * i;
                g.Used = -i;
                g.Phase = Random.Range(0, 6.28f);
                g.Big = Random.Range(.85f, 1.2f);
                g.Way = h.Way;
            }
            GameRoot.I.Kick(0, 3);
        }

        /// <summary>The next of them goes for this one.</summary>
        void Calls(RoadFoe f)
        {
            Gnat next = null;
            foreach (var g in gnats) if (g.R != null && (next == null || g.Used < next.Used)) next = g;
            if (next == null) return;
            next.To = f;
            next.Used = time;
        }

        void StepGnats(RoadHero h, float dt)
        {
            if (!swarming) return;
            bool goes = false, left = false;
            foreach (var f in fight.Flurries) goes |= f.Swarm;
            goes &= h != null;
            Sprite up = Drawn("road_gnat_1"), down = Drawn("road_gnat_2") ?? up;
            foreach (var g in gnats)
            {
                if (g.R == null) continue;
                g.Age += dt;
                var home = h != null ? h.At : g.At;
                bool at = goes && g.To != null && g.To.Made;
                var to = (at ? g.To.Heart : home + (goes ? new Vector2(190 * g.Way, -60) : Vector2.zero)) + new Vector2(Mathf.Sin(time * 23 + g.Phase) * 26, Mathf.Cos(time * 19 + 2 * g.Phase) * 20);
                var was = g.At;
                if (g.Age > 0) g.At = Vector2.Lerp(to, g.At, Mathf.Exp(-dt * (goes ? 17 : 12)));
                if (!goes && ((g.At - home).magnitude < 46 || h == null)) { Stow(g.R); g.R = null; g.To = null; continue; }
                left = true;
                float x = g.At.x - was.x;
                if (Mathf.Abs(x) > 60 * dt) g.Way = x > 0 ? 1 : -1;
                var art = (int)(time * 26 + g.Phase * 3) % 2 == 0 ? up : down;
                if (g.R.sprite != art) { g.R.sprite = art; Fx.BindTexture(g.R); }
                float wide = 42 * g.Big * Mathf.Clamp01(g.Age * 12);
                Fit(g.R, g.At, -8 * g.Way, wide * g.Way, wide * .82f);
            }
            swarming = left;
        }

        // --- "Itch": a bump on its head as long as it scratches ---

        sealed class Bump { public RoadFoe Of; public SpriteRenderer R; public MaskClimbScreen.Spring Grow; }
        readonly Dictionary<int, Bump> bumps = new Dictionary<int, Bump>();

        public void Itches(RoadFoe f)
        {
            Sfx.Once("pluck", 1.5f, .06f);
            if (bumps.ContainsKey(f.Of.Id) || !(Drawn("road_bump") is Sprite art)) return;
            bumps[f.Of.Id] = new Bump { Of = f, R = Put(art, Over) };
        }

        void StepBumps(float dt)
        {
            if (bumps.Count == 0) return;
            gone.Clear();
            foreach (var kv in bumps)
            {
                var b = kv.Value;
                if (!b.Of.Made || b.Of.Of.Down || b.Of.Of.Itches <= 0 || !fight.Foes.Contains(b.Of.Of)) { gone.Add(kv.Key); continue; }
                float big = b.Grow.Step(dt, Mathf.Clamp01((float)b.Of.Of.Itches * 7), 26, .32f), wide = Mathf.Clamp(.24f * b.Of.Tall, 28, 46);
                Fit(b.R, b.Of.Crest + new Vector2(0, 2 - .3f * wide * big), 0, wide * (1.15f - .15f * big), wide * .76f * Mathf.Max(.02f, big));
                b.R.sortingOrder = b.Of.Fig.Order + 3;
            }
            foreach (int id in gone) { Stow(bumps[id].R); bumps.Remove(id); }
        }

        // --- "Slap" ---

        /// <summary>It has slapped at him and hit itself in the face.</summary>
        public void Slapped(RoadFoe f)
        {
            var at = f.Heart - new Vector2(0, .22f * f.Tall);
            Raise(PaperShape.Pow, at.x, at.y, Mathf.Clamp(.95f * f.Tall, 130, 230), PrickInk, .34f, Before + 64, 9, Random.Range(0, 40f), more: new Vector4(.3f, .46f), down: 0);
            Glow(Under(f), Light(Mosquito), 1.2f, 380, .35f, 120);
            f.Slaps();
            Sfx.Play("slap", .85f);
            GameRoot.I.Kick(at.x < Heart.x && Around ? -8 : 8, 4);
        }

        // --- Its blow has just been stopped: for a moment it sees stars, and is anybody's for him ---

        readonly Dictionary<int, CutPiece[]> reels = new Dictionary<int, CutPiece[]>();

        void StepReels()
        {
            foreach (var u in fight.Foes)
                if (u.Reels > 0 && !u.Down && u.Daze <= 0 && u.Ice <= 0 && !reels.ContainsKey(u.Id) && Find(u.Id) is RoadFoe f && f.Made)
                {
                    var stars = reels[u.Id] = new CutPiece[4];
                    for (int i = 0; i < stars.Length; i++) stars[i] = Hold(Raise(PaperShape.Pow, f.Crest.x, f.Crest.y - 20, 24, Gleam, 1, Over + 4, 5, more: new Vector4(0, .5f), up: .08f));
                }
            if (reels.Count == 0) return;
            gone.Clear();
            foreach (var kv in reels)
            {
                var f = Find(kv.Key);
                if (f == null || !f.Made || f.Of.Down || f.Of.Reels <= 0 || f.Of.Daze > 0 || f.Of.Ice > 0) { gone.Add(kv.Key); continue; }
                float left = Mathf.Clamp01(.3f + (float)f.Of.Reels * 4), wide = Mathf.Clamp((float)f.Of.Of.Wide * .9f, 40, 96);
                for (int i = 0; i < kv.Value.Length; i++)
                {
                    float a = time * 6.2f + i * Mathf.PI * 2 / kv.Value.Length, near = Mathf.Sin(a);
                    var p = kv.Value[i];
                    p.At = f.Crest + new Vector2(Mathf.Cos(a) * wide, -18 + near * 13);
                    p.Size = (23 + 5 * near) * left;
                    p.Turn = time * 140 + 40 * i;
                    p.Order = Level(f.Feet, Over, near > 0 ? 6 : 3);
                    p.Age = Mathf.Min(p.Age, .28f);
                }
            }
            foreach (int id in gone) { foreach (var p in reels[id]) p.Drop(.1f); reels.Remove(id); }
        }

        // --- "Drinks for all": a ring in his colour lies at the feet of all three as long as it lasts ---

        readonly Dictionary<RoadHero, Round> treats = new Dictionary<RoadHero, Round>();

        void StepTreat(float dt, IEnumerable<RoadHero> heroes)
        {
            if (fight.Treat <= 0 && treats.Count == 0) Array.Clear(struckAt, 0, struckAt.Length);
            Feet(treats, Mosquito, fight.Treat, heroes, dt);
        }

        /// <summary>A ring in this one's colour at the feet of everybody he makes stronger, for so many seconds more (it beats as it runs out). The llama's scarf lies round the other two.</summary>
        void Feet(Dictionary<RoadHero, Round> all, int giver, double left, IEnumerable<RoadHero> heroes, float dt)
        {
            if (left <= 0 && all.Count == 0) return;
            bool For(RoadHero h) => giver == Llama ? Wears(h) : !h.Of.Down;
            if (left > 0)
                foreach (var h in heroes)
                {
                    if (!For(h) || all.ContainsKey(h) || giver != Llama && fight.Yard && h.Of != fight.Stands) continue;
                    var r = all[h] = new Round { Ring = Hold(Swath(giver, new Vector2(h.Place.x, h.Floor + 4), 10, 1, 0, new Vector4(4, -20, 0, 0))) };
                    if (!Around) r.Ring.Flat = .34f;
                }
            ended.Clear();
            foreach (var kv in all)
            {
                var (h, r) = (kv.Key, kv.Value);
                bool on = left > 0 && For(h);
                r.Shown = Mathf.MoveTowards(r.Shown, on ? 1 : 0, dt * 7);
                if (!on && r.Shown <= 0) { ended.Add(h); continue; }
                r.Ring.At = new Vector2(h.Place.x, h.Floor + 4);
                r.Ring.Size = 72 * Soft(0, 1, r.Shown) * (left < .6 ? 1 + .05f * Mathf.Sin(time * 40) : 1);
                r.Ring.Age = Mathf.Min(r.Ring.Age, .5f);
            }
            foreach (var h in ended) { all[h].Ring.Drop(.05f); all.Remove(h); }
        }

        // --- So fast that he is still seen where he has just been ---

        const int Ghosts = 3;
        const float Lag = .034f;
        struct Been { public Vector2 At; public float T; }
        readonly Been[] been = new Been[32];
        readonly SpriteRenderer[] ghosts = new SpriteRenderer[Ghosts];
        int beens;
        float quick;

        void StepGhosts(RoadHero h, float dt)
        {
            if (h == null || !h.Bodied || h.Of.Down || h.Dark)
            {
                for (int i = 0; i < Ghosts; i++) { Stow(ghosts[i]); ghosts[i] = null; }
                return;
            }
            var now = h.Soles;
            quick = Mathf.MoveTowards(quick, h.Fly.Out && h.Fly.Speed > 620 ? 1 : 0, dt * 9);
            for (int i = 0; i < Ghosts; i++)
            {
                // Where he was so long ago.
                var at = now;
                for (int k = 0; k < Mathf.Min(beens, been.Length); k++)
                {
                    var b = been[(beens - 1 - k) % been.Length];
                    if (time - b.T >= Lag * (i + 1)) { at = b.At; break; }
                }
                bool on = quick > 0 && (at - now).sqrMagnitude > 900;
                if (!on) { Stow(ghosts[i]); ghosts[i] = null; continue; }
                if (ghosts[i] == null) ghosts[i] = Put(Drawn("road_drop"), Over);
                h.Like(ghosts[i], at - now, 1, h.Order - 2 - i, true);
                RoadFoe.Hue(ghosts[i], Light(Mosquito), .85f);
                ghosts[i].color = new Color(1, 1, 1, (.5f - .14f * i) * quick);
            }
            been[beens++ % been.Length] = new Been { At = now, T = time };
        }

        // --- All of it ---

        void StepMosquito(float dt, IEnumerable<RoadHero> heroes)
        {
            RoadHero h = null;
            foreach (var one in heroes) if (one.Fly != null) h = one;
            StepThreads(h, dt);
            StepDrops(dt);
            StepGnats(h, dt);
            StepBumps(dt);
            StepReels();
            StepTreat(dt, heroes);
            StepGhosts(h, dt);
        }
    }
}
