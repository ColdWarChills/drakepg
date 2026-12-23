using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using Object = UnityEngine.Object;

namespace Drakepg
{
    // The paper light box (2026-12-22, his "we want some unique and amazing paper like game visuals"): a fight stands on a
    // floor of cut sheets lit from the middle where the masks hang (PaperFloor.cs), with trees, reeds, pillars or ice cut
    // out of card at its rim. Everything on it is a card in the same light (PaperCard.shader) and throws its own shape as a
    // shadow away from the middle (PaperShade.shader). What spells do to the light and the floor is in PaperLight.cs.
    public sealed partial class MaskClimbScreen
    {
        /// <summary>The paper place a floor is fought in, or null (the older cream look, or a card that can't draw it).</summary>
        static PaperPlace PlaceOf(int tier, int floor)
        {
            if (PaperLook || !PaperFloor.Ready) return null;
            return tier == 2 ? PaperFloor.Storm : tier == 3 ? PaperFloor.Frost : floor == 2 || floor == 3 ? PaperFloor.Fen : PaperFloor.Wood;
        }

        /// <summary>Load the places of the climb about to start (the masks room).</summary>
        internal static void PreloadPlaces(int tier)
        {
            for (int f = 1; f <= Last; f++)
                if (PlaceOf(tier, f) is PaperPlace p)
                    foreach (var s in PlanOf(tier) is FieldPlan plan ? PaperField.StandsOf(p, plan) : p.Stands) if (Art.Has(s.Key)) Art.Preload(s.Key);
            // The row's blocks, closed and joined.
            if (!PaperLook)
                for (int k = 0; k < Kinds; k++)
                    foreach (var key in PaperPiece.Keys(k)) Art.Preload(key);
        }

        sealed class Standing
        {
            public PaperStand Of;
            public Transform At;
            public SpriteRenderer R;
            public float Scale;
        }

        PaperPlace place;
        Transform placeAir;
        VisualElement vignette;
        readonly List<Standing> standing = new List<Standing>();

        // --- The cards ---

        /// <summary>The pale border round a monster, in design px.</summary>
        const float CardEdge = 4.5f;
        static Material cardMaterial, shadeMaterial;
        static readonly MaterialPropertyBlock cardBlock = new MaterialPropertyBlock();
        static readonly int CardAtId = Shader.PropertyToID("_CardAt"), CardInId = Shader.PropertyToID("_CardIn"),
            ShadeAtId = Shader.PropertyToID("_ShadeAt"), ShadeUpId = Shader.PropertyToID("_ShadeUp"), ShadeOfId = Shader.PropertyToID("_ShadeOf"),
            ShadeBoxId = Shader.PropertyToID("_ShadeBox"), ShadeUvId = Shader.PropertyToID("_ShadeUv");
        /// <summary>Shadows lie on the floor under everything a spell leaves there.</summary>
        const int ShadeOrder = -4200;

        /// <summary>The material of a card in the paper places' light; null in the older look.</summary>
        internal static Material CardMaterial
        {
            get
            {
                if (PaperLook) return null;
                if (cardMaterial == null)
                {
                    var shader = Resources.Load<Shader>("Fx/PaperCard");
                    if (shader == null || !shader.isSupported) return null;
                    cardMaterial = new Material(shader) { name = "paper card", hideFlags = HideFlags.DontSave };
                }
                return cardMaterial;
            }
        }

        /// <summary>Draw this picture as a card that stands on the floor at (x, y). `thick`: its cut side, `edge`: how wide its
        /// lit edge is, in design px; `dark`: how far it sinks into the dark; `own`: how little it cares where the light ends.</summary>
        internal static void CardOn(SpriteRenderer r, float x, float y, float thick = 3, float edge = 5, float dark = 0, float light = 1, float low = 0,
            float own = 0)
        {
            if (r == null || !(CardMaterial is Material m)) return;
            if (r.sharedMaterial != m) r.sharedMaterial = m;
            r.GetPropertyBlock(cardBlock);
            cardBlock.SetVector(CardAtId, new Vector4(x, y, thick, edge));
            cardBlock.SetVector(CardInId, new Vector4(light, dark, low, own));
            r.SetPropertyBlock(cardBlock);
        }

        /// <summary>A shadow to lay under a card (LayShade), or null in the older look.</summary>
        SpriteRenderer MakeShade(string name) => MakeShade(World, name);

