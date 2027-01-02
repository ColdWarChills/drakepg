using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The one way anything is chosen on the road (2026-12-25, after his six pictures): all else goes dark, a title says what is chosen, and cards of the
    /// same size and form lie side by side, each with a picture of what it does, its name, one sentence and a button. The whole card can be pressed: the one
    /// under the pointer rises a little and gets a thin light line. No button is gold, for none of them is the right one, unless there is only one. It is used
    /// for a new hero (who goes home is asked on the heroes' own page, RoadHeroesPage, and a talent is chosen on his: RoadSkillSheet). Flat paper cards on the dark since that evening (his "still very mobiley").
    /// </summary>
    internal sealed class RoadChoice : VisualElement
    {
        internal sealed class Card
        {
            /// <summary>`Small`: one line under its name, `SmallMark` the line sign before it; `Does`: one sentence; `Sign`: the sign before its name, the same as on the
            /// heroes' page; `Mark`: a green word that hangs from its upper edge.</summary>
            public string Id, Name, Small, SmallMark, Does, Button = "Choose", Sign, Mark;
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

        /// <summary>From a card's edge to its picture and its button.</summary>
        const float Pad = 14;
        /// <summary>So long no press counts: something else lay there a moment ago.</summary>
        const float Still = .45f;
        /// <summary>How dark all else is.</summary>
        const float Dark = .92f;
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
            style.backgroundColor = new Color(RoadKit.Veil.r, RoadKit.Veil.g, RoadKit.Veil.b, Dark);
            RegisterCallback<PointerDownEvent>(e => { e.StopPropagation(); if (!must && time > Still) back(); });
            on.Add(this);

            bool drawn = cards[0].Key != null, does = cards.Exists(c => c.Does != null);
            int n = cards.Count;
            var (w, gap) = Size(n, drawn);
            float cx = (left + 1280) * .5f;
            float high = drawn ? Mathf.Round((w - 2 * Pad) * 196 / 310) : 214, named = Pad + high + 12, h = named + (does ? 140 : 72) + 44 + Pad;
            float y = why != null ? 150 : 126, x = cx - (n * w + (n - 1) * gap) * .5f;
            RoadKit.Name(this, cx - 300, 66, title, 32, RoadKit.Text, 600, TextAnchor.UpperCenter);
            if (why != null) RoadKit.Mid(this, cx - 300, 107, 600, why, 18, RoadKit.Dim);
            for (int i = 0; i < n; i++, x += w + gap) Make(cards[i], i, x, y, w, h, high, named, n == 1);
            if (line != null)
            {
                var row = RoadKit.Row(this, cx - 320, y + h + 14, 640, 28);
                row.Add(RoadKit.SignIn(lineSign, 20));
                row.Add(RoadKit.In(line, 18, RoadKit.Text, false, 8));
            }
            // "Menu" stands in the same corner of the strip under the dark: the strip's own colour goes over it, or it would shine through.
            RoadCut.Part(this, 1184, 0, 96, 44, ctx => RoadKit.Flat(ctx, 0, 0, 96, 44, Color.Lerp(RoadKit.Panel, RoadKit.Veil, Dark)));
            RoadDock.Corner(this, "Back", "road-leave", back);
            Step(0);
        }

        /// <summary>How wide each card is and how far apart they lie, `n` of them: three at the most are offered by the tree, and there is room for more.</summary>
        internal static (float w, float gap) Size(int n, bool drawn) => drawn ? (330, 36) : n > 6 ? (154, 20) : n > 5 ? (183, 20) : n > 4 ? (224, 20) : n > 3 ? (264, 26) : (288, 26);

        void Make(Card c, int i, float x, float y, float w, float h, float high, float named, bool only)
        {
            float wide = w - 2 * Pad, lit = c.Kind < 0 ? 0 : RoadTownThing.Light(c.Kind, c.Arm, wide - 14, high - 38);
            c.Lifts = RoadCut.Part(this, x, y, w, h);
            c.Lifts.usageHints = UsageHints.DynamicTransform;
            var sheet = RoadKit.Paper(c.Lifts, 0, 0, w, h);
            var hold = RoadCut.Part(sheet, Pad, Pad, wide, high, ctx =>
            {
                if (c.Key != null) RoadKit.Flat(ctx, 0, 0, wide, high, RoadKit.Ink);
                else Stands(ctx, wide, high, lit, RoadKit.Ground(c.Kind, true), RoadKit.Ground(c.Kind, false), RoadKit.Floor(c.Kind));
            });
            // A drawn picture lies inside its thin line of ink.
            const float ink = 1.6f;
            float pw = wide - 2 * ink, ph = high - 2 * ink;
            if (c.Key != null && c.Turns)
            {
                // His shape in the dark, and then what he does.
                var turns = RoadCut.Part(hold, ink, ink, pw, ph);
                var dark = RoadCut.Part(turns, 0, 0, pw, ph, ctx => Stands(ctx, pw, ph, lit, RoadKit.ShutLight, RoadKit.ShutDark, RoadKit.ShutFloor));
                RoadTownThing.Picture(dark, pw * .5f, ph - Feet, pw - 14, ph - 38, c.Kind, c.Arm, true);
                RoadShape.Turn(turns, dark, Fills(turns, c.Key, pw, ph), .3f + .14f * i, "equip", 1 + .1f * i);
            }
            else if (c.Key != null) Fills(hold, c.Key, pw, ph, ink);
            else if (c.Turns) RoadTownThing.Turns(hold, wide * .5f, high - Feet, wide - 14, high - 38, c.Kind, c.Arm, .16f + .12f * i, 1 + .1f * i);
            else RoadTownThing.Picture(hold, wide * .5f, high - Feet, wide - 14, high - 38, c.Kind, c.Arm);
            var called = RoadKit.Row(sheet, 0, named, w, 34);
            if (c.Sign != null) called.Add(RoadKit.SignIn(c.Sign, 24));
            called.Add(RoadKit.NameIn(c.Name, 28, RoadKit.Dark, c.Sign != null ? 8 : 0));
            if (c.Small != null)
            {
                var row = RoadKit.Row(sheet, 0, named + 35, w, 24);
                if (c.SmallMark != null) row.Add(RoadKit.MarkIn(c.SmallMark, 18, RoadKit.Brown));
                row.Add(RoadKit.In(c.Small, 17, RoadKit.Brown, false, c.SmallMark != null ? 7 : 0));
            }
            if (c.Does != null)
            {
                RoadKit.Line(sheet, 40, named + 68, w - 80, RoadKit.CardLine);
                // One line or two: in the middle between the thin line and the button.
                RoadKit.Lines(sheet, 20, named + 76, w - 40, Halves(c.Does), 19, RoadKit.Dark, false, TextAnchor.MiddleCenter).style.height = 50;
            }
            if (c.Mark != null) new RoadKit.Tag(sheet, w * .5f, 2, true) { Word = c.Mark };
            c.Knob = RoadKit.Button(sheet, Pad, h - Pad - 44, wide, 44, only ? RoadKit.Push.Pay : RoadKit.Push.Plain, c.Button, 20, null, null);
            c.Knob.pickingMode = PickingMode.Ignore;
            c.Edge = RoadCut.Part(c.Lifts, 0, 0, w, h, ctx => RoadKit.PaintChosen(ctx, w, h, RoadKit.Lit));
            // What feels the pointer lies still over what moves: the whole card is the button.
            RoadCut.Feels(this, x, y, w, h, c.Id, o => { c.Over = o; if (o) Sfx.Once("tap", 1.2f, .05f); }, () => { if (time > Still) { Sfx.Play("click"); c.Press(); } });
        }

        /// <summary>A sentence that is too long for one line is broken near its middle, so that no word stands alone on the second.</summary>
        static string Halves(string text)
        {
            if (text.Length < 38) return text;
            int at = -1;
            for (int i = 0; i < text.Length; i++) if (text[i] == ' ' && (at < 0 || Mathf.Abs(2 * i - text.Length) < Mathf.Abs(2 * at - text.Length))) at = i;
            return at < 0 ? text : text.Substring(0, at) + "\n" + text.Substring(at + 1);
        }

        /// <summary>His feet, so far over the lower edge of the picture.</summary>
        const float Feet = 16;

        /// <summary>What a hero stands in: one pool of light with a hard edge, `off` px right of the middle, and a floor.</summary>
        static void Stands(MeshGenerationContext ctx, float w, float h, float off, Color light, Color dark, Color floor) =>
            RoadKit.Pool(ctx, w, h, light, dark, new Vector2(w * .5f + off, h * .47f), h * .42f, floor, h - 34);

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
                c.Edge.style.opacity = c.Lift;
                c.Knob.Lights = c.Over;
            }
        }
    }
}
