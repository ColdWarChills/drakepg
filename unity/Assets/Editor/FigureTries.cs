using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// Stills for the class page's figures (job 7 of the 2026-12-07 playtest plan, tries only): each class's figure as the
    /// class page makes it (CreateScreen.CardFigure), rendered alone by a camera of its own at `px` texels per design px on
    /// a plain colour. No play mode needed.
    /// </summary>
    public static class FigureTries
    {
        public static readonly Color Grey = new Color(0.5f, 0.5f, 0.5f), Cream = new Color32(246, 237, 214, 255);
        const int Layer = 31;

        static void Load()
        {
            if (!Db.Loaded) Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
        }

        /// <summary>
        /// Each class's card figure with the switch at `stance` (0 today), into dir/&lt;class&gt;_&lt;tag&gt;.png at
        /// `px` texels per design px, on grey and cream. Every picture frames the same box round the feet (`box` design
        /// px: left, right, below, above the feet), so pictures of one class line up.
        /// </summary>
        public static string Shoot(string dir, int stance, string tag, float px = 3, float scale = 0.72f)
        {
            Load();
            Directory.CreateDirectory(dir);
            var was = CreateScreen.StanceTry;
            CreateScreen.StanceTry = stance;
            var lines = new List<string>();
            var root = new GameObject("figure tries");
            try
            {
                foreach (var cls in Db.Data.Classes)
                {
                    var fig = CreateScreen.CardFigure(root.transform, cls, 640, 500, scale);
                    foreach (var (bg, name) in new[] { (Grey, "grey"), (Cream, "cream") })
                    {
                        var path = Path.Combine(dir, $"{cls.Id}_{tag}_{name}.png");
                        Render(fig.gameObject, path, px, bg, 640, 500);
                    }
                    lines.Add(cls.Id);
                    Object.DestroyImmediate(fig.gameObject);
                }
            }
            finally
            {
                CreateScreen.StanceTry = was;
                CreateScreen.FreeTries();
                Object.DestroyImmediate(root);
            }
            return "shot " + string.Join(", ", lines) + " into " + dir;
        }

        /// <summary>The box round the feet every still frames (design px): left, right, below, above.</summary>
        public static Vector4 Box = new Vector4(150, 150, 20, 230);

        /// <summary>`go`'s renderers alone, the box round feet (fx, fy) at `px` texels per design px, on `bg`.</summary>
        public static void Render(GameObject go, string path, float px, Color bg, float fx, float fy)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            var layers = renderers.Select(r => r.gameObject.layer).ToArray();
            foreach (var r in renderers) r.gameObject.layer = Layer;
            var camGo = new GameObject("tries camera");
            var cam = camGo.AddComponent<Camera>();
            int w = Mathf.RoundToInt((Box.x + Box.y) * px), h = Mathf.RoundToInt((Box.z + Box.w) * px);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            try
            {
                cam.orthographic = true;
                cam.orthographicSize = (Box.z + Box.w) / 2 / Design.PixelsPerUnit;
                cam.aspect = (float)w / h;
                var mid = Design.World(fx + (Box.y - Box.x) / 2, fy - (Box.w - Box.z) / 2);
                cam.transform.position = new Vector3(mid.x, mid.y, -10);
                cam.cullingMask = 1 << Layer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = bg;
                cam.targetTexture = rt;
                cam.Render();
                var was = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = was;
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].gameObject.layer = layers[i];
                cam.targetTexture = null;
                Object.DestroyImmediate(camGo);
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }
    }
}
