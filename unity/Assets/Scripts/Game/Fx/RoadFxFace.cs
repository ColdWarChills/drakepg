using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // What the hyena throws and what comes of it (2026-12-26; the rules: Rules/RoadFace.cs, whoever wears the face and the heap round him: RoadFoeFace.cs). His poster
    // flies like a thrown sheet and slaps on; low round the heap there is a little dust and a few stars, and never over the poster. His box lands with a hop, the
    // lid flies up and his head sways on its spring under the blows; at the end it ducks flat and shoots up long. Pictures: road_face, road_box, road_box_open,
    // road_box_spring, road_box_head. Where one is missing nothing is drawn for it.
    internal sealed partial class RoadFx
    {
        const int Hyena = RoadFight.Hyena;

        // --- Sizes, times and places ---

        /// <summary>How wide the poster is, px: of one, two, three joined and of his round block (on a giant half as much again: RoadFoe.FaceAt).</summary>
        public static readonly float[] PosterWide = { 64, 84, 120, 120 };
        /// <summary>In flight: how big it is when it leaves his hand and when it arrives, of that; how often it turns over on the way; how fast it flutters and how narrow
        /// that makes it.</summary>
        /// (What is thrown from lower than this, px, is not out of his hand: it goes on from one of them to the next.)
        const float HandHigh = 90;
        const float SheetFrom = .5f, SheetTo = 1.12f, SheetTurns = 1.25f, SheetFlutter = 46, SheetNarrow = .5f;
        /// <summary>Off its wearer it flutters down: px a second at most, px to each side, degrees, sways a second; it lies so many seconds and is gone in so many.</summary>
        const float LooseFalls = 330, LooseSide = 30, LooseTurn = 26, LooseSways = 1.7f, LooseLies = .45f, LooseGoes = .16f;
        const int MostLoose = 8;

        /// <summary>The sign of one that has seen the face: px high on the screen's own measure, seconds, px over its head; how far it hops up.</summary>
        const float HeyHigh = 46, HeyLasts = .42f, HeyOver = 32, HeyHop = 13;

        /// <summary>Round a heap: seconds from one puff to the next and from one star to the next (many in it: faster), how big they are, px; two thumps are at least so
        /// many seconds apart.</summary>
        const float PuffEvery = .13f, StarEvery = .085f, ThumpGap = .085f;
        static readonly Vector2 PuffBig = new Vector2(24, 36), StarBig = new Vector2(17, 27);

        /// <summary>The box, in px of its own picture (from the middle of the box's foot, up is less): how big it is thrown by one, two, three joined; half its front, how high
        /// its opening is and how far to the right, how high its head is above that at rest.</summary>
        static readonly float[] BoxBig = { .34f, .42f, .52f, .52f }, BoxLow = { .30f, .34f, .38f, .38f };
        // (On the heroes' page the view is so near that the big one would laugh behind the cards up there.)
        float BoxSize(int size) => (fight.Yard ? BoxLow : BoxBig)[Mathf.Clamp(size, 1, 4) - 1];
        const float BoxPicture = 364, BoxFootX = 23, BoxFootY = 180, BoxHalf = 112, BoxOpenY = 196, BoxOpenX = 25, BoxTall = 350;
        /// <summary>Its spring (as drawn, px of that same measure) and his head on it: how wide the pictures are, how long the spring is drawn, how far the head's middle is over
        /// its neck.</summary>
        const float CoilPicture = 92, CoilLong = 206, HeadPicture = 344, HeadNeck = 158;
        /// <summary>In flight it turns over once and grows from so much of its size. Landed: it hops so high for so long, then the lid flies up. The spring stands at 1, ducks to
        /// `Low` in the last so many seconds, shoots up to `Long`, and after so many seconds it is all gone, within so many.</summary>
        const float BoxFrom = .6f, BoxHop = 24, BoxHopTime = .15f, LidAt = .10f, CoilLow = .10f, CoilDucks = .17f, CoilShoots = 2.35f, CoilStays = .30f, BoxGoes = .15f;
        /// <summary>His head sways on it: degrees, times a second; one blow: degrees a second.</summary>
        const float HeadSways = 9, HeadBeat = 1.3f, HeadKnock = 190;

        static readonly Color[] PinkInk = Inks(0xa81c63, 0xef3d8f, 0xff86b8, 0xffe3ef), PasteInk = Inks(0x8db0ab, 0xc3dad5, 0xe6f0ec, 0xffffff);
        static readonly long[] PasteBits = { 0xe6f0ec, 0xc3dad5 }, Confetti = { 0xef3d8f, 0xff86b8, 0xf6e6c4, 0x6f4884 };

        // --- Its pictures ---

        static Sprite Drawn(string key) => Art.Has(key) ? Art.Get(key) : null;
        static Sprite FaceArt => Drawn("road_face");
        static readonly string[] FaceArts = { "road_face", "road_box", "road_box_open", "road_box_spring", "road_box_head", BoardKey };

        // "!" as one cut it out of paper: a wedge and a dot, 28 px wide.
        static readonly Sides HeySides = new Sides(-15, 47, 15, 47, 7, -9, -7, -9);
        static Sprite heyArt;
        static Sprite HeyArt => heyArt ??= Snip(64, 128, 32, new Vector2(.5f, .5f), p =>
        {
            var c = Color.clear;
            float d = Mathf.Min(HeySides.Outside(p), (p - new Vector2(0, -31)).magnitude - 11);
            Lay(ref c, Rim, d - 7);
            Lay(ref c, 0xe8c48a, d);
            Lay(ref c, 0xfff4dc, Mathf.Max(d, -7 - p.x));
            return c;
        });

        /// <summary>Once, behind the black: what is cut out in code for him, and his files.</summary>
        static void PaintFace()
        {
            _ = HeyArt;
            foreach (string key in FaceArts) Drawn(key);
        }

        /// <summary>He is among those who go.</summary>
        bool Pasting
        {
            get
            {
                foreach (var h in fight.Heroes) if (h.Kind == Hyena) return true;
                return false;
            }
        }

        // His pictures behind the black, a few px small, so that the graphics card has them before the first one flies.
        readonly List<SpriteRenderer> firstFaces = new List<SpriteRenderer>();
        void FirstFaces(Vector2 at)
        {
            if (!Pasting) return;
            foreach (string key in FaceArts)
            {
                if (!(Drawn(key) is Sprite art)) continue;
                var r = Put(art, Over);
                Set(r, at, 0, .03f, .03f);
                firstFaces.Add(r);
            }
            var hey = Put(HeyArt, Over);
            Set(hey, at, 0, .05f, .05f);
            firstFaces.Add(hey);
        }

        /// <summary>Five heaps: posters on them, in the air and on the way down, the signs, five boxes of three pieces.</summary>
        void AheadFaces()
        {
            if (!Pasting) return;
            while (snips.Count < 64) Stow(NewSnip());
            while (boxesReady.Count < 6) boxesReady.Push(NewBox());
        }

        // A picture so wide and so high, px, about its own middle, whatever size the file has.
        static void Fit(SpriteRenderer r, Vector2 at, float turn, float wide, float tall)
        {
            var size = Art.Size(r.sprite);
            Set(r, at, turn, wide / Mathf.Max(1, size.x), tall / Mathf.Max(1, size.y));
        }
        // The same, only the width told: as high as it is painted.
        static void Fit(SpriteRenderer r, Vector2 at, float turn, float wide)
        {
            float k = wide / Mathf.Max(1, Art.Size(r.sprite).x);
            Set(r, at, turn, k, k);
        }

        // --- He throws ---

        /// <summary>His skill: paste flies off the brush, and he cannot help it.</summary>
        void Pastes(RoadHero h, int size)
        {
            int big = Mathf.Min(size, 3);
            var p = h.Lands(big);
            bool box = h.Of.Arm == 1 && size < RoadFight.Round;
            Shed(p.x, p.y, 1 + big, 120, 260 + 40 * big, box ? Confetti : PasteBits, box ? Form.Chip : Form.Lump, .7f);
            Glow(new Vector2(h.At.x, h.Floor), Light(Hyena), .5f + .15f * big, 200 + 70 * big, .35f, 90);
            Sfx.Play("whoosh", 1.35f - .1f * big);
            Sfx.Once("cackle", (size >= RoadFight.Round ? .92f : 1.10f - .04f * big) * Random.Range(.97f, 1.03f), 2);
        }

        /// <summary>His poster on its way, his box, or the blob of paste he strikes with.</summary>
        void LaunchFace(Flying v, RoadShot s, Vector2 at, IEnumerable<RoadHero> heroes)
        {
            // One that goes on from monster to monster (or a box that hops on) starts there, not in his hand.
            var by = Whose(heroes, s.By);
            if (s.Look != RoadLook.Paste && (by == null || s.Y0 < HandHigh || Mathf.Abs((float)(s.X0 - by.Of.Gx)) > 150 || Mathf.Abs((float)(s.Z0 - by.Of.Gz)) > 150))
            {
                v.Grown = 1;
                v.Last = at -= v.Off * Leaving(s);
                v.Off = Vector2.zero;
            }
            if (s.Look == RoadLook.Paste)
            {
                v.Body = Hold(Raise(PaperShape.Ball, at.x, at.y, 11, PasteInk, 1, Over - 6));
                return;
            }
            bool face = s.Look == RoadLook.Face;
            if (!face && by != null) { boxer = by; by.Thrown = true; }
            // (With his dartboard it is that, but for his round block: RoadFxBoard.cs.)
            bool board = face && s.Size < RoadFight.Round && fight.Heroes[s.By].Arm == 2;
            if (Drawn(board ? BoardKey : face ? "road_face" : "road_box") is Sprite art) v.Sheet = Put(art, Before);
            else v.Body = Hold(Raise(PaperShape.Ball, at.x, at.y, face ? 20 : 30, PinkInk, 1, Over - 6));
            if (v.Sheet != null) StepSheet(v, s, at);
        }

        void StepSheet(Flying v, RoadShot s, Vector2 at)
        {
            float u = Mathf.Clamp01((float)(s.T / System.Math.Max(.001, s.Time)));
            int n = Mathf.Clamp(s.Size, 1, 4) - 1;
            // (It never gets smaller again, also when it goes on to somebody else on its way.)
            float grown = v.Grown = Mathf.Max(v.Grown, u);
            v.Sheet.sortingOrder = s.X1 < s.X0 || Around ? Over - 2 : Before;
            if (s.Look == RoadLook.Face)
            {
                // Over and over, and it flutters; as it comes it stands upright.
                float wide = PosterWide[n] * Mathf.Lerp(SheetFrom, SheetTo, grown), flat = Mathf.Lerp(SheetNarrow + (1 - SheetNarrow) * Mathf.Abs(Mathf.Cos((float)s.T * SheetFlutter)), 1, u * u * u);
                Fit(v.Sheet, at, -360 * SheetTurns * (1 - u), wide, wide * flat);
                return;
            }
            // (The rules say where its foot comes down; in his hand its middle is meant.)
            float big = BoxSize(n + 1) * Mathf.Lerp(BoxFrom, 1, grown);
            Fit(v.Sheet, at + new Vector2(BoxFootX, -BoxFootY) * (u * big), -360 * (1 - u), BoxPicture * big);
        }

        /// <summary>His paste lands: a small splash.</summary>
        void PasteLands(Vector2 at)
        {
            Raise(PaperShape.Pow, at.x, at.y - 46, 34, PasteInk, .18f, Over, 7, Random.Range(0, 60f), more: new Vector4(.35f, .5f), down: 0);
            Sfx.Once("splat", Random.Range(1.5f, 1.7f), .1f);
        }

        /// <summary>One is struck by him, by hand, by the face, or by the heap it was in.</summary>
        void Teased(RoadFoe f, RoadEvent e)
        {
            var at = f.Heart;
            if (e.Size == 0)
            {
                Raise(PaperShape.Pow, at.x, at.y, 36, PasteInk, .2f, Over + 1, 7, Random.Range(0, 60f), more: new Vector4(.35f, .5f), down: 0);
                Shed(at.x, at.y, 1, 90, 260, PasteBits, Form.Lump, .6f);
                Sfx.Once("paper_light", Random.Range(.95f, 1.15f), .07f);
            }
            // Whoever flies out of the heap leaves a star there, in the colour of whose joke that was; what the poster does to its wearer is seen on him.
            else if (f.Thrown) Star(at, Over - 30, 34, PinkInk);
        }

        // --- The poster ---

        /// <summary>One for a monster's face; null: there is no such picture.</summary>
        public SpriteRenderer Poster(bool board = false) => (board ? BoardArt : FaceArt) is Sprite art ? Put(art, Over) : null;
        /// <summary>There it hangs now.</summary>
        public void Hangs(SpriteRenderer r, Vector2 at, float turn, float wide, float tall, int order)
        {
            Fit(r, at, turn, wide, tall);
            r.sortingOrder = order;
        }
        public void PutAway(SpriteRenderer r) => Stow(r);

        /// <summary>It has slapped on: paste flies to all sides.</summary>
        public void Pasted(RoadFoe f, int size)
        {
            f.Pasted();
            var at = f.FacePlace;
            float wide = f.FaceWide(size);
            int big = Mathf.Min(size, 3);
            Raise(PaperShape.Pow, at.x, at.y, wide * .95f, PasteInk, .17f, Over - 12, 9, Random.Range(0, 40f), more: new Vector4(.45f, .42f), up: .03f, down: 0);
            Shed(at.x, at.y, 1 + big, 200, 380, PasteBits, Form.Lump, .8f, Mathf.Max(0, f.Feet.y - at.y - 50));
            Sfx.Once("slap", (f.Of.Of.Boss ? .8f : 1.18f - .1f * big) * Random.Range(.97f, 1.03f), .03f);
            GameRoot.I.Kick(1 + .7f * big, big);
        }

        sealed class Loose { public SpriteRenderer R; public Vector2 At; public float Turn, Wide, Floor, Age, Lies, Way; }
        readonly List<Loose> loose = new List<Loose>();
        readonly Stack<Loose> looseReady = new Stack<Loose>();

        /// <summary>Off the one who wore it: it flutters down to the road. Is it the very one that flies on to somebody else, it is on its way already.</summary>
        public void Flutters(SpriteRenderer r, Vector2 at, float turn, float wide, float floor)
        {
            foreach (var s in fight.Shots)
            {
                if (s.Look != RoadLook.Face || s.T > .06) continue;
                if ((Place(s) - at).magnitude < 60 + wide * 1.6f) { Stow(r); return; }
            }
            if (loose.Count >= MostLoose) Goes(0);
            var l = looseReady.Count > 0 ? looseReady.Pop() : new Loose();
            l.R = r;
            l.At = at;
            l.Turn = Mathf.DeltaAngle(0, turn);
            l.Wide = wide;
            l.Floor = floor;
            l.Age = l.Lies = 0;
            l.Way = Random.value < .5f ? -1 : 1;
            loose.Add(l);
        }

        void Goes(int i)
        {
            var l = loose[i];
            loose.RemoveAt(i);
            Stow(l.R);
            l.R = null;
            looseReady.Push(l);
        }

        void StepFallen(float dt)
        {
            for (int i = loose.Count - 1; i >= 0; i--)
            {
                var l = loose[i];
                l.Age += dt;
                float a = l.Age * LooseSways * Mathf.PI * 2, wide = l.Wide, tall = l.Wide;
                if (l.Lies <= 0)
                {
                    // To and fro like a leaf, slowest where it turns.
                    l.At.y += LooseFalls * dt * Mathf.Min(1, l.Age * 4) * (.55f + .45f * Mathf.Abs(Mathf.Cos(a)));
                    l.At.x += l.Way * LooseSide * LooseSways * Mathf.PI * 2 * Mathf.Cos(a) * dt * .5f;
                    l.Turn = Mathf.Lerp(l.Way * LooseTurn * Mathf.Sin(a), l.Turn, Mathf.Exp(-dt * 7));
                    tall *= .72f + .28f * Mathf.Abs(Mathf.Cos(a * .5f));
                    if (l.At.y >= l.Floor - 6) { l.At.y = l.Floor - 6; l.Lies = .0001f; }
                }
                else
                {
                    // Flat on the road, and gone.
                    l.Lies += dt;
                    float gone = Mathf.Clamp01((l.Lies - LooseLies) / LooseGoes);
                    if (gone >= 1) { Goes(i); continue; }
                    wide *= 1 - gone;
                    tall *= Mathf.Lerp(.72f, .30f, Mathf.Clamp01(l.Lies * 16)) * (1 - gone);
                }
                Fit(l.R, l.At, l.Turn, wide, tall);
                l.R.sortingOrder = l.Lies > 0 ? Design.Depth(l.Floor) + 1 : Design.Depth(l.Floor + 90) + 30;
            }
        }

        // --- The sign over one that has seen it ---

        sealed class Hey { public SpriteRenderer R; public RoadFoe Of; public float Age, Big, Turn; public Vector2 At; }
        readonly List<Hey> heys = new List<Hey>();
        readonly Stack<Hey> heysReady = new Stack<Hey>();

        /// <summary>"!" over it. `big`: 1 for a small one that runs up, more for a big one that is fooled.</summary>
        public void Sees(RoadFoe f, float big)
        {
            if (!f.Made || heys.Count > 14) return;
            var y = heysReady.Count > 0 ? heysReady.Pop() : new Hey();
            y.R = Put(HeyArt, Over + 6);
            y.Of = f;
            y.Age = 0;
            y.Big = big;
            y.Turn = Random.Range(-12f, 12f);
            y.At = f.Crown;
            Shows(y);
            heys.Add(y);
        }

        void Shows(Hey y)
        {
            // Up with a jerk, and small again.
            float u = y.Age / HeyLasts, size = y.Big * (u < .22f ? 1.25f * MaskClimbScreen.Smooth(-.10f, .16f, u) : Mathf.Lerp(1.25f, 1, Mathf.Clamp01((u - .22f) * 6))) * (1 - MaskClimbScreen.Smooth(.80f, 1, u));
            if (y.Of.Made && !y.Of.Of.Down) y.At = y.Of.Crown;
            float hop = HeyHop * Mathf.Sin(Mathf.Clamp01(u * 2.4f) * Mathf.PI);
            Fit(y.R, y.At - new Vector2(0, (HeyOver + hop) * y.Big), y.Turn, HeyHigh * .5f * size, HeyHigh * size);
        }

        void StepHeys(float dt)
        {
            for (int i = heys.Count - 1; i >= 0; i--)
            {
                var y = heys[i];
                y.Age += dt;
                if (y.Age < HeyLasts) { Shows(y); continue; }
                heys.RemoveAt(i);
                Stow(y.R);
                y.R = null;
                y.Of = null;
                heysReady.Push(y);
            }
        }

        // --- The heap ---

        /// <summary>What they beat: where it stands, half its width, its height, px, how deep it is in the picture.</summary>
        public struct Spot
        {
            public Vector2 Foot;
            public float Half, Tall;
            public int Order;
            internal RoadFoe On;
            internal Box Box;
            /// <summary>Where it is on the ground, by the rules.</summary>
            public double Gx, Gz;
            /// <summary>One of them has hopped at it, from this side (-1: from the left).</summary>
            public void Hit(float from)
            {
                if (On != null) { if (On.Made && !On.Of.Down) On.Knocked(from); }
                else Box?.Knock(from);
            }
        }

        /// <summary>The heap with this number. False: it is over.</summary>
        public bool HeapAt(int id, out Spot spot)
        {
            spot = default;
            foreach (var b in fight.Brawls)
            {
                if (b.Id != id) continue;
                bool there = HeapAt(b, out spot);
                (spot.Gx, spot.Gz) = (b.X, b.Z);
                return there;
            }
            return false;
        }

        /// <summary>Whoever had the face is gone from there, but they beat on: so wide, so high is what they beat, px.</summary>
        static readonly Vector2 Nobody = new Vector2(44, 70);

        bool HeapAt(RoadBrawl b, out Spot spot)
        {
            var ground = Lies(b.X, b.Z);
            spot = new Spot { Foot = ground, Half = Nobody.x, Tall = Nobody.y, Order = Design.Depth(ground.y + (Around ? 0 : 60)) };
            if (b.Box || b.On == 0)
            {
                if (!boxes.TryGetValue(b.Id, out var x)) return true;
                spot = new Spot { Foot = x.Foot, Half = BoxHalf * x.Big, Tall = BoxTall * x.Big, Order = x.Order, Box = x };
                return true;
            }
            var f = Find(b.On);
            // (Tossed or rolling off it does not take the heap along; thrown up it is still over the spot they stand on.)
            if (f == null || !f.Made || f.Of.Down || f.Of.Faced <= 0 || Mathf.Abs((float)(f.Of.Gx - b.X)) > 40 || Mathf.Abs((float)(f.Of.Gz - b.Z)) > 40) return true;
            spot = new Spot { Foot = f.Feet, Half = (float)f.Of.Of.Wide, Tall = f.Tall, Order = f.Fig.Order, On = f };
            return true;
        }

        float thumped, starred;

        /// <summary>A hop has landed: a small star where it hit, a dull thump now and then.</summary>
        public void Bonk(Vector2 at, int order)
        {
            if (time - starred > StarEvery)
            {
                starred = time;
                Star(at + Random.insideUnitCircle * 7, order, Random.Range(StarBig.x, StarBig.y));
            }
            if (time - thumped < ThumpGap) return;
            thumped = time;
            Sfx.Play("bonk", Random.Range(.88f, 1.2f));
        }

        void Star(Vector2 at, int order, float size, Color[] inks = null) => Raise(PaperShape.Pow, at.x, at.y, size, inks ?? Gleam, .19f, order, 5, Random.Range(0, 72f), more: new Vector4(0, .5f), up: .03f, down: .07f, line: 3);

        readonly Dictionary<int, float> dusted = new Dictionary<int, float>();

        // Low at its foot, at both sides: a little dust while they are at it.
        void StepHeaps()
        {
            foreach (var b in fight.Brawls)
            {
                int left = b.Many - b.Out;
                if (left <= 0 || b.T < .10) continue;
                if (dusted.TryGetValue(b.Id, out float at) && time < at) continue;
                HeapAt(b, out var s);
                dusted[b.Id] = time + PuffEvery / (1 + .09f * Mathf.Min(12, left)) * Random.Range(.7f, 1.3f);
                float side = Random.value < .5f ? -1 : 1;
                Raise(PaperShape.Puff, s.Foot.x + side * s.Half * Random.Range(.55f, 1.35f), s.Foot.y + Random.Range(-10f, 6f), Random.Range(PuffBig.x, PuffBig.y), dustInk, .30f, s.Order + 10);
            }
            if (fight.Brawls.Count == 0 && dusted.Count > 0) dusted.Clear();
        }

        // --- Fooled ---

        /// <summary>Its heavy blow comes down on its own, so far round this place; 0: on itself.</summary>
        public void Slaps(RoadFoe f, double x, double z, float far, int many)
        {
            if (far <= 0)
            {
                var face = f.FacePlace;
                Raise(PaperShape.Pow, face.x, face.y, 120, HurtInk, .24f, Over - 12, 9, Random.Range(0, 40f), more: new Vector4(.35f, .5f), up: .03f, down: 0);
                Shed(face.x, face.y, 4, 260, 420, PasteBits, Form.Lump, .9f, Mathf.Max(0, f.Feet.y - face.y - 50));
                f.Slapped();
                Sfx.Play("slap", .72f);
                Sfx.Play("thud", .85f);
                GameRoot.I.Kick(-6 * Away(f), 5);
                return;
            }
            var at = Lies(x, z);
            if (f.Of.Of.Sneezes)
            {
                // Away from the three it goes, also when the one who wears the face stands at its feet; their way only if he stands well before it, and never as far as to them.
                float side = at.x < f.Feet.x - (float)f.Of.Of.Wide ? -1 : 1, end = side > 0 ? Mathf.Max(at.x + far, f.Feet.x + 560) : Mathf.Max(wallAt + 70, Mathf.Min(at.x - far, f.Feet.x - 460));
                f.Faces(side);
                SneezesOnIts(f, new Vector2(end, at.y - 70), 110);
                return;
            }
            // As heavy as it would have been on the three (Smash).
            Shock(at, Fire, 1);
            Dust(at.x + 40, at.y, 7);
            Dust(at.x - 46, at.y + 4, 5);
            Shed(at.x, at.y - 10, 7, 60, 520, clods, Form.Chip);
            Lay(PaperShape.Torn, at + new Vector2(0, 4), far * 2.1f, Riven, .7f, 13, up: .06f, down: .4f);
            Sfx.Play("quake", 1.1f);
            GameRoot.I.Kick(7 * Away(f), 7 + Mathf.Min(3, .4f * many));
        }

        // --- The box ---

        internal sealed class Box
        {
            public int Id;
            public RoadBrawl Of;
            public Vector2 Foot;
            public int Order;
            public float Big, T, Lasts, Missed;
            /// <summary>Seconds since it sprang up, since it began to go (-1: not yet).</summary>
            public float Up, Gone;
            public bool Open;
            public MaskClimbScreen.Spring Coil, Sway, Squash;
            public SpriteRenderer Case, Wire, Head, Shade;
            public float LastKnock;
            public void Knock(float from)
            {
                if (T - LastKnock < .04f) return;
                LastKnock = T;
                Sway.Speed += from * HeadKnock;
                Coil.Speed -= 1.6f;
                Squash.Speed += .5f;
            }
        }
        readonly Dictionary<int, Box> boxes = new Dictionary<int, Box>();
        /// <summary>Those whose time is over: they only spring and go.</summary>
        readonly List<Box> boxesGone = new List<Box>();
        readonly Stack<Box> boxesReady = new Stack<Box>();
        Box NewBox()
        {
            var b = new Box { Shade = MaskClimbScreen.MakeShade(world, "box") };
            if (b.Shade != null) b.Shade.enabled = false;
            return b;
        }

        /// <summary>It has landed and stands so many seconds.</summary>
        public void Boxed(int id, double x, double z, float lasts, int size)
        {
            if (boxes.TryGetValue(id, out var had)) { boxes.Remove(id); PutAway(had); }
            var b = boxesReady.Count > 0 ? boxesReady.Pop() : NewBox();
            b.Id = id;
            b.Foot = Lies(x, z);
            b.Order = Design.Depth(b.Foot.y + (Around ? 0 : 60));
            b.Big = BoxSize(size);
            b.Lasts = lasts;
            b.T = b.Missed = 0;
            b.Up = b.Gone = b.LastKnock = -1;
            b.Open = false;
            b.Coil = b.Sway = b.Squash = default;
            b.Coil.Offset = CoilLow;
            b.Squash.Speed = 5;
            if (Drawn("road_box") is Sprite art) b.Case = Put(art, b.Order);
            boxes[id] = b;
            Shows(b, 0);
            Dust(b.Foot.x + 60 * b.Big, b.Foot.y + 4, 3 + size);
            Dust(b.Foot.x - 90 * b.Big, b.Foot.y + 4, 2 + size);
            PaperLight.Press(b.Foot, -1.6f, 120, .4f);
            Sfx.Play("thud", 1.25f - .1f * size);
            GameRoot.I.Kick(1, 1 + size);
        }

        void PutAway(Box b)
        {
            Stow(b.Case);
            Stow(b.Wire);
            Stow(b.Head);
            b.Case = b.Wire = b.Head = null;
            b.Of = null;
            if (b.Shade != null) b.Shade.enabled = false;
            boxesReady.Push(b);
        }

        int sprungId, sprungAt = -9;
        /// <summary>The box with this number has sprung up in this very picture: whoever flies now flies from it.</summary>
        public bool Springs(int id) => id == sprungId && Time.frameCount - sprungAt <= 1;

        /// <summary>Its time is over: up it shoots, and all who are left fly (their own cues say how).</summary>
        public void Sprung(int id, double x, double z, int many)
        {
            sprungId = id;
            sprungAt = Time.frameCount;
            var at = Lies(x, z);
            float big = .42f;
            if (boxes.TryGetValue(id, out var b))
            {
                boxes.Remove(id);
                boxesGone.Add(b);
                if (!b.Open) Opens(b);
                b.Up = 0;
                b.Coil.Speed = 60;
                b.Squash.Speed += 7;
                big = b.Big;
            }
            float reach = 230 * big / .34f;
            Raise(PaperShape.Wave, at.x, at.y + 4, reach, PinkInk, .34f, MaskClimbScreen.CutOrder + 1, 6, more: new Vector4(.24f, 0), up: 0, down: 0, flat: Low);
            Dust(at.x, at.y + 4, 9);
            Shed(at.x, at.y - 330 * big, 5 + Mathf.Min(7, many), 60, 640, Confetti, Form.Chip, .8f, 330 * big);
            PaperLight.Press(at, -2, 90 + 300 * big, .5f);
            PaperLight.Ripple(at, 1.6f, 300 + 300 * big, 80, .6f, 30);
            Sfx.Play("sproing", 1.25f - .7f * big);
            GameRoot.I.Kick(0, 5 + 12 * big);
        }

        // The lid flies up and there he is.
        void Opens(Box b)
        {
            b.Open = true;
            if (b.Case != null && Drawn("road_box_open") is Sprite open) { b.Case.sprite = open; Fx.BindTexture(b.Case); }
            if (Drawn("road_box_spring") is Sprite wire) b.Wire = Put(wire, b.Order + RoadFoe.PosterOver - 1);
            if (Drawn("road_box_head") is Sprite head) b.Head = Put(head, b.Order + RoadFoe.PosterOver);
            b.Coil.Speed = 26;
            b.Sway.Speed = Random.value < .5f ? 120 : -120;
            b.Squash.Speed += 2;
            Sfx.Play("boing", 1.5f - .6f * b.Big);
        }

        void StepBoxes(float dt)
        {
            gone.Clear();
            foreach (var kv in boxes)
            {
                var b = kv.Value;
                b.Of = null;
                foreach (var w in fight.Brawls) if (w.Id == b.Id) b.Of = w;
                // Taken away without a word (it hops on to the next crowd, or the fight is over): it just goes.
                b.Missed = b.Of == null ? b.Missed + dt : 0;
                if (b.Missed > .05f) { gone.Add(kv.Key); continue; }
                Shows(b, dt);
            }
            foreach (int id in gone)
            {
                var b = boxes[id];
                boxes.Remove(id);
                b.Gone = 0;
                boxesGone.Add(b);
            }
            for (int i = boxesGone.Count - 1; i >= 0; i--)
            {
                var b = boxesGone[i];
                if (b.Up >= 0 && (b.Up += dt) > CoilStays && b.Gone < 0) b.Gone = 0;
                if (b.Gone >= 0 && (b.Gone += dt) >= BoxGoes)
                {
                    boxesGone.RemoveAt(i);
                    Raise(PaperShape.Puff, b.Foot.x, b.Foot.y - 20, 60 * b.Big + 26, dustInk, .3f, b.Order + 1);
                    PutAway(b);
                    continue;
                }
                Shows(b, dt);
            }
        }

        void Shows(Box b, float dt)
        {
            b.T += dt;
            if (!b.Open && b.T >= LidAt && dt > 0) Opens(b);
            float hop = b.T < BoxHopTime ? BoxHop * 4 * (b.T / BoxHopTime) * (1 - b.T / BoxHopTime) : 0;
            // The rules' own time where there is one: it ducks right before it springs.
            float left = b.Of != null ? (float)(b.Of.Time - b.Of.T) : b.Lasts - b.T;
            bool ducks = b.Up < 0 && b.T > .3f && left < CoilDucks, shoots = b.Up >= 0;
            float want = !b.Open ? CoilLow : shoots ? b.Up < .13f ? CoilShoots : 1.25f : ducks ? CoilLow : 1;
            float len = Mathf.Clamp(b.Coil.Step(dt, want, ducks ? 40 : shoots ? 34 : 25, ducks ? .7f : .26f), CoilLow * .7f, CoilShoots * 1.1f);
            float sway = b.Sway.Step(dt, ducks || shoots ? 0 : HeadSways * Mathf.Sin(b.T * HeadBeat * Mathf.PI * 2), 17, .20f), squash = Mathf.Clamp(b.Squash.Step(dt, 0, 34, .3f), -.3f, .35f);
            sway = Mathf.Clamp(sway, -44, 44);
            float size = b.Gone >= 0 ? 1 - Mathf.Clamp01(b.Gone / BoxGoes) : 1, big = b.Big * size, low = 1 - squash, wide = 1 + .5f * squash;
            var foot = b.Foot - new Vector2(0, hop);
            if (b.Case != null)
            {
                // Its foot stays on the road, however it is pressed.
                var art = Art.Size(b.Case.sprite);
                float w = BoxPicture * big, h = w * art.y / Mathf.Max(1, art.x);
                Fit(b.Case, foot + new Vector2(BoxFootX * big * wide, -BoxFootY * big * low), 0, w * wide, h * low);
            }
            var opening = foot + new Vector2(BoxOpenX * big, -BoxOpenY * big * low);
            float rad = sway * Mathf.Deg2Rad, reach = CoilLong * big * len;
            // Counter-clockwise is to the left, as everywhere (a picture's turn).
            var way = new Vector2(-Mathf.Sin(rad), -Mathf.Cos(rad));
            if (b.Wire != null)
            {
                float w = CoilPicture * big, h = Art.Size(b.Wire.sprite).y / Mathf.Max(1, Art.Size(b.Wire.sprite).x) * w;
                Fit(b.Wire, opening + way * reach * .5f, sway, w * Mathf.Lerp(1.12f, .86f, Mathf.Clamp01(len - .5f)), h * len);
            }
            if (b.Head != null)
            {
                // The head hangs after the spring: it nods farther than that leans. In the first moment out of the box it is still small.
                float nod = sway * 1.5f, r2 = nod * Mathf.Deg2Rad, grow = Mathf.Lerp(.55f, 1, Mathf.Clamp01((b.T - LidAt) / .09f)), k = big * grow, thin = Mathf.Clamp(1 + .22f * (1 - len), .8f, 1.22f);
                float w = HeadPicture * k, h = w * Art.Size(b.Head.sprite).y / Mathf.Max(1, Art.Size(b.Head.sprite).x);
                Fit(b.Head, opening + way * reach + new Vector2(-Mathf.Sin(r2), -Mathf.Cos(r2)) * (HeadNeck * k / thin), nod, w * thin, h / thin);
            }
            RoadHero.Oval(b.Shade, b.Foot.x + BoxFootX * big, b.Foot.y + 4, 2.5f * BoxHalf * big, hop, 1);
        }

        // Whose box is out on the road: he has it in his hand again when it is gone from there.
        RoadHero boxer;
        void StepBoxer()
        {
            if (boxer == null || boxes.Count + boxesGone.Count > 0) return;
            foreach (var s in fight.Shots) if (s.Look == RoadLook.Box) return;
            boxer.Thrown = false;
            boxer = null;
        }

        void StepFaces(float dt)
        {
            StepBoxes(dt);
            StepBoxer();
            StepHeaps();
            StepFallen(dt);
            StepHeys(dt);
        }
    }
}
