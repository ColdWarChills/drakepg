using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    public sealed class BlockLink
    {
        public string Rule, Name, Text;
        public static BlockLink For(ItemDef item) =>
            item != null && Db.Data.Blocks.Links.TryGetValue(item.Id, out var link) ? link : null;
    }

    public sealed class Necromancy
    {
        public string Item;
        public int Limit, Strikes, MaxStrikes;
        public double First, Stagger, Interval, Power, Call, Ready, Sweep;
    }

    public sealed class Archery
    {
        public BlockWeapon Weapon;
        public int Marks;
        public BowShot[] Shots;
    }

    public sealed class BowShot
    {
        public string Name, Text;
        public double[] Power;
        public int[] Targets;
    }

    /// <summary>The block fight's data (src/data/blocks.ts, Db.Data.Blocks).</summary>
    public sealed class BlockData
    {
        public Necromancy Necromancy;
        public Archery Ranger;
        public Dictionary<string, BlockLink> Links = new Dictionary<string, BlockLink>();
        public string Potion;
        public int Slots, Opening;
        public double PotionRest, Drop, FastDrop, FastCast, QuickCast, Turn, Hands, Focus, Slow, Refill, Unlock,
            Refund, Flow, PocketRest, Defend, Rest, CleanRest, CleanFocus, Shield, GuardTime, Haste;
        /// <summary>Seconds the next monster of a chain walks in.</summary>
        public double WalkIn = 1.2;
        /// <summary>Monsters of a line in sight behind the one in front (the rest wait past the edge).</summary>
        public int Sight = 2;
        /// <summary>How much of a hit reaches the monsters behind the one in front, by reach (BlockMove.Reach).</summary>
        public BlockReach Reach = new BlockReach();
        /// <summary>Blocks of slot 1, 2 and 3 in the bag (a charm's Bag replaces it).</summary>
        public int[] Bag = { 3, 3, 3 };
        /// <summary>The hero's knob: a scale on the damage of every run and Special.</summary>
        public double Play = 1;
        /// <summary>A pick of three when the hero owns every book it could offer gives the monster's own gold times this (Rules/BlockBooks.cs PickGold).</summary>
        public double PickGold = 1;
        public Dictionary<string, BlockEncounter> Fights;
        /// <summary>Seconds an ordinary move of a monster with no Fights entry takes to cast (a boss: BossCast).</summary>
        public double DefaultCast = 7.2, BossCast = 7.6;
        /// <summary>The main game's map fights by kind (normal, tough, guard, boss): HP and damage scales, block fights only (BlockMain.Start).</summary>
        public Dictionary<string, BlockScale> Main = new Dictionary<string, BlockScale>();
        /// <summary>
        /// The Spire's floors by flight (thornwood, fen, frostfang): a scale on the floor monster's HP and damage on top of Main,
        /// its damage rising by Rise a floor up the flight; `boss` in place of the flight's on a Heroic boss floor. Block fights only (BlockMain.Floor).
        /// </summary>
        public Dictionary<string, BlockScale> Tower = new Dictionary<string, BlockScale>();
        public Dictionary<string, BlockClass> Classes;
        public List<BlockCharm> Charms = new List<BlockCharm>();
        public Dictionary<string, BlockRoadDef> Roads = new Dictionary<string, BlockRoadDef>();
        /// <summary>What a status does in the block fight on top of (or instead of) its story meaning, by status id.</summary>
        public Dictionary<string, BlockStatus> Statuses = new Dictionary<string, BlockStatus>();
        /// <summary>The opening's stream of monsters and its two stages (Rules/OpeningRun.cs).</summary>
        public BlockStream Stream;
        public SpellTraining Training;
        public BlockDefeat Defeat;

        /// <summary>The menu's single fights: those with a room.</summary>
        public IEnumerable<string> Singles => Fights.Where(p => p.Value.Room != null).Select(p => p.Key);

        /// <summary>
        /// A monster's cast times: its own Fights entry, else the one rule for every other monster (DefaultCast, a boss
        /// BossCast, no moves by name: a wind-up or a move with no power is QuickCast, as for every monster).
        /// </summary>
        public BlockEncounter EncounterOf(MonsterDef m) =>
            Fights != null && Fights.TryGetValue(m.Id, out var e) ? e : new BlockEncounter { Cast = m.Boss ? BossCast : DefaultCast };

        public BlockCharm Charm(string id) =>
            Charms.FirstOrDefault(c => c.Id == id) ?? throw new Exception($"Unknown block charm: {id}");
    }

    /// <summary>A status's block-fight line: the words the fight shows, and the numbers behind them.</summary>
    public sealed class BlockStatus
    {
        /// <summary>The block fight's own line for the status (shown where the fight shows statuses).</summary>
        public string Text;
        /// <summary>The carrier's cast runs this much faster (-0.2: 20% slower).</summary>
        public double Cast;
        /// <summary>Hits and ticks with no element on the carrier deal this much more (0.25: 25% more).</summary>
        public double Taken;
    }

    /// <summary>
    /// A scale on a monster's HP and damage (1: its own), and how a map fight splits it into a line: Each &gt; 0 makes a line of
    /// copies of the monster sharing its scaled HP, about Each HP a monster (at most Most of them); 0 keeps one monster.
    /// </summary>
    public sealed class BlockScale
    {
        public double Hp = 1, Damage = 1, Each;
        public int Most = 1;
        /// <summary>The Spire only (BlockData.Tower): the damage scale grows by this much a floor above the flight's first.</summary>
        public double Rise;
    }

    /// <summary>
    /// What a hit's reach does to the monsters behind the one in front, by place in the line (0 the one in front).
    /// Through: every hit, Through[place]. Far: a kind's run of n reaches Far[n - 1][place]; a Special FarSpecial[place].
    /// </summary>
    public sealed class BlockReach
    {
        public double[] Through = { 1, .6, .35 };
        public double[][] Far = { new double[] { 1 }, new double[] { 1, .5 }, new double[] { 1, .5, .5 } };
        public double[] FarSpecial = { 1, 1, 1 };
    }

    /// <summary>
    /// Dimensions and duration of the paper finish. No effect on battle time or damage.
    /// </summary>
    public sealed class BlockDefeat
    {
        public float Cut, Tear, SmallTime, Hole, SmallHole, ThrowPx, SmallThrowPx;
    }

    /// <summary>
    /// The opening (src/data/blocks.ts `stream`): monsters set out on a clock while the line has room (Cap alive: the front
    /// one and those on the way), Every s after the last group began, PackGap s apart in a pack, at once while fewer than
    /// Least are alive. Reach in place of BlockData.Reach; Drop the block feed; Counter blocks a clean Defend deals; a small one
    /// is drawn Small its size and hits SmallHit as hard.
    /// </summary>
    public sealed class BlockStream
    {
        public double Drop = .83, Every = 2.6, PackGap = .55, Small = .7, SmallHit = .5;
        /// <summary>A small one's casts take this share of their time.</summary>
        public double SmallCast = 1;
        public double Stagger, Approach;
        public float StartX, StartGap, Beyond, Contact, Push, QuickGather;
        public float Zoom, HeroX, FloorY;
        public int Counter = 2, Cap = 5, Least = 2;
        /// <summary>Nothing dies unseen: one that set out less than `Unseen` s ago is never hurt below `Floor` HP (Spare on).</summary>
        public bool Spare;
        public double Floor = 1, Unseen = .5;
        /// <summary>At most this many big ones in the line at once.</summary>
        public int Bigs = 2;
        public BlockReach Reach = new BlockReach();
        public Dictionary<string, BlockStreamStage> Stages = new Dictionary<string, BlockStreamStage>();
        public Dictionary<string, BlockPatrol> Patrols = new Dictionary<string, BlockPatrol>();
        public BlockFast Fast;
    }

    /// <summary>
    /// A map fight after the opening (src/data/blocks.ts `stream.patrols`): the met monster (its HP x `Hp`, the only one that
    /// pays) and its followers in `Waves`. The first wave walks in with it; each later wave sets out `Every` s after the last
    /// one of the wave before it set out (default BlockStream.Every), at once if the line is empty, at most Stream.Cap in the
    /// line, as a new group does in the opening (BlockFight's stream clock). `FollowerHp`
    /// scales every follower's HP; `Cast` every cast time. `Followers`: the older one-wave form.
    /// </summary>
    public sealed class BlockPatrol
    {
        public double Hp, Cast;
        public double FollowerHp = 1;
        /// <summary>A met monster's own leader scale in place of Hp (one whose resists make it last much longer than the rest).</summary>
        public Dictionary<string, double> LeaderHp;
        public double? Every;
        public List<List<string>> Waves;
        public List<string> Followers;

        /// <summary>The waves as written (or Followers as one wave).</summary>
        public List<List<string>> AllWaves => Waves ?? (Followers != null ? new List<List<string>> { Followers } : new List<List<string>>());
    }

    /// <summary>
    /// Fights on the quick feed (BlockFight.FastHand: every map fight once the opening's Thornwood is cleared). A story boss
    /// there has its HP and damage scaled on top of its kind's map numbers; an Elite leads its zone's patrol with its HP x
    /// EliteHp and damage x EliteDamage (alone in a zone without one, BlockMain.Start). The slow feed (warrior, rogue) keeps its own.
    /// </summary>
    public sealed class BlockFast
    {
        public double BossHp = 1, BossDamage = 1, EliteHp = 1, EliteDamage = 1;
    }

    /// <summary>One stage of the opening: its picture, seed, cast scale, the monsters in the line at the start, the first hand and the roster.</summary>
    public sealed class BlockStreamStage
    {
        public string Name, Art;
        public uint Seed;
        public double Cast = 1;
        /// <summary>A scale on a big one's blow (a small one's is BlockStream.SmallHit).</summary>
        public double Hit = 1;
        public int Start = 3;
        public int[] Hand;
        public List<BlockStreamGroup> Roster = new List<BlockStreamGroup>();
    }

    /// <summary>A big monster with its HP, or a pack of small ones with theirs.</summary>
    public sealed class BlockStreamGroup
    {
        /// <summary>Seconds after the group before it set out that this one sets out (default BlockStream.Every).</summary>
        public double? Gap;
        public string Big;
        public double Hp;
        public List<string> Small;
        public List<double> Hps;
    }

    public sealed class BlockEncounter
    {
        public string Room;
        public double Cast;
        public Dictionary<string, double> Moves = new Dictionary<string, double>();
    }

    /// <summary>What a class can ever own (lists that grow), its stat points, its starting build and its chests.</summary>
    public sealed class BlockClass
    {
        public Dictionary<string, int> Points;
        /// <summary>
        /// One number for all the class's own hits (its kinds' and Specials' power; not the weapon's swing, statuses or heals):
        /// the weapon kinds are worth the same in every hand, so each class's strength is set here, and its moves keep their
        /// sizes against each other.
        /// </summary>
        public double Hits = 1;
        public List<BlockMove> Kinds = new List<BlockMove>();
        public List<BlockMove> Specials = new List<BlockMove>();
        public List<BlockWeapon> Weapons = new List<BlockWeapon>();
        public BlockLoadout Start;
        /// <summary>Chests[tier - 1]: what that tier's chest gives, in order.</summary>
        public List<List<BlockDrop>> Chests = new List<List<BlockDrop>>();

        public BlockMove Kind(string id) =>
            Kinds.FirstOrDefault(k => k.Id == id) ?? throw new Exception($"Unknown block kind: {id}");
        public BlockMove Special(string id) =>
            Specials.FirstOrDefault(k => k.Id == id) ?? throw new Exception($"Unknown block Special: {id}");
        public BlockWeapon Weapon(string id) =>
            Weapons.FirstOrDefault(k => k.Id == id) ?? throw new Exception($"Unknown block weapon: {id}");
    }

    /// <summary>A kind (slots 1 to 3) or a Special. Arrays are by run size (1, 2, 3); a Special has one entry.</summary>
    public sealed class BlockMove
    {
        public string Id, Name, Element, Status, Icon, Text, Weave, Job, Guide;
        /// <summary>Which monsters of the line its hits reach: near (the one in front, the default), through (less on each
        /// one behind) or far (a bigger run or a Special also lands on those behind). BlockData.Reach has the numbers.</summary>
        public string Reach;
        /// <summary>The skill whose book gives this kind or Special in the main game (the hero owns it once he knows the skill); null: not from a book.</summary>
        public string Book;
        /// <summary>A Special that comes with this kind of its class (Icestorm with Frost): owned with it, never offered alone.</summary>
        public string With;
        /// <summary>A kind's tile colour, 0xRRGGBB.</summary>
        public int? Dye;
        public int[] Pattern, Turns;
        public double[] Power, Odds, Guard, Heal;
        /// <summary>Hits of Power each, by run size (null: one).</summary>
        public int[] Hits;
        /// <summary>Seconds the enemy's cast is pushed back, by run size.</summary>
        public double[] Delay;
        /// <summary>Seconds the next block comes sooner, by run size.</summary>
        public double[] Haste;
        /// <summary>Seconds of Focus given back, by run size (a Special: its one entry).</summary>
        public double[] Focus;
        /// <summary>Blocks of the first kind dropped into the row at once, by run size (from outside the bag; a full row loses them).</summary>
        public int[] Bring;
        /// <summary>Blocks drawn from the bag into the row at once, by run size (the next ones, sooner; a full row loses them).</summary>
        public int[] Pull;
        /// <summary>After a run of 3 of it, the next block to drop is the same kind (the Echo Stone's rule on one book).</summary>
        public bool Echo;
        /// <summary>Hits this much harder on an enemy at half HP or less (0.35: 35%).</summary>
        public double Low;
        public bool Self, Shield;
        /// <summary>Its hits are Blunt (a monster weak to Blunt takes more).</summary>
        public bool Blunt;
        public Apply Extra;
        public Payoff Payoff;
        /// <summary>Other statuses that fire the Payoff too, with its bonus (Cut: Poisoned or Exposed).</summary>
        public string[] Also;
        /// <summary>Touches only the hero (no attack, no status on the enemy): may be played while the next monster walks in.</summary>
        public bool Harmless => Power == null && (Status == null || Self) && (Extra == null || Extra.Self);
    }

    /// <summary>A weapon's rule: the swing and how it changes the row.</summary>
    public sealed class BlockWeapon
    {
        public string Id, Name, Icon, Text;
        /// <summary>Which monsters of the line a swing reaches: near the one in front, through all in sight (Reach.Through),
        /// far (thrown) the one in front and the next at a far run of 2's share (Reach.Far[1]).</summary>
        public string Reach;
        /// <summary>The item the hero holds (its art is the weapon's picture); null keeps the class's own.</summary>
        public string Item;
        public double Swing, Power;
        public int Strikes = 1;
        /// <summary>A run of exactly this size hits Bonus harder (0 = none).</summary>
        public int Run;
        public double Bonus;
        /// <summary>A landed swing brings the next block Haste sooner.</summary>
        public bool BoltHaste;
        /// <summary>A single block played brings the next block Haste sooner.</summary>
        public bool SingleHaste;
        /// <summary>A Special fired drops this many blocks of the first kind at once, from outside the bag (0 = none).</summary>
        public int Burst;
        /// <summary>A strike that lands may set this status on the monster it hit (Odds a strike, for Turns); null = none (Darts: poison).</summary>
        public string Status;
        public double Odds;
        public int Turns;
        /// <summary>Its swings are Blunt (the Maul): harder on a monster weak to Blunt.</summary>
        public bool Blunt;
        /// <summary>A run of 3 also pushes the monster's cast back this many seconds (the Maul; 0 = none).</summary>
        public double Delay;
        /// <summary>A run of 3 or a Special gives this many seconds of Focus back (the Orb; 0 = none).</summary>
        public double Focus;
    }

    /// <summary>A block-only item; two slots in a build.</summary>
    public sealed class BlockCharm
    {
        public string Id, Name, Icon, Text;
        /// <summary>Replaces the bag's counts of slot 1, 2 and 3.</summary>
        public int[] Bag;
        /// <summary>A stop (a fight) opens with this many more blocks, of the first kind, after the drawn ones (not from the bag).</summary>
        public int Extra;
        /// <summary>A rule switch the fight reads with BlockBuild.Has (job 2: "echo").</summary>
        public string Rule;
    }

    /// <summary>A build by ids: three kinds for slots 1 to 3, a Special, a weapon, up to two charms.</summary>
    public sealed class BlockLoadout
    {
        public List<string> Kinds = new List<string>();
        public string Special, Weapon;
        public List<string> Charms = new List<string>();

        public BlockLoadout Clone() => new BlockLoadout
        {
            Kinds = new List<string>(Kinds), Special = Special, Weapon = Weapon, Charms = Charms != null ? new List<string>(Charms) : new List<string>(),
        };
    }

    /// <summary>A chest's prize. Type: kind, special, weapon or charm.</summary>
    public sealed class BlockDrop
    {
        public string Type, Id;
        public override string ToString() => Type + ":" + Id;
    }

    public sealed class BlockRoadDef
    {
        public string Name;
        public int Potions = 3;
        public List<BlockStop> Stops = new List<BlockStop>();
        public BlockStop Camp;
        /// <summary>Tiers[tier - 1].</summary>
        public List<BlockTier> Tiers = new List<BlockTier>();
    }

    /// <summary>A stop: one line of monsters in a room (Elite: an affix that makes each of them an Elite).</summary>
    public sealed class BlockStop
    {
        public string Name, Room, Elite;
        public List<string> Monsters = new List<string>();
    }

    public sealed class BlockTier
    {
        /// <summary>Levels every monster moves up the Spire's curve.</summary>
        public int Level;
        /// <summary>A scale on every monster's HP after the move.</summary>
        public double Hp = 1;
        public List<string> Twists = new List<string>();
        public BlockStop End;
    }
}
