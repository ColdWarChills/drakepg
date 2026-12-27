using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // The Toad's trick as one sees it (his "build the toad", 2026-12-25; its rules: Rules/RoadToad.cs). Its belly swells with every small one it swallows; from
    // the third on it is another picture, round as a drum (climb_foes.py, mire_toad_full). Whoever hangs on its tongue comes along into its mouth and is out of
    // sight until it bursts, spits or falls. Drawing only.
    internal sealed partial class RoadFoe
    {
        /// <summary>How high it stands with six in it, px; from so many on it is the full one's picture.</summary>
        const float FullTall = 250, FullFrom = 2.5f;
        Figure thin, full;
        MaskClimbScreen.Spring belly;
        /// <summary>So many it has in its belly, as one sees it: a little late, and past it for a moment.</summary>
        float swell;
        /// <summary>A small one that is on a tongue or in a belly; it comes flying out of one.</summary>
        public bool Inside { get; private set; }
        bool outs, bursting;
        /// <summary>Its long tongue is out (RoadFxToad.cs): the small one it is drawn with is not to be seen then.</summary>
        public bool TongueOut;
        // From where it comes out again, how big and how turned it is at first.
        Vector2 outFrom;
        float outSize = .5f, outTurn = 500;

        /// <summary>The key of the full one's picture.</summary>
        static string FullArt(RoadFoeKind of) => of.Art + "_full";

        void MakeFull()
        {
            if (Of.Of.Gulps <= 0 || !Art.Has(FullArt(Of.Of))) return;
            thin = Fig;
            full = TakeBody(world, FullArt(Of.Of), FullTall, -1);
        }

        void StepBelly(float dt)
        {
            if (Of.Of.Gulps <= 0) return;
            float was = swell;
            swell = Mathf.Max(0, belly.Step(dt, Of.Belly, 24, .42f));
            if (Fig != full && Fig.Monster != null) Fig.Monster.Tongue = TongueOut ? 0 : 1;
            bool fat = full != null && swell >= FullFrom;
            if (full != null && fat != (Fig == full))
            {
                Bared();
                Fig.gameObject.SetActive(false);
                Fig = fat ? full : thin;
                round = Fig.Shadow;
                Fig.gameObject.SetActive(true);
            }
            else if (Mathf.Abs(swell - was) < .0005f) return;
            // From one picture to the other it is as high as before.
            float tall = fat ? FullTall * (.52f + .08f * swell) : (float)Of.Of.Tall * (1 + .065f * swell);
            Fig.SetScale(tall / Mathf.Max(1, Fig.DrawnHeight));
        }

        /// <summary>It has one more in it.</summary>
        public void Gulps()
        {
            belly.Speed += 9;
            squash.Speed -= 6;
        }

        /// <summary>Its mouth, stage px, wherever its body is just now.</summary>
        public Vector2 Mouth
        {
            get
            {
                if (!Made) return Heart;
                var at = Fig == full ? new Vector2(.245f, .49f) : new Vector2(.17f, .49f);
                return Design.FromWorld(Fig.ArtRoot.TransformPoint(new Vector3(at.x * Fig.DrawnWidth, at.y * Fig.DrawnHeight, 0) / Design.PixelsPerUnit));
            }
        }

        // The other one of its two pictures goes with it.
        void DropFull()
        {
            var other = Fig == full ? thin : full;
            if (other != null) Give(other, world);
            thin = full = null;
        }

        /// <summary>Three joined have struck it: what is left of it is its skin.</summary>
        public void Bursts() => bursting = true;

        void Pop()
        {
            var art = Fig.ArtRoot;
            var from = art.localScale;
            White(true);
            Anim.Float(0, 1, .05f, u => { if (Fig != null) art.localScale = from * (1 + .28f * u); }, Ease.Linear).OnComplete(Drop);
        }

        // --- One of the small ones ---

        void Seen(bool on)
        {
            foreach (var r in Fig.Renderers) if (r != null && r != round) r.enabled = on;
            if (shade != null) shade.enabled = on;
        }

        /// <summary>On the tongue it comes along head over heels, and is small as the mouth shuts on it.</summary>
        void StepEaten(float dt)
        {
            if (!Inside) { White(false); Tint(Color.white); Hue(Color.white, 0); }
            Inside = true;
            if (!fx.OnTongue(Of, out var at, out float u)) { Seen(false); return; }
            float size = 1 - .5f * Smooth(.5f, 1, u), floor = RoadStage.Y(Of.Lane), own = -250 * Smooth(0, 1, u);
            Tall = Fig.TopY;
            Feet = new Vector2(at.x, floor);
            Lift = floor - at.y - Tall * .5f * size;
            Fig.SetFeet(at.x, floor);
            float pivot = Tall * .5f * size, rad = own * Mathf.Deg2Rad;
            var art = Fig.ArtRoot;
            art.localPosition = new Vector3(pivot * Mathf.Sin(rad), Lift + pivot * (1 - Mathf.Cos(rad)), 0) / (Design.PixelsPerUnit * Fig.transform.localScale.y);
            art.localRotation = Quaternion.Euler(0, 0, own);
            art.localScale = new Vector3(size, size, 1);
            Fig.Monster?.Pose(dt, 0, Tall, 0, 0, 0, false);
            foreach (var r in Fig.Renderers) if (r != null && r != round) MaskClimbScreen.CardOn(r, at.x, floor, 0, 0);
            Shade(1 - u);
        }

        /// <summary>It flies out of its mouth again, alive.</summary>
        public void ComeOut(Vector2 from)
        {
            if (!Made) return;
            // Off a Boar's back it goes as it hung there, as big and turned like that; out of a mouth small, and over and over.
            bool stood = Stuck;
            outSize = stood ? 1 : .5f;
            outTurn = stood ? 360 + Mathf.DeltaAngle(0, Fig.ArtRoot.localEulerAngles.z) : 500;
            Leave();
            Inside = false;
            outs = true;
            outFrom = from;
            Seen(true);
            // (Where it is drawn it is already: should this be its end, it flies off from there.)
            if (stood) return;
            Feet = new Vector2((float)Of.X, RoadStage.Y(Of.Lane));
            Lift = 0;
        }

        // In the air on its way out: over and over, from as small as it went in. Given back: how far beside the spot it comes down on it is drawn meanwhile, px.
        // (Both ends of its way are places in the picture. Round the three "so far off" goes to the side it stands on, so nothing of the picture may be told in it.)
        float FliesOut(float u, float x, ref float angle, ref float grow)
        {
            var to = Ground(x - (float)Of.X);
            Lift = Mathf.Max(0, Mathf.Lerp(to.y - outFrom.y - Tall * .5f, 0, u) + 170 * u * (1 - u));
            angle = outTurn * (1 - u);
            grow = Mathf.Lerp(outSize, 1, Smooth(0, .4f, u));
            return Mathf.Lerp(outFrom.x, to.x, u) - to.x;
        }

        /// <summary>It was in the belly that burst: flung out of it to all sides.</summary>
        public void BlowOut(Vector2 from)
        {
            if (!Made) return;
            Inside = false;
            Seen(true);
            Feet = new Vector2(from.x, RoadStage.Y(Of.Lane));
            Tall = Fig.TopY;
            Lift = Mathf.Max(0, Feet.y - from.y - Tall * .5f);
            Fig.SetFeet(Feet.x, Feet.y);
            if (lies) LaysDown();
            White(false);
            Tint(Color.white);
            Fling(1.15f, way ?? new Vector2(Random.Range(-640f, 760f), -Random.Range(560f, 1080f)));
        }
    }
}
