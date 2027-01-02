using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The second weapons of Ram, Frost and Thorn on the road (2026-12-24; their rules: Rules/RoadArms.cs). One picture each: a hook flies out on its
    // chain and comes back with all of them, and little stars go round over the heap; a line goes up in an arc with somebody on it and
    // slams him down in a ring of ice; flowers shoot up between the heroes, spit seeds and wither. Chain, line, flowers and seeds are drawn
    // here, in code: they are never in a hero's hand, only what he throws them with is.
    internal sealed partial class RoadFx
    {
        // --- What is cut out in code ---

        /// <summary>The line round what is cut out here.</summary>
        const long Rim = Line;

        /// <summary>A picture painted px by px (from its middle, y up), `wide` stage px across. `steep`: how much an edge's distance (Lay) changes
        /// from one px to the next at most; with it whole squares no edge comes near are filled at once, the picture stays the same to the px.</summary>
        static Sprite Snip(int w, int h, float wide, Vector2 pivot, System.Func<Vector2, Color> ink, float steep = 0)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "road snip", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave };
            var px = new Color[w * h];
            int side = steep > 0 ? 16 : 1;
            for (int y = 0; y < h; y += side)
                for (int x = 0; x < w; x += side) Square(px, w, h, x, y, side, ink, steep);
            tex.SetPixels(px);
            tex.Apply(true, true);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, w / wide * Design.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.DontSave;
            return s;
        }

        // The square that is being painted: from its middle to its farthest px, how much an edge's distance may change on that way, and whether it
        // is one colour so far.
        static float room, slack;
        static bool plain;

        static void Square(Color[] px, int w, int h, int x, int y, int side, System.Func<Vector2, Color> ink, float steep)
        {
            if (x >= w || y >= h) return;
            room = side > 1 ? side * .71f : 0;
            slack = room * steep;
            plain = true;
            var c = ink(new Vector2(x + side * .5f - w * .5f, y + side * .5f - h * .5f));
            if (side == 1) { px[y * w + x] = c; return; }
            if (plain)
            {
                int right = Mathf.Min(w, x + side), top = Mathf.Min(h, y + side);
                for (int j = y; j < top; j++)
                    for (int i = x; i < right; i++) px[j * w + i] = c;
                return;
            }
            side /= 2;
            Square(px, w, h, x, y, side, ink, steep);
            Square(px, w, h, x + side, y, side, ink, steep);
            Square(px, w, h, x, y + side, side, ink, steep);
            Square(px, w, h, x + side, y + side, side, ink, steep);
        }

        /// <summary>Here the picture changes without an edge of its own: `off` is how far away that is, px.</summary>
        static void Divide(float off) { if (Mathf.Abs(off) <= slack) plain = false; }

        /// <summary>One more colour laid on: `off` is how far this spot is outside its edge, px.</summary>
        static void Lay(ref Color c, long ink, float off)
        {
            // Nearer than this it is mixed (below), or it might be somewhere in the square.
            if (off < .72f + slack && off > -.72f - slack) plain = false;
            float a = .5f - off * .7f;
            if (a <= 0) return;
            if (a > 1) a = 1;
            // Design.Hex and Color.Lerp written out: it is asked some hundred thousand times.
            float r = ((ink >> 16) & 0xff) / 255f, g = ((ink >> 8) & 0xff) / 255f, b = (ink & 0xff) / 255f;
            if (c.a <= .001f) { c.r = r; c.g = g; c.b = b; }
            else { c.r += (r - c.r) * a; c.g += (g - c.g) * a; c.b += (b - c.b) * a; }
            if (a > c.a) c.a = a;
        }

        /// <summary>How far a spot is from the line between two others.</summary>
        static float Off(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(.001f, d.sqrMagnitude))).magnitude;
        }

        /// <summary>Mathf.Atan2, four times as fast here (in this Mono Math.Atan2 costs more than all the rest of a px).</summary>
        static float Angle(float y, float x) => x == 0 ? Mathf.Atan2(y, x) : (float)(System.Math.Atan((double)y / x) + (x > 0 ? 0 : y < 0 ? -System.Math.PI : System.Math.PI));

        const long Iron = 0x6d7894, Steel = 0xc6d0e4;
        static Sprite link, linkSide, hookArt, cord, floater, stemArt, smallHead, sunHead;

        /// <summary>A link of the chain seen from its face, and one seen from its edge.</summary>
        static Sprite Link => link ??= Snip(96, 64, 46, new Vector2(.5f, .5f), p =>
        {
            var c = Color.clear;
            float d = Mathf.Abs(Off(p, new Vector2(-15, 0), new Vector2(15, 0)) - 14) - 5.5f;
            Lay(ref c, Rim, d - 7);
            Lay(ref c, Iron, d);
            Lay(ref c, Steel, Mathf.Max(d, -p.y - p.x * .1f));
            return c;
        }, 1.1f);
        static Sprite LinkSide => linkSide ??= Snip(96, 64, 46, new Vector2(.5f, .5f), p =>
        {
            var c = Color.clear;
            float d = Off(p, new Vector2(-29, 0), new Vector2(29, 0)) - 6;
            Lay(ref c, Rim, d - 7);
            Lay(ref c, Iron, d);
            Lay(ref c, Steel, Mathf.Max(d, -p.y - p.x * .1f));
            return c;
        }, 1.1f);

        /// <summary>Two prongs that bend back towards him who threw it; its pivot is the eye the chain hangs in.</summary>
        static Sprite HookArt => hookArt ??= Snip(224, 224, 112, new Vector2(.14f, .5f), p =>
        {
            var c = Color.clear;
            float eye = Mathf.Abs((p - new Vector2(-80, 0)).magnitude - 14) - 7, bar = Off(p, new Vector2(-64, 0), new Vector2(66, 0)) - 10, d = Mathf.Min(eye, bar);
            var q = p - new Vector2(4, 0);
            // Thick in the middle, a point at both ends; worked out only where it may be nearer than the rest.
            if (Mathf.Abs(q.magnitude - 66) - 15.1f < Mathf.Min(d, 8 + slack))
            {
                float turn = Angle(q.y, q.x), most = 1.95f, at = Mathf.Clamp(turn, -most, most), thick = Mathf.Lerp(15, 3, Mathf.Pow(Mathf.Abs(at) / most, 2.2f));
                d = Mathf.Min((q - new Vector2(Mathf.Cos(at), Mathf.Sin(at)) * 66).magnitude - thick, d);
            }
            Lay(ref c, Rim, d - 7);
            Lay(ref c, Iron, d);
            Lay(ref c, Steel, Mathf.Max(d + 1, -p.y * .77f - p.x * .3f));
            return c;
        }, 1.2f);

        /// <summary>A bit of fishing line; the red float on it.</summary>
        static Sprite Cord => cord ??= Snip(16, 16, 16, new Vector2(0, .5f), p => { var c = Color.clear; Lay(ref c, Rim, Mathf.Abs(p.y) - 7); Lay(ref c, 0xeaf8ff, Mathf.Abs(p.y) - 3); return c; });
        static Sprite Floater => floater ??= Snip(96, 96, 34, new Vector2(.5f, .5f), p =>
        {
            var c = Color.clear;
            float d = p.magnitude - 36;
            Lay(ref c, Rim, d - 9);
            Lay(ref c, 0xe23b2e, d);
            Lay(ref c, 0xfff4e0, Mathf.Max(d, p.y + 4));
            Lay(ref c, 0xff7a62, (p - new Vector2(12, 17)).magnitude - 8);
            Lay(ref c, Rim, Mathf.Max(d, Mathf.Abs(p.y + 4) - 2.5f));
            return c;
        }, 1.1f);

        static readonly Vector2 LeafRight = new Vector2(Mathf.Cos(.55f), Mathf.Sin(.55f)), LeafLeft = new Vector2(Mathf.Cos(Mathf.PI - .6f), Mathf.Sin(Mathf.PI - .6f));
        /// <summary>A stem with two leaves, a little bent; it stands on its pivot.</summary>
        static Sprite StemArt => stemArt ??= Snip(128, 224, 64, new Vector2(.5f, 0), p =>
        {
            var c = Color.clear;
            float bend = 9 * Mathf.Sin((p.y + 112) / 224 * Mathf.PI), stem = Mathf.Abs(p.x + bend) - 7;
            float Leaf(Vector2 at, Vector2 turn)
            {
                float s = turn.y, k = turn.x;
                var q = p - at;
                q = new Vector2(q.x * k + q.y * s, q.y * k - q.x * s);
                // Between two circles: pointed at both ends.
                return Mathf.Max((q - new Vector2(26, -26)).magnitude, (q - new Vector2(26, 26)).magnitude) - 37;
            }
            float a = Leaf(new Vector2(-4, -56), LeafRight), b = Leaf(new Vector2(-10, -22), LeafLeft), leaf = Mathf.Min(a, b);
            Lay(ref c, Rim, Mathf.Min(stem, leaf) - 7);
            Lay(ref c, 0x2f7d2d, stem);
            Lay(ref c, 0x4da63d, leaf);
            Divide(p.x + 4);
            Lay(ref c, 0xabe576, Mathf.Max(leaf + 6, p.x < -4 ? p.y + 14 - .6f * (-p.x - 4) * .9f : p.y + 50 - .55f * p.x));
            return c;
        }, 1.2f);

        static Sprite Blossom(int petals, float wide, long leaf, long deep, long heart, long core) => Snip(256, 256, wide, new Vector2(.5f, .5f), p =>
        {
            var c = Color.clear;
            float r = p.magnitude, line = 1.7f * 256 / wide, front = -99, a = 0;
            // Outside of all of it.
            if (r > 110 + 2.5f * line + 1.2f * room) return c;
            float Petals(float size, float turn)
            {
                float c = Mathf.Abs(Mathf.Cos(a + turn));
                if (room > 0)
                {
                    // Between two petals the edge runs steeply in: how far at most within this square.
                    float swing = petals * .5f * room / Mathf.Max(.01f, r - room);
                    slack = Mathf.Max(slack, .8f * (room + size * .30f * (Mathf.Sqrt(c + swing) - Mathf.Sqrt(Mathf.Max(0, c - swing)))));
                }
                return (r - size * (.70f + .30f * Mathf.Sqrt(c))) * .8f;
            }
            // Nearer to the middle than the notches between them the front petals cover everything.
            if (r > 98 * .70f - 2 - 1.2f * room)
            {
                a = Angle(p.y, p.x) * petals * .5f;
                front = Petals(98, 0);
            }
            if (front > -.72f - slack)
            {
                float back = Petals(108, Mathf.PI * .5f);
                Lay(ref c, Rim, Mathf.Min(back, front) - 2 * line);
                Lay(ref c, deep, back);
                Lay(ref c, Rim, front - line * .8f);
            }
            Lay(ref c, deep, front);
            Lay(ref c, leaf, Mathf.Max(front, -40 - p.x * .64f - p.y * .77f));
            if (r > 54 + line + 1.2f * room) return c;
            Lay(ref c, Rim, r - 52 - line);
            Lay(ref c, heart, r - 52);
            Lay(ref c, core, r - 30);
            return c;
        }, 1.1f);
        // (The small one's petals were pink once: that is the hyena's colour.)
        static Sprite SmallHead => smallHead ??= Blossom(7, 84, 0xf6ffd6, 0xa9d65c, 0xffd35a, 0x7a3a1c);
        static Sprite SunHead => sunHead ??= Blossom(13, 150, 0xffcf3a, 0xf0861c, 0x8f5527, 0x4e2712);

        /// <summary>Everything this hero with this weapon asks for is painted, once a session: behind the black, never in a fight.</summary>
        internal static void Paint(int kind, int arm)
        {
            if (kind == Bow) { _ = ShaftArt; RoadHero.Spot(); }
            else if (kind == Stone) { Block(); if (arm == 2) PanArt(); }
            else if (kind == Hyena) PaintFace();
            else if (kind == Hare) PaintHare();
            else if (kind == Mosquito) PaintMosquito();
            else if (kind == Llama) PaintLlama();
            // (The other seeds: RoadFxFinds.cs.)
            else if (kind == Thorn && arm == 2) { _ = StemArt; _ = Pods; _ = BigPods; }
            else if (arm != 1) return;
            else if (kind == Ram) { _ = Link; _ = LinkSide; _ = HookArt; }
            else if (kind == Frost) { _ = HookArt; _ = Cord; _ = Floater; }
            else if (kind == Thorn) { _ = StemArt; _ = SmallHead; _ = SunHead; }
        }

        // Pieces of chain, line and flower, used again and again; those that lie ready are switched off.
        readonly Stack<SpriteRenderer> snips = new Stack<SpriteRenderer>();

        /// <summary>What a throw, a cast or a rain of arrows would make in the frame of the blow is made ahead, behind the black.</summary>
        public void Ahead()
        {
            bool arms = false, bow = false;
            foreach (var h in fight.Heroes)
            {
                arms |= h.Arm == 1 && (h.Kind == Ram || h.Kind == Frost || h.Kind == Thorn);
                bow |= h.Kind == Bow;
            }
            // A chain of three joined has some forty, a line sixteen.
            while (arms && snips.Count < 60) Stow(NewSnip());
            while (bow && spare.Count < 60) Spare(NewShaft());
            AheadPan();
            AheadFinds();
            AheadFaces();
            AheadHare();
            AheadMosquito();
            AheadLlama();
            AheadToads();
            AheadColds();
        }

        SpriteRenderer NewSnip()
        {
            var r = new GameObject("snip").AddComponent<SpriteRenderer>();
            r.transform.SetParent(world, false);
            r.sharedMaterial = Fx.AlphaMaterial;
            return r;
        }

        SpriteRenderer Put(Sprite s, int order)
        {
            var r = snips.Count > 0 ? snips.Pop() : null;
            if (r == null) r = NewSnip();
            // As good as new, whatever it was before.
            r.transform.localPosition = Vector3.zero;
            r.transform.localRotation = Quaternion.identity;
            r.transform.localScale = Vector3.one;
            r.sprite = s;
            // (A little hare had the light of the place where it stood.)
            r.SetPropertyBlock(null);
            r.sharedMaterial = Fx.AlphaMaterial;
            Fx.BindTexture(r);
            r.color = Color.white;
            r.sortingOrder = order;
            r.enabled = true;
            return r;
        }

        void Stow(SpriteRenderer r)
        {
            if (r == null) return;
            r.enabled = false;
            snips.Push(r);
        }

        static void Set(SpriteRenderer r, Vector2 at, float turn, float wide, float tall)
        {
            r.transform.position = Design.World(at.x, at.y);
            r.transform.localRotation = Quaternion.Euler(0, 0, turn);
            r.transform.localScale = new Vector3(wide, tall, 1);
        }

        // --- Where a thing goes in the picture when they are attacked from all sides ---

        /// <summary>This spot (stage px) is on the boards where the three stand, or behind them: what is drawn over it may cover them.</summary>
        bool Among(Vector2 foot) => Around && Mathf.Abs(foot.x - Heart.x) < 150 && foot.y < Heart.y + 36;

        /// <summary>The order of something thrown or bursting over this spot. On the road `top`. All around the three too, but among them it is as deep as its spot, and
        /// what is behind them stays behind the last of them, over the monsters there.</summary>
        int Level(Vector2 foot, int top, int more)
        {
            if (!Among(foot)) return top + more;
            float last = float.MaxValue;
            foreach (var h in fight.Heroes) last = Mathf.Min(last, RoadStage.At(h.Gx, h.Gz).y);
            return Mathf.Max(Design.Depth(foot.y) + 3, Design.Depth(last) - 10) + more;
        }

        /// <summary>A burst beside or before the three gets only so big that they are still seen: there nothing keeps it behind them, as the road does.</summary>
        float Clears(Vector2 foot, Vector2 at, float size)
        {
            if (!Around || Among(foot)) return size;
            // The three together: 280 px wide, 252 high.
            float x = Mathf.Max(0, Mathf.Abs(at.x - Heart.x) - 140), y = Mathf.Max(0, Mathf.Max(at.y - Heart.y - 15, Heart.y - 237 - at.y));
            return Mathf.Min(size, Mathf.Max(90, Mathf.Sqrt(x * x + y * y) + 60));
        }

        /// <summary>A spot of the ground, stage px; where there is water round the deck, on the water.</summary>
        Vector2 Lies(double x, double z) => RoadStage.At(x, z) + new Vector2(0, Around ? RoadStage.Water(x, z) * RoadStage.WaterLow : 0);

        /// <summary>Dust of the ground there; over the water that flies up instead.</summary>
        void Stir(double x, double z, int much)
        {
            var at = RoadStage.At(x, z);
            if (Around && RoadStage.Water(x, z) > .3f) Splash(at.x, RoadStage.Surface(x, z), Mathf.Min(6, 1 + much)); else Dust(at.x, at.y, much);
        }

        static float Points(Vector2 way) => Mathf.Atan2(-way.y, way.x) * Mathf.Rad2Deg;
        static RoadHero Whose(IEnumerable<RoadHero> heroes, int seat)
        {
            foreach (var h in heroes) if (h.Of.Seat == seat) return h;
            return null;
        }

        // Little stars and what the great flower spits: gold, not fire.
        static readonly Color[] Gleam = Inks(0xb06a10, 0xffc21f, 0xffe98a, 0xffffff), GoldSeed = Inks(Line, 0xc06a14, 0xffb52e, 0xffe07a);

        // --- The press, and whoever is struck ---

        bool Other(RoadUnit h, int size) => (h.Arm == 1 || h.Kind == Thorn && h.Arm == 2) && size < RoadFight.Round;

        /// <summary>A block of the second weapon goes off.</summary>
        void Armed(RoadHero h, int size)
        {
            // He was out on the road with his axe's round block still.
            if (h.Of.Kind == Ram && rush != null) EndRush();
            var floor = new Vector2(h.At.x, Around ? h.Floor : RoadStage.Floor);
            if (h.Of.Kind == Ram)
            {
                Mark(Ram, h.Weapon.x, h.Weapon.y, 58 + 14 * size, .26f, Under(h));
                Dust(h.At.x - 20 * h.Way, h.Floor, 3 + size);
                Sfx.Play("whoosh", 1.15f - .12f * size);
                Sfx.Play("glint", .75f);
                GameRoot.I.Kick((2 + size) * h.Way, 1);
            }
            else if (h.Of.Kind == Frost)
            {
                Sfx.Play("swish", 1.25f - .12f * size);
                Glow(floor, Light(Frost), .5f + .15f * size, 240, .3f, 110);
            }
            else
            {
                var at = h.Weapon;
                Mark(Thorn, at.x, at.y, 46 + 12 * size, .26f, Under(h));
                Shed(at.x, at.y, 2 + size, -60, 420, Leaves, Form.Leaf);
                Sfx.Play("pluck", 1.1f);
                Sfx.Play("rip", 1.35f - .1f * size);
            }
        }

        /// <summary>One of them is struck by it. False: it was something else of his (the roots that stay).</summary>
        bool Armed(RoadFoe f, RoadEvent e, int kind)
        {
            if (e.Size <= 0 || e.By < 0 || !Other(fight.Heroes[e.By], e.Size)) return false;
            var at = f.Heart;
            bool small = f.Of.Of.Tall < 100;
            int over = Level(f.Feet, Over, 1);
            if (kind == Ram)
            {
                Mark(Ram, at.x, at.y, small ? 42 : 78, .22f, over);
                Sfx.Once("hit", Random.Range(1, 1.2f), .05f);
                return true;
            }
            if (kind == Frost)
            {
                Mark(Frost, at.x, at.y, (small ? 44 : 80) + 8 * e.Size, .24f, over);
                Sfx.Once("hit", Random.Range(.9f, 1.05f), .05f);
                return true;
            }
            if (e.Size < 2) return false;
            bool sun = e.Size == 3;
            // On the side the seed came from.
            float x = at.x + (Around && at.x < Heart.x ? 8 : -8);
            if (sun) Raise(PaperShape.Pow, x, at.y, 92, Gleam, .24f, over, 9, Random.Range(0, 60f), more: new Vector4(.2f, .5f), down: 0); else Mark(Thorn, x, at.y, 48, .24f, over);
            Sfx.Once("splat", sun ? 1 : Random.Range(1.4f, 1.6f), .05f);
            return true;
        }

        // --- Ram: the hook on its chain ---

        sealed class Chain
        {
            public RoadHook Of;
            public RoadHero By;
            public SpriteRenderer Hook;
            public CutPiece Wake;
            public readonly List<SpriteRenderer> Links = new List<SpriteRenderer>();
            /// <summary>Where the hook was drawn last, and the spot of the ground under it.</summary>
            public Vector2 Last, Foot;
            public float Home = -1, Dusty;
        }
        readonly Dictionary<int, Chain> chains = new Dictionary<int, Chain>();
        /// <summary>px from one link to the next; seconds the last bit takes back into his hand.</summary>
        const float LinkEvery = 27, Reel = .10f;

        void StepChains(float dt, IEnumerable<RoadHero> heroes)
        {
            foreach (var k in fight.Hooks)
            {
                if (chains.ContainsKey(k.Id) || !(Whose(heroes, k.By) is RoadHero h)) continue;
                chains[k.Id] = new Chain { Of = k, By = h, Hook = Put(HookArt, Before + 6), Last = h.Tip, Foot = new Vector2(h.At.x, h.Floor),
                    Wake = Hold(Raise(PaperShape.Streak, h.Tip.x, h.Tip.y, 9 + 3 * k.Size, RamInk, 1, Before + 2, more: new Vector4(110 + 40 * k.Size, 0), up: .03f)) };
            }
            gone.Clear();
            foreach (var kv in chains)
            {
                var c = kv.Value;
                // He is painted before his chain is: his own hook is back in his hand for the first picture without it.
                c.By.Thrown = c.Home + 2 * dt < Reel;
                // From his hand; attacked from all sides out to the side he threw it to. The spot he stands on, and the one under the hook.
                Vector2 hand = c.By.Tip, go = Around ? Toward(c.Of.Turn) : Vector2.right, root = new Vector2(c.By.At.x, c.By.Floor), foot;
                Vector2 tip;
                float slack = 0;
                if (c.Home < 0 && fight.Hooks.Contains(c.Of))
                {
                    float u = Mathf.Clamp01((float)(c.Of.T / RoadHook.Out));
                    double far = c.Of.Tip - RoadFight.Start, gx = System.Math.Cos(c.Of.Turn), gz = System.Math.Sin(c.Of.Turn);
                    if (Around)
                    {
                        c.Foot = Lies(RoadFight.Start + gx * far, gz * far);
                        tip = Vector2.Lerp(hand, c.Foot - new Vector2(0, 58), Soft(0, .5f, u));
                        // Never behind his hand, as on the road.
                        float near = 10 - Vector2.Dot(tip - hand, go);
                        if (near > 0) tip += go * near;
                    }
                    else tip = new Vector2(Mathf.Max(hand.x + 10, (float)c.Of.Tip), Mathf.Lerp(hand.y, RoadStage.Floor - 58, Soft(0, .5f, u)));
                    foot = c.Foot;
                    // It snakes on its way out, and is pulled tight.
                    slack = c.Of.Comes ? 0 : 16 * Mathf.Sin(u * Mathf.PI);
                    if (c.Of.Comes && c.Wake != null)
                    {
                        c.Wake.Drop(.08f);
                        c.Wake = null;
                        // As far as it goes: there it bites.
                        Mark(Ram, tip.x, tip.y, 60 + 16 * c.Of.Size, .24f, Level(foot, Before, 3));
                        Sfx.Play("block", 1.35f);
                        GameRoot.I.Kick((-3 - 2 * c.Of.Size) * go.x, 1 + (-3 - 2 * c.Of.Size) * go.y);
                    }
                    if (c.Of.Comes && (c.Dusty += Around ? (tip - c.Last).magnitude : Mathf.Abs(tip.x - c.Last.x)) > 88)
                    {
                        c.Dusty = 0;
                        float beside = Random.Range(-.8f, .9f);
                        if (Around) Stir(RoadFight.Start + gx * (far + 30) - gz * beside * 40, gz * (far + 30) + gx * beside * 40, 3 + c.Of.Size);
                        else Dust(tip.x + 30, RoadStage.Y(beside), 3 + c.Of.Size);
                    }
                    c.Last = tip;
                }
                else
                {
                    c.Home = Mathf.Max(0, c.Home) + dt;
                    if (c.Home >= Reel) { gone.Add(kv.Key); continue; }
                    tip = Vector2.Lerp(c.Last, hand, c.Home / Reel);
                    foot = Vector2.Lerp(c.Foot, root, c.Home / Reel);
                }
                var way = tip - hand;
                float turn = way.sqrMagnitude < 4 ? 0 : Points(way), big = .72f + .16f * c.Of.Size;
                // Its lit side stays up when it goes to the left.
                float lit = Around && way.x < 0 ? -1 : 1;
                Set(c.Hook, tip - way.normalized * 26, turn, big, big * lit);
                if (c.Wake != null) { c.Wake.At = tip; c.Wake.Turn = turn; }
                if (Around)
                {
                    c.Hook.sortingOrder = Level(foot, Before, 6);
                    if (c.Wake != null) c.Wake.Order = Level(foot, Before, 2);
                }
                int many = Mathf.Min(64, Mathf.FloorToInt(Mathf.Max(0, way.magnitude - 26) / LinkEvery));
                while (c.Links.Count < many) c.Links.Add(Put(c.Links.Count % 2 == 0 ? Link : LinkSide, Before + 3 + c.Links.Count % 2));
                var side = new Vector2(-way.y, way.x).normalized;
                for (int i = 0; i < c.Links.Count; i++)
                {
                    bool on = i < many;
                    if (c.Links[i].enabled != on) c.Links[i].enabled = on;
                    if (!on) continue;
                    float along = (i + .5f) * LinkEvery, off = slack * Mathf.Sin(along * .021f - time * 30) + (slack <= 0 ? 1.6f * Mathf.Sin(time * 70 + i * 1.7f) : 0);
                    Set(c.Links[i], hand + way.normalized * along + side * off, turn, 1, lit);
                    if (Around) c.Links[i].sortingOrder = Level(Vector2.Lerp(root, foot, along / way.magnitude), Before, 3 + i % 2);
                }
            }
            foreach (int id in gone)
            {
                var c = chains[id];
                c.Wake?.Drop(.05f);
                Stow(c.Hook);
                foreach (var r in c.Links) Stow(r);
                chains.Remove(id);
                c.By.Thrown = false;
            }
        }

        /// <summary>They are there, all in one heap.</summary>
        public void Heaped(double x, double z, int size, int many)
        {
            if (many <= 0) return;
            var at = RoadStage.At(x, z) + new Vector2(Around ? 0 : 14, 0);
            // Away from the three.
            var way = Around ? (at - Heart).normalized : Vector2.right;
            Mark(Ram, at.x, at.y - 64, Clears(at, at - new Vector2(0, 64), 90 + 28 * size), .32f, Level(at, Over, 2));
            Shock(at, Ram, Mathf.Min(2, size));
            Dust(at.x, at.y + 6, 4 + 2 * size);
            Dust(at.x + 60 * way.x, at.y - 12 + 60 * way.y, 3 + size);
            Shed(at.x, at.y - 40, 3 + 2 * size, 40, 460, clods, Form.Chip);
            Sfx.Play("thud", .95f - .08f * size);
            Sfx.Play("paper_crush", .8f);
            GameRoot.I.Kick((-2 - 2 * size) * way.x, 2 + 2 * size);
        }

        // Little stars that go round over whoever lies there dazed: one ring for the whole heap, three heaps at most. (On the road there was one ring for all of them: with a
        // crocodile dizzy from its roll far behind Ram's heap it hung between the two, over nobody.)
        sealed class Heap
        {
            public readonly List<CutPiece> Stars = new List<CutPiece>();
            public Vector2 At;
            /// <summary>The side it lies on, on the road how far along it; where its stars are (summed up), how high the highest is, how long they still lie there, how many.</summary>
            public double Turn, Mid;
            public float X, Z, High, Left;
            public int Many;
        }
        readonly Heap[] heaps = { new Heap(), new Heap(), new Heap() };

        /// <summary>The heap this one belongs to: the one on its side, on the road the one it lies near to; null: three others lie there already.</summary>
        Heap HeapOf(RoadUnit f)
        {
            foreach (var h in heaps) if ((h.Many > 0 || h.Stars.Count > 0) && (Around ? System.Math.Abs(RoadFight.Turned(f.Turn - h.Turn)) < 1 : System.Math.Abs(f.Gx - h.Mid) < 160)) return h;
            foreach (var h in heaps)
            {
                if (h.Many > 0 || h.Stars.Count > 0) continue;
                (h.Turn, h.Mid) = (f.Turn, f.Gx);
                return h;
            }
            return null;
        }

        /// <summary>The hook is still on its way out to it: it stands where it stood, all over that side, and there is no heap yet.</summary>
        bool Awaits(RoadUnit f)
        {
            if (Around) foreach (var k in fight.Hooks) if (!k.Comes && System.Math.Abs(RoadFight.Turned(f.Turn - k.Turn)) < System.Math.PI / 2) return true;
            return false;
        }

        void StepDizzy(float dt)
        {
            foreach (var h in heaps)
            {
                h.X = h.Z = h.High = h.Left = 0;
                h.Many = 0;
            }
            foreach (var f in fight.Foes)
            {
                if (f.Down || f.Daze <= 0 || f.Faced > 0 || f.Dragged || f.Swung || f.Ice > 0 || Awaits(f)) continue;
                var h = HeapOf(f);
                if (h == null) continue;
                h.Many++;
                h.X += (float)f.Gx;
                h.Z += (float)f.Gz;
                h.High = Mathf.Max(h.High, (float)f.Of.Tall);
                h.Left = Mathf.Max(h.Left, (float)f.Daze);
            }
            foreach (var h in heaps) StepHeap(h, dt);
        }

        void StepHeap(Heap h, float dt)
        {
            var dizzy = h.Stars;
            int many = h.Many;
            if (many == 0)
            {
                foreach (var p in dizzy) p.Drop(.12f);
                dizzy.Clear();
                return;
            }
            var foot = RoadStage.At(h.X / many, h.Z / many);
            h.Mid = h.X / many;
            if (Around) h.Turn = System.Math.Atan2(h.Z / many, h.X / many - RoadFight.Start);
            var to = new Vector2(foot.x, foot.y - Mathf.Min(230, h.High) - 34);
            h.At = dizzy.Count == 0 ? to : Vector2.Lerp(h.At, to, 1 - Mathf.Exp(-dt * 14));
            int want = many > 8 ? 6 : many > 2 ? 5 : 4;
            while (dizzy.Count < want) dizzy.Add(Hold(Raise(PaperShape.Pow, h.At.x, h.At.y, 26, Gleam, 1, Level(foot, Over, 4), 5, more: new Vector4(0, .5f), up: .1f)));
            float wide = 44 + 5 * Mathf.Min(10, many);
            for (int i = 0; i < dizzy.Count; i++)
            {
                float a = time * 6.2f + i * Mathf.PI * 2 / dizzy.Count, near = Mathf.Sin(a);
                var p = dizzy[i];
                p.At = h.At + new Vector2(Mathf.Cos(a) * wide, near * 15);
                p.Size = (24 + 5 * near) * Mathf.Clamp01(.35f + h.Left * 3);
                p.Turn = time * 140 + 40 * i;
                p.Order = Level(foot, Over, near > 0 ? 6 : 3);
                p.Age = Mathf.Min(p.Age, .28f);
            }
        }

        // --- Frost: the line, and whoever hangs on it ---

        sealed class Cast
        {
            public RoadCatch Of;
            public RoadHero By;
            public readonly List<SpriteRenderer> Line = new List<SpriteRenderer>();
            public SpriteRenderer Float, Hook;
            public CutPiece Trail;
            /// <summary>Where the hook was drawn last, and the spot of the ground under it.</summary>
            public Vector2 Last, Foot;
            public float Home = -1;
            public bool Bit;
        }
        /// <summary>The figure of the monster with this id (RoadScene).</summary>
        public System.Func<int, RoadFoe> Find;
        /// <summary>The upper edge of the view now, stage px (RoadScene sets it): what comes down out of the sky begins above it.</summary>
        public System.Func<float> Sky;
        readonly Dictionary<int, Cast> casts = new Dictionary<int, Cast>();
        const int Bits = 14;

        void StepCasts(float dt, IEnumerable<RoadHero> heroes)
        {
            foreach (var k in fight.Lines)
            {
                if (casts.ContainsKey(k.Id) || !(Whose(heroes, k.By) is RoadHero h)) continue;
                var c = casts[k.Id] = new Cast { Of = k, By = h, Last = h.Tip, Foot = new Vector2(h.At.x, h.Floor), Float = Put(Floater, Before + 5), Hook = Put(HookArt, Before + 4) };
                for (int i = 0; i < Bits; i++)
                {
                    var r = Put(Cord, Before + 3);
                    c.Line.Add(r);
                }
            }
            gone.Clear();
            foreach (var kv in casts)
            {
                var c = kv.Value;
                var rod = c.By.Tip;
                Vector2 end, root = new Vector2(c.By.At.x, c.By.Floor), foot;
                float sag;
                if (c.Home < 0 && fight.Lines.Contains(c.Of))
                {
                    var u = c.Of.Of;
                    // The nape of his neck.
                    var on = Find?.Invoke(u.Id) is RoadFoe f && f.Made ? f.Heart + new Vector2(0, -.22f * f.Tall) : RoadStage.At(u.Gx, u.Gz) - new Vector2(0, (float)(u.High + u.Of.Tall * .7));
                    // He may fly from one side of the three to the other: his picture's height is his flight's, the spot under him goes along the ground.
                    c.Foot = RoadStage.At(u.Gx, u.Gz);
                    float bite = Mathf.Clamp01((float)(c.Of.T / RoadCatch.Bites));
                    end = Vector2.Lerp(rod, on, bite);
                    foot = Vector2.Lerp(root, c.Foot, bite);
                    sag = bite < 1 ? -46 : c.Of.Lifts ? 10 : 0;
                    if (bite >= 1 && !c.Bit)
                    {
                        c.Bit = true;
                        Mark(Frost, on.x, on.y, 54 + 10 * c.Of.Size, .2f, Level(c.Foot, Before, 6));
                        Sfx.Play("pluck", 1.25f - .15f * c.Of.Size);
                        if (c.Of.Lifts)
                        {
                            c.Trail = Hold(Raise(PaperShape.Streak, on.x, on.y, 16 + 6 * c.Of.Size, ColdInk, 1, Level(c.Foot, Over, -5), more: new Vector4(130 + 40 * c.Of.Size, 0), up: .06f));
                            Sfx.Play("whoosh", 1.05f - .12f * c.Of.Size);
                            Stir(c.Of.X0, c.Of.Z0, 4 + c.Of.Size);
                        }
                        else
                        {
                            var go = Around ? (c.Foot - root).normalized : Vector2.right;
                            GameRoot.I.Kick((-3 - c.Of.Size) * go.x, 1 + (-3 - c.Of.Size) * go.y);
                        }
                    }
                    if (c.Trail != null)
                    {
                        var go = end - c.Last;
                        c.Trail.At = end + new Vector2(0, .22f * (float)u.Of.Tall);
                        if (go.sqrMagnitude > 1) c.Trail.Turn = Points(go);
                        if (Around) c.Trail.Order = Level(c.Foot, Over, -5);
                    }
                    c.Last = end;
                }
                else
                {
                    c.Home = Mathf.Max(0, c.Home) + dt;
                    if (c.Trail != null) { c.Trail.Drop(.1f); c.Trail = null; }
                    if (c.Home >= Reel * 1.4f) { gone.Add(kv.Key); continue; }
                    end = Vector2.Lerp(c.Last, rod, c.Home / (Reel * 1.4f));
                    foot = Vector2.Lerp(c.Foot, root, c.Home / (Reel * 1.4f));
                    sag = 34;
                }
                Vector2 On(float u) => Vector2.Lerp(rod, end, u) + new Vector2(0, sag * 4 * u * (1 - u));
                for (int i = 0; i < Bits; i++)
                {
                    Vector2 a = On(i / (float)Bits), b = On((i + 1f) / Bits), way = b - a;
                    var t = c.Line[i].transform;
                    t.position = Design.World(a.x, a.y);
                    t.localRotation = Quaternion.Euler(0, 0, Points(way));
                    t.localScale = new Vector3((way.magnitude + 1) / 16, .42f, 1);
                    if (Around) c.Line[i].sortingOrder = Level(Vector2.Lerp(root, foot, (i + .5f) / Bits), Before, 3);
                }
                var last = end - On(.92f);
                Set(c.Float, On(.86f), 0, 1, 1);
                Set(c.Hook, end - last.normalized * 14, last.sqrMagnitude < 1 ? 0 : Points(last), .3f, Around && last.x < 0 ? -.3f : .3f);
                if (!Around) continue;
                c.Float.sortingOrder = Level(Vector2.Lerp(root, foot, .86f), Before, 5);
                c.Hook.sortingOrder = Level(foot, Before, 4);
            }
            foreach (int id in gone)
            {
                var c = casts[id];
                Stow(c.Float);
                Stow(c.Hook);
                foreach (var r in c.Line) Stow(r);
                casts.Remove(id);
            }
        }

        /// <summary>He comes down on them: the road breaks into ice as far as it hurts.</summary>
        public void Slammed(double x, double z, int size, float wide)
        {
            var at = Lies(x, z);
            var mid = at - new Vector2(0, 40);
            Sweeps(Frost, at, wide);
            Lay(PaperShape.Patch, at, wide + 40, Frozen, .8f + .25f * size, up: .07f, down: .4f);
            Mark(Frost, mid.x, mid.y, Clears(at, mid, 96 + .5f * wide), .28f + .04f * size, Level(at, Over, 0));
            Raise(PaperShape.Shards, mid.x, mid.y, Clears(at, mid, 100 + .7f * wide), Ices, .40f + .04f * size, Level(at, Over, 1), 4 + 2 * size, Random.Range(0, 60f), up: 0, down: .01f);
            int many = 3 + 2 * size;
            for (int i = 0; i < many; i++)
            {
                // Splinters of ice all round him, leaning on nobody.
                float a = (i + .5f) / many * Mathf.PI * 2, y = at.y + Mathf.Sin(a) * (Around ? wide * RoadStage.Lean : 30) + 8;
                // Attacked from all sides they stand in a true circle; none of them among the three.
                if (Around && new Vector2(at.x + Mathf.Cos(a) * wide - Heart.x, (y - Heart.y) / RoadStage.Lean).magnitude < RoadFight.Hold + 30) continue;
                Raise(PaperShape.Spikes, at.x + Mathf.Cos(a) * wide, y, (50 + 13 * size) * Random.Range(.85f, 1.15f), Ices, .55f + .18f * size, Design.Depth(y) + 3, 3 + i % 2, wait: .008f * i, up: .07f, down: .28f, line: 3.4f);
            }
            Shock(at, Frost, size);
            if (Around) Stir(x, z, 4 + 2 * size); else Dust(at.x - 30, at.y + 8, 4 + 2 * size);
            Shed(at.x, at.y - 30, 3 + 3 * size, 120, 520 + 60 * size, Splinters, Form.Shard, 1.2f);
            Sfx.Play("quake", 1.35f - .15f * size);
            Sfx.Play("freeze", 1.3f - .12f * size);
            GameRoot.I.Kick(1, 4 + 3 * size);
        }

        // --- Thorn: the flowers ---

        sealed class Bloom
        {
            public RoadFlower Of;
            public SpriteRenderer Stem, Head;
            public Vector2 At;
            /// <summary>How high it grows; the side it looks to and the one it turns to, 1 to the right.</summary>
            public float High, Look = 1, To = 1;
            public float T, Kick;
            public int Spat;
            /// <summary>A chilli plant that Fire has set alight: what burns on its pods (RoadFxFinds.cs).</summary>
            public readonly List<CutPiece> Flames = new List<CutPiece>();
        }
        readonly Dictionary<int, Bloom> blooms = new Dictionary<int, Bloom>();
        const float SmallHigh = 92, SunHigh = 214, Withers = .40f;

        /// <summary>How high a flower stands there when they are attacked from all sides: a small one right before the three stays low, right behind them it grows
        /// up over them, or nobody would see it.</summary>
        static float Grows(RoadFlower w)
        {
            if (w.Big) return SunHigh;
            float middle = Mathf.Clamp01((170 - Mathf.Abs((float)(w.X - RoadFight.Start))) / 60);
            return SmallHigh * (w.Z > 0 ? 1 - .38f * middle * Mathf.Clamp01((float)w.Z / 128) : 1 + .9f * middle * Mathf.Clamp01((float)-w.Z / 166));
        }

        void StepBlooms(float dt)
        {
            foreach (var w in fight.Flowers)
            {
                if (blooms.ContainsKey(w.Id)) continue;
                float y = RoadStage.Y(w.Lane) + (w.Lane > 0 ? 6 : 0);
                // The small ones nearer to us before the heroes' feet, the others behind them.
                int order = w.Lane > 0 ? Before - 4 : w.Big ? Behind - 14 : Behind - 10;
                float high = w.Big ? SunHigh : SmallHigh, look = 1;
                if (Around)
                {
                    // As deep in the picture as its foot; until it has somebody to spit at it looks away from the three.
                    y = RoadStage.At(w.X, w.Z).y;
                    order = Design.Depth(y) + 2;
                    high = Grows(w);
                    look = w.X < RoadFight.Start ? -1 : 1;
                }
                blooms[w.Id] = new Bloom { Of = w, Stem = Put(StemArt, order), Head = Put(w.Hot ? w.Big ? BigPods : Pods : w.Big ? SunHead : SmallHead, order + 1), At = new Vector2((float)w.X, y), High = high, Look = look, To = look };
                Dust((float)w.X, y, w.Big ? 5 : 3);
                Shed((float)w.X, y - 10, w.Big ? 4 : 2, 0, 320, Leaves, Form.Leaf);
                Glow(new Vector2((float)w.X, y), Light(Thorn), w.Big ? 1.1f : .7f, w.Big ? 320 : 170, .45f, 70);
                Sfx.Once("splat", w.Big ? 1.1f : 1.7f, .02f);
            }
            gone.Clear();
            foreach (var kv in blooms)
            {
                var b = kv.Value;
                var w = b.Of;
                if (!fight.Flowers.Contains(w)) { gone.Add(kv.Key); continue; }
                b.T += dt;
                if (w.Spat != b.Spat) { b.Spat = w.Spat; b.Kick = 1; }
                b.Kick = Mathf.Max(0, b.Kick - dt * 5);
                b.Look = Mathf.MoveTowards(b.Look, b.To, dt * 14);
                // Up in a tenth of a second and a little past it; at the end it hangs its head and shrinks into the road.
                float up = Soft(0, .11f, b.T) * (1 + .22f * Mathf.Exp(-b.T * 9) * Mathf.Sin(b.T * 26)), dry = 1 - Mathf.Clamp01((float)w.Left / Withers);
                float high = b.High * up * (1 - .55f * dry * dry), sway = 4 * Mathf.Sin(time * 2.3f + w.Id) - 20 * b.Look * Mathf.Sin(b.Kick * Mathf.PI) - 58 * b.Look * dry * dry;
                float wide = (w.Big ? 1.25f : .8f) * up, s = Mathf.Sin(-sway * .35f * Mathf.Deg2Rad), hop = 1 + .28f * Mathf.Sin(b.Kick * Mathf.PI);
                Set(b.Stem, b.At, sway * .35f, wide, high / 112);
                // The head sits where the stem ends, and looks at them.
                var top = b.At + new Vector2(s * high, -high * Mathf.Cos(sway * .35f * Mathf.Deg2Rad));
                Set(b.Head, top + new Vector2((6 - 18 * Mathf.Sin(b.Kick * Mathf.PI)) * b.Look, 0), sway, .88f * up * hop * (1 - .4f * dry), up * hop * (1 - .4f * dry));
                b.Head.color = b.Stem.color = Color.Lerp(Color.white, new Color(.62f, .50f, .40f), dry);
                if (w.Hot) Burns(b, top, up, dry);
            }
            foreach (int id in gone)
            {
                var b = blooms[id];
                bool sun = b.Of.Big;
                var at = b.At + new Vector2(0, -b.High * .45f);
                Shed(at.x, at.y, sun ? 7 : 3, 0, 260, b.Of.Hot ? PodBits : sun ? SunLeaves : PaleLeaves, Form.Leaf);
                // With his second card it bursts, and three seeds more fly out of it.
                if (b.Of.Bursts && b.Of.Left <= 0 && !fight.Lost && !fight.Won)
                {
                    if (sun) Raise(PaperShape.Pow, at.x, at.y, 140, Gleam, .30f, b.Head.sortingOrder + 1, 10, Random.Range(0, 60f), more: new Vector4(.2f, .5f), down: 0); else Mark(Thorn, at.x, at.y, 86, .30f, b.Head.sortingOrder + 1);
                    Sfx.Once("explode", 1.7f, .04f);
                }
                Dies(b);
                Stow(b.Stem);
                Stow(b.Head);
                blooms.Remove(id);
            }
        }
        static readonly long[] PaleLeaves = { 0xf6ffd6, 0xa9d65c, 0x62bd4c }, SunLeaves = { 0xffcf3a, 0xf0861c, 0x62bd4c };

        /// <summary>How far from this flower the seed sets out, px.</summary>
        float Apart(Bloom b, RoadShot s) => Around ? (b.At - RoadStage.At(s.X0, s.Z0)).magnitude : Mathf.Abs(b.At.x - (float)s.X0);

        /// <summary>A seed leaves the flower that spits it.</summary>
        void LaunchSeed(Flying v, RoadShot s)
        {
            bool sun = s.Size == 3;
            var at = Place(s);
            Bloom from = null;
            foreach (var b in blooms.Values)
                if (b.Of.Big == sun && (from == null || Apart(b, s) < Apart(from, s))) from = b;
            if (from != null && Apart(from, s) >= 60) from = null;
            // It turns to whom it spits at: the rules set the seed out on that side of it.
            if (Around && from != null) from.To = s.X0 < from.Of.X ? -1 : 1;
            var mouth = from != null ? Design.FromWorld(from.Head.transform.position) + new Vector2(16 * from.To, 0) : at;
            v.Off = mouth - at;
            v.Last = mouth;
            v.Dart = Hold(Raise(PaperShape.Dart, mouth.x, mouth.y, sun ? 56 : 34, sun ? GoldSeed : Seeds, 1, Before, more: new Vector4(Grain, 0), up: 0, line: 3));
            // A hard tail in his own green: whose seed that is one sees from the flower to whoever it hits.
            v.Body = Hold(Raise(PaperShape.Streak, mouth.x, mouth.y, sun ? 12 : 8, LeafInk, 1, Over - 6, more: new Vector4(sun ? 150 : 105, 0), up: .02f));
            Raise(PaperShape.Pow, mouth.x, mouth.y, sun ? 62 : 34, sun ? Gleam : LeafInk, .16f, Around && from != null ? from.Head.sortingOrder + 1 : Before + 1, 6, Random.Range(0, 45f), more: new Vector4(.2f, .5f), down: 0);
            Sfx.Once("pluck", sun ? .8f : Random.Range(1.35f, 1.6f), .05f);
        }

        void StepArms(float dt, IEnumerable<RoadHero> heroes)
        {
            StepBlooms(dt);
            StepChains(dt, heroes);
            StepCasts(dt, heroes);
            StepDizzy(dt);
        }
    }
}
