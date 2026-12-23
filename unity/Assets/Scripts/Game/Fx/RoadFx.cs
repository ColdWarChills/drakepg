using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// What the heroes do on the road (2026-12-23), in cut paper (PaperStack) and light (PaperLight). Each has one picture and it
    /// only grows with two and three joined: the ground breaks up before Stone, Fire's ball bursts, Ranger's arrows go through
    /// all of them. It reads the rules' lists and events, it decides nothing.
    /// </summary>
    internal sealed class RoadFx
    {
        const int Bow = 0, Fire = 1, Stone = 6;
        /// <summary>Over the monsters, under the masks; just behind the masks; before them.</summary>
        const int Over = 20902, Behind = RoadHero.Top - 24, Before = RoadHero.Top + 26;

        readonly Transform world;
        readonly RoadFight fight;
        readonly PaperStack cuts;
        float time;
        /// <summary>How many monsters fly through the air right now.</summary>
        public int Flung;

        public RoadFx(Transform world, RoadFight fight)
        {
            this.world = world;
            this.fight = fight;
            if (PaperStack.Ready) cuts = new PaperStack(world);
        }

        // --- Putting a piece on the stage ---

        static Color[] Ream(int kind) => MaskClimbScreen.Ream(kind);
        static Color Light(int kind) => MaskClimbScreen.Light(kind);

        CutPiece Raise(PaperShape shape, float x, float y, float size, Color[] inks, float life, int order, float count = 9, float turn = 0, float wait = 0,
            float thick = 3, Vector4 more = default, float up = .06f, float down = .2f, float flat = 1, float glow = 0)
        {
            var g = inks[Mathf.Min(2, inks.Length - 1)];
            var p = new CutPiece
            {
                Shape = shape, At = new Vector2(x, y), Size = size, Count = count, Turn = turn, Life = life, Wait = wait, Up = up, Down = down, Inks = inks,
                Sheets = inks.Length, Thick = thick, More = more, Order = order, Flat = flat, Glow = new Color(g.r, g.g, g.b, glow)
            };
            return cuts != null ? cuts.Add(p) : p;
        }

        /// <summary>A hole cut into the road, the light of this mask coming up through it.</summary>
        CutPiece CutIn(PaperShape shape, Vector2 at, float size, int kind, float life, float count = 6, float turn = 0, float up = .07f, float down = .3f, float thick = 4,
            Vector4 more = default)
        {
            var light = Light(kind);
            var look = PaperField.Wood;
            var inks = new[] { Design.Hex(look.Edge), Color.Lerp(Design.Hex(look.Deep[3]), light, .45f), Color.Lerp(Design.Hex(look.Deep[0]), light, .30f) };
            light.a = 1;
            var p = new CutPiece
            {
                Shape = shape, At = at, Size = size, Count = count, Turn = turn, Life = life, Up = up, Down = down, Inks = inks, Sheets = 3, Thick = thick, More = more,
                Order = MaskClimbScreen.CutOrder, Flat = PaperLight.Squash, Glow = light
            };
            return cuts != null ? cuts.Add(p) : p;
        }

        /// <summary>Burnt down to coals, not through (PaperStack.shader).</summary>
        static readonly Vector4 Coals = new Vector4(0, 0, 0, 1);

        void FlameAt(Vector2 at, float high, float wait, float life) =>
            Raise(PaperShape.Flame, at.x, at.y, high, Ream(Fire), life, Design.Depth(at.y) + 2, wait: wait, thick: 2.6f, up: .09f, down: life * .5f);

        // Stone breaks out of the road, as pale as his face; what a body stirs up is the road's own colour.
        static Color[] spike, dustInk;
        static Color[] Spike => spike ??= MaskClimbScreen.Sheets(new long[] { 0xfff4dc, 0x7d6a55, 0xcdb892, 0xf3e6c6 }, 1);
        static Color[] DustInk => dustInk ??= MaskClimbScreen.Sheets(new long[] { 0x8f5638, 0xac7040, 0xd09a54, 0xf8ce80 }, 1);
        // Stone's own pale card: the outer sheet is what shows round his mask.
        static Color[] rock;
        static Color[] Rock => rock ??= MaskClimbScreen.Sheets(new long[] { 0xf4ecd8, 0xcfc6b2, 0xa39a88, 0xf4ecd8 }, .4f);

        /// <summary>The floor gives under a blow: `size` 1 to 3, and at three the whole road moves and the mask's light runs along it.</summary>
        void Shock(Vector2 at, int kind, int size)
        {
            PaperLight.Press(at, -1.4f - .4f * size, 90 + 45 * size, .45f + .12f * size);
            PaperLight.Ripple(at, .8f + .7f * size, size == 3 ? 1300 : 240 + 90 * size, 40 + 30 * size, .5f + .2f * size, 30);
            PaperLight.Flash(at, Light(kind), .8f + .25f * size, 220 + 120 * size, .4f + .12f * size, 80);
            if (size == 3) PaperLight.RunOut(at, Light(kind), 1.15f, 1500, 300, 1, 40);
        }

        /// <summary>A puff of torn paper where a foot or a body comes down.</summary>
        public void Dust(float x, float y, int amount)
        {
            Raise(PaperShape.Burst, x, y - 4, 20 + 9 * amount, DustInk, .3f + .02f * amount, Design.Depth(y) + 1, 7 + amount, Random.Range(0, 50f), more: new Vector4(1, .36f), thick: 2, flat: .5f);
            if (amount >= 3) PaperLight.Ripple(new Vector2(x, y), .22f * amount, 60 + 40 * amount, 26 + 6 * amount, .4f, 8);
        }

        // --- What happens ---

        /// <summary>A hero strikes by himself.</summary>
        public void Blow(RoadHero h, RoadFoe at)
        {
            if (h.Of.Kind == Stone)
            {
                var p = at != null ? at.Heart : new Vector2(h.At.x + 90, h.Floor - 50);
                Raise(PaperShape.Star, p.x - 8, p.y, 64, Rock, .2f, Over, turn: Random.Range(0, 45f), thick: 2.2f);
                Sfx.Once("thud", Random.Range(1.05f, 1.2f), .08f);
            }
            else Sfx.Once(h.Of.Kind == Fire ? "burn" : "swish", Random.Range(1.05f, 1.25f), .09f);
        }

        /// <summary>A hero's skill happens.</summary>
        public void Act(RoadHero h, int size)
        {
            var at = new Vector2((float)(h.Of.X + h.Of.Wide), RoadStage.Floor);
            if (h.Of.Kind == Stone)
            {
                // Stone spikes burst out of the road before him, near first and then farther.
                int n = 1 + 2 * size;
                float far = size == 1 ? 150 : size == 2 ? 330 : 600;
                for (int i = 0; i < n; i++)
                {
                    float u = (i + .5f) / n, y = RoadStage.Y(-.9f + i % 2 * .5f);
                    Raise(PaperShape.Crystals, at.x + 20 + far * u, y + 10, (104 + 26 * size) * Random.Range(.85f, 1.15f), Spike, .5f + .12f * size,
                        Design.Depth(RoadStage.Y(-1)) - 4 + i % 2, 4, wait: u * .09f * size, up: .07f, down: .25f);
                }
                Shock(at + new Vector2(60, 0), Stone, size);
                Shed(at.x + 70, at.y - 20, 4 * size, 200 + 60 * size, 460 + 80 * size, Clods, false);
                MaskClimbScreen.BlowSound(Stone, size == 3);
                GameRoot.I.Kick(size, 2 + 2 * size);
            }
            else if (h.Of.Kind == Fire)
            {
                Raise(PaperShape.Burst, h.At.x, h.At.y, 90 + 34 * size, Ream(Fire), .3f, Behind, 8 + 2 * size, Random.Range(0, 60f), more: new Vector4(0, .6f), glow: .7f);
                Sfx.Play(size == 3 ? "charge" : "fireball", size == 3 ? .8f : 1.15f - .12f * size);
            }
            else
            {
                Raise(PaperShape.Star, h.At.x, h.At.y, 110 + 44 * size, Ream(Bow), .3f, Behind, turn: Random.Range(-14f, 14f), thick: 3, glow: .5f);
                Sfx.Play(size == 1 ? "whoosh" : "gust", size == 1 ? 1.15f : size == 2 ? 1 : .85f);
                if (size < 3) return;
                CutIn(PaperShape.Wings, new Vector2(h.At.x, RoadStage.Floor), 330, Bow, 1, up: .16f, down: .4f, thick: 5);
                Shock(new Vector2(h.At.x, RoadStage.Floor), Bow, 3);
                GameRoot.I.Kick(-4, 2);
            }
        }

        /// <summary>A monster is struck.</summary>
        public void Hit(RoadFoe f, RoadEvent e)
        {
            var at = f.Heart;
            bool bow = e.By >= 0 && fight.Heroes[e.By].Kind == Bow;
            if (bow) Raise(PaperShape.Star, at.x, at.y, e.Size > 0 ? 80 : 44, Ream(Bow), .22f, Over + 1, turn: Random.Range(-20f, 20f), thick: 2.2f, glow: e.Size > 0 ? .4f : 0);
            if (e.Size > 0) Sfx.Once("hit", Random.Range(1, 1.2f), .05f); else Sfx.Once("paper_light", Random.Range(.95f, 1.15f), .07f);
        }

        /// <summary>A monster strikes.</summary>
        public void Claw(RoadFoe f, float x)
        {
            Sfx.Once("swish", f.Of.Of.Boss ? .7f : Random.Range(.85f, 1), .1f);
            if (!f.Of.Of.Boss) return;
            Dust(x, RoadStage.Floor, 7);
            Sfx.Play("thud", .7f);
            GameRoot.I.Kick(-6, 6);
        }

        /// <summary>A hero is struck.</summary>
        public void Harm(RoadHero h, double amount)
        {
            Raise(PaperShape.Claws, h.At.x + 14, h.At.y, amount >= 20 ? 130 : 96, MaskClimbScreen.PaperOf(0xff7a5a), .28f, Before + 4, 6, 84, up: .09f, down: 0, thick: 2);
            Sfx.Once("hit", .85f, .09f);
        }

        /// <summary>A shot comes down at `x`.</summary>
        public void Land(RoadLook look, float x, int size)
        {
            var at = new Vector2(x, RoadStage.Floor);
            if (look == RoadLook.Spark)
            {
                Raise(PaperShape.Burst, x, at.y - 46, 58, Ream(Fire), .28f, Over, 9, Random.Range(0, 60f), more: new Vector4(0, .60f), glow: .6f);
                Sfx.Once("burn", 1.3f, .1f);
                return;
            }
            if (look != RoadLook.FireBall) return;
            float hole = size == 1 ? 66 : size == 2 ? 108 : 185, wide = size == 1 ? 160 : size == 2 ? 265 : 450, high = 76 + 32 * size, life = .3f + .1f * size;
            CutIn(PaperShape.Burn, at, hole, Fire, .5f + .28f * size, up: .12f, down: .5f, more: Coals, thick: 3 + size);
            Raise(PaperShape.Burst, at.x, at.y - 40 - 10 * size, wide, Ream(Fire), life, Over, 9 + 3 * size, Random.Range(0, 60f), thick: 2.6f + .8f * size, more: new Vector4(0, .60f), glow: .8f);
            if (size == 3) Raise(PaperShape.Burst, at.x, at.y - 80, 265, Ream(Fire), .46f, Over + 1, 12, wait: .06f, thick: 5, more: new Vector4(0, .55f), glow: .9f);
            float a0 = Random.Range(0, 6.28f);
            int flames = 2 + 3 * size;
            for (int i = 0; i < flames; i++)
            {
                float a = a0 + (i + Random.Range(-.2f, .2f)) * Mathf.PI * 2 / flames;
                FlameAt(at + new Vector2(Mathf.Cos(a) * hole * 1.05f, Mathf.Sin(a) * hole * 1.05f * PaperLight.Squash), high * Random.Range(.72f, 1.16f), i % 3 * .035f, .5f + .14f * size);
            }
            Shock(at, Fire, size);
            Shed(x, at.y - 50, 3 + 5 * size, 160 + 50 * size, 440 + 120 * size, Embers);
            Sfx.Play("explode", 1.28f - .16f * size);
            GameRoot.I.Kick(1 + size, size == 3 ? 11 : 3 * size);
        }

        public void Fell(RoadFoe f)
        {
            Shed(f.Feet.x, f.Heart.y, f.Of.Of.Boss ? 26 : f.Of.Of.Tall < 100 ? 3 : 9, 280, 620, null);
            Sfx.Once(f.Of.Of.Tall < 100 ? "paper_crush" : "crinkle", Random.Range(.9f, 1.1f), .06f);
            if (f.Of.Of.Boss) Shock(f.Feet, Fire, 3);
        }

        // --- What flies ---

        sealed class Flying
        {
            public RoadShot Of;
            public SpriteRenderer Dart;
            public CutPiece Body;
            public PaperLight.Lamp Lamp;
            public Vector2 Last;
        }
        readonly Dictionary<int, Flying> flying = new Dictionary<int, Flying>();
        readonly List<int> gone = new List<int>();

        void StepShots()
        {
            foreach (var s in fight.Shots)
            {
                if (s.Wait > 0) continue;
                if (!flying.TryGetValue(s.Id, out var v)) flying[s.Id] = v = Launch(s);
                var at = Place(s);
                var way = at - v.Last;
                if (way.sqrMagnitude < .01f) way = s.Flat ? Vector2.right : new Vector2((float)(s.X1 - s.X0), -(float)s.High);
                float turn = Mathf.Atan2(-way.y, way.x) * Mathf.Rad2Deg;
                // A skill goes before the masks, what they shoot by themselves behind them.
                int over = s.Size > 0 ? Before : Over - 6;
                if (v.Dart != null)
                {
                    v.Dart.sortingOrder = over + 2;
                    v.Dart.transform.position = Design.World(at.x, at.y);
                    v.Dart.transform.localRotation = Quaternion.Euler(0, 0, turn);
                    MaskClimbScreen.CardOn(v.Dart, at.x, RoadStage.Floor, 2.5f, 4);
                }
                if (v.Body != null)
                {
                    v.Body.At = at;
                    v.Body.Order = over;
                    v.Body.Turn = turn;
                    // The ball is small in his mouth and has its size when it comes down.
                    if (s.Look == RoadLook.FireBall) v.Body.Size = Ball(s.Size) * Mathf.Lerp(.55f, 1, (float)(s.T / s.Time));
                }
                if (v.Lamp != null) v.Lamp.At = new Vector2(at.x, RoadStage.Floor);
                v.Last = at;
            }
            gone.Clear();
            foreach (var kv in flying) if (!fight.Shots.Contains(kv.Value.Of)) gone.Add(kv.Key);
            foreach (int id in gone)
            {
                var v = flying[id];
                flying.Remove(id);
                if (v.Dart != null) Object.Destroy(v.Dart.gameObject);
                v.Body?.Drop(.08f);
                v.Lamp?.Drop();
            }
        }

        static Vector2 Place(RoadShot s) => new Vector2((float)s.X, RoadStage.Floor - (float)s.Y);
        static float Ball(int size) => size == 1 ? 32 : size == 2 ? 58 : 106;

        Flying Launch(RoadShot s)
        {
            var at = Place(s);
            var v = new Flying { Of = s, Last = at };
            void Dart(float scale)
            {
                v.Dart = MaskClimbScreen.DartOf(world, Bow, Over - 4);
                if (v.Dart != null) v.Dart.transform.localScale = new Vector3(scale, scale, 1);
            }
            CutPiece Held(CutPiece p) { p.Held = true; return p; }
            switch (s.Look)
            {
                case RoadLook.Arrow: Dart(.62f); break;
                case RoadLook.LongArrow:
                    Dart(1.1f + .2f * s.Size);
                    v.Body = Held(Raise(PaperShape.Comet, at.x, at.y, 20 + 4 * s.Size, Ream(Bow), 1, Over - 6, 9, thick: 2.6f, glow: .6f));
                    // One light for three arrows.
                    if (s.Wait <= 0 && s.Id % 3 == 0 || s.Size == 1) v.Lamp = PaperLight.Hold(at, Light(Bow), .9f, 260, 70);
                    break;
                case RoadLook.Spark:
                    v.Body = Held(Raise(PaperShape.Comet, at.x, at.y, 13, Ream(Fire), 1, Over - 6, 9, thick: 2, glow: .6f));
                    break;
                default:
                    v.Body = Held(Raise(PaperShape.Comet, at.x, at.y, Ball(s.Size) * .55f, Ream(Fire), 1, Over - 6, 9, thick: 2.4f + .8f * s.Size, glow: .9f));
                    v.Lamp = PaperLight.Hold(at, Light(Fire), .8f + .25f * s.Size, 200 + 90 * s.Size, 90);
                    break;
            }
            return v;
        }

        // --- He holds a skill up until somebody is near: his light burns behind him ---

        readonly Dictionary<int, CutPiece> held = new Dictionary<int, CutPiece>();

        void StepHeld(IEnumerable<RoadHero> heroes)
        {
            foreach (var h in heroes)
            {
                held.TryGetValue(h.Of.Id, out var c);
                if (h.Of.Holds && c == null)
                {
                    c = held[h.Of.Id] = Raise(h.Of.Kind == Fire ? PaperShape.Burst : PaperShape.Star, h.At.x, h.At.y, h.Of.Kind == Stone ? 185 : 150, h.Of.Kind == Stone ? Rock : Ream(h.Of.Kind), 1, Behind, 10,
                        thick: 3, more: h.Of.Kind == Fire ? new Vector4(0, .6f) : default, up: .12f, glow: .8f);
                    c.Held = true;
                }
                if (c == null) continue;
                if (!h.Of.Holds) { c.Drop(.1f); held.Remove(h.Of.Id); continue; }
                c.At = h.At;
                c.Turn = time * 70;
                c.Size = (h.Of.Kind == Stone ? 185 : 150) + 12 * Mathf.Sin(time * 14);
            }
        }

        public void Step(float dt, IEnumerable<RoadHero> heroes)
        {
            time += dt;
            StepShots();
            StepHeld(heroes);
            cuts?.Step(dt);
            StepBits(dt);
        }

        // --- Scraps that fly, fall and settle on the road ---

        sealed class Bit { public SpriteRenderer R; public Vector2 P, V; public float Spin, Angle, Floor, Rest, Size, Seed; public bool Paper, Live; }
        readonly List<Bit> bits = new List<Bit>();
        int nextBit;
        static readonly long[] Shreds = { 0xefe7d2, 0xd9ceb3, 0xb8a888, 0x8fb560 }, Embers = { 0xffd35a, 0xff8a2e, 0xe2401e, 0x5a2a1a }, Clods = { 0xf8ce80, 0xc8894c, 0x8f5638 };

        void Shed(float x, float y, int count, float push, float up, long[] colours, bool paper = true)
        {
            colours ??= Shreds;
            for (int i = 0; i < count; i++)
            {
                Bit b;
                if (bits.Count < 90)
                {
                    var go = new GameObject("bit");
                    go.transform.SetParent(world, false);
                    b = new Bit { R = go.AddComponent<SpriteRenderer>() };
                    b.R.sharedMaterial = Fx.AlphaMaterial;
                    b.R.sprite = Fx.BlockArt("scrap" + bits.Count % 3);
                    Fx.BindTexture(b.R);
                    bits.Add(b);
                }
                else b = bits[nextBit++ % bits.Count];
                b.Paper = paper;
                b.R.color = Design.Hex(colours[Random.Range(0, colours.Length)]);
                b.R.enabled = true;
                b.P = new Vector2(x + Random.Range(-22f, 22f), y + Random.Range(-26f, 26f));
                b.V = new Vector2(push * Random.Range(.1f, 1.1f) + Random.Range(-130f, 90f), -up * Random.Range(.45f, 1.1f));
                b.Spin = Random.Range(-760f, 760f);
                b.Angle = Random.Range(0, 360f);
                b.Floor = RoadStage.Y(Random.Range(-1.2f, 1.4f));
                b.R.sortingOrder = Design.Depth(b.Floor) + 1;
                b.Size = paper ? Random.Range(.5f, .95f) : Random.Range(.4f, .75f);
                b.Seed = Random.Range(0, 10f);
                b.Rest = 0;
                b.Live = true;
            }
        }

        void StepBits(float dt)
        {
            foreach (var b in bits)
            {
                if (!b.Live) continue;
                if (b.Rest > 0)
                {
                    b.Rest += dt;
                    var c = b.R.color;
                    c.a = 1 - Mathf.Clamp01((b.Rest - .8f) / .45f);
                    b.R.color = c;
                    if (c.a <= 0) { b.Live = false; b.R.enabled = false; }
                    continue;
                }
                b.V.y += 1900 * dt;
                if (b.Paper && b.V.y > 0)
                {
                    // Paper catches the air on the way down.
                    b.V.x *= 1 - Mathf.Min(.9f, 2.2f * dt);
                    b.V.y = Mathf.Min(b.V.y, 520);
                    b.P.x += Mathf.Sin(b.Seed + b.P.y * .05f) * 70 * dt;
                }
                b.P += b.V * dt;
                b.Angle += b.Spin * dt;
                if (b.P.y >= b.Floor)
                {
                    b.P.y = b.Floor;
                    if (b.V.y < 170) { b.Rest = .001f; b.Spin = 0; }
                    else { b.V = new Vector2(b.V.x * .62f, -b.V.y * (b.Paper ? .3f : .42f)); b.Spin *= -.5f; }
                }
                b.R.transform.position = Design.World(b.P.x, b.P.y);
                b.R.transform.localRotation = Quaternion.Euler(0, 0, b.Angle);
                b.R.transform.localScale = new Vector3(b.Size, b.Size * (b.Rest > 0 ? .45f : 1), 1);
            }
        }
    }
}
