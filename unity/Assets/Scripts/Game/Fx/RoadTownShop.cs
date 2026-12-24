using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The shop beside the great tree (2026-12-24, his "Maybe a shop of sorts would be also nice", then "Lanter frost thron? what is that?"): a stall with
    /// one word on it. What it sells, the other weapon of every hero he has, lies on a page of its own (RoadTownPanel) and not in the street.
    /// It opens behind his third fight, and is shut and dark when he has everything.
    /// </summary>
    internal sealed class RoadTownShop
    {
        /// <summary>Its place on the square, how big, before whom it stands (in the picture's order).</summary>
        static readonly Vector2 Feet = new Vector2(1120, 452);
        const float Size = 1.62f;
        const int House = 14, Order = 18000, From = 3;
        static readonly Color Shut = new Color(.60f, .60f, .74f);

        readonly RoadGains gains;
        readonly SpriteRenderer stall, shade, sole;
        readonly VisualElement hit;
        readonly RoadTownStrip strip;
        bool open, over;
        float time, comes = 1, hop = 9;

        /// <summary>One can go in.</summary>
        public bool Open => open;
        /// <summary>Something new lies there that he could pay: he has not looked yet.</summary>
        public bool Offers => open && gains.Offers;
        public Vector4 Light => strip.Light;
        /// <summary>How much of its word is to be seen.</summary>
        public float Seen { set => strip.Seen = value; }

        /// <summary>`home`: he has just come back from a fight. `look`: he goes in.</summary>
        public RoadTownShop(Transform world, VisualElement layer, RoadGains gains, bool home, Action look)
        {
            this.gains = gains;
            open = gains.Fights >= From && gains.Goods.Count > 0;
            var go = new GameObject("shop");
            go.transform.SetParent(world, false);
            stall = go.AddComponent<SpriteRenderer>();
            stall.sharedMaterial = Fx.AlphaMaterial;
            stall.sortingOrder = Order;
            shade = MaskClimbScreen.MakeShade(world, "shop");
            sole = MaskClimbScreen.MakeShade(world, "shop sole");
            hit = RoadCut.Feels(layer, Feet.x - 84, Feet.y - 160, 168, 164, "road-stall", on => { over = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, look);
            strip = new RoadTownStrip(layer, Feet.x, Feet.y + 26, 112, "road-shop", false, look);
            // There is none before; the first time it comes up before his eyes.
            stall.enabled = gains.Fights >= From;
            comes = gains.Fights == From && home ? -1 : 1;
            Say();
            Step(0, false);
        }

        void Say()
        {
            stall.sprite = TownHouse.Of(House, open);
            if (stall.sprite != null) Fx.BindTexture(stall);
            stall.color = open ? Color.white : Shut;
            Opens();
        }

        /// <summary>One can go in as soon as it stands there.</summary>
        void Opens()
        {
            hit.style.display = open && comes >= 1 ? DisplayStyle.Flex : DisplayStyle.None;
            strip.There = open && comes >= 1;
        }

        /// <summary>He has bought something: with the last of it the stall is shut.</summary>
        public void Fresh()
        {
            open = open && gains.Goods.Count > 0;
            Say();
        }

        public void Wink() { if (open) hop = 0; }

        /// <summary>`calls`: going in is the next thing to do.</summary>
        public void Step(float dt, bool calls)
        {
            time += dt;
            hop += dt;
            if (comes < 1)
            {
                float was = comes;
                comes = Mathf.Min(1, comes + dt * (comes < 0 ? 1 : 3));
                if (was < 0 && comes >= 0) { Sfx.Play("paper_land", 1.2f); PaperLight.Flash(Feet, Design.Hex(0xffb070), 1, 360, .7f, 90); }
                if (comes >= 1) Opens();
            }
            float up = comes >= 1 ? 1 : comes <= 0 ? 0 : 1 + 2.2f * Mathf.Pow(comes - 1, 3) + 1.2f * Mathf.Pow(comes - 1, 2), jump = hop < .34f ? Mathf.Sin(Mathf.PI * hop / .34f) : 0;
            stall.transform.localScale = new Vector3(1 + .04f * jump, up * (1 + .06f * jump), 1) * Size;
            stall.transform.position = Design.World(Feet.x, Feet.y);
            // Its shade behind it, and right under it, or it seems to hang before the houses; its feet stand lower than theirs.
            float unit = Design.PixelsPerUnit * Size, there = stall.enabled ? up : 0;
            MaskClimbScreen.LayShade(shade, stall.sprite, Feet - new Vector2(0, 8), 0, unit, unit * Mathf.Max(.01f, up), 170, .7f * there);
            MaskClimbScreen.LayShade(sole, RoadHero.Spot(), Feet - new Vector2(-4, 8), 0, 224, 46, 46, .9f * there, 1.5f, new Vector2(0, 1));
            strip.Over = over;
            strip.Say("Shop", calls);
            strip.Step(dt);
        }
    }
}
