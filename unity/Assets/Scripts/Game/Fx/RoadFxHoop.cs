using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The Lurker's trick on the road (its rules: Rules/RoadHoop.cs, its body: RoadFoeHoop.cs): its jaws clap shut on its own tail, the planks rumble under it, and one
    // after the other of its own goes over like a skittle, each a note higher.
    internal sealed partial class RoadFx
    {
        int skittles;

        /// <summary>It snaps, and has itself. `round`: it goes all the way round the three.</summary>
        public void Hoop(RoadFoe f, bool round)
        {
            skittles = 0;
            var at = f.Heart;
            Raise(PaperShape.Pow, at.x - 60 * Away(f), at.y - 34, 92, dustInk, .22f, Over + 6, 8, Random.Range(0, 45f), more: new Vector4(.28f, .5f), up: .03f, down: 0);
            Sfx.Play("snap");
            Sfx.Play("wheel", round ? 1 : 1.4f);
            GameRoot.I.Kick(5 * Away(f), 4);
        }

        /// <summary>One of its own was in its way. (The mark lies behind the wheel, and there is no other: one is to see who does it.)</summary>
        public void Skittle(RoadFoe o, RoadFoe wheel)
        {
            var at = o.Heart;
            Raise(PaperShape.Pow, at.x, at.y, 58, dustInk, .16f, wheel.Fig.Order - 2, 7, Random.Range(0, 60f), more: new Vector4(.25f, .5f), down: 0);
            Sfx.Once("tok", .82f + .045f * Mathf.Min(16, skittles++), .035f);
        }

        /// <summary>It lets go of itself, so many of its own lie there, and everything goes round.</summary>
        public void Dizzy(RoadFoe f, int many)
        {
            var floor = Under(f);
            Raise(PaperShape.Wave, floor.x, floor.y + 4, 170, dustInk, .36f, MaskClimbScreen.CutOrder + 1, 6, more: new Vector4(.24f, 0), up: 0, down: 0, flat: Low);
            PaperLight.Press(floor, -1.4f, 130, .4f);
            Sfx.Play("boing");
            Sfx.Play("thud", .8f);
            GameRoot.I.Kick(0, 4 + .15f * Mathf.Min(30, many));
        }
    }
}
