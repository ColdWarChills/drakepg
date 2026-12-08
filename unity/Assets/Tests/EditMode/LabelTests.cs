using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// Monster names in a room never lie on each other (RoomScreen.LabelLifts, boxes in, lifts out; EaseLift): the lower
    /// name stays, the one behind rises just clear of it plus the gap, a pile stacks in rows, lone names stay put, the
    /// answer does not hang on the list order, and a lift slides no faster than its speed.
    /// </summary>
    public class LabelTests
    {
        const float Gap = 2, Near = 24, H = 21;

        static Rect Box(float centerX, float bottom, float width, float height = H) =>
            new Rect(centerX - width / 2, bottom - height, width, height);

        static bool Overlap(Rect a, Rect b) => a.xMin < b.xMax && b.xMin < a.xMax && a.yMin < b.yMax && b.yMin < a.yMax;

        static Rect Lifted(Rect r, float lift) => new Rect(r.x, r.y - lift, r.width, r.height);

        [Test]
        public void TwoOverlappingTheHigherOneRisesJustClear()
        {
            var front = Box(600, 420, 200);
            var back = Box(650, 410, 200);
            var lifts = RoomScreen.LabelLifts(new[] { back, front }, Gap, Near, 0);
            Assert.AreEqual(0, lifts[1], 1e-4, "the name lowest on screen stays");
            // its bottom goes to the front name's top minus the gap: 410 - lift = 420 - 21 - 2
            Assert.AreEqual(410 - (420 - H - Gap), lifts[0], 1e-4);
            Assert.IsFalse(Overlap(Lifted(back, lifts[0]), front));
        }

        [Test]
        public void ThreeInAPileStackAsThreeRows()
        {
            var boxes = new[] { Box(640, 420, 180), Box(600, 415, 200), Box(700, 412, 160) };
            var lifts = RoomScreen.LabelLifts(boxes, Gap, Near, 0);
            var placed = boxes.Select((b, i) => Lifted(b, lifts[i])).ToArray();
            Assert.AreEqual(0, lifts[0], 1e-4, "the lowest stays");
            for (int i = 0; i < 3; i++)
                for (int j = i + 1; j < 3; j++)
                    Assert.IsFalse(Overlap(placed[i], placed[j]), $"{i} and {j} still overlap");
            // three rows: bottoms at 420, 420 - 23, 420 - 46
            var bottoms = placed.Select(r => r.yMax).OrderByDescending(y => y).ToArray();
            Assert.AreEqual(420, bottoms[0], 1e-4);
            Assert.AreEqual(420 - (H + Gap), bottoms[1], 1e-4);
            Assert.AreEqual(420 - 2 * (H + Gap), bottoms[2], 1e-4);
        }

        [Test]
        public void NoneOverlappingAllStayPut()
        {
            // far apart sideways, and one straight above another but well clear of it
            var boxes = new[] { Box(200, 420, 180), Box(600, 420, 180), Box(1000, 420, 180), Box(600, 300, 180) };
            var lifts = RoomScreen.LabelLifts(boxes, Gap, Near, 0);
            Assert.That(lifts, Is.All.EqualTo(0f));
        }

        [Test]
        public void TheSameAnswerWhenTwoMonstersSwapPlacesInTheList()
        {
            var a = Box(600, 420, 200);
            var b = Box(650, 410, 200);
            var one = RoomScreen.LabelLifts(new[] { a, b }, Gap, Near, 0);
            var two = RoomScreen.LabelLifts(new[] { b, a }, Gap, Near, 0);
            Assert.AreEqual(one[0], two[1], 1e-4);
            Assert.AreEqual(one[1], two[0], 1e-4);
            // a tie (same height) goes by list order, so the same pair never trades places from frame to frame
            var t = RoomScreen.LabelLifts(new[] { Box(600, 420, 200), Box(650, 420, 200) }, Gap, Near, 0);
            Assert.AreEqual(0, t[0], 1e-4);
            Assert.Greater(t[1], 0);
        }

        [Test]
        public void DifferentWidthsAndTags()
        {
            // a short name sitting inside a long one's span, and a tagged (two-line) box over a plain one
            var longName = Box(640, 420, 300);
            var shortName = Box(600, 418, 60);
            var tagged = Box(700, 425, 120, 2 * H);
            var boxes = new[] { longName, shortName, tagged };
            var lifts = RoomScreen.LabelLifts(boxes, Gap, Near, 0);
            var placed = boxes.Select((r, i) => Lifted(r, lifts[i])).ToArray();
            for (int i = 0; i < 3; i++)
                for (int j = i + 1; j < 3; j++)
                    Assert.IsFalse(Overlap(placed[i], placed[j]), $"{i} and {j} still overlap");
            Assert.AreEqual(0, lifts[2], 1e-4, "the tagged one is lowest and stays");
            // a narrow name just past a wide one's end, farther than `near`: not lifted
            var apart = RoomScreen.LabelLifts(new[] { Box(640, 420, 300), Box(640 + 150 + Near + 31, 415, 60) }, Gap, Near, 0);
            Assert.AreEqual(0, apart[1], 1e-4);
            // within `near` sideways (not yet touching): lifted already
            var close = RoomScreen.LabelLifts(new[] { Box(640, 420, 300), Box(640 + 150 + 10 + 30, 415, 60) }, Gap, Near, 0);
            Assert.Greater(close[1], 0);
        }

        [Test]
        public void APileStopsAtTheTopEdge()
        {
            var boxes = new[] { Box(640, 50, 200), Box(650, 45, 200), Box(660, 40, 200) };
            var lifts = RoomScreen.LabelLifts(boxes, Gap, Near, 0);
            for (int i = 0; i < 3; i++) Assert.GreaterOrEqual(boxes[i].y - lifts[i], -1e-4, $"{i} left the screen");
        }

        [Test]
        public void ALiftSlidesAtItsCappedSpeed()
        {
            Assert.AreEqual(200 * 0.016f, RoomScreen.EaseLift(0, 44, 0.016f), 1e-4);
            Assert.AreEqual(44, RoomScreen.EaseLift(43.5f, 44, 0.016f), 1e-4, "never past the target");
            Assert.AreEqual(44 - 200 * 0.016f, RoomScreen.EaseLift(44, 0, 0.016f), 1e-4, "back down the same way");
            Assert.AreEqual(10, RoomScreen.EaseLift(10, 30, 0), 1e-4, "no time, no move");
        }
    }
}
