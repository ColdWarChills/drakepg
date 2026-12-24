using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The shop of the town (2026-12-24, his "maybe a shop of sorts would be also nice"): a striped stall on the right of the square, dark
    /// until the tree has given its first gift. On its counter lies what he passed over, side by side under its roof, each with whose it is and its
    /// one price that never changes; what it does stands over the roof while the pointer is on it. A press leads to the heroes' screen, where it is
    /// shown and paid.
    /// </summary>
    internal sealed class RoadTownShop
    {
        const int House = 14, Order = 18000;
        static readonly Vector2 Feet = new Vector2(1120, 418);
        const float Size = 1.62f, Gap = 6, Foot = 430, Right = 1274;
        /// <summary>Up to so many stand upright side by side; more lie flat, two in a row: over the roof its name stands.</summary>
        const int Upright = 3;
        static readonly Vector2 Tall = new Vector2(98, 106), Flat = new Vector2(150, 54);
        static readonly Color Closed = new Color(.60f, .60f, .74f);
        /// <summary>What he passed over flies here.</summary>
        public static readonly Vector2 Door = new Vector2(1112, 372);

        sealed class Good
        {
            public int Thing;
            public VisualElement Seen, Sheet, Try;
            public Label Price;
            public bool Over;
            public float Lift, Ink = -1, Up = 1, Hop = -9;
        }

        readonly VisualElement layer;
        readonly RoadGains gains;
        readonly Func<bool> ready;
        readonly Action<int> look;
        readonly SpriteRenderer stall;
        readonly Label sign;
        readonly VisualElement dark, when, line;
        /// <summary>What the thing under the pointer does, in the place of the shop's name.</summary>
        readonly Label does;
        readonly List<Good> goods = new List<Good>();
        /// <summary>Still on its way here (RoadThing.None: nothing).</summary>
        int comes = RoadThing.None;
        bool open, over;
        float hop = -9, told, stays, said;
        /// <summary>Two things hang in the tree to choose from: nothing here asks to be pressed meanwhile.</summary>
        public bool Rests;
        /// <summary>It says what opens it: that has to be found then.</summary>
        public Action Asked;

        /// <summary>`look`: one of the things is pressed.</summary>
        public RoadTownShop(Transform world, VisualElement layer, RoadGains gains, Func<bool> ready, Action<int> look)
        {
            this.layer = layer;
            this.gains = gains;
            this.ready = ready;
            this.look = look;
            open = gains.Gifts > 0;
            var go = new GameObject("shop");
            go.transform.SetParent(world, false);
            go.transform.position = Design.World(Feet.x, Feet.y);
            go.transform.localScale = Vector3.one * Size;
            stall = go.AddComponent<SpriteRenderer>();
            stall.sprite = TownHouse.Of(House, open);
            stall.sharedMaterial = Fx.AlphaMaterial;
            if (stall.sprite != null) Fx.BindTexture(stall);
            stall.sortingOrder = Order;
            stall.color = open ? Color.white : Closed;
            sign = RoadCut.Lamp(layer, Feet.x, Feet.y - 184, "Shop", 26, RoadCut.Cream, .5f, true);
            sign.style.opacity = open ? 1 : 0;
            does = RoadCut.Strip(layer, Mathf.Min(Feet.x, 1150), Feet.y - 184, "", 20, RoadCut.Cream, out line);
            line.style.opacity = 0;
            if (!open)
            {
                // Closed, it says what opens it.
                RoadCut.Strip(layer, Mathf.Min(Feet.x, 1140), Feet.y - 178, "Opens with the first bud", 19, RoadCut.Cream, out when);
                when.style.opacity = 0;
                dark = RoadCut.Feels(layer, Feet.x - 82, Feet.y - 160, 164, 164, "road-stall", on => { over = on; if (!on) return; Sfx.Once("tap", 1.2f, .05f); if (ready()) Asked?.Invoke(); }, () => { if (!ready()) return; hop = 0; stays = 2.4f; Sfx.Play("tap", .9f); Asked?.Invoke(); });
            }
            Fill();
        }

        /// <summary>This one is on its way: it is not shown before it is there.</summary>
        public void Expect(int thing) { if (!goods.Exists(g => g.Thing == thing)) comes = thing; }

        /// <summary>It is there: the stall lights up with the first one.</summary>
        public void Arrive(int thing)
        {
            comes = RoadThing.None;
            if (!open)
            {
                open = true;
                stall.sprite = TownHouse.Of(House, true);
                if (stall.sprite != null) Fx.BindTexture(stall);
                stall.color = Color.white;
                dark?.RemoveFromHierarchy();
                when?.RemoveFromHierarchy();
                PaperLight.Flash(Feet, Design.Hex(0xffb070), 1, 360, .7f, 90);
            }
            hop = 0;
            Sfx.Play("paper_land", 1.2f);
            Fill();
            foreach (var g in goods) if (g.Thing == thing) g.Up = 0;
        }

        /// <summary>Everything that lies here now, before the stall and no lower: the ground under it is the giants'.</summary>
        public void Fill()
        {
            foreach (var g in goods) g.Seen.RemoveFromHierarchy();
            goods.Clear();
            var all = new List<int>();
            foreach (int thing in gains.Shop) if (thing != comes) all.Add(thing);
            bool tall = all.Count <= Upright;
            var size = tall ? Tall : Flat;
            int across = tall ? all.Count : 2;
            float wide = across * size.x + (across - 1) * Gap, left = Mathf.Min(Feet.x - wide * .5f, Right - wide);
            for (int i = 0; i < all.Count; i++)
            {
                // The last one alone in its row lies in the middle.
                float x = left + (!tall && i == all.Count - 1 && i % 2 == 0 ? (wide - size.x) * .5f : i % across * (size.x + Gap));
                int rows = (all.Count + across - 1) / across;
                goods.Add(Make(all[i], x, Foot - (rows - i / across) * (size.y + Gap) + Gap, size, tall));
            }
        }

        Good Make(int thing, float x, float y, Vector2 size, bool tall)
        {
            var g = new Good { Thing = thing };
            float w = size.x, h = size.y;
            var hit = RoadCut.Part(layer, x, y, w, h + 5);
            g.Seen = hit;
            hit.usageHints = UsageHints.DynamicTransform;
            hit.style.transformOrigin = new TransformOrigin(w * .5f, h);
            g.Sheet = RoadCut.Part(hit, 0, 0, w, h + 5, ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, w, h, 5), 3, .6f * g.Lift));
            string name = RoadTownThing.Name(thing), price = $"{RoadThing.Price(thing)} paper";
            // Under the pointer the same as on a gift of the tree: a press shows it, it does not buy it yet.
            void Try(float mx, float my, float mw, float mh, float letters)
            {
                g.Try = RoadCut.Part(hit, mx - mw * .5f, my - mh * .5f, mw, mh, ctx => RoadCut.Fill(ctx, RoadCut.Box(0, 0, mw, mh, 4), new Color(RoadCut.Night.r, RoadCut.Night.g, RoadCut.Night.b, .84f)));
                RoadCut.Word(g.Try, mw * .5f, mh * .5f - 1, "Try it", letters, RoadCut.Cream, .5f, false, true);
                g.Try.style.opacity = 0;
            }
            if (tall)
            {
                RoadTownThing.Picture(hit, w * .5f, 27, w - 12, 48, thing);
                RoadCut.Fit(RoadCut.Word(hit, w * .5f, 61, name, 17, RoadTownThing.Ink(thing), .5f, true), w - 8, 17);
                RoadCut.Word(hit, w * .5f, 77, RoadTownThing.Line(thing), 14, RoadCut.Faint, .5f, false, true);
                g.Price = RoadCut.Word(hit, w * .5f, 94, price, 16, RoadCut.Faint, .5f, false, true);
                Try(w * .5f, 38, 60, 22, 15.5f);
            }
            else
            {
                RoadTownThing.Picture(hit, 28, h * .5f, 48, h - 4, thing);
                RoadCut.Fit(RoadCut.Word(hit, 55, 18, name, 18, RoadTownThing.Ink(thing), 0, true), w - 61, 18);
                g.Price = RoadCut.Word(hit, 55, 37, price, 16, RoadCut.Faint, 0, false, true);
                Try(28, h - 15, 47, 19, 14);
            }
            RoadCut.Feels(hit, 0, 0, w, h, "road-shop-" + thing, on => { g.Over = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, () => { if (ready()) look(thing); });
            return g;
        }

        /// <summary>He looks for what can be pressed: it hops.</summary>
        public void Wink(float later)
        {
            for (int i = 0; i < goods.Count; i++) goods[i].Hop = -later - .06f * i;
        }

        public void Step(float dt, bool live)
        {
            float jump = 0;
            if (hop > -5) { hop += dt; if (hop > .34f) hop = -9; else jump = Mathf.Sin(Mathf.PI * hop / .34f); }
            stall.transform.localScale = new Vector3(Size * (1 + .03f * jump), Size * (1 - .05f * jump), 1);
            if (!open)
            {
                stays = over && live ? Mathf.Max(stays, .3f) : Mathf.Max(0, stays - dt);
                told = Mathf.MoveTowards(told, stays > 0 ? 1 : 0, dt * 6);
                when.style.opacity = told;
            }
            bool tells = false;
            foreach (var g in goods)
            {
                g.Lift = Mathf.MoveTowards(g.Lift, g.Over && live ? 1 : 0, dt * 8);
                if (Mathf.Abs(g.Lift - g.Ink) > .02f) { g.Ink = g.Lift; g.Sheet.MarkDirtyRepaint(); g.Try.style.opacity = g.Lift; }
                if (g.Over && live) { tells = true; string now = RoadTownThing.Does(g.Thing); if (does.text != now) does.text = now; }
                g.Up = Mathf.MoveTowards(g.Up, 1, dt * 3.4f);
                float up = 0;
                if (g.Hop > -5) { g.Hop += dt; if (g.Hop > .34f) g.Hop = -9; else if (g.Hop > 0) up = 8 * Mathf.Sin(Mathf.PI * g.Hop / .34f); }
                g.Seen.style.translate = new Translate(0, -3 * g.Lift - up);
                float s = 1.6f, u = g.Up - 1, size = Mathf.Max(.01f, u * u * ((s + 1) * u + s) + 1);
                g.Seen.style.scale = new Scale(new Vector3(size, size, 1));
                g.Price.style.color = !Rests && gains.Paper >= RoadThing.Price(g.Thing) ? RoadCut.Calls : RoadCut.Faint;
            }
            said = Mathf.MoveTowards(said, tells ? 1 : 0, dt * 7);
            line.style.opacity = said;
            sign.style.opacity = open ? 1 - said : 0;
        }
    }
}
