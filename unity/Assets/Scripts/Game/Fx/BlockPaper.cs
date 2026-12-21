using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    internal sealed partial class BlockEffects
    {
        // Each book has 16 cells, left-to-right starting at the top. One unscaled cell spans 100 design pixels.
        static readonly Dictionary<string, Sprite[]> books = new Dictionary<string, Sprite[]>();
        static readonly string[] sheets = { "Crane", "Blaze", "Petals", "Wake", "Flecks", "Dust", "Shear", "Aegis", "Crystal", "Ink" };
        static Sprite[] Book(string name)
        {
            if (books.TryGetValue(name, out var cells) && cells[0] != null) return cells;
            var tex = Resources.Load<Texture2D>("Fx/PaperImpact/" + name);
            LoadTrace.Note("Fx/PaperImpact/" + name, tex != null);
            if (tex == null) return null;
            cells = new Sprite[16];
            int sz = tex.width / 4;
            for (int i = 0; i < 16; i++)
            {
                var rect = new Rect(i % 4 * sz, (3 - i / 4) * sz, sz, sz);
                cells[i] = Sprite.Create(tex, rect, Vector2.one * .5f, sz, 0, SpriteMeshType.FullRect);
                cells[i].name = name + " " + i;
            }
            return books[name] = cells;
        }

        static bool Printed => !BlockLooks.Old && BlockLooks.Paper;
        /// <summary>Read once per monster, as it is made (MakeFoe): its fall is the fold.</summary>
        static bool CanFold => Printed && BlockLooks.Kill == 3 && PaperImpactMesh.Available;

        void Sheet(string name, float x, float y, float span, float duration, int order = Fx.OrderFx + 1,
            float angle = 0, long dye = 0xffffff, bool reverse = false, float aspect = 1)
        {
            var cells = Book(name);
            if (cells == null) return;
            var part = Take(cells[0], dye, 1, order, Fx.AlphaMaterial);
            Place(part, x, y, angle, span / 100, span * aspect / 100);
            int cell = -1;
            Play(part, duration, u =>
            {
                int frame = Mathf.Min(15, (int)(u * 16));
                if (reverse) frame = 15 - frame;
                if (cell != frame) part.sprite = cells[cell = frame];
                if (u > .83f) Alpha(part, (1-u) / .17f);
            });
        }

        // The sheet made with the monster (MakeFoe) re-uses its damage block on both sides of the fold, so a lethal hit
        // can start the finish in the same frame as the crease. A monster without one (the end fight's last, the old
        // looks, another kill style) only gets the printed sheets.
        void Buckle(Foe t, float strength, float tilt)
        {
            if (t.Fallen || !Printed) return;
            t.Stock?.Tap(strength, tilt);
        }

        bool FoldOut(Foe t, bool quick)
        {
            var stock = t.Stock;
            if (stock == null) return false;
            DropStuck(t);
            t.Looks.Clear("enemy");
            stock.Crush(Ground, quick, (x, height) =>
            {
                if (world == null) return;
                Sheet("Dust", x, Ground - 3, Mathf.Clamp(height * 1.65f, 210, 408), quick ? .26f : .45f,
                    Design.Depth(Ground) - 3);
                Sfx.Play("paper_land");
                if (!quick) GameRoot.I.Shake(.09f, 3.4f);
            });
            var shadow = Take("dot", 0x1d130d, .43f, Design.Depth(Ground) - 4);
            Play(shadow, PaperImpactMesh.Seconds(quick), u =>
            {
                if (stock == null) { Alpha(shadow, 0); return; }
                float px = Mathf.Max(1, shadow.sprite.rect.width / shadow.sprite.pixelsPerUnit * Design.PixelsPerUnit);
                float rise = Mathf.Sin(Mathf.Min(1, u * 1.79f) * Mathf.PI);
                float width = FoeWidth(t) * Mathf.Lerp(.80f, .31f, Mathf.SmoothStep(0, 1, u * 2));
                Place(shadow, stock.ShadowX, Ground, 0, width / px, 18 / px);
                Alpha(shadow, (.5f - rise * .29f) * Mathf.Clamp01((1-u)*7));
            });
            Gone(t.Fig);
            return true;
        }

        // Keep a small stroke on a single. Let the third run tear through and leave a trail in the room.
        void StrikePaper(Foe t, float x, float y, int s)
        {
            float size = 123 + 59 * s;
            Sheet("Shear", x - size * .21f, y, size, .22f + .035f * s, Fx.OrderFx + 2, 20);
            if (s > 0) Sheet("Wake", x, y, 246 + 83 * s, .23f, Design.Depth(Ground)-1, 49);
            Buckle(t, .44f + s * .25f, -.46f);
        }

        void BurstPaper(Foe t, float x, float y, int s)
        {
            Sheet("Petals", x, y, 156 + s * 73, .25f + .036f * s, Fx.OrderFx + 3);
            // The coloured faces open just as the white core clears.
            if (s > 0) Sheet("Blaze", x + 12, y, 234 + 81 * s, .42f, Fx.OrderFx + 2, -13);
            if (s > 0) Sheet("Wake", x, y, 280 + 89 * s, .29f, Design.Depth(Ground)-1, 7);
            if (s == 2) Sheet("Flecks", x, y, 354, .54f, Fx.OrderFx + 1);
            Buckle(t, .45f + s * .26f, .36f);
        }

        void OtherPaper(Foe t, string id, bool big, bool crit)
        {
            float x = t.X - .14f * FoeWidth(t), y = t.Aim;
            if (id == "swing" && !crit) return;
            float size = big ? 230 : 139;
            switch (id)
            {
                case "poison":
                    Sheet("Ink", x, y, size * .8f, .43f);
                    break;
                case "wind":
                    Sheet("Shear", x - size * .22f, y, size, .27f, angle: -41, dye: 0x65ffdc);
                    Scraps(x, y, new long[] { 0x84e7be, 0xe9ffdc, 0x529e76 }, big ? 12 : 5, -28, 27, 530);
                    break;
                case "frost": case "spark": case "icestorm":
                    Sheet("Crystal", x, y, size * 1.16f, .32f);
                    break;
                case "firestorm": case "meteor":
                    BurstPaper(t, x, y, 2);
                    return;
                case "cut": case "ambush": case "death_mark":
                    Sheet("Shear", x - size * .24f, y, size, .22f, angle: -29, dye: 0xeecaff);
                    break;
                default:
                    if (big || crit) Sheet("Wake", x, y, size * 1.45f, .24f, Design.Depth(Ground)-1, 29);
                    break;
            }
            Buckle(t, big || crit ? .92f : .43f, id == "cut" ? -.51f : .28f);
        }
    }
}