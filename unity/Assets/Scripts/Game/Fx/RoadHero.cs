using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// A hero on the road. The first three have a body and walk (RoadBody). A mask without one floats (2026-12-23, his "they can
    /// float, no?"): it leans into its way and bobs by the ground it covers, never by a clock; Stone strikes with himself, Fire
    /// breathes in and spits, Ranger kicks back. What he does comes from the rules (RoadUnit.Gather and Strike), so what is seen
    /// lands when it counts.
    /// </summary>
    internal sealed class RoadHero
    {
        const int Bow = 0, Fire = 1, Stone = 6, Ram = 8;
        const float High = 94;
        /// <summary>The heroes stand in front of everything on the road, the one in front over the ones behind. Attacked from all sides they are as deep in the
        /// picture as they stand.</summary>
        public const int Top = 20950;
        public int Order => Layer ?? (Fly != null && Fly.Out ? Of.InRing ? Design.Depth(Fly.Shade.y) + 2 : Top - 16 : Of.InRing ? Design.Depth(Ground + (Ride != null ? Ride.Half * Ride.Grow * RoadStage.Lean : 0)) : Top + Mathf.RoundToInt(lane * 20));
        /// <summary>The line under his feet.</summary>
        float Ground => (Stands ?? (Of.InRing ? RoadStage.At(Of.Gx, Of.Gz).y + slip.y + Apart.y : RoadStage.Y(Ride != null ? lane * (1 - Ride.On) : lane))) + Off.y;

        int way = 1;
        /// <summary>1: he looks to the right, as on the road; -1: to the left. Attacked from all sides he turns to whom he strikes; straight ahead and straight behind
        /// he stays as he was.</summary>
        public int Way
        {
            get
            {
                if (!Of.InRing) return 1;
                if (Fly != null && Fly.Out) return way = Fly.Way;
                double c = System.Math.Cos(Of.Turn);
                if (!Of.Down && System.Math.Abs(c) > .12) way = c > 0 ? 1 : -1;
                return way;
            }
        }
        /// <summary>How much of his width one sees while he turns round: a sixteenth of a second, and never only his edge.</summary>
        float turn = 1;
        // Attacked from all sides, Ram is called to another side while he is still out on one: what lies between the two ways he makes up in a tenth of a second.
        Vector2 slip, stood;
        double faced = double.NaN;
        /// <summary>True: he goes another way from now on.</summary>
        bool Slips(float dt)
        {
            // (The hare goes from place to place by himself.)
            if (!Of.InRing || Ride != null) return false;
            var at = RoadStage.At(Of.Gx, Of.Gz);
            bool other = Of.Turn != faced && !double.IsNaN(faced) && System.Math.Abs(Of.Out) > 30;
            if (other) slip += stood - at;
            slip *= Mathf.Exp(-dt * 24);
            stood = at;
            faced = Of.Turn;
            return other;
        }

        /// <summary>A place measured from his feet, on the side he looks to.</summary>
        Vector2 By(Vector2 off) => new Vector2(X + Way * off.x * Big, Floor + off.y * Big);

        public readonly RoadUnit Of;
        /// <summary>The hare: how he rides on his stamp. Null: it is somebody else.</summary>
        public readonly RoadRide Ride;
        /// <summary>The mosquito: how he flies. Null: it is somebody else.</summary>
        public readonly RoadFly Fly;
        /// <summary>His middle now, stage px, and the floor under him; how high he is drawn.</summary>
        public Vector2 At { get; private set; }
        /// <summary>So far his ears or his feelers stand up over where the others' heads end, px (the hare, the mosquito, the llama): what hangs over a head hangs so much higher over his.</summary>
        public float Ears => Of.Kind == RoadFight.Hare ? 40 : Of.Kind == RoadFight.Mosquito ? 42 : Of.Kind == RoadFight.Llama ? 46 : 0;
        /// <summary>His middle, for his health and the words over him: the mosquito's stay at his own place while he is out among them.</summary>
        public Vector2 Place => Fly == null || body == null ? At : new Vector2(HomeX, Floor - (RoadFly.High + Side * .5f + body.Pose.Hop) * Big - Air);
        public float Floor { get; private set; }
        public readonly float Side;
        readonly Transform root;
        readonly SpriteRenderer face, shade, edge;
        readonly RoadBody body;
        readonly float lane, phase, breath;
        MaskClimbScreen.Spring push, tilt, pop;
        float time, walk, lift, flash, sore, fallen, cheer, gold, made = 9;
        Vector2 fallAt, fallSpeed;
        float fallTurn, fallSpin;
        bool bounced;

        public RoadHero(Transform world, RoadUnit of)
        {
            Of = of;
            if (of.Kind == RoadFight.Hare) Ride = new RoadRide(of);
            if (of.Kind == RoadFight.Mosquito) Fly = new RoadFly(of);
            lane = of.Seat == 0 ? .10f : of.Seat == 1 ? -.55f : .40f;
            phase = of.Seat * 1.9f;
            breath = 2.1f + .33f * of.Seat;
            root = new GameObject("hero " + of.Kind).transform;
            root.SetParent(world, false);
            face = root.gameObject.AddComponent<SpriteRenderer>();
            shade = MaskClimbScreen.MakeShade(world, "hero");
            body = RoadBody.Make(of.Kind, of.Arm, of.Seat, root.gameObject);
            if (body != null) edge = body.Edge(root);
            Side = body != null ? body.Pose.Tall : of.Kind == Stone ? 172 : 146;
        }

        /// <summary>The paper that makes him stronger is still on its way.</summary>
        public bool Waits;
        /// <summary>No gold edge at all: in the town gold means one thing, what comes next.</summary>
        public bool Plain;
        /// <summary>A menu's pointer is on him: the gold edge. In a fight nobody has one.</summary>
        public bool Pointed;
        /// <summary>He stands in the town, on this line (null: on the road, in his lane); this deep in the picture.</summary>
        public float? Stands;
        public int? Layer;
        /// <summary>In the town: how big he is (who works by the tree stands farther back).</summary>
        public float Big = 1;
        /// <summary>He stands at ease: his weapon hangs beside him.</summary>
        public bool Rests { set { if (body != null) body.Pose.Resting = value ? 1 : 0; } }
        /// <summary>On his way to another place in the town (RoadTownFlight): px beside his own place and under its line, px up in the air.</summary>
        public Vector2 Off;
        public float Air;

        bool dark;
        /// <summary>He is not his yet: whatever he does, he is only a shape of dark paper (RoadShape).</summary>
        public bool Dark { get => dark; set { dark = value; if (body != null) body.Dark = value; } }
        // Seconds since he began to turn over (under 0: he will), and how wide that leaves him.
        float turned = 99, wide = 1;
        string turnSound;

        /// <summary>He becomes his: `wait` seconds from now he turns over and is himself.</summary>
        public void TurnsOver(float wait = 0, string sound = null)
        {
            Dark = true;
            turned = -wait;
            turnSound = sound;
        }

        void Turns(float dt)
        {
            if (turned > RoadShape.Time) return;
            turned += dt;
            if (turned < 0) return;
            if (turnSound != null) { Sfx.Play(turnSound); turnSound = null; }
            float u = turned / RoadShape.Time;
            wide = RoadShape.Wide(u);
            if (!dark || !RoadShape.Up(u)) return;
            Dark = false;
            flash = .06f;
            PaperLight.Flash(new Vector2(X, Floor), RoadHue.Light(Of.Kind), 1, 380, .7f, 110);
        }

        const float WinkTime = .34f;
        float wink = -9;
        /// <summary>He gives a hop.</summary>
        public void Wink() => wink = 0;

        /// <summary>He is gone from the picture.</summary>
        public void Drop()
        {
            foreach (var o in new Component[] { root, shade }) if (o != null) Object.Destroy(o.gameObject);
        }

        /// <summary>He has a body: what he does starts at his weapon, not at a mask's middle.</summary>
        public bool Bodied => body != null;

        /// <summary>Where he stands, or where Ram is out on the road. (On his stamp the hare walks round its knob as he turns, he is not on its other side at once.)</summary>
        float X => HomeX + (Ride != null ? Ride.Beside - turn * Ride.Behind : 0) + (Fly != null ? Fly.Beside : 0);
        float HomeX => (float)Of.Gx + Off.x + slip.x + Apart.x;
        /// <summary>The spot of the ground the hare's stamp is over, and where his soles are, stage px.</summary>
        public Vector2 Under => new Vector2(X + turn * Ride.Behind + Way * Ride.Ahead, Floor);
        public Vector2 Soles => Design.FromWorld(root.position);
        /// <summary>Attacked from all sides they stand so close that the two in front hid the third one's face: they are drawn a little farther apart than the rules have them, the one
        /// behind higher up. Out on the deck Ram runs along the middle of his way.</summary>
        Vector2 Apart
        {
            get
            {
                if (!Of.InRing) return Vector2.zero;
                float home = Mathf.Max(0, 1 - Mathf.Abs((float)Of.Out) / 160);
                return new Vector2(Of.SpotX > 1 ? 13 : Of.SpotX < -1 ? -13 : 0, Of.SpotZ < 0 ? -24 : 0) * home;
            }
        }
        // Ram: where he was a frame ago, px he ran out there, how high he leaps on his way back.
        double wasOut, ran;
        bool otherWay;
        float leap, arc, falls;

        /// <summary>The middle of what he holds now (a mask: its own middle).</summary>
        public Vector2 Weapon => body != null ? By(body.Pose.Middle) : At;

        /// <summary>His hook is out on its chain: it does not hang from his hand as well.</summary>
        public bool Thrown { set { if (body != null) body.Thrown = value; } }

        /// <summary>The end of what he holds now: his chain and his line begin there.</summary>
        public Vector2 Tip => body != null ? By(body.Pose.Tip) : At;

        /// <summary>Where his weapon is when a blow of this size lands (0: his own): the hammer on the road, the flame, the bow.</summary>
        public Vector2 Lands(int size) => body != null ? By(body.Pose.Lands(size)) : At;

        /// <summary>A spot of his head now (px of the sheet he is drawn on, heroes.json).</summary>
        public Vector2 Head(Vector2 sheet) => body != null ? By(body.Pose.Put(RoadDoll.Head, sheet)) : At;
        /// <summary>His neck, right under his chin, and half as wide as that is, stage px: there the llama's scarf lies.</summary>
        public Vector2 Neck => body != null ? By(body.Pose.Neck) : At + new Vector2(0, Side * .25f);
        public float Collar => Of.Kind == 6 || Of.Kind == 8 ? 25 : 20;
        /// <summary>Ram is furious (RoadFx.StepRage), 0 to 1: the edge round him is red-hot.</summary>
        public float Heat;
        static readonly int InkId = Shader.PropertyToID("_Ink");
        static readonly Color Gold = new Color(1, .812f, .369f), Red = new Color(1, .42f, .10f);
        static MaterialPropertyBlock inkBlock;
        Color inked;

        // --- What the line round him says ---
        // In a fight there is one meaning to it: it was his block that was pressed last. A band in his colour for a moment, the wider the more are joined, then a thin line until
        // somebody else's is pressed (or it is long over). Another one's joined blocks make him stronger (the designer, 2026-12-26: "it could glow when it was activated by some ones
        // 2 block chain"): he lights up once in that one's colour, and as long as it lasts it lies at his feet (RoadFxForks.StepRound): with a line round all three all that time
        // nobody could say who had acted last. What he strikes by himself never has one.

        /// <summary>One px of the screen as the view is now, in px of the stage: the band is as wide from far off as from near.</summary>
        public float Fine = 1;
        // Seconds the band still stands, how wide it is, whose colour it has; seconds the thin line after it stays. How many pictures it has been in.
        float band, bandWide, last;
        int bandOf, drawn;
        const float BandOut = .12f, Thin = 2.6f, Stays = 1.5f;

        void Band(float wide, float seconds, int of)
        {
            if (band > BandOut && bandWide > wide && bandOf == of) { band = Mathf.Max(band, seconds); return; }
            bandWide = wide;
            band = seconds;
            bandOf = of;
        }

        /// <summary>Another one's block was pressed: only the last press is lit.</summary>
        public void Yields()
        {
            band = Mathf.Min(band, BandOut);
            last = Mathf.Min(last, BandOut);
        }

        /// <summary>What he put there a while ago goes off now: a short one.</summary>
        public void Answers() => Band(3.2f, .24f, Of.Kind);

        /// <summary>The joined blocks of `kind` have just made him stronger: he lights up in that one's colour.</summary>
        public void Given(int kind) { if (kind != Of.Kind) Band(4.4f, .55f, kind); }

        /// <summary>Another one's joined blocks have woken him (the hare): a hop, and until he goes he glows in that one's colour. Then he leaps in his own.</summary>
        public void Wakes(int kind)
        {
            Band(6, .5f, kind);
            Wink();
            PaperLight.Flash(new Vector2(At.x, Floor), RoadHue.Light(kind), .9f, 250, .4f, 110);
        }

        /// <summary>The line round him, the loudest reason first.</summary>
        void Edges(float dt, float gold)
        {
            band = Mathf.Max(0, band - dt);
            last = Mathf.Max(0, last - dt);
            // (Whose blocks he goes for one sees until he goes, also if another one is pressed meanwhile.)
            if (Of.Called && Of.Leap == null && bandOf != Of.Kind) band = Mathf.Max(band, BandOut);
            if (edge == null) return;
            // Drawn once behind the black, all but unseen: its drawing program is a new one, and the first press would wait for it.
            if (drawn < 3) { drawn++; body.Shine(edge, 1, .012f, 1); return; }
            float stands = 1 - Mathf.Clamp01(fallen * 3), own = Mathf.Clamp01(band / BandOut), after = Mathf.Clamp01(last / BandOut);
            var ink = Gold;
            float wide = 3.2f, much = gold, rim = 0;
            if (Heat > 0) { ink = Color.Lerp(Gold, Red, Heat * 1.4f); wide = 3.2f + (2 + 1.2f * Mathf.Sin(time * 16)) * Heat; much = Mathf.Max(Heat, gold); }
            // (As it goes it draws in, it does not pale.)
            if (own > 0 || after > 0 && Heat <= 0 && gold <= 0)
            {
                ink = RoadHue.Of(own > 0 ? bandOf : Of.Kind);
                wide = Fine * Mathf.Max(own > 0 ? bandWide * (.4f + .6f * own) : 0, after > 0 ? Thin * (.4f + .6f * after) : 0);
                much = Mathf.Clamp01(Mathf.Max(own, after) * 2);
                rim = 1.6f * Fine;
            }
            body.Shine(edge, wide, much * stands, rim);
            if (ink == inked || much <= .01f) return;
            inked = ink;
            inkBlock ??= new MaterialPropertyBlock();
            edge.GetPropertyBlock(inkBlock);
            inkBlock.SetColor(InkId, ink);
            edge.SetPropertyBlock(inkBlock);
        }

        /// <summary>One more like him, `off` px beside him, as he looks right now (Ram's herd).</summary>
        public void Like(SpriteRenderer r, Vector2 off, float size, int order, bool on)
        {
            if (r.enabled != on) r.enabled = on;
            if (!on || face.sprite == null) return;
            if (r.sprite != face.sprite) { r.sprite = face.sprite; Fx.BindTexture(r); }
            var t = r.transform;
            var at = Design.FromWorld(root.position) + off;
            t.position = Design.World(at.x, at.y);
            t.localRotation = root.localRotation;
            t.localScale = root.localScale * size;
            r.sortingOrder = order;
            MaskClimbScreen.CardOn(r, at.x, Floor + off.y, 0, dark ? 2 : 0, .12f);
        }

        /// <summary>Out along the road and back again: how far this frame. True: he was put somewhere else, his feet begin anew.</summary>
        bool Storm(float dt)
        {
            double way = Of.Out - wasOut;
            wasOut = Of.Out;
            bool put = System.Math.Abs(way) > 420 || otherWay;
            if (way > 0 && !put && Ride == null) ran += way;
            double u = Of.Kind == Ram && Of.Arm == 0 && Of.Doing == RoadAct.Skill && Of.Size < RoadFight.Round ? Of.T / System.Math.Max(.001, Of.Tail) : 0;
            // His next block cuts his leap back short: he comes down in a tenth of a second, not at once.
            float was = arc;
            arc = u > .5 && u < 1 ? Mathf.Sin((float)(u - .5) * 2 * Mathf.PI) * (46 + 26 * Of.Size) : 0;
            falls = was - arc > 30 ? was - arc : Mathf.MoveTowards(falls, 0, dt * 1100);
            leap = (wink > 0 && wink < WinkTime ? 17 * Mathf.Sin(Mathf.PI * wink / WinkTime) : 0) + arc + falls + (Ride?.Soles ?? 0) + (Fly?.Soles ?? 0);
            return put;
        }

        public void Skill(int size, bool again = false)
        {
            // His own round block (4) is as big as three.
            size = Mathf.Min(size, 3);
            // He swells at once, in the picture of the press, whatever his own movement does then.
            pop.Speed += body != null ? 9 + 2.5f * size : .9f + .5f * size;
            Band(size == 3 ? 7 : size == 2 ? 5 : 3.6f, .30f + .08f * size + BandOut, Of.Kind);
            if (!again) last = Stays;
            PaperLight.Flash(new Vector2(At.x, Floor), RoadHue.Light(Of.Kind), .55f + .25f * size, 190 + 70 * size, .45f, 110);
        }

        /// <summary>Paper has come to him between two fights: he swells for a moment in his own light.</summary>
        public void Paid()
        {
            pop.Speed += 2.4f;
            made = 0;
            PaperLight.Flash(new Vector2(At.x, Floor), RoadHue.Light(Of.Kind), 1, 380, .7f, 110);
        }

        public void Hurt(double amount)
        {
            sore = 1;
            // Only a heavy blow blinks.
            if (amount > Of.MaxHp * .12) flash = .05f;
            push.Speed -= 90 + Mathf.Min(420, (float)amount * 12);
            tilt.Speed += 90 + Mathf.Min(300, (float)amount * 9);
        }

        /// <summary>A gust goes over him: he is bent back by it and stands again.</summary>
        public void Reel()
        {
            push.Speed -= 560;
            tilt.Speed += 330;
        }

        public void Fall()
        {
            body?.Pose.Fall();
            fallAt = At;
            fallSpeed = new Vector2(-95, -330);
            fallTurn = root.localEulerAngles.z;
            fallSpin = 210;
            fallen = .001f;
            flash = 0;
        }

        /// <summary>Thorn has brought him back: he stands again.</summary>
        public void Rise()
        {
            body?.Pose.Rise();
            fallen = 0;
            bounced = false;
            sore = flash = 0;
            root.localRotation = Quaternion.identity;
            pop.Speed += 3;
            push = tilt = default;
        }

        /// <summary>The hyena bends over with laughter for so long.</summary>
        public void Laugh(float seconds) => body?.Pose.Laugh(seconds);

        /// <summary>The road is theirs: they hop.</summary>
        public void Cheer() => cheer = .001f;

        static float Smooth(float a, float b, float x) => MaskClimbScreen.Smooth(a, b, x);

        public void Step(float dt, bool lit)
        {
            if (wink > -5) wink = wink > WinkTime ? -9 : wink + dt;
            Turns(dt);
            Ride?.Step(dt);
            if (body != null) { StepBody(dt, lit); return; }
            if (face.sprite == null)
            {
                face.sprite = MaskClimbScreen.MaskPicture(Of.Kind);
                // (Without any picture he is still somewhere: what he throws starts there.)
                if (face.sprite == null) { Floor = Ground; At = new Vector2(X, Floor - High); return; }
                Fx.BindTexture(face);
            }
            time += dt;
            otherWay = Slips(dt);
            Floor = Ground;
            if (fallen > 0) { Lie(dt); return; }
            walk = Mathf.MoveTowards(walk, Of.Walking ? 1 : 0, dt * 4.5f);
            lift = Mathf.MoveTowards(lift, lit ? 1 : 0, dt * 8);
            sore = Mathf.Max(0, sore - dt * 4.5f);
            float go = Smooth(0, 1, walk), stride = (float)Of.Walked * .036f + phase;
            Storm(dt);
            float x = X + push.Step(dt, 0, 17, .55f);
            float up = leap + High + Mathf.Sin(time * breath + phase) * 4.5f * (1 - .5f * go) + Mathf.Abs(Mathf.Sin(stride)) * 15 * go;
            float turn = -7 * go + Mathf.Sin(stride) * 3.4f * go + Mathf.Sin(time * 1.45f + phase) * 1.8f * (1 - go) + tilt.Step(dt, 0, 17, .42f);
            float size = 1 + pop.Step(dt, 0, 24, .42f) * .06f + .06f * Smooth(0, 1, lift), wide = this.wide, tall = 1;
            up += 13 * Smooth(0, 1, lift);

            // He raises it, and the last third of that is the blow: it lands as the rules count it, then he comes back.
            float g = (float)Of.Gather, s = (float)Of.Strike;
            float raise = Smooth(0, .60f, g) * (1 - Smooth(.68f, 1, g)), hit = Of.Struck ? s * s * (3 - 2 * s) : Smooth(.68f, 1, g);
            if (Of.Doing == RoadAct.Blow)
            {
                if (Of.Kind == Stone || Of.Kind == Ram) { x += 74 * hit - 26 * raise; turn += 16 * raise - 21 * hit; up += 12 * raise - 22 * hit; wide += .05f * hit; }
                else if (Of.Kind == Fire) { x += 24 * hit - 13 * raise; turn += 11 * raise - 13 * hit; size += .10f * raise; }
                else { x -= 9 * raise + 20 * hit; turn += 5 * raise + 10 * hit; }
            }
            else if (Of.Doing == RoadAct.Skill)
            {
                float big = Of.Size;
                if (Of.Kind == Stone)
                {
                    up += (34 + 30 * big) * raise - 34 * hit; x += 30 * hit; turn += 15 * raise - 9 * hit;
                    size += .06f * big * raise; wide += .14f * hit; tall -= .15f * hit;
                }
                else if (Of.Kind == Ram) { turn -= 30 * hit; up -= 22 * hit; size += .04f * big * hit; }
                else if (Of.Kind == Fire)
                {
                    size += (.10f + .05f * big) * raise; x += 32 * hit - 18 * raise; up += (10 + 12 * big) * raise; turn += 13 * raise - 17 * hit;
                }
                else { up += (26 + 24 * big) * Mathf.Max(raise, hit); turn += 17 * raise - 7 * hit; size += .04f * big * raise; x -= 12 * hit; }
            }
            if (cheer > 0) { cheer += dt; up += Mathf.Abs(Mathf.Sin(cheer * 6.5f + phase)) * 40 * Smooth(0, .4f, cheer); turn += Mathf.Sin(cheer * 6.5f + phase) * 7; }

            up = up * Big + Air;
            At = new Vector2(x, Floor - up);
            float k = Side * size * Big / Design.PixelsPerUnit;
            root.position = Design.World(At.x, At.y);
            root.localRotation = Quaternion.Euler(0, 0, turn);
            root.localScale = new Vector3(k * wide, k * tall, 1);
            face.sortingOrder = Order;
            if (flash > 0)
            {
                flash -= dt;
                face.sharedMaterial = Fx.FillMaterial;
                face.color = new Color(1, .84f, .74f);
            }
            else
            {
                face.color = dark ? RoadShape.Dark : Color.Lerp(Color.white, new Color(1.25f, .50f, .42f), sore * .8f);
                MaskClimbScreen.CardOn(face, At.x, Floor, 0, dark ? 2 : 0, 0, 1, .25f);
            }
            Shade(up, k * Design.PixelsPerUnit, 1 - .8f * Mathf.Clamp01(Air / 150));
        }

        // --- With a body ---

        void StepBody(float dt, bool lit)
        {
            time += dt;
            otherWay = Slips(dt);
            Floor = Ground;
            turn = Mathf.MoveTowards(turn, Way, dt * 32);
            float side = turn < 0 ? Mathf.Min(turn, -.35f) : Mathf.Max(turn, .35f);
            body.Turned = side < 0;
            Fly?.Step(dt, new Vector2(HomeX, Floor), body.Pose, Big);
            lift = Mathf.MoveTowards(lift, lit ? 1 : 0, dt * 8);
            sore = Mathf.Max(0, sore - dt * 4.5f);
            if (cheer > 0) cheer += dt;
            // A gold edge for whom a menu points at, and for a moment when he is made stronger; red-hot in Ram's rage; in a fight what a press sets off (Edges).
            made += dt;
            gold = Mathf.MoveTowards(gold, Pointed && !Plain && !dark ? 1 : 0, dt * 9);
            Edges(dt, Plain || dark ? 0 : Mathf.Max(gold, 1 - Smooth(.35f, .8f, made)));
            var pose = body.Pose;
            float shoved = push.Step(dt, 0, 17, .55f);
            bool put = Storm(dt);
            if (Ride != null) { body.Thrown = Ride.Grow > 0 || Ride.Left; pose.Rides = Ride.On; pose.Falls = Ride.Falls; }
            // (His feet go by how far he is on his own way, whichever way that goes.)
            pose.Step(dt, Of, ((float)(Of.X + Of.Out) + Off.x) / Big, (Of.Walked + ran) / Big, put, (leap + Air) / Big, Smooth(0, 1, lift), cheer, shoved, tilt.Step(dt, 0, 17, .42f), pop.Step(dt, 0, 24, .42f) * .25f);
            body.Seen = Big;
            body.Paint();
            if (face.sprite != body.Picture) { face.sprite = body.Picture; Fx.BindTexture(face); }
            float x = X;
            At = new Vector2(x + Way * shoved, Floor - (pose.Up + Side * .5f) * Big);
            root.position = Design.World(x + side * pose.Pan.x * Big, Floor + pose.Pan.y * Big);
            root.localScale = new Vector3(Big * wide * side, Big, 1);
            face.sortingOrder = fallen > 0 ? Design.Depth(Floor) - 400 : Order;
            if (edge != null) edge.sortingOrder = face.sortingOrder - 1;
            var tint = Color.Lerp(Color.white, new Color(1.25f, .50f, .42f), sore * .8f);
            if (fallen > 0)
            {
                fallen += dt;
                if (pose.Thud) Sfx.Play("thud", .9f);
                tint = Color.Lerp(tint, new Color(.46f, .43f, .50f), Smooth(.25f, .8f, fallen));
            }
            if (flash > 0)
            {
                flash -= dt;
                face.sharedMaterial = Fx.FillMaterial;
                face.color = new Color(1, .84f, .74f);
            }
            else
            {
                face.color = tint;
                // Ink and flat colours have no lit edge of their own; a dark shape has a thin one.
                MaskClimbScreen.CardOn(face, x, Floor, 0, dark ? 2 : 0);
            }
            // Where he lies there is more of him to throw it.
            float lies = Smooth(.25f, .7f, fallen);
            if (Fly != null && fallen <= 0) Oval(shade, x + Way * shoved * Big, Fly.Shade.y, Side * .5f * Big * wide, Fly.Shade.y - Floor + leap + Air, 1);
            else Oval(shade, x + Way * (shoved - 26 * lies) * Big, Floor, Side * (.62f + .34f * lies) * Big * wide, leap * Big + Air, Ride != null ? 1 - Ride.On : 1);
        }

        /// <summary>What everybody has under him on the road: one flat dark oval, `across` px wide. The higher he is off the road (`up` px), the smaller
        /// and the thinner.</summary>
        internal static void Oval(SpriteRenderer shade, float x, float floor, float across, float up, float much)
        {
            float high = Mathf.Clamp01(up / 260);
            across *= 1 - .5f * high;
            MaskClimbScreen.LayShade(shade, Spot(), new Vector2(x, floor - 1), 0, across, across * .20f, 60, .74f * much * (1 - .55f * high), 1, new Vector2(0, 1));
        }

        static Sprite spot;
        /// <summary>A flat round spot one unit across, with a little air round it, or its ends are cut off straight.</summary>
        internal static Sprite Spot()
        {
            if (spot != null) return spot;
            const int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "flat spot", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var ink = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    ink[y * n + x] = new Color(1, 1, 1, Smooth(1, .985f, new Vector2(x + .5f - n * .5f, y + .5f - n * .5f).magnitude / (n * .5f - 6)));
            tex.SetPixels32(ink);
            tex.Apply(true, true);
            spot = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n, 0, SpriteMeshType.FullRect);
            spot.hideFlags = HideFlags.DontSave;
            return spot;
        }

        // --- A floating mask ---

        void Shade(float up, float side, float strength) => Oval(shade, At.x, Floor, side * .7f, Mathf.Max(0, up - High), strength);

        // It drops, bounces once and stays lying on the road, grey.
        void Lie(float dt)
        {
            fallen += dt;
            float ground = Floor - 30;
            fallSpeed.y += 1750 * dt;
            fallAt += fallSpeed * dt;
            fallTurn += fallSpin * dt;
            if (fallAt.y >= ground)
            {
                fallAt.y = ground;
                if (!bounced) { bounced = true; fallSpeed = new Vector2(-42, -250); fallSpin = 90; Sfx.Play("thud", .9f); }
                else { fallSpeed = Vector2.zero; fallSpin = 0; }
            }
            At = fallAt;
            float k = Side / Design.PixelsPerUnit, down = Smooth(.25f, .8f, fallen);
            root.position = Design.World(At.x, At.y);
            root.localRotation = Quaternion.Euler(0, 0, fallTurn);
            root.localScale = new Vector3(k, k * (1 - .25f * down), 1);
            face.sortingOrder = Design.Depth(Floor) - 400;
            var grey = Color.Lerp(Color.white, new Color(.46f, .43f, .50f), down);
            face.color = grey;
            MaskClimbScreen.CardOn(face, At.x, Floor, 0, 0);
            Shade(Floor - At.y, k * Design.PixelsPerUnit, 1);
        }
    }
}
