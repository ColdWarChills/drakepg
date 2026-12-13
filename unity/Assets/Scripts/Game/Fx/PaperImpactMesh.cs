using System;
using System.Collections.Generic;
using UnityEngine;
using Vec = System.Numerics.Vector3;

namespace Drakepg
{
    // One dynamic mesh per paper foe, made with it (BlockEffects.MakeFoe) and shared between its recoils and finish.
    // The original SpriteRenderer keeps its damage, bone properties and status effects.
    //
    // A recoil (Tap) draws the picture where the monster draws it now (its place, lean, squash and breath: the same soft
    // bones, Bend.At, as the body's shader) and moves it only by the fold, so things stuck in it can stay on their printed
    // spot (Shift) and the swap in and out of the body doesn't jump: the fold eases back to flat before the body returns.
    // The finish (Crush) starts from that pose and turns into the folding sheet thrown to the floor within a tenth of a second.
    // Runs after Bend's LateUpdate so both read this frame's bones.
    [DefaultExecutionOrder(100)]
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

        // The recoil's grid: fine enough rows for the soft bones (Bend blends by height), a few columns for the loose
        // parts' sway; with the two recoil folds it stays inside PressFold's pool.
        const int TapCols = 4, TapRows = 14;
        // The recoil's fold eases back to flat over its last stretch; the finish leaves the monster's pose this fast.
        const float TapLife = .42f, EaseFrom = .30f, Rise = .05f, Leave = .1f;
        // A crease reads as an outline (softened) once its flap is folded back past about 90 degrees.
        const float RimFrom = 1.4f, RimTo = 1.75f;

        readonly List<Vector3> pos = new List<Vector3>(1024);
        readonly List<Vector2> uv = new List<Vector2>(1024), face = new List<Vector2>(1024);
        readonly List<Vector4> edges = new List<Vector4>(1024), rims = new List<Vector4>(1024);
        readonly List<int> indices = new List<int>(1024);
        readonly List<int> order = new List<int>(PressFold.MaxPolygons);
        readonly float[] depth = new float[PressFold.MaxPolygons];
        Comparison<int> byDepth;
        MaterialPropertyBlock block;
        Mesh mesh;
        MeshRenderer display;
        SpriteRenderer original;
        Transform art;
        Bend bend;
        PressFold paper;
        Rect sheetUv, rect;
        Vector2 pivot, center;
        float ppu, width, height, elapsed, floor, drift, speed, flash, weight, weightAtCrush;
        // tapping: a recoil runs (from its Tap until it has eased out; display.enabled turns on only at the next draw).
        bool fold, struckGround, tapping;
        Action<float,float> land;
        float Offset => Mathf.Min(drift, height * .38f);

        /// <summary>After each recoil frame is drawn (the stuck things are placed on it).</summary>
        public Action Drawn;

        public static PaperImpactMesh Make(Transform world, Figure fig)
        {
            var body = fig.Body;
            var sprite = body.sprite;
            var go = new GameObject("Paper impact");
            go.transform.SetParent(world, false);
            var view = go.AddComponent<PaperImpactMesh>();
            view.original = body;
            view.art = fig.ArtRoot;
            view.bend = fig.Bend;
            view.block = new MaterialPropertyBlock();
            view.mesh = new Mesh { name = "Creased stock" };
            view.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = view.mesh;
            view.display = go.AddComponent<MeshRenderer>();
            view.display.sharedMaterial = stock;
            view.display.sortingLayerID = body.sortingLayerID;
            view.display.sortingOrder = fig.Order + 4;
            view.display.enabled = false;
            var tex = sprite.texture;
            view.rect = sprite.rect;
            view.pivot = sprite.pivot;
            view.ppu = sprite.pixelsPerUnit;
            view.sheetUv = new Rect(view.rect.x / tex.width, view.rect.y / tex.height, view.rect.width / tex.width, view.rect.height / tex.height);
            view.width = view.rect.width / view.rect.height;
            // The sheet's rect is its outline for the floor (a monster's body is Bend's grid of quads, not a silhouette).
            view.paper = new PressFold(view.width);
            view.enabled = false;
            return view;
        }

        // The fold's life in its own time, and how fast it runs: a chain's quick fold, a stop's last.
        const float FoldLife = 1.22f, QuickSpeed = 1.45f, SlowSpeed = 1.08f;

        /// <summary>Game seconds a fold lasts, from the crush until it is gone.</summary>
        public static float Seconds(bool quick) => FoldLife / (quick ? QuickSpeed : SlowSpeed);

