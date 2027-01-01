using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The round deck in the fen (2026-12-25, the designer's "additional stage where we stand in the center and we're attacked from all sides ... we just
    /// stationary"): the three stand still in its middle, so the view does too. One looks down on it from in front: a px of the ground towards us is less than one
    /// down the picture (Lean). The deck, the water and the far bank are one picture in two halves (scripts/climb_ring.py), drawn by Resources/Fx/PaperDeck.shader;
    /// behind the bank the light of the road's fen and its trees, standing higher; reeds and posts in the water. Where there is water and how high it stands is
    /// said here too: who swims up is drawn by it (RoadFoeRound.cs).
    /// </summary>
    internal sealed partial class RoadStage
    {
        /// <summary>A px of the ground towards us is so much of one down the picture.</summary>
        public const float Lean = .60f;
        /// <summary>The spot where the three stand there.</summary>
        public static readonly Vector2 Heart = new Vector2((float)RoadFight.Start, Floor);
        /// <summary>That spot on the screen: a little over the middle, for the tray lies over the foot of it.</summary>
        const float HeartAt = 340;

        // The picture: from -1200 to 1200 and from -400 to 700 round that spot; both halves have so much of the other at the seam.
        const float Half0 = 1200, TileTop = -400, TileLow = 700, Seam = 4 / 1.7f;
        /// <summary>The deck's edge; how far under the boards the water stands, px; the walks: left and right between two lines of the ground, ahead and behind so far to
        /// both sides; where the far bank begins and where its top is, ground px; how high that top is drawn.</summary>
        public const float WaterLow = 45;
        const float Rim = (float)RoadFight.Rim, WalkFar = -107, WalkNear = 93, WalkAhead = 81, WalkBehind = 66, Shore = 695, Bend = 620, Crest = 14;
        /// <summary>The far bank's upper edge, stage px: whoever comes from behind it comes up there.</summary>
        public const float Ridge = Floor - Bend * Lean - Crest;
        /// <summary>So much higher than on the road stands all that is behind the bank.</summary>
        const float Raised = 328;

        /// <summary>A place on the ground (RoadUnit.Gx and Gz; on the road z is 0) as stage px. The far bank is seen flat.</summary>
        public static Vector2 At(double x, double z, double lane = 0)
        {
            float behind = (float)-z - Bend, y = behind > 0 ? -Bend * Lean - Crest * (1 - Mathf.Exp(-behind / 60)) : (float)z * Lean;
            return new Vector2((float)x, Floor + (float)lane * Across + y);
        }

        /// <summary>How much of a place on the ground there is water, 0 to 1: none on the deck, on the four walks and on the far bank.</summary>
        public static float Water(double gx, double gz)
        {
            float x = (float)(gx - RoadFight.Start), z = (float)gz;
            float off = Mathf.Sqrt(x * x + z * z) - Rim, side = Mathf.Max(WalkFar - z, z - WalkNear), ahead = Mathf.Abs(x) - (z > 0 ? WalkAhead : WalkBehind);
            return Mathf.Clamp01(Mathf.Min(Mathf.Min(off, Shore + z), Mathf.Min(side, ahead)) / 30);
        }

        /// <summary>How high the water stands there, stage px; behind the deck and behind the walks at the sides their far edge hides it.</summary>
        public static float Surface(double gx, double gz)
        {
            float x = (float)(gx - RoadFight.Start), y = At(gx, gz).y - Floor + WaterLow;
            if (gz < 0)
            {
                float inside = 1 - x * x / (Rim * Rim);
                y = Mathf.Min(y, Mathf.Min(WalkFar, inside > 0 ? -Rim * Mathf.Sqrt(inside) : 0) * Lean);
            }
            return Floor + y;
        }

        /// <summary>How far down behind the far bank's edge it still is there, 1 to 0.</summary>
        public static float BehindRidge(double gz) => Mathf.Clamp01((float)(-gz - 740) / 100);

        // --- What stands there ---

        // Key, place of its foot from the middle of the deck, height; px. In the water, among those who swim up: it is hidden by whoever is nearer.
        static readonly (string key, float x, float y, float high)[] InWater =
        {
            ("cut_fen_reeds_1", -600, -190, 98), ("cut_fen_tails_1", -690, -120, 135), ("cut_fen_post_1", 585, -150, 112), ("cut_fen_tails_2", 650, -190, 114), ("cut_fen_grass_1", 540, -215, 78),
            ("cut_fen_post_2", -560, 235, 100), ("cut_fen_reeds_2", 600, 240, 84), ("cut_fen_stump", -880, -210, 68), ("cut_fen_log", 880, -230, 64), ("cut_fen_tails_1", -700, 330, 135),
            ("cut_fen_reeds_1", 760, 360, 98), ("cut_fen_grass_1", -250, -360, 60), ("cut_fen_reeds_2", 260, -362, 70)
        };
        // Behind the far bank, the farthest first: one sees only their trunks, and the light between them over the walk that leads there.
        static readonly (string key, float x, float y, float high)[] OnBank =
        {
            ("cut_fen_far_1", -960, -404, 600), ("cut_fen_far_2", -560, -402, 560), ("cut_fen_far_1", 160, -404, 620), ("cut_fen_far_2", 640, -402, 580), ("cut_fen_far_1", 1080, -404, 600),
            ("cut_fen_mid_1", -820, -396, 640), ("cut_fen_mid_2", -430, -394, 600), ("cut_fen_mid_3", 520, -396, 620), ("cut_fen_mid_1", 1010, -396, 640),
            ("cut_fen_near_1", -1060, -386, 700), ("cut_fen_near_3", -640, -386, 680), ("cut_fen_near_2", 370, -386, 690), ("cut_fen_near_1", 800, -386, 700)
        };
        readonly Material[] deck = new Material[2];

        void Round()
        {
            var shader = Resources.Load<Shader>("Fx/PaperDeck");
            for (int i = 0; i < 2; i++)
            {
                var face = Art.Get(DeckArt(i));
                if (face == null || shader == null || !shader.isSupported) break;
                float left = i == 0 ? -Half0 : -Seam, wide = Half0 + Seam;
                Rect r = face.rect;
                float w = face.texture.width, h = face.texture.height;
                var m = deck[i] = new Material(shader) { name = "deck", hideFlags = HideFlags.DontSave, mainTexture = face.texture };
                m.SetVector("_Tile", new Vector4(Heart.x + left, Heart.y + TileTop, wide, TileLow - TileTop));
                m.SetVector("_TileUv", new Vector4(r.xMin / w, r.yMax / h, r.xMax / w, r.yMin / h));
                var go = new GameObject("deck");
                go.transform.SetParent(root, false);
                go.transform.position = Design.World(Heart.x, Heart.y);
                var mesh = sheets[1 + i] = Quad(left, left + wide, TileTop, TileLow);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var one = go.AddComponent<MeshRenderer>();
                one.sharedMaterial = m;
                one.sortingOrder = RoadOrder;
            }
            foreach (var (key, x, y, high) in OnBank) Root(key, x, y, high, -16000 + Mathf.RoundToInt((Floor + y) * 4));
            // (y is where it comes out of the water; whoever swims is as deep in the picture as the ground under it, and that lies higher up.)
            foreach (var (key, x, y, high) in InWater) Root(key, x, y, high, Design.Depth(Floor + y - WaterLow));
        }

        void Root(string key, float x, float y, float high, int order)
        {
            var s = new Stand { Home = Heart.x + x, Y = Heart.y + y, High = high };
            if (!Make(s, key, Color.white)) return;
            s.R.sortingOrder = order;
            gates.Add(s);
        }

        static string DeckArt(int i) => i == 0 ? "cut_fen_ring_1" : "cut_fen_ring_2";
    }
}
