using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The Boar's trick on the road (its rules: Rules/RoadBoar.cs, its body: RoadFoeSpikes.cs): one squeaks after the other as they stick on it, each a note higher;
    // where the ball of them comes to lie it flies apart.
    internal sealed partial class RoadFx
    {
        /// <summary>One more sticks on it: so many by now.</summary>
        public void Spiked(RoadFoe o, int many)
        {
            Unstick(o);
            var at = o.Heart;
            Raise(PaperShape.Pow, at.x, at.y, 40, dustInk, .16f, Over + 5, 7, Random.Range(0, 60f), more: new Vector4(.25f, .5f), down: 0);
            Sfx.Once("squeak", .86f + .065f * many, .02f);
        }

        /// <summary>The ball of so many comes to lie, and that is the end of it.</summary>
        public void Strewn(RoadFoe f, int many, float far)
        {
            var at = f.Heart;
            var floor = Under(f);
            Raise(PaperShape.Blast, at.x, at.y, far * (.9f + .03f * many), dustInk, .38f, Over + 3, 13, Random.Range(-30f, 30f), more: new Vector4(.12f, .56f), up: .04f, down: 0);
            Raise(PaperShape.Wave, floor.x, floor.y + 4, far * 1.5f, dustInk, .44f, MaskClimbScreen.CutOrder + 1, 7, more: new Vector4(.24f, 0), up: 0, down: 0, flat: Low);
            Shed(at.x, at.y, 6 + many, 160, 860, clods, Form.Lump, 1.4f);
            PaperLight.Press(floor, -2.2f, far, .6f);
            PaperLight.Ripple(floor, 2.4f, far * 2.4f, 120, .7f, 30);
            Sfx.Play("explode", 1.05f - .02f * many);
            Sfx.Play("thud", .62f);
            GameRoot.I.Kick(6, 8 + .4f * many);
        }
    }
}
