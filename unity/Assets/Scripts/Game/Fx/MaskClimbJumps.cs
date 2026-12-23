using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // The leaping shots on the stage (2026-12-23, his "I still am missing that umpf that's in ball x pit like gameplay";
    // rules MaskClimb.Jumps.cs). One click, and its shot runs through the crowd:
    //  - from body to body in small hops, a ribbon of its mask's colour behind it, so the way stays in sight for a moment;
    //  - the first hit lands as heavy as it always did (React); every one after it is light: a flinch, a small cut star and a
    //    pluck one step up the scale, so forty of them are a run of notes and not forty bangs. No number over each;
    //  - one count climbs while hits keep coming (MaskClimb.Rush) and goes when they stop.
    // Drawing only. Nothing here holds the fight.
    public sealed partial class MaskClimbScreen
    {
        // --- The way ---
        const float StripLife = .26f;
        struct Leg { public Vector2 From, To; public float High, T0, T1; }

        /// <summary>One leaping shot: the legs of its way still in sight, and the strip drawn along them.</summary>
        sealed class Hop
        {
            public readonly List<Leg> Legs = new List<Leg>();
            public int Landed = -1;
            public Foe To;
            public Vector2 At;
            public float Floor, FloorFrom, FloorTo, Wide;
            public int Kind;
            public JumpStrip Strip;
        }

        readonly Dictionary<Shot, Hop> hops = new Dictionary<Shot, Hop>();
        readonly List<Hop> loose = new List<Hop>();
        readonly Stack<JumpStrip> freeStrips = new Stack<JumpStrip>();
        float hopClock;

        /// <summary>A flat strip of card along points on the stage, as wide at each as it is young.</summary>
        sealed class JumpStrip
        {
            static Material material;
            static readonly int ColorA = Shader.PropertyToID("_ColorA"), ColorB = Shader.PropertyToID("_ColorB"), ColorC = Shader.PropertyToID("_ColorC"),
                CoreLo = Shader.PropertyToID("_CoreLo"), CoreHi = Shader.PropertyToID("_CoreHi"), Rim = Shader.PropertyToID("_Rim"),
                Sym = Shader.PropertyToID("_Sym"), AlphaId = Shader.PropertyToID("_Alpha");
            readonly GameObject go;
            readonly Mesh mesh;
            readonly MeshRenderer view;
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            readonly List<Vector3> verts = new List<Vector3>();
            readonly List<Vector2> uvs = new List<Vector2>();
            readonly List<int> tris = new List<int>();
            public readonly List<Vector2> Points = new List<Vector2>();
            public readonly List<float> Half = new List<float>();

            public JumpStrip(Transform world)
            {
                if (material == null)
                {
                    var shader = Resources.Load<Shader>("Fx/BlockRibbon");
                    if (shader != null) material = new Material(shader) { name = "Jump strip", hideFlags = HideFlags.DontSave };
                }
                go = new GameObject("jump strip");
                go.transform.SetParent(world, false);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                mesh = new Mesh { name = "jump strip", hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                view = go.AddComponent<MeshRenderer>();
                view.sharedMaterial = material;
            }

            public bool Gone => go == null;
            public void Show(bool on) { if (go != null) go.SetActive(on); }

            public void Look(Color fill, Color band, Color rim, int order)
            {
                view.sortingOrder = order;
                block.SetColor(ColorA, fill);
                block.SetColor(ColorB, band);
                block.SetColor(ColorC, rim);
                block.SetFloat(CoreLo, -.34f);
                block.SetFloat(CoreHi, .34f);
                block.SetFloat(Rim, .2f);
                block.SetFloat(Sym, 1);
                block.SetFloat(AlphaId, 1);
                view.SetPropertyBlock(block);
            }

            public void Draw()
            {
                verts.Clear();
                uvs.Clear();
                tris.Clear();
                int n = Points.Count;
                for (int i = 0; i < n && n > 1; i++)
                {
                    var along = Points[Mathf.Min(n - 1, i + 1)] - Points[Mathf.Max(0, i - 1)];
                    // At a sharp turn the way there and back cancel out: keep to the way it came.
                    if (along.sqrMagnitude < 4) along = Points[i] - Points[Mathf.Max(0, i - 1)];
                    along.Normalize();
                    var side = new Vector2(along.y, -along.x) * Half[i];
                    verts.Add(Design.World(Points[i].x + side.x, Points[i].y + side.y));
                    verts.Add(Design.World(Points[i].x - side.x, Points[i].y - side.y));
                    float u = i / (float)(n - 1);
                    uvs.Add(new Vector2(u, 1));
                    uvs.Add(new Vector2(u, -1));
                    if (i == 0) continue;
                    int k = i * 2;
                    tris.Add(k - 2); tris.Add(k - 1); tris.Add(k);
                    tris.Add(k - 1); tris.Add(k + 1); tris.Add(k);
                }
                mesh.Clear();
                mesh.SetVertices(verts);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
            }
        }

        /// <summary>The middle of a monster's body on the stage, where a leaping shot meets it.</summary>
        Vector2 BodyOf(Foe e, out float floor)
        {
            var feet = FeetOf(e);
            floor = feet.y;
            float body = LiftOf(e) + (actors.TryGetValue(e, out var a) && a.Fig != null ? a.Fig.TopY * .5f : e.Small ? 34 : 90);
            return feet - new Vector2(0, body);
        }

        static Vector2 OnLeg(in Leg leg, float u) => Vector2.Lerp(leg.From, leg.To, u) - new Vector2(0, 4 * u * (1 - u) * leg.High);

        /// <summary>A shot on its way from one it struck to the next. Returns the floor under it.</summary>
        float FlyJump(Shot s, Bolt bolt)
        {
            var t = bolt.Art;
            if (!hops.TryGetValue(s, out var h))
            {
                h = new Hop { Kind = s.Caster != null ? Dead : s.Kind, Wide = 6.5f + 2.2f * Mathf.Min(3, s.Size) };
                // A half that split off begins on the body where they parted, any other where its flight brought it.
                var body = s.At != null ? BodyOf(s.At, out h.Floor) : default;
                // One that hung at the light's end sets off from there.
                if (s.At == null) h.Floor = OnThingRoad(s.Road, Mathf.Max(Front, s.X), 0).y;
                h.At = s.Part || t.position.sqrMagnitude < 1e-6f ? body : Design.FromWorld(t.position);
                hops[s] = h;
                // The cut it left in the floor on its way there shuts; from here on it is in the air.
                if (bolt.Look != null && bolt.Look.Paper) { EndTrack(bolt.Look); bolt.Look.TrackKind = -1; bolt.Look.ShedEvery = 0; }
            }
            if (h.Landed != s.Landed || h.To != s.To)
            {
                // Where it was heading is where it is now.
                if (h.Legs.Count > 0)
                {
                    var was = h.Legs[h.Legs.Count - 1];
                    if (was.T1 > hopClock) { if (h.Landed == s.Landed) was.To = h.At; was.T1 = hopClock; h.Legs[h.Legs.Count - 1] = was; }
                    h.At = was.To;
                }
                h.FloorFrom = h.Floor;
                h.Landed = s.Landed;
                h.To = s.To;
                if (s.To != null)
                {
                    var to = BodyOf(s.To, out h.FloorTo);
                    float far = Vector2.Distance(h.At, to);
                    // Struck again: it hops up and comes down on the same one.
                    h.Legs.Add(new Leg { From = h.At, To = to, High = s.To == s.At ? 46 + 8 * (s.Landed % 3) : Mathf.Clamp(far * .24f, 14, 90), T0 = hopClock, T1 = hopClock + s.Took });
                }
            }
            if (s.To != null && h.Legs.Count > 0)
            {
                var leg = h.Legs[h.Legs.Count - 1];
                leg.To = BodyOf(s.To, out h.FloorTo);
                leg.T1 = Mathf.Max(hopClock + 1e-3f, leg.T0 + s.Took);
                h.Legs[h.Legs.Count - 1] = leg;
                float u = Mathf.Clamp01(s.U);
                var p = OnLeg(leg, u);
                var way = p - h.At;
                h.At = p;
                h.Floor = Mathf.Lerp(h.FloorFrom, h.FloorTo, u);
                t.position = Design.World(p.x, p.y);
                if (way.sqrMagnitude > .5f) t.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-way.y, way.x) * Mathf.Rad2Deg);
                // Smaller than on its way there: it darts between bodies now.
                t.localScale = Vector3.one * Mathf.Lerp(.86f, .6f, Mathf.Clamp01(s.Landed / 4f));
            }
            return h.Floor;
        }

        // Every strip for this frame: its legs' points, the oldest gone, thinner the older they are.
        void StepHops(float dt)
        {
            hopClock += dt;
            StepHomes();
            foreach (var p in hops) DrawHop(p.Value, true);
            for (int i = loose.Count - 1; i >= 0; i--)
            {
                if (DrawHop(loose[i], false)) continue;
                if (loose[i].Strip != null) { loose[i].Strip.Show(false); freeStrips.Push(loose[i].Strip); }
                loose.RemoveAt(i);
            }
        }

        bool DrawHop(Hop h, bool flies)
        {
            float gone = hopClock - StripLife;
            while (h.Legs.Count > 0 && h.Legs[0].T1 <= gone) h.Legs.RemoveAt(0);
            if (h.Legs.Count == 0) { if (h.Strip != null) { h.Strip.Points.Clear(); h.Strip.Half.Clear(); h.Strip.Draw(); } return false; }
            if (h.Strip == null)
            {
                while (freeStrips.Count > 0 && (h.Strip == null || h.Strip.Gone)) h.Strip = freeStrips.Pop();
                if (h.Strip == null || h.Strip.Gone) h.Strip = new JumpStrip(World);
                h.Strip.Show(true);
                var ream = Ream(h.Kind);
                h.Strip.Look(ream[Mathf.Min(1, ream.Length - 1)], ream[ream.Length - 1], ream[0], Fx.OrderFx + 1);
            }
            var points = h.Strip.Points;
            var half = h.Strip.Half;
            points.Clear();
            half.Clear();
            for (int i = 0; i < h.Legs.Count; i++)
            {
                var leg = h.Legs[i];
                bool now = flies && i == h.Legs.Count - 1;
                float took = Mathf.Max(1e-3f, leg.T1 - leg.T0), end = Mathf.Min(1, (hopClock - leg.T0) / took);
                const int Steps = 6;
                for (int k = i == 0 ? 0 : 1; k <= Steps; k++)
                {
                    float u = end * k / Steps, age = hopClock - (leg.T0 + took * u);
                    if (age > StripLife) continue;
                    points.Add(OnLeg(leg, u));
                    half.Add(h.Wide * Mathf.Pow(Mathf.Clamp01(1 - age / StripLife), .75f));
                }
                if (now) break;
            }
            h.Strip.Draw();
            return true;
        }

        void RetireHop(Shot s)
        {
            if (!hops.TryGetValue(s, out var h)) return;
            hops.Remove(s);
            if (h.Legs.Count > 0)
            {
                var last = h.Legs[h.Legs.Count - 1];
                last.T1 = Mathf.Min(last.T1, hopClock);
                h.Legs[h.Legs.Count - 1] = last;
            }
            for (int i = 0; i < Run.Back.Count; i++)
            {
                if (Run.Back[i].Shot != s) continue;
                h.Legs.Add(new Leg { From = h.At, To = view.FromHud(GaugeX, 566), High = 130, T0 = hopClock, T1 = hopClock + HomeTime });
                homes.Add((hopClock + HomeTime, Run.Back[i].Hits));
                Run.Back.RemoveAt(i);
                break;
            }
            loose.Add(h);
        }

        // --- Hits that found nobody (MaskClimb.ComeBack) ---
        // The shot turns round and flies home, down to the gauge under NEXT, which fills when it gets there.
        const float HomeTime = .45f, GaugeX = 74;
        readonly List<(float At, int Hits)> homes = new List<(float, int)>();
        /// <summary>Hits on their way home: the gauge does not show them yet.</summary>
        int HitsComing { get { int n = 0; foreach (var h in homes) n += h.Hits; return n; } }
        float gotAge = 9;
        int got;
        void StepHomes()
        {
            // One that never landed has no way to draw: its hits are simply there.
            foreach (var b in Run.Back) homes.Add((hopClock + .1f, b.Hits));
            Run.Back.Clear();
            for (int i = homes.Count - 1; i >= 0; i--)
            {
                if (homes[i].At > hopClock) continue;
                got = gotAge < .5f ? got + homes[i].Hits : homes[i].Hits;
                homes.RemoveAt(i);
                gotAge = 0;
                gaugePop = 1;
                for (int k = 0; k < 7; k++)
                {
                    float a = k / 7f * Mathf.PI * 2;
                    Star(GaugeX, 148, Mathf.Cos(a) * 120, Mathf.Sin(a) * 90, 16, .34f);
                }
                Sfx.Play("glint", 1.1f);
            }
        }

        // --- The hits after the first ---
        int popsNow;
        float popClock = -1;
        int hopTurn = 1;
        readonly float[] roomFrom = new float[Kinds];
        readonly int[] roomUsed = new int[Kinds];

        /// <summary>Whether one more of this mask's big shows fits, where shots leap. A whole crowd can burst, explode or shatter at
        /// once, and a few say it: with one for each, Thorn's bursts stood like a green wall before the monsters (2026-12-23).</summary>
        bool RoomFor(int kind, int most)
        {
            if (!Run.Leaps) return true;
            if (hopClock < roomFrom[kind] || hopClock - roomFrom[kind] > .16f) { roomFrom[kind] = hopClock; roomUsed[kind] = 0; }
            return roomUsed[kind]++ < most;
        }

        // A small star where something struck: a few a frame, whatever else goes on.
        void Pop(float x, float y, int kind, int size)
        {
            if (popClock != hopClock) { popClock = hopClock; popsNow = 0; }
            if (popsNow++ < 3 && place != null && cuts != null)
                Raise(PaperShape.Star, x, y, 40 + 7 * size, Ream(kind), .2f, Fx.OrderFx + 2, turn: Random.Range(0, 45f), thick: 2.2f);
        }

        /// <summary>A leaping shot's own moments: every hit after its first, a split in two, the last hit that bursts.</summary>
        void ReactJump(Effect effect, Foe e, int amount)
        {
            if (e == null) return;
            actors.TryGetValue(e, out var a);
            var under = FloorOf(e);
            hitFloor = under.y;
            hitOut = view.Out(e.X, SpotOf(e));
            hitFoe = e;
            float x = under.x, y = hitFloor - (a?.Fig.TopY ?? 80) * .52f - LiftOf(e);
            if (effect == Effect.Jump) { JumpHit(e, a, x, y); return; }
            if (effect == Effect.Split)
            {
                Raise(PaperShape.Star, x, y, 84, Ream(amount), .26f, Fx.OrderFx + 2, turn: 20, thick: 2.4f);
                Sfx.Once("swish", 1.35f);
                return;
            }
            if (effect == Effect.Shut)
            {
                // A third of its bar is gone: the plates slam shut, and everybody sees it.
                RingAt(x, y, 0x8fe3c8, 2.6f, .55f);
                Shed(x, y, 14, 520, 620, ShellBits);
                PaperLight.Flash(under, Design.Hex(0x8fe3c8), 1, 420, .5f, 90);
                PaperLight.Ripple(under, .6f, 260, 46, .5f);
                KickAlong(7, -4);
                Sfx.Once("block", .72f, .1f);
                Sfx.Once("crit", .8f, .1f);
                return;
            }
            // The last word.
            PaperBlow(amount, x, y, 2);
            RingAt(x, y, 0xffe08a, 2.2f, .5f);
            KickAlong(6, -2);
            Sfx.Once("explode", 1.25f, .1f);
        }

        void JumpHit(Foe e, Actor a, float x, float y)
        {
            var s = e.By;
            bool ally = s?.Caster != null;
            int kind = ally ? Dead : s?.Kind ?? Fire, size = Mathf.Clamp(s?.Size ?? 1, 1, 3);
            hopTurn = -hopTurn;
            if (a != null)
            {
                a.Burned = false;
                a.Struck = kind;
                a.Hurt = 1;
                if (s != null && hops.TryGetValue(s, out var hop) && hop.Legs.Count > 0)
                {
                    var leg = hop.Legs[hop.Legs.Count - 1];
                    a.Blow = (leg.To - leg.From).normalized;
                }
                a.Weight.Speed += 150 / e.Mass;
                a.Turn.Speed += hopTurn * 150 / e.Mass;
                // One struck over and over blinks, it does not stay white.
                if (e.Hp > 0 && hopClock - a.HopFlash > .11f) { a.HopFlash = hopClock; FlashWhite(a, .034f); }
            }
            // At most a few stars a frame: the ribbon says the rest.
            Pop(x, y, kind, size);
            Pluck();
            // Its last hit of many lands with a nudge.
            if (s != null && s.Left <= 0 && s.Landed >= 6) KickAlong(2.5f + size, -1);
        }

        // One pluck a hit, a step up a five-note scale with every second one, so a run of hits climbs like a tune and holds at
        // the top while they keep coming.
        static readonly int[] Scale = { 0, 2, 4, 7, 9 };
        void Pluck()
        {
            int step = Mathf.Min(14, Run.Rush / 2);
            float up = Scale[step % 5] + 12 * (step / 5);
            Sfx.Once("pluck", Mathf.Pow(2, up / 12f), .038f);
        }

        // --- The number on a piece ---
        readonly int[] hitsShown = new int[Slots], hitsFirst = new int[Slots];

        /// <summary>The number of the piece that ends on tile `i`, over its middle.</summary>
        string HitsLabel(int i, int first, int n)
        {
            hitsFirst[i] = first;
            hitsShown[i] = Run.HitsAt(first);
            var l = lengths[i];
            l.style.left = 43.5f - (n - 1) * Pitch * .5f;
            l.style.fontSize = 21;
            bool gold = Golden(first, n);
            l.style.backgroundColor = gold ? Design.Hex(0xffd257) : new Color(PaperCream.r, PaperCream.g, PaperCream.b, .97f);
            // Pink: this click keeps the chain, and the chain's share is in its number (a single between two of a kind said 15
            // beside its like at 6, and nothing said why).
            l.style.color = gold ? Design.Hex(0x2a1506) : Run.LinksOf(first, n) > 0 ? RowCardArt.ChainInk : ClimbSkin.Words;
            return hitsShown[i] > 0 ? hitsShown[i].ToString() : "";
        }

        // The one gold piece: the click that makes the most hits now. (Without leaping hits: a piece at its mask's best size.)
        // It rests while a charge runs in (2026-12-23: gold lay on the very piece to keep for it), and while a hint's arrow stands
        // on another piece (the first second of all said "Click" over one block and lit the one beside it).
        // Off since 2026-12-23, his "I just mash any highlighted combos and it works out": the number on a piece is the question's
        // help, a mark on the best one was its answer.
        internal static bool GoldMark = false;
        // The other marks that named the piece to click went the same day: the pink frame round the chain's piece (half of his own
        // clicks were on it; a hand that clicks only that wins climb 2 5 times of 15, one that clicks anything 12 of 16), the orange
        // edge of the pieces that stop a charge and the green one of those that break a shield. Each shows until it has been done
        // once; after that the sign over the monster asks for so many joined, and his eyes find them in the row.
        internal static bool RowMarks = false;
        static bool Unmarked(ClimbLesson l) => !RowMarks && Knows(l);
        int goldAt = -1;
        int GoldNow()
        {
            if (!GoldMark || !Run.Leaps || ChargeShown(Run.Charger) > 0 || FirstClimbCues && !Knows(ClimbLesson.Click)) return -1;
            int best = Run.BestPiece;
            bool elsewhere = cueOn is ClimbLesson cue && cue != ClimbLesson.Slow && cue != ClimbLesson.BestSize &&
                CuePiece >= 0 && CuePiece < Run.Row.Count && Run.StartOf(CuePiece) != best;
            return elsewhere ? -1 : best;
        }
        bool Golden(int first, int n) => Run.Leaps ? first == goldAt : GoldPiece(Run.Row[first].Kind, n);

        // A chain, a card or a level changes what a piece makes without the row changing.
        void StepHits()
        {
            if (!Run.Leaps) return;
            for (int i = 0; i < Run.Row.Count && i < Slots; i += Run.Span(i))
            {
                int last = Mathf.Min(Slots, i + Run.Span(i)) - 1;
                if (hitsFirst[last] != i) continue;
                int n = Run.HitsAt(i);
                if (n == hitsShown[last]) continue;
                hitsShown[last] = n;
                lengths[last].text = n > 0 ? n.ToString() : "";
                Show(lengths[last], n > 0);
            }
            // Another piece makes the most by now (a chain ran out): the row is painted again and the gold goes over.
            if (GoldNow() != goldAt) shownCount = -1;
        }

        // --- A floor that runs straight on from the one before (MaskClimb.Growth.cs, StopsAfter) ---
        int floorNow;
        void RanOn()
        {
            if (Run.Floor == floorNow) return;
            bool ran = floorNow > 0 && Run.Floor == floorNow + 1 && overlay == null && Run.State == Phase.Fighting;
            floorNow = Run.Floor;
            if (!ran) return;
            PlayLog.ClimbFloor(Run);
            shownWave = shownKills = -1;
        }

        // --- The count ---
        const int CountFrom = 8;
        VisualElement rushBox;
        Label rushNumber, rushWord;
        int rushShown;
        float rushPop, rushAlpha;

        void MakeRush()
        {
            rushBox = Ui.Rect(Root, 0, 0, 480, 120, Color.clear);
            rushBox.pickingMode = PickingMode.Ignore;
            rushNumber = Ui.Text(rushBox, 0, 0, "", 78, Design.Hex(0xfff6e6), true, align: TextAnchor.MiddleRight);
            rushWord = Ui.Text(rushBox, 0, 0, "HITS", 24, Design.Hex(0xfff6e6), true, align: TextAnchor.MiddleLeft);
            foreach (var t in new[] { rushNumber, rushWord })
            {
                t.pickingMode = PickingMode.Ignore;
                t.usageHints = UsageHints.DynamicTransform;
                Fonts.Heavy(t);
                t.style.unityTextOutlineWidth = .9f;
                t.style.unityTextOutlineColor = Design.Hex(0x1c1016);
            }
            Ui.Size(rushNumber, 236, 104);
            Ui.Size(rushWord, 200, 40);
            rushWord.style.left = 246;
            rushWord.style.top = 46;
            // Over the wood behind the road; with more roads the crowd comes out of the middle, so it stands left of that.
            rushBox.style.left = Run.Roads > 1 ? 130 : 400;
            rushBox.style.top = 70;
            rushBox.style.opacity = 0;
        }

        void StepRushCount(float dt)
        {
            if (rushBox == null) MakeRush();
            int n = Run.State == Phase.Fighting ? Run.Rush : 0;
            if (n >= CountFrom && n != rushShown)
            {
                if (n > rushShown) rushPop = 1;
                rushShown = n;
                rushNumber.text = n.ToString();
            }
            if (n == 0) rushShown = 0;
            rushAlpha = Mathf.MoveTowards(rushAlpha, n >= CountFrom ? 1 : 0, dt * (n >= CountFrom ? 12 : 3));
            rushPop = Mathf.MoveTowards(rushPop, 0, dt * 9);
            rushBox.style.opacity = rushAlpha;
            // The longer the run, the bigger it stands.
            float big = Mathf.Lerp(.62f, 1.25f, Mathf.Clamp01(Mathf.Log(Mathf.Max(1, rushShown / 8f), 2) / 6));
            rushBox.style.scale = new Scale(Vector3.one * big * (1 + .1f * rushPop));
        }
    }
}
