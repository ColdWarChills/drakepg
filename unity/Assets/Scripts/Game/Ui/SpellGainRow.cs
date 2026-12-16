using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What a won fight trained (SpellProgress.Gains), drawn the same on every card after a fight: one small tile per book
    /// (its cover, name and level, a bar of the wins toward its next level with this win filling in, and one short line),
    /// side by side as many as fit, then one line when a book's paths opened. A level-up pops the level and the bar starts
    /// over; at rest the tile still shows it (the level on green, "Level up!"), so a late look misses nothing. The compact
    /// tile (a boss's first-kill card, where room is short) is the same, smaller.
    /// </summary>
    public static class SpellGainRow
    {
        sealed class Look
        {
            public float W, H, Gap, RowGap, CoverH, TextX, BarY, BarH, NameSize, LvSize, StampW, StampH, PathLine, PathSize;
            public bool Caption;
        }

        static readonly Look Full = new Look
        {
            W = 214, H = 56, Gap = 16, RowGap = 10, CoverH = 52, TextX = 46, BarY = 27, BarH = 10, NameSize = 18, LvSize = 17,
            StampW = 50, StampH = 22, PathLine = 30, PathSize = 17, Caption = true,
        };

        static readonly Look Compact = new Look
        {
            W = 148, H = 52, Gap = 8, RowGap = 8, CoverH = 48, TextX = 38, BarY = 23, BarH = 8, NameSize = 15, LvSize = 14,
            StampW = 38, StampH = 18, PathLine = 26, PathSize = 16, Caption = true,
        };

        const float SegGap = 3;

        static readonly Color Lit = Design.Hex(0x356246);
        static readonly Color Empty = Design.Hex(0xd8c49a);
        static readonly Color Fresh = Design.Hex(0xc9a227);

        static int PerRow(Look k, float width) => Mathf.Max(1, Mathf.FloorToInt((width + k.Gap) / (k.W + k.Gap)));

        /// <summary>How tall Draw draws these gains in `width` (0: none).</summary>
        public static float Height(IList<SpellGain> gains, float width, bool compact = false)
        {
            if (gains == null || gains.Count == 0) return 0;
            var k = compact ? Compact : Full;
            int rows = Mathf.CeilToInt(gains.Count / (float)PerRow(k, width));
            return rows * k.H + (rows - 1) * k.RowGap + (gains.Any(g => g.PathOpens) ? k.PathLine : 0);
        }

        /// <summary>The line under the tiles when paths opened (null: none opened).</summary>
        public static string PathText(IList<SpellGain> gains)
        {
            var names = gains.Where(g => g.PathOpens).Select(g => g.Name).ToList();
            if (names.Count == 0) return null;
            string list = names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " and " + names.Last();
            return names.Count == 1 ? $"New path for {list}: choose it in town." : $"New paths for {list}: choose them in town.";
        }

        /// <summary>The tiles centred on cx from y (top), in rows of what fits in `width`; the animation starts `delay` s in. Returns the height used.</summary>
        public static float Draw(VisualElement parent, float cx, float y, float width, Player player, IList<SpellGain> gains, float delay = 0,
            bool compact = false)
        {
            if (gains == null || gains.Count == 0) return 0;
            var k = compact ? Compact : Full;
            int per = PerRow(k, width);
            for (int i = 0; i < gains.Count; i++)
            {
                int row = i / per, col = i % per;
                int inRow = Mathf.Min(per, gains.Count - row * per);
                float left = cx - (inRow * k.W + (inRow - 1) * k.Gap) / 2;
                Tile(parent, k, left + col * (k.W + k.Gap), y + row * (k.H + k.RowGap), player, gains[i], delay + i * 0.25f);
            }
            float h = Height(gains, width, compact);
            string path = PathText(gains);
            if (path != null)
            {
                if (per == 1) path = "Choose a path in town";
                var line = Ui.Text(parent, cx, y + h - k.PathLine / 2 + 3, path, k.PathSize, Felt.Gold, true, .5f, .5f);
                line.AddToClassList(FeltPass.Keep);
                Fonts.Bold(line);
                line.style.opacity = 0;
                Anim.Float(0, 1, .3f, a => line.style.opacity = a, Ease.Linear, delay + gains.Count * 0.25f + .75f);
            }
            return h;
        }

        /// <summary>The wins a level spans and how many of them `wins` holds (level 5: its last span, full).</summary>
        static (int span, int have) Span(int level, int wins)
        {
            var w = SpellProgress.Data.Wins;
            if (level >= SpellProgress.MaxLevel) return (w[level - 1] - w[level - 2], w[level - 1] - w[level - 2]);
            return (w[level] - w[level - 1], wins - w[level - 1]);
        }

        /// <summary>The tile's short line; `brief` (the compact tile) leaves out the level it leads to.</summary>
        static string Caption(SpellGain g, bool brief)
        {
            if (g.Mastered) return "Mastered";
            if (g.LevelUp) return "Level up!";
            int more = SpellProgress.Data.Wins[g.LevelAfter] - g.WinsAfter;
            return $"{more} more {(more == 1 ? "win" : "wins")}" + (brief ? "" : $" to Lv {g.LevelAfter + 1}");
        }

        static void Tile(VisualElement parent, Look k, float x, float y, Player player, SpellGain g, float delay)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore, name = "spell gain " + g.Id };
            Ui.Place(box, x, y);
            Ui.Size(box, k.W, k.H);
            box.AddToClassList(FeltPass.Keep);
            parent.Add(box);
            var book = BlockBooks.Find(player.Data.ClassId, g.Id);
            if (book != null) BookCovers.Cover(box, 1, (k.H - k.CoverH) / 2, k.CoverH, book, 91).pickingMode = PickingMode.Ignore;
            var name = Ui.Text(box, k.TextX, 2, g.Name, k.NameSize, Felt.Text, true);
            Fonts.Bold(name);

            // The level: plain gold, or on a green stamp once this win raised it.
            var stamp = Ui.Rect(box, k.W - k.StampW, 0, k.StampW, k.StampH, Lit, 5);
            stamp.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
            var level = Ui.Text(stamp, k.StampW / 2, k.StampH / 2, $"Lv {g.LevelBefore}", k.LvSize, Felt.Gold, true, .5f, .5f);
            Fonts.Bold(level);
            void LevelShown(bool raised)
            {
                level.text = $"Lv {(raised ? g.LevelAfter : g.LevelBefore)}";
                stamp.style.backgroundColor = raised ? Lit : new Color(0, 0, 0, 0);
                level.style.color = raised ? Felt.Cream : Felt.Gold;
            }
            LevelShown(false);

            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(bar, k.TextX, k.BarY);
            Ui.Size(bar, k.W - k.TextX, k.BarH);
            box.Add(bar);
            var segs = new List<VisualElement>();
            void Segments(int lvl, int wins, Color fill)
            {
                bar.Clear();
                segs.Clear();
                var (span, have) = Span(lvl, wins);
                float w = (k.W - k.TextX - (span - 1) * SegGap) / span;
                for (int i = 0; i < span; i++)
                    segs.Add(Ui.Rect(bar, i * (w + SegGap), 0, w, k.BarH, i < have ? fill : Empty, 2));
            }
            Segments(g.LevelBefore, g.WinsBefore, Lit);

            Label caption = null;
            if (k.Caption)
            {
                caption = Ui.Text(box, k.TextX, k.BarY + k.BarH + 4, Caption(g, k == Compact), 14, g.LevelUp ? Lit : Felt.TextDim, g.LevelUp);
                if (g.LevelUp) Fonts.Bold(caption);
                caption.style.opacity = 0;
            }
            void ShowCaption(float after)
            {
                if (caption != null) Anim.Float(0, 1, .25f, a => caption.style.opacity = a, Ease.Linear, after);
            }

            box.style.opacity = 0;
            Anim.Float(0, 1, .2f, a => box.style.opacity = a, Ease.Linear, delay);
            // The new win fills in, gold first.
            int fresh = Span(g.LevelBefore, g.WinsBefore).have;
            Anim.After(delay + .35f, () =>
            {
                if (box.panel == null || fresh >= segs.Count) return;
                var seg = segs[fresh];
                seg.style.backgroundColor = Fresh;
                seg.style.transformOrigin = new TransformOrigin(0, Length.Percent(50));
                Anim.Float(0, 1, .22f, s => seg.style.scale = new Scale(new Vector3(s, 1, 1)), Ease.CubicOut);
                Sfx.Play("click");
                if (!g.LevelUp)
                {
                    Anim.After(.35f, () => seg.style.backgroundColor = Lit);
                    ShowCaption(.2f);
                }
            });
            if (!g.LevelUp) return;
            // A level-up: the level pops on its stamp and the bar starts over for the next level (all gold when mastered).
            Anim.After(delay + .8f, () =>
            {
                if (box.panel == null) return;
                LevelShown(true);
                Segments(g.LevelAfter, g.WinsAfter, g.Mastered ? Fresh : Lit);
                Sfx.Play("quest");
                void Pop(float s) => stamp.style.scale = new Scale(new Vector3(s, s, 1));
                Anim.Float(1.7f, 1, .3f, Pop, Ease.BackOut);
                ShowCaption(.1f);
            });
        }
    }
}
