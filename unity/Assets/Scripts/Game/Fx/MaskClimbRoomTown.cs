using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // The masks room in the painted look: the town at the tower's foot (2026-12-22, rules in Rules/ClimbTown.cs, pictures in
    // Fx/MaskClimbTownHouse.cs). One big painting of the empty ground, and on it a house for each mask and each thing ink
    // buys: a dark shape while nothing beside it is lit, a ruin with its price or its boss's pennant once it is, and alive
    // with light when he owns it. Lamps are strung between lit neighbours and people come back to the lanes. A mask hangs on
    // its house's front until it is worn. The paper look (F5) keeps its own place with the stands and the camp.
    public sealed partial class MaskClimbRoom
    {
        static bool Town => !ClimbSkin.Paper && TownHouse.Ready;

        static readonly Rect PaperDoor = new Rect(1086, 163, 80, 132), TownDoor = new Rect(846, 86, 86, 174);
        /// <summary>The tower's door in design px.</summary>
        static Rect Door => Town ? TownDoor : PaperDoor;
        /// <summary>The climb sign: at the foot of the steps (town), on the door's foot (paper).</summary>
        static Vector2 Sign => Town ? new Vector2(852, 350) : new Vector2(PaperDoor.center.x, 324);

        static readonly float[] PaperBannerTop = { 206, 116, 26 }, PaperBannerX = { 790, 797, 804 },
            TownBannerTop = { 250, 140, 30 }, TownBannerX = { 1052, 1052, 1052 };
        // Climb 1 lowest, climb 3 highest: the tower's three levels.
        static float[] BannerTop => Town ? TownBannerTop : PaperBannerTop;
        static float[] BannerX => Town ? TownBannerX : PaperBannerX;

        static readonly Vector2 CampFeet = new Vector2(826, 446);
        static Vector2 StandFeet(int k) => Town ? TownHouse.Spots[k].Feet : PaperFeet[k];

        /// <summary>The layer the place is drawn on: under the paper shader, or as it is.</summary>
        static int PlaceLayer => SortingLayer.NameToID(Town ? "Default" : "Stage");
        /// <summary>The order of a thing standing in the town with its foot at `y`.</summary>
        static int TownOrder(float y) => -31000 + Mathf.RoundToInt(y * 2);

        void MakeTown()
        {
            var art = Art.Get("bg_climb_town");
            place.sprite = art;
            place.sortingLayerID = PlaceLayer;
            float s = Design.Width / Art.Size(art).x;
            place.transform.localScale = new Vector3(s, s, 1);
            // The lantern light on the square, breathing; a few embers.
            glow = Fx.Image(stage, Fx.Tex.Soft, 690, 420, 0xffb56a, .1f, 1, true, -31950);
            Stretch(glow, 1000, 460);
            Fx.Ambient(stage, new[] { "embers" }, -29400);
            new ClimbVignette(Root, .34f).SendToBack();
        }

        SpriteRenderer glow;

        // --- The painted things that stand in it (scripts/climb_hifi.py "props") ---

        static readonly System.Collections.Generic.Dictionary<string, Sprite> props = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>A part of a painted picture (`top` to `foot`, 0 to 1 down it) as a sprite `wide` design px wide, standing on
        /// its foot; null without the art.</summary>
        static Sprite Prop(string key, float wide, float top = 0, float foot = 1)
        {
            string id = key + top + foot;
            if (props.TryGetValue(id, out var s) && s != null) return s;
            var art = Art.Get(key);
            if (art == null) return null;
            var r = art.textureRect;
            var part = new Rect(r.x, r.y + r.height * (1 - foot), r.width, r.height * (foot - top));
            s = Sprite.Create(art.texture, part, new Vector2(.5f, 0), part.width / (wide / Design.PixelsPerUnit), 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.DontSave;
            return props[id] = s;
        }

        // The pedestal under each mask, the worn row's too: its foot stands lower on the yard than the row's own feet.
        static Sprite Pedestal => Town ? Prop("ui_climb_pedestal", 66) : null;

        /// <summary>A banner's cloth: the painted linen in the climb's colour, its rod and its swallowtail kept in shape.</summary>
        static bool Linen(MeshGenerationContext ctx, Rect box, Color dye)
        {
            var art = Town ? Art.Get("ui_climb_banner") : null;
            if (art == null) return false;
            var tex = art.texture;
            var from = art.textureRect;
            float[] at = { 0, .085f, .74f, 1 }, y = { box.yMin, box.yMin + 15, box.yMax - 24, box.yMax };
            var mesh = ctx.Allocate(8, 18, tex);
            var region = mesh.uvRegion;
            for (int i = 0; i < 4; i++)
                for (int side = 0; side < 2; side++)
                {
                    var uv = new Vector2((from.x + side * from.width) / tex.width, (from.y + (1 - at[i]) * from.height) / tex.height);
                    mesh.SetNextVertex(new Vertex { position = new Vector3(side == 0 ? box.xMin : box.xMax, y[i], Vertex.nearZ),
                        uv = region.min + Vector2.Scale(uv, region.size), tint = i == 0 ? Color.Lerp(Color.white, dye, .5f) : dye });
                }
            for (ushort i = 0; i < 6; i += 2)
                foreach (ushort k in new ushort[] { 0, 1, 3, 0, 3, 2 }) mesh.SetNextIndex((ushort)(i + k));
            return true;
        }

        // --- The houses ---

        sealed class House
        {
            public int Place;
            public SpriteRenderer Ruin, Live, Shine, Glow, Shade;
            public VisualElement Hit, Tag;
            public Label Name;
            public Fx.Flow Smoke;
            public float Lit, Seen, Hover, Flash, Pop, PopSpeed;
            // What it was last told to be, to catch the moment it changes; Up: it has come into the picture.
            public bool WasLit, WasSeen, Up;
        }

        readonly House[] houses = new House[ClimbTown.Places];

        // Chimneys that smoke when lit: the place, and where on its picture.
        static readonly (int place, float x, float y)[] Chimneys = { (MaskClimb.Fire, .58f, .02f), (MaskClimb.Ram, .7f, .04f), (ClimbTown.Printer, .62f, .05f) };

        /// <summary>Lit on the screen: a mask new to him waits until the town has shown it.</summary>
        static bool LitNow(int place) => P.Lit(place) && !(ClimbTown.IsMask(place) && ClimbStore.IsNew(place));
        static bool SeenNow(int place)
        {
            if (LitNow(place)) return true;
            var near = ClimbTown.NearOf(place);
            return near == null || System.Array.Exists(near, LitNow);
        }

        void MakeHouses()
        {
            for (int i = 0; i < houses.Length; i++)
            {
                var spot = TownHouse.Spots[i];
                var h = houses[i] = new House { Place = i };
                float high = TownHouse.High(i);
                int order = TownOrder(spot.Feet.y);
                h.Shade = Fx.Image(stage, Fx.Tex.Soft, spot.Feet.x, spot.Feet.y - spot.Wide * .1f, 0x000000, .6f, 1, false, -31800);
                Stretch(h.Shade, spot.Wide * 1.35f, spot.Wide * .5f);
                h.Glow = Fx.Image(stage, Fx.Tex.Soft, spot.Feet.x, spot.Feet.y - spot.Wide * .06f, spot.Light, 0, 1, true, -31700);
                Stretch(h.Glow, spot.Wide * 2.5f, spot.Wide * 1.15f);
                h.Ruin = HousePart(spot.Feet, order, i, false, Fx.AlphaMaterial);
                h.Live = HousePart(spot.Feet, order + 1, i, true, Fx.AlphaMaterial);
                h.Shine = HousePart(spot.Feet, order + 2, i, true, Fx.AdditiveMaterial);
            }
            // Hit areas from the back to the front, so the nearer of two houses takes the click.
            var back = new List<House>(houses);
            back.Sort((a, b) => TownHouse.Spots[a.Place].Feet.y.CompareTo(TownHouse.Spots[b.Place].Feet.y));
            foreach (var h in back)
            {
                int place = h.Place;
                var spot = TownHouse.Spots[place];
                float high = TownHouse.High(place), wide = spot.Wide * .84f;
                h.Hit = Ui.Rect(Root, spot.Feet.x - wide * .5f, spot.Feet.y - high * .94f, wide, high * .94f, Color.clear);
                h.Hit.name = "room-stand-" + place;
                h.Hit.RegisterCallback<PointerEnterEvent>(_ => hover = place);
                h.Hit.RegisterCallback<PointerLeaveEvent>(_ => { if (hover == place) hover = -1; });
                Click(h.Hit, () => { if (SeenNow(place)) OpenCard(place); });
            }
            foreach (var h in back)
            {
                int place = h.Place;
                var spot = TownHouse.Spots[place];
                h.Name = Words(Root, spot.Feet.x, spot.Feet.y - TownHouse.High(place) - 2, ClimbTown.NameOf(place), 18,
                    ClimbTown.IsMask(place) ? ClimbSkin.Of(place) : Color.Lerp(Design.Hex(spot.Light), Color.white, .35f), true, .5f, 1);
                Fonts.Heavy(h.Name);
                h.Tag = new VisualElement { name = "room-tag-box-" + place, pickingMode = PickingMode.Ignore };
                h.Tag.style.position = Position.Absolute;
                h.Tag.style.left = spot.Feet.x;
                h.Tag.style.top = spot.Feet.y - 10;
                Root.Add(h.Tag);
            }
            MakeStrings();
            MakeFolk();
        }

        SpriteRenderer HousePart(Vector2 feet, int order, int place, bool lit, Material material)
        {
            var go = new GameObject("house " + TownHouse.Spots[place].Key);
            go.transform.SetParent(stage, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = TownHouse.Of(place, lit);
            r.sharedMaterial = material;
            Fx.BindTexture(r);
            r.sortingOrder = order;
            r.color = Color.clear;
            go.transform.position = Design.World(feet.x, feet.y);
            return r;
        }

        float HouseDue(int place) => brushed ? brushAt + .2f + (TownHouse.Spots[place].Feet - rowFeet).magnitude / 1100f : 999;

        void StepTown(float dt)
        {
            if (glow == null) return;
            int alight = 0;
            foreach (var h in houses)
            {
                if (h == null) continue;
                int p = h.Place;
                bool up = brushed && clock >= HouseDue(p), lit = LitNow(p), seen = SeenNow(p);
                if (up && !h.Up) { h.Up = true; h.WasLit = lit; h.WasSeen = seen; }
                if (h.Up && lit != h.WasLit) { h.WasLit = lit; if (lit) Wake(h); RefreshTags(); }
                if (h.Up && seen != h.WasSeen) { h.WasSeen = seen; if (seen) { h.Flash = .5f; Sfx.Once("glint", .8f); } RefreshTags(); }
                if (h.WasLit) alight++;
                h.Lit = Mathf.MoveTowards(h.Lit, h.Up && h.WasLit ? 1 : 0, dt / .7f);
                h.Seen = Mathf.MoveTowards(h.Seen, h.Up && h.WasSeen ? 1 : 0, dt / (h.Up && h.WasLit ? .3f : 1.1f));
                h.Hover = Mathf.MoveTowards(h.Hover, h.WasSeen && (hover == p || shown == p) ? 1 : 0, dt * 7);
                h.Flash = Mathf.MoveTowards(h.Flash, 0, dt * 1.6f);
                h.PopSpeed += (-h.Pop * 240 - h.PopSpeed * 13) * dt;
                h.Pop += h.PopSpeed * dt;
                float up1 = Mathf.Clamp01((clock - HouseDue(p)) / .35f), light = h.Lit * h.Lit * (3 - 2 * h.Lit);
                float flick = 1 + .07f * Mathf.Sin(clock * 7.3f + p * 2.1f) + .05f * Mathf.Sin(clock * 12.7f + p);
                // A dark shape until something beside it is lit; the ruin goes once the house stands over it.
                float dim = Mathf.Lerp(.24f, 1, h.Seen);
                h.Ruin.color = new Color(dim * .92f, dim * .96f, dim, up1 * Mathf.Clamp01(2 - 2 * light));
                h.Live.color = new Color(1, 1, 1, light);
                h.Shine.sprite = h.WasLit ? h.Live.sprite : h.Ruin.sprite;
                h.Shine.color = new Color(1, .94f, .82f, up1 * Mathf.Clamp01(.2f * h.Hover + .75f * h.Flash));
                var g = h.Glow.color; g.a = .34f * light * flick + .3f * h.Flash; h.Glow.color = g;
                h.Shade.color = new Color(0, 0, 0, .62f * up1);
                var size = new Vector3(1 + .02f * h.Hover - h.Pop * .5f, 1 + .02f * h.Hover + h.Pop, 1);
                h.Ruin.transform.localScale = h.Live.transform.localScale = h.Shine.transform.localScale = size;
                h.Name.style.opacity = h.Hover * up1;
                h.Tag.style.opacity = up1 * h.Seen;
                if (h.Smoke == null && h.Lit >= 1) Smoke(h);
            }
            var c = glow.color;
            c.a = .07f + .005f * alight + .016f * Mathf.Sin(clock * 1.9f) + .012f * Mathf.Sin(clock * 4.3f + 1.1f);
            glow.color = c;
            StepStrings();
            StepFolk(dt, alight);
        }

        /// <summary>A place comes alive: a flash of its light, sparks, and the house settles on its foot.</summary>
        void Wake(House h)
        {
            var spot = TownHouse.Spots[h.Place];
            h.Flash = 1;
            h.Pop = -.1f;
            h.PopSpeed = 3.4f;
            Fx.Burst(stage, spot.Feet.x, spot.Feet.y - TownHouse.High(h.Place) * .4f, Fx.Tex.Spark, 26, new Fx.Emit
            {
                Speed = Fx.Val.Rand(60, 190), Angle = Fx.Val.Rand(200, 340), GravityY = 120, Scale = Fx.Val.Life(.5f, 0), Alpha = Fx.Val.Life(1, 0),
                Lifespan = Fx.Val.Rand(600, 1200), Tint = spot.Light, Add = true, Order = -29300
            });
            Sfx.Once("rare");
        }

        void Smoke(House h)
        {
            foreach (var (place, x, y) in Chimneys)
            {
                if (place != h.Place) continue;
                var spot = TownHouse.Spots[place];
                h.Smoke = Fx.Stream(stage, spot.Feet.x + (x - .5f) * spot.Wide, spot.Feet.y - (1 - y) * TownHouse.High(place), Fx.Tex.Soft, new Fx.Emit
                {
                    SpeedY = Fx.Val.Rand(-24, -14), SpeedX = Fx.Val.Rand(3, 9), Scale = Fx.Val.Life(.12f, .5f),
                    AlphaOverLife = (t, _) => .2f * Mathf.Sin(t * Mathf.PI), Lifespan = 3400, Frequency = 380, Tint = 0x9aa2b8, Order = -29350
                });
            }
        }

        // --- Lamps strung between lit neighbours ---

        static readonly (int a, int b)[] Pairs =
        {
            (MaskClimb.Storm, MaskClimb.Frost), (MaskClimb.Frost, MaskClimb.Bow), (MaskClimb.Fire, MaskClimb.Thorn),
            (MaskClimb.Thorn, MaskClimb.Dead), (MaskClimb.Fang, ClimbTown.Printer), (ClimbTown.Printer, ClimbTown.Well), (MaskClimb.Ram, ClimbTown.Mender), (ClimbTown.Mender, ClimbTown.School),
            (ClimbTown.School, ClimbTown.Clock), (ClimbTown.Clock, ClimbTown.Fortune), (ClimbTown.Fortune, ClimbTown.Bell),
            (ClimbTown.Bell, MaskClimb.Shell), (MaskClimb.Shell, MaskClimb.Stone)
        };

        sealed class Lamps { public int A, B; public SpriteRenderer[] Halo, Bulb; public float Shown; }
        readonly List<Lamps> strings = new List<Lamps>();

        void MakeStrings()
        {
            foreach (var (a, b) in Pairs)
            {
                Vector2 Hook(int p, float side) => TownHouse.Spots[p].Feet + new Vector2(side * TownHouse.Spots[p].Wide * .3f, -TownHouse.High(p) * .66f);
                float to = Mathf.Sign(TownHouse.Spots[b].Feet.x - TownHouse.Spots[a].Feet.x);
                Vector2 from = Hook(a, to), end = Hook(b, -to);
                float far = (end - from).magnitude;
                int n = Mathf.Clamp(Mathf.RoundToInt(far / 15), 3, 14);
                var s = new Lamps { A = a, B = b, Halo = new SpriteRenderer[n], Bulb = new SpriteRenderer[n] };
                for (int i = 0; i < n; i++)
                {
                    float t = (i + .5f) / n;
                    var at = Vector2.Lerp(from, end, t) + new Vector2(0, (10 + far * .12f) * 4 * t * (1 - t));
                    s.Halo[i] = Fx.Image(stage, Fx.Tex.Soft, at.x, at.y, 0xffb04a, 0, 1, true, -29600);
                    Stretch(s.Halo[i], 17, 17);
                    s.Bulb[i] = Fx.Image(stage, Fx.Tex.Soft, at.x, at.y, 0xffe9b0, 0, 1, true, -29599);
                    Stretch(s.Bulb[i], 6, 6);
                }
                strings.Add(s);
            }
        }

        void StepStrings()
        {
            foreach (var s in strings)
            {
                float to = Mathf.Min(houses[s.A].Lit, houses[s.B].Lit);
                if (to <= 0 && s.Shown <= 0) continue;
                s.Shown = to;
                for (int i = 0; i < s.Halo.Length; i++)
                {
                    // They light one after another from the first house to the second.
                    float on = Mathf.Clamp01(to * 2 - i / (float)s.Halo.Length), twinkle = .82f + .18f * Mathf.Sin(clock * 2.3f + i * 1.9f + s.A);
                    var c = s.Halo[i].color; c.a = .6f * on * twinkle; s.Halo[i].color = c;
                    c = s.Bulb[i].color; c.a = on; s.Bulb[i].color = c;
                }
            }
        }

        // --- The people: two at first, one more with every place lit ---

        static readonly string[] FolkKeys = { "smith", "baker", "guard", "child", "scholar", "porter" };
        static readonly Vector2[][] Lanes =
        {
            new[] { new Vector2(238, 262), new Vector2(330, 284), new Vector2(420, 306), new Vector2(520, 346), new Vector2(560, 376) },
            new[] { new Vector2(10, 402), new Vector2(120, 424), new Vector2(300, 440), new Vector2(430, 452), new Vector2(520, 470) },
            new[] { new Vector2(210, 716), new Vector2(300, 640), new Vector2(400, 574), new Vector2(480, 520), new Vector2(560, 482) },
            new[] { new Vector2(1184, 486), new Vector2(1080, 456), new Vector2(960, 432), new Vector2(860, 440), new Vector2(760, 470) },
            new[] { new Vector2(790, 330), new Vector2(740, 372), new Vector2(800, 420), new Vector2(900, 404) },
            new[] { new Vector2(560, 500), new Vector2(700, 520), new Vector2(790, 486), new Vector2(900, 446), new Vector2(1010, 440) },
        };

        sealed class Walker { public SpriteRenderer Body, Lamp, Shade; public Vector2[] Lane; public float Far, Length, Speed, Rest, Shown, Size; public int Way = 1; }
        readonly List<Walker> folk = new List<Walker>();

        void MakeFolk()
        {
            for (int i = 0; i < 12; i++)
            {
                var art = Art.Get("ui_town_folk_" + FolkKeys[i % FolkKeys.Length]);
                if (art == null) return;
                var w = new Walker { Lane = Lanes[(i + i / FolkKeys.Length * 2) % Lanes.Length], Speed = Rand(13, 21), Size = i % FolkKeys.Length == 3 ? .29f : .37f };
                for (int k = 1; k < w.Lane.Length; k++) w.Length += (w.Lane[k] - w.Lane[k - 1]).magnitude;
                w.Far = Rand(.1f, .9f) * w.Length;
                w.Way = i % 2 == 0 ? 1 : -1;
                w.Shade = Fx.Image(stage, Fx.Tex.Soft, 0, 0, 0x000000, 0, 1, false, -31650);
                Stretch(w.Shade, 26, 9);
                w.Lamp = Fx.Image(stage, Fx.Tex.Soft, 0, 0, 0xffb45e, 0, 1, true, -31640);
                Stretch(w.Lamp, 74, 40);
                var go = new GameObject("folk " + i);
                go.transform.SetParent(stage, false);
                w.Body = go.AddComponent<SpriteRenderer>();
                w.Body.sprite = art;
                w.Body.sharedMaterial = Fx.AlphaMaterial;
                Fx.BindTexture(w.Body);
                folk.Add(w);
            }
        }

        void StepFolk(float dt, int alight)
        {
            for (int i = 0; i < folk.Count; i++)
            {
                var w = folk[i];
                bool here = i < alight - 1;
                w.Shown = Mathf.MoveTowards(w.Shown, here && clock > brushAt + .8f ? 1 : 0, dt / .9f);
                if (w.Shown <= 0) { w.Body.enabled = w.Lamp.enabled = w.Shade.enabled = false; continue; }
                w.Body.enabled = w.Lamp.enabled = w.Shade.enabled = true;
                if (w.Rest > 0) w.Rest -= dt;
                else
                {
                    w.Far += w.Way * w.Speed * dt;
                    if (w.Far <= 0 || w.Far >= w.Length) { w.Far = Mathf.Clamp(w.Far, 0, w.Length); w.Way = -w.Way; w.Rest = Rand(1.5f, 5); }
                }
                float left = w.Far;
                int k = 1;
                while (k < w.Lane.Length - 1 && left > (w.Lane[k] - w.Lane[k - 1]).magnitude) { left -= (w.Lane[k] - w.Lane[k - 1]).magnitude; k++; }
                var step = w.Lane[k] - w.Lane[k - 1];
                var at = w.Lane[k - 1] + step.normalized * Mathf.Min(left, step.magnitude);
                // Two people on one lane keep to their own side of it.
                at.y += i >= Lanes.Length ? 9 : 0;
                float size = w.Size * Mathf.Lerp(.82f, 1.18f, Mathf.InverseLerp(260, 700, at.y)), beat = w.Rest > 0 ? 0 : w.Far * .32f;
                int face = (step.x >= 0 ? 1 : -1) * w.Way;
                w.Body.transform.position = Design.World(at.x, at.y - 96 * size * .5f - 1.6f * Mathf.Abs(Mathf.Sin(beat)));
                w.Body.transform.localScale = new Vector3(size * face, size, 1);
                w.Body.transform.localRotation = Quaternion.Euler(0, 0, 2.4f * Mathf.Sin(beat));
                w.Body.sortingOrder = TownOrder(at.y);
                w.Body.color = new Color(1, 1, 1, w.Shown);
                w.Shade.transform.position = Design.World(at.x, at.y - 1);
                w.Lamp.transform.position = Design.World(at.x + face * 9, at.y - 2);
                w.Shade.color = new Color(0, 0, 0, .5f * w.Shown);
                var c = w.Lamp.color; c.a = .34f * w.Shown; w.Lamp.color = c;
            }
        }
    }
}
