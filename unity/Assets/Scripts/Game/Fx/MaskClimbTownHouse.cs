using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The town's houses as pictures (2026-12-22, scripts/climb_town.py): where each place of ClimbTown stands at the
    /// tower's foot, how wide it is, where the mask hangs on its front and the colour of its light. A house's sheet has it
    /// alive on the left and as a ruin on the right, cut by one frame.
    /// </summary>
    public static class TownHouse
    {
        public readonly struct Spot
        {
            public readonly string Key;
            /// <summary>The middle of its foot and its width in design px.</summary>
            public readonly Vector2 Feet;
            public readonly float Wide;
            /// <summary>The middle of its round sign, a share of the picture from its top left.</summary>
            public readonly Vector2 Sign;
            public readonly long Light;
            public Spot(string key, float x, float y, float wide, float signX, float signY, long light = 0xffb45e)
            { Key = key; Feet = new Vector2(x, y); Wide = wide; Sign = new Vector2(signX, signY); Light = light; }
        }

        // By place number (ClimbTown). In groups along the lanes round the square, never in a row; a house and the ones it
        // brings out of the dark (ClimbTown.NearOf) stand near each other.
        public static readonly Spot[] Spots =
        {
            new Spot("ranger", 466, 300, 114, 0.315f, 0.5f), new Spot("fire", 392, 432, 146, 0.335f, 0.49f, 0xff8a48), new Spot("necro", 84, 414, 128, 0.3f, 0.5f, 0xc58cff),
            new Spot("thorn", 226, 424, 142, 0.345f, 0.41f, 0x9fe06a), new Spot("storm", 188, 272, 74, 0.34f, 0.62f, 0xffd258), new Spot("frost", 322, 280, 118, 0.32f, 0.44f, 0xa8dcff),
            new Spot("stone", 1170, 690, 196, 0.345f, 0.445f), new Spot("shell", 1006, 566, 164, 0.34f, 0.38f, 0x7fe6cc), new Spot("ram", 176, 712, 150, 0.325f, 0.47f, 0xff9a50),
            new Spot("fang", 86, 576, 146, 0.345f, 0.475f, 0xff6ad0),
            new Spot("printer", 246, 574, 126, .5f, .5f), new Spot("fortune", 772, 694, 118, .5f, .5f, 0xd7a2ff), new Spot("bell", 898, 650, 116, .5f, .5f, 0xff9a5a),
            new Spot("clock", 648, 650, 72, .5f, .5f, 0x7cc8ff), new Spot("mender", 352, 676, 112, .5f, .5f), new Spot("well", 384, 528, 66, .5f, .5f, 0x6fe8d8),
            new Spot("school", 520, 654, 112, .5f, .5f, 0xffc870)
        };

        /// <summary>The painted town is there (not after a fresh clone, before scripts/unity_art.py).</summary>
        public static bool Ready => Art.Has("bg_climb_town") && Art.Has("ui_town_fire");

        public static readonly string[] Folk = { "smith", "baker", "guard", "child", "scholar", "porter" };

        /// <summary>Loads the town's pictures in the background (the title does it), so the town opens without a stall.</summary>
        public static void Preload()
        {
            if (!Ready) return;
            Art.Preload("bg_climb_town");
            foreach (var s in Spots) Art.Preload("ui_town_" + s.Key);
            foreach (var f in Folk) Art.Preload("ui_town_folk_" + f);
        }

        const float Gap = 8;
        static readonly Dictionary<int, Sprite> cut = new Dictionary<int, Sprite>();

        /// <summary>A place alive or as its ruin, standing on its foot, its width in design px.</summary>
        public static Sprite Of(int place, bool lit)
        {
            int id = place * 2 + (lit ? 1 : 0);
            if (cut.TryGetValue(id, out var s) && s != null) return s;
            var art = Art.Get("ui_town_" + Spots[place].Key);
            if (art == null) return null;
            var r = art.textureRect;
            // The gap between the two pictures is in the sheet's own pixels.
            float gap = Gap * r.width / art.rect.width, w = (r.width - gap) * .5f;
            var part = new Rect(lit ? r.x : r.x + w + gap, r.y, w, r.height);
            // No physics outline (the last false): in the editor Unity traces one for every cut, 350 ms for the town.
            s = Sprite.Create(art.texture, part, new Vector2(.5f, 0), w / (Spots[place].Wide / Design.PixelsPerUnit), 0, SpriteMeshType.FullRect, Vector4.zero, false);
            s.hideFlags = HideFlags.DontSave;
            return cut[id] = s;
        }

        /// <summary>Its height in design px.</summary>
        public static float High(int place) => Of(place, true) is Sprite s && s != null ? s.rect.height / s.rect.width * Spots[place].Wide : Spots[place].Wide * 1.2f;

        /// <summary>The middle of its sign on the screen, in design px.</summary>
        public static Vector2 SignAt(int place)
        {
            var s = Spots[place];
            return s.Feet + new Vector2((s.Sign.x - .5f) * s.Wide, (s.Sign.y - 1) * High(place));
        }

        /// <summary>A small picture of a place on a panel, inside a box `side` wide and high round (x, y).</summary>
        public static VisualElement Picture(VisualElement parent, float x, float y, float side, int place, bool lit)
        {
            var e = Ui.Rect(parent, x - side * .5f, y - side * .5f, side, side, Color.clear);
            e.pickingMode = PickingMode.Ignore;
            if (place < 0 || !Ready) return e;
            e.style.backgroundImage = new StyleBackground(Of(place, lit));
            e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            e.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            e.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Bottom);
            e.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
            return e;
        }
    }
}
