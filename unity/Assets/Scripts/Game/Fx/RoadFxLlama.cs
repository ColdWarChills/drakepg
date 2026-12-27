using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The llama at work (2026-12-27, the designer's "it's often about the combination"; his rules: Rules/RoadLlama.cs, RoadScarf.cs, the hats on their heads: RoadFoeHat.cs, he himself:
    // RoadPose.cs). What is to be seen of his block: a ball of wool runs through the crowd, everybody it passes has a hat on, and one slack thread hangs from hat to hat, before all of
    // them. Another hero's block strikes one: the thread is straight in a blink and in that hero's colour, from the one who was struck out to both sides, and all are jerked up by their
    // hats. Then it is torn, and the hats fly. His scarf lies round the necks of the other two, and is drawn tight when one of them drags the other along.
    internal sealed partial class RoadFx
    {
        const int Llama = RoadFight.Llama;
        // Royal blue and white wool, always both; what he spits.
        static readonly Color[] WoolInk = Inks(0x2440c4, 0x3a5cff, 0xfff8ea, 0xffffff), SpitInk = Inks(0x5b86d6, 0xb9dcff, 0xf2fbff, 0xffffff);
        static readonly long[] Fluff = { 0x3a5cff, 0xfff8ea, 0x7f97ff, 0xfff8ea };
        static readonly string[] Tufts = { "road_tuft_1", "road_tuft_2", "road_tuft_3" };
        static readonly string[] LlamaArts = { RoadFoe.SmallHat, RoadFoe.BigHat, "road_ball", "road_spit", "road_scarf_end", "road_tuft_1", "road_tuft_2", "road_tuft_3" };

        /// <summary>Half as thick as the thread is, px of the road, and drawn tight; the scarf.</summary>
        const float YarnHalf = 5.4f, YarnTight = 4.4f, ScarfHalf = 10.5f;
        /// <summary>The ball runs so many px a second along them, but no shorter and no longer than so many seconds; drawn tight it stays so long, then it goes slack again; the colour runs along
        /// it so fast, px a second.</summary>
        const float RunFast = 4200, RunLeast = .10f, RunMost = .26f, TightFor = .13f, TightGoes = 10, WaveFast = 7500;

        /// <summary>He is among those who go.</summary>
        bool Woolly
        {
            get
            {
                foreach (var h in fight.Heroes) if (h.Kind == Llama) return true;
                return false;
            }
        }

        static void PaintLlama() { foreach (string key in LlamaArts) Drawn(key); }

        void FirstLlama(Vector2 at)
        {
            if (!Woolly) return;
            foreach (string key in LlamaArts)
            {
                if (!(Drawn(key) is Sprite art)) continue;
                var r = Put(art, Over);
                Set(r, at, 0, .03f, .03f);
                firstFaces.Add(r);
            }
            Spins();
            foreach (var y in new[] { yarn, rear, knit })
            {
                y.Begin();
                path.Clear();
                path.Add(at);
                path.Add(at + new Vector2(7, 0));
                y.Strip(path, null, 2, Color.white, y == knit);
                y.Show(Over);
            }
            firstYarn = true;
        }
        bool firstYarn;

        void AheadLlama()
        {
            if (!Woolly) return;
            while (snips.Count < 130) Stow(NewSnip());
            Spins();
            while (knotsReady.Count < 70) knotsReady.Push(new Knot());
            while (hatsReady.Count < MostHats) hatsReady.Push(new FlyingHat());
            while (tuftsReady.Count < 24) tuftsReady.Push(new Tuft());
        }

        void Spins()
        {
            yarn ??= new Yarn(world);
            rear ??= new Yarn(world);
            knit ??= new Yarn(world);
        }

        // --- What is spun ---

        /// <summary>Before everybody; on the round deck what is behind the three; the scarf.</summary>
        Yarn yarn, rear, knit;
        readonly List<Vector2> path = new List<Vector2>(24);
        readonly List<float> pull = new List<float>(24);

        /// <summary>Any number of threads in one mesh, laid anew in every picture (Resources/Fx/PaperYarn.shader).</summary>
        sealed class Yarn
        {
            static Material material;
            readonly Mesh mesh;
            readonly MeshRenderer view;
            readonly List<Vector3> verts = new List<Vector3>(2400);
            readonly List<Vector4> uvs = new List<Vector4>(2400);
            readonly List<Color32> inks = new List<Color32>(2400);
            readonly List<int> tris = new List<int>(7200);

            public Yarn(Transform world)
            {
                if (material == null && Resources.Load<Shader>("Fx/PaperYarn") is Shader shader) material = new Material(shader) { name = "llama's wool", hideFlags = HideFlags.DontSave };
                var go = new GameObject("llama's wool");
                go.transform.SetParent(world, false);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                mesh = new Mesh { name = "llama's wool", hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                view = go.AddComponent<MeshRenderer>();
                view.sharedMaterial = material;
                view.enabled = false;
            }

            public void Begin()
            {
                verts.Clear();
                uvs.Clear();
                inks.Clear();
                tris.Clear();
            }

            /// <summary>One strip along these places, stage px. `pulls`: how much of `ink` is in it at each (null: nothing). `scarf`: knitted, in bands.</summary>
            public void Strip(List<Vector2> at, List<float> pulls, float half, Color32 ink, bool scarf = false, float from = 0)
            {
                int n = at.Count;
                if (n < 2 || half <= .05f) return;
                // (Its shade is always below, whichever way it runs.)
                float s = from, flip = at[n - 1].x < at[0].x ? -1 : 1;
                for (int i = 0; i < n; i++)
                {
                    var way = i == 0 ? at[1] - at[0] : i == n - 1 ? at[n - 1] - at[n - 2] : at[i + 1] - at[i - 1];
                    float far = way.magnitude;
                    way = far > 1e-4f ? way / far : new Vector2(flip, 0);
                    var side = new Vector2(-way.y, way.x) * (half * flip);
                    if (i > 0) s += (at[i] - at[i - 1]).magnitude;
                    float much = (scarf ? 2 : 0) + (pulls != null ? Mathf.Clamp01(pulls[i]) : 0);
                    int k = verts.Count;
                    verts.Add(Design.World(at[i].x - side.x, at[i].y - side.y));
                    verts.Add(Design.World(at[i].x + side.x, at[i].y + side.y));
                    uvs.Add(new Vector4(s, -1, much, half));
                    uvs.Add(new Vector4(s, 1, much, half));
                    inks.Add(ink);
                    inks.Add(ink);
                    if (i == 0) continue;
                    tris.Add(k - 2); tris.Add(k - 1); tris.Add(k);
                    tris.Add(k - 1); tris.Add(k + 1); tris.Add(k);
                }
            }

            public void Show(int order)
            {
                bool any = verts.Count > 0 && material != null;
                if (view.enabled != any) view.enabled = any;
                if (!any) return;
                view.sortingOrder = order;
                mesh.Clear();
                mesh.SetVertices(verts);
                mesh.SetUVs(0, uvs);
                mesh.SetColors(inks);
                mesh.SetTriangles(tris, 0, false);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000);
            }

            public void Drop() { if (mesh != null) Object.Destroy(mesh); }
        }

        // --- The thread from hat to hat ---

        sealed class Knot
        {
            public RoadFoe Of;
            /// <summary>The middle of its bobble and the ground under it, stage px (whoever fell: where that was); half the bobble's width; how far along the thread it is.</summary>
            public Vector2 At, Foot;
            public float Half, Along;
            /// <summary>So many seconds until the ball is there, and so many it needs from the one before it.</summary>
            public float In, Takes;
            /// <summary>Whoever wore the hat is gone: it is kept only as long as the thread is tight.</summary>
            public bool Loose;
            /// <summary>One does not see its hat, somebody big stands right before it: the thread goes past it, or a piece of it would hang in the air on that one's belly.</summary>
            public bool Behind;
            /// <summary>1: one sees its bobble, and the thread ends at the edge of it; 0: somebody stands before a part of it, there the two pieces meet in its middle, or one would see where they are cut off.</summary>
            public float Clear;
            /// <summary>Attacked from all sides: where it stood round the three when it was tied (Polar).</summary>
            public Vector2 Round;
        }
        /// <summary>All on the thread in the order it runs; those who were tied in this very moment.</summary>
        readonly List<Knot> strand = new List<Knot>(), fresh = new List<Knot>();
        readonly Stack<Knot> knotsReady = new Stack<Knot>();
        /// <summary>Which thread of the fight it is; the llama has pressed in this very moment: it comes from his needle.</summary>
        int strandOf;
        bool thrown;
        // Seconds since somebody pulled at it, and since the first of these pulls; whom that struck, in whose colour it is, whose seat that was; the piece from his needle to the first of them:
        // how much of it is there, how much has gone again.
        float pulled = 9, waves = 9;
        Vector2 pulledAt;
        Color pulledInk = Color.white;
        int pulledBy = -1, marked;
        float leads = -1;
        Knot leadsTo;
        SpriteRenderer ball;

        /// <summary>Where a spot of the ground lies round the three: its angle and how far it is from the middle.</summary>
        static Vector2 Polar(Vector2 foot)
        {
            var v = new Vector2(foot.x - RoadStage.Heart.x, (foot.y - RoadStage.Heart.y) / RoadStage.Lean);
            return new Vector2(Mathf.Atan2(v.y, v.x), v.magnitude);
        }
        static float Between(float a, float b) => Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad;

        Knot KnotOf(RoadFoe f)
        {
            foreach (var k in strand) if (k.Of == f && !k.Loose) return k;
            foreach (var k in fresh) if (k.Of == f) return k;
            return null;
        }

        void Rest(Knot k)
        {
            k.Of = null;
            knotsReady.Push(k);
        }

        /// <summary>He is tied: a hat comes, and the thread to it.</summary>
        public void Tied(RoadFoe f)
        {
            if (f == null || KnotOf(f) != null) return;
            var k = knotsReady.Count > 0 ? knotsReady.Pop() : new Knot();
            k.Of = f;
            k.Loose = k.Behind = false;
            k.Clear = 1;
            k.At = f.Made ? f.Crest : f.Feet;
            k.Foot = f.Feet;
            k.Half = 8;
            k.In = k.Takes = .1f;
            fresh.Add(k);
        }

        /// <summary>His block goes off: the needle whips over, and the ball is on its way.</summary>
        void Knits(RoadHero h, int size)
        {
            int big = Mathf.Min(size, 3);
            bool scarf = h.Of.Arm == 1 && size < RoadFight.Round;
            Glow(new Vector2(h.At.x, h.Floor), Light(Llama), .5f + .15f * big, 220 + 70 * big, .4f, 90);
            if (scarf) return;
            thrown = true;
            Shed(h.Tip.x, h.Tip.y, 1 + big, 90, 320, Fluff, Form.Lump, .6f);
            Sfx.Play("knits", size == RoadFight.Round ? .8f : 1.12f - .08f * big);
        }

        /// <summary>Those who were tied in this moment get their places on the thread: the shortest way from one to the next, round the three always round them and never across.</summary>
        void Lays(RoadHero h)
        {
            if (fight.Thread != null) strandOf = fight.Thread.Id;
            foreach (var k in fresh) if (k.Of.Made) { k.At = k.Of.Crest; k.Foot = k.Of.Feet; }
            if (Around)
            {
                foreach (var k in fresh) k.Round = Polar(k.Foot);
                foreach (var k in strand) k.Round = Polar(k.Foot);
                fresh.Sort((a, b) => a.Round.x.CompareTo(b.Round.x));
                // It begins behind the widest gap.
                int first = 0;
                float widest = -1;
                for (int i = 0; i < fresh.Count; i++)
                {
                    float gap = Mathf.Repeat(fresh[i].Round.x - fresh[(i + fresh.Count - 1) % fresh.Count].Round.x, 2 * Mathf.PI);
                    if (gap > widest) (widest, first) = (gap, i);
                }
                for (; first > 0; first--) { fresh.Add(fresh[0]); fresh.RemoveAt(0); }
            }
            else fresh.Sort((a, b) => a.At.x.CompareTo(b.At.x));
            bool anew = strand.Count == 0;
            foreach (var k in fresh)
            {
                int best = strand.Count;
                float least = strand.Count > 0 ? Apart(strand[strand.Count - 1], k) : 0;
                if (strand.Count > 0 && Apart(k, strand[0]) < least) (best, least) = (0, Apart(k, strand[0]));
                for (int i = 1; i < strand.Count; i++)
                {
                    float more = Apart(strand[i - 1], k) + Apart(k, strand[i]) - Apart(strand[i - 1], strand[i]);
                    if (more < least) (best, least) = (i, more);
                }
                strand.Insert(best, k);
            }
            if (anew) Straightens();
            if (thrown && h != null)
            {
                // From his needle past all of them, one after the other.
                float all = 0;
                Knot last = null;
                foreach (var k in strand)
                {
                    if (!fresh.Contains(k)) { last = k; continue; }
                    if (all == 0) { all = (k.At - h.Tip).magnitude * .5f; leadsTo = k; }
                    else if (last != null) all += Apart(last, k);
                    k.Along = all;
                    last = k;
                }
                float takes = Mathf.Clamp(all / RunFast, RunLeast, RunMost), was = 0;
                foreach (var k in strand)
                {
                    if (!fresh.Contains(k)) continue;
                    k.In = takes * k.Along / Mathf.Max(1, all);
                    k.Takes = Mathf.Max(.01f, k.In - was);
                    was = k.In;
                }
                leads = 0;
                if (ball == null && Drawn("road_ball") is Sprite art) ball = Put(art, Over + 5);
            }
            fresh.Clear();
            thrown = false;
        }
        /// <summary>So much thread it takes from one to the other (Spans: round the three it runs in a bow).</summary>
        float Apart(Knot a, Knot b)
        {
            if (Around) return new Vector2(Between(a.Round.x, b.Round.x) * (a.Round.y + b.Round.y) * .5f, a.Round.y - b.Round.y).magnitude;
            var d = a.At - b.At;
            return new Vector2(d.x, d.y * .8f).magnitude;
        }

        /// <summary>Wherever it crosses itself the piece between is turned round, until it does so no more (a few times at most): a new thread runs to and fro as little as it can. One that hangs
        /// there already is left as it is, or it would leap.</summary>
        void Straightens()
        {
            for (int round = 0; round < 4; round++)
            {
                bool any = false;
                for (int i = 0; i < strand.Count - 1; i++)
                    for (int j = i + 1; j < strand.Count; j++)
                    {
                        float was = (i > 0 ? Apart(strand[i - 1], strand[i]) : 0) + (j + 1 < strand.Count ? Apart(strand[j], strand[j + 1]) : 0);
                        float now = (i > 0 ? Apart(strand[i - 1], strand[j]) : 0) + (j + 1 < strand.Count ? Apart(strand[i], strand[j + 1]) : 0);
                        if (now > was - 1) continue;
                        strand.Reverse(i, j - i + 1);
                        any = true;
                    }
                if (!any) return;
            }
        }

        void Hats(Knot k)
        {
            k.In = 0;
            k.Of.PutHat(strandOf);
            if (k.Of.Made) Raise(PaperShape.Puff, k.Of.Crest.x, k.Of.Crest.y + 6, 17, WoolInk, .2f, Level(k.Foot, Over, -3));
            Sfx.Once("pluck", .95f + .55f * strand.IndexOf(k) / Mathf.Max(6, strand.Count), .028f);
        }

        /// <summary>Another one's block pulls at it: straight at once, in his colour, and all of them jump. `by`: the mask's number.</summary>
        public void Tugged(RoadFoe f, int by, int size, int others, int seat)
        {
            if (fresh.Count > 0) Lays(null);
            foreach (var k in strand) if (k.In > 0 && !k.Loose) Hats(k);
            Lead(false);
            // (One blow of a block after the other: it is tight already, and only jerks once more.)
            bool more = pulled < TightFor + .1f && pulledBy == seat;
            pulled = 0;
            pulledBy = seat;
            float hard = Mathf.Clamp01(others / 14f);
            foreach (var k in strand) if (!k.Loose) k.Of.Jerked(more ? .35f : size == 0 ? .6f : 1);
            if (more) { Sfx.Once("twangs", 1.3f, .11f); GameRoot.I.Kick(0, -1); return; }
            waves = 0;
            marked = 0;
            var struck = f != null ? KnotOf(f) : null;
            pulledAt = struck != null ? struck.At : f != null ? f.Heart : strand.Count > 0 ? strand[0].At : Heart;
            pulledInk = Light(by);
            Glow(new Vector2(pulledAt.x, f != null ? f.Feet.y : RoadStage.Floor), Light(by), .9f + .6f * hard, 300 + 300 * hard, .35f, 110);
            Sfx.Once("twangs", 1.12f - .16f * hard, .045f);
            GameRoot.I.Kick(0, -(2 + 5 * hard));
        }

        /// <summary>This one feels a block in this very moment only because it hangs on the thread. (No star of the weapon on it: a small one in that hero's colour, and only on so many.)</summary>
        bool Along(RoadFoe f, RoadEvent e)
        {
            if (!Strung(f, e)) return false;
            if (marked++ < 9)
            {
                var at = f.Heart;
                Raise(PaperShape.Pow, at.x, at.y, 34, Ream(fight.Heroes[e.By].Kind), .17f, Level(f.Feet, Over, 1), 5, Random.Range(0, 70f), more: new Vector4(.2f, .6f), down: 0);
            }
            return true;
        }

        public bool Strung(RoadFoe f, RoadEvent e)
        {
            if (!e.Burst || pulled > 0 || e.By != pulledBy || e.Size <= 0) return false;
            foreach (var k in strand) if (k.Of == f) return true;
            return false;
        }

        /// <summary>It is torn: the hats fly, each with a bit of thread at its bobble. (Whoever has his over the eyes keeps it as long as that lasts.) `hard`: a block has done it.</summary>
        public void Torn(bool hard)
        {
            if (fresh.Count > 0) Lays(null);
            for (int i = 0; i < strand.Count; i++)
            {
                var k = strand[i];
                if (k.Loose) continue;
                if (k.Of.Of.Blind > .15)
                {
                    // (Torn before the ball has come to this one: it has its hat now.)
                    if (!k.Of.Hatted) k.Of.PutHat(0);
                    k.Of.Keeps();
                    if (k.Of.Hatted && !hooded.Contains(k.Of)) hooded.Add(k.Of);
                    continue;
                }
                if (k.In > 0 || !k.Of.Hatted) continue;
                k.Of.LosesHat(hard ? Random.Range(560f, 860f) : Random.Range(240f, 340f));
                if (last == null) continue;
                if (i > 0) { last.A = true; last.TailA = (strand[i - 1].At + k.At) * .5f; }
                if (i + 1 < strand.Count) { last.B = true; last.TailB = (strand[i + 1].At + k.At) * .5f; }
            }
            foreach (var k in strand) Rest(k);
            if (strand.Count > 0) Sfx.Once("tears", hard ? 1 : 1.2f, .05f);
            strand.Clear();
            Lead(false);
            strandOf = 0;
        }

        /// <summary>That one is off it.</summary>
        public void Untied(RoadFoe f)
        {
            var k = KnotOf(f);
            if (k != null) { fresh.Remove(k); if (strand.Contains(k)) k.Loose = true; else Rest(k); }
            f.LosesHat(300);
        }

        /// <summary>The piece from his needle to the first of them is there no longer.</summary>
        void Lead(bool on)
        {
            if (on) return;
            leads = -1;
            leadsTo = null;
            Stow(ball);
            ball = null;
        }

        void StepStrand(RoadHero h, float dt)
        {
            pulled += dt;
            waves += dt;
            if (fresh.Count > 0) Lays(h);
            thrown = false;
            bool runs = false;
            for (int i = strand.Count - 1; i >= 0; i--)
            {
                var k = strand[i];
                if (k.In > 0 && !k.Loose)
                {
                    k.In -= dt;
                    if (!k.Of.Made || k.Of.Of.Down) k.Loose = true;
                    else if (k.In <= 0) Hats(k);
                    else { k.At = k.Of.Crest - new Vector2(0, 14); k.Foot = k.Of.Feet; runs = true; continue; }
                }
                if (!k.Loose && k.Of.Hatted) { k.At = k.Of.Bobble; k.Foot = k.Of.Feet; k.Half = k.Of.BobbleHalf; }
                else k.Loose = true;
                if (!k.Loose || pulled < TightFor + .06f && k.In <= 0) continue;
                strand.RemoveAt(i);
                Rest(k);
            }
            if (leads >= 0)
            {
                leads += dt;
                // As soon as the ball is through, the piece to him is wound in.
                if (!runs) { float gone = leads - RunMost; if (h == null || strand.Count == 0 || gone > .12f || leadsTo == null) Lead(false); else if (gone < 0) leads = RunMost; }
                else leads = Mathf.Min(leads, RunMost);
            }
            if (strand.Count == 0) return;
            foreach (var k in strand) if (k.In <= 0 && !k.Loose) Looks(k); else k.Behind = false;
            float tight = Tight, along = 0;
            // How far along each of them is, and where the one is who was struck.
            float from = 0, near = float.MaxValue;
            for (int i = 0; i < strand.Count; i++)
            {
                if (i > 0) along += (strand[i].At - strand[i - 1].At).magnitude;
                strand[i].Along = along;
                float d = (strand[i].At - pulledAt).sqrMagnitude;
                if (d < near) (near, from) = (d, along);
            }
            Knot last = null;
            bool balled = false;
            for (int i = 0; i < strand.Count; i++)
            {
                var k = strand[i];
                if (k.In > 0)
                {
                    // The ball is on its way to this one.
                    if (k.In >= k.Takes || balled) continue;
                    balled = true;
                    float u = 1 - k.In / k.Takes;
                    var to = last != null ? Spans(last, k, 0, u, tight, from, i) : h != null && leads >= 0 ? Throw(h, k, 0, u) : k.At;
                    if (ball != null)
                    {
                        Fit(ball, to, -900 * time, 25);
                        ball.sortingOrder = Level(k.Foot, Over, 5);
                    }
                    continue;
                }
                if (k.Behind) continue;
                if (last != null) Spans(last, k, 0, 1, tight, from, i);
                last = k;
            }
            if (ball != null && ball.enabled != balled) ball.enabled = balled;
            if (h != null && leads >= 0 && leadsTo != null && leadsTo.In <= 0 && !leadsTo.Loose) Throw(h, leadsTo, runs ? 0 : Mathf.Clamp01((leads - RunMost) / .12f), 1);
        }

        /// <summary>What one sees of its bobble: who hangs on the thread too and stands before it (attacked from all sides one of the three as well)?</summary>
        void Looks(Knot k)
        {
            float big = 9, any = 9;
            foreach (var b in strand)
            {
                if (b == k || b.Loose || b.In > 0 || b.Foot.y <= k.Foot.y + 1) continue;
                float near = b.Of.Before(k.At);
                any = Mathf.Min(any, near);
                if (!b.Of.Of.Of.Small) big = Mathf.Min(big, near);
            }
            if (Around) foreach (var h in three) if (h.Floor > k.Foot.y + 1) big = Mathf.Min(big, RoadFoe.Oval(k.At, new Vector2(h.At.x, h.Floor - 70), 46, 80));
            // (Once it is behind somebody it takes a little more to come out again.)
            k.Behind = big < (k.Behind ? 1.02f : .92f);
            k.Clear = Mathf.InverseLerp(.9f, 1.3f, Mathf.Min(any, big));
        }
        /// <summary>The three as they stand in this picture (StepLlama).</summary>
        readonly List<RoadHero> three = new List<RoadHero>(3);

        /// <summary>1: drawn tight; 0: it hangs slack.</summary>
        float Tight => pulled < TightFor ? 1 : Mathf.Exp(-(pulled - TightFor) * TightGoes);

        /// <summary>From his needle over the heads of the others to the first of them.</summary>
        Vector2 Throw(RoadHero h, Knot to, float from, float till)
        {
            Vector2 a = h.Tip, b = to.At;
            float high = 34 + .16f * (b - a).magnitude;
            path.Clear();
            const int n = 14;
            for (int i = 0; i <= n; i++)
            {
                float u = Mathf.Lerp(from, till, i / (float)n);
                path.Add(Vector2.Lerp(a, b, u) - new Vector2(0, high * 4 * u * (1 - u)));
            }
            yarn.Strip(path, null, YarnHalf * .9f, Color.white);
            return path[n];
        }

        /// <summary>One bow, from hat to hat (`till` under 1: so far the ball has come). It hangs, the longer the lower; tight it is straight, and the colour of whoever pulls runs along it.</summary>
        Vector2 Spans(Knot a, Knot b, float begins, float till, float tight, float struck, int nth)
        {
            var d = b.At - a.At;
            float far = d.magnitude;
            // (Two hats that touch: nothing hangs between them.)
            if (far < 5) return b.At;
            Vector2 ra = default, rb = default;
            float turn = 0;
            if (Around)
            {
                (ra, rb) = (Polar(a.Foot), Polar(b.Foot));
                turn = Between(ra.x, rb.x);
                far = Mathf.Max(far, Mathf.Abs(turn) * (ra.y + rb.y) * .5f * .8f);
            }
            // The steeper it runs the less it can hang.
            float level = Mathf.Abs(d.x) / Mathf.Max(1, d.magnitude), slack = (1 - tight) * Mathf.Clamp(.17f * far + 6, 7, 40) * (.35f + .65f * level) * (1 + .13f * Mathf.Sin(time * 2.7f + nth * 1.9f));
            int n = Mathf.Clamp(Mathf.CeilToInt(far * till / 15), 3, 22);
            float u0 = Mathf.Clamp(.72f * a.Half * a.Clear / far, 0, .4f), u1 = till < 1 ? till : 1 - Mathf.Clamp(.72f * b.Half * b.Clear / far, 0, .4f);
            path.Clear();
            pull.Clear();
            float ground = 0;
            for (int i = 0; i <= n; i++)
            {
                float u = Mathf.Lerp(Mathf.Max(u0, begins), u1, i / (float)n);
                Vector2 p;
                if (Around)
                {
                    float angle = ra.x + turn * u, r = Mathf.Lerp(ra.y, rb.y, u);
                    var foot = RoadStage.Heart + new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r * RoadStage.Lean);
                    p = foot + Vector2.Lerp(a.At - a.Foot, b.At - b.Foot, u);
                    ground += foot.y / (n + 1);
                }
                else p = Vector2.Lerp(a.At, b.At, u);
                p.y += slack * 4 * u * (1 - u);
                path.Add(p);
                pull.Add(tight <= .02f ? 0 : tight * Mathf.Clamp01((waves * WaveFast + 40 - Mathf.Abs(Mathf.Lerp(a.Along, b.Along, u) - struck)) / 60));
            }
            (Around && ground < RoadStage.Heart.y - 12 ? rear : yarn).Strip(path, pull, Mathf.Lerp(YarnHalf, YarnTight, tight), pulledInk);
            return path[n];
        }

        // --- Hats in the air ---

        const int MostHats = 60;
        sealed class FlyingHat
        {
            public SpriteRenderer R;
            public Vector2 At, V, Art, TailA, TailB;
            public float Turn, Spin, Size, Floor, Age, Rest, Ends;
            public bool A, B;
        }
        readonly List<FlyingHat> hats = new List<FlyingHat>();
        readonly Stack<FlyingHat> hatsReady = new Stack<FlyingHat>();
        /// <summary>The one that has set out last.</summary>
        FlyingHat last;

        /// <summary>One of his hats for a head.</summary>
        public SpriteRenderer Hat(bool small) => Drawn(small ? RoadFoe.SmallHat : RoadFoe.BigHat) is Sprite art ? Put(art, Over) : null;

        /// <summary>A hat comes off: up it goes, over and over, and down on the road again.</summary>
        public void HatFlies(RoadFoe f, SpriteRenderer r, Vector2 at, float turn, float size, Vector2 art, float hard)
        {
            if (hats.Count >= MostHats) Goes(hats[0]);
            var l = last = hatsReady.Count > 0 ? hatsReady.Pop() : new FlyingHat();
            l.R = r;
            l.At = at;
            // (Away from the three.)
            float way = Around ? at.x < Heart.x ? -1 : 1 : 1;
            l.V = new Vector2(way * Random.Range(-40f, 210f), -hard);
            l.Art = art;
            l.Turn = turn;
            l.Spin = Random.Range(160f, 520f) * (Random.value < .5f ? -1 : 1);
            l.Size = size;
            l.Floor = f.Feet.y + Random.Range(-10f, 14f);
            l.Age = l.Rest = 0;
            l.Ends = 1;
            l.A = l.B = false;
            hats.Add(l);
        }

        void Goes(FlyingHat l)
        {
            hats.Remove(l);
            Stow(l.R);
            l.R = null;
            if (last == l) last = null;
            hatsReady.Push(l);
        }

        void StepHats(float dt)
        {
            for (int i = hats.Count - 1; i >= 0; i--)
            {
                var l = hats[i];
                l.Age += dt;
                float size = l.Size, low = l.Floor - .42f * l.Art.y * l.Size;
                if (l.Rest <= 0)
                {
                    l.V.y += 2000 * dt;
                    l.At += l.V * dt;
                    l.Turn += l.Spin * dt;
                    if (l.At.y >= low && l.V.y > 0)
                    {
                        l.At.y = low;
                        if (l.V.y > 420) { l.V = new Vector2(l.V.x * .45f, -.30f * l.V.y); l.Spin *= .35f; }
                        else { l.Rest = .0001f; l.Turn = Mathf.DeltaAngle(0, l.Turn); }
                    }
                }
                else
                {
                    // It lies there, and goes smaller, not paler.
                    l.Rest += dt;
                    l.Turn = Mathf.Lerp(Mathf.Clamp(l.Turn, -14, 14), l.Turn, Mathf.Exp(-dt * 16));
                    float gone = Mathf.Clamp01((l.Rest - .34f) / .2f);
                    if (gone >= 1) { Goes(l); continue; }
                    size *= 1 - gone;
                    l.At.y = l.Floor - .42f * l.Art.y * size;
                }
                Fit(l.R, l.At, l.Turn, l.Art.x * size, l.Art.y * size);
                bool high = l.Age < .3f || l.At.y < low - 60;
                l.R.sortingOrder = high ? Level(new Vector2(l.At.x, l.Floor), Over, 4) : Design.Depth(l.Floor) + 3;
                // The bits of thread that are left at its bobble trail behind it, as long as it is up there: down among them again the thread would lie over those who stand before it.
                if (!high) l.Ends = Mathf.Max(0, l.Ends - dt * 12);
                if (!l.A && !l.B || l.Ends <= .05f) continue;
                float rad = l.Turn * Mathf.Deg2Rad, k = Mathf.Exp(-dt * 13);
                var bob = l.At + new Vector2(-Mathf.Sin(rad), -Mathf.Cos(rad)) * (.27f * l.Art.y * size);
                if (l.A) l.TailA = Trails(bob, l.TailA, new Vector2(-15, 26), k, l.Ends);
                if (l.B) l.TailB = Trails(bob, l.TailB, new Vector2(15, 26), k, l.Ends);
            }
        }

        /// <summary>`long_`: how much of it is still there.</summary>
        Vector2 Trails(Vector2 bob, Vector2 end, Vector2 hangs, float k, float long_)
        {
            end = Vector2.Lerp(bob + hangs, end, k);
            path.Clear();
            var mid = (bob + end) * .5f + new Vector2(0, .12f * (end - bob).magnitude);
            for (int i = 0; i <= 5; i++) { float u = i / 5f * long_; path.Add((1 - u) * (1 - u) * bob + 2 * u * (1 - u) * mid + u * u * end); }
            yarn.Strip(path, null, YarnHalf * .8f, Color.white);
            return end;
        }

        // --- Over the eyes, and round the hands ---

        /// <summary>Whoever has a hat over his eyes that hangs on no thread.</summary>
        readonly List<RoadFoe> hooded = new List<RoadFoe>();

        public void Blinded(RoadFoe f)
        {
            // (Whoever is on the thread has a hat, or the ball is on its way to him with it.)
            if (f.Hatted || KnotOf(f) != null) return;
            f.PutHat(0);
            if (f.Hatted) hooded.Add(f);
        }

        void StepHoods()
        {
            for (int i = hooded.Count - 1; i >= 0; i--)
            {
                var f = hooded[i];
                bool worn = f.Made && !f.Of.Down && f.Hatted && f.HatOf == 0;
                if (worn && f.Of.Blind > 0) continue;
                hooded.RemoveAt(i);
                if (worn) f.LosesHat(320);
            }
        }

        // Whose hands are tied, and since when.
        readonly Dictionary<RoadFoe, float> bound = new Dictionary<RoadFoe, float>();
        readonly List<RoadFoe> unbound = new List<RoadFoe>();

        /// <summary>His wool goes round its body, arms and all.</summary>
        public void Bound(RoadFoe f)
        {
            bound[f] = 0;
            Shed(f.Heart.x, f.Heart.y, 3, 140, 300, Fluff, Form.Lump, .8f);
            Sfx.Play("twangs", .8f);
        }

        void StepBound(float dt)
        {
            if (bound.Count == 0) return;
            unbound.Clear();
            unbound.AddRange(bound.Keys);
            foreach (var f in unbound)
            {
                float t = bound[f] += dt;
                if (!f.Made || f.Of.Down || f.Of.Bound <= 0 || !fight.Foes.Contains(f.Of)) { bound.Remove(f); continue; }
                // Four times round, one after the other; at its end they slip down off it.
                float goes = 1 - Mathf.Clamp01((float)f.Of.Bound / .16f), wide = Mathf.Clamp(.98f * (float)f.Of.Wide, 30, 88), tall = f.Tall;
                var mid = new Vector2(f.Heart.x, f.Feet.y - f.Lift);
                for (int i = 0; i < 4; i++)
                {
                    float on = Mathf.Clamp01((t - .045f * i) / .06f);
                    if (on <= 0) continue;
                    float high = (.33f + .085f * i) * tall * (1 - goes), lean = i % 2 == 0 ? 7 : -7, half = wide * (1 + .5f * goes) * (1 - .05f * Mathf.Abs(i - 1.5f));
                    path.Clear();
                    for (int j = 0; j <= 10; j++)
                    {
                        float u = j / 10f * on, a = Mathf.PI * u;
                        path.Add(mid + new Vector2((i % 2 == 0 ? -1 : 1) * Mathf.Cos(a) * half, -high + Mathf.Sin(a) * .17f * half + lean * (u - .5f)));
                    }
                    yarn.Strip(path, null, YarnHalf * 1.15f, Color.white);
                }
            }
        }

        /// <summary>It has come down on its nose.</summary>
        public void Nosed(RoadFoe f)
        {
            Dust(f.Heart.x, f.Feet.y, f.Of.Of.Small ? 2 : 5);
            Sfx.Once("trips", f.Of.Of.Small ? Random.Range(1.1f, 1.3f) : .8f, .05f);
        }

        // --- Without his wool ---

        sealed class Tuft { public SpriteRenderer R; public Vector2 At, V; public float Turn, Spin, Wide, Age, Sway, Floor; }
        readonly List<Tuft> tufts = new List<Tuft>();
        readonly Stack<Tuft> tuftsReady = new Stack<Tuft>();

        /// <summary>His wool is off, all of it at once, or it is there again with a pop.</summary>
        public void Shorn(RoadHero h, bool off)
        {
            if (h == null || h.Of.Down) return;
            int many = off ? 15 : 6;
            for (int i = 0; i < many; i++)
            {
                if (!(Drawn(Tufts[i % Tufts.Length]) is Sprite art)) return;
                var t = tuftsReady.Count > 0 ? tuftsReady.Pop() : new Tuft();
                float a = Mathf.PI * 2 * (i + Random.value * .6f) / many;
                t.R = Put(art, Before + 6);
                t.At = h.At + new Vector2(-6 + 34 * Mathf.Cos(a), 26 + 18 * Mathf.Sin(a));
                t.V = new Vector2(Mathf.Cos(a) * Random.Range(130f, 330f), Mathf.Sin(a) * 160 - Random.Range(150f, 420f)) * (off ? 1 : .6f);
                t.Turn = Random.Range(-30f, 30f);
                t.Spin = Random.Range(-160f, 160f);
                t.Wide = (off ? 34 : 24) * Random.Range(.75f, 1.2f);
                t.Sway = Random.Range(0, 6.28f);
                t.Floor = h.Floor + Random.Range(-16f, 20f);
                t.Age = 0;
                tufts.Add(t);
            }
            Raise(PaperShape.Puff, h.At.x, h.At.y + 24, off ? 74 : 56, WoolInk, .3f, Before + 5);
            Sfx.Play(off ? "whoosh" : "wool", off ? 1.3f : 1);
            if (off) Sfx.Play("wool", .72f); else h.Wink();
        }

        void StepTufts(float dt)
        {
            for (int i = tufts.Count - 1; i >= 0; i--)
            {
                var t = tufts[i];
                t.Age += dt;
                // Light as it is it soon stops, and sinks to and fro.
                float air = Mathf.Exp(-dt * 4.2f);
                t.V = new Vector2(t.V.x * air, Mathf.Lerp(125, t.V.y, air));
                t.At += (t.V + new Vector2(46 * Mathf.Sin(t.Age * 5 + t.Sway), 0)) * dt;
                t.At.y = Mathf.Min(t.At.y, t.Floor);
                t.Turn += t.Spin * dt * air;
                t.Spin *= air;
                float gone = Mathf.Clamp01((t.Age - 1.1f) / .3f);
                if (gone >= 1) { tufts.RemoveAt(i); Stow(t.R); t.R = null; tuftsReady.Push(t); continue; }
                Fit(t.R, t.At, t.Turn, t.Wide * (1 - gone));
            }
        }

        // --- The scarf round the other two ---

        // Seconds since he threw it, since it was drawn tight, how much of it is there; in whose colour.
        float scarfT = 9, dragged = 9, scarfed;
        Color scarfInk = Color.white;
        SpriteRenderer fringe;
        readonly List<RoadHero> pair = new List<RoadHero>(2);
        readonly Dictionary<RoadHero, Round> tiedFeet = new Dictionary<RoadHero, Round>();

        /// <summary>The scarf goes round this one: he stands there, and he is not the llama himself.</summary>
        public static bool Wears(RoadHero o) => o.Of.Kind != Llama && o.Bodied && !o.Of.Down && !o.Dark;

        public void Scarfed()
        {
            scarfT = 0;
            Sfx.Play("whips", 1);
        }

        /// <summary>One of the two has gone off, and the other one is pulled along: in the colour of the first.</summary>
        public void Dragged(int by)
        {
            dragged = 0;
            scarfInk = Light(by);
            Sfx.Play("whips", 1.35f);
            Sfx.Once("twangs", 1.3f, .05f);
        }

        void StepScarf(RoadHero h, float dt, IEnumerable<RoadHero> heroes)
        {
            scarfT += dt;
            dragged += dt;
            bool on = fight.Scarf != null || dragged < .26f;
            scarfed = Mathf.MoveTowards(scarfed, on ? 1 : 0, dt * (on ? 7 : 5));
            // As long as it holds, a ring in his colour lies at their feet.
            Feet(tiedFeet, Llama, fight.Scarf != null ? 9 : 0, heroes, dt);
            pair.Clear();
            if (scarfed > 0) foreach (var o in heroes) if (Wears(o)) pair.Add(o);
            if (pair.Count == 0) { scarfed = Mathf.Min(scarfed, on ? 1 : 0); Stow(fringe); fringe = null; return; }
            // The one in front first.
            if (pair.Count > 1 && pair[1].At.x > pair[0].At.x) (pair[0], pair[1]) = (pair[1], pair[0]);
            float tight = dragged < .16f ? 1 : Mathf.Exp(-(dragged - .16f) * 12), half = ScarfHalf * Mathf.Clamp01(scarfed * 1.4f), more = tight * Mathf.Clamp01(1.4f - dragged * 3);
            var ink = scarfInk;
            int order = 0;
            foreach (var o in pair) order = Mathf.Max(order, o.Order);
            Vector2 end = default;
            for (int i = 0; i < pair.Count; i++)
            {
                var o = pair[i];
                var neck = o.Neck;
                float wide = o.Collar;
                path.Clear();
                pull.Clear();
                for (int j = 0; j <= 10; j++)
                {
                    float a = Mathf.PI * j / 10f;
                    path.Add(neck + new Vector2(-Mathf.Cos(a) * wide, -3 + Mathf.Sin(a) * 9));
                    pull.Add(more);
                }
                knit.Strip(path, pull, half, ink, true);
                end = neck + new Vector2(-.55f * wide * o.Way, 5);
            }
            if (pair.Count > 1)
            {
                Vector2 a = pair[1].Neck + new Vector2(.7f * pair[1].Collar, 4), b = pair[0].Neck + new Vector2(-.7f * pair[0].Collar, 4);
                if (a.x > b.x) { a.x -= 1.4f * pair[1].Collar; b.x += 1.4f * pair[0].Collar; }
                float far = (b - a).magnitude, hangs = (1 - tight) * Mathf.Clamp(20 + .22f * far, 18, 46) * (1 + .08f * Mathf.Sin(time * 2.4f));
                path.Clear();
                pull.Clear();
                for (int j = 0; j <= 14; j++)
                {
                    float u = j / 14f;
                    path.Add(Vector2.Lerp(a, b, u) + new Vector2(0, hangs * 4 * u * (1 - u)));
                    pull.Add(more);
                }
                knit.Strip(path, pull, half * .94f, ink, true);
            }
            // Its end hangs down from the one behind, and swings.
            float swing = 7 * Mathf.Sin(time * 2.9f) + 30 * tight, down = 34;
            var tip = end + new Vector2(Mathf.Sin(swing * Mathf.Deg2Rad), Mathf.Cos(swing * Mathf.Deg2Rad)) * down;
            path.Clear();
            pull.Clear();
            for (int j = 0; j <= 4; j++) { path.Add(Vector2.Lerp(end, tip, j / 4f)); pull.Add(more); }
            knit.Strip(path, pull, half * .9f, ink, true);
            if (fringe == null && Drawn("road_scarf_end") is Sprite art) fringe = Put(art, order + 2);
            if (fringe == null) return;
            fringe.sortingOrder = order + 2;
            Fit(fringe, tip + (tip - end).normalized * 13, Points(tip - end), 38 * half / ScarfHalf);
        }

        // --- He spits ---

        void Spits(Flying v, RoadShot s, IEnumerable<RoadHero> heroes)
        {
            if (Whose(heroes, s.By) is RoadHero h && h.Bodied) { v.Off = h.Head(SpitsFrom) - Place(s); v.Last = Place(s) + v.Off * Leaving(s); }
            if (Drawn("road_spit") is Sprite art) v.Sheet = Put(art, Over - 4);
            Sfx.Once("spits", Random.Range(.94f, 1.1f), .1f);
        }
        /// <summary>His mouth, px of his sheet (heroes.json).</summary>
        static readonly Vector2 SpitsFrom = new Vector2(628, 452);

        void StepSpit(Flying v, RoadShot s, Vector2 at, float turn) => Fit(v.Sheet, at, turn, 29 * Mathf.Lerp(.5f, 1, Mathf.Clamp01((float)(s.T / .07))));

        /// <summary>It has him in the face: a small splash. (What the thread costs them as he draws it tight is seen by the hats.)</summary>
        void Spat(RoadFoe f, RoadEvent e)
        {
            if (e.Size > 0) return;
            var at = f.Heart;
            Raise(PaperShape.Pow, at.x, at.y, 32, SpitInk, .2f, Level(f.Feet, Over, 1), 7, Random.Range(0, 60f), more: new Vector4(.35f, .5f), down: 0);
            Shed(at.x, at.y, 1, 80, 220, SpitBits, Form.Lump, .45f);
            Sfx.Once("splat", Random.Range(1.6f, 1.85f), .1f);
        }
        static readonly long[] SpitBits = { 0xb9dcff, 0xf2fbff };

        // --- Everything of his, once a picture ---

        void StepLlama(float dt, IEnumerable<RoadHero> heroes)
        {
            if (yarn == null || firstYarn) return;
            RoadHero h = null;
            three.Clear();
            foreach (var o in heroes)
            {
                if (o.Of.Kind == Llama) h = o;
                if (!o.Of.Down) three.Add(o);
            }
            yarn.Begin();
            rear.Begin();
            knit.Begin();
            StepStrand(h, dt);
            StepHats(dt);
            StepHoods();
            StepBound(dt);
            StepTufts(dt);
            StepScarf(h, dt, heroes);
            yarn.Show(Over + 2);
            if (Around)
            {
                float back = float.MaxValue;
                foreach (var o in fight.Heroes) back = Mathf.Min(back, RoadStage.At(o.Gx, o.Gz).y);
                rear.Show(Design.Depth(back) - 7);
            }
            else rear.Show(Over + 2);
            int top = 0;
            foreach (var o in heroes) top = Mathf.Max(top, o.Order);
            knit.Show(top + 1);
        }
    }
}
