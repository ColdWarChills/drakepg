namespace Drakepg.Rules
{
    // The roads (2026-12-22, his "early on it could be simillar to crusaders quest, later on it moves on to radial. Just a
    // different mode/stage"): every climb is fought on a stage of its own, and each stage has one road more.
    //  - Climb 1, one road: everything comes from the right, at the first mask of the row.
    //  - Climb 2, two roads: from the right and from the left, at the two ends of the row. The middle mask is safe.
    //  - Climb 3, three roads: from all around. The far road comes at the middle mask, so none is safe.
    // The row, the blocks and every other rule are the same on all three; a cast goes down one road (MaskClimb.Crowd.cs).
    public sealed partial class MaskClimb
    {
        public const int MostRoads = 3;
        // By climb. Internal so the bots can sweep it (StageRoads:2,2,2 is the climb of before); the game never changes it.
        internal static int[] StageRoads = { 1, 2, 3 };
        /// <summary>How many roads lead to the masks: the climb's own (ClimbBook.RoadsOf); one in the old fixed climb. Set
        /// from outside only by a test key that shows another stage. The same seed, roads and clicks give the same fight.</summary>
        public int Roads { get; set; } = 1;
        /// <summary>Monsters come from more than one side. Setting it: two roads, or one.</summary>
        public bool TwoSided { get => Roads > 1; set => Roads = value ? 2 : 1; }

        /// <summary>The road a monster is on: 0 from the right, 1 from the left, 2 the far one (always 0 with one road).</summary>
        public int RoadOf(Foe e) => Group(e);
        int Group(Foe e) => Roads < 2 ? 0 : e.Side < 0 ? 1 : e.Side == 0 && Roads > 2 ? 2 : 0;

        // Which mask a road comes at first, then the next ones as they break: places in the row (worn[0] on the right).
        static readonly int[][] RowFrom = { new[] { 0, 1, 2 }, new[] { 2, 1, 0 }, new[] { 1, 0, 2 } };

        /// <summary>The places in the row a road comes at, the first one first.</summary>
        public static System.Collections.Generic.IReadOnlyList<int> From(int road) => RowFrom[road];
        /// <summary>The place in the row a road comes at while every mask stands.</summary>
        public static int MetFirst(int road) => RowFrom[road][0];

        int lastSide = -1;
        // The road with the fewest standing gets the next monster; on a tie the next one round from the last. Never the random
        // stream, so the draws are the same on every stage.
        int NextSide()
        {
            int right = 0, left = 0, far = 0;
            foreach (var o in Pack)
            {
                if (o.Hp <= 0) continue;
                int w = o.Small ? 1 : 3;
                if (o.Side > 0) right += w; else if (o.Side < 0 || Roads < MostRoads) left += w; else far += w;
            }
            if (Roads < MostRoads) return lastSide = right < left ? 1 : left < right ? -1 : lastSide > 0 ? -1 : 1;
            int best = 0, least = int.MaxValue, side = lastSide;
            for (int n = 0; n < MostRoads; n++)
            {
                side = side > 0 ? 0 : side == 0 ? -1 : 1;
                int w = side > 0 ? right : side < 0 ? left : far;
                if (w < least) { least = w; best = side; }
            }
            return lastSide = best;
        }
    }
}
