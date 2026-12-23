using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // The one choice of three (2026-12-23, his "seems like we are bloating our runs"): a mask's next step with what it does
    // to its number, and two masks to fuse. Row cards keep their own panel (MaskClimbDoors.cs); all three look alike.
    public sealed partial class MaskClimbScreen
    {
        void MaskCardPanel(VisualElement parent, float x, float y, MaskClimb.Card card, int key, Action take)
        {
            int kind = card.Kind, lv = Run.Levels[kind];
            bool full = !card.IsFuse && !card.Line && lv >= MaxLevel;
            var box = Ui.Rect(parent, x, y, 352, 341, Color.clear);
            var sheet = new ClimbBox(box, 0, 0, 352, 341, 14);
            var fill = ClimbSkin.CardSheet;
            fill.a = .985f;
            Color own = PaperPiece.Fill(kind), line = card.IsFuse ? RowCardArt.Fill : own;
            sheet.Set(fill, line, 4);
            box.RegisterCallback<PointerEnterEvent>(_ => sheet.Set(Color.Lerp(fill, line, .2f), ClimbSkin.CardLine, 4.5f));
            box.RegisterCallback<PointerLeaveEvent>(_ => sheet.Set(fill, line, 4));
            box.pickingMode = PickingMode.Position;
            box.name = card.IsFuse ? "fuse-card-" + key : "mask-card-" + kind;
            var ink = ClimbSkin.Words;
            var cap = new ClimbBox(box, 14, 14, 34, 32, 6);
            cap.Set(Color.clear, ink, 1.5f);
            Fonts.Heavy(Ui.Text(cap, 17, 16, key.ToString(), 17, ink, true, .5f, .5f));
            string title, words, button;
            if (card.IsFuse)
            {
                // Two faces with the plus between them, each with its name; the pair has a name of its own.
                new ClimbMask(box, 104, 78, 100, kind);
                new ClimbMask(box, 248, 78, 100, card.Other);
                Fonts.Heavy(Ui.Text(box, 176, 76, "+", 50, RowCardArt.Shine, true, .5f, .5f));
                Ui.Text(box, 104, 142, Names[kind], 16, ClimbSkin.Quiet, true, .5f, .5f);
                Ui.Text(box, 248, 142, Names[card.Other], 16, ClimbSkin.Quiet, true, .5f, .5f);
                title = ClimbBook.FusedName(kind, card.Other);
                words = "Their blocks join. Every hit does both.";
                button = "Fuse";
            }
            else
            {
                new ClimbMask(box, 176, 72, 112, kind);
                title = card.Line ? ClimbBook.LineNames[kind] : full ? "At its best" : ClimbBook.LevelNames[kind, lv];
                words = card.Line ? ClimbBook.Signature[kind] : full ? "Every level is open." : ClimbBook.LevelWords[kind, lv];
                button = "Take";
                if (!card.Line && !full)
                {
                    // What the step does to the number on its best block.
                    int was = Run.HitsAtBest(kind, lv), now = Run.HitsAtBest(kind, lv + 1);
                    var hits = Ui.Text(box, 176, 149, $"{was}  \u203a  {now} hits", 25, RowCardArt.Shine, true, .5f, .5f);
                    Fonts.Heavy(hits);
                }
            }
            Fonts.Title(Ui.Text(box, 176, 190, title, title.Length > 17 ? 25 : 31, ink, false, .5f, .5f));
            Ui.Text(box, 176, 238, words, 20, ink, false, .5f, .5f, 300, align: TextAnchor.MiddleCenter);
            PaperUi.Button(box, 176, 299, button, take, 194, 48, 22, card.IsFuse ? RowCardArt.Fill : own, card.IsFuse ? ClimbSkin.CardLine : ClimbSkin.Edge(kind));
            box.RegisterCallback<ClickEvent>(_ => take());
            if (full) box.style.opacity = .6f;
        }
    }
}
