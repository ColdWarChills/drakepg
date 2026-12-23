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
        // Climbs 2 and 3 at depth 1 each open one road more (2026-12-22): the floors before their boss come a little softer, so a
        // new player learns the road and loses to the boss, if at all, not on floor 2. The same two tables, by floor.
        internal static float[] EntryWind, EntryHp;

        static MaskClimb() => ShipEase();

        /// <summary>The numbers the game ships with (bots put them back after a sweep).</summary>
        internal static void ShipEase()
        {
            // Measured at a person's pace (2026-12-22, `bots.dll first`): his own climb had a cast every 1.3 s, and the bots
            // had only been tried at .6 s. At 1.3 s, five sets of masks: a careless hand now wins 90 to 100 of 100 (was 48
            // to 96), one that clicks the biggest piece at once 63 to 93 (was 18 to 61). Before: .7 / .75 and .9 / .55 / .7.
            // 2026-12-23, with the slow blocks: .35, for whoever clicks anything stands longer among them.
            EaseWind = Jumping ? new[] { .35f, .35f, .35f, .4f } : new[] { .55f, .55f, .55f, .55f };
            // 2026-12-23, for the leaping hits (with EaseCrowd): a hand that clicks anything, once in 2 s, wins 95% of its
            // climbs (was 82%), one that mashes at 1.5 s 99% (was 93%); 240 runs each.
            // 2026-12-23, his "I can't distinguish any reason behind blocks": at .5 a plain monster took 2 hits and a big one 4 to
            // 6, while a lone block makes 4 to 10 and a three 30 to 40, so any click felled anything. At 2.4 a plain one takes 6 to
            // 12, a big one 17 to 36 (`bots.dll feel`), and their blows are softer for it (PlainHit).
            // Later that day blocks are pressed from the first second and the waves come steadier (Tougher 1, was .6): at 2.4 a hand
            // that mashes lost 3 climbs of 32 at 1.0 s and 5 at 1.5 s; at these none and 1 (`sw 32`, masks 0,1,2).
            EaseHp = Jumping ? new[] { 1.7f, 1.7f, 1.7f, 2 } : new[] { .6f, .6f, .6f, .7f };
            EaseBossHit = Jumping ? .38f : .45f;
            EaseBossHp = Jumping ? 2 : .55f;
            // Climb 2 at 1.3 s, 100 runs: the hand that clicks the biggest piece at once wins 39% of them (was 17%) and loses 46
            // of its 55 on floor 4 (was 30 of 75); a careless one wins 74% (was 58%); a careful one all but one, as before.
            EntryWind = new[] { .75f, .75f, .85f, 1f };
            EntryHp = new[] { .75f, .75f, .85f, 1f };
        }

        /// <summary>This climb is climb 1 at depth 1 (the way in): its eased numbers apply (not on the lesson floor).</summary>
        public bool Eased => plans != null && Setup.Tier == 1 && Depth == 1 && !LessonFloor;

        /// <summary>What a table of this floor says at depth 1: climb 1's own, or the entry's of climbs 2 and 3; else 1.</summary>
        float Soft(float[] first, float[] entry) => Eased ? first[Floor - 1] :
            plans != null && Setup.Tier > 1 && Depth == 1 ? entry[Floor - 1] : 1;

        /// <summary>A plain monster's own wind-up rate as it spawns: its climb's (PlainWind), eased at depth 1.</summary>
        float WindOf() => PlainWind[Setup.Tier - 1] * Soft(EaseWind, EntryWind);

        /// <summary>The share of its health a monster (not a boss) comes with on this floor.</summary>
        float HealthOf() => Soft(EaseHp, EntryHp);
    }
}
