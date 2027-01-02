using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg
{
    /// <summary>A monster on the road (2026-12-23): its cut-out figure walks by the ground it covers, raises its blow and strikes
    /// when the rules count it, flies when it is thrown. How it goes when it falls: RoadFoeEnds.cs.</summary>
    internal sealed partial class RoadFoe
    {
        public readonly RoadUnit Of;
        /// <summary>Where it stands and how high its head is now, stage px.</summary>
        public Vector2 Feet { get; private set; }
        public float Tall { get; private set; }
        /// <summary>How high it is off the road.</summary>
        public float Lift { get; private set; }
        public Vector2 Heart => new Vector2(Feet.x, Feet.y + sunk * .55f - Lift - Tall * .5f);
        public Figure Fig { get; private set; }
        /// <summary>The block under the pointer will hit it; whose that is (the mask's number).</summary>
        public bool Lit;
        public int LitBy = -1;
        /// <summary>So much stands over it already, px of the screen: its numbers begin above that.</summary>
        public float Sign;
        readonly Transform world;
        readonly RoadFx fx;
        readonly bool small;
        SpriteRenderer shade, round;
        MaskClimbScreen.Spring turn, squash, give;
        float time, walk, hurt, wasAir, lit, bright, dusty, rolled, rolledFrom, frost, drawn, dragged;
        // Poses that come and go in a few frames instead of one: how much of the charge, of the chain's pull and of the daze shows; how far the charge had come.
        float charge, ran, pulled, dazed;
        // Sent back by the wall: how much of the roll shows, how much of its landing is over, from which turn and height it lands; the pose it was in before.
        float rolling, landing, landFrom, landHigh, poseX, poseTurn, poseLow, poseGrow = 1, poseHit;
        double walked;
        bool white, shook;
        readonly List<Material> kept = new List<Material>();
        /// <summary>No two of a crowd are quite alike (2026-12-25, evening: to fresh eyes it was one ball "copied many times"): as drawn, colder, warmer, darker, lighter.</summary>
        static readonly Color[] Skins = { Color.white, new Color(.82f, .94f, 1.02f), new Color(1.1f, .93f, .84f), new Color(.84f, .82f, .9f), new Color(1.03f, 1.08f, .88f) };
        readonly Color skin = Color.white;
        readonly float grown = 1;

        public RoadFoe(Transform world, RoadUnit of, RoadFx fx)
        {
            this.world = world;
            this.fx = fx;
            Of = of;
            small = of.Of.Tall < 100;
            Tall = (float)of.Of.Tall;
            Feet = Ground(0);
            if (of.Of.Boss) return;
            var skins = Penguin ? GangSkins : Skins;
            skin = skins[of.Id * 7 % skins.Length];
            if (small) grown = .92f + .16f * (of.Id * 13 % 7) / 6f;
        }

        /// <summary>Its picture is loaded before it comes, and the sheet its loose pieces lie on, if it has one (PaperMonster.CutRigs.cs).</summary>
        public static void Preload(int kind)
        {
            string key = RoadKits.Foes[kind].Art;
            Art.Preload(key);
            Art.Preload(key + "_parts");
            if (RoadKits.Foes[kind].Coat > 0)
            {
                Art.Preload(TwoArt(RoadKits.Foes[kind]));
                Art.Preload(TwoArt(RoadKits.Foes[kind]) + "_parts");
                Art.Preload(EmptyArt);
            }
            if (RoadKits.Foes[kind].Hoops > 0) Art.Preload(HoopArt(RoadKits.Foes[kind]));
            if (kind == RoadKits.Penguin) foreach (string one in gangArt) Art.Preload(one);
            if (RoadKits.Foes[kind].Gulps <= 0) return;
            Art.Preload(FullArt(RoadKits.Foes[kind]));
            Art.Preload(FullArt(RoadKits.Foes[kind]) + "_parts");
        }

        /// <summary>Its figure is made while it is still far off.</summary>
        public bool Made => Fig != null;
        public void Make()
        {
            if (Made) return;
            // The small ones are painted looking left already, the big ones to the right.
            Fig = TakeBody(world, Of.Of.Art, (float)Of.Of.Tall * grown, (small ? 1 : -1) * Side);
            Fig.SetFeet(Feet.x, Feet.y);
            Fig.gameObject.SetActive(true);
            round = Fig.Shadow;
            shade = TakeShade(world);
            MakeFull();
            MakeTwo();
            MakeHoop();
            MakeGang();
            if (!small) cakes ??= new List<RoadFoe>(RoadFight.PileMost);
            Step(0, true);
        }

        /// <summary>It lost this much: a shudder, harder the more it was. `by`: whose block it was (the mask's number): all it hits are in his colour for a moment, so that one sees
        /// whom a press has hit and whose it was. What a hero strikes by himself (`size` 0) only makes it brighter.</summary>
        public void Struck(double amount, int size, int by)
        {
            float hard = Mathf.Clamp01((float)(amount / Of.MaxHp) * 2.2f);
            // Not at every hit: a block that hits it again and again would paint it over for good, and two at once would make it flicker. (The raccoons in their coat a little:
            // it is their fall that is to be seen.)
            if (size > 0 && by >= 0 && sinceDyed > (by == dyedBy ? .3f : .15f))
            {
                dyed = DyeStays + DyeGoes;
                dyedBy = by;
                sinceDyed = 0;
            }
            bright = Mathf.Max(bright, size > 0 ? 1 : .6f);
            hurt = 1;
            turn.Speed -= 60 + 260 * hard;
            give.Speed += 40 + 220 * hard;
            squash.Speed += 1.2f + 3 * hard;
        }

        // --- In the colour of whose block hits it ---

        const float DyeStays = .07f, DyeGoes = .13f;
        /// <summary>How long that colour still shows; since when; whose it is. How much of any is on it now, told to the drawing only while there is some.</summary>
        float dyed, sinceDyed = 9, called;
        int dyedBy = -1;
        bool hued;
        static readonly int HueId = Shader.PropertyToID("_CardHue");
        static readonly MaterialPropertyBlock hues = new MaterialPropertyBlock();
        /// <summary>A small one is all of it, a big one keeps its own drawing, and of the giant one sees no more than that he was hit.</summary>
        float Dyes => small ? 1 : Of.Of.Boss ? .42f : Of.Of.Coat > 0 ? .45f : .62f;

        internal static void Hue(SpriteRenderer r, Color c, float much)
        {
            r.GetPropertyBlock(hues);
            hues.SetVector(HueId, new Vector4(c.r, c.g, c.b, much));
            r.SetPropertyBlock(hues);
        }

        void Hue(Color c, float much)
        {
            if (much <= 0 && !hued) return;
            hued = much > 0;
            foreach (var r in Fig.Renderers) if (r != null && r != round) Hue(r, c, much);
        }

        /// <summary>Another picture of it is shown from now on: on this one nothing stays of a hit.</summary>
        void Bared()
        {
            White(false);
            Hue(Color.white, 0);
        }

        /// <summary>Hit just now it is in that hero's colour; whoever runs to the hyena's face or box is in his, so that one sees whom he has called; whom the block under the
        /// pointer will hit beats softly in the colour of his.</summary>
        void StepHue(float dt)
        {
            sinceDyed += dt;
            dyed = Mathf.Max(0, dyed - dt);
            called = Mathf.MoveTowards(called, Runs ? 1 : 0, dt * 8);
            float much = Mathf.Clamp01(dyed / DyeGoes) * Dyes;
            if (much > 0) Hue(RoadHue.Of(dyedBy), much);
            else if (called > 0) Hue(RoadHue.Of(RoadFight.Hyena), called * (small ? .55f : .36f));
            else Hue(RoadHue.Of(LitBy), lit * (.27f + .15f * Mathf.Sin(Time.unscaledTime * 9)) * (small ? 1 : .8f));
        }

        static float Smooth(float a, float b, float x) => MaskClimbScreen.Smooth(a, b, x);

        /// <summary>Figure.SetTint without asking every part for its name: that leaves a string behind each time. Its own shade stays in it.</summary>
        void Tint(Color c)
        {
            c *= skin;
            foreach (var r in Fig.Renderers) if (r != null && r != round) r.color = new Color(c.r, c.g, c.b, r.color.a);
        }

        public void Step(float dt, bool seen)
        {
            if (!Made) return;
            if (sack != null) sack.enabled = false;
            // (Eaten, tossed or stuck on somebody it wears no poster any more, and back on its feet it is not in the heap it was taken from: RoadFoeFace.cs.)
            if (on != null || cake != Cake.None || Of.Eaten != null)
            {
                grip = 0;
                Strip(true);
            }
            // (Whoever sticks on a Boar goes with its body: that one steps him, RoadFoeSpikes.cs.)
            if (on != null) return;
            // (Whom the pan has tossed: RoadFoePan.cs. Licked up before it was on its feet again, it hangs on the tongue.)
            if (cake != Cake.None && Of.Eaten != null) UpAgain();
            if (cake != Cake.None) { StepCake(dt); return; }
            // (Under the hare's bell: RoadFoeFlat.cs.)
            if (Under(Of.Belled)) return;
            if (Of.Eaten != null) { StepEaten(dt); return; }
            StepBelly(dt);
            // In ice nothing of it moves, and it is as blue as the ice.
            frost = Mathf.MoveTowards(frost, Of.Ice > 0 ? 1 : 0, dt * 9);
            if (Of.Ice <= 0) time += dt;
            hurt = Mathf.Max(0, hurt - dt * 5);
            bright = Mathf.Max(0, bright - dt * 7);
            float travel = Mathf.Max((float)(Of.Walked - walked), Went());
            walked = Of.Walked;
            walk = Mathf.MoveTowards(walk, Of.Walking ? 1 : 0, dt * 6);
            float w = (float)Of.Walked, bob = Penguin ? 0 : small ? Mathf.Abs(Mathf.Sin(w * .038f + Of.Id)) * 22 : Mathf.Abs(Mathf.Sin(w * .026f + Of.Id)) * 9;
            bob *= Smooth(0, 1, walk) * (1 - .6f * wet);
            bool rams = Of.Rams && !Of.Struck;

            float g = (float)Of.Gather, s = (float)Of.Strike;
            // The heavy blow: up in no time, there he stands and shakes, and down in a tenth. One that charges leans into it.
            float low = Of.Big ? (float)RoadFight.Lunge : .78f, raise = rams ? 0 : Smooth(0, Of.Big ? .3f : .7f, g) * (1 - Smooth(low, 1, g)), hit = Of.Struck ? s * s * (3 - 2 * s) : rams ? 0 : Smooth(low, 1, g);
            // Its ring is broken, or it is called off while it stands there drawn back: it comes down again, also in the air, not from one picture to the next.
            drawn = Of.Big && !Of.Struck ? raise : Mathf.MoveTowards(drawn, 0, dt * 7);
            // Out of its run it strikes within three or four frames.
            if (rams) ran = g;
            charge = Mathf.MoveTowards(charge, rams ? 1 : 0, dt * 20);
            if (!rams) hit *= 1 - charge;
            float stands = (float)Of.X + give.Step(dt, 0, 26, .6f), x = stands, angle = turn.Step(dt, 0, 26, .55f), up = bob, crouch = squash.Step(dt, 0, 30, .5f) * .05f, grow = 1;
            if (charge > 0)
            {
                angle += charge * (11 + 5 * Mathf.Sin(w * .05f));
                grow += .10f * ran * charge;
            }
            if (rams)
            {
                // Its hooves tear up the road.
                if ((dusty += travel) > 74) { dusty = 0; Puff(x - (float)Of.X + (float)Of.Wide, 3); }
            }
            // (The Mammoth does not rear up for it: RoadFoeSneeze.cs.)
            else if (Of.Of.Sneezes) raise = hit = drawn = 0;
            else if (Of.Big || drawn > 0 && Of.Doing == RoadAct.None)
            {
                if (!Of.Big) raise = drawn;
                float k = Of.Of.Boss ? 1 : .62f;
                x += k * (64 * raise - 120 * hit) + Mathf.Sin(time * 58) * 4 * raise * g;
                // Back as he rears up, forward as it comes down.
                angle += 20 * hit - 25 * raise;
                grow += .20f * raise + .06f * hit;
                up += k * 48 * raise;
                crouch += .15f * hit;
            }
            else if (Of.Doing == RoadAct.Blow)
            {
                // The giant only snaps at him: rearing up is for the blow with the ring.
                bool boss = Of.Of.Boss;
                x += (boss ? 10 : 20) * raise - (boss ? 64 : 46) * hit;
                angle += (boss ? 9 : 15) * hit - (boss ? 4 : 9) * raise;
                crouch += (boss ? .05f : .07f) * raise + (boss ? .06f * hit : 0);
            }
            else if (!Of.Walking && Of.Air <= 0) angle += Mathf.Sin(time * 2.1f + Of.Id * 1.7f) * 2.4f * (1 - walk);
            StepWrong(dt, ref x, ref angle, ref up, ref crouch, ref grow, ref raise, ref hit);
            StepCoat(dt, ref angle, ref up, ref raise);
            StepMother(dt, ref x, ref angle, ref up, ref crouch);
            StepFace(dt, ref x, ref angle, ref up, ref crouch, ref grow, ref raise, ref hit);
            StepSneeze(dt, ref x, ref angle, ref crouch, ref grow, ref raise, ref hit);
            StepGang(dt, travel, ref x, ref angle, ref up);
            StepFlat(dt, ref angle, ref up, ref crouch, ref raise, ref hit);
            StepDry(dt, ref x, ref angle, ref crouch);
            StepBlind(ref x, ref angle);
            StepTrip(dt, ref x, ref angle, ref up, ref crouch, ref raise, ref hit);

            Lift = (float)Of.High;
            if (hoop != null) StepHoop(dt, stands, ref x, ref angle, ref up, ref crouch, ref grow, ref hit);
            // (Sent off by the hockey stick it slides as it stands: RoadFoeSack.cs.)
            else if (Of.Rolls > 0 && !Of.RunsBack && !Of.Puck)
            {
                // Sent back by the wall: low over the road, over and over, the road's dust behind it. The pose of its blow runs out in the first .06 s.
                rolling = Mathf.MoveTowards(rolling, 1, dt / .06f);
                float left = 1 - Smooth(0, 1, rolling);
                landing = 0;
                rolled -= 1050 * dt;
                angle = (small ? -rolled : rolled) + left * poseTurn;
                x = stands + left * poseX;
                grow = 1 + left * (poseGrow - 1);
                hit = Mathf.Max(hit, left * poseHit);
                Lift = (34 + 26 * Mathf.Abs(Mathf.Sin((float)Of.Rolls * 11))) * (1 - left);
                crouch = left * poseLow;
                landFrom = rolled;
                landHigh = Lift;
                if ((dusty += Mathf.Abs((float)Of.X - rolledFrom)) > 90) { dusty = 0; Puff(x - (float)Of.X - 30, 5); }
                rolledFrom = (float)Of.X;
            }
            else if (rolled != 0)
            {
                // It comes to lie: the turn it is in goes on until it is upright again, and it comes down with it.
                if (landing <= 0) Puff(x - (float)Of.X, 7);
                landing = Mathf.Min(1, landing + dt / .12f);
                rolled = Mathf.Lerp(landFrom, Mathf.Floor(landFrom / 360) * 360, landing);
                angle = (small ? -rolled : rolled) + angle * landing;
                Lift = Mathf.Max(Lift, landHigh * (1 - landing * landing));
                crouch *= landing;
                if (landing >= 1) { rolled = landing = 0; squash.Speed += 9; }
            }
            StepGlide(dt, ref angle);
            if (Of.Rolls <= 0)
            {
                rolling = 0;
                poseX = x - stands;
                poseTurn = Mathf.DeltaAngle(0, angle);
                poseLow = crouch;
                poseGrow = grow;
                poseHit = hit;
            }
            pulled = Mathf.MoveTowards(pulled, Of.Dragged ? 1 : 0, dt * 20);
            if (pulled > 0)
            {
                // By the chain: its feet go first.
                angle -= (small ? 24 : 15) * pulled;
                up += 5 * Mathf.Abs(Mathf.Sin(time * 34 + Of.Id)) * pulled;
            }
            if (Of.Dragged)
            {
                // The road's dust behind it.
                if ((dusty += Mathf.Abs((float)Of.X - dragged)) > (small ? 150 : 80) && (!small || Of.Id % 3 == 0)) { dusty = 0; Puff(x - (float)Of.X + 14, small ? 2 : 4); }
            }
            dazed = Mathf.MoveTowards(dazed, !Of.Dragged && Of.Air <= 0 && Of.Ice <= 0 ? Mathf.Clamp01((float)System.Math.Max(Of.Daze, Of.Reels) * 4) : 0, dt * 20);
            if (dazed > 0)
            {
                // It does not know where it is.
                angle += (small ? 13 : 8) * dazed * Mathf.Sin(time * 7.5f + Of.Id * 1.3f);
                crouch += .06f * dazed;
            }
            dragged = (float)Of.X;
            // On the line he goes over once on his way. (Picked up as flat as paper he springs up as he rises: RoadFoeFlat.cs.)
            if (Of.Swung) { angle += (Of.SwungBack ? 360 : -360) * Smooth(.1f, 1, (float)Of.Swing); crouch = Of.Of.Boss ? 0 : FlatBy * flatU; }
            float beside = 0;
            if (Of.Air > 0)
            {
                float u = 1 - (float)(Of.Air / Of.AirOf);
                if (stepsDown > 0) Lift = stepsDown * (1 - u * u);
                else if (outs) beside = FliesOut(u, x, ref angle, ref grow);
                else if (slid) Slide(u, ref x, ref angle);
                else if (yanked) HangsUp(u, ref angle, ref crouch);
                // One in ice flies as one block with it.
                else if (Of.Ice <= 0 && !Of.Swung) angle += small ? -360 * Smooth(0, 1, u) : -34 * Mathf.Sin(u * Mathf.PI);
            }
            else if (wasAir > 0)
            {
                squash.Speed += 7;
                if (!slid) Puff(x - (float)Of.X, small ? 2 : Of.Of.Boss ? 7 : 4);
                slid = outs = yanked = false;
                stepsDown = 0;
            }
            wasAir = (float)Of.Air;

            Feet = Piled(Swims(x - (float)Of.X, dt), dt, ref angle, ref up, ref crouch) + new Vector2(beside, 0);
            x = Feet.x;
            float floor = Feet.y;
            Fig.SetFeet(x, floor + sunk);
            if (Of.InRing)
            {
                up += Hop;
                Fig.SetFacing((small ? 1 : -1) * Side);
                // As deep in the picture as the ground it is over, not as the water it lies in.
                Fig.Order = Design.Depth(floor - wet * RoadStage.WaterLow);
            }
            // What it does to its own is to be seen: before everybody else, as long as it lasts.
            // (So does the wheel along the road; round the three it is before or behind them as it goes.)
            if (Of.Wrong > 0 || Wheels && !Of.InRing) Fig.Order = Design.Depth(floor + 90);
            // (And their fall before the blast that brought them down.)
            if (Of.Topples > 0) Fig.Order = RoadFx.Over + 8;
            // (On her back she lies before the other big ones, and as she comes up over all who helped her.)
            if (Of.OnBack > 0) Fig.Order = Design.Depth(ComesOver ? floor + 64 : RoadStage.Y(.45));
            PiledLast(floor);
            Tall = Fig.TopY;
            // A mirrored one's own turn goes the other way round. In the air it turns about its middle, and about the same point until it has landed.
            float own = small ? angle : -angle, pivot = Tall * .48f * (slid ? 1 : Mathf.Max(balled, Mathf.Clamp01(Mathf.Max(Lift, landing > 0 ? landHigh : 0) / 40))), rad = own * Mathf.Deg2Rad;
            var art = Fig.ArtRoot;
            art.localPosition = new Vector3(pivot * Mathf.Sin(rad), up + Lift + pivot * (1 - Mathf.Cos(rad)), 0) / (Design.PixelsPerUnit * Fig.transform.localScale.y);
            art.localRotation = Quaternion.Euler(0, 0, own);
            grow += .05f * lit;
            art.localScale = new Vector3(About * grow * (1 + crouch * .7f) * Slim, grow * (1 - crouch), 1);
            if (Wheels) Spins(up, crouch);
            shown = angle;
            StepStuck(dt);
            StepCakes(dt);
            StepPoster(dt);
            StepHat(dt);
            StepSack(dt, travel, seen);
            if (!seen) return;
            // In ice it does not breathe either, once its last step and the shudder of a blow have run out.
            if (Of.Ice <= 0 || frost < 1 || hurt > 0 || shook) Fig.Monster?.Pose(dt, travel, Tall, raise, hit, hurt, false);
            shook = hurt > 0;
            White(false);
            if (!white)
            {
                lit = Mathf.MoveTowards(lit, Lit ? 1 : 0, dt * 9);
                // Whom the block under the pointer will hit: they glow and swell in one beat.
                var tint = Color.white * (1 + (.17f + .13f * Mathf.Sin(Time.unscaledTime * 9)) * lit + .55f * bright);
                // While its ring closes it stands out white-hot, faster and faster.
                if (Of.Big) tint = Color.Lerp(tint, new Color(1.9f, 1.55f, 1.2f, 1), (rams ? 1 : raise) * (Of.Of.Sneezes ? .4f : 1) * (.35f + .25f * g + .25f * Mathf.Sin(time * (13 + 12 * g))));
                if (frost > 0) tint = Color.Lerp(tint, new Color(.60f, .88f, 1.32f, 1) * (1 + .5f * bright), .8f * frost);
                Tint(tint);
                foreach (var r in Fig.Renderers) if (r != null && r != round) MaskClimbScreen.CardOn(r, x, floor, 0, 0);
                StepHue(dt);
            }
            if (Of.InRing) Wet(line != 0);
            else if (Of.Of.Tips > 0) Sits(Of.OnBack > 0);
            Shade(1 - .45f * wet);
        }

        void Shade(float strength)
        {
            var body = Fig.Body;
            if (body == null) return;
            // How far its feet are off the road: thrown, leaping or in its step.
            RoadHero.Oval(shade, Feet.x, Feet.y, (float)Of.Wide * (small ? 2.8f : Of.Of.Boss ? 1.6f : Wheels ? .5f + .7f * broad : 2.2f + .16f * swell), Lift + Hop, line != 0 && wet <= 0 ? 0 : strength);
        }

        // The whole figure in the pale of the card's back for a blink.
        void White(bool on)
        {
            if (on == white) return;
            white = on;
            if (on) kept.Clear();
            for (int i = 0; i < Fig.Renderers.Count; i++)
            {
                var r = Fig.Renderers[i];
                if (on) kept.Add(r != null ? r.sharedMaterial : null);
                if (r == null || r == round) continue;
                if (on) { r.sharedMaterial = Fx.FillMaterial; r.color = Color.white; }
                else if (i < kept.Count && kept[i] != null) r.sharedMaterial = kept[i];
            }
        }
    }
}
