using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// What a hit took, written over the one it hit (2026-12-23, from the video of Crusaders Quest he sent). Since 2026-12-26 it says whose it was and what the block did (the
    /// designer's "a little difficult understanding what is happening when a lot of enemies are right nearby"): every number is in the colour of its hero (RoadHue) with a line
    /// of ink round it, and one press writes one number on a crowd, over the middle of whom it hit, not one on each; it counts up while the block is at work. More is always
    /// bigger, whoever did it. What a hero strikes by himself is small and quiet. Nothing is written over the three. What Fire's dead do as they burst, and what the
    /// monsters do to each other in a trick, is a number of its own. A number takes the nearest free place and stays there on the road while the view goes on.
    /// </summary>
    internal sealed class RoadNumbers
    {
        sealed class One
        {
            public Word Text;
            /// <summary>Whom it stands over: thrown far back along the road he takes it along.</summary>
            public RoadFoe Over;
            /// <summary>Who says it, and the leap he was in just then.</summary>
            public RoadHero Who;
            public RoadLeap In;
            /// <summary>It goes along with the last one that was hit (Along): over there.</summary>
            public Vector2? To;
            // On the road: where it began, where it is now, and how much room it takes.
            public Vector2 At, Now, Box;
            public float Age, Letters, Life;
            /// <summary>So far it has made way for a newer one, px: upwards, and at the upper edge to the side.</summary>
            public float Way, Aside;
            /// <summary>So far the hat on the head of whom it stands over had lifted that one's bar already, px (Step).</summary>
            public float Raised;
            /// <summary>How big it is now. Age is its life, which every further hit begins again; the pop has a clock of its own (Beat, from the size From), and so has
            /// the height (Up), or a number that counts up would shrink and drop with each hit.</summary>
            public float Pop, Beat, From, Up;
            /// <summary>How big it is against the letters it was laid out with, and how big it is to be: it grows with what it counts, and is not laid out anew for that.</summary>
            public float Grow = 1, Want = 1;
            /// <summary>Where it lies among the others: a higher one over a lower one.</summary>
            public int Rank;
            public double Sum;
            public int Foe, Kind, Size;
            public bool Live, Burst;
            /// <summary>What a hero got back.</summary>
            public bool Back;
            /// <summary>The word that is said over the three (Give), and by whom.</summary>
            public string Given;
            public int Giver;
            // What one press did here: which press, on which side of the three, from where to where along the road, on the giant (his number, 0 the crowd).
            public int Press, Side, Giant;
            public float Left, Right;
            public bool Dull;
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

        // For a hero's own blow, one, two, three and a round block: seconds, how far it jumps up in size.
        static readonly float[] Lives = { .45f, .95f, 1.05f, 1.2f, 1.3f }, Jump = { 1.15f, 1.3f, 1.35f, 1.4f, 1.5f };
        // Letters, px of the screen as the fight is seen: his own blow; those a press is laid out with (how big it is then: Loud); a word; what a heavy blow took, what Thorn gives back.
        const float Own = 17, Laid = 34, Told = 31, Lost = 44, Given = 32;
        /// <summary>So long it takes to go: it shrinks. What pales instead lies grey on the crowd and says nothing any more.</summary>
        const float Goes = .18f;
        /// <summary>What was hit at most so far apart (px of the road) by one press is one number. Attacked from all sides everybody on the same side of the three belongs together.</summary>
        const float Near = 330;
        float Apart => Middle == float.MinValue ? Near : float.MaxValue * .25f;
        static readonly Color Edge = Design.Hex(0x1a1322), Dulls = Design.Hex(0xa39cb4), Loss = Design.Hex(0xff3a30), Gain = Design.Hex(0x58d86a);

        readonly VisualElement layer;
        readonly List<One> all = new List<One>();

        public RoadNumbers(VisualElement layer) => this.layer = layer;

        /// <summary>What one blow of theirs takes, on the average of those who go: the size of the letters is measured by it.</summary>
        public double Blow = 1;
        float Loud(double sum) => Mathf.Clamp(20 + 5 * Mathf.Log((float)Math.Max(1, sum / Math.Max(1e-6, Blow))), 20, 46);
        /// <summary>Seen from nearer everything is bigger, and so are they.</summary>
        float Nearer => Mathf.Lerp(1, 1.19f, Mathf.InverseLerp(RoadStage.Far, RoadStage.Close, zoom));

        /// <summary>Where the three stand, their health over them too, px of the stage: nothing is written there but what is said of themselves. Heads: the top of the highest
        /// head.</summary>
        public Rect Faces;
        public float Heads;
        /// <summary>Where the one stands who has leapt down among them (no width: nobody has), half as wide as what he rides on, and which mask he is. Nothing is written on him,
        /// and what he does there stands beside his head: over whom he hits, it lay on him and on what he rides (three viewers, 2026-12-26).</summary>
        public Rect Out;
        public float Rides;
        public int Leaper = -1;
        /// <summary>From where to where the giant stands (0, 0: there is none): what was hit beside him is not written on him.</summary>
        public (float from, float to) Giant;
        /// <summary>This one goes from one to the next with a block of his (0: nobody): its number goes along with him, or he would fly over it.</summary>
        public int Along;
        /// <summary>He hits this one as he comes down, and it is there with him, not at the other end.</summary>
        bool There(int kind, int size, bool burst, Vector2 at) => Out.width > 0 && kind == Leaper && size > 0 && !burst && Mathf.Abs(at.x - Out.center.x) < Rides + 110 && Mathf.Abs(at.y - Out.yMax) < 230;
        bool Hides(Vector2 at, Vector2 box) => Out.width > 0 && Mathf.Abs(at.x - Out.center.x) < (Out.width + box.x) * .5f && Mathf.Abs(at.y - Out.center.y) < (Out.height + box.y) * .5f;
        /// <summary>Where the signs over the big ones hang (RoadScene.StepTags): a number makes room for them.</summary>
        public readonly List<Rect> Plates = new List<Rect>();
        bool Hangs(Vector2 at, Vector2 box)
        {
            foreach (var r in Plates) if (Mathf.Abs(at.x - r.center.x) < (r.width + box.x) * .5f && Mathf.Abs(at.y - r.center.y) < (r.height + box.y) * .5f) return true;
            return false;
        }
        bool Covers(Vector2 at, Vector2 box) => Faces.width > 0 && Mathf.Abs(at.x - Faces.center.x) < (Faces.width + box.x) * .5f && Mathf.Abs(at.y - Faces.center.y) < (Faces.height + box.y) * .5f;

        // Which press of his it is by now, by the mask's number.
        readonly int[] presses = new int[16];
        /// <summary>A block of his was pressed: what it does is a number of its own, and what was before it goes sooner.</summary>
        public void Pressed(int kind, bool again)
        {
            if (kind >= 0 && kind < presses.Length) presses[kind]++;
            if (again) return;
            foreach (var n in all) if (n.Live && n.Size > 0 && n.Kind >= 0) n.Life = Mathf.Min(n.Life, n.Age + Older);
        }
        const float Older = .5f;

        /// <summary>One that was hit by a skill in this picture, and where its number would stand.</summary>
        struct Hit
        {
            public RoadFoe Foe;
            public Vector2 At;
            public double Amount;
            public int Kind, Size, Press, Side, Giant;
            public bool Burst, Dull, Small;
            public bool With(in Hit o) => Kind == o.Kind && Size == o.Size && Press == o.Press && Side == o.Side && Giant == o.Giant && Burst == o.Burst && Dull == o.Dull;
            public bool With(One o) => Kind == o.Kind && Size == o.Size && Press == o.Press && Side == o.Side && Giant == o.Giant && Burst == o.Burst && Dull == o.Dull;
        }
        readonly List<Hit> hits = new List<Hit>(96), group = new List<Hit>(96);

        /// <summary>`size`: 0 his own blow, 1 to 3 a skill. `kind`: whose (the mask's number). `burst`: not the skill itself, one of its dead burst. `dull`: it resists him,
        /// the number is grey.</summary>
        public void Add(RoadFoe foe, double amount, int kind, int size, bool burst = false, bool dull = false)
        {
            // (A giant that wears the hyena's face has its numbers over its head: nothing covers that face.)
            bool boss = foe.Of.Of.Boss, on = boss && foe.Of.Faced <= 0;
            var at = on ? new Vector2(foe.Heart.x + Random.Range(-90f, 10f), foe.Heart.y + (size > 0 ? -60 : Random.Range(0f, 60f)))
                : foe.Crown + new Vector2(size > 0 ? 0 : Random.Range(-8f, 8f), -(size > 0 ? 26 : 12) - foe.Sign / zoom);
            if (size <= 0) { Blows(foe, amount, kind, dull, at); return; }
            hits.Add(new Hit
            {
                Foe = foe, At = at, Amount = amount, Kind = kind, Size = size, Press = presses[Mathf.Clamp(kind, 0, presses.Length - 1)], Side = Middle == float.MinValue ? 0 : (There(kind, size, burst, at) ? Out.center.x : at.x) < Middle ? -1 : 1,
                Giant = boss ? foe.Of.Id : 0, Burst = burst, Dull = dull, Small = foe.Of.Of.Small
            });
        }

        /// <summary>What he strikes by himself. Where it would lie over one of the three or over a sign there is none.</summary>
        void Blows(RoadFoe foe, double amount, int kind, bool dull, Vector2 at)
        {
            string text = Math.Max(1, (int)Math.Round(amount)).ToString();
            if (kind == RoadFight.Mosquito) at.x += Aside(at);
            var room = new Vector2(Room(text, Own), Own / zoom);
            if (Covers(at, room) || Hangs(at, room)) return;
            var n = Next(false);
            n.Sum = amount;
            n.Foe = foe.Of.Id;
            n.Kind = kind;
            n.Size = 0;
            n.Burst = n.Dull = false;
            n.Press = -1;
            n.Over = foe;
            n.Age = 0;
            n.Text.Says = text;
            Stand(n, text, Own, Color.Lerp(RoadHue.Word(kind), Dulls, dull ? .65f : .30f), at);
        }

        /// <summary>What the mosquito does is written on the far side of whom he stings: on this one he is himself.</summary>
        float Aside(Vector2 at) => (Middle != float.MinValue && at.x < Middle ? -1 : 1) * 30;

        /// <summary>What was hit in this picture: each press is one number for those who stand near each other, attacked from all sides one to the left and one to the right.</summary>
        void Settle()
        {
            while (hits.Count > 0)
            {
                var a = hits[hits.Count - 1];
                hits.RemoveAt(hits.Count - 1);
                group.Clear();
                group.Add(a);
                float left = a.At.x, right = left;
                for (int i = hits.Count - 1; i >= 0; i--)
                {
                    var h = hits[i];
                    if (!h.With(a) || h.At.x < left - Apart || h.At.x > right + Apart) continue;
                    group.Add(h);
                    hits.RemoveAt(i);
                    // It reaches farther now: whoever was too far off may belong to it after all.
                    if (h.At.x < left || h.At.x > right) i = hits.Count;
                    left = Mathf.Min(left, h.At.x);
                    right = Mathf.Max(right, h.At.x);
                }
                double sum = 0;
                var mid = Vector2.zero;
                foreach (var h in group) { sum += h.Amount; mid += h.At / group.Count; }
                One n = null;
                foreach (var o in all) if (o.Live && o.Age < .4f && a.With(o) && left <= o.Right + Apart && right >= o.Left - Apart) { n = o; break; }
                bool fresh = n == null;
                if (fresh)
                {
                    n = Next(true);
                    n.Sum = 0;
                    n.Kind = a.Kind;
                    n.Size = a.Size;
                    n.Press = a.Press;
                    n.Side = a.Side;
                    n.Giant = a.Giant;
                    n.Burst = a.Burst;
                    n.Dull = a.Dull;
                    n.Left = left;
                    n.Right = right;
                }
                n.Left = Mathf.Min(n.Left, left);
                n.Right = Mathf.Max(n.Right, right);
                var beside = a.Kind == Along && Along > 0 && a.Size < RoadFight.Round && !a.Burst ? new Vector2(Aside(a.At), 0) : Vector2.zero;
                if (beside != Vector2.zero && !fresh) n.To = a.At + beside;
                n.Sum += sum;
                n.Age = 0;
                Again(n);
                string text = Math.Max(1, (int)Math.Round(n.Sum)).ToString();
                n.Want = Loud(n.Sum) * (n.Dull ? .85f : 1) / Laid;
                Grows(n, text);
                if (fresh)
                {
                    // Over the big one that was hit, in a crowd of small ones over the one in its middle. (Before the giant only if all of them stand there: two numbers on him, and nobody knew which
                    // was his.)
                    var over = group[0];
                    float best = float.MinValue;
                    foreach (var h in group)
                    {
                        float near = (h.Small ? 0 : 1000) - Mathf.Abs(h.At.x - mid.x) - .5f * Mathf.Abs(h.At.y - mid.y) - (h.Giant == 0 && h.At.x > Giant.from && h.At.x < Giant.to ? 3000 : 0);
                        if (near > best) { best = near; over = h; }
                    }
                    n.Foe = over.Foe.Of.Id;
                    // (A big one takes it along when it is thrown far back, and so does one alone; a crowd's stays where that stood.)
                    n.Over = group.Count == 1 || !over.Small ? over.Foe : null;
                    Stand(n, text, Laid, Color.Lerp(RoadHue.Word(n.Kind), Dulls, n.Dull ? .5f : 0), over.At + beside, n.Want);
                }
                Front(n);
            }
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
            if (fresh) Stand(held, text, Told, RoadHue.Word(6), at);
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
            Stand(n, text, Told, RoadHue.Word(kind), !foe.Of.Of.Boss ? foe.Crown - new Vector2(0, 62 + foe.Sign * .5f / zoom)
                : foe.Of.Faced > 0 ? foe.Crown - new Vector2(0, 96) : new Vector2(foe.Heart.x - 60, foe.Heart.y - 110));
            Front(n);
        }

        /// <summary>A word over the three: what somebody's joined blocks give them all now.</summary>
        public void Give(string text, int kind)
        {
            if (Faces.width <= 0) return;
            // (Said again while it is still there it is one word all the same.)
            foreach (var o in all) if (o.Live && o.Given == text && o.Age < o.Life - Goes) { o.Age = 0; Again(o); return; }
            // (What the same one has said before goes now: "Both go!" stood on top of "Tied together!" and read as one line.)
            foreach (var o in all) if (o.Live && o.Given != null && o.Giver == kind) o.Life = Mathf.Min(o.Life, o.Age + Goes);
            var n = Next(true);
            n.Sum = 0;
            n.Foe = 0;
            n.Kind = -1;
            n.Size = 3;
            n.Age = 0;
            n.Text.Says = text;
            Stand(n, text, Told, RoadHue.Word(kind), new Vector2(Faces.center.x, Heads - 74));
            // (No room over his head on his own page: beside the board, or on the other side if he is so tall that it would lie on his ears there.)
            if (Heads - 74 < Highest - 8 && First > float.MinValue) n.At.x = n.Now.x = (Highest + n.Box.y * .5f > Heads + 6 ? Faces.xMax : First) + n.Box.x * .5f;
            (n.Given, n.Giver) = (text, kind);
            Front(n);
        }

        /// <summary>What has come out of the raccoon's sack: its name over it, in the colour of whom it is for, as long as it hangs there.</summary>
        public void Found(Vector2 at, string text, int kind, float life)
        {
            var n = Next(true);
            n.Sum = 0;
            n.Foe = 0;
            n.Kind = -4;
            n.Size = 3;
            n.Over = null;
            n.Age = 0;
            n.Text.Says = text;
            Stand(n, text, Lost, RoadHue.Word(kind), at);
            n.Life = life;
            Front(n);
        }

        static Vector2 Above(RoadHero hero) => new Vector2(hero.Place.x, hero.Place.y - hero.Side * .5f - 46 - hero.Ears);

        /// <summary>What one of them says himself, over his head, in his colour or in that of whoever has brought it about (`of`). As he leaps it goes along, and is gone before he comes down: left behind it hung over another one's head, as if
        /// that one had said it.</summary>
        public void Hey(RoadHero hero, string text, int of = -1)
        {
            var n = Next(true);
            n.Sum = 0;
            n.Foe = hero.Of.Id;
            n.Kind = -1;
            n.Size = 2;
            n.Age = 0;
            n.Text.Says = text;
            Stand(n, text, Told, RoadHue.Word(of < 0 ? hero.Of.Kind : of), Above(hero));
            n.Who = hero;
            n.In = hero.Of.Leap;
            Front(n);
        }
        /// <summary>So many seconds of his leap it is still there.</summary>
        const float Leaves = .28f;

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
            Stand(n, text, Lost, Loss, Above(hero));
            Front(n);
        }

        /// <summary>What Thorn or the mosquito gave a hero back, green, over him; what comes right after it counts up in the same number.</summary>
        public void Heal(RoadHero hero, double amount)
        {
            One n = null;
            foreach (var o in all) if (o.Live && o.Back && o.Foe == hero.Of.Id && o.Age < .7f) n = o;
            bool fresh = n == null;
            if (fresh)
            {
                n = Next(true);
                n.Sum = 0;
                n.Foe = hero.Of.Id;
                n.Kind = -1;
                n.Size = 2;
            }
            n.Sum += amount;
            n.Age = 0;
            if (!fresh) Again(n);
            string text = "+" + Math.Max(1, (int)Math.Round(n.Sum));
            Grows(n, text);
            if (fresh) Stand(n, text, Given, Gain, Above(hero));
            n.Back = true;
            Front(n);
        }

        /// <summary>So much room a number or a word takes: behind words there is a gap, or the next number reads as a part of them.</summary>
        float Room(string text, float letters) => (text.Length * letters * .54f + (char.IsLetter(text[0]) ? 34 : 12)) / zoom;

        /// <summary>It says this now, and takes as much room.</summary>
        void Grows(One n, string text)
        {
            n.Text.Says = text;
            if (!n.Live) return;
            float was = n.Box.x;
            n.Box = new Vector2(Room(text, n.Letters * n.Want), n.Letters * n.Want * .8f / zoom);
            // (Whole at the edge so far, it stays whole there.)
            float over = n.At.x + n.Box.x * .5f - Ends;
            if (over > 0 && over < (n.Box.x - was) * .5f + 1) n.At.x -= over;
        }

        /// <summary>It is said of a monster, not of the three.</summary>
        static bool Theirs(One n) => n.Kind != -1 && n.Kind != -2;

        /// <summary>`loud`: so many times as big as `letters` it is seen.</summary>
        void Stand(One n, string text, float letters, Color ink, Vector2 at, float loud = 1)
        {
            if (n.Kind == -1 || n.Kind == -2) n.Over = null;
            n.Back = false;
            n.Given = null;
            n.Who = null;
            n.In = null;
            n.To = null;
            letters *= Nearer;
            n.Letters = letters;
            n.Text.Letters = letters;
            n.Text.Ink = ink;
            n.Grow = n.Want = loud;
            n.Life = Lives[n.Size];
            n.Box = new Vector2(Room(text, letters * loud), letters * loud * .8f / zoom);
            bool clear = Theirs(n);
            // Not on whoever is out there among them. What he does himself there stands beside his head, before him, and behind him only where the picture ends.
            bool his = clear && There(n.Kind, n.Size, n.Burst, at);
            if (his || clear && Hides(at, n.Box))
            {
                float half = (Out.width + n.Box.x) * .5f, side = !his ? at.x < Out.center.x ? -1 : 1 : Middle != float.MinValue && Out.center.x < Middle ? -1 : 1;
                if (his && side > 0 && Out.center.x + half + n.Box.x * .5f > Ends) side = -1;
                at = new Vector2(Out.center.x + side * half, his ? Out.yMin + .3f * Out.height : at.y);
                // (Right before the three they are beside his head: there it stands lower, beside what he rides on.)
                if (his && Middle != float.MinValue && Covers(at, n.Box) && Out.yMax > Faces.center.y)
                    at = new Vector2(Out.center.x + side * (Rides + 40 + n.Box.x * .5f), Mathf.Max(Out.yMax + 20, Faces.yMax + n.Box.y * .6f));
            }
            // Not over the three: on the road it stands before the first of them (whoever they hit is there), attacked from all sides it steps to its own side.
            if (clear && Middle == float.MinValue && Faces.width > 0) at.x = Mathf.Max(at.x, Faces.xMax + n.Box.x * .5f);
            else if (clear && Covers(at, n.Box)) at.x = at.x < Middle ? Faces.xMin - n.Box.x * .5f : Faces.xMax + n.Box.x * .5f;
            // At the edge of the picture it steps in, so that none is cut there; over one who stands farther beyond it there is nothing to be read.
            if (at.x - n.Box.x * .5f < Ends || Ends == Most) at.x = Mathf.Min(at.x, Ends - n.Box.x * .5f);
            if (at.x + n.Box.x * .5f > Begins || Middle == float.MinValue) at.x = Mathf.Max(at.x, Begins + n.Box.x * .5f);
            // (What he does there has the first place: the older ones make way for it, Crowded.)
            n.At = n.Now = his && !Covers(at, n.Box) && !Hangs(at, n.Box) ? new Vector2(at.x, Mathf.Max(at.y, Highest)) : Free(at, n.Box, n.Foe, clear);
            n.Way = n.Aside = n.Beat = n.Up = 0;
            n.Raised = n.Over != null ? n.Over.Raised : 0;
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
        static readonly float[] Sizes = { Own, Laid, Told, Lost, Given };
        static readonly string[] Words = { "0123456789", "Blocked 10", "-10 +10", "Faster! Cold skin!", "Stopped!", "Wrong way!", "Me too!", "Feast! Sore spot!", "Drinks for all!", "All of them!", "Tangled!", "Tied together!", "Both go! Twice!" };

        /// <summary>So many are there before the fight begins, called behind the black: each is laid out there and its letters are drawn, unseen.</summary>
        public void Ahead(int n)
        {
            while (all.Count < n)
            {
                int i = all.Count;
                var one = Make();
                one.Text.Says = Words[i % Words.Length];
                // As big as from far off, and as from near.
                one.Text.Letters = Sizes[i % Sizes.Length] * (i % 2 == 0 ? 1 : 1.19f);
                Hide(one);
                all.Add(one);
            }
        }

        float Highest => stage == null ? float.MinValue : (Least - stage.Hud(0, 0).y) / stage.Zoom + Rise;

        // The nearest place where no other number stands: first to its right, then a row higher; with no more room under what is written up there
        // (Least), a row lower. To its left only where there is no more room at its right (Ends): in a fight the heroes are there. Two over the
        // same one rise one after the other: the second leaves the first its whole way.
        Vector2 Free(Vector2 at, Vector2 box, int foe, bool clear)
        {
            float top = Highest;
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
                    if (clear && (row > 0 || i > 0) && (Covers(p, box) || Hides(p, box)) || Hangs(p, box)) continue;
                    if (Alone(p, box, foe)) return p;
                }
            // Nowhere near it: right beside one of those that are there, at the same height, if that is not too far off.
            var best = at;
            float far = 320;
            foreach (var o in all)
                for (int s = -1; s <= 1 && o.Live; s += 2)
                {
                    var p = new Vector2(o.Now.x + s * ((o.Box.x + box.x) * .5f + 1), at.y);
                    float off = Mathf.Abs(p.x - at.x);
                    if (off >= far || p.x + box.x * .5f > ends || p.x - box.x * .5f < begins || clear && (Covers(p, box) || Hides(p, box)) || Hangs(p, box) || !Alone(p, box, foe)) continue;
                    (best, far) = (p, off);
                }
            return best;
        }

        /// <summary>No other number stands here, nor passes on its way up.</summary>
        bool Alone(Vector2 p, Vector2 box, int foe)
        {
            foreach (var o in all)
            {
                if (!o.Live || Mathf.Abs(o.Now.x - p.x) >= (o.Box.x + box.x) * .5f) continue;
                float high = (o.Box.y + box.y) * .5f;
                if (p.y > o.Now.y - high && p.y < (o.Foe == foe ? o.At.y : o.Now.y) + high) return false;
            }
            return true;
        }

        /// <summary>This one makes way for that one: the word over a monster for the number of the same press, else the older for the newer.</summary>
        bool Yields(One n, One o)
        {
            if (n.Kind == -3 && o.Kind >= 0) return true;
            if (o.Kind == -3 && n.Kind >= 0) return false;
            return o.Age < n.Age || o.Age == n.Age && all.IndexOf(o) < all.IndexOf(n);
        }

        /// <summary>One that goes along with whoever is thrown can come over another: then one of the two makes way, upwards, and at the upper edge, where there is no way up, to the
        /// side (2026-12-27: "Stopped!" and the number of the same press lay on each other over whoever came from behind the round deck).</summary>
        (float up, float side) Crowded(One n)
        {
            // As high as they are drawn: none goes over the line up there.
            float line = Highest - Rise, y = Mathf.Max(n.Now.y, line), most = y - line, way = 0, side = 0;
            // (What is said of the three waits right under it, if it only touches it from below: it went through the other one and back again.)
            if (!Theirs(n))
                foreach (var o in all)
                {
                    if (o == n || !o.Live || !Yields(n, o) || Mathf.Abs(o.Now.x - n.Now.x) >= (o.Box.x + n.Box.x) * .5f) continue;
                    float high = (o.Box.y + n.Box.y) * .5f, under = y - Mathf.Max(o.Now.y, line);
                    if (under > .4f * high && under < high - 1) return (under - high, 0);
                }
            for (int turn = 0; turn < 3; turn++)
            {
                bool free = true;
                foreach (var o in all)
                {
                    if (o == n || !o.Live || !Yields(n, o)) continue;
                    float high = (o.Box.y + n.Box.y) * .5f, at = Mathf.Max(o.Now.y, line);
                    if (Mathf.Abs(o.Now.x - n.Now.x) >= (o.Box.x + n.Box.x) * .5f || Mathf.Abs(at - (y - way)) >= high - 1) continue;
                    way = y - at + high;
                    free = false;
                }
                if (free) break;
            }
            if (way <= most) return (way, 0);
            // (What is said of the three stands under the other one then, a line below a line.)
            if (!Theirs(n))
            {
                float down = 0;
                for (int turn = 0; turn < 3; turn++)
                {
                    bool free = true;
                    foreach (var o in all)
                    {
                        if (o == n || !o.Live || !Yields(n, o) || Mathf.Abs(o.Now.x - n.Now.x) >= (o.Box.x + n.Box.x) * .5f) continue;
                        float high = (o.Box.y + n.Box.y) * .5f, at = Mathf.Max(o.Now.y, line);
                        if (Mathf.Abs(y + down - at) >= high - 1) continue;
                        down = at + high - y;
                        free = false;
                    }
                    if (free) break;
                }
                return (-down, 0);
            }
            for (int turn = 0; turn < 3; turn++)
            {
                bool free = true;
                foreach (var o in all)
                {
                    if (o == n || !o.Live || !Yields(n, o)) continue;
                    float room = (o.Box.x + n.Box.x) * .5f, off = n.Now.x + side - o.Now.x;
                    if (Mathf.Abs(off) >= room || Mathf.Max(o.Now.y, line) - line >= (o.Box.y + n.Box.y) * .5f - 1) continue;
                    // (Away from the other one, on the road never back over the three; no farther than the picture goes.)
                    int to = side != 0 ? Math.Sign(side) : Middle != float.MinValue && off < 0 ? -1 : 1;
                    if (o.Now.x + room + n.Box.x * .5f > Ends) to = -1;
                    else if (o.Now.x - room - n.Box.x * .5f < Begins) to = 1;
                    side = o.Now.x + to * (room + 1) - n.Now.x;
                    free = false;
                }
                if (free) break;
            }
            return (most, side);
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
        const float Rise = 30;
        float zoom = RoadStage.Close;
        RoadStage stage;

        public void Step(float dt, RoadStage stage)
        {
            this.stage = stage;
            zoom = stage.Zoom;
            Settle();
            // (All of them first: of two that were said at the same moment each took the other for the newer one, and both stepped aside.)
            foreach (var n in all) if (n.Live) n.Age += dt;
            foreach (var n in all)
            {
                if (!n.Live) continue;
                n.Beat += dt;
                n.Up += dt;
                float life = n.Life;
                if (n.Age >= life) { Hide(n); continue; }
                // Up in one beat, back to its size, then it only floats.
                float peak = Jump[n.Size];
                n.Pop = n.Beat < .05f ? Mathf.Lerp(n.From, peak, n.Beat / .05f) : Mathf.Lerp(peak, 1, Mathf.Clamp01((n.Beat - .05f) / .13f));
                n.Grow = Mathf.MoveTowards(n.Grow, n.Want, dt * 4);
                float rise = 1 - Mathf.Min(1, n.Up / life);
                // (One that rolls round the three leaves its word behind: it would lie over their faces.)
                if (n.Over != null && n.Over.Of.Rolls > 0 && !n.Over.Of.Hoop)
                {
                    var along = n.Over.Crown - new Vector2(0, 30 + n.Over.Sign / zoom);
                    if (!Covers(along, n.Box)) n.At = along;
                }
                // A hat has just come down on its head and lifts its bar: all that is written over it goes up as far. (A giant's stands on its body.)
                else if (n.Over != null && n.Over.Raised > n.Raised && (!n.Over.Of.Of.Boss || n.Over.Of.Faced > 0))
                {
                    n.At.y = Mathf.Max(n.At.y - (n.Over.Raised - n.Raised), Mathf.Min(n.At.y, Highest));
                    n.Raised = n.Over.Raised;
                }
                if (n.Who != null)
                {
                    var over = Above(n.Who);
                    // (No room over his ears: beside them, and beside the board for whoever flies, or he goes right through it.)
                    bool tight = over.y < Highest - 8;
                    if (tight) over = new Vector2(n.Who.Fly != null && First > float.MinValue ? First + n.Box.x * .5f : over.x + 52 + n.Box.x * .5f, Highest);
                    bool off = n.Who.Of.Leap != null && !n.Who.Of.Leap.Home && n.Who.Of.Leap != n.In;
                    // (Where it cannot go along over him he would leap right through it.)
                    if (off) n.Life = Mathf.Min(n.Life, n.Age + (tight ? .06f : Leaves));
                    n.At = off ? Vector2.Lerp(n.At, over, 1 - Mathf.Exp(-14 * dt)) : over;
                }
                // Whoever goes from one to the next with a block has its number with him.
                else if (n.To is Vector2 to)
                {
                    float wide = n.Box.x * .5f;
                    if (Middle == float.MinValue && Faces.width > 0) to.x = Mathf.Max(to.x, Faces.xMax + wide);
                    else if (Covers(to, n.Box)) to.x = to.x < Middle ? Faces.xMin - wide : Faces.xMax + wide;
                    to = new Vector2(Mathf.Max(Mathf.Min(to.x, Ends - wide), Begins + wide), Mathf.Max(to.y, Highest));
                    n.At = Vector2.Lerp(n.At, to, 1 - Mathf.Exp(-18 * dt));
                    if (n.Age > .35f) n.To = null;
                }
                // Where he comes down a number steps aside for him. What was called out there is over: he would leap right through it on his way home.
                else if (Theirs(n) && Hides(n.At, n.Box))
                {
                    if (n.Kind == -3) n.Life = Mathf.Min(n.Life, n.Age + Goes);
                    else n.At.x = Mathf.MoveTowards(n.At.x, n.At.x < Out.center.x ? Out.xMin - n.Box.x * .5f : Out.xMax + n.Box.x * .5f, 900 * dt);
                }
                // On the road the three walk on: over their heads it would be taken for one of theirs, so it goes along before them.
                // (Not with one who stands somewhere else all of a sudden: the next one on the heroes' page.)
                float under = Faces.xMax + n.Box.x * .5f - n.At.x;
                if (Middle == float.MinValue && Faces.width > 0 && under > 0 && under < 200 && Theirs(n)) n.At.x += Mathf.Min(under, 900 * dt);
                // Attacked from all sides one of them comes home again (Ram, the hare) to where a number has come up in the meantime: that steps aside for him.
                else if (Middle != float.MinValue && Theirs(n) && Covers(n.At, n.Box))
                    n.At.x = Mathf.MoveTowards(n.At.x, n.At.x < Middle ? Faces.xMin - n.Box.x * .5f : Faces.xMax + n.Box.x * .5f, 900 * dt);
                n.Now = new Vector2(n.At.x, n.At.y - Rise * (1 - rise * rise));
                var (up, side) = Crowded(n);
                n.Way = Mathf.MoveTowards(n.Way, up, 900 * dt);
                // (One that has just come has its place at once.)
                n.Aside = n.Up < .12f ? side : Mathf.MoveTowards(n.Aside, side, 1800 * dt);
                n.Now += new Vector2(n.Aside, -n.Way);
                var p = stage.Hud(n.Now.x, n.Now.y);
                n.Text.style.translate = new Translate(p.x, Mathf.Max(Least, p.y));
                n.Text.style.scale = new Scale(Vector3.one * Mathf.Max(.02f, n.Pop * n.Grow * Mathf.Clamp01((life - n.Age) / Goes)));
                n.Text.style.opacity = 1;
            }
        }
    }
}
