using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The shop beside the great tree (2026-12-24, his "Maybe a shop of sorts would be also nice", then "Lanter frost thron? what is that?"): a stall with
    /// one word on it. What it sells, the other weapon of every hero he has, lies on a page of its own (RoadTownPanel) and not in the street.
    /// Until his third fight it is only a shape of dark paper (RoadShape); when he comes home from that one it turns over before his eyes. It is shut
    /// when he has everything.
    /// </summary>
    internal sealed class RoadTownShop
    {
        /// <summary>Its place on the square; how big beside its picture (scripts/climb_things.py), how far over its foot the middle of that is, and how high it
        /// stands; before whom (in the picture's order).</summary>
        static readonly Vector2 Feet = new Vector2(1120, 452);
        const float Size = .86f, Middle = 106.5f * Size, High = 182;
        const int Order = 18000;
        /// <summary>So long after he has come home it turns over, seconds.</summary>
        const float Wait = .9f;

        readonly RoadGains gains;
        readonly SpriteRenderer stall, shade;
        readonly VisualElement hit;
        readonly RoadTownStrip strip;
        bool some, dark, over;
        // `turn`: seconds since it began to turn over (under 0: it will), and how wide that leaves it.
        float turn = 99, wide = 1, hop = 9;

        /// <summary>One can go in: it stands open, and there is something in it.</summary>
        public bool Open => some && !dark;
        /// <summary>Something new lies there that he could pay: he has not looked yet.</summary>
        public bool Offers => Open && gains.Offers;
        /// <summary>How much of its word is to be seen.</summary>
        public float Seen { set => strip.Seen = value; }

        /// <summary>`home`: he has just come back from a fight. `look`: he goes in.</summary>
        public RoadTownShop(Transform world, VisualElement layer, RoadGains gains, bool home, Action look)
        {
            this.gains = gains;
            bool turns = home && gains.Fights == RoadGains.ShopFrom;
            dark = turns || !gains.Shops;
            if (turns) turn = -Wait;
            var go = new GameObject("shop");
            go.transform.SetParent(world, false);
            stall = go.AddComponent<SpriteRenderer>();
            stall.sortingOrder = Order;
            shade = MaskClimbScreen.MakeShade(world, "shop");
            hit = RoadCut.Feels(layer, Feet.x - 84, Feet.y - High, 168, High + 4, "road-stall", on => { over = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, look);
            strip = new RoadTownStrip(layer, Feet.x, Feet.y + 26, 112, "road-shop", false, look);
            Fresh();
            Step(0, false);
        }

        /// <summary>What it has now, and how it looks with it: he has bought something, and with the last of it the stall is shut; or somebody new has
        /// joined him, whose other weapon lies there.</summary>
        public void Fresh()
        {
            some = gains.Shops && gains.Goods.Count > 0;
            var art = Art.Get(dark || some ? "cut_shop" : "cut_shop_shut");
            var shape = dark ? RoadBody.Shape(art, Size) : null;
            stall.sprite = shape != null ? shape : art;
            if (stall.sprite != null) Fx.BindTexture(stall);
            stall.sharedMaterial = dark && shape == null ? Fx.FillMaterial : Fx.AlphaMaterial;
            stall.color = dark && shape == null ? RoadShape.Dark : Color.white;
            // One can go in as soon as it is open.
            hit.style.display = Open ? DisplayStyle.Flex : DisplayStyle.None;
            strip.There = Open;
        }

        public void Wink() { if (Open) hop = 0; }

        void Turns(float dt)
        {
            if (turn > RoadShape.Time) return;
            bool was = turn >= 0;
            turn += dt;
            if (turn < 0) return;
            if (!was) Sfx.Play("rare");
            wide = RoadShape.Wide(turn / RoadShape.Time);
            if (!dark || !RoadShape.Up(turn / RoadShape.Time)) return;
            dark = false;
            Fresh();
            PaperLight.Flash(Feet, Design.Hex(0xffb070), 1, 360, .7f, 90);
        }

        /// <summary>`calls`: going in is the next thing to do.</summary>
        public void Step(float dt, bool calls)
        {
            hop += dt;
            Turns(dt);
            float jump = hop < .34f ? Mathf.Sin(Mathf.PI * hop / .34f) : 0;
            stall.transform.localScale = new Vector3(wide * (1 + .04f * jump), 1 + .06f * jump, 1) * Size;
            stall.transform.position = Design.World(Feet.x, Feet.y - Middle * (1 + .06f * jump));
            float unit = Design.PixelsPerUnit * Size;
            // It begins a little behind the stall's foot, or the stall hovers.
            const float back = 11;
            MaskClimbScreen.LayShade(shade, stall.sprite, Feet - new Vector2(0, back), Middle - back, unit * wide, unit, High, .55f, RoadStage.Hard, RoadStage.Fall);
            strip.Over = over;
            strip.Say("Shop", calls);
            strip.Step(dt);
        }
    }
}
