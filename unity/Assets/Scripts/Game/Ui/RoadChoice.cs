using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The one way anything is chosen on the road (2026-12-25, after his six pictures): all else goes dark, a title says what is chosen, and cards of the
    /// same size and form lie side by side, each with a picture of what it does, its name, one sentence and a button. The whole card can be pressed: the one
    /// under the pointer rises and gets a light edge. Nothing is gold, for none of them is the right one, unless there is only one. It is used for a
    /// talent, for a new hero and for who goes home (RoadStay).
    /// </summary>
    internal sealed class RoadChoice : VisualElement
    {
        internal sealed class Card
        {
            /// <summary>`Small`: one line under its name, `SmallSign` the sign before it; `Does`: one sentence; `Sign`: a round sign on the picture's lower edge; `Mark`: a green word at the top.</summary>
            public string Id, Name, Small, SmallSign, Does, Button = "Choose", Sign, Mark;
            /// <summary>Its picture by its key, or a hero as he stands.</summary>
            public string Key;
            public int Kind = -1, Arm;
            /// <summary>He is not his yet: a dark shape that turns over at once.</summary>
            public bool Turns;
            public Action Press;

            internal VisualElement Lifts, Edge;
            internal RoadKit.Knob Knob;
            internal bool Over;
            internal float Lift;
        }

        const float Rim = 17;
        /// <summary>So long no press counts: something else lay there a moment ago.</summary>
        const float Still = .45f;
        readonly List<Card> cards;
        readonly Action back;
        float time;

        /// <summary>`line`: one short line under the cards, after its sign. `left`: what lies left of this stays to be seen beside them. `why`: a few words under the title. `must`: a press beside
        /// the cards means nothing, for "Back" is an answer too.</summary>
        public RoadChoice(VisualElement on, string title, string line, List<Card> cards, Action back, float left = 0, string why = null, string lineSign = "check", bool must = false)
        {
            (this.cards, this.back) = (cards, back);
            name = "road-choice";
            pickingMode = PickingMode.Position;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            style.backgroundColor = new Color(RoadKit.Veil.r, RoadKit.Veil.g, RoadKit.Veil.b, .90f);
            RegisterCallback<PointerDownEvent>(e => { e.StopPropagation(); if (!must && time > Still) back(); });
            on.Add(this);

            bool drawn = cards[0].Key != null, does = cards.Exists(c => c.Does != null), signs = cards.Exists(c => c.Sign != null);
            int n = cards.Count;
            float cx = (left + 1280) * .5f, w = drawn ? 340 : n > 3 ? 264 : n == 3 ? 300 : 320, gap = drawn ? 48 : 26;
            float high = drawn ? (w - 2 * Rim) * 196 / 310 : 214, named = Rim + high + (signs ? 32 : 10), h = named + 74 + (does ? 60 : 0) + 68;
            float y = does ? 104 : why != null ? 152 : 136, x = cx - (n * w + (n - 1) * gap) * .5f;
            var head = RoadKit.Frame(this, cx - 188, 24, 376, why != null ? 92 : 62, RoadKit.Head);
            RoadKit.Hard(RoadKit.Mid(head, 0, 10, 376, title, 30, RoadKit.Text, true));
            if (why != null) RoadKit.Mid(head, 0, 53, 376, why, 19, RoadKit.Gold, true);
            for (int i = 0; i < n; i++, x += w + gap) Make(cards[i], i, x, y, w, h, high, named, n == 1);
            if (line != null)
            {
                var row = RoadKit.Row(this, cx - 320, y + h + 11, 640, 28);
                row.Add(RoadKit.SignIn(lineSign, 22));
                row.Add(RoadKit.Hard(RoadKit.In(line, 18, RoadKit.Text, true, 8)));
            }
            var box = RoadKit.Frame(this, 1156, 14, 104, 46, plates: false, rim: 4);
            RoadKit.Icon(box, "left", 11, 11, 23);
            var word = RoadKit.Say(box, 43, 11, "Back", 19, RoadKit.Text, true);
            RoadCut.Feels(box, 0, 0, 104, 46, "road-leave", o => { word.style.color = o ? Color.white : RoadKit.Text; if (o) Sfx.Once("tap", 1.2f, .05f); }, back);
            Step(0);
        }

        void Make(Card c, int i, float x, float y, float w, float h, float high, float named, bool only)
        {
            float wide = w - 2 * Rim;
            c.Lifts = RoadCut.Part(this, x, y, w, h);
            c.Lifts.usageHints = UsageHints.DynamicTransform;
            c.Edge = RoadCut.Part(c.Lifts, 0, 0, w, h, ctx => RoadCut.Fill(ctx, RoadCut.Box(-4.5f, -4.5f, w + 9, h + 9, 11), RoadKit.Text));
            var sheet = RoadKit.Frame(c.Lifts, 0, 0, w, h, RoadKit.Card, RoadKit.Rim.Card, plates: false);
            var hold = RoadCut.Part(sheet, Rim, Rim, wide, high, ctx =>
            {
                if (c.Key != null) RoadCut.Fill(ctx, RoadKit.Round(0, 0, wide, high, 4), RoadKit.Ink);
                else RoadKit.Rays(ctx, wide, high, RoadKit.Ground(c.Kind, true), RoadKit.Ground(c.Kind, false), new Vector2(wide * .5f, high * .62f));
            });
            if (c.Key != null && c.Turns)
            {
                // His shape in the dark, and then what he does.
                var turns = RoadCut.Part(hold, 2.5f, 2.5f, wide - 5, high - 5);
                var dark = RoadCut.Part(turns, 0, 0, wide - 5, high - 5, ctx => RoadKit.Rays(ctx, wide - 5, high - 5, Design.Hex(0x3a3450), Design.Hex(0x2a2438), new Vector2(wide * .5f, high * .62f)));
                RoadTownThing.Picture(dark, (wide - 5) * .5f, high - 18, wide - 20, high - 30, c.Kind, c.Arm, true);
                RoadShape.Turn(turns, dark, Fills(turns, c.Key, wide - 5, high - 5), .3f + .14f * i, "equip", 1 + .1f * i);
            }
            else if (c.Key != null) Fills(hold, c.Key, wide - 5, high - 5, 2.5f);
            else if (c.Turns) RoadTownThing.Turns(hold, wide * .5f, high - 16, wide - 14, high - 26, c.Kind, c.Arm, .16f + .12f * i, 1 + .1f * i);
            else RoadTownThing.Picture(hold, wide * .5f, high - 16, wide - 14, high - 26, c.Kind, c.Arm);
            if (c.Sign != null)
            {
                RoadCut.Part(sheet, w * .5f - 30, Rim + high - 32, 60, 60, ctx =>
                {
                    var mid = new Vector2(30, 30);
                    RoadCut.Fill(ctx, RoadCut.Circle(mid, 30), RoadKit.Ink);
                    RoadCut.Fill(ctx, RoadCut.Circle(mid, 27.5f), Design.Hex(0xd9a860));
                    RoadCut.Fill(ctx, RoadCut.Circle(mid, 23), RoadKit.Ink);
                    RoadCut.Fill(ctx, RoadCut.Circle(mid, 21), RoadKit.Head);
                });
                RoadKit.Icon(sheet, c.Sign, w * .5f - 15, Rim + high - 17, 30);
            }
            RoadKit.Mid(sheet, 0, named, w, c.Name, 31, RoadKit.Dark, true);
            if (c.Small != null)
            {
                var row = RoadKit.Row(sheet, 0, named + 40, w, 24);
                if (c.SmallSign != null) row.Add(RoadKit.SignIn(c.SmallSign, 22));
                row.Add(RoadKit.In(c.Small, 17, RoadKit.Brown, true, c.SmallSign != null ? 6 : 0));
            }
            if (c.Does != null)
            {
                RoadKit.Line(sheet, 42, named + 69, w - 84, Design.Hex(0xc79a5c));
                RoadKit.Lines(sheet, 20, named + 79, w - 40, c.Does, 19, RoadKit.Dark, false, TextAnchor.UpperCenter);
            }
            if (c.Mark != null) new RoadKit.Tag(sheet, w * .5f, -10) { Word = c.Mark };
            c.Knob = RoadKit.Button(sheet, 28, h - 68, w - 56, 48, only ? RoadKit.Push.Pay : RoadKit.Push.Plain, c.Button, 22, null, null);
            c.Knob.pickingMode = PickingMode.Ignore;
            // What feels the pointer lies still over what moves: the whole card is the button.
            RoadCut.Feels(this, x, y, w, h, c.Id, o => { c.Over = o; if (o) Sfx.Once("tap", 1.2f, .05f); }, () => { if (time > Still) { Sfx.Play("click"); c.Press(); } });
        }

        /// <summary>A picture that fills its place to the edge.</summary>
        static VisualElement Fills(VisualElement on, string key, float w, float h, float at = 0)
        {
            var e = RoadKit.Pic(on, key, at, at, w, h);
            e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            return e;
        }

        /// <summary>Escape: as its "Back".</summary>
        public void Back() => back();

        public void Step(float dt)
        {
            time += dt;
            style.opacity = Mathf.Clamp01(time / .13f + .12f);
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                float up = 1 - Mathf.Pow(1 - Mathf.Clamp01((time - .035f * i) / .24f), 3);
                c.Lift = Mathf.MoveTowards(c.Lift, c.Over ? 1 : 0, dt * 9);
                c.Lifts.style.translate = new Translate(0, 26 * (1 - up) - 5 * c.Lift);
                c.Lifts.style.scale = new Scale(Vector3.one * (1 + .025f * c.Lift));
                c.Edge.style.opacity = c.Lift;
                c.Knob.Lights = c.Over;
            }
        }
    }
}