        public float ShadowX => center.x + paper.X * Offset;

        bool Mirrored => original.transform.lossyScale.x < 0;

        /// <summary>A recoil is on screen (the body hidden behind the mesh).</summary>
        public bool Showing => display != null && display.enabled && !fold;

        public void Tap(float strength, float tilt)
        {
            if (fold || original == null) return;
            // From flat: the last recoil has eased out, and its spring's leftovers would jump in.
            if (!tapping) { paper.Rest(); weight = 1; }
            tapping = true;
            paper.Tap(strength, tilt);
            elapsed = 0;
            speed = 1;
            flash = strength;
            enabled = true;
        }

        public void Crush(float ground, bool quick, Action<float,float> contact)
        {
            if (fold) return;
            if (!tapping) { paper.Rest(); weight = 0; }
            Anchor();
            weightAtCrush = weight;
            fold = true;
            land = contact;
            paper.Crush();
            // The new arrival can walk in while its predecessor settles behind it.
            speed = quick ? QuickSpeed : SlowSpeed;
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
                if (elapsed >= TapLife)
                {
                    weight = 0;
                    tapping = false;
                    original.forceRenderingOff = false;
                    display.enabled = enabled = false;
                    Drawn?.Invoke();
                    return;
                }
                weight = Mathf.Min(Mathf.Min(1, weight + dt / Rise), 1 - Mathf.SmoothStep(0, 1, (elapsed - EaseFrom) / (TapLife - EaseFrom)));
            }
            if (fold && elapsed >= FoldLife) { Destroy(gameObject); return; }
            float since = fold ? paper.FinalContact : paper.FirstContact;
            while (paper.Time - since + .00001f < elapsed) paper.Tick();
            if (fold && !struckGround && paper.LandingTime >= 0)
            {
                struckGround = true;
                land(center.x + paper.X * Offset, height);
            }
            Draw();
            if (!fold) Drawn?.Invoke();
        }

        // Body-local point of a sheet point (U across the screen, V up), and the figure-space (art) point.
        Vector2 Local(float u, float v)
        {
            float tu = Mirrored ? 1 - u : u;
            return new Vector2((tu * rect.width - pivot.x) / ppu, (v * rect.height - pivot.y) / ppu);
        }

        Vector2 ArtOf(Vector2 local)
        {
            var bt = original.transform;
            return new Vector2(local.x * bt.localScale.x + bt.localPosition.x, local.y * bt.localScale.y + bt.localPosition.y);
        }

        // Where the body draws a sheet point now (world): through the soft bones when it has them, as its shader does.
        Vector3 Posed(float u, float v)
        {
            var local = Local(u, v);
            if (bend == null || art == null) return original.transform.TransformPoint(local);
            var q = bend.At(ArtOf(local), out _);
            return art.TransformPoint(new Vector3(q.x, q.y, 0));
        }

        // The sheet's height on screen now, in world units (squash and breath included).
        float SheetWorld => rect.height / ppu * Mathf.Abs(original.transform.lossyScale.y);

        // How far the recoil has moved a sheet point (sheet heights, screen axes), the sheet's own drift included.
        Vector2 Moved(float u, float v, Vec p) =>
            new Vector2(p.X - (u - .5f) * width - .65f * paper.X, p.Y - v);

        /// <summary>
        /// How far the recoil moves a point of the picture (figure space, as Bend.At takes it) on screen now, in world
        /// units; zero while no recoil shows. Stuck things add it to where the body draws their spot.
        /// </summary>
        public Vector2 Shift(Vector2 artPoint)
        {
            if (!Showing || weight <= 0) return Vector2.zero;
            var bt = original.transform;
            float lx = (artPoint.x - bt.localPosition.x) / bt.localScale.x, ly = (artPoint.y - bt.localPosition.y) / bt.localScale.y;
            float tu = (lx * ppu + pivot.x) / rect.width, v = (ly * ppu + pivot.y) / rect.height;
            float u = Mirrored ? 1 - tu : tu;
            var p = paper.Moved(new Vec((u - .5f) * width, v - .5f, 0));
            return Moved(u, v, p) * (SheetWorld * weight);
        }

        void Draw()
        {
            if (fold) paper.Rebuild();
            else paper.Rebuild(TapCols, TapRows);
            var t = paper.Triangles;
            float scale = height / Design.PixelsPerUnit;
            float sheet = SheetWorld;
            bool mirrored = Mirrored;
            // The finish's thrown sheet, and how far it has left the monster's pose.
            var origin = new Vector2(center.x, floor);
            var throwAt = Design.World(origin.x + paper.X * (Offset - height), origin.y, 1);
            float leave = fold ? Mathf.SmoothStep(0, 1, elapsed / Leave) : 0;
            float w = fold ? weightAtCrush : weight;
            // Back to front, flap by flap (a stable order for flaps at one depth).
            order.Clear();
            for (int k = 0; k < paper.Polygons; k++)
            {
                float z = 0;
                int n = paper.TriangleCount(k);
                for (int i = 0; i < n; i++) z += t[paper.TriangleStart(k) + i].Point.Z;
                depth[k] = n > 0 ? z / n : 0;
                order.Add(k);
            }
            // (Larger Z is nearer the camera; the depth buffer settles the overlaps an average gets wrong.)
            order.Sort(byDepth ??= (a, b) => depth[a] != depth[b] ? depth[a].CompareTo(depth[b]) : a.CompareTo(b));
            pos.Clear(); uv.Clear(); face.Clear(); edges.Clear(); rims.Clear(); indices.Clear();
            foreach (int k in order)
            {
                var rim = new Vector4(RimOf(k, 0), RimOf(k, 1), RimOf(k, 2), RimOf(k, 3));
                int start = paper.TriangleStart(k), end = start + paper.TriangleCount(k);
                for (int i = start; i < end; i += 3)
                {
                    Vec normal = Vec.Cross(t[i+1].Point - t[i].Point, t[i+2].Point - t[i].Point);
                    normal = normal.LengthSquared() < 1e-12f ? Vec.UnitZ : Vec.Normalize(normal);
                    float lit = Vec.Dot(normal.Z < 0 ? -normal : normal, new Vec(-.48f, .58f, .65f));
                    // Flat paper is lit 1, as the body: the recoil's light eases in and out with its fold.
                    float light = Mathf.Lerp(1, .68f + .48f * lit, fold ? Mathf.Lerp(w, 1, leave) : w);
                    for (int j = 0; j < 3; j++)
                    {
                        var c = t[i+j]; var p = c.Point;
                        Vector3 world;
                        // The depth (z) orders overlapping flaps per pixel, as before.
                        if (fold && leave >= 1) world = throwAt + new Vector3(p.X * scale, p.Y * scale, -p.Z * .36f);
                        else
                        {
                            var shift = Moved(c.U, c.V, p) * (sheet * w);
                            var posed = Posed(c.U, c.V) + new Vector3(shift.x, shift.y, 0);
                            posed.z = 1 - p.Z * .36f;
                            world = !fold ? posed : Vector3.Lerp(posed, throwAt + new Vector3(p.X * scale, p.Y * scale, -p.Z * .36f), leave);
                        }
                        pos.Add(transform.InverseTransformPoint(world));
                        uv.Add(new Vector2(sheetUv.x + (mirrored ? 1-c.U : c.U) * sheetUv.width, sheetUv.y + c.V * sheetUv.height));
                        face.Add(new Vector2(light, normal.Z));
                        edges.Add(new Vector4(c.Edge.X, c.Edge.Y, c.Edge.Z, c.Edge.W));
                        rims.Add(rim);
                        indices.Add(pos.Count - 1);
                    }
                }
            }
            mesh.Clear(false);
            mesh.SetVertices(pos); mesh.SetUVs(0, uv); mesh.SetUVs(1, face); mesh.SetUVs(2, edges); mesh.SetUVs(3, rims);
            mesh.SetTriangles(indices, 0);
            original.GetPropertyBlock(block);
            block.SetTexture(Main, original.sprite.texture);
            float accent = !fold ? Mathf.Clamp01(1-elapsed/.045f) * flash : 0;
            block.SetColor(Light, Color.Lerp(original.color, new Color(1.7f,1.42f,1.12f), accent));
            block.SetFloat(Opacity, fold ? 1 - Mathf.SmoothStep(0, 1, (elapsed-1.03f)/.19f) : 1);
            display.SetPropertyBlock(block);
            original.forceRenderingOff = true;
            display.enabled = true;
        }

        float RimOf(int k, int slot)
        {
            int f = paper.SlotFold(k, slot);
            return f < 0 ? 0 : Mathf.SmoothStep(0, 1, (Mathf.Abs(paper.Angle(f)) - RimFrom) / (RimTo - RimFrom));
        }

        void OnDestroy()
        {
            if (original != null) original.forceRenderingOff = false;
            if (mesh != null) Destroy(mesh);
        }
    }
}
