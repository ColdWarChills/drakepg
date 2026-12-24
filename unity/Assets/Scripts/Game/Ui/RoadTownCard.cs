using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What stands under each of the three in the city (2026-12-24): his name, the level the paper takes him to, and what it
    /// costs, gold as soon as there is enough. The card is pressed to pay, he himself to be looked at (RoadTownPage). Under the
    /// pointer it lifts and says what he gets: harder blows and more health; the first time his round block. When somebody comes
    /// along instead, all it asks is whether this one stays here.
    /// </summary>
    internal sealed class RoadTownCard
    {
        public const float Wide = 160, High = 97, More = 47, Top = 427;
        const float PlainHigh = 40, ButtonX = 12, ButtonY = 54, ButtonW = Wide - 2 * ButtonX, ButtonH = 33;

        /// <summary>Who stands over it now (the same one with his other weapon, too).</summary>
        public RoadHero Hero;
        readonly RoadGains gains;
        readonly RoadPaper paper;
        readonly RoadTownStage stage;
        readonly Func<bool> ready;
        readonly Action<int> look, paidFor;
        readonly VisualElement him, hit, seen, sheet, button, more, row, dusk;
        readonly Label has, gets, price, news, gift;
        readonly Change blow, health;
        readonly RoadRound round;
        readonly bool plain;
        readonly float x;
        bool over, overHim, can, drawnCan;
        float lift, open, drawnOpen = -1, drawnLift = -1, shake, shine, buttonDrawn = -1;
        int paid, risen;
        Action stays;

        int Kind => Hero.Of.Kind;
        /// <summary>The pointer is on him, or on his card.</summary>
        public bool Over => over || overHim;
        /// <summary>Paper is on its way to him.</summary>
        public bool Paying => paid > 0;
        /// <summary>Somebody else's page is open: how far he has sunk into the dusk. A press on his card turns the page to him.</summary>
        public float Dark;

        /// <summary>Somebody comes along: what stands under this one is only "Stays here", and what a press on it does. Null: his price again.</summary>
        public Action Stays
        {
            set
            {
                stays = value;
                drawnCan = !(can = value != null);
                Say();
            }
        }

        /// <summary>A line of "Arrow 28 -> 38": what it is, what it is now, and what the paper makes of it. The fonts have no arrow.</summary>
        sealed class Change
        {
            readonly Label what, now, then;
            public readonly VisualElement Row;

            public Change(VisualElement parent, float y, float w, float size, Color c)
            {
                Row = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(Row, 0, y - 11);
                Ui.Size(Row, w, 21);
                Row.style.flexDirection = FlexDirection.Row;
                Row.style.justifyContent = Justify.Center;
                Row.style.alignItems = Align.Center;
                parent.Add(Row);
                Label Put(Color ink)
                {
                    var l = new Label { pickingMode = PickingMode.Ignore };
                    l.style.fontSize = size;
                    l.style.color = ink;
                    l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
                    l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
                    Fonts.Heavy(l);
                    Row.Add(l);
                    return l;
                }
                what = Put(RoadCut.Ink);
                now = Put(RoadCut.Ink);
                now.style.marginLeft = 5;
                float s = size / 17.5f;
                var arrow = new VisualElement { pickingMode = PickingMode.Ignore };
                arrow.style.width = 30 * s;
                arrow.style.height = 14 * s;
                arrow.generateVisualContent += ctx =>
                {
                    float at = 8 * s;
                    RoadCut.Line(ctx, RoadCut.Quiet, 2 * s, new Vector2(6 * s, at), new Vector2(22 * s, at));
                    RoadCut.Line(ctx, RoadCut.Quiet, 2 * s, new Vector2(17.5f * s, at - 4.3f * s), new Vector2(23 * s, at), new Vector2(17.5f * s, at + 4.3f * s));
                };
                Row.Add(arrow);
                then = Put(c);
            }

            public void Say(string text, int from, int to) { what.text = text; now.text = from.ToString(); then.text = to.ToString(); }
        }

        /// <summary>`plain`: only his name; there is no paper yet and nothing to buy. `ready`: a press counts now. `look`: he is pressed.
        /// `paidFor`: he has a level more.</summary>
        public RoadTownCard(VisualElement parent, RoadHero hero, RoadGains gains, RoadPaper paper, RoadTownStage stage, bool plain, Func<bool> ready, Action<int> look, Action<int> paidFor)
        {
            this.ready = ready;
            this.look = look;
            this.paidFor = paidFor;
            Hero = hero;
            this.gains = gains;
            this.paper = paper;
            this.stage = stage;
            this.plain = plain;
            x = RoadTownStage.Stand[hero.Of.Seat];
            // What is seen moves, what feels the pointer stays.
            him = Feels(parent, "road-hero-", 212, Top - 212, on => overHim = on, () => { if (stays != null) Press(); else if (ready()) look(Kind); });
            hit = Feels(parent, "road-gift-", Top, plain ? PlainHigh : High, on => over = on, Press);
            seen = Ui.Rect(parent, x - Wide * .5f, Top, Wide, High + More, Color.clear);
            seen.usageHints = UsageHints.DynamicTransform;
            sheet = Part(seen, 0, 0, Wide, High + More, ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, Wide, plain ? PlainHigh : High + More * open, 6), 4, .5f * lift));
            RoadCut.Word(seen, Wide * .5f, plain ? 19 : 18, ClimbBook.MaskNames[Kind], 26, RoadCut.Of(Kind), .5f, true);
            dusk = Part(seen, 0, 0, Wide, High + 8, ctx => RoadCut.Fill(ctx, RoadCut.Box(-1, -1, Wide + 2, (plain ? PlainHigh : High) + 6, 7), new Color(.045f, .035f, .11f, .60f)));
            dusk.style.opacity = 0;
            if (plain) return;

            // "Level 2 -> 3"; the fonts have no arrow.
            row = new VisualElement { pickingMode = PickingMode.Ignore };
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
            round = new RoadRound(more, 9, 2, 38, 38, Kind, true);
            news = RoadCut.Word(more, 51, 11, "New block", 16, RoadCut.Ink, 0, false, true);
            gift = RoadCut.Word(more, 51, 30, "", 14.2f, RoadCut.Green, 0, false, true);
            blow = new Change(more, 12, Wide, 15.5f, RoadCut.Green);
            health = new Change(more, 32, Wide, 15.5f, RoadCut.Green);
            dusk.BringToFront();
            Say();
        }

        VisualElement Feels(VisualElement parent, string id, float y, float h, Action<bool> on, Action down)
        {
            var e = Ui.Rect(parent, x - Wide * .5f - 4, y, Wide + 8, h, Color.clear);
            e.name = id + Kind;
            e.pickingMode = PickingMode.Position;
            e.RegisterCallback<PointerEnterEvent>(_ => { on(true); Sfx.Once("tap", 1.2f, .05f); });
            e.RegisterCallback<PointerLeaveEvent>(_ => on(false));
            e.RegisterCallback<PointerDownEvent>(p =>
            {
                if (p.button != 0) return;
                p.StopPropagation();
                down();
            });
            return e;
        }

        /// <summary>Another card takes its place.</summary>
        public void Drop() { foreach (var e in new[] { him, hit, seen }) e.RemoveFromHierarchy(); }

        void Press()
        {
            if (!ready()) return;
            if (stays != null) { Sfx.Play("click"); stays(); return; }
            // His card is his: with nothing to pay on it, or in the dusk behind another one's page, it opens his own page.
            if (plain || Dark > .3f) look(Kind); else Give();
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

        /// <summary>What one of his blocks does, and how much, as the numbers over the monsters say it.</summary>
        string Blow => RoadTold.Blow(Kind, gains.Holds[Kind]);
        int BlowAt(int steps) => RoadTold.Much(Kind, gains.Holds[Kind], Hero.Of.Kit.Might * RoadGains.Power(steps));
        int HealthAt(int steps) => (int)Math.Round(Hero.Of.Kit.Hp * RoadGains.Power(steps));

        /// <summary>What stands on it now.</summary>
        public void Say()
        {
            if (plain) return;
            int steps = gains.StepsOf(Kind);
            row.style.display = stays == null ? DisplayStyle.Flex : DisplayStyle.None;
            Ui.Place(button, ButtonX, stays == null ? ButtonY : 45);
            buttonDrawn = -1;
            if (stays != null) { price.text = "Stays here"; return; }
            has.text = $"Level {steps + 1}";
            gets.text = $"{steps + 2}";
            price.text = $"{gains.Price(Kind)} paper";
            bool block = steps == 0;
            foreach (var e in new VisualElement[] { round, news, gift }) e.style.display = block ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var c in new[] { blow, health }) c.Row.style.display = block ? DisplayStyle.None : DisplayStyle.Flex;
            gift.text = RoadTold.Own(Kind);
            blow.Say(Blow, BlowAt(steps), BlowAt(steps + 1));
            health.Say("Health", HealthAt(steps), HealthAt(steps + 1));
        }

        /// <summary>The paper goes to him, a level more.</summary>
        void Give()
        {
            if (paid > 0) return;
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
            paper.Settle();
            PlayLog.RoadGift(Kind, gains);
            paid++;
            Hero.Of.Steps = before + 1;
            Hero.Waits = true;
            paper.Pay(cost, () => new Vector2(x, 300), () =>
            {
                paid--;
                Hero.Waits = false;
                Hero.Paid();
                stage.Discs[Hero.Of.Seat].Shone = 1;
                Sfx.Play("levelup");
                if (before == 0) Sfx.Play("rare", .9f);
                Say();
                Rise(before);
                paidFor(Kind);
            });
        }

        /// <summary>What he got goes up over his head.</summary>
        void Rise(int before)
        {
            var root = seen.parent;
            if (root == null) return;
            // What the gift before still says makes room.
            int mine = ++risen;
            var green = Design.Hex(0xb6f59a);
            void Up(VisualElement e, float y, float stays)
            {
                e.style.opacity = 0;
                float left = 1;
                Anim.Float(0, 1, stays, u =>
                {
                    if (mine != risen) left = Mathf.Max(0, left - Time.deltaTime * 9);
                    e.style.opacity = Mathf.Clamp01(u * 9) * (1 - MaskClimbScreen.Smooth(.78f, 1, u)) * left;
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
            Up(RoadCut.Lamp(root, x, 0, $"{Blow} {BlowAt(before + 1)}", 23, green, .5f), 196, 1.7f);
            Up(RoadCut.Lamp(root, x, 0, $"Health {HealthAt(before + 1)}", 23, green, .5f), 222, 1.7f);
        }

        /// <summary>One frame; `live`: he can be pressed now. True: he is under the pointer and stands up to it.</summary>
        public bool Step(float dt, bool live)
        {
            bool on = over && live;
            lift = Mathf.MoveTowards(lift, on ? 1 : 0, dt * 8);
            open = Mathf.MoveTowards(open, on && !plain && stays == null && Dark < .3f && paid == 0 ? 1 : 0, dt * 8);
            shake = Mathf.Max(0, shake - dt * 3.2f);
            shine = Mathf.Max(0, shine - dt * 1.8f);
            dusk.style.opacity = Dark;
            if (Hero.At != Vector2.zero) seen.style.translate = new Translate(9 * shake * Mathf.Sin(shake * 22), -3 * lift);
            if (Mathf.Abs(lift - drawnLift) > .02f || Mathf.Abs(open - drawnOpen) > .01f) { drawnLift = lift; drawnOpen = open; sheet.MarkDirtyRepaint(); }
            bool lit = live && Over;
            if (plain) return lit;
            more.style.opacity = MaskClimbScreen.Smooth(.4f, 1, open);
            // Gold as soon as the count has enough: the paper may still be flying to it.
            can = stays != null || paid == 0 && gains.CanGive(Kind) && paper.Shown >= gains.Price(Kind);
            if (can != drawnCan)
            {
                drawnCan = can;
                price.style.color = can ? RoadCut.Brown : RoadCut.Faint;
                if (can && dt > 0) { shine = 1; Sfx.Once("glint", 1.1f, .08f); }
                buttonDrawn = -1;
            }
            float ink = Mathf.Max(lift, shine) + (can ? 2 : 0);
            if (Mathf.Abs(ink - buttonDrawn) > .02f) { buttonDrawn = ink; button.MarkDirtyRepaint(); }
            return lit;
        }
    }
}
