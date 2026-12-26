using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The Revenant's trick on the road (its rules: Rules/RoadHelmet.cs, its body: RoadFoeHelmet.cs): iron on iron as the helmet spins, then the pale sweep of its
    // blade through everybody behind it.
    internal sealed partial class RoadFx
    {
        static readonly Color[] SteelInk = Inks(0x2b3f63, 0x8fa9c9, 0xdfeaf2, 0xffffff);

        /// <summary>Its helmet has been knocked back to front.</summary>
        public void Wrong(RoadFoe f)
        {
            if (f.Of.Of.Sneezes) { KnockedRound(f); return; }
            var crown = f.Bare;
            Raise(PaperShape.Pow, crown.x - 6 * Away(f), crown.y + 34, 74, SteelInk, .24f, Over + 6, 9, Random.Range(0, 40f), more: new Vector4(.3f, .5f), up: .03f, down: 0);
            Sfx.Play("klonk");
        }

        /// <summary>Down comes its blade, on its own: the sweep runs out through all of them, so far.</summary>
        public void Blunder(RoadFoe f, float far)
        {
            if (f.Of.Of.Sneezes) { SneezesOnIts(f, f.Spot((float)f.Of.Wide + far) - new Vector2(0, 92), 146); return; }
            Vector2 from = f.Spot((float)f.Of.Wide * .5f), to = f.Spot((float)f.Of.Wide + far), way = (to - from).normalized;
            float turn = Points(way);
            var wave = Raise(PaperShape.Brow, from.x, from.y - 74, 150, SteelInk, .26f, Over - 4, turn: turn, up: .03f, down: .10f);
            wave.Move = (p, dt) =>
            {
                float u = Mathf.Clamp01(p.Age / .20f);
                p.At = Vector2.Lerp(from, to, 1 - (1 - u) * (1 - u)) - new Vector2(0, 74);
            };
            Lay(PaperShape.Torn, Vector2.Lerp(from, to, .5f), (to - from).magnitude * .9f, Riven, .6f, 13, Around ? turn : 0, up: .10f, down: .35f);
            for (int i = 0; i < 4; i++) { var at = Vector2.Lerp(from, to, .15f + .25f * i); Dust(at.x, at.y, 4); }
            Shed(from.x + 40 * way.x, from.y - 14, 10, 340, 520, clods, Form.Chip, 1.1f);
            PaperLight.Press(from, -2, 220, .5f);
            Sfx.Play("slash", .62f);
            Sfx.Play("quake", 1.1f);
            GameRoot.I.Kick(9 * (way.x < 0 ? -1 : 1), 8);
        }
    }
}
