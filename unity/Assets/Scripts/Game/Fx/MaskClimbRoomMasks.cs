using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using static Drakepg.ClimbMask;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // The masks in the room: each on its stone stand at its own spot and depth, or floating over its drum in the row when
    // worn. A mask not won yet is a pencil drawing on its stand; a worn mask's stand keeps a faint drawing of it. Wearing
    // sends the mask flying from its stand to its place in the row with a trail of its colour; taking it off sends it back;
    // a drag carries it by hand. The rules' state
    // changes at the click; the flight only follows it (a second click mid-flight turns it round from where it is).
    public sealed partial class MaskClimbRoom
    {
        sealed class Stand
        {
            public int Kind;
            public Vector2 Feet;
            public float Scale;
            public SpriteRenderer Shade, Line;
            public float Hover, Shown;
            // Where its mask rests: over the stand, or on the sign of its house in the town.
            public Vector2 Top;
            public float Side;
        }

        sealed class Mask
        {
            public int Kind;
            public Transform Root;
            public SpriteRenderer Rim, Face;
            public Vector2 At, From, target;
            public float Size, SizeFrom, Fly = 1, FlyTime = .5f, Shown, Pop, PopSpeed, Phase, Ink = 1, TrailLeft;
            public bool Arriving;
        }

        // Each mask's stand (feet in design px). The three starters stand in a loose group left of the row, the three won
        // from the climbs near the tower. Kept free for later: more stands front left (about 120,690 and 470,690), front
        // right (1200,690) and back middle (480,460); the open front middle (560-800, 560-720) for two things not designed yet.
        static readonly Vector2[] PaperFeet =
        {
            new Vector2(332, 452), new Vector2(150, 522), new Vector2(286, 642),
            new Vector2(940, 480), new Vector2(1112, 562), new Vector2(962, 662),
            // Stone and Shell, the two that guard, stand together back and front of middle; Ram front right; Fang front left.
            new Vector2(420, 470), new Vector2(470, 690), new Vector2(1200, 690), new Vector2(120, 690),
        };

        readonly Stand[] stands = new Stand[Kinds];
        readonly Mask[] figs = new Mask[Kinds];
        static Sprite[] lineSprites;
        static Task<Color32[][]> lineJob;
        const int LineSide = 256;
        // The row: the floor under its middle, its three places and the masks' size, as the all-around fight draws them.
        Vector2 rowFeet;
        float wornSide;
        Vector2[] wornAt;
        float maskClock;
        readonly List<(SpriteRenderer r, float age)> trail = new List<(SpriteRenderer, float)>();

        static float ScaleAt(float feetY) => .9f + (feetY - WallFoot) / 375f * .45f;

        void MakeStands()
        {
            // The pencil drawings are the cream room's: on a house's sign they read as scratches.
            if (!Town) StartLines();
            for (int k = 0; k < Kinds; k++)
            {
                var s = stands[k] = new Stand { Kind = k, Feet = StandFeet(k), Scale = ScaleAt(StandFeet(k).y) };
                int depth = Design.Depth(s.Feet.y);
                s.Top = Town ? TownHouse.SignAt(k) : s.Feet + new Vector2(0, -(PlinthH + 34) * s.Scale);
                s.Side = Town ? HungSide : 60 * s.Scale;
                if (!Town) MakePlinth(s, depth);
                // The pencil drawing of the mask on its stand (a mask not won yet, or one being worn).
                var lg = new GameObject("stand drawing " + Names[k]);
                lg.transform.SetParent(World, false);
                var l = lg.AddComponent<SpriteRenderer>();
                l.sharedMaterial = Fx.AlphaMaterial;
                l.sortingOrder = depth + 8;
                l.color = Color.clear;
                l.enabled = !Town;
                lg.transform.position = Design.World(s.Top.x, s.Top.y);
                s.Line = l;
                var m = figs[k] = new Mask { Kind = k, Phase = k * 1.37f };
                m.Root = new GameObject("room mask " + Names[k]).transform;
                m.Root.SetParent(World, false);
                m.Rim = Part(m.Root, Fx.FillMaterial);
                m.Face = Part(m.Root, Fx.AlphaMaterial);
                m.At = m.target = Home(k);
                m.Size = SideOf(k);
            }
        }

        // A mask on its house's sign, in design px.
        const float HungSide = 33;

        /// <summary>The plinth and its shadow are part of the paper place: painted in with it, in the climb's ink.</summary>
        void MakePlinth(Stand s, int depth)
        {
            var shade = Fx.Image(stage, Fx.Tex.Soft, s.Feet.x, s.Feet.y - 2, 0x000000, .55f, 1, false, -31500 + depth / 8);
            shade.sortingLayerID = PlaceLayer;
            Stretch(shade, 110 * s.Scale, 26 * s.Scale);
            s.Shade = shade;
            var go = new GameObject("stand " + Names[s.Kind]);
            go.transform.SetParent(stage, false);
            var p = go.AddComponent<SpriteRenderer>();
            p.sprite = Plinth();
            p.sortingLayerID = PlaceLayer;
            p.sortingOrder = -31000 + depth / 8;
            go.transform.position = Design.World(s.Feet.x, s.Feet.y);
            go.transform.localScale = new Vector3(s.Scale, s.Scale, 1);
        }

        static SpriteRenderer Part(Transform parent, Material material)
        {
            var go = new GameObject("mask part");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = material;
            r.color = Color.clear;
            return r;
        }

        static void Stretch(SpriteRenderer r, float w, float h)
        {
            if (r == null || r.sprite == null) return;
            var size = r.sprite.bounds.size * Design.PixelsPerUnit;
            r.transform.localScale = new Vector3(w / Mathf.Max(1, size.x), h / Mathf.Max(1, size.y), 1);
        }

        Vector2 Home(int kind) => SlotOf(kind) is int s && s >= 0 ? wornAt[s] : stands[kind].Top;
        float SideOf(int kind) => SlotOf(kind) >= 0 ? wornSide : stands[kind].Side;

        /// <summary>Send every mask whose home moved on its way from where it is now (`also`: that one as well, a mask let go
        /// from a drag).</summary>
        void Retarget(int also = -1)
        {
            for (int k = 0; k < Kinds; k++)
            {
                var m = figs[k];
                if (m == null) continue;
                var home = Home(k);
                if (k != also && (home - Target(m)).sqrMagnitude < 1) continue;
                m.From = m.At;
                m.SizeFrom = m.Size;
                m.Fly = 0;
                float d = (home - m.At).magnitude;
                m.FlyTime = Mathf.Lerp(.32f, .55f, Mathf.InverseLerp(40, 700, d));
                m.TrailLeft = 0;
                m.target = home;
            }
        }

        static Vector2 Target(Mask m) => m.target;

        void StepMasks(float dt)
        {
            maskClock += dt;
            FinishLines();
            for (int k = 0; k < Kinds; k++)
            {
                var m = figs[k];
                var s = stands[k];
                if (m == null) continue;
                // The city turns a little as he looks round, and the signs with it.
                if (Town) m.target = Home(k);
                var pic = MaskClimbScreen.MaskPicture(k);
                if (pic != null && m.Face.sprite != pic)
                {
                    m.Rim.sprite = m.Face.sprite = pic;
                    Fx.BindTexture(m.Rim);
                    Fx.BindTexture(m.Face);
                }
                if (lineSprites != null && lineSprites[k] != null && s.Line.sprite != lineSprites[k])
                {
                    s.Line.sprite = lineSprites[k];
                    Fx.BindTexture(s.Line);
                }
                bool owned = P.Owns(k), on = SlotOf(k) >= 0;
                // Seen once its patch of paint is down.
                float due = on ? RowDue : StandDue(k);
                s.Shown = Mathf.MoveTowards(s.Shown, brushed && clock >= due ? 1 : 0, dt * 3);
                if (!on && owned && ClimbStore.IsNew(k) && !m.Arriving && brushed && clock >= due + .35f) Arrive(m);
                // Bought at the end of a climb and worn at once: its house still wakes.
                else if (Town && on && ClimbStore.IsNew(k) && brushed && clock >= due + .35f) ClimbStore.MarkSeen(k);
                if (m.Arriving)
                {
                    m.Ink = Mathf.MoveTowards(m.Ink, 1, dt / 1.1f);
                    if (m.Ink >= 1) m.Arriving = false;
                }
                // The stand: hover lifts its mask and darkens the ground under it.
                bool hot = hover == k || shown == k;
                s.Hover = Mathf.MoveTowards(s.Hover, hot ? 1 : 0, dt * 7);
                if (s.Shade != null) s.Shade.color = new Color(0, 0, 0, .55f + .3f * s.Hover);
                float drawing = !owned ? .78f : on ? .42f : m.Arriving ? .78f * (1 - m.Ink) : 0;
                Color lineInk = !owned || m.Arriving ? Color.Lerp(inkNow.Ink, new Color(.27f, .25f, .24f), .4f) : ClimbSkin.Of(k);
                // In the town it hangs on the ruin once that is out of the dark.
                s.Line.color = new Color(lineInk.r, lineInk.g, lineInk.b, drawing * s.Shown * (!Town ? 1 : on ? houses[k].Seen : 0));
                float ls = s.Side * (1 + .06f * s.Hover) / Design.PixelsPerUnit;
                s.Line.transform.localScale = new Vector3(ls, ls, 1);
                s.Line.transform.position = Design.World(s.Top.x, s.Top.y - 5 * s.Hover);
                // The mask itself.
                if (dragKind == k)
                {
                    // Carried by hand: it follows the pointer, a little bigger.
                    m.At = Vector2.Lerp(m.At, dragAt, 1 - Mathf.Exp(-dt * 30));
                    m.Size = Mathf.MoveTowards(m.Size, wornSide * 1.12f, dt * 200);
                }
                else if (m.Fly < 1)
                {
                    m.Fly = Mathf.Min(1, m.Fly + dt / m.FlyTime);
                    float u = m.Fly, e = u < .5f ? 2 * u * u : 1 - Mathf.Pow(-2 * u + 2, 2) * .5f;
                    var to = m.target;
                    var mid = (m.From + to) * .5f + new Vector2(0, -Mathf.Min(170, 60 + .25f * (to - m.From).magnitude));
                    var prev = m.At;
                    m.At = Vector2.Lerp(Vector2.Lerp(m.From, mid, e), Vector2.Lerp(mid, to, e), e);
                    m.Size = Mathf.Lerp(m.SizeFrom, SideOf(k), e) * (1 + .18f * Mathf.Sin(u * Mathf.PI));
                    Trail(m, prev, m.At);
                    if (m.Fly >= 1) Land(m);
                }
                else
                {
                    m.At = Home(k);
                    m.Size = SideOf(k);
                }
                m.PopSpeed += (-m.Pop * 260 - m.PopSpeed * 14) * dt;
                m.Pop += m.PopSpeed * dt;
                bool flying = m.Fly < 1 || dragKind == k;
                float bob = flying || Town && !on ? 0 : Mathf.Sin(maskClock * (on ? 2.3f : 1.4f) + m.Phase) * (on ? 5 : 2.5f);
                float lift = on || flying ? 0 : -7 * s.Hover;
                var at = m.At + new Vector2(0, bob + lift);
                m.Root.position = Design.World(at.x, at.y);
                m.Root.localRotation = Quaternion.Euler(0, 0, flying ? Mathf.Sin(m.Fly * Mathf.PI) * 14 * Mathf.Sign(m.target.x - m.From.x) * -1
                    : Mathf.Sin(maskClock * 1.7f + m.Phase) * (on ? 3 : 1.2f));
                float size = m.Size * (1 + m.Pop + (on || flying ? 0 : .07f * s.Hover));
                float k0 = size / Design.PixelsPerUnit;
                m.Face.transform.localScale = new Vector3(k0, k0, 1);
                float rim = MaskClimbScreen.MaskPainted(k) ? MaskClimbScreen.RimPainted : 1.13f;
                m.Rim.transform.localScale = new Vector3(k0 * rim, k0 * rim, 1);
                // Shown with its patch of paint; a mask not won yet is only the drawing.
                float target = owned ? (on ? RowShown : s.Shown) * m.Ink : 0;
                m.Shown = Mathf.MoveTowards(m.Shown, target, dt * 4);
                m.Face.color = new Color(1, 1, 1, m.Shown);
                // On a ruin its mask hangs grey: what the place will give.
                if (Town && !owned)
                {
                    float grey = houses[k].Seen * s.Shown;
                    m.Face.color = new Color(.36f, .41f, .52f, .92f * grey);
                }
                var rimColour = MaskClimbScreen.MaskRim;
                m.Rim.color = new Color(rimColour.r, rimColour.g, rimColour.b, m.Shown);
                if (Town)
                {
                    // In the light of the square its card is thick: a dark edge under it, no line all round.
                    m.Rim.transform.localScale = new Vector3(k0, k0, 1);
                    m.Rim.transform.localPosition = new Vector3(0, -.024f * k0, 0);
                    m.Rim.color = new Color(.36f, .26f, .22f, m.Shown);
                }
                int order = flying ? Design.Depth(720) + 200 : on ? Design.Depth(rowFeet.y + 6) + 60 + (2 - SlotOf(k)) * 3 : Design.Depth(s.Feet.y) + 10;
                m.Rim.sortingOrder = order;
                m.Face.sortingOrder = order + 1;
            }
            StepTrail(dt);
        }

        float RowShown => Mathf.Clamp01((clock - RowDue) / .3f) * (brushed ? 1 : 0);

        /// <summary>A won mask's first time in the room: the ink fills its drawing on the stand.</summary>
        void Arrive(Mask m)
        {
            m.Arriving = true;
            m.Ink = 0;
            ClimbStore.MarkSeen(m.Kind);
            var s = stands[m.Kind];
            if (!Town) Bloom(s.Top + new Vector2(0, 20), 90 * s.Scale, .55f, 9, 0);
            Splash(s.Top, m.Kind, 6);
            m.Pop = -.12f;
            m.PopSpeed = 4;
            Sfx.Play("glint");
        }

        void Land(Mask m)
        {
            m.Pop = 0;
            m.PopSpeed = SlotOf(m.Kind) >= 0 ? 3.2f : 2.2f;
            Splash(m.At, m.Kind, 4);
            Sfx.Play(SlotOf(m.Kind) >= 0 ? "equip" : "paper_land", .9f);
        }

        // --- The trail a flying mask leaves: dabs of its colour that dry away ---

        void Trail(Mask m, Vector2 from, Vector2 to)
        {
            m.TrailLeft -= (to - from).magnitude;
            if (m.TrailLeft > 0) return;
            m.TrailLeft = 14;
            SpriteRenderer r = null;
            for (int i = 0; i < trail.Count; i++) if (!trail[i].r.enabled) { r = trail[i].r; trail.RemoveAt(i); break; }
            if (r == null)
            {
                if (trail.Count >= 48) return;
                var go = new GameObject("mask trail");
                go.transform.SetParent(World, false);
                r = go.AddComponent<SpriteRenderer>();
                r.sprite = dot;
                r.sortingOrder = Design.Depth(720) + 150;
            }
            r.enabled = true;
            var d = to - from;
            float w = Rand(13, 19);
            r.transform.position = Design.World(to.x + Rand(-4, 4), to.y + Rand(-4, 4));
            r.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg);
            r.transform.localScale = new Vector3(w * 1.9f / 64f, w / 64f, 1);
            r.color = Color.Lerp(Design.Hex(Tints[m.Kind]), Design.Hex(Darks[m.Kind]), .35f);
            trail.Add((r, 0));
        }

        void StepTrail(float dt)
        {
            for (int i = 0; i < trail.Count; i++)
            {
                var (r, age) = trail[i];
                if (!r.enabled) continue;
                age += dt;
                if (age > .7f) { r.enabled = false; trail[i] = (r, age); continue; }
                var c = r.color;
                c.a = .8f * (1 - age / .7f);
                r.color = c;
                float shrink = 1 - .4f * age / .7f;
                var sc = r.transform.localScale;
                r.transform.localScale = new Vector3(sc.x, sc.y, 1) * (1 - .6f * dt * shrink);
                trail[i] = (r, age);
            }
        }

        // --- The pencil drawings: every cut piece of the mask outlined, the outer edge heavier ---

        static void StartLines()
        {
            if (lineSprites != null || lineJob != null) return;
            lineJob = Task.Run(() =>
            {
                var all = new Color32[Kinds][];
                for (int k = 0; k < Kinds; k++) all[k] = DrawLines(k, LineSide);
                return all;
            });
        }

        static void FinishLines()
        {
            if (lineJob == null || !lineJob.IsCompleted) return;
            var job = lineJob;
            lineJob = null;
            if (job.IsFaulted) { Debug.LogWarning("Masks room: the mask drawings failed: " + job.Exception?.GetBaseException().Message); return; }
            lineSprites = new Sprite[Kinds];
            for (int k = 0; k < Kinds; k++)
            {
                var tex = new Texture2D(LineSide, LineSide, TextureFormat.RGBA32, true)
                { name = "mask drawing " + k, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave };
                tex.SetPixels32(job.Result[k]);
                tex.Apply(true, true);
                lineSprites[k] = Sprite.Create(tex, new Rect(0, 0, LineSide, LineSide), new Vector2(.5f, .5f), LineSide);
                lineSprites[k].hideFlags = HideFlags.DontSave;
            }
        }

        static Color32[] DrawLines(int kind, int n)
        {
            var a = new float[n * n];
            float k = n / 100f;
            int lastSide = 0, piece = 0;
            Shapes(kind, (ink, side, xy) =>
            {
                if (side != lastSide) { lastSide = side; piece = 0; }
                // The outer piece is the mask's edge: a heavier line; the rest light pencil.
                float width = (piece++ == 0 ? 2.6f : 1.4f) * n / 256f;
                int count = xy.Length / 2;
                for (int i = 0; i < count; i++)
                {
                    int j = (i + 1) % count;
                    var p0 = new Vector2((50 + xy[2 * i] * side) * k, xy[2 * i + 1] * k);
                    var p1 = new Vector2((50 + xy[2 * j] * side) * k, xy[2 * j + 1] * k);
                    // The crease is one line, drawn by the left half only.
                    if (Mathf.Abs(xy[2 * i]) < .01f && Mathf.Abs(xy[2 * j]) < .01f && side > 0) continue;
                    Segment(a, n, p0, p1, width);
                }
            });
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[(n - 1 - y) * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a[y * n + x]) * 255));
            return px;
        }

        static void Segment(float[] a, int n, Vector2 p0, Vector2 p1, float width)
        {
            float pad = width + 2;
            int x0 = Mathf.Max(0, (int)(Mathf.Min(p0.x, p1.x) - pad)), x1 = Mathf.Min(n - 1, (int)(Mathf.Max(p0.x, p1.x) + pad));
            int y0 = Mathf.Max(0, (int)(Mathf.Min(p0.y, p1.y) - pad)), y1 = Mathf.Min(n - 1, (int)(Mathf.Max(p0.y, p1.y) + pad));
            var d = p1 - p0;
            float len2 = Mathf.Max(1e-4f, d.sqrMagnitude);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + .5f, y + .5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - p0, d) / len2);
                    float dist = (p - (p0 + d * t)).magnitude;
                    // A pencil line: soft edged, a little lighter in places along its length.
                    float grain = .8f + .2f * Mathf.Sin((p0.x + p0.y) * .37f + t * 9.1f);
                    float v = Mathf.Clamp01((width * .5f + .7f - dist) / 1.4f) * grain;
                    int i = y * n + x;
                    if (v > a[i]) a[i] = v;
                }
        }
    }
}
