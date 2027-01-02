using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // Whoever wears the hyena's silly face, and those who beat him up for it (2026-12-26, the designer's "sowing madness in the field", then "Build it now"; the rules:
    // Rules/RoadFace.cs, what flies and lies on the road for it: RoadFxFace.cs). The poster slaps onto its face and goes with it. The small ones run up from both
    // sides, hop at it and on it, and every hop shakes it and the poster. One after the other flies out of the heap in a high arc and is in pieces where it comes
    // down. A big one that is fooled turns its back on the three, and its heavy blow comes down on its own. Drawing only: nobody is held for it.
    internal sealed partial class RoadFoe
    {
        // --- Sizes, times and places ---

        /// <summary>Where the poster hangs on their pictures as painted: parts of its width from the middle, of its height from the feet; and how wide it is there,
        /// so many times RoadFx.PosterWide.</summary>
        static readonly Dictionary<string, Vector3> FaceAt = new Dictionary<string, Vector3>
        {
            { "mini_cut_sprout", new Vector3(-.12f, .42f, 1.15f) }, { "mini_cut_tadpole", new Vector3(-.18f, .52f, 1.15f) }, { "mon_cut_mossling", new Vector3(.12f, .47f, 1.25f) },
            { "mon_cut_bramble_bandit", new Vector3(.04f, .70f, 1.15f) }, { "mon_cut_thornback_boar", new Vector3(.21f, .60f, 1) }, { "mon_cut_thornheart", new Vector3(.03f, .73f, 1.5f) },
            { "mon_cut_mire_toad", new Vector3(.14f, .68f, 1) }, { "mon_cut_mire_toad_full", new Vector3(.18f, .72f, 1) }, { "mon_cut_bog_lurker", new Vector3(.17f, .74f, 1) },
            { "mon_cut_bog_lurker_hoop", new Vector3(0, .5f, 1) }, { "mon_cut_sunken_revenant", new Vector3(-.05f, .80f, 1) }, { "mon_cut_bogmother", new Vector3(.12f, .55f, 1.5f) },
            { "mon_cut_long_coat", new Vector3(.06f, .74f, 1) }, { "mon_cut_long_coat_two", new Vector3(0, .64f, 1) }, { "mon_cut_mammoth", new Vector3(.26f, .60f, 1.3f) },
            { "mini_cut_penguin", new Vector3(-.12f, .57f, 1.15f) }
        };
        /// <summary>The poster: so far over its wearer in the picture (the heap is under that), so askew at rest at most, degrees; in its last so many seconds it comes loose
        /// at one corner, so far round, and sinks by such a part of its width.</summary>
        public const int PosterOver = 24;
        const float PosterRest = 7, PosterLoose = .24f, PosterAskew = 27, PosterSinks = .13f;

        /// <summary>Its wearer waves about: degrees, px to the sides and up. A big one less, a giant least.</summary>
        const float FlailTurn = 11, FlailSide = 7, FlailUp = 6;
        static float Weight(RoadFoe f) => f.small ? 1 : f.Of.Of.Boss ? .4f : .7f;
        /// <summary>What one hop at it does to it: degrees a second, px a second, how hard it is pressed; the least time between two that count.</summary>
        const float KnockTurn = 120, KnockSide = 85, KnockSquash = 1.7f, KnockGap = .045f;

        /// <summary>The places of a heap, the first ones first: half widths of the wearer to the side (+: to the right), how high (parts of its height), before
        /// (over 0) or behind it, how far it leans in, degrees. After the last it begins again, a little farther out.</summary>
        static readonly Vector4[] HeapPlaces =
        {
            new Vector4(1.02f, 0, 5, 12), new Vector4(-1.02f, 0, 6, 12), new Vector4(.72f, .56f, -3, 24), new Vector4(-.72f, .52f, -4, 24), new Vector4(.52f, 0, 9, 8), new Vector4(-.50f, 0, 8, 8),
            new Vector4(.22f, .93f, -6, 6), new Vector4(1.42f, 0, -7, 14), new Vector4(-1.42f, 0, -8, 14), new Vector4(.98f, .30f, 4, 30), new Vector4(-.98f, .28f, 3, 30), new Vector4(-.30f, .88f, -9, 6),
            new Vector4(1.24f, .10f, 11, 16), new Vector4(-1.24f, .10f, 12, 16)
        };
        /// <summary>One hop of a small one: seconds, px high; a big one's is so much slower and lower. So far it lunges in, px; into its place it takes so many seconds, in an
        /// arc so high.</summary>
        const float HeapHop = .23f, HopHigh = 30, HopSlow = 1.35f, HopLow = .35f, Lunge = 13, GripTime = .10f, GripArc = 46;
        /// <summary>It runs there: leaning so far, hopping so high.</summary>
        const float RunLean = 15, RunHop = 17;

        /// <summary>Thrown out and felled by it: so far to its side, so high over where it was, px; seconds in the air; so many turns; every so many-th comes before the wearer.</summary>
        static readonly Vector2 TumbleFar = new Vector2(150, 430), TumbleHigh = new Vector2(190, 370), TumbleTime = new Vector2(.50f, .68f), TumbleTurns = new Vector2(1.2f, 2.6f);
        const int TumbleNear = 3;
        /// <summary>The box throws them so much higher and longer.</summary>
        const float SprungHigh = 1.55f, SprungLong = 1.3f;

        /// <summary>Fooled: it turns round in so many seconds; its blow comes down after so many, with Turncoat again after so many more, and it stands there so long afterwards
        /// (as the rules have it: FoolIn, FoolNext, FoolTail in RoadFace.cs); how long it stays down and when it is up again; how far it lunges, px.</summary>
        const float FoolTurns = .12f, FoolStrikes = .34f, FoolAgain = .42f, FoolTail = .3f, FoolStays = .13f, FoolRises = .27f;
        static readonly Vector2 FoolReach = new Vector2(16, 210);

        // --- The poster ---

        SpriteRenderer poster;
        MaskClimbScreen.Spring posterTilt;
        float posterAge, posterWide, posterLeft, posterTurn, flail, sinceKnock = 9;
        Vector2 posterAt;
        /// <summary>It is the hyena's dartboard, this one (RoadFxBoard.cs); 0: his face.</summary>
        int boardOn;

        /// <summary>Where the face is that the poster covers, stage px, wherever its body has it now.</summary>
        public Vector2 FacePlace
        {
            get
            {
                var h = FaceOf();
                return Design.FromWorld(Fig.ArtRoot.TransformPoint(new Vector3(h.x * Fig.DrawnWidth, h.y * Fig.DrawnHeight, 0) / Design.PixelsPerUnit));
            }
        }
        Vector3 FaceOf() => FaceAt.TryGetValue(Fig.Look.Art[0], out var h) ? h : new Vector3(0, .7f, Of.Of.Boss ? 1.5f : 1);
        /// <summary>How wide a poster of this block is on it, px.</summary>
        public float FaceWide(int size) => RoadFx.PosterWide[Mathf.Clamp(size, 1, RoadFx.PosterWide.Length) - 1] * FaceOf().z;

        /// <summary>After its own step: the poster goes with the body, or it was on its head a picture ago.</summary>
        void StepPoster(float dt)
        {
            // (His dartboard stays there when they have done with it.)
            var board = fx.BoardOn(Of.Id);
            float stays = (float)Of.Faced;
            if (board != null) stays = Mathf.Max(stays, (float)(board.Time - board.T));
            bool on = Of.Faced > 0 || board != null;
            // One more is slapped over the one it has.
            bool anew = on && (poster == null || pasted || stays > posterLeft + .02f);
            pasted = false;
            posterLeft = stays;
            if (!on) { Unface(true); return; }
            if (anew)
            {
                if (poster == null) poster = fx.Poster(board != null); else fx.Faces(poster, board != null);
                boardOn = board?.Id ?? 0;
                posterWide = FaceWide(Of.FacedSize);
                posterAge = 0;
                posterTilt = default;
                posterTilt.Speed = Of.Id % 2 == 0 ? 420 : -420;
                squash.Speed += 5 * Weight(this);
            }
            if (poster == null) return;
            posterAge += dt;
            // Flat on it comes, too big for a blink, and lies still.
            float slap = 1 + .5f * Mathf.Exp(-posterAge * 26) * Mathf.Cos(posterAge * 38), loose = 1 - Smooth(0, PosterLoose, posterLeft);
            float body = Mathf.DeltaAngle(0, Fig.ArtRoot.localEulerAngles.z) * (Fig.transform.localScale.x < 0 ? -1 : 1), way = Of.Id % 2 == 0 ? 1 : -1;
            posterTurn = body + (Own(7) - .5f) * 2 * PosterRest + posterTilt.Step(dt, 0, 24, .22f) + way * PosterAskew * loose;
            posterAt = FacePlace + new Vector2(-way * .10f, 1) * (PosterSinks * posterWide * loose);
            // (Behind the far bank's edge one sees no more of it than of its wearer.)
            slap *= Peeks;
            fx.Hangs(poster, posterAt, posterTurn, posterWide * slap * Mathf.Clamp(Mathf.Abs(About), .3f, 1), posterWide * slap * (1 - .10f * crouched), Fig.Order + PosterOver);
            if (boardOn != 0) fx.Worn(boardOn, posterAt, posterTurn, posterWide * slap, Fig.Order + PosterOver);
        }
        float Peeks => 1 - RoadStage.BehindRidge(Of.Gz);
        float crouched => Mathf.Clamp01(squash.Offset * .05f);

        /// <summary>An arrow has struck what hangs there.</summary>
        public void Shakes(float by) => posterTilt.Speed += by;

        bool pasted;
        /// <summary>A poster has come down on it just now: it slaps on, also over an old one.</summary>
        public void Pasted() => pasted = true;

        /// <summary>The poster comes off it: it flutters down (`falls`), or it is gone at once.</summary>
        void Unface(bool falls)
        {
            if (poster == null) return;
            var r = poster;
            poster = null;
            posterLeft = 0;
            int id = boardOn;
            boardOn = 0;
            // (The board of one who is out stands on the road from then on, or it is in pieces already.)
            if (id != 0 && fx.Stands(id, r, posterAt, posterTurn, posterWide)) return;
            if (falls) fx.Flutters(r, posterAt, posterTurn, posterWide * Peeks, Feet.y); else fx.PutAway(r);
        }

        /// <summary>One of its own has hopped at it, from this side of the picture (-1: from the left).</summary>
        public void Knocked(float from)
        {
            posterTilt.Speed += from * Random.Range(130f, 260f);
            if (sinceKnock < KnockGap) return;
            sinceKnock = 0;
            float k = Weight(this);
            turn.Speed += from * Side * KnockTurn * k;
            give.Speed -= from * Side * KnockSide * k;
            squash.Speed += KnockSquash * k;
        }

        // --- In every step, before it is laid ---

        /// <summary>What the face does to how it stands: its wearer, one that is fooled, one that runs up.</summary>
        void StepFace(float dt, ref float x, ref float angle, ref float up, ref float crouch, ref float grow, ref float raise, ref float hit)
        {
            sinceKnock += dt;
            flail = Mathf.MoveTowards(flail, Of.Faced > 0 && Of.Ice <= 0 && Of.Fooled <= 0 ? 1 : 0, dt * 11);
            if (flail > 0)
            {
                // It has no idea what they want of it: it reels, and waves about.
                float k = flail * Weight(this) * (Of.Big ? .4f : 1), beat = time * 13 + Of.Id;
                angle += k * FlailTurn * Mathf.Sin(beat);
                x += k * FlailSide * Mathf.Sin(beat * .7f + 1);
                up += k * FlailUp * Mathf.Abs(Mathf.Sin(beat * 1.3f));
                if (!Of.Big) raise = Mathf.Max(raise, k * (.28f + .22f * Mathf.Sin(beat)));
            }
            StepFooled(dt, ref x, ref angle, ref up, ref crouch, ref grow, ref raise, ref hit);
            if (Runs)
            {
                angle += RunLean;
                up = RunHop * (small ? 1 : HopLow) * Mathf.Abs(Mathf.Sin(time * 19 + Of.Id));
            }
        }

        /// <summary>It is on its way to the heap.</summary>
        bool Runs => Of.Brawl != 0 && !Of.Brawling && Of.Air <= 0 && Of.Ice <= 0;

        double wentX, wentZ;
        float wentTo, went;
        /// <summary>px it has run by the face's rules since the last picture: they move it, but do not count its steps.</summary>
        float Went()
        {
            double dx = Of.Gx - wentX, dz = Of.Gz - wentZ;
            wentX = Of.Gx;
            wentZ = Of.Gz;
            if (!Runs && !Of.RunsBack) return went = 0;
            if (System.Math.Abs(dx) > .2) wentTo = dx < 0 ? -1 : 1;
            return went = Mathf.Min(60, (float)System.Math.Sqrt(dx * dx + dz * dz));
        }

        // --- The heap ---

        float grip, beats;
        int heapPlace, hops;
        bool within;
        RoadFx.Spot heapAt;

        /// <summary>In the heap it is where its place there is, not where the rules have it: hop after hop it goes at the one with the face. `feet`: where it would stand.</summary>
        Vector2 Piled(Vector2 feet, float dt, ref float angle, ref float up, ref float crouch)
        {
            bool there = false;
            if (Of.Brawl != 0 && Of.Brawling && Of.Air <= 0 && Of.Ice <= 0 && fx.HeapAt(Of.Brawl, out var spot))
            {
                there = true;
                heapAt = spot;
                heapPlace = Of.BrawlAt;
            }
            if (there && !within) { hops = 0; beats = Own(5) * .9f; }
            within = there;
            grip = Mathf.MoveTowards(grip, there ? 1 : 0, dt / GripTime);
            if (grip <= 0) return feet;
            var p = HeapPlaces[heapPlace % HeapPlaces.Length];
            int round = heapPlace / HeapPlaces.Length;
            float side = p.x < 0 ? -1 : 1, slow = small ? 1 : HopSlow, low = small ? 1 : HopLow;
            if (there) beats += dt / (HeapHop * slow * (.88f + .3f * Own(6)));
            // It comes down on it at the end of every hop.
            float u = beats - Mathf.Floor(beats), into = Mathf.Exp(-u * 7) + Mathf.Exp(-(1 - u) * 12);
            if ((int)beats > hops)
            {
                hops = (int)beats;
                heapAt.Hit(side);
                fx.Bonk(new Vector2(heapAt.Foot.x + side * heapAt.Half * Mathf.Min(1, Mathf.Abs(p.x)), heapAt.Foot.y - heapAt.Tall * p.y - Tall * .35f), heapAt.Order + PosterOver - 4);
            }
            // (A big one has its own width, and it does not climb on anybody.)
            float high = small ? p.y : 0, out_ = Mathf.Abs(p.x) * heapAt.Half + (high < .2f ? (float)Of.Wide * .55f : 0) + round * 22 + 10 * (Own(8) - .5f);
            var goal = new Vector2(heapAt.Foot.x + side * (out_ - Lunge * into), heapAt.Foot.y + (p.z > 0 ? 7 : -7));
            float e = grip * grip * (3 - 2 * grip);
            up = Mathf.Lerp(up, 0, e);
            angle = Mathf.Lerp(angle, p.w + 12 * into, e);
            crouch += e * (.16f * into - .06f);
            Lift += e * (high * heapAt.Tall + HopHigh * low * 4 * u * (1 - u)) + GripArc * low * 4 * e * (1 - e);
            feet = Vector2.Lerp(feet, goal, e);
            return feet;
        }

        // Which way it looks when that is not to the three (0: it does): -1 to the left.
        int looksTo;

        /// <summary>Which way it looks and how deep it is in the picture, after its own way of both.</summary>
        void PiledLast(float floor)
        {
            int to = 0;
            if (grip > .4f) to = HeapPlaces[heapPlace % HeapPlaces.Length].x < 0 ? 1 : -1;
            else if (Runs && wentTo != 0) to = (int)wentTo;
            if (!Wheels && (to != looksTo || to != 0 && Of.InRing))
            {
                looksTo = to;
                Fig.SetFacing((small ? 1 : -1) * (to == 0 ? Side : -to));
            }
            if (grip > .4f) Fig.Order = heapAt.Order + (int)HeapPlaces[heapPlace % HeapPlaces.Length].z;
            // Whoever has the face, and whoever is fooled, is before the others. The giant stands behind his own anyway, and on the round deck depth is depth.
            else if ((Of.Faced > 0 || Of.Fooled > 0) && !Of.Of.Boss) Fig.Order = Mathf.Max(Fig.Order, Design.Depth(floor + (Of.InRing ? 14 : 90)));
        }

        // --- Out of the heap ---

        int thrownAt = -9, thrownAs;
        bool thrownUp;
        /// <summary>It flies out of the heap, as the so many-th (`sprung`: thrown by the box). Whoever still stands lands on its feet by the rules (RoadUnit.Air).</summary>
        public void Tumbles(int many, bool sprung)
        {
            thrownUp = sprung;
            thrownAt = Time.frameCount;
            thrownAs = many;
        }
        /// <summary>It has just been thrown out: that is how it goes if it falls now.</summary>
        public bool Thrown => Time.frameCount - thrownAt <= 1;

        /// <summary>That was its end: up out of the heap in a high arc, over and over, one to this side, one to that, and where it comes down it is in pieces.</summary>
        public void TumblesOff(int size, int by)
        {
            if (!Made) return;
            var body = Fig.Body;
            if (Wheels) Turns(false);
            Strip(true);
            White(false);
            Tint(Color.white);
            Stains(by, 1);
            if (fx.Flung > MostFlung || body == null) { fx.Fell(this, size, by); Drop(); return; }
            fx.Flung++;
            Wet(false);
            float floor = Feet.y, tall = Tall, side = thrownAs % 2 == 0 ? 1 : -1;
            Vector2 from = Heart, to = new Vector2(from.x + side * Random.Range(TumbleFar.x, TumbleFar.y), floor);
            bool ring = Of.InRing;
            if (ring) to.y = Lowest(to.x);
            float high = Random.Range(TumbleHigh.x, TumbleHigh.y) * (thrownUp ? SprungHigh : 1), life = Random.Range(TumbleTime.x, TumbleTime.y) * (thrownUp ? SprungLong : 1), spin = -side * 360 * Random.Range(TumbleTurns.x, TumbleTurns.y);
            var pivot = TakePivot(world);
            pivot.position = Design.World(from.x, from.y);
            Fig.ArtRoot.SetParent(pivot, true);
            var start = pivot.localScale;
            // Most of them behind the one with the face, some before it; never in front of the heroes.
            body.sortingOrder = thrownAs % TumbleNear == TumbleNear - 1 ? RoadFx.Over - 40 : (grip > 0 ? heapAt.Order : Fig.Order) - 20;
            grip = 0;
            Anim.Float(0, 1, life, u =>
            {
                // (Taken off the road before it is over, its body is somebody else's.)
                if (pivot == null || Fig == null) return;
                var at = Vector2.Lerp(from, to, u) - new Vector2(0, 4 * high * u * (1 - u));
                // Pulled long as it goes up and as it comes down.
                float fast = Mathf.Abs(1 - 2 * u), wide = 1 - .10f * fast;
                pivot.position = Design.World(at.x, at.y);
                pivot.localRotation = Quaternion.Euler(0, 0, spin * u);
                pivot.localScale = new Vector3(start.x * wide, start.y * (1 + .12f * fast), 1);
                MaskClimbScreen.CardOn(body, at.x, floor, 0, 0);
                RoadHero.Oval(shade, at.x, Mathf.Lerp(floor, to.y, u), tall * .7f, Mathf.Max(0, floor - at.y), 1);
            }, Ease.Linear).OnComplete(() =>
            {
                fx.Flung--;
                if (Fig != null)
                {
                    Lift = sunk = 0;
                    Feet = to;
                    if (ring) Plunges(to.x); else fx.Dust(to.x, to.y, small ? 2 : 5);
                    fx.Fell(this, size, by);
                }
                Drop();
                Give(pivot, world);
            });
        }

        // --- Fooled ---

        bool fooled, foolSelf, foolSpins, foolRan;
        float foolFar, foolTo;

        /// <summary>It takes `whom` for the hero (itself: it wears the face). `runs`: out of its charge it runs back.</summary>
        public void Fools(RoadFoe whom, bool runs)
        {
            fooled = true;
            foolTo = 0;
            foolSelf = whom == this;
            foolRan = runs;
            // Whoever it is after stands before it: then it turns once all the way round, so that one sees it.
            foolSpins = !runs && whom != null && whom != this && whom.Made && (whom.Feet.x - Feet.x) * Side < (Of.Of.Sneezes ? -(float)Of.Of.Wide : -40);
            foolFar = whom != null && whom != this && whom.Made ? Mathf.Clamp(Mathf.Abs(whom.Feet.x - Feet.x) - (float)Of.Of.Wide * .8f, FoolReach.x, FoolReach.y) : 96;
        }

        void StepFooled(float dt, ref float x, ref float angle, ref float up, ref float crouch, ref float grow, ref float raise, ref float hit)
        {
            if (Of.Fooled <= 0)
            {
                if (!fooled) return;
                // It sees the three behind it and turns back.
                about = Mathf.MoveTowards(about, 1, dt * 16);
                if (about >= 1) fooled = false;
                Nods();
                return;
            }
            fooled = true;
            float t = (float)(Of.FooledOf - Of.Fooled);
            if (foolTo != 0) about = Mathf.MoveTowards(about, foolTo, dt * 40);
            else about = foolSelf && !foolRan ? 1 : Mathf.Cos(Mathf.PI * (foolSpins ? 2 : 1) * Smooth(0, foolSpins ? FoolTurns * 1.5f : FoolTurns, t));
            float way = about < 0 ? -1 : 1;
            if (Of.RunsBack)
            {
                foolRan = true;
                // Back the way it came, head down, its hooves tear up the road.
                float gone = Smooth(0, .08f, t);
                angle += way * gone * (13 + 5 * Mathf.Sin(time * 24));
                up += gone * 13 * Mathf.Abs(Mathf.Sin(time * 21));
                raise = hit = 0;
                if ((dusty += went) > 66) { dusty = 0; Puff(-40, 4); }
            }
            // (The Mammoth draws its breath instead: RoadFoeSneeze.cs.)
            else if (!foolRan && !Of.Of.Sneezes)
            {
                // Up it rears the wrong way round, and down on them; on itself it slaps where the poster is.
                bool more = Beats(t, out int next, out float at);
                float last = at - FoolAgain, high = 0, down = next > 0 ? 1 - Smooth(FoolStays, FoolRises, t - last) : 0;
                if (more)
                {
                    float falls = Smooth(at - .05f, at, t);
                    high = Smooth(next > 0 ? last + FoolStays : FoolTurns * .6f, at - .07f, t) * (1 - falls);
                    down = Mathf.Max(down, falls);
                }
                float k = Of.Of.Boss ? 1.1f : 1;
                raise = Mathf.Max(raise, high);
                hit = Mathf.Max(hit, down);
                angle += way * (foolSelf ? 17 * down - 20 * high : 26 * down - 24 * high);
                x += way * k * (foolSelf ? 14 * high - 8 * down : 46 * high - foolFar * down);
                up += 34 * k * high;
                grow += .16f * high + .10f * down;
                crouch += (foolSelf ? .24f : .16f) * down;
            }
            Nods();
        }

        /// <summary>This blow of a fooled one goes to that side (+: to the right), and so it looks there, if the one before went to the other.</summary>
        public void Faces(float side) => foolTo = -side * Side;
        /// <summary>The way its sneeze goes when it has been fooled.</summary>
        public float SneezesTo => foolTo != 0 ? -foolTo * Side : 1;

        // (One whose helmet turns by itself: it goes with the rest.)
        /// <summary>`t` seconds after it was fooled: which of its blows comes next (0 the first), and when it falls. False: there is none any more.</summary>
        bool Beats(float t, out int next, out float at)
        {
            next = t < FoolStrikes ? 0 : 1 + (int)((t - FoolStrikes) / FoolAgain);
            at = FoolStrikes + FoolAgain * next;
            return next < Mathf.Max(1, 1 + Mathf.RoundToInt(((float)Of.FooledOf - FoolStrikes - FoolTail) / FoolAgain));
        }

        void Nods() { if (Of.Of.Blunder > 0 && Fig.Monster != null) Fig.Monster.Nod = looks * (about < 0 ? -1 : 1); }

        /// <summary>It has slapped itself: its head flies back and the poster rings.</summary>
        public void Slapped()
        {
            turn.Speed -= 420 * Weight(this);
            squash.Speed += 10 * Weight(this);
            posterTilt.Speed += Of.Id % 2 == 0 ? 700 : -700;
        }
    }
}
