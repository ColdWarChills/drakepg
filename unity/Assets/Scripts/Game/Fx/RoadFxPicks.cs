using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // What the cards of a hero's third level look like on the road (2026-12-24; their rules: Rules/RoadPicks.cs). One picture each, in the
    // hero's own paper, and it says by itself what it does: Stone's block flies back into the row, his wall tears loose and rolls; Ram's
    // horns burn for as long as his next block counts more, whom he fells flies into the big one; who falls frozen bursts into splinters,
    // the ice stays on the road; Thorn's briars stay and prick, health nobody needs flies off as a thorn; Ranger's arrows stay in it until
    // they burst, or come down as rain; Fire holds his second ball ready.
    internal sealed partial class RoadFx
    {
        /// <summary>Shapes only the cards use (PaperStack.shader): splinters of ice, or with More.w 1 a block of the row as a card; ice on the road.</summary>
        const PaperShape Splintered = (PaperShape)18, Sheet = (PaperShape)19;

        static float Soft(float a, float b, float x) => MaskClimbScreen.Smooth(a, b, x);
        CutPiece Hold(CutPiece p) { p.Held = true; return p; }

        /// <summary>A block goes off, or the second one of a pair does.</summary>
        void Picked(RoadHero h, int size)
        {
            if (h.Of.Kind == Ram) { flung = 0; if (h.Of.Pick == 1 && size < RoadFight.Round) Rages(h, size); }
            else if (h.Of.Kind == Fire && h.Of.Pick > 0 && size < RoadFight.Round) Second(h, size);
        }

        void StepPicks(float dt)
        {
            StepHoming(dt);
            StepWheels(dt);
            StepRage(dt);
            StepSheets(dt);
            StepBeds(dt);
            StepQuills(dt);
            StepLoose(dt);
            StepSeconds();
        }

        // --- Stone, "Comes back": the block that stopped the blow is his again ---

        static Color[] slate;
        static Color[] Slate => slate ??= MaskClimbScreen.Sheets(new long[] { 0xfff6e2, 0x6a5746, 0xd9c49c, 0xfbf0d2 }, .2f);
        sealed class Homing { public CutPiece Card, Tail; public SpriteRenderer Face; public Vector2 From, To, Last; public float T; }
        readonly List<Homing> homing = new List<Homing>();
        /// <summary>Seconds it is on its way.</summary>
        public const float HomeIn = .5f;

        /// <summary>It leaves the wall as a card and flies to its place in the row. `to`: where that is, stage px.</summary>
        public void Back(Vector2 to)
        {
            var at = new Vector2(wallAt + 36, RoadStage.Floor - 110);
            var c = new Homing { From = at, To = to, Last = at };
            c.Tail = Hold(Raise(PaperShape.Streamers, at.x, at.y, 200, Rock, 1, Before + 70, 3, 90, thick: 2.4f));
            c.Card = Hold(Raise(Splintered, at.x, at.y, 60, Slate, 1, Before + 72, 46, thick: 3.4f, more: new Vector4(1, 0, 0, 1), up: 0));
            var face = Block();
            if (face != null)
            {
                c.Face = new GameObject("block face").AddComponent<SpriteRenderer>();
                c.Face.transform.SetParent(world, false);
                c.Face.sprite = face;
                c.Face.sharedMaterial = Fx.AlphaMaterial;
                c.Face.sortingOrder = Before + 73;
                Fx.BindTexture(c.Face);
            }
            homing.Add(c);
            Sfx.Play("deal", 1.25f);
        }

        static Sprite block;
        /// <summary>The picture of Stone's block, as the row shows it: without its outermost edge.</summary>
        static Sprite Block()
        {
            if (block != null) return block;
            var art = Art.Get(PaperPiece.Key(Stone, true, true));
            if (art == null) return null;
            var r = art.textureRect;
            block = Sprite.Create(art.texture, new Rect(r.x + r.width * .045f, r.y + r.height * .025f, r.width * .91f, r.height * .95f), new Vector2(.5f, .5f), r.width * .91f, 0, SpriteMeshType.FullRect);
            block.hideFlags = HideFlags.DontSave;
            return block;
        }

        void StepHoming(float dt)
        {
            for (int i = homing.Count - 1; i >= 0; i--)
            {
                var c = homing[i];
                c.T += dt;
                float t = c.T / HomeIn;
                if (t >= 1)
                {
                    c.Card.Kill();
                    c.Tail.Drop(.06f);
                    if (c.Face != null) Object.Destroy(c.Face.gameObject);
                    homing.RemoveAt(i);
                    Sfx.Play("join", 1.1f);
                    continue;
                }
                // Up out of the wall, over once, and down.
                float s = t < .45f ? .42f * (1 - (1 - t / .45f) * (1 - t / .45f)) : .42f + .58f * Mathf.Pow((t - .45f) / .55f, 1.8f), v = 1 - s;
                Vector2 a = c.From + new Vector2(-30, -260), b = new Vector2(c.To.x, Mathf.Min(c.From.y, c.To.y) - 240);
                var at = v * v * v * c.From + 3 * v * v * s * a + 3 * v * s * s * b + s * s * s * c.To;
                float over = Mathf.Cos(Mathf.Clamp01(t / .62f) * 2 * Mathf.PI), grow = Mathf.Lerp(.45f, 1, Mathf.Clamp01(t / .18f)), turn = 10 * Mathf.Sin(t * 5);
                var way = at - c.Last;
                c.Last = at;
                c.Card.At = at;
                // Nearest to us while it turns its face, in the row as big as the others there.
                grow *= 1 + .24f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
                c.Card.Size = 144 * grow;
                c.Card.Count = 110 * grow;
                c.Card.More = new Vector4(over, 0, 0, 1);
                c.Card.Turn = turn;
                c.Tail.At = at;
                if (way.sqrMagnitude > .01f) c.Tail.Turn = Mathf.Atan2(-way.y, way.x) * Mathf.Rad2Deg;
                if (c.Face == null) continue;
                c.Face.enabled = over > .04f;
                // Its picture is one wide: as wide as the card less its edge.
                float wide = 96 * grow / Design.PixelsPerUnit, high = 130 * grow / Design.PixelsPerUnit / c.Face.sprite.bounds.size.y;
                c.Face.transform.position = Design.World(at.x, at.y);
                c.Face.transform.localRotation = Quaternion.Euler(0, 0, turn);
                c.Face.transform.localScale = new Vector3(wide * Mathf.Max(.04f, over), high, 1);
            }
        }

        // --- Stone, "Rolls on": the wall tears loose and rolls down the road ---

        // The pieces of the wall that sank last, and when: if it was one that rolls, it is they that roll.
        readonly List<(CutPiece piece, Vector2 off)> sunk = new List<(CutPiece, Vector2)>();
        float sunkAt = -9;

        static Color[] boulder;
        static Color[] Boulder => boulder ??= MaskClimbScreen.Sheets(new long[] { 0xf6ead0, 0x6b5946, 0xa38d70, 0xcab692, 0xe4d5b2 }, .25f);
        sealed class Wheel
        {
            public RoadRoller Of;
            public readonly List<(CutPiece p, Vector2 from, float size)> Parts = new List<(CutPiece, Vector2, float)>();
            public CutPiece Core;
            public SpriteRenderer Shade;
            public float T, Turn, Dusty, Last, Knock;
        }
        readonly List<Wheel> wheels = new List<Wheel>();
        /// <summary>px from its hub to the ends of its slabs.</summary>
        const float WheelWide = 100;

        /// <summary>It is his rolling wall that struck: the small ones fly off it, and only a big one shows where.</summary>
        bool Rolled(int seat)
        {
            foreach (var r in fight.Rolling) if (r.By == seat) return true;
            return false;
        }

        /// <summary>The wall has ended and goes down the road.</summary>
        public void Rolls()
        {
            if (fight.Rolling.Count == 0) return;
            var r = fight.Rolling[fight.Rolling.Count - 1];
            var w = new Wheel { Of = r, Last = (float)r.X0 };
            if (time - sunkAt < .15f)
                foreach (var (p, _) in sunk)
                    if (p.Alive) { p.Held = true; w.Parts.Add((p, p.At, p.Size)); }
            sunk.Clear();
            while (w.Parts.Count < 3)
            {
                int i = w.Parts.Count;
                var p = Hold(Raise(PaperShape.Slabs, (float)r.X0 + 8 * i, RoadStage.Y(-1 + i) + 10, 190, Spike, 1, Over + 4 + i, 4, thick: 4));
                w.Parts.Add((p, p.At, p.Size));
            }
            w.Core = Hold(Raise(PaperShape.Burst, (float)r.X0, RoadStage.Floor - WheelWide, 4, Boulder, 1, Over + 10, 9, thick: 4, more: new Vector4(0, .34f, 1, 0)));
            w.Shade = MaskClimbScreen.MakeShade(world, "wheel shade");
            wheels.Add(w);
            var foot = new Vector2((float)r.X0, RoadStage.Floor);
            PaperLight.Press(foot, -2.2f, 170, .5f);
            PaperLight.Ripple(foot, 1.8f, 420, 90, .7f, 30);
            Dust(foot.x - 30, foot.y + 10, 8);
            Shed(foot.x, foot.y - 30, 18, 280, 560, Rubble, false);
            Sfx.Play("quake", 1.05f);
            Sfx.Play("stamp", .8f);
            GameRoot.I.Kick(7, 6);
        }

        void StepWheels(float dt)
        {
            for (int n = wheels.Count - 1; n >= 0; n--)
            {
                var w = wheels[n];
                w.T += dt;
                float u = Soft(0, 1, w.T / .16f), x = (float)w.Of.X, go = x - w.Last, floor = RoadStage.Floor + 16;
                w.Last = x;
                w.Turn -= go / WheelWide * Mathf.Rad2Deg;
                // Its rim is where the rules strike (r.X), a hand further so that one sees it touch them.
                var hub = new Vector2(x - (WheelWide - 32) * u, floor - WheelWide * .93f - 5 * Mathf.Abs(Mathf.Sin(w.Turn * Mathf.Deg2Rad * 1.5f)));
                for (int i = 0; i < w.Parts.Count; i++)
                {
                    var (p, from, size) = w.Parts[i];
                    p.At = Vector2.Lerp(from + new Vector2(x - (float)w.Of.X0, 0), hub, u);
                    p.Size = Mathf.Lerp(size, WheelWide * 1.2f, u);
                    p.Turn = u * (w.Turn + i * 360f / w.Parts.Count);
                    p.Order = Over + 4 + i;
                    p.Age = Mathf.Min(p.Age, .5f);
                }
                w.Core.At = hub;
                w.Core.Turn = w.Turn;
                w.Core.Size = WheelWide * .74f * u;
                w.Core.Age = Mathf.Min(w.Core.Age, .28f);
                MaskClimbScreen.LayShade(w.Shade, RoadHero.Spot(), new Vector2(hub.x + 6, floor - 4), 0, 230, 40, 40, .9f * u, 1.5f, new Vector2(0, 1));
                if ((w.Dusty += go) > 62)
                {
                    w.Dusty = 0;
                    Dust(hub.x - 60, RoadStage.Y(Random.Range(-.7f, .9f)), Random.Range(4, 7));
                    Shed(hub.x - 40, floor - 20, 2, -120, 420, Rubble, false);
                }
                // A corner comes down on the road every third of a turn.
                if ((w.Knock += go) > WheelWide * 2.1f) { w.Knock = 0; GameRoot.I.Kick(1.5f, 3); Sfx.Once("thud", Random.Range(.7f, .85f), .08f); }
                if (fight.Rolling.Contains(w.Of)) continue;
                // As far as it goes: there it falls to pieces.
                for (int i = 0; i < w.Parts.Count; i++)
                {
                    var p = w.Parts[i].p;
                    var v = new Vector2(150 + 190 * i, -430 + 90 * i);
                    float spin = -260 - 90 * i, was = p.Size, off = 0;
                    p.Move = (c, d) => { off += d / .40f; v.y += 1700 * d; c.At += v * d; c.Turn += spin * d; c.Size = was * Mathf.Max(0, 1 - off * off); };
                    p.Drop(.42f);
                    p.Down = .01f;
                }
                w.Core.Drop(.12f);
                if (w.Shade != null) Object.Destroy(w.Shade.gameObject);
                var at = new Vector2(hub.x, RoadStage.Floor);
                Raise(PaperShape.Burst, at.x, at.y - 78, 150, Boulder, .34f, Over + 3, 11, Random.Range(0, 60f), thick: 4, more: new Vector4(0, .4f, 1, 0));
                PaperLight.Press(at, -2, 150, .5f);
                PaperLight.Ripple(at, 1.6f, 380, 80, .6f, 30);
                Dust(at.x, at.y, 9);
                Shed(at.x, at.y - 70, 26, 340, 560, Rubble, false);
                Sfx.Play("shatter", .8f);
                Sfx.Play("quake", 1.1f);
                GameRoot.I.Kick(5, 8);
                wheels.RemoveAt(n);
            }
        }

        // --- Ram, "Fury": his horns burn for as long as his next block counts one more ---

        static Color[] hotInk;
        static Color[] Hot => hotInk ??= MaskClimbScreen.Sheets(new long[] { 0xa8260e, 0xea4c1e, 0xff8a42, 0xffc487, 0xfff1d6 }, 1);
        sealed class Rage
        {
            public RoadHero Of;
            public int Size;
            public float At;
            public readonly List<CutPiece> Flames = new List<CutPiece>();
            public PaperLight.Lamp Lamp;
        }
        Rage rage;
        // Where they burn, on the sheet his head is drawn on (heroes.json): one horn, the other, his brow between them.
        static readonly Vector2[] Horns = { new Vector2(214, 44), new Vector2(505, 74), new Vector2(392, 98) };

        void Rages(RoadHero h, int size)
        {
            rage ??= new Rage { Of = h };
            rage.Of = h;
            rage.Size = size;
            rage.At = time;
        }

        void StepRage(float dt)
        {
            if (rage == null) return;
            var h = rage.Of;
            bool on = fight.Furious(h.Of) && h.Bodied;
            float left = on ? Mathf.Clamp01(1 - (time - rage.At) / (float)RoadFight.FuryTime) : 0;
            h.Heat = Mathf.MoveTowards(h.Heat, on ? (rage.Size == 1 ? .55f : 1) * (.25f + .75f * left) : 0, dt * 7);
            if (!on)
            {
                foreach (var f in rage.Flames) f.Drop(.12f);
                rage.Flames.Clear();
                rage.Lamp?.Drop(.2f);
                rage.Lamp = null;
                if (h.Heat <= 0) rage = null;
                return;
            }
            int many = rage.Size == 1 ? 2 : 3;
            while (rage.Flames.Count < many) rage.Flames.Add(Hold(Raise(PaperShape.Flame, h.At.x, h.At.y, 10, Hot, 1, h.Order - 2, thick: 2.6f, up: .1f, glow: .8f)));
            for (int i = 0; i < rage.Flames.Count; i++)
            {
                var f = rage.Flames[i];
                f.At = h.Head(Horns[i]) + new Vector2(0, 22);
                f.Size = (rage.Size == 1 ? 104 : i == 2 ? 132 : 158) * (.24f + .76f * left);
                f.Order = h.Order - 2;
            }
            rage.Lamp ??= PaperLight.Hold(h.At, Light(Ram), 1, 260, 150);
            rage.Lamp.At = new Vector2(h.At.x, h.Floor);
            rage.Lamp.Power = (rage.Size == 1 ? .7f : 1.2f) * (.3f + .7f * left);
        }

        // --- Ram, "Throw": the small ones he fells fly into the big one (RoadFoe.FlyInto) ---

        // How many in this run of his: each is a moment later than the one before. And whom the last of them has just struck.
        int flung, struck;

        /// <summary>The id of the big one this small one flies into, 0: into none. (The rules tell of the fall first, then where it flies.)</summary>
        public int Into(int id)
        {
            foreach (var e in fight.Events) if (e.Cue == RoadCue.Thrown && e.Who == id) return (int)e.Amount;
            return 0;
        }

        /// <summary>Seconds the next one of them is in the air.</summary>
        public float Flight() => (float)RoadFight.Flies + .02f * flung++;

        /// <summary>One of them has struck it.</summary>
        public void Struck(RoadFoe big)
        {
            struck = big.Of.Id;
            var at = big.Heart + new Vector2(Random.Range(-.42f, -.20f), Random.Range(-.30f, .14f)) * big.Tall;
            Raise(PaperShape.Star, at.x, at.y, 92, Horn, .20f, Over + 3, turn: Random.Range(0, 45f), thick: 2.6f, glow: .3f);
            Shed(at.x, at.y, 4, -220, 420, null);
            Sfx.Once("thud", Random.Range(1.2f, 1.5f), .02f);
        }

        // --- Frost, "Shatter": who falls frozen bursts and hurts whoever stands beside it ---

        /// <summary>Splinters of ice, as far as they hurt.</summary>
        public void Shards(float x)
        {
            var at = new Vector2(x, RoadStage.Floor - 46);
            Sfx.Once("shatter", Random.Range(1.5f, 1.8f), .03f);
            // Those that burst on one spot in one moment are one bigger burst.
            if (splinters != null && splinters.Alive && splinters.Age < .08f && Mathf.Abs(splinters.At.x - x) < 62) { splinters.Size = Mathf.Min(168, splinters.Size + 9); return; }
            splinters = Raise(Splintered, at.x, at.y, 128, Shard, .46f, Over + 5, 8, Random.Range(0, 60f), thick: 2.6f, up: 0, down: .01f);
            Shed(at.x, at.y, 4, 0, 520, Splinters, false);
            // Many of them at once are one flash.
            if (time - lit < .1f) return;
            lit = time;
            PaperLight.Flash(new Vector2(x, RoadStage.Floor), Light(Frost), .6f, 240, .3f, 70);
            PaperLight.Ripple(new Vector2(x, RoadStage.Floor), .9f, 150, 34, .4f, 14);
        }
        float lit = -9;
        CutPiece splinters;
        static Color[] shard;
        static Color[] Shard => shard ??= MaskClimbScreen.Sheets(new long[] { 0xf7fcff, 0x4793d4, 0xb4e2fa, 0xffffff }, .8f);

        // --- Frost, "Ice road" ---

        static Color[] glaze;
        static Color[] Glaze => glaze ??= MaskClimbScreen.Sheets(new long[] { 0x3f83c2, 0xffffff, 0xaedcf5, 0xf4fcff, 0x2f6aa8 }, 1);
        readonly Dictionary<int, CutPiece> ice = new Dictionary<int, CutPiece>();
        readonly HashSet<int> lies = new HashSet<int>();

        void StepSheets(float dt)
        {
            lies.Clear();
            foreach (var s in fight.Sheets)
            {
                lies.Add(s.Id);
                float half = (float)(s.X1 - s.X0) * .5f, mid = (float)(s.X0 + s.X1) * .5f, age = (float)(s.Of - s.Left), left = (float)s.Left;
                if (!ice.TryGetValue(s.Id, out var p))
                {
                    // Under the shadows of those who stand on it.
                    p = Raise(Sheet, mid, RoadStage.Floor - 4, half, Glaze, 1, MaskClimbScreen.CutOrder - 200, 47, thick: 1.6f, up: 0, flat: 146 / (half * 2.3f + 24));
                    ice[s.Id] = Hold(p);
                    Sfx.Play("glint", .8f);
                }
                float run = Soft(0, 1, age / .30f), crack = Mathf.Clamp01((.55f - left) / .35f), apart = Mathf.Clamp01((.18f - left) / .18f);
                // Now and then light runs over it.
                float glint = Mathf.Repeat(age, 1.9f) / .9f * (2 * half + 260) - half - 130;
                p.More = new Vector4(run, 2.2f * crack, 13 * apart * apart, glint);
            }
            gone.Clear();
            foreach (var kv in ice) if (!lies.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (int id in gone)
            {
                var p = ice[id];
                for (float x = p.At.x - p.Size + 40; x < p.At.x + p.Size; x += 80) Shed(x, RoadStage.Floor, 2, 0, 150, Splinters, false);
                Sfx.Once("shatter", 1.2f, .1f);
                p.Kill();
                ice.Remove(id);
            }
        }

        /// <summary>It has run onto the ice and loses its feet (RoadFoe.Slip).</summary>
        public void Slipped(RoadFoe f)
        {
            Slipped(f.Feet.x - 20, f.Feet.y);
            Sfx.Once("swish", Random.Range(1.5f, 1.8f), .05f);
        }

        /// <summary>Scraps of ice where it goes over it.</summary>
        public void Slipped(float x, float y) => Shed(x, y - 6, 3, -150, 300, Splinters, false);

        // --- Thorn, "Brambles": the roots stay for a while ---

        // One place every so many px along the road, so that beds that lie on one another are not two on one spot.
        sealed class Vine { public CutPiece P; public float Size, Left, Sway; }
        readonly Dictionary<int, Vine> vines = new Dictionary<int, Vine>();
        const float VineApart = 52;

        void StepBeds(float dt)
        {
            foreach (var kv in vines) kv.Value.Left = 0;
            foreach (var b in fight.Beds)
            {
                int from = Mathf.CeilToInt((float)b.X0 / VineApart), to = Mathf.FloorToInt((float)b.X1 / VineApart);
                float age = (float)(b.Of - b.Left);
                for (int i = from; i <= to; i++)
                {
                    if (!vines.TryGetValue(i, out var v))
                    {
                        if (age < .012f * (i - from)) continue;
                        bool back = i % 2 == 0;
                        float y = RoadStage.Y(back ? -1.05f : 1.0f) + 8, size = (back ? 96 : 66) * (.88f + .24f * Mathf.Abs(Mathf.Sin(i * 12.9f)));
                        vines[i] = v = new Vine { Size = size };
                        v.P = Hold(Raise(PaperShape.Briar, i * VineApart, y, size, Prickle, 1, Design.Depth(y) + 3, 4, thick: 2.4f, up: .16f));
                    }
                    v.Left = Mathf.Max(v.Left, (float)b.Left);
                }
            }
            gone.Clear();
            foreach (var kv in vines)
            {
                var v = kv.Value;
                if (v.Left <= .02f) { gone.Add(kv.Key); continue; }
                v.Sway = Mathf.Max(0, v.Sway - dt * 4);
                // At the end they shrink back into the road.
                v.P.Size = v.Size * (1 + .20f * Mathf.Sin(v.Sway * Mathf.PI)) * Soft(0, .42f, v.Left);
                v.P.Age = Mathf.Min(v.P.Age, .5f);
            }
            foreach (int i in gone) { vines[i].P.Kill(); vines.Remove(i); }
        }

        /// <summary>One in the roots is pricked: a thorn goes up under it, the briars round it draw together.</summary>
        void Pricked(RoadFoe f)
        {
            float y = f.Feet.y + 10, size = Mathf.Clamp(f.Tall * .78f, 78, 150);
            Raise(PaperShape.Thorns, f.Feet.x + Random.Range(-8f, 8f), y, size, Prickle, .38f, f.Fig.Order + 6, 3, thick: 2.4f, up: .05f, down: .2f);
            int at = Mathf.RoundToInt(f.Feet.x / VineApart);
            for (int i = at - 1; i <= at + 1; i++) if (vines.TryGetValue(i, out var v)) v.Sway = 1;
        }

        /// <summary>Those are the roots that stay, not the block that has just gone off.</summary>
        bool InBed(RoadFoe f, RoadEvent e)
        {
            if (e.Size != 1 || e.By < 0 || fight.Heroes[e.By].Pick != 1) return false;
            foreach (var b in fight.Beds) if (b.Of - b.Left > .3 && f.Of.X + f.Of.Wide >= b.X0 && f.Of.X - f.Of.Wide <= b.X1) return true;
            return false;
        }

        // --- Ranger, "Quills": his arrows stay in it, the fifth makes them burst ---

        sealed class Quiver { public RoadFoe Of; public readonly List<SpriteRenderer> In = new List<SpriteRenderer>(); public float Shook; }
        readonly Dictionary<int, Quiver> quivers = new Dictionary<int, Quiver>();
        // Where they stick (parts of its height from its feet's middle) and how they point, degrees.
        static readonly Vector3[] Spots = { new Vector3(-.16f, .56f, -12), new Vector3(-.02f, .70f, -36), new Vector3(-.20f, .34f, 12), new Vector3(.10f, .50f, -24), new Vector3(-.06f, .42f, -2) };
        static Sprite shaft;
        // Each has a child: the dark of the hole it went in by, there only while it sticks in a monster.
        readonly Stack<SpriteRenderer> spare = new Stack<SpriteRenderer>();
        static void Hole(SpriteRenderer a, bool shows) => a.transform.GetChild(0).gameObject.SetActive(shows);

        /// <summary>An arrow whose head is in something: only what sticks out of it, its end there.</summary>
        SpriteRenderer Shaft()
        {
            if (shaft == null)
            {
                var whole = MaskClimbScreen.DartOf(world, Bow, 0);
                if (whole == null) return null;
                var s = whole.sprite;
                var r = s.rect;
                shaft = Sprite.Create(s.texture, new Rect(r.x, r.y, r.width * .64f, r.height), new Vector2(1, .5f), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                shaft.hideFlags = HideFlags.DontSave;
                Object.Destroy(whole.gameObject);
            }
            while (spare.Count > 0)
            {
                var had = spare.Pop();
                if (had == null) continue;
                had.enabled = true;
                had.color = Color.white;
                return had;
            }
            var a = new GameObject("quill").AddComponent<SpriteRenderer>();
            a.sprite = shaft;
            Fx.BindTexture(a);
            var hole = new GameObject("hole").AddComponent<SpriteRenderer>();
            hole.transform.SetParent(a.transform, false);
            hole.transform.localPosition = new Vector3(-.01f, 0, 0);
            hole.transform.localScale = new Vector3(.15f, .20f, 1);
            hole.sprite = RoadHero.Spot();
            hole.sharedMaterial = Fx.AlphaMaterial;
            hole.color = new Color(.05f, .06f, .10f, .85f);
            hole.sortingOrder = 13;
            Fx.BindTexture(hole);
            hole.gameObject.SetActive(false);
            return a;
        }

        /// <summary>One more of his arrows is in it.</summary>
        public void Stick(RoadFoe f)
        {
            if (!f.Made || f.Of.Down) return;
            if (!quivers.TryGetValue(f.Of.Id, out var q)) quivers[f.Of.Id] = q = new Quiver { Of = f };
            q.Shook = 1;
        }

        void StepQuills(float dt)
        {
            gone.Clear();
            foreach (var kv in quivers)
            {
                var q = kv.Value;
                var f = q.Of;
                if (!f.Made) { gone.Add(kv.Key); continue; }
                int many = Mathf.Min(RoadFight.QuillsIn, f.Of.Quills);
                float unit = f.Fig.DrawnHeight / Design.PixelsPerUnit, own = Mathf.Abs(f.Fig.transform.localScale.y), k = Mathf.Clamp(f.Tall / 135, .74f, 1.7f) / Mathf.Max(.01f, own);
                int face = f.Fig.Facing;
                while (q.In.Count < many)
                {
                    var a = Shaft();
                    if (a == null) return;
                    var spot = Spots[q.In.Count];
                    a.transform.SetParent(f.Fig.ArtRoot, false);
                    a.transform.localPosition = new Vector3(spot.x * unit * face, spot.y * unit, 0);
                    a.transform.localScale = new Vector3(k * face, k, 1);
                    a.sortingOrder = 14 + q.In.Count;
                    Hole(a, true);
                    q.In.Add(a);
                    f.Fig.Renderers.Add(a);
                }
                // It quivers when it goes in; with four in it all of them do, one more and they burst.
                q.Shook = Mathf.Max(0, q.Shook - dt * 3.2f);
                float shake = 13 * q.Shook * q.Shook * Mathf.Sin(time * 74) + (many == RoadFight.QuillsIn - 1 ? 3 * Mathf.Sin(time * 47) : 0);
                for (int i = 0; i < q.In.Count; i++)
                    if (q.In[i] != null) q.In[i].transform.localRotation = Quaternion.Euler(0, 0, (Spots[i].z + shake * (i % 2 == 0 ? 1 : -1)) * face);
            }
            // Taken off the road without falling: what stuck in it went with it.
            foreach (int id in gone) quivers.Remove(id);
        }

        /// <summary>It is out of the fight: they are gone with it.</summary>
        public void Unstick(RoadFoe f)
        {
            if (!quivers.TryGetValue(f.Of.Id, out var q)) return;
            foreach (var a in q.In)
            {
                if (a == null) continue;
                f.Fig?.Renderers.Remove(a);
                Spare(a);
            }
            quivers.Remove(f.Of.Id);
        }

        void Spare(SpriteRenderer a)
        {
            a.enabled = false;
            Hole(a, false);
            a.transform.SetParent(world, false);
            spare.Push(a);
        }

        /// <summary>The fifth is in: all of them burst out of it at once.</summary>
        public void Quills(RoadFoe f)
        {
            var at = f.Heart;
            if (quivers.TryGetValue(f.Of.Id, out var q))
            {
                foreach (var a in q.In)
                {
                    if (a == null) continue;
                    f.Fig?.Renderers.Remove(a);
                    var p = Design.FromWorld(a.transform.position);
                    var way = (p - at).normalized;
                    if (way.sqrMagnitude < .1f) way = Random.insideUnitCircle.normalized;
                    Hole(a, false);
                    a.transform.SetParent(world, true);
                    a.transform.localScale *= 1.25f;
                    Loosen(a, p, way * Random.Range(820f, 1150f) + new Vector2(-120, -200), Random.Range(-900f, 900f), .5f);
                }
                q.In.Clear();
            }
            float wide = Mathf.Clamp(f.Tall * 1.7f, 210, 430);
            Raise(PaperShape.Burst, at.x, at.y, wide, Ream(Bow), .40f, Over + 3, 14, Random.Range(0, 60f), thick: 4, more: new Vector4(0, .66f), up: .04f, glow: 1);
            Raise(PaperShape.Star, at.x, at.y, wide * 1.25f, Ream(Bow), .34f, Over + 4, turn: Random.Range(-16f, 16f), thick: 4, glow: .8f);
            var floor = new Vector2(at.x, RoadStage.Floor);
            PaperLight.Flash(floor, Light(Bow), 1.5f, 480, .42f, 120);
            PaperLight.RunOut(floor, Light(Bow), .9f, 800, 220, .6f, 30);
            Shed(at.x, at.y, 12, 260, 620, Feathers);
            Sfx.Play("crit", .95f);
            Sfx.Play("explode", 1.3f);
            GameRoot.I.Kick(7, 5);
        }
        static readonly long[] Feathers = { 0x2f86c8, 0x4fd6ff, 0xb9f4ff, 0xf4ecd8 };

        // Arrows nobody holds any longer: they fly off, or stand in the road for a moment.
        sealed class Lost { public SpriteRenderer A; public Vector2 P, V; public float Turn, Spin, T, Life, Size; public bool Stands; }
        readonly List<Lost> lost = new List<Lost>();

        void Loosen(SpriteRenderer a, Vector2 p, Vector2 v, float spin, float life, bool stands = false)
        {
            if (lost.Count > 40) { Spare(lost[0].A); lost.RemoveAt(0); }
            a.sortingOrder = stands ? Design.Depth(p.y) + 2 : Over + 6;
            lost.Add(new Lost { A = a, P = p, V = v, Turn = a.transform.eulerAngles.z, Spin = spin, Life = life, Size = Mathf.Abs(a.transform.lossyScale.y), Stands = stands });
        }

        void StepLoose(float dt)
        {
            for (int i = lost.Count - 1; i >= 0; i--)
            {
                var l = lost[i];
                l.T += dt;
                if (l.A == null) { lost.RemoveAt(i); continue; }
                if (l.T >= l.Life) { Spare(l.A); lost.RemoveAt(i); continue; }
                float u = l.T / l.Life, size = l.Size, shake = 0;
                if (l.Stands) { shake = 9 * Mathf.Exp(-l.T * 11) * Mathf.Sin(l.T * 80); size *= 1 - Soft(.8f, 1, u); }
                else
                {
                    l.V.y += 1500 * dt;
                    l.P += l.V * dt;
                    l.Turn += l.Spin * dt;
                    size *= 1 - Soft(.65f, 1, u);
                }
                var t = l.A.transform;
                t.position = Design.World(l.P.x, l.P.y);
                t.localRotation = Quaternion.Euler(0, 0, l.Turn + shake);
                t.localScale = new Vector3(size, size, 1);
                MaskClimbScreen.CardOn(l.A, l.P.x, RoadStage.Floor, 2.5f, 4);
            }
        }

        // --- What flies another way than the rules' own ---

        /// <summary>Where a shot is drawn: on the rules' way, from the weapon on. Ranger's rain goes up out of the picture and comes down on them.</summary>
        Vector2 Way(Flying v, RoadShot s)
        {
            float u = Mathf.Clamp01((float)(s.T / s.Time));
            // On to another one from where it is, not from the flower once more.
            if (s.Look == RoadLook.Seed) { if (s.T < v.Was) v.Off = Vector2.zero; v.Was = s.T; }
            if (s.Look != RoadLook.RainArrow) return Place(s) + v.Off * Leaving(s);
            if (s.T < v.Was) { v.From = v.Last; v.Straight = true; }
            v.Was = s.T;
            var to = new Vector2((float)s.X1, RoadStage.Floor - (float)s.Y1);
            // Whoever it was meant for has fallen: from where it is on to the next one.
            if (v.Straight) return Vector2.Lerp(v.From, to, u);
            const float up = .34f, sky = -110;
            if (u < up) { float a = u / up; return v.From + new Vector2(Mathf.Lerp(20, 260, v.Beside) * a, (sky - v.From.y) * a); }
            float d = (u - up) / (1 - up);
            return Vector2.Lerp(new Vector2(to.x - Mathf.Lerp(90, 230, v.Beside), sky), to, d);
        }

        /// <summary>A shot of one of the cards leaves: a green thorn off the one who had no need of the health, an arrow of the rain.</summary>
        void LaunchPick(Flying v, RoadShot s, IEnumerable<RoadHero> heroes)
        {
            var at = Place(s);
            if (s.Look == RoadLook.Spike)
            {
                RoadHero from = null;
                foreach (var h in heroes) if (from == null || Mathf.Abs((float)(h.Of.X + h.Of.Wide - s.X0)) < Mathf.Abs((float)(from.Of.X + from.Of.Wide - s.X0))) from = h;
                if (from != null)
                {
                    v.Off = from.At - at;
                    Raise(PaperShape.Crease, from.At.x, from.At.y + 8, 110 + 14 * s.Size, Ream(Thorn), .34f, Behind, 20, Random.Range(0, 30f), thick: 2.6f, more: new Vector4(.22f, 0), up: .05f, glow: .5f);
                    Shed(from.At.x, from.At.y, 4, 160, 360, Leaves);
                }
                v.Last = at = at + v.Off;
                v.Dart = MaskClimbScreen.DartOf(world, Thorn, Over - 4);
                if (v.Dart != null) v.Dart.transform.localScale = Vector3.one * (1.2f + .2f * s.Size);
                v.Body = Hold(Raise(PaperShape.Comet, at.x, at.y, 25 + 4 * s.Size, Ream(Thorn), 1, Over - 6, 9, thick: 2.6f, glow: .7f));
                v.Lamp = PaperLight.Hold(at, Light(Thorn), .9f, 240, 80);
                Sfx.Once("whoosh", 1.35f, .04f);
                return;
            }
            v.From = v.Last;
            // They fan out on the way up and come down beside one another.
            v.Beside = Mathf.Repeat(s.Id * .618f, 1);
            v.Dart = MaskClimbScreen.DartOf(world, Bow, Over - 4);
            if (v.Dart == null) return;
            v.Dart.transform.localScale = Vector3.one * 1.3f;
            var tail = new GameObject("streak").AddComponent<SpriteRenderer>();
            tail.transform.SetParent(v.Dart.transform, false);
            tail.transform.localPosition = new Vector3(-.3f, 0, 0);
            tail.sprite = Streak();
            tail.sharedMaterial = Fx.AlphaMaterial;
            tail.color = new Color(.70f, .95f, 1, .9f);
            tail.sortingOrder = Over - 7;
            Fx.BindTexture(tail);
        }

        static Sprite streak;
        /// <summary>The air an arrow cuts on its way: a long sliver that runs out to nothing, its thick end on the right.</summary>
        static Sprite Streak() => streak ??= Art.Make(256, 16, (x, y) =>
        {
            float u = (x + .5f) / 256, off = Mathf.Abs(y + .5f - 8) / 8;
            return Mathf.Clamp01((u * .9f - off) * 5) * u;
        }, 210, new Vector2(1, .5f));

        /// <summary>A shot of one of the cards is there.</summary>
        void LandPick(RoadLook of, Vector2 at, int size)
        {
            if (of == RoadLook.Spike)
            {
                Raise(PaperShape.Burst, at.x, at.y - 76, 120 + 26 * Mathf.Min(3, size), Ream(Thorn), .30f, Over + 2, 10, Random.Range(0, 60f), thick: 3, more: new Vector4(0, .72f), up: .04f, glow: .7f);
                Shed(at.x, at.y - 76, 5, 200, 420, Leaves);
                Sfx.Once("splat", 1.3f, .04f);
                return;
            }
            // It stays in the road for a moment.
            var a = Shaft();
            if (a == null) return;
            float y = RoadStage.Y(Random.Range(-1.1f, 1.2f)) + 4;
            a.transform.SetParent(world, false);
            a.transform.localRotation = Quaternion.Euler(0, 0, -74 + Random.Range(-7f, 7f));
            a.transform.localScale = Vector3.one * 1.05f;
            Loosen(a, new Vector2(at.x + Random.Range(-14f, 14f), y), Vector2.zero, 0, .8f, true);
        }

        // --- Fire's second ball ---

        sealed class Ember { public RoadHero Of; public float Due, From; public int Size; public CutPiece Ball; public PaperLight.Lamp Lamp; }
        readonly List<Ember> embers = new List<Ember>();

        /// <summary>It holds the second one ready until that goes off by itself.</summary>
        void Second(RoadHero h, int size)
        {
            for (int i = 0; i < embers.Count; i++)
                if (embers[i].Of == h && time >= embers[i].Due - .07f)
                {
                    embers[i].Ball?.Drop(.06f);
                    embers[i].Lamp?.Drop(.1f);
                    embers.RemoveAt(i);
                    return;
                }
            bool twin = h.Of.Pick == 1;
            if (twin != (size == 1)) return;
            embers.Add(new Ember { Of = h, From = time, Due = time + (twin ? .16f : .75f), Size = twin ? size : size - 1 });
        }

        void StepSeconds()
        {
            for (int i = embers.Count - 1; i >= 0; i--)
            {
                var e = embers[i];
                if (e.Of.Of.Down || time > e.Due + .3f)
                {
                    e.Ball?.Drop(.1f);
                    e.Lamp?.Drop(.1f);
                    embers.RemoveAt(i);
                    continue;
                }
                float u = Mathf.Clamp01((time - e.From) / (e.Due - e.From));
                var at = e.Of.Weapon + new Vector2(0, -8);
                e.Ball ??= Hold(Raise(PaperShape.Burst, at.x, at.y, 20, Ream(Fire), 1, Before + 6, 9, thick: 2.6f, more: new Vector4(0, .62f), glow: 1));
                e.Lamp ??= PaperLight.Hold(at, Light(Fire), .8f, 220, 110);
                e.Ball.At = at;
                e.Ball.Turn = time * 220;
                e.Ball.Size = Mathf.Lerp(.5f, 1, Soft(0, 1, u)) * (e.Size == 1 ? 50 : 84) * (1 + .10f * Mathf.Sin(time * 30));
                e.Ball.Age = Mathf.Min(e.Ball.Age, .28f);
                e.Lamp.At = new Vector2(at.x, RoadStage.Floor);
            }
        }
    }

    internal sealed partial class RoadFoe
    {
        // It has run onto Frost's ice; its back has come down on it.
        bool slid, lain;

        /// <summary>Its feet go out from under it: until it is up again it lies on its back.</summary>
        public void Slip() { slid = true; lain = false; }

        /// <summary>`u`: how much of the time it is off its feet has gone. Its feet shoot forward, flat on its back it slides on, and up it gets.</summary>
        void Slide(float u, ref float x, ref float angle)
        {
            float down = Smooth(0, .32f, u), up = Smooth(.80f, 1, u), flat = down * (1 - up);
            angle -= 98 * flat - 7 * Mathf.Sin(time * 34) * flat * down;
            Lift = 34 * Mathf.Sin(Mathf.Clamp01(u / .34f) * Mathf.PI) - Tall * .14f * flat + 14 * Mathf.Sin(Mathf.Clamp01((u - .8f) / .2f) * Mathf.PI);
            x -= 34 * flat;
            if (lain || u < .32f) return;
            lain = true;
            squash.Speed += 8;
            fx.Dust(x + Tall * .3f, RoadStage.Y(Of.Lane), small ? 2 : 4);
            Sfx.Once("thud", small ? 1.35f : 1.05f, .05f);
        }

        /// <summary>The slip was its end: its feet shoot out from under it, it comes down on its back, slides on and is gone.</summary>
        void SlipOut()
        {
            var body = Fig.Body;
            if (body == null || small && fx.Flung > MostFlung) { Drop(); return; }
            fx.Flung++;
            float floor = Feet.y, unit = Mathf.Abs(body.transform.lossyScale.y) * Design.PixelsPerUnit, tall = Tall, seed = Random.Range(0, 6f);
            var from = Heart;
            var pivot = new GameObject("slips").transform;
            pivot.SetParent(world, false);
            pivot.position = Design.World(from.x, from.y);
            Fig.ArtRoot.SetParent(pivot, true);
            var size = pivot.localScale;
            bool hit = false;
            const float life = .85f, Down = .26f, Still = .86f;
            Anim.Float(0, 1, life, u =>
            {
                if (pivot == null || body == null) return;
                float hop = Mathf.Clamp01(u / Down), lie = Mathf.Clamp01((u - Down) / (Still - Down)), go = Smooth(Still, 1, u);
                float y = floor - tall * .40f - (16 + .16f * tall) * 4 * hop * (1 - hop) - 10 * Mathf.Abs(Mathf.Sin(lie * 2 * Mathf.PI)) * (1 - lie);
                var at = new Vector2(from.x - 50 * hop - 110 * (1 - (1 - lie) * (1 - lie)), y);
                pivot.position = Design.World(at.x, at.y);
                pivot.localRotation = Quaternion.Euler(0, 0, -104 * (1 - (1 - hop) * (1 - hop)) + 9 * Mathf.Sin(u * 40 + seed) * hop * (1 - lie));
                pivot.localScale = size * (1 - go);
                MaskClimbScreen.CardOn(body, at.x, floor);
                MaskClimbScreen.LayShade(shade, body.sprite, new Vector2(at.x, floor), Mathf.Max(0, floor - tall * .42f - at.y), unit, unit * .6f, tall, .5f * (1 - go), RoadStage.Hard, RoadStage.Fall);
                if (hit || u < Down) return;
                hit = true;
                fx.Slipped(at.x, floor);
                Sfx.Once("thud", 1.35f, .05f);
            }, Ease.Linear).OnComplete(() =>
            {
                if (pivot != null)
                {
                    fx.Slipped(Design.FromWorld(pivot.position).x, floor);
                    Object.Destroy(pivot.gameObject);
                }
                Drop();
            });
        }

        /// <summary>Ram's second card: it flies in an arc, over and over, into `big`, is there in `seconds`, and bursts into scraps on it.</summary>
        public void FlyInto(RoadFoe big, float seconds)
        {
            if (!Made) return;
            White(false);
            Tint(Color.white);
            var body = Fig.Body;
            if (body == null) { Drop(); return; }
            float floor = Feet.y, unit = Mathf.Abs(body.transform.lossyScale.y) * Design.PixelsPerUnit, tall = Tall;
            var from = Heart;
            var pivot = new GameObject("thrown").transform;
            pivot.SetParent(world, false);
            pivot.position = Design.World(from.x, from.y);
            Fig.ArtRoot.SetParent(pivot, true);
            var start = pivot.localScale;
            body.sortingOrder = RoadHero.Top - 40;
            float high = Random.Range(110f, 240f), spin = -Random.Range(400f, 640f), flip = Random.Range(1.5f, 2.5f) * Mathf.PI;
            // Not all of them on one spot.
            var on = new Vector2(Random.Range(-.20f, .05f), Random.Range(-.22f, .18f));
            Vector2 last = big.Heart;
            const float Flat = .05f;
            float life = seconds + Flat;
            Anim.Float(0, 1, life, u =>
            {
                if (pivot == null || body == null) return;
                float s = Mathf.Min(1, u * life / seconds), after = Mathf.Clamp01((u * life - seconds) / Flat);
                if (big.Made) last = big.Heart + on * big.Tall;
                var at = Vector2.Lerp(from, last, s) - new Vector2(0, high * 4 * s * (1 - s));
                float over = Mathf.Cos(s * flip);
                if (Mathf.Abs(over) < .16f) over = over < 0 ? -.16f : .16f;
                pivot.position = Design.World(at.x, at.y);
                pivot.localRotation = Quaternion.Euler(0, 0, spin * s);
                // Flat against it for a blink.
                pivot.localScale = new Vector3(start.x * over * (1 + .15f * Mathf.Sin(s * Mathf.PI)) * (1 + .3f * after), start.y * (1 + .15f * Mathf.Sin(s * Mathf.PI)) * (1 - .45f * after), 1);
                MaskClimbScreen.CardOn(body, at.x, floor);
                MaskClimbScreen.LayShade(shade, body.sprite, new Vector2(at.x, floor), Mathf.Max(0, floor - at.y), unit, unit * .6f, tall, .5f * (1 - .6f * Mathf.Sin(s * Mathf.PI)), RoadStage.Hard, RoadStage.Fall);
            }, Ease.Linear).OnComplete(() =>
            {
                if (pivot != null) Object.Destroy(pivot.gameObject);
                Drop();
            });
        }
    }
}
