using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // The masks room in the painted look (2026-12-22): the yard at the foot of the tower, one big painting
    // (bg_climb_yard, scripts/climb_art.py "place"), the masks on carved pedestals in it, the climbs' banners hung on the
    // tower's wall beside its door. What stands where is this picture's; the paper place keeps its own layout.
    public sealed partial class MaskClimbRoom
    {
        static bool Yard => !ClimbSkin.Paper && Art.Has("bg_climb_yard");

        // The picture on the screen: its scale over 1280 x 720 and its top left corner.
        const float YardScale = 1.15f, YardX = -100, YardY = -108;

        static readonly Rect PaperDoor = new Rect(1086, 163, 80, 132), YardDoor = new Rect(872, 146, 138, 262);
        /// <summary>The tower's door in design px.</summary>
        static Rect Door => Yard ? YardDoor : PaperDoor;
        /// <summary>The climb sign: on the steps (yard), on the door's foot (paper).</summary>
        static Vector2 Sign => Yard ? new Vector2(892, 474) : new Vector2(PaperDoor.center.x, 324);

        static readonly float[] PaperBannerTop = { 206, 116, 26 }, PaperBannerX = { 790, 797, 804 },
            YardBannerTop = { 250, 140, 30 }, YardBannerX = { 1052, 1052, 1052 };
        // Climb 1 lowest, climb 3 highest: the tower's three levels.
        static float[] BannerTop => Yard ? YardBannerTop : PaperBannerTop;
        static float[] BannerX => Yard ? YardBannerX : PaperBannerX;

        static readonly Vector2 PaperCamp = new Vector2(826, 446), YardCamp = new Vector2(742, 598);
        static Vector2 CampFeet => Yard ? YardCamp : PaperCamp;

        // In the yard: the starters left of the row, the climbs' own masks right of the steps, the bought ones in front.
        static readonly Vector2[] YardFeet =
        {
            new Vector2(330, 470), new Vector2(150, 528), new Vector2(292, 640),
            new Vector2(1076, 530), new Vector2(1210, 590), new Vector2(1046, 668),
            new Vector2(432, 512), new Vector2(476, 684), new Vector2(1170, 694), new Vector2(118, 684),
        };
        static Vector2 StandFeet(int k) => Yard ? YardFeet[k] : PaperFeet[k];

        /// <summary>The layer the place is drawn on: under the paper shader, or as it is.</summary>
        static int PlaceLayer => SortingLayer.NameToID(Yard ? "Default" : "Stage");

        void MakeYard()
        {
            var art = Art.Get("bg_climb_yard");
            place.sprite = art;
            place.sortingLayerID = PlaceLayer;
            var size = Art.Size(art);
            float s = YardScale * Design.Width / size.x;
            place.transform.localScale = new Vector3(s, s, 1);
            place.transform.position = Design.World(YardX + Design.Width * YardScale * .5f, YardY + Design.Height * YardScale * .5f, 5);
            // The lantern light on the yard, breathing; a few embers.
            glow = Fx.Image(stage, Fx.Tex.Soft, 720, 560, 0xffb56a, .1f, 1, true, -31950);
            Stretch(glow, 900, 420);
            Fx.Ambient(stage, new[] { "embers" }, -30000);
            new ClimbVignette(Root, .5f).SendToBack();
        }

        SpriteRenderer glow;

        // --- The painted things that stand in it (scripts/climb_hifi.py "props") ---

        static readonly System.Collections.Generic.Dictionary<string, Sprite> props = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>A part of a painted picture (`top` to `foot`, 0 to 1 down it) as a sprite `wide` design px wide, standing on
        /// its foot; null without the art.</summary>
        static Sprite Prop(string key, float wide, float top = 0, float foot = 1)
        {
            string id = key + top + foot;
            if (props.TryGetValue(id, out var s) && s != null) return s;
            var art = Art.Get(key);
            if (art == null) return null;
            var r = art.textureRect;
            var part = new Rect(r.x, r.y + r.height * (1 - foot), r.width, r.height * (foot - top));
            s = Sprite.Create(art.texture, part, new Vector2(.5f, 0), part.width / (wide / Design.PixelsPerUnit), 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.DontSave;
            return props[id] = s;
        }

        // The pedestal under each mask, the worn row's too: its foot stands lower on the yard than the row's own feet.
        static Sprite Pedestal => Yard ? Prop("ui_climb_pedestal", 66) : null;

        /// <summary>A banner's cloth: the painted linen in the climb's colour, its rod and its swallowtail kept in shape.</summary>
        static bool Linen(MeshGenerationContext ctx, Rect box, Color dye)
        {
            var art = Yard ? Art.Get("ui_climb_banner") : null;
            if (art == null) return false;
            var tex = art.texture;
            var from = art.textureRect;
            float[] at = { 0, .085f, .74f, 1 }, y = { box.yMin, box.yMin + 15, box.yMax - 24, box.yMax };
            var mesh = ctx.Allocate(8, 18, tex);
            var region = mesh.uvRegion;
            for (int i = 0; i < 4; i++)
                for (int side = 0; side < 2; side++)
                {
                    var uv = new Vector2((from.x + side * from.width) / tex.width, (from.y + (1 - at[i]) * from.height) / tex.height);
                    mesh.SetNextVertex(new Vertex { position = new Vector3(side == 0 ? box.xMin : box.xMax, y[i], Vertex.nearZ),
                        uv = region.min + Vector2.Scale(uv, region.size), tint = i == 0 ? Color.Lerp(Color.white, dye, .5f) : dye });
                }
            for (ushort i = 0; i < 6; i += 2)
                foreach (ushort k in new ushort[] { 0, 1, 3, 0, 3, 2 }) mesh.SetNextIndex((ushort)(i + k));
            return true;
        }

        void StepYard()
        {
            if (glow == null) return;
            var c = glow.color;
            c.a = .09f + .016f * Mathf.Sin(clock * 1.9f) + .012f * Mathf.Sin(clock * 4.3f + 1.1f);
            glow.color = c;
        }
    }
}
