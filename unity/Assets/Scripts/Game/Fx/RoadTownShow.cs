using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// Somebody shows on the square what a block of his does (2026-12-24, his "inspect things"): the pointer is on it on his page
    /// (RoadTownPage), he strikes, and it happens beside him out of the same paper as on the road (RoadFx): the wall stands as
    /// long as it stands there, the ice as long as it holds. What flies goes up into the night, over the others' heads.
    /// </summary>
    internal sealed class RoadTownShow
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Lightning = 4, Frost = 5, Stone = 6, Ram = 8;
        /// <summary>In front of everybody on the square.</summary>
        const int Over = RoadHero.Top + 60;

        /// <summary>Something that flies: a dart, a ball, or both.</summary>
        sealed class Flight
        {
            public Vector2 From, To, Last;
            public float Time, T, Arc, Small, Big, Spin;
            public int Dart = -1;
            public float DartSize;
            public Color[] Inks;
            public PaperShape Shape = PaperShape.Comet;
            public Vector4 More;
            public Action Lands;
            public bool Off;
            public SpriteRenderer Seen;
            public CutPiece Body;
        }

        readonly Transform world;
        readonly VisualElement layer;
        VisualElement words;
        readonly PaperStack cuts;
        readonly Func<IEnumerable<RoadHero>> three;
        readonly List<Flight> flights = new List<Flight>();
        readonly List<SpriteRenderer> herd = new List<SpriteRenderer>();
        // What stands on the ground of it: the next one does not begin among it.
        readonly List<CutPiece> raised = new List<CutPiece>();
        RoadHero who;
        int? stood;
        CutPiece wake;
        double wasOut;
        float dusty;
        bool turned;

        /// <summary>`layer`: where the numbers rise; `three`: the ones who go now (Thorn's leaves are for them).</summary>
        public RoadTownShow(Transform world, VisualElement layer, Func<IEnumerable<RoadHero>> three)
        {
            this.world = world;
            this.layer = layer;
            words = Ui.Rect(layer, 0, 0, 1280, 720, Color.clear);
            this.three = three;
            if (PaperStack.Ready) cuts = new PaperStack(world);
        }

        public RoadHero Who => who;

        /// <summary>He shows this block (1 to 3 joined, 4: his round one); what he was showing is cut short.</summary>
        public void Play(RoadHero hero, int size)
        {
            Stop();
            who = hero;
            // In front of all the others, for as long as he shows it.
            stood = hero.Layer;
            hero.Layer = RoadHero.Top + 40;
            int big = Mathf.Min(size, 3);
            var u = hero.Of;
            bool runs = u.Kind == Ram;
            u.Doing = RoadAct.Skill;
            u.Size = size;
            u.T = u.Out = 0;
            u.Wind = runs ? 0 : .20;
            u.Tail = runs ? size >= RoadFight.Round ? 1.5 : .56 + .1 * big : .34 + .06 * big;
            u.Struck = runs;
            wasOut = 0;
            turned = false;
            if (runs) Storms(big, size >= RoadFight.Round); else Sfx.Once("swish", 1.1f - .1f * big, .05f);
        }

        /// <summary>He stands again; what is in the air is gone, what stands on the ground shuts.</summary>
        public void Stop()
        {
            foreach (var f in flights) Drop(f);
            flights.Clear();
            foreach (var p in raised) if (p.Alive) p.End(.12f);
            raised.Clear();
            // The numbers of the block before would be read as this one's.
            if (words.childCount > 0)
            {
                var old = words;
                words = Ui.Rect(layer, 0, 0, 1280, 720, Color.clear);
                Anim.Float(1, 0, .12f, u => old.style.opacity = u, Ease.Linear).OnComplete(() => old.RemoveFromHierarchy());
            }
            EndRun();
            if (who == null) return;
            who.Of.Doing = RoadAct.None;
            who.Of.Out = 0;
            who.Layer = stood;
            who = null;
        }

        /// <summary>Everything is gone at once.</summary>
        public void Clear()
        {
            Stop();
            cuts?.Clear();
        }

        public void Step(float dt)
        {
            cuts?.Step(dt);
            for (int i = flights.Count - 1; i >= 0; i--) if (!Fly(flights[i], dt)) flights.RemoveAt(i);
            if (who == null) return;
            var u = who.Of;
            u.T += dt;
            if (!u.Struck && u.T >= u.Wind) { u.Struck = true; Strike(); }
            if (u.Kind == Ram) Run(dt);
            if (who == null || u.T < u.Wind + u.Tail) return;
            u.Doing = RoadAct.None;
            u.Out = 0;
            EndRun();
            who.Layer = stood;
            who = null;
        }

        // --- Paper ---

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
            raised.Add(p);
            return cuts != null ? cuts.Add(p) : p;
        }

        static float Turn(Vector2 way) => Mathf.Atan2(-way.y, way.x) * Mathf.Rad2Deg;

        static void Drop(Flight f)
        {
            if (f.Seen != null) Object.Destroy(f.Seen.gameObject);
            f.Body?.Drop(.08f);
        }

        bool Fly(Flight f, float dt)
        {
            f.T += dt;
            if (f.T < 0) return true;
            if (!f.Off)
            {
                f.Off = true;
                f.Last = f.From;
                if (f.Dart >= 0) f.Seen = MaskClimbScreen.DartOf(world, f.Dart, Over + 6);
                if (f.Seen != null) f.Seen.transform.localScale = Vector3.one * f.DartSize;
                if (f.Inks != null)
                {
                    f.Body = Raise(f.Shape, f.From.x, f.From.y, f.Small, f.Inks, 1, Over + 4, f.Shape == PaperShape.Burst ? 18 : 9, Turn(f.To - f.From), thick: 3.4f, more: f.More, glow: .9f);
                    f.Body.Held = true;
                }
            }
            float u = Mathf.Clamp01(f.T / f.Time);
            var at = Vector2.Lerp(f.From, f.To, u) + new Vector2(0, -4 * f.Arc * u * (1 - u));
            var way = at - f.Last;
            if (way.sqrMagnitude < .01f) way = f.To - f.From;
            f.Last = at;
            if (f.Seen != null)
            {
                f.Seen.transform.position = Design.World(at.x, at.y);
                f.Seen.transform.localRotation = Quaternion.Euler(0, 0, Turn(way));
                MaskClimbScreen.CardOn(f.Seen, at.x, RoadTownStage.Feet, 2.5f, 4, own: 1);
            }
            if (f.Body != null)
            {
                f.Body.At = at;
                f.Body.Size = Mathf.Lerp(f.Small, f.Big, u);
                f.Body.Turn = f.Spin != 0 ? f.T * f.Spin : Turn(way);
                // Whole until it is there: past that age a burst gets its hole.
                f.Body.Age = Mathf.Min(f.Body.Age, .28f);
            }
            if (u < 1) return true;
            Drop(f);
            f.Lands?.Invoke();
            return false;
        }

        void Say(Vector2 at, double much, int size, float wait = 0) => RoadNumbers.Pop(words, at, Math.Max(1, (int)Math.Round(much)).ToString(), who.Of.Kind, size, wait);

        // --- What each of them does ---

        double Might => who.Of.Might;

        void Strike()
        {
            var u = who.Of;
            int size = u.Size, big = Mathf.Min(size, 3);
            bool own = size >= RoadFight.Round;
            float b = who.Big;
            var feet = new Vector2((float)u.X, who.Floor);
            who.Skill(size);
            PaperLight.Flash(feet + new Vector2(40, 0), Light(u.Kind), .7f + .2f * big, 200 + 90 * big, .4f + .1f * big, 90);
            if (big == 3) PaperLight.RunOut(feet, Light(u.Kind), .9f, 1100, 260, .9f, 40);
            GameRoot.I.Kick(0, 1 + big);
            if (u.Kind == Stone) { Wall(feet, size, b); if (u.Arm == 1 && !own) Storm(feet, size, b); }
            else if (u.Kind == Frost) Ice(feet, size, b);
            else if (u.Kind == Thorn) Roots(feet, size, b);
            else if (u.Kind == Fire && !own && u.Arm == 1) Flames(feet, size, b);
            else if (u.Kind == Fire) Ball(size, own, b);
            else Shoot(size, own, b);
        }

        // Stone's pale card, as in the fight.
        static Color[] spike;
        static Color[] Spike => spike ??= MaskClimbScreen.Sheets(new long[] { 0xfff4dc, 0x7d6a55, 0xcdb892, 0xf3e6c6 }, 1);

        /// <summary>The wall, for as long as it stands on the road.</summary>
        void Wall(Vector2 feet, int size, float b)
        {
            float x = feet.x + 76 * b, life = (float)RoadFight.WallTime[size - 1] + .1f;
            // Lower than on the road: here he is what is looked at.
            b *= .8f;
            void Stand(PaperShape shape, float dx, float dy, float high, int count, float wait) =>
                Raise(shape, x + dx * b, feet.y + (10 + dy) * b, high * b, Spike, life, Over + (int)dy, count, wait: wait, thick: 4, up: .05f, down: .16f);
            if (size >= RoadFight.Round)
            {
                Stand(PaperShape.Crystals, 30, -9, 226, 5, 0);
                Stand(PaperShape.Crystals, 4, -2, 188, 4, .04f);
                Stand(PaperShape.Crystals, 52, 3, 202, 5, .07f);
                Stand(PaperShape.Crystals, 24, 9, 150, 5, .10f);
                Sfx.Play("quake", 1);
            }
            else
            {
                if (size == 3) Stand(PaperShape.Slabs, 34, -9, 216, 5, 0);
                if (size >= 2) Stand(PaperShape.Slabs, 18, -3, size == 3 ? 194 : 182, 4, 0);
                Stand(PaperShape.Slabs, 28, 6, 146 + 8 * size, 3, size > 1 ? .03f : 0);
            }
            PaperLight.Ripple(new Vector2(x, feet.y), .5f + .4f * Mathf.Min(size, 3), 260 + 90 * size, 40, .6f, 24);
            MaskClimbScreen.BlowSound(Stone, size >= 3);
        }

        /// <summary>Lightning out of it, from one to the next, through the sky over the others' heads.</summary>
        void Storm(Vector2 feet, int size, float b)
        {
            int n = size == 1 ? 3 : size == 2 ? 5 : 8;
            float way = feet.x > 640 ? -1 : 1, wide = .5f + .5f * b;
            var at = feet + new Vector2(86, -150) * b;
            for (int i = 0; i < n; i++)
            {
                var to = new Vector2(feet.x + way * (24 + 62 * i) * wide + Random.Range(-8f, 8f), Mathf.Max(60, feet.y - 240 * b - (i % 2 == 0 ? 74 : 12)));
                Bolt(at, to, 7.5f + 2.5f * size, .06f + .035f * i);
                if (i == n - 1 || n < 4) Say(to + new Vector2(0, -8), RoadFight.Does(Stone, size, Might, 1), size, .06f + .035f * i);
                at = to;
            }
            Sfx.Play("zap", 1.25f - .12f * size);
        }

        void Bolt(Vector2 a, Vector2 b, float thick, float wait)
        {
            var d = b - a;
            float len = Mathf.Max(30, d.magnitude);
            Raise(PaperShape.Bolt, a.x, a.y, len, Ream(Lightning), .34f, Over + 12, thick, Turn(d), wait, 3.2f, new Vector4(Mathf.Clamp(24 / len, .04f, .16f), 0), .03f, .2f, glow: 1);
            Raise(PaperShape.Burst, b.x, b.y, 40 + 2.2f * thick, Ream(Lightning), .3f, Over + 13, 8, Random.Range(0, 60f), wait + .02f, 2.6f, new Vector4(0, .74f), .04f, glow: .8f);
        }

        /// <summary>He throws it up over the roofs; his round one is a sun.</summary>
        void Ball(int size, bool own, float b)
        {
            int big = Mathf.Min(size, 3);
            var from = who.Lands(big);
            var to = new Vector2((float)who.Of.X, who.Floor) + (own ? new Vector2(120, -286) : new Vector2(140 + 12 * big, -262 - 6 * big)) * b;
            // Beside his page, never under it.
            float wide = (own ? 216 : 24 + 48 * size) * b;
            to.x = Mathf.Min(to.x, 890 - .7f * wide);
            double hits = RoadFight.Does(Fire, size, Might);
            Raise(PaperShape.Burst, from.x, from.y, (48 + 14 * big) * b, Ream(Fire), .3f, Over + 2, 8 + 2 * big, Random.Range(0, 60f), more: new Vector4(0, .6f), glow: .7f);
            Sfx.Play(big == 3 ? "charge" : "fireball", big == 3 ? .9f : 1.15f - .12f * size);
            flights.Add(new Flight
            {
                From = from, To = to, Time = own ? .5f : .24f, Arc = own ? 0 : 26, Inks = Ream(Fire), Small = (own ? 54 : 14 + 7 * big) * b, Big = (own ? 124 : 14 + 14 * size) * b,
                Shape = own ? PaperShape.Burst : PaperShape.Comet, More = own ? new Vector4(0, .62f) : default, Spin = own ? 130 : 0,
                Lands = () =>
                {
                    float life = own ? .6f : .32f + .08f * size;
                    Raise(PaperShape.Burst, to.x, to.y, wide, Ream(Fire), life, Over + 8, 9 + 3 * big, Random.Range(0, 60f), thick: 2.6f + .8f * big, more: new Vector4(0, .60f), glow: .9f);
                    if (big == 3) Raise(PaperShape.Burst, to.x, to.y, wide * .56f, Ream(Fire), life, Over + 9, 12, wait: .06f, thick: 5, more: new Vector4(0, .55f), glow: .9f);
                    PaperLight.Flash(new Vector2(to.x, RoadTownStage.Feet), Light(Fire), .8f + .3f * big, 300 + 130 * big, .5f, 160);
                    if (who != null) Say(to, hits, size);
                    Sfx.Play("explode", 1.3f - .15f * big);
                    GameRoot.I.Kick(1, 2 + 2 * big);
                }
            });
            Hold(own ? .9 : .5);
        }

        /// <summary>He stays in his blow until what he threw is there: its number is his.</summary>
        void Hold(double seconds) => who.Of.Tail = Math.Max(who.Of.Tail, seconds);

        /// <summary>His lantern: small flames that wait on the ground before him.</summary>
        void Flames(Vector2 feet, int size, float b)
        {
            int n = RoadFight.Count(Fire, size, 1);
            var p = who.Lands(size);
            Raise(PaperShape.Burst, p.x, p.y, (48 + 14 * size) * b, Ream(Fire), .3f, Over + 2, 8 + 2 * size, Random.Range(0, 60f), more: new Vector4(0, .6f), glow: .7f);
            for (int i = 0; i < n; i++)
            {
                float y = feet.y + (4 + 9 * ((i * 5 + size) % 7 - 3) / 3f) * b;
                Raise(PaperShape.Flame, feet.x + (62 + 17 * i) * b, y, 60 * b, Ream(Fire), 1.5f + .05f * (i % 5), Over + Mathf.RoundToInt(y - feet.y), wait: .04f + .014f * i, thick: 2.2f, up: .14f, down: .3f);
            }
            PaperLight.Flash(feet + new Vector2(62 + 8.5f * n, 0) * b, Light(Fire), 1, 170 + 12 * n, 1.6f, 70);
            Sfx.Play("fireball", 1.35f - .12f * size);
            Sfx.Once("burn", 1.4f, .05f);
        }

        // Where his arrows burst in the sky, from the first on.
        static readonly Vector2[] Stars =
            { new Vector2(0, 0), new Vector2(-64, -46), new Vector2(66, 34), new Vector2(58, -58), new Vector2(-120, 6), new Vector2(118, -14), new Vector2(-8, -104), new Vector2(-28, 58) };

        void Shoot(int size, bool own, float b)
        {
            int big = Mathf.Min(size, 3);
            var from = who.Lands(big);
            var feet = new Vector2((float)who.Of.X, who.Floor);
            Raise(PaperShape.Star, from.x, from.y, (own ? 140 : 70 + 20 * big) * b, Ream(Bow), .32f, Over + 2, turn: Random.Range(-14f, 14f), thick: 3, glow: .6f);
            Sfx.Play(size == 1 ? "whoosh" : "gust", size == 1 ? 1.15f : size == 2 ? 1 : .85f);
            double hits = RoadFight.Does(Bow, size, Might, who.Of.Arm);
            if (own)
            {
                var to = feet + new Vector2(372, -290) * b;
                flights.Add(new Flight
                {
                    From = from, To = to, Time = .22f, Dart = Bow, DartSize = 2.5f * b, Inks = Ream(Bow), Small = 50 * b, Big = 50 * b,
                    Lands = () =>
                    {
                        Raise(PaperShape.Star, to.x, to.y, 280 * b, Ream(Bow), .5f, Over + 8, turn: Random.Range(-16f, 16f), thick: 4.5f, glow: .9f);
                        Raise(PaperShape.Burst, to.x, to.y, 180 * b, Ream(Bow), .4f, Over + 7, 13, Random.Range(0, 60f), more: new Vector4(0, .5f), glow: .7f);
                        PaperLight.Flash(new Vector2(to.x, RoadTownStage.Feet), Light(Bow), 1.6f, 640, .5f, 150);
                        if (who != null) Say(to, hits, 4);
                        Sfx.Play("crit", .85f);
                        GameRoot.I.Kick(6, 3);
                    }
                });
                Hold(.5);
                return;
            }
            if (who.Of.Arm == 1)
            {
                // One bolt out of the picture; where it goes through somebody a star is left.
                var way = new Vector2(1, -.60f);
                int through = size == 1 ? 3 : size == 2 ? 7 : 9;
                float far = 780;
                flights.Add(new Flight { From = from, To = from + way * far, Time = .34f, Dart = Bow, DartSize = (1.45f + .25f * size) * b, Inks = Ream(Bow), Small = (26 + 8 * size) * b, Big = (26 + 8 * size) * b });
                for (int i = 0; i < through; i++)
                {
                    float d = (96 + 58 * i) * b;
                    var at = from + way * d;
                    if (at.y < 40) break;
                    Raise(PaperShape.Star, at.x, at.y, (66 + 12 * size) * b, Ream(Bow), .5f, Over + 8, turn: Random.Range(-20f, 20f), wait: .34f * d / far, thick: 2.4f, glow: .5f);
                    if (size == 1 || i == through - 1 || i == 0) Say(at + new Vector2(0, -26 * b), hits, size, .34f * d / far);
                }
                Sfx.Play("crit", 1.3f - .1f * size);
                return;
            }
            int n = RoadFight.Count(Bow, size, 0);
            for (int i = 0; i < n; i++)
            {
                var to = feet + (new Vector2(352, -262) + Stars[i % Stars.Length]) * b;
                float wait = .045f * i;
                bool last = i == n - 1;
                flights.Add(new Flight
                {
                    From = from, To = to, Time = .2f, T = -wait, Dart = Bow, DartSize = (1.3f + .1f * size) * b, Inks = Ream(Bow), Small = (24 + 2 * size) * b, Big = (24 + 2 * size) * b,
                    Lands = () =>
                    {
                        Raise(PaperShape.Star, to.x, to.y, 100 * b, Ream(Bow), .3f, Over + 8, turn: Random.Range(-20f, 20f), thick: 2.4f, glow: .6f);
                        if (who != null) Say(to, hits, 1);
                        if (last) PaperLight.Flash(new Vector2(to.x, RoadTownStage.Feet), Light(Bow), .6f + .2f * size, 300 + 80 * size, .4f, 150);
                        Sfx.Once("hit", Random.Range(1.05f, 1.25f), .05f);
                    }
                });
            }
            Hold(.28 + .045 * n);
        }

        /// <summary>Ice out of the ground, for as long as it holds.</summary>
        void Ice(Vector2 feet, int size, float b)
        {
            bool own = size >= RoadFight.Round;
            int big = Mathf.Min(size, 3), n = own ? 5 : 1 + big;
            for (int i = 0; i < n; i++)
                Raise(PaperShape.Crystals, feet.x + (76 + 58 * i) * b, feet.y + (i % 2 == 0 ? 2 : 13) * b, (76 + 12 * big + (own ? 22 : 0)) * b * Random.Range(.9f, 1.12f), MaskClimbScreen.Card(MaskClimbScreen.CrystalCard),
                    (float)RoadFight.Ices(size), Over + (i % 2 == 0 ? 2 : 13), 4 + i % 2, wait: .03f * i, thick: 2.6f, up: .11f, down: .3f);
            Sfx.Play("freeze", 1.25f - .13f * big);
        }

        /// <summary>Roots out of the ground, and leaves for the three.</summary>
        void Roots(Vector2 feet, int size, float b)
        {
            bool own = size >= RoadFight.Round;
            int big = Mathf.Min(size, 3), n = own ? 5 : 1 + big;
            for (int i = 0; i < n; i++)
                Raise(own ? PaperShape.Briar : PaperShape.Thorns, feet.x + (66 + 52 * i) * b, feet.y + (i % 2 == 0 ? 2 : 12) * b, (own ? 150 : 82 + 22 * big) * b * Random.Range(.88f, 1.12f),
                    MaskClimbScreen.Card(MaskClimbScreen.ThornCard), .7f + .15f * big, Over + (i % 2 == 0 ? 2 : 12), own ? 5 : 3 + big / 2, wait: .025f * i, thick: 2.6f, up: .11f, down: .3f);
            string much = "+" + (int)Math.Round(RoadFight.Heals(size, Might));
            foreach (var h in three())
            {
                Raise(PaperShape.Crease, h.At.x, h.At.y + 8, 100 + 18 * big, Ream(Thorn), .55f, Over - 90, 18 + 4 * big, Random.Range(0, 30f), .12f, 2.6f, new Vector4(.2f, 0), .08f, glow: .4f);
                PaperLight.Flash(new Vector2(h.At.x, h.Floor), Light(Thorn), .8f, 220, .6f, 100);
                RoadNumbers.Pop(words, new Vector2(h.At.x, h.At.y - h.Side * .5f - 18), much, Thorn, 0, .12f);
            }
            Sfx.Play("rip", 1.2f - .12f * big);
            Sfx.Once("heal", 1.15f - .08f * big, .1f);
        }

        // --- Ram: out along the square and back in one leap; his round one goes through the whole picture ---

        // The ivory of his horns.
        static Color[] horn;
        static Color[] Horn => horn ??= MaskClimbScreen.Sheets(new long[] { 0x5a2c16, 0xb9743c, 0xf0c486, 0xfff0d0, 0xffffff }, .15f);
        static readonly Vector2[] Herds = { new Vector2(-84, -8), new Vector2(-160, 7), new Vector2(-240, -4), new Vector2(-322, 9), new Vector2(-404, -7) };

        void Storms(int big, bool own)
        {
            who.Skill(big);
            Sfx.Play("dash", 1.2f - .1f * big);
            GameRoot.I.Kick(2 + big, 1);
            if (!own) return;
            for (int i = 0; i < Herds.Length; i++)
            {
                var r = new GameObject("herd").AddComponent<SpriteRenderer>();
                r.transform.SetParent(world, false);
                herd.Add(r);
            }
            Sfx.Play("boss_charge", 1.5f);
        }

        static double Soft(double u) => u * u * (3 - 2 * u);

        void Run(float dt)
        {
            var u = who.Of;
            bool own = u.Size >= RoadFight.Round;
            int big = Mathf.Min(u.Size, 3);
            float b = who.Big;
            double p = Math.Min(1, u.T / u.Tail), x = u.X, far = own ? 1420 - x : Math.Min((150 + 120 * big) * b, 1180 - x);
            if (p < .5) { double q = p / .5; u.Out = far * (own ? q : 1 - (1 - q) * (1 - q)); }
            else u.Out = own ? (-190 - x) * (1 - (p - .5) / .5) : far * (1 - Soft((p - .5) / .5));
            double go = u.Out - wasOut;
            wasOut = u.Out;
            var at = new Vector2((float)(x + u.Wide * b + u.Out), who.Floor);
            if (go > 0 && go < 420)
            {
                wake ??= Raise(PaperShape.Comet, at.x, at.y - 90 * b, (40 + 11 * big) * b, Horn, 1, who.Order - 1, 9, thick: 3, up: .05f, glow: .6f);
                wake.Held = true;
                wake.At = at + new Vector2(-6, -90) * b;
                if ((dusty += (float)go) > 90) { dusty = 0; Raise(PaperShape.Cloud, at.x - 70 * b, at.y + 2, 60 * b, Horn, .4f, who.Order + 1, thick: 2, flat: .62f); }
            }
            else if (p >= .5 && !turned)
            {
                turned = true;
                wake?.Drop(.12f);
                wake = null;
                if (!own)
                {
                    Raise(PaperShape.Crease, at.x + 8, at.y - 56 * b, (120 + 50 * big) * b, Horn, .36f + .05f * big, Over, 18 + 7 * big, thick: 3.2f, more: new Vector4(.24f, 0), glow: .4f);
                    PaperLight.Ripple(at, .5f + .4f * big, 260 + 90 * big, 40, .5f, 24);
                    Say(at + new Vector2(4, -120 * b), RoadFight.Does(Ram, u.Size, Might), u.Size);
                    MaskClimbScreen.BlowSound(Ram, big == 3);
                    GameRoot.I.Kick(3 + 2 * big, 2 + big);
                }
            }
            for (int i = 0; i < herd.Count; i++) who.Like(herd[i], Herds[i] * b, .92f, who.Order + (Herds[i].y > 0 ? 2 : -2), own && p < .5);
        }

        void EndRun()
        {
            wake?.Drop(.12f);
            wake = null;
            foreach (var r in herd) if (r != null) Object.Destroy(r.gameObject);
            herd.Clear();
        }
    }
}
