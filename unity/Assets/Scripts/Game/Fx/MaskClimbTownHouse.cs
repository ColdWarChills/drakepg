using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The city's places as pictures (2026-12-22, scripts/climb_town.py): where each place of ClimbTown stands on the painting,
    /// on its own round court, how wide it is, where the mask hangs on its front and the colour of its light. A place's sheet has
    /// it alive on the left and as the uncoloured paper model it is before it is lit on the right, cut by one frame.
    /// </summary>
    public static class TownHouse
    {
        public readonly struct Spot
        {
            public readonly string Key;
            /// <summary>The middle of its court on the painting and how wide that is, in design px.</summary>
            public readonly Vector2 Court;
            public readonly float Round;
            /// <summary>The middle of its foot and the model's width (without its border and its shade), in design px.</summary>
            public readonly Vector2 Feet;
            public readonly float Wide;
            /// <summary>The middle of its round sign, a share of the model from its top left.</summary>
            public readonly Vector2 Sign;
            public readonly long Light;
            public Spot(string key, float x, float y, float round, float wide, float signX, float signY, long light = 0xffb45e)
            {
                Key = key; Court = new Vector2(x, y); Round = round; Feet = new Vector2(x, y + round * .115f); Wide = wide;
                Sign = new Vector2(signX, signY); Light = light;
            }
            /// <summary>The lip of its court, nearest the eye.</summary>
            public Vector2 Lip => Court + new Vector2(0, Round * .22f);
        }

        // By place number (ClimbTown); the first lines of `python scripts/climb_town.py bring`. A place and the ones it brings
        // out of the dark (ClimbTown.NearOf) lie on one painted street.
        public static readonly Spot[] Spots =
        {
            new Spot("ranger", 387, 329, 118, 92, 0.330f, 0.650f, 0x8ec8ff),
            new Spot("fire", 281, 426, 126, 102, 0.335f, 0.405f, 0xff8a48),
            new Spot("necro", 400, 524, 138, 106, 0.315f, 0.515f, 0xc58cff),
            new Spot("thorn", 168, 504, 138, 112, 0.490f, 0.645f, 0x9fe06a),
            new Spot("storm", 160, 341, 74, 57, 0.500f, 0.775f, 0xffd258),
            new Spot("frost", 83, 247, 102, 84, 0.345f, 0.625f, 0xa8dcff),
            new Spot("stone", 505, 248, 97, 82, 0.630f, 0.430f, 0xffc27a),
            new Spot("shell", 275, 259, 95, 84, 0.490f, 0.640f, 0x7fe6cc),
            new Spot("ram", 196, 178, 88, 78, 0.460f, 0.420f, 0xff9a50),
            new Spot("fang", 336, 180, 88, 76, 0.373f, 0.498f, 0xff6ad0),
            new Spot("printer", 916, 222, 94, 82, .5f, .5f),
            new Spot("fortune", 1077, 288, 102, 88, .5f, .5f, 0xd7a2ff),
            new Spot("bell", 1193, 384, 82, 62, .5f, .5f, 0xff9a5a),
            new Spot("clock", 780, 286, 70, 50, .5f, .5f, 0x7cc8ff),
            new Spot("mender", 941, 364, 118, 98, .5f, .5f, 0xffa06a),
            new Spot("well", 875, 526, 124, 90, .5f, .5f, 0x6fe8d8),
            new Spot("school", 1060, 468, 132, 106, .5f, .5f, 0xffc870),
        };

        /// <summary>The painted city is there (not after a fresh clone, before scripts/unity_art.py).</summary>
        public static bool Ready => Art.Has("bg_climb_town") && Art.Has("bg_climb_town_night") && Art.Has("ui_town_fire");

        public static readonly string[] Folk = { "smith", "lady", "guard", "child", "scholar", "baker", "piper" };

        /// <summary>Loads the city's pictures in the background (the title does it), so it opens without a stall.</summary>
        public static void Preload()
        {
            if (!Ready) return;
            Art.Preload("bg_climb_town");
            Art.Preload("bg_climb_town_night");
            Art.Preload("ui_town_plinth");
            foreach (var s in Spots) Art.Preload("ui_town_" + s.Key);
            foreach (var f in Folk) Art.Preload("ui_town_folk_" + f);
            for (int i = 1; i <= 3; i++) Art.Preload("ui_town_boss_" + i);
        }

        // Room round the model in its picture, in design px, as scripts/climb_town.py bakes it (its border and its shade); the
        // gap between the two pictures, in the sheet's own pixels.
        const float SideShare = .10f, Side = 6, Top = 7, Foot = 9, Gap = 8;
        static readonly Dictionary<int, Sprite> cut = new Dictionary<int, Sprite>();

        static float Frame(int place) => Spots[place].Wide * (1 + 2 * SideShare) + 2 * Side;

        /// <summary>A place alive or as its blank model, standing on its foot, its size in design px.</summary>
        public static Sprite Of(int place, bool lit)
        {
            int id = place * 2 + (lit ? 1 : 0);
            if (cut.TryGetValue(id, out var s) && s != null) return s;
            var art = Art.Get("ui_town_" + Spots[place].Key);
            if (art == null) return null;
            var r = art.textureRect;
            float gap = Gap * r.width / art.rect.width, w = (r.width - gap) * .5f, scale = w / Frame(place);
            var part = new Rect(lit ? r.x : r.x + w + gap, r.y, w, r.height);
            // No physics outline (the last false): in the editor Unity traces one for every cut, 350 ms for the town.
            s = Sprite.Create(art.texture, part, new Vector2(.5f, Foot * scale / r.height), scale * Design.PixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.zero, false);
            s.hideFlags = HideFlags.DontSave;
            return cut[id] = s;
        }

        /// <summary>For its shader: the step to the blank half, its foot and its height on the sheet.</summary>
        public static Vector4 SheetOf(int place)
        {
            var s = Of(place, true);
            var art = Art.Get("ui_town_" + Spots[place].Key);
            if (s == null || art == null) return new Vector4(0, 0, 1, 0);
            float w = art.texture.width, h = art.texture.height, scale = s.rect.width / Frame(place);
            return new Vector4((s.rect.width + Gap * art.textureRect.width / art.rect.width) / w, (s.rect.y + Foot * scale) / h, High(place) * scale / h, 0);
        }

        /// <summary>The model's height in design px.</summary>
        public static float High(int place) => Of(place, true) is Sprite s && s != null
            ? s.rect.height / s.rect.width * Frame(place) - Top - Foot : Spots[place].Wide * 1.2f;

        /// <summary>The middle of its sign on the painting, in design px.</summary>
        public static Vector2 SignAt(int place)
        {
            var s = Spots[place];
            return s.Feet + new Vector2((s.Sign.x - .5f) * s.Wide, (s.Sign.y - 1) * High(place));
        }

        static Material material;
        /// <summary>The houses' own material (its shader mixes the two halves of a sheet).</summary>
        public static Material Material
        {
            get
            {
                if (material != null) return material;
                var shader = Resources.Load<Shader>("Fx/TownHouse");
                return shader == null || !shader.isSupported ? null : material = new Material(shader) { name = "town house", hideFlags = HideFlags.DontSave };
            }
        }

        /// <summary>A small picture of a place on a panel, inside a box `side` wide and high round (x, y).</summary>
        public static VisualElement Picture(VisualElement parent, float x, float y, float side, int place, bool lit)
        {
            var e = Ui.Rect(parent, x - side * .5f, y - side * .5f, side, side, Color.clear);
            e.pickingMode = PickingMode.Ignore;
            if (place < 0 || !Ready) return e;
            e.style.backgroundImage = new StyleBackground(Of(place, lit));
            e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            e.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            e.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Bottom);
            e.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
            return e;
        }
    }

    /// <summary>
    /// The city's painted streets and the ways its people walk, in design px on the painting (scripts/climb_town.py paints them
    /// from its LANES; these lines lie on what came out).
    /// </summary>
    internal static class TownStreet
    {
        /// <summary>The square, where a place would be.</summary>
        public const int Square = -1;

        public readonly struct Street
        {
            public readonly int A, B;
            public readonly Vector2[] Line;
            public Street(int a, int b, params float[] xy)
            {
                A = a; B = b;
                Line = new Vector2[xy.Length / 2];
                for (int i = 0; i < Line.Length; i++) Line[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
            }
        }

        public static readonly Street[] All =
        {
            new Street(MaskClimb.Ram, MaskClimb.Fang, 240, 175, 293, 177), new Street(MaskClimb.Fang, MaskClimb.Stone, 372, 193, 420, 216, 462, 240),
            new Street(MaskClimb.Ram, MaskClimb.Shell, 210, 198, 227, 222, 250, 243), new Street(MaskClimb.Stone, Square, 520, 273, 547, 330),
            new Street(MaskClimb.Frost, MaskClimb.Storm, 90, 273, 108, 302, 138, 327), new Street(MaskClimb.Storm, MaskClimb.Thorn, 153, 361, 140, 402, 139, 436, 147, 473),
            new Street(MaskClimb.Thorn, Square, 239, 498, 320, 479, 392, 461), new Street(MaskClimb.Fire, Square, 344, 433, 378, 429),
            new Street(MaskClimb.Dead, Square, 465, 509, 484, 497), new Street(MaskClimb.Bow, Square, 438, 346, 474, 356),
            new Street(ClimbTown.Clock, Square, 766, 305, 742, 339), new Street(ClimbTown.Clock, ClimbTown.Printer, 813, 275, 850, 257, 882, 238),
            new Street(ClimbTown.Printer, ClimbTown.Mender, 932, 245, 945, 293, 947, 337), new Street(ClimbTown.Mender, Square, 887, 380, 862, 392),
            new Street(ClimbTown.Well, Square, 823, 503, 788, 485), new Street(ClimbTown.Well, ClimbTown.School, 938, 523, 983, 508, 1013, 489),
            new Street(ClimbTown.School, ClimbTown.Fortune, 1075, 436, 1092, 380, 1090, 318), new Street(ClimbTown.Fortune, ClimbTown.Bell, 1125, 305, 1160, 331, 1183, 363),
        };

        /// <summary>A way through the city: its line, and the stretch of it that lies on the square. `Stops`: each place on it, and
        /// how far along the line its court lies (its middle).</summary>
        public sealed class Way
        {
            public readonly List<Vector2> Line = new List<Vector2>();
            public readonly List<float> Far = new List<float>();
            public readonly List<(int place, float from, float to)> Stops = new List<(int, float, float)>();
            public float Length => Far[Far.Count - 1];

            public void Add(Vector2 p)
            {
                float far = Line.Count == 0 ? 0 : Far[Far.Count - 1] + (p - Line[Line.Count - 1]).magnitude;
                Line.Add(p);
                Far.Add(far);
            }

            /// <summary>The point `far` along it, and which way the line runs there.</summary>
            public Vector2 At(float far, out Vector2 along)
            {
                int k = 1;
                while (k < Line.Count - 1 && Far[k] < far) k++;
                var step = Line[k] - Line[k - 1];
                float long1 = Far[k] - Far[k - 1];
                along = long1 > 0 ? step / long1 : Vector2.right;
                return Line[k - 1] + along * Mathf.Clamp(far - Far[k - 1], 0, long1);
            }

            /// <summary>How much of it can be walked now: from the square out to the first place that is not lit, each way.</summary>
            public (float from, float to) Open(System.Func<int, bool> lit)
            {
                int mid = Stops.FindIndex(s => s.place == Square), lo = mid, hi = mid;
                while (lo > 0 && lit(Stops[lo - 1].place)) lo--;
                while (hi < Stops.Count - 1 && lit(Stops[hi + 1].place)) hi++;
                return (Stops[lo].from, Stops[hi].to);
            }
        }

        static List<Way> ways;
        /// <summary>The ways, each across the square from one side of the city to the other.</summary>
        public static List<Way> Ways => ways ??= new List<Way>
        {
            Make(new[] { 428, 437, 480, 402, 560, 378, 640, 371, 720, 377, 800, 400, 822, 438, 802, 472 },
                MaskClimb.Frost, MaskClimb.Storm, MaskClimb.Thorn, Square, ClimbTown.Well, ClimbTown.School, ClimbTown.Fortune, ClimbTown.Bell),
            Make(new[] { 566, 342, 640, 345, 716, 344 },
                MaskClimb.Shell, MaskClimb.Ram, MaskClimb.Fang, MaskClimb.Stone, Square, ClimbTown.Clock, ClimbTown.Printer, ClimbTown.Mender),
            Make(new[] { 406, 424, 460, 388, 560, 361, 640, 357, 760, 366, 840, 388 }, MaskClimb.Fire, Square, ClimbTown.Mender),
            Make(new[] { 500, 478, 462, 440, 440, 392, 470, 366 }, MaskClimb.Dead, Square, MaskClimb.Bow),
        };

        static Way Make(int[] square, params int[] stops)
        {
            var w = new Way();
            // The end of the last street, where the next court is entered.
            var last = default(Vector2);
            for (int i = 0; i < stops.Length; i++)
            {
                int place = stops[i];
                float from = w.Line.Count == 0 ? 0 : w.Length;
                var next = i + 1 < stops.Length ? Between(place, stops[i + 1]) : null;
                if (place == Square)
                    for (int k = 0; k < square.Length; k += 2) w.Add(new Vector2(square[k], square[k + 1]));
                else Court(w, place, i > 0 ? last : (Vector2?)null, next != null ? next[0] : (Vector2?)null);
                w.Stops.Add((place, from, w.Length));
                if (next == null) continue;
                foreach (var p in next) w.Add(p);
                last = next[next.Length - 1];
            }
            return w;
        }

        static Vector2[] Between(int a, int b)
        {
            foreach (var s in All)
            {
                if (s.A == a && s.B == b) return s.Line;
                if (s.A == b && s.B == a) { var back = (Vector2[])s.Line.Clone(); System.Array.Reverse(back); return back; }
            }
            Debug.LogError($"No street between the places {a} and {b}.");
            return new[] { Vector2.zero };
        }

        /// <summary>Round a court along its rim, before the house: from where he comes in to where he goes out (a dead end: to
        /// the door).</summary>
        static void Court(Way w, int place, Vector2? into, Vector2? outOf)
        {
            var spot = TownHouse.Spots[place];
            Vector2 Rim(float a) => spot.Court + new Vector2(Mathf.Cos(a) * spot.Round * .42f, Mathf.Sin(a) * spot.Round * .172f);
            // The way round is counted from the front (the foot of the screen), so it never passes behind the house if it need not.
            float Angle(Vector2 p) { var d = p - spot.Court; return Mathf.DeltaAngle(90, Mathf.Atan2(d.y / .44f, d.x) * Mathf.Rad2Deg); }
            float a0 = into is Vector2 i ? Angle(i) : -24, a1 = outOf is Vector2 o ? Angle(o) : 24;
            int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(a1 - a0) / 22));
            for (int k = 0; k <= n; k++) w.Add(Rim((90 + Mathf.Lerp(a0, a1, k / (float)n)) * Mathf.Deg2Rad));
        }
    }
}
