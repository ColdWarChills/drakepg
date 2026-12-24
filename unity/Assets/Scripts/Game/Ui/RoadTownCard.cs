using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What stands under each of the three in the town (2026-12-24): his name, the level the paper takes him to (in the colour of the sign's level as long as
    /// it is under it), and what it costs, gold as soon as there is enough. The card is pressed to pay, he himself to be looked at (RoadHeroes). Under the
    /// pointer it lifts and says what he gets: harder blows and more health; the first time his round block. When he has a card to
    /// choose, the gold says that instead and leads there. While two gifts hang in the tree it is folded: name and level, nothing to pay.
    /// </summary>
    internal sealed class RoadTownCard
    {
        public const float Wide = 142, High = 91, More = 37, Top = RoadTownStage.Feet + 18;
        const float PlainHigh = 38, ButtonX = 10, ButtonY = 50, ButtonW = Wide - 2 * ButtonX, ButtonH = 32, HeroHigh = 150, Folds = ButtonH + 5;

        /// <summary>Who stands over it.</summary>
        public readonly RoadHero Hero;
        readonly RoadGains gains;
        readonly RoadPaper paper;
        readonly RoadTownStage stage;
        readonly Func<bool> ready;
        readonly Action<int> look, paidFor;
        readonly VisualElement seen, sheet, button, more, row, arrow, onHim, onCard;
        readonly Label has, gets, price, news, gift;
        readonly Change blow, health;
        readonly RoadRound round;
        readonly bool plain;
        readonly float x;
        bool over, overHim, can, gold;
        float lift, open, drawnOpen = -1, drawnLift = -1, shake, shine, buttonDrawn = -1, folded, beside;
        int paid;
        /// <summary>What went up over him so far.</summary>
        int[] risen = { 0 };

        int Kind => Hero.Of.Kind;
        /// <summary>The pointer is on him, or on his card.</summary>
        public bool Over => over || overHim;
        /// <summary>His paper is still on its way to him.</summary>
        public bool Busy => paid > 0;
        /// <summary>So far beside him goes up what he got: something else hangs over him. Words on their way already move there too.</summary>
        public float Aside;
        /// <summary>Something else is to be chosen first: his card is folded, a press on it leads to him.</summary>
        public bool Quiet;
        /// <summary>He has a card to choose first; he has the last level.</summary>
        bool Chooses => gains.Waits(Kind) && paid == 0;
        bool Full => gains.Full(Kind) && paid == 0;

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
            onHim = Feels(parent, "road-hero-", Top - HeroHigh, HeroHigh, on => overHim = on, () => { if (ready()) look(Kind); });
            onCard = Feels(parent, "road-gift-", Top, plain ? PlainHigh : High, on => over = on, Press);
            seen = Ui.Rect(parent, x - Wide * .5f, Top, Wide, High + More, Color.clear);
            seen.usageHints = UsageHints.DynamicTransform;
            sheet = RoadCut.Part(seen, 0, 0, Wide, High + More, ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, Wide, plain ? PlainHigh : High + (More + Folds * folded) * open - Folds * folded, 6), 4, .5f * lift));
            RoadCut.Word(seen, Wide * .5f, plain ? 18 : 17, ClimbBook.MaskNames[Kind], 24, RoadCut.Of(Kind), .5f, true);
            if (plain) return;

            // "Level 2 -> 3"; the fonts have no arrow.
            row = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(row, 0, 28);
            Ui.Size(row, Wide, 21);
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.Center;
            row.style.alignItems = Align.Center;
            seen.Add(row);
            Label Put()
            {
                var l = new Label { pickingMode = PickingMode.Ignore };
                l.style.fontSize = 16.8f;
                l.style.color = RoadCut.Ink;
                l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
                l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
                Fonts.Heavy(l);
                row.Add(l);
                return l;
            }
            has = Put();
            arrow = RoadCut.Arrow(row, 16.8f, RoadCut.Quiet);
            gets = Put();

            button = RoadCut.Part(seen, ButtonX, ButtonY, ButtonW, ButtonH, ctx =>
            {
                if (gold) { RoadCut.GoldPiece(ctx, 0, 0, ButtonW, ButtonH, 5, Mathf.Max(lift, shine), 0); return; }
                // Not enough paper: the same button lies flat in the card.
                var box = RoadCut.Box(0, 0, ButtonW, ButtonH, 5);
                RoadCut.Fill(ctx, box, new Color(.30f, .20f, .10f, .10f));
                RoadCut.Rim(ctx, box, new Color(.36f, .26f, .15f, .42f), 1.2f);
            });
            price = RoadCut.Fit(RoadCut.Word(button, ButtonW * .5f, ButtonH * .5f - 1, "", 20, RoadCut.Brown, .5f, true), ButtonW - 18, 20);

            more = RoadCut.Part(seen, 0, High - 4, Wide, More, null);
            round = new RoadRound(more, 5, 2, 34, 34, Kind, true);
            news = RoadCut.Word(more, 43, 11, "New block", 15.5f, RoadCut.Ink, 0, false, true);
            gift = RoadCut.Fit(RoadCut.Word(more, 43, 29, "", 13.5f, RoadCut.Green, 0, false, true), Wide - 48, 13.5f);
            blow = new Change(more, 10, Wide, 15.5f, RoadCut.Green);
            health = new Change(more, 27.5f, Wide, 15.5f, RoadCut.Green);
            Say();
        }

        VisualElement Feels(VisualElement parent, string id, float y, float h, Action<bool> on, Action down) =>
            RoadCut.Feels(parent, x - Wide * .5f - 3, y, Wide + 6, h, id + Kind, o => { on(o); if (o) Sfx.Once("tap", 1.2f, .05f); }, down);

        /// <summary>He stands here again with something else in his hand: what still rises over him makes room for what comes next.</summary>
        public void Follows(RoadTownCard before) => risen = before.risen;

        /// <summary>Somebody else stands here now.</summary>
        public void Drop()
        {
            foreach (var e in new[] { onHim, onCard, seen }) e.RemoveFromHierarchy();
        }

        void Press()
        {
            if (!ready()) return;
            // With nothing to pay on it his card leads to him.
            if (plain || Quiet || Chooses || Full) look(Kind); else Give();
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
            bool rises = !Chooses && !Full;
            buttonDrawn = -1;
            has.text = $"Level {steps + 1}";
            has.style.color = steps < gains.Next ? RoadCut.Under : RoadCut.Ink;
            gets.text = $"{steps + 2}";
            arrow.style.display = gets.style.display = rises ? DisplayStyle.Flex : DisplayStyle.None;
            button.style.display = Full && !Chooses ? DisplayStyle.None : DisplayStyle.Flex;
            Ui.Place(row, 0, Full && !Chooses ? 41 : 28);
            price.text = Chooses ? RoadTold.Choose : $"{gains.Price(Kind)} paper";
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
            paper.Pay(cost, () => Hero.At, () =>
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
            var all = risen;
            int mine = ++all[0];
            var green = Design.Hex(0xb6f59a);
            float top = Top - HeroHigh;
            void Up(VisualElement e, float y, float stays)
            {
                y -= e.style.height.value.value * .5f;
                e.style.opacity = 0;
                float left = 1;
                Anim.Float(0, 1, stays, u =>
                {
                    if (mine != all[0]) left = Mathf.Max(0, left - Time.deltaTime * 9);
                    e.style.opacity = Mathf.Clamp01(u * 9) * (1 - MaskClimbScreen.Smooth(.84f, 1, u)) * left;
                    e.style.top = y - 34 * (1 - (1 - u) * (1 - u) * (1 - u));
                    e.style.translate = new Translate(beside, 0);
                }, Ease.Linear).OnComplete(() => e.RemoveFromHierarchy());
            }
            void Words(string text, float y, float size, Color ink, float stays, bool title = false)
            {
                RoadCut.Strip(root, x, 0, text, size, ink, out var line, title);
                Up(line, y, stays);
            }
            if (before == 0)
            {
                // His round block, and what it does: it comes in the next fight.
                var block = RoadCut.Part(root, x - 39, 0, 78, 78);
                new RoadRound(block, 0, 0, 78, 78, Kind);
                Words("New block", top - 114, 23, Design.Hex(0xffdc85), 3.4f, true);
                Words(RoadTold.Own(Kind), top - 12, 19, RoadCut.Cream, 3.4f);
                Up(block, top - 64, 3.4f);
                return;
            }
            Words($"{Blow} {BlowAt(before + 1)}{RoadTold.Each(Kind, gains.Holds[Kind])}", top - 18, 21, green, 2.1f);
            Words($"Health {HealthAt(before + 1)}", top + 8, 21, green, 2.1f);
        }

        /// <summary>One frame; `live`: he can be pressed now. True: he is under the pointer and stands up to it.</summary>
        public bool Step(float dt, bool live)
        {
            bool on = over && live;
            lift = Mathf.MoveTowards(lift, on ? 1 : 0, dt * 8);
            open = Mathf.MoveTowards(open, on && !plain && !Quiet && !Chooses && !Full && paid == 0 ? 1 : 0, dt * 8);
            // On the last level there is nothing to fold away. He comes back to them as they are.
            float fold = Quiet && !plain && (Chooses || !Full) ? 1 : 0;
            folded = dt <= 0 ? fold : Mathf.MoveTowards(folded, fold, dt * 5);
            beside = dt <= 0 ? Aside : Mathf.MoveTowards(beside, Aside, dt * 420);
            shake = Mathf.Max(0, shake - dt * 3.2f);
            shine = Mathf.Max(0, shine - dt * 1.8f);
            // Open it stands a little higher: what the sign below says stays free.
            if (Hero.At != Vector2.zero) seen.style.translate = new Translate(9 * shake * Mathf.Sin(shake * 22), -3 * lift - 7 * open);
            if (Mathf.Abs(lift - drawnLift) > .02f || Mathf.Abs(open - folded - drawnOpen) > .01f) { drawnLift = lift; drawnOpen = open - folded; sheet.MarkDirtyRepaint(); }
            bool lit = live && Over;
            if (plain) return lit;
            more.style.opacity = MaskClimbScreen.Smooth(.4f, 1, open);
            button.style.opacity = 1 - MaskClimbScreen.Smooth(0, .6f, folded);
            // Gold as soon as the count has enough: the paper may still be flying to it.
            can = Chooses || paid == 0 && gains.CanGive(Kind) && paper.Shown >= gains.Price(Kind);
            if (gold != (can && !Quiet))
            {
                gold = !gold;
                if (gold && dt > 0) { shine = 1; Sfx.Once("glint", 1.1f, .08f); }
                buttonDrawn = -1;
            }
            price.style.color = gold ? RoadCut.Brown : can ? RoadCut.Calls : RoadCut.Faint;
            float ink = Mathf.Max(lift, shine) + (gold ? 2 : 0);
            if (Mathf.Abs(ink - buttonDrawn) > .02f) { buttonDrawn = ink; button.MarkDirtyRepaint(); }
            return lit;
        }
    }
}
