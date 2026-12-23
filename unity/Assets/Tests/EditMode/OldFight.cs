using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The night of 2026-12-22 changed what a click does (its hits leap from foe to foe), the crowd, the bosses' bars and the
    // choices of a run. The tests written before it check the rest of the rules with those switches off; the new fight's own
    // tests (MaskClimbJumpTests, MaskClimbCheatTests) turn them on with NewFight.On().
    [SetUpFixture]
    public class OldFight
    {
        [OneTimeSetUp] public void Off() => NewFight.Off();
        [OneTimeTearDown] public void Back() => NewFight.On();
    }

    public static class NewFight
    {
        static readonly int[] packs = PacksPerWave, size = PackSize, more = PackMore;
        static readonly float gap = PackGap, open = OpenLater;
        static readonly int full = RoadFull, small = SmallHp;
        static readonly float[] hp = RunHp, hit = RunHit, plainWind = PlainWind, bossWind = BossWind, plainHit = PlainHit, bossScale = BossScale;

        // Kept before the first Off(): without this the numbers may only be read at the first On(), when they are gone.
        static NewFight() { }

        public static void Off()
        {
            Jumping = Merged = Fusing2 = BossMarks = false;
            PacksPerWave = new[] { 6, 6, 7, 7 };
            PackSize = new[] { 5, 6, 6, 6 };
            PackMore = new[] { 0, 0, 0 };
            PackGap = 1.1f;
            OpenLater = Edge + 130;
            RoadFull = 34;
            SmallHp = 10;
            RunHp = new[] { 1, 1.45f, 2.1f, 2.35f, 2.8f, 3.4f };
            RunHit = new[] { 1, 1.4f, 1.65f, 1.65f, 1.8f, 2.1f };
            PlainWind = new[] { .8f, .75f, .6f };
            BossWind = new[] { .7f, .6f, .5f };
            PlainHit = new[] { .6f, .2f, .16f };
            BossScale = new[] { .5f, .3f, .28f };
            ShipEase();
        }

        public static void On()
        {
            Jumping = Merged = Fusing2 = BossMarks = true;
            PacksPerWave = packs;
            PackSize = size;
            PackMore = more;
            PackGap = gap;
            OpenLater = open;
            RoadFull = full;
            SmallHp = small;
            RunHp = hp;
            RunHit = hit;
            PlainWind = plainWind;
            BossWind = bossWind;
            PlainHit = plainHit;
            BossScale = bossScale;
            ShipEase();
        }
    }
}
