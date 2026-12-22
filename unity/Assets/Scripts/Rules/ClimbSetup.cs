using System;

namespace Drakepg.Rules
{
    // Kept out of MaskClimb: the screen files import MaskClimb's statics, so new tables there would clash.
    public enum ClimbTwist { None, Stampede, Swarm, SlowHands, TwinLeaders, RearGuard, FullHand }

    // What a climb is played with. new MaskClimb(seed) is the old fixed climb; new MaskClimb(seed, setup) is this.
    [Serializable]
    public sealed class ClimbSetup
    {
        // 1 draws from Spire floors 1-10 (boss Thornheart), 2 from 11-20 (Stormcoil), 3 from 21-30 (Frostbinder).
        public int Tier = 1;
        // Three different mask ids (MaskClimb.Bow .. MaskClimb.Fang). Their order sets the opening row and the bag.
        public int[] Worn = { 0, 1, 2 };
        // Tests and bots only: the twists of floors 2, 3 and 4 (index 0 = floor 2), and at depth 2 or more floor 1's as a
        // fourth (index 3). Null or missing = drawn per climb.
        public ClimbTwist[] Twists;
        // What grows between climbs (ClimbProgress.Setup fills them). At their defaults the climb is today's.
        // Depth 1 is the climb as it is; each depth more is tougher, and from 2 floor 1 has a twist too.
        public int Depth = 1;
        // Per mask id, mastery steps taken (0 to 3): 1 starts it at level 2, 2 opens every floor with a pair of it, 3 its own line.
        public int[] Mastery;
        // The hero's steps (0 to 3 each), by ClimbGrowth.Slow, Sturdy, Mending, Picks.
        public int[] Hero;
        // A player's first climb (ClimbStore.Lessoned sets it; climb 1, depth 1 only): floor 1 teaches one thing a wave,
        // with a few slow monsters that hit softly and walk in at once; floor 2 has no twist and no chargers. False is
        // today's climb.
        public bool Lessons;
        // A run (2026-12-22, MaskClimb.Run.cs): row cards among the cards, two doors after a floor, spoils after the boss
        // and the next climb after them. False is one climb on its own, as before.
        public bool Run;
        // What the climbs before this one in the run found; null for a run's first climb.
        public ClimbKept Kept;
        // Row cards not found yet by this player (bit = RowCard): never dealt.
        public int Locked;
        // The worn mask that leads, in its own way (MaskClimb.Lead.cs); -1 for none.
        public int Lead = -1;
        // From the town (ClimbTown): the row card a run begins with (-1 none), how often its cards may be dealt again in this
        // climb, and a curse taken along for more ink (-1 none). None of them in a first climb's lessons.
        public int Print = -1, Redeals, Toll = -1;
        // Started or changed by a cheat (MaskClimb.Cheats.cs): this climb and those after it count for nothing.
        public bool Cheat;
    }

    public static class ClimbBook
    {
        public static readonly string[] MaskNames = { "Ranger", "Fire", "Necromancer", "Thorn", "Storm", "Frost", "Stone", "Shell", "Ram", "Fang" };
        // [mask, level-1]: the name and words of each level, 1 to 4. The offer after a floor shows [k, Levels[k]].
        public static readonly string[,] LevelNames = {
            { "Pierce the line", "Double shot", "Triple shot", "Through the pack" },
            { "Set foes alight", "Death burst", "Wildfire", "Inferno" },
            { "Reap souls", "Piercing souls", "Burning souls", "Drain life" },
            { "Thorns", "Snag", "Splinter", "Bramble" },
            { "Call lightning", "Chain bolt", "Thunderhead", "Tempest" },
            { "Chill", "Brittle", "Deep freeze", "Shatter" },
            { "Bulwark", "Mortar", "Rebuild", "Spikes" },
            { "Ward", "Snap back", "Thick shell", "Splinter shell" },
            { "Ram", "Head of steam", "Battering ram", "Trample" },
            { "Twin bite", "Carry through", "Savage", "Pack hunt" }
        };
        public static readonly string[,] LevelWords = {
            { "Arrows pass through enemies; a triple's through five.", "Fire a second arrow with every bow attack.",
              "Add a third arrow to each volley.", "Every arrow flies through the entire pack." },
            { "Fire burns enemies over time; a triple's burns hottest.", "Burning enemies explode when they die.",
              "Explosions set nearby enemies on fire.", "Explosions deal more than twice the damage." },
            { "Each cast curses its foe again, up to 3: its soul shoots 3, 7 or 12 times. Two souls at most.", "Soul shots pass through three enemies.",
              "Soul shots set enemies on fire.", "Each soul you take mends your weakest mask by 7." },
            { "Hits leave thorns. Smash or throw back the monster and they burst; kill it and they hit the one behind.", "Monsters with thorns walk slower.",
              "A burst also hits the monster behind.", "A burst leaves two thorns in the monster behind." },
            { "A pair calls a bolt on the farthest monster. It arcs to the leader. A triple is a pair, a little stronger.", "The arc also strikes every monster on the way for half.",
              "Bolts hit half again as hard.", "A pair calls two bolts." },
            { "Hits chill: the monster walks and swings slower.", "Chilled monsters take more from smashes and crashes.",
              "Chill lasts longer, and a pair stops the leader's swing.", "A chilled monster that dies hits everything behind it." },
            { "Half again the health; monsters swing at it first. Every cast mends your weakest mask by 6.", "Every cast mends 10.",
              "A cast brings a broken mask back first, with 12.", "A monster that swings at Stone takes 24." },
            { "A pair wards your weakest mask against its next swing; a triple wards all three.", "A warded swing is thrown back.",
              "Wards hold two swings.", "A ward that breaks hits the monsters near it for 30." },
            { "A single shoves the leader into the one behind. Singles in a row hit harder; a pair or triple ends the streak.", "The streak climbs to 5.",
              "Shoves throw and hit half again as hard.", "A shove's crash also hits the monster behind." },
            { "A pair bites the leader twice; the second bite hits double. A triple is a pair, a little stronger.", "A killing bite carries what is left into the next monster.",
              "The second bite hits triple.", "A pair also bites the monster behind the leader." }
        };

