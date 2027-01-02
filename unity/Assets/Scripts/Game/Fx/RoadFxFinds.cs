using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // What comes out of the raccoon's sack, and what two of the three weapons in it do (2027-01-02; the rules: Rules/RoadFinds.cs, RoadStick.cs, RoadChilli.cs; the third: RoadFxBoard.cs; the sack
    // on his back: RoadFoeSack.cs). He falls, the sack lies there open, the weapon goes up out of it, hangs there for a moment with its name and flies to the one it belongs to. Stone's
    // hockey stick: snow shoots along the road to whoever stands in ice, and off that one slides with snow behind it. Thorn's chilli plants: a line of fire runs from Fire's hand to every one
    // of them, and they stand there in flames and spit fire. Pictures: road_sack, road_sack_open, weapon_stick, weapon_chilli, weapon_darts; the pods are cut out here.
    internal sealed partial class RoadFx
    {
        // --- The sack ---

        const string SackFull = "road_sack", SackOpen = "road_sack_open";
        /// <summary>How wide the open sack is on the road and the weapon over it, px; how high that hangs.</summary>
        const float OpenWide = 148, ThingBig = 158, ThingHigh = 196;
        /// <summary>Seconds: the sack is down, the weapon is up, it goes, it is there; the sack is gone.</summary>
        const float SackDown = .15f, ThingUp = .46f, ThingGoes = 2.0f, ThingThere = 2.38f, SackGone = 3.2f;

        /// <summary>One for the raccoon's back; null: there is no such picture.</summary>
        public SpriteRenderer Sack() => Drawn(SackFull) is Sprite art ? Put(art, Over) : null;

        /// <summary>He comes into the picture with it: one hears that he carries something.</summary>
        public void Jingles(Vector2 at)
        {
            Sfx.Once("coin", .78f, .3f);
            Sfx.Once("glint", .8f, .3f);
            Glints(at, Over - 20, 34);
        }

        /// <summary>A glint on something that is worth having.</summary>
        public void Glints(Vector2 at, int order, float size = 22) => Raise(PaperShape.Pow, at.x, at.y, size, Gleam, .30f, order, 4, Random.Range(-10f, 10f), more: new Vector4(0, .24f), up: .07f, down: .16f, line: 2.4f);

        sealed class Spill
        {
            public SpriteRenderer Open, Thing;
            public Vector2 At, From, Now;
            public float Age, Glint;
            public int Kind;
            public bool Up, Given;
            public PaperLight.Lamp Lamp;
        }
        Spill spill;

        /// <summary>A weapon has come out of the sack and is not with its hero yet: the board after the fight waits for that.</summary>
        public bool Spilling => spill != null && !spill.Given && spill.Thing != null;
        /// <summary>So long its name stands over it, seconds.</summary>
        public const float NameStays = ThingGoes + .15f;

        /// <summary>He has fallen: the sack comes down where he stood, and what was in it goes up. Where its name is written then, over it, stage px.</summary>
        public Vector2 Dropped(RoadEvent e, RoadFind find)
        {
            double x = e.X, z = e.Z;
            // (Felled out in the water: it comes down at the edge of the deck.)
            double far = System.Math.Sqrt((x - RoadFight.Start) * (x - RoadFight.Start) + z * z), most = RoadFight.Rim - 70;
            if (Around && far > most) (x, z) = (RoadFight.Start + (x - RoadFight.Start) * most / far, z * most / far);
            var at = RoadStage.At(x, z);
            EndSpill();
            spill = new Spill { At = at, Kind = find.Kind, From = at - new Vector2(0, 30), Now = at - new Vector2(0, 30) };
            if (Drawn(SackOpen) is Sprite open) spill.Open = Put(open, Design.Depth(at.y) + 4);
            if (Drawn(RoadTold.WeaponArt(find.Kind, find.Arm)) is Sprite art)
            {
                spill.Thing = Put(art, Before + 40);
                spill.Thing.enabled = false;
            }
            spill.Lamp = PaperLight.Hold(at, Design.Hex(0xffd98a), .8f, 420, 150);
            Sfx.Play("crinkle", .8f);
            StepSpill(0, null);
            return at - new Vector2(0, ThingHigh + ThingBig * .5f + 24);
        }

        void StepSpill(float dt, IEnumerable<RoadHero> heroes)
        {
            var s = spill;
            if (s == null) return;
            bool had = s.Age >= SackDown;
            s.Age += dt;
            if (s.Open != null)
            {
                // Down it comes, flat for a blink, and lies; at the end it sinks together.
                float fall = Mathf.Clamp01(s.Age / SackDown), lies = s.Age - SackDown, gone = Mathf.Clamp01((s.Age - SackGone) / .2f);
                float flat = lies < 0 ? 1 : 1 - .34f * Mathf.Exp(-lies * 13) * Mathf.Cos(lies * 30), wide = OpenWide * Mathf.Lerp(.7f, 1, fall) * (2 - flat) * (1 - .3f * gone);
                var size = Art.Size(s.Open.sprite);
                float tall = OpenWide * size.y / Mathf.Max(1, size.x) * flat * (1 - gone);
                Fit(s.Open, s.At - new Vector2(0, tall * .5f - 6 + 84 * (1 - fall * fall)), 0, wide, tall);
            }
            if (!had && s.Age >= SackDown)
            {
                Dust(s.At.x, s.At.y, 6);
                Sfx.Play("thud", 1.2f);
                Sfx.Play("rare", 1);
                Glow(s.At, Design.Hex(0xffd98a), 1.6f, 420, .8f, 140);
            }
            if (s.Thing == null) { if (s.Age > SackGone + .2f) EndSpill(); return; }
            float up = s.Age - SackDown;
            if (up >= 0 && !s.Given)
            {
                if (!s.Up) { s.Up = true; s.Thing.enabled = true; for (int i = 0; i < 5; i++) Glints(s.From + Random.insideUnitCircle * 46 - new Vector2(0, 20), Before + 38, 30); }
                // Out of the sack, a little too high, and there it hangs; then off to whoever it is for.
                float u = Mathf.Clamp01(up / (ThingUp - SackDown)), over = 1 + 2.1f * (u - 1) * (u - 1) * (u - 1) + 1.1f * (u - 1) * (u - 1);
                var hangs = s.At - new Vector2(0, Mathf.LerpUnclamped(30, ThingHigh, over) + (u >= 1 ? 5 * Mathf.Sin((s.Age - ThingUp) * 4.4f) : 0));
                float big = ThingBig * Mathf.LerpUnclamped(.2f, 1, over), turn = 5 * Mathf.Sin(s.Age * 3.1f);
                float goes = Mathf.Clamp01((s.Age - ThingGoes) / (ThingThere - ThingGoes));
                s.Now = hangs;
                if (goes > 0)
                {
                    var to = Takes(heroes, s.Kind);
                    goes *= goes;
                    s.Now = Vector2.Lerp(hangs, to?.At ?? hangs - new Vector2(0, 400), goes) - new Vector2(0, 120 * goes * (1 - goes));
                    big *= 1 - .62f * goes;
                    turn -= 200 * goes;
                    if (goes >= 1)
                    {
                        s.Given = true;
                        s.Thing.enabled = false;
                        s.Lamp?.Drop();
                        if (to != null) { to.Paid(); Glints(to.At, RoadHero.Top + 30, 46); }
                        Sfx.Play("equip", .9f);
                    }
                }
                var art = Art.Size(s.Thing.sprite);
                float k = big / Mathf.Max(1, Mathf.Max(art.x, art.y));
                Set(s.Thing, s.Now, turn, k, k);
                if (s.Lamp != null) s.Lamp.At = new Vector2(s.Now.x, s.At.y);
                s.Glint += dt;
                if (s.Glint > .16f && !s.Given)
                {
                    s.Glint = 0;
                    Glints(s.Now + Random.insideUnitCircle * big * .52f, Before + 42);
                }
            }
            if (s.Age > SackGone + .2f) EndSpill();
        }

        /// <summary>Whose it is, if he walks along; else the first who still stands takes it with him.</summary>
        static RoadHero Takes(IEnumerable<RoadHero> heroes, int kind)
        {
            RoadHero first = null;
            if (heroes != null)
                foreach (var h in heroes)
                {
                    if (h.Of.Down) continue;
                    if (h.Of.Kind == kind) return h;
                    first ??= h;
                }
            return first;
        }

        void EndSpill()
        {
            if (spill == null) return;
            Stow(spill.Open);
            Stow(spill.Thing);
            spill.Lamp?.Drop();
            spill = null;
        }

        /// <summary>He comes in this fight: the pictures he needs, behind the black.</summary>
        internal static IEnumerable<string> SackArts(int loot)
        {
            if (loot < 0) yield break;
            var find = RoadFinds.All[loot];
            yield return SackFull;
            yield return SackOpen;
            yield return RoadTold.WeaponArt(find.Kind, find.Arm);
        }

        /// <summary>A few px small in the pictures behind the black, so that the graphics card has them before he comes.</summary>
        void FirstFinds(Vector2 at)
        {
            void Shown(Sprite art)
            {
                if (art == null) return;
                var r = Put(art, Over);
                Set(r, at, 0, .03f, .03f);
                firstFaces.Add(r);
            }
            foreach (string key in SackArts(fight.Loot)) Shown(Drawn(key));
            if (Heats) { Shown(Pods); Shown(BigPods); }
        }

        void AheadFinds()
        {
            if (fight.Loot >= 0 || Heats || Boarding) while (snips.Count < 64) Stow(NewSnip());
        }

        // --- Stone's hockey stick ---

        static readonly Color[] SnowInk = Inks(0x7fb4dd, 0xc8e7f8, 0xf1fbff, 0xffffff);
        static readonly long[] Snow = { 0xffffff, 0xe4f8ff, 0xbfe2f6 };

        sealed class Puck { public RoadFoe Of; public CutPiece Trail; public Vector2 From; public float Shed, Puffs; }
        readonly List<Puck> pucks = new List<Puck>();
        CutPiece shot;
        int shotIn;

        /// <summary>The blade sweeps over the road.</summary>
        void Swings(int size)
        {
            Sfx.Play("swish", 1.1f - .1f * size);
            Sfx.Play("tok", .7f);
        }

        /// <summary>He has struck one that stands in ice: snow shoots along the road from his stick to it, and off it slides.</summary>
        public void Shoots(RoadHero h, RoadFoe f, RoadEvent e)
        {
            var from = new Vector2(h.At.x + 64 * h.Way, h.Floor + 4);
            var to = f.Feet + new Vector2(0, 3);
            var way = to - from;
            float thick = 9 + 3 * e.Size;
            // (On the road they stand one behind the other: one line as far as the last of them. All around each has his own.)
            if (!Around && shot != null && shot.Alive && shotIn == Time.frameCount)
            {
                if (way.magnitude > shot.More.x) { shot.At = to; shot.More.x = way.magnitude; shot.Turn = Points(way); }
            }
            else shot = Raise(PaperShape.Streak, to.x, to.y, thick, SnowInk, .30f, Around ? Design.Depth(Mathf.Max(to.y, from.y)) + 8 : Before - 2, turn: Points(way), more: new Vector4(way.magnitude, 0), up: .02f, down: .22f);
            shotIn = Time.frameCount;
            // Where it was struck: the blade knocks the ice.
            Shed(to.x, to.y - 30, 3 + e.Size, 90, 330, Splinters, Form.Shard, .9f);
            Raise(PaperShape.Puff, to.x - 24 * Away(f), to.y + 2, 40 + 6 * e.Size, SnowInk, .30f, Design.Depth(to.y) + 2);
            Sfx.Once("tok", Random.Range(.80f, .92f), .03f);
            Sfx.Once("shatter", 1.7f, .05f);
            var p = new Puck { Of = f, From = to };
            p.Trail = Hold(Raise(PaperShape.Streak, to.x, to.y, 11, SnowInk, 1, f.Fig.Order - 2, more: new Vector4(8, 0), up: .02f));
            pucks.Add(p);
        }

        void StepPucks()
        {
            for (int i = pucks.Count - 1; i >= 0; i--)
            {
                var p = pucks[i];
                var f = p.Of;
                if (!f.Made || f.Of.Down || !f.Of.Puck)
                {
                    p.Trail.Drop(.20f);
                    // It comes to a halt: the snow before it flies on.
                    if (f.Made) Raise(PaperShape.Puff, p.Trail.At.x + 20 * Away(f), p.Trail.At.y, 46, SnowInk, .30f, Design.Depth(p.Trail.At.y) + 2);
                    pucks.RemoveAt(i);
                    continue;
                }
                var at = f.Feet + new Vector2(0, 4);
                var way = at - p.From;
                float gone = way.magnitude, half = (float)f.Of.Wide * .7f;
                if (gone < 1) continue;
                way /= gone;
                p.Trail.At = at - way * half;
                p.Trail.More.x = Mathf.Min(gone, 210);
                p.Trail.Turn = Points(way);
                p.Trail.Order = f.Fig.Order - 2;
                p.Trail.Age = Mathf.Min(p.Trail.Age, .5f);
                if (gone - p.Shed > 64) { p.Shed = gone; Shed(at.x - way.x * half, at.y - 8, 1, -60, 240, Snow, Form.Lump, .55f); }
                if (gone - p.Puffs > 92) { p.Puffs = gone; Raise(PaperShape.Puff, at.x - way.x * (half + 12), at.y + 3, 30, SnowInk, .26f, Design.Depth(at.y) + 1); }
            }
        }

        // --- Thorn's chilli plants, and the fire Fire sets to them ---

        bool Heats
        {
            get
            {
                foreach (var h in fight.Heroes) if (h.Kind == Thorn && h.Arm == 2) return true;
                return false;
            }
        }

        static Sprite pods, bigPods;
        /// <summary>Three pods that stand up out of their green cap; five of them on the big one. (Its middle is where the stem ends.)</summary>
        static Sprite Pods => pods ??= PodHead(3, 30, 92);
        static Sprite BigPods => bigPods ??= PodHead(5, 27, 158);

        static Sprite PodHead(int many, float apart, float wide) => Snip(256, 256, wide, new Vector2(.5f, .5f), p =>
        {
            var c = Color.clear;
            float line = 1.9f * 256 / wide;
            var foot = new Vector2(0, -58);
            // From the outer ones in to the middle one, which lies before them.
            for (int i = 0; i < many; i++)
            {
                int rank = i == many - 1 ? 0 : (many - 1 - i + 1) / 2, side = rank == 0 ? 0 : i % 2 == 0 ? -1 : 1;
                float turn = side * rank * apart * Mathf.Deg2Rad, tall = rank == 0 ? 158 : rank == 1 ? 140 : 116;
                var q = p - foot;
                // In the pod's own way: `u` along it, `v` across; its point leans outwards.
                float u = q.x * Mathf.Sin(turn) + q.y * Mathf.Cos(turn), v = q.x * Mathf.Cos(turn) - q.y * Mathf.Sin(turn), t = Mathf.Clamp01(u / tall);
                v -= (side == 0 ? 9 : 15 * side) * t * t;
                float d = new Vector2(v, u - t * tall).magnitude - Mathf.Lerp(25, 3.5f, Mathf.Pow(t, 1.5f));
                d *= .92f;
                Lay(ref c, Rim, d - line);
                Lay(ref c, 0x94141f, d);
                Lay(ref c, 0xd62a1c, Mathf.Max(d + 1, -v - 9 + 7 * t));
                Lay(ref c, 0xff8a63, Mathf.Max(d + 9, Mathf.Abs(v - 8 + 6 * t) - 3.2f));
            }
            // The cap they grow out of.
            var at = p - foot;
            float cap = Mathf.Max(new Vector2(at.x * .72f, at.y + 8).magnitude - 34, at.y - 13 - 7 * Mathf.Abs(Mathf.Sin(at.x * .085f)));
            Lay(ref c, Rim, cap - line);
            Lay(ref c, 0x2f7d2d, cap);
            Lay(ref c, 0x8fd05a, Mathf.Max(cap + 3, -at.y * .8f - at.x * .55f - 2));
            return c;
        });
        static readonly long[] PodBits = { 0xd62a1c, 0x94141f, 0x62bd4c };

        /// <summary>A plant that burns: flames stand on its pods, and it is red-hot until it withers.</summary>
        void Burns(Bloom b, Vector2 top, float up, float dry)
        {
            bool big = b.Of.Big;
            if (b.Of.Lit && b.Flames.Count == 0)
                for (int i = 0; i < (big ? 3 : 1); i++) b.Flames.Add(Hold(Raise(PaperShape.Tongue, top.x, top.y, 10, FireInk, 1, b.Head.sortingOrder + 1 + i % 2, 3, up: .05f, line: 3)));
            for (int i = 0; i < b.Flames.Count; i++)
            {
                var p = b.Flames[i];
                float side = b.Flames.Count == 1 ? 0 : i - 1, beat = 1 + .16f * Mathf.Sin(time * 17 + b.Of.Id * 2.1f + i * 1.7f);
                p.At = top + new Vector2(side * 42, (big ? 10 : 8) + 14 * Mathf.Abs(side));
                p.Size = (big ? side == 0 ? 128 : 88 : 74) * up * beat * (1 - dry);
                p.Age = Mathf.Min(p.Age, .5f);
            }
            if (b.Of.Lit) b.Head.color = Color.Lerp(new Color(1.28f, .98f, .74f), new Color(.24f, .18f, .18f), dry);
        }

        void Dies(Bloom b)
        {
            foreach (var p in b.Flames) p.Drop(.10f);
            b.Flames.Clear();
        }

        /// <summary>Fire's block goes off: a line of fire runs from his hand to this plant, and it stands in flames.</summary>
        public void Kindled(RoadHero h, RoadEvent e)
        {
            bool big = e.Size >= 3;
            var at = blooms.TryGetValue(e.Who, out var b) ? Design.FromWorld(b.Head.transform.position) : RoadStage.At(e.X, e.Z) - new Vector2(0, big ? 200 : 86);
            var from = h.Weapon;
            var way = at - from;
            Raise(PaperShape.Streak, at.x, at.y, big ? 17 : 12, FireInk, .30f, Before + 4, turn: Points(way), more: new Vector4(way.magnitude, 0), up: .03f, down: .22f);
            Boom(at.x, at.y, big ? 92 : 50, .30f, Before + 5, big ? 9 : 7);
            Glow(new Vector2(at.x, RoadStage.At(e.X, e.Z).y), Light(Fire), big ? 1.3f : .8f, big ? 360 : 220, .45f, 90);
            Shed(at.x, at.y, big ? 7 : 3, 120, 460, Embers, Form.Spark);
            Sfx.Once("fireball", 1.2f, .05f);
            Sfx.Once("burn", .9f, .05f);
        }

        /// <summary>The burning plant this ball comes from: the nearest to where it sets out.</summary>
        Bloom Burner(RoadShot s, bool big)
        {
            Bloom from = null;
            foreach (var b in blooms.Values)
                if (b.Of.Hot && b.Of.Big == big && (from == null || Apart(b, s) < Apart(from, s))) from = b;
            return from != null && Apart(from, s) < 60 ? from : null;
        }

        /// <summary>A ball of fire leaves the plant that spits it.</summary>
        void LaunchPepper(Flying v, RoadShot s)
        {
            bool big = s.Size >= 2;
            var at = Place(s);
            var from = Burner(s, big);
            if (from != null) { from.Kick = 1; if (Around) from.To = s.X0 < from.Of.X ? -1 : 1; }
            var mouth = from != null ? Design.FromWorld(from.Head.transform.position) + new Vector2(14 * from.To, -10) : at;
            v.Off = mouth - at;
            v.Last = mouth;
            v.Dart = Hold(Raise(PaperShape.Ball, mouth.x, mouth.y, big ? 24 : 14, FireInk, 1, Before));
            v.Body = Hold(Raise(PaperShape.Streak, mouth.x, mouth.y, big ? 15 : 9, FireInk, 1, Over - 6, more: new Vector4(big ? 130 : 84, 0), up: .02f));
            Raise(PaperShape.Pow, mouth.x, mouth.y, big ? 58 : 32, FireInk, .15f, Before + 1, 7, Random.Range(0, 50f), more: new Vector4(.2f, .5f), down: 0);
            Sfx.Once("spits", big ? .7f : Random.Range(.95f, 1.15f), .05f);
        }

        /// <summary>It comes down and bursts among them.</summary>
        void PepperLands(Vector2 at, int size)
        {
            bool big = size >= 2;
            Boom(at.x, at.y - (big ? 44 : 30), big ? 104 : 56, big ? .34f : .26f, Over, big ? 10 : 7);
            if (big) Lay(PaperShape.Scorch, at, 84, Burnt, .6f, up: .1f, down: .4f);
            for (int i = 0; i < (big ? 3 : 1); i++) FlameAt(at + new Vector2(big ? -52 + 52 * i : Random.Range(-12f, 12f), 4), big ? 84 : 52, .02f * i, .42f);
            Shed(at.x, at.y - 30, big ? 4 : 1, 130, 420, Embers, Form.Spark);
            Sfx.Once("burn", big ? .8f : Random.Range(1.15f, 1.35f), .05f);
            if (big) Sfx.Once("explode", 1.5f, .08f);
        }
    }
}
