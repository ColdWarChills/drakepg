using System;

namespace Drakepg.Rules
{
    // Climb 1 at depth 1 is the way in (2026-12-21: he played two sessions and won no climb, while the skilled bot won
    // every one and a player who mashes and seldom defends almost none). Easy in, hard to master: a clumsy player reaches
    // the Thornheart nearly always, and one who defends now and then wins most climbs. Deeper climbs and climbs 2 and 3
    // are as they were. Read only in a setup climb of tier 1 at depth 1, never on the first climb's lesson floor, which
    // keeps its own numbers. Tuned with ClimbStreamBot's three players; fewer places at the masks, a wider swing gap, more
    // mending, a softer charge, a slower boss wind-up and a softer plain hit were tried and moved little (or only the
    // Frost and Shell set), so they are not here.
    // Internal statics so the bots can sweep them (ClimbStreamBot.Ease); the game never changes them.
    public sealed partial class MaskClimb
    {
        // A plain monster's wind-up rate by floor (Foe.Haste): a longer wind-up, so fewer swings land.
        internal static float[] EaseWind;
        // The monsters' health by floor (not the boss's): floors 1 to 3 eased, floor 4's escort as it was.
        internal static float[] EaseHp;
        // The Thornheart's hit and health.
        internal static float EaseBossHit, EaseBossHp;

        static MaskClimb() => ShipEase();

        /// <summary>The numbers the game ships with (bots put them back after a sweep).</summary>
        internal static void ShipEase()
        {
            // Measured at a person's pace (2026-12-22, `bots.dll first`): his own climb had a cast every 1.3 s, and the bots
            // had only been tried at .6 s. At 1.3 s, five sets of masks: a careless hand now wins 90 to 100 of 100 (was 48
            // to 96), one that clicks the biggest piece at once 63 to 93 (was 18 to 61). Before: .7 / .75 and .9 / .55 / .7.
            EaseWind = new[] { .55f, .55f, .55f, .55f };
            EaseHp = new[] { .6f, .6f, .6f, .7f };
            EaseBossHit = .45f;
            EaseBossHp = .55f;
        }

        /// <summary>This climb is climb 1 at depth 1 (the way in): its eased numbers apply (not on the lesson floor).</summary>
        public bool Eased => plans != null && Setup.Tier == 1 && Depth == 1 && !LessonFloor;

        /// <summary>A plain monster's own wind-up rate as it spawns: its climb's (PlainWind), eased on climb 1 at depth 1.</summary>
        float WindOf() => PlainWind[Setup.Tier - 1] * (Eased ? EaseWind[Floor - 1] : 1);
    }
}
