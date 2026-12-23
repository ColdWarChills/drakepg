using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The road the heroes walk (2026-12-23, his "followed crusaders quest and build from it"): sheets of cut paper seen from the
    /// side (Resources/Fx/PaperRoad.shader), trees that go by slower the farther off they stand, a light that walks along with
    /// the team, and the camera. Places on it are stage px: x along the road as in the rules (RoadFight), y down. The wood is the
    /// first stretch, the fen lies behind the thorn giant's gate. Between two fights the view stands nearer to the three, with room
    /// for their cards under them, and goes over to the fight's without a cut (Resting).
    /// </summary>
    internal sealed class RoadStage
    {
        /// <summary>The line the feet stand on; how far the lanes lie apart; the road's far and near edge.</summary>
        public const float Floor = 506, Across = 27, Back = 440, Near = 562;
        /// <summary>How big it is seen, the height the view looks at, and how far ahead of the one in front its middle lies.</summary>
        public const float Zoom = .9f, Middle = 358, Ahead = 185;
        /// <summary>The same while they rest, and the seconds the view takes from one to the other.</summary>
        const float RestZoom = 1.2f, RestMiddle = 440, BareMiddle = 402, RestAhead = -158, Over = 1.25f;
        const float Flat = .40f, Half = 640 / Zoom;

        sealed class Stand
        {
            public Transform At;
            public SpriteRenderer R;
            public float Home, Y, High, Scale, Dark;
            public bool Flip;
        }

        /// <summary>One line of trees or plants: how fast it goes by (1: as the road), where it stands, how close together, how high.</summary>
        sealed class Line
        {
            public float By, Y, Every, Low, High, Dark, Miss;
            public int Salt;
            public string[] Keys;
            public readonly Dictionary<int, Stand> Here = new Dictionary<int, Stand>();
        }

        static Line[] Wood() => new[]
        {
            new Line { By = .36f, Y = 404, Every = 150, Low = 210, High = 290, Dark = .42f, Salt = 11, Keys = new[] { "stand_wood_tree2", "stand_wood_tree1" } },
            new Line { By = .60f, Y = 424, Every = 290, Low = 330, High = 450, Dark = .20f, Salt = 23, Keys = new[] { "stand_wood_tree1", "stand_wood_tree2" }, Miss = .12f },
            // No toadstools beside the road: they look like the monsters.
            new Line { By = .88f, Y = 446, Every = 205, Low = 62, High = 112, Dark = .05f, Salt = 37, Keys = new[] { "stand_wood_fern", "stand_wood_bramble", "stand_wood_fern" }, Miss = .25f }
        };
        static Line[] Fen() => new[]
        {
            new Line { By = .36f, Y = 404, Every = 190, Low = 200, High = 280, Dark = .40f, Salt = 13, Keys = new[] { "stand_fen_willow" } },
            new Line { By = .60f, Y = 424, Every = 340, Low = 320, High = 430, Dark = .18f, Salt = 29, Keys = new[] { "stand_fen_willow" }, Miss = .15f },
            new Line { By = .88f, Y = 446, Every = 190, Low = 84, High = 138, Dark = .05f, Salt = 41, Keys = new[] { "stand_fen_reeds" }, Miss = .25f }
        };
        readonly Line[] lines;
        readonly Stack<Stand> free = new Stack<Stand>();
        readonly Transform root;
        readonly Material material;
        readonly Mesh sheet;
        readonly Transform ground;
        readonly List<int> gone = new List<int>();
        static readonly int RoadId = Shader.PropertyToID("_Road");
        readonly float low;
        float cam, zoom, middle, rest;

        /// <summary>They stand between two fights.</summary>
        public bool Resting;
        /// <summary>The road's own x in the middle of the view.</summary>
        public float Cam => cam;
        public static float Y(double lane) => Floor + (float)lane * Across;
        /// <summary>A place of the stage on the screen (the UI's px).</summary>
        public Vector2 Hud(float x, float y) => new Vector2(640 + zoom * (x - cam), 360 + zoom * (y - middle));
        public bool Sees(float x, float room = 0) => Mathf.Abs(x - cam) < Half + room;

        /// <summary>The colours of a stretch (its number in RoadKits.Stretches).</summary>
        public static FieldLook Look(int stretch) => stretch > 0 ? PaperField.Fen : PaperField.Wood;

        /// <summary>`carded`: cards lie under them while they rest, the view leaves room for those.</summary>
        public RoadStage(Transform world, float lead, float end, int stretch, bool resting = false, bool carded = true)
        {
            low = carded ? RestMiddle : BareMiddle;
            var look = Look(stretch);
            bool fen = stretch > 0;
            lines = fen ? Fen() : Wood();
            root = new GameObject("road").transform;
            root.SetParent(world, false);
            PaperLight.Place(new Vector2(lead, Floor - 30), 800, Flat, Design.Hex(look.Sun), .92f, look.Dusk);
            PaperLight.Dark(Vector2.zero, 0, Color.white, 1, Vector4.zero);
            Shader.SetGlobalVector("_PaperFigure", new Vector4(look.Figure.r, look.Figure.g, look.Figure.b, 1));
            var shader = Resources.Load<Shader>("Fx/PaperRoad");
            if (shader != null && shader.isSupported)
            {
                material = new Material(shader) { name = "paper road", hideFlags = HideFlags.DontSave };
                Vector4 Of(long hex, float a) { Vector4 c = Design.Hex(hex); c.w = a; return c; }
                material.SetVectorArray("_Back", fen ? new[] { Of(0x153242, .10f), Of(0x1b4553, .22f), Of(0x275f63, .46f), Of(0x3f7c69, .78f) }
                    : new[] { Of(0x1f3c4c, .10f), Of(0x274f4c, .22f), Of(0x3a6243, .46f), Of(0x66753c, .78f) });
                material.SetVectorArray("_BackAt", new[] { new Vector4(196, 44, 420, .15f), new Vector4(272, 40, 330, 1), new Vector4(344, 30, 260, .1f), new Vector4(408, 16, 210, 1) });
                material.SetVector("_Sky", Design.Hex(fen ? 0x0b1a26 : 0x101c30));
                material.SetVector("_Glow", Design.Hex(fen ? 0x3f6f74 : 0x4b6a5e));
                material.SetVector("_Face", Design.Hex(look.Road));
                material.SetVector("_Edge", Design.Hex(look.Edge));
                material.SetVector("_Dark", Design.Hex(look.Dark));
                material.SetVector("_Under", Design.Hex(look.Under));
                material.SetVectorArray("_Front", fen ? new Vector4[] { Design.Hex(0x44806f), Design.Hex(0x276163), Design.Hex(0x184853) }
                    : new Vector4[] { Design.Hex(0x84803f), Design.Hex(0x466040), Design.Hex(0x27463f) });
                var go = new GameObject("ground");
                go.transform.SetParent(root, false);
                ground = go.transform;
                var mesh = new Mesh { name = "paper road", hideFlags = HideFlags.DontSave };
                float w = (Half + 40) / Design.PixelsPerUnit, h = (360 / Zoom + 40) / Design.PixelsPerUnit;
                mesh.vertices = new[] { new Vector3(-w, -h), new Vector3(w, -h), new Vector3(w, h), new Vector3(-w, h) };
                mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                mesh.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh = sheet = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.sortingOrder = -32000;
            }
            // Where a stretch ends its giant stands before his gate; the next one begins with that gate behind them.
            Put(new Stand { Home = end + 420, Y = Back + 4, High = 400, Dark = .06f }, fen ? "stand_fen_gate" : "stand_wood_gate");
            if (fen) Put(new Stand { Home = lead - 290, Y = Back + 4, High = 400, Dark = .06f }, "stand_wood_gate");
            Resting = resting;
            rest = resting ? 1 : 0;
            cam = lead + (resting ? RestAhead : Ahead);
            Step(0, lead);
        }

        /// <summary>The screen is left.</summary>
        public void Drop()
        {
            if (material != null) Object.Destroy(material);
            if (sheet != null) Object.Destroy(sheet);
        }

        readonly List<Stand> fixedOnes = new List<Stand>();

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
            rest = Mathf.MoveTowards(rest, Resting ? 1 : 0, dt / Over);
            float r = rest * rest * (3 - 2 * rest);
            zoom = Mathf.Lerp(Zoom, RestZoom, r);
            middle = Mathf.Lerp(Middle, low, r);
            cam = Mathf.Lerp(lead + Mathf.Lerp(Ahead, RestAhead, r), cam, Mathf.Exp(-dt * 3));
            GameRoot.I.ViewNow(cam, middle, zoom);
            PaperLight.Follow(new Vector2(cam - 130, Floor - 30));
            PaperLight.Step(dt);
            if (ground != null && material != null)
            {
                ground.position = Design.World(cam, Middle);
                float px = zoom * Mathf.Max(.2f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
                material.SetVector(RoadId, new Vector4(cam, Back, Near, px));
            }
            foreach (var l in lines)
            {
                float mid = cam * l.By;
                int from = Mathf.FloorToInt((mid - Half - 220) / l.Every), to = Mathf.CeilToInt((mid + Half + 220) / l.Every);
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
                    s.Dark = l.Dark;
                    l.Here[i] = Make(s, l.Keys[Mathf.Min(l.Keys.Length - 1, (int)(Chance(i, l.Salt + 4) * l.Keys.Length))]) ? s : null;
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
            MaskClimbScreen.CardOn(s.R, x, s.Y, 4, 8, s.Dark, 1, 0, .55f);
        }
    }
}