        internal static SpriteRenderer MakeShade(Transform parent, string name)
        {
            if (PaperLook) return null;
            if (shadeMaterial == null)
            {
                var shader = Resources.Load<Shader>("Fx/PaperShade");
                if (shader == null || !shader.isSupported) return null;
                shadeMaterial = new Material(shader) { name = "paper shade", hideFlags = HideFlags.DontSave };
            }
            var go = new GameObject(name + " shade");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = shadeMaterial;
            r.sortingOrder = ShadeOrder;
            return r;
        }

        /// <summary>
        /// Lay the shadow of `of` on the floor: it stands at `feet`, its pivot `lift` px over the floor, `across` and `up` design
        /// px a sprite unit, `high` px tall. `way`: where one px of height falls on the floor (Vector2.zero: away from the light).
        /// </summary>
        internal static void LayShade(SpriteRenderer shade, Sprite of, Vector2 feet, float lift, float across, float up, float high, float strength,
            float soft = 11, Vector2 way = default)
        {
            if (shade == null) return;
            bool on = of != null && strength > .01f;
            if (shade.enabled != on) shade.enabled = on;
            if (!on) return;
            if (shade.sprite != of) shade.sprite = of;
            var t = shade.transform;
            // Its own place and size only tell the camera that it is there.
            t.position = Design.World(feet.x, feet.y);
            t.localScale = new Vector3(Mathf.Abs(across), up, 1) / Design.PixelsPerUnit;
            if (way == Vector2.zero) way = ShadeWay(feet);
            shade.GetPropertyBlock(cardBlock);
            cardBlock.SetVector(ShadeAtId, new Vector4(feet.x, feet.y, lift, soft));
            cardBlock.SetVector(ShadeUpId, new Vector4(way.x, way.y, 1, 0));
            cardBlock.SetVector(ShadeOfId, new Vector4(across, up, high, strength));
            var box = of.bounds;
            var tex = of.texture;
            var rect = of.textureRect;
            cardBlock.SetVector(ShadeBoxId, new Vector4(box.min.x, box.min.y, box.max.x, box.max.y));
            cardBlock.SetVector(ShadeUvId, new Vector4(rect.xMin / tex.width, rect.yMin / tex.height, rect.xMax / tex.width, rect.yMax / tex.height));
            shade.SetPropertyBlock(cardBlock);
        }

        /// <summary>Where one px of height falls on the floor from here: away from the lit middle, a little toward the eye, and
        /// longer the farther out it stands.</summary>
        static Vector2 ShadeWay(Vector2 feet)
        {
            var d = feet - PaperLight.Mid;
            d.y /= PaperLight.Squash;
            float far = d.magnitude;
            var n = far > 1 ? d / far : Vector2.zero;
            return new Vector2(n.x, n.y * PaperLight.Squash + .34f) * Mathf.Clamp(.30f + far / 950, .30f, .92f);
        }

        /// <summary>A monster this frame: a card at `feet` in the place's light, its own shape thrown away from the middle.</summary>
        void StandCard(Actor a, Vector2 feet, float fade = 1)
        {
            if (place == null || a.Fig == null) return;
            var body = a.Fig.Body;
            if (body == null) return;
            // While it flashes white it wears the flash's own material (MaskClimbFeel.cs).
            if (!a.Flashing)
                foreach (var r in a.Fig.Renderers)
                    if (r != null && r.name != "shadow") CardOn(r, feet.x, feet.y);
            if (a.Shade == null) a.Shade = MakeShade("monster");
            var at = Design.FromWorld(body.transform.position);
            var s = body.transform.lossyScale * Design.PixelsPerUnit;
            LayShade(a.Shade, body.sprite, feet, feet.y - at.y, s.x, s.y, a.Fig.TopY, .86f * fade * body.color.a);
        }

        /// <summary>A mask this frame: it hangs over the light, which reaches it from under it; its shade lies on the floor below.</summary>
        void HangCard(FrontMask m, float side)
        {
            if (place == null) return;
            float floor = m.Home.y + view.High;
            CardOn(m.Face, m.At.x, floor, 3.5f, 6, 0, 1, .8f);
            if (m.Shade == null) m.Shade = MakeShade("mask");
            float lift = Mathf.Max(20, floor - m.At.y);
            LayShade(m.Shade, m.Face.sprite, new Vector2(m.At.x, floor), lift, side, side, lift + side * .5f, .42f * m.Shown, 15, new Vector2(0, .34f));
        }

        // --- The place ---

