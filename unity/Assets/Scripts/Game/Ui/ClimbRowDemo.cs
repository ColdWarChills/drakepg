using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>The block row playing itself on the title (2026-12-22): about once a second a block leaves, the two sides snap
    /// together and the chain's count climbs. The game in one glance, no words. Drawing only, no rules and no sound.</summary>
    internal sealed class ClimbRowDemo : VisualElement
    {
        const int Full = 8, Cap = 3;
        const float W = 58, H = 76, Pitch = 62, Beat = 1.05f;

        sealed class Block
        {
            public int Kind;
            public float X, Gone = -1, Lean;
            public bool Mark;
            public VisualElement Box;
            public PaperPiece Piece;
        }

        readonly List<Block> row = new List<Block>(), leaving = new List<Block>();
        readonly System.Random random = new System.Random(11);
        readonly ClimbBox ring;
        readonly Label times;
        int chain;
        float clock = -1.6f, pop, shown;

        public ClimbRowDemo(VisualElement parent, float x, float y)
        {
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, x, y);
            Ui.Size(this, Pitch * Full, H);
            parent.Add(this);
            // It opens on a laid out chain: the red one joins the blue, those join the violet.
            foreach (int k in new[] { 2, 0, 0, 1, 0, 2, 2, 1 }) Add(k, Pitch * row.Count + 420);
            ring = new ClimbBox(this, 0, 0, 10, 10, 12);
            ring.style.display = DisplayStyle.None;
            times = Ui.Text(this, 0, 0, "", 25, RowCardArt.ChainInk, true, .5f, .5f);
            Fonts.Heavy(times);
            times.style.unityTextOutlineWidth = .3f;
            times.style.unityTextOutlineColor = ClimbSkin.Sheet;
        }

        void Add(int kind, float x)
        {
            var b = new Block { Kind = kind, X = x, Box = Ui.Rect(this, 0, 0, W, H, Color.clear) };
            b.Box.usageHints = UsageHints.DynamicTransform;
            b.Box.pickingMode = PickingMode.Ignore;
            b.Piece = new PaperPiece(b.Box, 0, 0, W, H, kind);
            new ClimbMask(b.Box, W * .5f, H * .5f, 43, kind) { OnBlock = !ClimbSkin.Paper };
            row.Add(b);
        }

        int Span(int at)
        {
            int n = 1;
            while (n < Cap && at + n < row.Count && row[at + n].Kind == row[at].Kind) n++;
            return n;
        }

        // A piece that closes a gap, else the joined one, else the longest.
        void Cast()
        {
            int at = -1, best = -1;
            for (int i = 0; i < row.Count; i += Span(i))
            {
                int n = Span(i);
                bool joins = i > 0 && i + n < row.Count && row[i - 1].Kind == row[i + n].Kind && row[i].Kind != row[i - 1].Kind;
                int v = joins ? 20 - n : row[i].Mark ? 10 : n;
                if (v > best) { best = v; at = i; }
            }
            if (at < 0) return;
            int size = Span(at);
            bool closes = best >= 15, linked = chain > 0 && (closes || row[at].Mark);
            for (int i = 0; i < size; i++) { row[at + i].Gone = 0; leaving.Add(row[at + i]); }
            row.RemoveRange(at, size);
            foreach (var b in row) b.Mark = false;
            chain = closes || linked ? chain + 1 : 0;
            if (closes) { row[at - 1].Mark = row[at].Mark = true; }
            // Drawn so that there is nearly always a gap to close.
            while (row.Count < Full)
            {
                int c = row.Count;
                int kind = random.Next(3);
                if (c > 1)
                {
                    // Behind one that stands alone comes its left neighbour's kind (a gap to close); never four of a kind.
                    bool alone = row[c - 1].Kind != row[c - 2].Kind;
                    if (alone && random.Next(4) > 0) kind = row[c - 2].Kind;
                    else if (!alone && kind == row[c - 1].Kind) kind = (kind + 1 + random.Next(2)) % 3;
                }
                Add(kind, Mathf.Max(Pitch * (c + 1.5f), row[c - 1].X + Pitch * 1.2f));
            }
            pop = 1;
        }

        public void Step(float dt)
        {
            clock += dt;
            if (clock >= Beat) { clock = 0; Cast(); }
            pop = Mathf.Max(0, pop - dt * 3);
            float alpha = Mathf.Clamp01((clock + 1.6f) * 2 + (chain > 0 || pop > 0 ? 1 : 0));
            for (int i = 0; i < row.Count; i++)
            {
                var b = row[i];
                float to = Pitch * i;
                // The block rests a moment where it stood, then snaps over.
                if (clock > .16f || clock < 0) b.X = Mathf.Lerp(to, b.X, Mathf.Exp(-dt * 15));
                b.Box.style.translate = new Translate(b.X, 0);
                b.Box.style.opacity = Mathf.Clamp01((Pitch * (Full + 1.4f) - b.X) / Pitch) * alpha;
            }
            for (int i = 0; i < row.Count; i += Span(i))
            {
                int n = Span(i);
                for (int j = i; j < i + n; j++)
                {
                    row[j].Piece.Of = n;
                    // A seam closes only once the two have met.
                    bool left = j == i || row[j].X - row[j - 1].X > Pitch + 1.5f, right = j == i + n - 1 || row[j + 1].X - row[j].X > Pitch + 1.5f;
                    row[j].Piece.Set(row[j].Kind, left, right, false, 1.8f);
                }
            }
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                var b = leaving[i];
                b.Gone += dt * 2.6f;
                if (b.Gone >= 1) { b.Box.RemoveFromHierarchy(); leaving.RemoveAt(i); continue; }
                b.Box.style.translate = new Translate(b.X + 60 * b.Gone * b.Gone, -110 * b.Gone);
                b.Box.style.scale = new Scale(Vector3.one * (1 + .22f * Mathf.Sin(Mathf.Min(1, b.Gone * 2) * Mathf.PI)));
                b.Box.style.opacity = 1 - b.Gone * b.Gone;
                b.Box.BringToFront();
            }
            int m = row.FindIndex(b => b.Mark);
            bool on = m >= 0 && clock > .3f;
            ring.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (on)
            {
                int first = 0;
                while (first + Span(first) <= m) first += Span(first);
                int last = first + Span(first) - 1;
                Ui.Place(ring, row[first].X - 5, -5);
                Ui.Size(ring, row[last].X - row[first].X + W + 10, H + 10);
                ring.Set(Color.clear, RowCardArt.ChainInk, 3.4f + 1.2f * Mathf.Sin(clock * 9));
                Ui.Place(times, (row[first].X + row[last].X + W) * .5f, -26);
            }
            shown = Mathf.MoveTowards(shown, on ? 1 : 0, dt * 8);
            times.style.opacity = shown;
            // The fight's own word and count (its box at the row's end).
            times.text = "CHAIN " + Mathf.Max(1, chain);
            times.style.scale = new Scale(Vector3.one * (1 + .5f * pop * pop));
        }
    }
}
