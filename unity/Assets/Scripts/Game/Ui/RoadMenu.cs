using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>The road's one small sheet, for a stop in a fight and for the menu between two: a word, and one button under the other.</summary>
    internal sealed class RoadMenu : VisualElement
    {
        const float W = 300, Head = 78, Each = 58;
        readonly VisualElement sheet;
        float high, shown;

        public RoadMenu(VisualElement parent, string title, params (string text, string id, bool gold, Action act)[] lines)
        {
            name = "road-menu-sheet";
            pickingMode = PickingMode.Position;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            style.backgroundColor = new Color(.03f, .04f, .07f, .58f);
            parent.Add(this);
            high = Head + Each * lines.Length + 14;
            sheet = Ui.Rect(this, 640 - W * .5f, 340 - high * .5f, W, high, Color.clear);
            sheet.usageHints = UsageHints.DynamicTransform;
            sheet.generateVisualContent += ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, W, high, 7), 5);
            RoadCut.Word(sheet, W * .5f, 43, title, 36, RoadCut.Ink, .5f, true);
            for (int i = 0; i < lines.Length; i++) RoadCut.Button(sheet, W * .5f, Head + Each * (i + .5f), 236, 46, lines[i].text, 23, lines[i].gold, lines[i].act, lines[i].id);
            Step(0);
        }

        /// <summary>A small line at the foot of the sheet, for the editor and a -dev start only. `act` gives back what it says from now on.</summary>
        public void Small(string text, string id, Func<string> act)
        {
            var l = RoadCut.Word(sheet, W * .5f, high + 6, text, 16.5f, RoadCut.Quiet, .5f);
            high += 28;
            Ui.Size(sheet, W, high);
            sheet.MarkDirtyRepaint();
            l.name = id;
            l.pickingMode = PickingMode.Position;
            l.RegisterCallback<PointerEnterEvent>(_ => l.style.color = RoadCut.Ink);
            l.RegisterCallback<PointerLeaveEvent>(_ => l.style.color = RoadCut.Quiet);
            l.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                Sfx.Play("click");
                l.text = act();
            });
        }

        public void Step(float dt)
        {
            shown = Mathf.MoveTowards(shown, 1, dt / .16f);
            float u = MaskClimbScreen.Smooth(0, 1, shown);
            style.opacity = .2f + .8f * u;
            sheet.style.translate = new Translate(0, 16 * (1 - u));
        }
    }
}
