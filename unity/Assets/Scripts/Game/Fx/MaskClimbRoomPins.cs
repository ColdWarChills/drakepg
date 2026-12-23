using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // What stands on the city's dark places (2026-12-23). Over an open one a pin, as on a map: an orange ring with the mask or
    // the thing that is locked in there, its point on the house; the monsters that hold it stand round its court; its name is
    // on a strip under them, with what he wins there while he points at it. In every other dark place a pair of eyes blinks.
    // Under a lit house its dots, and a small gold arrow when his ink pays for the next one. Everything here is drawn or a
    // picture the fight has; the rules are ClimbProgress.OpenPlaces and Dots.
    public sealed partial class MaskClimbRoom
    {
        static readonly Color PinFire = Design.Hex(0xff8a30), PinInside = Design.Hex(0x1e152a);
        const float PinPoint = 17;

        sealed class Pin
        {
            public int Place;
            // Its house's court and how wide that is; where its point is; its disc.
            public Vector2 Court, Tip;
            public float Round, R;
            public VisualElement Disc, Glow, Hit, Strip;
            public Label Line;
            public readonly List<Beast> Beasts = new List<Beast>();
            // When it drops in (never yet: infinity), how far it has, under the pointer, how far its monsters have run (-1: they stand).
            public float Due, Shown, Hover, Off = -1;
            public bool Over, Landed;
            // A place he has just won: only its monsters are still there.
            public bool Taken;
        }

        sealed class Beast
        {
            public Transform Root;
            public SpriteRenderer Body, Shade;
            public SpriteRenderer[] Rim;
            public Vector2 At;
            public float High, Phase, Pace, Wide;
            public bool Small;
        }

        readonly List<Pin> pins = new List<Pin>();
        readonly List<(VisualElement e, Vector2 at, float beat)> eyes = new List<(VisualElement, Vector2, float)>();
        VisualElement pinLayer, eyeLayer;

        static readonly string[][] SmallOnes = { new[] { "mini_climb_sprout", "mini_climb_toadstool" }, new[] { "mini_climb_puff", "mini_climb_tadpole" }, new[] { "mini_climb_snowball", "mini_climb_ember" } };

        /// <summary>The pins as the save has them; those that only opened with a place not yet shown wait for it.</summary>
        void MakePins()
        {
            foreach (var p in pins) foreach (var b in p.Beasts) if (b.Root != null) Object.Destroy(b.Root.gameObject);
            pins.Clear();
            if (pinLayer == null)
            {
                eyeLayer = Layer("room-eyes");
                pinLayer = Layer("room-pins");
            }
            pinLayer.Clear();
            int tier = FightTier, nth = 0;
            foreach (int place in fresh) AddPin(place, tier == 1 ? 1 : tier - 1, nth++, true);
            var before = OpenBefore();
            foreach (int place in P.OpenPlaces())
            {
                var pin = AddPin(place, place == ClimbTown.Tower ? 3 : tier, nth++, false);
                pin.Due = before.Contains(place) && !ClimbStore.FusionOwed ? .55f + .13f * pins.Count : float.PositiveInfinity;
            }
            MakeEyes();
            MakeCue();
        }

        VisualElement Layer(string name)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore, name = name };
            Ui.Place(e, 0, 0);
            Ui.Size(e, 1280, 720);
            Root.Add(e);
            return e;
        }

        /// <summary>What was open while the places he has not been shown yet were still dark.</summary>
        List<int> OpenBefore()
        {
            var open = new List<int>();
            foreach (int p in ClimbTown.Order) if (open.Count < ClimbTown.OpenAtOnce && (!P.Free(p) || fresh.Contains(p))) open.Add(p);
            if (open.Count == 0) open.Add(ClimbTown.Tower);
            return open;
        }

        /// <summary>The pins that waited drop in now; where two masks are to be put together first, after that.</summary>
        void DropPins()
        {
            if (ClimbStore.FusionOwed) return;
            float due = clock;
            foreach (var p in pins) if (!p.Taken && float.IsPositiveInfinity(p.Due)) { p.Due = due; due += .13f; }
            MakeEyes();
        }

        Pin AddPin(int place, int tier, int nth, bool taken)
        {
            var pin = new Pin { Place = place, Taken = taken };
            pins.Add(pin);
            if (place == ClimbTown.Tower) { pin.Court = new Vector2(637, 322); pin.Round = 128; pin.Tip = new Vector2(637, 150); pin.R = 46; }
            else if (town)
            {
                var spot = TownHouse.Spots[place];
                pin.Court = spot.Court;
                pin.Round = spot.Round;
                pin.R = PinR(spot);
                pin.Tip = TipOf(place);
            }
            else { pin.Court = new Vector2(340 + nth * 300, 250); pin.Round = 100; pin.Tip = new Vector2(340 + nth * 300, 200); pin.R = 40; }
            MakeBeasts(pin, tier, nth);
            if (taken) return pin;
            float r = pin.R, w = 2 * r + 20, h = 2 * r + PinPoint + 20;
            var tip = new Vector2(r + 10, 2 * r + PinPoint + 10);
            pin.Glow = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(pin.Glow, pin.Tip.x - r * 2.2f, pin.Tip.y - PinPoint - r * 3.2f);
            Ui.Size(pin.Glow, r * 4.4f, r * 4.4f);
            pin.Glow.generateVisualContent += ctx => ClimbRack.Glow(ctx, new Vector2(r * 2.2f, r * 2.2f), r * 2.1f, r * 2.1f, new Color(1, .48f, .12f, .5f));
            pinLayer.Add(pin.Glow);
            var disc = pin.Disc = new VisualElement { pickingMode = PickingMode.Ignore, name = "room-pin-disc-" + place };
            Ui.Place(disc, pin.Tip.x - tip.x, pin.Tip.y - tip.y);
            Ui.Size(disc, w, h);
            disc.style.transformOrigin = new TransformOrigin(tip.x, tip.y);
            disc.style.opacity = 0;
            disc.generateVisualContent += ctx =>
            {
                var p = ctx.painter2D;
                var mid = new Vector2(r + 10, r + 10);
                void Shape(Vector2 by, Color c)
                {
                    p.fillColor = c;
                    p.BeginPath();
                    p.Arc(mid + by, r, 0, 360);
                    p.ClosePath();
                    p.Fill();
                    p.BeginPath();
                    p.MoveTo(mid + by + new Vector2(-r * .52f, r * .80f));
                    p.LineTo(mid + by + new Vector2(r * .52f, r * .80f));
                    p.LineTo(tip + by);
                    p.ClosePath();
                    p.Fill();
                }
                Shape(new Vector2(1, 3), new Color(.02f, .01f, .04f, .30f));
                Shape(new Vector2(2, 5), new Color(.02f, .01f, .04f, .30f));
                Shape(Vector2.zero, PinFire);
                p.fillColor = PinInside;
                p.BeginPath();
                p.Arc(mid, r - 3.4f, 0, 360);
                p.ClosePath();
                p.Fill();
            };
            if (ClimbTown.IsMask(place)) new ClimbMask(disc, r + 10, r + 11, r * 1.6f, place);
            else if (place == ClimbTown.Tower) Ui.Image(disc, r + 10, r + 10 + r * .22f, r * 1.9f, r * 1.9f, "ui_town_boss_3", .5f, .5f);
            else TownHouse.Picture(disc, r + 10, r + 9, r * 1.42f, place, true);
            pinLayer.Add(disc);
            MakeStrip(pin);
            pin.Hit = Ui.Rect(pinLayer, pin.Tip.x - r - 4, pin.Tip.y - PinPoint - 2 * r - 4, 2 * r + 8, 2 * r + PinPoint + 4, Color.clear);
            pin.Hit.name = "room-pin-" + place;
            pin.Hit.RegisterCallback<PointerEnterEvent>(_ => { pin.Over = true; Sfx.Once("tick", 1.1f, .08f); });
            pin.Hit.RegisterCallback<PointerLeaveEvent>(_ => pin.Over = false);
            Click(pin.Hit, () => Fight(place));
            // The tower is no house with a place of its own to point at.
            if (place != ClimbTown.Tower && town) return pin;
            var ground = Ui.Rect(pinLayer, pin.Court.x - 70, pin.Court.y - 60, 140, 110, Color.clear);
            ground.RegisterCallback<PointerEnterEvent>(_ => pin.Over = true);
            ground.RegisterCallback<PointerLeaveEvent>(_ => pin.Over = false);
            Click(ground, () => Fight(place));
            return pin;
        }

        static float PinR(TownHouse.Spot spot) => Mathf.Clamp(spot.Round * .3f, 32, 38);
        /// <summary>The upper edge of a place's name, under the feet of its small monsters.</summary>
        static float NameTop(Vector2 court, float round) => court.y + Mathf.Max(round, 80) * .27f + 7;
        const float NameHigh = 26;

        /// <summary>Where a pin's point is: on its house, with room for the disc under the upper edge of the screen; a little
        /// lower where the name of an open place above it would lie on the disc.</summary>
        static Vector2 TipOf(int place)
        {
            var spot = TownHouse.Spots[place];
            float r = PinR(spot), high = 2 * r + PinPoint;
            float y = Mathf.Max(high + 30, spot.Feet.y - TownHouse.High(place) * .62f), low = 0;
            foreach (int other in P.OpenPlaces())
            {
                if (other == place || other == ClimbTown.Tower) continue;
                var o = TownHouse.Spots[other];
                float wide = ClimbTown.NameOf(other).Length * 4.8f + 16, top = NameTop(o.Court, o.Round);
                if (Mathf.Abs(o.Court.x - spot.Feet.x) < wide + r && top < y && top + NameHigh > y - high) low = Mathf.Max(low, top + NameHigh + 2 - (y - high));
            }
            return new Vector2(spot.Feet.x, y + low);
        }

        /// <summary>Its name under its monsters, and what he wins there while he points at it.</summary>
        void MakeStrip(Pin pin)
        {
            float top = NameTop(pin.Court, pin.Round);
            var s = pin.Strip = new VisualElement { pickingMode = PickingMode.Ignore, name = "room-pin-name-" + pin.Place };
            Ui.Place(s, 0, top);
            s.style.alignItems = Align.Center;
            s.style.paddingLeft = s.style.paddingRight = 15;
            s.style.paddingTop = 1;
            s.style.paddingBottom = 3;
            s.style.opacity = 0;
            var card = new ClimbStrip(s) { Slant = 7 };
            card.style.left = card.style.right = card.style.top = card.style.bottom = 0;
            var name = Ui.Text(s, 0, 0, ClimbTown.NameOf(pin.Place), 17, ClimbSkin.Words, true);
            name.style.position = Position.Relative;
            Fonts.Heavy(name);
            pin.Line = Ui.Text(s, 0, 0, P.WinWords(pin.Place), 14.5f, ClimbSkin.Words, false);
            pin.Line.style.position = Position.Relative;
            pin.Line.style.display = DisplayStyle.None;
            pinLayer.Add(s);
            float x = pin.Court.x;
            Centre(s, () => Mathf.Clamp(x, s.layout.width * .5f + 12, 1268 - s.layout.width * .5f));
        }

        // --- The monsters round it ---

        // Where they stand on the court, in shares of its width: the big ones, then the small ones in front.
        static readonly Vector2[] BigAt = { new Vector2(.50f, .04f), new Vector2(-.52f, .08f) },
            SmallAt = { new Vector2(-.40f, .15f), new Vector2(-.13f, .23f), new Vector2(.17f, .27f), new Vector2(.42f, .18f) };

        void MakeBeasts(Pin pin, int tier, int nth)
        {
            float wide = Mathf.Max(96, pin.Round), deep = Mathf.Max(80, pin.Round), small = Mathf.Clamp(pin.Round * .36f, 33, 43), big = Mathf.Clamp(pin.Round * .62f, 58, 78);
            var walkers = MaskClimb.WalkersOf(tier, 1 + nth % 3);
            // One big one, two where the court has the room for them and the second would not stand on the masks' stands.
            for (int i = 0; i < (pin.Round > 115 && (pin.Court.x < 500 || pin.Court.x - wide > 790) ? 2 : 1); i++)
                AddBeast(pin, MonsterPicture(walkers[(nth + i) % walkers.Count], tier), pin.Court + new Vector2(BigAt[i].x * wide, BigAt[i].y * deep), big, false);
            var kind = SmallOnes[tier - 1][nth % 2];
            for (int i = 0; i < (pin.Round > 115 ? 3 : 4); i++) AddBeast(pin, kind, pin.Court + new Vector2(SmallAt[i].x * wide, SmallAt[i].y * deep), small * (i % 2 == 0 ? 1 : 1.1f), true);
        }

        static string MonsterPicture(int source, int tier)
        {
            string key = "mon_climb_" + Tower.FloorDef(source).MonsterId;
            return Art.Has(key + "_" + tier) ? key + "_" + tier : key;
        }

        void AddBeast(Pin pin, string picture, Vector2 at, float high, bool isSmall)
        {
            var art = Art.Has(picture) ? Art.Get(picture) : null;
            if (art == null) return;
            var b = new Beast { At = at, High = high, Small = isSmall, Phase = Rand(0, 6), Pace = Rand(.8f, 1.2f), Wide = isSmall ? high * .7f : high * .9f };
            b.Root = new GameObject("room monster").transform;
            b.Root.SetParent(stage, false);
            int order = TownOrder(at.y);
            b.Shade = Fx.Image(stage, Fx.Tex.Soft, 0, 0, 0x0a0410, 0, 1, false, order - 1);
            b.Shade.transform.SetParent(b.Root, false);
            b.Shade.transform.localPosition = Vector3.zero;
            Stretch(b.Shade, b.Wide * 1.15f, b.Wide * .34f);
            // Its foot at the root: the pictures leave 7 % free under it.
            float scale = high / (Art.Size(art).y * .92f), lift = (.5f - .07f) * Art.Size(art).y * scale / Design.PixelsPerUnit;
            SpriteRenderer Part(Material m, Vector2 by, Color c, int at1)
            {
                var r = new GameObject("part").AddComponent<SpriteRenderer>();
                r.transform.SetParent(b.Root, false);
                r.sprite = art;
                r.sharedMaterial = m;
                Fx.BindTexture(r);
                r.sortingOrder = at1;
                r.color = c;
                r.transform.localScale = new Vector3(scale, scale, 1);
                r.transform.localPosition = new Vector3(by.x / Design.PixelsPerUnit, lift + by.y / Design.PixelsPerUnit, 0);
                return r;
            }
            // The pale cut edge of the fight's figures.
            var edge = new Color(.98f, .94f, .86f, 0);
            const float Cut = 1.5f;
            b.Rim = new[] { Part(Fx.FillMaterial, new Vector2(Cut, Cut), edge, order), Part(Fx.FillMaterial, new Vector2(-Cut, Cut), edge, order),
                Part(Fx.FillMaterial, new Vector2(Cut, -Cut), edge, order), Part(Fx.FillMaterial, new Vector2(-Cut, -Cut), edge, order) };
            b.Body = Part(Fx.AlphaMaterial, Vector2.zero, new Color(1, 1, 1, 0), order + 1);
            pin.Beasts.Add(b);
        }

        /// <summary>The monsters of a place he won run off into the dark.</summary>
        void RunOff(int place)
        {
            foreach (var p in pins) if (p.Taken && p.Place == place) p.Off = 0;
        }

        void ClearTaken()
        {
            foreach (var p in pins) if (p.Taken && p.Off < 0) p.Off = 0;
        }

        void StepPins(float dt)
        {
            bool firstTime = !ClimbStore.Learned(ClimbLesson.Pin);
            float breath = .5f + .5f * Mathf.Sin(clock * 2.1f);
            foreach (var p in pins)
            {
                p.Shown = Mathf.MoveTowards(p.Shown, p.Taken || clock >= p.Due ? 1 : 0, dt / .34f);
                bool over = !p.Taken && panel == null && !leaving && (p.Over || p.Place < houses.Length && houses[p.Place] is House h && h.Over);
                p.Hover = Mathf.MoveTowards(p.Hover, over ? 1 : 0, dt * 7);
                if (p.Off >= 0) p.Off += dt / .6f;
                foreach (var b in p.Beasts) StepBeast(p, b);
                if (p.Taken) continue;
                var by = OnScreen(p.Court) - p.Court;
                // It falls onto its house and gives a little.
                float u = p.Shown, fall = u < 1 ? (1 - u) * (1 - u) * -150 : 0;
                if (u >= 1 && !p.Landed) { p.Landed = true; p.Hover = .8f; if (clock > 1.2f) Sfx.Play("paper_land", .8f); }
                float size = 1 + .13f * p.Hover + .025f * breath;
                p.Disc.style.opacity = Mathf.Clamp01(u * 2.5f);
                p.Disc.style.scale = new Scale(new Vector3(size, size, 1));
                p.Disc.style.translate = new Translate(by.x, by.y + fall);
                p.Glow.style.opacity = u * (.55f + .3f * breath + .35f * p.Hover);
                p.Glow.style.translate = p.Hit.style.translate = p.Strip.style.translate = new Translate(by.x, by.y);
                p.Strip.style.opacity = Mathf.Clamp01(u * 2 - 1);
                p.Hit.pickingMode = u >= 1 ? PickingMode.Position : PickingMode.Ignore;
                var line = over && p.Line.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                if (p.Line.style.display != line) { p.Line.style.display = line; if (over) p.Strip.BringToFront(); }
            }
            StepEyes();
            StepDots();
            StepCue(firstTime);
        }

        void StepBeast(Pin p, Beast b)
        {
            float up = Mathf.Clamp01(p.Shown * 1.6f), off = Mathf.Clamp01(p.Off), run = off * off * 150;
            var out1 = (b.At - p.Court + new Vector2(0, 8)).normalized;
            float hop = b.Small ? Mathf.Pow(Mathf.Abs(Mathf.Sin(clock * 2.6f * b.Pace + b.Phase)), 3) * 5 : 0;
            if (p.Off >= 0) hop = Mathf.Abs(Mathf.Sin(clock * 16 + b.Phase)) * 7;
            // The pin moves: they look up at it.
            hop += Mathf.Abs(Mathf.Sin(clock * 8 + b.Phase)) * 3 * p.Hover;
            var at = OnScreen(b.At + new Vector2(out1.x, out1.y * .5f) * run);
            float side = Mathf.Sign(p.Court.x - b.At.x), sway = 1 + (b.Small ? .02f : .025f) * Mathf.Sin(clock * 2.2f * b.Pace + b.Phase);
            b.Root.position = Design.World(at.x, at.y - hop);
            // They face the house they hold (the pictures look to the left); on the run, away from it.
            float face = p.Off >= 0 ? -side : side;
            b.Root.localScale = new Vector3((face > 0 ? -1 : 1) * up, up * sway * (1 + .06f * p.Hover), 1);
            b.Root.localRotation = Quaternion.Euler(0, 0, 9 * p.Hover * -side + (p.Off >= 0 ? 8 * side : 0));
            float a = up * (1 - off);
            b.Body.color = new Color(1, .97f, .99f, a);
            foreach (var r in b.Rim) { var c = r.color; c.a = a * a; r.color = c; }
            b.Shade.color = new Color(.04f, .02f, .06f, .6f * a);
        }

        // --- Eyes in the other dark places ---

        void MakeEyes()
        {
            eyeLayer.Clear();
            eyes.Clear();
            if (!town) return;
            foreach (int place in ClimbTown.Order)
            {
                if (P.Free(place) || pins.Exists(p => p.Place == place && !float.IsPositiveInfinity(p.Due))) continue;
                var spot = TownHouse.Spots[place];
                var tint = place % 2 == 0 ? new Color(1, .75f, .24f) : new Color(1, .47f, .24f);
                for (int i = 0; i < 2; i++)
                {
                    var at = spot.Court + new Vector2((i == 0 ? -.24f : .27f) * spot.Round, (i == 0 ? -.10f : .10f) * spot.Round);
                    var e = new VisualElement { pickingMode = PickingMode.Ignore };
                    Ui.Place(e, at.x - 9, at.y - 4);
                    Ui.Size(e, 18, 8);
                    e.generateVisualContent += ctx =>
                    {
                        var p = ctx.painter2D;
                        p.fillColor = tint;
                        foreach (int s in new[] { -1, 1 })
                        {
                            var mid = new Vector2(9 + s * 4.6f, 4);
                            p.BeginPath();
                            p.MoveTo(mid + new Vector2(s * 3.4f, -2.2f));
                            p.LineTo(mid + new Vector2(-s * 3.2f, .3f));
                            p.LineTo(mid + new Vector2(s * .6f, 2.4f));
                            p.ClosePath();
                            p.Fill();
                        }
                    };
                    eyeLayer.Add(e);
                    eyes.Add((e, at, Rand(0, 6)));
                }
            }
        }

        void StepEyes()
        {
            foreach (var (e, at, beat) in eyes)
            {
                // Open for some seconds, a quick blink, now and then gone for a while.
                float t = Mathf.Repeat(clock + beat * 1.7f, 4.6f + beat * .4f), lid = t < .16f ? Mathf.Abs(t / .08f - 1) : 1;
                float away = Mathf.Clamp01(Mathf.Sin(clock * .5f + beat * 2) * 3 + 2.2f);
                var by = OnScreen(at) - at;
                e.style.translate = new Translate(by.x, by.y);
                e.style.scale = new Scale(new Vector3(1, lid, 1));
                e.style.opacity = Mathf.Clamp01(clock - .6f) * away * .9f;
            }
        }

        // --- The dots under the lit houses ---

        const float DotGap = 13, DotHigh = 18;
        sealed class DotCard { public int Place; public VisualElement Root; public (int Lit, int All) Dots; public bool Arrow; }
        readonly List<DotCard> dotCards = new List<DotCard>();

        void MakeDots()
        {
            for (int i = 0; i < ClimbTown.Places; i++)
            {
                if (!ClimbTown.IsMask(i) && ClimbTown.ThingOf(i) < 0) continue;
                var d = new DotCard { Place = i, Root = new VisualElement { pickingMode = PickingMode.Ignore, name = "room-dots-" + i } };
                d.Root.style.opacity = 0;
                d.Root.generateVisualContent += ctx => DrawDots(ctx, d.Dots, d.Arrow, 1);
                Root.Add(d.Root);
                dotCards.Add(d);
            }
        }

        /// <summary>The dots on their small card; `k`: how much bigger than under a house.</summary>
        static void DrawDots(MeshGenerationContext ctx, (int Lit, int All) dots, bool arrow, float k)
        {
            if (dots.All <= 0) return;
            var p = ctx.painter2D;
            float w = DotsWide(dots.All) * k, h = DotHigh * k;
            p.fillColor = Design.Hex(0x181221, .94f);
            ClimbRack.Outline(p, new Rect(1, 1, w - 2, h - 2), 5 * k);
            p.Fill();
            p.strokeColor = new Color(.77f, .73f, .67f, .75f);
            p.lineWidth = 1.1f;
            p.Stroke();
            for (int i = 0; i < dots.All; i++)
            {
                p.BeginPath();
                p.Arc(new Vector2(k * (8 + DotGap * (i + .5f)), h * .5f), 4.1f * k, 0, 360);
                p.ClosePath();
                p.fillColor = i < dots.Lit ? Design.Hex(0xf7c45c) : Design.Hex(0x0a0710);
                p.Fill();
                p.strokeColor = i < dots.Lit ? Design.Hex(0xffe9b4) : new Color(.59f, .55f, .59f);
                p.Stroke();
            }
            if (!arrow) return;
            // Up: his ink pays for the next.
            float x = w + 9, y = h * .5f;
            foreach (var (c, wide) in new[] { (new Color(.09f, .06f, .12f, .9f), 6f), (Design.Hex(0xffc94d), 3f) })
            {
                p.strokeColor = c;
                p.lineWidth = wide;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(x - 5, y - 1));
                p.LineTo(new Vector2(x, y - 6));
                p.LineTo(new Vector2(x + 5, y - 1));
                p.MoveTo(new Vector2(x, y - 6));
                p.LineTo(new Vector2(x, y + 6));
                p.Stroke();
            }
        }

        static float DotsWide(int n) => n * DotGap + 16;

        void RefreshDots()
        {
            foreach (var d in dotCards)
            {
                d.Dots = P.Dots(d.Place);
                int price = P.DotPrice(d.Place);
                d.Arrow = price > 0 && price <= P.Ink;
                if (!town) continue;
                float w = DotsWide(d.Dots.All);
                Ui.Place(d.Root, TownHouse.Spots[d.Place].Lip.x - w * .5f, TownHouse.Spots[d.Place].Lip.y + 4);
                Ui.Size(d.Root, w + 18, DotHigh);
                d.Root.MarkDirtyRepaint();
            }
        }

        void StepDots()
        {
            if (!town) return;
            foreach (var d in dotCards)
            {
                var lip = TownHouse.Spots[d.Place].Lip;
                var by = OnScreen(lip) - lip;
                d.Root.style.translate = new Translate(by.x, by.y);
                d.Root.style.opacity = LitNow(d.Place) ? Mathf.Clamp01(houses[d.Place].Lit * 2 - 1) : 0;
            }
        }

        // --- The very first time: an arrow at the nearest pin until he has pressed one ---

        VisualElement cue;
        Pin cueAt;
        // Where it comes from: the side of the square, from under the name, from above.
        enum CueWay { Side, Under, Above }
        CueWay cueWay;

        void MakeCue()
        {
            cueAt = null;
            foreach (var p in pins)
                if (!p.Taken && (cueAt == null || (p.Tip - new Vector2(640, 415)).sqrMagnitude < (cueAt.Tip - new Vector2(640, 415)).sqrMagnitude)) cueAt = p;
            cue?.RemoveFromHierarchy();
            cue = null;
            if (cueAt == null || ClimbStore.Learned(ClimbLesson.Pin)) return;
            // From where nothing stands: over the pin's head, under the name of a low place; the tower's pin has room at its side only.
            float r = cueAt.R, head = cueAt.Tip.y - PinPoint - 2 * r;
            cueWay = cueAt.Court.y > 400 ? CueWay.Under : head > 118 ? CueWay.Above : CueWay.Side;
            bool left = cueWay != CueWay.Side || cueAt.Tip.x < 640;
            cue = new VisualElement { pickingMode = PickingMode.Ignore, name = "room-cue" };
            if (cueWay == CueWay.Under) Ui.Place(cue, cueAt.Court.x - 31, NameTop(cueAt.Court, cueAt.Round) + NameHigh + 14);
            else if (cueWay == CueWay.Above) Ui.Place(cue, cueAt.Tip.x - 31, head - 9 - 31 - 22);
            else Ui.Place(cue, left ? cueAt.Tip.x + r + 12 : cueAt.Tip.x - r - 12 - 62, cueAt.Tip.y - PinPoint - r - 22);
            Ui.Size(cue, 62, 44);
            if (cueWay != CueWay.Side) cue.style.rotate = new Rotate(cueWay == CueWay.Under ? 90 : -90);
            cue.style.opacity = 0;
            cue.generateVisualContent += ctx =>
            {
                var p = ctx.painter2D;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                float X(float x) => left ? x : 62 - x;
                foreach (var (c, wide) in new[] { (new Color(.09f, .05f, .10f, .92f), 14f), (Design.Hex(0xffc94d), 7.5f) })
                {
                    p.strokeColor = c;
                    p.lineWidth = wide;
                    p.BeginPath();
                    p.MoveTo(new Vector2(X(54), 22));
                    p.LineTo(new Vector2(X(10), 22));
                    p.MoveTo(new Vector2(X(24), 9));
                    p.LineTo(new Vector2(X(10), 22));
                    p.LineTo(new Vector2(X(24), 35));
                    p.Stroke();
                }
            };
            pinLayer.Add(cue);
        }

        void StepCue(bool firstTime)
        {
            if (cue == null) return;
            // (Pointed at, the place says a second line where the arrow stands.)
            bool on = firstTime && !Freeing && panel == null && cueAt.Shown >= 1 && !(cueWay == CueWay.Under && cueAt.Hover > .05f);
            float beat = Mathf.Abs(Mathf.Sin(clock * 3.4f)) * 11, side = cueAt.Tip.x < 640 ? 1 : -1;
            cue.style.opacity = Mathf.MoveTowards(cue.style.opacity.value, on ? 1 : 0, .08f);
            cue.style.translate = cueWay == CueWay.Side ? new Translate(side * beat, 0) : new Translate(0, cueWay == CueWay.Under ? beat : -beat);
        }
    }
}
