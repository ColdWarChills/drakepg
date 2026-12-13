using System;
using System.Collections.Generic;
using UnityEngine;
using Vec = System.Numerics.Vector3;

namespace Drakepg
{
    // One dynamic mesh per paper foe, shared between its recoils and finish.
    // The original SpriteRenderer keeps its damage, bone properties and status effects.
    internal sealed class PaperImpactMesh : MonoBehaviour
    {
        static readonly int Main = Shader.PropertyToID("_MainTex"), Light = Shader.PropertyToID("_StockLight"),
            Opacity = Shader.PropertyToID("_StockOpacity");
        static Material stock;
        internal static bool Available
        {
            get
            {
                if (stock == null)
                {
                    var shader = Resources.Load<Shader>("Fx/BlockStock");
                    if (shader == null || !shader.isSupported) return false;
                    stock = new Material(shader) { name = "Folded card" };
                }
                return true;
            }
        }

        readonly List<Vector3> pos = new List<Vector3>(768);
        readonly List<Vector2> uv = new List<Vector2>(768), face = new List<Vector2>(768);
        readonly List<int> indices = new List<int>(768);
        MaterialPropertyBlock block;
        Mesh mesh;
        MeshRenderer display;
        SpriteRenderer original;
        PressFold paper;
        Rect print;
        Vector2 center;
        float width, height, elapsed, floor, drift, speed, flash;
        bool mirrored, fold, struckGround;
        Action<float,float> land;
        float Offset => Mathf.Min(drift, height * .38f);

        public static PaperImpactMesh Make(Transform world, Figure fig)
        {
            var body = fig.Body;
            var sprite = body.sprite;
            var go = new GameObject("Paper impact");
            go.transform.SetParent(world, false);
            var view = go.AddComponent<PaperImpactMesh>();
            view.original = body;
            view.block = new MaterialPropertyBlock();
            view.mesh = new Mesh { name = "Creased stock" };
            view.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = view.mesh;
            view.display = go.AddComponent<MeshRenderer>();
            view.display.sharedMaterial = stock;
            view.display.sortingLayerID = body.sortingLayerID;
            view.display.sortingOrder = fig.Order + 4;
            view.display.enabled = false;
            var rect = sprite.rect;
            var tex = sprite.texture;
            view.print = new Rect(rect.x / tex.width, rect.y / tex.height, rect.width / tex.width, rect.height / tex.height);
            view.mirrored = body.transform.lossyScale.x < 0;
            view.width = rect.width / rect.height;
            view.paper = new PressFold(view.width, Support(sprite, view.mirrored));
            view.enabled = false;
            return view;
        }

        // Use the sprite silhouette when the importer supplies it. With a full rect, PressFold samples the sheet perimeter.
        static Vec[] Support(Sprite s, bool flip)
        {
            var v = s.vertices;
            if (v.Length <= 4) return null;
            int count = Mathf.Min(v.Length, 64);
            var edge = new Vec[count];
            for (int j = 0; j < count; j++)
            {
                Vector2 p = (v[j * v.Length / count] - (Vector2)s.bounds.center) / s.bounds.size.y;
                edge[j] = new Vec(flip ? -p.x : p.x, p.y, 0);
            }
            return edge;
        }

        public float ShadowX => center.x + paper.X * Offset;

        public void Tap(float strength, float tilt)
        {
            if (fold || original == null) return;
            paper.Tap(strength, tilt);
            elapsed = 0;
            speed = 1;
            flash = strength;
            enabled = true;
        }

        public void Crush(float ground, bool quick, Action<float,float> contact)
        {
            if (fold) return;
            Anchor();
            fold = true;
            land = contact;
            paper.Crush();
            // The new arrival can walk in while its predecessor settles behind it.
            speed = quick ? 1.45f : 1.08f;
            elapsed = 0;
            floor = ground;
            drift = Mathf.Max(0, Design.Width - center.x - height * .32f);
            display.sortingOrder = Design.Depth(ground) - 2;
            enabled = true;
            Draw();
        }

        void Anchor()
        {
            var bounds = original.bounds;
            center = Design.FromWorld(bounds.center);
            height = bounds.size.y * Design.PixelsPerUnit;
        }

        void LateUpdate()
        {
            if (original == null) { Destroy(gameObject); return; }
            float dt = Time.deltaTime * Anim.Speed * Anim.TimeScale * speed;
            if (dt <= 0) return;
            elapsed += dt;
            if (!fold)
            {
                if (elapsed >= .42f)
                {
                    original.forceRenderingOff = false;
                    display.enabled = enabled = false;
                    return;
                }
                Anchor();
            }
            if (fold && elapsed >= 1.22f) { Destroy(gameObject); return; }
            float since = fold ? paper.FinalContact : paper.FirstContact;
            while (paper.Time - since + .00001f < elapsed) paper.Tick();
            if (fold && !struckGround && paper.LandingTime >= 0)
            {
                struckGround = true;
                land(center.x + paper.X * Offset, height);
            }
            Draw();
        }

        void Draw()
        {
            paper.Rebuild();
            var t = paper.Triangles;
            float scale = height / Design.PixelsPerUnit;
            var origin = new Vector2(center.x, fold ? floor : center.y + height * .5f);
            float slide = fold ? Offset - height : -height * .65f;
            // Keep the stack behind the z=0 sprite layers. A short depth range orders overlapping flaps.
            transform.position = Design.World(origin.x + paper.X * slide, origin.y, 1);
            pos.Clear(); uv.Clear(); face.Clear(); indices.Clear();
            for (int i = 0; i < t.Count; i += 3)
            {
                Vec normal = Vec.Cross(t[i+1].Point - t[i].Point, t[i+2].Point - t[i].Point);
                normal = normal.LengthSquared() < 1e-12f ? Vec.UnitZ : Vec.Normalize(normal);
                float lit = Vec.Dot(normal.Z < 0 ? -normal : normal, new Vec(-.48f, .58f, .65f));
                for (int j = 0; j < 3; j++)
                {
                    var c = t[i+j]; var p = c.Point;
                    pos.Add(new Vector3(p.X * scale, p.Y * scale, -p.Z * .36f));
                    uv.Add(new Vector2(print.x + (mirrored ? 1-c.U : c.U) * print.width, print.y + c.V * print.height));
                    face.Add(new Vector2(.68f + .48f * lit, normal.Z));
                    indices.Add(i+j);
                }
            }
            mesh.Clear(false); mesh.SetVertices(pos); mesh.SetUVs(0, uv); mesh.SetUVs(1, face); mesh.SetTriangles(indices, 0);
            original.GetPropertyBlock(block);
            block.SetTexture(Main, original.sprite.texture);
            float accent = !fold ? Mathf.Clamp01(1-elapsed/.045f) * flash : 0;
            block.SetColor(Light, Color.Lerp(original.color, new Color(1.7f,1.42f,1.12f), accent));
            block.SetFloat(Opacity, fold ? 1 - Mathf.SmoothStep(0, 1, (elapsed-1.03f)/.19f) : 1);
            display.SetPropertyBlock(block);
            original.forceRenderingOff = true;
            display.enabled = true;
        }

        void OnDestroy()
        {
            if (original != null) original.forceRenderingOff = false;
            if (mesh != null) Destroy(mesh);
        }
    }
}