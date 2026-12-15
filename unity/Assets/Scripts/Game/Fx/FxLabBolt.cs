using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// The effects workshop's trial (FxLab.Trial, off by default): the mage's Fire throws the lab Fireball
    /// (Resources/Fx/Lab/Fireball.shader) in place of today's folded bird / bolt and its ribbon. The gather at the staff and
    /// the burst where it lands stay today's. Called from the first line of BoltFly (BlockHits.cs); false when the switch
    /// is off or the shader is missing, and today's bolt flies.
    /// </summary>
    internal sealed partial class BlockEffects
    {
        bool LabBolt(Foe t, Blow b, Vector2 from, Action land)
        {
            if (!FxLab.Trial) return false;
            var panel = FxLab.Spawn("Fireball", world, Fx.OrderFx + 3);
            if (panel == null) return false;
            int s = b.S;
            float k = FxLab.TrialK * (1 + .3f * s) * (b.From != null ? .8f : 1);
            float seconds = FlightOf(b, BoltFlight), t0 = Random.Range(0, 20f);
            panel.Bright = FxLab.TrialBright;
            panel.Floor = FxLab.TrialFloor;
            panel.Edge = .08f;
            if (b.From == null) Sfx.Play("fireball");
            Vector2 at = from;
            void Show(float time, float alpha)
            {
                panel.Time = time;
                panel.Alpha = alpha;
                // the ball's core (his flight path, turned by his tilt) is where the bolt is
                var core = FxLab.Project(FireballCore(time));
                var target = new Vector2(at.x - core.x * k, at.y + core.y * k);
                float below = (Ground - target.y) / k;
                panel.FloorY = FxLab.FloorFor(below);
                // wide enough that his halo, floor light and streaks have died out before the edge; down past the ground
                panel.View = new Vector4(-.95f, Mathf.Min(-.5f, -below - .3f), .95f, .62f);
                panel.Place(target, k);
            }
            Fly(from, t, new Vector2(-FoeWidth(t) * .2f, 0), seconds, b.From != null ? 8 : 16, (p, heading, u) =>
            {
                at = p;
                Show(t0 + u * seconds, Mathf.Clamp01(u / .25f));
            }, () =>
            {
                land();
                // it goes out where it struck, under the burst, in a few frames
                Anim.Float(0, 1, .1f, v => { if (panel.Alive) Show(t0 + seconds + v * .1f, 1 - v); }, Ease.QuadOut).OnComplete(panel.Done);
            });
            return true;
        }

        /// <summary>The Fireball's core in his world at `time` (effect.wgsl: (0.19, flight) in the frame his tilt turns).</summary>
        internal static Vector3 FireballCore(float time)
        {
            float a = -.277f + .115f * Mathf.Cos(1.94f * time);
            float fy = .322f + .068f * Mathf.Sin(time * 3.19f), fz = .051f * Mathf.Cos(time * 3.77f);
            // tilted = R(a) world (x, z), so world = R(-a) tilted
            float c = Mathf.Cos(a), sn = Mathf.Sin(a);
            return new Vector3(c * .19f + sn * fz, fy, -sn * .19f + c * fz);
        }
    }
}
