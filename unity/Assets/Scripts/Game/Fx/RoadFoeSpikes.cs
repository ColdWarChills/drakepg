using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // The Boar's trick as one sees it (2026-12-25, the designer's "do more of those"; its rules: Rules/RoadBoar.cs). Whoever it runs through hops onto the spikes
    // of its back and sticks there, kicking. Rolled back by the wall or by three joined it is one ball of them all. Each has a place of his own on its picture and
    // goes round with it. Stopped by less it brakes, and they fly on. Drawing only.
    internal sealed partial class RoadFoe
    {
        /// <summary>Where they sit on its picture as it is painted (parts of its width from the middle, of its height from the feet), how they are turned there,
        /// degrees, and whether before its body (1) or behind it (-1): six along the spikes, from its tail to its ears, then all round it.</summary>
        static readonly Vector4[] Places =
        {
            new Vector4(-.37f, .74f, -42, 1), new Vector4(-.25f, 1.00f, 166, -1), new Vector4(-.13f, .92f, -10, 1), new Vector4(.00f, 1.20f, 200, -1), new Vector4(.10f, 1.00f, 14, 1),
            new Vector4(.22f, 1.14f, 152, -1), new Vector4(.41f, .84f, 40, 1), new Vector4(.50f, .42f, 84, -1), new Vector4(.36f, .00f, 128, 1), new Vector4(.11f, -.14f, 186, -1),
            new Vector4(-.14f, -.10f, 205, 1), new Vector4(-.37f, .08f, 236, -1), new Vector4(-.52f, .44f, 282, 1), new Vector4(-.02f, .46f, 20, 1)
        };
        const float HopTime = .09f;

        /// <summary>Those that stick on it; the one this one sticks on, and in which place.</summary>
        List<RoadFoe> stuck;
        RoadFoe on;
        int place;
        // How much of its hop onto the spike is over and where that began; how far its carrier has turned; the jolt as it sticks.
        float hop, shown, jolt;
        Vector2 hopFrom;

        /// <summary>It sticks on another one's back.</summary>
        public bool Stuck => on != null;

        /// <summary>One more sticks on it.</summary>
        public void Takes(RoadFoe o)
        {
            if (!Made || !o.Made) return;
            o.hopFrom = o.Heart;
            // (Off a pile and not up yet: from here on it sticks on this one, RoadFoePan.cs.)
            if (o.Tossed) o.UpAgain();
            o.on = this;
            o.place = o.Of.Stuck % Places.Length;
            o.hop = 0;
            o.jolt = 1;
            o.Bared();
            o.dyed = 0;
            o.Tint(Color.white);
            // Up there it is all to be seen, also if it swam or came over the far bank just now (RoadFoeRound.cs).
            o.Wet(false);
            o.sunk = 0;
            o.Inside = true;
            (stuck ??= new List<RoadFoe>(Places.Length)).Add(o);
            squash.Speed -= 5;
        }

        /// <summary>All of them where its picture is now, and turned as it is.</summary>
        void StepStuck(float dt)
        {
            if (stuck == null) return;
            foreach (var o in stuck) o.StepOn(dt);
        }

        void StepOn(float dt)
        {
            if (!Made || !on.Made) return;
            time += dt;
            hop = Mathf.Min(1, hop + dt / HopTime);
            if (hop >= 1) jolt = Mathf.Max(0, jolt - dt * 6);
            var p = Places[place];
            var body = on.Fig;
            var at = Design.FromWorld(body.ArtRoot.TransformPoint(new Vector3(p.x * body.DrawnWidth, p.y * body.DrawnHeight, 0) / Design.PixelsPerUnit));
            at = Vector2.Lerp(hopFrom, at, hop) - new Vector2(0, 46 * 4 * hop * (1 - hop));
            // Its legs are part of its picture: it kicks with all of itself.
            float kick = 11 * Mathf.Sin(time * 27 + Of.Id * 1.7f), own = on.shown + Mathf.LerpAngle(0, p.z, hop) + kick * hop, floor = on.Feet.y, fat = .24f * jolt * hop;
            Fig.SetFacing(on.Side);
            Tall = Fig.TopY;
            Feet = new Vector2(at.x, floor);
            Lift = floor - at.y - Tall * .5f;
            Fig.SetFeet(at.x, floor);
            Fig.Order = on.Fig.Order + (p.w > 0 ? 2 + place : -2 - place);
            float pivot = Tall * .5f, rad = own * Mathf.Deg2Rad;
            var art = Fig.ArtRoot;
            art.localPosition = new Vector3(pivot * Mathf.Sin(rad), Lift + pivot * (1 - Mathf.Cos(rad)), 0) / (Design.PixelsPerUnit * Fig.transform.localScale.y);
            art.localRotation = Quaternion.Euler(0, 0, own);
            art.localScale = new Vector3(1 + fat, 1 - fat, 1);
            Fig.Monster?.Pose(dt, 0, Tall, 0, 0, 0, false);
            foreach (var r in Fig.Renderers) if (r != null && r != round) MaskClimbScreen.CardOn(r, at.x, floor, 0, 0);
            Shade(1 - hop);
        }

        void Leave()
        {
            if (on == null) return;
            on.stuck?.Remove(this);
            on = null;
            Inside = false;
        }

        /// <summary>That is its end: the ball it was in flies apart (`apart`), or its carrier brakes and it flies on.</summary>
        public void FlyOff(bool apart)
        {
            if (!Made) { Leave(); return; }
            var at = Heart;
            var from = on != null && on.Made ? on.Heart : at;
            int way = on != null ? on.Side : 1;
            Leave();
            var out_ = (at - from).normalized;
            Fling(1, apart ? new Vector2(out_.x * Random.Range(420f, 820f) + Random.Range(-90f, 90f), Mathf.Min(0, out_.y) * 380 - Random.Range(520f, 940f))
                : new Vector2(-way * Random.Range(620f, 1080f), -Random.Range(380f, 760f)));
        }
    }
}
