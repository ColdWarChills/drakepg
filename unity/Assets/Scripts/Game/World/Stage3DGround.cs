using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// Setting a screen's scene on the paper theatre stage (World/Stage3D.cs): scene parts stand as cards at the depth
    /// their parallax value says (k = 1 / depth: real perspective then gives the same slide the flat game fakes), and a
    /// part that is the ground itself (depth 1, reaching the bottom of the view) is rebuilt as a mesh: its rows below
    /// `split` lie on the ground plane, the rows above stand up as a back wall at the split's depth. At rest it shows
    /// exactly the flat picture; as the camera moves, the near ground slides past faster than the far.
    /// </summary>
    public static class Stage3DSetup
    {
        /// <summary>A fight's scene (the Thornheart's hollow), the fighters as cards.</summary>
        public static void Fight(Stage3D stage, RoomLayers layers, Func<Figure> hero, Func<Figure> foe)
        {
            if (stage == null) return;
            if (layers != null) Scene(stage, layers, Design.Width, float.NegativeInfinity);
            stage.AddFigure(hero);
            stage.AddFigure(foe);
            stage.Sway = true;
        }

        /// <summary>A room's scene (Brindlemoor): its ground pictures split at design row `split` into wall and floor.</summary>
        public static void Room(Stage3D stage, RoomLayers layers, float width, float split)
        {
            if (stage == null || layers == null) return;
            Scene(stage, layers, width, split);
            stage.Lead = true;
        }

        static void Scene(Stage3D stage, RoomLayers layers, float width, float split)
        {
            var root = stage.transform.parent;
            foreach (var (part, picture, data, home) in layers.Parts())
            {
                var depth = (float)data.Depth;
                if (picture != null && depth >= 0.99f && depth <= 1.01f && BottomOf(picture) >= 640)
                {
                    Ground(stage, root, picture, Mathf.Max(split, TopOf(picture)), width, stage.Eye.x * Design.PixelsPerUnit + Design.Width / 2);
                    continue;
                }
                // The sky (depth 0) as good as infinitely far.
                stage.AddPart(part, 1 / Mathf.Max(depth, 0.03f), home);
            }
        }

        /// <summary>A picture's rect in design px (its sprite's whole rect, whatever its mesh).</summary>
        static Rect DesignRect(SpriteRenderer r)
        {
            var s = r.sprite;
            var t = r.transform;
            var ppu = s.pixelsPerUnit;
            var size = new Vector2(s.rect.width / ppu * t.lossyScale.x, s.rect.height / ppu * t.lossyScale.y);
            var bottomLeft = (Vector2)t.position - new Vector2(s.pivot.x / ppu * t.lossyScale.x, s.pivot.y / ppu * t.lossyScale.y);
            var tl = Design.FromWorld(new Vector3(bottomLeft.x, bottomLeft.y + size.y, 0));
            return new Rect(tl.x, tl.y, size.x * Design.PixelsPerUnit, size.y * Design.PixelsPerUnit);
        }

        static float BottomOf(SpriteRenderer r) => DesignRect(r).yMax;
        static float TopOf(SpriteRenderer r) => DesignRect(r).yMin;

        /// <summary>
        /// The ground picture `r` as a bent sheet: wall above `split`, floor below; past the room's ends it carries on
        /// mirrored a little (a turned camera sees past them). The picture itself is hidden while the stage is up.
        /// </summary>
        static void Ground(Stage3D stage, Transform parent, SpriteRenderer r, float split, float width, float refX)
        {
            var rect = DesignRect(r);
            var s = r.sprite;
            var tex = s.texture;
            var uv = new Rect(s.rect.x / tex.width, s.rect.y / tex.height, s.rect.width / tex.width, s.rect.height / tex.height);
            const float ext = 320;
            var xs = new List<float>();
            var us = new List<float>();
            float U(float x)
            {
                var f = (x - rect.xMin) / rect.width;
                if (r.flipX) f = 1 - f;
                return uv.xMin + f * uv.width;
            }
            // Mirrored past a room end: the column `a` px outside shows the one `a` px inside.
            if (rect.xMin <= 1)
            {
                xs.Add(rect.xMin - ext);
                us.Add(U(rect.xMin + ext));
            }
            const int cols = 40;
            for (int i = 0; i <= cols; i++)
            {
                var x = rect.xMin + rect.width * i / cols;
                xs.Add(x);
                us.Add(U(x));
            }
            if (rect.xMax >= width - 1)
            {
                xs.Add(rect.xMax + ext);
                us.Add(U(rect.xMax - ext));
            }
            // Rows: the wall in a few, the floor in many (its depth changes fast near the camera), one exactly at the split.
            var ys = new List<float>();
            if (split > rect.yMin)
            {
                const int wallRows = 6;
                for (int i = 0; i < wallRows; i++) ys.Add(rect.yMin + (Mathf.Min(split, rect.yMax) - rect.yMin) * i / wallRows);
            }
            const int floorRows = 48;
            var from = Mathf.Clamp(split, rect.yMin, rect.yMax);
            for (int i = 0; i <= floorRows; i++) ys.Add(from + (rect.yMax - from) * i / floorRows);
            // Past the bottom, mirrored like the ends: a turned camera sees the near ground beyond the frame's edge.
            var below = new[] { 30f, 80f, 160f, 280f };
            if (rect.yMax >= 700) foreach (var e in below) ys.Add(rect.yMax + e);

            var eye = stage.EyeAt(refX);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var tris = new List<int>();
            var wallK = stage.K(split);
            foreach (var y in ys)
            {
                var k = y <= split ? wallK : stage.K(y);
                var my = y > rect.yMax ? Mathf.Max(from, 2 * rect.yMax - y) : y;
                var v = uv.yMin + (1 - (my - rect.yMin) / rect.height) * uv.height;
                for (int i = 0; i < xs.Count; i++)
                {
                    verts.Add(Stage3D.AtDepth(Design.World(xs[i], y), k, eye));
                    uvs.Add(new Vector2(us[i], v));
                    colors.Add(r.color);
                }
            }
            var w = xs.Count;
            for (int row = 0; row < ys.Count - 1; row++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = row * w + i, b = a + 1, c = a + w, d = c + 1;
                    tris.AddRange(new[] { a, c, b, b, c, d });
                }
            var mesh = new Mesh { name = "stage ground " + r.sprite.name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("stage ground " + r.sprite.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mat = new Material(Fx.AlphaMaterial) { name = "stage ground", mainTexture = tex };
            mr.sharedMaterial = mat;
            mr.sortingLayerID = r.sortingLayerID;
            mr.sortingOrder = r.sortingOrder;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            r.enabled = false;
            go.AddComponent<Stage3DOwned>().Add(mesh, mat);
        }
    }

    /// <summary>Destroys what the stage made for itself (meshes, materials) along with its object.</summary>
    public class Stage3DOwned : MonoBehaviour
    {
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        public void Add(params UnityEngine.Object[] things) => owned.AddRange(things);
        void OnDestroy()
        {
            foreach (var o in owned) if (o != null) Destroy(o);
        }
    }
}
