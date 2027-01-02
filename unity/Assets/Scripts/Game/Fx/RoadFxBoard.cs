using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The hyena's dartboard (2027-01-02; the rules: Rules/RoadBoard.cs). It is his poster with another picture: it slaps onto somebody's face (RoadFoeFace.cs draws it there) and stays on after the
    // brawl; where its wearer falls it drops and stands on the road on its edge. Every arrow of Ranger's that comes sticks in it and bursts among whoever stands round it: one ring on the ground
    // shows how far. Used up by a block of his it breaks, and the arrows fly off. Picture: road_darts.
    internal sealed partial class RoadFx
    {
        const string BoardKey = "road_darts";
        static Sprite BoardArt => Drawn(BoardKey);
        /// <summary>So many arrows are seen in one, the older ones make room; how far from its middle they stick, as a part of its width; standing on the road it is at least so wide, px.</summary>
        const int MostDarts = 11;
        const float DartsIn = .33f, StandWide = 98;

        /// <summary>The hyena is among them, and holds it.</summary>
        bool Boarding
        {
            get
            {
                foreach (var h in fight.Heroes) if (h.Kind == Hyena && h.Arm == 2) return true;
                return false;
            }
        }

        /// <summary>The one this monster wears; null: none.</summary>
        public RoadTarget BoardOn(int id)
        {
            foreach (var t in fight.Boards) if (t.On == id) return t;
            return null;
        }
        RoadTarget Board(int id)
        {
            foreach (var t in fight.Boards) if (t.Id == id) return t;
            return null;
        }

        /// <summary>The poster shows the one picture or the other.</summary>
        public void Faces(SpriteRenderer r, bool board)
        {
            if (!((board ? BoardArt : FaceArt) is Sprite art) || r == null) return;
            r.sprite = art;
            Fx.BindTexture(r);
        }

        /// <summary>One of them as one sees it: where its middle is, how it is turned and how wide it is; what sticks in it (where, as parts of its width, and which way it came). `R`: it stands on the
        /// road, its own picture then.</summary>
        sealed class Pinboard
        {
            public int Id, Order;
            public SpriteRenderer R;
            public Vector2 At;
            public float Turn, Wide, Falls, Age, Rang = -1;
            public bool Down;
            public MaskClimbScreen.Spring Tilt;
            public readonly List<(SpriteRenderer shaft, Vector2 spot, float turn)> Darts = new List<(SpriteRenderer, Vector2, float)>();
        }
        readonly Dictionary<int, Pinboard> pinboards = new Dictionary<int, Pinboard>();
        // Those that broke just now: whoever wore one has nothing on his face any more.
        readonly HashSet<int> broke = new HashSet<int>();
        int ticks;
        float ticked;

        Pinboard Pinned(int id)
        {
            if (!pinboards.TryGetValue(id, out var b)) pinboards[id] = b = new Pinboard { Id = id };
            return b;
        }

        /// <summary>Its wearer has it there now.</summary>
        public void Worn(int id, Vector2 at, float turn, float wide, int order)
        {
            var b = Pinned(id);
            (b.At, b.Turn, b.Wide, b.Order) = (at, turn, wide, order);
        }

        /// <summary>It comes off whoever wore it. False: there is none of that number any more, it flutters down like his face.</summary>
        public bool Stands(int id, SpriteRenderer r, Vector2 at, float turn, float wide)
        {
            if (broke.Remove(id)) { Stow(r); return true; }
            if (!(Board(id) is RoadTarget t)) return false;
            var b = Pinned(id);
            if (b.R != null) Stow(b.R);
            (b.R, b.At, b.Turn, b.Wide, b.Falls, b.Down) = (r, at, Mathf.DeltaAngle(0, turn), wide, -160, false);
            return true;
        }

        /// <summary>An arrow has come: it sticks in it and bursts.</summary>
        public void Pinned(RoadEvent e, RoadHero from)
        {
            var ground = Lies(e.X, e.Z);
            var b = Pinned(e.Who);
            if (b.Wide <= 0) (b.At, b.Wide, b.Order) = (ground - new Vector2(0, 62), StandWide, Design.Depth(ground.y) + 3);
            var way = from != null ? b.At - from.At : Vector2.right;
            float turn = Points(way) + (way.x < 0 ? 1 : -1) * Random.Range(4f, 17f);
            if (e.Look != RoadLook.Bolt) Sticks(b, turn);
            float knock = (way.x < 0 ? 1 : -1) * Random.Range(150f, 260f);
            b.Tilt.Speed += knock;
            if (Board(e.Who) is RoadTarget t && t.On != 0) Find?.Invoke(t.On)?.Shakes(knock);
            bool block = e.Size > 0;
            int over = Level(ground, Over, 3);
            Mark(Bow, b.At.x, b.At.y, block ? 92 + 8 * Mathf.Min(3, e.Size) : 52, .24f, over);
            if (!block) { Sfx.Once("tok", Random.Range(1.25f, 1.4f), .06f); return; }
            // (A whole volley comes in less than a second: a ring for every third of them, each tone a little higher.)
            if (time - b.Rang > .13f)
            {
                b.Rang = time;
                Raise(PaperShape.Wave, ground.x, ground.y + 4, (float)e.Amount + 24, SkyInk, .34f, MaskClimbScreen.CutOrder + 1, 7, more: new Vector4(.24f, 0), up: 0, down: 0, flat: Low);
                Glow(ground, Light(Bow), 1, 340, .32f, 110);
                GameRoot.I.Kick(2.2f * (way.x < 0 ? -1 : 1), 1.4f);
            }
            Shed(b.At.x, b.At.y, 1, 200, 420, Feathers, Form.Feather, .9f, Mathf.Max(0, ground.y - b.At.y - 40));
            if (time - ticked > .6f) ticks = 0;
            ticked = time;
            Sfx.Once("tok", Mathf.Min(1.9f, 1.05f + .055f * ticks++), .035f);
            Sfx.Once("hit", Random.Range(1, 1.2f), .06f);
        }

        void Sticks(Pinboard b, float turn)
        {
            SpriteRenderer a;
            if (b.Darts.Count >= MostDarts) { a = b.Darts[0].shaft; b.Darts.RemoveAt(0); }
            else a = Shaft();
            if (a == null) return;
            // (Round and round, each farther out than the one before: they never lie on one another.)
            float round = (b.Darts.Count + ticks) * 2.4f, far = DartsIn * Mathf.Sqrt(((b.Darts.Count + ticks) % MostDarts + .5f) / MostDarts);
            b.Darts.Add((a, new Vector2(Mathf.Cos(round), Mathf.Sin(round)) * far, turn));
        }

        /// <summary>It is over with it: used up by his arrows it breaks to pieces, else it comes off.</summary>
        public void Unpinned(RoadEvent e)
        {
            if (!pinboards.TryGetValue(e.Who, out var b)) return;
            pinboards.Remove(e.Who);
            bool breaks = e.Amount > 0;
            var ground = Lies(e.X, e.Z);
            foreach (var (shaft, spot, _) in b.Darts)
            {
                if (shaft == null) continue;
                var p = Design.FromWorld(shaft.transform.position);
                Loosen(shaft, p, breaks ? new Vector2(spot.x, spot.y - .2f) * Random.Range(1500f, 2300f) : new Vector2(Random.Range(-60f, 60f), -80), Random.Range(-700f, 700f), breaks ? .45f : .3f);
            }
            b.Darts.Clear();
            if (!breaks)
            {
                if (b.R != null) Flutters(b.R, b.At, b.Turn, b.Wide, ground.y);
                return;
            }
            if (b.R != null) Stow(b.R); else broke.Add(e.Who);
            int over = Level(ground, Over, 4);
            Raise(PaperShape.Pow, b.At.x, b.At.y, b.Wide * 1.25f, PinkInk, .30f, over, 9, Random.Range(0, 60f), more: new Vector4(.25f, .5f), down: 0);
            Shed(b.At.x, b.At.y, 10, 260, 520, BoardBits, Form.Chip, 1.1f, Mathf.Max(0, ground.y - b.At.y - 40));
            Sfx.Play("snap", .9f);
            Sfx.Once("shatter", .8f, .05f);
            GameRoot.I.Kick(4, 3);
        }
        static readonly long[] BoardBits = { 0xf6e6c4, 0xef3d8f, 0x3b2a44, 0xf6e6c4 };

        void StepBoards(float dt)
        {
            if (pinboards.Count == 0) { broke.Clear(); return; }
            gone.Clear();
            foreach (var kv in pinboards)
            {
                var b = kv.Value;
                var t = Board(b.Id);
                if (t == null) { gone.Add(kv.Key); continue; }
                b.Age += dt;
                if (b.R != null) Falls(b, t, dt);
                float rad = b.Turn * Mathf.Deg2Rad, c = Mathf.Cos(rad), s = Mathf.Sin(rad);
                for (int i = 0; i < b.Darts.Count; i++)
                {
                    var (a, spot, turn) = b.Darts[i];
                    if (a == null) continue;
                    a.transform.position = Design.World(b.At.x + (spot.x * c + spot.y * s) * b.Wide, b.At.y + (spot.y * c - spot.x * s) * b.Wide);
                    a.transform.localRotation = Quaternion.Euler(0, 0, turn + b.Turn * .6f);
                    a.transform.localScale = Vector3.one * .92f;
                    a.sortingOrder = b.Order + 1 + i;
                }
            }
            // (Gone without a word, as at the end of a fight.)
            foreach (int id in gone)
            {
                var b = pinboards[id];
                foreach (var (shaft, _, _) in b.Darts) if (shaft != null) Spare(shaft);
                Stow(b.R);
                pinboards.Remove(id);
            }
        }

        /// <summary>Its wearer is down: it drops, bounces once and stands on its edge, leaning a little.</summary>
        void Falls(Pinboard b, RoadTarget t, float dt)
        {
            var ground = Lies(t.X, t.Z);
            b.Wide = Mathf.MoveTowards(b.Wide, Mathf.Max(StandWide, b.Wide), dt * 220);
            float rest = ground.y - b.Wide * .47f;
            if (!b.Down)
            {
                b.Falls += 2100 * dt;
                b.At.y += b.Falls * dt;
                b.Turn = Mathf.Lerp(0, b.Turn, Mathf.Exp(-dt * 9));
                if (b.At.y >= rest)
                {
                    b.At.y = rest;
                    if (b.Falls > 260) { b.Falls *= -.32f; b.Tilt.Speed += 240; Dust(ground.x, ground.y, 4); Sfx.Once("thud", 1.3f, .05f); }
                    else b.Down = true;
                }
            }
            else b.At.y = rest;
            b.At.x = Mathf.Lerp(ground.x, b.At.x, Mathf.Exp(-dt * 16));
            b.Order = Design.Depth(ground.y) + 3;
            // At the end it wobbles: soon it is gone.
            float left = (float)(t.Time - t.T), shakes = left < .6f ? 5 * Mathf.Sin(time * 40) * (1 - Mathf.Max(0, left) / .6f) : 0, turn = b.Turn + b.Tilt.Step(dt, 6, 22, .2f) + shakes;
            b.R.enabled = true;
            Fit(b.R, b.At, turn, b.Wide, b.Wide);
            b.R.sortingOrder = b.Order;
        }
    }
}
