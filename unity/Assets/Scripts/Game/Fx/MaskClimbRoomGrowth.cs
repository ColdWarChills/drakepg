using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // What grows between climbs, in the room: the ink count by the Title button (it counts down when ink is spent), prices
    // on the stands and the masks' cards, the camp's fire in front of the row (its card: four upgrades for every climb,
    // three steps each) and a depth picker beside each won climb's banner. Everything is bought on the thing itself;
    // nothing shows before it first matters (the count and the fire with the first ink, a banner's depth after its first
    // win).
    public sealed partial class MaskClimbRoom
    {
        const int CampCard = -2;
        // The camp's feet (its middle, at the ground): in front of the row, right of its right drum.
        const float CampW = 120, CampH = 70;

        VisualElement inkBox, campHit;
        Label inkWord;
        InkPot inkPot;
        ClimbBox inkFrame;
        SpriteRenderer camp, campShade, flame, flameCore, campGlow;
        Label campName;
        float campHover, campShown;
        readonly VisualElement[] steppers = new VisualElement[3];
        readonly Label[] stepWords = new Label[3], stepPay = new Label[3];
        readonly Arrow[] stepLess = new Arrow[3], stepMore = new Arrow[3];
        readonly int[] depthPick = { 1, 1, 1 };
        int shownInk = -1;

        static bool HasInk => P.Earned > 0 || P.Ink > 0;

        // --- Made once on Enter ---

        void MakeGrowth()
        {
            for (int i = 0; i < 3; i++) depthPick[i] = Mathf.Clamp(ClimbStore.DepthOf(i + 1), 1, P.MaxDepth(i + 1));
            // The ink count, right of the Title button.
            inkBox = Ui.Rect(Root, 120, 18, 112, 34, Color.clear);
            inkBox.name = "room-ink";
            inkBox.pickingMode = PickingMode.Ignore;
            if (Town) Ui.Size(new ClimbStrip(inkBox) { Slant = 9 }, 112, 30);
            else inkFrame = new ClimbBox(inkBox, 0, 0, 112, 34, 8);
            inkPot = new InkPot(inkBox, Town ? 16 : 8, Town ? 4 : 3, Town ? 22 : 28);
            inkWord = Ui.Text(inkBox, Town ? 46 : 44, Town ? 15 : 17, "0", 19, Graphite, true, 0, .5f);
            Fonts.Heavy(inkWord);
            if (!Town) MakeCamp();
            for (int i = 0; i < 3; i++) MakeStepper(i);
        }

        // --- The camp: a ring of stones, two logs, his pack; painted with the place, a fire on top ---

        void MakeCamp()
        {
            int depth = Design.Depth(CampFeet.y);
            campShade = Fx.Image(stage, Fx.Tex.Soft, CampFeet.x + 6, CampFeet.y - 4, 0x000000, .5f, 1, false, -31500 + depth / 8);
            campShade.sortingLayerID = PlaceLayer;
            Stretch(campShade, 130, 26);
            var go = new GameObject("hero camp");
            go.transform.SetParent(stage, false);
            camp = go.AddComponent<SpriteRenderer>();
            camp.sprite = CampSprite();
            camp.sortingLayerID = PlaceLayer;
            camp.sortingOrder = -31000 + depth / 8;
            go.transform.position = Design.World(CampFeet.x, CampFeet.y);
            // The fire is not paper: it burns in its own colour over the painted camp.
            var fireAt = FireAt;
            campGlow = Fx.Image(World, Fx.Tex.Soft, fireAt.x, fireAt.y - 14, 0xffa040, 0, 1, false, depth + 2);
            Stretch(campGlow, 120, 90);
            flame = FlamePart(depth + 4, Design.Hex(0xf07a2c));
            flameCore = FlamePart(depth + 5, Design.Hex(0xffd36b));
            campHit = Ui.Rect(Root, CampFeet.x - CampW * .5f, CampFeet.y - CampH - 24, CampW, CampH + 30, Color.clear);
            campHit.name = "room-camp";
            campHit.RegisterCallback<PointerEnterEvent>(_ => hover = CampCard);
            campHit.RegisterCallback<PointerLeaveEvent>(_ => { if (hover == CampCard) hover = -1; });
            Click(campHit, () => { if (HasInk) OpenCard(CampCard); });
            campName = Words(Root, CampFeet.x + 10, CampFeet.y + 6, "Upgrades", 18, Graphite, true, .5f, 0);
            Fonts.Heavy(campName);
        }

        static Vector2 FireAt => CampFeet + new Vector2(12, -16);

        SpriteRenderer FlamePart(int order, Color c)
        {
            var go = new GameObject("camp flame");
            go.transform.SetParent(World, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = FlameSprite();
            r.sharedMaterial = Fx.AlphaMaterial;
            r.sortingOrder = order;
            r.color = new Color(c.r, c.g, c.b, 0);
            go.transform.position = Design.World(FireAt.x, FireAt.y);
            return r;
        }

        static Sprite campSprite, flameSprite;

        /// <summary>The camp drawn once (2x): stones round the fire, two crossed logs, his pack on the left. Greys for the
        /// paper to wash in the climb's ink, like the plinths.</summary>
        static Sprite CampSprite()
        {
            if (campSprite != null) return campSprite;
            const int W = 240, H = 140;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true)
            { name = "room camp", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color[W * H];
            float Edge(float d) => Mathf.Clamp01(.5f - d / 1.4f);
            // Signed distances in 2x pixels, y down from the top.
            float Ellipse(Vector2 p, Vector2 c, Vector2 r) { var q = new Vector2((p.x - c.x) / r.x, (p.y - c.y) / r.y); return (q.magnitude - 1) * Mathf.Min(r.x, r.y); }
            float Box(Vector2 p, Vector2 c, Vector2 half, float angle, float round)
            {
                float a = -angle * Mathf.Deg2Rad;
                var d = p - c;
                d = new Vector2(d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a), d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a));
                var q = new Vector2(Mathf.Abs(d.x) - half.x + round, Mathf.Abs(d.y) - half.y + round);
                return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - round;
            }
            var ring = new Vector2(152, 112);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = new Vector2(x + .5f, H - 1 - y + .5f);
                    float a = 0, shade = 0;
                    void Put(float d, float s) { float e = Edge(d); if (e > 0) { shade = Mathf.Lerp(shade, s, e); a = Mathf.Max(a, e); } }
                    // The ash bed inside the ring.
                    Put(Ellipse(p, ring, new Vector2(50, 15)), .3f);
                    // The back stones, then the logs, then the front stones.
                    for (int i = 0; i < 9; i++)
                    {
                        float t = Mathf.PI * (1 + i / 8f);
                        var c = ring + new Vector2(Mathf.Cos(t) * 54, Mathf.Sin(t) * 16);
                        Put(Ellipse(p, c, new Vector2(12, 8)), .58f + .08f * (i % 3));
                    }
                    Put(Box(p, ring + new Vector2(-6, -12), new Vector2(40, 7), 24, 6), .42f);
                    Put(Box(p, ring + new Vector2(6, -12), new Vector2(40, 7), -24, 6), .36f);
                    for (int i = 1; i < 8; i++)
                    {
                        float t = Mathf.PI * i / 8f;
                        var c = ring + new Vector2(Mathf.Cos(t) * 56, Mathf.Sin(t) * 17);
                        Put(Ellipse(p, c, new Vector2(13, 9)), .66f + .1f * (i % 2));
                    }
                    // His pack, leaning on the left: its body, its flap and a strap.
                    Put(Box(p, new Vector2(46, 96), new Vector2(28, 36), -8, 12), .74f);
                    Put(Box(p, new Vector2(44, 70), new Vector2(29, 12), -8, 8), .52f);
                    Put(Box(p, new Vector2(50, 100), new Vector2(3, 30), -8, 2), .45f);
                    // A bedroll across its foot.
                    Put(Box(p, new Vector2(52, 126), new Vector2(40, 9), 0, 9), .62f);
                    px[y * W + x] = new Color(shade, shade * .98f, shade * .94f, a);
                }
            tex.SetPixels(px);
            tex.Apply(true, true);
            campSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(.5f, 0), W / (CampW / Design.PixelsPerUnit), 0, SpriteMeshType.FullRect);
            campSprite.hideFlags = HideFlags.DontSave;
            return campSprite;
        }

        /// <summary>A soft teardrop, its foot at the pivot: the fire's shape.</summary>
        static Sprite FlameSprite()
        {
            if (flameSprite != null) return flameSprite;
            const int W = 64, H = 96;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            { name = "camp flame", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    // u across -1..1, v up 0..1.5 (the round foot's middle at .5).
                    float u = (x + .5f) / W * 2 - 1, v = (y + .5f) / H * 1.5f;
                    float d = v < .5f ? new Vector2(u, v - .5f).magnitude - .5f
                        : Mathf.Abs(u) - .5f * Mathf.Pow(Mathf.Clamp01(1 - (v - .5f)), .8f);
                    float alpha = Mathf.Clamp01(.5f - d * W * .5f / 1.4f);
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            flameSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(.5f, 0), W);
            flameSprite.hideFlags = HideFlags.DontSave;
            return flameSprite;
        }

        float CampDue => brushed ? brushAt + .45f : 999;

        void StepCamp(float dt)
        {
            if (camp == null) return;
            bool on = HasInk;
            campShown = Mathf.MoveTowards(campShown, on && brushed && clock >= CampDue ? 1 : 0, dt * 2.5f);
            camp.enabled = campShade.enabled = on;
            campHit.pickingMode = on ? PickingMode.Position : PickingMode.Ignore;
            campHover = Mathf.MoveTowards(campHover, hover == CampCard || shown == CampCard ? 1 : 0, dt * 7);
            campShade.color = new Color(0, 0, 0, (.45f + .3f * campHover) * (on ? 1 : 0));
            campName.style.opacity = campHover * campShown;
            float flick = Mathf.Sin(clock * 11.3f) * .06f + Mathf.Sin(clock * 17.9f + 1.3f) * .05f;
            float size = (1 + .12f * campHover) * campShown;
            flame.transform.localScale = new Vector3(.36f * size * (1 - flick * .5f), .44f * size * (1 + flick), 1);
            flameCore.transform.localScale = new Vector3(.2f * size, .26f * size * (1 + flick * 1.4f), 1);
            flame.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(clock * 3.1f) * 4);
            var c = flame.color; c.a = .95f * campShown; flame.color = c;
            c = flameCore.color; c.a = campShown; flameCore.color = c;
            campGlow.color = new Color(1, .63f, .25f, (.28f + .06f * flick) * campShown);
        }

        // --- The ink count ---

        void RefreshInk()
        {
            inkBox.style.display = HasInk ? DisplayStyle.Flex : DisplayStyle.None;
            if (shownInk != P.Ink)
            {
                int from = shownInk, to = P.Ink;
                shownInk = to;
                if (from >= 0 && to < from)
                {
                    // Spent: the count runs down to what is left, and what was paid floats off the pot.
                    Pop(inkBox);
                    Anim.Float(0, 1, .55f, u => inkWord.text = Mathf.RoundToInt(Mathf.Lerp(from, to, u)).ToString(), Ease.CubicOut);
                    var paid = Ui.FloatText(176, 62, "-" + (from - to), Design.Hex(0xb8321e), 26, jitterX: 0);
                    if (paid != null) paid.style.unityTextOutlineColor = Cream;
                }
                else
                {
                    if (from >= 0) Pop(inkBox);
                    inkWord.text = to.ToString();
                }
            }
            var ink = inkNow.Ink;
            if (Town) { inkWord.style.color = ClimbSkin.Words; inkPot.Paint(PotBody, PotLine); return; }
            inkFrame.Set(new Color(Cream.r, Cream.g, Cream.b, .85f), new Color(ink.r, ink.g, ink.b, .7f), 1.5f);
            inkWord.style.color = ink;
            inkPot.Paint(Color.Lerp(ink, Color.black, .35f), Cream);
        }

        static void Pop(VisualElement e)
        {
            Anim.Float(0, 1, .35f, u => e.style.scale = new Scale(Vector3.one * (1 + .14f * Mathf.Sin(u * Mathf.PI) * (1 - u))), Ease.Linear);
        }

        // --- A price on a button: dimmed with what is missing when he cannot pay ---

        VisualElement PriceButton(VisualElement parent, float x, float y, float w, float h, int price, Color dark, string verb, string name, Func<bool> buy, bool more = true)
        {
            bool can = P.Ink >= price;
            var ink = inkNow.Ink;
            var b = Ui.Rect(parent, x, y, w, h, Color.clear);
            b.name = name;
            var box = new ClimbBox(b, 0, 0, w, h, Mathf.Min(9, h * .3f));
            void Paint(bool hot) => box.Set(can ? (hot ? Color.Lerp(dark, Color.black, .25f) : dark) : new Color(Cream.r, Cream.g, Cream.b, .6f),
                can ? ink : new Color(Graphite.r, Graphite.g, Graphite.b, .55f), can ? 2 : 1.5f);
            Paint(false);
            float size = h >= 36 ? 19 : 15, pot = h >= 36 ? 24 : 18;
            // The price always; what is missing beside a wide button, under a small one.
            string number = price.ToString();
            string missing = can ? null : $"{price - P.Ink} more";
            bool wide = w >= 150;
            if (wide && missing != null) number += " · " + missing;
            Color words = can ? (ClimbSkin.Paper ? Cream : ClimbSkin.On(dark)) : Graphite;
            // The group (verb, pot, number) sits in the middle of the button.
            float numberW = number.Length * size * (wide && missing != null ? .47f : .56f), verbW = verb == null ? 0 : verb.Length * size * .56f + 10;
            float left = (w - (verbW + pot + 6 + numberW)) * .5f;
            if (verb != null) Ui.Text(b, left, h * .5f, verb, size, words, true, 0, .5f);
            var p = new InkPot(b, left + verbW, (h - pot) * .5f, pot);
            p.Paint(can ? (ClimbSkin.Paper ? Color.Lerp(dark, Color.black, .4f) : words) : Graphite, ClimbSkin.Paper || !can ? Cream : dark);
            var n = Ui.Text(b, left + verbW + pot + 6, h * .5f, number, size, words, true, 0, .5f);
            Fonts.Heavy(n);
            if (!can) b.style.opacity = .8f;
            if (!wide && more && missing != null) Ui.Text(b, w * .5f, h + 2, missing, 12, Graphite, true, .5f, 0);
            Click(b, () =>
            {
                if (P.Ink < price || !buy()) { Sfx.Play("denied"); Nudge(b); return; }
                // Bought: the ink paid.
                Sfx.Play("coin");
                Refresh();
            });
            b.RegisterCallback<PointerEnterEvent>(_ => Paint(true));
            b.RegisterCallback<PointerLeaveEvent>(_ => Paint(false));
            return b;
        }

        // --- The camp's card: the hero's four things, three steps each ---

        void ShowCamp()
        {
            const float W = 360, Pad = 20, RowH = 48, Top = 66;
            float h = Top + RowH * ClimbGrowth.Things + 8;
            // Right of the fire, clear of the row and the fire itself.
            float left = Mathf.Min(CampFeet.x + CampW * .5f + 14, 1280 - W - 14);
            float top = Mathf.Clamp(CampFeet.y - 250, 14, 720 - h - 14);
            card = Ui.Rect(Root, left, top, W, h, Color.clear);
            card.name = "room-card";
            card.pickingMode = PickingMode.Position;
            card.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            var ink = inkNow.Ink;
            new ClimbBox(card, 5, 6, W, h, 14).Set(new Color(ink.r, ink.g, ink.b, .16f), Color.clear, 0);
            new ClimbBox(card, 0, 0, W, h, 14).Set(Cream, new Color(ink.r, ink.g, ink.b, .8f), 2);
            var title = Ui.Text(card, Pad, 36, "Upgrades", 30, ink, false, 0, .5f);
            Fonts.Title(title);
            var fire = Design.Hex(0xb5532c);
            for (int i = 0; i < ClimbGrowth.Things; i++)
            {
                int thing = i, steps = P.Hero[i];
                float y = Top + RowH * i;
                Ui.Rect(card, Pad, y, W - 2 * Pad, 1.5f, new Color(ink.r, ink.g, ink.b, .2f));
                // The row: its name and its three steps; what it does now and next on hover.
                var row = Ui.Rect(card, Pad, y + 2, W - 2 * Pad - 104, RowH - 4, Color.clear);
                row.name = "room-hero-row-" + i;
                Ui.Text(row, 0, 22, ClimbGrowth.HeroNames[i], 17, ink, true, 0, .5f);
                for (int s = 0; s < ClimbGrowth.Steps; s++)
                {
                    var pip = new ClimbBox(row, 140 + s * 20, 16, 12, 12, 2);
                    pip.style.rotate = new Rotate(new Angle(45, AngleUnit.Degree));
                    pip.Set(s < steps ? fire : Color.clear, s < steps ? fire : new Color(ink.r, ink.g, ink.b, .7f), 1.5f);
                }
                string now = ClimbGrowth.HeroWords(i, steps);
                Tooltip.Attach(row, ClimbGrowth.HeroNames[i], steps < ClimbGrowth.Steps ? now + "\nNext: " + ClimbGrowth.HeroWords(i, steps + 1) : now);
                if (steps < ClimbGrowth.Steps)
                {
                    var b = PriceButton(card, W - Pad - 96, y + 9, 96, 30, P.HeroPrice(i), fire, null, "room-hero-" + i, () => ClimbStore.HeroStep(thing));
                    Tooltip.Attach(b, "Next", ClimbGrowth.HeroWords(i, steps + 1));
                }
                else Ui.Text(card, W - Pad, y + 24, "All three", 14, ink, true, 1, .5f);
            }
        }

        // --- Depth beside each won climb's banner ---

        sealed class Arrow : VisualElement
        {
            public Color Color = Graphite;
            readonly bool right;
            public Arrow(VisualElement parent, float x, float y, bool right)
            {
                this.right = right;
                Ui.Place(this, x, y);
                Ui.Size(this, 26, 40);
                parent.Add(this);
                generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    p.fillColor = Color;
                    p.BeginPath();
                    float a = this.right ? 9 : 17, b = this.right ? 17 : 9;
                    p.MoveTo(new Vector2(a, 13));
                    p.LineTo(new Vector2(b, 20));
                    p.LineTo(new Vector2(a, 27));
                    p.ClosePath();
                    p.Fill();
                };
            }
            public void Paint(Color c) { if (!c.Equals(Color)) { Color = c; MarkDirtyRepaint(); } }
        }

        void MakeStepper(int i)
        {
            int t = i + 1;
            // In the city it stands in its climb's window on the bar, on paper beside the climb's banner.
            float w = Town ? 100 : 112, h = Town ? 31 : 40, up = Town ? -4.5f : 0;
            var s = steppers[i] = Town ? Ui.Rect(windows[i], 97, 65, w, h, Color.clear) : Ui.Rect(Root, BannerX[i] - 116, BannerTop[i] + 24, w, h, Color.clear);
            s.name = "room-depth-" + t;
            s.pickingMode = PickingMode.Position;
            var box = new ClimbBox(s, 0, 0, w, h, 10);
            box.name = "box";
            stepWords[i] = Ui.Text(s, w * .5f, Town ? 10 : 14, "Depth 1", Town ? 13.5f : 15, Graphite, true, .5f, .5f);
            Fonts.Heavy(stepWords[i]);
            stepPay[i] = Ui.Text(s, w * .5f, Town ? 22.5f : 30, "", 11, Graphite, true, .5f, .5f);
            stepLess[i] = new Arrow(s, 0, up, false);
            stepMore[i] = new Arrow(s, w - 26, up, true);
            Click(stepLess[i], () => PickDepth(t, depthPick[i] - 1));
            Click(stepMore[i], () => PickDepth(t, depthPick[i] + 1));
            Click(s, () => PickClimb(t));
            Tooltip.Attach(s, () => ("Depth " + depthPick[i], DepthWords(depthPick[i])));
        }

        // What a depth adds, the newest last.
        static string DepthWords(int depth)
        {
            if (depth <= 1) return "The climb as it is.";
            var words = new System.Text.StringBuilder("Tougher monsters, some in armour.");
            for (int d = 3; d <= depth; d++) if (ClimbBook.CurseOf(d) is ClimbCurse c) words.Append("\n" + ClimbBook.CurseWords(c) + ".");
            return words.ToString();
        }

        void PickDepth(int t, int d)
        {
            int i = t - 1;
            if (d < 1 || d > P.MaxDepth(t)) { Sfx.Play("denied"); Nudge(steppers[i]); return; }
            depthPick[i] = d;
            Sfx.Play("click");
            if (t != tier) { tier = t; InkTo(t); }
            Refresh();
        }

        void RefreshSteppers()
        {
            for (int i = 0; i < 3; i++)
            {
                int t = i + 1;
                bool on = t <= P.Open && P.Deep[i] >= 1;
                steppers[i].style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                if (!on) continue;
                depthPick[i] = Mathf.Clamp(depthPick[i], 1, P.MaxDepth(t));
                var inks = MaskClimbScreen.InksOf(t);
                bool picked = t == tier;
                if (Town)
                {
                    // Quiet in its window: a thin line, ivory words, the pay in gold.
                    (steppers[i].Q("box") as ClimbBox)?.Set(new Color(.09f, .07f, .12f, .9f), new Color(1, .90f, .74f, picked ? .34f : .16f), 1);
                    stepWords[i].text = $"Depth {depthPick[i]}";
                    stepWords[i].style.color = picked ? ClimbSkin.Words : ClimbSkin.Quiet;
                    stepPay[i].text = $"ink x{(depthPick[i] > 1 ? ClimbGrowth.DepthPay(depthPick[i]) : 1):0.##}";
                    stepPay[i].style.color = picked ? ClimbSkin.Gold : ClimbSkin.Quiet;
                    var off = new Color(1, .90f, .74f, .14f);
                    stepLess[i].Paint(depthPick[i] > 1 ? ClimbSkin.Words : off);
                    stepMore[i].Paint(depthPick[i] < P.MaxDepth(t) ? ClimbSkin.Words : off);
                    continue;
                }
                (steppers[i].Q("box") as ClimbBox)?.Set(new Color(Cream.r, Cream.g, Cream.b, .9f), picked ? inks.Ink : new Color(inks.Ink.r, inks.Ink.g, inks.Ink.b, .45f), picked ? 2.5f : 1.5f);
                stepWords[i].text = $"Depth {depthPick[i]}";
                stepWords[i].style.color = inks.Ink;
                stepPay[i].text = depthPick[i] > 1 ? $"ink x{ClimbGrowth.DepthPay(depthPick[i]):0.##}" : "ink x1";
                stepPay[i].style.color = Color.Lerp(inks.Ink, Graphite, .4f);
                var faded = new Color(Graphite.r, Graphite.g, Graphite.b, .25f);
                stepLess[i].Paint(depthPick[i] > 1 ? inks.Ink : faded);
                stepMore[i].Paint(depthPick[i] < P.MaxDepth(t) ? inks.Ink : faded);
            }
        }

        /// <summary>A won climb's banner note: wins and best time, and the deepest depth won once past 1.</summary>
        static string WonNote(int i) =>
            P.Wins[i] == 0 ? "Not won yet" : $"Won {P.Wins[i]} · Best {ClimbStore.Clock(P.Best[i])}" + (P.Deep[i] >= 2 ? $" · Depth {P.Deep[i]}" : "");

        // --- For the driver ---

        public int Ink => P.Ink;
        public int DepthPicked(int t) => depthPick[Mathf.Clamp(t, 1, 3) - 1];
        public void ShowCampCard() => ShowCard(Town ? ClimbTown.Clock : CampCard);
        public int Shown => shown;
        public bool Buy(int kind) { bool done = ClimbStore.BuyMask(kind); Refresh(); return done; }
        public bool Master(int kind) { bool done = ClimbStore.Master(kind); Refresh(); return done; }
        public bool HeroStep(int thing) { bool done = ClimbStore.HeroStep(thing); Refresh(); return done; }
        public void Depth(int t, int d) => PickDepth(t, d);
    }
}
