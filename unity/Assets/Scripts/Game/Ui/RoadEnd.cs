using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What stands on the screen after a fight (2026-12-25, after his six pictures: "they all are really clear and understandable"): one board, "Victory"
    /// or "Defeat" and which fight it was, who did most, what it brought, what each of the three did, and three presses: the town, the heroes, and the
    /// banner that fights on. After a lost one a small board beside it says what was left. It goes only with a press.
    /// A calm board of slate since that evening (his "still very mobiley, maybe slightly too childish"): its parts stand apart by room and thin lines, not
    /// in boxes; a won one is felt by the gold word, the numbers that run up and a few scraps of paper that come down over its upper edge.
    /// </summary>
    internal sealed class RoadEnd : VisualElement
    {
        /// <summary>The press he was still making for a block counts for nothing.</summary>
        const float Deaf = .45f;
        const float Rolls = .5f;
        /// <summary>The board, how far in its words begin, and where its right column does.</summary>
        const float X = 44, Y = 72, W = 792, H = 528, In = 34, Mid = X + 336, End = X + W - In, Top = Y + 114, Foot = Y + H - 92;
        /// <summary>How wide one more number beside the damage is.</summary>
        const float Column = 86;
        static readonly Color Burnt = Design.Hex(0xb8663a), Lost = Design.Hex(0xd0584a);

        readonly VisualElement all;
        readonly RoadGo go;
        readonly Label paper;
        readonly int brought;
        readonly List<(Label number, RoadKit.Meter bar, double much)> rows = new List<(Label, RoadKit.Meter, double)>();
        readonly double most;
        float time;

        /// <summary>A press counts now.</summary>
        public bool Ready => time > Deaf;
        /// <summary>Beside it stands who comes next, with a picture (RoadCrowd.Board).</summary>
        public readonly bool Shows;

        /// <summary>`number`: which fight it was; `next`: which one the banner goes to, both counted from 0.</summary>
        public RoadEnd(VisualElement root, RoadFight fight, int number, int next, RoadGains gains, Action town, Action heroes, Action on)
        {
            bool won = fight.Won;
            name = "road-end";
            pickingMode = PickingMode.Position;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            style.backgroundColor = new Color(RoadKit.Veil.r, RoadKit.Veil.g, RoadKit.Veil.b, .16f);
            RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            root.Add(this);
            all = RoadCut.Part(this, 0, 0, 1280, 720);
            all.usageHints = UsageHints.DynamicTransform;

            RoadKit.Frame(all, X, Y, W, H);
            // (Over the board's edge and under every word.)
            if (won) falls = RoadCut.Part(all, 0, 0, 1280, 720, ctx => Scraps(ctx, time, X + 14, X + W - 14, Y + 94, 14));

            // How it went, and which one it was, on one base line.
            var head = RoadKit.Row(all, X + In, Y + 17, W - 2 * In, 78, Justify.FlexStart);
            head.style.alignItems = Align.FlexStart;
            var word = RoadKit.NameIn(won ? "Victory" : "Defeat", 60, won ? RoadKit.Gold : Lost);
            word.style.marginTop = -4;
            head.Add(word);
            var which = RoadKit.In($"{(gains.Climb > 0 ? $"Climb {gains.Climb + 1}, fight" : "Fight")} {number + 1}{(number < RoadKits.Road.Length ? $" of {RoadKits.Road.Length}" : "")}, {RoadCrowd.Name(fight.Stop) ?? RoadDock.Foe(fight.Stop)}", 20, RoadKit.Dim, off: 22);
            which.style.marginTop = 39;
            head.Add(which);
            RoadKit.Line(all, X + In, Y + 96, W - 2 * In, RoadKit.Bronze);
            Ui.Rect(all, X + 310, Top + 4, 1.4f, 276, RoadKit.Hair);

            // Who did most.
            var three = new List<RoadUnit>(fight.Heroes);
            three.Sort((a, b) => b.Dealt.CompareTo(a.Dealt));
            most = Math.Max(1, three[0].Dealt);
            var best = three[0];
            Color light = RoadKit.Ground(best.Kind, true), dark = RoadKit.Ground(best.Kind, false), floor = RoadKit.Floor(best.Kind);
            RoadKit.Say(all, X + In, Top, "Best hero", 17, RoadKit.Dim);
            float stands = 125 + RoadTownThing.Light(best.Kind, best.Arm, 230, Tall);
            RoadCut.Part(all, X + In, Top + 28, 250, 194, ctx => RoadKit.Pool(ctx, 250, 194, light, dark, new Vector2(stands, 92), 84, floor, 152));
            RoadTownThing.Picture(all, X + In + 125, Top + 198, 230, Tall, best.Kind, best.Arm);
            RoadKit.Name(all, X + In, Top + 230, ClimbBook.MaskNames[best.Kind], 26, RoadKit.Text);
            RoadKit.Mark(all, RoadKit.RoleMark(best.Kind), X + In, Top + 263, 18, RoadKit.Dim);
            RoadKit.Say(all, X + In + 25, Top + 262, RoadKit.Role(best.Kind), 17, RoadKit.Dim);

            // What it brought.
            brought = fight.Paper;
            RoadKit.Say(all, Mid, Top, "Paper won", 17, RoadKit.Dim);
            var row = RoadKit.Row(all, Mid, Top + 24, End - Mid, 48, Justify.FlexStart);
            // (Its picture has room round it: the sheet itself begins where the words over it do.)
            row.Add(RoadKit.SignIn("paper", 38, -6));
            row.Add(paper = RoadKit.In("0", 40, RoadKit.Text, true, 10));
            // As wide as it will be, so that the word beside it stands still while it runs up.
            paper.style.minWidth = 20 * brought.ToString().Length;
            if (brought > 0)
            {
                var keep = RoadKit.In("Yours to keep", 17, RoadKit.Dim, off: 14);
                keep.style.marginTop = 14;
                row.Add(keep);
            }
            RoadKit.Line(all, Mid, Top + 88, End - Mid);

            // What each of the three did. Whoever holds the blows off or heals has hardly struck anybody, and the board said he had done nothing (2027-01-01): what
            // he kept the crowd from taking and what he gave back stand beside it, as soon as anybody did any of it.
            var more = new List<(string word, Func<RoadUnit, double> of)>();
            void Also(string word, Func<RoadUnit, double> of) { if (three.Exists(h => of(h) >= 1)) more.Add((word, of)); }
            Also("Blocked", h => h.Blocked);
            Also("Healed", h => h.Healed);
            const float barX = Mid + 58;
            float barW = End - barX - Column * more.Count;
            RoadKit.Right(all, barX, Top + 104, barW, "Damage", 17, RoadKit.Dim);
            for (int j = 0; j < more.Count; j++) RoadKit.Right(all, barX + barW + Column * j, Top + 104, Column, more[j].word, 17, RoadKit.Dim);
            for (int i = 0; i < three.Count; i++)
            {
                float y = Top + 132 + 52 * i;
                RoadKit.Tile(all, three[i].Kind, Mid, y, 44, 44);
                RoadKit.Say(all, barX, y - 1, ClimbBook.MaskNames[three[i].Kind], 20, RoadKit.Text, true);
                var number_ = RoadKit.Right(all, barX, y - 3, barW, "0", 22, RoadKit.Text, true);
                rows.Add((number_, new RoadKit.Meter(all, barX, y + 30, barW, 10, 0, Burnt), three[i].Dealt));
                for (int j = 0; j < more.Count; j++)
                {
                    double much = more[j].of(three[i]);
                    var l = RoadKit.Right(all, barX + barW + Column * j, y - 3, Column, "0", 22, much >= 1 ? RoadKit.Text : RoadKit.Dim, true);
                    if (much >= 1) rows.Add((l, null, much));
                }
            }

            // Where to now.
            void If(Action act) { if (Ready) act(); }
            // The tree is in blossom: whoever goes on from here without passing through the town would never hear of it.
            bool joins = gains.Open;
            RoadKit.Button(all, X + In, Foot + 8, 150, 48, joins ? RoadKit.Push.Pay : RoadKit.Push.Plain, "Town", 20, "road-home", () => If(town));
            new RoadKit.Tag(all, X + In + 75, Foot - 8).Word = joins ? RoadDock.NewHero(gains) : null;
            bool rises = false, waits = false;
            foreach (var k in gains.Three()) { rises |= gains.CanGive(k.Kind); waits |= gains.Waits(k.Kind); }
            // Lost, and he could be stronger: that is the thing to press, not the same fight once more. (One gold thing at a time: a new hero comes first.)
            var look = !won && !joins && (rises || waits) ? RoadKit.Push.Pay : RoadKit.Push.Plain;
            RoadKit.Button(all, X + In + 162, Foot + 8, 150, 48, look, "Heroes", 20, "road-heroes", () => If(heroes));
            new RoadKit.Tag(all, X + In + 237, Foot - 8).Word = waits ? "New talent" : rises ? "Level up" : null;
            go = new RoadGo(all, End - RoadGo.W, Foot, "road-go", () => If(on));
            bool ends = won && gains.Ends(number);
            var to = ends ? RoadClimbs.Stop(0, gains.Climb + 1) : gains.Stop(next);
            var dull = RoadResist.Of(to, gains.Team);
            if (ends) go.Say(0, to, $"Climb {gains.Climb + 2}", RoadCrowd.Name(to) ?? "Harder");
            else if (next != number) go.Say(next, to, shrugged: dull);
            // Where the faces of those it resists stand, "Fight again" would run into them.
            else if (dull.Count > 0) go.Say(next, to, line: "Again", shrugged: dull);
            else go.Say(next, to, "Fight again");

            // Beside it: who comes next, if it is a crowd with a picture of its own. After a lost fight they still stand there themselves, and only how many is said.
            Shows = won && to.Named > 0;
            if (Shows) RoadCrowd.Board(all, to, 1242, fight.Around ? Y + H : Y, fight.Around);
            if (!won)
            {
                bool giant = fight.Boss != null;
                int left = fight.Many - fight.Fell;
                float part = Mathf.Clamp01(1 - (float)fight.Done);
                var foe = new RoadFoeBoard(all, 1242 - RoadFoeBoard.Wide(fight.Stop, giant), Y, fight.Stop, giant) { Left = giant ? $"{RoadScreen.Percent(part)}% left" : left == 1 ? "1 monster left" : $"{left} monsters left" };
                if (giant) foe.Set(part, 9);
            }
            Step(0);
        }

        // --- A won one: a few scraps of paper come down over the board's upper edge, once, and are gone where its words begin. ---

        /// <summary>By then the last of them is gone.</summary>
        internal const float Falls = 1.9f;
        readonly VisualElement falls;

        /// <summary>`many` scraps of cream paper between x0 and x1, `time` seconds after the first; at the height `gone` nothing is left of them.</summary>
        internal static void Scraps(MeshGenerationContext ctx, float time, float x0, float x1, float gone, int many)
        {
            for (int i = 0; i < many; i++)
            {
                float r = Mathf.Repeat(i * .6180f + .12f, 1), t = time - .12f - .75f * Mathf.Repeat(i * .7548f + .3f, 1);
                if (t < 0) continue;
                var at = new Vector2(Mathf.Lerp(x0, x1, r) + 12 * Mathf.Sin(t * 4 + i), -14 + (120 + 110 * Mathf.Repeat(i * .4142f, 1)) * t + 60 * t * t);
                float left = Mathf.Clamp01((gone - at.y) / 24);
                if (left <= 0) continue;
                float turn = t * (2 + 3 * r) * (i % 2 == 0 ? 1 : -1) + i, high = 7.4f * (.4f + .6f * Mathf.Abs(Mathf.Cos(t * 4 + i)));
                Vector2 x = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * left, y = new Vector2(-x.y, x.x);
                // A torn corner, so that it is paper and no confetti.
                Vector2[] Scrap(float a, float b) => new[] { at - x * a - y * b, at + x * a * .55f - y * b, at + x * a - y * b * .3f, at + x * a + y * b, at - x * a * .7f + y * b };
                RoadCut.Fill(ctx, Scrap(11.6f, high + 1.6f), RoadKit.Ink);
                RoadCut.Fill(ctx, Scrap(10, high), i % 3 == 0 ? RoadKit.CardLine : RoadKit.Card);
            }
        }

        const float Tall = 162;

        /// <summary>What it will need is read in while they fight, so that nothing stands still as it comes.</summary>
        public static void Ahead(RoadFight fight, params RoadStop[] banners)
        {
            foreach (var h in fight.Heroes)
            {
                RoadBody.Portrait(h.Kind, h.Arm, Tall);
                Art.Preload("ui_face_" + RoadKit.Key(h.Kind));
            }
            foreach (var stop in banners)
            {
                Art.Preload(RoadDock.FoeArt(stop));
                RoadCrowd.Ahead(stop);
            }
            Art.Preload("ui_ic_paper");
        }

        public void Step(float dt)
        {
            time += dt;
            float u = MaskClimbScreen.Smooth(0, 1, Mathf.Clamp01(time / .18f));
            style.opacity = u;
            all.style.translate = new Translate(0, 18 * (1 - u));
            // The numbers run up and the bars fill; nothing waits for them.
            float r = Mathf.Clamp01((time - .12f) / Rolls), run = 1 - (1 - r) * (1 - r) * (1 - r);
            Write(paper, brought * run);
            foreach (var (number, bar, much) in rows)
            {
                Write(number, much * run);
                if (bar != null) bar.Part = (float)(much / most) * run;
            }
            go.Step(dt);
            if (falls != null && falls.parent != null) if (time < Falls) falls.MarkDirtyRepaint(); else falls.RemoveFromHierarchy();
        }

        static void Write(Label l, double x)
        {
            string s = ((int)Math.Round(x)).ToString();
            if (l.text != s) l.text = s;
        }
    }
}
