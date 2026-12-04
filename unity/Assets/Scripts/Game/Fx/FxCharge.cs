using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// A skill's power gathering on the weapon ("going out from the top of a staff, or charging up at a hand, maybe going
    /// from top of the sword to charge up to the handle", the designer): ChargeUp's glow and motes, held on a point that
    /// is read every frame, so they ride the weapon as the hero winds up. With a blade, the light runs from its tip down
    /// to the handle, lighting the blade behind it.
    /// </summary>
    public static partial class Fx
    {
        /// <summary>
        /// Power gathering at `at` (design px, read every frame); with `from` (a blade's tip), it starts there and runs down
        /// to `at` (the grip), the blade lit behind it. Completes when it peaks.
        /// </summary>
        public static Task ChargeOn(Transform parent, Func<Vector2> at, long color, float duration = 300, Func<Vector2> from = null)
        {
            var root = Root(parent);
            if (root == null || at == null) return Task.CompletedTask;
            Vector2 Read(Func<Vector2> f, Vector2 last)
            {
                try
                {
                    return f();
                }
                catch (Exception)
                {
                    return last;
                }
            }
            var grip = Read(at, Vector2.zero);
            var tip = from != null ? Read(from, grip) : grip;
            var holder = Holder(root, tip.x, tip.y, "charge");
            // The motes live in the holder's space, so they gather to wherever the point has moved.
            var sys = new FxSystem(holder) { Temporary = true };
            var soft = Get(Tex.Soft);
            var motes = new Emit
            {
                EdgeRadius = 70,
                EdgeCount = 10,
                MoveTo = Vector2.zero,
                Lifespan = duration,
                Scale = Val.Life(0.9f, 0.2f),
                Tint = color,
                Add = true,
            };
            for (int i = 0; i < 10; i++) sys.Spawn(motes, soft, 0, 0, i, null);
            var glow = Img(holder, soft, 0, 0, color, 0.4f, Depth(902), true);
            ScaleTo(glow, 0.3f, 0.3f);
            // The lit blade: a bright line from the tip to the running light.
            var blade = from != null ? Img(root, Art.White, tip.x, tip.y, color, 0, Depth(901), true) : null;
            var core = from != null ? Img(root, Art.White, tip.x, tip.y, 0xffffff, 0, Depth(901) + 1, true) : null;
            void Lay(SpriteRenderer r, Vector2 a, Vector2 b, float width, float alpha)
            {
                if (r == null) return;
                var d = b - a;
                r.transform.localPosition = P((a.x + b.x) / 2, (a.y + b.y) / 2);
                r.transform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                r.transform.localScale = new Vector3(Mathf.Max(0.01f, d.magnitude), width, 1);
                SetAlpha(r, alpha);
            }
            return Tw(duration, Lin, t =>
            {
                grip = Read(at, grip);
                tip = from != null ? Read(from, tip) : grip;
                // The light runs down the blade over the first two thirds, then swells at the handle.
                var run = from != null ? CubicOut(Mathf.Clamp01(t / 0.66f)) : 1;
                var spot = Vector2.Lerp(tip, grip, run);
                if (holder != null) holder.localPosition = P(spot.x, spot.y);
                var e = CubicIn(t);
                if (glow != null)
                {
                    var s = Mathf.LerpUnclamped(0.3f, 3, e);
                    ScaleTo(glow, s, s);
                    SetAlpha(glow, Mathf.LerpUnclamped(0.4f, 1, e));
                }
                Lay(blade, tip, spot, 9, 0.75f * Mathf.Min(1, t * 3));
                Lay(core, tip, spot, 3, 0.9f * Mathf.Min(1, t * 3));
            }, () =>
            {
                Kill(glow);
                Kill(blade);
                Kill(core);
            }).Task;
        }
    }
}
