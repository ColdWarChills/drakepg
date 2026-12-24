using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg
{
    /// <summary>
    /// The picture of the city between two fights (2026-12-24, his "a better menu, maybe a city like we used to, but everything
    /// must be clear"): the painted city by night, whose houses light up ring by ring with every fight he wins, the round cards
    /// the three stand on, and the road at its foot with the light up to where he has come (Resources/Fx/RoadTown.shader). What
    /// stands on the road is RoadTownWay, what he presses under each of the three RoadTownCard, the inn and the smith RoadTownPlaces.
    /// </summary>
    internal sealed class RoadTownStage
    {
        /// <summary>The line the three stand on, and where: by their number in the team, the one in front on the right.</summary>
        public const float Feet = 407;
        public static readonly float[] Stand = { 799, 621, 443 };
        /// <summary>The middle of the road at its foot (as in the shader).</summary>
        public static float RoadY(float x) { float u = (x - 640) / 640; return 692 - 34 * u * u; }

        /// <summary>So many fights' worth of houses are lit; up to where the road is; where its wood ends and its fen begins.</summary>
        public float Won, Lit, Seam;
        /// <summary>A round card somebody stands on: its middle, its size (0: it is not there), light on it for a moment, how dark it lies.</summary>
        public sealed class Disc { public Vector2 At; public float Size, Shone, Dark; }
        /// <summary>The three's by their place in the team, 3 to 5 those at the inn, 6 the one with the smith's weapon.</summary>
        public readonly Disc[] Discs = new Disc[7];
        public const int Inn = 3, Smith = 6;
        /// <summary>The terraces the inn and the smith's stand on, over the roofs: the middle, how much of it is there, how dark it lies.</summary>
        public readonly Vector4[] Places = new Vector4[2];
        /// <summary>A page is open: whom it is about (his feet), and how far the rest has sunk into the dusk.</summary>
        public Vector2 Eye;
        public float Dusk;
        /// <summary>The lanterns' light: middle, how strong, how far. The sign's: middle, half its size; and how strong.</summary>
        public readonly Vector4[] Lamps = new Vector4[10];
        public Vector4 Sign;
        public float SignGlow;

        static readonly int HeroId = Shader.PropertyToID("_TownHero"), PlaceId = Shader.PropertyToID("_TownPlace"), WayId = Shader.PropertyToID("_TownWay"), LampId = Shader.PropertyToID("_TownLamp"),
            SignId = Shader.PropertyToID("_TownSign"), GlowId = Shader.PropertyToID("_TownGlow"), DuskId = Shader.PropertyToID("_TownDusk"), PartId = Shader.PropertyToID("_Part"),
            CardId = Shader.PropertyToID("_Card");
        readonly Vector4[] heroes = new Vector4[7];
        readonly Material[] materials = new Material[2];
        readonly Mesh[] sheets = new Mesh[2];
        float clock;

        public RoadTownStage(Transform world)
        {
            for (int i = 0; i < Discs.Length; i++) Discs[i] = i < Stand.Length ? new Disc { At = new Vector2(Stand[i], Feet), Size = 1 } : new Disc();
            // Warm light from the square, on whoever stands there.
            PaperLight.Place(new Vector2(628, 330), 900, .6f, Design.Hex(0xfff0d2), .9f, new Color(.80f, .72f, .78f));
            PaperLight.Dark(Vector2.zero, 0, Color.white, 1, Vector4.zero);
            Shader.SetGlobalVector("_PaperFigure", new Vector4(1.1f, 1.05f, .97f, 1));
            var shader = Resources.Load<Shader>("Fx/RoadTown");
            var day = Art.Get("bg_road_city");
            var night = Art.Get("bg_road_city_night");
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
            Quad(world, 1, new Rect(-160, 600, 1600, 460), -20000);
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
            foreach (var d in Discs) d.Shone = Mathf.Max(0, d.Shone - dt * 1.6f);
            Send();
        }

        void Send()
        {
            for (int i = 0; i < Discs.Length; i++) { var d = Discs[i]; heroes[i] = new Vector4(d.At.x, d.At.y, d.Shone > 0 ? d.Shone : -d.Dark, d.Size); }
            foreach (var m in materials)
            {
                if (m == null) continue;
                m.SetVectorArray(HeroId, heroes);
                m.SetVectorArray(PlaceId, Places);
                m.SetVectorArray(LampId, Lamps);
                m.SetVector(WayId, new Vector4(Won, clock, Lit, Seam));
                m.SetVector(SignId, Sign);
                m.SetVector(DuskId, new Vector4(Eye.x, Eye.y, Dusk, 0));
                m.SetFloat(GlowId, SignGlow);
            }
        }
    }
}
