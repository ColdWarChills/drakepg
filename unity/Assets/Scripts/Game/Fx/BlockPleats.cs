using UnityEngine;

namespace Drakepg
{
    internal sealed partial class BlockEffects
    {
        static bool HasAccent(Blow hit) => hit.Special || hit.Kind == "fire" || hit.Kind == "knives"
            || hit.Kind == "cut" || hit.Kind == "trick" || hit.Kind == "poison" || hit.Kind == "wind" || hit.Kind == "frost";

        // The fold defines the silhouette. Fire opens like a sun, a cut splits into an X,
        // poison falls in an upward spray, and the wind turns through a spiral.
        // Set the first frame synchronously so the hit stop holds the open silhouette.
        void FinishAccent(Foe foe, Blow blow, long flash)
        {
            bool large = blow.S == 2;
            string kind = blow.Special ? "special" : blow.Kind;
            bool fan = kind == "knives" || kind == "trick", cross = kind == "cut";
            bool spray = kind == "poison", swirl = kind == "wind";
            var (ink, paper) = kind switch
            {
                "cut" => (0xc53146, 0xffdec6),
                "trick" => (0x773fde, 0xeccfff),
                "knives" => (0x418ee5, 0xb9f9ff),
                "fire" => (0xe84a22, 0xffbf32),
                "poison" => (0x2a8848, 0xcaff43),
                "wind" => (0x1da985, 0x97ffeb),
                "frost" => (0x4786ca, 0xcdffff),
                _ => (0xf6aa33, 0xffe69b)
            };
            var center = new Vector2(foe.X - FoeWidth(foe) * .13f, foe.Aim);
            Flash(foe.Fig, 1, flash);
            GameRoot.I.Shake(large ? .19f : .10f, large ? 6 : 3);
            GameRoot.I.Kick(large ? 14 : 6, fan ? -3 : -7);
            Fx.HitStop((large ? 92 : 38) * Anim.Speed);
            if (large)
            {
                Punch(center);
                Wash(ink, .30f, .20f);
                Push(foe, 111, false);
                Buckle(foe, .98f, fan || cross ? -.52f : .57f);
                Fx.Dust(world, foe.X + 26, Ground, 9, Design.Depth(Ground) + 1);
            }
            // On a killing blow the body itself opens in the freeze. Keep the camera beat above.
            if (!Printed || foe.Fatal != null) return;
            var rays = Shapes.Create(world, center.x, center.y, Fx.OrderFx + 4, "Folded paper");
            int count = cross ? (large ? 12 : 4) : large ? (fan || kind == "frost" ? 12 : 16) : 6;
            float radius = large ? (blow.Special ? 245 : 210) : 117;
            var lit = Design.Hex(paper);
            var dark = Design.Hex(ink);
            var rim = Design.Hex(0xfffbdf);
            void Draw(float u)
            {
                if (rays == null) return;
                rays.Clear();
                float turn = fan ? -.36f - .19f * u : -.15f + (swirl ? 1.8f : .42f) * u;
                float expansion = 1 - Mathf.Pow(1 - u, 3);
                for (int i = 0; i < count; i++)
                {
                    bool main = i % 2 == 0;
                    float a = turn + i * Mathf.PI * 2 / count;
                    if (fan) a = turn + (i < count / 2 ? 0 : Mathf.PI) + (i % (count / 2) - (count / 2 - 1) * .5f) * .18f;
                    if (cross)
                    {
                        main = i < 4;
                        a = (i % 4 + .5f) * Mathf.PI * .5f + (main ? 0 : i < 8 ? -.115f : .115f);
                    }
                    if (spray) a = -Mathf.PI * (.99f - .98f * i / (count - 1));
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var side = new Vector2(-d.y, d.x);
                    // The pleat rolls shut around its central ridge, then coasts outward as a thin sliver.
                    float reach = radius * (main ? 1 : .77f) * (.83f + .42f * expansion);
                    float width = radius * (fan || cross || spray ? .044f : .084f) * Mathf.Cos(u * Mathf.PI * .5f);
                    var basePt = d * (reach * (.33f + .58f * expansion));
                    var tip = d * reach;
                    if (spray)
                    {
                        float drop = 29 + u * u * 147;
                        basePt.y += drop;
                        tip.y += drop;
                    }
                    if (swirl) tip += side * width * 2.2f;
                    var mid = Vector2.Lerp(basePt, tip, .28f);
                    var left = mid + side * width;
                    var right = mid - side * (width * .71f);
                    rays.Tri(main ? lit : dark, basePt.x, basePt.y, left.x, left.y, tip.x, tip.y);
                    rays.Tri(main ? dark : lit, basePt.x, basePt.y, tip.x, tip.y, right.x, right.y);
                    rays.Line(rim, (main ? 3f : 1.6f) * (1 - u), basePt.x, basePt.y, tip.x, tip.y);
                }
                rays.Alpha = Mathf.Clamp01((1 - u) * 2);
            }
            Draw(0);
            Anim.Float(0, 1, large ? .43f : .27f, Draw, Ease.Linear)
                .OnComplete(() => { if (rays != null) Object.Destroy(rays.gameObject); });
        }
    }
}
