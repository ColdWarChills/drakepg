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
    /// three at the most, and a press sends the whole piece up to its hero, who does it. Nothing is written on a block and
    /// nothing marks the best one: the face says whose it is, the joined paper how many go at once.
    /// </summary>
    internal sealed class RoadRow : VisualElement
    {
        const float Top0 = 540, W = 87, H = 114, Pitch = 93, Left = 221.5f, Top = 34;

        sealed class Tile
        {
            public int Id, Seat, Kind;
            public float X, Lift, Pop, Tilt, Gone;
            /// <summary>The piece it has just grown into: shown once the two sides have met.</summary>
            public int Grew;
            public bool Cast;
            public Vector2 From, To;
            public VisualElement Box;
            public PaperPiece Piece;
        }

        readonly RoadFight fight;
        readonly Func<int, Vector2> place;
        readonly List<Tile> tiles = new List<Tile>(), leaving = new List<Tile>();
        readonly Stack<Tile> free = new Stack<Tile>();
        float sunk;
        /// <summary>A driven play points here (a place in the row), -1: the mouse does.</summary>
        public int Point = -1;
        /// <summary>The block under the pointer (its id), 0: none.</summary>
        public int Hovered { get; private set; }
        /// <summary>How many times one, two and three were pressed.</summary>
        public readonly int[] Pressed = new int[4];
        /// <summary>Every press for the play record: when, whose, how many.</summary>
        public readonly List<string> Casts = new List<string>();
        /// <summary>The fight is over: the row goes down.</summary>
        public bool Down;
        public bool Still;

        /// <summary>`place`: where a hero is on the screen now (his number in the team).</summary>
        public RoadRow(VisualElement parent, RoadFight fight, Func<int, Vector2> place)
        {
            this.fight = fight;
            this.place = place;
            name = "road-row";
            Ui.Place(this, 0, Top0);
            Ui.Size(this, 1280, 180);
            parent.Add(this);
            pickingMode = PickingMode.Position;
            generateVisualContent += Rack;
            RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                int id = At(e.localPosition);
                if (id != 0) Press(id);
            });
            foreach (var b in fight.Row) tiles.Add(Make(b, Pitch * tiles.Count));
            Step(0);
        }

        static void Rack(MeshGenerationContext ctx)
        {
            ClimbRack.Fall(ctx, -34, 84, 184);
            ClimbRack.Sheet(ctx, new Rect(Left - 9, Top - 8, RoadFight.Places * Pitch + 12, H + 17), 7);
            for (int i = 0; i < RoadFight.Places; i++) ClimbRack.Hole(ctx, new Rect(Left + Pitch * i, Top, W, H), 4);
        }

        Tile Make(RoadBlock b, float x)
        {
            int kind = fight.Heroes[b.Seat].Kind;
            Tile t = null;
            foreach (var f in free) if (f.Kind == kind) { t = f; break; }
            if (t != null)
            {
                var keep = new List<Tile>(free);
                keep.Remove(t);
                free.Clear();
                foreach (var f in keep) free.Push(f);
                t.Box.style.display = DisplayStyle.Flex;
            }
            else
            {
                t = new Tile { Kind = kind, Box = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform } };
                Ui.Place(t.Box, Left, Top);
                Ui.Size(t.Box, W, H);
                Add(t.Box);
                t.Piece = new PaperPiece(t.Box, 0, 0, W, H, kind);
                new ClimbMask(t.Box, W * .5f, H * .5f, 64, kind) { OnBlock = true };
            }
            t.Id = b.Id;
            t.Seat = b.Seat;
            t.X = x;
            t.Lift = t.Pop = t.Tilt = t.Gone = 0;
            t.Grew = 0;
            t.Cast = false;
            t.Box.style.opacity = 1;
            t.Box.style.scale = new Scale(Vector3.one);
            t.Box.style.rotate = new Rotate(new Angle(0));
            return t;
        }

        /// <summary>The block at this place of the strip, 0: none. The gaps belong to the blocks beside them.</summary>
        int At(Vector2 p)
        {
            if (p.y < Top - 12 || p.y > Top + H + 14) return 0;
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
            for (int i = start; i < start + size; i++) ids.Add(fight.Row[i].Id);
            if (fight.Play(id) == 0) return false;
            Pressed[size]++;
            int seat = tiles.Find(t => t.Id == id).Seat;
            Casts.Add(System.FormattableString.Invariant($"{fight.Time:0.0} {ClimbBook.MaskNames[fight.Heroes[seat].Kind]} {size}"));
            var to = place(seat) - new Vector2(Left + W * .5f, Top0 + Top + H * .5f);
            for (int i = 0; i < ids.Count; i++)
            {
                var t = tiles.Find(o => o.Id == ids[i]);
                if (t == null) continue;
                tiles.Remove(t);
                t.Cast = true;
                t.From = new Vector2(t.X, t.Lift);
                // The piece flies up as one card.
                t.Gone = 0;
                t.To = to + new Vector2((i - (size - 1) * .5f) * Pitch * .42f, 0);
                leaving.Add(t);
            }
            Sfx.Once("deal", size == 3 ? .8f : size == 2 ? .95f : 1.12f);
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

        public void Step(float dt)
        {
            // What came, what went.
            foreach (var b in fight.Row)
                if (!tiles.Exists(t => t.Id == b.Id))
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
            tiles.Sort((a, b) => fight.IndexOf(a.Id).CompareTo(fight.IndexOf(b.Id)));
            Look();
            int over = Hovered != 0 ? fight.PieceAt(fight.IndexOf(Hovered)).start : -1;
            for (int i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i];
                float to = Pitch * i, way = (to - t.X) * (1 - Mathf.Exp(-dt * 14));
                // They glide in at one speed and come to rest softly.
                t.X += Mathf.Clamp(way, -2700 * dt, 2700 * dt);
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
                    tiles[j].Piece.Set(tiles[j].Kind, l, r, false, over == i ? 3 : 2);
                }
                if (met && tiles[i].Grew > 0 && n > 1)
                {
                    int g = tiles[i].Grew;
                    for (int j = i; j < i + n; j++) { tiles[j].Pop = 1; tiles[j].Grew = 0; }
                    Sfx.Once("join", g >= 3 ? 1.18f : .95f);
                }
                float mid = (tiles[i].X + tiles[i + n - 1].X) * .5f;
                for (int j = i; j < i + n; j++)
                {
                    var t = tiles[j];
                    t.Lift = Mathf.Lerp(over == i ? -9 : 0, t.Lift, Mathf.Exp(-dt * 22));
                    t.Pop = Mathf.Max(0, t.Pop - dt * (n == 3 ? 3.2f : 4.2f));
                    // The whole piece swells as one card, about its own middle.
                    float grow = (n == 3 ? .15f : .08f) * Mathf.Sin(Mathf.PI * t.Pop);
                    t.Box.style.translate = new Translate(t.X + (t.X - mid) * grow, t.Lift - 12 * grow);
                    t.Box.style.scale = new Scale(Vector3.one * (1 + grow));
                    t.Box.style.opacity = Mathf.Clamp01((Pitch * (RoadFight.Places + .45f) - t.X) / (Pitch * .5f));
                }
                i += n;
            }
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                var t = leaving[i];
                t.Gone += dt / (t.Cast ? .23f : .5f);
                float u = Mathf.Clamp01(t.Gone);
                if (t.Gone >= 1)
                {
                    leaving.RemoveAt(i);
                    t.Box.style.display = DisplayStyle.None;
                    free.Push(t);
                    continue;
                }
                if (t.Cast)
                {
                    float go = u * u * (3 - 2 * u);
                    var at = Vector2.Lerp(t.From, t.To, go);
                    t.Box.style.translate = new Translate(at.x, at.y);
                    t.Box.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.06f, .42f, go));
                    t.Box.style.opacity = 1 - Mathf.Clamp01((u - .62f) / .38f);
                    t.Box.BringToFront();
                }
                else
                {
                    t.Box.style.translate = new Translate(t.From.x, t.From.y + 190 * u * u);
                    t.Box.style.rotate = new Rotate(new Angle(t.Tilt * u));
                    t.Box.style.opacity = 1 - u;
                }
            }
            sunk = Mathf.MoveTowards(sunk, Down ? 1 : 0, dt / .5f);
            style.translate = new Translate(0, 210 * sunk * sunk * (3 - 2 * sunk));
        }
    }
}
