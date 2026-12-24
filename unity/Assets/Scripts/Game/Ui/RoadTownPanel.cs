using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The one kind of page the town has (2026-12-24, his "I still feel like I see too much info in city ... choose one chain hook or paper? why is that?"):
    /// the town goes dim, a title says what is chosen here, and the cards lie in a row, all of one kind, each with one gold button. The heroes the
    /// tree brings, who of the four stays home (RoadStay), the shop's weapons and the fights he has won are shown on it, each only when he asks for
    /// it. "Back" is where "Menu" was.
    /// </summary>
    internal sealed class RoadTownPanel : VisualElement
    {
        /// <summary>One of the cards.</summary>
        public sealed class Card
        {
            public string Id, Name, Whose, Does, Button;
            /// <summary>One word on a small green card at its upper corner.</summary>
            public string Mark;
            /// <summary>Its button is of night paper: a question has no gold answer (three gold ones read as "yes, him").</summary>
            public bool Even;
            public Color Ink = RoadCut.Ink;
            /// <summary>There is enough paper for it (null: it costs none).</summary>
            public Func<bool> Can;
            public Action<Card> Press;
            /// <summary>Draws what stands on it: on what, the middle, the floor, how wide and how high it may be.</summary>
            public Action<VisualElement, float, float, float, float> Picture;
            /// <summary>Moves it, `lit` while the pointer is on its button.</summary>
            public Action<float, float> Moves;

            internal Rect At;
            internal VisualElement Lifts, Sheet, Gold;
            internal Label Says;
            internal bool Over, Had, Able = true;
            internal float Lift, Drawn = -1, Shake, Shine, Hop;
        }

        const float Most = 252, High = 400, SmallW = 214, SmallH = 224, Gap = 18, Rim = 16;
        readonly List<Card> cards;
        readonly bool small, turned;
        readonly float quiet;
        float time;

        /// <summary>What "Back" does, and the right button, and Escape.</summary>
        public readonly Action Back;

        /// <summary>`small`: fights, five in a row; else big cards. `quiet`: so long a press on a button counts for nothing, seconds: another button may have been there a
        /// moment ago. `turned`: it follows another page and the town is dim already.</summary>
        public RoadTownPanel(VisualElement parent, string title, string line, List<Card> cards, bool small, Action back, float quiet = .5f, bool turned = false)
        {
            this.cards = cards;
            this.small = small;
            this.quiet = quiet;
            this.turned = turned;
            Back = back;
            name = "road-page";
            pickingMode = PickingMode.Position;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            style.backgroundColor = new Color(.03f, .035f, .09f, .82f);
            RegisterCallback<PointerDownEvent>(e => { e.StopPropagation(); if (e.button == 1) back(); });
            parent.Add(this);
            RoadCut.Lamp(this, 640, 82, title, 46, RoadCut.Cream, .5f, true);
            RoadCut.Lamp(this, 640, 126, line, 22, RoadCut.Cream, .5f);
            int row = small ? 5 : Mathf.Max(1, cards.Count), rows = (cards.Count + row - 1) / row;
            float w = small ? SmallW : Mathf.Min(Most, (1220 - Gap * (row - 1)) / row), h = small ? SmallH : High;
            for (int i = 0; i < cards.Count; i++)
            {
                int r = i / row, n = Mathf.Min(row, cards.Count - r * row);
                Make(cards[i], new Rect(640 - (n * w + (n - 1) * Gap) * .5f + (i % row) * (w + Gap), (small && rows == 1 ? 244 : 168) + r * (h + Gap), w, h));
            }
            RoadCut.Plate(this, 1221, 36, 80, 35, "Back", 18.7f, back, "road-leave", out _);
            Fresh();
            Step(0);
        }

        void Make(Card c, Rect at)
        {
            c.At = at;
            float w = at.width, h = at.height, bw = w - 2 * Rim, bh = small ? 42 : 46, by = h - bh - 14;
            c.Lifts = RoadCut.Part(this, at.x, at.y, w, h);
            c.Lifts.usageHints = UsageHints.DynamicTransform;
            c.Sheet = RoadCut.Part(c.Lifts, 0, 0, w, h + 8, ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, w, h, 8), 5, .5f * c.Lift));
            if (small)
            {
                c.Picture(c.Lifts, w * .5f, by - 45, w - 54, by - 59);
                RoadCut.Word(c.Lifts, w * .5f, by - 21, c.Does, 18, RoadCut.Ink, .5f, false, true);
            }
            else
            {
                bool whose = !string.IsNullOrEmpty(c.Whose);
                float floor = whose ? 224 : 232;
                c.Picture(c.Lifts, w * .5f, floor, w - 14, floor - 28);
                RoadCut.Fit(RoadCut.Word(c.Lifts, w * .5f, floor + 35, c.Name, 29, c.Ink, .5f, true), w - 18, 29);
                if (whose) RoadCut.Word(c.Lifts, w * .5f, floor + 61, c.Whose, 18, RoadCut.Faint, .5f, false, true);
                RoadCut.Fit(RoadCut.Word(c.Lifts, w * .5f, floor + (whose ? 88 : 72), c.Does, 18, RoadCut.Ink, .5f, false, true), w - 14, 18);
            }
            c.Gold = RoadCut.Part(c.Lifts, Rim, by, bw, bh + 4, ctx =>
            {
                if (c.Had) return;
                if (c.Even) RoadCut.NightPiece(ctx, 0, 0, bw, bh, 6, c.Lift);
                else if (c.Able) RoadCut.GoldPiece(ctx, 0, 0, bw, bh, 6, c.Lift);
                else RoadCut.Slot(ctx, 0, 0, bw, bh, 6);
            });
            c.Gold.usageHints = UsageHints.DynamicTransform;
            c.Says = RoadCut.Word(c.Gold, bw * .5f, bh * .5f - 1, c.Button, 24, RoadCut.Brown, .5f, true);
            if (c.Mark != null)
            {
                const float mw = 92, mh = 28;
                var chip = RoadCut.Part(c.Lifts, w - mw - 12, -12, mw, mh, ctx =>
                {
                    var box = RoadCut.Box(0, 0, mw, mh, 4);
                    RoadCut.Cast(ctx, box, 4);
                    RoadCut.Fill(ctx, RoadCut.Moved(box, 0, 2.5f), Design.Hex(0x1c4f1b));
                    RoadCut.Fill(ctx, box, RoadCut.Green);
                });
                RoadCut.Word(chip, mw * .5f, mh * .5f - .5f, c.Mark, 18, RoadCut.Cream, .5f, true);
            }
            // What feels the pointer lies still over what moves. A press beside the button makes it hop: here.
            RoadCut.Feels(this, at.x, at.y, w, h, "", null, () => { if (c.Had || time < .4f) return; c.Hop = 1; Sfx.Play("tap", .9f); });
            RoadCut.Feels(this, at.x + Rim, at.y + by, bw, bh, c.Id, on => { c.Over = on; if (on && !c.Had) Sfx.Once("tap", 1.2f, .05f); }, () =>
            {
                // What was there a moment ago is not meant for this, nor the second half of a slow double click.
                if (time >= quiet && !c.Had) c.Press(c);
            });
        }

        /// <summary>Which of them can be had with the paper there is now.</summary>
        public void Fresh()
        {
            foreach (var c in cards)
            {
                c.Able = c.Can == null || c.Can();
                if (c.Had) continue;
                c.Says.style.color = c.Even ? RoadCut.Cream : c.Able ? RoadCut.Brown : RoadCut.Faint;
                c.Drawn = -1;
            }
        }

        /// <summary>It is his: no button any more, only the word for it.</summary>
        public void Have(Card c, string word)
        {
            c.Had = true;
            c.Says.text = word;
            c.Says.style.color = RoadCut.Green;
            c.Shine = 1;
            c.Drawn = -1;
        }

        /// <summary>There is not enough paper for it.</summary>
        public void No(Card c) => c.Shake = 1;

        /// <summary>What stands on it: there the paper flies.</summary>
        public Vector2 Middle(Card c) => new Vector2(c.At.center.x, c.At.y + 150);

        public void Step(float dt)
        {
            time += dt;
            style.opacity = turned ? 1 : Mathf.Clamp01(time / .14f + .15f);
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                float up = 1 - Mathf.Pow(1 - Mathf.Clamp01((time - .03f * (i % 5)) / .26f), 3);
                c.Lift = Mathf.MoveTowards(c.Lift, c.Over && !c.Had ? 1 : 0, dt * 8);
                c.Shake = Mathf.Max(0, c.Shake - dt * 3.2f);
                c.Shine = Mathf.Max(0, c.Shine - dt * 2);
                c.Hop = Mathf.Max(0, c.Hop - dt * 3);
                c.Lifts.style.translate = new Translate(9 * c.Shake * Mathf.Sin(c.Shake * 22), 26 * (1 - up) - 2 * c.Lift - 9 * Mathf.Sin(Mathf.PI * c.Shine));
                c.Gold.style.translate = new Translate(0, -7 * Mathf.Sin(Mathf.PI * c.Hop));
                c.Moves?.Invoke(time, c.Lift);
                float now = c.Lift + (c.Able ? 0 : 2) + (c.Had ? 4 : 0);
                if (Mathf.Abs(now - c.Drawn) < .01f) continue;
                c.Drawn = now;
                c.Sheet.MarkDirtyRepaint();
                c.Gold.MarkDirtyRepaint();
            }
        }
    }
}
