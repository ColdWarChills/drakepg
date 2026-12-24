using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What the giant's heavy blow asks for (2026-12-24; one block of Stone's let most of it through and nothing said why): a small
    /// card where the wall will stand, with the very piece on it that holds the blow, three of Stone's joined, or his round one once
    /// he has it. It is there while the ring closes and goes once he has held one whole.
    /// </summary>
    internal sealed class RoadNeed
    {
        const float Three = 150, Or = 78, H = 92, PieceW = 40, PieceH = 52;
        readonly float W;
        readonly VisualElement sheet;
        float shown;
        /// <summary>Whose three it shows, and whether his round one too.</summary>
        public readonly int Kind;
        public readonly bool Own;

        /// <summary>Another one takes its place.</summary>
        public void Drop() => sheet.RemoveFromHierarchy();

        public RoadNeed(VisualElement parent, int kind, bool round)
        {
            Kind = kind;
            Own = round;
            W = Three + (round ? Or : 0);
            sheet = Ui.Rect(parent, 0, 0, W, H, Color.clear);
            sheet.name = "road-need";
            sheet.pickingMode = PickingMode.Ignore;
            sheet.usageHints = UsageHints.DynamicTransform;
            sheet.style.transformOrigin = new TransformOrigin(W * .5f, H);
            sheet.generateVisualContent += ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, W, H, 6), 3);
            RoadCut.Word(sheet, Three * .5f, 17, "Needs three", 19, RoadCut.Ink, .5f, false, true);
            if (round)
            {
                RoadCut.Word(sheet, Three + 2, 58, "or", 17, RoadCut.Brown, .5f);
                new RoadRound(sheet, Three + 14, 32, 52, 52, kind, true);
            }
            for (int i = 0; i < 3; i++)
            {
                var piece = new PaperPiece(sheet, (Three - 3 * PieceW) * .5f + i * PieceW, 32, PieceW, PieceH, kind);
                piece.Set(kind, i == 0, i == 2, false, 2);
                new ClimbMask(sheet, (Three - 3 * PieceW) * .5f + (i + .5f) * PieceW, 32 + PieceH * .5f, 27, kind) { OnBlock = true };
            }
            sheet.style.display = DisplayStyle.None;
        }

        /// <summary>One frame; `at`: the middle of its foot on the screen.</summary>
        public void Step(float dt, bool on, Vector2 at)
        {
            shown = Mathf.MoveTowards(shown, on ? 1 : 0, dt * (on ? 7 : 9));
            sheet.style.display = shown > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (shown <= 0) return;
            if (on) sheet.style.translate = new Translate(at.x - W * .5f, at.y - H);
            float u = MaskClimbScreen.Smooth(0, 1, shown);
            sheet.style.scale = new Scale(Vector3.one * (.86f + .14f * u));
            sheet.style.opacity = u;
        }
    }
}
