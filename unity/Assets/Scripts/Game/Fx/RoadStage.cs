using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The road the heroes walk (2026-12-23, his "followed crusaders quest and build from it"), drawn in ink since 2026-12-25 (his "5 year old
    /// kindergarden project"): from the back to the front the light behind the wood (Resources/Fx/PaperFar.shader), rows of trees that go by slower the
    /// farther off they stand, leaves that hang in from above, the road (PaperRoad.shader, laid from cut_wood_road and cut_fen_road), and what grows and
    /// stands at its edge; all pictures by scripts/climb_wood.py. Also the one lamp for everything, and the camera. Places on it are stage px: x along
    /// the road as in the rules (RoadFight), y down. The first five fights are in the wood, the fen lies behind the thorn giant's gate. Where they are attacked
    /// from all sides there is a round deck instead of the road, and the view stands still: RoadStageRound.cs.
    /// </summary>
    internal sealed partial class RoadStage
    {
        /// <summary>Where the road's picture begins, how long one of its rows is (TOP and ROAD / 3 in scripts/climb_wood.py); the highest one ever sees.</summary>
        const float RoadTop = 404, Row = 1016, Top = -400;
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
        float floorAt = FloorAt;
        /// <summary>Seen so big from now on, the line under their feet at this height of the screen: the heroes' screen, between its two boards.</summary>
        public void See(float zoom, float floor) => (goal, Zoom, floorAt) = (zoom, zoom, floor);
        readonly bool page, around;
        float goal;
        /// <summary>The height the view looks at, how far ahead of the one in front its middle lies, half of the road in sight; stage px.</summary>
        public float Middle => Floor - (floorAt - 360) / Zoom;
        public float Ahead => around ? 0 : page ? 185 : (640 - LastAt) / Zoom - 2 * (float)Rules.RoadFight.Gap;
        float Half => 640 / Zoom;

        sealed class Stand
        {
            public Transform At;
            public SpriteRenderer R;
            public float Home, Y, High, Scale;
        }

        /// <summary>One line of trees or plants: how fast it goes by (1: as the road), where it stands, how close together, how high.</summary>
        sealed class Line
        {
            public float By, Y, Every, Low, High, Miss, Loose = .62f;
            public int Salt;
            /// <summary>Only where one sees far: the last row, up against the sky.</summary>
            public bool Wide;
            /// <summary>Low and High are shares of the size it is drawn in, not its height: things of many kinds.</summary>
            public bool Own;
            /// <summary>It hangs from the upper edge of the view; Y is counted from there.</summary>
            public bool Hangs;
            public string[] Keys;
            public readonly Dictionary<int, Stand> Here = new Dictionary<int, Stand>();
        }

        /// <summary>A px of these pictures in stage px: they are drawn at 3 px for one, and Art counts 2.</summary>
        const float Drawn = 2 / 3f;
        /// <summary>The road itself comes before the trees and what hangs from above, and behind what stands at its edge.</summary>
        const int RoadOrder = -14230, HangOrder = -14236;

        // The nearer a row stands, the darker it is, with more ink in it (scripts/climb_wood.py): the light lies far behind the trees, and the heroes are the
        // strongest colour there. No picture is turned round: the light comes from the right in all of them. One thing stands twice in the last list only half of it apart.
        static Line[] Wood() => new[]
        {
            new Line { By = .20f, Y = 392, Every = 170, Low = 330, High = 400, Salt = 53, Keys = new[] { "cut_wood_far_1", "cut_wood_far_2", "cut_wood_far_3", "cut_wood_far_4", "cut_wood_far_5" }, Wide = true },
            new Line { By = .36f, Y = 404, Every = 250, Low = 340, High = 440, Salt = 11, Keys = new[] { "cut_wood_mid_1", "cut_wood_mid_2", "cut_wood_mid_3", "cut_wood_mid_4", "cut_wood_mid_5" } },
            new Line { By = .60f, Y = 432, Every = 430, Low = 390, High = 510, Salt = 23, Keys = new[] { "cut_wood_near_1", "cut_wood_near_2", "cut_wood_near_3", "cut_wood_near_4", "cut_wood_near_5" }, Miss = .12f },
            new Line { By = .72f, Y = -30, Every = 440, Low = 1.15f, High = 1.4f, Salt = 61, Keys = new[] { "cut_wood_top_1", "cut_wood_top_2", "cut_wood_top_3" }, Loose = .2f, Own = true, Hangs = true },
            // No toadstools beside the road: they look like the monsters.
            new Line { By = 1, Y = 449, Every = 186, Low = 1, High = 1.2f, Salt = 37, Miss = .2f, Own = true, Keys = new[] { "cut_wood_fern_1", "cut_wood_grass_2", "cut_wood_bush_1", "cut_wood_rocks_1", "cut_wood_grass_1", "cut_wood_bush_2", "cut_wood_stump", "cut_wood_fern_2",
                "cut_wood_fence", "cut_wood_grass_2", "cut_wood_fern_1", "cut_wood_rocks_2", "cut_wood_bush_2", "cut_wood_grass_1", "cut_wood_log", "cut_wood_mark" } }
        };
        static Line[] Fen() => new[]
        {
            new Line { By = .20f, Y = 392, Every = 230, Low = 300, High = 370, Salt = 59, Keys = new[] { "cut_fen_far_1", "cut_fen_far_2" }, Wide = true },
            new Line { By = .36f, Y = 404, Every = 330, Low = 310, High = 400, Salt = 13, Keys = new[] { "cut_fen_mid_1", "cut_fen_mid_2", "cut_fen_mid_3" } },
            new Line { By = .60f, Y = 432, Every = 560, Low = 370, High = 470, Salt = 29, Keys = new[] { "cut_fen_near_1", "cut_fen_near_2", "cut_fen_near_3" }, Miss = .15f },
            new Line { By = .72f, Y = -30, Every = 440, Low = 1.15f, High = 1.4f, Salt = 61, Keys = new[] { "cut_fen_top_1", "cut_fen_top_2" }, Loose = .2f, Own = true, Hangs = true },
            new Line { By = 1, Y = 449, Every = 186, Low = 1, High = 1.2f, Salt = 41, Miss = .2f, Own = true, Keys = new[] { "cut_fen_reeds_1", "cut_fen_tails_1", "cut_fen_post_1", "cut_fen_grass_1", "cut_fen_stump", "cut_fen_reeds_2", "cut_fen_tails_2", "cut_fen_log", "cut_fen_grass_1", "cut_fen_post_2" } }
        };
        readonly Line[] lines;
        readonly Stack<Stand> free = new Stack<Stand>();
        readonly Transform root;
        /// <summary>What lies behind the trees, and the road.</summary>
        readonly Material[] materials = new Material[2];
        readonly Mesh[] sheets = new Mesh[3];
        readonly Transform[] grounds = new Transform[2];
        readonly List<int> gone = new List<int>();
        static readonly int RoadId = Shader.PropertyToID("_Road");
        float cam;
        /// <summary>How quickly the view follows: so much of what is left of the way, every second.</summary>
        public float Quick = 3;

        /// <summary>The road's own x in the middle of the view.</summary>
        public float Cam => cam;
        public static float Y(double lane) => Floor + (float)lane * Across;
        /// <summary>A place of the stage on the screen (the UI's px). A blow that knocks the view takes along what is written over the road.</summary>
        public Vector2 Hud(float x, float y)
        {
            var knock = GameRoot.I.Knock;
            return new Vector2(640 + Zoom * (x - cam - knock.x), 360 + Zoom * (y - Middle - knock.y));
        }
        public bool Sees(float x, float room = 0) => Mathf.Abs(x - cam) < Half + room;

        /// <summary>The colours of a place (RoadStop.Place: 0 the wood, 1 the fen).</summary>
        public static FieldLook Look(int place) => place > 0 ? PaperField.Fen : PaperField.Wood;

        /// <summary>One lamp for everything on the road and in the town, far up on the right: every figure shows the very colours it is drawn in, only what a
        /// spell burns lights it, and every shadow falls the same way. Where one px of height falls on the floor (MaskClimbScreen.LayShade), and how soft its edge is.</summary>
        public static readonly Vector2 Fall = new Vector2(-.50f, .20f);
        public const float Hard = 2.4f;
        static readonly Vector2 Lamp = new Vector2(2600, -1800);
        public static void Light(float x, float flat = Flat)
        {
            PaperLight.Place(new Vector2(x, Floor) + Lamp, 20000, flat, Design.Hex(0xfff0d2), .92f, new Color(.80f, .72f, .78f), true);
            PaperLight.Dark(Vector2.zero, 0, Color.white, 1, Vector4.zero);
        }
        readonly bool fen;

        /// <summary>The fight on the round deck is over: nearer to the three, not as quickly as by the wheel, which does nothing any more.</summary>
        public void Closer() => (goal, nears) = (Close, true);
        bool nears;

        /// <summary>One notch of the wheel: nearer (1) or farther off (-1).</summary>
        public void Wheel(float notch)
        {
            if (nears) return;
            goal = Mathf.Clamp(goal * (notch > 0 ? 1.07f : 1 / 1.07f), Least, Close);
            if (!PlayLog.Driven) PlayerPrefs.SetFloat(Kept, goal);
        }

        /// <summary>`lead`: where the one in front sets out; `page`: it is the heroes' page, else a fight; `around`: they are attacked from all sides (RoadFight.Around).</summary>
        public RoadStage(Transform world, float lead, int place, bool page, bool around = false)
        {
            this.page = page;
            this.around = around;
            if (around) floorAt = HeartAt;
            goal = Zoom = page ? Close : PlayLog.Driven ? Far : Mathf.Clamp(PlayerPrefs.GetFloat(Kept, Far), Least, Close);
            fen = place > 0;
            // Seen from farther off the wood stands higher: the three go small under its trees, and no empty sky is left over them.
            lines = around ? new Line[0] : System.Array.FindAll(fen ? Fen() : Wood(), l => !page || !l.Wide);
            if (!page) foreach (var l in lines) if (!l.Own) { l.Low *= 1.45f; l.High *= 1.45f; l.Every *= 1.45f; }
            root = new GameObject("road").transform;
            root.SetParent(world, false);
            Light(lead, around ? Lean : Flat);
            // Here every figure has its own colours; the town has a warmer light.
            Shader.SetGlobalVector("_PaperFigure", Vector4.one);
            Vector4 Of(long hex, float a = 1) { Vector4 c = Design.Hex(hex); c.w = a; return c; }
            var far = Lay(0, "Fx/PaperFar", Top, around ? 470 - Raised : 470, -32000);
            if (far != null)
            {
                far.SetVectorArray("_Sky", fen ? new[] { Of(0xc4b478, .10f), Of(0x688268, .04f), Of(0x355857, .07f), Of(0x1c3240, .11f) }
                    : new[] { Of(0xd0a97a, .10f), Of(0x6f8282, .04f), Of(0x3f5a6a, .07f), Of(0x25354c, .11f) });
                far.SetVectorArray("_Arch", new[] { Vector4.zero, new Vector4(-10, .0010f, 110, 120), new Vector4(-165, .0008f, 170, 170), new Vector4(-280, .0006f, 240, 230) });
                far.SetVectorArray("_Ground", fen ? new[] { Of(0x4c6a58, .20f), Of(0x365a58, .36f) } : new[] { Of(0x4e6670, .20f), Of(0x2d4250, .36f) });
                far.SetVector("_GroundInk", Of(0x1b2b31, fen ? 0 : 1.2f));
                far.SetVector("_Shine", Of(0x86906a));
                if (around)
                {
                    // One sees only a strip of it over the far bank: there the leaves hang down into the light, lower at the sides.
                    far.SetFloat("_Up", Raised);
                    far.SetVectorArray("_Arch", new[] { Vector4.zero, new Vector4(255, .00012f, 110, 120), new Vector4(176, .00022f, 170, 170), new Vector4(80, .0004f, 240, 230) });
                }
            }
            cam = lead + Ahead;
            if (around) { Round(); Step(0, lead); return; }
            var face = Art.Get(fen ? "cut_fen_road" : "cut_wood_road");
            var road = face == null ? null : Lay(1, "Fx/PaperRoad", RoadTop - 34, Floor + (720 - FloorAt) / Least + 60, RoadOrder);
            if (road != null)
            {
                road.mainTexture = face.texture;
                road.SetVector("_Bank", Of(0x263f3b, fen ? 0 : .60f));
                road.SetVector("_BankInk", Of(0x15231f, 1.8f));
            }
            Step(0, lead);
            // As they go on, a line may have one more standing in it than now, and a giant has his gate.
            while (free.Count < lines.Length + 1) free.Push(Bare(new Stand()));
        }

        /// <summary>It is left out of the list of objects that Unity's own window shows beside the game. Whatever is made, switched off, hung elsewhere or thrown away
        /// has that list and the scene's window drawn anew, and about once a fight that held one picture for 26 to 52 ms (2026-12-25). What is in no list is switched and
        /// hung elsewhere for nothing; only making it costs the same, so it is made behind the black. The built game has no such windows.</summary>
        public static T Quiet<T>(T of) where T : Component
        {
            foreach (var t in of.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags |= HideFlags.HideInHierarchy;
            return of;
        }

        /// <summary>One wide sheet from `top` down to `low`, stage px: it goes along with the view.</summary>
        Material Lay(int i, string name, float top, float low, int order)
        {
            var shader = Resources.Load<Shader>(name);
            if (shader == null || !shader.isSupported) return null;
            var m = materials[i] = new Material(shader) { name = name, hideFlags = HideFlags.DontSave };
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            grounds[i] = go.transform;
            var mesh = sheets[i] = Quad(-Widest - 40, Widest + 40, top - Floor, low - Floor);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.sortingOrder = order;
            return m;
        }

        /// <summary>A sheet round the spot it stands on, px, y down.</summary>
        static Mesh Quad(float left, float right, float top, float low)
        {
            var mesh = new Mesh { name = "sheet", hideFlags = HideFlags.DontSave };
            float k = 1 / Design.PixelsPerUnit;
            mesh.vertices = new[] { new Vector3(left * k, -low * k), new Vector3(right * k, -low * k), new Vector3(right * k, -top * k), new Vector3(left * k, -top * k) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The screen is left.</summary>
        public void Drop()
        {
            foreach (var m in materials) if (m != null) Object.Destroy(m);
            foreach (var m in deck) if (m != null) Object.Destroy(m);
            foreach (var m in sheets) if (m != null) Object.Destroy(m);
        }

        readonly List<Stand> gates = new List<Stand>();
        /// <summary>Behind the road and before the trees: it grows up out of the ground there.</summary>
        const int GateOrder = -14233;
        /// <summary>How long that takes, in s; `rise`: how much of it is still to come.</summary>
        const float RiseFor = .9f;
        /// <summary>So far before the foremost of the three he stands and fights.</summary>
        const float Meets = 320;
        float rise;

        /// <summary>The gate a giant stands before: got ready as he wakes, far beyond the edge of the picture at `x`; Giant says where it grows.</summary>
        public void Gate(float x)
        {
            var s = free.Count > 0 ? free.Pop() : new Stand();
            (s.Home, s.Y, s.High) = (x, Back + 9, 660);
            if (!Make(s, GateArt(fen ? 1 : 0))) return;
            s.R.sortingOrder = GateOrder;
            s.R.enabled = false;
            gates.Add(s);
            rise = 1;
        }

        /// <summary>Where the giant is now. As soon as he has all but reached the three his gate grows up behind the place where he will stand, so that
        /// it is round him the whole fight. `stands`: he goes no farther for now; behind big ones who were there before him he does so earlier.</summary>
        public void Giant(float x, float lead, bool stands)
        {
            if (gates.Count == 0 || gates[gates.Count - 1].R.enabled || x - lead > (stands ? 1000 : Meets + 160)) return;
            gates[gates.Count - 1].Home = Mathf.Max(lead + Meets, x - 180) + 50;
            gates[gates.Count - 1].R.enabled = true;
        }

        /// <summary>All pictures of a place (0 the wood, 1 the fen) are read in while he is still in the town: the fight or the heroes' page would stand still
        /// for them as it opens. `around`: it is the round deck there.</summary>
        public static void ReadIn(int place, bool around = false)
        {
            foreach (var l in place > 0 ? Fen() : Wood()) foreach (string key in l.Keys) Art.Preload(key);
            if (around) { Art.Preload(DeckArt(0)); Art.Preload(DeckArt(1)); return; }
            Art.Preload(place > 0 ? "cut_fen_road" : "cut_wood_road");
            Art.Preload(GateArt(place));
        }

        /// <summary>The picture of that place's gate: read in before the fight, or the picture stands still as he comes.</summary>
        public static string GateArt(int place) => place == 1 ? "cut_fen_gate" : "cut_wood_gate";

        bool Make(Stand s, string key)
        {
            if (!Art.Has(key) || MaskClimbScreen.CardMaterial == null) return false;
            if (s.At == null) Bare(s);
            s.R.sprite = Art.Get(key);
            s.Scale = s.High / Mathf.Max(1, Art.Size(s.R.sprite).y);
            s.R.sortingOrder = -16000 + Mathf.RoundToInt(s.Y * 4);
            s.R.enabled = true;
            return true;
        }

        // Nothing stands there yet.
        Stand Bare(Stand s)
        {
            var go = new GameObject("stand");
            go.transform.SetParent(root, false);
            s.At = go.transform;
            s.R = go.AddComponent<SpriteRenderer>();
            s.R.enabled = false;
            return s;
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
            Zoom = Mathf.Abs(goal - Zoom) < .001f ? goal : Mathf.Lerp(goal, Zoom, Mathf.Exp(-dt * (nears ? 4 : 9)));
            // The three stay where they are on the screen while he turns the wheel.
            cam += Ahead - was;
            cam = Mathf.Lerp(lead + Ahead, cam, Mathf.Exp(-dt * Quick));
            GameRoot.I.ViewNow(cam, Middle, Zoom);
            PaperLight.Follow(new Vector2(cam, Floor) + Lamp);
            PaperLight.Step(dt);
            float px = Zoom * Mathf.Max(.2f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f)), top = Middle - 360 / Zoom;
            for (int i = 0; i < grounds.Length; i++)
            {
                if (grounds[i] == null) continue;
                grounds[i].position = Design.World(cam, Floor);
                materials[i].SetVector(RoadId, new Vector4(cam, RoadTop, Row, px));
            }
            foreach (var m in deck) if (m != null) m.SetVector(RoadId, new Vector4(cam, 0, 0, px));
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
                    s.Home = (i + .5f + (Chance(i, l.Salt) - .5f) * l.Loose) * l.Every;
                    s.Y = l.Y + (Chance(i, l.Salt + 1) - .5f) * (l.Hangs ? 24 : l.Own ? 4 : 14);
                    s.High = Mathf.Lerp(l.Low, l.High, Chance(i, l.Salt + 2));
                    // Never the same one twice in a row: each is the golden share of the list further on.
                    float next = Mathf.Repeat(i * .618034f + l.Salt * .137f, 1);
                    if (!Make(s, l.Keys[Mathf.Min(l.Keys.Length - 1, (int)(next * l.Keys.Length))])) { l.Here[i] = null; continue; }
                    if (l.Own)
                    {
                        s.Scale = s.High * Drawn;
                        s.High = Art.Size(s.R.sprite).y * s.Scale;
                    }
                    if (l.Hangs) s.R.sortingOrder = HangOrder;
                    l.Here[i] = s;
                }
                foreach (var kv in l.Here)
                {
                    var s = kv.Value;
                    if (s == null) continue;
                    Place(s, l.By, l.Hangs ? top + s.High : 0);
                }
            }
            if (rise > 0 && gates[gates.Count - 1].R.enabled) rise = Mathf.Max(0, rise - dt / RiseFor);
            foreach (var s in gates) Place(s, 1, (s.High + 60) * rise * rise * rise);
        }

        /// <summary>`down`: so much lower than its own place.</summary>
        void Place(Stand s, float by, float down = 0)
        {
            float x = s.Home + cam * (1 - by), y = s.Y + down;
            s.At.position = Design.World(x, y - s.High * .5f);
            s.At.localScale = new Vector3(s.Scale, s.Scale, 1);
            // Its light is drawn into it already; of what a spell throws it takes a little.
            MaskClimbScreen.CardOn(s.R, x, y, 0, 3, 0, .3f, 0, .55f);
        }
    }
}
