using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // What a run adds to the fight's screen (2026-12-22, rules in MaskClimb.Chain.cs and MaskClimb.Run.cs). Shown, not
    // told:
    //  - one number on a piece, and only when it hits harder than usual: how many times harder, for every reason at once.
    //    Pink goes on with the chain, gold comes from a card (his "I don't know what are these", 2026-12-22: there were three
    //    kinds of "x" on the row and a small picture on the blocks);
    //  - a chain: its piece wears a ring; the pointer on a block that would join two pieces leans them toward each other
    //    under what they will be worth; a plate over the row's right end counts it, across from the leader's;
    //  - the run's cards: by name beside the row (the words on hover), gold while what a card waits for is there, lit up as
    //    it acts; a new one flies there from where it was dealt. A coin on gold blocks, a fruit on ripe ones;
    //  - the boss's own wide bar at the top.
    // The doors, the spoils and the end of a run are in MaskClimbDoors.cs.
    public sealed partial class MaskClimbScreen
    {
        ClimbBox chainRing, wouldRing;
        VisualElement wouldTag, corner, cardRow, chainPlate, bossBar, bossFill;
        Label wouldWord, chainCount, cardsWord;
        readonly VisualElement[] goldDot = new VisualElement[Slots], ripeDot = new VisualElement[Slots];
        // How many times harder each piece hits now, at its foot (by its first block), and the hundredths it says.
        readonly VisualElement[] worthTag = new VisualElement[Slots];
        readonly ClimbBox[] worthBox = new ClimbBox[Slots];
        readonly Label[] worthWord = new Label[Slots];
        readonly int[] worthSaid = new int[Slots];
        // A piece with the leader's own number on it (MaskClimbLead.cs) has no second one.
        readonly bool[] leadTagged = new bool[Slots];
        readonly VisualElement[] shut = new VisualElement[Slots - ShortSlots];
        ClimbBox nextHidden;
        readonly float[] lean = new float[Slots];
        // One of the run's cards beside the row.
        sealed class Sign
        {
            public RowCard Card;
            public VisualElement Root;
            public ClimbBox Back;
            public Label Name;
            // What it said last, and its light: 1 as it acts, running out.
            public string Said;
            public Color Ink;
            public float Flash, Hop;
            public void Light(float bright) { Flash = Mathf.Max(Flash, bright); Hop = 1; }
        }
        readonly List<Sign> signs = new List<Sign>();
        // In the order they came; the ranks they had when they were laid out last.
        readonly List<int> signOrder = new List<int>();
        readonly int[] signRank = new int[RowCards.Count];
        float chainPop, chainShown;
        int chainNow, chainSaid = -1, signsFor = -1, bossId = -1;

        static string Times(float t) => "×" + t.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        void MakeRunHud()
        {
            for (int i = 0; i < Slots; i++)
            {
                // Gold: a coin in the top corner; ripe: a fruit with a leaf, in the other.
                var g = goldDot[i] = Ui.Rect(tiles[i], 4, 4, 22, 22, Color.clear);
                new ClimbBox(g, 0, 0, 22, 22, 11).Set(Design.Hex(0xf2b51c), Design.Hex(0x6b4300), 2);
                g.pickingMode = PickingMode.Ignore;
                Show(g, false);
                var r = ripeDot[i] = new RowCardArt(tiles[i], 73, 17, 28, RowCard.Ripen);
                Show(r, false);
            }
            // A shorter row (a curse): its last places are shut.
            for (int i = 0; i < shut.Length; i++)
            {
                shut[i] = Ui.Rect(tray, 139 + Pitch * (ShortSlots + i), 25, 87, 114, Color.clear);
                shut[i].pickingMode = PickingMode.Ignore;
                new ClimbBox(shut[i], 0, 0, 87, 114, 12).Set(PaperLook ? new Color(.36f, .26f, .16f, .16f) : new Color(.3f, .05f, .05f, .35f), PaperLook ? new Color(.36f, .26f, .16f, .45f) : new Color(1, .5f, .4f, .4f), 2.5f);
                Ui.Text(shut[i], 43.5f, 57, "×", 54, PaperLook ? new Color(.36f, .26f, .16f, .5f) : new Color(1, .5f, .4f, .5f), true, .5f, .5f);
                shut[i].SendToBack();
                paperStrip.SendToBack();
                Show(shut[i], Run.Under(ClimbCurse.ShortRow));
            }
            // The next block hidden (a curse).
            nextHidden = new ClimbBox(tray, 46, 42, 56, 74, 10);
            nextHidden.Set(PaperLook ? Design.Hex(0x6b5a48) : Design.Hex(0x2a3140), PaperLook ? Design.Hex(0x2b1a0c) : ClimbSkin.Quiet, 2.5f);
            Fonts.Heavy(Ui.Text(nextHidden, 28, 37, "?", 40, PaperLook ? PaperCream : ClimbSkin.Words, true, .5f, .5f));
            Show(nextHidden, false);
            MakeBig();
            wouldRing = ChainRing();
            chainRing = ChainRing();
            for (int i = 0; i < Slots; i++)
            {
                (worthTag[i], worthBox[i], worthWord[i]) = WorthTag(54, 25, 17);
                worthSaid[i] = 100;
            }
            var would = WorthTag(62, 28, 19);
            wouldTag = would.Item1;
            wouldWord = would.Item3;
            would.Item2.Set(RowCardArt.Chain, Design.Hex(0x4d0a27), 2);
            // Beside the row: the run's cards by name.
            corner = Ui.Rect(tray, 985, 26, 290, 154, Color.clear);
            corner.pickingMode = PickingMode.Ignore;
            cardsWord = Ui.Text(corner, 0, 8, "YOUR MASKS", 13, ClimbSkin.Quiet, true, 0, .5f);
            cardRow = Ui.Rect(corner, 0, 20, 290, SignsHigh, Color.clear);
            cardRow.pickingMode = PickingMode.Ignore;
            // How long the chain is by now, off the stage, over the slow bar. How much harder the next link hits is said once, on
            // its block (2026-12-22).
            chainPlate = Ui.Rect(Root, 1105, 497, 142, 40, Color.clear);
            chainPlate.name = "climb-chain";
            chainPlate.pickingMode = PickingMode.Ignore;
            chainPlate.style.transformOrigin = new TransformOrigin(Length.Percent(100), Length.Percent(100));
            chainPlate.usageHints = UsageHints.DynamicTransform;
            new ClimbBox(chainPlate, 0, 0, 142, 40, 6).Set(Design.Hex(0x0d1118, .88f), RowCardArt.Chain, 1.5f);
            Ui.Text(chainPlate, 16, 20.5f, "CHAIN", 17, Design.Hex(0xff6fae), true, 0, .5f).style.letterSpacing = 1;
            chainCount = Ui.Text(chainPlate, 111, 19.5f, "", 29, Design.Hex(0xff6fae), true, .5f, .5f);
            Fonts.Heavy(chainCount);
            Show(chainPlate, false);
            // The boss's bar, only while a boss stands (StepBossBar places it).
            bossBar = Ui.Rect(Root, 360, 20, 560, 50, Color.clear);
            bossBar.pickingMode = PickingMode.Ignore;
            Show(bossBar, false);
            RefreshSigns();
        }

        ClimbBox ChainRing()
        {
            var ring = new ClimbBox(tray, 0, 0, 10, 10, 15);
            ring.style.display = DisplayStyle.None;
            return ring;
        }

        (VisualElement, ClimbBox, Label) WorthTag(float w, float h, float size)
        {
            var tag = Ui.Rect(tray, 0, 0, w, h, Color.clear);
            tag.pickingMode = PickingMode.Ignore;
            tag.usageHints = UsageHints.DynamicTransform;
            var box = new ClimbBox(tag, 0, 0, w, h, 9);
            var word = Ui.Text(tag, w * .5f, h * .5f - .5f, "", size, PaperLook ? PaperCream : Color.white, true, .5f, .5f);
            Fonts.Heavy(word);
            Show(tag, false);
            return (tag, box, word);
        }

        // The cards' own space beside the row, px high.
        const float SignsHigh = 134;

        /// <summary>His masks and the run's cards by name, laid out again when one was taken. The masks stand on top in full
        /// width with what their blocks are for; the cards under them in one column, then two. With more than six cards there is
        /// room for names only.</summary>
        void RefreshSigns()
        {
            int steps = 0;
            foreach (int k in Run.Worn) steps += Run.Levels[k];
            int now = Run.CardsTaken * 16 + steps;
            if (signsFor == now) return;
            bool first = signsFor < 0;
            signsFor = now;
            cardRow.Clear();
            signs.Clear();
            for (int i = 0; i < RowCards.Count; i++) if (Run.RankOf((RowCard)i) > 0 && !signOrder.Contains(i)) signOrder.Add(i);
            int all = signOrder.Count, at = 0;
            for (int i = 0; i <= (int)ClimbCurse.ShortRow; i++) if (Run.Under((ClimbCurse)i)) all++;
            all += Run.Worn.Count;
            Show(cardsWord, all > 0);
            if (all == 0) return;
            int masks = Run.Worn.Count, others = all - masks, columns = others <= 2 ? 1 : 2;
            bool told = others <= 6;
            const float Full = 26.5f;
            int per = told ? Mathf.CeilToInt(others / (float)columns) : Mathf.Max(5, (all + 1) / 2);
            float wide = 0, step = 0, side = 0, font = 0;
            (VisualElement, ClimbBox, Label, Vector2) Row(string name, Color ink)
            {
                bool mask = told && at < masks;
                wide = mask || told && columns == 1 ? 286 : 144;
                step = mask ? Full : told ? Mathf.Min(Full, (SignsHigh - masks * Full) / per) : Mathf.Min(Full, SignsHigh / per);
                side = Mathf.Min(24, step - 1);
                font = wide > 200 ? 16 : step > 24 ? 14 : step > 17 ? 12.5f : 11;
                int i = told ? at - masks : at;
                var spot = mask ? new Vector2(0, at * Full) : new Vector2(i / per * wide, (told ? masks * Full : 0) + i % per * step);
                var row = Ui.Rect(cardRow, spot.x, spot.y, wide - 4, step - 1, Color.clear);
                at++;
                row.style.transformOrigin = new TransformOrigin(0, Length.Percent(50));
                var back = new ClimbBox(row, -5, 0, wide - 4, step - 1, 4);
                var word = Ui.Text(row, side + 8, (step - 1) * .5f, name, font, ink, true, 0, .5f);
                return (row, back, word, spot + new Vector2(side * .5f, (step - 1) * .5f));
            }
            // The three masks and how many of their blocks to join, always there (2026-12-23, his "I can't distinguish any reason
            // behind blocks", "I don't know what masks do yet"); under the pointer what each does at its level.
            foreach (int k in Run.Worn)
            {
                int with = Run.PartnerOf(k);
                string name = FusedFace.NameOf(k), best = ClimbBook.BestWords(k, with).ToLowerInvariant();
                var (row, _, _, _) = Row(told ? $"{name}: {best}" : name, ClimbSkin.Words);
                new ClimbMask(row, side * .5f, (step - 1) * .5f, side, k);
                string does = "";
                foreach (int of in with >= 0 ? new[] { k, with } : new[] { k })
                    for (int l = 0; l < Run.Levels[k]; l++) does += (does.Length > 0 ? "\n" : "") + ClimbBook.LevelWords[of, l];
                Tooltip.Attach(row, $"{name}  \u00b7  level {Run.Levels[k]}  \u00b7  {best}", does);
            }
            // The round's curses in red, then the cards.
            for (int i = 0; i <= (int)ClimbCurse.ShortRow; i++)
            {
                if (!Run.Under((ClimbCurse)i)) continue;
                var (row, _, _, _) = Row(ClimbBook.CurseNames[i], ClimbSkin.Bad);
                new RowCardArt(row, side * .5f, (step - 1) * .5f, side, (ClimbCurse)i);
                Tooltip.Attach(row, Run.Toll == i ? "The bell" : "Depth " + CurseDepth((ClimbCurse)i), ClimbBook.CurseWords((ClimbCurse)i) + ".");
            }
            foreach (int i in signOrder)
            {
                var card = (RowCard)i;
                int rank = Run.RankOf(card);
                var (row, back, word, spot) = Row(RowCards.Names[i], ClimbSkin.Words);
                new RowCardArt(row, side * .5f, (step - 1) * .5f, side, card);
                Tooltip.Attach(row, RowCards.Names[i], RowCards.Words(card, rank));
                var s = new Sign { Card = card, Root = row, Back = back, Name = word, Said = RowCards.Names[i], Ink = ClimbSkin.Words };
                signs.Add(s);
                if (!first && rank > signRank[i]) FlySign(s, spot + new Vector2(985, 540 + 26 + 20), side);
                signRank[i] = rank;
            }
        }

        /// <summary>A card just taken shows itself over the names beside the row, clear of the road, and drops in among them.</summary>
        void FlySign(Sign s, Vector2 to, float side)
        {
            const float Big = 118;
            var from = new Vector2(1160, 396);
            var fly = new RowCardArt(Root, from.x, from.y, Big, s.Card);
            fly.usageHints = UsageHints.DynamicTransform;
            s.Root.style.opacity = 0;
            Anim.Float(0, 1, .75f, u =>
            {
                // Held a moment, then over in one sweep.
                float go = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, 1, u)), k = Mathf.Lerp(1 + .12f * Mathf.Sin(Mathf.Clamp01(u / .22f) * Mathf.PI), side / Big, go);
                fly.style.translate = new Translate((to.x - from.x) * go, (to.y - from.y) * go - 40 * Mathf.Sin(go * Mathf.PI));
                fly.style.scale = new Scale(new Vector3(k, k, 1));
            }, Ease.Linear).OnComplete(() =>
            {
                fly.RemoveFromHierarchy();
                s.Root.style.opacity = 1;
                s.Light(1.7f);
                Sfx.Once("join", 1.25f);
            });
        }

        /// <summary>The names' light: gold while what the card waits for is there, a gold strip as it acts.</summary>
        void StepSigns(float dt)
        {
            foreach (var s in signs)
            {
                string name = RowCards.Names[(int)s.Card];
                bool lit = false;
                switch (s.Card)
                {
                    case RowCard.FullSet:
                        if (Run.SetSoFar.Count > 0) name = Run.SetSoFar.Count == 1 ? "Full set 1/3" : "Full set 2/3";
                        lit = Run.SetSoFar.Count == 2;
                        break;
                    // Its own name counts: the casts done so far in gold.
                    case RowCard.Ladder:
                        if (Run.LadderAt == 1) name = LadderOne; else if (Run.LadderAt == 2) name = LadderTwo;
                        break;
                    case RowCard.Packed: lit = Run.Row.Count >= Run.Room; break;
                    case RowCard.Loner:
                        for (int i = 0; i < Run.Row.Count && !lit; i += Run.Span(i)) lit = Run.StrongBy(i, Run.Span(i)) == RowCard.Loner;
                        break;
                    case RowCard.Ripen: for (int i = 0; i < Run.Row.Count && !lit; i++) lit = Run.Ripe(i); break;
                    case RowCard.Gold: for (int i = 0; i < Run.Row.Count && !lit; i++) lit = Run.Row[i].Gold; break;
                    case RowCard.Knot: lit = Run.Chain > 0 && Run.KnotsLeft > 0; break;
                    case RowCard.Stitches: case RowCard.Domino: lit = Run.Chain > 0; break;
                }
                if (s.Said != name) s.Name.text = s.Said = name;
                if (s.Hop > 0)
                {
                    s.Hop = Mathf.Max(0, s.Hop - dt * 3.2f);
                    s.Root.style.scale = new Scale(Vector3.one * (1 + .12f * Mathf.Sin(s.Hop * Mathf.PI)));
                }
                bool glows = s.Flash > 0;
                s.Flash = Mathf.Max(0, s.Flash - dt * 1.3f);
                var ink = lit ? ClimbSkin.Gold : ClimbSkin.Words;
                if (!lit) ink.a = .78f;
                if (glows)
                {
                    float f = Mathf.Min(1, s.Flash * 2);
                    var gold = RowCardArt.Shine;
                    s.Back.Set(new Color(gold.r, gold.g, gold.b, .95f * f), Color.clear, 0);
                    ink = Color.Lerp(ink, Design.Hex(0x2b1a0c), f);
                }
                if (s.Ink != ink) s.Name.style.color = s.Ink = ink;
            }
        }
        static readonly string LadderOne = "<color=#f0bf55>One,</color> two, three", LadderTwo = "<color=#f0bf55>One, two,</color> three";

        // Where the piece holding tile `at` stands in the tray now.
        (float left, float right, float top) PieceAt(int first, int n)
        {
            int last = first + n - 1;
            return (139 + Pitch * first + offsetX[first] + lean[first], 139 + Pitch * last + offsetX[last] + lean[last] + 87, 25 + Mathf.Min(liftY[first], 0));
        }

        static void Mark(ClimbBox ring, float left, float right, float top, float alpha, float beat)
        {
            var c = RowCardArt.ChainInk;
            ring.style.display = DisplayStyle.Flex;
            Ui.Place(ring, left - 7, top - 7);
            Ui.Size(ring, right - left + 14, 128);
            ring.Set(Color.clear, new Color(c.r, c.g, c.b, alpha), 4 + 1.6f * beat);
        }

        /// <summary>How many times harder the piece at slot `i` hits, at its foot: every reason in one number.</summary>
        void StepWorth(bool live, int marked, float beat)
        {
            for (int i = 0, k; i < Slots; i += k)
            {
                k = i < Run.Row.Count ? Mathf.Max(1, Run.Span(i)) : 1;
                int says = 100, links = 0;
                // Its hits already say it all (2026-12-23, the first critic: "marks everywhere").
                if (live && !Run.Leaps && i < Run.Row.Count && !Run.Row[i].Big && Run.Row[i].Ice <= 0 && !leadTagged[i])
                {
                    links = Run.LinksOf(i, k);
                    says = Mathf.RoundToInt(100 * ChainTimes(links) * Run.Boost(i, k));
                    // The chain's own steps of a quarter as they are; anything else to one place, and whole from ten on.
                    if (says % 25 != 0 || says >= 1000) says = Mathf.RoundToInt(says * (says >= 1000 ? .01f : .1f)) * (says >= 1000 ? 100 : 10);
                }
                for (int j = i; j < i + k && j < Slots; j++) Show(worthTag[j], j == i && says > 100);
                if (says <= 100) continue;
                var (l, r, t) = PieceAt(i, k);
                if (worthSaid[i] != says)
                {
                    worthSaid[i] = says;
                    worthWord[i].text = Times(says * .01f);
                }
                worthBox[i].Set(links > 0 ? RowCardArt.Chain : RowCardArt.Fill, links > 0 ? Design.Hex(0x4d0a27) : Design.Hex(0x4a2d00), 2);
                worthTag[i].style.translate = new Translate((l + r) * .5f - 27, t + 102);
                worthTag[i].style.scale = new Scale(Vector3.one * (i == marked ? 1.08f + .07f * beat : 1));
            }
        }

        void StepRun(float dt)
        {
            if (corner == null) return;
            bool live = Run.State == Phase.Fighting || Run.State == Phase.Waiting;
            // The marked piece.
            int at = -1;
            for (int i = 0; i < Run.Row.Count && at < 0; i++) if (Run.Row[i].Link && Run.Chain > 0) at = i;
            float beat = .5f + .5f * Mathf.Sin(rowClock * 7);
            int first = 0, size = 0;
            if (live && at >= 0)
            {
                while (first + Run.Span(first) <= at) first += Run.Span(first);
                size = Run.Span(first);
            }
            if (size > 0 && !Unmarked(ClimbLesson.Chain))
            {
                var (l, r, t) = PieceAt(first, size);
                Mark(chainRing, l, r, t, 1, beat);
            }
            else chainRing.style.display = DisplayStyle.None;
            // The pieces that would keep it (they close a gap) say so with their number's colour.
            StepWorth(live, size > 0 ? first : -1, beat);
            // What a click under the pointer would chain.
            int from = -1, n = 0;
            bool would = false;
            if (live && hover >= 0 && hover < Run.Row.Count && slideTime <= 0 && Run.HasChains)
            {
                from = 0;
                while (from + Run.Span(from) <= hover) from += Run.Span(from);
                n = Run.Span(from);
                would = Run.Row[from].Ice <= 0 && Run.Bridges(from, n);
            }
            int leftOf = -1, rightTo = -1;
            if (would)
            {
                leftOf = 0;
                while (leftOf + Run.Span(leftOf) < from) leftOf += Run.Span(leftOf);
                rightTo = from + n + Run.Span(from + n) - 1;
            }
            bool leaning = false;
            for (int i = 0; i < Slots; i++)
            {
                float want = !would ? 0 : i >= leftOf && i < from ? 5 : i >= from + n && i <= rightTo ? -5 : 0;
                float now = slideTime > 0 ? 0 : Mathf.MoveTowards(lean[i], want, dt * 60);
                if (now == lean[i]) continue;
                lean[i] = now;
                leaning = true;
            }
            if (leaning && slideTime <= 0)
                for (int i = 0; i < Run.Row.Count; i++) tiles[i].style.translate = new Translate(offsetX[i] + lean[i], liftY[i]);
            if (would)
            {
                float l = PieceAt(leftOf, 1).left, r = PieceAt(rightTo, 1).right;
                wouldWord.text = Times(ChainTimes(Run.LinksOf(from, n) + 1));
                Mark(wouldRing, l, r, 25, .5f, 0);
                // What the two will be worth together stands over them; what each is worth now stays at its foot.
                Show(wouldTag, !Run.Leaps);
                wouldTag.style.opacity = .9f;
                wouldTag.style.translate = new Translate((l + r) * .5f - 31, -9);
            }
            else { wouldRing.style.display = DisplayStyle.None; Show(wouldTag, false); }
            // Gold and ripe blocks.
            for (int i = 0; i < Run.Row.Count; i++)
            {
                Show(goldDot[i], Run.Row[i].Gold);
                bool ripe = Run.Ripe(i);
                if (ripe && ripeDot[i].style.display == DisplayStyle.None) { bounce[i] = 1; Sfx.Once("tick", 1.4f, .08f); }
                Show(ripeDot[i], ripe);
            }
            bool blind = Run.Under(ClimbCurse.Blind);
            Show(nextHidden, blind);
            Show(nextPiece, !blind);
            Show(nextFace, !blind);
            Show(nextCard, false);
            // The chain's plate: up while a chain waits, a pop a link, gone soon after it ends.
            chainPop = Mathf.Max(0, chainPop - dt * 3.2f);
            if (live && Run.Chain > 0) { chainNow = Run.Chain; chainShown = 1; }
            else chainShown = Mathf.Max(0, chainShown - dt * 2.2f);
            Show(chainPlate, chainShown > 0);
            if (chainShown > 0)
            {
                if (chainSaid != chainNow)
                {
                    chainSaid = chainNow;
                    chainCount.text = chainNow.ToString();
                }
                chainPlate.style.opacity = Mathf.Min(1, chainShown * 1.6f);
                chainPlate.style.scale = new Scale(Vector3.one * (1 + .24f * chainPop * chainPop));
            }
            RefreshSigns();
            StepSigns(dt);
            StepBossBar(dt);
            StepBig(dt);
        }

        // --- The row's events (no monster) ---

        void ReactRow(Effect effect, int amount, Foe foe = null)
        {
            if (effect == Effect.Bumped) { SmallBump(foe, amount); return; }
            if (effect >= Effect.Moved) { ReactLead(effect, amount, foe); return; }
            if (effect >= Effect.BigBlock) { ReactBig(effect, amount, foe); return; }
            switch (effect)
            {
                case Effect.Link:
                {
                    chainPop = 1;
                    // Up a step of the scale a link: a longer chain is heard climbing.
                    Sfx.Play("glint", Mathf.Pow(2, Mathf.Min(amount, 9) * 2 / 12f));
                    Sfx.Once("stamp", 1.3f - .06f * Mathf.Min(amount, 6));
                    var c = MaskAt(castKind);
                    int big = Mathf.Min(amount, 6);
                    RingAt(c.x, c.y, 0xff5c9e, 1.2f + .3f * big, .8f + .15f * big);
                    KickAlong(2 + 1.5f * big, -big);
                    for (int i = 0; i < 4 + 3 * big; i++)
                    {
                        float a = UnityEngine.Random.value * Mathf.PI * 2, speed = UnityEngine.Random.Range(180f, 320f + 60 * big);
                        Star(castX, 82, Mathf.Cos(a) * speed, Mathf.Sin(a) * speed * .7f, UnityEngine.Random.Range(14f, 26f), .45f);
                    }
                    break;
                }
                case Effect.Answer:
                {
                    // Another mask acts on a gold piece: it hops at its own monster and throws, a step higher in sound. Only
                    // the caster has the big face behind it: three of them filled the middle (2026-12-22).
                    castAt = foe;
                    FireMask(amount, 3, CastTarget());
                    var at = MaskAt(amount);
                    RingAt(at.x, at.y, Tints[amount], .8f, .5f);
                    answered++;
                    Sfx.Play(CastSounds(amount).Item1, 1.06f + .14f * Mathf.Min(answered, 3));
                    break;
                }
                case Effect.Echo:
                    FireMask(amount, 1, CastTarget());
                    Pulse(RowCard.Echo, 0xb99cff, amount);
                    Sfx.Once("whoosh", 1.25f);
                    break;
                case Effect.FullSet:
                    foreach (int k in Run.Worn) if (!Run.Broken(k)) FireMask(k, 1, CastTarget());
                    Pulse(RowCard.FullSet, 0xffd35a, castKind);
                    Stamp("FULL SET", Design.Hex(0xffd35a), 58, null, .45f);
                    Sfx.Play("levelup", 1.2f);
                    break;
                case Effect.Domino:
                    Pulse(RowCard.Domino, 0xff5c9e, castKind);
                    RingAt(view.Centre.x, view.Centre.y, 0xff5c9e, 3.4f, .8f);
                    Sfx.Once("quake", 1.3f);
                    break;
                case Effect.Gold:
                    Pulse(RowCard.Gold, 0xffd35a, castKind);
                    Sfx.Play("coin");
                    break;
                case Effect.Refill:
                    Pulse(RowCard.Refill, 0xff5c9e, castKind);
                    Sfx.Once("join", 1.5f);
                    break;
                case Effect.Back:
                    // A block a card dropped at the row's end.
                    Pulse((RowCard)(amount / 16), 0x86e07c, amount % 16);
                    if (Run.Row.Count > 0) { bounce[Run.Row.Count - 1] = 1; if (amount / 16 != (int)RowCard.SecondLife) Flare(139 + Pitch * (Run.Row.Count - 1) + 43, 82, 1); }
                    Sfx.Once("join", 1.3f);
                    break;
            }
        }

        // The card's name beside the row lights up, and its mask rings in the card's colour.
        void Pulse(RowCard card, long color, int kind)
        {
            var at = MaskAt(kind);
            RingAt(at.x, at.y, color, 1.1f, .7f);
            foreach (var s in signs) if (s.Card == card) s.Light(1);
        }

        /// <summary>The cards that made the piece just cast what it was, by name (read before it left the row).</summary>
        void PulseCast(RowCard? strong, bool ripe, int size, int kind)
        {
            if (strong != null) Pulse(strong.Value, 0xffd35a, kind);
            if (ripe) Pulse(RowCard.Ripen, 0xffd35a, kind);
            if (size > 3 && Run.RankOf(RowCard.LongPieces) > 0) Pulse(RowCard.LongPieces, 0xffd35a, kind);
        }

        // The last cast's place on the row and its mask (Play).
        float castX;
        int castKind;

        // --- The boss's bar ---

        Label bossCount;
        float bossSeen = 1, bossWide = 552;

        void StepBossBar(float dt)
        {
            Foe boss = null;
            foreach (var e in Run.Pack) if (e.Boss && e.Hp > 0 && e.Visible) { boss = e; break; }
            bool on = boss != null && Run.State == Phase.Fighting;
            Show(bossBar, on);
            // The test switches stand where the bar goes; their keys go on working.
            foreach (var b in viewButtons) if (b != null) b.style.visibility = on ? Visibility.Hidden : Visibility.Visible;
            foreach (var b in new[] { paperButton, zoomButton }) if (b != null) b.style.visibility = on ? Visibility.Hidden : Visibility.Visible;
            if (!on) { bossId = -1; return; }
            if (bossId != boss.Id)
            {
                bossId = boss.Id;
                bossSeen = 0;
                bossBar.Clear();
                // Seen from above the monsters come out of a gate in the top's middle: the bar hangs in the left corner,
                // on a card like the floor's across from it. In the other views it goes across the top.
                bool side = view is FieldView && !PaperLook;
                bossWide = side ? 384 : 552;
                Ui.Place(bossBar, side ? 24 : 360, side ? 0 : 20);
                if (side)
                {
                    var card = new ClimbStrip(bossBar) { Slant = 0 };
                    Ui.Place(card, 0, -12);
                    Ui.Size(card, 424, 78);
                }
                var name = Ui.Text(bossBar, side ? 16 : 280, side ? 20 : 10, Monster(boss.Source).Name.ToUpperInvariant(), 19, Word(Cream), true, side ? 0 : .5f, .5f);
                Fonts.Title(name);
                name.style.unityTextOutlineWidth = .28f;
                name.style.unityTextOutlineColor = PaperLook ? PaperCream : Color.black;
                float x0 = side ? 16 : 0, y0 = side ? 34 : 24;
                new ClimbBox(bossBar, x0, y0, bossWide + 8, 22, PaperLook ? 8 : 3).Set(PaperLook ? new Color(PaperCream.r, PaperCream.g, PaperCream.b, .92f) : Design.Hex(0x261d2f, .95f), PaperLook ? Tone.Ink : new Color(1, .90f, .74f, .62f), PaperLook ? 2.5f : 1.2f);
                bossFill = Ui.Rect(bossBar, x0 + 4, y0 + 4, bossWide, 14, Design.Hex(0xc8322a), PaperLook ? 5 : 1);
                // The marks no blow takes it past: there its plates shut and it makes its move (MaskClimb.Boss.cs).
                if (Run.Move == BossMove.Call || Run.Leaps)
                    foreach (float x in new[] { 1 / 3f, 2 / 3f }) Ui.Rect(bossBar, x0 + 4 + bossWide * x - 1, y0 + 2, 3, 18, Tone.Ink);
            }
            // It fills as the boss walks in, then follows its health.
            bossSeen = Mathf.MoveTowards(bossSeen, 1, dt * 1.8f);
            // While its plates are shut its bar is theirs.
            bossFill.style.backgroundColor = Design.Hex(boss.Guard > 0 ? 0x43bf99 : 0xc8322a);
            bossFill.style.width = bossWide * Mathf.Clamp01(boss.Hp / (float)Mathf.Max(1, boss.Full)) * Mathf.SmoothStep(0, 1, bossSeen);
        }
    }
}
