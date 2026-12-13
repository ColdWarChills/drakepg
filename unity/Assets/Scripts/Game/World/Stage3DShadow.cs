using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The paper theatre's cast shadow (World/Stage3D.cs): a twin of each of the figure's pictures (the body and the
    /// weapon behind it; the copies drawn over the hands are left out, they would double up), drawn with
    /// Fx/Stage3DShadow.shader, which lays it flat on the ground along the light, soft by how high each point is. One
    /// stencil value per figure, so its twins never darken each other where they overlap. Kept in step with the
    /// figure's own pictures every frame (pose swaps, the soft bones' bend, alpha); exists only while the stage is up.
    /// </summary>
    public class Stage3DShadow : MonoBehaviour
    {
        static Shader shader;
        static int nextRef = 1;
        static readonly int UvPerUnitId = Shader.PropertyToID("_UvPerUnit");

        Figure fig;
        Material material;
        readonly List<(SpriteRenderer from, SpriteRenderer twin)> twins = new List<(SpriteRenderer, SpriteRenderer)>();
        MaterialPropertyBlock block;

        public static Stage3DShadow For(Figure f)
        {
            if (f == null) return null;
            var s = f.GetComponent<Stage3DShadow>();
            if (s != null) return s;
            if (shader == null) shader = Resources.Load<Shader>("Fx/Stage3DShadow");
            if (shader == null || !shader.isSupported) return null;
            s = f.gameObject.AddComponent<Stage3DShadow>();
            s.fig = f;
            s.material = new Material(shader) { name = "Stage3D shadow" };
            // 1..250, never 0 (the cleared stencil): a figure's twins share it.
            s.material.SetFloat("_StencilRef", nextRef);
            nextRef = nextRef % 250 + 1;
            s.block = new MaterialPropertyBlock();
            return s;
        }

        static bool Casts(SpriteRenderer r) =>
            r != null && r.name != "shadow" && !r.name.EndsWith(" grip") && r.name != "fist" && r.name != "fingers";

        /// <summary>Match the figure's pictures (called while the stage draws, after every LateUpdate).</summary>
        public void Sync()
        {
            if (fig == null) return;
            // New pictures (a pose's body) get their twin.
            foreach (var r in fig.Renderers)
            {
                if (!Casts(r) || twins.Exists(t => t.from == r)) continue;
                var go = new GameObject("cast shadow");
                go.transform.SetParent(r.transform.parent, false);
                var tw = go.AddComponent<SpriteRenderer>();
                tw.sharedMaterial = material;
                // Inside the figure's sorting group, under everything of it.
                tw.sortingOrder = -5;
                twins.Add((r, tw));
            }
            foreach (var (from, tw) in twins)
            {
                if (tw == null) continue;
                var on = from != null && from.enabled && from.gameObject.activeInHierarchy && from.sprite != null;
                tw.enabled = on;
                if (!on) continue;
                var t = tw.transform;
                var ft = from.transform;
                t.localPosition = ft.localPosition;
                t.localRotation = ft.localRotation;
                t.localScale = ft.localScale;
                tw.sprite = from.sprite;
                tw.flipX = from.flipX;
                tw.flipY = from.flipY;
                tw.color = new Color(1, 1, 1, from.color.a);
                // The soft bones' bend (and anything else in the picture's block) carries over.
                from.GetPropertyBlock(block);
                var sp = from.sprite;
                var worldH = Mathf.Max(0.001f, sp.bounds.size.y * Mathf.Abs(ft.lossyScale.y));
                block.SetFloat(UvPerUnitId, sp.rect.height / sp.texture.height / worldH);
                tw.SetPropertyBlock(block);
            }
        }

        void OnDestroy()
        {
            foreach (var (_, tw) in twins) if (tw != null) Destroy(tw.gameObject);
            if (material != null) Destroy(material);
        }
    }
}
