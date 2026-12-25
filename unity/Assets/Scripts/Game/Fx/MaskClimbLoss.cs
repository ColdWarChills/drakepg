using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // A lost climb says what beat him (2026-12-22, his "more addictive, clear and clean"): a loss he can read is one he can
    // answer. The monsters that broke the masks, each with the masks it broke and the red line of the fight between them, and
    // one answer to the worst of them. And on the run's line, how far he had got before: the mark to beat.
    public sealed partial class MaskClimbScreen
    {
        sealed class Breaker
        {
            public int Source;
            public bool Charge, Boss;
            public readonly List<int> Masks = new List<int>();
        }

        // Floors of the run's twelve cleared in any run before this one (kept over the run's climbs, each its own screen).
        static int runBest;

        /// <summary>Who broke the worn masks on the floor it ended on, in the order they fell; what broke several is one.</summary>
        List<Breaker> Breakers()
        {
            var all = new List<Breaker>();
            for (int i = 0; i < Run.Breaks.Count; i++)
            {
                var b = Run.Breaks[i];
                if (b.Floor != Run.Floor || b.Source < 0) continue;
                // A mask that came back and broke again: its last break.
                bool again = false;
                for (int j = i + 1; j < Run.Breaks.Count; j++) if (Run.Breaks[j].Mask == b.Mask && Run.Breaks[j].Floor == b.Floor) again = true;
                if (again) continue;
                var one = all.Find(o => o.Source == b.Source && o.Charge == b.Charge);
                if (one == null) all.Add(one = new Breaker { Source = b.Source, Charge = b.Charge, Boss = b.Boss });
                one.Masks.Add(b.Mask);
            }
            return all;
        }

        Sprite PictureOf(int source)
        {
            var look = SmallName(source) != null ? SmallLook(source) : LookOf(Monster(source));
            string key = Art.Pick(look?.Art);
            return key != null ? Art.Get(key) : null;
        }

        static string CallOf(int source)
        {
            string small = SmallName(source);
            return small != null ? char.ToUpperInvariant(small[0]) + small.Substring(1) + "s" : Monster(source).Name;
        }

        /// <summary>The breakers in a row, their pictures' top at `y`; `tight` leaves the room under them to a card found.</summary>
        void BrokenBy(float y, bool tight)
        {
            var all = Breakers();
            if (all.Count == 0) { RunNumbers(y); return; }
            float Pic = tight ? 76 : 104, MaskW = tight ? 50 : 60, Face = tight ? 46 : 56, Mid = Pic * .62f;
            const float Way = 50, Gap = 64;
            float total = Gap * (all.Count - 1);
            foreach (var b in all) total += Pic + Way + MaskW * b.Masks.Count;
            float x = 640 - total * .5f;
            string charge = ColorUtility.ToHtmlStringRGB(ChargeColor(2, PaperLook));
            var red = PaperLook ? Design.Hex(0xa8241a) : AimRed;
            for (int i = 0; i < all.Count; i++)
            {
                var b = all[i];
                float w = Pic + Way + MaskW * b.Masks.Count;
                var box = Ui.Rect(overlay, x, y, w, Pic + 26, Color.clear);
                box.pickingMode = PickingMode.Ignore;
                box.name = "climb-broken-" + i;
                var picture = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(picture, 0, 0);
                Ui.Size(picture, Pic, Pic);
                var art = PictureOf(b.Source);
                if (art != null) picture.style.backgroundImage = new StyleBackground(art);
                picture.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                picture.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
                picture.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Bottom);
                picture.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
                box.Add(picture);
                var way = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(way, Pic, 0);
                Ui.Size(way, Way, Pic);
                way.generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    p.strokeColor = p.fillColor = red;
                    p.lineWidth = 2.4f;
                    p.lineCap = LineCap.Round;
                    p.BeginPath();
                    p.MoveTo(new Vector2(7, Mid));
                    p.LineTo(new Vector2(Way - 16, Mid));
                    p.Stroke();
                    p.BeginPath();
                    p.MoveTo(new Vector2(Way - 5, Mid));
                    p.LineTo(new Vector2(Way - 18, Mid - 7));
                    p.LineTo(new Vector2(Way - 18, Mid + 7));
                    p.ClosePath();
                    p.Fill();
                };
                box.Add(way);
                for (int m = 0; m < b.Masks.Count; m++)
                {
                    // Its colour gone and cracked, as it stands in the fight.
                    var face = new ClimbMask(box, Pic + Way + MaskW * (m + .5f), Mid, Face, b.Masks[m]);
                    face.style.unityBackgroundImageTintColor = new Color(.40f, .40f, .47f, .9f);
                    var crack = new VisualElement { pickingMode = PickingMode.Ignore };
                    Ui.Place(crack, 0, 0);
                    Ui.Size(crack, Face, Face);
                    crack.generateVisualContent += ctx =>
                    {
                        // The fight's own tear: pale, with the dark crack inside.
                        var p = ctx.painter2D;
                        p.lineJoin = LineJoin.Miter;
                        for (int pass = 0; pass < 2; pass++)
                        {
                            p.strokeColor = pass == 0 ? Design.Hex(0xfff3dc) : Design.Hex(0x1b1420);
                            p.lineWidth = pass == 0 ? 4.5f : 2;
                            p.BeginPath();
                            p.MoveTo(new Vector2(.46f, .04f) * Face);
                            p.LineTo(new Vector2(.56f, .35f) * Face);
                            p.LineTo(new Vector2(.42f, .60f) * Face);
                            p.LineTo(new Vector2(.54f, .92f) * Face);
                            p.Stroke();
                        }
                    };
                    face.Add(crack);
                }
                string name = CallOf(b.Source);
                Ui.Text(box, w * .5f, Pic + 14, b.Charge ? $"{name}'s  <color=#{charge}>CHARGE</color>" : name, 17, Word(Cream), true, .5f, .5f);
                // One after another, once the run's line has grown.
                box.style.scale = new Scale(Vector3.zero);
                Anim.Float(0, 1, .28f, u => box.style.scale = new Scale(new Vector3(u, u, 1)), Ease.BackOut, .55f + .16f * i);
                x += w + Gap;
            }
            if (!tight) Answer(all, y + Pic + 48);
        }

        /// <summary>One answer: the blocks that stop a charge, when charges broke the most masks; or, when most clicks were lone
        /// blocks of masks that are best joined, what one makes beside what the joined ones make. That is how most climbs are
        /// lost since the blocks come slower (2026-12-23: a click on every block as it lands wins climb 2 in 2 of 62, waiting for
        /// threes in 64 of 64), and until then a plain blow had no answer here.</summary>
        void Answer(List<Breaker> all, float y)
        {
            Breaker worst = null;
            foreach (var b in all) if (b.Charge && (worst == null || b.Masks.Count > worst.Masks.Count)) worst = b;
            bool lone = Run.Leaps && Run.MostlyLone;
            if (worst == null && !lone) return;
            var row = Ui.Rect(overlay, 0, y - 20, 1280, 40, Color.clear);
            row.name = "climb-answer";
            row.pickingMode = PickingMode.Ignore;
            Label Say(string words, bool strong = false) => Ui.Text(row, 640, 20, words, 20, Word(Cream), strong, 0, .5f);
            if (worst != null && (worst.Masks.Count > 1 || !lone))
            {
                // Only the Thornheart's charge asks for three (RefreshRow's `need`).
                int n = worst.Boss && Run.Tier == 1 ? 3 : 2;
                InLine(row, (Joined(row, Run.Worn[0], n, true), 14), (Say(n == 3 ? "Three joined stop its charge" : "Two joined stop a charge"), 0));
                return;
            }
            // The mask he spent alone the most, with its own two numbers as the row says them.
            int kind = Run.Worn[0], clicks = Run.Casts[1] + Run.Casts[2] + Run.Casts[3], alone = 0;
            foreach (int k in Run.Worn) { alone += Run.Lone[k]; if (Run.Lone[k] > Run.Lone[kind]) kind = k; }
            InLine(row, (Say($"{alone} of {clicks} clicks were lone blocks"), 34),
                (Joined(row, kind, 1, false), 10), (Say($"{Run.HitsAlone(kind)} hits", true), 34),
                (Joined(row, kind, Run.BestFor(kind), false), 10), (Say($"{Run.HitsAtBest(kind, Run.Levels[kind])} hits", true), 0));
        }

        /// <summary>That many joined blocks of a mask, small, as they stand in the row; `stops`: in the charge's edge.</summary>
        VisualElement Joined(VisualElement row, int kind, int n, bool stops)
        {
            const float W = 24, H = 32;
            var blocks = Ui.Rect(row, 640, 4, W * n, H, Color.clear);
            blocks.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < n; i++)
                new PaperPiece(blocks, i * W, 0, W, H, kind) { Of = n }.Set(kind, i == 0, i == n - 1, false, 1.5f);
            if (stops) new ClimbBox(blocks, -3, -3, W * n + 6, H + 6, 5).Set(Color.clear, ChargeColor(2, PaperLook), 2.5f);
            return blocks;
        }

        /// <summary>Words and blocks side by side, each with the gap after it, centred once the words' widths are known.</summary>
        static void InLine(VisualElement row, params (VisualElement What, float Gap)[] parts)
        {
            bool placed = false;
            void Place(GeometryChangedEvent _)
            {
                if (placed) return;
                float all = 0;
                foreach (var p in parts)
                {
                    if (!(p.What.layout.width > 0)) return;
                    all += p.What.layout.width + p.Gap;
                }
                placed = true;
                float x = 640 - all * .5f;
                foreach (var p in parts) { p.What.style.left = x; x += p.What.layout.width + p.Gap; }
            }
            foreach (var p in parts) p.What.RegisterCallback<GeometryChangedEvent>(Place);
        }

        /// <summary>How far he had got before this run, on the run's line: the mark to beat, or beaten.</summary>
        void BestMark(float x0, float step, float y, float reached)
        {
            // The line is the same twelve floors at every depth: the mark is for the first time through.
            if (Run.Depth > 1 || Run.StartDepth > 1 || runBest <= 0 || runBest >= 12) return;
            int cleared = (Run.Tier - 1) * 4 + Run.FloorsCleared;
            bool beaten = cleared > runBest;
            float x = x0 + step * (beaten ? reached : runBest);
            var box = Ui.Rect(overlay, x - 60, y - 60, 120, 60, Color.clear);
            box.pickingMode = PickingMode.Ignore;
            box.name = "climb-best-mark";
            var ink = beaten ? Word(Brass) : Word(Muted);
            // Over the pip itself; over a boss's disc it stands clear of it and needs no point.
            bool onBoss = !beaten && runBest % 4 == 0;
            Fonts.Heavy(Ui.Text(box, 60, beaten || onBoss ? 13 : 28, beaten ? "NEW BEST" : "BEST", beaten ? 16 : 13, ink, true, .5f, .5f));
            if (!onBoss)
            {
                var pole = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(pole, 0, 0);
                Ui.Size(pole, 120, 60);
                float foot = beaten ? 34 : 50;
                pole.generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    p.fillColor = ink;
                    p.BeginPath();
                    p.MoveTo(new Vector2(60, foot));
                    p.LineTo(new Vector2(54, foot - 9));
                    p.LineTo(new Vector2(66, foot - 9));
                    p.ClosePath();
                    p.Fill();
                };
                box.Add(pole);
            }
            if (!beaten) return;
            // As the line gets there.
            box.style.scale = new Scale(Vector3.zero);
            Anim.Float(0, 1, .3f, u => box.style.scale = new Scale(new Vector3(u, u, 1)), Ease.BackOut, .85f);
            Anim.After(.85f, () => Sfx.Play("rare"));
        }
    }
}
