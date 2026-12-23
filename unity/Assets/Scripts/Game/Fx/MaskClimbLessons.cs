using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // The first minutes (2026-12-20): each thing is shown where it happens, one cue at a time, until he has done it once;
    // then it is gone for good (ClimbStore's lesson marks). Click: an arrow on a piece. Joined pieces: an arrow on the
    // biggest group while the leader stands on the ground. Slow: the mouse with its right button on the swing, once joined
    // pieces are known or from floor 3 (Defend, taught first until 2026-12-21, left the climb). Best size: from
    // floor 2, an arrow on the gold piece (the click that makes the most hits) and a ring on it. Nothing here
    // pauses, slows or waits: the cues come and go with what is on screen.
    public sealed partial class MaskClimbScreen
    {
        /// <summary>The editor's driver only: hold slow time as the right mouse button would.</summary>
        public static bool DriveSlow;

        ClimbCue cueRow, cueMouse;
        ClimbBox cueRing;
        ClimbLesson? cueOn;
        float slowHeld;
        /// <summary>For the driver: each cue's first time fully up and each thing learned, in order, with the floor's time.</summary>
        public readonly List<string> CueLog = new List<string>();
        readonly HashSet<ClimbLesson> logged = new HashSet<ClimbLesson>();

        /// <summary>The row's piece (its first tile) a cue points at now (-1 for none).</summary>
        public int CuePiece { get; private set; } = -1;
        /// <summary>The cue up now ("" for none).</summary>
        public string CueNow => cueOn?.ToString() ?? "";

        void MakeLessons()
        {
            var tone = Tone;
            cueRing = new ClimbBox(tray, 0, 0, 10, 10, 16);
            cueRing.style.display = DisplayStyle.None;
            cueRow = new ClimbCue(tray, ClimbCue.Sign.Arrow, "Click", tone.Accent, tone.Ink);
            cueMouse = new ClimbCue(bars, ClimbCue.Sign.Mouse, "Hold to slow", tone.Accent, tone.Ink);
        }

        // The block the first click is shown on: it joins the pieces on both sides (MaskClimb.BeginFloor lays the row).
        int OpeningPiece => Run.Lesson && Run.InRun && Run.Floor == 1 ? 3 : 2;

        int Linked()
        {
            for (int i = 0; i < Run.Row.Count; i++) if (Run.Row[i].Link && Run.Row[i].Ice <= 0) return i;
            return -1;
        }

        static bool Knows(ClimbLesson l) => ClimbStore.Learned(l);

        void Learn(ClimbLesson l)
        {
            if (Knows(l)) return;
            ClimbStore.Learn(l);
            CueLog.Add($"learned {l} f{Run.Floor} {Run.Time:0.0}s");
        }

        /// <summary>A piece was cast (Play): the click, a joined piece, the gold one.</summary>
        void LessonCast(int size, bool golden, int kind)
        {
            // What a mask's blocks are for, told on the block itself and learned by doing it while it is told.
            if (cueOn == ClimbLesson.Threes && BestOf[kind] > 1 && size >= Mathf.Min(3, BestOf[kind])) Learn(ClimbLesson.Threes);
            if (cueOn == ClimbLesson.Alone && BestOf[kind] == 1 && size == 1) Learn(ClimbLesson.Alone);
            if (Run.Sprouts && kind == Thorn && size >= 3) Learn(ClimbLesson.Grows);
            Learn(ClimbLesson.Click);
            if (size >= 2) Learn(ClimbLesson.Together);
            if (golden && Run.Floor >= 2) Learn(ClimbLesson.BestSize);
        }

        void StepLessons(float dt)
        {
            if (cueRow == null) return;
            if (Run.Slowing && (slowHeld += dt) >= .5f) Learn(ClimbLesson.Slow);
            var tone = Tone;
            cueRow.Paint(tone.Accent, tone.Ink);
            cueMouse.Paint(tone.Accent, tone.Ink);
            ClimbLesson? want = null;
            int piece = -1, pieceSize = 0;
            var foe = Run.Attacker;
            // Only on climb 1 at depth 1 of a setup climb: every other climb is as it always was.
            bool live = FirstClimbCues && Run.State == Phase.Fighting && !paused && overlay == null;
            if (live && foe != null && foe.Visible)
            {
                bool grounded = !foe.Airborne && foe.Height <= 0 && !Rising && !foe.Rushing && foe.Impact <= 0;
                bool winding = !foe.Aimed && !foe.Rushing && foe.SwingProgress > 0;
                if (!Knows(ClimbLesson.Click) && Run.Row.Count > 0)
                {
                    want = ClimbLesson.Click;
                    // The piece the old opening lifted (tile 2: it joins the two pieces round it), else the first.
                    piece = Run.Row.Count > OpeningPiece && !Run.Broken(Run.Row[OpeningPiece].Kind) ? OpeningPiece : -1;
                    for (int i = 0; piece < 0 && i < Run.Row.Count; i++) if (!Run.Broken(Run.Row[i].Kind)) piece = i;
                    if (piece < 0) want = null;
                }
                // A piece his click just joined: the marked one, before anything else.
                else if (Run.InRun && !Knows(ClimbLesson.Chain) && Run.Chain > 0 && (piece = Linked()) >= 0) want = ClimbLesson.Chain;
                else if (!Knows(ClimbLesson.Together) && grounded && Biggest(out piece, out pieceSize) && pieceSize >= 2)
                    want = ClimbLesson.Together;
                else if (!Knows(ClimbLesson.Slow) && (Knows(ClimbLesson.Together) || Run.Floor >= 3) && winding && !Run.Slowing)
                    want = ClimbLesson.Slow;
                else if (GoldMark && !Knows(ClimbLesson.BestSize) && Run.Floor >= 2 && AtBest(out piece)) want = ClimbLesson.BestSize;
                else if (!Knows(ClimbLesson.Threes) && Knows(ClimbLesson.Together) && AtBest(out piece)) want = ClimbLesson.Threes;
                else if (!Knows(ClimbLesson.Alone) && Knows(ClimbLesson.Threes) && Run.Floor >= 2 && Lone(out piece)) want = ClimbLesson.Alone;
            }
            // The mask that makes blocks, in the first climb it is worn: at the piece that grows, until its first three is cast.
            if (want == null && !Knows(ClimbLesson.Grows) && Run.Sprouts && Run.GrowAt >= 0 && Run.State == Phase.Fighting && !paused && overlay == null)
            {
                want = ClimbLesson.Grows;
                piece = Run.GrowAt;
            }
            // The first big block to land in a row, in any climb: before everything else, once.
            if (!Knows(ClimbLesson.Big) && Run.BigSlot >= 0 && Run.State == Phase.Fighting && !paused && overlay == null && foe != null && foe.Visible)
            {
                want = ClimbLesson.Big;
                piece = Run.BigSlot;
            }
            // What only a joined piece stops, the first time each comes: the piece that answers it, or the block whose leaving makes one.
            string said = null;
            if (Run.Leaps && Run.State == Phase.Fighting && !paused && overlay == null)
            {
                if (!Knows(ClimbLesson.Charge) && Run.Charger is Foe rush && ChargeShown(rush) > 0 && PieceOf(Run.StopsAt(rush)) is int stops && stops >= 0)
                {
                    want = ClimbLesson.Charge;
                    piece = stops;
                    // A click turns it only in reach: until then the arrow says what to wait for.
                    said = ChargeShown(rush) > 1 ? "Stops the charge" : "Wait for NOW!";
                }
                else if (!Knows(ClimbLesson.Shield) && Run.Bearer is Foe bearer)
                {
                    int breaks = PieceOf(bearer.Needs), joins = breaks < 0 ? Run.JoinFor(bearer.Needs) : -1;
                    if (breaks >= 0 || joins >= 0)
                    {
                        want = ClimbLesson.Shield;
                        piece = breaks >= 0 ? breaks : joins;
                        said = breaks >= 0 ? "Breaks the shield" : $"Take it out: {bearer.Needs} join";
                    }
                }
            }
            // A piece that leaves something on the road, until he has left one of that mask: before what is only best to know.
            if ((want == null || want == ClimbLesson.Threes || want == ClimbLesson.Alone || want == ClimbLesson.BestSize || want == ClimbLesson.Grows || want == ClimbLesson.Together) &&
                Run.State == Phase.Fighting && !paused && overlay == null && LeavesNew() is int leaves && leaves >= 0)
            {
                want = LeavesLesson(Run.Row[leaves].Kind);
                piece = leaves;
                said = $"Puts down: {ClimbBook.ThingNames[Run.Row[leaves].Kind].ToLowerInvariant()}";
            }
            cueOn = want;
            CuePiece = piece;
            // The row's arrow and ring: on the whole piece holding the tile.
            bool rowCue = want >= ClimbLesson.LeavesFire || want == ClimbLesson.Grows || want == ClimbLesson.Threes || want == ClimbLesson.Alone || want == ClimbLesson.Click || want == ClimbLesson.Together || want == ClimbLesson.BestSize || want == ClimbLesson.Chain || want == ClimbLesson.Big || said != null;
            // The arrow and its words step aside while the wave's words sit low in the same band (its ring stays).
            cueRow.On = rowCue && !LowStampUp;
            if (rowCue && piece >= 0 && piece < Run.Row.Count)
            {
                int first = 0;
                while (first + Run.Span(first) <= piece) first += Run.Span(first);
                int n = Run.Span(first), last = first + n - 1;
                float left = 139 + Pitch * first + offsetX[first], right = 139 + Pitch * last + offsetX[last] + 87;
                float top = 25 + Mathf.Min(liftY[first], 0);
                // Its tip over the number of the piece, never on it.
                cueRow.Point((left + right) * .5f, top - (Run.Leaps ? 40 : 16));
                if (said == null && want == ClimbLesson.Grows) said = "Thorn: grows by itself";
                if (said == null && (want == ClimbLesson.Threes || want == ClimbLesson.Alone))
                    said = $"{FusedFace.NameOf(Run.Row[first].Kind)}: {ClimbBook.BestWords(Run.Row[first].Kind, Run.PartnerOf(Run.Row[first].Kind)).ToLowerInvariant()}";
                var words = said ?? (want == ClimbLesson.Big ? "All three, on everyone" : want == ClimbLesson.Click ? "Click" : want == ClimbLesson.Chain ? "Joined: chain it" : want == ClimbLesson.Together ? "Joined hits harder" : "Gold: the most hits");
                cueRow.Q<Label>().text = words;
                float pulse = .5f + .5f * Mathf.Sin(rowClock * 6);
                cueRing.style.display = DisplayStyle.Flex;
                Ui.Place(cueRing, left - 8, top - 8);
                Ui.Size(cueRing, right - left + 16, 114 + 16);
                // The ring wears the colour of what it points out: gold only on the gold piece, else it said "the most hits".
                var mark = want == ClimbLesson.Chain ? RowCardArt.ChainInk : first == goldAt || want == ClimbLesson.Big ? tone.Accent :
                    want == ClimbLesson.Charge && ChargeShown(Run.Charger) > 1 ? ChargeColor(2, PaperLook) :
                    want == ClimbLesson.Shield && Run.Bearer is Foe held && n >= held.Needs ? ShieldInk : ClimbSkin.Words;
                cueRing.Set(Color.clear, new Color(mark.r, mark.g, mark.b, .55f + .45f * pulse), 3 + 1.5f * pulse);
            }
            else cueRing.style.display = DisplayStyle.None;
            cueRow.Step(dt);
            // The swing's sign hangs under the attacker's swing meter.
            cueMouse.On = want == ClimbLesson.Slow;
            if (cueMouse.On && foe != null && actors.TryGetValue(foe, out var a)) cueMouse.Point(a.MeterX + 47, a.MeterY + 34);
            cueMouse.Step(dt);
            // The driver's log: each cue's first time fully up.
            foreach (var (l, c) in new[] { (ClimbLesson.Click, cueRow), (ClimbLesson.Together, cueRow), (ClimbLesson.BestSize, cueRow), (ClimbLesson.Threes, cueRow), (ClimbLesson.Alone, cueRow), (ClimbLesson.Grows, cueRow), (ClimbLesson.Far, cueRow), (ClimbLesson.Chain, cueRow), (ClimbLesson.Big, cueRow), (ClimbLesson.Shield, cueRow), (ClimbLesson.Charge, cueRow),
                (ClimbLesson.Slow, cueMouse) })
                if (want == l && c.Up && logged.Add(l)) CueLog.Add($"cue {l} f{Run.Floor} w{Run.Wave} {Run.Time:0.0}s");
        }

        /// <summary>A setup climb at climb 1, depth 1: the only one the fight's cues show on.</summary>
        public bool FirstClimbCues => Run.Setup != null && Run.Tier == 1 && Run.Depth == 1;

        /// <summary>The first piece of at least that many blocks (of a mask still standing; -1: none).</summary>
        int PieceOf(int need)
        {
            for (int i = 0; i < Run.Row.Count; i += Run.Span(i))
                if (Run.Span(i) >= need && !Run.Row[i].Big && !Run.Broken(Run.Row[i].Kind)) return i;
            return -1;
        }

        /// <summary>The first of the row's biggest pieces (of a mask still standing).</summary>
        bool Biggest(out int at, out int size)
        {
            at = -1;
            size = 0;
            for (int i = 0; i < Run.Row.Count; i += Run.Span(i))
                if (Run.Span(i) > size && !Run.Broken(Run.Row[i].Kind)) { size = Run.Span(i); at = i; }
            return at >= 0;
        }

        /// <summary>The gold piece. (Without leaping hits: the first at its mask's best size.)</summary>
        bool AtBest(out int at)
        {
            at = goldAt;
            if (Run.Leaps && GoldMark) return at >= 0 && at < Run.Row.Count;
            for (int i = 0; i < Run.Row.Count; i += Run.Span(i))
            {
                int n = Run.Span(i);
                if (GoldPiece(Run.Row[i].Kind, n) && !Run.Broken(Run.Row[i].Kind)) { at = i; return true; }
            }
            at = -1;
            return false;
        }

        /// <summary>A single block of a mask that is strong alone.</summary>
        bool Lone(out int at)
        {
            for (at = 0; at < Run.Row.Count; at += Run.Span(at))
                if (Run.Span(at) == 1 && !Run.Row[at].Big && BestOf[Run.Row[at].Kind] == 1 && !Run.Broken(Run.Row[at].Kind)) return true;
            at = -1;
            return false;
        }

        /// <summary>A floor or the climb has ended (or he leaves): the marks taken are saved. A first climb's floor 1
        /// cleared is its own mark, so the next climb 1 opens as it always does.</summary>
        void SaveLessons()
        {
            if (Run.Lesson && Run.Floor == 1 && Run.State == Phase.Choosing) ClimbStore.Learn(ClimbLesson.FirstFloor);
            ClimbStore.SaveLearned();
        }
    }
}
