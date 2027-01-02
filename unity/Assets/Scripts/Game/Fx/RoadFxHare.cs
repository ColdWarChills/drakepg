using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The hare's great stamp (2026-12-26, the designer's "Build the chaser"; its rules: Rules/RoadHare.cs, how he stands on it: RoadRide.cs, those it has flattened: RoadFoeFlat.cs,
    // his bell: RoadFxBell.cs). One thing is to be seen of a chase, and it is big: he comes down on them, once. His face is printed on the ground there, whoever was under it is
    // flat, and on them stands one number. What flies on from there is folded out of whoever fell.
    internal sealed partial class RoadFx
    {
        const int Hare = RoadFight.Hare;
        static readonly Color[] JadeInk = Inks(0x0c7a68, 0x14c8a2, 0xa5f2e0, 0xffffff);
        static readonly long[] Jades = { 0x22d6a0, 0x14a585, 0x9df5de };

        /// <summary>The pictures, px of the files (scripts/climb_hare_things.py): how big they are; half as wide as what the stamp presses, and the middle of that; where its handle
        /// stands, the handle's own foot; half as wide as the seal.</summary>
        const float BaseWide = 800, BaseTall = 330, BaseHalf = 381, BaseMid = 238, GripWide = 200, GripTall = 380, GripFoot = 358, SealSide = 560, SealHalf = 262;
        /// <summary>The handle in his fist: so big he stands beside it on the stamp, so big it was in his hand.</summary>
        const float GripRides = .247f, GripRests = .10f;
        /// <summary>Seconds his seal stays on the ground, and to be gone: it dries at once. (Four of them lay on the round deck for a second, louder than everybody on it.)</summary>
        const float SealStays = .22f, SealGoes = .75f, SealInk = .72f;
        /// <summary>A little one of the two that leap along: so big, half as wide as its stamp, px.</summary>
        const float LittleBig = .5f, LittleHalf = 74;
        const float PlaneWide = 76;
        static readonly string[] HareArts = { "road_stamp_base", "road_stamp_grip", "road_stamp_print", "road_plane", "road_plane_eyes", "road_bell", "road_bell_leg" };

        /// <summary>He is among those who go.</summary>
        bool Stamping
        {
            get
            {
                foreach (var h in fight.Heroes) if (h.Kind == Hare) return true;
                return false;
            }
        }

        static void PaintHare()
        {
            _ = ZedArt;
            foreach (string key in HareArts) Drawn(key);
        }

        // His pictures behind the black, a few px small, as the hyena's.
        void FirstHare(Vector2 at)
        {
            if (!Stamping) return;
            void Shows(Sprite art)
            {
                if (art == null) return;
                var r = Put(art, Over);
                Set(r, at, 0, .03f, .03f);
                firstFaces.Add(r);
            }
            foreach (string key in HareArts) Shows(Drawn(key));
            Shows(ZedArt);
            foreach (var h in fight.Heroes) if (h.Kind != Hare) Shows(BlockOf(h.Kind));
        }

        void AheadHare()
        {
            if (!Stamping) return;
            while (snips.Count < 64) Stow(NewSnip());
            while (sealsReady.Count < 10) sealsReady.Push(new Seal());
            while (knocksReady.Count < 3) knocksReady.Push(new Knock());
            while (zedsReady.Count < 4) zedsReady.Push(new Zed());
            while (smallsReady.Count < 4) smallsReady.Push(new Small());
            while (ringersReady.Count < 5) ringersReady.Push(new Ringer());
        }

        // --- The stamp ---

        sealed class Stamp
        {
            public SpriteRenderer Base, Grip, Shade;
            public bool On => Base != null;
        }
        readonly Stamp mount = new Stamp();

        bool Mounts(Stamp s, bool on)
        {
            if (s.On == on) return on;
            if (on)
            {
                if (!(Drawn("road_stamp_base") is Sprite low) || !(Drawn("road_stamp_grip") is Sprite grip)) return false;
                s.Base = Put(low, Over);
                s.Grip = Put(grip, Over);
                s.Shade = RoadFoe.TakeShade(world);
                return true;
            }
            Stow(s.Base);
            Stow(s.Grip);
            if (s.Shade != null) RoadFoe.Give(s.Shade, world);
            s.Base = s.Grip = s.Shade = null;
            return false;
        }

        /// <summary>The stamp `high` px over this spot of the ground, `half` px wide to each side, so much of it pressed flat; `grip`: how big its handle is, `aside`: so far from the
        /// middle it stands, px.</summary>
        void Stands(Stamp s, Vector2 ground, float high, float half, float squash, float grip, int order, float aside = 0)
        {
            float k = half / BaseHalf, wide = k * (1 + .30f * squash), tall = k * (1 - squash);
            var low = ground - new Vector2(0, high);
            Fit(s.Base, low - new Vector2(0, (BaseMid - BaseTall * .5f) * tall), 0, BaseWide * wide, BaseTall * tall);
            Fit(s.Grip, low - new Vector2(-aside, half * RoadRide.Face * (1 - squash) + (GripFoot - GripTall * .5f) * grip), 0, GripWide * grip, GripTall * grip);
            s.Base.sortingOrder = order;
            s.Grip.sortingOrder = order + 1;
            RoadHero.Oval(s.Shade, ground.x, ground.y + 2, 2.1f * half, high, 1);
        }

        void StepHares(float dt, IEnumerable<RoadHero> heroes)
        {
            RoadHero h = null;
            foreach (var one in heroes) if (one.Ride != null) h = one;
            StepRide(h);
            StepZeds(h, dt);
            StepKnocks(dt);
            StepLittles(h, dt);
            StepBells(h, dt);
            StepSeals(dt);
        }

        // Whose bell was under him a picture ago.
        SpriteRenderer slung, slungShade;
        float falling;

        void StepRide(RoadHero h)
        {
            var ride = h?.Ride;
            bool on = ride != null && ride.Grow > 0 && h.Bodied, bell = on && ride.Bell;
            // (Come down it is a thing of its own.)
            Slings(h, bell && !(h.Of.Leap != null && h.Of.Leap.Landed));
            Trails(h);
            if (!Mounts(mount, on && !bell)) return;
            Stands(mount, h.Under, ride.Foot, ride.Half, ride.Squash, Mathf.Lerp(GripRests, GripRides, ride.Grow), h.Order - 4, 9 * h.Way * ride.On);
            Falling(h, ride);
        }

        // Three short lines over it as it comes down: how fast that is one sees by them, not by its size.
        void Falling(RoadHero h, RoadRide ride)
        {
            if (ride.Falls < .35f) { falling = 0; return; }
            if (falling > 0) return;
            falling = 1;
            var over = h.Under - new Vector2(0, ride.Foot + ride.Half * RoadRide.Face);
            for (int i = -1; i <= 1; i++)
            {
                float x = over.x + i * ride.Half * .86f, off = i == 0 ? 150 : 40;
                var p = Raise(PaperShape.Streak, x, over.y - off, i == 0 ? 5 : 7, JadeInk, .17f, h.Order - 6, turn: 90, more: new Vector4(120 + 40 * Mathf.Abs(i), 0), up: .03f, down: .08f);
                p.Move = (q, dt) => q.At += new Vector2(0, 900 * dt);
            }
        }

        // --- He sleeps, and somebody's block knocks on his head ---

        // (2027-01-02, the designer's "the rabbit one was block chaser maybe? if so, it should be clearer ... telegraphed to the player by what is happening". He stood there with his eyes shut, half
        // hidden, and opened them in the very moment in which the other one's big blow went off: nobody saw that the one had to do with the other. So now one sees that he sleeps, and
        // what wakes him comes from where the player has just pressed. The rules know nothing of it: he never goes before RoadFight.WakeIn.)

        /// <summary>Seconds the block is on its way to him, and then still seen as it bounces off.</summary>
        const float KnockIn = .16f, KnockOff = .36f;
        /// <summary>The block in the row, px of the screen; how much smaller it is when it hits him, two joined and three.</summary>
        const float BlockWide = 70, BlockHigh = 91.7f, KnockTwo = .62f, KnockThree = .80f;

        sealed class Knock
        {
            public SpriteRenderer Face;
            public CutPiece Tail;
            public RoadHero On;
            public int Kind;
            public Vector2 From, At;
            public float T, Small;
            public bool Hit;
            public System.Action Wakes;
        }
        readonly List<Knock> knocks = new List<Knock>();
        readonly Stack<Knock> knocksReady = new Stack<Knock>();

        /// <summary>A block as it lies in the row, all of it.</summary>
        static Sprite BlockOf(int kind) => Art.Get(PaperPiece.Key(kind, true, true));

        /// <summary>One of the joined blocks of `kind` that were just pressed flies from there (`from`, stage px) to the sleeper's head. `wakes`: what happens as it hits him.</summary>
        public void Knocks(RoadHero h, int kind, int size, Vector2 from, System.Action wakes)
        {
            var art = BlockOf(kind);
            if (art == null || !h.Bodied) { wakes(); return; }
            var k = knocksReady.Count > 0 ? knocksReady.Pop() : new Knock();
            (k.On, k.Kind, k.From, k.At, k.T, k.Hit, k.Small, k.Wakes) = (h, kind, from, from, 0, false, size >= 3 ? KnockThree : KnockTwo, wakes);
            k.Face = Put(art, Before + 73);
            k.Tail = Hold(Raise(PaperShape.Streak, from.x, from.y, 13 * h.Fine, Ream(kind), 1, Before + 70, more: new Vector4(150 * h.Fine, 0)));
            // (Awake already he stays awake.)
            if (h.Sleeps) h.Unaware = true;
            knocks.Add(k);
        }

        /// <summary>Between his ears, over his face: one has to see how that wakes up.</summary>
        static Vector2 Brow(RoadHero h) => new Vector2(h.At.x - .03f * h.Side * h.Way * h.Big, h.At.y - .44f * h.Side * h.Big);

        void StepKnocks(float dt)
        {
            for (int i = knocks.Count - 1; i >= 0; i--)
            {
                var k = knocks[i];
                k.T += dt;
                float big = k.On.Fine, turn;
                if (!k.Hit)
                {
                    // It gathers speed, and goes a little over the straight way: from under him onto his head.
                    float u = Mathf.Clamp01(k.T / KnockIn), s = u * (.6f + .4f * u), v = 1 - s;
                    var to = Brow(k.On);
                    var over = new Vector2(Mathf.Lerp(k.From.x, to.x, .55f), to.y - 90 * big);
                    var was = k.At;
                    k.At = v * v * k.From + 2 * v * s * over + s * s * to;
                    big *= Mathf.Lerp(1, k.Small, s);
                    turn = -k.On.Way * 300 * s;
                    var way = k.At - was;
                    k.Tail.At = k.At;
                    if (way.sqrMagnitude > .01f) k.Tail.Turn = Mathf.Atan2(-way.y, way.x) * Mathf.Rad2Deg;
                    if (u >= 1)
                    {
                        k.Hit = true;
                        k.T = 0;
                        k.Tail.Drop(.06f);
                        k.Tail = null;
                        k.On.Unaware = false;
                        // (Behind his head: what one is to see is how his eyes fly open.)
                        Raise(PaperShape.Pow, to.x, to.y, 118 * k.On.Fine, Ream(k.Kind), .30f, k.On.Order - 9, 9, 12, more: new Vector4(.22f, .46f), down: 0);
                        Sfx.Once("tok", k.Small < .7f ? 1.25f : 1.05f, .04f);
                        k.Wakes();
                        k.Wakes = null;
                    }
                }
                else
                {
                    // Off his head it hops away behind him, over and over.
                    float u = k.T / KnockOff;
                    if (u >= 1)
                    {
                        Stow(k.Face);
                        k.Face = null;
                        k.On = null;
                        knocks.RemoveAt(i);
                        knocksReady.Push(k);
                        continue;
                    }
                    k.At += new Vector2(-k.On.Way * 620, -560 + 1700 * u) * (big * dt);
                    big *= k.Small * (1 - u * u);
                    turn = -k.On.Way * (300 - 620 * u);
                }
                Fit(k.Face, k.At, turn, BlockWide * big, BlockHigh * big);
            }
        }

        // "z", cut out of paper, 28 px wide: three bars.
        static readonly Sides ZedHead = new Sides(-20, 24, 20, 24, 20, 12, -20, 12), ZedFoot = new Sides(-20, -12, 20, -12, 20, -24, -20, -24), ZedSlant = new Sides(4, 14, 20, 14, -4, -14, -20, -14);
        static Sprite zedArt;
        static Sprite ZedArt => zedArt ??= Snip(64, 72, 28, new Vector2(.5f, .5f), p =>
        {
            var c = Color.clear;
            float d = Mathf.Min(Mathf.Min(ZedHead.Outside(p), ZedFoot.Outside(p)), ZedSlant.Outside(p));
            Lay(ref c, Rim, d - 7);
            Lay(ref c, 0x7fe8cb, d);
            return c;
        });
        /// <summary>One every so many seconds, as long as it is seen; px over his head it gets, and behind him.</summary>
        const float ZedEvery = .70f, ZedLasts = 1.75f, ZedHigh = 92, ZedBack = 46, ZedSmall = 24, ZedTall = 44;
        sealed class Zed { public SpriteRenderer R; public float T, Gone; public Vector2 From; }
        readonly List<Zed> zeds = new List<Zed>();
        readonly Stack<Zed> zedsReady = new Stack<Zed>();
        float zedIn;

        /// <summary>As long as he sleeps they rise from him, and as he starts up they burst.</summary>
        void StepZeds(RoadHero h, float dt)
        {
            bool sleeps = h != null && h.Bodied && h.Sleeps;
            if (!sleeps) zedIn = .35f;
            else if ((zedIn -= dt) <= 0)
            {
                zedIn = ZedEvery;
                var z = zedsReady.Count > 0 ? zedsReady.Pop() : new Zed();
                z.R = Put(ZedArt, Before + 68);
                z.T = z.Gone = 0;
                zeds.Add(z);
            }
            for (int i = zeds.Count - 1; i >= 0; i--)
            {
                var z = zeds[i];
                z.T += dt;
                if (!sleeps) z.Gone += dt / .14f;
                float u = z.T / ZedLasts;
                if (h == null || u >= 1 || z.Gone >= 1)
                {
                    zeds.RemoveAt(i);
                    Stow(z.R);
                    z.R = null;
                    zedsReady.Push(z);
                    continue;
                }
                float sway = Mathf.Sin(z.T * 4.2f), big = h.Big * Mathf.Lerp(ZedSmall, ZedTall, u) / 28 * MaskClimbScreen.Smooth(0, .14f, u) * (1 - MaskClimbScreen.Smooth(.82f, 1, u)) * (1 + .5f * z.Gone) * (1 - z.Gone * z.Gone);
                // (From behind his head: right over it hangs his health.)
                var from = new Vector2(h.At.x - .34f * h.Side * h.Way * h.Big, h.At.y - .34f * h.Side * h.Big);
                var at = from + h.Big * new Vector2(-h.Way * (ZedBack * u + 30 * z.Gone) + 6 * sway, -ZedHigh * u - 26 * z.Gone);
                Set(z.R, at, 9 * sway, big, big);
            }
        }

        // Where he was when the last dash of his way was drawn, and that he is on his way.
        Vector2 went;
        bool goes;
        const float Dash = 30;

        /// <summary>He leaves a dashed line in the air from where he stood to where he comes down: in the thick of it one saw him only once he was there.</summary>
        void Trails(RoadHero h)
        {
            var l = h?.Of.Leap;
            if (l == null || l.Home || l.Landed || !h.Bodied) { goes = false; return; }
            var at = h.At;
            if (!goes) { goes = true; went = at; return; }
            var way = at - went;
            float far = way.magnitude;
            if (far < Dash) return;
            Raise(PaperShape.Streak, at.x, at.y, 8.5f, JadeInk, .36f, h.Order - 8, turn: Mathf.Atan2(-way.y, way.x) * Mathf.Rad2Deg, more: new Vector4(far * 1.1f, 0), up: 0, down: .22f);
            went = at;
        }

        /// <summary>He leaps. Attacked from all sides the deck shows how far it will go, as long as he is in the air.</summary>
        public void Leaps(RoadHero h, RoadEvent e)
        {
            if (e.Size <= 0) { Sfx.Once("swish", 1.35f, .1f); return; }
            Sfx.Once("springs", e.Size >= 3 ? .88f : e.Size == 2 ? 1 : 1.14f, .05f);
            Dust(h.Under.x, h.Floor, 3);
            var l = h.Of.Leap;
            if (l == null || !Around) return;
            // (In the air he may turn to others: the line goes along.)
            var p = Sweeps(Hare, RoadStage.At(e.X, e.Z), l.Wide, (float)e.Amount + .1f);
            if (p != null) p.Move = (q, dt) => q.At = RoadStage.At(l.X1, l.Z1);
        }

        /// <summary>He has come down on them.</summary>
        public void Stamped(RoadHero h, RoadEvent e)
        {
            bool little = e.Look == RoadLook.Little, head = !little && h.Ride.OnHead;
            int size = little ? 1 : Mathf.Clamp(e.Size, 1, 3);
            float half = little ? LittleHalf : (float)e.Amount;
            var at = Lies(e.X, e.Z);
            if (!little) h.Ride.Lands(.22f + .05f * size);
            if (head) at = new Vector2(at.x + h.Ride.Beside, at.y);
            else if (Around && RoadStage.Water(e.X, e.Z) > .5f) Splash(at.x, at.y, 3 + 2 * size);
            else Prints(at, half);
            if (little)
            {
                Dust(at.x, at.y + 6, 4);
                Sfx.Once("stamps", 1.7f, .03f);
                return;
            }
            Shock(at, Hare, size);
            float edge = half * .96f;
            Dust(at.x - edge, at.y + 5, 2 + 2 * size);
            Dust(at.x + edge, at.y + 7, 2 + 2 * size);
            var from = new Vector2(at.x, at.y - h.Ride.Foot - 14);
            for (int way = -1; way <= 1; way += 2) Shed(from.x + way * edge * .8f, from.y, 1 + size, 60 * way, 300 + 50 * size, Jades, Form.Lump, .9f);
            Sfx.Play("stamps", 1.22f - .13f * size);
            GameRoot.I.Kick(0, Shakes * (3 + 3 * size));
        }

        // --- His face on the ground ---

        sealed class Seal { public SpriteRenderer R; public Vector2 At; public float T, Wide, Tall; }
        readonly List<Seal> seals = new List<Seal>();
        readonly Stack<Seal> sealsReady = new Stack<Seal>();

        void Prints(Vector2 at, float half)
        {
            if (!(Drawn("road_stamp_print") is Sprite art)) return;
            var s = sealsReady.Count > 0 ? sealsReady.Pop() : new Seal();
            s.R = Put(art, MaskClimbScreen.CutOrder + 2);
            s.At = at;
            s.T = 0;
            s.Wide = half * 2 * SealSide / (2 * SealHalf);
            // On the road it does not hang over the edge.
            s.Tall = Around ? s.Wide * RoadStage.Lean : Mathf.Min(s.Wide * .44f, 2 * RoadHalf);
            seals.Add(s);
        }

        void StepSeals(float dt)
        {
            for (int i = seals.Count - 1; i >= 0; i--)
            {
                var s = seals[i];
                s.T += dt;
                float u = Mathf.Clamp01((s.T - SealStays) / SealGoes);
                if (u >= 1)
                {
                    seals.RemoveAt(i);
                    Stow(s.R);
                    s.R = null;
                    sealsReady.Push(s);
                    continue;
                }
                // (It dries where it is; and it stays calmer than whoever stands on it.)
                s.R.color = new Color(1, 1, 1, SealInk * (1 - u) * (1 - u));
                Fit(s.R, s.At, 0, s.Wide, s.Tall);
            }
        }

        // --- "Little ones": two half as big leap along ---

        sealed class Small { public RoadLeap Of; public readonly Stamp S = new Stamp(); public SpriteRenderer Body; public MaskClimbScreen.Spring Give; public bool Down; }
        readonly List<Small> smalls = new List<Small>();
        readonly Stack<Small> smallsReady = new Stack<Small>();

        void StepLittles(RoadHero h, float dt)
        {
            if (h != null && h.Bodied)
                foreach (var l in fight.Littles)
                {
                    bool had = false;
                    foreach (var s in smalls) had |= s.Of == l;
                    if (had || !(Drawn("road_stamp_grip") is Sprite some)) continue;
                    var one = smallsReady.Count > 0 ? smallsReady.Pop() : new Small();
                    one.Of = l;
                    one.Body = Put(some, Over);
                    one.Give = default;
                    one.Down = false;
                    smalls.Add(one);
                }
            for (int i = smalls.Count - 1; i >= 0; i--)
            {
                var s = smalls[i];
                if (h == null || !fight.Littles.Contains(s.Of))
                {
                    if (s.Of.Landed) Raise(PaperShape.Puff, RoadStage.At(s.Of.X1, s.Of.Z1).x, RoadStage.At(s.Of.X1, s.Of.Z1).y - 40, 44, dustInk, .24f, Over - 3);
                    smalls.RemoveAt(i);
                    Mounts(s.S, false);
                    Stow(s.Body);
                    s.Body = null;
                    s.Of = null;
                    smallsReady.Push(s);
                    continue;
                }
                if (s.Of.Landed && !s.Down) { s.Down = true; s.Give.Offset = .28f; }
                float u = s.Of.Time > 0 ? Mathf.Clamp01((float)(s.Of.T / s.Of.Time)) : 1, grow = MaskClimbScreen.Smooth(0, .5f, u), half = Mathf.Lerp(10, LittleHalf, grow), high = (float)s.Of.High;
                float squash = Mathf.Clamp(s.Give.Step(dt, 0, 44, .34f), -.15f, .35f);
                var ground = RoadStage.At(s.Of.X, s.Of.Z);
                int order = (Around ? Design.Depth(ground.y + half * RoadStage.Lean) : Over - 10) + 3 * i;
                // (On the heroes' page there is no room beside his great stamp: they come down before it.)
                if (fight.Yard) order = h.Order + 6 + 3 * i;
                if (!Mounts(s.S, true)) continue;
                Stands(s.S, ground, high, half, squash, GripRides * LittleBig * Mathf.Lerp(.5f, 1, grow), order);
                var feet = ground - new Vector2(h.Way * 29 * grow, high + half * RoadRide.Face * (1 - squash) * grow);
                h.Like(s.Body, feet - h.Soles, LittleBig, order + 2, true);
            }
        }

        // --- "Paper planes": folded out of whoever fell under him ---

        // Out of whom, by the number of what flies.
        readonly Dictionary<int, int> planeOf = new Dictionary<int, int>();

        public void Folded(RoadFoe f, int plane, int nth)
        {
            planeOf[plane] = f != null ? f.Of.Kind : 0;
            Sfx.Once("folds", 1 + .06f * nth, .04f);
        }

        void LaunchPlane(Flying v, RoadShot s, Vector2 at)
        {
            planeOf.TryGetValue(s.Id, out int kind);
            planeOf.Remove(s.Id);
            if (!(Drawn("road_plane") is Sprite art)) { v.Dart = Hold(Raise(PaperShape.Dart, at.x, at.y, 62, JadeInk, 1, Over - 4, more: new Vector4(Arrow, 0), up: 0, line: 3)); return; }
            v.Sheet = Put(art, Over - 4);
            v.Sheet.color = Color.Lerp(Color.white, Design.Hex(Skins[Mathf.Clamp(kind, 0, Skins.Length - 1)][0]), .86f);
            if (Drawn("road_plane_eyes") is Sprite eyes) v.Eyes = Put(eyes, Over - 3);
            v.Grown = 0;
        }

        // It looks where it flies, and never lies on its back.
        void StepPlane(Flying v, RoadShot s, Vector2 at, float turn)
        {
            float k = PlaneWide * Mathf.Lerp(.35f, 1, Mathf.Clamp01((float)(s.T / .09))), high = 190 / 320f * k;
            if (Mathf.Abs(Mathf.DeltaAngle(0, turn)) > 90) high = -high;
            Fit(v.Sheet, at, turn, k, high);
            if (v.Eyes != null) Fit(v.Eyes, at, turn, k, high);
        }

        /// <summary>What one of his costs it: the big landing has shown itself already; a plane pricks.</summary>
        void Pressed(RoadFoe f, RoadEvent e)
        {
            if (e.Size > 0) { Sfx.Once("paper_crush", Random.Range(.8f, .95f), .05f); return; }
            Mark(Hare, f.Heart.x, f.Heart.y, 30, .18f, Over + 1);
            Sfx.Once("paper_light", Random.Range(1.05f, 1.25f), .05f);
        }
    }
}
