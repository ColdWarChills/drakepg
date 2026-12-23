using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // The city itself (2026-12-22, one thing at a time since 2026-12-23; rules in Rules/ClimbTown.cs, places and streets in
    // Fx/MaskClimbTownHouse.cs). One painting of hundreds of small folded houses round a lit square, and on it a landmark for
    // each mask and each thing ink buys. A house is lit, or it is the next light, or it is part of the dark: scenery, nothing to
    // point at. The next light stands in a shaft of light on a ring that breathes, with the city's only strip under it: its name
    // and its price. Lit, colour climbs it and the small houses round it light up, so the city fills with light from the square
    // out; lamps come on along a street with both its ends lit and people walk as far as the light goes.
    public sealed partial class MaskClimbRoom
    {
        Transform stage;

        /// <summary>The order of a thing standing in the city with its foot at `y`.</summary>
        static int TownOrder(float y) => -31000 + Mathf.RoundToInt(y * 2);

        // --- The painting and the light on it (Resources/Fx/TownCity.shader) ---

        static Material cityMaterial;
        static readonly int CityPlaceId = Shader.PropertyToID("_TownPlace"), CityCourtId = Shader.PropertyToID("_TownCourt"),
            CityAllId = Shader.PropertyToID("_TownAll"), CityEyeId = Shader.PropertyToID("_TownEye"), CityWarmId = Shader.PropertyToID("_TownWarm"),
            HouseId = Shader.PropertyToID("_House"), SheetId = Shader.PropertyToID("_Sheet");
        readonly Vector4[] cityPlace = new Vector4[ClimbTown.Places], cityCourt = new Vector4[ClimbTown.Places];
        static MaterialPropertyBlock houseBlock;
        float cityUp, cityShare, gate, warm;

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
            // Lit: its colour. Next: it is the next light. The rest: under the pointer, its flash and its hop when it wakes.
            public float Lit, Next, Hover, Flash, Pop, PopSpeed;
            // Under the pointer, and one that is lit or can be: only those answer it.
            public bool Over, Live;
            public bool Hot => Over && Live;
        }

        readonly House[] houses = new House[ClimbTown.Places];
        // Paid for or won, but its light has not come on before his eyes yet.
        readonly bool[] held = new bool[ClimbTown.Places];
        VisualElement nextStrip, toldStrip;
        Label nextName, nextPrice;
        InkPot nextPot;
        SpriteRenderer shaft, pool;
        int shaftAt = -1;
        float toldLeft;

        /// <summary>Lit on the screen. The bell sells nothing on the one road: it only stands there and glows.</summary>
        bool LitNow(int place) => (place == ClimbTown.Bell ? P.RunDepth > 1 : P.Lit(place)) && !held[place];
        bool IsNext(int place) => next.Price > 0 && next.At == place;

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
                Tooltip.Attach(h.Hit, () => IsNext(place) ? P.Told(next) : (ClimbTown.NameOf(place), LitNow(place) ? DoesNow(place) : ComesBy(place) + ".\n" + Does(place)));
                Click(h.Hit, () =>
                {
                    if (IsNext(place)) LightNext();
                    else if (!ClimbTown.IsMask(place) || !LitNow(place)) return;
                    else if (SlotOf(place) >= 0) OpenMasks(SlotOf(place));
                    else ShowMask(place, false);
                });
            }
            shaft = new GameObject("shaft").AddComponent<SpriteRenderer>();
            shaft.transform.SetParent(stage, false);
            shaft.sprite = ShaftSprite();
            shaft.sharedMaterial = Fx.AdditiveMaterial;
            Fx.BindTexture(shaft);
            shaft.color = Color.clear;
            pool = Fx.Image(stage, Fx.Tex.Soft, 0, 0, 0xffffff, 0, 1, true, -31800);
            // The one strip in the city: what the next light is and what it costs.
            var plate = new ClimbPlate(Root, 0, 0, 23);
            nextStrip = plate;
            nextStrip.name = "room-next";
            nextName = plate.Word("", 15.5f, ClimbSkin.Words);
            Fonts.Heavy(nextName);
            nextPot = new InkPot(plate.Room(16, 16, 9), 0, 0, 16);
            nextPrice = plate.Word("", 15.5f, ClimbSkin.Words, 4);
            Fonts.Heavy(nextPrice);
            nextStrip.style.translate = new Translate(0, 0);
            Click(nextStrip, LightNext);
            MakeLamps();
            MakeFolk();
        }

        /// <summary>What a place does, in one line: a lit one now, a dark one with its first light.</summary>
        static string DoesNow(int place) => ClimbTown.ThingOf(place) is int t && t >= 0 ? ClimbGrowth.HeroWords(t, P.Hero[t]) : Does(place);
        static string Does(int place) => ClimbTown.IsMask(place) ? ClimbBook.LevelWords[place, 0]
            : place == ClimbTown.Bell ? "Deeper runs: harder, and more ink."
            : ClimbTown.ThingOf(place) is int t && t >= 0 ? ClimbGrowth.HeroWords(t, 1) : ClimbTown.Words(place);

        void RefreshHouses()
        {
            if (!town) return;
            // A dark one says what it is and how it comes; it does not answer the pointer as one to press does.
            foreach (var h in houses) h.Live = IsNext(h.Place) || LitNow(h.Place);
            bool any = next.Price > 0 && !lighting, can = CanPay(next);
            nextStrip.style.display = any ? DisplayStyle.Flex : DisplayStyle.None;
            if (!any) return;
            nextName.text = P.Told(next).Name;
            nextPrice.text = next.Price.ToString();
            nextPrice.style.color = can ? ClimbSkin.Words : ClimbSkin.Quiet;
            nextPot.Paint(PotBody, PotLine);
        }

        static float HouseDue(int place) => .12f + (TownHouse.Spots[place].Court - new Vector2(628, 415)).magnitude / 1500f;
        static float Ease01(float t) => t * t * (3 - 2 * t);

        void StepTown(float dt)
        {
            if (!town) return;
            StepEye(dt);
            cityUp = Mathf.MoveTowards(cityUp, 1, dt / .8f);
            int alight = 0;
            foreach (var h in houses) if (clock >= HouseDue(h.Place) && LitNow(h.Place)) alight++;
            cityShare = Mathf.MoveTowards(cityShare, alight / (float)houses.Length, dt * .35f);
            float reach = 108 + 150 * cityShare, breath = .5f + .5f * Mathf.Sin(clock * 2.1f);
            bool can = CanPay(next) && !Asked || lighting;
            warm = Mathf.MoveTowards(warm, can ? 1 : 0, dt * 4);
            foreach (var h in houses)
            {
                int p = h.Place;
                var spot = TownHouse.Spots[p];
                bool up = clock >= HouseDue(p), on = IsNext(p);
                h.Lit = Mathf.MoveTowards(h.Lit, up && LitNow(p) ? 1 : 0, dt / .9f);
                h.Next = Mathf.MoveTowards(h.Next, up && on && clock > .7f ? 1 : 0, dt / .4f);
                h.Hover = Mathf.MoveTowards(h.Hover, h.Hot ? 1 : 0, dt * 7);
                h.Flash = Mathf.MoveTowards(h.Flash, 0, dt * 1.4f);
                h.PopSpeed += (-h.Pop * 240 - h.PopSpeed * 13) * dt;
                h.Pop += h.PopSpeed * dt;
                float light = Ease01(h.Lit), known = Mathf.Max(h.Lit, h.Next);
                cityPlace[p] = new Vector4(spot.Court.x, spot.Court.y, reach * (.25f + .75f * light), light);
                cityCourt[p] = new Vector4(spot.Round * .5f, known, h.Next * (can ? .95f + .75f * breath + .4f * h.Hover : .42f + .12f * breath), h.Flash);
                // It folds up out of the painting, a little too far and back.
                float t = Mathf.Clamp01((clock - HouseDue(p)) / .46f), fold = t <= 0 ? 0 : 1 + 2.4f * Mathf.Pow(t - 1, 3) + 1.4f * Mathf.Pow(t - 1, 2);
                var at = OnScreen(spot.Feet);
                h.Body.transform.position = Design.World(at.x, at.y);
                h.Body.transform.localScale = new Vector3(1 + .03f * h.Hover - h.Pop * .5f, fold * (1 + .03f * h.Hover + h.Pop), 1);
                h.Body.GetPropertyBlock(houseBlock);
                houseBlock.SetVector(HouseId, new Vector4(light, known, h.Flash, h.Hover + h.Next * (1 - .6f * h.Lit) * (can ? .15f + .35f * breath : .1f)));
                h.Body.SetPropertyBlock(houseBlock);
                var by = at - spot.Feet;
                h.Hit.style.translate = new Translate(by.x, by.y);
                if (h.Smoke == null && h.Lit >= 1 && p == MaskClimb.Fire) Smoke(h);
            }
            gate = Mathf.MoveTowards(gate, climbKey.Hot ? 1 : .25f + .1f * Mathf.Sin(clock * 1.4f), dt * 4);
            if (cityMaterial != null)
            {
                cityMaterial.SetVectorArray(CityPlaceId, cityPlace);
                cityMaterial.SetVectorArray(CityCourtId, cityCourt);
                cityMaterial.SetVector(CityAllId, new Vector4(cityShare, clock, Ease01(cityUp), gate));
                cityMaterial.SetVector(CityEyeId, new Vector4(eye.x, eye.y, EyeZoom, EyeAbout.y));
                cityMaterial.SetFloat(CityWarmId, warm);
            }
            StepShaft(can, breath);
            StepTold(dt);
            StepLamps();
            StepFolk(dt, alight);
        }

        /// <summary>The light from the sky on the next place, warm when he can pay for it, pale when not, and its strip.</summary>
        void StepShaft(bool can, float breath)
        {
            int to = next.Price > 0 ? next.At : -1;
            if (shaftAt >= 0 && shaftAt != to && houses[shaftAt].Next <= 0) shaftAt = -1;
            if (shaftAt < 0) shaftAt = to;
            float k = shaftAt < 0 ? 0 : houses[shaftAt].Next;
            var c = Color.Lerp(new Color(.72f, .80f, 1), new Color(1, .74f, .36f), warm);
            // A lit house (a further step of it) and the bright front of the square need less of it.
            float soft = shaftAt < 0 ? 0 : Mathf.Lerp(1, .5f, houses[shaftAt].Lit) * Mathf.Lerp(1, .62f, Mathf.InverseLerp(250, 520, TownHouse.Spots[shaftAt].Feet.y));
            shaft.color = new Color(c.r, c.g, c.b, k * Mathf.Sqrt(soft) * (can ? .58f + .14f * breath : .20f));
            pool.color = new Color(c.r, c.g, c.b, k * soft * (can ? .34f + .12f * breath : .14f));
            if (shaftAt < 0) return;
            var spot = TownHouse.Spots[shaftAt];
            var at = OnScreen(spot.Court);
            float foot = at.y + spot.Round * .2f;
            shaft.transform.position = Design.World(at.x, foot);
            Stretch(shaft, spot.Round * 1.15f, foot + 40);
            // Just before a model, so it stands in the light; behind every house when this one is in colour already.
            shaft.sortingOrder = houses[shaftAt].Lit > .5f ? -31500 : TownOrder(spot.Feet.y) + 1;
            pool.transform.position = Design.World(at.x, at.y);
            Stretch(pool, spot.Round * 2.1f, spot.Round * 1.05f);
            if (nextStrip.style.display == DisplayStyle.None) return;
            var lip = OnScreen(spot.Lip);
            // Fang's neighbour and the rack's upper edge need a little room.
            nextStrip.style.left = lip.x - nextStrip.layout.width * .5f + (shaftAt == MaskClimb.Fang ? 22 : shaftAt == ClimbTown.Mender ? -14 : 0);
            nextStrip.style.top = lip.y - (shaftAt == ClimbTown.Well ? 14 : 0);
            nextStrip.style.opacity = nextStrip.layout.width > 0 ? houses[shaftAt].Next : 0;
        }

        static Sprite shaftSprite;

        /// <summary>A shaft of light standing on its foot: narrower toward the sky, soft at its sides, thinner the higher.</summary>
        static Sprite ShaftSprite()
        {
            if (shaftSprite != null) return shaftSprite;
            const int W = 96, H = 192;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "town shaft", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color[W * H];
            var noise = new System.Random(7);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = (y + .5f) / H, across = Mathf.Abs((x + .5f) / W * 2 - 1) / Mathf.Lerp(1, .52f, v);
                    float a = Ease01(Mathf.Clamp01((1 - across) * 1.7f)) * Mathf.Lerp(1, .30f, v) * Ease01(Mathf.Clamp01(v / .10f)) * Ease01(Mathf.Clamp01((1 - v) / .2f));
                    px[y * W + x] = new Color(1, 1, 1, Mathf.Clamp01(a + ((float)noise.NextDouble() - .5f) / 200));
                }
            tex.SetPixels(px);
            tex.Apply(false, true);
            shaftSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(.5f, 0), 100, 0, SpriteMeshType.FullRect);
            shaftSprite.hideFlags = HideFlags.DontSave;
            return shaftSprite;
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

        void Sparks(Vector2 at, int n, float slow, float fast, long tint) => Fx.Burst(stage, at.x, at.y, Fx.Tex.Spark, n, new Fx.Emit
        {
            Speed = Fx.Val.Rand(slow, fast), Angle = Fx.Val.Rand(200, 340), GravityY = 120, Scale = Fx.Val.Life(.5f, 0), Alpha = Fx.Val.Life(1, 0),
            Lifespan = Fx.Val.Rand(600, 1200), Tint = tint, Add = true, Order = -29300
        });

        /// <summary>What the light just brought, on a strip over its house for a moment.</summary>
        void Tell(int place, string name, string line)
        {
            toldStrip?.RemoveFromHierarchy();
            toldStrip = null;
            if (!town) return;
            var at = OnScreen(TownHouse.Spots[place].Feet) - new Vector2(0, TownHouse.High(place) + 16);
            var s = toldStrip = new VisualElement { name = "room-told", pickingMode = PickingMode.Ignore };
            Ui.Place(s, 0, Mathf.Max(108, at.y) - 57);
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
