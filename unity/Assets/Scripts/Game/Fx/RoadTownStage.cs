using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The picture of the town between two fights (2026-12-25, after his six pictures of other games and "it looks like it's a 5 year old kindergarden
    /// project"): timber houses with tiled roofs round a cobbled square, late in the day, all drawn by scripts/climb_day.py with one ink line. The great tree on
    /// it is RoadTownTree's. The shop is a picture of its own: boards hang before it until it opens, and it gives way a little when it is pressed.
    /// </summary>
    internal sealed class RoadTownStage
    {
        /// <summary>Where the three who fight stand, by their number in the team, the one in front on the right; and how big they are: the town is a place they stand
        /// in, not a board they stand on (2026-12-25, evening: at 1.02 they were as high as a house's door and window together).</summary>
        public const float Big = .86f;
        public static readonly float[] Stand = { 412, 270, 110 };
        public static float Floor(int seat) => seat == 0 ? 558 : seat == 1 ? 530 : 548;
        /// <summary>How high one of them is, horns and all, at the size 1.</summary>
        public const float High = 206;
        /// <summary>Where the great tree stands: the middle of its trunk on the ground (scripts/climb_day.py).</summary>
        public static readonly Vector2 Tree = new Vector2(699.1f, 440.5f);
        /// <summary>Where the shop's picture lies.</summary>
        static readonly Rect ShopAt = new Rect(900, 200, 380, 350);

        readonly SpriteRenderer light;
        readonly Transform shop;
        float lit, hop;

        /// <summary>`shops`: the shop is open.</summary>
        public RoadTownStage(Transform world, bool shops)
        {
            // Every figure stands in the same late sun as the houses.
            RoadStage.Light(640);
            Shader.SetGlobalVector("_PaperFigure", new Vector4(1, .95f, .865f, 1));
            var town = Art.Get("bg_road_town");
            if (town == null) { Debug.LogWarning("The town's picture is missing."); return; }
            RoadTownTree.Put(world, town, -32000, 1280, 720, new Vector2(640, 360));
            var stall = Art.Get(shops ? "ui_town_shop" : "ui_town_shop_shut");
            if (stall == null) return;
            var foot = new Vector2(ShopAt.width * .5f, ShopAt.height);
            shop = RoadTownTree.Put(world, stall, 1000, ShopAt.width, ShopAt.height, foot).transform.parent;
            shop.position = Design.World(ShopAt.x + foot.x, ShopAt.yMax);
            // The same once more in plain light, over it while the pointer is there.
            light = RoadTownTree.Put(shop, stall, 1001, ShopAt.width, ShopAt.height, foot);
            light.sharedMaterial = Fx.FillMaterial;
            Fx.BindTexture(light);
            light.enabled = false;
        }

        /// <summary>It is pressed.</summary>
        public void Nudge() => hop = 1;

        /// <summary>One frame. `over`: the pointer is on the shop.</summary>
        public void Step(float dt, bool over)
        {
            PaperLight.Step(dt);
            if (shop == null) return;
            lit = Mathf.MoveTowards(lit, over ? 1 : 0, dt * 9);
            if (light.enabled != lit > 0) light.enabled = lit > 0;
            light.color = new Color(1, .96f, .84f, .15f * lit);
            hop = Mathf.Max(0, hop - dt * 3.4f);
            float much = .03f * Mathf.Sin(hop * 14) * hop;
            shop.localScale = new Vector3(1 - much, 1 + much, 1);
        }
    }
}
