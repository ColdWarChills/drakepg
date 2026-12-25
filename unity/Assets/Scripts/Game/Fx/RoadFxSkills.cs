using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // What the ones he takes in do on the road, and what the other weapon makes of the first three (2026-12-24; their rules:
    // Rules/RoadSkills.cs). One picture each, bigger with two and three joined: Ram storms along behind his horns, his round one is a
    // whole herd; Thorn's roots break out under them and leaves go to the three; Frost's ice stands round each of them. Lightning
    // jumps out of Stone's wall from one to the next, small flames wait on the road, a bolt draws one line through all of them.
    internal sealed partial class RoadFx
    {
        const int Thorn = 3, Lightning = 4, Frost = 5, Ram = 8;
        static readonly long[] Leaves = { 0x9bd85a, 0x62bd4c, 0x4a9e3a }, Splinters = { 0xd2f3ff, 0xa9dcf8, 0x6cc4f2 };

        /// <summary>The skill of one he took in. `at`: where the nearest of them stands, or the edge of the one in front.</summary>
        void Taken(RoadHero h, int size, Vector2 at)
        {
            if (Other(h.Of, size)) Armed(h, size);
            else if (h.Of.Kind == Ram) Storms(h, size);
            else if (h.Of.Kind == Thorn) { if (Around) RootsRound(size); else Roots(size, at); }
            else if (Around) WinterRound(size);
            else Winter(size, at);
        }

        /// <summary>One of them is struck by one he took in.</summary>
        void Taken(RoadFoe f, RoadEvent e, int kind)
        {
            var at = f.Heart;
            int size = Mathf.Min(3, e.Size);
            // One he threw into it: that has its own mark.
            if (kind == Ram && size > 0 && struck == f.Of.Id) { struck = 0; return; }
            if (Armed(f, e, kind)) return;
            if (kind == Ram && size > 0)
            {
                Mark(Ram, at.x, at.y, 56 + 16 * size, .26f, Over + 1);
                Sfx.Once("thud", Random.Range(1.05f, 1.25f), .035f);
                bursts++;
                return;
            }
            if (kind == Thorn && InBed(f, e)) Pricked(f);
            if (size == 0) Mark(kind, at.x, at.y, kind == Ram ? 50 : 36, .22f, Over + 1);
            Sfx.Once(size > 0 ? "hit" : "paper_light", Random.Range(.95f, 1.15f), .06f);
        }

        // --- Ram: out along the road and back; his round one goes through the whole picture ---

        sealed class Rush
        {
            public RoadHero Of;
            public CutPiece Wake;
            public PaperLight.Lamp Lamp;
            public float Last, Dusty;
            public bool Back;
            public readonly List<SpriteRenderer> Herd = new List<SpriteRenderer>();
        }
        Rush rush;

        // Those of the herd who are not running: made with the stage if Ram goes, then only switched on and off.
        readonly Stack<SpriteRenderer> herd = new Stack<SpriteRenderer>();
        SpriteRenderer OneMore()
        {
            var r = new GameObject("herd").AddComponent<SpriteRenderer>();
            r.transform.SetParent(world, false);
            return r;
        }
        /// <summary>He is out of the picture and waits for the next time; RoadHero.Like gives him everything anew.</summary>
        void Rest(SpriteRenderer r)
        {
            r.enabled = false;
            r.sprite = null;
            herd.Push(r);
        }

        void Storms(RoadHero h, int size)
        {
            if (rush != null) EndRush();
            rush = new Rush { Of = h, Last = (float)h.Of.Out };
            int big = Mathf.Min(size, 3);
            Dust(h.At.x - 20 * h.Way, h.Floor, 4 + 2 * big);
            Shed(h.At.x, h.Floor - 14, 2 + 2 * big, -160, 320, clods, Form.Chip);
            if (size == RoadFight.Round)
            {
                // More than six only while the last herd is still running out of the picture.
                for (int i = 0; i < Herds.Length; i++) rush.Herd.Add(herd.Count > 0 ? herd.Pop() : OneMore());
                Shock(new Vector2(h.At.x, Around ? h.Floor : RoadStage.Floor), Ram, 3);
                Sfx.Play("quake", 1);
                Sfx.Play("boss_charge", 1.5f);
            }
            Sfx.Play("dash", 1.2f - .1f * big);
            GameRoot.I.Kick((3 + 2 * big) * h.Way, 2);
        }

        // A herd whose leader was called to something else: it runs on by itself, out of the picture.
        readonly List<(SpriteRenderer of, float left)> strays = new List<(SpriteRenderer, float)>();

        void StepStrays(float dt)
        {
            for (int i = strays.Count - 1; i >= 0; i--)
            {
                var (r, left) = strays[i];
                if (left <= 0 || r == null) { if (r != null) Rest(r); strays.RemoveAt(i); continue; }
                strays[i] = (r, left - dt);
                r.transform.position += new Vector3(2700 * dt / Design.PixelsPerUnit, 0, 0);
            }
        }

        void StepRush()
        {
            if (rush == null) return;
            var h = rush.Of;
            var u = h.Of;
            if (u.Doing != RoadAct.Skill || u.Down) { EndRush(); return; }
            bool own = u.Size >= RoadFight.Round;
            int big = Mathf.Min(u.Size, 3);
            float go = (float)u.Out - rush.Last;
            rush.Last = (float)u.Out;
            // The way he runs on the screen, and the edge of him before which they fall.
            var way = Around ? Toward(u.Turn) : Vector2.right;
            var at = Around ? new Vector2(h.At.x, h.Floor) + way * (float)u.Wide : new Vector2((float)(u.X + u.Wide + u.Out), RoadStage.Floor);
            if (go > 0)
            {
                if (rush.Wake == null)
                {
                    rush.Wake = Raise(PaperShape.Brow, at.x, at.y - 96, 74 + 20 * big, RamInk, 1, Over - 5, up: .05f);
                    rush.Wake.Held = true;
                    rush.Lamp = PaperLight.Hold(at, Light(Ram), .4f + .1f * big, 220 + 70 * big, 90);
                }
                rush.Wake.At = new Vector2(h.At.x, h.At.y + 26) + way * (122 + 16 * big);
                if (Around) rush.Wake.Turn = Points(way);
                rush.Lamp.At = at;
                if ((rush.Dusty += go) > 96 && go < 500)
                {
                    rush.Dusty = 0;
                    if (Around) Dust(at.x - 90 * way.x, at.y - 90 * way.y + Random.Range(-8f, 12f), 4 + big);
                    else Dust(at.x - 90, RoadStage.Y(Random.Range(-.5f, .7f)), 4 + big);
                }
            }
            else if (go < 0 && !own && !rush.Back)
            {
                // As far as he goes: there he stamps, and leaps back.
                rush.Back = true;
                EndWake();
                Mark(Ram, at.x + 10 * way.x, at.y - 60, 92 + 40 * big, .30f + .04f * big, Over);
                Dust(at.x + 60 * way.x, at.y + 6 + 60 * way.y, 4 + 3 * big);
                Shock(at, Ram, big);
                Shed(at.x + 20 * way.x, at.y - 16, 3 + 3 * big, 240, 460, clods, Form.Chip);
                MaskClimbScreen.BlowSound(Ram, big == 3);
                GameRoot.I.Kick((4 + 3 * big) * way.x, 3 + 2 * big);
            }
            // The herd runs before and behind him, and it does not come back. (Attacked from all sides it comes in again on the other side.)
            float shows = own && (u.Out > 0 || Around && u.Out < 0) ? 1 : 0;
            for (int i = 0; i < rush.Herd.Count; i++)
            {
                float lane = Herds[i].y, off = Herds[i].x, floor = Around ? HerdAt(i) : RoadStage.Y(lane);
                h.Like(rush.Herd[i], new Vector2(off, floor - h.Floor), .86f + .06f * lane, Around ? Design.Depth(floor) + i : Over + 8 + i, shows > 0);
            }
        }
        static readonly Vector2[] Herds = { new Vector2(-96, -1.15f), new Vector2(-176, .75f), new Vector2(-268, -.45f), new Vector2(-352, 1.05f), new Vector2(-436, -1), new Vector2(-520, .35f) };

        void EndWake()
        {
            rush.Wake?.Drop(.04f);
            rush.Lamp?.Drop();
            rush.Wake = null;
            rush.Lamp = null;
        }

        void EndRush()
        {
            EndWake();
            foreach (var r in rush.Herd)
            {
                if (r == null) continue;
                if (r.enabled && r.sprite != null) strays.Add((r, Around ? .75f : .6f)); else Rest(r);
            }
            rush = null;
        }

        // --- Thorn: roots out of the road, and leaves for the three ---

        void Roots(int size, Vector2 at)
        {
            bool own = size >= RoadFight.Round;
            int big = Mathf.Min(size, 3), n = 0;
            float far = (float)RoadFight.Far(Thorn, size);
            Lay(PaperShape.Torn, at + new Vector2(far * .5f, 0), far, Rooted, .75f + .15f * big, 7 + 2 * big, 0, .10f, .4f);
            for (float x = 30; x < far; x += own ? 100 : 66, n++)
            {
                float y = RoadStage.Y(n % 3 == 0 ? -.95f : n % 3 == 1 ? .8f : 0) + 8;
                Raise(own ? PaperShape.Bramble : PaperShape.Horns, at.x + x + Random.Range(-9f, 9f), y, (own ? 172 : 82 + 24 * big) * Random.Range(.85f, 1.12f), Thorns, .5f + .13f * big + (own ? .5f : 0),
                    Design.Depth(y) + 3, own ? 5 : 3 + big / 2, wait: .011f * n, up: .11f, down: .24f);
            }
            Glow(at + new Vector2(far * .3f, 0), Light(Thorn), .8f + .25f * big, 260 + 110 * big, .45f + .1f * big, 80);
            Shed(at.x + far * .4f, at.y - 40, 2 + 2 * big, 120, 480, Leaves, Form.Leaf);
            Sfx.Play("rip", 1.2f - .12f * big);
            GameRoot.I.Kick(0, 2 + 2 * big);
        }

        /// <summary>One of the three gets health back: leaves and a green light round him.</summary>
        public void Healed(RoadHero h, int size)
        {
            int big = Mathf.Min(size, 3);
            Glow(new Vector2(h.At.x, h.Floor), Light(Thorn), .7f + .2f * big, 170 + 40 * big, .5f, 100);
            Raise(PaperShape.Wreath, h.At.x, h.At.y + 8, 72 + 12 * big, Thorns, .5f, Under(h), 5 + big, Random.Range(0, 30f), up: .08f, down: 0, line: 3);
            Shed(h.At.x, h.At.y + 10, 1 + big, 0, 420, Leaves, Form.Leaf);
            Sfx.Once("heal", 1.15f - .08f * big, .12f);
        }

        /// <summary>One who had fallen stands again.</summary>
        public void Risen(RoadHero h)
        {
            var at = new Vector2(h.At.x, h.Floor);
            Raise(PaperShape.Horns, at.x, at.y + 8, 132, Thorns, .8f, Design.Depth(at.y) - 2, 6, up: .12f, down: .35f);
            Raise(PaperShape.Wreath, at.x, h.At.y, 130, Thorns, .7f, Under(h), 9, up: .08f, down: 0);
            Glow(at, Light(Thorn), 1.6f, 420, .8f, 120);
            Shed(at.x, at.y - 90, 10, 0, 560, Leaves, Form.Leaf, 1.2f);
            Sfx.Play("heal", .8f);
            Sfx.Play("levelup", 1.1f);
        }

        // --- Frost: they stand in ice ---

        void Winter(int size, Vector2 at)
        {
            bool own = size >= RoadFight.Round;
            int big = Mathf.Min(size, 3), n = 0;
            float far = Mathf.Min(1300, (float)RoadFight.Far(Frost, size));
            Lay(PaperShape.Patch, at + new Vector2(Mathf.Min(380, far * .5f), 4), 150 + 75 * big + (own ? 70 : 0), Frozen, 1 + .3f * big, up: .16f, down: .45f);
            for (float x = 44; x < far; x += 104, n++)
            {
                float y = RoadStage.Y(n % 2 == 0 ? -1.3f : 1.15f) + 8;
                Raise(PaperShape.Spikes, at.x + x + Random.Range(-14f, 14f), y, (52 + 14 * big + (own ? 40 : 0)) * Random.Range(.8f, 1.15f), Ices, .6f + .2f * big, Design.Depth(y) + 3, 3 + n % 2, wait: .016f * n, up: .11f, down: .3f, line: 3.4f);
            }
            Glow(at + new Vector2(far * .3f, 0), Light(Frost), .9f + .25f * big, 280 + 120 * big, .5f + .1f * big, 90);
            Sfx.Play("freeze", 1.25f - .13f * big);
            GameRoot.I.Kick(0, 1 + big);
        }

        // Who stands in ice, by its id, and what stands round it.
        readonly Dictionary<int, (RoadFoe foe, CutPiece ice)> cold = new Dictionary<int, (RoadFoe, CutPiece)>();

        /// <summary>It stands in ice from now on: one sees it through the block.</summary>
        public void Iced(RoadFoe f)
        {
            if (!f.Made || cold.ContainsKey(f.Of.Id)) return;
            var (tall, wide) = Block(f, f.Tall);
            var p = Raise(PaperShape.IceBlock, f.Feet.x, f.Feet.y + 7, tall, Ices, 1, f.Fig.Order + 5, wide, up: .09f, line: 3.2f);
            p.Held = true;
            cold[f.Of.Id] = (f, p);
        }

        /// <summary>A block of ice round all of it, wide enough for its arms; the giant has it up to the chest.</summary>
        static (float tall, float wide) Block(RoadFoe f, float stands) => (stands * (f.Of.Of.Boss ? .8f : 1.14f), Mathf.Max((float)f.Of.Of.Wide * 2, stands * .86f) * 1.18f);

        void StepCold()
        {
            gone.Clear();
            foreach (var kv in cold)
            {
                var (f, p) = kv.Value;
                if (f.Of.Down || f.Of.Ice <= 0 || !f.Made) { gone.Add(kv.Key); continue; }
                // Before it breaks it trembles.
                p.At = f.Feet + new Vector2(f.Of.Ice < .35 ? Mathf.Sin(time * 80) * 2 : 0, 7 - f.Lift);
                p.Order = f.Fig.Order + 5;
                p.Age = Mathf.Min(p.Age, .5f);
                // Out of three raccoons it may be two meanwhile.
                if (f.Of.Of.Coat > 0) (p.Size, p.Count) = Block(f, f.Stands);
            }
            foreach (int id in gone)
            {
                var (f, p) = cold[id];
                p.Drop(.07f);
                bool small = f.Of.Of.Tall < 100;
                if (!f.Of.Down) Shed(p.At.x, p.At.y - p.Size * .4f, small ? 1 : 6, 130, 360, Splinters, Form.Shard, small ? .9f : 1.3f);
                Sfx.Once("shatter", Random.Range(1.35f, 1.6f), .06f);
                cold.Remove(id);
            }
        }

        /// <summary>It breaks to pieces like ice.</summary>
        public void Splinter(RoadFoe f)
        {
            var at = f.Heart;
            bool small = f.Of.Of.Tall < 100;
            // With his first card it is the splinters one sees (Shards).
            bool bursts = false;
            foreach (var h in fight.Heroes) bursts |= h.Kind == Frost && h.Pick == 1;
            if (!bursts && Joined(PaperShape.Shards, Ices, at.x, at.y, small ? 96 : 180, Over + 1) == null)
                Noted(Raise(PaperShape.Shards, at.x, at.y, small ? 96 : 180, Ices, .34f, Over + 1, small ? 5 : 8, Random.Range(0, 60f), up: 0, down: .01f, line: 3));
            Shed(at.x, at.y, small ? 1 : 8, 260, 520, Splinters, Form.Shard, small ? .9f : 1.4f);
            Sfx.Once("shatter", Random.Range(1.1f, 1.35f), .04f);
        }

        // --- Stone's thunder hammer ---

        // Where the lightning is now: it goes from one to the next. Out of the sky when the wall has held a heavy blow.
        Vector2 jumpFrom;
        int jumps;
        bool sky;

        void Jump(Vector2 to, int size)
        {
            if (sky)
            {
                float x = to.x - Random.Range(20f, 130f);
                // From above the upper edge of the view, however far off it is seen.
                Strike(new Vector2(x, Mathf.Min(-60, (Sky?.Invoke() ?? 0) - 40)), to, 21, .012f * jumps);
                if (jumps++ < 7) Lay(PaperShape.Torn, new Vector2(to.x, Around ? to.y + 44 : RoadStage.Floor), 170, Cracked, .7f, 8, Random.Range(-26f, 26f), .04f, .3f);
                return;
            }
            // Out of the wall, there on the side of the first of them.
            var from = Around ? Heart + Vector2.Scale((to - Heart).normalized, new Vector2(WallOut, WallOut * RoadStage.Lean)) - new Vector2(0, 80) : new Vector2(wallAt + 44, RoadStage.Floor - 146);
            Strike(jumps == 0 ? from : jumpFrom, to, 7.5f + 2.5f * size, .02f * jumps);
            jumpFrom = to;
            jumps++;
        }

        void Strike(Vector2 a, Vector2 b, float thick, float wait)
        {
            var d = b - a;
            float len = Mathf.Max(30, d.magnitude);
            Raise(PaperShape.Zigzag, a.x, a.y, len, BoltInk, .26f, Before + 3, thick, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg, wait, new Vector4(Mathf.Clamp(24 / len, .04f, .16f), 0), .03f, .16f);
            if (Joined(PaperShape.Pow, BoltInk, b.x, b.y, 50 + 2.4f * thick, Before + 4) == null)
                Noted(Raise(PaperShape.Pow, b.x, b.y, 50 + 2.4f * thick, BoltInk, .24f, Before + 4, 7, Random.Range(0, 60f), wait + .02f, new Vector4(.35f, .66f), down: 0));
        }

        /// <summary>The wall has held a heavy blow in the right moment: the sky falls on them.</summary>
        public void Thunder()
        {
            sky = true;
            jumps = 0;
            var at = Around ? Out(WallOut, wallTurn) : new Vector2(wallAt + 40, RoadStage.Floor);
            Raise(PaperShape.Pow, at.x, at.y - 130, 210, BoltInk, .36f, Around ? Design.Depth(at.y) + 1 : Behind + 1, 11, Random.Range(0, 60f), more: new Vector4(.35f, .6f), down: 0);
            Glow(Around ? Heart : at + new Vector2(260, 0), Light(Lightning), 2, 800, .55f, 160);
            Sfx.Play("explode", .85f);
            Sfx.Play("zap", .8f);
            GameRoot.I.Kick(6, 12);
        }

        // --- Fire's lantern: small flames that wait ---

        readonly Dictionary<int, CutPiece> candles = new Dictionary<int, CutPiece>();
        readonly HashSet<int> burning = new HashSet<int>();
        PaperLight.Lamp row;

        void StepCandles()
        {
            burning.Clear();
            float from = float.MaxValue, to = float.MinValue, far = 0;
            foreach (var w in fight.Waiting)
            {
                if (w.Wait > 0) continue;
                burning.Add(w.Id);
                from = Mathf.Min(from, (float)w.X);
                to = Mathf.Max(to, (float)w.X);
                if (Around) far = Mathf.Max(far, new Vector2((float)w.X - Heart.x, (float)w.Z).magnitude);
                if (!candles.TryGetValue(w.Id, out var p))
                {
                    float y = (Around ? RoadStage.At(w.X, w.Z).y : RoadStage.Y(w.Lane)) + 3;
                    candles[w.Id] = p = Raise(PaperShape.Tongue, (float)w.X, y, 62, FireInk, 1, Design.Depth(y) + 2, 3, up: .14f);
                    p.Held = true;
                    Sfx.Once("burn", Random.Range(1.3f, 1.6f), .045f);
                }
                // The last half second it goes down.
                p.Size = 62 * Mathf.Lerp(.45f, 1, Mathf.Clamp01((float)w.Left * 2));
            }
            gone.Clear();
            foreach (var kv in candles) if (!burning.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (int id in gone) { candles[id].Drop(.1f); candles.Remove(id); }
            if (burning.Count == 0) { row?.Drop(.3f); row = null; return; }
            row ??= PaperLight.Hold(Vector2.zero, Light(Fire), 0, 200, 70);
            row.At = Around ? Heart : new Vector2((from + to) * .5f, RoadStage.Floor);
            row.Reach = (Around ? far : (to - from) * .5f) + 190;
            row.Power = Mathf.Min(.7f, .3f + .03f * burning.Count);
        }

        /// <summary>One of them has gone up at whoever ran into it.</summary>
        public void Caught(float x, float z, float lane)
        {
            float y = Around ? RoadStage.At(x, z).y : RoadStage.Y(lane);
            FlameAt(new Vector2(x, y + 3), 112, 0, .45f);
            Boom(x, y - 40, 62, .24f, Over + 1, 8);
            Shed(x, Around ? y - 40 : RoadStage.Floor - 40, 1, 120, 420, Embers, Form.Spark);
            Sfx.Once("fireball", Random.Range(1.5f, 1.8f), .05f);
        }

        /// <summary>He swings his lantern: the flames run out along the road.</summary>
        void Lit(RoadHero h, int size, Vector2 at)
        {
            var p = h.Lands(size);
            Boom(p.x, p.y, 50 + 18 * size, .3f, Under(h), 7 + size);
            Glow(Around ? Heart : at + new Vector2(120, 0), Light(Fire), .8f + .1f * size, 300 + 120 * size, .5f);
            Sfx.Play("fireball", 1.35f - .12f * size);
        }
    }
}
