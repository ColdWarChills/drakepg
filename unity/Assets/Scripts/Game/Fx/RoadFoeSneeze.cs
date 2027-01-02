using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The Mammoth as one sees it (2026-12-26, the designer's "Build it"; its rules: Rules/RoadSneeze.cs, what flies about: RoadFxSneeze.cs, the trunk itself: World/PaperMonster.Trunk.cs).
    // It has a cold. While its ring closes it draws three breaths, each deeper than the one before, and its trunk swells like a balloon: that is the bar. Then it sneezes, at the three
    // or, its head knocked round, at its own. Broken too early only the air goes out, and the trunk whizzes about like a balloon somebody has let go.
    // And its gang: penguins, who slide in on their bellies, waddle, hold on to each other while it draws its breath, and fly. Drawing only: nobody is held for any of it.
    internal sealed partial class RoadFoe
    {
        /// <summary>The three breaths: from where to where of the ring each one goes, and how much of the trunk it fills.</summary>
        internal static readonly Vector3[] Breaths = { new Vector3(0, .145f, .22f), new Vector3(.212f, .45f, .33f), new Vector3(.506f, .92f, .45f) };
        /// <summary>From here on it bursts out of it (a breaker that is on its way holds the blow at RoadFight.Lunge: still full to bursting).</summary>
        const float FromHere = .95f;
        /// <summary>So long the air takes to run out of it, and so long after that it wonders what that was.</summary>
        const float LeakTime = .72f, Puzzled = 1.25f;

        // How it holds itself. Where all of it is on its way to is worked out anew for every picture, and it gets there in a few of them, whatever comes between.
        float air, blast, loose, curled, rear, bow, braced, driven, nodded = 1, sneezed = 9, leaked = 9;
        // It has drawn air in for a blow that has not come yet.
        bool loaded;

        bool Trunked => Of.Of.Sneezes && Fig != null && Fig.Monster != null && Fig.Monster.HasTrunk;
        /// <summary>It draws its breath now: how far its ring has closed (under 0: it does not).</summary>
        public float Breath => Of.Of.Sneezes && Of.Big && !Of.Struck && Of.Wrong <= 0 && Of.Fooled <= 0 && !Of.Down ? (float)Of.Gather : -1;
        /// <summary>How full its trunk is, and whether the air runs out of it now with nobody in its way.</summary>
        public float Air => air;
        public bool Leaking => Fig != null && !Of.Down && leaked < LeakTime && air > .04f;

        /// <summary>The end of its trunk, stage px, and the way it points there.</summary>
        public Vector2 TrunkTip => Trunked ? Design.FromWorld(Fig.Body.transform.TransformPoint(Fig.Monster.Tip)) : Heart;
        public Vector2 TrunkWay
        {
            get
            {
                if (!Trunked) return new Vector2(Side, 0);
                Vector2 way = Fig.Body.transform.TransformVector(Fig.Monster.TipWay);
                return new Vector2(way.x, -way.y).normalized;
            }
        }

        static float Filled(float g)
        {
            float much = 0;
            foreach (var b in Breaths) much += b.z * Smooth(b.x, b.y, g);
            return much;
        }

        /// <summary>1 while it draws air in, 0 between two breaths; the last one it holds.</summary>
        internal static float Draws(float g)
        {
            float most = 0;
            for (int i = 0; i < Breaths.Length; i++)
                most = Mathf.Max(most, Smooth(Breaths[i].x, Breaths[i].x + .035f, g) * (i == Breaths.Length - 1 ? 1 : 1 - Smooth(Breaths[i].y - .06f, Breaths[i].y, g)));
            return most;
        }

        /// <summary>Out it comes, in this very moment. `push`: which way it is thrown back by it (1 away from the three).</summary>
        public void Sneeze(float push)
        {
            sneezed = 0;
            loaded = false;
            air = 0;
            blast = 1;
            driven = 1;
            give.Speed += 1500 * push;
            squash.Speed += 8;
        }

        /// <summary>Its head has been knocked round.</summary>
        public void Knocked() => turn.Speed -= 260;

        void StepSneeze(float dt, ref float x, ref float angle, ref float crouch, ref float grow, ref float raise, ref float hit)
        {
            if (!Trunked) return;
            // In ice nothing of it moves, not even the air in it.
            if (Of.Ice > 0) dt = 0;
            sneezed += dt;
            leaked += dt;
            var m = Fig.Monster;
            float airTo = 0, blastTo = 0, looseTo = 0, curlTo = 0, rearTo = 0, bowTo = 0, braceTo = 0, driveTo = 0, fills = 30, empties = 13, way = 1;
            int face = 0;
            float g = Breath;
            if (Of.Wrong > 0)
            {
                // Knocked round over its shoulder, up on its hind legs, and out over its own back. Then it wonders where they have all gone.
                float t = (float)(RoadFight.WrongTime - Of.Wrong), strike = (float)RoadFight.WrongStrike;
                nodded = Mathf.Cos(Mathf.PI * (Smooth(.02f, .17f, t) - Smooth(strike + .54f, strike + .70f, t)));
                way = nodded;
                airTo = t < strike - .02f ? 1 : 0;
                fills = 4.5f;
                blastTo = driveTo = Smooth(strike - .07f, strike, t) * (1 - Smooth(strike + .30f, strike + .42f, t));
                rearTo = 22 * Smooth(.14f, .44f, t) * (1 - Smooth(strike + .34f, strike + .56f, t));
                bowTo = 8;
                curlTo = Smooth(strike + .46f, strike + .54f, t) * (1 - Smooth(strike + .74f, strike + .84f, t));
                face = t < strike - .06f ? 1 : t < strike + .42f ? 2 : 3;
                // It reels under the knock.
                angle += 8 * Mathf.Sin(t * 40) * (1 - Smooth(.10f, .30f, t));
                loaded = t < strike;
                leaked = 9;
            }
            else if (Of.Fooled > 0 && !Of.RunsBack)
            {
                // The hyena's laughing face is on one of its own: round it goes, and draws a quick breath for every blow. With the face on itself its own trunk slaps it.
                float t = (float)(Of.FooledOf - Of.Fooled);
                bool more = Beats(t, out int next, out float at);
                float last = at - FoolAgain, comes = more ? Smooth(at - .05f, at, t) : 0, was = next > 0 ? 1 - Smooth(.14f, .26f, t - last) : 0;
                way = about < 0 ? -1 : 1;
                if (foolSelf)
                {
                    curlTo = Mathf.Max(more ? Smooth(at - .10f, at, t) : 0, was);
                    bowTo = 9 * curlTo;
                    face = curlTo > .3f ? 2 : 3;
                }
                else
                {
                    airTo = more ? Smooth(next > 0 ? last + .14f : .05f, at - .05f, t) : 0;
                    fills = 9;
                    blastTo = Mathf.Max(comes, was);
                    driveTo = blastTo;
                    braceTo = airTo * (1 - comes);
                    face = blastTo > .2f ? 2 : 1;
                }
                loaded = false;
                leaked = 9;
            }
            else if (g >= 0)
            {
                float bursts = Smooth(FromHere, 1, g);
                airTo = Filled(g);
                // Its head goes back with every breath, and a little forward again between them.
                braceTo = airTo * (.62f + .38f * Draws(g)) * (1 - bursts);
                blastTo = driveTo = bursts;
                bowTo = -9 * braceTo + 5 * bursts;
                face = bursts > .3f ? 2 : 1;
                loaded = air > .10f;
                leaked = 9;
            }
            else if (sneezed < .46f)
            {
                blastTo = 1 - Smooth(.26f, .40f, sneezed);
                driveTo = 1 - Smooth(.18f, .44f, sneezed);
                bowTo = 5 * driveTo;
                face = 2;
            }
            else if (Of.Rolls > 0 && !Of.Puck)
            {
                // Its own sneeze throws it back, off the wall.
                looseTo = .5f;
                face = 2;
                loaded = false;
            }
            else
            {
                // (Frozen with it in its trunk it holds it until it has thawed.)
                if (loaded && Of.Ice <= 0)
                {
                    loaded = false;
                    leaked = 0;
                    fx.Leaks(this);
                }
                if (leaked < LeakTime)
                {
                    looseTo = air > .10f ? 1 : 0;
                    empties = 1.35f;
                    face = 3;
                }
                else if (leaked < Puzzled)
                {
                    curlTo = Smooth(LeakTime, LeakTime + .1f, leaked) * (1 - Smooth(Puzzled - .14f, Puzzled, leaked));
                    face = 3;
                }
            }
            if (Of.Wrong <= 0) nodded = Mathf.MoveTowards(nodded, 1, dt * 14);
            air = Mathf.MoveTowards(air, airTo, dt * (airTo > air ? fills : empties));
            blast = Mathf.MoveTowards(blast, blastTo, dt * 20);
            loose = Mathf.MoveTowards(loose, looseTo, dt * 12);
            curled = Mathf.MoveTowards(curled, curlTo, dt * 11);
            rear = Mathf.MoveTowards(rear, rearTo, dt * 150);
            bow = Mathf.MoveTowards(bow, bowTo, dt * 170);
            braced = Mathf.MoveTowards(braced, braceTo, dt * 10);
            driven = Mathf.MoveTowards(driven, driveTo, dt * 22);

            // Back, on its toes, trembling all over; and forward with all it has.
            float shakes = Smooth(.60f, 1, air) * (1 - blast);
            x += way * (20 * braced - 34 * driven) + 3.4f * shakes * Mathf.Sin(time * 58);
            angle += way * (3.5f * driven - 2.5f * braced);
            grow += .045f * air + .02f * driven;
            crouch += .05f * driven - .025f * braced;
            raise = Mathf.Max(raise, braced);
            hit = Mathf.Max(hit, driven * Mathf.Max(0, way));

            m.Air = air;
            m.Blow = blast;
            m.Loose = loose;
            m.Curl = curled;
            m.Rear = rear;
            m.Bow = bow;
            // (Turned round by the hyena it is turned with all of it: its head looks ahead.)
            m.Nod = nodded;
            m.Face = face;
            // Whoever stands right before its face: the horn ends there.
            m.Room = way < 0 ? 1 : Mathf.Clamp((fx.RoomBefore(this) + 26) / 217, .42f, 1);
        }

        // --- Its gang ---

        /// <summary>How one of them is to be seen: on his feet, on his belly, in the air, holding on to the others.</summary>
        enum Gang { Walks, Slides, Flies, Holds }
        const int GangBuilds = 3, GangPoses = 4;
        static readonly string[] gangArt = GangArt();
        static string[] GangArt()
        {
            string[] builds = { "", "_b", "_c" }, poses = { "", "_slide", "_fly", "_hold" };
            var all = new string[GangBuilds * GangPoses];
            for (int i = 0; i < all.Length; i++) all[i] = "mini_cut_penguin" + builds[i / GangPoses] + poses[i % GangPoses];
            return all;
        }
        // (Their bellies are white: the stronger shades of the others would make them pink and green.)
        static readonly Color[] GangSkins = { Color.white, new Color(.86f, .95f, 1.03f), new Color(1.05f, .97f, .92f), new Color(.86f, .85f, .93f), new Color(1, 1.03f, .94f) };

        Gang does;
        // How fast he goes, px a second; the turn he still makes from one pose to the next, and how long ago that began; how hard the breath pulls at him.
        float fast, tips, posed = 9, pulls;

        bool Penguin => Of.Kind == RoadKits.Penguin;

        void MakeGang()
        {
            if (!Penguin) return;
            fast = (float)Of.Of.Speed;
            // (A body used again may still have the picture of the one before.)
            Does(Gang.Walks);
        }

        void Does(Gang what)
        {
            if (!Penguin) return;
            does = what;
            var body = Fig != null ? Fig.Body : null;
            var art = body != null ? Art.Get(gangArt[Of.Id % GangBuilds * GangPoses + (int)what]) : null;
            if (art == null || body.sprite == art) return;
            body.sprite = art;
            Fx.BindTexture(body);
        }

        void StepGang(float dt, float travel, ref float x, ref float angle, ref float up)
        {
            if (!Penguin) return;
            float pull = fx.Draught(this), usual = (float)Of.Of.Speed;
            // (In ice he stays as it caught him.)
            if (Of.Ice <= 0 && dt > 0)
            {
                fast = Mathf.Lerp(fast, travel / dt, 1 - Mathf.Exp(-dt * 12));
                var to = Of.Air > 0 || Of.Rolls > 0 ? Gang.Flies
                    : grip > 0 || Of.Faced > 0 || Of.Fooled > 0 || Of.Doing != RoadAct.None ? Gang.Walks
                    : Of.Walking && fast > usual * (does == Gang.Slides ? 1.25f : 1.55f) ? Gang.Slides
                    : !Of.Walking && pull > (does == Gang.Holds ? .10f : .18f) ? Gang.Holds : Gang.Walks;
                if (to != does)
                {
                    // Down on his belly with a jump, and up again: the way between the two he makes in a moment.
                    if (to == Gang.Slides) { tips = -64; Sfx.Once("slither", Random.Range(.9f, 1.15f), .12f); }
                    else if (does == Gang.Slides && to == Gang.Walks) tips = 60;
                    if (to == Gang.Slides || does == Gang.Slides) posed = 0;
                    Does(to);
                }
                tips = Mathf.MoveTowards(tips, 0, dt * 430);
                posed += dt;
                pulls = Mathf.MoveTowards(pulls, does == Gang.Holds ? pull : 0, dt * 7);
            }
            if (Of.Air > 0) return;
            angle += tips;
            up += 24 * Mathf.Sin(Mathf.PI * Mathf.Clamp01(posed / .17f));
            float w = (float)Of.Walked, steps = Smooth(0, 1, walk);
            if (does == Gang.Slides)
            {
                angle += 2.5f * Mathf.Sin(time * 9 + Of.Id);
                if (Of.Id % 3 == 0 && (dusty += travel) > 170) { dusty = 0; Puff(x - (float)Of.X + 40, 2); }
            }
            else if (does == Gang.Walks)
            {
                angle += 10 * Mathf.Sin(w * .052f + Of.Id) * steps;
                up += 7 * Mathf.Abs(Mathf.Cos(w * .052f + Of.Id)) * steps;
            }
            // It drags them along, a little, and they shiver.
            x += -13 * pulls + 1.6f * pulls * Mathf.Sin(time * 47 + Of.Id);
            angle -= 3 * pulls;
        }

        void Honk() { if (Penguin) Sfx.Once("honk", Random.Range(.8f, 1.3f), .045f); }
    }
}
