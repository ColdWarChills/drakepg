using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>The board at the upper left of a page that lies over the town: its sign, its name and one short line. And the ground such a page lies on.</summary>
    internal static class RoadTitle
    {
        /// <summary>The page's picture from edge to edge. It holds back every press meant for the town under it.</summary>
        public static VisualElement Ground(VisualElement on, string key)
        {
            var page = RoadKit.Pic(on, key, 0, 0, 1280, 720);
            page.pickingMode = PickingMode.Position;
            page.usageHints = UsageHints.DynamicTransform;
            page.style.opacity = 0;
            page.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            return page;
        }

        /// <summary>The board on the right in which the chosen thing stands. A press beside what is on it counts for nothing.</summary>
        public static VisualElement Board(VisualElement page) => RoadKit.Frame(page, 868, 74, 392, 508);

        public static void Make(VisualElement page, float w, string sign, string name, string line)
        {
            var box = RoadKit.Frame(page, 14, 9, w, 52, RoadKit.Head, plates: false, rim: 4);
            var row = RoadKit.Row(box, 16, 0, w - 32, 50, Justify.FlexStart);
            row.Add(RoadKit.SignIn(sign, 36));
            row.Add(RoadKit.Hard(RoadKit.In(name, 28, RoadKit.Text, true, 10)));
            row.Add(RoadKit.In(line, 18, RoadKit.Gold, true, 18));
        }
    }
}
