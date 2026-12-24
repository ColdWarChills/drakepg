using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;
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
        static readonly long[] Leaves = { 0xabe576, 0x62bd4c, 0x2f7d2d, 0xeaffbc }, Splinters = { 0xffffff, 0xbde5fb, 0x8cc8ee, 0xe2f6ff };
        // Ram's dust is the ivory of his horns: he may stand beside Fire, and fire is red already.
        static Color[] horn;
        static Color[] Horn => horn ??= MaskClimbScreen.Sheets(new long[] { 0x5a2c16, 0xb9743c, 0xf0c486, 0xfff0d0, 0xffffff }, .15f);
        static Color[] Prickle => MaskClimbScreen.Card(MaskClimbScreen.ThornCard);
        static Color[] Crystal => MaskClimbScreen.Card(MaskClimbScreen.CrystalCard);

        /// <summary>The skill of one he took in. `at`: where the nearest of them stands, or the edge of the one in front.</summary>
        void Taken(RoadHero h, int size, Vector2 at)
        {
            if (Other(h.Of, size)) Armed(h, size);
            else if (h.Of.Kind == Ram) Storms(h, size);
            else if (h.Of.Kind == Thorn) Roots(size, at);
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
                Raise(PaperShape.Crease, at.x, at.y, 74 + 26 * size, Horn, .30f, Over + 1, 14 + 4 * size, thick: 3, more: new Vector4(.26f, 0), up: .04f, glow: .3f);
                Sfx.Once("thud", Random.Range(1.05f, 1.25f), .035f);
                bursts++;
                return;
            }
            if (kind == Thorn && InBed(f, e)) Pricked(f);
            if (size == 0) Raise(PaperShape.Star, at.x, at.y, kind == Ram ? 64 : 46, kind == Ram ? Horn : Ream(kind), .22f, Over + 1, turn: Random.Range(-20f, 20f), thick: 2.2f);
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

        void Storms(RoadHero h, int size)
        {
            if (rush != null) EndRush();
            rush = new Rush { Of = h, Last = (float)h.Of.Out };
            int big = Mathf.Min(size, 3);
            Dust(h.At.x - 20, h.Floor, 4 + 2 * big);
            Shed(h.At.x, h.Floor - 14, 3 + 3 * big, -160, 320, clods, false);
            if (size == RoadFight.Round)
            {
                for (int i = 0; i < 6; i++)
                {
                    var r = new GameObject("herd").AddComponent<SpriteRenderer>();
                    r.transform.SetParent(world, false);
                    rush.Herd.Add(r);
                }
                Shock(new Vector2(h.At.x, RoadStage.Floor), Ram, 3);
                Sfx.Play("quake", 1);
                Sfx.Play("boss_charge", 1.5f);
            }
            Sfx.Play("dash", 1.2f - .1f * big);
            GameRoot.I.Kick(3 + 2 * big, 2);
        }

        // A herd whose leader was called to something else: it runs on by itself, out of the picture.
        readonly List<(SpriteRenderer of, float left)> strays = new List<(SpriteRenderer, float)>();

        void StepStrays(float dt)
        {
            for (int i = strays.Count - 1; i >= 0; i--)
            {
                var (r, left) = strays[i];
                if (left <= 0 || r == null) { if (r != null) Object.Destroy(r.gameObject); strays.RemoveAt(i); continue; }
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
            var at = new Vector2((float)(u.X + u.Wide + u.Out), RoadStage.Floor);
            if (go > 0)
            {
                if (rush.Wake == null)
                {
                    rush.Wake = Raise(PaperShape.Comet, at.x, at.y - 96, 40 + 11 * big, Horn, 1, Over - 5, 9, thick: 3 + .4f * big, up: .05f, glow: .6f);
                    rush.Wake.Held = true;
                    rush.Lamp = PaperLight.Hold(at, Light(Ram), .9f + .25f * big, 260 + 90 * big, 90);
                }
                rush.Wake.At = at + new Vector2(-6, -96);
                rush.Lamp.At = at;
                if ((rush.Dusty += go) > 96) { rush.Dusty = 0; Dust(at.x - 90, RoadStage.Y(Random.Range(-.5f, .7f)), 4 + big); }
            }
            else if (go < 0 && !own && !rush.Back)
            {
                // As far as he goes: there he stamps, and leaps back.
                rush.Back = true;
                EndWake();
                Raise(PaperShape.Crease, at.x + 10, at.y - 60, 120 + 55 * big, Horn, .34f + .05f * big, Over, 18 + 7 * big, thick: 3.4f, more: new Vector4(.24f, 0), glow: .4f);
                Shock(at, Ram, big);
                Shed(at.x + 20, at.y - 16, 4 + 4 * big, 240, 460, clods, false);
                MaskClimbScreen.BlowSound(Ram, big == 3);
                GameRoot.I.Kick(4 + 3 * big, 3 + 2 * big);
            }
            // The herd runs before and behind him, and it does not come back.
            float shows = own && u.Out > 0 ? 1 : 0;
            for (int i = 0; i < rush.Herd.Count; i++)
            {
                float lane = Herds[i].y, off = Herds[i].x, floor = RoadStage.Y(lane);
                h.Like(rush.Herd[i], new Vector2(off, floor - h.Floor), .86f + .06f * lane, Over + 8 + i, shows > 0);
            }
        }
        static readonly Vector2[] Herds = { new Vector2(-96, -1.15f), new Vector2(-176, .75f), new Vector2(-268, -.45f), new Vector2(-352, 1.05f), new Vector2(-436, -1), new Vector2(-520, .35f) };

        void EndWake()
        {
            rush.Wake?.Drop(.12f);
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
                if (r.enabled && r.sprite != null) strays.Add((r, .6f)); else Object.Destroy(r.gameObject);
            }
            rush = null;
        }

        // --- Thorn: roots out of the road, and leaves for the three ---

        void Roots(int size, Vector2 at)
        {
            bool own = size >= RoadFight.Round;
            int big = Mathf.Min(size, 3), n = 0;
            float far = (float)RoadFight.Far(Thorn, size);
            CutIn(PaperShape.Tear, at + new Vector2(far * .5f, 0), far, Thorn, .75f + .15f * big, 8 + 3 * big, 0, .10f, .4f);
            for (float x = 30; x < far; x += own ? 72 : 56, n++)
            {
                float y = RoadStage.Y(n % 3 == 0 ? -.95f : n % 3 == 1 ? .8f : 0) + 8;
                Raise(own ? PaperShape.Briar : PaperShape.Thorns, at.x + x + Random.Range(-9f, 9f), y, (own ? 158 : 82 + 24 * big) * Random.Range(.85f, 1.12f), Prickle, .5f + .13f * big + (own ? .5f : 0),
                    Design.Depth(y) + 3, own ? 5 : 3 + big / 2, wait: .011f * n, thick: 2.6f, up: .11f, down: .24f);
            }
            PaperLight.Flash(at + new Vector2(far * .3f, 0), Light(Thorn), .8f + .25f * big, 260 + 110 * big, .45f + .1f * big, 80);
            if (big == 3) PaperLight.RunOut(at, Light(Thorn), 1.1f, 1300, 280, .9f, 40);
            Sfx.Play("rip", 1.2f - .12f * big);
            GameRoot.I.Kick(0, 2 + 2 * big);
        }

        /// <summary>One of the three gets health back: leaves and a green light round him.</summary>
        public void Healed(RoadHero h, int size)
        {
            int big = Mathf.Min(size, 3);
            PaperLight.Flash(new Vector2(h.At.x, h.Floor), Light(Thorn), .7f + .2f * big, 170 + 40 * big, .5f, 100);
            Raise(PaperShape.Crease, h.At.x, h.At.y + 8, 96 + 20 * big, Ream(Thorn), .5f, Behind, 18 + 4 * big, Random.Range(0, 30f), thick: 2.6f, more: new Vector4(.2f, 0), up: .08f, glow: .4f);
            Shed(h.At.x, h.At.y + 10, 3 + 2 * big, 0, 420, Leaves);
            Sfx.Once("heal", 1.15f - .08f * big, .12f);
        }

        /// <summary>One who had fallen stands again.</summary>
        public void Risen(RoadHero h)
        {
            var at = new Vector2(h.At.x, h.Floor);
            Raise(PaperShape.Thorns, at.x, at.y + 8, 132, Prickle, .8f, Design.Depth(at.y) - 2, 6, thick: 2.8f, up: .12f, down: .35f);
            PaperLight.Flash(at, Light(Thorn), 1.6f, 420, .8f, 120);
            PaperLight.RunOut(at, Light(Thorn), 1.1f, 1200, 260, .9f, 40);
            Shed(at.x, at.y - 90, 14, 0, 560, Leaves);
            Sfx.Play("heal", .8f);
            Sfx.Play("levelup", 1.1f);
        }

        // --- Frost: they stand in ice ---

        void Winter(int size, Vector2 at)
        {
            bool own = size >= RoadFight.Round;
            int big = Mathf.Min(size, 3), n = 0;
            float far = Mathf.Min(1300, (float)RoadFight.Far(Frost, size));
            CutIn(PaperShape.Flake, at + new Vector2(Mathf.Min(380, far * .5f), 0), 120 + 60 * big + (own ? 60 : 0), Frost, 1 + .3f * big, up: .16f, down: .45f, thick: 3.5f);
            for (float x = 44; x < far; x += 104, n++)
            {
                float y = RoadStage.Y(n % 2 == 0 ? -1.3f : 1.15f) + 8;
                Raise(PaperShape.Crystals, at.x + x + Random.Range(-14f, 14f), y, (52 + 14 * big + (own ? 40 : 0)) * Random.Range(.8f, 1.15f), Crystal, .6f + .2f * big, Design.Depth(y) + 3, 3 + n % 2, wait: .016f * n, thick: 2.6f, up: .11f, down: .3f);
            }
            PaperLight.Flash(at + new Vector2(far * .3f, 0), Light(Frost), .9f + .25f * big, 280 + 120 * big, .5f + .1f * big, 90);
            if (big == 3) PaperLight.RunOut(at, Light(Frost), 1.2f, 1400, 300, 1, 40);
            Sfx.Play("freeze", 1.25f - .13f * big);
            GameRoot.I.Kick(0, 1 + big);
        }

        // Who stands in ice, by its id, and what stands round it.
        readonly Dictionary<int, (RoadFoe foe, CutPiece ice)> cold = new Dictionary<int, (RoadFoe, CutPiece)>();

        /// <summary>It stands in ice from now on.</summary>
        public void Iced(RoadFoe f)
        {
            if (!f.Made || cold.ContainsKey(f.Of.Id)) return;
            var p = Raise(PaperShape.Crystals, f.Feet.x, f.Feet.y + 9, Mathf.Clamp(f.Tall * (f.Of.Of.Tall < 100 ? 1.05f : .8f), 62, 270), Crystal, 1, f.Fig.Order + 5, f.Of.Of.Tall < 100 ? 4 : 6, thick: 2.4f, up: .09f);
            p.Held = true;
            cold[f.Of.Id] = (f, p);
        }

        void StepCold()
        {
            gone.Clear();
            foreach (var kv in cold)
            {
                var (f, p) = kv.Value;
                if (f.Of.Down || f.Of.Ice <= 0 || !f.Made) { gone.Add(kv.Key); continue; }
                // Before it breaks it trembles.
                p.At = f.Feet + new Vector2(f.Of.Ice < .35 ? Mathf.Sin(time * 80) * 2 : 0, 9 - f.Lift);
                p.Order = f.Fig.Order + 5;
                p.Age = Mathf.Min(p.Age, .5f);
            }
            foreach (int id in gone)
            {
                var (f, p) = cold[id];
                p.Drop(.07f);
                bool small = f.Of.Of.Tall < 100;
                Shed(p.At.x, p.At.y - p.Size * .4f, small ? 3 : 9, 130, 360, Splinters, false);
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
            if (!bursts) Raise(PaperShape.Star, at.x, at.y, small ? 120 : 230, Ream(Frost), .26f, Over + 1, turn: Random.Range(0, 45f), thick: 3, glow: .5f);
            Shed(at.x, at.y, small ? 6 : 16, 260, 520, Splinters, false);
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
                Strike(new Vector2(x, -60), to, 21, .012f * jumps);
                if (jumps++ < 7) CutIn(PaperShape.Tear, new Vector2(to.x, RoadStage.Floor), 170, Lightning, .7f, 8, Random.Range(-26f, 26f), .04f, .3f);
                return;
            }
            Strike(jumps == 0 ? new Vector2(wallAt + 44, RoadStage.Floor - 146) : jumpFrom, to, 7.5f + 2.5f * size, .02f * jumps);
            jumpFrom = to;
            jumps++;
        }

        void Strike(Vector2 a, Vector2 b, float thick, float wait)
        {
            var d = b - a;
            float len = Mathf.Max(30, d.magnitude);
            Raise(PaperShape.Bolt, a.x, a.y, len, Ream(Lightning), .26f, Before + 3, thick, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg, wait, 3.2f, new Vector4(Mathf.Clamp(24 / len, .04f, .16f), 0), .03f, .16f, glow: 1);
            Raise(PaperShape.Burst, b.x, b.y, 72 + 3.4f * thick, Ream(Lightning), .24f, Before + 4, 8, Random.Range(0, 60f), wait + .02f, 2.6f, new Vector4(0, .74f), .04f, glow: .8f);
        }

        /// <summary>The wall has held a heavy blow in the right moment: the sky falls on them.</summary>
        public void Thunder()
        {
            sky = true;
            jumps = 0;
            var at = new Vector2(wallAt + 40, RoadStage.Floor);
            Raise(PaperShape.Burst, at.x, at.y - 130, 300, Ream(Lightning), .36f, Behind + 1, 14, Random.Range(0, 60f), thick: 4, more: new Vector4(0, .7f), glow: 1);
            PaperLight.Flash(at + new Vector2(260, 0), Light(Lightning), 2.1f, 900, .55f, 160);
            PaperLight.RunOut(at, Light(Lightning), 1.4f, 1600, 320, .8f, 40);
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
            float from = float.MaxValue, to = float.MinValue;
            foreach (var w in fight.Waiting)
            {
                if (w.Wait > 0) continue;
                burning.Add(w.Id);
                from = Mathf.Min(from, (float)w.X);
                to = Mathf.Max(to, (float)w.X);
                if (!candles.TryGetValue(w.Id, out var p))
                {
                    float y = RoadStage.Y(w.Lane) + 3;
                    candles[w.Id] = p = Raise(PaperShape.Flame, (float)w.X, y, 62, Ream(Fire), 1, Design.Depth(y) + 2, thick: 2.2f, up: .14f);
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
            row.At = new Vector2((from + to) * .5f, RoadStage.Floor);
            row.Reach = (to - from) * .5f + 190;
            row.Power = Mathf.Min(1.5f, .7f + .05f * burning.Count);
        }

        /// <summary>One of them has gone up at whoever ran into it.</summary>
        public void Caught(float x, float lane)
        {
            FlameAt(new Vector2(x, RoadStage.Y(lane) + 3), 112, 0, .45f);
            Raise(PaperShape.Burst, x, RoadStage.Y(lane) - 40, 84, Ream(Fire), .24f, Over + 1, 9, Random.Range(0, 60f), thick: 2.6f, more: new Vector4(0, .6f), glow: .7f);
            Shed(x, RoadStage.Floor - 40, 2, 120, 420, Embers);
            Sfx.Once("fireball", Random.Range(1.5f, 1.8f), .05f);
        }

        /// <summary>He swings his lantern: the flames run out along the road.</summary>
        void Lit(RoadHero h, int size, Vector2 at)
        {
            var p = h.Lands(size);
            Raise(PaperShape.Burst, p.x, p.y, 74 + 26 * size, Ream(Fire), .3f, Behind, 8 + 2 * size, Random.Range(0, 60f), more: new Vector4(0, .6f), glow: .7f);
            PaperLight.RunOut(at, Light(Fire), .8f + .1f * size, 300 + 260 * size, 150, .55f, 20);
            Sfx.Play("fireball", 1.35f - .12f * size);
        }
    }
}
