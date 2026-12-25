using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // The Lurker's trick as one sees it (2026-12-26, the designer's "do more of those"; its rules: Rules/RoadHoop.cs). It throws its head back, has its own tail between
    // its teeth, and is a wheel (climb_foes.py, bog_lurker_hoop): that turns by the ground it covers, is round from the side and narrow as it comes at us or goes
    // away. At the end it is its own long self again and does not know where it is. Drawing only.
    internal sealed partial class RoadFoe
    {
        /// <summary>How high the wheel is, px; the least of its width one sees; how far its head goes back before it is one, degrees and px up.</summary>
        const float HoopTall = 190, Narrow = .46f, BackOver = 104, Leap = 52;
        Figure straight, hoop;
        float hoopScale, curl, wheel, broad = 1, mirrored = 1;
        double wheelX, wheelZ;

        static string HoopArt(RoadFoeKind of) => of.Art + "_hoop";

        /// <summary>It is a wheel just now.</summary>
        public bool Wheels => hoop != null && Fig == hoop;

        void MakeHoop()
        {
            if (Of.Of.Hoops <= 0 || !Art.Has(HoopArt(Of.Of))) return;
            straight = Fig;
            hoop = TakeBody(world, HoopArt(Of.Of), HoopTall, 1);
            hoopScale = Mathf.Abs(hoop.transform.localScale.y);
        }

        // The other one of its two bodies goes with it.
        void DropHoop()
        {
            var other = Wheels ? straight : hoop;
            if (other != null) Give(other, world);
            straight = hoop = null;
        }

        void Turns(bool on)
        {
            White(false);
            // (What the water cuts off the one is cut off the other, and is whole again on the one that is put away.)
            bool wet = cut;
            Wet(false);
            Fig.gameObject.SetActive(false);
            Fig = on ? hoop : straight;
            round = Fig.Shadow;
            Fig.SetFeet(Feet.x, Feet.y);
            Fig.gameObject.SetActive(true);
            if (wet) Wet(true);
            if (Of.InRing && !on) Fig.SetFacing(-Side);
            Tall = Fig.TopY;
            // (It may have slipped on Frost's ice into this: it never flew, so it does not land either.)
            slid = false;
            if (on)
            {
                wheel = 0;
                broad = 1;
                wheelX = Of.Gx;
                wheelZ = Of.Gz;
                squash.Speed -= 10;
                return;
            }
            curl = 1;
            squash.Speed += 11;
            Puff(0, 7);
        }

        void StepHoop(float dt, float stands, ref float x, ref float angle, ref float up, ref float crouch, ref float grow, ref float hit)
        {
            bool on = Of.Hoop && Of.Hooped >= RoadFight.HoopBite;
            if (on != Wheels) Turns(on);
            if (!on)
            {
                // Back goes its head, after its tail; and at the end the same way home.
                curl = Of.Hoop ? (float)(Of.Hooped / RoadFight.HoopBite) : Mathf.MoveTowards(curl, 0, dt / .15f);
                if (curl <= 0) return;
                float u = curl * curl * (3 - 2 * curl);
                if (Of.Hoop)
                {
                    // (Out of the pose in which it was struck.)
                    angle = (1 - u) * poseTurn;
                    x = stands + (1 - u) * poseX;
                    grow = 1 + (1 - u) * (poseGrow - 1);
                    crouch = (1 - u) * poseLow;
                    hit = (1 - u) * poseHit;
                }
                angle -= BackOver * u;
                crouch -= .24f * u;
                Lift = Mathf.Max(Lift, Leap * u);
                return;
            }
            double dx = Of.Gx - wheelX, dz = Of.Gz - wheelZ;
            float go = (float)System.Math.Sqrt(dx * dx + dz * dz);
            wheelX = Of.Gx;
            wheelZ = Of.Gz;
            wheel += go / (HoopTall * .5f) * Mathf.Rad2Deg;
            if (go > .01f)
            {
                float side = (float)(dx / go);
                if (Mathf.Abs(side) > .02f) mirrored = side < 0 ? -1 : 1;
                broad = Mathf.Lerp(broad, Mathf.Max(Narrow, Mathf.Abs(side)), 1 - Mathf.Exp(-dt * 13));
            }
            x = stands;
            angle = hit = 0;
            grow = 1;
            // Its spikes and paws make it hop.
            up = 10 * Mathf.Abs(Mathf.Sin(wheel * 1.5f * Mathf.Deg2Rad));
            if ((dusty += go) > 58)
            {
                dusty = 0;
                float behind = Feet.x - 46 * broad * mirrored;
                if (Of.InRing && RoadStage.Water(Of.Gx, Of.Gz) > .3f) fx.Splash(behind, RoadStage.Surface(Of.Gx, Of.Gz), 5);
                else fx.Dust(behind, Feet.y, 4);
            }
        }

        /// <summary>First it turns about its middle, then one sees it from where it goes: so the squeeze lies on the outside.</summary>
        void Spins(float up, float crouch)
        {
            Fig.transform.localScale = new Vector3(hoopScale * broad * mirrored * (1 + crouch * .7f), hoopScale * (1 - crouch), 1);
            float pivot = HoopTall * .5f, rad = -wheel * Mathf.Deg2Rad;
            var art = Fig.ArtRoot;
            art.localPosition = new Vector3(pivot * Mathf.Sin(rad), up + pivot * (1 - Mathf.Cos(rad)), 0) / (Design.PixelsPerUnit * hoopScale);
            art.localRotation = Quaternion.Euler(0, 0, -wheel);
            art.localScale = Vector3.one * (1 + .05f * lit);
        }
    }
}