        Color DrawPlace(Transform room, PaperPlace p)
        {
            place = p;
            if (PaperStack.Ready)
            {
                if (cuts == null) cuts = new PaperStack(World);
                else cuts.Clear();
            }
            var go = new GameObject("paper floor");
            go.transform.SetParent(room, false);
            placeMesh = go.AddComponent<MeshFilter>();
            placeFloor = go.AddComponent<MeshRenderer>();
            placeFloor.sortingOrder = -32000;
            placeStands = new GameObject("stands").transform;
            placeStands.SetParent(room, false);
            LayFloor();
            placeAir = new GameObject("air").transform;
            placeAir.SetParent(room, false);
            MakeAir(placeAir, p);
            return Color.white;
        }

        MeshFilter placeMesh;
        MeshRenderer placeFloor;
        Transform placeStands;
        // Whose floor lies there now: the stage's seen from above at an angle, or null for the round one.
        FieldPlan laid;

        /// <summary>The floor this view stands on, and what stands on that floor.</summary>
        void LayFloor()
        {
            var on = PaperField.Ready ? view as FieldView : null;
            bool field = on != null;
            if (field)
            {
                PaperField.Use(on.Plan);
                PaperField.Ends = on.LightEnds(1);
                PaperField.FarEnds = on.Roads > 2 ? on.LightEnds(2) : 0;
            }
            placeMesh.sharedMesh = field ? PaperField.Quad() : PaperFloor.Quad();
            placeFloor.sharedMaterial = field ? PaperField.Lay(place) : PaperFloor.Lay(place);
            for (int i = placeStands.childCount - 1; i >= 0; i--) Object.Destroy(placeStands.GetChild(i).gameObject);
            standing.Clear();
            var stands = field ? PaperField.StandsOf(place, on.Plan) : place.Stands;
            for (int i = 0; i < stands.Length; i++) Stand(placeStands, stands[i], i);
            laid = on?.Plan;
        }

        void Stand(Transform room, PaperStand s, int index)
        {
            if (!Art.Has(s.Key) || CardMaterial == null) return;
            var sprite = Art.Get(s.Key);
            var size = Art.Size(sprite);
            var go = new GameObject(s.Key);
            go.transform.SetParent(room, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            // The far ones over the floor and under every figure, nearer the eye over the ones behind; the near ones over all.
            r.sortingOrder = s.Near ? 20600 + index : -16000 + Mathf.RoundToInt(s.Y * 4) + index % 4;
            CardOn(r, s.X, s.Y, s.Near ? 5 : 4, s.Near ? 9 : 8, s.Dark, 1, 0, .55f);
            standing.Add(new Standing { Of = s, At = go.transform, R = r, Scale = s.High / Mathf.Max(1, size.y) });
        }

        /// <summary>The place under this view: the floor and what stands on it lie in the stage's own px.</summary>
        void LayPlace()
        {
            backdrop.localScale = Vector3.one;
            backdrop.position = Vector3.zero;
            if (laid != (PaperField.Ready ? (view as FieldView)?.Plan : null)) LayFloor();
            StepPlace(0);
        }

        void StepPlace(float dt)
        {
            if (place == null) return;
            PaperLight.Step(dt);
            cuts?.Step(dt);
            float zoom = view != null ? view.Live : .6f;
            float px = zoom * Mathf.Max(.2f, Screen.height / 720f);
            if (laid != null) PaperField.Zoom(px); else PaperFloor.Zoom(px);
            // The far ones move a little less with the camera than the floor, the near ones more: a box with depth.
            var c = view != null ? view.Centre : new Vector2(800, 300);
            float z = view is FieldView ? view.Cam - 1 : zoom / .6f - 1;
            foreach (var s in standing)
            {
                float k = s.Of.Near ? .38f : -.10f - .06f * Mathf.InverseLerp(120, -120, s.Of.Y);
                float grow = 1 + k * z;
                float x = c.x + (s.Of.X - c.x) * grow, y = c.y + (s.Of.Y - c.y) * grow;
                float scale = s.Scale * grow;
                s.At.position = Design.World(x, y - s.Of.High * grow * .5f);
                s.At.localScale = new Vector3(s.Of.Flip ? -scale : scale, scale, 1);
            }
            StepAir(dt, zoom, c);
        }

        // --- The air: a few small paper things that drift, tumble and catch the light ---

        sealed class Mote
        {
            public SpriteRenderer R;
            public Vector2 P;
            public float Fall, Sway, Turn, Tumble, Phase, Size, Age, Life;
            public Color Tint;
            public bool Glow;
        }
        readonly List<Mote> motes = new List<Mote>();
        PaperPlace airOf;
        static Sprite flakeSprite;

        void MakeAir(Transform root, PaperPlace p)
        {
            motes.Clear();
            airOf = p;
            int n = p.Air == "rain" ? 34 : p.Air == "snow" ? 26 : p.Air == "flies" ? 14 : 15;
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("mote");
                go.transform.SetParent(root, false);
                var r = go.AddComponent<SpriteRenderer>();
                var m = new Mote { R = r };
                motes.Add(m);
                Drift(m, p, true);
            }
        }

