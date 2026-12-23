using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // The city itself (2026-12-22, won back place by place since 2026-12-23; rules in Rules/ClimbTown.cs and ClimbProgress,
    // places and streets in Fx/MaskClimbTownHouse.cs). One painting of hundreds of small folded houses round a lit square, and
    // on it a landmark for each mask and each thing he can win. A house is his and lit, or it is open (its court glows orange
    // under a pin and its monsters, MaskClimbRoomPins.cs), or it is part of the dark. Won, colour climbs it and the small
    // houses round it light up, so the city fills with light from the square out; lamps come on along a street with both its
    // ends lit and people walk as far as the light goes.
    public sealed partial class MaskClimbRoom
    {
        Transform stage;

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

        void MakeStage()
        {
            stage = new GameObject("Room stage").transform;
            stage.SetParent(World, false);
            var ground = new GameObject("place").AddComponent<SpriteRenderer>();
            ground.transform.SetParent(stage, false);
            ground.sortingOrder = -32000;
            ground.transform.position = Design.World(640, 360, 5);
            MaskClimbScreen.PaperBits(out dot, out _, out _);
            if (!town)
            {
                ground.sprite = Art.White;
                ground.color = Design.Hex(0x17131f);
                ground.transform.localScale = new Vector3(1280, 720, 1);
                Stretch(Fx.Image(stage, Fx.Tex.Soft, rowFeet.x, rowFeet.y, 0xffb45e, .22f, 1, true, -31900), 900, 420);
                return;
            }
            var art = Art.Get("bg_climb_town");
            ground.sprite = art;
            float s = Design.Width / Art.Size(art).x;
            ground.transform.localScale = new Vector3(s, s, 1);
            if (cityMaterial == null)
            {
                var shader = Resources.Load<Shader>("Fx/TownCity");
                if (shader != null && shader.isSupported) cityMaterial = new Material(shader) { name = "city", hideFlags = HideFlags.DontSave };
                else Debug.LogWarning("The city's shader is missing: it shows with every light on.");
            }
            if (cityMaterial != null)
            {
                cityMaterial.SetTexture("_Card", Art.Get("bg_climb_town_night").texture);
                ground.sharedMaterial = cityMaterial;
                Fx.BindTexture(ground);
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

        static void Stretch(SpriteRenderer r, float w, float h)
        {
            if (r == null || r.sprite == null) return;
            var size = r.sprite.bounds.size * Design.PixelsPerUnit;
            r.transform.localScale = new Vector3(w / Mathf.Max(1, size.x), h / Mathf.Max(1, size.y), 1);
        }

        /// <summary>Keeps a strip's middle at `x` when its words change (its own half-width shift lags behind them).</summary>
        static void Centre(VisualElement e, Func<float> x)
        {
            e.style.translate = new Translate(0, 0);
            e.RegisterCallback<GeometryChangedEvent>(_ => e.style.left = x() - e.layout.width * .5f);
        }

        // --- The houses ---

        sealed class House
        {
            public int Place;
            public SpriteRenderer Body;
            public VisualElement Hit;
            public Fx.Flow Smoke;
            // Lit: its colour. Open: it can be fought for. The rest: under the pointer, its flash and its hop when it wakes.
            public float Lit, Open, Hover, Flash, Pop, PopSpeed;
            // Under the pointer, and one that is his or open: only those answer it.
            public bool Over, Live;
            public bool Hot => Over && Live;
        }

        readonly House[] houses = new House[ClimbTown.Places];
        // Won, but its light has not come on before his eyes yet.
        readonly bool[] held = new bool[ClimbTown.Places];
        VisualElement toldStrip;
        float toldLeft;

        /// <summary>Lit on the screen.</summary>
        bool LitNow(int place) => P.Free(place) && !held[place];

        void MakeHouses()
        {
            if (!town) return;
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
                h.Hit.name = "room-house-" + place;
                h.Hit.RegisterCallback<PointerEnterEvent>(_ => h.Over = true);
                h.Hit.RegisterCallback<PointerLeaveEvent>(_ => h.Over = false);
                // An open one says its name on its own strip.
                Tooltip.Attach(h.Hit, () => LitNow(place) ? (ClimbTown.NameOf(place), P.WinWords(place)) : OpenNow(place) ? ("", "") : (ClimbTown.NameOf(place), "Still dark"));
                Click(h.Hit, () =>
                {
                    if (OpenNow(place)) Fight(place);
                    else if (LitNow(place) && P.Dots(place).All > 0) ShowHouse(place);
                });
            }
            var tower = Ui.Rect(Root, 580, 30, 116, 176, Color.clear);
            tower.name = "room-tower";
            tower.RegisterCallback<PointerEnterEvent>(_ => towerOver = true);
            tower.RegisterCallback<PointerLeaveEvent>(_ => towerOver = false);
            Tooltip.Attach(tower, () => P.TowerOpen ? ("", "") : (ClimbTown.NameOf(ClimbTown.Tower), ""));
            Click(tower, () => { if (P.TowerOpen) Fight(ClimbTown.Tower); });
            MakeDots();
            MakeLamps();
            MakeFolk();
        }

        bool towerOver;
        /// <summary>A pin stands over it.</summary>
        bool OpenNow(int place)
        {
            foreach (var p in pins) if (p.Place == place && !p.Taken && clock >= p.Due) return true;
            return false;
        }

        void RefreshHouses()
        {
            if (!town) return;
            // A dark one says what it is; it does not answer the pointer as one to press does.
            foreach (var h in houses) h.Live = OpenNow(h.Place) || LitNow(h.Place) && P.Dots(h.Place).All > 0;
        }

        static float HouseDue(int place) => .12f + (TownHouse.Spots[place].Court - new Vector2(628, 415)).magnitude / 1500f;
        static float Ease01(float t) => t * t * (3 - 2 * t);

        void StepTown(float dt)
        {
            if (!town) return;
            if (!leaving) StepEye(dt);
            RefreshHouses();
            cityUp = Mathf.MoveTowards(cityUp, 1, dt / .8f);
            int alight = 0;
            foreach (var h in houses) if (clock >= HouseDue(h.Place) && LitNow(h.Place)) alight++;
            cityShare = Mathf.MoveTowards(cityShare, alight / (float)houses.Length, dt * .35f);
            float reach = 108 + 150 * cityShare, breath = .5f + .5f * Mathf.Sin(clock * 2.1f);
            foreach (var h in houses)
            {
                int p = h.Place;
                var spot = TownHouse.Spots[p];
                bool up = clock >= HouseDue(p), on = OpenNow(p) || held[p];
                h.Lit = Mathf.MoveTowards(h.Lit, up && LitNow(p) ? 1 : 0, dt / .9f);
                h.Open = Mathf.MoveTowards(h.Open, up && on ? 1 : 0, dt / .4f);
                h.Hover = Mathf.MoveTowards(h.Hover, h.Hot ? 1 : 0, dt * 7);
                h.Flash = Mathf.MoveTowards(h.Flash, 0, dt * 1.4f);
                h.PopSpeed += (-h.Pop * 240 - h.PopSpeed * 13) * dt;
                h.Pop += h.PopSpeed * dt;
                float light = Ease01(h.Lit), known = Mathf.Max(h.Lit, .72f * h.Open);
                cityPlace[p] = new Vector4(spot.Court.x, spot.Court.y, reach * (.25f + .75f * light), light);
                cityCourt[p] = new Vector4(spot.Round * .5f, known, h.Open * (1 - light) * (.95f + .45f * breath + .6f * h.Hover), h.Flash);
                // It folds up out of the painting, a little too far and back.
                float t = Mathf.Clamp01((clock - HouseDue(p)) / .46f), fold = t <= 0 ? 0 : 1 + 2.4f * Mathf.Pow(t - 1, 3) + 1.4f * Mathf.Pow(t - 1, 2);
                var at = OnScreen(spot.Feet);
                h.Body.transform.position = Design.World(at.x, at.y);
                h.Body.transform.localScale = new Vector3(1 + .03f * h.Hover - h.Pop * .5f, fold * (1 + .03f * h.Hover + h.Pop), 1);
                h.Body.GetPropertyBlock(houseBlock);
                houseBlock.SetVector(HouseId, new Vector4(light, known, h.Flash, h.Hover));
                h.Body.SetPropertyBlock(houseBlock);
                var by = at - spot.Feet;
                h.Hit.style.translate = new Translate(by.x, by.y);
                if (h.Smoke == null && h.Lit >= 1 && p == MaskClimb.Fire) Smoke(h);
            }
            gate = Mathf.MoveTowards(gate, P.TowerOpen ? towerOver ? 1 : .7f + .2f * Mathf.Sin(clock * 2.1f) : .25f + .1f * Mathf.Sin(clock * 1.4f), dt * 4);
            if (cityMaterial != null)
            {
                cityMaterial.SetVectorArray(CityPlaceId, cityPlace);
                cityMaterial.SetVectorArray(CityCourtId, cityCourt);
                cityMaterial.SetVector(CityAllId, new Vector4(cityShare, clock, Ease01(cityUp), gate));
                cityMaterial.SetVector(CityEyeId, new Vector4(eye.x, eye.y, EyeZoom, EyeAbout.y));
            }
            StepTold(dt);
            StepLamps();
            StepFolk(dt, alight);
        }

        // --- Lighting it ---

        /// <summary>A place comes alive: colour climbs it, its light goes out over the houses round it, sparks fly.</summary>
        void Wake(int place)
        {
            Sfx.Once("rare");
            if (!town) return;
            var h = houses[place];
            h.Flash = 1;
            h.Pop = -.1f;
            h.PopSpeed = 3.4f;
            if (ClimbTown.IsMask(place)) { figs[place].Pop = -.12f; figs[place].PopSpeed = 4; }
            var at = OnScreen(TownHouse.Spots[place].Feet) - new Vector2(0, TownHouse.High(place) * .4f);
            Sparks(at, 30, 60, 210, TownHouse.Spots[place].Light);
            Sparks(at, 14, 40, 150, 0xfff0c8);
        }

        /// <summary>The ink for another dot has reached its house.</summary>
        void Grow(int place)
        {
            Sfx.Once("levelup");
            if (!town) return;
            var h = houses[place];
            h.Flash = .8f;
            h.PopSpeed = 2.6f;
            Sparks(OnScreen(TownHouse.Spots[place].Feet) - new Vector2(0, TownHouse.High(place) * .4f), 22, 50, 180, TownHouse.Spots[place].Light);
        }

        void Sparks(Vector2 at, int n, float slow, float fast, long tint) => Fx.Burst(stage, at.x, at.y, Fx.Tex.Spark, n, new Fx.Emit
        {
            Speed = Fx.Val.Rand(slow, fast), Angle = Fx.Val.Rand(200, 340), GravityY = 120, Scale = Fx.Val.Life(.5f, 0), Alpha = Fx.Val.Life(1, 0),
            Lifespan = Fx.Val.Rand(600, 1200), Tint = tint, Add = true, Order = -29300
        });

        /// <summary>The place he just won, its name and what it does, on a strip for a moment: over its house, or under one low in
        /// the picture, where the ground is dark and no pin stands.</summary>
        void Tell(int place, string name, string line)
        {
            toldStrip?.RemoveFromHierarchy();
            toldStrip = null;
            if (!town) return;
            var at = OnScreen(TownHouse.Spots[place].Feet) - new Vector2(0, TownHouse.High(place) + 16);
            var s = toldStrip = new VisualElement { name = "room-told", pickingMode = PickingMode.Ignore };
            var feet = OnScreen(TownHouse.Spots[place].Feet);
            Ui.Place(s, 0, feet.y > 400 ? feet.y + 62 : Mathf.Max(108, at.y) - 57);
            s.style.height = 57;
            s.style.alignItems = Align.Center;
            s.style.paddingLeft = s.style.paddingRight = 22;
            s.style.paddingTop = 4;
            s.style.opacity = 0;
            var card = new ClimbStrip(s) { Slant = 9 };
            card.style.left = card.style.right = card.style.top = card.style.bottom = 0;
            foreach (var (text, size, title) in new[] { (name, 21f, true), (line, 15f, false) })
            {
                var l = Ui.Text(s, 0, 0, text, size, ClimbSkin.Words, !title);
                l.style.position = Position.Relative;
                if (title) Fonts.Title(l);
            }
            Root.Add(s);
            // Kept inside the screen once its width is known.
            Centre(s, () => Mathf.Clamp(at.x, s.layout.width * .5f + 14, 1266 - s.layout.width * .5f));
            toldLeft = 2.6f;
        }

        void StepTold(float dt)
        {
            if (toldStrip == null) return;
            toldLeft -= dt;
            toldStrip.style.opacity = Mathf.Min(Mathf.Clamp01((2.6f - toldLeft) / .18f), Mathf.Clamp01(toldLeft / .3f));
            if (toldLeft > 0) return;
            toldStrip.RemoveFromHierarchy();
            toldStrip = null;
        }

        void Smoke(House h)
        {
            var spot = TownHouse.Spots[h.Place];
            var at = OnScreen(spot.Feet + new Vector2(.22f * spot.Wide, -.97f * TownHouse.High(h.Place)));
            h.Smoke = Fx.Stream(stage, at.x, at.y, Fx.Tex.Soft, new Fx.Emit
            {
                SpeedY = Fx.Val.Rand(-20, -12), SpeedX = Fx.Val.Rand(3, 8), Scale = Fx.Val.Life(.08f, .34f),
                AlphaOverLife = (t, _) => .20f * Mathf.Sin(t * Mathf.PI), Lifespan = 3200, Frequency = 380, Tint = 0xcbb9c6, Order = -29350
            });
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
                w.Shown = Mathf.MoveTowards(w.Shown, i < alight && clock > .7f ? 1 : 0, dt / .8f);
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
