using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// Where the roads run on the paper floor of one stage and where the eye stands (2026-12-22, his "early on it could be
    /// simillar to crusaders quest, later on it moves on to radial. Just a different mode/stage"): every climb is fought on
    /// a stage of its own with one road more (Rules/MaskClimb.Roads.cs). Three shapes, one paper world: PaperField lays the
    /// floor by it, the fight's FieldView walks the monsters on it. "Floor px" are measured on the floor itself, from the
    /// landing's middle: x to the right, y toward the eye.
    /// </summary>
    public sealed class FieldPlan
    {
        /// <summary>1: along the front from the right, its gate far off round a bend. 2: two roads round a square cut, from one
        /// gate at the top. 3: the first one from both ends, and one from straight ahead.</summary>
        public int Roads;
        /// <summary>The middle of the landing the masks hang over, in stage px.</summary>
        public Vector2 Landing;
        /// <summary>How deep the floor lies on the screen for how wide it is.</summary>
        public float Flat = .385f;
        /// <summary>How wide the roads are, how round their bends, the landing's radius and how brightly it is lit of itself.</summary>
        public float Road = 200, Corner, Round, Pool = .92f;
        /// <summary>Two roads: the side of the square. Else: how far out the road turns away from the eye.</summary>
        public float Out;
        /// <summary>One or three roads: how far behind the landing the gates stand, round the bend and straight ahead.</summary>
        public float Gate, FarGate;
        /// <summary>One or three roads: the cut is an oval behind the road along the front (middle x, y and half its sizes), and how
        /// deep it goes (1: as the square one).</summary>
        public Vector4 Oval = new Vector4(0, 0, 1, 1);
        public float Deep = 1;
        /// <summary>Three roads: how wide the one straight ahead is. It is seen along its length, so its crowd needs the room.</summary>
        public float FarRoad = 200;
        /// <summary>The middle of the light on the floor, and how wide it burns at the bottom of the cut.</summary>
        public Vector2 Light;
        public float Hot = 360;
        /// <summary>The camera: its middle in stage px, screen px a stage px.</summary>
        public Vector2 Centre;
        public float Zoom;
        /// <summary>How far from the landing the front place is, along a road and on the one straight ahead.</summary>
        public float First, FarFirst;
        /// <summary>How far off the middle of its road each place at the masks is, the waiting line last; on the far road too.</summary>
        public float[] Aside = { 0, 34, -34, 0 }, FarAside = { 0, 0, 0, 0 };
        /// <summary>How much farther apart the crowd walks on the far road.</summary>
        public float Spread => Mathf.Max(1, (FarRoad - 60) / (Road - 60));
        /// <summary>The stage heights where a figure is drawn smallest and biggest.</summary>
        public float Small, Big;
        /// <summary>Where a stamp's words lie, in stage px down: where nobody walks.</summary>
        public float Words;

        /// <summary>The middle of the light, in stage px.</summary>
        public Vector2 Pit => Stage(Light);
        Vector2 Stage(Vector2 floor) => Landing + new Vector2(floor.x, floor.y * Flat);

        /// <summary>A road's length from the landing's middle to its gate, in floor px. `road`: 1 from the right, -1 from the left, 2
        /// from straight ahead.</summary>
        public float Long(int road) => Roads == 2 ? 2 * Out - (4 - Mathf.PI) * Corner :
            road == 2 ? FarGate : Out + Gate - (2 - Mathf.PI * .5f) * Corner;

        public float FirstOn(int road) => road == 2 ? FarFirst : First;

        /// <summary>From a way along a road to how far up its far leg that is (what the shader asks for).</summary>
        public float Up(float s, int road) => Roads == 2 ? s - Out + Corner * (3 - Mathf.PI * .75f) :
            road == 2 ? s : s - Out + Corner * (2 - Mathf.PI * .5f);

        /// <summary>A spot on a road, in stage px: `s` floor px from the landing along its middle line, `across` floor px out from it
        /// (under 0: toward the cut; on the road straight ahead: to the right). Past the gate the way goes straight on.</summary>
        public Vector2 At(float s, float across, int road) => Roads == 2 ? RoundTheCut(s, across, road < 0 ? -1 : 1) :
            road == 2 ? Stage(new Vector2(across, -s)) : RoundTheBend(s, across, road < 0 ? -1 : 1);

        Vector2 RoundTheBend(float s, float across, int side)
        {
            float r = Corner, leg = Out - r, bend = r * Mathf.PI * .5f;
            Vector2 p, n;
            if (s < leg) { p = new Vector2(s, 0); n = new Vector2(0, 1); }
            else if (s < leg + bend) p = Turn(new Vector2(leg, -r), r, 90 - (s - leg) / r * Mathf.Rad2Deg, out n);
            else { p = new Vector2(Out, -r - (s - leg - bend)); n = new Vector2(1, 0); }
            p += n * across;
            return Stage(new Vector2(side < 0 ? -p.x : p.x, p.y));
        }

        Vector2 RoundTheCut(float s, float across, int side)
        {
            float r = Corner, leg = Out - 2 * r, half = r * Mathf.PI / 4, quarter = half * 2;
            Vector2 p, n;
            if (s < 0) { p = Turn(new Vector2(r, r), r, -135, out n); p += n * -s; n = new Vector2(.7071f, -.7071f); }
            else if (s < half) p = Turn(new Vector2(r, r), r, -135 + s / r * Mathf.Rad2Deg, out n);
            else if (s < half + leg) { p = new Vector2(r + s - half, 0); n = new Vector2(0, -1); }
            else if (s < half + leg + quarter) p = Turn(new Vector2(Out - r, r), r, -90 + (s - half - leg) / r * Mathf.Rad2Deg, out n);
            else if (s < half + leg + quarter + leg) { p = new Vector2(Out, r + s - half - leg - quarter); n = new Vector2(1, 0); }
            else
            {
                float on = s - (half + leg + quarter + leg), to = Mathf.Min(on, half);
                p = Turn(new Vector2(Out - r, Out - r), r, to / r * Mathf.Rad2Deg, out n);
                if (on > half) { p += n * (on - half); n = new Vector2(.7071f, -.7071f); }
            }
            p += n * across;
            // From the square's own ways to the floor.
            float x = (p.x - p.y) * .7071f, y = -(p.x + p.y) * .7071f;
            return Stage(new Vector2(side < 0 ? -x : x, y));
        }

        static Vector2 Turn(Vector2 c, float r, float degrees, out Vector2 n)
        {
            float a = degrees * Mathf.Deg2Rad;
            n = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            return c + n * r;
        }

        // --- The three stages ---

        /// <summary>Climb 1: the masks on the left, one road from the right. The eye stands closest here.</summary>
        public static readonly FieldPlan Lane = new FieldPlan
        {
            Roads = 1, Landing = new Vector2(330, 490), Road = 190, Corner = 260, Round = 228, Out = 1095, Gate = 950,
            Oval = new Vector4(470, -300, 740, 580), Deep = .92f, Light = new Vector2(480, -330), Hot = 470,
            Centre = new Vector2(800, 348), Zoom = .72f, First = 350, Aside = new float[] { 0, 52, -52, 10 }, Small = 110, Big = 480, Words = 240
        };

        /// <summary>Climb 2: from the right and from the left, round the lit cut.</summary>
        public static readonly FieldPlan Pair = new FieldPlan
        {
            Roads = 2, Landing = new Vector2(800, 490), Corner = 262, Round = 228, Out = 1090, Light = new Vector2(0, -770.7f),
            Centre = new Vector2(800, 300), Zoom = .6f, First = 424, Small = -60, Big = 470, Words = 193
        };

        /// <summary>Climb 3: the masks in the middle, a road from the right, from the left and from straight ahead.</summary>
        public static readonly FieldPlan Star = new FieldPlan
        {
            Roads = 3, Landing = new Vector2(800, 462), Road = 184, Corner = 240, Round = 276, Out = 850, Gate = 1000, FarGate = 1350,
            Oval = new Vector4(455, -330, 560, 545), Deep = .74f, FarRoad = 286, Light = new Vector2(0, -390), Hot = 520,
            Centre = new Vector2(800, 300), Zoom = .6f, First = 372, FarFirst = 410, FarAside = new float[] { 0, 98, -98, 0 }, Small = -40, Big = 462, Words = 553
        };

        /// <summary>The stage with this many roads.</summary>
        public static FieldPlan Of(int roads) => roads <= 1 ? Lane : roads == 2 ? Pair : Star;
    }
}
