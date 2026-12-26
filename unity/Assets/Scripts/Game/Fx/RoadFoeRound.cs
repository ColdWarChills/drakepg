using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // A monster of the fight in which the three are attacked from all sides (2026-12-25, RoadRing.cs in the rules): it comes from its own side, looks to the
    // middle, swims where there is water and hops up over the edge of the deck. All that is told along the road elsewhere (px farther off than it stands) goes
    // along its own way here. Drawing only; the ground, the water and the far bank are RoadStageRound.cs.
    internal sealed partial class RoadFoe
    {
        int side = 1;
        /// <summary>1: it stands to the right of the three, as on the road, and looks to the left; -1: the other way round.</summary>
        int Side
        {
            get
            {
                if (!Of.InRing) return 1;
                float c = Mathf.Cos((float)Of.Turn);
                // (On Frost's line over their heads it does not turn round in the air.)
                if (!Of.Down && !Of.Swung && Mathf.Abs(c) > .10f) side = c > 0 ? 1 : -1;
                return side;
            }
        }

        /// <summary>Which way is away from the three on the screen, and how much of a blow's push goes that way: 1 on the road, there at least a third to its side.</summary>
        float Aside => !Of.InRing ? 1 : Side * Mathf.Max(.34f, Mathf.Abs(Mathf.Cos((float)Of.Turn)));

        /// <summary>The spot of the ground `off` px farther off than it stands, stage px; in the water that is its surface.</summary>
        Vector2 Ground(float off)
        {
            if (!Of.InRing) return new Vector2((float)Of.X + off, RoadStage.Y(Of.Lane));
            double t = Of.Turn;
            return RoadStage.At(Of.Gx + System.Math.Cos(t) * off, Of.Gz + System.Math.Sin(t) * off);
        }

        /// <summary>The road's dust where it is, so many px farther off; over the water that flies up instead.</summary>
        void Puff(float off, int much)
        {
            var at = Ground(off);
            if (Of.InRing)
            {
                double t = Of.Turn, gx = Of.Gx + System.Math.Cos(t) * off, gz = Of.Gz + System.Math.Sin(t) * off;
                if (RoadStage.Water(gx, gz) > .3f) { fx.Splash(at.x, RoadStage.Surface(gx, gz), Mathf.Min(6, 1 + much)); return; }
            }
            fx.Dust(at.x, at.y, much);
        }

        /// <summary>Thrown there it comes down again: on the water it goes under (true), on the deck there is dust. Its way is along the screen, so it is as deep in the
        /// picture as where it stood.</summary>
        bool Plunges(float x)
        {
            double gz = Of.Gz;
            if (RoadStage.Water(x, gz) > .3f) { fx.Splash(x, RoadStage.Surface(x, gz), small ? 4 : 8); return true; }
            var at = RoadStage.At(x, gz);
            fx.Dust(at.x, at.y, small ? 3 : 6);
            return false;
        }
        /// <summary>How low it comes there, stage px.</summary>
        float Lowest(float x) => RoadStage.Water(x, Of.Gz) > .3f ? RoadStage.Surface(x, Of.Gz) + 20 : RoadStage.At(x, Of.Gz).y - 8;

        // --- In the water ---

        /// <summary>How much of it is in the water, 0 to 1; how far its feet are under what it stands on, px.</summary>
        float wet, sunk;
        bool cut, swam, first = true;
        static readonly int WetId = Shader.PropertyToID("_CardWet");
        static readonly MaterialPropertyBlock wets = new MaterialPropertyBlock();

        /// <summary>The spot it stands on, at `off`: and how deep it is in the water there, or behind the far bank's edge.</summary>
        Vector2 Swims(float off, float dt)
        {
            var at = Ground(off);
            if (!Of.InRing) return at;
            double t = Of.Turn, gx = Of.Gx + System.Math.Cos(t) * off, gz = Of.Gz + System.Math.Sin(t) * off;
            // (In a heap it is drawn where that is: at the deck's edge its own spot may lie in the water already. RoadFoeFace.cs.)
            if (grip > .4f) (gx, gz) = (heapAt.Gx, heapAt.Gz);
            float was = wet, want = Of.Air > 0 || Of.Rolls > 0 && !Of.RunsBack ? 0 : RoadStage.Water(gx, gz);
            // Thrown out of the water or into it: in a few pictures, not from one to the next.
            wet = first || Mathf.Abs(want - wet) < .34f ? want : Mathf.MoveTowards(wet, want, dt * 10);
            first = false;
            float behind = RoadStage.BehindRidge(gz);
            sunk = behind > 0 ? behind * (Tall + 30) : wet * Tall * .42f;
            at.y += wet * RoadStage.WaterLow;
            line = behind > 0 ? RoadStage.Ridge : wet > 0 ? RoadStage.Surface(gx, gz) : 0;
            foam = behind > 0 ? 0 : 2.6f;
            if (wet >= 1) swam = true;
            // Up it hops over the edge, and the water flies.
            else if (swam && wet < .8f && was >= .8f && wet > 0 && !Of.Down)
            {
                swam = false;
                // Thrown out of the water it flies already.
                climbs = Of.Air > 0 || Of.Rolls > 0 && !Of.RunsBack ? 0 : 1;
                fx.Splash(at.x, line, small ? 3 : 7);
            }
            climbs = Mathf.MoveTowards(climbs, 0, dt / .30f);
            return at;
        }
        float line, foam, climbs;
        /// <summary>How high its hop over the edge takes it right now, px.</summary>
        float Hop => climbs <= 0 ? 0 : 58 * 4 * climbs * (1 - climbs);

        static void Cuts(SpriteRenderer r, Vector4 at)
        {
            r.GetPropertyBlock(wets);
            wets.SetVector(WetId, at);
            r.SetPropertyBlock(wets);
        }

        /// <summary>Of what stands in the water one sees what is over it. Told to the drawing only when it changes.</summary>
        void Wet(bool on)
        {
            if (!on && !cut) return;
            cut = on;
            foreach (var r in Fig.Renderers)
            {
                if (r == null || r == round) continue;
                Cuts(r, on ? new Vector4(1, line, Of.Id * 1.7f % 6.28f, foam) : Vector4.zero);
            }
        }
    }
}
