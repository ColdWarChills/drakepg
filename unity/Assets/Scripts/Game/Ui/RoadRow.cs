using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The row of the road (2026-12-23): the heroes' skills as blocks. They come in from the right, neighbours of one hero join,
    /// three at the most, and with a press the whole piece goes off where it lies: its hero does it in the same moment (2026-12-24,
    /// his "when I press on a block it shoots, it shouldn't wait"). Nothing is written on a block and nothing marks the best one:
    /// the face says whose it is, the joined paper how many go at once. A press bursts into light, and three that join flash
    /// white, as in the video of Crusaders Quest he sent. A round block among them (RoadRound) is a
    /// hero's own other skill: it joins with nobody and waits until he wants it.
    /// </summary>
    internal sealed class RoadRow : VisualElement
    {
        // A small bar in the middle, not a floor from side to side (2026-12-25, evening, his "still very mobiley": blocks as big as a thumb were what fresh eyes
        // named first). K: how big a block is beside the one its light and its rings were drawn for.
        const float Top0 = 540, W = 70, H = 91.7f, Pitch = 76, Left = 301, Top = 48, K = W / 99, Pad = 10;
        /// <summary>The middle of a place, design px.</summary>
        public static Vector2 Middle(int place) => new Vector2(Left + Pitch * place + W * .5f, Top0 + Top + H * .5f);

        sealed class Tile
        {
            public int Id, Seat, Kind;
            public float X, Lift, Pop, Tilt, Gone, Grow;
            /// <summary>The piece it has just grown into: shown once the two sides have met.</summary>
            public int Grew;
            public bool Cast, Came;
            public Vector2 From;
            public VisualElement Box;
            /// <summary>The square block's paper, or the round one.</summary>
            public PaperPiece Piece;
            public RoadRound Disc;
        }

        readonly RoadFight fight;
        readonly List<Tile> tiles = new List<Tile>(), leaving = new List<Tile>();
        readonly Stack<Tile> free = new Stack<Tile>();

        /// <summary>Light over the row for a moment: a pressed block's burst, or the flash of a piece that has joined (Wide over 0).</summary>
        // (Up: the light of a press goes off with the block.)
        sealed class Shine { public Vector2 At; public Color C; public float T, Last, Wide; public int Size; public float Turn; public Tile Of; public bool Up; }
        /// <summary>So long a pressed block is still seen on its way up, s; so high it is, part of the way u.</summary>
        const float OffTime = .20f;
        static float Rises(float u) => 74 * (1 - (1 - u) * (1 - u) * (1 - u));
        readonly List<Shine> shines = new List<Shine>();
        readonly VisualElement light;
        float sunk;
        /// <summary>A driven play points here (a place in the row), -1: the mouse does.</summary>
        public int Point = -1;
        /// <summary>The block under the pointer (its id), 0: none.</summary>
        public int Hovered { get; private set; }
        /// <summary>How many times one, two and three were pressed, and round ones (RoadFight.Round).</summary>
        public readonly int[] Pressed = new int[RoadFight.Round + 1];
        static Vector2 sent;
        static int sentIn = -9;
        /// <summary>The middle of what has just been pressed, where it lay on the screen (null: nothing in this picture or the one before): from there a block flies to the hare's head.</summary>
        public static Vector2? Sent => Time.frameCount - sentIn <= 1 ? sent : (Vector2?)null;
        /// <summary>Every press for the play record: when, whose, how many.</summary>
        public readonly List<string> Casts = new List<string>();
        /// <summary>The first rings (2026-12-24, three fresh players did not know what a ring wants): whose blocks wear the same ring as
        /// the monster, closing with it and gold in the same moment (his number in the team, -1: nobody's), how far it has closed, 0 to
        /// 1, and whether it is gold.</summary>
        public int Taught = -1;
        public float Closes;
        public bool Now;
        readonly VisualElement teach;
        bool taught;
        /// <summary>No fight, or it is over: the row goes down.</summary>
        public bool Down;
        public bool Still;

        public RoadRow(VisualElement parent, RoadFight fight)
        {
            this.fight = fight;
            name = "road-row";
            Ui.Place(this, 0, Top0);
            Ui.Size(this, 1280, 180);
            parent.Add(this);
            pickingMode = PickingMode.Position;
            Tray();
            RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                int id = At(e.localPosition);
                if (id != 0) Press(id);
            });
            foreach (var b in fight.Row) tiles.Add(Make(b, Pitch * tiles.Count));
            Ahead();
            light = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(light, 0, 0);
            Ui.Size(light, 1280, 180);
            light.generateVisualContent += Shining;
            Add(light);
            // One of each kind of light at its very end and far outside the picture: the first press does not have to prepare them.
            shines.Add(new Shine { At = new Vector2(-2000, -2000), C = Color.white, T = .999f, Last = 1, Size = 3 });
            shines.Add(new Shine { At = new Vector2(-2000, -2000), C = Color.white, T = .999f, Last = 1, Size = 3, Wide = W, Of = free.Peek() });
            teach = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(teach, 0, 0);
            Ui.Size(teach, 1280, 180);
            teach.generateVisualContent += Teach;
            Add(teach);
            Step(0);
        }

        /// <summary>One ring for every piece of his: as round the monster, a fixed one and one that closes on it.</summary>
        void Teach(MeshGenerationContext ctx)
        {
            if (Taught < 0) return;
            var p = ctx.painter2D;
            Color face = Now ? Design.Hex(0xffd24a) : Design.Hex(0xfbf1dc), side = Now ? Design.Hex(0xb8832a) : Design.Hex(0xb9a077), shade = new Color(.055f, .035f, .13f, .6f);
            void Ring(Vector2 at, float r, float width)
            {
                foreach (var (c, off) in new[] { (shade, new Vector2(-2.6f, 4.6f)), (side, new Vector2(0, 1.8f)), (face, Vector2.zero) })
                {
                    p.strokeColor = c;
                    p.lineWidth = width;
                    p.BeginPath();
                    p.Arc(at + off, r, 0, 360);
                    p.ClosePath();
                    p.Stroke();
                }
            }
            for (int i = 0; i < tiles.Count;)
            {
                int n = fight.PieceAt(i).size;
                if (n <= 0) break;
                if (tiles[i].Seat == Taught && tiles[i].X < Pitch * RoadFight.Places)
                {
                    var at = new Vector2(Left + (tiles[i].X + tiles[i + n - 1].X) * .5f + W * .5f, Top + H * .5f + tiles[i].Lift);
                    Ring(at, 45 * K, 3);
                    Ring(at, Mathf.Lerp(98, 45, Closes) * K, Now ? 5 : 4);
                }
                i += n;
            }
        }

        /// <summary>The nine places: hollows in a board as the pages have, and under each the key that presses it too.</summary>
        void Tray()
        {
            RoadCut.Part(this, 0, 0, 1280, 180, ctx =>
            {
                float x = Left - Pad, y = Top - Pad, w = Pitch * (RoadFight.Places - 1) + W + 2 * Pad, h = H + 2 * Pad + 24;
                RoadCut.Fill(ctx, RoadCut.Box(x, y, w, h, 8), RoadKit.Ink);
                RoadCut.Fill(ctx, RoadCut.Box(x + 2, y + 2, w - 4, h - 4, 7.2f), RoadKit.Bronze);
                RoadCut.Fill(ctx, RoadCut.Box(x + 3.5f, y + 3.5f, w - 7, h - 7, 6.6f), RoadKit.Panel);
                for (int i = 0; i < RoadFight.Places; i++)
                {
                    RoadCut.Fill(ctx, RoadCut.Box(Left + Pitch * i, Top, W, H, 4), Design.Hex(0x2c2637));
                    RoadCut.Fill(ctx, RoadCut.Box(Left + Pitch * i + 1.3f, Top + 1.3f, W - 2.6f, H - 2.6f, 3.2f), RoadKit.Low);
                }
            });
            for (int i = 0; i < RoadFight.Places; i++) RoadKit.Cap(this, Left + Pitch * i + W * .5f - 10, Top + H + 6, (i + 1).ToString());
        }

        void Shining(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            foreach (var s in shines)
            {
                float u = Mathf.Clamp01(s.T / s.Last), out_ = 1 - (1 - u) * (1 - u) * (1 - u), left = 1 - u;
                var mid = s.Up ? s.At - new Vector2(0, Rises(Mathf.Clamp01(s.T / OffTime))) : s.At;
                if (s.Wide > 0)
                {
                    // Lighter while it swells; not white, that is the press's.
                    if (!s.Of.Cast) Flash(ctx, s.At + new Vector2(0, s.Of.Lift - 9 * s.Of.Grow), new Vector2(s.Wide - 3, H - 3) * (.5f * (1 + s.Of.Grow)), left * left * (s.Size == 3 ? .55f : .3f));
                    continue;
                }
                Glow(ctx, mid, Mathf.Lerp(46, 104 + 10 * s.Size, out_) * K, s.C, left);
                // Scraps of its paper fly off.
                for (int i = 0; i < 9 && s.Size > 0; i++)
                {
                    float way = (s.Turn + i * 40 + 13 * Mathf.Sin(i * 7.3f + s.Turn)) * Mathf.Deg2Rad, far = (46 + 74 * Mathf.Abs(Mathf.Sin(i * 3.7f + s.Turn))) * K * out_, side = 3 * left + 1.2f;
                    var at = mid + new Vector2(Mathf.Cos(way) * far, Mathf.Sin(way) * far + 36 * u * u);
                    Vector2 d1 = new Vector2(Mathf.Cos(way * 2 + 9 * u), Mathf.Sin(way * 2 + 9 * u)) * side, d2 = new Vector2(-d1.y, d1.x);
                    var c = Color.Lerp(s.C, Color.white, i % 3 * .4f);
                    c.a = Mathf.Clamp01(left * 2.2f);
                    p.fillColor = c;
                    p.BeginPath();
                    p.MoveTo(at + d1); p.LineTo(at + d2); p.LineTo(at - d1); p.LineTo(at - d2);
                    p.ClosePath();
                    p.Fill();
                }
            }
        }

        /// <summary>The two halves of a four-cornered piece.</summary>
        static void Four(MeshWriteData mesh, int a, int b, int c, int d)
        {
            mesh.SetNextIndex((ushort)a); mesh.SetNextIndex((ushort)b); mesh.SetNextIndex((ushort)c);
            mesh.SetNextIndex((ushort)a); mesh.SetNextIndex((ushort)c); mesh.SetNextIndex((ushort)d);
        }

        static readonly float[] FlashOut = { 0, 0, 2 }, FlashLit = { .74f, .5f, 0 };
        static void Flash(MeshGenerationContext ctx, Vector2 mid, Vector2 half, float a)
        {
            // Its corners are cut as the block's own: eight points, two for each side, in turn from the left end of the upper one.
            const float cut = 5;
            var mesh = ctx.Allocate(24, 18 + 48);
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < 8; i++)
                {
                    float x = half.x + FlashOut[k], y = half.y + FlashOut[k];
                    int side = i / 2;
                    if (side % 2 == 0) x -= cut; else y -= cut;
                    mesh.SetNextVertex(new Vertex { position = new Vector3(mid.x + (i == 0 || i > 4 ? -x : x), mid.y + (i < 3 || i == 7 ? -y : y), Vertex.nearZ), tint = new Color(1, 1, 1, a * FlashLit[k]) });
                }
            for (int i = 1; i < 7; i++) { mesh.SetNextIndex(0); mesh.SetNextIndex((ushort)i); mesh.SetNextIndex((ushort)(i + 1)); }
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                // The edge, from the inside out, in the same turn as the middle.
                Four(mesh, 8 + i, 16 + i, 16 + j, 8 + j);
            }
        }

        // A soft ball of light: white in the middle, the mask's colour round it, nothing at its edge.
        static readonly float[] GlowAt = { 0, .26f, .55f, 1 }, GlowLit = { 1, .9f, .42f, 0 }, GlowWhite = { 1, .7f, .12f, 0 };
        static void Glow(MeshGenerationContext ctx, Vector2 at, float r, Color c, float a)
        {
            const int Round = 28;
            int rings = GlowAt.Length;
            var mesh = ctx.Allocate(rings * Round, (rings - 1) * Round * 6);
            for (int k = 0; k < rings; k++)
                for (int i = 0; i < Round; i++)
                {
                    float w = i * Mathf.PI * 2 / Round;
                    var ink = Color.Lerp(c, Color.white, GlowWhite[k]);
                    ink.a = a * GlowLit[k];
                    mesh.SetNextVertex(new Vertex { position = new Vector3(at.x + Mathf.Cos(w) * r * GlowAt[k], at.y + Mathf.Sin(w) * r * GlowAt[k], Vertex.nearZ), tint = ink });
                }
            for (int k = 0; k + 1 < rings; k++)
                for (int i = 0; i < Round; i++)
                {
                    int j = (i + 1) % Round, a0 = k * Round + i, a1 = k * Round + j, b0 = a0 + Round, b1 = a1 + Round;
                    Four(mesh, a0, b0, b1, a1);
                }
        }

        void Light(Shine s)
        {
            shines.Add(s);
            raise = true;
        }
        /// <summary>There is a new light: it, and over it the pressed blocks, come to the front with the next Step.</summary>
        bool raise;

        /// <summary>Every block a fight can need is made before it begins: the whole row one hero's, and three of his on their way out. A round one for each who has
        /// one. Each of them is drawn once, unseen, all the forms of a block among them.</summary>
        void Ahead()
        {
            foreach (var h in fight.Heroes)
            {
                int there = 0;
                foreach (var t in tiles) if (t.Kind == h.Kind && t.Disc == null) there++;
                for (int i = 0; there + i < RoadFight.Places + 3; i++)
                {
                    var t = New(h.Kind, false);
                    // Alone, the two halves of two, the three of three; pointed at and not.
                    int form = i % 6;
                    t.Piece.Of = form == 0 ? 1 : form < 3 ? 2 : 3;
                    t.Piece.Set(h.Kind, form == 0 || form == 1 || form == 3, form == 0 || form == 2 || form == 5, false, (i + i / 6) % 2 == 0 ? 2 : 3.5f);
                    Hide(t);
                }
                if (h.Steps <= 0) continue;
                var round = New(h.Kind, true);
                round.Disc.Lit = true;
                Hide(round);
            }
        }

        /// <summary>He is free: not seen, out of the picture, and not among those the pointer finds. Not display None: with that he would be laid out and drawn anew
        /// each time he comes back.</summary>
        void Hide(Tile t)
        {
            t.Box.style.opacity = 0;
            t.Box.style.translate = new Translate(-2000, 0);
            free.Push(t);
        }

        Tile New(int kind, bool round)
        {
            var t = new Tile { Kind = kind, Box = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform } };
            Ui.Place(t.Box, Left, Top);
            Ui.Size(t.Box, W, H);
            if (round) t.Disc = new RoadRound(t.Box, 0, 0, W, H, kind);
            else
            {
                t.Piece = new PaperPiece(t.Box, 0, 0, W, H, kind);
                new ClimbMask(t.Box, W * .5f, H * .5f, 64 * K, kind) { OnBlock = true };
            }
            Add(t.Box);
            return t;
        }

        Tile Make(RoadBlock b, float x)
        {
            int kind = fight.Heroes[b.Seat].Kind;
            Tile t = null;
            foreach (var f in free) if (f.Kind == kind && f.Disc != null == b.Round) { t = f; break; }
            if (t != null)
            {
                var keep = new List<Tile>(free);
                keep.Remove(t);
                free.Clear();
                foreach (var f in keep) free.Push(f);
            }
            else t = New(kind, b.Round);
            t.Id = b.Id;
            t.Seat = b.Seat;
            t.X = x;
            t.Lift = t.Pop = t.Tilt = t.Gone = 0;
            t.Grew = 0;
            t.Cast = t.Came = false;
            t.Box.style.opacity = 1;
            t.Box.style.scale = new Scale(Vector3.one);
            t.Box.style.rotate = new Rotate(new Angle(0));
            return t;
        }

        /// <summary>The block at this place of the strip, 0: none. The gaps belong to the blocks beside them, the keys to the blocks over them.</summary>
        int At(Vector2 p)
        {
            if (p.y < Top - Pad - 4 || p.y > Top + H + 34) return 0;
            int best = 0;
            float near = Pitch * .5f + 2;
            foreach (var t in tiles)
            {
                float d = Mathf.Abs(p.x - (Left + t.X + W * .5f));
                if (d < near) { near = d; best = t.Id; }
            }
            return best;
        }

        /// <summary>Use the piece this block is in.</summary>
        public bool Press(int id)
        {
            if (Down || Still) return false;
            int at = fight.IndexOf(id);
            if (at < 0) return false;
            var (start, _) = fight.PieceAt(at);
            var ids = new List<int>();
            int size = fight.PieceAt(at).size;
            bool round = fight.Row[at].Round;
            for (int i = start; i < start + size; i++) ids.Add(fight.Row[i].Id);
            if (fight.Play(id) == 0) return false;
            Pressed[round ? RoadFight.Round : size]++;
            (sent, sentIn) = (Middle(start) + new Vector2(Pitch * (size - 1) * .5f, -24), Time.frameCount);
            int seat = tiles.Find(t => t.Id == id).Seat;
            Casts.Add(System.FormattableString.Invariant($"{fight.Time:0.0} {ClimbBook.MaskNames[fight.Heroes[seat].Kind]} {(round ? "round" : size.ToString())}"));
            for (int i = 0; i < ids.Count; i++)
            {
                var t = tiles.Find(o => o.Id == ids[i]);
                if (t == null) continue;
                tiles.Remove(t);
                t.Cast = true;
                // It goes off as one card, about the piece's own middle, up out of the row: the next one slides into its place at once, and its light goes along with it, or
                // that one's face lay in the light and looked like the one pressed.
                t.From = new Vector2(t.X, t.Lift);
                t.Tilt = (i - (size - 1) * .5f) * Pitch;
                t.Gone = 0;
                leaving.Add(t);
                Light(new Shine { At = new Vector2(Left + t.X + W * .5f, Top + H * .5f), C = RoadHue.Of(t.Kind), Last = round ? .42f : .24f + .04f * size, Size = round ? 5 : size, Turn = t.Id * 47 % 360, Up = true });
            }
            Sfx.Once("deal", round || size == 3 ? .8f : size == 2 ? .95f : 1.12f);
            if (round) Sfx.Play("glint", .8f);
            return true;
        }

        /// <summary>The place in the row, from the left (the keys 1 to 9).</summary>
        public void PressPlace(int i) { if (i >= 0 && i < fight.Row.Count) Press(fight.Row[i].Id); }

        /// <summary>A piece has grown: the bounce comes when its blocks have met.</summary>
        public void Grew(int firstId, int size)
        {
            int at = fight.IndexOf(firstId);
            if (at < 0) return;
            for (int i = at; i < at + size && i < fight.Row.Count; i++)
            {
                var t = tiles.Find(o => o.Id == fight.Row[i].Id);
                if (t != null) t.Grew = size;
            }
        }

        /// <summary>Whose block the pointer is on (his number in the team), -1: nobody's.</summary>
        public int HoveredSeat { get { var t = Hovered != 0 ? tiles.Find(o => o.Id == Hovered) : null; return t?.Seat ?? -1; } }

        void Look()
        {
            Hovered = 0;
            if (Down || Still) return;
            if (Point >= 0) { if (Point < fight.Row.Count) Hovered = fight.Row[Point].Id; return; }
            var p = Pointer.current;
            if (p == null || panel == null || !Application.isFocused) return;
            var s = p.position.ReadValue();
            Hovered = At(this.WorldToLocal(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(s.x, Screen.height - s.y))));
        }

        bool Lies(int id)
        {
            foreach (var t in tiles) if (t.Id == id) return true;
            return false;
        }

        public void Step(float dt)
        {
            // What came, what went. (Asked in every picture: nothing is made for the asking.)
            foreach (var b in fight.Row)
                if (!Lies(b.Id))
                    tiles.Add(Make(b, Mathf.Max(Pitch * RoadFight.Places + 40, tiles.Count > 0 ? tiles[tiles.Count - 1].X + Pitch * 1.15f : 0)));
            for (int i = tiles.Count - 1; i >= 0; i--)
            {
                var t = tiles[i];
                if (fight.IndexOf(t.Id) >= 0) continue;
                // A fallen hero's blocks drop out of the row.
                tiles.RemoveAt(i);
                t.From = new Vector2(t.X, t.Lift);
                t.Tilt = (t.Id % 2 == 0 ? 1 : -1) * 18;
                leaving.Add(t);
            }
            // As they lie in the fight's row; most of the time they do already.
            for (int i = 1; i < tiles.Count; i++)
                for (int j = i; j > 0 && fight.IndexOf(tiles[j].Id) < fight.IndexOf(tiles[j - 1].Id); j--) (tiles[j - 1], tiles[j]) = (tiles[j], tiles[j - 1]);
            Look();
            int over = Hovered != 0 ? fight.PieceAt(fight.IndexOf(Hovered)).start : -1;
            for (int i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i];
                float to = Pitch * i, way = (to - t.X) * (1 - Mathf.Exp(-dt * 14));
                // They glide in at one speed and come to rest softly.
                t.X += Mathf.Clamp(way, -3100 * dt, 3100 * dt);
                if (t.Disc == null || t.Came || t.X - to > 3) continue;
                // A round one comes to rest in its own light.
                t.Came = true;
                Light(new Shine { At = new Vector2(Left + to + W * .5f, Top + H * .5f), C = RoadHue.Of(t.Kind), Last = .5f });
                Sfx.Once("rare", 1.1f, .1f);
            }
            for (int i = 0; i < tiles.Count;)
            {
                var (_, n) = fight.PieceAt(i);
                bool met = true;
                for (int j = i; j < i + n; j++)
                {
                    // A seam closes only once the two have met.
                    bool l = j == i || tiles[j].X - tiles[j - 1].X > Pitch + 1.5f, r = j == i + n - 1 || tiles[j + 1].X - tiles[j].X > Pitch + 1.5f;
                    if (j > i && l) met = false;
                    if (tiles[j].Piece != null) tiles[j].Piece.Of = tiles[i + n - 1].X - tiles[i].X > (n - 1) * Pitch + 1.5f ? 2 : n;
                    tiles[j].Piece?.Set(tiles[j].Kind, l, r, false, over == i ? 3.5f : 2);
                    if (tiles[j].Disc != null) tiles[j].Disc.Lit = over == i;
                }
                if (met && tiles[i].Grew > 0 && n > 1)
                {
                    int g = tiles[i].Grew;
                    for (int j = i; j < i + n; j++) { tiles[j].Pop = 1; tiles[j].Grew = 0; }
                    Sfx.Once("join", g >= 3 ? 1.18f : .95f);
                    Light(new Shine { At = new Vector2(Left + (tiles[i].X + tiles[i + n - 1].X) * .5f + W * .5f, Top + H * .5f), Wide = tiles[i + n - 1].X - tiles[i].X + W, Last = n == 3 ? .36f : .24f, Size = n, Of = tiles[i] });
                }
                float mid = (tiles[i].X + tiles[i + n - 1].X) * .5f;
                for (int j = i; j < i + n; j++)
                {
                    var t = tiles[j];
                    t.Lift = Mathf.Lerp(over == i ? -6 : 0, t.Lift, Mathf.Exp(-dt * 22));
                    t.Pop = Mathf.Max(0, t.Pop - dt * (n == 3 ? 3.2f : 4.2f));
                    // The whole piece swells as one card, about its own middle.
                    float grow = (n == 3 ? .15f : .08f) * Mathf.Sin(Mathf.PI * t.Pop);
                    t.Grow = grow;
                    t.Box.style.translate = new Translate(t.X + (t.X - mid) * grow, t.Lift - 9 * grow);
                    t.Box.style.scale = new Scale(Vector3.one * (1 + grow));
                    // It comes out of the dark within the board, not beside it.
                    t.Box.style.opacity = Mathf.Clamp01((Pitch * (RoadFight.Places - .1f) - t.X) / (Pitch * .6f));
                }
                i += n;
            }
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                var t = leaving[i];
                t.Gone += dt / (t.Cast ? OffTime : .5f);
                float u = Mathf.Clamp01(t.Gone);
                if (t.Gone >= 1)
                {
                    leaving.RemoveAt(i);
                    Hide(t);
                    continue;
                }
                if (t.Cast)
                {
                    // Off in the same moment, up out of the row, whole to the end (half gone it was a dark ghost over the next blocks).
                    float big = .16f * Mathf.Sin(Mathf.PI * Mathf.Min(1, u * 1.3f)) - .3f * Mathf.Max(0, u - .77f) / .23f;
                    t.Box.style.translate = new Translate(t.From.x + t.Tilt * big, t.From.y - Rises(u));
                    t.Box.style.scale = new Scale(Vector3.one * (1 + big));
                    t.Box.style.opacity = 1 - Mathf.Pow(u, 6);
                }
                else
                {
                    t.Box.style.translate = new Translate(t.From.x, t.From.y + 150 * u * u);
                    t.Box.style.rotate = new Rotate(new Angle(t.Tilt * u));
                    t.Box.style.opacity = 1 - u;
                }
            }
            if (raise)
            {
                // Once for a press, not every frame: whoever is taken to the front is laid out and drawn anew. The left one of a piece lies on top.
                raise = false;
                light.BringToFront();
                for (int i = leaving.Count - 1; i >= 0; i--) if (leaving[i].Cast) leaving[i].Box.BringToFront();
            }
            if (shines.Count > 0)
            {
                foreach (var s in shines)
                {
                    s.T += dt;
                    // A piece that has just joined goes on sliding to its place while it flashes: the light goes along with it.
                    int at = s.Wide > 0 ? tiles.IndexOf(s.Of) : -1;
                    if (at < 0 || at + s.Size > tiles.Count) continue;
                    var last = tiles[at + s.Size - 1];
                    (s.At.x, s.Wide) = (Left + (s.Of.X + last.X) * .5f + W * .5f, last.X - s.Of.X + W);
                }
                shines.RemoveAll(s => s.T >= s.Last);
                light.MarkDirtyRepaint();
            }
            if (Taught >= 0 || taught)
            {
                taught = Taught >= 0;
                if (taught) teach.BringToFront();
                teach.MarkDirtyRepaint();
            }
            sunk = Mathf.MoveTowards(sunk, Down ? 1 : 0, dt / .5f);
            style.translate = new Translate(0, 210 * sunk * sunk * (3 - 2 * sunk));
        }
    }
}
