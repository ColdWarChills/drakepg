using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// What the heroes do on the road (2026-12-23), in cut paper (PaperStack) and light (PaperLight). Each has one picture and it
    /// only grows with two and three joined: a wall breaks out of the road before Stone, Fire's ball bursts and who dies in it
    /// bursts after it, Ranger's arrows go into the biggest one. A round block is another picture each: the great wall, Fire's sun,
    /// Ranger's great arrow. A ring that closes round a monster says when its heavy blow falls. It reads the rules' lists and
    /// events, it decides nothing. The ones he takes in and the other weapons: RoadFxSkills.cs.
    /// </summary>
    internal sealed partial class RoadFx
    {
        const int Bow = 0, Fire = 1, Stone = 6;
        /// <summary>Over the monsters, under the masks; just behind the masks; before them.</summary>
        const int Over = 20902, Behind = RoadHero.Top - 24, Before = RoadHero.Top + 26;

        readonly Transform world;
        readonly RoadFight fight;
        readonly PaperStack cuts;
        // The place they are in: its road's sheets, and what flies out of it.
        readonly FieldLook look;
        readonly Color[] dustInk, earth;
        readonly long[] clods;
        float time;
        /// <summary>How many monsters fly through the air right now.</summary>
        public int Flung;
        // Bursts in this frame: they shake the picture once, together.
        int bursts;

        public RoadFx(Transform world, RoadFight fight, FieldLook look)
        {
            this.world = world;
            this.fight = fight;
            this.look = look;
            dustInk = MaskClimbScreen.Sheets(new[] { look.Deep[3], look.Deep[2], look.Deep[1], look.Deep[0] }, 1);
            earth = MaskClimbScreen.Sheets(new[] { look.Edge, look.Deep[4], look.Deep[2], look.Deep[0] }, 1);
            clods = new[] { look.Deep[0], look.Road, look.Deep[3] };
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
            Vector4 more = default) => CutIn(shape, at, size, Light(kind), life, count, turn, up, down, thick, more);

        CutPiece CutIn(PaperShape shape, Vector2 at, float size, Color light, float life, float count, float turn, float up, float down, float thick, Vector4 more)
        {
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
        static Color[] spike;
        static Color[] Spike => spike ??= MaskClimbScreen.Sheets(new long[] { 0xfff4dc, 0x7d6a55, 0xcdb892, 0xf3e6c6 }, 1);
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

        /// <summary>A low cloud of the road's own paper where a foot or a body comes down.</summary>
        public void Dust(float x, float y, int amount)
        {
            float size = 24 + 8 * amount;
            Raise(PaperShape.Cloud, x, y + 6 - .1f * size, size, dustInk, .3f + .02f * amount, Design.Depth(y) + 1, thick: 2, flat: .62f);
            if (amount >= 3) PaperLight.Ripple(new Vector2(x, y), .22f * amount, 60 + 40 * amount, 26 + 6 * amount, .4f, 8);
        }

        // --- What happens ---

        /// <summary>A hero strikes by himself.</summary>
        public void Blow(RoadHero h, RoadFoe at)
        {
            if (h.Of.Kind == Stone || h.Of.Kind == Ram)
            {
                var p = at != null ? at.Heart : h.Bodied ? h.Lands(0) : new Vector2(h.At.x + 90, h.Floor - 50);
                Raise(PaperShape.Star, p.x - 8, p.y, 64, h.Of.Kind == Ram ? Horn : Rock, .2f, Over, turn: Random.Range(0, 45f), thick: 2.2f);
                Sfx.Once("thud", Random.Range(1.05f, 1.2f), .08f);
            }
            else Sfx.Once(h.Of.Kind == Fire ? "burn" : "swish", Random.Range(1.05f, 1.25f), .09f);
        }

        /// <summary>A hero's skill happens. `off`: px from the one in front to the nearest of them.</summary>
        public void Act(RoadHero h, int size, float off)
        {
            Picked(h, size);
            var at = new Vector2((float)(h.Of.X + h.Of.Wide), RoadStage.Floor);
            if (h.Of.Kind == Ram || h.Of.Kind == Thorn || h.Of.Kind == Frost)
            {
                if (fight.Front != null) at.x = (float)(fight.Front.X + fight.Front.Wide);
                Taken(h, size, at + new Vector2(off, 0));
                return;
            }
            if (size == RoadFight.Round) { Own(h, at); return; }
            if (h.Of.Kind == Stone)
            {
                // The wall itself is StepWall's; this is the road that breaks where it comes up.
                Shock(at + new Vector2(50, 0), Stone, size);
                Shed(at.x + 60, at.y - 20, 4 + 4 * size, 220 + 60 * size, 460 + 80 * size, clods, false);
                MaskClimbScreen.BlowSound(Stone, size == 3);
                GameRoot.I.Kick(size, 2 + 2 * size);
                if (h.Of.Arm != 1) return;
                PaperLight.Flash(at + new Vector2(150, 0), Light(Lightning), 1 + .3f * size, 300 + 120 * size, .35f, 110);
                Sfx.Play("zap", 1.25f - .12f * size);
            }
            else if (h.Of.Kind == Fire && h.Of.Arm == 1) Lit(h, size, at);
            else if (h.Of.Kind == Fire)
            {
                var p = h.Lands(size);
                Raise(PaperShape.Burst, p.x, p.y, 90 + 34 * size, Ream(Fire), .3f, Behind, 8 + 2 * size, Random.Range(0, 60f), more: new Vector4(0, .6f), glow: .7f);
                Sfx.Play(size == 3 ? "charge" : "fireball", size == 3 ? .8f : 1.15f - .12f * size);
            }
            else
            {
                var p = h.Lands(size);
                Raise(PaperShape.Star, p.x, p.y, 110 + 44 * size, Ream(Bow), .3f, Behind, turn: Random.Range(-14f, 14f), thick: 3, glow: .5f);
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
            var who = e.By >= 0 ? fight.Heroes[e.By] : null;
            if (who != null && (who.Kind == Ram || who.Kind == Thorn || who.Kind == Frost)) { Taken(f, e, who.Kind); return; }
            bool bow = who != null && who.Kind == Bow;
            if (e.Size == RoadFight.Round)
            {
                if (bow) Pierced(at); else FlameAt(f.Feet + new Vector2(0, 4), Mathf.Clamp(f.Tall * .8f, 90, 230), Random.Range(0, .08f), .8f);
                Sfx.Once("hit", .9f, .05f);
                return;
            }
            bool stone = who != null && who.Kind == Stone;
            bool rolled = stone && e.Size == 3 && Rolled(e.By);
            if (stone && who.Arm == 1 && e.Size > 0 && !rolled) { Jump(at, e.Size); Sfx.Once("hit", Random.Range(1.1f, 1.3f), .04f); return; }
            if (bow) Raise(PaperShape.Star, at.x, at.y, e.Size == 0 ? 44 : who.Pick == 2 && who.Arm == 0 ? 70 : 104, Ream(Bow), .22f, Over + 1, turn: Random.Range(-20f, 20f), thick: 2.2f, glow: e.Size > 0 ? .5f : 0);
            else if (rolled && f.Of.Down) Shed(at.x, at.y, 3, 220, 420, Rubble, false);
            else if (stone && e.Size > 0) Raise(PaperShape.Star, at.x - 14, at.y, 92 + 18 * Mathf.Min(3, e.Size), Rock, .24f, Over + 1, turn: Random.Range(0, 45f), thick: 2.6f);
            if (e.Size > 0) Sfx.Once("hit", Random.Range(1, 1.2f), .05f); else Sfx.Once("paper_light", Random.Range(.95f, 1.15f), .07f);
        }

        /// <summary>A small flame at the feet of one that burns.</summary>
        public void Lick(Vector2 feet, float tall) => FlameAt(feet + new Vector2(0, 4), Mathf.Clamp(tall * .95f, 80, 230), 0, .55f);

        /// <summary>One that died in Fire's skill bursts at `x` and burns the ones beside it; every one of a chain a tone higher.</summary>
        public void Pop(float x, int link)
        {
            var at = new Vector2(x, RoadStage.Floor);
            Raise(PaperShape.Burst, x, at.y - 52, 178, Ream(Fire), .3f, Over + 1, 10, Random.Range(0, 60f), thick: 3, more: new Vector4(0, .58f), up: .04f, glow: .9f);
            PaperLight.Flash(at, Light(Fire), .9f, 230, .3f, 80);
            Shed(x, at.y - 60, 5, 220, 640, Embers);
            Sfx.Once("explode", Mathf.Min(2, 1.25f + .09f * link), .025f);
            bursts++;
        }

        /// <summary>A big one goes up in Fire's skill.</summary>
        public void Blast(RoadFoe f)
        {
            var at = f.Heart;
            float wide = Mathf.Clamp(f.Tall * 1.5f, 200, 330);
            Raise(PaperShape.Burst, at.x, at.y, wide, Ream(Fire), .36f, Over + 1, 13, Random.Range(0, 60f), thick: 4, more: new Vector4(0, .58f), up: .04f, glow: 1);
            PaperLight.Flash(f.Feet, Light(Fire), 1.2f, 360, .4f, 100);
            Shed(at.x, at.y, 14, 320, 700, Embers);
            Sfx.Once("explode", 1.05f, .04f);
            bursts += 2;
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
            if (look == RoadLook.Seed) return;
            if (look == RoadLook.Sun) { Sunk(at); return; }
            if (look == RoadLook.Spike || look == RoadLook.RainArrow) { LandPick(look, at, size); return; }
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

        /// <summary>One of them is out: it goes up in scraps, a big one shakes the picture.</summary>
        public void Fell(RoadFoe f, int size)
        {
            bool boss = f.Of.Of.Boss, small = f.Of.Of.Tall < 100;
            Shed(f.Feet.x, f.Heart.y, boss ? 34 : small ? size > 0 ? 5 : 3 : 14, 300 + 60 * Mathf.Min(3, size), 640 + 60 * Mathf.Min(3, size), null);
            Sfx.Once(small ? "paper_crush" : "crinkle", Random.Range(.9f, 1.1f), .04f);
            if (boss) Shock(f.Feet, Fire, 3);
            else if (!small) { GameRoot.I.Kick(4, 5); Dust(f.Feet.x, f.Feet.y, 6); }
        }

        // --- What flies ---

        sealed class Flying
        {
            public RoadShot Of;
            public SpriteRenderer Dart;
            public CutPiece Body;
            public PaperLight.Lamp Lamp;
            /// <summary>How far from its way its picture starts: at the flame, at the bow.</summary>
            public Vector2 Last, Off;
            /// <summary>The cut a bolt leaves along the road.</summary>
            public CutPiece Track;
            /// <summary>An arrow of the rain (RoadFxPicks.cs): how far out in their fan (0 to 1), where it set out, how long it was under way a frame
            /// ago, whether it goes straight on to another one.</summary>
            public float Beside;
            public Vector2 From;
            public double Was = -1;
            public bool Straight;
        }
        readonly Dictionary<int, Flying> flying = new Dictionary<int, Flying>();
        readonly List<int> gone = new List<int>();

        void StepShots(IEnumerable<RoadHero> heroes)
        {
            foreach (var s in fight.Shots)
            {
                if (s.Wait > 0) continue;
                if (!flying.TryGetValue(s.Id, out var v)) flying[s.Id] = v = Launch(s, heroes);
                var at = Way(v, s);
                var way = at - v.Last;
                if (way.sqrMagnitude < .01f) way = s.High <= 0 ? Vector2.right : new Vector2((float)(s.X1 - s.X0), -(float)s.High);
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
                    // The ball is small in his mouth and has its size when it comes down; the sun turns as it grows.
                    if (s.Look == RoadLook.FireBall) v.Body.Size = Ball(s.Size) * Mathf.Lerp(.55f, 1, (float)(s.T / s.Time));
                    else if (s.Look == RoadLook.Sun)
                    {
                        v.Body.Size = Mathf.Lerp(90, 170 + 13 * Mathf.Min(12, crowd), (float)(s.T / s.Time));
                        v.Body.Turn = time * 130;
                        // Whole until it is down: past that age a burst gets its hole.
                        v.Body.Age = Mathf.Min(v.Body.Age, .28f);
                    }
                }
                if (v.Lamp != null) v.Lamp.At = new Vector2(at.x, RoadStage.Floor);
                if (v.Track != null) v.Track.More = new Vector4(Mathf.Max(1, at.x - v.Track.At.x), 640, 0, 9999);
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
                v.Track?.Drop(.3f);
            }
        }

        static Vector2 Place(RoadShot s) => new Vector2((float)s.X, RoadStage.Floor - (float)s.Y);
        /// <summary>1 as it leaves the weapon, 0 once it is on its way.</summary>
        static float Leaving(RoadShot s) { float u = 1 - Mathf.Clamp01((float)(s.T / s.Time)); return u * u; }
        static float Ball(int size) => size == 1 ? 32 : size == 2 ? 58 : 106;

        Flying Launch(RoadShot s, IEnumerable<RoadHero> heroes)
        {
            var at = Place(s);
            var v = new Flying { Of = s };
            foreach (var h in heroes)
                if (h.Of.Seat == s.By && h.Bodied)
                    v.Off = h.Weapon - at;
            v.Last = at += v.Off * Leaving(s);
            void Dart(float scale, int kind = Bow)
            {
                v.Dart = MaskClimbScreen.DartOf(world, kind, Over - 4);
                if (v.Dart != null) v.Dart.transform.localScale = new Vector3(scale, scale, 1);
            }
            CutPiece Held(CutPiece p) { p.Held = true; return p; }
            switch (s.Look)
            {
                case RoadLook.Arrow: Dart(.62f); break;
                case RoadLook.Spine: Dart(.56f, Thorn); break;
                case RoadLook.Shard: Dart(.56f, Frost); break;
                case RoadLook.Bolt:
                    Dart(1.45f + .25f * s.Size);
                    v.Body = Held(Raise(PaperShape.Comet, at.x, at.y, 26 + 8 * s.Size, Ream(Bow), 1, Over - 6, 10, thick: 3, glow: .9f));
                    v.Lamp = PaperLight.Hold(at, Light(Bow), 1 + .2f * s.Size, 300 + 60 * s.Size, 80);
                    v.Track = Held(CutIn(PaperShape.Trail, new Vector2(at.x, RoadStage.Floor), 100, Bow, 1, 5 + 2.5f * s.Size, more: new Vector4(1, 640, 0, 9999), up: .03f));
                    break;
                case RoadLook.LongArrow:
                    Dart(1.35f + .1f * s.Size);
                    v.Body = Held(Raise(PaperShape.Comet, at.x, at.y, 26 + 2 * s.Size, Ream(Bow), 1, Over - 6, 9, thick: 2.6f, glow: .7f));
                    // One light for three arrows.
                    if (s.Wait <= 0 && s.Id % 3 == 0 || s.Size == 1) v.Lamp = PaperLight.Hold(at, Light(Bow), .9f, 260, 70);
                    break;
                case RoadLook.GreatArrow:
                    Dart(2.7f);
                    v.Body = Held(Raise(PaperShape.Comet, at.x, at.y, 52, Ream(Bow), 1, Over - 6, 12, thick: 4, glow: 1));
                    v.Lamp = PaperLight.Hold(at, Light(Bow), 1.5f, 480, 90);
                    break;
                case RoadLook.Sun:
                    crowd = 0;
                    foreach (var f in fight.Foes) if (!f.Down && f.X - f.Wide < (fight.Front?.X ?? 0) + RoadFight.View) crowd++;
                    v.Body = Held(Raise(PaperShape.Burst, at.x, at.y, 90, Ream(Fire), 1, Before, 18, thick: 5, more: new Vector4(0, .62f), glow: 1));
                    v.Lamp = PaperLight.Hold(at, Light(Fire), 1.8f, 760, 170);
                    break;
                case RoadLook.Spark:
                    v.Body = Held(Raise(PaperShape.Comet, at.x, at.y, 13, Ream(Fire), 1, Over - 6, 9, thick: 2, glow: .6f));
                    break;
                case RoadLook.Seed: LaunchSeed(v, s); break;
                case RoadLook.Spike: case RoadLook.RainArrow: LaunchPick(v, s, heroes); break;
                default:
                    v.Body = Held(Raise(PaperShape.Comet, at.x, at.y, Ball(s.Size) * .55f, Ream(Fire), 1, Over - 6, 9, thick: 2.4f + .8f * s.Size, glow: .9f));
                    v.Lamp = PaperLight.Hold(at, Light(Fire), .8f + .25f * s.Size, 200 + 90 * s.Size, 90);
                    break;
            }
            return v;
        }

        // --- The round blocks: Stone's wall, Fire's sun, Ranger's great arrow ---

        /// <summary>How many the sun in the air shines on: it is the bigger for it.</summary>
        int crowd;

        void Own(RoadHero h, Vector2 at)
        {
            if (h.Of.Kind == Stone)
            {
                Shock(at + new Vector2(30, 0), Stone, 3);
                Shed(at.x + 40, at.y - 20, 12, 120, 620, clods, false);
                Sfx.Play("quake", .85f);
                Sfx.Play("stamp", .8f);
                GameRoot.I.Kick(0, 9);
            }
            else if (h.Of.Kind == Fire)
            {
                var p = h.Lands(3);
                Raise(PaperShape.Burst, p.x, p.y, 230, Ream(Fire), .42f, Behind, 16, Random.Range(0, 60f), more: new Vector4(0, .6f), glow: 1);
                PaperLight.RunOut(new Vector2(h.At.x, RoadStage.Floor), Light(Fire), 1, 1100, 260, .8f, 40);
                Sfx.Play("charge", .7f);
                Sfx.Play("fireball", .8f);
            }
            else
            {
                var p = h.Lands(3);
                Raise(PaperShape.Star, p.x, p.y, 260, Ream(Bow), .4f, Behind, turn: Random.Range(-14f, 14f), thick: 4, glow: .9f);
                CutIn(PaperShape.Wings, new Vector2(h.At.x, RoadStage.Floor), 380, Bow, .9f, up: .1f, down: .4f, thick: 5);
                Sfx.Play("gust", .75f);
                Sfx.Play("whoosh", .8f);
                GameRoot.I.Kick(-9, 1);
            }
        }

        /// <summary>The sun comes down on them.</summary>
        void Sunk(Vector2 at)
        {
            CutIn(PaperShape.Burn, at, 235, Fire, 1.5f, up: .1f, down: .6f, more: Coals, thick: 6);
            Raise(PaperShape.Burst, at.x, at.y - 80, 620, Ream(Fire), .55f, Over, 20, Random.Range(0, 60f), thick: 6, more: new Vector4(0, .60f), glow: 1);
            Raise(PaperShape.Burst, at.x, at.y - 100, 360, Ream(Fire), .55f, Over + 1, 14, wait: .06f, thick: 6, more: new Vector4(0, .55f), glow: 1);
            Shock(at, Fire, 3);
            Shed(at.x, at.y - 60, 24, 380, 820, Embers);
            Sfx.Play("explode", .7f);
            GameRoot.I.Kick(5, 14);
        }

        /// <summary>The great arrow is in.</summary>
        void Pierced(Vector2 at)
        {
            Raise(PaperShape.Star, at.x, at.y, 330, Ream(Bow), .45f, Before + 2, turn: Random.Range(-16f, 16f), thick: 4.5f, glow: .9f);
            Raise(PaperShape.Burst, at.x + 20, at.y, 210, Ream(Bow), .34f, Before + 1, 13, Random.Range(0, 60f), more: new Vector4(0, .5f), glow: .7f);
            var floor = new Vector2(at.x, RoadStage.Floor);
            PaperLight.Flash(floor, Light(Bow), 1.7f, 620, .5f, 130);
            PaperLight.RunOut(floor, Light(Bow), 1, 1000, 240, .7f, 40);
            Shed(at.x, at.y, 12, 420, 520, null);
            Sfx.Play("crit", .8f);
            Sfx.Play("explode", 1.15f);
            GameRoot.I.Kick(13, 3);
        }

        // The wall stands before the one in front: slabs of the road for one, two and three joined, spikes for his round block.
        readonly List<(CutPiece piece, Vector2 off)> wall = new List<(CutPiece, Vector2)>();
        float wallAt, jolt;
        int wallOf;

        /// <summary>The middle of the wall, to write what it held.</summary>
        public Vector2 WallHeart => new Vector2(wallAt - 40, RoadStage.Floor - 276);

        void StepWall(float dt)
        {
            bool stands = fight.Wall > 0 && fight.Front != null;
            float line = fight.Front != null ? (float)(fight.Front.X + fight.Front.Wide) : wallAt;
            if (stands && wall.Count > 0 && fight.WallSize > wallOf) Sink(.06f);
            if (stands && wall.Count == 0)
            {
                wallAt = line;
                wallOf = fight.WallSize;
                void Stand(PaperShape shape, float x, float lane, float size, float count, float wait)
                {
                    var p = Raise(shape, line + x, RoadStage.Y(lane) + 10, size, Spike, 1, Behind + 2 + wall.Count, count, wait: wait, thick: 4, up: .05f);
                    p.Held = true;
                    wall.Add((p, new Vector2(x, 0)));
                }
                if (wallOf >= RoadFight.Round)
                {
                    Stand(PaperShape.Crystals, 34, -1.1f, 228, 5, 0);
                    Stand(PaperShape.Crystals, 6, -.2f, 190, 4, .04f);
                    Stand(PaperShape.Crystals, 58, .3f, 205, 5, .07f);
                    Stand(PaperShape.Crystals, 26, 1.2f, 150, 5, .10f);
                }
                else
                {
                    // One slab that hides nobody, then a taller one before it, then a rampart.
                    if (wallOf == 3) Stand(PaperShape.Slabs, 40, -1.2f, 218, 5, 0);
                    if (wallOf >= 2) Stand(PaperShape.Slabs, 24, -.4f, wallOf == 3 ? 196 : 184, 4, 0);
                    Stand(PaperShape.Slabs, 36, .7f, 146 + 8 * wallOf, 3, wallOf > 1 ? .03f : 0);
                }
            }
            // While none stands its place goes with the one in front: a blow may break on the next one before it is drawn.
            if (wall.Count == 0) { wallAt = line; jolt = 0; return; }
            wallAt = Mathf.Lerp(line, wallAt, Mathf.Exp(-dt * 12));
            jolt = Mathf.Max(0, jolt - dt * 6);
            // A blow drives it back for a moment; before the great one comes down it trembles.
            float shake = wallOf >= RoadFight.Round && fight.Wall < .5 ? Mathf.Sin(time * 70) * 3 : -16 * jolt * Mathf.Cos(jolt * 9);
            foreach (var (p, off) in wall) p.At = new Vector2(wallAt + off.x + shake, p.At.y);
            if (stands) return;
            bool great = wallOf >= RoadFight.Round;
            Sink(great ? .22f : .16f);
            if (!great) return;
            Shed(wallAt + 36, RoadStage.Floor - 90, 14, 160, 260, Rubble, false);
            Sfx.Play("shatter", .9f);
        }

        void Sink(float seconds)
        {
            foreach (var (p, _) in wall) p.Drop(seconds);
            sunk.Clear();
            sunk.AddRange(wall);
            sunkAt = time;
            wall.Clear();
        }

        /// <summary>The wall has held all it could: it bursts.</summary>
        public void Crumbled()
        {
            Shed(wallAt + 36, RoadStage.Floor - 90, 10 + 4 * wallOf, 160, 320, Rubble, false);
            Sfx.Play("shatter", .9f);
        }

        /// <summary>A blow breaks on the wall; `heavy`: a big one's.</summary>
        public void Stopped(bool heavy)
        {
            jolt = heavy ? 1 : Mathf.Max(jolt, .35f);
            Raise(PaperShape.Star, wallAt + (heavy ? 86 : 52) + Random.Range(-8f, 8f), RoadStage.Floor - Random.Range(50f, 120f), heavy ? 106 : 70, Rock, heavy ? .3f : .2f, Before, turn: Random.Range(0, 45f), thick: heavy ? 3.4f : 2.4f);
            Sfx.Once("block", heavy ? .75f : Random.Range(1, 1.15f), .08f);
        }

        // --- The heavy blow of a big one: a ring closes round it, and when it is shut the blow falls ---

        sealed class Ring { public RoadFoe Of; public CutPiece Far, Shut; public int Knocks; }
        readonly Dictionary<int, Ring> rings = new Dictionary<int, Ring>();
        // Pale with a dark edge: the road, the trees and Fire are red already.
        static readonly Color[] RingInk = Inked(0xfff6e2), RingLit = Inked(0xffd24a);
        static Color[] Inked(long c)
        {
            Color dark = Design.Hex(0x1a0f18), pale = Design.Hex(c);
            dark.a = pale.a = 0;
            return new[] { dark, dark, pale };
        }
        /// <summary>The last half second is the moment for Stone's shortest wall: the ring turns gold.</summary>
        const float Now = .5f;
        /// <summary>So many knocks climb while a ring closes, faster and faster; he hears it while he looks at his blocks.</summary>
        const int Ladder = 9;

        static float RingWide(RoadFoe f) => f.Of.Of.Boss ? 205 : Mathf.Clamp((float)f.Of.Of.Tall * .56f, 84, 118);

        /// <summary>A big one draws back.</summary>
        public void Rear(RoadFoe f)
        {
            Sfx.Play("boss_charge", f.Of.Of.Boss ? .85f : 1.25f);
            // It stands out from the crowd round it for as long as its ring closes.
            if (rings.TryGetValue(f.Of.Id, out var old)) { old.Far.Drop(.05f); old.Shut.Drop(.05f); }
            CutPiece Made(float half)
            {
                // A plain ring: a sight without its teeth (PaperStack.shader, Sight).
                var p = Raise(PaperShape.Sight, f.Heart.x, f.Heart.y, RingWide(f), RingInk, 1, Before + 60, 3, thick: 2.5f, more: new Vector4(100000, half, -20, 0), up: .1f);
                p.Held = true;
                return p;
            }
            rings[f.Of.Id] = new Ring { Of = f, Shut = Made(4.4f), Far = Made(f.Of.Of.Boss ? 9.5f : 7.5f) };
        }

        void StepRings()
        {
            gone.Clear();
            foreach (var kv in rings)
            {
                var r = kv.Value;
                var u = r.Of.Of;
                // Or it is no longer there at all: on the heroes' page he has turned to somebody else.
                if (u.Down || !u.Big || u.Struck || !fight.Foes.Contains(u)) { gone.Add(kv.Key); continue; }
                float g = (float)u.Gather, left = (float)(u.Wind * (1 - g)), wide = RingWide(r.Of);
                bool now = left <= Now;
                r.Far.At = r.Shut.At = r.Of.Heart;
                r.Shut.Size = wide;
                r.Far.Size = wide * Mathf.Lerp(2.5f, 1, g);
                r.Far.Inks = r.Shut.Inks = now ? RingLit : RingInk;
                if (r.Knocks < Ladder && g >= 1 - Mathf.Pow(1 - r.Knocks / (float)Ladder, 1.25f))
                {
                    Sfx.Play("ring", (u.Of.Boss ? .62f : .8f) * Mathf.Pow(2, r.Knocks * 1.5f / 12));
                    r.Knocks++;
                }
                // A held piece does not burn down.
                r.Far.Age = r.Shut.Age = Mathf.Min(r.Far.Age, .5f);
            }
            foreach (int id in gone)
            {
                rings[id].Far.Drop(.10f);
                rings[id].Shut.Drop(.10f);
                rings.Remove(id);
            }
        }

        /// <summary>It was struck in the middle of it: the ring flies to pieces, no blow falls. `by`: the mask who did it.</summary>
        public void RingBroken(RoadFoe f, int by)
        {
            var at = f.Heart;
            Raise(PaperShape.Star, at.x, at.y, 250, by == Ram ? Horn : Ream(by), .34f, Before + 7, turn: Random.Range(-16f, 16f), thick: 4, glow: .9f);
            PaperLight.Flash(new Vector2(at.x, RoadStage.Floor), Light(by), 1.3f, 420, .4f, 110);
            Shed(at.x, at.y, 14, 260, 520, RingScraps, false);
            Sfx.Play("shatter", 1.25f);
            GameRoot.I.Kick(8, 3);
        }
        static readonly long[] RingScraps = { 0xfff6e2, 0xffd24a, 0x5a4a52 };

        /// <summary>The wall went up at the right moment: what was in the blow goes back into the one who struck, and off he flies.</summary>
        public void Sent(RoadFoe f)
        {
            var at = f.Heart;
            bool boss = f.Of.Of.Boss;
            Raise(PaperShape.Star, at.x - 20, at.y, boss ? 420 : 300, Rock, .36f, Before + 62, turn: Random.Range(-16f, 16f), thick: 5);
            Raise(PaperShape.Burst, at.x - 10, at.y, boss ? 300 : 210, Spike, .28f, Before + 61, 13, Random.Range(0, 60f), more: new Vector4(0, .5f), thick: 3);
            var floor = new Vector2(at.x, RoadStage.Floor);
            PaperLight.Flash(floor, Light(Stone), 1.6f, 560, .45f, 120);
            PaperLight.RunOut(floor, Light(Stone), 1, 1100, 260, .7f, 40);
            Shed(at.x, at.y, 14, 420, 520, Rubble, false);
            Sfx.Play("crit", .8f);
            Sfx.Play("explode", 1.05f);
            GameRoot.I.Kick(12, 5);
        }

        PaperLight.Lamp dread;
        static readonly Color Red = Design.Hex(0xff2616);

        // The road under all three of them glows red until the giant's falls.
        void StepDread()
        {
            var b = fight.Boss;
            bool on = b != null && !b.Down && b.Big && !b.Struck && fight.Front != null;
            if (!on) { dread?.Drop(.12f); dread = null; return; }
            dread ??= PaperLight.Hold(Vector2.zero, Red, 0, 560, 120);
            float g = (float)b.Gather;
            dread.At = new Vector2((float)fight.Front.X - 130, RoadStage.Floor);
            dread.Power = (.5f + 1.6f * g) * (.78f + .22f * Mathf.Sin(time * (13 + 12 * g)));
        }

        static readonly long[] Rubble = { 0xf4ecd8, 0xcfc6b2, 0xa39a88 };

        /// <summary>It falls: on the wall, or the road breaks up under all of them. The giant's shakes the whole picture.</summary>
        public void Smash(RoadFoe f, float line, bool stopped)
        {
            var at = new Vector2(line + 50, RoadStage.Floor);
            if (f == null || !f.Of.Of.Boss)
            {
                Shock(at, Fire, 1);
                Dust(at.x + 40, at.y, 7);
                Shed(at.x, at.y - 10, 9, 60, 520, clods, false);
                Sfx.Play("quake", 1.1f);
                GameRoot.I.Kick(stopped ? 5 : -7, 7);
                if (stopped)
                {
                    Shed(wallAt + 40, at.y - 120, 8, 200, 360, Rubble, false);
                    return;
                }
                CutIn(PaperShape.Tear, new Vector2(line - 150, RoadStage.Floor + 4), 620, Red, .7f, 15, 0, .06f, .4f, 4, default);
                return;
            }
            Shock(at, Fire, 3);
            Dust(at.x + 110, at.y, 13);
            Dust(at.x + 10, at.y + 6, 9);
            Shed(at.x, at.y - 10, 24, 60, 760, clods, false);
            Sfx.Play("quake", .7f);
            Sfx.Play("explode", .8f);
            GameRoot.I.Kick(-10, 15);
            if (stopped)
            {
                // It bursts behind the wall: the wall and the one who holds it stay to be seen.
                Raise(PaperShape.Star, wallAt + 78, at.y - 104, 182, Rock, .38f, Behind + 1, turn: Random.Range(-14f, 14f), thick: 4);
                Shed(wallAt + 40, at.y - 150, 16, 240, 420, Rubble, false);
                Sfx.Play("block", .65f);
                return;
            }
            // It tears open under all of them, his red light in it.
            CutIn(PaperShape.Tear, new Vector2(line - 150, RoadStage.Floor + 4), 760, Red, 1.1f, 26, 0, .07f, .5f, 6, default);
            int n = 0;
            foreach (var h in fight.Heroes)
                Raise(PaperShape.Crystals, (float)h.X + 10, RoadStage.Y(-.2f + .5f * (n % 2)) + 12, 168, earth, .7f, Before + 2 + n, 5, wait: .05f * n++, thick: 4, up: .07f, down: .3f);
        }

        public void Step(float dt, IEnumerable<RoadHero> heroes)
        {
            time += dt;
            if (bursts > 0)
            {
                float hard = Mathf.Min(3.4f, 1 + .35f * (bursts - 1));
                GameRoot.I.Kick(1.5f * hard, 2.5f * hard);
                bursts = 0;
            }
            StepShots(heroes);
            StepRush();
            StepArms(dt, heroes);
            StepStrays(dt);
            StepCandles();
            StepCold();
            // The next lightning begins at the wall again.
            jumps = 0;
            sky = false;
            StepWall(dt);
            StepDread();
            StepRings();
            StepPicks(dt);
            cuts?.Step(dt);
            StepBits(dt);
        }

        // --- Scraps that fly, fall and settle on the road ---

        sealed class Bit { public SpriteRenderer R; public Vector2 P, V; public float Spin, Angle, Floor, Rest, Size, Seed; public bool Paper, Live; }
        readonly List<Bit> bits = new List<Bit>();
        int nextBit;
        static readonly long[] Shreds = { 0xefe7d2, 0xd9ceb3, 0xb8a888, 0x8fb560 }, Embers = { 0xffd35a, 0xff8a2e, 0xe2401e, 0x5a2a1a };

        void Shed(float x, float y, int count, float push, float up, long[] colours, bool paper = true)
        {
            colours ??= Shreds;
            for (int i = 0; i < count; i++)
            {
                Bit b;
                if (bits.Count < 170)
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
                    c.a = 1 - Mathf.Clamp01((b.Rest - 1.1f) / .5f);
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
