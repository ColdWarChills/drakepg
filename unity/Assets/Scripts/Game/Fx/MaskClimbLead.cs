using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // The leader on the screen (2026-12-22, rules in MaskClimb.Lead.cs). A plate by the row carries the mask that leads,
    // crowned, its way's name and what it holds now (moves left, the beat, the mask whose blocks fall next). On the row
    // itself each way draws only its own thing:
    //  - Fuse: under the pointer the fuse and what each piece on it will be worth; lit, a spark runs along it;
    //  - Garden: a sprout in a filling ring at the end of the piece that grows next;
    //  - Loose row: a block under the pointer can be picked up; a bright bar shows where it will go;
    //  - Deep freeze: ice on what was cast, with the time it has left;
    //  - Shield wall: a shield on the three that stands guard;
    //  - Drumbeat: the mask cast last goes dim: it would break the beat;
    //  - Pack hunt: an arc over each gap a cast reaches across;
    //  - Harvest and Stand fast: the block flies from the monster into the row.
    public sealed partial class MaskClimbScreen
    {
        sealed class LeadMarks : VisualElement
        {
            public LeadMarks(VisualElement parent, System.Action<Painter2D> draw)
            {
                pickingMode = PickingMode.Ignore;
                Ui.Place(this, 0, 0);
                Ui.Size(this, 1280, 180);
                parent.Add(this);
                generateVisualContent += ctx => draw(ctx.painter2D);
            }
        }

        static readonly Color SparkHot = Design.Hex(0xfff2b0), SparkWarm = Design.Hex(0xff8a2a), Leaf = Design.Hex(0x8fdc5a), Guarding = Design.Hex(0x45d1b4),
            Hunting = Design.Hex(0xffd35a), Moving = Design.Hex(0x7fd6ff);

        readonly List<int> reach = new List<int>();
        LeadMarks leadMarks, sproutMark;
        bool sproutDrawn;
        VisualElement leadPlate, leadIntro;
        Label leadState;
        ClimbMask leadGift;
        readonly ClimbBox[] leadPips = new ClimbBox[MovesMax];
        ClimbBox beatTrack, beatFill;
        readonly VisualElement[] leadTags = new VisualElement[Slots];
        readonly Label[] leadTagWords = new Label[Slots];
        float leadPop, leadAge;
        bool leadShown, marksDrawn;

        // Storm's drag: the slot picked up (-1 none), where the pointer went down, and whether it moved far enough to be a drag.
        int dragFrom = -1, dragTo = -1, dragCount;
        Vector2 dragStart, dragAt;
        bool dragging;
        VisualElement dragGhost;
        PaperPiece dragPiece;
        ClimbMask dragFace;

        void MakeLead()
        {
            int lead = Run.Setup?.Lead ?? -1;
            if (lead < 0 || Run.Leaps) sproutMark = new LeadMarks(tray, DrawSprout);
            if (lead < 0) return;
            var tagLine = lead == Frost ? Design.Hex(0x8fd4ff) : SparkWarm;
            var tagInk = lead == Frost ? Design.Hex(0xe6f6ff) : SparkHot;
            leadMarks = new LeadMarks(tray, DrawLead);
            for (int i = 0; i < Slots; i++)
            {
                var tag = leadTags[i] = Ui.Rect(tray, 0, 0, 50, 24, Color.clear);
                tag.pickingMode = PickingMode.Ignore;
                tag.usageHints = UsageHints.DynamicTransform;
                new ClimbBox(tag, 0, 0, 50, 24, 5).Set(lead == Frost ? Design.Hex(0x0a1822, .92f) : Design.Hex(0x1b0f08, .92f), tagLine, 1.5f);
                Fonts.Heavy(leadTagWords[i] = Ui.Text(tag, 25, 11.5f, "", 16, tagInk, true, .5f, .5f));
                Show(tag, false);
            }
            // The plate, over the row's left end.
            leadPlate = Ui.Rect(Root, 14, 474, 214, 58, Color.clear);
            leadPlate.name = "climb-lead";
            leadPlate.pickingMode = PickingMode.Position;
            leadPlate.style.transformOrigin = new TransformOrigin(0, Length.Percent(100));
            new ClimbBox(leadPlate, 0, 0, 214, 58, 6).Set(Design.Hex(0x0d1118, .88f), Color.Lerp(Design.Hex(Tints[lead]), Color.black, .25f), 1.5f);
            new ClimbMask(leadPlate, 32, 32, 46, lead);
            new CrownMark(leadPlate, 32, 7, 26);
            Fonts.Title(Ui.Text(leadPlate, 64, 19, ClimbLeads.Names[lead], 19, Design.Hex(0xf6ecd8), false, 0, .5f));
            leadState = Ui.Text(leadPlate, 64, 41, "", 14, Color.Lerp(Design.Hex(Tints[lead]), Color.white, .35f), true, 0, .5f);
            Tooltip.Attach(leadPlate, () => (ClimbLeads.Names[lead], ClimbLeads.Words(lead, Run.PieceCap)));
            if (lead == Storm)
                for (int i = 0; i < MovesMax; i++) leadPips[i] = new ClimbBox(leadPlate, 64 + i * 20, 35, 14, 14, 7);
            if (lead == Ram)
            {
                beatTrack = new ClimbBox(leadPlate, 126, 38, 76, 6, 3);
                beatTrack.Set(Design.Hex(0xffffff, .14f), Color.clear, 0);
                beatFill = new ClimbBox(leadPlate, 126, 38, 76, 6, 3);
                beatFill.Set(Design.Hex(0xff8a5a), Color.clear, 0);
            }
            if (lead == Dead || lead == Stone) { leadGift = new ClimbMask(leadPlate, 128, 41, 26, 0); Show(leadGift, false); }
            // What the way does, once at the start of each climb it leads.
            leadIntro = Ui.Rect(Root, 236, 474, 470, 58, Color.clear);
            leadIntro.pickingMode = PickingMode.Ignore;
            new ClimbBox(leadIntro, 0, 0, 470, 58, 6).Set(Design.Hex(0x0d1118, .8f), Color.clear, 0);
            Ui.Text(leadIntro, 16, 29, ClimbLeads.Words(lead, Run.PieceCap), 16, Design.Hex(0xf6ecd8), false, 0, .5f, 440);
            if (lead == Storm) MakeDrag();
            Show(leadPlate, false);
            Show(leadIntro, false);
        }

        // --- Storm: a press on a block may become a drag ---

        void MakeDrag()
        {
            dragGhost = Ui.Rect(tray, 0, 0, 87, 114, Color.clear);
            dragGhost.pickingMode = PickingMode.Ignore;
            dragGhost.usageHints = UsageHints.DynamicTransform;
            dragPiece = new PaperPiece(dragGhost, 0, 0, 87, 114, 0);
            dragFace = new ClimbMask(dragGhost, 43.5f, 57, 64, 0) { OnBlock = !PaperLook };
            Show(dragGhost, false);
            tray.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (dragFrom < 0) return;
                dragAt = tray.WorldToLocal((Vector2)e.position);
                if (!dragging && (dragAt - dragStart).magnitude > 13) { dragging = true; Sfx.Once("swish", 1.3f); }
            });
            tray.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.button != 0 || dragFrom < 0) return;
                LetGo();
            });
            tray.RegisterCallback<PointerCaptureOutEvent>(_ => EndDrag());
        }

        /// <summary>A press on a tile: a cast at once, but with Storm leading and a move to spend a cast on release, or a drag.</summary>
        void Press(int slot)
        {
            if (!MovesBlocks || dragGhost == null || !Run.CanMove(slot)) { Play(slot); return; }
            dragFrom = slot;
            dragCount = Run.Row.Count;
            dragging = false;
            var p = PointerId.mousePointerId;
            dragStart = dragAt = new Vector2(139 + Pitch * slot + 43, 82);
            var now = UnityEngine.InputSystem.Pointer.current;
            if (now != null && Root.panel != null)
            {
                var at = now.position.ReadValue();
                dragStart = dragAt = tray.WorldToLocal(RuntimePanelUtils.ScreenToPanel(Root.panel, new Vector2(at.x, Screen.height - at.y)));
            }
            tray.CapturePointer(p);
        }

        void LetGo()
        {
            int from = dragFrom;
            bool moved = dragging;
            int to = SlotUnder();
            EndDrag();
            if (!MovesBlocks) return;
            if (!moved) { Play(from); return; }
            Shift(from, to);
        }

        void EndDrag()
        {
            dragFrom = dragTo = -1;
            dragging = false;
            if (dragGhost == null) return;
            Show(dragGhost, false);
            // A drag ended by the fight (the floor cleared, the block frozen or gone) gives the mouse back too: a mouse kept
            // by the row would click nothing else.
            if (tray.HasPointerCapture(PointerId.mousePointerId)) tray.ReleasePointer(PointerId.mousePointerId);
        }

        /// <summary>Moves a block (Storm leading) and slides the others over; true when it went.</summary>
        public bool Shift(int from, int to)
        {
            if (!MovesBlocks || to < 0 || from == to || !Run.MoveBlock(from, to)) return false;
            to = Mathf.Min(to, Run.Row.Count - 1);
            float lifted = offsetX[from];
            // Everyone between steps one place over; the moved one drops in from where the hand let go.
            var was = (float[])offsetX.Clone();
            for (int i = 0; i < Run.Row.Count; i++)
                fromX[i] = i == to ? Mathf.Clamp(dragAt.x - (139 + Pitch * to + 43), -Pitch * .5f, Pitch * .5f)
                    : i >= from && i < to ? was[i + 1] + Pitch : i > to && i <= from ? was[i - 1] - Pitch : was[i];
            joinRight = -1;
            slideDuration = .11f;
            slideTime = slideDuration + Settle;
            hover = -1;
            shownCount = -1;
            Sfx.Play("tap", 1.15f);
            Sync(0);
            return true;
        }

        // The slot the held block would take: how many of the others stand left of the pointer.
        int SlotUnder()
        {
            int left = 0;
            for (int i = 0; i < Run.Row.Count; i++) if (i != dragFrom && 139 + Pitch * i + 43 < dragAt.x) left++;
            return left;
        }

        void StepDrag()
        {
            if (dragFrom < 0) return;
            // Blocks left the row (a key's cast, a broken mask): the held one may stand elsewhere now, so it is let go.
            if (!MovesBlocks || Run.Row.Count < dragCount || !Run.CanMove(dragFrom)) { EndDrag(); return; }
            dragCount = Run.Row.Count;
            if (!dragging) return;
            dragTo = SlotUnder();
            int kind = Run.Row[dragFrom].Kind;
            dragPiece.Kind = kind;
            dragFace.Kind = kind;
            Show(dragGhost, true);
            dragGhost.BringToFront();
            dragGhost.style.translate = new Translate(dragAt.x - 43, Mathf.Clamp(dragAt.y - 70, -60, 60));
            dragGhost.style.rotate = new Rotate(4 * Mathf.Sin(rowClock * 9));
        }

        // --- Every frame ---

        void StepLead(float dt)
        {
            StepDeeds();
            StepSprout();
            if (leadMarks == null) return;
            int lead = Run.Lead;
            bool live = lead >= 0 && (Run.State == Phase.Fighting || Run.State == Phase.Waiting);
            Show(leadPlate, live);
            if (live && !leadShown) { leadShown = true; leadPop = 1; leadAge = 0; }
            if (!live) { Show(leadIntro, false); for (int i = 0; i < Slots; i++) Show(leadTags[i], false); EndDrag(); return; }
            StepDrag();
            leadAge += dt;
            leadPop = Mathf.Max(0, leadPop - dt * 2.6f);
            leadPlate.style.scale = new Scale(Vector3.one * (1 + .22f * leadPop * leadPop));
            bool intro = leadAge < 8;
            Show(leadIntro, intro);
            if (intro) leadIntro.style.opacity = Mathf.Clamp01(leadAge * 4) * Mathf.Clamp01((8 - leadAge) * 2);
            LeadState(lead);
            FuseTags(lead);
            // Drumbeat: the mask cast last would break the beat.
            if (lead == Ram)
                for (int i = 0; i < Run.Row.Count; i++)
                    tiles[i].style.opacity = Run.Beat > 0 && Run.Row[i].Kind == Run.LastCast && !Run.Row[i].Big ? .5f*RowShade : RowShade;
            else if (lead == Storm)
                for (int i = 0; i < Run.Row.Count; i++) tiles[i].style.opacity = dragging && i == dragFrom ? .25f : RowShade;
            bool draws = lead == Fire ? Run.Fusing || hover >= 0 : lead == Thorn || lead == Shell || lead == Fang || lead == Frost || lead == Storm;
            if (draws || marksDrawn) leadMarks.MarkDirtyRepaint();
            marksDrawn = draws;
        }

        // Worn, not leading: only the sprout at the piece that grows next.
        void StepSprout()
        {
            if (sproutMark == null) return;
            bool on = Run.Lead < 0 && Run.GrowAt >= 0 && Run.State == Phase.Fighting;
            if (on) sproutMark.style.opacity = RowShade;
            if (on || sproutDrawn) sproutMark.MarkDirtyRepaint();
            sproutDrawn = on;
        }

        void LeadState(int lead)
        {
            switch (lead)
            {
                case Bow: leadState.text = $"up to {Run.PieceCap} joined"; break;
                case Fire: leadState.text = Run.Fusing ? $"burning {Times(1 + FuseStep * (Run.FuseSteps + 1))}" : "a cast lights the row"; break;
                case Dead:
                    leadState.text = Run.LastCast >= 0 ? "drops" : "cast to choose";
                    Show(leadGift, Run.LastCast >= 0);
                    if (Run.LastCast >= 0) leadGift.Kind = Run.LastCast;
                    break;
                case Thorn: leadState.text = Run.GrowAt >= 0 ? "growing" : "nothing to grow"; break;
                case Storm:
                    leadState.text = "";
                    for (int i = 0; i < MovesMax; i++)
                        leadPips[i].Set(i < Run.MovesLeft ? Moving : Color.clear, Color.Lerp(Moving, Color.black, .35f), 1.5f);
                    break;
                case Frost: leadState.text = "pairs stay, stronger"; break;
                case Stone:
                    leadState.text = "a blow drops";
                    leadGift.style.left = 164;
                    Show(leadGift, !Run.Under(ClimbCurse.Blind));
                    leadGift.Kind = Run.Next;
                    break;
                case Shell: leadState.text = Run.GuardAt >= 0 ? "on guard" : "keep a three"; break;
                case Ram:
                    leadState.text = Run.Beat > 0 ? Times(1 + BeatPower * Run.Beat) : "no beat";
                    beatFill.style.width = 76 * Mathf.Clamp01(Run.BeatLeft / BeatTime);
                    break;
                default: leadState.text = "reaches over one"; break;
            }
        }

        // What each piece on the fuse will be worth: burning now, or under the pointer if it were lit there.
        void FuseTags(int lead)
        {
            int used = 0;
            for (int i = 0; i < Slots; i++) leadTagged[i] = false;
            if (lead == Fire && slideTime <= 0)
            {
                bool burns = Run.Fusing;
                int from = -1;
                if (!burns && hover >= 0 && hover < Run.Row.Count)
                {
                    from = 0;
                    while (from + Run.Span(from) <= hover) from += Run.Span(from);
                    if (Run.Row[from].Big || Run.Row[from].Ice > 0) from = -1;
                }
                int step = burns ? Run.FuseSteps + 1 : from >= 0 ? Run.Span(from) : 1;
                for (int i = 0, n; i < Run.Row.Count && (burns || from >= 0); i += n)
                {
                    n = Run.Span(i);
                    bool on = burns ? Run.LitAt(i) : i > from && !Run.Row[i].Big && Run.Row[i].Ice <= 0;
                    if (!on) continue;
                    var (l, r, t) = PieceAt(i, n);
                    var tag = leadTags[used];
                    leadTagWords[used++].text = Times(1 + FuseStep * step);
                    leadTagged[i] = true;
                    step += n;
                    Show(tag, true);
                    tag.style.opacity = burns ? 1 : .85f;
                    tag.style.translate = new Translate((l + r) * .5f - 25, t + 103);
                }
            }
            // Frost: what each piece it keeps is worth by now, while it is frozen (blocks in ice stand alone, so they are counted
            // here; one that has thawed carries its number like any other piece, MaskClimbRun.cs).
            if (lead == Frost && slideTime <= 0)
                for (int i = 0, n; i < Run.Row.Count; i += n)
                {
                    n = Run.KeptSize(i);
                    if (n < 2 || Run.Row[i].Ice <= 0 || Run.ColdAt(i, n) == 0) continue;
                    var (l, r, t) = PieceAt(i, n);
                    var tag = leadTags[used];
                    leadTagWords[used++].text = Times(Mathf.Round(10 * (1 + ColdStep * Run.ColdAt(i, n))) * .1f);
                    Show(tag, true);
                    tag.style.opacity = 1;
                    tag.style.translate = new Translate((l + r) * .5f - 25, t + 103);
                }
            for (; used < Slots; used++) Show(leadTags[used], false);
        }

        static void Glint(Painter2D p, Vector2 at, float r, Color c)
        {
            p.fillColor = c;
            p.BeginPath();
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4, d = i % 2 == 0 ? r : r * .34f;
                var q = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (i == 0) p.MoveTo(q); else p.LineTo(q);
            }
            p.ClosePath();
            p.Fill();
        }

        static void RoundRect(Painter2D p, float l, float t, float r, float b, float c)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(l + c, t));
            p.LineTo(new Vector2(r - c, t));
            p.ArcTo(new Vector2(r, t), new Vector2(r, t + c), c);
            p.LineTo(new Vector2(r, b - c));
            p.ArcTo(new Vector2(r, b), new Vector2(r - c, b), c);
            p.LineTo(new Vector2(l + c, b));
            p.ArcTo(new Vector2(l, b), new Vector2(l, b - c), c);
            p.LineTo(new Vector2(l, t + c));
            p.ArcTo(new Vector2(l, t), new Vector2(l + c, t), c);
            p.ClosePath();
        }

        // At the edge a piece grows from: a ring that fills and a sprout whose two leaves open with it.
        void DrawSprout(Painter2D p)
        {
            int g = Run.GrowAt;
            if (g < 0 || g >= Run.Row.Count || slideTime > 0 || Run.State != Phase.Fighting) return;
            p.lineCap = LineCap.Round;
            float share = Run.GrowShare;
            var c = new Vector2(PieceAt(g, 1).right + 2, 80);
            p.fillColor = Design.Hex(0x10200c, .92f);
            p.BeginPath(); p.Arc(c, 18, 0, 360); p.Fill();
            p.strokeColor = new Color(Leaf.r, Leaf.g, Leaf.b, .28f);
            p.lineWidth = 3.5f;
            p.BeginPath(); p.Arc(c, 16, 0, 360); p.Stroke();
            p.strokeColor = Leaf;
            p.BeginPath(); p.Arc(c, 16, -90, -90 + 360 * share); p.Stroke();
            float k = .35f + .65f * share;
            p.lineWidth = 2.4f;
            p.BeginPath(); p.MoveTo(c + new Vector2(0, 9)); p.LineTo(c + new Vector2(0, 9 - 13 * k)); p.Stroke();
            foreach (int s in new[] { -1, 1 })
            {
                var root = c + new Vector2(0, 9 - 9 * k);
                p.fillColor = Leaf;
                p.BeginPath();
                p.MoveTo(root);
                p.QuadraticCurveTo(root + new Vector2(s * 3 * k, -9 * k), root + new Vector2(s * 10 * k, -8 * k));
                p.QuadraticCurveTo(root + new Vector2(s * 9 * k, 0), root);
                p.Fill();
            }
        }

        internal void DrawLead(Painter2D p)
        {
            int lead = Run.Lead;
            if (lead < 0 || !leadShown) return;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            float beat = .5f + .5f * Mathf.Sin(rowClock * 6);
            int from = -1;
            if (hover >= 0 && hover < Run.Row.Count && slideTime <= 0)
            {
                from = 0;
                while (from + Run.Span(from) <= hover) from += Run.Span(from);
            }
            switch (lead)
            {
                case Fire:
                {
                    // The fuse lies along the pieces' feet, from the spark (or the pointer's piece) to the last piece on it.
                    bool burns = Run.Fusing;
                    float a = -1, b = -1, first = -1;
                    for (int i = 0, n; i < Run.Row.Count; i += n)
                    {
                        n = Run.Span(i);
                        bool on = burns ? Run.LitAt(i) : from >= 0 && i > from && !Run.Row[from].Big && Run.Row[from].Ice <= 0 && !Run.Row[i].Big && Run.Row[i].Ice <= 0;
                        if (!on) continue;
                        var (l, r, t) = PieceAt(i, n);
                        if (a < 0) { a = l; first = (l + r) * .5f; }
                        b = (l + r) * .5f;
                        p.strokeColor = new Color(SparkWarm.r, SparkWarm.g, SparkWarm.b, burns ? .65f + .35f * beat : .55f);
                        p.lineWidth = burns ? 4 : 2.5f;
                        RoundRect(p, l - 2, t - 2, r + 2, t + 116, 12);
                        p.Stroke();
                    }
                    if (a < 0) break;
                    float y = 146, start = burns ? Mathf.Lerp(a - 40, first, Run.FuseShare) : PieceAt(from, Run.Span(from)).right;
                    foreach (var (w, c) in new[] { (6f, Design.Hex(0x2a1408)), (2.4f, Design.Hex(0xe8c98e)) })
                    {
                        p.strokeColor = c;
                        p.lineWidth = w;
                        p.BeginPath();
                        for (float x = start; x <= b + 1; x += 8)
                        {
                            var q = new Vector2(x, y + 2.2f * Mathf.Sin(x * .11f));
                            if (x == start) p.MoveTo(q); else p.LineTo(q);
                        }
                        p.Stroke();
                    }
                    if (!burns) break;
                    var at = new Vector2(start, y + 2.2f * Mathf.Sin(start * .11f));
                    p.fillColor = new Color(SparkWarm.r, SparkWarm.g, SparkWarm.b, .35f);
                    p.BeginPath();
                    p.Arc(at, 20 + 5 * beat, 0, 360);
                    p.Fill();
                    Glint(p, at, 17 + 5 * beat, SparkWarm);
                    Glint(p, at, 10 + 3 * beat, SparkHot);
                    for (int i = 0; i < 5; i++)
                    {
                        float u = Mathf.Repeat(rowClock * 2.4f + i * .2f, 1), ang = i * 2.4f + Mathf.Floor(rowClock * 2.4f + i * .2f) * 1.7f;
                        p.fillColor = new Color(1, .85f, .4f, 1 - u);
                        p.BeginPath();
                        p.Arc(at + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) - .6f) * (8 + 26 * u), 2.4f * (1 - u) + .6f, 0, 360);
                        p.Fill();
                    }
                    break;
                }
                case Thorn: DrawSprout(p); break;
                case Shell:
                {
                    int g = Run.GuardAt;
                    if (g < 0) break;
                    var (l, r, t) = PieceAt(g, Run.Span(g));
                    p.strokeColor = new Color(Guarding.r, Guarding.g, Guarding.b, .6f + .4f * beat);
                    p.lineWidth = 4;
                    RoundRect(p, l - 5, t - 5, r + 5, t + 119, 14);
                    p.Stroke();
                    ShieldShape(p, new Vector2((l + r) * .5f, t + 2), 21, Design.Hex(0x0d2a26), Guarding);
                    break;
                }
                case Fang:
                {
                    // Under the pointer: everything the bite takes. Otherwise a quiet arc over each gap it could cross.
                    bool shows = from >= 0 && Run.Reached(from, reach) > Run.Span(from);
                    for (int i = 0; shows && i < reach.Count; i++)
                    {
                        var (l, r, t) = PieceAt(reach[i], 1);
                        p.strokeColor = Hunting;
                        p.lineWidth = 4;
                        RoundRect(p, l - 2, t - 2, r + 2, t + 116, 11);
                        p.Stroke();
                    }
                    for (int i = 0; i + 2 < Run.Row.Count; i++)
                    {
                        var (x, y) = (Run.Row[i], Run.Row[i + 2]);
                        if (x.Kind != y.Kind || Run.Row[i + 1].Kind == x.Kind || x.Big || y.Big || x.Ice > 0 || y.Ice > 0) continue;
                        bool hot = shows && reach.Contains(i) && reach.Contains(i + 2);
                        Vector2 a = new Vector2(PieceAt(i, 1).right - 24, 20), b = new Vector2(PieceAt(i + 2, 1).left + 24, 20);
                        foreach (var (w, c) in new[] { (hot ? 8f : 5.5f, Design.Hex(0x14100a, hot ? .9f : .6f)), (hot ? 4.5f : 2.5f, new Color(Hunting.r, Hunting.g, Hunting.b, hot ? 1 : .75f)) })
                        {
                            p.strokeColor = c;
                            p.lineWidth = w;
                            p.BeginPath();
                            p.MoveTo(a);
                            p.QuadraticCurveTo((a + b) * .5f + new Vector2(0, -26), b);
                            p.Stroke();
                        }
                    }
                    break;
                }
                case Frost:
                    for (int i = 0, n; i < Run.Row.Count; i += n)
                    {
                        // Over the whole piece, how long until it thaws: the faces stay free.
                        n = Run.KeptSize(i);
                        if (!Run.Row[i].Kept) continue;
                        var (l, r, t) = PieceAt(i, n);
                        float y = t + 11, from0 = l + 12, wide = r - l - 24;
                        p.strokeColor = Design.Hex(0x081622, .85f);
                        p.lineWidth = 9;
                        p.BeginPath(); p.MoveTo(new Vector2(from0, y)); p.LineTo(new Vector2(from0 + wide, y)); p.Stroke();
                        p.strokeColor = Design.Hex(0xd6f3ff);
                        p.lineWidth = 5;
                        p.BeginPath(); p.MoveTo(new Vector2(from0, y)); p.LineTo(new Vector2(from0 + Mathf.Max(.5f, wide * Run.KeptShare(i)), y)); p.Stroke();
                    }
                    break;
                case Storm:
                {
                    if (dragging && dragTo >= 0)
                    {
                        // The gap it will drop into.
                        int at = dragTo >= dragFrom ? dragTo + 1 : dragTo;
                        float x = 139 + Pitch * at - 3;
                        p.strokeColor = Design.Hex(0x0b2030);
                        p.lineWidth = 11;
                        p.BeginPath(); p.MoveTo(new Vector2(x, 24)); p.LineTo(new Vector2(x, 140)); p.Stroke();
                        p.strokeColor = Moving;
                        p.lineWidth = 6;
                        p.BeginPath(); p.MoveTo(new Vector2(x, 24)); p.LineTo(new Vector2(x, 140)); p.Stroke();
                        break;
                    }
                    if (from < 0 || !Run.CanMove(hover)) break;
                    // It can be picked up: a small arrow at either side.
                    var (l, r, t) = PieceAt(hover, 1);
                    p.strokeColor = Moving;
                    p.lineWidth = 4;
                    foreach (int s in new[] { -1, 1 })
                    {
                        float x = s < 0 ? l - 3 : r + 3;
                        p.BeginPath();
                        p.MoveTo(new Vector2(x - s * 6, t + 49));
                        p.LineTo(new Vector2(x + s * 2, t + 57));
                        p.LineTo(new Vector2(x - s * 6, t + 65));
                        p.Stroke();
                    }
                    break;
                }
            }
        }

        internal static void ShieldShape(Painter2D p, Vector2 c, float r, Color fill, Color line)
        {
            p.BeginPath();
            p.MoveTo(c + new Vector2(0, -r));
            p.QuadraticCurveTo(c + new Vector2(r * .5f, -r * .62f), c + new Vector2(r * .92f, -r * .66f));
            p.QuadraticCurveTo(c + new Vector2(r * .98f, r * .46f), c + new Vector2(0, r * 1.08f));
            p.QuadraticCurveTo(c + new Vector2(-r * .98f, r * .46f), c + new Vector2(-r * .92f, -r * .66f));
            p.QuadraticCurveTo(c + new Vector2(-r * .5f, -r * .62f), c + new Vector2(0, -r));
            p.ClosePath();
            p.fillColor = fill;
            p.Fill();
            p.strokeColor = line;
            p.lineWidth = r * .17f;
            p.Stroke();
        }

        // --- The leader's events ---

        void ReactLead(Effect effect, int amount, Foe foe)
        {
            leadPop = Mathf.Max(leadPop, .6f);
            switch (effect)
            {
                case Effect.Moved:
                    break;
                case Effect.Fuse:
                {
                    if (amount == 0) { Sfx.Once("burn", 1.5f, .1f); break; }
                    if (Run.FuseCasts.Count == 0) break;
                    var c = Run.FuseCasts[0];
                    Run.FuseCasts.RemoveAt(0);
                    int stayed = shownCount >= 0 ? shownCount - c.Size : Run.Row.Count;
                    castAt = c.At;
                    castKind = c.Kind;
                    castX = 139 + Pitch * (c.Start + .5f * (c.Size - 1)) + 43;
                    CloseRow(c.Start, c.Size, Mathf.Max(c.Start, stayed), false, c.Kind);
                    shownCount = -1;
                    Cast(c.Kind, Mathf.Min(3, c.Size));
                    Flare(castX, 82, Mathf.Min(3, c.Size));
                    var m = MaskAt(c.Kind);
                    RingAt(m.x, m.y, 0xff8a2a, 1 + .25f * amount, .7f);
                    // Each step up the row sounds higher.
                    Sfx.Play("glint", Mathf.Pow(2, Mathf.Min(amount, 9) * 2 / 12f));
                    break;
                }
                case Effect.Earned:
                {
                    // The block flies out of the monster and into the row.
                    var at = foe != null ? FloorOf(foe) + new Vector2(0, -100) : view.Centre;
                    var from = new Vector2(HudX(at.x), HudY(at.y));
                    var to = new Vector2(139 + Pitch * Mathf.Min(Run.Row.Count + Run.Owed - 1, Slots - 1) + 43, 540 + 82);
                    var face = new ClimbMask(Root, 0, 0, 56, amount) { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
                    Anim.Float(0, 1, .34f, u =>
                    {
                        var q = Vector2.Lerp(from, to, u);
                        face.style.left = q.x;
                        face.style.top = q.y - 150 * Mathf.Sin(u * Mathf.PI);
                        face.style.rotate = new Rotate(360 * u);
                    }, Ease.Linear).OnComplete(() => face.RemoveFromHierarchy());
                    Sfx.Once("whoosh", 1.35f, .08f);
                    break;
                }
                case Effect.Fell:
                    if (amount < Slots) { bounce[amount] = 1; Flare(139 + Pitch * amount + 43, 82, 1); }
                    Sfx.Once("join", 1.2f, .05f);
                    break;
                case Effect.Guard:
                {
                    // The three took it: a teal ring on the row and at the monster, its last block gone.
                    shownCount = -1;
                    int at = Mathf.Min(amount, Slots - 1);
                    Flare(139 + Pitch * at + 43, 82, 2);
                    if (foe != null) { var f = FloorOf(foe); RingAt(f.x, f.y - 100, 0x45d1b4, 1.6f, .8f); }
                    for (int i = Mathf.Max(0, at - 2); i < Mathf.Min(at, Run.Row.Count); i++) bounce[i] = 1;
                    Sfx.Play("block");
                    break;
                }
                case Effect.Grown:
                    shownCount = -1;
                    if (amount < Slots) { bounce[amount] = 1; Flare(139 + Pitch * amount + 43, 82, 1); }
                    Sfx.Once("tap", 1.3f);
                    break;
            }
        }
    }

    /// <summary>The leader's crown: three gold points on a band.</summary>
    internal sealed class CrownMark : VisualElement
    {
        bool hollow;
        Color line = Design.Hex(0x4a2d00);

        /// <summary>Only its outline, in this colour: a crown that can be given but is not.</summary>
        public void Hollow(bool on, Color outline = default)
        {
            var c = on ? outline : Design.Hex(0x4a2d00);
            if (hollow == on && line == c) return;
            hollow = on;
            line = c;
            MarkDirtyRepaint();
        }

        public CrownMark(VisualElement parent, float cx, float cy, float w)
        {
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, cx - w * .5f, cy - w * .36f);
            Ui.Size(this, w, w * .72f);
            parent.Add(this);
            generateVisualContent += ctx =>
            {
                var p = ctx.painter2D;
                float s = w, h = w * .72f;
                p.lineJoin = LineJoin.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(.1f * s, h * .95f));
                p.LineTo(new Vector2(.02f * s, h * .25f));
                p.LineTo(new Vector2(.28f * s, h * .55f));
                p.LineTo(new Vector2(.5f * s, h * .05f));
                p.LineTo(new Vector2(.72f * s, h * .55f));
                p.LineTo(new Vector2(.98f * s, h * .25f));
                p.LineTo(new Vector2(.9f * s, h * .95f));
                p.ClosePath();
                p.fillColor = hollow ? new Color(0, 0, 0, .35f) : Design.Hex(0xffc93c);
                p.Fill();
                p.strokeColor = line;
                p.lineWidth = Mathf.Max(1.2f, w * .06f);
                p.Stroke();
                if (hollow) return;
                p.fillColor = Design.Hex(0xfff0b8);
                foreach (float x in new[] { .28f, .5f, .72f })
                {
                    p.BeginPath();
                    p.Arc(new Vector2(x * s, h * .78f), w * .045f, 0, 360);
                    p.Fill();
                }
            };
        }
    }
}
