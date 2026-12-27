using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The raccoons in one coat on the road (their rules: Rules/RoadCoat.cs, their bodies: RoadFoeCoat.cs): a knock on wood as the lowest goes from under the others,
    // a whistle as all of them go over, and the thud where they lie.
    internal sealed partial class RoadFx
    {
        /// <summary>The lowest is out from under them: so many still stand.</summary>
        public void Knocked(RoadFoe f, int left)
        {
            var at = Under(f);
            Raise(PaperShape.Pow, at.x, at.y - 52, 84, dustInk, .18f, Over + 5, 9, Random.Range(0, 40f), more: new Vector4(.28f, .5f), up: .02f, down: 0);
            // What he leaves in the air behind him.
            float way = Away(f);
            var tail = Raise(PaperShape.Streak, at.x + 90 * way, at.y - 46, 15, dustInk, .24f, Over + 4, turn: way < 0 ? 180 : 0, more: new Vector4(150, 0), up: .02f, down: .12f);
            tail.Move = (p, dt) => p.At += new Vector2(900 * way * dt, 60 * dt);
            Dust(at.x + 30 * way, at.y, 5);
            Sfx.Once("tok", 1.32f - .16f * left, .05f);
        }

        /// <summary>The last has stepped out of it, and it sinks together.</summary>
        public void Undressed(RoadFoe f)
        {
            var at = Under(f);
            Dust(at.x, at.y + 4, 7);
            Sfx.Once("crinkle", .72f, .05f);
        }

        /// <summary>Over they go.</summary>
        public void Topples(RoadFoe f)
        {
            Unstick(f);
            // (Where a whole queue of them goes over at once it is one sound for all.)
            Sfx.Once("timber", 1, .05f);
        }

        /// <summary>There they lie, so far from where it stood.</summary>
        public void Timber(RoadFoe f, float far)
        {
            var at = Under(f);
            float way = Away(f);
            var mid = new Vector2(at.x + far * .52f * way, at.y);
            for (int i = 0; i < 5; i++) Dust(at.x + far * (.08f + .24f * i) * way, at.y + 9 - 8 * (i % 2), 6 + 2 * i);
            Lay(PaperShape.Torn, mid, far * .95f, Riven, .7f, 13, 0, up: .06f, down: .4f);
            Raise(PaperShape.Wave, mid.x, mid.y + 4, far * 1.35f, dustInk, .44f, MaskClimbScreen.CutOrder + 1, 7, more: new Vector4(.22f, 0), up: 0, down: 0, flat: Low);
            Shed(at.x + far * .8f * way, at.y - 16, 13, 420, 760, clods, Form.Lump, 1.25f);
            PaperLight.Press(mid, -2.4f, far * .8f, .6f);
            PaperLight.Ripple(mid, 2.6f, far * 2, 120, .7f, 30);
            Sfx.Once("thud", .55f, .05f);
            Sfx.Once("quake", 1.1f, .05f);
            GameRoot.I.Kick(5 * way, 13);
        }
    }
}
