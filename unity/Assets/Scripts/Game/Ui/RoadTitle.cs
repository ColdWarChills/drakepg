using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>What a page that lies over the town is laid out on: its picture, and the board on the right. Its name stands on the strip along the top alone
    /// (2026-12-25, evening: a plate with the same word again went).</summary>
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

        public const float BoardW = 392, BoardH = 540;

        /// <summary>The board on the right in which the chosen thing stands. A press beside what is on it counts for nothing.</summary>
        public static VisualElement Board(VisualElement page) => RoadKit.Frame(page, 868, 62, BoardW, BoardH);
    }
}
