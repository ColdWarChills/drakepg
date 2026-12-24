using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The next bud of the great tree (2026-12-24, his "some other meta loop"): it hangs in the heart of the crown, the two things in it
    /// shine through it (pointed at, each has its name and whose it is beside it), and a ring round it fills with every scrap that comes home. When
    /// it is full it opens, and the two hang side by side, each on its string with its name and a gold "Take". One is his for nothing, the
    /// other swings over to the shop. A picture is pressed to look at it first: the heroes' screen shows what it does. Nothing hurries him,
    /// they hang there until he takes one. Behind the last gift the blossom stays open: the tree is whole.
    /// </summary>
    internal sealed class RoadTownBud
    {
        /// <summary>The heart of the crown.</summary>
        static readonly Vector2 At = new Vector2(740, 190);
        const float Ring = 57, GiftW = 152, GiftH = 226, GiftTop = 50, GiftOff = 130, Rope = 48, Shake = .42f, Flies = .55f, TagW = 188, TagH = 56, TagStays = 2.6f;
        static readonly Color Full = Design.Hex(0xffd27a), Track = new Color(.05f, .04f, .13f, .62f), String = Design.Hex(0xe9d6ae);

        enum Is { None, Shut, Bursts, Open, Taken, Whole }

        sealed class Gift
        {
            public int Side, Thing;
            public VisualElement Seen, Sheet, Hangs, Try;
            /// <summary>How far it has come out of the bud; seconds since it hangs, for its swing; the pointer on it; how far it has flown.</summary>
            public float In, Hung, Lift, Drawn = -1, Gone;
            /// <summary>Its middle and its upper edge as it hangs.</summary>
            public float X;
            public bool Over, Mine, Landed;
        }

        /// <summary>What one of the two in the closed bud is, beside it.</summary>
        sealed class Tag { public VisualElement Seen, Sheet; public bool Over; public float From, Lift, Drawn = -1; }

        readonly VisualElement layer;
        readonly RoadGains gains;
        readonly RoadTownStage stage;
        readonly RoadTownTree tree;
        readonly bool plain;
        readonly Func<bool> ready;
        readonly Action<int> look;
        readonly Action<int> took;
        readonly Func<int, bool, Vector2> to;
        readonly Action<int, bool> landed;
        VisualElement shut, ring, blossom, line, other;
        Label says, choose;
        readonly Gift[] gifts = new Gift[2];
        readonly Tag[] tags = new Tag[2];
        Is state;
        // `stays`: so long the tags still stay; `shown`: how far they are out.
        float t, time, full, goal, drawn = -1, grows = 1, poke, wait, wide = 1, stays, shown, told;
        /// <summary>Something else is told right under it now: its own words wait.</summary>
        public bool Hush;
        bool over;

        /// <summary>Two things hang there and wait for him.</summary>
        public bool Waits => state == Is.Open;

        /// <summary>`home`: so much had come home when he last saw it. `plain`: nothing has yet, so nothing is said of it. `look`: a picture is pressed.
        /// `took`: this one is his now. `to`: where a thing flies, the one he took or the other; `landed`: it is there.</summary>
        public RoadTownBud(VisualElement layer, RoadGains gains, RoadTownStage stage, RoadTownTree tree, int home, bool plain, Func<bool> ready, Action<int> look, Action<int> took,
            Func<int, bool, Vector2> to, Action<int, bool> landed)
        {
            this.layer = layer;
            this.gains = gains;
            this.stage = stage;
            this.tree = tree;
            this.plain = plain;
            this.ready = ready;
            this.look = look;
            this.took = took;
            this.to = to;
            this.landed = landed;
            full = goal = (float)gains.Swells(home);
            Shut();
            if (state != Is.Shut || full < 1 || !gains.Open) return;
            // It was open already: he comes back to it.
            Opens();
            foreach (var g in gifts) { g.In = 1; g.Hung = 9; }
            t = 9;
        }

        /// <summary>So much is home now: the ring fills up to it, `wait` seconds from now.</summary>
        public void Fill(float wait)
        {
            this.wait = wait;
            goal = (float)gains.Swells(gains.Home);
        }

        // --- Closed ---

        void Shut()
        {
            shut?.RemoveFromHierarchy();
            shut = null;
            line?.RemoveFromHierarchy();
            line = null;
            for (int side = 0; side < 2; side++) { tags[side]?.Seen.RemoveFromHierarchy(); tags[side] = null; }
            stays = shown = told = 0;
            foreach (var g in gifts) g?.Seen.RemoveFromHierarchy();
            state = Is.None;
            t = 0;
            if (gains.Gifts >= RoadGains.Buds) { Whole(); return; }
            if (gains.Hangs(0) == RoadThing.None) return;
            state = Is.Shut;
            const float half = Ring + 16;
            shut = RoadCut.Part(layer, At.x - half, At.y - half, 2 * half, 2 * half);
            shut.usageHints = UsageHints.DynamicTransform;
            shut.style.transformOrigin = new TransformOrigin(half, half - 40);
            var mid = new Vector2(half, half);
            RoadCut.Part(shut, 0, 0, 2 * half, 2 * half, ctx => ClimbRack.Glow(ctx, mid, half, half, new Color(1, .72f, .42f, .30f + .35f * full)));
            ring = RoadCut.Part(shut, 0, 0, 2 * half, 2 * half, ctx => DrawRing(ctx, mid));
            const string key = "ui_tree_bud";
            if (Art.Has(key))
            {
                var size = Art.Size(Art.Get(key));
                float k = 114 / size.y;
                Ui.Image(shut, half - size.x * k * .5f, half - size.y * k * .5f - 1, size.x * k, size.y * k, key).pickingMode = PickingMode.Ignore;
            }
            else RoadCut.Part(shut, 0, 0, 2 * half, 2 * half, ctx => RoadCut.Fill(ctx, RoadCut.Circle(mid, 34), Design.Hex(0xf08a5c), Design.Hex(0xffc27a)));
            // What is in it shines through.
            bool two = gains.Hangs(1) != RoadThing.None;
            for (int side = 0; side < 2; side++)
                if (gains.Hangs(side) != RoadThing.None) RoadTownThing.Picture(shut, half + (two ? side == 0 ? -17 : 17 : 0), half + 7, two ? 38 : 50, 54, gains.Hangs(side));
            // It hangs still under it: words that swing are hard to read.
            Line(gains.Until > 0 ? Wants : "");
            Feels(shut, half, Ring);
            for (int side = 0; side < 2; side++) if (gains.Hangs(side) != RoadThing.None) tags[side] = Told(side, two);
        }

        /// <summary>What it still takes. It is another count than his purse beside it: pointed at, it says so.</summary>
        string Wants => $"Earn {gains.Until} more paper in fights";
        const string Keeps = "What you spend still counts";

        void Line(string text)
        {
            says = RoadCut.Strip(layer, At.x, At.y + Ring + 24, text, 21, RoadCut.Cream, out line);
            line.style.opacity = 0;
        }

        /// <summary>The bud, or the blossom, feels the pointer this far round its middle.</summary>
        void Feels(VisualElement on, float mid, float far)
        {
            over = false;
            RoadCut.Feels(on, mid - far, mid - far, 2 * far, 2 * far, "road-bud", o => { over = o; if (o) Sfx.Once("tap", 1.2f, .05f); }, () => { if (!ready()) return; poke = 1; stays = TagStays; Sfx.Play("tap", .9f); });
        }

        /// <summary>He has had all its gifts: it stays open.</summary>
        void Whole()
        {
            state = Is.Whole;
            if (blossom == null) { Blooms(); wide = 1; }
            Line("The tree is whole again");
            Feels(blossom, 110, 62);
        }

        /// <summary>The name of what is in it, and whose it is, beside the bud. Pressed, it is shown as everything else.</summary>
        Tag Told(int side, bool two)
        {
            int thing = gains.Hangs(side);
            var g = new Tag { From = two && side == 0 ? 1 : -1 };
            g.Seen = RoadCut.Part(layer, At.x - g.From * (Ring + 14 + TagW * .5f) - TagW * .5f, At.y - TagH * .5f, TagW, TagH + 5);
            g.Seen.usageHints = UsageHints.DynamicTransform;
            g.Seen.style.display = DisplayStyle.None;
            g.Sheet = RoadCut.Part(g.Seen, 0, 0, TagW, TagH + 5, ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, TagW, TagH, 5), 3, .6f * g.Lift));
            string whose = RoadTownThing.Line(thing);
            RoadTownThing.Picture(g.Seen, 28, TagH * .5f, 46, TagH - 6, thing);
            RoadCut.Fit(RoadCut.Word(g.Seen, 55, whose == "" ? TagH * .5f : 19, RoadTownThing.Name(thing), 16.5f, RoadTownThing.Ink(thing), 0, true), TagW - 61, 16.5f);
            RoadCut.Word(g.Seen, 55, 38, whose, 15.5f, RoadCut.Faint, 0, false, true);
            RoadCut.Feels(g.Seen, 0, 0, TagW, TagH, "road-tag-" + side, on => { g.Over = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, () => { if (ready() && state == Is.Shut && thing != RoadThing.Pile) look(thing); });
            return g;
        }

        void DrawRing(MeshGenerationContext ctx, Vector2 mid)
        {
            RoadCut.Line(ctx, Track, 9, Arc(mid, 0, 1));
            if (full <= .004f) return;
            RoadCut.Line(ctx, Full, 5.5f, Arc(mid, 0, full));
            var tip = Arc(mid, full, full)[0];
            if (full < 1) ClimbRack.Glow(ctx, tip, 13, 13, new Color(1, .9f, .6f, .75f));
        }

        /// <summary>A part of the ring, from the top on as a clock goes.</summary>
        static Vector2[] Arc(Vector2 mid, float from, float to)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((to - from) * 72));
            var pts = new Vector2[n + 1];
            for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(from, to, i / (float)n) * 2 * Mathf.PI; pts[i] = mid + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * Ring; }
            return pts;
        }

        // --- Open ---

        void Opens()
        {
            state = Is.Open;
            t = 0;
            shut.style.display = DisplayStyle.None;
            Blooms();
            // One alone hangs before the blossom, which is so much bigger then, and there is nothing to choose.
            bool two = gains.Hangs(1) != RoadThing.None;
            wide = two ? 1 : 1.5f;
            choose = two ? RoadCut.Lamp(layer, At.x, 27, "Choose one", 28, RoadCut.Cream, .5f, true) : null;
            if (choose != null) choose.style.opacity = 0;
            for (int side = 0; side < 2; side++) gifts[side] = Make(side, two);
            // The first time: nothing is lost by it.
            if (!two || gains.Gifts > 0) return;
            RoadCut.Strip(layer, At.x, GiftTop + GiftH + 23, "The other goes to the shop", 20, RoadCut.Cream, out other);
            other.style.opacity = 0;
        }

        void Blooms()
        {
            const string key = "ui_tree_bud_open";
            blossom = RoadCut.Part(layer, At.x - 110, At.y - 110, 220, 220, ctx => ClimbRack.Glow(ctx, new Vector2(110, 110), 110, 104, new Color(1, .80f, .46f, .62f)));
            blossom.usageHints = UsageHints.DynamicTransform;
            blossom.style.transformOrigin = new TransformOrigin(110, 110);
            if (!Art.Has(key)) return;
            var size = Art.Size(Art.Get(key));
            Ui.Image(blossom, 110 - size.x * .5f, 110 - size.y * .5f, size.x, size.y, key).pickingMode = PickingMode.Ignore;
        }

        Gift Make(int side, bool two)
        {
            int thing = gains.Hangs(side);
            var g = new Gift { Side = side, Thing = thing, X = two ? At.x + (side == 0 ? -GiftOff : GiftOff) : At.x };
            g.Seen = RoadCut.Part(layer, g.X - GiftW * .5f, GiftTop - Rope, GiftW, GiftH + Rope + 8);
            g.Seen.usageHints = UsageHints.DynamicTransform;
            g.Seen.style.transformOrigin = new TransformOrigin(GiftW * .5f, 0);
            g.Sheet = RoadCut.Part(g.Seen, 0, Rope, GiftW, GiftH + 8, ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, GiftW, GiftH, 6), 4, .55f * g.Lift));
            g.Hangs = RoadCut.Part(g.Seen, 0, 0, GiftW, Rope + 12, ctx =>
            {
                RoadCut.Line(ctx, String, 2.4f, new Vector2(GiftW * .5f, 0), new Vector2(GiftW * .5f, Rope + 5));
                RoadCut.Fill(ctx, RoadCut.Circle(new Vector2(GiftW * .5f, Rope + 6), 4.2f, 24), Design.Hex(0x7b5539));
            });
            if (thing == RoadThing.None) { g.Seen.style.display = DisplayStyle.None; return g; }
            const float mid = GiftW * .5f;
            RoadTownThing.Picture(g.Sheet, mid, 57, GiftW - 18, 92, thing);
            RoadCut.Fit(RoadCut.Word(g.Sheet, mid, 116, RoadTownThing.Name(thing), 22, RoadTownThing.Ink(thing), .5f, true), GiftW - 12, 22);
            RoadCut.Word(g.Sheet, mid, 136, RoadTownThing.Line(thing), 16, RoadCut.Faint, .5f, false, true);
            var does = RoadCut.Word(g.Sheet, mid, 163, RoadTownThing.Does(thing), 16.5f, RoadCut.Ink, .5f, false, true);
            does.style.whiteSpace = WhiteSpace.Normal;
            does.style.width = GiftW - 22;
            does.style.unityTextAlign = TextAnchor.MiddleCenter;
            // Under the pointer it says what a press does: the hero with it, on the road.
            if (thing != RoadThing.Pile)
            {
                g.Try = RoadCut.Part(g.Sheet, mid - 34, 78, 68, 25, ctx => RoadCut.Fill(ctx, RoadCut.Box(0, 0, 68, 25, 4), new Color(RoadCut.Night.r, RoadCut.Night.g, RoadCut.Night.b, .84f)));
                RoadCut.Word(g.Try, 34, 12, "Try it", 17, RoadCut.Cream, .5f, false, true);
                g.Try.style.opacity = 0;
            }
            RoadCut.Feels(g.Sheet, 0, 0, GiftW, 182, "road-bud-" + side, on => { g.Over = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, () => { if (ready() && state == Is.Open && thing != RoadThing.Pile) look(thing); });
            RoadCut.Button(g.Sheet, mid, 202, GiftW - 24, 34, "Take", 23, true, () => Take(side), "road-take-" + side);
            return g;
        }

        void Take(int side)
        {
            var mine = gifts[side];
            // They still come down: that press was meant for what was there before.
            if (!ready() || state != Is.Open || mine.In < 1 || !gains.Take(mine.Thing)) return;
            state = Is.Taken;
            t = 0;
            mine.Mine = true;
            foreach (var g in gifts) g.Hangs.style.display = DisplayStyle.None;
            took(mine.Thing);
        }

        // --- Moving ---

        /// <summary>He looks for what can be pressed: it moves.</summary>
        public void Wink()
        {
            poke = 1;
            if (state == Is.Open) foreach (var g in gifts) g.Hung = Mathf.Min(g.Hung, .3f);
        }

        /// <summary>One frame. `live`: the pointer means something here.</summary>
        public void Step(float dt, bool live)
        {
            time += dt;
            t += dt;
            poke = Mathf.Max(0, poke - dt * 1.7f);
            grows = Mathf.MoveTowards(grows, 1, dt * 2.2f);
            if (wait > 0) wait -= dt;
            else if (full < goal)
            {
                full = Mathf.MoveTowards(full, goal, dt * Mathf.Max(.22f, (goal - full) * 2.4f));
                if (full >= 1 && state == Is.Shut) poke = 1;
            }
            if (state == Is.Shut || state == Is.Bursts) StepShut(dt);
            if (state == Is.Whole)
            {
                stays = !live ? 0 : over ? Mathf.Max(stays, .3f) : Mathf.Max(0, stays - dt);
                told = Mathf.MoveTowards(told, stays > 0 && !Hush ? 1 : 0, dt * 5);
                line.style.opacity = told;
            }
            StepTags(dt, live);
            if (blossom != null) StepBlossom(dt);
            if (state == Is.Open) for (int i = 0; i < 2; i++) Hang(gifts[i], dt, live, i * .12f);
            if (state != Is.Taken) return;
            foreach (var g in gifts) Fly(g, dt);
            if (t < 1.15f) return;
            // The next one is there already, small.
            full = 0;
            goal = (float)gains.Swells(gains.Home);
            wait = .5f;
            Shut();
            grows = 0;
            drawn = -1;
            // The last one: said once by itself.
            if (state == Is.Whole) stays = 5;
        }

        /// <summary>What is in the closed bud, told as long as he points at it or a moment after a press.</summary>
        void StepTags(float dt, bool live)
        {
            if (tags[0] == null) return;
            stays = Mathf.Max(0, stays - dt);
            if (state != Is.Shut || !live) stays = 0;
            else if (over || Array.Exists(tags, g => g != null && g.Over)) stays = Mathf.Max(stays, .4f);
            shown = Mathf.MoveTowards(shown, stays > 0 ? 1 : 0, dt * 6);
            foreach (var g in tags)
            {
                if (g == null) continue;
                g.Seen.style.display = shown > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                g.Lift = Mathf.MoveTowards(g.Lift, g.Over && live ? 1 : 0, dt * 8);
                if (Mathf.Abs(g.Lift - g.Drawn) > .02f) { g.Drawn = g.Lift; g.Sheet.MarkDirtyRepaint(); }
                float u = MaskClimbScreen.Smooth(0, 1, shown);
                g.Seen.style.opacity = u;
                g.Seen.style.translate = new Translate(g.From * 26 * (1 - u), -3 * g.Lift);
            }
        }

        void StepShut(float dt)
        {
            if (state == Is.Shut && full >= 1 && gains.Open && t > .5f) { state = Is.Bursts; t = 0; Sfx.Play("glint", .8f); }
            float burst = state == Is.Bursts ? Mathf.Clamp01(t / Shake) : 0;
            float size = (.80f + .20f * full) * (1 + .012f * Mathf.Sin(time * 2.2f)) * (1 + .22f * burst * burst) * MaskClimbScreen.Smooth(0, 1, grows);
            float turn = 1.6f * Mathf.Sin(time * .9f) + 7 * poke * Mathf.Sin(time * 26) * (1 - burst) + 9 * burst * Mathf.Sin(t * 60);
            shut.style.scale = new Scale(new Vector3(size, size, 1));
            shut.style.rotate = new Rotate(new Angle(turn));
            told = plain || state != Is.Shut ? 0 : Mathf.MoveTowards(told, Hush || wait > 0 || full < goal - .002f || says.text == "" ? 0 : 1, dt * 5);
            line.style.opacity = told;
            if (says.text != "") { string now = stays > 0 ? Keeps : Wants; if (says.text != now) says.text = now; }
            if (Mathf.Abs(full - drawn) > .002f) { drawn = full; ring.MarkDirtyRepaint(); shut[0].MarkDirtyRepaint(); }
            if (burst < 1) return;
            Opens();
            stage.Beat = 1;
            tree.Shiver(At, 1);
            PaperLight.Flash(At + new Vector2(0, 160), Design.Hex(0xffd08a), 1.3f, 620, .9f, 160);
            Sfx.Play("rare");
            Sfx.Play("paper_land", 1.2f);
        }

        void StepBlossom(float dt)
        {
            bool whole = gains.Gifts >= RoadGains.Buds;
            float up = whole ? 1 : state == Is.Taken ? 1 - MaskClimbScreen.Smooth(.45f, .95f, t) : Over(Mathf.Clamp01(t / .42f));
            // What to do with the two is said when both are there.
            float said = state == Is.Open ? MaskClimbScreen.Smooth(.55f, .8f, t) : Mathf.Clamp01(1 - 5 * t);
            if (choose != null) choose.style.opacity = said;
            if (other != null) other.style.opacity = said;
            if (state == Is.Shut || state == Is.Whole || up <= .001f && state == Is.Taken && t > .95f)
            {
                choose?.RemoveFromHierarchy();
                other?.RemoveFromHierarchy();
                choose = null;
                other = null;
                if (!whole) { blossom.RemoveFromHierarchy(); blossom = null; return; }
            }
            if (whole) wide = Mathf.MoveTowards(wide, 1, dt * .8f);
            float size = up * wide * (1 + .015f * Mathf.Sin(time * 1.9f));
            blossom.style.scale = new Scale(new Vector3(size, size, 1));
            blossom.style.opacity = Mathf.Clamp01(up * 2);
            blossom.style.rotate = new Rotate(new Angle(whole ? 6 * poke * Mathf.Sin(time * 26) : 0));
        }

        /// <summary>It swings on its string, less and less.</summary>
        void Hang(Gift g, float dt, bool live, float later)
        {
            if (g.In < 1) g.In = Mathf.Clamp01((t - later) / .5f); else g.Hung += dt;
            g.Lift = Mathf.MoveTowards(g.Lift, g.Over && live ? 1 : 0, dt * 8);
            if (Mathf.Abs(g.Lift - g.Drawn) > .02f) { g.Drawn = g.Lift; g.Sheet.MarkDirtyRepaint(); }
            if (g.Try != null) g.Try.style.opacity = g.Lift;
            float u = Over(g.In);
            g.Seen.style.translate = new Translate((At.x - g.X) * (1 - u), (At.y - GiftTop) * .5f * (1 - u));
            g.Seen.style.scale = new Scale(Vector3.one * Mathf.Max(.05f, .2f + .8f * u) * (1 + .02f * g.Lift));
            g.Seen.style.opacity = Mathf.Clamp01(g.In * 5);
            float swing = 8 * Mathf.Exp(-2.4f * g.Hung) * Mathf.Cos(5.2f * g.Hung) * (g.In < 1 ? g.In : 1) + (g.Over ? 0 : .5f * Mathf.Sin(time * 1.3f + g.Side * 2));
            g.Seen.style.rotate = new Rotate(new Angle(g.Side == 0 ? swing : -swing));
        }

        /// <summary>The one he took flies to whom it is for, a moment later the other one into the shop. Paper he did not take is for nobody: it fades.</summary>
        void Fly(Gift g, float dt)
        {
            if (g.Landed || g.Thing == RoadThing.None) return;
            if (!g.Mine && g.Thing == RoadThing.Pile)
            {
                g.Seen.style.opacity = 1 - MaskClimbScreen.Smooth(.05f, .4f, t);
                if (t < .4f) return;
                g.Landed = true;
                g.Seen.style.display = DisplayStyle.None;
                return;
            }
            float u = Mathf.Clamp01((t - (g.Mine ? .16f : .42f)) / Flies), go = u * u * (3 - 2 * u), size = Mathf.Lerp(g.Mine ? 1 + .07f * Mathf.Clamp01(t / .16f) : 1, .22f, go);
            var start = new Vector2(g.X, GiftTop - Rope);
            var mid = Vector2.Lerp(start + new Vector2(0, Rope + GiftH * .5f), to(g.Thing, g.Mine), go) + new Vector2(0, -70 * Mathf.Sin(Mathf.PI * go));
            var move = mid - start - new Vector2(0, size * (Rope + GiftH * .5f));
            g.Seen.style.translate = new Translate(move.x, move.y);
            g.Seen.style.scale = new Scale(Vector3.one * size);
            g.Seen.style.rotate = new Rotate(new Angle(0));
            g.Seen.style.opacity = 1 - MaskClimbScreen.Smooth(.88f, 1, u);
            if (u < 1) return;
            g.Landed = true;
            g.Seen.style.display = DisplayStyle.None;
            landed(g.Thing, g.Mine);
        }

        static float Over(float u)
        {
            const float s = 1.5f;
            u -= 1;
            return Mathf.Max(.001f, u * u * ((s + 1) * u + s) + 1);
        }
    }
}
