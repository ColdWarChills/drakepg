using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // The masks room in the paper light box: the city under the tower (2026-12-22, rules in Rules/ClimbTown.cs, places and
    // streets in Fx/MaskClimbTownHouse.cs). One painting of hundreds of small folded houses round a lit square, and on it a
    // landmark for each mask and each thing ink buys, every one on its own round court. A place nobody knows yet is a dark model
    // on a dark court; once the one before it on its street is lit it stands there as an uncoloured model with its name and its
    // price; bought, colour climbs it and the small houses round it light up, so the city fills with light from the square out.
    // Lamps come on along a street with both its ends lit and people walk as far as the light goes. The worn masks stand on the
    // square exactly where the fight's row starts; everything else about a climb is on the bar at the bottom
    // (Fx/MaskClimbRoomBar.cs). The paper look (F5) keeps its own place with the stands and the camp.
    public sealed partial class MaskClimbRoom
    {
        static bool Town => !ClimbSkin.Paper && TownHouse.Ready;

        static readonly Rect PaperDoor = new Rect(1086, 163, 80, 132), TownDoor = new Rect(610, 156, 54, 52);
        /// <summary>The tower's door in design px.</summary>
        static Rect Door => Town ? TownDoor : PaperDoor;
        /// <summary>The climb sign on the door's foot (paper).</summary>
        static Vector2 Sign => new Vector2(PaperDoor.center.x, 324);

        // Climb 1 lowest, climb 3 highest: the tower's three levels (paper).
        static readonly float[] BannerTop = { 206, 116, 26 }, BannerX = { 790, 797, 804 };

        static readonly Vector2 CampFeet = new Vector2(826, 446);
        static Vector2 StandFeet(int k) => Town ? TownHouse.Spots[k].Feet : PaperFeet[k];

        /// <summary>The layer the place is drawn on: under the paper shader, or as it is.</summary>
        static int PlaceLayer => SortingLayer.NameToID(Town ? "Default" : "Stage");
        /// <summary>The order of a thing standing in the city with its foot at `y`.</summary>
        static int TownOrder(float y) => -31000 + Mathf.RoundToInt(y * 2);

        // --- The painting and the light on it (Resources/Fx/TownCity.shader) ---

        static Material cityMaterial;
        static readonly int CityPlaceId = Shader.PropertyToID("_TownPlace"), CityCourtId = Shader.PropertyToID("_TownCourt"),
            CityAllId = Shader.PropertyToID("_TownAll"), CityEyeId = Shader.PropertyToID("_TownEye"),
            HouseId = Shader.PropertyToID("_House"), SheetId = Shader.PropertyToID("_Sheet");
        readonly Vector4[] cityPlace = new Vector4[ClimbTown.Places], cityCourt = new Vector4[ClimbTown.Places];
        static MaterialPropertyBlock houseBlock;
        float cityUp, cityShare, gate;

        void MakeTown()
        {
            var art = Art.Get("bg_climb_town");
            place.sprite = art;
            place.sortingLayerID = PlaceLayer;
            float s = Design.Width / Art.Size(art).x;
            place.transform.localScale = new Vector3(s, s, 1);
            if (cityMaterial == null)
            {
                var shader = Resources.Load<Shader>("Fx/TownCity");
                if (shader != null && shader.isSupported) cityMaterial = new Material(shader) { name = "city", hideFlags = HideFlags.DontSave };
                else Debug.LogWarning("The city's shader is missing: it shows with every light on.");
            }
            if (cityMaterial != null)
            {
                cityMaterial.SetTexture("_Card", Art.Get("bg_climb_town_night").texture);
                place.sharedMaterial = cityMaterial;
                Fx.BindTexture(place);
            }
            new ClimbVignette(Root, .26f).SendToBack();
        }

        // He looks round: the city turns a little about the row of masks with the pointer, the far part against the near one.
        const float EyeZoom = 1.012f;
        static readonly Vector2 EyeAbout = new Vector2(640, 474), EyeFar = new Vector2(6.5f, 3.4f);
        Vector2 eye;

        /// <summary>Where a point of the painting is on the screen now.</summary>
        Vector2 OnScreen(Vector2 p) => EyeAbout + (p - EyeAbout) * EyeZoom + eye * Mathf.Clamp((p.y - EyeAbout.y) / 414, -1, .6f);

        void StepEye(float dt)
        {
            var to = Vector2.zero;
            if (GameRoot.I.PointerDesign() is Vector2 at)
                to = new Vector2(-Mathf.Clamp((at.x - 640) / 640, -1, 1) * EyeFar.x, -Mathf.Clamp((at.y - 360) / 360, -1, 1) * EyeFar.y);
            eye = Vector2.Lerp(eye, to, 1 - Mathf.Exp(-dt * 3.2f));
        }

        static void Shift(VisualElement e, Vector2 by) => e.style.translate = new Translate(by.x, by.y);

        // --- The things that stand in it ---

        static readonly Dictionary<string, Sprite> props = new Dictionary<string, Sprite>();

        /// <summary>A picture as a sprite `wide` design px wide, standing on its foot; null without the art.</summary>
        static Sprite Prop(string key, float wide)
        {
            if (props.TryGetValue(key, out var s) && s != null) return s;
            var art = Art.Get(key);
            if (art == null) return null;
            var r = art.textureRect;
            s = Sprite.Create(art.texture, r, new Vector2(.5f, 0), r.width / (wide / Design.PixelsPerUnit), 0, SpriteMeshType.FullRect, Vector4.zero, false);
            s.hideFlags = HideFlags.DontSave;
            return props[key] = s;
        }

        // The plinth under each worn mask.
        static Sprite Pedestal => Town ? Prop("ui_town_plinth", 80) : null;

        sealed class House
        {
            public int Place;
            public SpriteRenderer Body;
            public VisualElement Hit, Tag;
            public Fx.Flow Smoke;
            public float Lit, Seen, Hover, Flash, Pop, PopSpeed;
            // What it was last told to be, to catch the moment it changes; Up: it has come into the picture.
            public bool WasLit, WasSeen, Up;
        }

        readonly House[] houses = new House[ClimbTown.Places];

        // Chimneys that smoke when lit: the place, and where on its model.
        static readonly (int place, float x, float y)[] Chimneys = { (MaskClimb.Fire, .72f, .03f) };

        /// <summary>Lit on the screen: a mask new to him waits until the city has shown it.</summary>
        static bool LitNow(int place) => P.Lit(place) && !(ClimbTown.IsMask(place) && ClimbStore.IsNew(place));
        static bool SeenNow(int place)
        {
            if (LitNow(place)) return true;
            var near = ClimbTown.NearOf(place);
            return near == null || System.Array.Exists(near, LitNow);
        }

        void MakeHouses()
        {
            houseBlock ??= new MaterialPropertyBlock();
            for (int i = 0; i < houses.Length; i++)
            {
                var spot = TownHouse.Spots[i];
                var h = houses[i] = new House { Place = i };
                var go = new GameObject("house " + spot.Key);
                go.transform.SetParent(stage, false);
                var r = h.Body = go.AddComponent<SpriteRenderer>();
                r.sprite = TownHouse.Of(i, true);
                r.sharedMaterial = TownHouse.Material ?? Fx.AlphaMaterial;
                Fx.BindTexture(r);
                r.sortingOrder = TownOrder(spot.Feet.y);
                r.GetPropertyBlock(houseBlock);
                houseBlock.SetVector(SheetId, TownHouse.SheetOf(i));
                r.SetPropertyBlock(houseBlock);
                go.transform.localScale = Vector3.zero;
            }
            // Hit areas from the back to the front, so the nearer of two houses takes the click.
            var back = new List<House>(houses);
            back.Sort((a, b) => TownHouse.Spots[a.Place].Feet.y.CompareTo(TownHouse.Spots[b.Place].Feet.y));
            foreach (var h in back)
            {
                int place = h.Place;
                var spot = TownHouse.Spots[place];
                float high = TownHouse.High(place), wide = spot.Wide * .92f;
                h.Hit = Ui.Rect(Root, spot.Feet.x - wide * .5f, spot.Feet.y - high * .96f, wide, high * .96f + 4, Color.clear);
                h.Hit.name = "room-stand-" + place;
                Hovers(h.Hit, place);
                Click(h.Hit, () => { if (SeenNow(place)) OpenCard(place); });
            }
            foreach (var h in back)
            {
                h.Tag = new VisualElement { name = "room-tag-box-" + h.Place, pickingMode = PickingMode.Ignore };
                Ui.Place(h.Tag, TownHouse.Spots[h.Place].Lip.x + (h.Place == MaskClimb.Fang ? 22 : h.Place == ClimbTown.Mender ? -14 : 0), TownHouse.Spots[h.Place].Lip.y);
                Root.Add(h.Tag);
            }
            MakeLamps();
            MakeFolk();
        }

        void Hovers(VisualElement e, int place)
        {
            e.pickingMode = PickingMode.Position;
            e.RegisterCallback<PointerEnterEvent>(_ => hover = place);
            e.RegisterCallback<PointerLeaveEvent>(_ => { if (hover == place) hover = -1; });
        }

        float HouseDue(int place) => brushed ? brushAt + .12f + (TownHouse.Spots[place].Court - new Vector2(628, 415)).magnitude / 1500f : 999;

        void StepTown(float dt)
        {
            StepEye(dt);
            cityUp = Mathf.MoveTowards(cityUp, brushed ? 1 : 0, dt / .8f);
            int alight = 0;
            foreach (var h in houses) if (h != null && h.WasLit) alight++;
            cityShare = Mathf.MoveTowards(cityShare, alight / (float)houses.Length, dt * .35f);
            float reach = 108 + 150 * cityShare;
            foreach (var h in houses)
            {
                if (h == null) continue;
                int p = h.Place;
                var spot = TownHouse.Spots[p];
                bool up = brushed && clock >= HouseDue(p), lit = LitNow(p), seen = SeenNow(p);
                if (up && !h.Up) { h.Up = true; h.WasLit = lit; h.WasSeen = seen; }
                if (h.Up && lit != h.WasLit) { h.WasLit = lit; if (lit) Wake(h); RefreshTags(); }
                if (h.Up && seen != h.WasSeen) { h.WasSeen = seen; if (seen) { h.Flash = .4f; h.PopSpeed = 1.6f; Sfx.Once("glint", .8f); } RefreshTags(); }
                h.Lit = Mathf.MoveTowards(h.Lit, h.Up && h.WasLit ? 1 : 0, dt / .9f);
                h.Seen = Mathf.MoveTowards(h.Seen, h.Up && h.WasSeen ? 1 : 0, dt / .7f);
                bool hot = h.WasSeen && (hover == p || shown == p);
                float was = h.Hover;
                h.Hover = Mathf.MoveTowards(h.Hover, hot ? 1 : 0, dt * 7);
                if (h.Hover != was && plateNames[p] != null)
                    plateNames[p].style.color = Color.Lerp(LitNow(p) ? ClimbSkin.Words : ClimbSkin.Quiet, ClimbSkin.Gold, h.Hover);
                h.Flash = Mathf.MoveTowards(h.Flash, 0, dt * 1.4f);
                h.PopSpeed += (-h.Pop * 240 - h.PopSpeed * 13) * dt;
                h.Pop += h.PopSpeed * dt;
                float light = h.Lit * h.Lit * (3 - 2 * h.Lit);
                cityPlace[p] = new Vector4(spot.Court.x, spot.Court.y, reach * (.25f + .75f * light), light);
                cityCourt[p] = new Vector4(spot.Round * .5f, h.Seen, h.Hover, h.Flash);
                // It folds up out of the painting, a little too far and back.
                float t = Mathf.Clamp01((clock - HouseDue(p)) / .46f), fold = t <= 0 ? 0 : 1 + 2.4f * Mathf.Pow(t - 1, 3) + 1.4f * Mathf.Pow(t - 1, 2);
                var at = OnScreen(spot.Feet);
                h.Body.transform.position = Design.World(at.x, at.y);
                h.Body.transform.localScale = new Vector3(1 + .03f * h.Hover - h.Pop * .5f, fold * (1 + .03f * h.Hover + h.Pop), 1);
                h.Body.GetPropertyBlock(houseBlock);
                houseBlock.SetVector(HouseId, new Vector4(light, h.Seen, h.Flash, h.Hover));
                h.Body.SetPropertyBlock(houseBlock);
                var by = at - spot.Feet;
                Shift(h.Hit, by);
                Shift(h.Tag, OnScreen(spot.Lip) - spot.Lip);
                h.Tag.style.opacity = Mathf.Clamp01((clock - HouseDue(p) - .25f) / .3f) * h.Seen;
                if (p < Kinds) stands[p].Top = OnScreen(TownHouse.SignAt(p)) - new Vector2(0, 2 * h.Hover);
                if (h.Smoke == null && h.Lit >= 1) Smoke(h);
            }
            gate = Mathf.MoveTowards(gate, plaqueHover && WornCount == 3 ? 1 : .25f + .1f * Mathf.Sin(clock * 1.4f), dt * 4);
            if (cityMaterial != null)
            {
                cityMaterial.SetVectorArray(CityPlaceId, cityPlace);
                cityMaterial.SetVectorArray(CityCourtId, cityCourt);
                cityMaterial.SetVector(CityAllId, new Vector4(cityShare, clock, cityUp * cityUp * (3 - 2 * cityUp), gate));
                cityMaterial.SetVector(CityEyeId, new Vector4(eye.x, eye.y, EyeZoom, EyeAbout.y));
            }
            StepLamps();
            StepFolk(dt, alight);
        }

        /// <summary>A place comes alive: colour climbs it, its light goes out over the houses round it, sparks and scraps fly.</summary>
        void Wake(House h)
        {
            var spot = TownHouse.Spots[h.Place];
            h.Flash = 1;
            h.Pop = -.1f;
            h.PopSpeed = 3.4f;
            var at = OnScreen(spot.Feet);
            Fx.Burst(stage, at.x, at.y - TownHouse.High(h.Place) * .4f, Fx.Tex.Spark, 26, new Fx.Emit
            {
                Speed = Fx.Val.Rand(60, 190), Angle = Fx.Val.Rand(200, 340), GravityY = 120, Scale = Fx.Val.Life(.5f, 0), Alpha = Fx.Val.Life(1, 0),
                Lifespan = Fx.Val.Rand(600, 1200), Tint = spot.Light, Add = true, Order = -29300
            });
            Splash(at - new Vector2(0, TownHouse.High(h.Place) * .5f), ClimbTown.IsMask(h.Place) ? h.Place : MaskClimb.Storm, 8);
            Sfx.Once("rare");
        }

        void Smoke(House h)
        {
            foreach (var (place, x, y) in Chimneys)
            {
                if (place != h.Place) continue;
                var spot = TownHouse.Spots[place];
                var at = OnScreen(spot.Feet + new Vector2((x - .5f) * spot.Wide, -(1 - y) * TownHouse.High(place)));
                h.Smoke = Fx.Stream(stage, at.x, at.y, Fx.Tex.Soft, new Fx.Emit
                {
                    SpeedY = Fx.Val.Rand(-20, -12), SpeedX = Fx.Val.Rand(3, 8), Scale = Fx.Val.Life(.08f, .34f),
                    AlphaOverLife = (t, _) => .20f * Mathf.Sin(t * Mathf.PI), Lifespan = 3200, Frequency = 380, Tint = 0xcbb9c6, Order = -29350
                });
            }
        }

        // --- Lamps along a street with both its ends lit ---

        sealed class Lamps { public TownStreet.Street Street; public Transform Root; public Vector2 Mid; public SpriteRenderer[] Halo, Bulb; public float Shown = -1; }
        readonly List<Lamps> lamps = new List<Lamps>();

        void MakeLamps()
        {
            foreach (var street in TownStreet.All)
            {
                var line = street.Line;
                float far = 0;
                for (int i = 1; i < line.Length; i++) far += (line[i] - line[i - 1]).magnitude;
                // A few steps onto the square need none: it is light there.
                if (far < 45) continue;
                int n = Mathf.Max(2, Mathf.RoundToInt(far / 13));
                var s = new Lamps { Street = street, Mid = line[line.Length / 2], Halo = new SpriteRenderer[n], Bulb = new SpriteRenderer[n] };
                s.Root = new GameObject("lamps").transform;
                s.Root.SetParent(stage, false);
                for (int i = 0; i < n; i++)
                {
                    // Left and right in turn, on the street's kerb.
                    float left = (i + .5f) / n * far;
                    int k = 1;
                    while (k < line.Length - 1 && left > (line[k] - line[k - 1]).magnitude) { left -= (line[k] - line[k - 1]).magnitude; k++; }
                    var step = (line[k] - line[k - 1]).normalized;
                    var at = line[k - 1] + step * left + new Vector2(-step.y, step.x * .7f) * (i % 2 == 0 ? 6.5f : -6.5f);
                    at = EyeAbout + (at - EyeAbout) * EyeZoom;
                    s.Halo[i] = Fx.Image(s.Root, Fx.Tex.Soft, at.x, at.y, 0xffa63e, 0, 1, true, -30900 + (int)at.y);
                    Stretch(s.Halo[i], 17, 14);
                    s.Bulb[i] = Fx.Image(s.Root, Fx.Tex.Soft, at.x, at.y - 1, 0xffedc0, 0, 1, true, -30899 + (int)at.y);
                    Stretch(s.Bulb[i], 5, 5);
                }
                lamps.Add(s);
            }
        }

        void StepLamps()
        {
            foreach (var s in lamps)
            {
                float to = Mathf.Min(s.Street.A == TownStreet.Square ? 1 : houses[s.Street.A].Lit, s.Street.B == TownStreet.Square ? 1 : houses[s.Street.B].Lit);
                if (to <= 0 && s.Shown <= 0) { if (s.Shown < 0) { s.Shown = 0; s.Root.gameObject.SetActive(false); } continue; }
                if (!s.Root.gameObject.activeSelf) s.Root.gameObject.SetActive(true);
                s.Shown = to;
                var by = eye * Mathf.Clamp((s.Mid.y - EyeAbout.y) / 414, -1, .6f);
                s.Root.localPosition = new Vector3(by.x, -by.y, 0) / Design.PixelsPerUnit;
                for (int i = 0; i < s.Halo.Length; i++)
                {
                    // They light one after another from the first end to the second.
                    float on = Mathf.Clamp01(to * 2 - i / (float)s.Halo.Length), twinkle = .84f + .16f * Mathf.Sin(clock * 2.1f + i * 1.9f + s.Mid.x);
                    var c = s.Halo[i].color; c.a = .55f * on * twinkle; s.Halo[i].color = c;
                    c = s.Bulb[i].color; c.a = on; s.Bulb[i].color = c;
                }
            }
        }

        // --- The people: two at first, one more with every place lit, each as far as the light goes ---

        sealed class Walker
        {
            public SpriteRenderer Body, Shade;
            public TownStreet.Way Way;
            public float Far, Speed, Rest, Shown, High, Side, Face = 1, Beat;
            public int Step = 1;
        }
        readonly List<Walker> folk = new List<Walker>();
        const int FolkCap = 16;

        void MakeFolk()
        {
            for (int i = 0; i < FolkCap; i++)
            {
                string who = TownHouse.Folk[i % TownHouse.Folk.Length];
                var art = Art.Get("ui_town_folk_" + who);
                if (art == null) return;
                var way = TownStreet.Ways[i % TownStreet.Ways.Count];
                var square = way.Stops.Find(s => s.place == TownStreet.Square);
                var w = new Walker { Way = way, Speed = Rand(12, 19), High = who == "child" ? .78f : Rand(.95f, 1.06f), Side = Rand(-2.5f, 2.5f), Beat = Rand(0, 6) };
                w.Far = Mathf.Lerp(square.from, square.to, Rand(.05f, .95f));
                w.Step = i % 2 == 0 ? 1 : -1;
                w.Shade = Fx.Image(stage, Fx.Tex.Soft, 0, 0, 0x1a0c18, 0, 1, false, -31650);
                Stretch(w.Shade, 19, 7);
                var go = new GameObject("folk " + who);
                go.transform.SetParent(stage, false);
                w.Body = go.AddComponent<SpriteRenderer>();
                w.Body.sprite = art;
                w.Body.sharedMaterial = Fx.AlphaMaterial;
                Fx.BindTexture(w.Body);
                w.Body.enabled = w.Shade.enabled = false;
                folk.Add(w);
            }
        }

        bool Lights(int place) => houses[place].Lit > .6f;

        void StepFolk(float dt, int alight)
        {
            for (int i = 0; i < folk.Count; i++)
            {
                var w = folk[i];
                w.Shown = Mathf.MoveTowards(w.Shown, i < alight && clock > brushAt + .7f ? 1 : 0, dt / .8f);
                if (w.Shown <= 0) { w.Body.enabled = w.Shade.enabled = false; continue; }
                w.Body.enabled = w.Shade.enabled = true;
                var (from, to) = w.Way.Open(Lights);
                if (w.Rest > 0) w.Rest -= dt;
                else
                {
                    w.Far += w.Step * w.Speed * dt;
                    w.Beat += dt * w.Speed * .55f;
                    if (w.Step < 0 && w.Far <= from || w.Step > 0 && w.Far >= to) { w.Far = Mathf.Clamp(w.Far, from, to); w.Step = -w.Step; w.Rest = Rand(1.5f, 5); }
                }
                var at = w.Way.At(w.Far, out var along);
                at += new Vector2(-along.y, along.x * .5f) * w.Side;
                if (Mathf.Abs(along.x) > .25f) w.Face = Mathf.MoveTowards(w.Face, Mathf.Sign(along.x) * w.Step, dt * 9);
                var on = OnScreen(at);
                float high = w.High * Mathf.Lerp(18, 29, Mathf.InverseLerp(180, 540, at.y)), full = Art.Size(w.Body.sprite).y, scale = high / (full * 164 / 180);
                float hop = w.Rest > 0 ? 0 : Mathf.Abs(Mathf.Sin(w.Beat));
                // Its feet are 8 of 180 px above the picture's foot.
                w.Body.transform.position = Design.World(on.x, on.y - (.5f - 8 / 180f) * full * scale - 1.3f * hop);
                w.Body.transform.localScale = new Vector3(scale * (Mathf.Abs(w.Face) < .15f ? .15f : w.Face), scale, 1);
                w.Body.transform.localRotation = Quaternion.Euler(0, 0, w.Rest > 0 ? 0 : 2.6f * Mathf.Sin(w.Beat));
                w.Body.sortingOrder = TownOrder(at.y);
                w.Body.color = new Color(.96f, .92f, .88f, w.Shown);
                w.Shade.transform.position = Design.World(on.x + 1.5f, on.y - .5f);
                w.Shade.sortingOrder = TownOrder(at.y) - 1;
                w.Shade.color = new Color(.10f, .05f, .09f, .42f * w.Shown);
            }
        }
    }
}