        static float Any(float a, float b) => Random.Range(a, b);

        void Drift(Mote m, PaperPlace p, bool start)
        {
            m.Age = 0;
            m.Phase = Any(0, 6.28f);
            bool front = Random.value < .22f;
            m.R.sortingOrder = front ? 20500 : -3000;
            m.Glow = false;
            switch (p.Air)
            {
                case "rain":
                    m.R.sprite = Fx.Get(Fx.Tex.Streak);
                    m.R.sharedMaterial = Fx.AlphaMaterial;
                    m.Tint = Design.Hex(0xeaf6d0, .20f);
                    m.P = new Vector2(Any(-560, 2500), Any(-520, start ? 1000 : -420));
                    m.Fall = Any(1500, 1900);
                    m.Sway = -Any(420, 520);
                    m.Turn = m.Tumble = 0;
                    m.Size = Any(.8f, 1.3f);
                    m.Life = 1.05f;
                    break;
                case "snow":
                    m.R.sprite = FlakeSprite();
                    m.R.sharedMaterial = Fx.AlphaMaterial;
                    m.Tint = Color.Lerp(Color.white, Design.Hex(0xbfe4ff), Random.value);
                    m.Tint.a = front ? .95f : .8f;
                    m.P = new Vector2(Any(-560, 2250), Any(-520, start ? 1000 : -430));
                    m.Fall = Any(46, 92) * (front ? 1.5f : 1);
                    m.Sway = Any(16, 44);
                    m.Turn = Any(-46, 46);
                    m.Tumble = Any(.6f, 1.5f);
                    m.Size = Any(.16f, .34f) * (front ? 1.6f : 1);
                    m.Life = 40;
                    break;
                case "flies":
                    m.R.sprite = Fx.Get(Fx.Tex.Soft);
                    m.R.sharedMaterial = Fx.AdditiveMaterial;
                    m.Glow = true;
                    m.Tint = Random.value < .7f ? Design.Hex(0xffe08a) : Design.Hex(0xc8ffb0);
                    m.P = new Vector2(Any(-300, 1900), Any(-160, 640));
                    m.Fall = Any(-14, 6);
                    m.Sway = Any(30, 80);
                    m.Turn = m.Tumble = 0;
                    m.Size = Any(.13f, .24f);
                    m.Life = Any(4, 9);
                    break;
                default:
                    m.R.sprite = Fx.BlockArt(front || Random.value < .7f ? "leaf" : "scrap" + Random.Range(0, 3));
                    m.R.sharedMaterial = Fx.AlphaMaterial;
                    m.Tint = Design.Hex(p.Sheets[Random.Range(2, 6)]);
                    m.P = new Vector2(Any(-560, 2250), Any(-520, start ? 900 : -430));
                    m.Fall = Any(38, 72) * (front ? 1.5f : 1);
                    m.Sway = Any(34, 80);
                    m.Turn = Any(-70, 70);
                    m.Tumble = Any(1.2f, 2.6f);
                    m.Size = Any(.42f, .8f) * (front ? 1.7f : 1);
                    m.Life = 40;
                    break;
            }
            Fx.BindTexture(m.R);
            if (start) m.Age = Any(0, Mathf.Min(6, m.Life * .8f));
        }

        void StepAir(float dt, float zoom, Vector2 c)
        {
            if (place == null || airOf != place) return;
            float bottom = c.y + 380 / Mathf.Max(.2f, zoom);
            foreach (var m in motes)
            {
                if (m.R == null) continue;
                m.Age += dt;
                float t = m.Phase + m.Age * 1.7f;
                m.P.y += m.Fall * dt;
                m.P.x += (place.Air == "rain" ? m.Sway : Mathf.Cos(t * .8f) * m.Sway) * dt;
                if (m.Glow) m.P.y += Mathf.Sin(t * 1.3f) * m.Sway * .5f * dt;
                if (m.Age > m.Life || m.P.y > bottom + 60) { Drift(m, place, false); continue; }
                var tr = m.R.transform;
                tr.position = Design.World(m.P.x, m.P.y);
                // A thin flat thing turning over: it narrows to its edge and opens again, light on one face, dark on the other.
                float roll = m.Tumble > 0 ? Mathf.Cos(t * m.Tumble) : 1;
                float w = m.Tumble > 0 ? Mathf.Sign(roll) * Mathf.Max(.14f, Mathf.Abs(roll)) : 1;
                tr.localRotation = Quaternion.Euler(0, 0, place.Air == "rain" ? -74 : m.Phase * 57 + m.Age * m.Turn);
                tr.localScale = place.Air == "rain" ? new Vector3(m.Size * 1.1f, m.Size * .12f, 1) : new Vector3(m.Size * w, m.Size, 1);
                var col = m.Tint;
                if (m.Glow) col.a = .85f * Mathf.Clamp01(m.Age) * Mathf.Clamp01(m.Life - m.Age) * (.6f + .4f * Mathf.Sin(t * 2.4f));
                else if (m.Tumble > 0)
                {
                    float fall = 1 / (1 + Mathf.Pow(Far(m.P) / place.Reach, 2.6f));
                    float lit = Mathf.Lerp(.42f, 1.12f, fall) * (roll > 0 ? 1 : .72f);
                    col.r *= lit; col.g *= lit; col.b *= lit;
                }
                m.R.color = col;
            }
        }

