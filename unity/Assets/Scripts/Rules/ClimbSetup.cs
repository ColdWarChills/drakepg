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
            { "Leaping arrow", "Double shot", "Triple shot", "Five arrows" },
            { "Set foes alight", "Death burst", "Wildfire", "Inferno" },
            { "Reap souls", "Piercing souls", "Burning souls", "Drain life" },
            { "Thorns", "Snag", "Splinter", "Bramble" },
            { "Call lightning", "Chain bolt", "Thunderhead", "Tempest" },
            { "Chill", "Brittle", "Deep freeze", "Shatter" },
            { "Bulwark", "Mortar", "Rebuild", "Spikes" },
            { "Ward", "Snap back", "Thick shell", "Splinter shell" },
            { "Ram", "Head of steam", "Battering ram", "Trample" },
            { "Never lets go", "Carry through", "Hungry", "Pack hunt" }
        };
        // One short line each (2026-12-23, for the leaping hits; he reads no more): what one sees happen, never a sum.
        public static readonly string[,] LevelWords = {
            { "Its arrow leaps from one to the next.", "Two arrows, each its own way.", "Three arrows at once.", "Five arrows at once." },
            { "Whoever it hits keeps burning. Three light a bonfire.", "Burning ones explode when they fall.", "Explosions set everyone near on fire.",
              "Explosions hit twice as hard." },
            { "Who falls to it leaves a soul that shoots for you.", "Each soul shot strikes three times.", "Souls set what they hit on fire.",
              "Each soul also mends your weakest mask." },
            { "Its blocks grow by themselves. Three grow a hedge in their way.", "Thorns slow whoever wears them.", "Six thorns in one burst at once.",
              "Bursting thorns stick in the next one." },
            { "A pair calls a storm cloud. It strikes again and again.", "The lightning strikes everyone on its way.", "Lightning hits half again as hard.",
              "The cloud strikes twice each time." },
            { "Whoever it hits is slower. Two lay ice on the road.", "Chilled ones take harder hits.", "Chill lasts longer; a pair stops a swing.",
              "Chilled ones shatter over all behind them." },
            { "Monsters go for it first. Each cast mends a mask.", "Each cast mends more.", "A cast brings back a broken mask.",
              "Whoever hits Stone is hurt." },
            { "A pair shields one mask for a moment, a triple all three.", "A shield throws the attacker back.", "Shields hold two blows.",
              "A breaking shield hits everyone near." },
            { "Shoves a big one back into the others.", "Shoves in a row grow harder for longer.", "Shoves throw farther and hit harder.",
              "A shove also hits the one behind." },
            { "Bites one until it falls, then the next.", "A killing bite carries on into the next.", "One it fells costs it no bite.",
              "A second wolf hunts along." }
        };

        // Each mask's third mastery step: one line of its own, making it more of what it already is.
        public static readonly string[] Signature = {
            "A triple fires one more arrow.",
            "A triple burns hotter.",
            "Three souls shoot at once, not two.",
            "A triple leaves half again the thorns.",
            "The cloud strikes one more each time.",
            "Chill lasts 2 seconds longer.",
            "Each cast mends even more.",
            "A triple's shields hold one more blow.",
            "Its first shove is as hard as the second.",
            "One more wolf hunts along."
        };
        // The same lines as an upgrade card between floors (for the rest of that climb): a short name for each.
        public static readonly string[] LineNames = {
            "Fourth arrow", "White heat", "Third soul", "Thicket", "Second storm",
            "Long winter", "Mason", "Hard shell", "Running start", "Third bite"
        };

        /// <summary>What a cast leaves on the road (MaskClimb.Things.cs), by its mask ("" for one that leaves nothing).</summary>
        public static readonly string[] ThingNames = { "", "Bonfire", "", "Hedge", "Storm cloud", "Ice", "", "", "", "" };

        public static string JobName(MaskClimb.Job j) => j == MaskClimb.Job.Tank ? "Tank" : j == MaskClimb.Job.Physical ? "Physical" : "Magic";
        /// <summary>One plain line on the group size a mask is best cast in.</summary>
        /// <summary>The number of joined blocks a mask is for, and what for: what they put on the road, where they put something.</summary>
        public static string BestWords(int kind) => MaskClimb.Jumping && MaskClimb.LeavesAt(kind) > 0 ? kind switch
        {
            MaskClimb.Fire => "Three light a bonfire",
            MaskClimb.Thorn => "Three grow a hedge",
            MaskClimb.Storm => "Two call a cloud",
            _ => "Two lay ice"
        }
        : kind == MaskClimb.Thorn && MaskClimb.Jumping ? "Grows into threes" : MaskClimb.BestOf[kind] switch
        {
            1 => "Strong alone",
            2 => "Best in pairs",
            _ => "Best in threes"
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
            MaskClimb.Shell => "shields the weakest mask",
            MaskClimb.Ram => "shoves the nearest back",
            _ => "bites the nearest"
        };

        // Two masks fused have a name of their own: how the one is, what the other throws. The higher rank throws.
        static readonly string[] FusedAs = { "Swift", "Burning", "Cursed", "Thorny", "Lightning", "Freezing", "Mending", "Shielding", "Ramming", "Biting" };
        static readonly string[] FusedInto = { "arrows", "flames", "souls", "thorns", "lightning", "frost", "stones", "shells", "rams", "fangs" };
        static readonly int[] FusedRank = { 10, 5, 4, 6, 7, 3, 0, 1, 2, 9 };
        /// <summary>The name of two masks fused into one ("Burning arrows").</summary>
        public static string FusedName(int a, int b) => FusedRank[a] >= FusedRank[b] ? FusedAs[b] + " " + FusedInto[a] : FusedAs[a] + " " + FusedInto[b];

        // What each mask brings into a pair, as one sees it. The Ranger brings only its number of arrows, so a pair with it says
        // what the other one brings. Lightning and shields come from joined blocks only.
        static readonly string[] FusedDoes = { "", "burns", "frees souls", "plants thorns", "calls lightning",
            "chills", "mends a mask", "shields a mask", "shoves back", "bites" };
        static bool FromPairs(int kind) => kind == MaskClimb.Storm || kind == MaskClimb.Shell;
        /// <summary>What every fusion does: said once, under the title of the choice.</summary>
        public const string FusedJoin = "Their blocks join each other.";
        /// <summary>What fusing these two does, in two short sentences.</summary>
        public static string FusedWords(int a, int b) => FusedJoin + "\n" + FusedAdds(a, b);
        /// <summary>What this pair alone adds, in one, no two pairs alike (2026-12-23: "Cursed arrows" and "Cursed flames"
        /// said the same).</summary>
        public static string FusedAdds(int a, int b)
        {
            int one = FusedRank[a] >= FusedRank[b] ? a : b, two = one == a ? b : a;
            string who = FromPairs(two) && (FromPairs(one) || FusedDoes[one].Length == 0) ? "Every pair" : "Every cast";
            string does = FusedDoes[one].Length == 0 ? FusedDoes[two]
                : FromPairs(one) == FromPairs(two) ? $"{FusedDoes[one]} and {FusedDoes[two]}"
                : FromPairs(one) ? $"{FusedDoes[two]}, a pair {FusedDoes[one]}" : $"{FusedDoes[one]}, a pair {FusedDoes[two]}";
            return $"{who} {does}.";
        }

        /// <summary>A curse in two words, beside the row.</summary>
        public static readonly string[] CurseNames = { "Frozen blocks", "Hidden next", "Hard floors", "Short row" };
        /// <summary>What a curse does to the row, in one line (MaskClimb.Finds.cs).</summary>
        public static string CurseWords(ClimbCurse c) => c switch
        {
            ClimbCurse.Frozen => "Every sixth block falls frozen",
            ClimbCurse.Blind => "The next block is hidden",
            ClimbCurse.HardDoors => "Only the hardest floors",
            _ => $"The row holds {MaskClimb.ShortSlots} blocks"
        };
        /// <summary>The curse a depth brings (null: none of its own).</summary>
        public static ClimbCurse? CurseOf(int depth)
        {
            int i = depth - MaskClimb.CurseFrom;
            return i >= 0 && i <= (int)ClimbCurse.ShortRow ? (ClimbCurse?)i : null;
        }

        /// <summary>What a round this deep brings that the one before had not: a name of a word or two ("" for the first).</summary>
        public static string DepthName(int depth) => depth < 2 ? "" : depth == 2 ? "More shields" : CurseOf(depth) is ClimbCurse c ? CurseNames[(int)c] : "Tougher";
        /// <summary>The same in one line.</summary>
        public static string DepthWords(int depth) => depth < 2 ? "" : depth == 2 ? "One more shield in every wave" : CurseOf(depth) is ClimbCurse c ? CurseWords(c) : "Tougher monsters";

        /// <summary>What each mask does when the big block is cast, on every monster in sight (MaskClimb.Big.cs).</summary>
        public static readonly string[] BigWords = { "an arrow into everyone", "sets everyone on fire", "three curses on everyone",
            "six thorns in everyone", "a bolt on everyone", "chills and stops everyone", "mends every mask by half, a broken one stands up",
            "two shields on every mask", "throws everyone back", "three bites at the nearest" };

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
            ClimbTwist.FullHand => "The row starts full.",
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
