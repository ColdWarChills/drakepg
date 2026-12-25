using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The Bogmother on her back, on the road (the rules: Rules/RoadMother.cs, the bodies: RoadFoeMother.cs): the ground shakes as she lands, a little dust and a groan
    // with every heave, and a wet slap as she rolls over those who helped her.
    internal sealed partial class RoadFx
    {
        /// <summary>She loses her balance.</summary>
        public void Tipped(RoadFoe f)
        {
            var at = Under(f);
            Shed(at.x, at.y - f.Tall * .8f, 9, 260, 420, Leaves, Form.Leaf, 1.1f);
            Sfx.Play("whoops");
        }

        /// <summary>There she lies.</summary>
        public void OnHerBack(RoadFoe f)
        {
            var at = Under(f);
            for (int i = 0; i < 6; i++) Dust(at.x - 190 + 76 * i, at.y + 8 - 7 * (i % 2), 8);
            Lay(PaperShape.Torn, at, 460, Riven, .7f, 13, 0, up: .06f, down: .4f);
            Raise(PaperShape.Wave, at.x, at.y + 4, 560, dustInk, .46f, MaskClimbScreen.CutOrder + 1, 7, more: new Vector4(.22f, 0), up: 0, down: 0, flat: Low);
            Shed(at.x, at.y - 16, 14, 460, 760, clods, Form.Lump, 1.3f);
            PaperLight.Press(at, -2.6f, 360, .6f);
            PaperLight.Ripple(at, 2.8f, 820, 130, .7f, 32);
            Sfx.Play("thud", .5f);
            Sfx.Play("quake", .95f);
            GameRoot.I.Kick(4, 14);
        }

        /// <summary>All together: the first, the second, the third time.</summary>
        public void Heave(RoadFoe f, int now)
        {
            var at = Under(f);
            Dust(at.x - 150, at.y + 6, 4 + 2 * now);
            Sfx.Play("heave", .92f + .12f * now);
        }

        /// <summary>She is up again, and so many lie under her.</summary>
        public void Upright(RoadFoe f, int many)
        {
            var at = Under(f);
            for (int i = 0; i < 5; i++) Dust(at.x - 170 + 80 * i, at.y + 9 - 8 * (i % 2), 7);
            PaperLight.Press(at, -2.2f, 320, .5f);
            Sfx.Play("thud", .62f);
            if (many > 0) Sfx.Play("splat", .8f);
            GameRoot.I.Kick(-5, 11);
        }
    }
}