        /// <summary>A scrap's colour in the light where it falls.</summary>
        Color InLight(Color c, Vector2 floor)
        {
            if (place == null) return c;
            float lit = Mathf.Lerp(.5f, 1.08f, 1 / (1 + Mathf.Pow(Far(floor) / place.Reach, 2.6f)));
            return new Color(c.r * lit, c.g * lit, c.b * lit, c.a);
        }

        /// <summary>How far a spot on the floor is from the lit middle, in floor px.</summary>
        static float Far(Vector2 p)
        {
            var d = p - PaperLight.Mid;
            d.y /= PaperLight.Squash;
            return d.magnitude;
        }

        /// <summary>A snowflake as scissors cut it: folded in six, snipped along the fold.</summary>
        static Sprite FlakeSprite()
        {
            if (flakeSprite != null) return flakeSprite;
            return flakeSprite = MakeSprite(96, 96, (x, y) =>
            {
                var q = new Vector2(x + .5f - 48, y + .5f - 48) / 46;
                float r = q.magnitude, a = Mathf.Atan2(q.y, q.x) / (Mathf.PI / 3);
                a = Mathf.Abs(a - Mathf.Round(a)) * Mathf.PI / 3;
                float u = r * Mathf.Cos(a), v = r * Mathf.Sin(a);
                float d = Mathf.Max(v - .045f, u - .96f);
                d = Mathf.Min(d, Mathf.Max(Mathf.Abs(v - (u - .44f) * 1.1f) - .04f, Mathf.Max(u - .70f, .44f - u)));
                d = Mathf.Min(d, Mathf.Max(Mathf.Abs(v - (u - .68f) * 1.1f) - .035f, Mathf.Max(u - .86f, .68f - u)));
                d = Mathf.Min(d, r - .20f);
                return new Color(1, 1, 1, Mathf.Clamp01(.5f - d * 46));
            });
        }

        /// <summary>The dark edge round the whole screen, under every word and bar.</summary>
        void MakeVignette()
        {
            vignette = new ClimbVignette(Root, .40f);
            vignette.SendToBack();
        }
    }

    /// <summary>A soft dark edge round the screen, darkest in the corners: vertex colours over a grid, so it never bands into a
    /// picture's pixels at any size.</summary>
    internal sealed class ClimbVignette : VisualElement
    {
        const int Nx = 24, Ny = 14;
        readonly float power;

        public ClimbVignette(VisualElement parent, float strength = .62f)
        {
            power = strength;
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            parent.Add(this);
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            var box = contentRect;
            if (box.width <= 0) return;
            var mesh = ctx.Allocate((Nx + 1) * (Ny + 1), Nx * Ny * 6);
            for (int y = 0; y <= Ny; y++)
                for (int x = 0; x <= Nx; x++)
                {
                    float u = x / (float)Nx, v = y / (float)Ny;
                    float dx = (u - .5f) * 2, dy = (v - .46f) * 2;
                    float d = Mathf.InverseLerp(.72f, 1.42f, Mathf.Sqrt(dx * dx + dy * dy));
                    mesh.SetNextVertex(new Vertex { position = new Vector3(u * box.width, v * box.height, Vertex.nearZ),
                        tint = new Color(.012f, .018f, .035f, power * d * d * (3 - 2 * d)) });
                }
            for (int y = 0; y < Ny; y++)
                for (int x = 0; x < Nx; x++)
                {
                    int a = y * (Nx + 1) + x, b = a + 1, c = a + Nx + 1, d = c + 1;
                    foreach (int i in new[] { a, b, d, a, d, c }) mesh.SetNextIndex((ushort)i);
                }
        }
    }
}
