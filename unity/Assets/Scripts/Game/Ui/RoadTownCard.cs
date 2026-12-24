using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What stands under each of the three in the city (2026-12-24): his name, the level the paper takes him to, and what it
    /// costs, gold as soon as there is enough. He and his card are one button. Under the pointer it lifts and says what he gets:
    /// harder blows and more health; the first time his round block.
    /// </summary>
    internal sealed class RoadTownCard
    {
        public const float Wide = 160, High = 97, More = 47, Top = 427;
        const float PlainHigh = 40, ButtonX = 12, ButtonY = 54, ButtonW = Wide - 2 * ButtonX, ButtonH = 33;

        public readonly RoadHero Hero;
        readonly RoadGains gains;
        readonly RoadPaper paper;
        readonly RoadTownStage stage;
        readonly VisualElement hit, seen, sheet, button, more;
        readonly Label has, gets, price, first, second;
        readonly RoadRound round;
        readonly bool plain;
        readonly float x;
        bool over, can, drawnCan;
        float lift, open, drawnOpen = -1, drawnLift = -1, shake, shine, buttonDrawn = -1;
        int paid, shownSteps = -1;

        int Kind => Hero.Of.Kind;

        /// <summary>`plain`: only his name; there is no paper yet and nothing to buy.</summary>
        public RoadTownCard(VisualElement parent, RoadHero hero, RoadGains gains, RoadPaper paper, RoadTownStage stage, bool plain)
        {
            Hero = hero;
            this.gains = gains;
            this.paper = paper;
            this.stage = stage;
            this.plain = plain;
            x = RoadTownStage.Stand[hero.Of.Seat];
            // He and his card feel the pointer together; what is seen moves, what feels stays.
            hit = Ui.Rect(parent, x - Wide * .5f - 4, 212, Wide + 8, Top + High - 212, Color.clear);
            hit.name = "road-gift-" + Kind;
            hit.pickingMode = PickingMode.Position;
            hit.RegisterCallback<PointerEnterEvent>(_ => { over = true; if (!plain) Sfx.Once("tap", 1.2f, .05f); });
            hit.RegisterCallback<PointerLeaveEvent>(_ => over = false);
            hit.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                Give();
            });
            seen = Ui.Rect(parent, x - Wide * .5f, Top, Wide, High + More, Color.clear);
            seen.usageHints = UsageHints.DynamicTransform;
            sheet = Part(seen, 0, 0, Wide, High + More, ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, Wide, plain ? PlainHigh : High + More * open, 6), 4, .5f * lift));
            RoadCut.Word(seen, Wide * .5f, plain ? 19 : 18, ClimbBook.MaskNames[Kind], 26, RoadCut.Of(Kind), .5f, true);
            if (plain) return;

            // "Level 2 -> 3"; the fonts have no arrow.
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(row, 0, 31);
            Ui.Size(row, Wide, 21);
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.Center;
            row.style.alignItems = Align.Center;
            seen.Add(row);
            Label Put()
            {
                var l = new Label { pickingMode = PickingMode.Ignore };
                l.style.fontSize = 17.5f;
                l.style.color = RoadCut.Ink;
                l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
                l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
                Fonts.Heavy(l);
                row.Add(l);
                return l;
            }
            has = Put();
            var arrow = new VisualElement { pickingMode = PickingMode.Ignore };
            arrow.style.width = 30;
            arrow.style.height = 14;
            arrow.generateVisualContent += ctx =>
            {
                const float y = 8;
                RoadCut.Line(ctx, RoadCut.Quiet, 2, new Vector2(6, y), new Vector2(22, y));
                RoadCut.Line(ctx, RoadCut.Quiet, 2, new Vector2(17.5f, y - 4.3f), new Vector2(23, y), new Vector2(17.5f, y + 4.3f));
            };
            row.Add(arrow);
            gets = Put();

            button = Part(seen, ButtonX, ButtonY, ButtonW, ButtonH, ctx =>
            {
                if (can) { RoadCut.GoldPiece(ctx, 0, 0, ButtonW, ButtonH, 5, Mathf.Max(lift, shine), 0); return; }
                // Not enough paper: the same button lies flat in the card.
                var box = RoadCut.Box(0, 0, ButtonW, ButtonH, 5);
                RoadCut.Fill(ctx, box, new Color(.30f, .20f, .10f, .10f));
                RoadCut.Rim(ctx, box, new Color(.36f, .26f, .15f, .42f), 1.2f);
            });
            price = RoadCut.Word(button, ButtonW * .5f, ButtonH * .5f - 1, "", 20, RoadCut.Brown, .5f, true);

            more = Part(seen, 0, High - 4, Wide, More, null);
            round = new RoadRound(more, 10, 2, 38, 38, Kind, true);
            first = RoadCut.Word(more, 0, 11, "", 16, RoadCut.Green, 0, false, true);
            second = RoadCut.Word(more, 0, 30, "", 16, RoadCut.Green, 0, false, true);
            Say();
        }

        static VisualElement Part(VisualElement parent, float x, float y, float w, float h, Action<MeshGenerationContext> draw)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(e, x, y);
            Ui.Size(e, w, h);
            if (draw != null) e.generateVisualContent += draw;
            parent.Add(e);
            return e;
        }

        /// <summary>How much more one level gives, as it is counted in a fight.</summary>
        static int Adds(double of, int steps) => (int)(Math.Round(of * RoadGains.Power(steps + 1)) - Math.Round(of * RoadGains.Power(steps)));

        void Say()
        {
            int steps = shownSteps = gains.StepsOf(Kind);
            has.text = $"Level {steps + 1}";
            gets.text = $"{steps + 2}";
            price.text = $"{gains.Price(Kind)} paper";
            bool block = steps == 0;
            round.style.display = block ? DisplayStyle.Flex : DisplayStyle.None;
            first.text = block ? "New block:" : $"+{Adds(Hero.Of.Kit.Might, steps)} damage";
            second.text = block ? Kind == 6 ? "nobody is hurt" : Kind == 1 ? "burns them all" : "one huge arrow" : $"+{Adds(Hero.Of.Kit.Hp, steps)} health";
            foreach (var l in new[] { first, second })
            {
                l.style.left = block ? 54 : Wide * .5f;
                l.style.translate = new Translate(Length.Percent(block ? 0 : -50), Length.Percent(-50));
                l.style.fontSize = block ? 15 : 16.5f;
            }
        }

        /// <summary>The paper goes to him, a level more.</summary>
        void Give()
        {
            if (plain || paid > 0) return;
            int before = gains.StepsOf(Kind);
            int cost = gains.Price(Kind);
            if (!gains.Give(Kind))
            {
                Sfx.Play("denied");
                shake = 1;
                paper.Short();
                return;
            }
            Sfx.Play("click");
            RoadStore.Save();
            PlayLog.RoadGift(Kind, gains);
            paid++;
            Hero.Of.Steps = before + 1;
            Hero.Waits = true;
            paper.Pay(cost, () => new Vector2(x, 300), () =>
            {
                paid--;
                Hero.Waits = false;
                Hero.Paid();
                stage.Shone[Hero.Of.Seat] = 1;
                Sfx.Play("levelup");
                if (before == 0) Sfx.Play("rare", .9f);
                Say();
                Rise(before);
            });
        }

        /// <summary>What he got goes up over his head.</summary>
        void Rise(int before)
        {
            var root = seen.parent;
            if (root == null) return;
            var green = Design.Hex(0xb6f59a);
            void Up(VisualElement e, float y, float stays)
            {
                e.style.opacity = 0;
                Anim.Float(0, 1, stays, u =>
                {
                    e.style.opacity = Mathf.Clamp01(u * 9) * (1 - MaskClimbScreen.Smooth(.78f, 1, u));
                    e.style.top = y - 34 * (1 - (1 - u) * (1 - u) * (1 - u));
                }, Ease.Linear).OnComplete(() => e.RemoveFromHierarchy());
            }
            if (before == 0)
            {
                var block = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(block, x - 43, 130);
                Ui.Size(block, 86, 86);
                root.Add(block);
                new RoadRound(block, 0, 0, 86, 86, Kind);
                Up(block, 128, 2.2f);
                Up(RoadCut.Lamp(root, x, 118, "New block", 24, Design.Hex(0xffdc85), .5f, true), 122, 2.2f);
                return;
            }
            Up(RoadCut.Lamp(root, x, 0, $"+{Adds(Hero.Of.Kit.Might, before)} damage", 23, green, .5f), 196, 1.7f);
            Up(RoadCut.Lamp(root, x, 0, $"+{Adds(Hero.Of.Kit.Hp, before)} health", 23, green, .5f), 222, 1.7f);
        }

        /// <summary>One frame; `live`: he can be pressed now.</summary>
        public void Step(float dt, bool live)
        {
            bool on = over && live && !plain;
            lift = Mathf.MoveTowards(lift, on ? 1 : 0, dt * 8);
            open = Mathf.MoveTowards(open, on && paid == 0 ? 1 : 0, dt * 8);
            shake = Mathf.Max(0, shake - dt * 3.2f);
            shine = Mathf.Max(0, shine - dt * 1.8f);
            Hero.Step(dt, on);
            if (Hero.At != Vector2.zero) seen.style.translate = new Translate(9 * shake * Mathf.Sin(shake * 22), -3 * lift);
            if (Mathf.Abs(lift - drawnLift) > .02f || Mathf.Abs(open - drawnOpen) > .01f) { drawnLift = lift; drawnOpen = open; sheet.MarkDirtyRepaint(); }
            if (plain) return;
            more.style.opacity = MaskClimbScreen.Smooth(.4f, 1, open);
            // Gold as soon as the count has enough: the paper may still be flying to it.
            can = paid == 0 && gains.CanGive(Kind) && paper.Shown >= gains.Price(Kind);
            if (can != drawnCan)
            {
                drawnCan = can;
                price.style.color = can ? RoadCut.Brown : RoadCut.Faint;
                if (can && dt > 0) { shine = 1; Sfx.Once("glint", 1.1f, .08f); }
                buttonDrawn = -1;
            }
            float ink = Mathf.Max(lift, shine) + (can ? 2 : 0);
            if (Mathf.Abs(ink - buttonDrawn) > .02f) { buttonDrawn = ink; button.MarkDirtyRepaint(); }
        }
    }
}
