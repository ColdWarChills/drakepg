using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // What flies about when the Mammoth has to sneeze (its rules: Rules/RoadSneeze.cs, its body: RoadFoeSneeze.cs): flakes and feathers go round and into its trunk with every breath,
    // out comes a cloud that rolls over whoever stands before it, and a heap of snow stays on every head it went over. Drawing only: under that snow a hero does what is pressed.
    internal sealed partial class RoadFx
    {
        static readonly Color[] GaleInk = Inks(Line, 0x7fa3cf, 0xbdd5ed, 0xffffff), WispInk = Inks(0x9fbfe2, 0xd6e6f5, 0xffffff, 0xffffff);
        static readonly long[] Flakes = { 0xffffff, 0xe4eff9, 0xc6daee }, Plumes = { 0x3d4a68, 0xf6f2ea, 0x55648a };

        // --- It breathes in ---

        /// <summary>One flake or feather on its way into the trunk.</summary>
        sealed class Speck { public SpriteRenderer R; public RoadFoe Into; public Vector2 From, Over; public float Age, Life, Size, Spin; public bool Behind; }
        const int SpecksABlow = 34;
        readonly List<Speck> specks = new List<Speck>(2 * SpecksABlow);
        readonly Stack<Speck> specksReady = new Stack<Speck>();

        /// <summary>Whoever breathes in now, how many breaths it has begun and how much has gone in; or whose air runs out, and how much of that one has seen.</summary>
        sealed class Cold { public RoadFoe Of; public int Breaths, Specks; public float Wisps; }
        readonly List<Cold> colds = new List<Cold>();

        Cold ColdOf(RoadFoe f)
        {
            foreach (var c in colds) if (c.Of == f) return c;
            return null;
        }

        void Breathes(RoadFoe f)
        {
            var c = ColdOf(f);
            if (c == null) colds.Add(c = new Cold { Of = f });
            c.Breaths = c.Specks = 0;
        }

        static void HushBreaths() { Sfx.Hush("gasp_1"); Sfx.Hush("gasp_2"); Sfx.Hush("gasp_3"); }

        /// <summary>How hard a breath pulls at this one, 0 to 1: at whoever stands behind it, the nearer the more.</summary>
        public float Draught(RoadFoe f)
        {
            float most = 0;
            foreach (var c in colds)
            {
                float g = c.Of.Breath, off = f.Feet.x - c.Of.Feet.x;
                if (g < 0 || off < -40 || off > 460) continue;
                most = Mathf.Max(most, (.35f + .65f * RoadFoe.Draws(g)) * MaskClimbScreen.Smooth(0, .06f, g) * (1 - MaskClimbScreen.Smooth(250, 460, off)));
            }
            return most;
        }

        /// <summary>px between its front and whom it stands before.</summary>
        public float RoomBefore(RoadFoe f) => Around || fight.Front == null ? 999 : (float)(f.Of.X - f.Of.Wide - fight.Front.X - fight.Front.Wide);

        void StepColds(float dt)
        {
            for (int i = colds.Count - 1; i >= 0; i--)
            {
                var c = colds[i];
                float g = c.Of.Breath;
                if (g < 0)
                {
                    // The breath it was in is over, whatever ended it.
                    if (c.Breaths > 0) { HushBreaths(); c.Breaths = 0; if (c.Of.Of.Down && c.Of.Air > .3f) Sfx.Play("deflate", 1.2f); }
                    if (!c.Of.Leaking) { colds.RemoveAt(i); continue; }
                    // Out it goes in little puffs, wherever the trunk points. (In ice nothing does.)
                    if (c.Of.Of.Ice > 0 || (c.Wisps -= dt) > 0) continue;
                    c.Wisps += .042f;
                    Vector2 from = c.Of.TrunkTip, push = c.Of.TrunkWay * 330;
                    var puff = Raise(PaperShape.Puff, from.x, from.y, 17 + 15 * c.Of.Air, GaleInk, .28f, Over + 7, up: .03f, down: .16f, line: 3);
                    puff.Move = (p, d) => p.At = from + push * Mathf.Sqrt(p.U) * .5f;
                    continue;
                }
                while (c.Breaths < RoadFoe.Breaths.Length && g >= RoadFoe.Breaths[c.Breaths].x)
                {
                    c.Breaths++;
                    Sfx.Play("gasp_" + c.Breaths);
                    for (int k = 0; k < 3; k++) Wisp(c.Of, k);
                }
                // As much goes in as the trunk swells.
                float drawn = 0;
                foreach (var b in RoadFoe.Breaths) drawn += b.z * Mathf.Clamp01((g - b.x) / (b.y - b.x - .05f));
                while (c.Specks < SpecksABlow * Mathf.Min(1, drawn)) { c.Specks++; Draw(c.Of, c.Specks % 3 == 0); }
            }
            for (int i = specks.Count - 1; i >= 0; i--)
            {
                var s = specks[i];
                s.Age += dt;
                float u = s.Age / s.Life;
                bool still = s.Into.Fig != null && s.Into.Breath >= 0;
                if (u >= 1 || !still && u > .5f)
                {
                    Stow(s.R);
                    specks.RemoveAt(i);
                    specksReady.Push(s);
                    continue;
                }
                // Slowly off the ground, faster and faster, and small at the end.
                float e = u * u * (.6f + .4f * u);
                Vector2 to = s.Into.TrunkTip, at = Vector2.Lerp(Vector2.Lerp(s.From, s.Over, e), Vector2.Lerp(s.Over, to, e), e);
                float size = s.Size * MaskClimbScreen.Smooth(0, .18f, u) * (1 - .72f * e);
                Set(s.R, at, s.Spin * s.Age, size, size);
                // From behind it comes over the big one's head.
                if (s.Behind) s.R.sortingOrder = Over + (u > .35f ? 6 : 2);
            }
        }

        void Draw(RoadFoe into, bool behind)
        {
            var s = specksReady.Count > 0 ? specksReady.Pop() : new Speck();
            Vector2 tip = into.TrunkTip, feet = into.Feet;
            bool plume = behind || Random.value < .3f;
            if (behind)
            {
                s.From = feet + new Vector2(Random.Range(90f, 380f), -Random.Range(30f, 90f));
                s.Over = feet + new Vector2(Random.Range(-90f, 60f), -into.Tall * Random.Range(1.25f, 1.5f));
            }
            else
            {
                // Snow from the road before it, and what falls through the air.
                float off = Random.Range(120f, 340f);
                s.From = new Vector2(tip.x - off, Random.value < .6f ? RoadStage.Y(Random.Range(-1f, 1.2f)) : tip.y - Random.Range(20f, 170f));
                s.Over = Vector2.Lerp(s.From, tip, .55f) + new Vector2(0, s.From.y > tip.y ? -Random.Range(90f, 210f) : Random.Range(60f, 170f));
            }
            s.Into = into;
            s.Behind = behind;
            s.Age = 0;
            s.Life = Random.Range(.36f, .52f);
            s.Size = (plume ? 1.5f : 1.15f) * Random.Range(.75f, 1.2f);
            s.Spin = Random.Range(300f, 700f) * (Random.value < .5f ? 1 : -1);
            s.R = Put(Of(plume ? Form.Feather : Form.Lump), Over + 6);
            var hues = plume ? Plumes : Flakes;
            s.R.color = Design.Hex(hues[Random.Range(0, hues.Length)]);
            // (Until its first step nobody sees it.)
            Set(s.R, s.From, 0, 0, 0);
            specks.Add(s);
        }

        // A line of the air itself.
        void Wisp(RoadFoe into, int k)
        {
            Vector2 tip = into.TrunkTip, from = tip + new Vector2(-Random.Range(210f, 330f), (k - 1) * Random.Range(70f, 110f) + 20);
            var w = Raise(PaperShape.Streak, from.x, from.y, 5, WispInk, .30f, Over + 5, wait: .05f * k, more: new Vector4(110, 0), up: .05f, down: .14f, line: 2);
            w.Move = (p, d) =>
            {
                float u = p.U;
                var to = into.TrunkTip;
                p.At = Vector2.Lerp(from, to, u * u);
                p.Turn = Points(to - from);
            };
        }

        /// <summary>Its ring was broken too early: the air runs out of the trunk, and that is all.</summary>
        public void Leaks(RoadFoe f)
        {
            var c = ColdOf(f);
            if (c == null) colds.Add(c = new Cold { Of = f });
            c.Breaths = 0;
            c.Wisps = 0;
            HushBreaths();
            Sfx.Play("deflate", Mathf.Lerp(1.3f, .95f, f.Air));
        }

        // --- Out it comes ---

        /// <summary>So long the cloud takes to where it goes.</summary>
        const float Rushes = .24f;
        /// <summary>It reaches whoever stands `off` px of `all` on its way after so many seconds.</summary>
        internal static float Arrives(float off, float all) => Rushes * (1 - Mathf.Sqrt(1 - Mathf.Clamp01(off / Mathf.Max(1, all))));

        /// <summary>The cloud: out of the end of `f`'s trunk, or (null) from the wall back; `half` px high to both sides out there.</summary>
        void Cloud(RoadFoe f, Vector2 from, Vector2 to, float half, int order, float life = .68f)
        {
            var c = Raise(PaperShape.Gale, from.x, from.y, (to - from).magnitude, GaleInk, life, order, 20, Points(to - from), more: new Vector4(.02f, 0, 24, half), up: 0, down: .26f);
            c.Move = (p, dt) =>
            {
                // As long as it still blows its beginning is where the trunk is.
                if (f != null && f.Fig != null && p.Age < .15f && f.Of.Rolls <= 0) from = f.TrunkTip;
                p.At = from;
                p.Size = (to - from).magnitude;
                p.Turn = Points(to - from);
                float u = Mathf.Clamp01(p.Age / Rushes);
                p.More = new Vector4(1 - (1 - u) * (1 - u), .72f * MaskClimbScreen.Smooth(.13f, life - .06f, p.Age), 24 + 30 * u, half * (.78f + .22f * u));
            };
            // Its light, and the loose snow it takes along on the ground.
            Vector2 mid = Vector2.Lerp(from, to, .5f);
            Glow(mid, new Color(.80f, .90f, 1), 1.1f, (to - from).magnitude * .7f, .5f, 90);
            PaperLight.Ripple(new Vector2(mid.x, RoadStage.Floor), 1.4f, (to - from).magnitude * .6f, 60, .5f, 24);
            float way = to.x < from.x ? -1 : 1, all = Mathf.Abs(to.x - from.x);
            for (int i = 0; i < 6; i++)
            {
                float off = all * (.12f + .16f * i);
                var at = new Vector2(from.x + way * off, RoadStage.Y(i % 2 == 0 ? .7f : -.4f));
                var puff = Raise(PaperShape.Puff, at.x, at.y, 40 + 5 * i, dustInk, .36f, Design.Depth(at.y) + 3, wait: Arrives(off, all));
                puff.Move = (p, dt) => p.At = at + new Vector2(way * 90 * Mathf.Sqrt(p.U), 0);
            }
        }

        // What it blows along: bits of snow and feathers. They fly with it, not up out of the ground.
        void Along(Vector2 from, float way, int many)
        {
            Shed(from.x + 30 * way, from.y + 20, many, 1050 * way, 260, Flakes, Form.Lump, .9f);
            Shed(from.x + 30 * way, from.y, many / 2, 900 * way, 330, Plumes, Form.Feather, 1.1f);
        }

        /// <summary>Its ring is shut: over all three of them, or up to the wall.</summary>
        void Sneezes(RoadFoe f, bool stopped)
        {
            HushBreaths();
            var tip = f.TrunkTip;
            f.Sneeze(1);
            Sfx.Play("sneeze");
            if (stopped)
            {
                Cloud(f, tip, new Vector2(wallAt + 44, RoadStage.Floor - 118), 96, Behind + 1, .36f);
                Shed(wallAt + 40, RoadStage.Floor - 120, 6, 200, 360, Crumbles, Form.Chip);
                GameRoot.I.Kick(5, 5);
                return;
            }
            Cloud(f, tip, GaleTo(), 128, Before + 34);
            Along(tip, -1, 12);
            foreach (var h in fight.Heroes) if (!h.Down) Snows(h, SnowComes(f, h));
            GameRoot.I.Kick(-12, 5);
        }

        // Past the last of them.
        Vector2 GaleTo()
        {
            float last = wallAt;
            foreach (var h in fight.Heroes) if (!h.Down) last = Mathf.Min(last, (float)h.X);
            return new Vector2(last - 210, RoadStage.Floor - 100);
        }

        /// <summary>So long this one's sneeze takes to him.</summary>
        public float SnowComes(RoadFoe f, RoadUnit to)
        {
            float tip = f.TrunkTip.x;
            return Arrives(Mathf.Abs(tip - (float)to.X), Mathf.Abs(tip - GaleTo().x));
        }

        /// <summary>The wall stood: it comes back, over the one who sneezed and all who are with it.</summary>
        public void Blown(RoadFoe f, float far)
        {
            var from = new Vector2(wallAt + 30, RoadStage.Floor - 118);
            Cloud(null, from, new Vector2((float)(f.Of.X + f.Of.Wide) + far, RoadStage.Floor - 104), 146, Over - 4);
            Along(from, 1, 14);
            Sfx.Play("slash", .5f);
            GameRoot.I.Kick(11, 6);
        }

        /// <summary>So long that takes to whoever stands at `x`.</summary>
        public float GustComes(RoadFoe f, float x)
        {
            float from = wallAt + 30;
            return Arrives(Mathf.Max(0, x - from), (float)(f.Of.X + f.Of.Wide + f.Of.Of.Blunder) - from);
        }

        /// <summary>Its head is knocked round, with all the air still in it.</summary>
        void KnockedRound(RoadFoe f)
        {
            HushBreaths();
            f.Knocked();
            var cheek = f.Feet + new Vector2(-110 * Away(f), -f.Tall * .62f);
            Raise(PaperShape.Pow, cheek.x, cheek.y, 104, HurtInk, .24f, Over + 6, 9, Random.Range(0, 40f), more: new Vector4(.3f, .5f), up: .03f, down: 0);
            Shed(cheek.x, cheek.y, 6, 120, 420, Flakes, Form.Lump, .8f);
            Sfx.Play("slap", .7f);
            Sfx.Play("thud", .8f);
            // Its breath is caught. (That is no breath any more which ends with its ring.)
            var c = ColdOf(f);
            if (c != null) c.Breaths = 0;
            Sfx.Play("gasp_2", 1.3f);
        }

        /// <summary>And out it comes the wrong way, over its own.</summary>
        void SneezesOnIts(RoadFoe f, Vector2 to, float half)
        {
            var tip = f.TrunkTip;
            float way = to.x < tip.x ? -1 : 1;
            HushBreaths();
            f.Sneeze(-way);
            Sfx.Play("sneeze", .96f);
            Cloud(f, tip, to, half, Over + 9);
            Along(tip, way, 14);
            GameRoot.I.Kick(12 * way, 5);
        }

        // --- What stays on their heads ---

        sealed class Cap { public RoadUnit On; public SpriteRenderer R; public float Age, Wait; }
        readonly List<Cap> caps = new List<Cap>();
        const float CapStays = 1.35f, CapFalls = .16f;

        // Where it lies on each head, how wide it is (px of the sheet he is drawn on, heroes.json). Ears, horns and the crown's tips look out of it.
        static readonly Dictionary<int, Vector3> Crowns = new Dictionary<int, Vector3>
        {
            { Stone, new Vector3(225, 74, 430) }, { Bow, new Vector3(778, 116, 420) }, { Fire, new Vector3(286, 186, 330) }, { Ram, new Vector3(385, 104, 300) },
            { Thorn, new Vector3(318, 122, 440) }, { Frost, new Vector3(292, 150, 360) }, { Hyena, new Vector3(392, 176, 330) }, { Hare, new Vector3(431, 339, 340) },
            { Mosquito, new Vector3(365, 318, 380) }, { Llama, new Vector3(300, 238, 360) }
        };

        static Sprite capArt;
        const float CapWide = 200;
        /// <summary>A cap of snow, 200 units wide, its foot in the picture's lower quarter.</summary>
        static Sprite CapArt => capArt ??= Snip(224, 144, 224, new Vector2(.5f, .26f), p =>
        {
            var c = Color.clear;
            float d = CapOff(p);
            Lay(ref c, Rim, d - 6);
            Lay(ref c, 0x9dbce0, d);
            Lay(ref c, 0xd3e3f3, Mathf.Max(d, CapOff(p + new Vector2(5, 7))));
            Lay(ref c, 0xffffff, Mathf.Max(d, CapOff(p + new Vector2(10, 17)) + 3));
            return c;
        }, 1.4f);
        // Lumps on a wavy foot, a little drip over the brow.
        static readonly Vector3[] CapLumps = { new Vector3(-66, -22, 27), new Vector3(-36, -4, 37), new Vector3(4, 14, 44), new Vector3(42, -2, 36), new Vector3(70, -24, 24), new Vector3(-50, -36, 15), new Vector3(22, -38, 17) };
        static float CapOff(Vector2 p)
        {
            float d = 999;
            foreach (var l in CapLumps) d = Mathf.Min(d, (p - new Vector2(l.x, l.y)).magnitude - l.z);
            return d;
        }

        void Snows(RoadUnit on, float wait)
        {
            if (!Crowns.ContainsKey(on.Kind)) return;
            foreach (var had in caps) if (had.On == on) { had.Age = 0; return; }
            caps.Add(new Cap { On = on, Wait = wait });
        }

        void StepCaps(float dt, IEnumerable<RoadHero> heroes)
        {
            for (int i = caps.Count - 1; i >= 0; i--)
            {
                var s = caps[i];
                if (s.Wait > 0 && (s.Wait -= dt) > 0) continue;
                var h = Whose(heroes, s.On.Seat);
                if (h == null || s.On.Down || s.Age > CapStays + CapFalls)
                {
                    Stow(s.R);
                    caps.RemoveAt(i);
                    continue;
                }
                if (s.R == null)
                {
                    s.R = Put(CapArt, h.Order + 2);
                    h.Reel();
                }
                float was = s.Age;
                s.Age += dt;
                var crown = Crowns[s.On.Kind];
                Vector2 left = h.Head(new Vector2(crown.x - 100, crown.y)), right = h.Head(new Vector2(crown.x + 100, crown.y)), at = (left + right) * .5f;
                float falls = Mathf.Clamp01((s.Age - CapStays) / CapFalls), size = (right - left).magnitude * crown.z / (200 * CapWide) * (1 + .22f * Mathf.Exp(-s.Age * 9) * Mathf.Cos(s.Age * 34));
                // Off it slides, over his brow, and is in bits.
                if (was < CapStays && s.Age >= CapStays) { Shed(at.x + 16, at.y, 4, 60, 150, Flakes, Form.Lump, .8f, Mathf.Max(0, h.Floor - at.y)); Sfx.Once("thud", 1.7f, .2f); }
                s.R.sortingOrder = h.Order + 2;
                Set(s.R, at + new Vector2(30, 26) * falls, Points(right - left) - 34 * falls, size * (1 - .7f * falls), size * (1 - .7f * falls));
            }
        }

        // --- Ready before it comes ---

        void AheadColds()
        {
            int most = 0;
            foreach (var wave in fight.Stop.Waves) foreach (var (kind, many) in wave) if (RoadKits.Foes[kind].Sneezes) most = Mathf.Max(most, many);
            if (most == 0) return;
            _ = CapArt;
            while (specksReady.Count < most * SpecksABlow) specksReady.Push(new Speck());
            int want = snips.Count + most * SpecksABlow + 3;
            while (snips.Count < want) Stow(NewSnip());
        }
    }
}
