using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // The look pass of 2026-12-19: a dark folklore stage. The painted room is baked once into a dark, cool, soft copy;
    // the fighters stand on a flat dark ledge with contact shadows; one light for every figure; raised spirits print in
    // spectral cyan and ivory with a glow behind them, so friend and foe read apart in one frame. Drawing only.
    public sealed partial class MaskClimbScreen
    {
        static readonly Dictionary<Texture, Sprite> darkRooms = new Dictionary<Texture, Sprite>();
        static Material backdropGrade;
        // One warm-white light for hero, monsters and spirits alike.
        static readonly Color StageLight = new Color(1f, .955f, .9f);
        const int LedgeOrder = -31900, ShadowOrder = -31880;
        const float LedgeTop = Ground - 44, LedgeLip = Ground + 8, LedgeBottom = Ground + 120;
        SpriteRenderer heroShadow;

        // The Spire flight whose painting a climb floor stands in.
        static int SpireOf(int tier, int floor) => tier == 2 ? 11 : tier == 3 ? 21 : floor == 2 || floor == 3 ? 11 : 1;

        Transform stageRoom;

        /// <summary>Put up another floor's room in place of the one standing (climb 1 goes into the fen on floor 3).</summary>
        void NewRoom(int floor)
        {
            for (int i = stageRoom.childCount - 1; i >= 0; i--) Object.Destroy(stageRoom.GetChild(i).gameObject);
            // Built the way MakeStage builds it: unscaled at the origin, then sized and placed.
            var scale = stageRoom.localScale;
            var at = stageRoom.position;
            stageRoom.localScale = Vector3.one;
            stageRoom.localPosition = Vector3.zero;
            light = DarkStage(stageRoom, Run.Tier, floor);
            stageRoom.localScale = scale;
            stageRoom.position = at;
            if (place != null && view != null) LayPlace();
            ApplyPaper();
        }

        /// <summary>The climb's room: the flight's painting baked dark, a little ambience, and the ledge. Climb 1 keeps its
        /// rooms (the fen on floor 3); climb 2 is the fen in a green storm light, climb 3 the frost pass in a cold one.</summary>
        Color DarkStage(Transform room, int tier, int floor)
        {
            stageRoom = room;
            place = null;
            placeAir = null;
            laid = null;
            standing.Clear();
            motes.Clear();
            var paper = PlaceOf(tier, floor);
            // Monsters made from now on: a cut card with its border in the paper places.
            PaperMonster.CardBorder = paper != null ? CardEdge : 0;
            if (paper != null) return DrawPlace(room, paper);
            int spire = SpireOf(tier, floor);
            float raise = spire == 1 ? 153 : 83;
            var flight = Tower.FlightOf(spire);
            var picture = Backdrop.Draw(room, flight.Background, null, raise);
            if (picture != null)
            {
                picture.sprite = Darken(picture.sprite);
                // A small shift of colour per climb, multiplied over the baked room, so the three climbs differ at a glance.
                if (tier == 2) picture.color = new Color(.86f, 1f, .8f);
                else if (tier == 3) picture.color = new Color(.84f, .93f, 1.12f);
            }
            string[] air = tier == 2 ? new[] { "rain", "mist" } : tier == 3 ? new[] { "snow", "mist" } : flight.Id switch
            {
                "thornwood" => new[] { "embers" },
                "fen" => new[] { "mist", "embers" },
                _ => new[] { "dust", "embers" }
            };
            Fx.Ambient(room, air, -30000);
            return StageLight;
        }

        static Sprite Darken(Sprite s)
        {
            if (s == null) return null;
            var src = s.texture;
            if (darkRooms.TryGetValue(src, out var done) && done != null) return done;
            if (backdropGrade == null)
            {
                var shader = Resources.Load<Shader>("Fx/ClimbBackdrop");
                if (shader == null || !shader.isSupported) return s;
                backdropGrade = new Material(shader) { hideFlags = HideFlags.DontSave };
            }
            int w = Mathf.Min(1600, src.width), h = Mathf.RoundToInt(w * (float)src.height / src.width);
            backdropGrade.SetFloat("_Radius", 2.4f * src.width / 1280f);
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt, backdropGrade);
            var before = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false)
            {
                name = src.name + " (climb dark)", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply(false, true);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);
            // The same part of the picture at the same size on screen.
            float k = (float)w / src.width;
            var r = s.rect;
            var dark = Sprite.Create(tex, new Rect(r.x * k, r.y * k, r.width * k, r.height * k),
                new Vector2(s.pivot.x / r.width, s.pivot.y / r.height), s.pixelsPerUnit * k, 0, SpriteMeshType.FullRect);
            dark.name = s.name + " dark";
            darkRooms[src] = dark;
            return dark;
        }

        /// <summary>Stretch an effect sprite to w x h design px.</summary>
        static void Stretch(SpriteRenderer r, float w, float h)
        {
            if (r == null || r.sprite == null) return;
            var size = r.sprite.bounds.size * Design.PixelsPerUnit;
            r.transform.localScale = new Vector3(w / Mathf.Max(1, size.x), h / Mathf.Max(1, size.y), 1);
        }

        /// <summary>The theatre slab: a flat dark top the fighters stand on, a lit lip, a darker front with seams.</summary>
        void Ledge(Transform world)
        {
            float cx = Edge / 2, wide = Edge + 600;
            var top = Design.Hex(0x1b1e2a);
            // Every piece is kept, so the other views can hide the ledge.
            var keep = sideGround;
            keep.Add(Backdrop.Rect(world, cx, (LedgeTop + LedgeLip) / 2, wide, LedgeLip - LedgeTop, top, LedgeOrder));
            // Fade the back edge into the room.
            for (int i = 1; i <= 4; i++)
                keep.Add(Backdrop.Rect(world, cx, LedgeTop - 5 * i + 2.5f, wide, 5, Design.Hex(0x1b1e2a, .8f - .19f * i), LedgeOrder));
            keep.Add(Backdrop.Rect(world, cx, (LedgeLip + LedgeBottom) / 2, wide, LedgeBottom - LedgeLip, Design.Hex(0x0d0f16), LedgeOrder + 1));
            keep.Add(Backdrop.Rect(world, cx, LedgeLip, wide, 3, Design.Hex(0x6a6c82), LedgeOrder + 2));
            keep.Add(Backdrop.Rect(world, cx, LedgeLip + 3, wide, 3, Design.Hex(0x05060a), LedgeOrder + 2));
            for (float x = -140; x < Edge + 300; x += 170)
                keep.Add(Backdrop.Rect(world, x, (LedgeLip + LedgeBottom) / 2 + 3, 3, LedgeBottom - LedgeLip - 6, Design.Hex(0x06070b), LedgeOrder + 2));
            // A warm pool of stage light on the slab where the fight happens.
            var pool = Fx.Image(world, Fx.Tex.Soft, 720, Ground - 16, 0xffc58a, .13f, 1, true, LedgeOrder + 3);
            Stretch(pool, 1500, 70);
            var rim = Fx.Image(world, Fx.Tex.Soft, 720, LedgeLip, 0xffd9a8, .10f, 1, true, LedgeOrder + 3);
            Stretch(rim, 1700, 16);
            keep.Add(pool);
            keep.Add(rim);
        }

        /// <summary>A dark contact shadow on the ledge, w design px wide.</summary>
        static SpriteRenderer ContactShadow(Transform world, float x, float y, float w)
        {
            var r = Fx.Image(world, Fx.Tex.Soft, x, y, 0x000000, .78f, 1, false, ShadowOrder);
            Stretch(r, w, w * .2f);
            return r;
        }
    }
}
