using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg
{
    /// <summary>
    /// The picture of the town between two fights (2026-12-24, his "a better menu, maybe a city like we used to, but everything
    /// must be clear", then "the city could use some overhaul"): a village of paper houses by night round one square, whose rings of
    /// sky and houses light up from the great tree outward as it grows (RoadTownTree), and at its foot the road the three stand on
    /// (Resources/Fx/RoadTown.shader). The sign on the road and who waits behind it is RoadTownWay, the stall RoadTownShop, who works by
    /// the tree RoadTownWork.
    /// </summary>
    internal sealed class RoadTownStage
    {
        /// <summary>Where the three stand on the road, by their number in the team, the one in front on the right; and how big they are.</summary>
        public const float Big = .86f;
        public static readonly float[] Stand = { 412, 252, 104 };
        /// <summary>Where the great tree stands: the middle of its trunk on the ground.</summary>
        public static readonly Vector2 Tree = new Vector2(740, 402);
        /// <summary>The middle of the road at its foot (as in the shader).</summary>
        public static float RoadY(float x) { float u = (x - 640) / 640; return 660 - 34 * u * u; }

        /// <summary>How far the tree has grown, 0 to 1: so far its light reaches; and where on the road the wood ends and the fen begins.</summary>
        public float Grown, Seam;
        /// <summary>Light that runs once through the rings of the sky, 1 to 0 (the blossom opens).</summary>
        public float Beat;
        /// <summary>The one thing that is gold just now: its middle and half its size; and how much light it throws.</summary>
        public Vector4 Sign;
        public float SignGlow;

        static readonly int WayId = Shader.PropertyToID("_TownWay"), BeatId = Shader.PropertyToID("_TownBeat"),
            SignId = Shader.PropertyToID("_TownSign"), GlowId = Shader.PropertyToID("_TownGlow"), PartId = Shader.PropertyToID("_Part"), CardId = Shader.PropertyToID("_Card");
        readonly Material[] materials = new Material[2];
        readonly Mesh[] sheets = new Mesh[2];
        float clock;

        public RoadTownStage(Transform world)
        {
            // Warm light from the tree, on whoever stands there.
            PaperLight.Place(new Vector2(Tree.x - 60, 330), 900, .6f, Design.Hex(0xfff0d2), .9f, new Color(.80f, .72f, .78f));
            PaperLight.Dark(Vector2.zero, 0, Color.white, 1, Vector4.zero);
            Shader.SetGlobalVector("_PaperFigure", new Vector4(1.1f, 1.05f, .97f, 1));
            var shader = Resources.Load<Shader>("Fx/RoadTown");
            string key = Art.Has("bg_road_village") ? "bg_road_village" : "bg_road_city";
            var day = Art.Get(key);
            var night = Art.Get(key + "_night");
            if (shader == null || !shader.isSupported || day == null || night == null)
            {
                // The painting as it is, with every light on.
                Debug.LogWarning("The city's picture or its shader is missing.");
                if (day == null) return;
                var plain = new GameObject("city").AddComponent<SpriteRenderer>();
                plain.transform.SetParent(world, false);
                plain.sprite = day;
                plain.transform.position = Design.World(640, 360);
                plain.transform.localScale = Vector3.one * (Design.Width / Art.Size(day).x);
                plain.sortingOrder = -32000;
                return;
            }
            for (int i = 0; i < 2; i++)
            {
                var m = materials[i] = new Material(shader) { name = i == 0 ? "city" : "city road", hideFlags = HideFlags.DontSave };
                m.mainTexture = day.texture;
                m.SetTexture(CardId, night.texture);
                m.SetFloat(PartId, i);
            }
            Quad(world, 0, new Rect(0, 0, 1280, 720), -32000);
            // The road goes on under the picture: the view sinks to it when they go.
            Quad(world, 1, new Rect(-160, 570, 1600, 490), -20000);
            Send();
        }

        void Quad(Transform world, int part, Rect r, int order)
        {
            var go = new GameObject(materials[part].name);
            go.transform.SetParent(world, false);
            var mesh = sheets[part] = new Mesh { name = go.name, hideFlags = HideFlags.DontSave };
            Vector3 a = Design.World(r.xMin, r.yMax), b = Design.World(r.xMax, r.yMin);
            mesh.vertices = new[] { new Vector3(a.x, a.y), new Vector3(b.x, a.y), new Vector3(b.x, b.y), new Vector3(a.x, b.y) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterial = materials[part];
            draw.sortingOrder = order;
        }

        /// <summary>The screen is left.</summary>
        public void Drop()
        {
            foreach (var m in materials) if (m != null) Object.Destroy(m);
            foreach (var s in sheets) if (s != null) Object.Destroy(s);
        }

        public void Step(float dt)
        {
            clock += dt;
            PaperLight.Step(dt);
            Beat = Mathf.Max(0, Beat - dt / 1.5f);
            Send();
        }

        void Send()
        {
            foreach (var m in materials)
            {
                if (m == null) continue;
                m.SetFloat(BeatId, Beat);
                m.SetVector(WayId, new Vector4(Grown, clock, Seam, 0));
                m.SetVector(SignId, Sign);
                m.SetFloat(GlowId, SignGlow);
            }
        }
    }
}
