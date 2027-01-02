using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // Whom Stone's pan has tossed (2026-12-26; the rules: Rules/RoadPan.cs, the pan itself: RoadFxPan.cs). A small one flies up as it stood, turns over and over,
    // goes flat on the way and comes down as a pancake on the biggest one's head, one on the other. The pile rides on that head and sways after it. Then the living
    // slide off, land and pop up round again; who was felled slides off too and is gone in scraps. The one under them steps them, or they would be a picture late.
    // Drawing only.
    internal sealed partial class RoadFoe
    {
        /// <summary>Flat as a pancake: so wide and so high of what it was; px from one to the next in a pile.</summary>
        const float CakeWide = 1.2f, CakeHigh = .3f, CakeStep = 12;
        /// <summary>Seconds a living one takes off the pile and down, and to be round again.</summary>
        const float SlideTime = .22f, PopTime = .2f;

        enum Cake { None, Flies, Lies, Slides }
        Cake cake;
        /// <summary>Those that lie on its head, the lowest first; null: it is a small one itself.</summary>
        List<RoadFoe> cakes;
        /// <summary>On whose head it lies; for whose head it is on its way.</summary>
        RoadFoe under, toward;
        /// <summary>So many are on their way to its head; how high the pile stands there, px, a little late; where that head is; when it steams next.</summary>
        int coming;
        float heap, steam;
        Vector2 headAt;
        // Its middle now, where it set out and where it goes, stage px; the turn it is in and the whole way it turns; how high it flies; its floor.
        Vector2 cakeAt, cakeFrom, cakeTo;
        float cakeTurn, cakeTurn0, cakeSpin, cakeHigh, cakeFloor, cakeT, cakePat, cakeAside;
        bool cakeDown;

        /// <summary>The pan has it: in the air, in a pile, or not up again yet.</summary>
        public bool Tossed => cake != Cake.None;

        /// <summary>Over its head, the pile on it not counted; stage px.</summary>
        public Vector2 Bare => new Vector2(Feet.x, Feet.y + sunk - Lift - Tall);
        /// <summary>Over its head and over all that lies on it: there its bar, its sign and its numbers begin.</summary>
        public Vector2 Crown
        {
            get
            {
                var hat = Bare - new Vector2(0, hatOver);
                return heap <= 0 ? hat : Vector2.Lerp(hat, new Vector2(headAt.x, Mathf.Min(hat.y, headAt.y - heap)), Mathf.Clamp01(heap / 26));
            }
        }

        /// <summary>A number of its own between 0 and 1, always the same one.</summary>
        float Own(int salt) => Mathf.Repeat(Of.Id * .618034f + salt * .3719f, 1);

        // --- Up, over and down ---

        /// <summary>Up it goes, off the pan, for the head of `onto` (null: down on the road again).</summary>
        public void Toss(RoadFoe onto)
        {
            if (!Made) return;
            Unpile();
            fx.Unstick(this);
            White(false);
            Tint(Color.white);
            Wet(false);
            frost = lit = 0;
            cakeFrom = cakeAt = Heart;
            cakeFloor = Feet.y;
            cakeTurn0 = Mathf.DeltaAngle(0, Fig.ArtRoot.localEulerAngles.z);
            // Once and a half, twice, twice and a half, this way or that; whoever comes down on his face lies there on his face.
            cakeSpin = (1.5f + .5f * (Of.Id % 3)) * 360 * (Of.Id % 2 == 0 ? 1 : -1) + (Own(3) - .5f) * 15;
            cakeHigh = 260 + 80 * Own(1);
            cakeAside = (Own(2) - .5f) * 13;
            cakePat = cakeT = 0;
            cakeDown = false;
            cake = Cake.Flies;
            Aims(onto);
        }

        // Whose head it is meant for: the bar over that one makes room before they are there.
        void Aims(RoadFoe onto)
        {
            if (toward == onto) return;
            if (toward != null) toward.coming--;
            toward = onto;
            if (toward != null) toward.coming++;
        }

        /// <summary>It has come down on the head of `on` as the so many-th from below; less than 0: in no pile.</summary>
        public void Lands(RoadFoe on, int place)
        {
            if (!Made) return;
            Aims(null);
            cakeTurn = cakeSpin;
            cakePat = 1;
            cakeT = 0;
            cake = Cake.Lies;
            if (on == null || !on.Made || on.cakes == null)
            {
                // On the road: it slides on a little, and up again.
                Off();
                return;
            }
            if (place < 0) { cakeAt = on.Top; on.Patted(); return; }
            cakeAt = on.Top;
            under = on;
            on.cakes.Add(this);
            on.Patted();
        }

        /// <summary>The middle of the next one to come down on its head.</summary>
        Vector2 Top => cakes != null && cakes.Count > 0 ? cakes[cakes.Count - 1].cakeAt - new Vector2(0, CakeStep) : Head() - new Vector2(0, 13);

        /// <summary>One more has come down on it: it ducks a little, and so does the whole pile.</summary>
        void Patted()
        {
            squash.Speed += Of.Of.Boss ? .8f : 1.8f;
            foreach (var c in cakes) c.cakePat = Mathf.Max(c.cakePat, .6f);
        }

        float Flat => Fig.TopY * CakeHigh;

        // Where their heads are on their pictures as painted: parts of its width from the middle, of its height from the feet. Flat ones lie well there.
        static readonly Dictionary<string, Vector2> Heads = new Dictionary<string, Vector2>
        {
            { "mon_cut_mossling", new Vector2(0, .85f) }, { "mon_cut_bramble_bandit", new Vector2(-.01f, .91f) }, { "mon_cut_thornback_boar", new Vector2(.20f, .82f) }, { "mon_cut_thornheart", new Vector2(-.03f, .96f) },
            { "mon_cut_mire_toad", new Vector2(.20f, .92f) }, { "mon_cut_mire_toad_full", new Vector2(.19f, .86f) }, { "mon_cut_bog_lurker", new Vector2(.19f, .97f) }, { "mon_cut_sunken_revenant", new Vector2(-.06f, .98f) },
            { "mon_cut_bogmother", new Vector2(-.02f, .87f) }, { "mon_cut_long_coat", new Vector2(.10f, .99f) }, { "mon_cut_long_coat_two", new Vector2(-.03f, .99f) },
            { "mon_cut_mammoth", new Vector2(.235f, .97f) }
        };

        /// <summary>The top of its head now, stage px, wherever its body has it.</summary>
        Vector2 Head()
        {
            if (!Heads.TryGetValue(Fig.Look.Art[0], out var h)) h = new Vector2(0, .95f);
            // (Over and over it has no head to lie on.)
            if (Of.Rolls > 0 && !Of.RunsBack && !Of.Puck || rolled != 0 || Mathf.Abs(shown) > 60) return new Vector2(Feet.x, Feet.y + sunk - Lift - Tall * h.y);
            return Design.FromWorld(Fig.ArtRoot.TransformPoint(new Vector3(h.x * Fig.DrawnWidth, h.y * Fig.DrawnHeight, 0) / Design.PixelsPerUnit));
        }

        /// <summary>The pile on its head, after its own step: the lowest goes with the head, each one above a little later than the one below it.</summary>
        void StepCakes(float dt)
        {
            if (cakes == null || cakes.Count == 0 && coming <= 0 && heap <= 0) return;
            int many = cakes.Count + Mathf.Max(0, coming);
            float want = many > 0 ? 20 + CakeStep * Mathf.Min(many, RoadFight.PileMost) : 0;
            heap = Mathf.Abs(want - heap) < .5f ? want : Mathf.Lerp(want, heap, Mathf.Exp(-dt * 16));
            headAt = Head();
            var below = headAt - new Vector2(0, 13 - CakeStep);
            for (int i = 0; i < cakes.Count; i++)
            {
                var c = cakes[i];
                c.cakePat = Mathf.Max(0, c.cakePat - dt * 7);
                var goal = below + new Vector2(c.cakeAside, -CakeStep * (1 - .3f * c.cakePat));
                var at = Vector2.Lerp(goal, c.cakeAt, Mathf.Exp(-dt * (i == 0 ? 46 : 30)));
                // So far one may hang behind the one below it, no farther.
                if (i > 0) at = goal + Vector2.ClampMagnitude(at - goal, 7);
                c.cakeAt = at;
                c.cakeFloor = Feet.y;
                c.CakeDraw(dt, CakeWide + .22f * c.cakePat, CakeHigh * (1 - .4f * c.cakePat), Fig.Order + 2 + i, 0);
                below = at - new Vector2(c.cakeAside * .6f, 0);
            }
            if (cakes.Count == 0) return;
            steam -= dt;
            if (steam > 0) return;
            steam = .24f;
            fx.Steam(cakes[cakes.Count - 1].cakeAt - new Vector2(0, 16));
        }

        /// <summary>Its own step as long as the pan has it. Those in a pile are stepped by the one they lie on.</summary>
        void StepCake(float dt)
        {
            if (cake == Cake.Flies) { StepToss(dt); return; }
            if (cake == Cake.Lies)
            {
                // The rules know what becomes of it a moment before it is told here, or the one under it has just gone.
                if (under != null && under.Made && !under.Of.Down) return;
                Off();
            }
            StepSlide(dt);
        }

        void StepToss(float dt)
        {
            // The fight has ended or another hero stands there: it was never told that it came down.
            if (!Of.Aloft) { Off(); StepSlide(dt); return; }
            Aims(Of.On >= 0 && fx.Find(Of.On) is RoadFoe on && on.Made && !on.Of.Down && on.cakes != null ? on : null);
            float u = Of.TossedOf > 0 ? 1 - Mathf.Clamp01((float)(Of.Tossed / Of.TossedOf)) : 1, flat = Smooth(.35f, .95f, u);
            var goal = toward != null ? toward.Top : Ground(150) - new Vector2(0, Flat * .5f);
            // Whom it is for may change on the way, and he moves: it swings over, and at the end it is there.
            cakeTo = cakeT <= 0 ? goal : Vector2.Lerp(goal, cakeTo, Mathf.Exp(-dt * (12 + 70 * u * u)));
            cakeT += dt;
            float rise = cakeFrom.y - cakeTo.y, high = Mathf.Max(80, cakeHigh - rise * .5f);
            cakeAt = Vector2.Lerp(cakeFrom, cakeTo, u) - new Vector2(0, 4 * high * u * (1 - u));
            cakeTurn = Mathf.Lerp(cakeTurn0, 0, u) + cakeSpin * u;
            int order = toward != null ? toward.Fig.Order + 24 + Of.Id % 12 : Design.Depth(cakeFloor) + 200;
            CakeDraw(dt, Mathf.Lerp(1, CakeWide, flat), Mathf.Lerp(1, CakeHigh, flat), order, 1 - Smooth(.1f, .6f, u) * (toward != null ? 1 : .4f));
        }

        /// <summary>It is alive and slides off: down to where the rules have it now, and up on its feet.</summary>
        public void Off()
        {
            if (!Made || cake == Cake.None || cake == Cake.Slides) return;
            Unpile();
            cakeTurn0 = cakeTurn;
            cakeFrom = cakeAt;
            cakeT = 0;
            cakeDown = false;
            cake = Cake.Slides;
        }

        void StepSlide(float dt)
        {
            cakeT += dt;
            float u = Mathf.Clamp01(cakeT / SlideTime);
            var ground = Ground(0);
            var goal = ground - new Vector2(0, Flat * .5f);
            cakeFloor = Mathf.Lerp(cakeFloor, ground.y, u);
            // To the side first, then down.
            cakeAt = new Vector2(Mathf.Lerp(cakeFrom.x, goal.x, 1 - (1 - u) * (1 - u)), Mathf.Lerp(cakeFrom.y, goal.y, u * u));
            // On its feet again it comes down.
            cakeTurn = Mathf.Lerp(cakeTurn0, Mathf.Round(cakeTurn0 / 360) * 360, Smooth(0, 1, u));
            if (u >= 1 && !cakeDown)
            {
                cakeDown = true;
                Puff(0, 2);
            }
            // (Struck down already it lies there until the rules say so, but not for long.)
            bool lies = Of.Hp < 1 && cakeT < 1.4f;
            float up = lies ? 0 : Mathf.Clamp01((cakeT - SlideTime) / PopTime), pop = up <= 0 ? 0 : 1 + 2.2f * Mathf.Pow(up - 1, 3) + 1.2f * (up - 1) * (up - 1);
            float high = Mathf.LerpUnclamped(CakeHigh, 1, pop), wide = Mathf.LerpUnclamped(CakeWide, 1, pop);
            if (u >= 1) cakeAt.y = ground.y - Fig.TopY * high * .5f;
            CakeDraw(dt, wide, high, Design.Depth(cakeFloor), u);
            if (up >= 1) UpAgain();
        }

        /// <summary>Round and on its feet: from here on it goes on as if nothing had been.</summary>
        void UpAgain()
        {
            Unpile();
            cake = Cake.None;
            turn = squash = give = default;
            walked = Of.Walked;
            hurt = bright = wasAir = rolled = rolling = landing = 0;
            slid = outs = false;
            stepsDown = 0;
            first = true;
            swam = false;
        }

        // In no pile and on its way to none any more.
        void Unpile()
        {
            Aims(null);
            if (under != null) under.cakes.Remove(this);
            under = null;
        }

        // The one who bore them is given back: nothing of it stays with them.
        void Spill()
        {
            Unpile();
            cake = Cake.None;
            heap = coming = 0;
            if (cakes == null) return;
            foreach (var c in cakes) c.under = null;
            cakes.Clear();
        }

        /// <summary>That was its end: off the pile it slides, or out of the air it falls, and where it lands it is gone in scraps.</summary>
        public void Scraps(int size)
        {
            if (!Made) return;
            var on = under;
            Unpile();
            cake = Cake.Lies;
            var from = cakeAt;
            float floor = Ground(0).y, turned = cakeTurn, way = Aside < 0 ? -1 : 1;
            // Behind the one they lay on, away from the three; from the road it goes nowhere.
            float far = on != null && on.Made ? on.Feet.x + way * ((float)on.Of.Wide + 26 + 70 * Own(4)) : from.x + (floor - from.y > 70 ? way * (30 + 50 * Own(4)) : 0);
            if (on != null && on.Made) floor = on.Feet.y - 6 + 14 * Own(5);
            var to = new Vector2(far, floor - Flat * .5f);
            float fall = floor - from.y > 40 ? SlideTime + .05f * Own(6) : .04f, rest = fall + .10f, life = rest + .12f, last = 0;
            bool landed = false;
            Anim.Float(0, 1, life, v =>
            {
                if (Fig == null) return;
                float t = v * life, u = Mathf.Clamp01(t / fall), gone = Mathf.Clamp01((t - rest) / .12f), dt = t - last;
                last = t;
                cakeAt = new Vector2(Mathf.Lerp(from.x, to.x, 1 - (1 - u) * (1 - u)), Mathf.Lerp(from.y, to.y, u * u));
                cakeTurn = turned + way * -14 * Mathf.Sin(u * Mathf.PI);
                cakeFloor = floor;
                if (!landed && u >= 1)
                {
                    landed = true;
                    Feet = new Vector2(cakeAt.x, floor);
                    fx.Fell(this, size);
                }
                CakeDraw(dt, CakeWide * (1 - gone), CakeHigh * (1 - gone), Design.Depth(floor), u * (1 - gone));
            }, Ease.Linear).OnComplete(Drop);
        }

        /// <summary>Its picture with its middle at `cakeAt`, so wide and so high of what it is, turned by `cakeTurn`.</summary>
        void CakeDraw(float dt, float wide, float high, int order, float shadow)
        {
            Tall = Fig.TopY;
            Feet = new Vector2(cakeAt.x, cakeFloor);
            Lift = cakeFloor - cakeAt.y - Tall * .5f;
            sunk = 0;
            Fig.SetFeet(cakeAt.x, cakeFloor);
            Fig.Order = order;
            // First pressed flat, then turned: about its own middle, wherever that is.
            float own = cakeTurn, rad = own * Mathf.Deg2Rad, half = Tall * .5f * high;
            var art = Fig.ArtRoot;
            art.localPosition = new Vector3(half * Mathf.Sin(rad), cakeFloor - cakeAt.y - half * Mathf.Cos(rad), 0) / (Design.PixelsPerUnit * Fig.transform.localScale.y);
            art.localRotation = Quaternion.Euler(0, 0, own);
            art.localScale = new Vector3(wide, high, 1);
            Fig.Monster?.Pose(dt, 0, Tall, 0, 0, 0, false);
            foreach (var r in Fig.Renderers) if (r != null && r != round) MaskClimbScreen.CardOn(r, cakeAt.x, cakeFloor, 0, 0);
            // (As long as it is in the air it keeps some of the colour of whoever threw it there.)
            if (cake == Cake.Flies && dyedBy >= 0) dyed = Mathf.Max(dyed, DyeGoes * .4f);
            StepHue(dt);
            RoadHero.Oval(shade, cakeAt.x, cakeFloor, (float)Of.Wide * 2.8f, Mathf.Max(0, cakeFloor - cakeAt.y - half), shadow);
        }
    }
}
