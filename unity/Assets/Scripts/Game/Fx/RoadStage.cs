using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The road the heroes walk (2026-12-23, his "followed crusaders quest and build from it"): flat sheets of card seen from the
    /// side (Resources/Fx/PaperRoad.shader), trees that go by slower the farther off they stand, one lamp for everything, and the camera. Places on it are stage px: x along the road as in the rules (RoadFight), y down. The first five
    /// fights are in the wood, the fen lies behind the thorn giant's gate.
    /// </summary>
    internal sealed class RoadStage
    {
        /// <summary>The line the feet stand on; how far the lanes lie apart; the road's far and near edge.</summary>
        public const float Floor = 506, Across = 27, Back = 440, Near = 562;
        /// <summary>How big it is seen (1: a px of the road is one of the screen): on the heroes' page from near; in the fight from farther off
        /// (2026-12-24, his "try even further away so the skills could feel more effective ... a little claustrophobic"). The mouse wheel moves the
        /// fight's between Close and Least, and there it stays the next time.</summary>
        public const float Close = .9f, Far = .64f, Least = .56f;
        const string Kept = "road.view";
        /// <summary>Where the line under their feet lies on the screen, and the last of the three, screen px.</summary>
        const float FloorAt = 493.2f, LastAt = 173;
        const float Flat = .40f, Widest = 640 / Least;
        public float Zoom { get; private set; }
        readonly bool page;
        float goal;
        /// <summary>The height the view looks at, how far ahead of the one in front its middle lies, half of the road in sight; stage px.</summary>
        public float Middle => Floor - (FloorAt - 360) / Zoom;
        public float Ahead => page ? 185 : (640 - LastAt) / Zoom - 2 * (float)Rules.RoadFight.Gap;
        float Half => 640 / Zoom;

        sealed class Stand
        {
            public Transform At;
            public SpriteRenderer R;
            public float Home, Y, High, Scale;
            public bool Flip;
        }

        /// <summary>One line of trees or plants: how fast it goes by (1: as the road), where it stands, how close together, how high.</summary>
        sealed class Line
        {
            public float By, Y, Every, Low, High, Miss;
            public int Salt;
            /// <summary>Only where one sees far: the last row, up against the sky.</summary>
            public bool Wide;
            public string[] Keys;
            public readonly Dictionary<int, Stand> Here = new Dictionary<int, Stand>();
        }

        // Every row is cut from one sheet more than the one behind it, and darker (scripts/climb_wood.py): the road is the brightest thing there.
        static Line[] Wood() => new[]
        {
            new Line { By = .20f, Y = 392, Every = 170, Low = 330, High = 400, Salt = 53, Keys = new[] { "cut_wood_far_1", "cut_wood_far_2", "cut_wood_far_3", "cut_wood_far_4", "cut_wood_far_5" }, Wide = true },
            new Line { By = .36f, Y = 404, Every = 250, Low = 340, High = 440, Salt = 11, Keys = new[] { "cut_wood_mid_1", "cut_wood_mid_2", "cut_wood_mid_3", "cut_wood_mid_4", "cut_wood_mid_5" } },
            new Line { By = .60f, Y = 430, Every = 430, Low = 390, High = 510, Salt = 23, Keys = new[] { "cut_wood_near_1", "cut_wood_near_2", "cut_wood_near_3", "cut_wood_near_4", "cut_wood_near_5" }, Miss = .12f },
            // No toadstools beside the road: they look like the monsters.
            new Line { By = .88f, Y = 447, Every = 205, Low = 58, High = 96, Salt = 37, Keys = new[] { "cut_wood_fern_1", "cut_wood_bush_1", "cut_wood_fern_2", "cut_wood_bush_2" }, Miss = .25f }
        };
        static Line[] Fen() => new[]
        {
            new Line { By = .20f, Y = 392, Every = 230, Low = 310, High = 380, Salt = 59, Keys = new[] { "cut_fen_far_1", "cut_fen_far_2" }, Wide = true },
            new Line { By = .36f, Y = 404, Every = 330, Low = 320, High = 410, Salt = 13, Keys = new[] { "cut_fen_mid_1", "cut_fen_mid_2" } },
            new Line { By = .60f, Y = 430, Every = 560, Low = 370, High = 470, Salt = 29, Keys = new[] { "cut_fen_near_1", "cut_fen_near_2" }, Miss = .15f },
            new Line { By = .88f, Y = 447, Every = 190, Low = 80, High = 128, Salt = 41, Keys = new[] { "cut_fen_reeds_1", "cut_fen_reeds_2" }, Miss = .25f }
        };
        readonly Line[] lines;
        readonly Stack<Stand> free = new Stack<Stand>();
        readonly Transform root;
        readonly Material material;
        readonly Mesh sheet;
        readonly Transform ground;
        readonly List<int> gone = new List<int>();
        static readonly int RoadId = Shader.PropertyToID("_Road");
        float cam;
        /// <summary>How quickly the view follows: so much of what is left of the way, every second.</summary>
        public float Quick = 3;

        /// <summary>The road's own x in the middle of the view.</summary>
        public float Cam => cam;
        public static float Y(double lane) => Floor + (float)lane * Across;
        /// <summary>A place of the stage on the screen (the UI's px).</summary>
        public Vector2 Hud(float x, float y) => new Vector2(640 + Zoom * (x - cam), 360 + Zoom * (y - Middle));
        public bool Sees(float x, float room = 0) => Mathf.Abs(x - cam) < Half + room;

        /// <summary>The colours of a place (RoadStop.Place: 0 the wood, 1 the fen).</summary>
        public static FieldLook Look(int place) => place > 0 ? PaperField.Fen : PaperField.Wood;
        public static long RoadFace(int place) => place > 0 ? 0x6caa7e : 0xd98a4c;

        /// <summary>One lamp for everything on the road and in the town, far up on the right: all of it is lit evenly, and every shadow falls the same
        /// way. Where one px of height falls on the floor (MaskClimbScreen.LayShade), and how soft its edge is.</summary>
        public static readonly Vector2 Fall = new Vector2(-.50f, .20f);
        public const float Hard = 2.4f;
        static readonly Vector2 Lamp = new Vector2(2600, -1800);
        public static void Light(float x)
        {
            PaperLight.Place(new Vector2(x, Floor) + Lamp, 20000, Flat, Design.Hex(0xfff0d2), .92f, new Color(.80f, .72f, .78f));
            PaperLight.Dark(Vector2.zero, 0, Color.white, 1, Vector4.zero);
        }
        readonly bool fen;

        /// <summary>One notch of the wheel: nearer (1) or farther off (-1).</summary>
        public void Wheel(float notch)
        {
            goal = Mathf.Clamp(goal * (notch > 0 ? 1.07f : 1 / 1.07f), Least, Close);
            if (!PlayLog.Driven) PlayerPrefs.SetFloat(Kept, goal);
        }

        /// <summary>`lead`: where the one in front sets out; `page`: it is the heroes' page, else a fight.</summary>
        public RoadStage(Transform world, float lead, int place, bool page)
        {
            this.page = page;
            goal = Zoom = page ? Close : PlayLog.Driven ? Far : Mathf.Clamp(PlayerPrefs.GetFloat(Kept, Far), Least, Close);
            var look = Look(place);
            fen = place > 0;
            // Seen from farther off the wood stands higher: the three go small under its trees, and no empty sky is left over them.
            lines = System.Array.FindAll(fen ? Fen() : Wood(), l => !page || !l.Wide);
            if (!page) foreach (var l in lines) { float more = l.By < .8f ? 1.45f : 1.2f; l.Low *= more; l.High *= more; l.Every *= more; }
            root = new GameObject("road").transform;
            root.SetParent(world, false);
            Light(lead);
            Shader.SetGlobalVector("_PaperFigure", new Vector4(look.Figure.r, look.Figure.g, look.Figure.b, 1));
            var shader = Resources.Load<Shader>("Fx/PaperRoad");
            if (shader != null && shader.isSupported)
            {
                material = new Material(shader) { name = "paper road", hideFlags = HideFlags.DontSave };
                Vector4 Of(long hex, float a = 1) { Vector4 c = Design.Hex(hex); c.w = a; return c; }
                material.SetVectorArray("_Sky", fen ? new[] { Of(0x0a1826), Of(0x0d2533, 1190), Of(0x113444, 940), Of(0x184854, 710), Of(0x245f66, 510), Of(0x3a7f7c, 320) }
                    : new[] { Of(0x0e1a33), Of(0x122242, 1190), Of(0x172c50, 940), Of(0x1d3a5f, 710), Of(0x28506e, 510), Of(0x3a6a7c, 320) });
                material.SetVectorArray("_Back", fen ? new[] { Of(0x174352, .20f), Of(0x1a3f4b, .36f), Of(0x1f5350, .60f) } : new[] { Of(0x1f4560, .20f), Of(0x1f3f55, .36f), Of(0x24554f, .60f) });
                material.SetVectorArray("_BackAt", new[] { new Vector4(348, 15, 380), new Vector4(374, 14, 330), new Vector4(408, 12, 290) });
                material.SetVector("_Face", Of(RoadFace(fen ? 1 : 0)));
                material.SetVector("_Side", Of(fen ? 0x3f7a68 : 0x9c5a45));
                material.SetVectorArray("_Front", fen ? new[] { Of(0x3b7466), Of(0x245a5c), Of(0x174450) } : new[] { Of(0x6d6a3c), Of(0x2f4f45), Of(0x24454a) });
                material.SetVector("_Deep", Of(fen ? 0x07141d : 0x0a1120));
                material.SetVector("_Edge", Of(0xfbf1dc));
                var go = new GameObject("ground");
                go.transform.SetParent(root, false);
                ground = go.transform;
                var mesh = new Mesh { name = "paper road", hideFlags = HideFlags.DontSave };
                float w = (Widest + 40) / Design.PixelsPerUnit, h = (360 / Least + 240) / Design.PixelsPerUnit;
                mesh.vertices = new[] { new Vector3(-w, -h), new Vector3(w, -h), new Vector3(w, h), new Vector3(-w, h) };
                mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                mesh.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh = sheet = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.sortingOrder = -32000;
            }
            cam = lead + Ahead;
            Step(0, lead);
        }

        /// <summary>The screen is left.</summary>
        public void Drop()
        {
            if (material != null) Object.Destroy(material);
            if (sheet != null) Object.Destroy(sheet);
        }

        readonly List<Stand> fixedOnes = new List<Stand>();

        /// <summary>The gate a giant stands before, on the road's own x.</summary>
        public void Gate(float x) => Put(new Stand { Home = x, Y = Back + 4, High = 600 }, GateArt(fen ? 1 : 0));

        /// <summary>The picture of that place's gate: read in before the fight, or the picture stands still as he comes.</summary>
        public static string GateArt(int place) => place == 1 ? "cut_fen_gate" : "cut_wood_gate";

        void Put(Stand s, string key)
        {
            if (!Make(s, key)) return;
            fixedOnes.Add(s);
        }

        bool Make(Stand s, string key)
        {
            if (!Art.Has(key) || MaskClimbScreen.CardMaterial == null) return false;
            if (s.At == null)
            {
                var go = new GameObject("stand");
                go.transform.SetParent(root, false);
                s.At = go.transform;
                s.R = go.AddComponent<SpriteRenderer>();
            }
            s.R.sprite = Art.Get(key);
            s.Scale = s.High / Mathf.Max(1, Art.Size(s.R.sprite).y);
            s.R.sortingOrder = -16000 + Mathf.RoundToInt(s.Y * 4);
            s.R.enabled = true;
            return true;
        }

        static float Chance(int i, int salt)
        {
            unchecked
            {
                uint h = (uint)(i * 374761393 + salt * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        /// <summary>`lead`: where the one in front is.</summary>
        public void Step(float dt, float lead)
        {
            float was = Ahead;
            Zoom = Mathf.Abs(goal - Zoom) < .001f ? goal : Mathf.Lerp(goal, Zoom, Mathf.Exp(-dt * 9));
            // The three stay where they are on the screen while he turns the wheel.
            cam += Ahead - was;
            cam = Mathf.Lerp(lead + Ahead, cam, Mathf.Exp(-dt * Quick));
            GameRoot.I.ViewNow(cam, Middle, Zoom);
            PaperLight.Follow(new Vector2(cam, Floor) + Lamp);
            PaperLight.Step(dt);
            if (ground != null && material != null)
            {
                ground.position = Design.World(cam, Middle);
                float px = Zoom * Mathf.Max(.2f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
                material.SetVector(RoadId, new Vector4(cam, Back, Near, px));
            }
            foreach (var l in lines)
            {
                float mid = cam * l.By;
                int from = Mathf.FloorToInt((mid - Half - 330) / l.Every), to = Mathf.CeilToInt((mid + Half + 330) / l.Every);
                gone.Clear();
                foreach (var kv in l.Here) if (kv.Key < from || kv.Key > to) gone.Add(kv.Key);
                foreach (int i in gone)
                {
                    var s = l.Here[i];
                    l.Here.Remove(i);
                    if (s == null) continue;
                    s.R.enabled = false;
                    free.Push(s);
                }
                for (int i = from; i <= to; i++)
                {
                    if (l.Here.ContainsKey(i)) continue;
                    if (Chance(i, l.Salt + 5) < l.Miss) { l.Here[i] = null; continue; }
                    var s = free.Count > 0 ? free.Pop() : new Stand();
                    s.Home = (i + .5f + (Chance(i, l.Salt) - .5f) * .62f) * l.Every;
                    s.Y = l.Y + (Chance(i, l.Salt + 1) - .5f) * 14;
                    s.High = Mathf.Lerp(l.Low, l.High, Chance(i, l.Salt + 2));
                    s.Flip = Chance(i, l.Salt + 3) < .5f;
                    // Never the same one twice in a row: each is the golden share of the list further on.
                    float next = Mathf.Repeat(i * .618034f + l.Salt * .137f, 1);
                    l.Here[i] = Make(s, l.Keys[Mathf.Min(l.Keys.Length - 1, (int)(next * l.Keys.Length))]) ? s : null;
                }
                foreach (var kv in l.Here) if (kv.Value != null) Place(kv.Value, l.By);
            }
            foreach (var s in fixedOnes) Place(s, 1);
        }

        void Place(Stand s, float by)
        {
            float x = s.Home + cam * (1 - by);
            s.At.position = Design.World(x, s.Y - s.High * .5f);
            s.At.localScale = new Vector3(s.Flip ? -s.Scale : s.Scale, s.Scale, 1);
            // Its light is cut into it already; of what a spell throws it takes a little.
            MaskClimbScreen.CardOn(s.R, x, s.Y, 0, 3, 0, .3f, 0, .55f);
        }
    }
}
