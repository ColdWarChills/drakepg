using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // The painted places (2026-12-22, his "make it more pc game like, better fidelity and assets"): each climb fights on its
    // own big painting at full size (scripts/climb_art.py, "place"), seen from above like the ring the fight stands in, lit
    // by its own lanterns. The picture is laid so its pool of light lies under the masks and covers the camera's widest
    // frame. Over it only what moves: the light breathing, the air (embers, rain, snow), and a dark edge round the screen.
    public sealed partial class MaskClimbScreen
    {
        sealed class Arena
        {
            public string Key;
            /// <summary>Where the pool of light lies in the picture, down from its top (0 to 1).</summary>
            public float Pool = .45f;
            /// <summary>The light on the figures, and the glow breathing on the ground.</summary>
            public Color Light = new Color(1f,.965f,.92f);
            public long Glow = 0xffb56a;
            public string[] Air = { "embers" };
        }

        static readonly Arena ForestPlace = new Arena { Key = "bg_climb_thornwood" },
            FenPlace = new Arena { Key = "bg_climb_fen", Light = new Color(.96f,.98f,1f), Glow = 0xa8e8c8, Air = new[] { "mist", "embers" } },
            TemplePlace = new Arena { Key = "bg_climb_storm", Light = new Color(.94f,1f,.95f), Glow = 0xb8f0c0, Air = new[] { "rain", "mist" } },
            PassPlace = new Arena { Key = "bg_climb_frost", Light = new Color(.95f,.98f,1f), Glow = 0xbfe4ff, Air = new[] { "snow", "mist" } };

        /// <summary>The painted place a floor is fought in, or null (the paper look, or its picture is not there).</summary>
        static Arena ArenaOf(int tier, int floor)
        {
            if (PaperLook) return null;
            var a = tier == 2 ? TemplePlace : tier == 3 ? PassPlace : floor == 3 ? FenPlace : ForestPlace;
            return Art.Has(a.Key) ? a : null;
        }

        /// <summary>Load the places of the climb about to start (the masks room).</summary>
        internal static void PreloadPlaces(int tier)
        {
            for (int f = 1; f <= Last; f++) if (ArenaOf(tier, f) is Arena a) Art.Preload(a.Key);
        }

        Arena arena;
        SpriteRenderer arenaGlow;
        VisualElement vignette;

        Color DrawArena(Transform room, Arena a)
        {
            arena = a;
            var go = new GameObject("place " + a.Key);
            go.transform.SetParent(room, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Art.Get(a.Key);
            r.sortingOrder = -32000;
            var size = Art.Size(r.sprite);
            float s = Mathf.Max(Design.Width / size.x, Design.Height / size.y);
            go.transform.localScale = new Vector3(s, s, 1);
            go.transform.position = Design.World(Design.Width / 2, Design.Height / 2, 5);
            arenaGlow = Fx.Image(room, Fx.Tex.Soft, Design.Width / 2, Design.Height * a.Pool, a.Glow, .1f, 1, true, -31950);
            if (arenaGlow != null)
            {
                arenaGlow.name = "place glow";
                Stretch(arenaGlow, 640, 300);
            }
            Fx.Ambient(room, a.Air, -30000);
            return a.Light;
        }

        /// <summary>The place laid under this view: big enough for the widest frame, its pool of light under the masks.</summary>
        void LayArena()
        {
            float zoom = Steered ? Wide : view.Zoom;
            var c = view.Centre;
            float focus = view is RingView ? view.Hero.y : c.y;
            float pool = view is RingView ? arena.Pool : .5f;
            // 20 px over on every side for a kick of the camera.
            float half = 360 / zoom + 20;
            float up = (focus - (c.y - half)) / pool, down = (c.y + half - focus) / (1 - pool);
            float s = Mathf.Max(Mathf.Max(up, down) / Design.Height, (1280 / zoom + 40) / Design.Width);
            backdrop.localScale = Vector3.one * s;
            backdrop.position = Design.World(c.x, focus + (.5f - pool) * Design.Height * s);
        }

        void StepArena()
        {
            if (arenaGlow == null) return;
            // Lantern light: slow, uneven, never a flash.
            float t = Time.time;
            var g = arenaGlow.color;
            g.a = .1f + .018f * Mathf.Sin(t * 1.9f) + .012f * Mathf.Sin(t * 4.3f + 1.1f);
            arenaGlow.color = g;
        }

        /// <summary>The dark edge round the whole screen, under every word and bar.</summary>
        void MakeVignette()
        {
            vignette = new ClimbVignette(Root);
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
