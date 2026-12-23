using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// After a fight on the road (2026-12-23, "Build the loop"): how much paper he has, and a card for each of the three masks,
    /// in the order they walk. A press gives the paper to that mask: it hits harder and lasts longer, and the first time it gets
    /// its round block.
    /// </summary>
    internal sealed class RoadGift : VisualElement
    {
        const float W = 286, H = 306, Gap = 22, Top0 = 222;
        /// <summary>What each mask's round block does, by its number.</summary>
        static readonly string[] Does =
        {
            "One great arrow\nfor the biggest", "A sun that burns\neverybody in sight", "", "", "", "", "A wall: nothing\nhurts them for 3 s", "", "", ""
        };
        static readonly Color Price = Design.Hex(0xffd56b);

        sealed class Card
        {
            public RoadKit Kit;
            public VisualElement Box, Give, Shine;
            public StillHit Still;
            public ClimbBox Back, Strip;
            public RoadRound Round;
            public Label Hits, Health, HitsTo, HealthTo, New, Cost;
            public VisualElement[] Ways;
            public float Lift, Lit, Pop;
            public bool Over;
        }

        readonly RoadGains gains;
        readonly Action<int> given;
        readonly List<Card> cards = new List<Card>();
        readonly Label paper;
        readonly PaperScrap sign;
        float time, shown, bump;

        /// <summary>One of them can still be made stronger with what he has.</summary>
        public bool CanGive { get; private set; }

        /// <summary>`given`: called with the mask's number once it is stronger.</summary>
        public RoadGift(VisualElement parent, IEnumerable<RoadUnit> team, RoadGains gains, int fell, Action<int> given)
        {
            this.gains = gains;
            this.given = given;
            shown = gains.Paper;
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            parent.Add(this);
            sign = new PaperScrap(this, 0, 0, 38);
            paper = Ui.Text(this, 0, 172, "", 34, Price, false, 0, .5f);
            Fonts.Title(paper);
            if (fell > 0)
            {
                // What this fight brought, beside what he has.
                var plus = Ui.Text(this, 0, 174, "+" + fell, 25, ClimbSkin.Good, false, 0, .5f);
                Fonts.Title(plus);
                plus.name = "road-fell";
            }
            var order = new List<RoadUnit>(team);
            order.Sort((a, b) => b.Seat.CompareTo(a.Seat));
            float x = 640 - (order.Count * W + (order.Count - 1) * Gap) * .5f;
            foreach (var u in order) { cards.Add(Make(u.Kit, x)); x += W + Gap; }
            Count();
            Refresh();
        }

        static Label Line(VisualElement box, float x, float y, string text, float size, Color c, float ax = 0, bool title = false)
        {
            var l = Ui.Text(box, x, y, text, size, c, false, ax, .5f);
            if (title) Fonts.Title(l); else Fonts.Heavy(l);
            return l;
        }

        Card Make(RoadKit kit, float x)
        {
            var c = new Card { Kit = kit, Box = Ui.Rect(this, x, Top0, W, H, Color.clear) };
            c.Box.name = "road-gift-" + kit.Kind;
            // The card lifts under the pointer; what feels it stays where the card rests (StillHit).
            c.Box.pickingMode = PickingMode.Ignore;
            c.Still = new StillHit(c.Box, W, H);
            c.Box.usageHints = UsageHints.DynamicTransform;
            c.Back = new ClimbBox(c.Box, 0, 0, W, H, 12);
            new ClimbMask(c.Box, 58, 62, 96, kit.Kind);
            Line(c.Box, 118, 30, ClimbBook.MaskNames[kit.Kind], 29, ClimbSkin.Of(kit.Kind), 0, true);
            (Label, Label, VisualElement) Row(float y, string word)
            {
                Line(c.Box, 118, y, word, 17, ClimbSkin.Quiet);
                var now = Line(c.Box, 212, y, "", 19, ClimbSkin.Words, 1);
                var way = new Way(c.Box, 218, y);
                return (now, Line(c.Box, 236, y, "", 19, ClimbSkin.Good), way);
            }
            VisualElement a, b;
            (c.Hits, c.HitsTo, a) = Row(64, "Damage");
            (c.Health, c.HealthTo, b) = Row(90, "Health");
            c.Ways = new[] { a, b };
            var rule = Ui.Rect(c.Box, 18, 122, W - 36, 1.2f, new Color(1, .93f, .8f, .16f));
            rule.pickingMode = PickingMode.Ignore;
            c.Shine = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(c.Shine, 0, 0);
            Ui.Size(c.Shine, W, H);
            c.Shine.style.opacity = 0;
            c.Shine.generateVisualContent += ctx => ClimbRack.Glow(ctx, new Vector2(60, 180), 130, 130, new Color(1, .86f, .5f, .9f));
            c.Box.Add(c.Shine);
            c.Round = new RoadRound(c.Box, 18, 125, 84, 110, kit.Kind);
            c.New = Line(c.Box, 118, 152, "", 17, Price);
            var does = Ui.Text(c.Box, 118, 188, Does[kit.Kind], 17, ClimbSkin.Words, false, 0, .5f);
            Fonts.Heavy(does);
            c.Give = Ui.Rect(c.Box, 18, H - 62, W - 36, 46, Color.clear);
            c.Give.pickingMode = PickingMode.Ignore;
            c.Strip = new ClimbBox(c.Give, 0, 0, W - 36, 46, 9);
            new PaperScrap(c.Give, (W - 36) * .5f - 46, 23, 25);
            c.Cost = Line(c.Give, (W - 36) * .5f - 26, 23, "", 23, ClimbSkin.Words, 0, true);
            c.Box.RegisterCallback<PointerEnterEvent>(_ => { c.Over = true; Skin(c); });
            c.Box.RegisterCallback<PointerLeaveEvent>(_ => { c.Over = false; Skin(c); });
            c.Box.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                Give(kit.Kind);
            });
            return c;
        }

        /// <summary>The mask on this card gets the paper. The first half second takes no press: he was still at his blocks.</summary>
        public bool Give(int kind)
        {
            var c = cards.Find(o => o.Kit.Kind == kind);
            if (c == null || time < .55f) return false;
            bool first = gains.StepsOf(kind) == 0;
            if (!gains.Give(kind))
            {
                Sfx.Play("denied");
                c.Lit = .35f;
                return false;
            }
            c.Pop = first ? 1.6f : 1;
            // What the fight brought no longer adds up beside what is left of it.
            this.Q<Label>("road-fell")?.RemoveFromHierarchy();
            Sfx.Play("levelup");
            if (first) Sfx.Play("rare", .9f);
            // First what can still be given, then those who ask for it.
            Refresh();
            given?.Invoke(kind);
            return true;
        }

        static string Whole(double v) => Math.Round(v).ToString(System.Globalization.CultureInfo.InvariantCulture);

        void Refresh()
        {
            CanGive = false;
            foreach (var c in cards)
            {
                int s = gains.StepsOf(c.Kit.Kind);
                double now = RoadGains.Power(s), next = RoadGains.Power(s + 1);
                c.Hits.text = Whole(c.Kit.Might * now);
                c.HitsTo.text = Whole(c.Kit.Might * next);
                c.Health.text = Whole(c.Kit.Hp * now);
                c.HealthTo.text = Whole(c.Kit.Hp * next);
                c.New.text = s == 0 ? "New block" : "Its block";
                c.New.style.color = s == 0 ? Price : ClimbSkin.Quiet;
                c.Cost.text = $"{gains.Price(c.Kit.Kind)} paper";
                CanGive |= gains.CanGive(c.Kit.Kind);
                Skin(c);
            }
        }

        void Skin(Card c)
        {
            bool can = gains.CanGive(c.Kit.Kind), over = c.Over && can;
            c.Back.Set(over ? Design.Hex(0x33273c) : Design.Hex(0x241b2d), over ? ClimbSkin.Gold : new Color(1, .93f, .8f, can ? .34f : .16f), over ? 2 : 1.4f);
            c.Strip.Set(can ? over ? Color.Lerp(ClimbSkin.Gold, Color.white, .25f) : ClimbSkin.Gold : new Color(1, 1, 1, .05f), can ? Color.Lerp(ClimbSkin.Gold, Color.white, .4f) : new Color(1, .93f, .8f, .2f), 1.3f);
            c.Cost.style.color = can ? ClimbSkin.On(ClimbSkin.Gold) : ClimbSkin.Quiet;
        }

        // The count and its sign stand in the middle, whatever their width.
        void Count()
        {
            int n = Mathf.RoundToInt(shown);
            string text = $"{n} paper";
            if (paper.text == text) return;
            paper.text = text;
            var plus = this.Q<Label>("road-fell");
            float wide = text.Length * 15.5f, more = plus != null ? 16 + plus.text.Length * 13 : 0, x = 640 - (44 + wide + more) * .5f;
            sign.style.left = x;
            sign.style.top = 172 - 19;
            paper.style.left = x + 44;
            if (plus != null) plus.style.left = x + 44 + wide + 16;
        }

        public void Step(float dt)
        {
            time += dt;
            if (Mathf.Abs(shown - gains.Paper) > .4f)
            {
                shown = Mathf.MoveTowards(shown, gains.Paper, dt * Mathf.Max(60, Mathf.Abs(shown - gains.Paper) * 5));
                Count();
            }
            foreach (var c in cards)
            {
                bool can = gains.CanGive(c.Kit.Kind);
                c.Lift = Mathf.MoveTowards(c.Lift, c.Over && can ? 1 : 0, dt * 8);
                c.Pop = Mathf.Max(0, c.Pop - dt * 1.7f);
                c.Lit = Mathf.Max(0, c.Lit - dt * 2);
                float swell = Mathf.Sin(Mathf.Clamp01(c.Pop) * Mathf.PI), shake = c.Lit > 0 ? Mathf.Sin(time * 60) * 5 * c.Lit : 0;
                var move = new Vector2(shake, -7 * MaskClimbScreen.Smooth(0, 1, c.Lift));
                float size = 1 + .035f * swell;
                c.Box.style.translate = new Translate(move.x, move.y);
                c.Box.style.scale = new Scale(Vector3.one * size);
                c.Still.Follow(move, size, 0);
                c.Round.style.scale = new Scale(Vector3.one * (1 + .22f * swell));
                c.Shine.style.opacity = swell;
                // What he does not have yet is only half there.
                c.Round.style.opacity = gains.StepsOf(c.Kit.Kind) > 0 ? 1 : .62f;
            }
        }

        /// <summary>A small arrow from what is to what will be.</summary>
        sealed class Way : VisualElement
        {
            public Way(VisualElement parent, float x, float y)
            {
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, x, y - 6);
                Ui.Size(this, 12, 12);
                parent.Add(this);
                generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    p.fillColor = ClimbSkin.Quiet;
                    p.BeginPath();
                    p.MoveTo(new Vector2(2, 1)); p.LineTo(new Vector2(11, 6)); p.LineTo(new Vector2(2, 11));
                    p.ClosePath();
                    p.Fill();
                };
            }
        }
    }
}
