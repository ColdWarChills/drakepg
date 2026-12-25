using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // The fight's furniture in the paper look (2026-12-20): the row under the fight is a strip of cream paper and each
    // block a cut-paper piece in its mask's own colour and outline with the painted face on a cream window; two or three
    // of a mask side by side are one piece. NEXT, the slow meter, pause, the small test buttons, the upgrade cards
    // and the end screen in the same hand. F5 (the paper look off) puts back the dark bar, piece for piece. Drawing only.
    public sealed partial class MaskClimbScreen
    {
        VisualElement tray, paperStrip, nextFrame, slowBox, slowTrack, pauseOld, pausePaper;
        Label pauseWord;
        Label nextWord;
        VisualElement slowMouse;
        ClimbStrip cornerTag;
        PaperPiece nextPiece;
        ClimbMask nextFace;
        readonly List<VisualElement> wells = new List<VisualElement>();
        readonly PaperPiece[] pieces = new PaperPiece[Slots];
        readonly ClimbMask[] faces = new ClimbMask[Slots];
        ClimbBox pauseBox;
        readonly Label[] slotKeys = new Label[Slots];

        static readonly Color Graphite = new Color(.36f, .34f, .33f);

        /// <summary>The paper pieces of the row, NEXT, the corner and the tray, made next to the dark ones (Hand, Header).</summary>
        void MakePaperHud()
        {
            paperStrip = new PaperStrip(tray);
            paperStrip.SendToBack();
            nextPiece = new PaperPiece(tray, 46, 42, 56, 74, 0);
            nextFace = new ClimbMask(tray, 74, 79, 42, 0);
            draw.BringToFront();
            for (int i = 0; i < Slots; i++)
            {
                var tile = tiles[i];
                pieces[i] = new PaperPiece(tile, 0, 0, 87, 114, 0);
                pieces[i].SendToBack();
                faces[i] = new ClimbMask(tile, 43.5f, 57, 64, 0);
                // Under the gift marks and the length.
                faces[i].PlaceBehind(badge[i]);
                // Its key, small under its place (1 to 9 cast the block there, as a click does).
                var key = slotKeys[i] = Ui.Text(tray, 182.5f + Pitch * i, 164, (i + 1).ToString(), 12, ClimbSkin.Quiet, true, .5f, .5f);
                key.pickingMode = PickingMode.Ignore;
                key.style.opacity = .75f;
            }
            pausePaper = Ui.Rect(Root, 1213, 17, 50, 46, Color.clear);
            pausePaper.name = "climb-pause";
            pauseBox = new ClimbBox(pausePaper, 0, 0, 50, 46, 9);
            Fonts.Title(pauseWord = Ui.Text(pausePaper, 25, 23, "II", 20, Tone.Ink, false, .5f, .5f));
            Click(pausePaper, Pause);
            // The slow meter over the row's tray (made before it), in the strip's bottom right corner.
            slowBox.BringToFront();
        }

        /// <summary>Everything the HUD shows for the look now. Cheap and safe to call again (F5, a new view).</summary>
        void ApplyHud()
        {
            if (paperStrip == null) return;
            // Both looks play with the same pieces (2026-12-22): cut paper on a cream strip, or lit blocks in a dark rack.
            bool on = PaperLook;
            var tone = Tone;
            tray.style.backgroundColor = Color.clear;
            paperStrip.MarkDirtyRepaint();
            foreach (var w in wells) Show(w, false);
            Show(nextCard, false);
            Show(nextFrame, false);
            nextWord.style.color = on ? tone.Ink : ClimbSkin.Quiet;
            draw.style.backgroundColor = on ? new Color(PaperCream.r, PaperCream.g, PaperCream.b, .62f) : new Color(.035f, .025f, .055f, .66f);
            nextFace.OnBlock = !on;
            for (int i = 0; i < Slots; i++)
            {
                Show(cards[i], false);
                tiles[i].style.overflow = Overflow.Visible;
                faces[i].OnBlock = !on;
                Show(slotKeys[i], !on);
                lengths[i].style.color = tone.Ink;
                lengths[i].style.unityTextOutlineColor = PaperCream;
                // The count sits on its own small plate above its piece, clear of the piece's gold rim (2026-12-21).
                lengths[i].style.left = 43.5f;
                lengths[i].style.top = -13;
                lengths[i].style.fontSize = 16;
                lengths[i].style.backgroundColor = new Color(PaperCream.r, PaperCream.g, PaperCream.b, .96f);
                lengths[i].style.paddingLeft = lengths[i].style.paddingRight = 4;
                lengths[i].style.borderTopLeftRadius = lengths[i].style.borderTopRightRadius =
                    lengths[i].style.borderBottomLeftRadius = lengths[i].style.borderBottomRightRadius = on ? 6 : 3;
                Ui.Border(lengths[i], 1.2f, new Color(tone.Ink.r, tone.Ink.g, tone.Ink.b, .55f));
                pieces[i].MarkDirtyRepaint();
                Show(fuses[i], false);
                Show(halos[i], false);
            }
            nextPiece.MarkDirtyRepaint();
            ClimbStar.Paper = on;
            // The corner.
            slowBox.style.backgroundColor = Color.clear;
            slowMouse.style.unityBackgroundImageTintColor = on ? tone.Ink : Muted;
            slowWord.style.color = on ? tone.Ink : ClimbSkin.Quiet;
            slowTrack.style.backgroundColor = on ? new Color(tone.Ink.r, tone.Ink.g, tone.Ink.b, .2f) : Design.Hex(0x1d3236);
            focus.style.backgroundColor = on ? Design.Hex(0x3f78a8) : Design.Hex(0x69dbdf);
            Show(pauseOld, false);
            pauseBox.Set(on ? new Color(PaperCream.r, PaperCream.g, PaperCream.b, .92f) : Design.Hex(0x261d2f, .95f), on ? tone.Ink : new Color(1, .90f, .74f, .42f), on ? 2 : 1.2f);
            pauseWord.style.color = on ? tone.Ink : Cream;
            Show(cornerTag, !on);
            if (cardsWord != null) { cardsWord.style.color = nextWord.style.color; signsFor = Mathf.Min(signsFor, 0); }
            MarkViewButtons();
            MarkPaperButton();
            MarkZoomButton();
            // The row is drawn again in the look on the next Sync.
            shownHover = -99;
        }

        /// <summary>A small switch button (F1 to F6) in the look: cream with a pencil rim, the one on in the climb's accent.</summary>
        void MarkSmall(VisualElement b, bool on)
        {
            var label = b.Q<Label>();
            b.style.backgroundColor = on ? Tone.Accent : new Color(PaperCream.r, PaperCream.g, PaperCream.b, .85f);
            Ui.Border(b, on ? 1.5f : 1, on ? Tone.Ink : new Color(Tone.Ink.r, Tone.Ink.g, Tone.Ink.b, .45f));
            if (label != null) label.style.color = on ? PaperCream : Tone.Ink;
        }

        /// <summary>One block in the look: its group's piece (caps where the group ends), its face, its state.</summary>
        void PaperTile(int i, int first, int n, int kind, bool hot, bool accent, Color band = default)
        {
            var tile = tiles[i];
            tile.style.backgroundColor = Color.clear;
            Ui.Border(tile, 0, Color.clear);
            // State is the rim: its own dark hue at rest, near-black ink under the pointer, thick ink when it would smash or the lesson points at it.
            // A group that turns a charge on its way: a band in the charge's colour round the piece, under an ink edge.
            bool banded = band.a > 0;
            pieces[i].Of = n;
            pieces[i].Set(kind, first == i, i == first + n - 1, Golden(first, n),
                accent ? 5.5f : banded ? 2.5f : hot ? 3.5f : 2, accent || hot || banded, band);
            faces[i].Kind = kind;
        }

        /// <summary>A crumbled block's falling ghost in the look.</summary>
        void PaperGhost(VisualElement ghost, int kind)
        {
            ghost.style.backgroundColor = Color.clear;
            Ui.Border(ghost, 0, Color.clear);
            new PaperPiece(ghost, 0, 0, 87, 114, kind);
            new ClimbMask(ghost, 43.5f, 57, 64, kind) { OnBlock = !PaperLook };
        }

        // --- Overlays (pause, the upgrade cards, the end) ---

        VisualElement Veil(Color dark)
        {
            var c = PaperLook ? new Color(PaperCream.r, PaperCream.g, PaperCream.b, dark.a) : new Color(.028f, .037f, .058f, Mathf.Min(dark.a, .86f));
            return Ui.Rect(Root, 0, 0, 1280, 720, c, blocksClicks: true);
        }

        /// <summary>The dark screens' word colours in the look: cream words in the climb's ink, gold in its accent.</summary>
        Color Word(Color c)
        {
            if (c == Cream) return Tone.Ink;
            if (c == Brass) return Tone.Accent;
            if (c == Muted) return PaperLook ? Color.Lerp(Tone.Ink, Graphite, .45f) : ClimbSkin.Quiet;
            return c;
        }

        VisualElement Button(VisualElement parent, float x, float y, string text, Action action, float w = 200, float h = 56, float size = 22, bool main = true)
        {
            return PaperUi.Button(parent, x, y, text, action, w, h, size, Tone.Accent, Tone.Ink, main || PaperLook);
        }

        /// <summary>An upgrade card in the look: cream, rimmed in the mask's colour.</summary>
        VisualElement PaperCard(VisualElement parent, float x, float y, float w, float h, int kind)
        {
            var card = Ui.Rect(parent, x, y, w, h, Color.clear);
            var box = new ClimbBox(card, 0, 0, w, h, 14);
            var fill = new Color(PaperCream.r, PaperCream.g, PaperCream.b, .97f);
            var line = PaperLook ? PaperPiece.Fill(kind) : Color.Lerp(ClimbSkin.Of(kind), Color.black, .3f);
            box.Set(fill, line, 3);
            card.RegisterCallback<PointerEnterEvent>(_ => box.Set(Color.Lerp(fill, PaperPiece.Fill(kind), .14f), ClimbSkin.Edge(kind), 3.5f));
            card.RegisterCallback<PointerLeaveEvent>(_ => box.Set(fill, line, 3));
            return card;
        }

        /// <summary>Every mask's face picture and piece drawn once, all but invisible, before the fight (Warm).</summary>
        void WarmFaces()
        {
            var hold = Ui.Rect(Root, 0, 600, 87, 114, Color.clear);
            hold.pickingMode = PickingMode.Ignore;
            hold.style.opacity = .004f;
            for (int k = 0; k < Kinds; k++)
            {
                if (MaskPainted(k)) Art.Get(MaskArtKeys[k]);
                for (int end = 0; end < 4; end++) new PaperPiece(hold, 0, 0, 87, 114, k).Set(k, end < 2, end == 0 || end == 3, false, 2);
                new ClimbMask(hold, 43.5f, 57, 64, k);
            }
            Anim.After(.5f, () => hold.RemoveFromHierarchy());
        }

        /// <summary>Ten tiles side by side in the look, for the lineup picture (the editor's driver): every mask once.</summary>
        public static VisualElement PaperLineup(VisualElement parent, float x, float y)
        {
            var strip = Ui.Rect(parent, x, y, 10 * 104 + 40, 160, Color.clear);
            new ClimbBox(strip, 0, 0, 10 * 104 + 40, 160, 6).Set(Design.Hex(0xf1e2c0), new Color(.27f, .15f, .06f, .5f), 1.5f);
            for (int k = 0; k < Kinds; k++)
            {
                var tile = Ui.Rect(strip, 28 + 104 * k, 23, 87, 114, Color.clear);
                new PaperPiece(tile, 0, 0, 87, 114, k);
                new ClimbMask(tile, 43.5f, 57, 64, k) { OnBlock = !PaperLook };
            }
            return strip;
        }
    }

    /// <summary>Paper buttons: cream with an ink rim, or filled in an accent; a darker shade under the pointer.</summary>
    internal static class PaperUi
    {
        public static Color Cream => ClimbSkin.Sheet;

        public static VisualElement Button(VisualElement parent, float cx, float cy, string text, Action action, float w, float h, float size,
            Color accent, Color ink, bool filled = true)
        {
            var b = Ui.Rect(parent, cx - w * .5f, cy - h * .5f, w, h, Color.clear);
            b.pickingMode = PickingMode.Position;
            var box = new ClimbBox(b, 0, 0, w, h, Mathf.Min(12, h * .25f));
            var fill = filled ? accent : new Color(Cream.r, Cream.g, Cream.b, .9f);
            bool paper = ClimbSkin.Paper;
            // Glass: a filled one shines a little at its edge, a plain one has a quiet line; under the pointer both light up.
            Color rest = paper ? ink : filled ? Color.Lerp(accent, Color.white, .35f) : new Color(ink.r, ink.g, ink.b, .34f), lit = paper ? ink : filled ? Color.white : accent;
            Color over = paper ? Color.Lerp(fill, filled ? Color.black : accent, filled ? .18f : .2f) : Color.Lerp(fill, filled ? Color.white : accent, filled ? .22f : .2f);
            box.Set(fill, rest, paper ? 2 : 1.4f);
            var word = Ui.Text(b, w * .5f, h * .5f, text, size, filled ? ClimbSkin.On(accent) : ink, false, .5f, .5f);
            Fonts.Title(word);
            b.RegisterCallback<PointerEnterEvent>(_ => box.Set(over, lit, paper ? 2.5f : 2));
            b.RegisterCallback<PointerLeaveEvent>(_ => box.Set(fill, rest, paper ? 2 : 1.4f));
            b.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                Sfx.Play("click");
                action?.Invoke();
            });
            return b;
        }
    }

    /// <summary>The row's paper: a strip of warmer cream with a deckled top edge and an ink line along it.</summary>
    internal sealed class PaperStrip : VisualElement
    {
        public PaperStrip(VisualElement parent)
        {
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 180);
            parent.Add(this);
            generateVisualContent += Draw;
        }

        static float Edge(float x) => 7 + 2.2f * Mathf.Sin(x * .021f) + 1.3f * Mathf.Sin(x * .067f + 1.3f) + .7f * Mathf.Sin(x * .19f + .4f);

        /// <summary>The row's strip (2026-12-22): the ground falls away under the fight, and a strip of dark card lies there with
        /// nine places cut into it, so the blocks stand in their holes.</summary>
        static void Rack(MeshGenerationContext ctx)
        {
            ClimbRack.Fall(ctx, -46, 90, 184);
            ClimbRack.Sheet(ctx, new Rect(130, 17, 9 * 93 + 10, 130), 7);
            for (int i = 0; i < 9; i++) ClimbRack.Hole(ctx, new Rect(139 + 93 * i, 25, 87, 114), 4);
            ClimbRack.Sheet(ctx, new Rect(39, 35, 70, 88), 6);
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (!ClimbSkin.Paper) { Rack(ctx); return; }
            var p = ctx.painter2D;
            p.fillColor = Design.Hex(0xf0dfba);
            p.BeginPath();
            p.MoveTo(new Vector2(-4, Edge(-4)));
            for (float x = 8; x <= 1288; x += 12) p.LineTo(new Vector2(x, Edge(x)));
            p.LineTo(new Vector2(1288, 184));
            p.LineTo(new Vector2(-4, 184));
            p.ClosePath();
            p.Fill();
            p.strokeColor = new Color(.27f, .15f, .06f, .55f);
            p.lineWidth = 1.6f;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(-4, Edge(-4)));
            for (float x = 8; x <= 1288; x += 12) p.LineTo(new Vector2(x, Edge(x)));
            p.Stroke();
            // A pencil rule under the row, where the draw line runs.
            p.strokeColor = new Color(.36f, .34f, .33f, .3f);
            p.lineWidth = 1;
            p.BeginPath();
            p.MoveTo(new Vector2(136, 152.5f));
            p.LineTo(new Vector2(138 + 9 * 93 - 4, 152.5f));
            p.Stroke();
        }
    }

    /// <summary>
    /// A block as cut paper: the mask's own colour cut in its own outline (Ranger an arrow foot, Fire flames, Necro an
    /// arch, Thorn thorns, Storm a slant, Frost a crystal, Stone a chipped block, Shell a scalloped shell, Ram two horns,
    /// Fang teeth), an ink edge, and a cream window of the same outline for the face. A side that joins the next block of
    /// the same mask has no cap: the paper runs on under the gap, so a pair or triple is one piece. Redrawn only on change.
    /// </summary>
    internal sealed class PaperPiece : VisualElement
    {
        // Per mask id: a strong colour on cream, close pairs set apart by value as well as hue (Fire bright red / Ram dark
        // rust, Ranger mid blue / Frost pale ice, Thorn bright leaf / Shell deep teal, Stone warm grey / Fang dark slate).
        public static readonly long[] Fills = { 0x2f86c8, 0xdc3b2a, 0x7444b8, 0x6cb236, 0xf2c12e, 0xbfe4f5, 0xa69a88, 0x146f60, 0x8a3619, 0x39434f };
        public static Color Fill(int k) => Design.Hex(Fills[Mathf.Clamp(k, 0, Fills.Length - 1)]);
        public static Color Rim(int k) => Color.Lerp(Fill(k), InkBrown, k == 5 || k == 4 || k == 6 ? .72f : .55f);
        static readonly Color InkBrown = Design.Hex(0x2b1a0c), Window = Design.Hex(0xfbf3df), Gold = Design.Hex(0xd99a12);
        const float Bleed = 4.5f;

        int kind;
        bool capL = true, capR = true, best, ink;
        static readonly Color StateInk = Design.Hex(0x170d05), BestGold = Design.Hex(0xf2b51c), BestInk = Design.Hex(0x6b4300);
        float rim = 2;
        // A charge's colour round the whole piece (clear: none), in place of the best-size gold while it shows.
        Color band;
        const float BandWidth = 9;
        readonly List<Vector2> top = new List<Vector2>(), right = new List<Vector2>(), bottom = new List<Vector2>(), left = new List<Vector2>();

        public PaperPiece(VisualElement parent, float x, float y, float w, float h, int type)
        {
            kind = type;
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, x, y);
            Ui.Size(this, w, h);
            parent.Add(this);
            generateVisualContent += Draw;
        }

        public int Kind
        {
            get => kind;
            set { if (kind != value) { kind = value; MarkDirtyRepaint(); } }
        }

        int of = 3;
        /// <summary>How many are joined to one block here: two and three have pictures of their own.</summary>
        public int Of { set { if (of != value) { of = value; MarkDirtyRepaint(); } } }
        /// <summary>They lie side by side without the row's gap between them.</summary>
        public bool Close;

        public void Set(int type, bool leftCap, bool rightCap, bool atBest, float rimWidth, bool inked = false, Color bandColor = default)
        {
            if (type == kind && leftCap == capL && rightCap == capR && atBest == best && rimWidth == rim && inked == ink &&
                bandColor == band) return;
            kind = type; capL = leftCap; capR = rightCap; best = atBest; rim = rimWidth; ink = inked; band = bandColor;
            MarkDirtyRepaint();
        }

        static void Arc(List<Vector2> l, float cx, float cy, float r, float a0, float a1, int n)
        {
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                l.Add(new Vector2(cx + r * Mathf.Cos(a), cy + r * Mathf.Sin(a)));
            }
        }

        /// <summary>The outline in a 100-wide box H tall (y down): top left to right, the right side down, the bottom
        /// right to left, the left side up. An open side runs past the box by the bleed.</summary>
        void Outline(int k, bool cl, bool cr, float H)
        {
            top.Clear(); right.Clear(); bottom.Clear(); left.Clear();
            float L = cl ? 0 : -Bleed, R = cr ? 100 : 100 + Bleed;
            switch (k)
            {
                case Bow:
                    top.Add(new Vector2(L, 0)); top.Add(new Vector2(R, 0));
                    bottom.Add(new Vector2(R, H - 34)); bottom.Add(new Vector2(50, H)); bottom.Add(new Vector2(L, H - 34));
                    break;
                case Fire:
                    foreach (var (x, y) in new[] { (L, 34f), (12f, 46f), (19f, 6f), (36f, 34f), (50f, 0f), (64f, 34f), (81f, 6f), (88f, 46f), (R, 34f) })
                        top.Add(new Vector2(x, y));
                    bottom.Add(new Vector2(R, H)); bottom.Add(new Vector2(L, H));
                    break;
                case Thorn:
                {
                    float xl = cl ? 13 : L, xr = cr ? 87 : R;
                    foreach (var (x, y) in new[] { (xl, 12f), (40f, 12f), (50f, 0f), (60f, 12f), (xr, 12f) }) top.Add(new Vector2(x, y));
                    if (cr) foreach (var y in new[] { 30f, 66f, 102f })
                        { right.Add(new Vector2(87, y)); right.Add(new Vector2(100, y - 10)); right.Add(new Vector2(87, y + 13)); }
                    foreach (var (x, y) in new[] { (xr, H - 12), (60f, H - 12), (50f, H), (40f, H - 12), (xl, H - 12) }) bottom.Add(new Vector2(x, y));
                    if (cl) foreach (var y in new[] { 102f, 66f, 30f })
                        { left.Add(new Vector2(13, y + 13)); left.Add(new Vector2(0, y - 10)); left.Add(new Vector2(13, y)); }
                    break;
                }
                case Storm:
                    top.Add(new Vector2(L, 0));
                    if (cr) { top.Add(new Vector2(66, 0)); top.Add(new Vector2(100, 38)); } else top.Add(new Vector2(R, 0));
                    bottom.Add(new Vector2(R, H));
                    if (cl) { bottom.Add(new Vector2(34, H)); bottom.Add(new Vector2(0, H - 38)); } else bottom.Add(new Vector2(L, H));
                    break;
                case Frost:
                    top.Add(new Vector2(L, 30)); top.Add(new Vector2(50, 0)); top.Add(new Vector2(R, 30));
                    bottom.Add(new Vector2(R, H - 30)); bottom.Add(new Vector2(50, H)); bottom.Add(new Vector2(L, H - 30));
                    break;
                case Stone:
                {
                    const float c = 20;
                    if (cl) { top.Add(new Vector2(0, c)); top.Add(new Vector2(c, 0)); } else top.Add(new Vector2(L, 0));
                    if (cr) { top.Add(new Vector2(100 - c, 0)); top.Add(new Vector2(100, c)); } else top.Add(new Vector2(R, 0));
                    if (cr) { bottom.Add(new Vector2(100, H - c)); bottom.Add(new Vector2(100 - c, H)); } else bottom.Add(new Vector2(R, H));
                    if (cl) { bottom.Add(new Vector2(c, H)); bottom.Add(new Vector2(0, H - c)); } else bottom.Add(new Vector2(L, H));
                    break;
                }
                case Shell:
                {
                    const float r = 40, s = 100 / 6f;
                    if (cl) Arc(top, r, r, r, 180, 270, 8); else top.Add(new Vector2(L, 0));
                    if (cr) Arc(top, 100 - r, r, r, 270, 360, 8); else top.Add(new Vector2(R, 0));
                    bottom.Add(new Vector2(R, H - 16));
                    for (int i = 2; i >= 0; i--) Arc(bottom, s * (2 * i + 1), H - 16, s, 0, 180, 8);
                    bottom.Add(new Vector2(L, H - 16));
                    break;
                }
                case Ram:
                    top.Add(new Vector2(L, 30));
                    Arc(top, 20, 30, 20, 180, 360, 10);
                    top.Add(new Vector2(50, 40));
                    Arc(top, 80, 30, 20, 180, 360, 10);
                    top.Add(new Vector2(R, 30));
                    bottom.Add(new Vector2(R, H)); bottom.Add(new Vector2(L, H));
                    break;
                case Fang:
                    top.Add(new Vector2(L, 0)); top.Add(new Vector2(R, 0));
                    bottom.Add(new Vector2(R, H - 22));
                    for (int i = 0; i < 4; i++)
                    {
                        float x0 = 100 - 25 * i;
                        bottom.Add(new Vector2(x0 - 12.5f, H));
                        bottom.Add(new Vector2(x0 - 25, H - 22));
                    }
                    bottom[bottom.Count - 1] = new Vector2(L, H - 22);
                    break;
                default: // Necromancer: an arch.
                    top.Add(new Vector2(L, 50));
                    Arc(top, 50, 50, 50, 180, 360, 18);
                    top.Add(new Vector2(R, 50));
                    bottom.Add(new Vector2(R, H)); bottom.Add(new Vector2(L, H));
                    break;
            }
        }

        // --- The painted block (2026-12-25): a dark frame, in it hard rays and the mask's inked face; two or three are one long block ---

        /// <summary>Each mask's block picture (scripts/climb_paperblocks.py).</summary>
        public static string Key(int k) => "ui_" + MaskClimbScreen.MaskArtKeys[Mathf.Clamp(k, 0, Fills.Length - 1)].Replace("climb_mask_", "block_");
        public static bool Painted(int k) => !ClimbSkin.Paper && Art.Has(Key(k));
        /// <summary>The picture of a block that is closed on these sides; that of two masks in one is the box of the one whose
        /// blocks they are, bare, and their face is laid into it (Two).</summary>
        public static string Key(int k, bool left, bool right, bool bare = false, int of = 3)
        {
            string key = Key(k) + (bare ? "_bare" : ""), end = left ? right ? "" : "_l" : right ? "_r" : "_m";
            if (of == 2 && Art.Has(key + end + "2")) return key + end + "2";
            return Art.Has(key + end) ? key + end : key;
        }
        // The mask that rides along on this one: the fight's own pair, or the one it was told (the city's square).
        int guest = -1;
        public int Guest { set { guest = value; MarkDirtyRepaint(); } }
        Sprite Pair => FusedFace.Of(kind, guest >= 0 ? guest : FusedFace.Is(kind) ? FusedFace.Guest : -1);
        // One closed, the three of three joined (open to the right, to both sides, to the left), the halves of two, and the round one.
        static readonly string[] Ends = { "", "_l", "_m", "_r", "_l2", "_r2", "_round" };
        public static IEnumerable<string> Keys(int k)
        {
            foreach (var e in Ends) if (Art.Has(Key(k) + e)) yield return Key(k) + e;
            if (FusedFace.Is(k)) foreach (var key in BareKeys(k)) yield return key;
        }
        /// <summary>The same boxes without the face, for two masks in one.</summary>
        public static IEnumerable<string> BareKeys(int k) { foreach (var e in Ends) if (Art.Has(Key(k) + "_bare" + e)) yield return Key(k) + "_bare" + e; }

        // The face of two masks in one in the middle of its box, with a soft dark copy under it as the painted ones have.
        static void Two(MeshGenerationContext ctx, Sprite face, float w, float h, float u, float shade)
        {
            float k = Mathf.Min(72 * u / face.rect.width, 84 * u / face.rect.height), x = face.rect.width * k * .5f, y = face.rect.height * k * .5f;
            for (int i = 0; i < 2; i++)
            {
                var mid = new Vector2(w * .5f, h * .5f + (i == 0 ? 3.6f : 1) * u);
                var ink = i == 0 ? new Color(0, 0, 0, .34f) : new Color(shade, shade, shade, 1);
                var mesh = ctx.Allocate(4, 6, face.texture);
                var region = mesh.uvRegion;
                void Put(float sx, float sy) => mesh.SetNextVertex(new Vertex { position = new Vector3(mid.x + sx * x, mid.y + sy * y, Vertex.nearZ),
                    uv = region.min + Vector2.Scale(new Vector2(.5f + sx * .5f, .5f - sy * .5f), region.size), tint = ink });
                Put(-1, -1); Put(1, -1); Put(1, 1); Put(-1, 1);
                foreach (int v in new[] { 0, 1, 2, 0, 2, 3 }) mesh.SetNextIndex((ushort)v);
            }
        }

        static readonly Vector2[] cut = new Vector2[8];

        void Lit(MeshGenerationContext ctx)
        {
            float w = contentRect.width, h = contentRect.height, u = w / 87f, c = 5 * u, b = 4 * u;
            int n = 0;
            if (capL) { cut[n++] = new Vector2(0, c); cut[n++] = new Vector2(c, 0); } else cut[n++] = new Vector2(-b, 0);
            if (capR) { cut[n++] = new Vector2(w - c, 0); cut[n++] = new Vector2(w, c); } else cut[n++] = new Vector2(w + b, 0);
            if (capR) { cut[n++] = new Vector2(w, h - c); cut[n++] = new Vector2(w - c, h); } else cut[n++] = new Vector2(w + b, h);
            if (capL) { cut[n++] = new Vector2(c, h); cut[n++] = new Vector2(0, h - c); } else cut[n++] = new Vector2(-b, h);
            var p = ctx.painter2D;
            p.lineJoin = LineJoin.Miter;
            p.lineCap = LineCap.Butt;
            // Its edge, `i` px in from the outside; an open side has none.
            void Edge(Color colour, float width, float i)
            {
                p.strokeColor = colour;
                p.lineWidth = width * u;
                i *= u;
                float l = capL ? i : -b, r = capR ? w - i : w + b, t = i, f = h - i, d = c - i * .42f;
                p.BeginPath();
                if (capL && capR)
                {
                    p.MoveTo(new Vector2(l + d, t)); p.LineTo(new Vector2(r - d, t)); p.LineTo(new Vector2(r, t + d)); p.LineTo(new Vector2(r, f - d));
                    p.LineTo(new Vector2(r - d, f)); p.LineTo(new Vector2(l + d, f)); p.LineTo(new Vector2(l, f - d)); p.LineTo(new Vector2(l, t + d));
                    p.ClosePath();
                }
                else if (capL)
                {
                    p.MoveTo(new Vector2(r, t)); p.LineTo(new Vector2(l + d, t)); p.LineTo(new Vector2(l, t + d)); p.LineTo(new Vector2(l, f - d));
                    p.LineTo(new Vector2(l + d, f)); p.LineTo(new Vector2(r, f));
                }
                else if (capR)
                {
                    p.MoveTo(new Vector2(l, t)); p.LineTo(new Vector2(r - d, t)); p.LineTo(new Vector2(r, t + d)); p.LineTo(new Vector2(r, f - d));
                    p.LineTo(new Vector2(r - d, f)); p.LineTo(new Vector2(l, f));
                }
                else { p.MoveTo(new Vector2(l, t)); p.LineTo(new Vector2(r, t)); p.MoveTo(new Vector2(l, f)); p.LineTo(new Vector2(r, f)); }
                p.Stroke();
            }
            bool lit = ink || rim > 3, smash = ink && rim > 5;
            var line = band.a > 0 ? band : best || smash ? BestGold : new Color(1, .97f, .86f);
            // Light round a piece that is ready: soft steps outward, no hard ring.
            if (band.a > 0 || best || smash)
                for (int i = 0; i < 4; i++) Edge(new Color(line.r, line.g, line.b, .13f), 5 + 4 * i, -1);
            // The thickness of the pile under it.
            p.fillColor = RoadBody.Ink;
            p.BeginPath();
            // At an open side it keeps back behind its own picture and comes out only under it: its soft edge drew a dark line on the next block's.
            float own_ = b - 1.5f, low = h + .3f;
            if (capL) { p.MoveTo(new Vector2(0, c + 3.2f * u)); p.LineTo(new Vector2(c, 3.2f * u)); } else p.MoveTo(new Vector2(-own_, 3.2f * u));
            if (capR) { p.LineTo(new Vector2(w - c, 3.2f * u)); p.LineTo(new Vector2(w, c + 3.2f * u)); p.LineTo(new Vector2(w, h - c + 3.2f * u)); p.LineTo(new Vector2(w - c, h + 3.2f * u)); }
            else { p.LineTo(new Vector2(w + own_, 3.2f * u)); p.LineTo(new Vector2(w + own_, low)); p.LineTo(new Vector2(w + b, low)); p.LineTo(new Vector2(w + b, h + 3.2f * u)); }
            if (capL) { p.LineTo(new Vector2(c, h + 3.2f * u)); p.LineTo(new Vector2(0, h - c + 3.2f * u)); }
            else { p.LineTo(new Vector2(-b, h + 3.2f * u)); p.LineTo(new Vector2(-b, low)); p.LineTo(new Vector2(-own_, low)); }
            p.ClosePath();
            p.Fill();
            var two = Pair;
            if (two != null && !Art.Has(Key(kind) + "_bare")) two = null;
            var art = Art.Get(Key(kind, capL, capR, two != null, of));
            // Without a gap between them each takes half of the row's gap into its picture where it runs on, so that rays and frame go on there.
            float half = Close ? 3 / 87f : 0, from0 = capL ? 0 : -half, to1 = capR ? 1 : 1 + half;
            if (art != null)
            {
                var tex = art.texture;
                var from = art.textureRect;
                float shade = lit || best || band.a > 0 ? 1 : .95f;
                var mesh = ctx.Allocate(n + 1, n * 3, tex);
                var region = mesh.uvRegion;
                void Put(Vector2 v)
                {
                    // Drawn a little inside its edges, so an open side runs on without a line.
                    float x = .5f + (Mathf.LerpUnclamped(from0, to1, v.x / w) - .5f) * .91f, y = .5f + (.5f - v.y / h) * .95f;
                    var uv = new Vector2((from.x + x * from.width) / tex.width, (from.y + y * from.height) / tex.height);
                    mesh.SetNextVertex(new Vertex { position = new Vector3(v.x, v.y, Vertex.nearZ), uv = region.min + Vector2.Scale(uv, region.size),
                        tint = new Color(shade, shade, shade, 1) });
                }
                Put(new Vector2(w * .5f, h * .5f));
                for (int i = 0; i < n; i++) Put(cut[i]);
                for (int i = 0; i < n; i++) { mesh.SetNextIndex(0); mesh.SetNextIndex((ushort)(1 + i)); mesh.SetNextIndex((ushort)(1 + (i + 1) % n)); }
                if (two != null) Two(ctx, two, w, h, u, shade);
            }
            else ClimbSkin.Shade(ctx, cut, n, Color.Lerp(Fill(kind), Color.white, lit ? .25f : .12f), Color.Lerp(Fill(kind), Color.black, .55f), 0, h);
            // Its frame is in its picture. Pointed at, all of the bright edge in it lights up; gold when it is worth most.
            if (lit || best || band.a > 0) Bright(ctx, line, w, h, u);
        }

        // A broad band on the coloured edge of its picture, with that one's round corners, between the ink outside and the ink inside.
        void Bright(MeshGenerationContext ctx, Color c, float w, float h, float u)
        {
            var p = ctx.painter2D;
            float i = 4.4f * u, r = 6.6f * u, l = capL ? i : -3.2f * u, e = capR ? w - i : w + 3.2f * u, f = h - i;
            p.strokeColor = c;
            p.lineWidth = 3.4f * u;
            p.lineCap = LineCap.Butt;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            if (capL)
            {
                p.MoveTo(new Vector2(e - (capR ? r : 0), f));
                p.LineTo(new Vector2(l + r, f));
                p.ArcTo(new Vector2(l, f), new Vector2(l, f - r), r);
                p.LineTo(new Vector2(l, i + r));
                p.ArcTo(new Vector2(l, i), new Vector2(l + r, i), r);
            }
            else p.MoveTo(new Vector2(l, i));
            p.LineTo(new Vector2(e - (capR ? r : 0), i));
            if (capR)
            {
                p.ArcTo(new Vector2(e, i), new Vector2(e, i + r), r);
                p.LineTo(new Vector2(e, f - r));
                p.ArcTo(new Vector2(e, f), new Vector2(e - r, f), r);
                if (!capL) p.LineTo(new Vector2(l, f));
            }
            else if (!capL) { p.MoveTo(new Vector2(l, f)); p.LineTo(new Vector2(e, f)); }
            if (capL && capR) p.ClosePath();
            p.Stroke();
        }

        void Draw(MeshGenerationContext ctx)
        {
            var box = contentRect;
            if (box.width <= 0) return;
            if (!ClimbSkin.Paper) { Lit(ctx); return; }
            var p = ctx.painter2D;
            float k = box.width / 100, H = box.height / k;
            Vector2 P(Vector2 v) => v * k;
            Outline(kind, capL, capR, H);
            // The paper.
            p.fillColor = Fill(kind);
            p.BeginPath();
            p.MoveTo(P(top[0]));
            for (int i = 1; i < top.Count; i++) p.LineTo(P(top[i]));
            foreach (var v in right) p.LineTo(P(v));
            foreach (var v in bottom) p.LineTo(P(v));
            foreach (var v in left) p.LineTo(P(v));
            p.ClosePath();
            p.Fill();
            // Its edge: top and bottom always, a side only where the piece ends.
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            void Run(List<Vector2> a, Vector2? from, Vector2? to)
            {
                p.BeginPath();
                if (from.HasValue) p.MoveTo(P(from.Value)); else p.MoveTo(P(a[0]));
                for (int i = from.HasValue ? 0 : 1; i < a.Count; i++) p.LineTo(P(a[i]));
                if (to.HasValue) p.LineTo(P(to.Value));
                p.Stroke();
            }
            void Edge()
            {
                Run(top, null, null);
                Run(bottom, null, null);
                if (capR) Run(right, top[top.Count - 1], bottom[0]);
                if (capL) Run(left, bottom[bottom.Count - 1], top[0]);
            }
            // A group at its mask's best size (2026-12-21): a thick gold rim round the whole piece, under the state ink,
            // so it is plain from across the screen and stays through hover and smash.
            // 2026-12-21: narrower (4 px past the edge), so it clears the count above the piece and the draw line under it.
            // A charge on its way that this group turns: the band is in the charge's own colour instead (2026-12-21).
            if (band.a > 0)
            {
                p.strokeColor = band;
                p.lineWidth = BandWidth;
                Edge();
            }
            else if (best)
            {
                p.strokeColor = BestGold;
                p.lineWidth = rim + 6;
                Edge();
            }
            p.strokeColor = ink ? StateInk : best ? BestInk : Rim(kind);
            p.lineWidth = rim;
            Edge();
            // The window for the face: the same outline, smaller, in cream.
            Outline(kind, true, true, H);
            var c = new Vector2(50, H * .5f);
            const float sx = .7f, sy = .64f;
            Vector2 W(Vector2 v) => P(c + new Vector2((v.x - c.x) * sx, (v.y - c.y) * sy));
            p.BeginPath();
            p.MoveTo(W(top[0]));
            for (int i = 1; i < top.Count; i++) p.LineTo(W(top[i]));
            foreach (var v in right) p.LineTo(W(v));
            foreach (var v in bottom) p.LineTo(W(v));
            foreach (var v in left) p.LineTo(W(v));
            p.ClosePath();
            p.fillColor = Window;
            p.Fill();
            // A group at its mask's best size: a gold line round each window.
            p.strokeColor = best ? Gold : new Color(Rim(kind).r, Rim(kind).g, Rim(kind).b, .5f);
            p.lineWidth = best ? 2.6f : 1.2f;
            p.Stroke();
        }
    }
}