        // Each mask's third mastery step: one line of its own, making it more of what it already is.
        public static readonly string[] Signature = {
            "A triple fires one more arrow.",
            "A triple's fire burns hotter: 15 a tick, not 10.",
            "Three souls at once, not two.",
            "A triple leaves 6 thorns, not 4.",
            "A pair calls one more bolt.",
            "Chill lasts 2 seconds longer.",
            "Every cast mends 4 more.",
            "A triple's wards hold one more swing.",
            "A new streak starts at 2.",
            "A pair bites a third time."
        };
        // The same lines as an upgrade card between floors (for the rest of that climb): a short name for each.
        public static readonly string[] LineNames = {
            "Fourth arrow", "White heat", "Third soul", "Thicket", "Second storm",
            "Long winter", "Mason", "Hard shell", "Running start", "Third bite"
        };

        public static string JobName(MaskClimb.Job j) => j == MaskClimb.Job.Tank ? "Tank" : j == MaskClimb.Job.Physical ? "Physical" : "Magic";
        /// <summary>One plain line on the group size a mask is best cast in.</summary>
        public static string BestWords(int kind) => MaskClimb.BestOf[kind] switch
        {
            1 => "Best cast as single blocks",
            2 => "Best cast as pairs",
            _ => "Best cast as threes"
        };

        /// <summary>What a mask does when another casts a gold piece (MaskClimb.Team.cs).</summary>
        public static string AnswerWords(int kind) => kind switch
        {
            MaskClimb.Bow => "fires an arrow",
            MaskClimb.Fire => "sets one on fire",
            MaskClimb.Dead => "curses one",
            MaskClimb.Thorn => "sticks in a thorn",
            MaskClimb.Storm => "calls a bolt",
            MaskClimb.Frost => "chills one",
            MaskClimb.Stone => $"mends the weakest mask by {MaskClimb.AnswerMend}",
            MaskClimb.Shell => "wards the weakest mask",
            MaskClimb.Ram => "shoves the nearest back",
            _ => "bites the nearest"
        };

        /// <summary>A curse in two words, beside the row.</summary>
        public static readonly string[] CurseNames = { "Frozen blocks", "Hidden next", "Hard doors", "Short row" };
        /// <summary>What a curse does to the row, in one line (MaskClimb.Finds.cs).</summary>
        public static string CurseWords(ClimbCurse c) => c switch
        {
            ClimbCurse.Frozen => "Every sixth block falls frozen",
            ClimbCurse.Blind => "The next block is hidden",
            ClimbCurse.HardDoors => "Only hard doors",
            _ => $"The row holds {MaskClimb.ShortSlots} blocks"
        };
        /// <summary>The curse a depth brings (null: none of its own).</summary>
        public static ClimbCurse? CurseOf(int depth)
        {
            int i = depth - MaskClimb.CurseFrom;
            return i >= 0 && i <= (int)ClimbCurse.ShortRow ? (ClimbCurse?)i : null;
        }

        /// <summary>What each mask does when the big block is cast, on every monster in sight (MaskClimb.Big.cs).</summary>
        public static readonly string[] BigWords = { "an arrow into everyone", "sets everyone on fire", "three curses on everyone",
            "six thorns in everyone", "a bolt on everyone", "chills and stops everyone", "mends every mask by half, a broken one stands up",
            "two wards on every mask", "throws everyone back", "three bites at the nearest" };

        public static string TwistName(ClimbTwist t) => t switch
        {
            ClimbTwist.Stampede => "Stampede",
            ClimbTwist.Swarm => "Swarm",
            ClimbTwist.SlowHands => "Slow hands",
            ClimbTwist.TwinLeaders => "Twin leaders",
            ClimbTwist.RearGuard => "Rear guard",
            ClimbTwist.FullHand => "Full hand",
            _ => ""
        };

        public static string TwistWords(ClimbTwist t) => t switch
        {
            ClimbTwist.Stampede => "Every wave is led by a charger, lighter than the usual heavy. Not the boss's wave.",
            ClimbTwist.Swarm => "Half again as many monsters, each weaker.",
            ClimbTwist.SlowHands => "Blocks come a quarter slower.",
            ClimbTwist.TwinLeaders => "The first two of every wave are heavy.",
            ClimbTwist.RearGuard => "A bigger heavy walks at the back and drives the tougher line in front faster.",
            ClimbTwist.FullHand => "The row starts full and blocks come faster.",
            _ => ""
        };

        // The Spire floor (Tower.FloorDef) of each tier's last boss and its mid boss (0 = none).
        public static readonly int[] Boss = { 10, 20, 30 };
        /// <summary>How many roads lead to the masks in a climb (MaskClimb.Roads.cs): one, two, then all around.</summary>
        public static int RoadsOf(int tier) => MaskClimb.StageRoads[Math.Max(1, Math.Min(3, tier)) - 1];
        /// <summary>The stage in two words, for the city's bar and the moment the climb opens.</summary>
        public static string RoadWords(int roads) => roads <= 1 ? "One road" : roads == 2 ? "Two roads" : "Three roads";
        public static readonly int[] MidBoss = { 0, 15, 25 };
        // The mask the first win of each tier gives.
        public static readonly int[] Prize = { MaskClimb.Thorn, MaskClimb.Storm, MaskClimb.Frost };
    }
}
