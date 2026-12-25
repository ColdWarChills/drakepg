using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What the giant's heavy blow asks for (2026-12-24; one block of Stone's let most of it through and nothing said why): a small board over the three,
    /// a shield and the very piece that holds the blow, three of Stone's joined, or his round one once he has it. As long as it does not lie in the row
    /// it says to stop him; once it does the rim turns gold and it says to press it. It is there while the ring closes and goes once he has held one whole.
    /// </summary>
    internal sealed class RoadNeed
    {
        const float Three = 172, Or = 86, H = 112, PieceW = 42, PieceH = 55, PieceY = 43;
        readonly float W;
        readonly VisualElement sheet, gold;
        readonly Label word;
        float shown;
        bool lies;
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
            sheet = RoadCut.Part(parent, 0, 0, W, H);
            sheet.name = "road-need";
            sheet.usageHints = UsageHints.DynamicTransform;
            sheet.style.transformOrigin = new TransformOrigin(W * .5f, H);
            RoadKit.Frame(sheet, 0, 0, W, H, plates: false, rim: 4);
            gold = RoadKit.Frame(sheet, 0, 0, W, H, edge: RoadKit.Rim.Gold, plates: false, rim: 4, shade: false);
            var row = RoadKit.Row(sheet, 0, 9, W, 30);
            row.Add(RoadKit.SignIn("shield", 25));
            row.Add(word = RoadKit.In("Stop it", 20, RoadKit.Text, true, 7));
            if (round)
            {
                RoadKit.Mid(sheet, Three - 14, PieceY + 15, 28, "or", 18, RoadKit.Dim, true);
                new RoadRound(sheet, Three + 14, PieceY - 1, 57, 57, kind, true);
            }
            float left = (Three - 3 * PieceW) * .5f - (round ? 4 : 0);
            for (int i = 0; i < 3; i++)
            {
                var piece = new PaperPiece(sheet, left + i * PieceW, PieceY, PieceW, PieceH, kind) { Close = true };
                piece.Set(kind, i == 0, i == 2, false, 2);
                new ClimbMask(sheet, left + (i + .5f) * PieceW, PieceY + PieceH * .5f, 28, kind) { OnBlock = true };
            }
            gold.style.display = DisplayStyle.None;
            sheet.style.display = DisplayStyle.None;
        }

        /// <summary>One frame; `at`: the middle of its foot on the screen; `has`: the piece lies in the row.</summary>
        public void Step(float dt, bool on, bool has, Vector2 at)
        {
            shown = Mathf.MoveTowards(shown, on ? 1 : 0, dt * (on ? 7 : 9));
            sheet.style.display = shown > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (shown <= 0) return;
            if (on)
            {
                sheet.style.translate = new Translate(Mathf.Max(16, at.x - W * .5f), at.y - H);
                if (has != lies)
                {
                    lies = has;
                    word.text = has ? "Press now" : "Stop it";
                    word.style.color = has ? RoadKit.Gold : RoadKit.Text;
                    gold.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
                }
            }
            float u = MaskClimbScreen.Smooth(0, 1, shown);
            sheet.style.scale = new Scale(Vector3.one * (.86f + .14f * u));
            sheet.style.opacity = u;
        }

        /// <summary>Such a piece lies in the row: three of his joined, or his round one.</summary>
        public static bool Lies(RoadFight fight, int kind)
        {
            for (int i = 0; i < fight.Row.Count;)
            {
                int n = fight.PieceAt(i).size;
                if (n <= 0) return false;
                if (fight.Heroes[fight.Row[i].Seat].Kind == kind && (n >= 3 || fight.Row[i].Round)) return true;
                i += n;
            }
            return false;
        }
    }
}
