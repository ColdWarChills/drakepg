using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The one word a place of the town has (2026-12-24, his "I still feel like I see too much info in city"): "Heroes", "Shop", "Next hero" on a small
    /// strip of card at its foot, and pressing it is pressing the place. What is the next thing to do is gold and says so ("New hero", "Level up"); only
    /// one thing in the town is gold at a time (RoadTown). The tree's hangs by a string from the stem of the blossom it speaks of, and has a bar in it: how much of
    /// the paper for the next one is there.
    /// </summary>
    internal sealed class RoadTownStrip
    {
        const float High = 38, Barred = 56, Strings = 26;
        readonly VisualElement hit, lifts, card;
        readonly PaperScrap scrap;
        readonly Label word;
        readonly Vector2 at;
        readonly float w, h;
        readonly bool bar;
        float over, drawn = -1, hop = 9, comes = 1, part, seen = 1;
        bool on, gold;

        /// <summary>The place itself is under the pointer.</summary>
        public bool Over;
        /// <summary>It is under the pointer.</summary>
        public bool On => on;
        /// <summary>The light it throws when it is gold: its middle, half its size.</summary>
        public Vector4 Light => new Vector4(at.x, at.y, w * .44f, h * .40f);
        /// <summary>How much of it is to be seen: something else has been opened over the town.</summary>
        public float Seen { set { if (!Mathf.Approximately(seen, value)) hit.style.opacity = seen = value; } }

        /// <summary>(cx, cy) is its middle. `bar`: the tree's.</summary>
        public RoadTownStrip(VisualElement parent, float cx, float cy, float w, string id, bool bar, Action press)
        {
            this.w = w;
            this.bar = bar;
            h = bar ? Barred : High;
            at = new Vector2(cx, cy);
            hit = RoadCut.Feels(parent, cx - w * .5f, cy - h * .5f, w, h, id, o => { on = o; if (o) Sfx.Once("tap", 1.2f, .05f); }, press);
            lifts = RoadCut.Part(hit, 0, 0, w, h);
            lifts.usageHints = UsageHints.DynamicTransform;
            lifts.style.transformOrigin = new TransformOrigin(w * .5f, bar ? -Strings : h);
            card = RoadCut.Part(lifts, 0, 0, w, h + 6, Draw);
            word = RoadCut.Fit(RoadCut.Word(lifts, w * .5f, bar ? 19 : h * .5f - 1, "", 23, RoadCut.Ink, .5f, true), w - 20, 23);
            if (bar) scrap = new PaperScrap(lifts, 23, h - 15, 19);
        }

        /// <summary>What it says; `part`: how full its bar is.</summary>
        public void Say(string text, bool gold = false, float part = 0)
        {
            if (word.text != text) word.text = text;
            if (this.gold == gold && Mathf.Abs(this.part - part) < .002f) return;
            if (gold && !this.gold) hop = 0;
            this.gold = gold;
            this.part = part;
            word.style.color = gold ? RoadCut.Brown : RoadCut.Ink;
            if (bar)
            {
                // Gold, the tree's has no bar: it is full.
                Ui.Place(word, w * .5f, gold ? h * .5f - 1 : 19, .5f, .5f);
                scrap.style.display = gold ? DisplayStyle.None : DisplayStyle.Flex;
            }
            card.MarkDirtyRepaint();
        }

        /// <summary>It is not there yet, or no longer. True again: it comes up.</summary>
        public bool There
        {
            set
            {
                if (value == comes > 0) return;
                comes = value ? .001f : 0;
                hit.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>A small hop, or a swing on its strings: here it goes on.</summary>
        public void Wink() => hop = 0;

        void Draw(MeshGenerationContext ctx)
        {
            var box = RoadCut.Box(0, 0, w, h, 6);
            if (bar)
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector2 up = new Vector2(w * .5f + side * 2.5f, -Strings), down = new Vector2(w * .5f + side * (w * .5f - 40), 5);
                    RoadCut.Line(ctx, new Color(.03f, .02f, .09f, .5f), 3.4f, up + new Vector2(1, 2), down + new Vector2(1, 2));
                    RoadCut.Line(ctx, Design.Hex(0xead9b2), 1.9f, up, down);
                }
            RoadCut.Soft(ctx, box, 1, 6, 8, new Color(.03f, .02f, .09f, .55f));
            if (gold) RoadCut.GoldPiece(ctx, 0, 0, w, h, 6, over, .55f);
            else RoadCut.Sheet(ctx, box, 4, .7f * over, true);
            if (bar && !gold) RoadCut.Slot(ctx, 38, h - 21, w - 54, 11, 3, part);
        }

        public void Step(float dt)
        {
            over = Mathf.MoveTowards(over, on || Over ? 1 : 0, dt * 8);
            hop += dt;
            if (comes > 0) comes = Mathf.Min(1, comes + dt * 4);
            float jump = !bar && hop < .34f ? Mathf.Sin(Mathf.PI * hop / .34f) : 0, up = comes >= 1 ? 1 : 1 + 2.2f * Mathf.Pow(comes - 1, 3) + 1.2f * Mathf.Pow(comes - 1, 2);
            lifts.style.translate = new Translate(0, -2 * over - 8 * jump);
            if (bar) lifts.style.rotate = new Rotate(new Angle(hop < 1.6f ? 6 * Mathf.Exp(-2.6f * hop) * Mathf.Sin(9.5f * hop) : 0));
            lifts.style.scale = new Scale(Vector3.one * Mathf.Max(.01f, up));
            if (Mathf.Abs(over - drawn) > .01f) { drawn = over; card.MarkDirtyRepaint(); }
        }
    }
}
