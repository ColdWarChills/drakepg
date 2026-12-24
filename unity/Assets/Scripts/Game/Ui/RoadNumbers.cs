using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// What a hit took, written over the one it hit (2026-12-23, from the video of Crusaders Quest he sent): small and pale what
    /// a hero strikes by himself, big and in his colour what a block did. The hits of one skill on one monster count up in one
    /// number, the one its line promised: what Fire's dead do to it as they burst is a smaller one beside it. A number takes the nearest
    /// free place, so a hit on a whole group can be read. They stay at their place on the road while the view goes on.
    /// </summary>
    internal sealed class RoadNumbers
    {
        sealed class One
        {
            public Label Text;
            /// <summary>Whom it stands over: thrown far back along the road he takes it along.</summary>
            public RoadFoe Over;
            // On the road: where it began, where it is now, and how much room it takes.
            public Vector2 At, Now, Box;
            public float Age, Letters;
            public double Sum;
            public int Foe, Kind, Size;
            public bool Live, Burst;
        }

        // For a hero's own blow, one, two, three and a round block: letters, seconds, how far it jumps up in size.
        static readonly float[] Letters = { 27, 38, 48, 62, 66 }, Life = { .55f, .8f, .95f, 1.15f, 1.35f }, Jump = { 1.2f, 1.3f, 1.35f, 1.4f, 1.5f };
        // Each mask's ink for them, light enough to stand on its own fire (Ranger, Fire, Necro, Thorn, Storm, Frost, Stone, Shell, Ram, Fang).
        static readonly long[] Inks = { 0x74e0ff, 0xffd257, 0xd9bfff, 0xbdf27f, 0xfff08c, 0xe2f6ff, 0xfbeac6, 0x9ff0d6, 0xffc49a, 0xcfe3fa };
        static readonly Color Edge = Design.Hex(0x1a0a10), Loss = Design.Hex(0xff5a42), Kept = Design.Hex(0xfff2d2), Gain = Design.Hex(0x9df06a);

        readonly VisualElement layer;
        readonly List<One> all = new List<One>();

        public RoadNumbers(VisualElement layer) => this.layer = layer;

        /// <summary>`size`: 0 his own blow, 1 to 3 a skill. `kind`: whose (the mask's number). `burst`: not the skill itself, one of its dead burst.</summary>
        public void Add(RoadFoe foe, double amount, int kind, int size, bool burst = false)
        {
            int id = foe.Of.Id;
            One n = null;
            if (size > 0)
                foreach (var o in all)
                    if (o.Live && o.Foe == id && o.Kind == kind && o.Size == size && o.Burst == burst && o.Age < .4f) { n = o; break; }
            bool fresh = n == null;
            if (fresh)
            {
                foreach (var o in all) if (!o.Live) { n = o; break; }
                if (n == null) all.Add(n = Make());
                n.Sum = 0;
                n.Foe = id;
                n.Kind = kind;
                n.Size = size;
                n.Burst = burst;
                n.Over = foe;
            }
            n.Sum += amount;
            n.Age = 0;
            string text = Math.Max(1, (int)Math.Round(n.Sum)).ToString();
            Grows(n, text);
            if (fresh)
            {
                bool boss = foe.Of.Of.Boss;
                // One great arrow, one great number; the sun writes on a whole crowd.
                float letters = (burst ? 34 : Letters[size]) * (size == Drakepg.Rules.RoadFight.Round && kind == 0 ? 1.3f : 1) * (boss ? 1.15f : foe.Tall < 100 && size > 0 ? .82f : 1);
                Stand(n, text, letters, size == 0 || burst ? Color.Lerp(Design.Hex(Inks[kind]), Color.white, burst ? .4f : .65f) : Design.Hex(Inks[kind]), boss
                    ? new Vector2(foe.Heart.x + Random.Range(-90f, 10f), foe.Heart.y + (size > 0 ? -60 : Random.Range(0f, 60f)))
                    : new Vector2(foe.Feet.x + Random.Range(-8f, 8f), foe.Feet.y - foe.Lift - foe.Tall - (size > 0 ? 30 : 14)));
            }
            if (size > 0) n.Text.BringToFront();
        }

        One held;
        /// <summary>What Stone's wall held, over the wall: everything one wall holds counts up in one number.</summary>
        public void Held(Vector2 at, double amount)
        {
            bool fresh = held == null || !held.Live || held.Kind != -2 || held.Age > .7f;
            if (fresh)
            {
                held = null;
                foreach (var o in all) if (!o.Live) { held = o; break; }
                if (held == null) all.Add(held = Make());
                held.Sum = 0;
                held.Foe = 0;
                held.Kind = -2;
                held.Size = 3;
            }
            held.Sum += amount;
            held.Age = fresh ? 0 : Mathf.Min(held.Age, .05f);
            string text = "Blocked " + Math.Max(1, (int)Math.Round(held.Sum));
            Grows(held, text);
            if (fresh) Stand(held, text, 46, Kept, at);
            held.Text.BringToFront();
        }

        /// <summary>A word over a monster: what was just done to it.</summary>
        public void Say(RoadFoe foe, string text, int kind)
        {
            One n = null;
            foreach (var o in all) if (!o.Live) { n = o; break; }
            if (n == null) all.Add(n = Make());
            n.Sum = 0;
            n.Foe = foe.Of.Id;
            n.Kind = -3;
            n.Size = 3;
            n.Over = foe;
            n.Age = 0;
            n.Text.text = text;
            Stand(n, text, 44, Design.Hex(Inks[kind]), foe.Of.Of.Boss ? new Vector2(foe.Heart.x - 60, foe.Heart.y - 110) : new Vector2(foe.Feet.x, foe.Feet.y - foe.Lift - foe.Tall - 62));
            n.Text.BringToFront();
        }

        /// <summary>What a heavy blow took from a hero, red, over him.</summary>
        public void Lose(RoadHero hero, double amount)
        {
            One n = null;
            foreach (var o in all) if (!o.Live) { n = o; break; }
            if (n == null) all.Add(n = Make());
            n.Sum = amount;
            n.Foe = hero.Of.Id;
            n.Kind = -1;
            n.Size = 3;
            n.Age = 0;
            string text = "-" + (int)Math.Round(amount);
            n.Text.text = text;
            Stand(n, text, 54, Loss, new Vector2(hero.At.x, hero.At.y - hero.Side * .5f - 46));
            n.Text.BringToFront();
        }

        /// <summary>What Thorn gave a hero back, green, over him.</summary>
        public void Heal(RoadHero hero, double amount)
        {
            One n = null;
            foreach (var o in all) if (!o.Live) { n = o; break; }
            if (n == null) all.Add(n = Make());
            n.Sum = amount;
            n.Foe = hero.Of.Id;
            n.Kind = -1;
            n.Size = 2;
            n.Age = 0;
            string text = "+" + Math.Max(1, (int)Math.Round(amount));
            n.Text.text = text;
            Stand(n, text, 40, Gain, new Vector2(hero.At.x, hero.At.y - hero.Side * .5f - 46));
            n.Text.BringToFront();
        }

        /// <summary>So much room a number or a word takes: behind words there is a gap, or the next number reads as a part of them.</summary>
        float Room(string text, float letters) => (text.Length * letters * .54f + (char.IsLetter(text[0]) ? 34 : 12)) / zoom;

        /// <summary>It says this now, and takes as much room.</summary>
        void Grows(One n, string text)
        {
            n.Text.text = text;
            if (n.Live) n.Box.x = Room(text, n.Letters);
        }

        void Stand(One n, string text, float letters, Color ink, Vector2 at)
        {
            if (n.Kind == -1 || n.Kind == -2) n.Over = null;
            // Seen from farther off they are a little smaller too: they must not lie on the whole crowd.
            letters *= Mathf.Lerp(.84f, 1, Mathf.InverseLerp(RoadStage.Far, RoadStage.Close, zoom));
            n.Letters = letters;
            n.Text.style.fontSize = letters;
            n.Text.style.color = ink;
            n.Box = new Vector2(Room(text, letters), letters * .8f / zoom);
            // Over one at the very edge of the picture it steps in, over one who stands beyond it there is nothing to be read.
            if (at.x < Ends + 30 || Ends == Most) at.x = Mathf.Min(at.x, Ends - n.Box.x * .5f);
            n.At = n.Now = Free(at, n.Box, n.Foe);
            n.Live = true;
            n.Text.style.display = DisplayStyle.Flex;
        }

        // The nearest place where no other number stands: first to its right, then a row higher; with no more room under what is written up there
        // (Least), a row lower. To its left only where there is no more room at its right (Ends): in a fight the heroes are there. Two over the
        // same one rise one after the other: the second leaves the first its whole way.
        Vector2 Free(Vector2 at, Vector2 box, int foe)
        {
            float top = stage == null ? float.MinValue : (Least - stage.Hud(0, 0).y) / stage.Zoom + Rise;
            at.y = Mathf.Max(at.y, top);
            int up = (int)Mathf.Clamp((at.y - top) / box.y, 0, 9);
            float ends = Ends;
            int most = at.x + box.x * 1.52f > ends ? 7 : 4;
            for (int row = 0; row < 5; row++)
                for (int i = 0; i < most; i++)
                {
                    var p = at + new Vector2((i < 4 ? i : 3 - i) * box.x * .34f, (row <= up ? -row : row - up) * box.y);
                    if (i > 0 && i < 4 && p.x + box.x * .5f > ends) continue;
                    bool free = true;
                    foreach (var o in all)
                    {
                        if (!o.Live || Mathf.Abs(o.Now.x - p.x) >= (o.Box.x + box.x) * .5f) continue;
                        float high = (o.Box.y + box.y) * .5f;
                        if (p.y > o.Now.y - high && p.y < (o.Foe == foe ? o.At.y : o.Now.y) + high) { free = false; break; }
                    }
                    if (free) return p;
                }
            return at;
        }

        One Make()
        {
            var l = Write();
            layer.Add(l);
            return new One { Text = l };
        }

        static Label Write()
        {
            var l = Ui.Text(null, -150, -60, "", 26, Color.white, true, align: TextAnchor.MiddleCenter);
            l.usageHints = UsageHints.DynamicTransform;
            Ui.Size(l, 300, 120);
            Fonts.Heavy(l);
            l.style.unityTextOutlineWidth = .9f;
            l.style.unityTextOutlineColor = Edge;
            l.style.textShadow = new TextShadow { offset = new Vector2(0, 3), blurRadius = 1, color = Edge };
            return l;
        }

        /// <summary>On the city's square: the same number a block of this size makes in the fight (0: health given, green), over the place where
        /// it is shown.</summary>
        public static void Pop(VisualElement layer, Vector2 at, string text, int kind, int size, float wait = 0)
        {
            var l = Write();
            l.text = text;
            l.style.fontSize = size == 0 ? 34 : Letters[size] * .92f;
            l.style.color = size == 0 ? Gain : Design.Hex(Inks[kind]);
            l.style.opacity = 0;
            layer.Add(l);
            float peak = Jump[size];
            Anim.Float(0, 1, Life[size] + .2f, u =>
            {
                float pop = u < .06f ? Mathf.Lerp(.7f, peak, u / .06f) : Mathf.Lerp(peak, 1, Mathf.Clamp01((u - .06f) / .14f));
                l.style.translate = new Translate(at.x, at.y - 38 * (1 - (1 - u) * (1 - u)));
                l.style.scale = new Scale(Vector3.one * pop);
                l.style.opacity = Mathf.Clamp01((1 - u) / .3f);
            }, Ease.Linear, wait).OnComplete(() => l.RemoveFromHierarchy());
        }

        /// <summary>No number rises over this line of the screen: something is written there.</summary>
        public float Least = 84;
        /// <summary>None stands beyond this line of the road: there something lies over it.</summary>
        public float Most = float.MaxValue;
        /// <summary>Or beyond the edge of the screen.</summary>
        float Ends => stage == null ? Most : Mathf.Min(Most, (1272 - stage.Hud(0, 0).x) / stage.Zoom);

        /// <summary>So far a number floats up while it is there, px.</summary>
        const float Rise = 38;
        float zoom = RoadStage.Close;
        RoadStage stage;

        public void Step(float dt, RoadStage stage)
        {
            this.stage = stage;
            zoom = stage.Zoom;
            foreach (var n in all)
            {
                if (!n.Live) continue;
                n.Age += dt;
                float life = Life[n.Size];
                if (n.Age >= life) { n.Live = false; n.Text.style.display = DisplayStyle.None; continue; }
                // Up in one beat, back to its size, then it only floats.
                float peak = Jump[n.Size], pop = n.Age < .05f ? Mathf.Lerp(.7f, peak, n.Age / .05f) : Mathf.Lerp(peak, 1, Mathf.Clamp01((n.Age - .05f) / .13f));
                float rise = 1 - n.Age / life;
                if (n.Over != null && n.Over.Of.Rolls > 0) n.At = new Vector2(n.Over.Feet.x, n.Over.Feet.y - n.Over.Lift - n.Over.Tall - 30);
                n.Now = new Vector2(n.At.x, n.At.y - Rise * (1 - rise * rise));
                var p = stage.Hud(n.Now.x, n.Now.y);
                n.Text.style.translate = new Translate(p.x, Mathf.Max(Least, p.y));
                n.Text.style.scale = new Scale(Vector3.one * pop);
                n.Text.style.opacity = Mathf.Clamp01((life - n.Age) / (life * .3f));
            }
        }
    }
}
