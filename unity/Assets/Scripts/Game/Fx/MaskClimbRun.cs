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
    //  - a chain: the marked piece wears a ring and a tag with how much harder it hits, both in the chain's one colour; the
    //    pointer on a block that would join two pieces leans them toward each other with the same tag, faint; the corner
    //    beside the row counts the chain, and each link pops there, on the row and at the mask;
    //  - row cards: small signs in that corner (the words on hover), a dot on gold and ripe blocks;
    //  - the boss's own wide bar at the top.
    // The doors, the spoils and the end of a run are in MaskClimbDoors.cs.
    public sealed partial class MaskClimbScreen
    {
        ClimbBox chainRing, wouldRing;
        VisualElement chainTag, wouldTag, corner, cardRow, bossBar, bossFill;
        Label chainWord, wouldWord, countTimes, countWord, linkWord;
        readonly VisualElement[] goldDot = new VisualElement[Slots], ripeDot = new VisualElement[Slots];
        // The card that makes a piece strong now (Run.StrongBy), on the piece's first block.
        readonly RowCardArt[] strongDot = new RowCardArt[Slots];
        readonly VisualElement[] shut = new VisualElement[Slots - ShortSlots];
        ClimbBox nextHidden;
        readonly float[] lean = new float[Slots];
        readonly ClimbBox[] keepRing = new ClimbBox[Slots / 2];
        readonly List<(RowCard card, VisualElement sign, Label count, ClimbBox back)> signs = new List<(RowCard, VisualElement, Label, ClimbBox)>();
        float chainPop, chainShown, linkAge = 9, linkX;
        int chainNow, signsFor = -1, bossId = -1;

        static string Times(float t) => "×" + t.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        void MakeRunHud()
        {
            for (int i = 0; i < Slots; i++)
            {
                // Gold: a coin in the top corner; ripe: a red dot with a leaf, in the other.
                var g = goldDot[i] = Ui.Rect(tiles[i], 4, 4, 22, 22, Color.clear);
                new ClimbBox(g, 0, 0, 22, 22, 11).Set(Design.Hex(0xf2b51c), Design.Hex(0x6b4300), 2);
                Fonts.Heavy(Ui.Text(g, 11, 11, "2", 13, Design.Hex(0x4a2d00), true, .5f, .5f));
                g.pickingMode = PickingMode.Ignore;
                Show(g, false);
                var r = ripeDot[i] = new RowCardArt(tiles[i], 73, 17, 28, RowCard.Ripen);
                Show(r, false);
                var plate = strongDot[i] = new RowCardArt(tiles[i], 17, 98, 32, RowCard.Loner);
                plate.style.backgroundColor = PaperCream;
                plate.style.borderTopLeftRadius = plate.style.borderTopRightRadius = plate.style.borderBottomLeftRadius = plate.style.borderBottomRightRadius = 9;
                Ui.Border(plate, 2, ClimbSkin.CardLine);
                Show(plate, false);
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
            for (int i = 0; i < keepRing.Length; i++)
            {
                keepRing[i] = new ClimbBox(tray, 0, 0, 10, 10, 13);
                keepRing[i].style.display = DisplayStyle.None;
            }
            MakeBig();
            (wouldRing, wouldTag, wouldWord) = ChainMark();
            (chainRing, chainTag, chainWord) = ChainMark();
            // The corner beside the row: the chain's count, then the run's row cards.
            corner = Ui.Rect(tray, 985, 26, 290, 150, Color.clear);
            corner.pickingMode = PickingMode.Ignore;
            countTimes = Ui.Text(corner, 58, 50, "", 54, RowCardArt.ChainInk, true, .5f, .5f);
            Fonts.Heavy(countTimes);
            countTimes.usageHints = UsageHints.DynamicTransform;
            countWord = Ui.Text(corner, 58, 96, "", 15, RowCardArt.ChainInk, true, .5f, .5f);
            countWord.style.letterSpacing = 1.5f;
            cardRow = Ui.Rect(corner, 116, 0, 170, 150, Color.clear);
            cardRow.pickingMode = PickingMode.Ignore;
            linkWord = Ui.Text(tray, 0, 0, "", 40, RowCardArt.ChainInk, true, .5f, .5f);
            Fonts.Heavy(linkWord);
            linkWord.style.unityTextOutlineWidth = .3f;
            linkWord.style.unityTextOutlineColor = PaperCream;
            linkWord.usageHints = UsageHints.DynamicTransform;
            Show(linkWord, false);
            // The boss's bar: wide, across the top, only while a boss stands.
            bossBar = Ui.Rect(Root, 360, 20, 560, 50, Color.clear);
            bossBar.pickingMode = PickingMode.Ignore;
            Show(bossBar, false);
            RefreshSigns();
        }

        (ClimbBox, VisualElement, Label) ChainMark()
        {
            var ring = new ClimbBox(tray, 0, 0, 10, 10, 15);
            ring.style.display = DisplayStyle.None;
            var tag = Ui.Rect(tray, 0, 0, 62, 28, Color.clear);
            tag.pickingMode = PickingMode.Ignore;
            tag.usageHints = UsageHints.DynamicTransform;
            new ClimbBox(tag, 0, 0, 62, 28, 9).Set(RowCardArt.Chain, Design.Hex(0x4d0a27), 2);
            var word = Ui.Text(tag, 31, 13.5f, "", 19, PaperLook ? PaperCream : Color.white, true, .5f, .5f);
            Fonts.Heavy(word);
            Show(tag, false);
            return (ring, tag, word);
        }

        /// <summary>The run's row cards as small signs, drawn again when one was taken.</summary>
        void RefreshSigns()
        {
            if (signsFor == Run.CardsTaken) return;
            signsFor = Run.CardsTaken;
            cardRow.Clear();
            signs.Clear();
            // Three lines of four fit; more signs go smaller, five or six a line.
            int all = 0, at = 0;
            for (int i = 0; i < RowCards.Count; i++) if (Run.RankOf((RowCard)i) > 0) all++;
            for (int i = 0; i <= (int)ClimbCurse.ShortRow; i++) if (Run.Under((ClimbCurse)i)) all++;
            int wide = all > 20 ? 6 : all > 12 ? 5 : 4;
            float step = wide == 6 ? 28 : wide == 5 ? 33 : 41, side = step - 3;
            // The round's curses first, on a dark plate.
            for (int i = 0; i <= (int)ClimbCurse.ShortRow; i++)
            {
                if (!Run.Under((ClimbCurse)i)) continue;
                var bad = Ui.Rect(cardRow, at % wide * step, at / wide * step, side, side, Color.clear);
                at++;
                bad.pickingMode = PickingMode.Position;
                new ClimbBox(bad, 0, 0, side, side, 8).Set(Design.Hex(0xd9b9a2), Design.Hex(0x7a1f16), 2.6f);
                new RowCardArt(bad, side * .5f, side * .5f, side * .76f, (ClimbCurse)i);
                Tooltip.Attach(bad, Run.Toll == i ? "The bell" : "Depth " + CurseDepth((ClimbCurse)i), ClimbBook.CurseWords((ClimbCurse)i) + ".");
            }
            for (int i = 0; i < RowCards.Count; i++)
            {
                var card = (RowCard)i;
                int rank = Run.RankOf(card);
                if (rank == 0) continue;
                var sign = Ui.Rect(cardRow, at % wide * step, at / wide * step, side, side, Color.clear);
                at++;
                sign.pickingMode = PickingMode.Position;
                var back = new ClimbBox(sign, 0, 0, side, side, 8);
                back.Set(PaperCream, RowCardArt.Rim, rank > 1 ? 2.6f : 1.4f);
                new RowCardArt(sign, side * .5f, side * .5f, side * .76f, card);
                Label count = null;
                if (card == RowCard.FullSet || card == RowCard.Knot || card == RowCard.Ladder)
                {
                    count = Ui.Text(sign, side - 5, side - 5, "", 15, Design.Hex(0x4a2d00), true, .5f, .5f);
                    Fonts.Heavy(count);
                    count.style.unityTextOutlineWidth = .32f;
                    count.style.unityTextOutlineColor = PaperCream;
                }
                Tooltip.Attach(sign, RowCards.Names[i], RowCards.Words(card, rank));
                signs.Add((card, sign, count, back));
            }
        }

        // Where the piece holding tile `at` stands in the tray now.
        (float left, float right, float top) PieceAt(int first, int n)
        {
            int last = first + n - 1;
            return (139 + Pitch * first + offsetX[first] + lean[first], 139 + Pitch * last + offsetX[last] + lean[last] + 87, 25 + Mathf.Min(liftY[first], 0));
        }

        static void Mark(ClimbBox ring, VisualElement tag, float left, float right, float top, float alpha, float beat)
        {
            var c = RowCardArt.ChainInk;
            ring.style.display = DisplayStyle.Flex;
            Ui.Place(ring, left - 7, top - 7);
            Ui.Size(ring, right - left + 14, 128);
            ring.Set(Color.clear, new Color(c.r, c.g, c.b, alpha), 4 + 1.6f * beat);
            Show(tag, true);
            tag.style.opacity = alpha;
            tag.style.translate = new Translate((left + right) * .5f - 31, top + 101);
            tag.style.scale = new Scale(Vector3.one * (1 + .07f * beat));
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
                var (l, r, t) = PieceAt(first, size);
                chainWord.text = Times(ChainTimes(Run.Chain));
                Mark(chainRing, chainTag, l, r, t, 1, beat);
            }
            else { chainRing.style.display = DisplayStyle.None; Show(chainTag, false); }
            // While a chain is up, every other block that would keep it (it closes a gap) wears the ring thin and still.
            int thin = 0;
            for (int i = 0, k; live && Run.Chain > 0 && slideTime <= 0 && i < Run.Row.Count; i += k)
            {
                k = Run.Span(i);
                if (i == first && size > 0 || Run.Row[i].Ice > 0 || Run.LinksOf(i, k) == 0) continue;
                var ring = keepRing[thin++];
                var (l, r, t) = PieceAt(i, k);
                ring.style.display = DisplayStyle.Flex;
                Ui.Place(ring, l - 4, t - 4);
                Ui.Size(ring, r - l + 8, 122);
                ring.Set(Color.clear, RowCardArt.ChainInk, 3);
            }
            for (; thin < keepRing.Length; thin++) keepRing[thin].style.display = DisplayStyle.None;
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
                Mark(wouldRing, wouldTag, l, r, 25, .5f, 0);
                // Over the block it is about, the tag would hide its face: it sits on the seam's foot, faint.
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
            // A piece a card makes strong now carries that card's sign on its first block.
            for (int i = 0; i < Slots; i++) Show(strongDot[i], false);
            for (int i = 0; live && i < Run.Row.Count; i += Run.Span(i))
            {
                var by = Run.StrongBy(i, Run.Span(i));
                if (by == null) continue;
                strongDot[i].Card = by.Value;
                Show(strongDot[i], true);
            }
            bool blind = Run.Under(ClimbCurse.Blind);
            Show(nextHidden, blind);
            Show(nextPiece, !blind);
            Show(nextFace, !blind);
            Show(nextCard, false);
            // The corner's count: up while a chain waits, a pop a link, gone soon after it ends.
            chainPop = Mathf.Max(0, chainPop - dt * 3.2f);
            if (live && Run.Chain > 0) { chainNow = Run.Chain; chainShown = 1; }
            else chainShown = Mathf.Max(0, chainShown - dt * 2.2f);
            Show(countTimes, chainShown > 0);
            Show(countWord, chainShown > 0);
            if (chainShown > 0)
            {
                countTimes.text = Times(ChainTimes(chainNow));
                // Longer numbers smaller, so they stay clear of the signs.
                countTimes.style.fontSize = countTimes.text.Length > 3 ? 42 : 54;
                countWord.text = "CHAIN " + chainNow;
                countTimes.style.opacity = countWord.style.opacity = Mathf.Min(1, chainShown * 1.6f);
                countTimes.style.scale = new Scale(Vector3.one * (1 + .55f * chainPop * chainPop + .03f * Mathf.Min(chainNow, 7)));
                countTimes.style.rotate = new Rotate(-9 * chainPop);
            }
            // The link's own word, rising off the row.
            linkAge += dt;
            Show(linkWord, linkAge < .7f);
            if (linkAge < .7f)
            {
                float u = linkAge / .7f;
                linkWord.style.translate = new Translate(linkX, 2 - 46 * (1 - (1 - u) * (1 - u)));
                linkWord.style.opacity = u < .65f ? 1 : 1 - (u - .65f) / .35f;
                linkWord.style.scale = new Scale(Vector3.one * (u < .12f ? Mathf.Lerp(1.7f, 1, u / .12f) : 1));
            }
            RefreshSigns();
            foreach (var (card, sign, count, back) in signs)
            {
                bool lit = false;
                int rank = Run.RankOf(card);
                switch (card)
                {
                    case RowCard.FullSet: count.text = Run.SetSoFar.Count > 0 ? Run.SetSoFar.Count + "/3" : ""; lit = Run.SetSoFar.Count == 2; break;
                    case RowCard.Ladder: count.text = Run.LadderAt > 0 ? Run.LadderAt + "/3" : ""; lit = Run.LadderAt == 2; break;
                    case RowCard.Packed: lit = Run.Row.Count >= Run.Room; break;
                    case RowCard.Knot: count.text = Run.Chain > 0 ? Run.KnotsLeft.ToString() : ""; lit = Run.Chain > 0 && Run.KnotsLeft > 0; break;
                    case RowCard.Stitches: case RowCard.Domino: lit = Run.Chain > 0; break;
                }
                back.Set(lit ? Design.Hex(0xffd45e) : PaperCream, RowCardArt.Rim, rank > 1 ? 2.6f : 1.4f);
            }
            StepBossBar(dt);
            StepBig(dt);
        }

        // --- The row's events (no monster) ---

        void ReactRow(Effect effect, int amount, Foe foe = null)
        {
            if (effect >= Effect.Moved) { ReactLead(effect, amount, foe); return; }
            if (effect >= Effect.BigBlock) { ReactBig(effect, amount, foe); return; }
            switch (effect)
            {
                case Effect.Link:
                {
                    chainPop = 1;
                    linkAge = 0;
                    linkX = castX;
                    linkWord.text = amount >= 2 ? $"CHAIN {amount}!" : "CHAIN!";
                    linkWord.style.fontSize = 34 + 4 * Mathf.Min(amount, 7);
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

        // The card's sign beside the row hops, and its mask rings in the card's colour.
        void Pulse(RowCard card, long color, int kind)
        {
            var at = MaskAt(kind);
            RingAt(at.x, at.y, color, 1.1f, .7f);
            foreach (var s in signs)
                if (s.card == card)
                {
                    var sign = s.sign;
                    Anim.Float(0, 1, .35f, u => sign.style.scale = new Scale(Vector3.one * (1 + .45f * Mathf.Sin(u * Mathf.PI))), Ease.Linear);
                }
        }

        // The last cast's place on the row and its mask (Play).
        float castX;
        int castKind;

        // --- The boss's bar ---

        Label bossCount;
        float bossSeen = 1;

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
                var name = Ui.Text(bossBar, 280, 10, Monster(boss.Source).Name.ToUpperInvariant(), 19, Word(Cream), true, .5f, .5f);
                Fonts.Title(name);
                name.style.unityTextOutlineWidth = .28f;
                name.style.unityTextOutlineColor = PaperLook ? PaperCream : Color.black;
                new ClimbBox(bossBar, 0, 24, 560, 22, PaperLook ? 8 : 3).Set(PaperLook ? new Color(PaperCream.r, PaperCream.g, PaperCream.b, .92f) : Design.Hex(0x261d2f, .95f), PaperLook ? Tone.Ink : new Color(1, .90f, .74f, .62f), PaperLook ? 2.5f : 1.2f);
                bossFill = Ui.Rect(bossBar, 4, 28, 552, 14, Design.Hex(0xc8322a), PaperLook ? 5 : 1);
                // The Stormcoil calls at two thirds and one third.
                if (Run.Move == BossMove.Call)
                    foreach (float x in new[] { 1 / 3f, 2 / 3f }) Ui.Rect(bossBar, 4 + 552 * x - 1, 26, 3, 18, Tone.Ink);
            }
            // It fills as the boss walks in, then follows its health.
            bossSeen = Mathf.MoveTowards(bossSeen, 1, dt * 1.8f);
            bossFill.style.width = 552 * Mathf.Clamp01(boss.Hp / (float)Mathf.Max(1, boss.Full)) * Mathf.SmoothStep(0, 1, bossSeen);
        }
    }
}
