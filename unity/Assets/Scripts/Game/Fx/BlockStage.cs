using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The block road's stage pieces shared by its fights and its campfire: the room, the hero (paper doll or today's
    /// figure), his walks in and out, the end fight's banner and the chest. Shapes and particles only (no new pictures).
    /// </summary>
    internal static class BlockStage
    {
        public const float Ground = 500;

        /// <summary>The room's picture (paper layers when it has them) and ambient, and its light as the figures take it.</summary>
        /// <param name="raise">How far the picture is lifted (the fights lift it over their row; the camp, with no row, does not).</param>
        public static (RoomLayers layers, Color light) Room(Transform world, string roomId, float raise = 90)
        {
            var room = Db.Room(roomId);
            RoomLayers layers = null;
            if (room.Scene != null) layers = RoomLayers.Build(world, room.Scene, 640, raise);
            else Backdrop.Draw(world, room.Background, room.Backdrop, raise);
            if (room.Ambient != null) Fx.Ambient(world, room.Ambient);
            return (layers, Color.Lerp(Figure.LightOf(room), Color.white, .4f));
        }

        // Keep spire_foot as the return point, but actually fight in the chapter hall.
        public static (RoomLayers layers, Color light) Spire(Transform world, int floor, float raise = 90)
        {
            var flight = Tower.FlightOf(floor);
            Backdrop.Draw(world, flight.Background, null, raise);
            var (air, tint) = flight.Id switch
            {
                "thornwood" => (new[] { "leaves", "fireflies" }, 0xfff1cf),
                "fen" => (new[] { "mist", "fireflies" }, 0xd3ffef),
                _ => (new[] { "snow", "dust" }, 0xdeeaff)
            };
            Fx.Ambient(world, air, -30000);
            return (null, Design.Hex(tint));
        }

        /// <summary>The hero: the paper doll dressed in his gear (the weapon in his near fist), else today's figure.</summary>
        public static (Figure fig, DollHero doll) Hero(Transform world, Player p, float x, Color light)
        {
            DollHero doll = null;
            if (DollHero.For(p))
            {
                var holder = new GameObject("Block hero");
                holder.transform.SetParent(world, false);
                doll = DollHero.Make(holder.transform, shared: false);
                if (doll != null)
                {
                    doll.FollowGear = false;
                    doll.Dressed.Dress(p);
                }
            }
            var fig = doll != null ? Figure.CreateDoll(world, x, Ground, p.Look, doll.Sprite)
                : Figure.Create(world, x, Ground, p.Look, 1, p.Weapon);
            if (doll == null) fig.EnableBend();
            fig.SetLight(light);
            return (fig, doll);
        }

        /// <summary>The doll's run pace for moving `pxPerSecond` design px a second (texels of its picture a second).</summary>
        public static float Pace(Figure fig, float pxPerSecond)
        {
            var body = fig?.Body;
            if (body == null || body.sprite == null) return 0;
            var px = Design.PixelsPerUnit / body.sprite.pixelsPerUnit * body.transform.localScale.y * Mathf.Abs(fig.transform.localScale.y);
            return DollHero.Pace(pxPerSecond, px);
        }

        /// <summary>
        /// The hero walks (the doll runs its legs at the pace he covers ground, capped so they never strobe) from `from`
        /// to `to` over `seconds`; `place` gets his x each frame; `done` runs when he stands.
        /// </summary>
        public static Anim.Handle Walk(Figure fig, DollHero doll, float from, float to, float seconds, Ease ease, Action<float> place, Action done = null)
        {
            doll?.Walk(Pace(fig, Mathf.Min(Mathf.Abs(to - from) / Mathf.Max(.05f, seconds), 520)));
            if (doll == null) fig.Bend?.Pose(6, .1f);
            return Anim.Float(from, to, seconds, place, ease).OnComplete(() =>
            {
                doll?.Stand();
                fig.Bend?.Pose(0, 0);
                done?.Invoke();
            });
        }

        /// <summary>
        /// The end fight's name on a paper band that sweeps across, holds and sweeps off (the story battle's boss banner, a
        /// smaller one for an Elite).
        /// </summary>
        public static async void Banner(VisualElement ui, string kind, string name, bool small)
        {
            // Above the fighters (under the two sheets), not across them as in the story battle.
            float w = small ? 900 : 1300, h = small ? 80 : 100, y = small ? 146 : 140;
            var band = Felt.MakePatch(ui, (Design.Width - w) / 2, y, w, h, 61,
                new Felt.Patch { Cloth = small ? Design.Hex(0x7a5a2a) : Felt.Red, Thick = 7, Wobble = 2.5f }, -3, false);
            var top = Ui.Text(band.Content, w / 2, small ? 18 : 22, kind, small ? 17 : 20, Felt.Cream, false, .5f, .5f);
            Fonts.Heavy(top);
            top.style.letterSpacing = 6;
            top.style.opacity = .85f;
            Fonts.Title(Ui.Text(band.Content, w / 2, small ? 50 : 61, name, small ? 40 : 50, Felt.Cream, false, .5f, .5f));
            var holder = band.Root;
            holder.style.opacity = 0;
            UiMotion.FadeIn(holder, .1f);
            Sfx.Play("swish");
            await UiMotion.SlideIn(holder, new Vector2(-Design.Width - 200, 0), .26f, 0, Ease.CubicOut).Task;
            if (holder.panel == null) return;
            GameRoot.I.Shake(.15f, small ? 3 : 5);
            Sfx.Play("hit");
            await UiMotion.Move(holder, new Vector2(24, 0), small ? .55f : .75f, Ease.Linear).Task;
            if (holder.panel == null) return;
            Sfx.Play("swish");
            await UiMotion.SlideOut(holder, new Vector2(Design.Width + 300, 0), .22f).Task;
            holder.RemoveFromHierarchy();
        }

        /// <summary>A cut-paper chest like the rooms' (feet at x, y); its lid is returned to be opened.</summary>
        public static Transform Chest(Transform world, float x, float y, out Transform lid, out Shapes[] parts)
        {
            var fig = new GameObject("block chest").transform;
            fig.SetParent(world, false);
            fig.position = Design.World(x, y);
            var order = Design.Depth(y);
            var body = Shapes.Create(fig, x, y, order);
            body.Ellipse(new Color(0, 0, 0, .35f), 0, 0, 104, 20);
            body.Rect(Design.Hex(0x8d5a2b), -44, -55, 88, 52).StrokeRect(Design.Hex(0x3e2723), 3, -44, -55, 88, 52);
            body.Rect(Design.Hex(0xd4a017), -44, -34, 88, 9);
            body.Rect(Design.Hex(0xd4a017), -6, -55, 12, 52);
            var top = Shapes.Create(fig, x, y - 58, order + 2, "lid");
            top.Rect(Design.Hex(0x9c6631), -46, -13, 92, 25).StrokeRect(Design.Hex(0x3e2723), 3, -46, -13, 92, 25);
            top.Rect(Design.Hex(0xd4a017), -46, -3, 92, 7);
            var lockShape = Shapes.Create(fig, x, y - 44, order + 3, "lock");
            lockShape.Rect(Design.Hex(0xf1c40f), -7, -8, 14, 16).StrokeRect(Design.Hex(0x3e2723), 2, -7, -8, 14, 16);
            lid = top.transform;
            parts = new[] { body, top, lockShape };
            return fig;
        }
    }
}
