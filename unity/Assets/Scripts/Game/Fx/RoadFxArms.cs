using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The second weapons of Ram, Frost and Thorn on the road (2026-12-24; their rules: Rules/RoadArms.cs). One picture each: a hook flies out on its
    // chain and comes back with all of them, and little stars go round over the heap; a line goes up in an arc with somebody on it and
    // slams him down in a ring of ice; flowers shoot up between the heroes, spit seeds and wither. Chain, line, flowers and seeds are cut
    // out here, in code: they are never in a hero's hand, only what he throws them with is.
    internal sealed partial class RoadFx
    {
        // --- What is cut out in code ---

        const long Rim = 0xf6ead3;

        /// <summary>A picture painted px by px (from its middle, y up), `wide` stage px across.</summary>
        static Sprite Snip(int w, int h, float wide, Vector2 pivot, System.Func<Vector2, Color> ink)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "road snip", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) px[y * w + x] = ink(new Vector2(x + .5f - w * .5f, y + .5f - h * .5f));
            tex.SetPixels(px);
            tex.Apply(true, true);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, w / wide * Design.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.DontSave;
            return s;
        }

        /// <summary>One more sheet laid on: `off` is how far this spot is outside its edge, px.</summary>
        static void Lay(ref Color c, long ink, float off)
        {
            float a = Mathf.Clamp01(.5f - off * .7f);
            if (a <= 0) return;
            Color i = Design.Hex(ink);
            float had = c.a;
            c = had <= .001f ? i : Color.Lerp(c, i, a);
            c.a = Mathf.Max(had, a);
        }

        /// <summary>How far a spot is from the line between two others.</summary>
        static float Off(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(.001f, d.sqrMagnitude))).magnitude;
        }

        const long Iron = 0x565d78, Steel = 0xa4aec8;
        static Sprite link, linkSide, hookArt, cord, floater, seedArt, stemArt, smallHead, sunHead;

        /// <summary>A link of the chain seen from its face, and one seen from its edge.</summary>
        static Sprite Link => link ??= Snip(96, 64, 46, new Vector2(.5f, .5f), p =>
        {
            var c = Color.clear;
            float d = Mathf.Abs(Off(p, new Vector2(-19, 0), new Vector2(19, 0)) - 16) - 7;
            Lay(ref c, Rim, d - 4);
            Lay(ref c, Iron, d);
            Lay(ref c, Steel, Mathf.Max(d + 3, -p.y));
            return c;
        });
        static Sprite LinkSide => linkSide ??= Snip(96, 64, 46, new Vector2(.5f, .5f), p =>
        {
            var c = Color.clear;
            float d = Off(p, new Vector2(-30, 0), new Vector2(30, 0)) - 7;
            Lay(ref c, Rim, d - 4);
            Lay(ref c, Iron, d);
            Lay(ref c, Steel, Mathf.Max(d + 3, -p.y));
            return c;
        });

        /// <summary>Two prongs that bend back towards him who threw it; its pivot is the eye the chain hangs in.</summary>
        static Sprite HookArt => hookArt ??= Snip(224, 224, 112, new Vector2(.14f, .5f), p =>
        {
            var c = Color.clear;
            float eye = Mathf.Abs((p - new Vector2(-80, 0)).magnitude - 14) - 7, bar = Off(p, new Vector2(-64, 0), new Vector2(66, 0)) - 10;
            // Thick in the middle, a point at both ends.
            var q = p - new Vector2(4, 0);
            float turn = Mathf.Atan2(q.y, q.x), most = 1.95f, at = Mathf.Clamp(turn, -most, most), thick = Mathf.Lerp(15, 3, Mathf.Pow(Mathf.Abs(at) / most, 2.2f));
            float prong = (q - new Vector2(Mathf.Cos(at), Mathf.Sin(at)) * 66).magnitude - thick, d = Mathf.Min(prong, Mathf.Min(eye, bar));
            Lay(ref c, Rim, d - 6);
            Lay(ref c, Iron, d);
            Lay(ref c, Steel, Mathf.Max(d + 5, -p.y));
            return c;
        });

        /// <summary>A bit of fishing line; the red float on it.</summary>
        static Sprite Cord => cord ??= Snip(16, 16, 16, new Vector2(0, .5f), p => { var c = Color.clear; Lay(ref c, 0xffffff, Mathf.Abs(p.y) - 5); return c; });
        static Sprite Floater => floater ??= Snip(96, 96, 34, new Vector2(.5f, .5f), p =>
        {
            var c = Color.clear;
            float d = p.magnitude - 34;
            Lay(ref c, Rim, d - 7);
            Lay(ref c, 0xe23b2e, d);
            Lay(ref c, 0xfff4e0, Mathf.Max(d, p.y + 4));
            Lay(ref c, 0xff7a62, (p - new Vector2(-10, 14)).magnitude - 7);
            return c;
        });

        static Sprite SeedArt => seedArt ??= Snip(96, 64, 40, new Vector2(.5f, .5f), p =>
        {
            var c = Color.clear;
            // Round behind, pointed in front.
            float u = Mathf.Clamp01((p.x + 34) / 72), d = Off(p, new Vector2(-14, 0), new Vector2(34, 0)) - Mathf.Lerp(20, 2, Mathf.Clamp01((p.x + 14) / 48));
            Lay(ref c, Rim, d - 5);
            Lay(ref c, 0x4a2a16, d);
            Lay(ref c, 0xe8c78e, Mathf.Max(d + 6, Mathf.Abs(p.y) - 3.5f * (1 - u)));
            return c;
        });

        /// <summary>A stem with two leaves, a little bent; it stands on its pivot.</summary>
        static Sprite StemArt => stemArt ??= Snip(128, 224, 64, new Vector2(.5f, 0), p =>
        {
            var c = Color.clear;
            float bend = 9 * Mathf.Sin((p.y + 112) / 224 * Mathf.PI), stem = Mathf.Abs(p.x + bend) - 7;
            float Leaf(Vector2 at, float turn)
            {
                float s = Mathf.Sin(turn), k = Mathf.Cos(turn);
                var q = p - at;
                q = new Vector2(q.x * k + q.y * s, q.y * k - q.x * s);
                // Between two circles: pointed at both ends.
                return Mathf.Max((q - new Vector2(26, -26)).magnitude, (q - new Vector2(26, 26)).magnitude) - 37;
            }
            float a = Leaf(new Vector2(-4, -56), .55f), b = Leaf(new Vector2(-10, -22), Mathf.PI - .6f), leaf = Mathf.Min(a, b);
            Lay(ref c, Rim, Mathf.Min(stem, leaf) - 5);
            Lay(ref c, 0x2f7d2d, stem);
            Lay(ref c, 0x4da63d, leaf);
            Lay(ref c, 0xabe576, Mathf.Max(leaf + 6, p.x < -4 ? p.y + 14 - .6f * (-p.x - 4) * .9f : p.y + 50 - .55f * p.x));
            return c;
        });

        static Sprite Blossom(int petals, float wide, long leaf, long deep, long heart, long core) => Snip(256, 256, wide, new Vector2(.5f, .5f), p =>
        {
            var c = Color.clear;
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x) * petals * .5f;
            float Petals(float size, float turn) => (r - size * (.70f + .30f * Mathf.Sqrt(Mathf.Abs(Mathf.Cos(a + turn))))) * .8f;
            float back = Petals(112, Mathf.PI * .5f), front = Petals(104, 0);
            Lay(ref c, Rim, Mathf.Min(back, front) - 8);
            Lay(ref c, deep, back);
            Lay(ref c, deep, front - 3);
            Lay(ref c, leaf, front);
            Lay(ref c, deep, r - 58);
            Lay(ref c, heart, r - 52);
            Lay(ref c, core, r - 30);
            return c;
        });
        static Sprite SmallHead => smallHead ??= Blossom(7, 84, 0xff8fb4, 0xd64d86, 0xffd35a, 0x7a3a1c);
        static Sprite SunHead => sunHead ??= Blossom(13, 150, 0xffcf3a, 0xf0861c, 0x8f5527, 0x4e2712);

        SpriteRenderer Put(Sprite s, int order)
        {
            var r = new GameObject("snip").AddComponent<SpriteRenderer>();
            r.transform.SetParent(world, false);
            r.sprite = s;
            Fx.BindTexture(r);
            r.sortingOrder = order;
            return r;
        }

        static void Set(SpriteRenderer r, Vector2 at, float turn, float wide, float tall, float thick = 2.5f)
        {
            r.transform.position = Design.World(at.x, at.y);
            r.transform.localRotation = Quaternion.Euler(0, 0, turn);
            r.transform.localScale = new Vector3(wide, tall, 1);
            MaskClimbScreen.CardOn(r, at.x, RoadStage.Floor, thick, 4);
        }

        static float Points(Vector2 way) => Mathf.Atan2(-way.y, way.x) * Mathf.Rad2Deg;
        static RoadHero Whose(IEnumerable<RoadHero> heroes, int seat)
        {
            foreach (var h in heroes) if (h.Of.Seat == seat) return h;
            return null;
        }

        static Color[] gleam, sunny;
        static Color[] Gleam => gleam ??= MaskClimbScreen.PaperOf(0xffd24a);
        static Color[] Sunny => sunny ??= MaskClimbScreen.PaperOf(0xffb52e);

        // --- The press, and whoever is struck ---

        bool Other(RoadUnit h, int size) => h.Arm == 1 && size < RoadFight.Round;

        /// <summary>A block of the second weapon goes off.</summary>
        void Armed(RoadHero h, int size)
        {
            // He was out on the road with his axe's round block still.
            if (h.Of.Kind == Ram && rush != null) EndRush();
            var floor = new Vector2(h.At.x, RoadStage.Floor);
            if (h.Of.Kind == Ram)
            {
                Raise(PaperShape.Crease, h.Weapon.x, h.Weapon.y, 84 + 22 * size, Horn, .26f, Behind, 14 + 4 * size, thick: 2.8f, more: new Vector4(.24f, 0), up: .04f, glow: .3f);
                PaperLight.RunOut(floor, Light(Ram), .8f + .15f * size, 360 + 260 * size, 170, .45f, 30);
                Dust(h.At.x - 20, h.Floor, 3 + size);
                Sfx.Play("whoosh", 1.15f - .12f * size);
                Sfx.Play("glint", .75f);
                GameRoot.I.Kick(2 + size, 1);
            }
            else if (h.Of.Kind == Frost)
            {
                Sfx.Play("swish", 1.25f - .12f * size);
                PaperLight.Flash(floor, Light(Frost), .5f + .15f * size, 240, .3f, 110);
            }
            else
            {
                var at = h.Weapon;
                Raise(PaperShape.Burst, at.x, at.y, 66 + 16 * size, Ream(Thorn), .26f, Behind, 8, Random.Range(0, 60f), thick: 2.4f, more: new Vector4(0, .66f), up: .04f, glow: .4f);
                Shed(at.x, at.y, 3 + 2 * size, -60, 420, Leaves);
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
            if (kind == Ram)
            {
                Raise(PaperShape.Star, at.x, at.y, small ? 54 : 104, Horn, .22f, Over + 1, turn: Random.Range(0, 45f), thick: 2.4f);
                Sfx.Once("hit", Random.Range(1, 1.2f), .05f);
                return true;
            }
            if (kind == Frost)
            {
                Raise(PaperShape.Star, at.x, at.y, (small ? 60 : 110) + 10 * e.Size, Ream(Frost), .24f, Over + 1, turn: Random.Range(0, 45f), thick: 2.6f, glow: .4f);
                Sfx.Once("hit", Random.Range(.9f, 1.05f), .05f);
                return true;
            }
            if (e.Size < 2) return false;
            bool sun = e.Size == 3;
            Raise(PaperShape.Burst, at.x - 8, at.y, sun ? 128 : 66, sun ? Sunny : Ream(Thorn), .24f, Over + 1, sun ? 11 : 8, Random.Range(0, 60f), thick: 2.4f, more: new Vector4(0, .66f), up: .04f, glow: .5f);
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
            public Vector2 Last;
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
                chains[k.Id] = new Chain { Of = k, By = h, Hook = Put(HookArt, Before + 6), Last = h.Tip,
                    Wake = Hold(Raise(PaperShape.Comet, h.Tip.x, h.Tip.y, 22 + 7 * k.Size, Horn, 1, Before + 2, 9, thick: 2.6f, up: .03f, glow: .5f)) };
            }
            gone.Clear();
            foreach (var kv in chains)
            {
                var c = kv.Value;
                // He is painted before his chain is: his own hook is back in his hand for the first picture without it.
                c.By.Thrown = c.Home + 2 * dt < Reel;
                var hand = c.By.Tip;
                Vector2 tip;
                float slack = 0;
                if (c.Home < 0 && fight.Hooks.Contains(c.Of))
                {
                    float u = Mathf.Clamp01((float)(c.Of.T / RoadHook.Out));
                    tip = new Vector2(Mathf.Max(hand.x + 10, (float)c.Of.Tip), Mathf.Lerp(hand.y, RoadStage.Floor - 58, Soft(0, .5f, u)));
                    // It snakes on its way out, and is pulled tight.
                    slack = c.Of.Comes ? 0 : 16 * Mathf.Sin(u * Mathf.PI);
                    if (c.Of.Comes && c.Wake != null)
                    {
                        c.Wake.Drop(.08f);
                        c.Wake = null;
                        // As far as it goes: there it bites.
                        Raise(PaperShape.Star, tip.x, tip.y, 84 + 22 * c.Of.Size, Horn, .24f, Before + 3, turn: Random.Range(0, 45f), thick: 2.8f, glow: .3f);
                        Sfx.Play("block", 1.35f);
                        GameRoot.I.Kick(-3 - 2 * c.Of.Size, 1);
                    }
                    if (c.Of.Comes && (c.Dusty += Mathf.Abs(tip.x - c.Last.x)) > 88) { c.Dusty = 0; Dust(tip.x + 30, RoadStage.Y(Random.Range(-.8f, .9f)), 3 + c.Of.Size); }
                    c.Last = tip;
                }
                else
                {
                    c.Home = Mathf.Max(0, c.Home) + dt;
                    if (c.Home >= Reel) { gone.Add(kv.Key); continue; }
                    tip = Vector2.Lerp(c.Last, hand, c.Home / Reel);
                }
                var way = tip - hand;
                float turn = way.sqrMagnitude < 4 ? 0 : Points(way), big = .72f + .16f * c.Of.Size;
                Set(c.Hook, tip - way.normalized * 26, turn, big, big, 3);
                if (c.Wake != null) { c.Wake.At = tip; c.Wake.Turn = turn; }
                int many = Mathf.Min(64, Mathf.FloorToInt(Mathf.Max(0, way.magnitude - 26) / LinkEvery));
                while (c.Links.Count < many) c.Links.Add(Put(c.Links.Count % 2 == 0 ? Link : LinkSide, Before + 3 + c.Links.Count % 2));
                var side = new Vector2(-way.y, way.x).normalized;
                for (int i = 0; i < c.Links.Count; i++)
                {
                    bool on = i < many;
                    if (c.Links[i].enabled != on) c.Links[i].enabled = on;
                    if (!on) continue;
                    float along = (i + .5f) * LinkEvery, off = slack * Mathf.Sin(along * .021f - time * 30) + (slack <= 0 ? 1.6f * Mathf.Sin(time * 70 + i * 1.7f) : 0);
                    Set(c.Links[i], hand + way.normalized * along + side * off, turn, 1, 1);
                }
            }
            foreach (int id in gone)
            {
                var c = chains[id];
                c.Wake?.Drop(.05f);
                Object.Destroy(c.Hook.gameObject);
                foreach (var r in c.Links) Object.Destroy(r.gameObject);
                chains.Remove(id);
                c.By.Thrown = false;
            }
        }

        /// <summary>They are there, all in one heap.</summary>
        public void Heaped(float x, int size, int many)
        {
            if (many <= 0) return;
            var at = new Vector2(x + 14, RoadStage.Floor);
            Raise(PaperShape.Crease, at.x, at.y - 64, 130 + 40 * size, Horn, .32f, Over + 2, 16 + 6 * size, thick: 3.2f, more: new Vector4(.26f, 0), up: .04f, glow: .4f);
            Shock(at, Ram, Mathf.Min(2, size));
            Dust(at.x, at.y + 6, 4 + 2 * size);
            Dust(at.x + 60, at.y - 12, 3 + size);
            Shed(at.x, at.y - 40, 4 + 3 * size, 40, 460, clods, false);
            Sfx.Play("thud", .95f - .08f * size);
            Sfx.Play("paper_crush", .8f);
            GameRoot.I.Kick(-2 - 2 * size, 2 + 2 * size);
        }

        // Little stars that go round over whoever lies there dazed: one ring for the whole heap.
        readonly List<CutPiece> dizzy = new List<CutPiece>();
        Vector2 dizzyAt;

        void StepDizzy(float dt)
        {
            float sum = 0, high = 0, left = 0;
            int many = 0;
            foreach (var f in fight.Foes)
            {
                if (f.Down || f.Daze <= 0 || f.Dragged || f.Swung || f.Ice > 0) continue;
                many++;
                sum += (float)f.X;
                high = Mathf.Max(high, (float)f.Of.Tall);
                left = Mathf.Max(left, (float)f.Daze);
            }
            if (many == 0)
            {
                foreach (var p in dizzy) p.Drop(.12f);
                dizzy.Clear();
                return;
            }
            var to = new Vector2(sum / many, RoadStage.Floor - Mathf.Min(230, high) - 34);
            dizzyAt = dizzy.Count == 0 ? to : Vector2.Lerp(dizzyAt, to, 1 - Mathf.Exp(-dt * 14));
            int want = many > 8 ? 6 : many > 2 ? 5 : 4;
            while (dizzy.Count < want) dizzy.Add(Hold(Raise(PaperShape.Star, dizzyAt.x, dizzyAt.y, 38, Gleam, 1, Over + 4, thick: 2, up: .1f, glow: .5f)));
            float wide = 44 + 5 * Mathf.Min(10, many);
            for (int i = 0; i < dizzy.Count; i++)
            {
                float a = time * 6.2f + i * Mathf.PI * 2 / dizzy.Count, near = Mathf.Sin(a);
                var p = dizzy[i];
                p.At = dizzyAt + new Vector2(Mathf.Cos(a) * wide, near * 15);
                p.Size = (34 + 8 * near) * Mathf.Clamp01(.35f + left * 3);
                p.Turn = time * 140 + 40 * i;
                p.Order = Over + (near > 0 ? 6 : 3);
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
            public Vector2 Last;
            public float Home = -1;
            public bool Bit;
        }
        /// <summary>The figure of the monster with this id (RoadScene).</summary>
        public System.Func<int, RoadFoe> Find;
        readonly Dictionary<int, Cast> casts = new Dictionary<int, Cast>();
        const int Bits = 14;
        static readonly Color Silk = Design.Hex(0xeaf8ff);

        void StepCasts(float dt, IEnumerable<RoadHero> heroes)
        {
            foreach (var k in fight.Lines)
            {
                if (casts.ContainsKey(k.Id) || !(Whose(heroes, k.By) is RoadHero h)) continue;
                var c = casts[k.Id] = new Cast { Of = k, By = h, Last = h.Tip, Float = Put(Floater, Before + 5), Hook = Put(HookArt, Before + 4) };
                for (int i = 0; i < Bits; i++)
                {
                    var r = Put(Cord, Before + 3);
                    r.sharedMaterial = Fx.AlphaMaterial;
                    r.color = Silk;
                    c.Line.Add(r);
                }
            }
            gone.Clear();
            foreach (var kv in casts)
            {
                var c = kv.Value;
                var rod = c.By.Tip;
                Vector2 end;
                float sag;
                if (c.Home < 0 && fight.Lines.Contains(c.Of))
                {
                    var u = c.Of.Of;
                    // The nape of his neck.
                    var on = Find?.Invoke(u.Id) is RoadFoe f && f.Made ? f.Heart + new Vector2(0, -.22f * f.Tall) : new Vector2((float)u.X, RoadStage.Floor - (float)(u.High + u.Of.Tall * .7));
                    float bite = Mathf.Clamp01((float)(c.Of.T / RoadCatch.Bites));
                    end = Vector2.Lerp(rod, on, bite);
                    sag = bite < 1 ? -46 : c.Of.Lifts ? 10 : 0;
                    if (bite >= 1 && !c.Bit)
                    {
                        c.Bit = true;
                        Raise(PaperShape.Star, on.x, on.y, 78 + 14 * c.Of.Size, Ream(Frost), .2f, Before + 6, turn: Random.Range(0, 45f), thick: 2.4f, glow: .5f);
                        Sfx.Play("pluck", 1.25f - .15f * c.Of.Size);
                        if (c.Of.Lifts)
                        {
                            c.Trail = Hold(Raise(PaperShape.Comet, on.x, on.y, 34 + 14 * c.Of.Size, Ream(Frost), 1, Over - 5, 10, thick: 3, up: .06f, glow: .7f));
                            Sfx.Play("whoosh", 1.05f - .12f * c.Of.Size);
                            Dust((float)c.Of.X0, RoadStage.Floor, 4 + c.Of.Size);
                        }
                        else GameRoot.I.Kick(-3 - c.Of.Size, 1);
                    }
                    if (c.Trail != null)
                    {
                        var go = end - c.Last;
                        c.Trail.At = end + new Vector2(0, .22f * (float)u.Of.Tall);
                        if (go.sqrMagnitude > 1) c.Trail.Turn = Points(go);
                    }
                    c.Last = end;
                }
                else
                {
                    c.Home = Mathf.Max(0, c.Home) + dt;
                    if (c.Trail != null) { c.Trail.Drop(.1f); c.Trail = null; }
                    if (c.Home >= Reel * 1.4f) { gone.Add(kv.Key); continue; }
                    end = Vector2.Lerp(c.Last, rod, c.Home / (Reel * 1.4f));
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
                }
                var last = end - On(.92f);
                Set(c.Float, On(.86f), 0, 1, 1);
                Set(c.Hook, end - last.normalized * 14, last.sqrMagnitude < 1 ? 0 : Points(last), .3f, .3f);
            }
            foreach (int id in gone)
            {
                var c = casts[id];
                Object.Destroy(c.Float.gameObject);
                Object.Destroy(c.Hook.gameObject);
                foreach (var r in c.Line) Object.Destroy(r.gameObject);
                casts.Remove(id);
            }
        }

        /// <summary>He comes down on them: the road breaks into ice as far as it hurts.</summary>
        public void Slammed(float x, int size, float wide)
        {
            var at = new Vector2(x, RoadStage.Floor);
            CutIn(PaperShape.Flake, at, wide * .9f + 30, Frost, .8f + .25f * size, up: .07f, down: .4f, thick: 3 + .5f * size);
            Raise(PaperShape.Burst, at.x, at.y - 40, 150 + 1.1f * wide, Ream(Frost), .30f + .05f * size, Over, 10 + 3 * size, Random.Range(0, 60f), thick: 3 + .5f * size, more: new Vector4(0, .62f), up: .04f, glow: .8f);
            int many = 3 + 2 * size;
            for (int i = 0; i < many; i++)
            {
                // Splinters of ice all round him, leaning on nobody.
                float a = (i + .5f) / many * Mathf.PI * 2, y = at.y + Mathf.Sin(a) * 30 + 8;
                Raise(PaperShape.Crystals, at.x + Mathf.Cos(a) * wide, y, (50 + 13 * size) * Random.Range(.85f, 1.15f), Crystal, .55f + .18f * size, Design.Depth(y) + 3, 3 + i % 2, wait: .008f * i, thick: 2.6f, up: .07f, down: .28f);
            }
            Shock(at, Frost, size);
            Dust(at.x - 30, at.y + 8, 4 + 2 * size);
            Shed(at.x, at.y - 30, 6 + 5 * size, 120, 520 + 60 * size, Splinters, false);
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
            public float T, Kick;
            public int Spat;
        }
        readonly Dictionary<int, Bloom> blooms = new Dictionary<int, Bloom>();
        const float SmallHigh = 92, SunHigh = 214, Withers = .40f;

        void StepBlooms(float dt)
        {
            foreach (var w in fight.Flowers)
            {
                if (blooms.ContainsKey(w.Id)) continue;
                float y = RoadStage.Y(w.Lane) + (w.Lane > 0 ? 6 : 0);
                // The small ones nearer to us before the heroes' feet, the others behind them.
                int order = w.Lane > 0 ? Before - 4 : w.Big ? Behind - 14 : Behind - 10;
                blooms[w.Id] = new Bloom { Of = w, Stem = Put(StemArt, order), Head = Put(w.Big ? SunHead : SmallHead, order + 1), At = new Vector2((float)w.X, y) };
                Dust((float)w.X, y, w.Big ? 5 : 3);
                Shed((float)w.X, y - 10, w.Big ? 6 : 3, 0, 320, Leaves);
                PaperLight.Flash(new Vector2((float)w.X, y), Light(Thorn), w.Big ? 1.1f : .7f, w.Big ? 320 : 170, .45f, 70);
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
                // Up in a tenth of a second and a little past it; at the end it hangs its head and shrinks into the road.
                float up = Soft(0, .11f, b.T) * (1 + .22f * Mathf.Exp(-b.T * 9) * Mathf.Sin(b.T * 26)), dry = 1 - Mathf.Clamp01((float)w.Left / Withers);
                float high = (w.Big ? SunHigh : SmallHigh) * up * (1 - .55f * dry * dry), sway = 4 * Mathf.Sin(time * 2.3f + w.Id) - 9 * Mathf.Sin(b.Kick * Mathf.PI) - 58 * dry * dry;
                float wide = (w.Big ? 1.25f : .8f) * up, s = Mathf.Sin(-sway * .35f * Mathf.Deg2Rad), hop = 1 + .20f * Mathf.Sin(b.Kick * Mathf.PI);
                Set(b.Stem, b.At, sway * .35f, wide, high / 112);
                // The head sits where the stem ends, and looks at them.
                var top = b.At + new Vector2(s * high, -high * Mathf.Cos(sway * .35f * Mathf.Deg2Rad));
                Set(b.Head, top + new Vector2(6 - 10 * Mathf.Sin(b.Kick * Mathf.PI), 0), sway, .88f * up * hop * (1 - .4f * dry), up * hop * (1 - .4f * dry), 3.2f);
                b.Head.color = b.Stem.color = Color.Lerp(Color.white, new Color(.62f, .50f, .40f), dry);
            }
            foreach (int id in gone)
            {
                var b = blooms[id];
                bool sun = b.Of.Big;
                var at = b.At + new Vector2(0, -(sun ? SunHigh : SmallHigh) * .45f);
                Shed(at.x, at.y, sun ? 9 : 4, 0, 260, sun ? SunLeaves : PinkLeaves);
                // With his second card it bursts, and three seeds more fly out of it.
                if (b.Of.Bursts && b.Of.Left <= 0 && !fight.Lost && !fight.Won)
                {
                    Raise(PaperShape.Burst, at.x, at.y, sun ? 200 : 120, sun ? Sunny : Ream(Thorn), .30f, b.Head.sortingOrder + 1, 11, Random.Range(0, 60f), thick: 3, more: new Vector4(0, .62f), up: .04f, glow: .7f);
                    Sfx.Once("explode", 1.7f, .04f);
                }
                Object.Destroy(b.Stem.gameObject);
                Object.Destroy(b.Head.gameObject);
                blooms.Remove(id);
            }
        }
        static readonly long[] PinkLeaves = { 0xff8fb4, 0xd64d86, 0x62bd4c }, SunLeaves = { 0xffcf3a, 0xf0861c, 0x62bd4c };

        /// <summary>A seed leaves the flower that spits it.</summary>
        void LaunchSeed(Flying v, RoadShot s)
        {
            bool sun = s.Size == 3;
            var at = Place(s);
            Bloom from = null;
            foreach (var b in blooms.Values)
                if (b.Of.Big == sun && (from == null || Mathf.Abs(b.At.x - (float)s.X0) < Mathf.Abs(from.At.x - (float)s.X0))) from = b;
            var mouth = from != null && Mathf.Abs(from.At.x - (float)s.X0) < 60 ? Design.FromWorld(from.Head.transform.position) + new Vector2(16, 0) : at;
            v.Off = mouth - at;
            v.Last = mouth;
            v.Dart = Put(SeedArt, Before);
            v.Dart.transform.localScale = Vector3.one * (sun ? 1.35f : .78f);
            v.Body = Hold(Raise(PaperShape.Comet, mouth.x, mouth.y, sun ? 26 : 13, sun ? Sunny : Ream(Thorn), 1, Over - 6, 9, thick: 2.2f, up: .03f, glow: .6f));
            Raise(PaperShape.Star, mouth.x, mouth.y, sun ? 92 : 48, sun ? Sunny : Ream(Thorn), .16f, Before + 1, turn: Random.Range(0, 45f), thick: 2, up: .03f);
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
