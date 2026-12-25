using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What stands on the screen after a fight (2026-12-25, after his six pictures: "they all are really clear and understandable"): one board, "Victory"
    /// or "Defeat", which fight it was and what it brought, who did most, what each of the three did, and three presses: the town, the heroes, and the big
    /// red one that fights on. After a lost one a small board beside it says what was left. It goes only with a press.
    /// </summary>
    internal sealed class RoadEnd : VisualElement
    {
        /// <summary>The press he was still making for a block counts for nothing.</summary>
        const float Deaf = .45f;
        const float Rolls = .5f, BarX = 602, BarW = 194;
        static readonly Color Burnt = Design.Hex(0xe0803a), Bright = Design.Hex(0xffbe78);

        readonly VisualElement all;
        readonly RoadGo go;
        readonly Label paper;
        readonly int brought;
        readonly List<(Label number, RoadKit.Meter bar, double dealt)> rows = new List<(Label, RoadKit.Meter, double)>();
        readonly double most;
        float time;

        /// <summary>A press counts now.</summary>
        public bool Ready => time > Deaf;

        /// <summary>`number`: which fight it was; `next`: which one the red button goes to, both counted from 0.</summary>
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

            RoadKit.Frame(all, 42, 62, 798, 600, head: 112, headFill: won ? Design.Hex(0x1f4a30) : Design.Hex(0x4a1c2c));
            RoadCut.Part(all, 52, 71, 778, 104, ctx => Band(ctx, won, 778)).usageHints = UsageHints.None;
            RoadKit.Hard(RoadKit.Mid(all, 42, 72, 798, won ? "Victory" : "Defeat", 74, won ? RoadKit.Gold : Design.Hex(0xf0604f), true), 4);

            // (Under everything that is to be read.)
            if (won) falls = RoadCut.Part(all, 0, 0, 1280, 720, Scraps);

            // Which one it was, and what it brought.
            RoadKit.MakeSlot(all, 68, 194, 200, 290, RoadKit.Slot.Up);
            RoadKit.Mid(all, 68, 206, 200, gains.Climb > 0 ? $"Climb {gains.Climb + 1}, fight" : "Fight", 17, RoadKit.Gold, true);
            RoadKit.Mid(all, 68, 226, 200, $"{number + 1} of {RoadKits.Road.Length}", 30, RoadKit.Text, true);
            RoadKit.Mid(all, 68, 264, 200, RoadDock.Foes[number], 17, RoadKit.Dim);
            RoadKit.Line(all, 88, 300, 160, Design.Hex(0x5c5180));
            RoadKit.Mid(all, 68, 316, 200, "Paper won", 17, RoadKit.Gold, true);
            brought = fight.Paper;
            var row = RoadKit.Row(all, 68, 345, 200, 74);
            row.Add(RoadKit.SignIn("paper", 60));
            row.Add(paper = RoadKit.In("0", 54, RoadKit.Text, true, 10));
            if (brought > 0) RoadKit.Mid(all, 68, 434, 200, "Yours to keep", 17, RoadKit.Dim);

            // Who did most.
            var three = new List<RoadUnit>(fight.Heroes);
            three.Sort((a, b) => b.Dealt.CompareTo(a.Dealt));
            most = Math.Max(1, three[0].Dealt);
            var best = three[0];
            RoadKit.MakeSlot(all, 286, 194, 206, 290, RoadKit.Slot.Up);
            RoadKit.Mid(all, 286, 206, 206, "Best hero", 17, RoadKit.Gold, true);
            RoadTownThing.Picture(all, 389, 416, 190, Tall, best.Kind, best.Arm);
            RoadKit.Mid(all, 286, 425, 206, ClimbBook.MaskNames[best.Kind], 25, RoadKit.Text, true);
            var role = RoadKit.Row(all, 286, 453, 206, 26);
            role.Add(RoadKit.SignIn(RoadKit.RoleSign(best.Kind), 19));
            role.Add(RoadKit.In(RoadKit.Role(best.Kind), 17, RoadKit.Dim, off: 6));

            // What each of the three did.
            RoadKit.MakeSlot(all, 510, 194, 302, 290, RoadKit.Slot.Up);
            RoadKit.Icon(all, "sword", 526, 206, 21);
            RoadKit.Say(all, 554, 206, "Damage", 17, RoadKit.Gold, true);
            for (int i = 0; i < three.Count; i++)
            {
                float y = 240 + 79 * i;
                RoadKit.Tile(all, three[i].Kind, 526, y, 64, 64);
                RoadKit.Say(all, BarX, y + 4, ClimbBook.MaskNames[three[i].Kind], 20, RoadKit.Text, true);
                var number_ = RoadKit.Right(all, BarX, y, BarW, "0", 25, RoadKit.Text, true);
                rows.Add((number_, new RoadKit.Meter(all, BarX, y + 36, BarW, 20, 0, Burnt, Bright), three[i].Dealt));
            }

            // Where to now.
            void If(Action act) { if (Ready) act(); }
            var b = new RoadKit.Knob(all, 68, 508, 200, 122, RoadKit.Push.Plain, "road-home", () => If(town));
            RoadKit.Icon(b.Face, "town", 71, 13, 58);
            RoadKit.Mid(b.Face, 0, 78, 200, "Town", 23, RoadKit.Text, true);
            // As on the bar between two fights: the one in front first and biggest.
            var team = gains.Three();
            bool rises = false, waits = false;
            foreach (var k in team) { rises |= gains.CanGive(k.Kind); waits |= gains.Waits(k.Kind); }
            // Lost, and he could be stronger: that is the thing to press, not the same fight once more.
            var look = !won && (rises || waits) ? RoadKit.Push.Pay : RoadKit.Push.Plain;
            b = new RoadKit.Knob(all, 286, 508, 206, 122, look, "road-heroes", () => If(heroes));
            for (int i = team.Length - 1; i >= 0; i--)
                if (i == 0) RoadKit.Face(b.Face, team[0].Kind, 74, 14, 58); else RoadKit.Face(b.Face, team[i].Kind, i == 1 ? 109 : 49, 20, 50);
            RoadKit.Mid(b.Face, 0, 78, 206, "Heroes", 23, RoadKit.Words(look), true);
            new RoadKit.Tag(all, 389, 498).Word = waits ? "New talent" : rises ? "Level up" : null;
            go = new RoadGo(all, 510, 508, 302, 122, "road-go", () => If(on));
            if (won && gains.Top) go.Say(0, $"Climb {gains.Climb + 2}", line: "Harder");
            else go.Say(next, next == number ? "Fight again" : $"Fight {next + 1}", shrugged: RoadResist.Of(gains.Stop(next), gains.Team));

            if (!won)
            {
                bool giant = fight.Boss != null;
                int left = fight.Many - fight.Fell;
                float part = Mathf.Clamp01(1 - (float)fight.Done);
                var foe = new RoadFoeBoard(all, 1242 - RoadFoeBoard.Wide(giant), 76, number, giant) { Left = giant ? $"{RoadScreen.Percent(part)}% left" : left == 1 ? "1 monster left" : $"{left} monsters left" };
                if (giant) foe.Set(part, 9);
            }
            Step(0);
        }

        // --- A won one is a feast: rays run out from behind the word, a laurel on either side of it, and coloured paper comes down once. ---

        const float Falls = 3.2f;
        readonly VisualElement falls;
        static readonly Color[] Coloured = { Design.Hex(0xf5c65a), Design.Hex(0xfff2d2), Design.Hex(0x7ecb45), Design.Hex(0xe0503c), Design.Hex(0x4f9be0) };

        /// <summary>The field behind the word, w x 104.</summary>
        internal static void Band(MeshGenerationContext ctx, bool won, float w)
        {
            RoadKit.Rays(ctx, w, 104, won ? Design.Hex(0x2f6a42) : Design.Hex(0x63232f), won ? Design.Hex(0x24543a) : Design.Hex(0x4a1c2c), new Vector2(w * .5f, 62), 26);
            if (!won) return;
            for (int layer = 0; layer < 2; layer++)
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 11; i++)
                    {
                        // Up along a bow, a leaf to its outer side, one to its inner side, the last one at its tip.
                        float a = Mathf.Lerp(62, -58, i / 10f) * Mathf.Deg2Rad;
                        var at = new Vector2(w * .5f + side * (w * .17f + 40 * Mathf.Cos(a)), 55 + 40 * Mathf.Sin(a));
                        var up = new Vector2(side * Mathf.Sin(a), -Mathf.Cos(a));
                        var outer = new Vector2(side * Mathf.Cos(a), Mathf.Sin(a));
                        var to = i == 10 ? up : (up + outer * (i % 2 == 0 ? .75f : -.75f)).normalized;
                        Leaf(ctx, at, to, layer == 0 ? 2.2f : 0, layer == 0 ? RoadKit.Ink : i % 2 == 0 ? RoadKit.Gold : Design.Hex(0xd9a03c));
                    }
        }

        static void Leaf(MeshGenerationContext ctx, Vector2 at, Vector2 to, float more, Color c)
        {
            const float far = 21, wide = 5.2f;
            var across = new Vector2(-to.y, to.x);
            var pts = new Vector2[14];
            for (int k = 0; k < 7; k++)
            {
                float u = k / 6f, w = (wide + more) * Mathf.Sin(Mathf.PI * Mathf.Pow(u, .8f));
                var mid = at + to * (u * (far + 2 * more) - more);
                pts[k] = mid + across * w;
                pts[13 - k] = mid - across * w;
            }
            RoadCut.Fill(ctx, pts, c);
        }

        void Scraps(MeshGenerationContext ctx)
        {
            for (int i = 0; i < 46; i++)
            {
                float r = Mathf.Repeat(i * .6180f, 1), q = Mathf.Repeat(i * .7548f + .3f, 1), late = q * 1.3f, t = time - .1f - late;
                if (t < 0) continue;
                float left = Mathf.Clamp01((Falls - .1f - time) / .6f);
                if (left <= 0) continue;
                var at = new Vector2(20 + 850 * r + 16 * Mathf.Sin(t * 5 + i), -20 + (150 + 240 * Mathf.Repeat(i * .4142f, 1)) * t + 70 * t * t);
                float turn = t * (3 + 4 * r) * (i % 2 == 0 ? 1 : -1) + i, thin = .35f + .65f * Mathf.Abs(Mathf.Cos(t * (5 + 3 * q) + i));
                var x = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (7 * left);
                var y = new Vector2(-Mathf.Sin(turn), Mathf.Cos(turn)) * (4.6f * left * thin);
                RoadCut.Fill(ctx, new[] { at - x - y, at + x - y, at + x + y, at - x + y }, Coloured[i % Coloured.Length]);
            }
        }

        const float Tall = 180;

        /// <summary>What it will need is read in while they fight, so that nothing stands still as it comes.</summary>
        public static void Ahead(RoadFight fight, int number, int next)
        {
            foreach (var h in fight.Heroes)
            {
                RoadBody.Portrait(h.Kind, h.Arm, Tall);
                Art.Preload("ui_face_" + RoadKit.Key(h.Kind));
                Art.Preload("ui_ic_" + RoadKit.RoleSign(h.Kind));
            }
            foreach (int i in new[] { number, next }) Art.Preload(RoadDock.FoeArt(i));
            foreach (string s in new[] { "town", "sword", "paper", "heart", "gear" }) Art.Preload("ui_ic_" + s);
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
            foreach (var (number, bar, dealt) in rows)
            {
                Write(number, dealt * run);
                bar.Part = (float)(dealt / most) * run;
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
