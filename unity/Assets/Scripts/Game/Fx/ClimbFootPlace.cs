using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg
{
    /// <summary>
    /// The place on the cream title: the Spire's foot (its two picture layers, the far hills and the town with the tower) put
    /// together once a session into one picture, the tower moved to the right, the town fading into the forest on the left and
    /// the square carried on to the bottom.
    /// </summary>
    internal static class ClimbFootPlace
    {
        const int PlaceW = 1920, PlaceH = 1080;
        // Where the town picture (1280 x 720 at 1x) goes: its scale and its top-left in design px.
        const float TownScale = .8f, TownX = 614, TownY = -117;
        // The far hills: full width, lifted so their forest stands behind the town's wall.
        const float FarY = -270;
        // The row of the town picture (1x) where the square starts, and the town's own left edge, faded into the forest.
        const float SquareTop = 580, FadeFrom = 0, FadeTo = 110;
        static Sprite placeSprite;
        static Task<Color32[]> placeJob;

        /// <summary>Starts putting it together on a worker.</summary>
        public static void Start()
        {
            if (placeSprite != null || placeJob != null) return;
            var town = Art.Get("scene_spire_foot_town");
            var far = Art.Get("scene_spire_foot_far");
            if (town == null || far == null) return;
            var (tp, tw, th, tr) = Pixels(town);
            var (fp, fw, fh, fr) = Pixels(far);
            placeJob = Task.Run(() => Compose(tp, tw, th, tr, fp, fw, fh, fr));
        }

        /// <summary>Still being put together.</summary>
        public static bool Busy => placeJob != null;

        /// <summary>The place's picture once it is ready (one frame after the job ends).</summary>
        public static Sprite Picture()
        {
            if (placeSprite != null) return placeSprite;
            if (placeJob == null || !placeJob.IsCompleted) return null;
            var job = placeJob;
            placeJob = null;
            if (job.IsFaulted) { Debug.LogWarning("Title: the place failed: " + job.Exception?.GetBaseException().Message); return null; }
            var tex = new Texture2D(PlaceW, PlaceH, TextureFormat.RGBA32, false)
            { name = "title place", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(job.Result);
            tex.Apply(false, true);
            placeSprite = Sprite.Create(tex, new Rect(0, 0, PlaceW, PlaceH), new Vector2(.5f, .5f), PlaceW / (Design.Width / Design.PixelsPerUnit), 0, SpriteMeshType.FullRect);
            placeSprite.hideFlags = HideFlags.DontSave;
            return placeSprite;
        }

        /// <summary>A picture's pixels at half its texture's size (the art is not readable): the copy, its size, its rect.</summary>
        static (Color32[] px, int w, int h, Rect rect) Pixels(Sprite s)
        {
            var src = s.texture;
            int w = src.width / 2, h = src.height / 2;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var before = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply(false);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);
            var px = tex.GetPixels32();
            Object.Destroy(tex);
            var r = s.textureRect;
            return (px, w, h, new Rect(r.x * .5f, r.y * .5f, r.width * .5f, r.height * .5f));
        }

        static Color Sample(Color32[] px, int w, int h, Rect r, float x1, float y1)
        {
            // x1, y1: the picture's 1x design px (1280 x 720, y down).
            float fx = r.x + x1 / 1280f * r.width - .5f, fy = r.y + (1 - y1 / 720f) * r.height - .5f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, w - 2), y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, h - 2);
            float tx = Mathf.Clamp01(fx - x0), ty = Mathf.Clamp01(fy - y0);
            Color a = px[y0 * w + x0], b = px[y0 * w + x0 + 1], c = px[(y0 + 1) * w + x0], d = px[(y0 + 1) * w + x0 + 1];
            return Color.Lerp(Color.Lerp(a, b, tx), Color.Lerp(c, d, tx), ty);
        }

        // Where the square's first row lands on the screen.
        const float SquareFoot = SquareTop * TownScale + TownY;

        static Color32[] Compose(Color32[] town, int tw, int th, Rect tr, Color32[] far, int fw, int fh, Rect fr)
        {
            var outPx = new Color32[PlaceW * PlaceH];
            float k = Design.Width / (float)PlaceW;
            for (int py = 0; py < PlaceH; py++)
            {
                float Y = (PlaceH - 1 - py + .5f) * k;
                for (int px = 0; px < PlaceW; px++)
                {
                    float X = (px + .5f) * k;
                    float ix = (X - TownX) / TownScale, iy = (Y - TownY) / TownScale;
                    Color c;
                    if (iy >= SquareTop)
                    {
                        // The square: its own rows drawn out in depth to the bottom of the screen, nearer stones
                        // bigger, the full width of the picture (never mirrored, so no seam shows on paper).
                        float depth = Mathf.Clamp01((Y - SquareFoot) / (Design.Height - SquareFoot));
                        float row = SquareTop + 139 * Mathf.Pow(depth, .8f);
                        float zoom = Mathf.Lerp(1, .62f, depth);
                        c = Sample(town, tw, th, tr, Mathf.Clamp(640 + (X - 640) * zoom, 0, 1279), row);
                        c.a = 1;
                    }
                    else
                    {
                        c = Sample(far, fw, fh, fr, Mathf.Clamp(X, 0, 1279), Mathf.Clamp(Y - FarY, 0, 719));
                        c.a = 1;
                        if (ix >= 0 && ix < 1280 && iy >= 0)
                        {
                            var t = Sample(town, tw, th, tr, ix, iy);
                            float fade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FadeFrom, FadeTo, ix));
                            float a = t.a * fade;
                            c = new Color(Mathf.Lerp(c.r, t.r, a), Mathf.Lerp(c.g, t.g, a), Mathf.Lerp(c.b, t.b, a), 1);
                        }
                    }
                    outPx[py * PlaceW + px] = c;
                }
            }
            return outPx;
        }
    }
}
