using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// What a hit took, written over the one it hit (2026-12-23, from the video of Crusaders Quest he sent): small what
    /// a hero strikes by himself, big what a block did; white with a line of ink, so that nothing behind it matters. The hits of one skill on one monster count up in one
    /// number, the one its line promised: what Fire's dead do to it as they burst is a smaller one beside it. A number takes the nearest
    /// free place, so a hit on a whole group can be read. They stay at their place on the road while the view goes on.
    /// </summary>
    internal sealed class RoadNumbers
    {
        sealed class One
        {
            public Word Text;
            /// <summary>Whom it stands over: thrown far back along the road he takes it along.</summary>
            public RoadFoe Over;
            // On the road: where it began, where it is now, and how much room it takes.
            public Vector2 At, Now, Box;
            public float Age, Letters;
            /// <summary>So far it has made way for a newer one, px.</summary>
            public float Way;
            /// <summary>How big it is now. Age is its life, which every further hit begins again; the pop has a clock of its own (Beat, from the size From), and so has
            /// the height (Up), or a number that counts up would shrink and drop with each hit.</summary>
            public float Pop, Beat, From, Up;
            /// <summary>Where it lies among the others: a higher one over a lower one.</summary>
            public int Rank;
            public double Sum;
            public int Foe, Kind, Size;
            public bool Live, Burst;
        }

        /// <summary>A number in two layers: a thick dark one below, the white one over it. A line of ink round the white one alone would eat half its width out of
        /// the strokes, and the small numbers looked thin and pale.</summary>
        sealed class Word : VisualElement
        {
            readonly Label under = Line(), over = Line();

            public Word()
            {
                pickingMode = PickingMode.Ignore;
                usageHints = UsageHints.DynamicTransform;
                style.position = Position.Absolute;
                under.style.color = Edge;
                under.style.unityTextOutlineColor = Edge;
                under.style.textShadow = new TextShadow { offset = new Vector2(-1, 3), blurRadius = 0, color = Edge };
                Add(under);
                Add(over);
            }

            static Label Line()
            {
                var l = Ui.Text(null, -170, -60, "", 26, Color.white, true, align: TextAnchor.MiddleCenter);
                Ui.Size(l, 340, 120);
                Fonts.Heavy(l);
                return l;
            }

            public string Says { set { under.text = value; over.text = value; } }
            public Color Ink { set { over.style.color = value; over.style.unityTextOutlineColor = value; } }
            /// <summary>How big it is, px. The lines are drawn half outwards, and only so far as the letters' own field reaches: a tenth of their size.</summary>
            public float Letters
            {
                set
                {
                    under.style.fontSize = over.style.fontSize = value;
                    under.style.unityTextOutlineWidth = Mathf.Min(.17f * value, 7.5f);
                    over.style.unityTextOutlineWidth = Mathf.Min(.045f * value, 1.5f);
                }
            }
        }

        // For a hero's own blow, one, two, three and a round block: letters, seconds, how far it jumps up in size.
        static readonly float[] Letters = { 28, 40, 52, 68, 72 }, Life = { .55f, .8f, .95f, 1.15f, 1.35f }, Jump = { 1.2f, 1.3f, 1.35f, 1.4f, 1.5f };
        // Each mask's ink for them, light enough to stand on its own fire (Ranger, Fire, Necro, Thorn, Storm, Frost, Stone, Shell, Ram, Fang, Hyena).
        static readonly long[] Inks = { 0x74e0ff, 0xffd257, 0xd9bfff, 0xbdf27f, 0xfff08c, 0xe2f6ff, 0xfbeac6, 0x9ff0d6, 0xffc49a, 0xcfe3fa, 0xffa8d2 };
        static readonly Color Edge = Design.Hex(0x1a1322), Dulls = Design.Hex(0xa39cb4), Loss = Design.Hex(0xff5a42), Kept = Design.Hex(0xfff2d2), Gain = Design.Hex(0x9df06a);

        readonly VisualElement layer;
        readonly List<One> all = new List<One>();

        public RoadNumbers(VisualElement layer) => this.layer = layer;

        /// <summary>`size`: 0 his own blow, 1 to 3 a skill. `kind`: whose (the mask's number). `burst`: not the skill itself, one of its dead burst. `dull`: it resists him,
        /// the number is small and grey.</summary>
        public void Add(RoadFoe foe, double amount, int kind, int size, bool burst = false, bool dull = false)
        {
            int id = foe.Of.Id;
            One n = null;
            if (size > 0)
                foreach (var o in all)
                    if (o.Live && o.Foe == id && o.Kind == kind && o.Size == size && o.Burst == burst && o.Age < .4f) { n = o; break; }
            bool fresh = n == null;
            if (fresh)
            {
                n = Next(size > 0);
                n.Sum = 0;
                n.Foe = id;
                n.Kind = kind;
                n.Size = size;
                n.Burst = burst;
                n.Over = foe;
            }
            n.Sum += amount;
            n.Age = 0;
            Again(n);
            string text = Math.Max(1, (int)Math.Round(n.Sum)).ToString();
            Grows(n, text);
            if (fresh)
            {
                // (A giant that wears the hyena's face has its numbers over its head: nothing covers that face.)
                bool boss = foe.Of.Of.Boss, faced = boss && foe.Of.Faced > 0;
                // One great arrow, one great number; the sun writes on a whole crowd.
                float letters = (dull ? .78f : 1) * (burst ? 36 : Letters[size]) * (size == Drakepg.Rules.RoadFight.Round && kind == 0 ? 1.3f : 1) * (boss ? 1.15f : foe.Tall < 100 && size > 0 ? .82f : 1);
                Stand(n, text, letters, dull ? Dulls : Color.white, boss && !faced
                    ? new Vector2(foe.Heart.x + Random.Range(-90f, 10f), foe.Heart.y + (size > 0 ? -60 : Random.Range(0f, 60f)))
                    : foe.Crown + new Vector2(Random.Range(-8f, 8f), -(size > 0 ? 30 : 14) - foe.Sign / zoom));
            }
            if (size > 0) Front(n);
        }

        One held;
        /// <summary>What Stone's wall held, over the wall: everything one wall holds counts up in one number.</summary>
        public void Held(Vector2 at, double amount)
        {
            bool fresh = held == null || !held.Live || held.Kind != -2 || held.Age > .7f;
            if (fresh)
            {
                held = Next(true);
                held.Sum = 0;
                held.Foe = 0;
                held.Kind = -2;
                held.Size = 3;
            }
            held.Sum += amount;
            held.Age = fresh ? 0 : Mathf.Min(held.Age, .05f);
            Again(held);
            string text = "Blocked " + Math.Max(1, (int)Math.Round(held.Sum));
            Grows(held, text);
            if (fresh) Stand(held, text, 46, Kept, at);
            Front(held);
        }

        /// <summary>A word over a monster: what was just done to it.</summary>
        public void Say(RoadFoe foe, string text, int kind)
        {
            var n = Next(true);
            n.Sum = 0;
            n.Foe = foe.Of.Id;
            n.Kind = -3;
            n.Size = 3;
            n.Over = foe;
            n.Age = 0;
            n.Text.Says = text;
            Stand(n, text, 44, Design.Hex(Inks[kind]), !foe.Of.Of.Boss ? foe.Crown - new Vector2(0, 62 + foe.Sign * .5f / zoom)
                : foe.Of.Faced > 0 ? foe.Crown - new Vector2(0, 96) : new Vector2(foe.Heart.x - 60, foe.Heart.y - 110));
            Front(n);
        }

        /// <summary>What a heavy blow took from a hero, red, over him.</summary>
        public void Lose(RoadHero hero, double amount)
        {
            var n = Next(true);
            n.Sum = amount;
            n.Foe = hero.Of.Id;
            n.Kind = -1;
            n.Size = 3;
            n.Age = 0;
            string text = "-" + (int)Math.Round(amount);
            n.Text.Says = text;
            Stand(n, text, 54, Loss, new Vector2(hero.At.x, hero.At.y - hero.Side * .5f - 46));
            Front(n);
        }

        /// <summary>What Thorn gave a hero back, green, over him.</summary>
        public void Heal(RoadHero hero, double amount)
        {
            var n = Next(true);
            n.Sum = amount;
            n.Foe = hero.Of.Id;
            n.Kind = -1;
            n.Size = 2;
            n.Age = 0;
            string text = "+" + Math.Max(1, (int)Math.Round(amount));
            n.Text.Says = text;
            Stand(n, text, 40, Gain, new Vector2(hero.At.x, hero.At.y - hero.Side * .5f - 46));
            Front(n);
        }

        /// <summary>So much room a number or a word takes: behind words there is a gap, or the next number reads as a part of them.</summary>
        float Room(string text, float letters) => (text.Length * letters * .54f + (char.IsLetter(text[0]) ? 34 : 12)) / zoom;

        /// <summary>It says this now, and takes as much room.</summary>
        void Grows(One n, string text)
        {
            n.Text.Says = text;
            if (n.Live) n.Box.x = Room(text, n.Letters);
        }

        void Stand(One n, string text, float letters, Color ink, Vector2 at)
        {
            if (n.Kind == -1 || n.Kind == -2) n.Over = null;
            // Seen from farther off they are a little smaller too: they must not lie on the whole crowd.
            letters *= Mathf.Lerp(.84f, 1, Mathf.InverseLerp(RoadStage.Far, RoadStage.Close, zoom));
            n.Letters = letters;
            n.Text.Letters = letters;
            n.Text.Ink = ink;
            n.Box = new Vector2(Room(text, letters), letters * .8f / zoom);
            // At the edge of the picture it steps in, so that none is cut there; over one who stands farther beyond it there is nothing to be read.
            if (at.x - n.Box.x * .5f < Ends || Ends == Most) at.x = Mathf.Min(at.x, Ends - n.Box.x * .5f);
            if (at.x + n.Box.x * .5f > Begins || Middle == float.MinValue) at.x = Mathf.Max(at.x, Begins + n.Box.x * .5f);
            n.At = n.Now = Free(at, n.Box, n.Foe);
            n.Way = n.Beat = n.Up = 0;
            n.Pop = n.From = .7f;
            // Step, later in this same frame, puts it there and shows it.
            n.Live = true;
        }

        /// <summary>One more hit: it pops again from the size it has. While it is still on its way up it just goes on.</summary>
        static void Again(One n)
        {
            if (n.Beat < .05f) return;
            n.From = n.Pop;
            n.Beat = 0;
        }

        /// <summary>A free one. `over`: it is to lie over those that are there; one that does so already need not be taken to the front.</summary>
        One Next(bool over)
        {
            int top = -1;
            if (over) foreach (var o in all) if (o.Live) top = Mathf.Max(top, o.Rank);
            One low = null, high = null;
            foreach (var o in all)
            {
                if (o.Live) continue;
                if (o.Rank > top) { if (high == null || o.Rank < high.Rank) high = o; }
                else if (low == null || o.Rank < low.Rank) low = o;
            }
            var n = high ?? low;
            if (n == null) all.Add(n = Make());
            return n;
        }

        /// <summary>Over the others, if one of them lies over it and near it: whoever is taken to the front is laid out and drawn anew.</summary>
        void Front(One n)
        {
            foreach (var o in all)
            {
                if (!o.Live || o.Rank < n.Rank || o == n) continue;
                if (Mathf.Abs(o.Now.x - n.Now.x) >= (o.Box.x + n.Box.x) * .75f || Mathf.Abs(o.Now.y - n.Now.y) >= (o.Box.y + n.Box.y) * .75f + Rise) continue;
                n.Text.BringToFront();
                n.Rank = ranks++;
                return;
            }
        }

        /// <summary>Not seen and out of the picture. Not display None: with that its layout and its letters would be made anew each time it comes back.</summary>
        static void Hide(One n)
        {
            n.Live = false;
            n.Text.style.opacity = 0;
            n.Text.style.translate = new Translate(-2000, -2000);
        }

        // Every size of letters there is, and what is said with them.
        static readonly float[] Sizes = { 28, 40, 52, 68, 72, 36, 44, 46, 54 };
        static readonly string[] Words = { "0123456789", "Blocked 10", "-10", "+10", "Stopped!", "Wrong way!" };

        /// <summary>So many are there before the fight begins, called behind the black: each is laid out there and its letters are drawn, unseen.</summary>
        public void Ahead(int n)
        {
            while (all.Count < n)
            {
                int i = all.Count;
                var one = Make();
                one.Text.Says = Words[i % Words.Length];
                // As big as from far off, and as from near.
                one.Text.Letters = Sizes[i % Sizes.Length] * (i % 2 == 0 ? .84f : 1);
                Hide(one);
                all.Add(one);
            }
        }

        // The nearest place where no other number stands: first to its right, then a row higher; with no more room under what is written up there
        // (Least), a row lower. To its left only where there is no more room at its right (Ends): in a fight the heroes are there. Two over the
        // same one rise one after the other: the second leaves the first its whole way.
        Vector2 Free(Vector2 at, Vector2 box, int foe)
        {
            float top = stage == null ? float.MinValue : (Least - stage.Hud(0, 0).y) / stage.Zoom + Rise;
            at.y = Mathf.Max(at.y, top);
            int up = (int)Mathf.Clamp((at.y - top) / box.y, 0, 9);
            float ends = Ends, begins = Begins;
            // (Whoever is left of them all, where they stand in the middle, has them on his right: there it is the other way round.)
            int side = at.x < Middle ? -1 : 1, most = side > 0 && at.x + box.x * 1.52f > ends ? 7 : 4;
            for (int row = 0; row < 8; row++)
                for (int i = 0; i < most; i++)
                {
                    var p = at + new Vector2((i < 4 ? i : 3 - i) * side * box.x * .34f, (row <= up ? -row : row - up) * box.y);
                    if (i > 0 && i < 4 && (side > 0 ? p.x + box.x * .5f > ends : p.x - box.x * .5f < begins)) continue;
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

        /// <summary>One that goes along with whoever is thrown can come over another: the older of the two makes way, upwards.</summary>
        float Crowded(One n)
        {
            float way = 0;
            for (int turn = 0; turn < 3; turn++)
            {
                bool free = true;
                foreach (var o in all)
                {
                    if (o == n || !o.Live || o.Age > n.Age || o.Age == n.Age && all.IndexOf(o) > all.IndexOf(n)) continue;
                    float high = (o.Box.y + n.Box.y) * .5f;
                    if (Mathf.Abs(o.Now.x - n.Now.x) >= (o.Box.x + n.Box.x) * .5f || Mathf.Abs(o.Now.y - (n.Now.y - way)) >= high - 1) continue;
                    way = n.Now.y - o.Now.y + high;
                    free = false;
                }
                if (free) break;
            }
            return way;
        }

        One Make()
        {
            var word = new Word();
            layer.Add(word);
            return new One { Text = word, Rank = ranks++ };
        }
        int ranks;

        /// <summary>No number rises over this line of the screen: something is written there.</summary>
        public float Least = 84;
        /// <summary>None stands beyond this line of the road: there something lies over it.</summary>
        public float Most = float.MaxValue;
        /// <summary>And none before this one.</summary>
        public float First = float.MinValue;
        /// <summary>Where the three stand, if they are attacked from all sides, px of the stage.</summary>
        public float Middle = float.MinValue;
        float Begins => stage == null || Middle == float.MinValue ? First : Mathf.Max(First, (16 - stage.Hud(0, 0).x) / stage.Zoom);
        /// <summary>Or beyond the edge of the screen.</summary>
        float Ends => stage == null ? Most : Mathf.Min(Most, (1264 - stage.Hud(0, 0).x) / stage.Zoom);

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
                n.Beat += dt;
                n.Up += dt;
                float life = Life[n.Size];
                if (n.Age >= life) { Hide(n); continue; }
                // Up in one beat, back to its size, then it only floats.
                float peak = Jump[n.Size];
                n.Pop = n.Beat < .05f ? Mathf.Lerp(n.From, peak, n.Beat / .05f) : Mathf.Lerp(peak, 1, Mathf.Clamp01((n.Beat - .05f) / .13f));
                float rise = 1 - Mathf.Min(1, n.Up / life);
                // (One that rolls round the three leaves its word behind: it would lie over their faces.)
                if (n.Over != null && n.Over.Of.Rolls > 0 && !n.Over.Of.Hoop) n.At = n.Over.Crown - new Vector2(0, 30 + n.Over.Sign / zoom);
                n.Now = new Vector2(n.At.x, n.At.y - Rise * (1 - rise * rise));
                n.Way = Mathf.MoveTowards(n.Way, Crowded(n), 900 * dt);
                n.Now.y -= n.Way;
                var p = stage.Hud(n.Now.x, n.Now.y);
                n.Text.style.translate = new Translate(p.x, Mathf.Max(Least, p.y));
                n.Text.style.scale = new Scale(Vector3.one * n.Pop);
                n.Text.style.opacity = Mathf.Clamp01((life - n.Age) / (life * .3f));
            }
        }
    }
}
