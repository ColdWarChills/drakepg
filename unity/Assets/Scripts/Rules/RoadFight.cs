using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>What happened on the road since the screen last looked (RoadFight.Events; the screen empties the list).</summary>
    public enum RoadCue
    {
        /// <summary>Who strikes by himself, now (X: where it lands; a shooter's shot is in Shots).</summary>
        Blow,
        /// <summary>Who does his skill of Size, in the moment of the press. By: it comes once more by itself, nobody has pressed (else -1).</summary>
        Act,
        /// <summary>Who lost Amount at X. By: the hero's number in the team, -1 a monster. Size: 0 his own blow, 1 to 4 a skill; on a
        /// hero 1: a heavy blow.</summary>
        Hurt,
        /// <summary>A shot of Look (Size, By) came down at X, Amount px over the road.</summary>
        Land,
        /// <summary>Who is out of the fight (a monster: Amount scraps of paper fall from it). Size: the skill that felled it, 0 none.</summary>
        Fall,
        /// <summary>The next ones come running (Size: which wave); Amount 1: the giant is among them.</summary>
        Wake,
        /// <summary>A block came into the row (Who: its id; Size 4: a round one); blocks joined (Who: the first one's id, Size).</summary>
        Deal, Grew,
        Won, Lost,
        /// <summary>A big one (Who) draws back and the ring closes round it; its heavy blow falls (Amount: what the wall let through of it).</summary>
        Rear, Smash,
        /// <summary>Its ring broke before it closed: an arrow struck Who.</summary>
        Broken,
        /// <summary>Stone's wall held Amount of what Who struck (Size 1: a heavy blow); the wall bursts under it.</summary>
        Stopped, Crumbled,
        /// <summary>The wall went up at the right moment: Who flies back along the road and knocks down whoever stands there.</summary>
        Sent,
        /// <summary>One that died in Fire's skill (Who) bursts at X; Size: how many went before it in the same chain.</summary>
        Pop,
        /// <summary>Thorn gave a hero (Who) Amount of his health back; one who had fallen gets up again.</summary>
        Healed, Risen,
        /// <summary>Who stands frozen now, by Frost's skill of Size.</summary>
        Frozen,
        /// <summary>A heavy blow (Who's) goes as lightning into all of them; a flame on the road at X (Amount: its lane) burns Who and is out.</summary>
        Thunder, Caught,
        /// <summary>The cards of the third level (RoadPicks.cs). Stone's block lies in the row again (Who: its id); his wall rolls down the road from X.</summary>
        Back, Rolls,
        /// <summary>A small one that Ram felled (Who) flies into the big one with the id Amount and strikes it in a moment (Struck).</summary>
        Thrown, Struck,
        /// <summary>A frozen one bursts at X; Who slips on the ice that Frost left on the road.</summary>
        Shards, Slips,
        /// <summary>So many (Amount) of Ranger's arrows stick in Who now; five of them burst.</summary>
        Sticks, Quills,
        /// <summary>The second weapons of those he takes in (RoadArms.cs). Ram's hook has pulled so many (Amount) into one heap at X; Who is too heavy for
        /// Frost's line and is only jerked; Who comes down on the others, Amount px to both sides.</summary>
        Heaped, Jerked, Slammed,
        /// <summary>The cards of the seventh level (RoadForks.cs). The road shakes from X on, Amount px far; a second wall of Size stands; whoever bites freezes, all
        /// three strike twice as fast, for Amount seconds; Who falls on the ones round him, Amount px to both sides; Who is nailed down.</summary>
        Quake, Second, Skin, Sap, Toppled, Nailed,
        /// <summary>The Toad's trick (RoadToad.cs). Its tongue (Who's) has the small one with the id Amount; that one is in its belly now, Size of them; it bursts
        /// with Size in it, Amount px far; one of them (Who) flies out at the three, or comes out alive as it falls (Amount: the Toad's id; Size: which of them).</summary>
        Licked, Gulped, Burst, Spat, Spilt,
        /// <summary>The Boar (RoadBoar.cs): the small one with the id Amount sticks on the spikes of Who (Size: so many are on it now); where the ball of Who and Size
        /// small ones comes to lie at X it flies apart, Amount px round it.</summary>
        Spiked, Strewn,
        /// <summary>The Revenant (RoadHelmet.cs): the helmet of Who sits back to front; its blow comes down on its own, Size of them, Amount px behind it. Who is knocked
        /// away by one of its own, Amount (what fells it comes right after).</summary>
        Wrong, Blunder, Swept,
        /// <summary>The raccoons in one coat (RoadCoat.cs): the lowest, Amount, is knocked out from under the others, Size of them still stand; Who is empty, and
        /// Amount steps out of it; all Size of them go over, Amount px far; there they lie, on Size others; Who is flat under them.</summary>
        Knocked, Undressed, Topples, Timber, Flat,
        /// <summary>The Bogmother (RoadMother.cs): she tips over on her back for Amount seconds, and Size small ones come to help her up; back on her feet she came down
        /// on Size of them (each is then told as flat, Amount: under whom).</summary>
        Tipped, Upright,
        /// <summary>Stone's frying pan (RoadPan.cs): his block (Who: Stone, Size) tosses Amount small ones up before X; Who flies up from X, as the Size-th of them
        /// (0 the first), onto the head of Amount (-1: it comes down on the road); it comes down at X, in the pile on Amount's head as the Size-th from below (-1:
        /// in none); it slides off Amount's head, alive, and gets up on the road at X.</summary>
        Toss, Tossed, Splat, Slides,
        /// <summary>The Lurker (RoadHoop.cs): Who snaps at its tail and is a hoop, for Amount seconds (Size 1: right round the three, 0: back along the road); it lets go at
        /// X and Z and is dizzy for Amount seconds, Size of its own lie there.</summary>
        Hoop, Dizzy,
        /// <summary>The hyena (RoadFace.cs). His face sticks on Who (X, Z) for Amount seconds (Size: his block's, By: his seat); Who runs to the brawl with the id Amount, as the
        /// Size-th there (0 the first); it is thrown out of the brawl with the id Amount at X and Z as the Size-th (what fells it comes right after); the brawl with the id Who is
        /// over at X and Z, Amount were in it.</summary>
        Faced, Piles, Tumbles, Brawled,
        /// <summary>A big one (Who) takes one of its own for the hero: it turns round to the one with the id Amount, who wears the face (its own id: it wears it itself; Size 1:
        /// it runs back through them); then its heavy blow comes down among them at X and Z, Amount px far, on Size of them (on itself: 0 px).</summary>
        Fooled, Slaps,
        /// <summary>His box has landed at X and Z and stands there for Amount seconds (Who: its brawl's id, Size: his block's, By: his seat); it springs up and throws Size of
        /// them (Who, X and Z as before).</summary>
        Boxed, Sprung,
        /// <summary>The Mammoth (RoadSneeze.cs): its sneeze met a wall that had just gone up and comes back from it, over Size of its own, Amount px behind it (By: whose wall).</summary>
        Blown,
        /// <summary>The hare (RoadHare.cs). Size joined of the hero in the seat By have woken him (Who); he leaps and comes down at X and Z in Amount seconds, as big as Size (0: at
        /// home again), by the blocks of By (-1: his own; Look: with his stamp or his bell); he has come down there and flattened whoever stood Amount px round it (Look: Stamp, or
        /// Little for one of the two small ones); Who, felled by it, flies on from X and Z as the paper plane with the id Amount, the Size-th of them (0 the first).</summary>
        Woken, Leaps, Stamped, Folded,
        /// <summary>His bell (RoadBell.cs), Who, has come down at X and Z, as big as Size, over Amount small ones; it tips over there and Amount fall out.</summary>
        Rung, Tipsover,
        /// <summary>The mosquito (RoadMosquito.cs, RoadStraw.cs). By himself he (Who) sets out for the one with the id Amount, at X and Z (Size 1: it cannot hit back); Who is stung at X
        /// and Z (Size: his block's, 0: by himself; Amount 1: it could not hit back; Look: Sting, Straw or Swarm); a block of his goes off for Amount seconds, its first sting at X and Z
        /// (Look as before); so many (Amount) of those it is about cannot hit back, most of them by the doing of the hero in the seat By (-1: of none of them); out of what he has
        /// drunk Who gets Amount of his health back (Size: the block it is from, 0 none; By: his seat).</summary>
        Darts, Stung, Flurry, Feast, Fed,
        /// <summary>His cards. Who has to scratch itself for Amount seconds; Who has slapped at him and hit itself; for Amount seconds every hit of all three gives health (Size).</summary>
        Itchy, Slapped, Treat,
        /// <summary>The llama (RoadLlama.cs). Who (at X and Z) wears one of his hats now, as the Amount-th on the thread (0 the first; Size: his block's); the hero in the seat By has
        /// struck Who with a block of Size, and Amount others feel it along the thread (0: it was alone on it; Size 0: Stone's wall throws them all up); the thread with the id Who is
        /// torn (Amount still wore a hat; By: whose block it was, -1: nobody's); Who has lost its hat, alive; Who stumbles for Amount seconds, Size 1: it falls on its nose.</summary>
        Tied, Tugged, Torn, Untied, Tripped,
        /// <summary>His cards. Wool is round the hands of Who for Amount seconds, and its blow does not come; the hat of Who sits over its eyes for Amount seconds. His round block: he
        /// (Who) stands there without his wool for Amount seconds (0: it has grown again).</summary>
        Bound, Blinded, Shorn,
        /// <summary>His scarf (RoadScarf.cs) lies round the other two and holds for Amount blocks; the next one pressed takes the other along, as big as Size. Who is dragged along
        /// now, as big as Size, by the hero in the seat By.</summary>
        Scarfed, Dragged,
        /// <summary>The raccoon with the sack has fallen (RoadFinds.cs): the weapon with the number Size lies there.</summary>
        Dropped,
        /// <summary>One in Frost's ice slides off for Amount seconds, struck by Stone's hockey stick (By) with Size joined (RoadStick.cs).</summary>
        Pucked,
        /// <summary>Fire's block (By) has set this chilli plant alight for Amount seconds (Size 3: the big one; RoadChilli.cs).</summary>
        Lit,
        /// <summary>An arrow of Ranger's (By, Look) has struck the hyena's dartboard (Who): it bursts Amount px round it. The board is gone (Amount 1: his arrows broke it; RoadBoard.cs).</summary>
        Pinned, Unpinned
    }

    public readonly struct RoadEvent
    {
        public readonly RoadCue Cue;
        public readonly RoadLook Look;
        public readonly int Who, By, Size;
        public readonly double Amount, X;
        /// <summary>Where X says a place on the ground: px towards us from the line of the road (RoadUnit.Gz; on the road 0).</summary>
        public readonly double Z;
        /// <summary>A hit that comes from one of Fire's dead that burst, not from the skill itself.</summary>
        public readonly bool Burst;
        /// <summary>A hit it shrugged off for the most part (RoadStop.Dull).</summary>
        public readonly bool Dull;
        /// <summary>A sting: which block of the mosquito's it belongs to (RoadFlurry.Id), 0: none, he is there by himself.</summary>
        public readonly int Block;
        public RoadEvent(RoadCue cue, int who = 0, double x = 0, int size = 0, double amount = 0, int by = -1, RoadLook look = RoadLook.Arrow, bool burst = false, bool dull = false, double z = 0, int block = 0)
        { Cue = cue; Who = who; X = x; Z = z; Size = size; Amount = amount; By = by; Look = look; Burst = burst; Dull = dull; Block = block; }
    }

    public enum RoadAct { None, Blow, Skill }

    /// <summary>A hero or a monster on the road. X is where the feet are, px along the road.</summary>
    public sealed partial class RoadUnit
    {
        public int Id;
        /// <summary>A hero: his number in the team (0 in front). A monster: -1.</summary>
        public int Seat = -1;
        public bool Foe => Seat < 0;
        /// <summary>A hero: his mask's number. A monster: its number in RoadKits.Foes.</summary>
        public int Kind;
        public RoadKit Kit;
        /// <summary>A hero: which weapon he holds, 0 his first one, 1 the second, 2 the third (RoadGains.Holds).</summary>
        public int Arm;
        /// <summary>A hero: which of the two cards of his third level he wears, 0 none (RoadGains.Picks).</summary>
        public int Pick;
        public RoadFoeKind Of;
        public double X, Wide, Hp, MaxHp, Might;
        /// <summary>How near the eye it walks, -1 to 1 (drawing only).</summary>
        public double Lane;
        /// <summary>px walked so far (the legs go by it) and whether it walks right now.</summary>
        public double Walked;
        public bool Walking, Down;
        /// <summary>What it is doing: it raises for `Wind` seconds, the blow falls (Struck), it comes back for `Tail` seconds.</summary>
        public RoadAct Doing;
        public double T, Wind, Tail;
        public bool Struck;
        /// <summary>The skill's size, 1 to 3; 4: his round block's.</summary>
        public int Size;
        /// <summary>A hero: how often he was made stronger, his own blocks used since the last round one came.</summary>
        public int Steps, Used;
        /// <summary>A big one: what its heavy blow takes from each of them, seconds until the next, and whether that is the one it raises now.</summary>
        public double Heavy, HeavyIn;
        public bool Big;
        /// <summary>It comes charging: its ring closes by the way it still has (`run`: px a second).</summary>
        public bool Rams;
        internal double way, run;
        /// <summary>It is still far off and runs (RoadFight.Yonder).</summary>
        public bool Hurries;
        /// <summary>It has not charged yet and it is not its turn (RoadFight.ItsTurn): until then it comes creeping nearer, `creeps` px a second, `crept` px so far.</summary>
        public bool Creeps => creeps > 0;
        internal double creeps, crept;
        /// <summary>px it had before it when it wanted to charge for the first time.</summary>
        internal double from;
        /// <summary>It stands in its place behind the other big ones, farther off than they strike from otherwise (RoadFight.HeavyFar): it strikes from there.</summary>
        internal bool queues;
        /// <summary>On the heroes' page: he takes another weapon, and this one stands too near for it (RoadYard).</summary>
        internal bool gives;
        /// <summary>Since when it has wanted to draw back (under 0: it does not), and in which tick it last asked whether it may.</summary>
        internal double wants = -1;
        internal int asked = -9;
        /// <summary>Ram: how far he is out before his place, px (RoadFight.StepCharge).</summary>
        public double Out;
        internal double outFrom, outTo, outHits, outMost;
        internal readonly HashSet<int> rammed = new HashSet<int>();
        /// <summary>Frozen: seconds left, of. Until then it does nothing and takes twice as much.</summary>
        public double Ice, IceOf;
        /// <summary>Seconds until the next flame on the road can catch it.</summary>
        internal double burnt;
        /// <summary>Sent back by the wall: seconds it still flies low along the road. `doomed`: that was its end, it falls once it lies.</summary>
        public double Rolls;
        internal bool doomed;
        /// <summary>A monster: arrows of Ranger's that stick in it. Ram: as how big his last run counted, and when that was.</summary>
        public int Quills;
        internal int fury;
        internal double furyAt = -99;
        /// <summary>When the roots on the road prick it again.</summary>
        internal double pricked;
        /// <summary>When it fell.</summary>
        internal double fell;
        public double Cool, Fast = 1;
        /// <summary>Thrown up: seconds left, of.</summary>
        public double Air, AirOf;
        /// <summary>px still to be pushed (right is over 0).</summary>
        public double Shove;
        public double Dealt;
        /// <summary>A hero: how much health he has given back, to himself too; and what blows would have taken from the three that he stopped: with his wall, with
        /// ice, with a hat over their eyes, or by breaking a ring. Only counted, for the board after the fight.</summary>
        public double Healed, Blocked;
        /// <summary>What the arrows in the air will take from it.</summary>
        internal double meant;

        /// <summary>How far a blow is raised, 0 to 1; how much of its strike is still to be seen, 1 to 0.</summary>
        public double Gather => Doing == RoadAct.None || Struck ? 0 : Math.Min(1, T / Math.Max(.001, Wind));
        public double Strike => Doing == RoadAct.None || !Struck ? 0 : Math.Max(0, 1 - (T - Wind) / Math.Max(.001, Tail));
        /// <summary>How high it is off the road, px.</summary>
        public double High
        {
            get
            {
                if (line != null) return 4 * Swing * (1 - Swing) * line.High;
                if (Air <= 0 || AirOf <= 0) return 0;
                double u = 1 - Air / AirOf;
                return 4 * u * (1 - u) * 220 * AirOf * AirOf;
            }
        }
    }

    public enum RoadLook { Arrow, LongArrow, Spark, FireBall, GreatArrow, Sun, Bolt, Spine, Shard, Spike, RainArrow, Seed, Paste, Face, Box, Stamp, Bell, Little, Plane, Sting, Straw, Swarm, Spit, Pepper }

    /// <summary>Something in the air, from (X0, Y0) to (X1, Y1) in Time.</summary>
    public sealed class RoadShot
    {
        public int Id, By, Size;
        public RoadLook Look;
        /// <summary>Where it is: px along the road and over it; px towards us from its line (RoadUnit.Gz, on the road 0).</summary>
        public double X, Y, Z;
        public double X0, Y0, Z0, X1, Y1, Z1, High, T, Time, Wait;
        public double Power, Radius;
        /// <summary>Attacked from all sides: which way it was sent out (RoadUnit.Turn).</summary>
        public double Turn;
        /// <summary>Whom it is meant for: it follows him.</summary>
        internal RoadUnit aim;
        /// <summary>A bolt: through how many it still goes, and who has it behind him.</summary>
        internal int left;
        internal readonly List<int> hit = new List<int>();
        /// <summary>A seed: also a big one feels it whole.</summary>
        internal bool whole;
        /// <summary>Which press of the fight it comes from (RoadLlama.cs).</summary>
        internal int press;
        /// <summary>The hyena's face or box (RoadFace.cs): who will run to it, settled at the press; the big ones beside the box; whose ring it breaks; it jumps on afterwards.</summary>
        internal List<RoadUnit> sure, near;
        internal RoadUnit fools;
        internal bool passes;
        /// <summary>The dartboard it flies to (RoadBoard.cs).</summary>
        internal RoadTarget board;
        /// <summary>A bolt: those it has still to come past.</summary>
        internal List<RoadTarget> boards;
    }

    public sealed class RoadBlock
    {
        public int Id;
        /// <summary>Whose it is: his number in the team.</summary>
        public int Seat;
        /// <summary>His round one: another skill, and it joins with nobody.</summary>
        public bool Round;
        /// <summary>Seconds until it has slid to its place: before that it joins nobody.</summary>
        public double Slide;
        /// <summary>The finished three it belongs to (0: none): that one stays as it is, whatever comes to lie beside it.</summary>
        internal int three;
    }

    /// <summary>
    /// The road fight (2026-12-23, his "followed crusaders quest and build from it"). Three heroes walk to the right and strike by
    /// themselves; every block is its hero's one skill, two or three joined are the same skill bigger. Since 2026-12-24 (his "when I
    /// press on a block it shoots, it shouldn't wait ... more monsters, faster ... things like that that makes me decide when and
    /// what to use") a press goes off in the same moment, the monsters come running wave after wave, and each skill has its moment:
    ///  - A big one draws back and a ring closes round it; then a heavy blow falls on all three.
    ///  - Stone's wall stands for half a second and holds what falls on it. Up while a ring closes it waits for that blow; up in its
    ///    last moment it also sends the striker back along the road.
    ///  - Fire's ball burns the thickest crowd, and a small one that dies in it bursts and burns the ones right beside it: two on
    ///    the run, a whole pack once it stands.
    ///  - Ranger's arrows go into the one who draws back and break his ring, else into the biggest.
    /// What falls leaves paper (RoadGains); a mask made stronger with it hits harder and gets a round block of his own.
    /// Plain rules, no Unity: the screen (Game/Screens/RoadScreen.cs) calls Step, reads the lists and empties Events.
    /// </summary>
    public sealed partial class RoadFight
    {
        const int Bow = 0, Fire = 1, Stone = 6;

        /// <summary>px between two heroes, and where the one in front sets out; px a second they walk, and run while nobody is near; seconds
        /// between two blocks; places in the row.</summary>
        public const double Gap = 152, Start = 300, Pace = 175, Run = 330, Every = 1.05;
        /// <summary>A fast fight (RoadStop.Fast; the designer's "do some fast paced", 2026-12-25): seconds between two blocks; so many times as fast the three walk,
        /// strike by themselves, and the monsters run. A ring takes as long to close as ever.</summary>
        public const double FastEvery = .55;
        const double FastFeet = 1.6, FastHands = 1.5, FastFoes = 1.35;
        /// <summary>Seconds between two blocks in this fight.</summary>
        public double Beat => Stop.Fast ? FastEvery : Every;
        /// <summary>px before the one in front: as far as the picture goes (RoadStage) a skill reaches.</summary>
        public const double View = 1380;
        /// <summary>They come from here, beyond the edge of the picture also when he has moved it farther off. A monster farther off than Yonder
        /// runs so much faster, and as much farther apart: they are there no later than from the edge of the near picture, and as close together.</summary>
        const double Edge = 1700, Yonder = 640, Hurry = 2.4;
        /// <summary>From here on a charging one draws back: the way it runs while its ring closes. Until it is its turn it creeps nearer, so many px a second, slower the
        /// nearer it is: nobody stands still out there, and there is always a way left to run.</summary>
        const double Charges = 1100, Creep = 60;
        public const int Places = 9;
        /// <summary>A round block's skill, where the others say 1, 2 and 3.</summary>
        public const int Round = 4;

        // --- The three skills, for one, two and three joined; the last one is the round block's ---

        /// <summary>Stone's wall: seconds it stands; how far before it they are thrown back as it comes up, how long they fly.</summary>
        public static readonly double[] WallTime = { .5, .8, 1.2, 3 };
        static readonly double[] ShoveFar = { 130, 180, 240, 340 }, ShoveUp = { .34, .48, .62, .8 };
        /// <summary>The striker sent back: how hard (times Stone's might), px a second and seconds he flies along the road.</summary>
        static readonly double[] BackHits = { 26, 36, 48, 26 };
        const double BackSpeed = 1150, BackTime = .5;
        /// <summary>Fire's ball: how far from its middle it burns, how hard, how long it flies and how high. A small one that dies in it bursts
        /// so many seconds later and burns the ones beside it so far, that hard.</summary>
        static readonly double[] BallWide = { 30, 100, 230 }, BallHits = { 3, 7.5, 16.25 }, BallTime = { .13, .15, .18 }, BallHigh = { 40, 60, 80 };
        public const double PopWide = 45, PopIn = .07;
        const double PopHits = 3;
        /// <summary>Ranger's arrows, into the biggest one and then the next: how many, how hard each.</summary>
        static readonly int[] Arrows = { 1, 3, 8 };
        const double ArrowHits = 4;
        /// <summary>Fire's sun burns everybody in sight.</summary>
        const double SunHits = 12.5, SunTime = .4;
        /// <summary>Ranger's great arrow goes into the biggest one, whole.</summary>
        const double GreatHits = 30;

        /// <summary>What a mask's block does to the one it hits, as the number over him says it: one, two, three joined or the round one, with so much
        /// might, with this weapon. (Stone's: what it does to a striker sent back.)</summary>
        public static double Does(int kind, int size, double might, int arm = 0)
        {
            int n = Math.Min(size, Round) - 1;
            bool other = (arm == 1 || arm == 2 && kind == Thorn) && size < Round;
            // (With the pan: what the toss costs each. What they cost the one they come down on: Splats.)
            if (kind == Stone && arm == 2 && size < Round) return might * TossHits;
            if (other && (kind == Ram || kind == Thorn || kind == Frost || kind == Hyena)) return might * OtherDoes(kind, size);
            if (kind == Hare) return might * (other ? BellHits : StampHits)[n];
            // (What one sting takes, or one gulp; how many a block has: Pricks.)
            if (kind == Mosquito) return might * (size >= Round ? SwarmHits : other ? DrinkHits : StingHits);
            // (What it costs each to be tied; his scarf strikes nobody.)
            if (kind == Llama) return other ? 0 : might * TieHits;
            switch (kind)
            {
                case Stone: return might * (other ? StormHits : BackHits[n]);
                case Fire: return might * (size >= Round ? SunHits : other ? FlameHits : BallHits[n]);
                case Ram: return might * RamHits[n];
                case Thorn: return might * RootHits[n];
                case Frost: return might * IceHits[n];
                case Hyena: return might * FaceHits[n];
                default: return might * (size >= Round ? GreatHits : other ? BoltHits[n] : ArrowHits);
            }
        }

        // --- The monsters ---

        /// <summary>The next wave sets out once half of the last one is down (never sooner than Least after it), or after so many seconds.</summary>
        const double WaveEvery = 4, Least = .9;
        const int Few = 3;
        /// <summary>The same in a fast fight: one wave runs into the next, but no more come while so many stand.</summary>
        const double FastWave = 2.2, FastLeast = .6;
        const int FastMost = 36;
        /// <summary>So many bite at once; the ones behind them push up. px between two of them, and between two on the run: there a burst does
        /// not reach the next one, in the pack it does.</summary>
        const int Biters = 6;
        const double Rank = 25, Apart = 72;
        /// <summary>From so far away a heavy blow still reaches them. No ring closes in fewer seconds.</summary>
        const double HeavyFar = 330, Shortest = 1.2;

        public readonly List<RoadUnit> Heroes = new List<RoadUnit>(), Foes = new List<RoadUnit>();
        public readonly List<RoadShot> Shots = new List<RoadShot>();
        public readonly List<RoadBlock> Row = new List<RoadBlock>();
        public readonly List<RoadEvent> Events = new List<RoadEvent>();
        /// <summary>The fight of the road this is (RoadKits.Road).</summary>
        public readonly RoadStop Stop;
        /// <summary>The hero half of the blocks belong to.</summary>
        public readonly int Leader;
        /// <summary>By his mask's number, whose three joined blocks lie there first because he or his weapon is new (-1: nobody's).</summary>
        public readonly int Shows = -1;
        public bool Won { get; private set; }
        public bool Lost { get; private set; }
        public double Time { get; private set; }
        /// <summary>Seconds the one in front stood still.</summary>
        public double Stood { get; private set; }
        /// <summary>Seconds until the next block comes, 0 to Beat.</summary>
        public double NextBlock { get; private set; }
        /// <summary>The giant, once he has come.</summary>
        public RoadUnit Boss { get; private set; }
        /// <summary>No damage (cheat).</summary>
        public bool Safe;
        /// <summary>Seconds Stone's wall still stands. It waits for the blow whose ring closed as it went up.</summary>
        public double Wall { get; private set; }
        /// <summary>The size of the block it came from.</summary>
        public int WallSize { get; private set; }
        /// <summary>The one whose ring closes now, only ever one.</summary>
        public RoadUnit Closing { get; private set; }
        /// <summary>Scraps of paper that fell so far.</summary>
        public int Paper { get; internal set; }
        /// <summary>Heavy blows that fell, how many of them the wall held whole, how many strikers it sent back, how many rings an arrow broke.</summary>
        public int Smashes { get; private set; }
        public int Walled { get; private set; }
        public int Sent { get; private set; }
        public int Broken { get; private set; }
        /// <summary>Waves that have come; how many monsters the fight has (its giant's helpers not counted), how many of them fell.</summary>
        public int Waves { get; private set; }
        public readonly int Many;
        public int Fell { get; private set; }
        /// <summary>The same by how much there is to do about each (RoadFoeKind.Share): what the line at the top fills with.</summary>
        public int Felled { get; private set; }
        /// <summary>Heavy blows each mask stopped, by its number: held whole or broken off. What the first rings teach goes by it.</summary>
        public readonly int[] Stops = new int[RoadKits.Kinds];
        /// <summary>How much each kind of monster took from the team: what to say when it is lost.</summary>
        public readonly double[] Took = new double[RoadKits.Foes.Length];

        readonly Random random;
        readonly List<int> pack = new List<int>();
        // Whose round blocks come next.
        readonly List<int> rounds = new List<int>();
        // Who died in Fire's skill and bursts next.
        readonly List<(double at, double x, double z, int link, int size, double power)> pops = new List<(double, double, double, int, int, double)>();
        int ids = 1, wallSeat;
        // `wall`: the wall's own seconds; past them it only still stands for the blow of `waits`. `ring`: when the next ring may begin.
        double wave = .25, last = -9, help, ring, wall;
        int ticks;
        RoadUnit waits;
        // How many stood there as the last wave had come; paper of the small ones that is not a whole scrap yet.
        int came;
        double scraps;

        /// <summary>`stop`: which fight of the road. `steps`: how often each mask was made stronger, `arms`: which weapon each holds, both by its
        /// number (RoadGains), `fresh`: who has something new to show, `picks`: which card of the third level each wears. `apart`: px between two of
        /// them before they set out; the ones behind close up on the way.</summary>
        public RoadFight(RoadKit[] team = null, RoadStop stop = null, int seed = 1, int[] steps = null, int[] arms = null, double apart = Gap, int fresh = -1, int[] picks = null, int[] forks = null, int find = -1)
        {
            random = new Random(seed);
            Stop = stop ?? RoadKits.Road[0];
            NextBlock = Beat;
            var kits = new List<RoadKit>(team ?? RoadKits.First);
            kits.Sort((a, b) => a.Place.CompareTo(b.Place));
            Leader = RoadKits.Leader(kits);
            for (int i = 0; i < kits.Count; i++)
            {
                var k = kits[i];
                int s = steps != null && k.Kind < steps.Length ? steps[k.Kind] : 0;
                double hp = Math.Round(k.Hp * RoadGains.Power(s));
                Heroes.Add(new RoadUnit
                {
                    Id = ids++, Seat = i, Kind = k.Kind, Kit = k, Arm = arms != null && k.Kind < arms.Length ? Math.Min(arms[k.Kind], RoadFinds.Most(k)) : 0, X = Around ? Start : Start - i * apart, Wide = k.Wide, Hp = hp, MaxHp = hp, Might = k.Might * RoadGains.Power(s),
                    ring = Around, SpotX = Around ? Spots[i % 3].x : 0, SpotZ = Around ? Spots[i % 3].z : 0,
                    // His first round block comes with the first block of his that is used.
                    Steps = s, Used = k.Calls - 1, Cool = .25 * i, Pick = picks != null && k.Kind < picks.Length && s >= RoadGains.PickAt ? picks[k.Kind] : 0,
                    Fork = forks != null && k.Kind < forks.Length && s >= RoadGains.ForkAt ? forks[k.Kind] : 0
                });
            }
            hare = Heroes.Find(h => h.Kind == Hare);
            mosquito = Heroes.Find(h => h.Kind == Mosquito);
            llama = Heroes.Find(h => h.Kind == Llama);
            foreach (var w in Stop.Waves) foreach (var (_, many) in w) Many += many;
            if (find >= 0 && find < RoadFinds.All.Length && Stop.Waves.Length > 0) { Loot = find; Many++; }
            if (Stop != RoadKits.Road[0] && Heroes.Exists(h => h.Kind == fresh)) Shows = fresh;
            FirstRow();
        }

        /// <summary>How much of it is done, 0 to 1: of the monsters, or of the giant.</summary>
        public double Done
        {
            get
            {
                if (Won) return 1;
                foreach (var w in Stop.Waves) foreach (var (kind, _) in w) if (RoadKits.Foes[kind].Boss) return Boss == null ? 0 : 1 - Math.Max(0, Boss.Hp / Boss.MaxHp);
                return Math.Min(1, Fell / (double)Many);
            }
        }

        // --- The row ---

        void FirstRow()
        {
            // Seven lie there from the first second, as in the video of Crusaders Quest he sent. In the road's first fight three of the
            // leader's are joined, and behind them is how three are made: the next one that comes is the leader's too, and taking out
            // the one before it joins them. Later every fight deals its own, somebody of each among them.
            // (On the heroes' page all of them are there, and no row.)
            if (Heroes.Count > 3) return;
            int a = Leader, b = (Leader + 1) % Heroes.Count, c = (Leader + 2) % Heroes.Count;
            bool lesson = Stop == RoadKits.Road[0] || Heroes.Count < 3;
            Refill();
            var first = lesson ? new List<int>(Heroes.Count < 3 ? new[] { a, a, a } : new[] { a, a, a, b, a, a, c }) : Deal(Shows < 0 ? 7 : 4);
            if (Shows >= 0)
            {
                // What is new about him is seen with three joined, or with single ones if his card is about those.
                int s = Heroes.FindIndex(h => h.Kind == Shows);
                var others = first.FindAll(o => o != s);
                // (A weapon made for two: what one block of the other one's does with it.)
                if (Pair(Heroes[s]) is RoadUnit p) first.InsertRange(0, Heroes[s].Kind == Stone ? new[] { p.Seat, s, s } : Heroes[s].Kind == Thorn ? new[] { s, s, p.Seat } : new[] { s, p.Seat, p.Seat });
                // (The hare's is that another one's three wake him.)
                else if (Shows == Hare) first.InsertRange(0, new[] { a, a, a });
                // (The mosquito's: how he falls upon those another one holds for him.)
                else if (Shows == Mosquito && Held() is int x && x >= 0) first.InsertRange(0, new[] { x, s, s });
                // (The llama's: what one block of another one's does once he has tied them together.)
                else if (Shows == Llama && !Singles(Heroes[s])) first.InsertRange(0, new[] { s, s, Marksman() });
                else if (Singles(Heroes[s]) && others.Count > 1) first = new List<int> { s, others[0], s, others[1], s, others[others.Count > 2 ? 2 : 0], s };
                else first.InsertRange(0, new[] { s, s, s });
            }
            foreach (int s in first)
            {
                if (lesson && Row.Count > 2) pack.Remove(s);
                Row.Add(new RoadBlock { Id = ids++, Seat = s });
            }
            Grown(Sizes());
            if (!lesson) return;
            pack.Remove(a);
            pack.Add(a);
        }

        /// <summary>So many from the top of the pack, at least one of each hero.</summary>
        List<int> Deal(int many)
        {
            var r = pack.GetRange(pack.Count - many, many);
            pack.RemoveRange(pack.Count - many, many);
            for (int s = 0; s < Heroes.Count; s++)
            {
                if (r.Contains(s)) continue;
                // In the place of one of the leader's, or of whoever is there twice.
                int at = r.LastIndexOf(Leader);
                if (at < 0 || r.IndexOf(Leader) == at) at = r.FindLastIndex(o => r.IndexOf(o) != r.LastIndexOf(o));
                pack.Remove(s);
                pack.Insert(random.Next(pack.Count + 1), r[at]);
                r[at] = s;
            }
            return r;
        }

        /// <summary>Twelve blocks, six of them the leader's, shuffled; dealt out before the next twelve come.</summary>
        void Refill()
        {
            for (int s = 0; s < Heroes.Count; s++)
            {
                if (Heroes[s].Down) continue;
                for (int i = 0; i < (s == Leader ? 6 : 3); i++) pack.Add(s);
            }
            for (int i = pack.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (pack[i], pack[j]) = (pack[j], pack[i]);
            }
        }

        void StepRow(double dt)
        {
            Settle(dt);
            if (Row.Count >= (Awaits ? Places - 1 : Places)) { NextBlock = Math.Min(NextBlock, Beat / 3); return; }
            NextBlock -= dt;
            if (NextBlock > 0) return;
            NextBlock += Beat;
            int seat = Answer();
            bool round = seat < 0 && rounds.Count > 0;
            if (seat >= 0) pack.Remove(seat);
            else if (round) { seat = rounds[0]; rounds.RemoveAt(0); }
            else
            {
                if (pack.Count == 0) Refill();
                if (pack.Count == 0) return;
                seat = pack[pack.Count - 1];
                pack.RemoveAt(pack.Count - 1);
            }
            // As long as its way to its place takes on the screen (RoadRow).
            var block = new RoadBlock { Id = ids++, Seat = seat, Round = round, Slide = .30 + .034 * (Places - Row.Count) };
            Row.Add(block);
            Events.Add(new RoadEvent(RoadCue.Deal, block.Id, size: round ? Round : 1));
        }

        /// <summary>A ring closes and nothing in the row could stop it: whose block does, -1 there is one already or nobody can. Nobody
        /// stands there with empty hands.</summary>
        int Answer()
        {
            if (Closing == null || Closing.Down || Closing.Struck) return -1;
            for (int i = 0; i < Row.Count;)
            {
                int n = PieceAt(i).size;
                if (n <= 0 || Answers(Heroes[Row[i].Seat], Row[i].Round ? Round : n)) return -1;
                i += n;
            }
            int best = -1;
            foreach (var h in Heroes) if (!h.Down && (best < 0 || h.Kind == Stone) && Answers(h, 1)) best = h.Seat;
            if (best >= 0) return best;
            // The giant's asks for three of one: the blocks that come are his whose lie last in the row, so that they join.
            for (int i = Row.Count - 1; i >= 0; i--) if (!Row[i].Round && !Heroes[Row[i].Seat].Down && Answers(Heroes[Row[i].Seat], 3)) return Row[i].Seat;
            foreach (var h in Heroes) if (!h.Down && Answers(h, 3)) return h.Seat;
            return -1;
        }

        /// <summary>A block of his this big does something against the blow that is being raised.</summary>
        bool Answers(RoadUnit h, int size) => h.Kind == Stone || (h.Kind == Bow && (h.Arm == 0 || Reaches(size)) || h.Kind == Ram && (size < Round || !Around || Along(Closing, 0, RamLane[3]) || Along(Closing, Math.PI, RamLane[3])) || h.Kind == Frost || h.Kind == Hyena || h.Kind == Hare) && Breaks(Closing, Counts(h, size)) || h.Kind == Mosquito && h.Fork == 1 && size == 1 && !Closing.Of.Boss || Binds(h, size);

        /// <summary>How near his next round block is, 0 to 1 (1: it is on its way).</summary>
        public double Near(RoadUnit h)
        {
            if (h.Steps <= 0) return 0;
            // (Asked in every picture: plain walks through the lists, nothing is made for them.)
            if (rounds.Contains(h.Seat)) return 1;
            foreach (var b in Row) if (b.Round && b.Seat == h.Seat && b.Slide > 0) return 1;
            return Math.Min(1, h.Used / (double)PriceOf(h));
        }

        /// <summary>So many of his own blocks for a round one. With others down more of the row is his: then it takes more of them, or
        /// Stone alone would stand behind his wall for ever.</summary>
        int PriceOf(RoadUnit h)
        {
            int up = 0;
            foreach (var o in Heroes) if (!o.Down) up++;
            return h.Kit.Calls * Heroes.Count / Math.Max(1, up);
        }

        /// <summary>A block that has come to its place joins there, not while it is still on its way.</summary>
        void Settle(double dt)
        {
            Dictionary<int, int> before = null;
            foreach (var b in Row)
            {
                if (b.Slide <= 0) continue;
                if (b.Slide > dt) { b.Slide -= dt; continue; }
                before ??= Sizes();
                b.Slide = 0;
            }
            if (before != null) Grown(before);
        }

        /// <summary>The piece this place in the row belongs to: neighbours of one hero, counted from the left, never more than three. A
        /// round one is always alone, and it parts the ones beside it.</summary>
        public (int start, int size) PieceAt(int at)
        {
            int i = 0;
            while (i < Row.Count)
            {
                int n = 1;
                if (Row[i].three != 0) n = 3;
                else if (!Row[i].Round)
                    while (n < 3 && i + n < Row.Count && Row[i + n].Seat == Row[i].Seat && !Row[i + n].Round && Row[i + n].three == 0 && Row[i + n].Slide <= 0 && Row[i].Slide <= 0) n++;
                if (at < i + n) return (i, n);
                i += n;
            }
            return (-1, 0);
        }

        public int IndexOf(int blockId)
        {
            for (int i = 0; i < Row.Count; i++) if (Row[i].Id == blockId) return i;
            return -1;
        }

        Dictionary<int, int> Sizes()
        {
            var r = new Dictionary<int, int>();
            for (int i = 0; i < Row.Count;)
            {
                int n = PieceAt(i).size;
                for (int j = i; j < i + n; j++) r[Row[j].Id] = n;
                i += n;
            }
            return r;
        }

        void Grown(Dictionary<int, int> before)
        {
            for (int i = 0; i < Row.Count;)
            {
                int n = PieceAt(i).size;
                if (n == 3 && Row[i].three == 0)
                {
                    int one = ids++;
                    for (int j = i; j < i + n; j++) Row[j].three = one;
                }
                if (n > 1)
                {
                    int old = 0;
                    for (int j = i; j < i + n; j++) old = Math.Max(old, before.TryGetValue(Row[j].Id, out int v) ? v : 1);
                    if (old < n) Events.Add(new RoadEvent(RoadCue.Grew, Row[i].Id, size: n));
                }
                i += n;
            }
        }

        /// <summary>Use the piece this block belongs to: its hero does his skill of that size (a round one: Round) in this very moment,
        /// whatever he was at and whoever is near. The size, or 0 if nothing happened.</summary>
        public int Play(int blockId)
        {
            int at = IndexOf(blockId);
            if (at < 0 || Won || Lost) return 0;
            var (start, size) = PieceAt(at);
            var h = Heroes[Row[start].Seat];
            if (h.Down) return 0;
            bool round = Row[start].Round;
            // Two or three joined of another one wake the hare, and he wants to know whom they are about.
            var aimed = hare != null && h != hare && !round && size > 1 && !hare.Down ? Hits(h, size).ConvertAll(f => f.Id) : null;
            var before = Sizes();
            Row.RemoveRange(start, size);
            Grown(before);
            if (round) size = Round;
            else if (h.Steps > 0)
            {
                // Enough of his own, and his round one is the next that comes.
                int price = PriceOf(h);
                for (h.Used += size; h.Used >= price; h.Used -= price) rounds.Add(h.Seat);
            }
            h.press = ++presses;
            Skill(h, size);
            if (aimed != null) Wakes(h, size, aimed);
            Drags(h);
            return size;
        }

        // --- Time ---

        public void Step(double dt)
        {
            if (dt <= 0) return;
            int n = Math.Max(1, (int)Math.Ceiling(dt * 60 - 1e-6));
            for (int i = 0; i < n; i++) Tick(dt / n);
        }

        void Tick(double dt)
        {
            Time += dt;
            ticks++;
            wall = Math.Max(0, wall - dt);
            if (waits != null && waits != Closing) waits = null;
            Wall = wall > 0 ? wall : waits != null ? .001 : 0;
            if (rolls && Wall <= 0) RollOff();
            if (Closing != null && (Closing.Down || !Closing.Big || Closing.Struck))
            {
                // It fell, or it was broken: a breath before the next one draws back.
                Closing = null;
                ring = Time + Stop.Calm;
            }
            if (Yard) StepYard(dt);
            else if (!Won && !Lost)
            {
                StepRow(dt);
                StepWaves(dt);
            }
            foreach (var h in Heroes) StepHero(h, dt);
            StepArms(dt);
            for (int i = 0; i < Foes.Count; i++) StepFoe(Foes[i], dt);
            StepBoars();
            StepShots(dt);
            StepFlames(dt);
            StepPops();
            StepPicks(dt);
            StepForks(dt);
            StepCoats(dt);
            StepFaces(dt);
            StepBoards(dt);
            StepPan(dt);
            StepMosquito(dt);
            // (The hare before the Toads: whoever falls out of one that he has felled stands among them before it is asked whether the fight is won.)
            StepHare(dt);
            // (And the thread after everybody who may have pulled at it in this moment.)
            StepLlama(dt);
            StepToads(dt);
            StepAims();
            if (Won || Lost || Yard) return;
            if (Boss != null ? Boss.Down : Waves == Stop.Waves.Length && aloft.Count == 0 && Belled == 0 && Foes.TrueForAll(f => f.Down))
            {
                // Who fell last still bursts.
                Won = true;
                foreach (var f in Foes) if (!f.Down) Fall(f, -1, 0);
                ClearPan();
                EndBells();
                ClearFaces();
                ClearLlama();
                Events.Add(new RoadEvent(RoadCue.Won));
                return;
            }
            var front = Front;
            if (front == null)
            {
                Lost = true;
                // Whoever was flying to his end has met it; nobody else is felled any more.
                foreach (var f in Foes) if (!f.Down && f.doomed) Fall(f, wallSeat, 3);
                Shots.Clear();
                pops.Clear();
                Waiting.Clear();
                EndBells();
                ClearPicks();
                Events.Add(new RoadEvent(RoadCue.Lost));
                return;
            }
            if (!front.Walking) Stood += dt;
        }

        /// <summary>The hero who walks in front: the first one still standing.</summary>
        public RoadUnit Front
        {
            get
            {
                foreach (var h in Heroes) if (!h.Down) return h;
                return null;
            }
        }

        /// <summary>The edge of the one in front: how far anybody strikes or shoots is counted from there.</summary>
        double Line { get { if (Around) return Start + Hold; var f = Front ?? Heroes[0]; return f.X + f.Wide; } }

        // --- They come ---

        void StepWaves(double dt)
        {
            wave -= dt;
            if (Waves < Stop.Waves.Length)
            {
                int up = 0;
                foreach (var f in Foes) if (!f.Down) up += (f.Of.Coat > 0 ? 0 : 1) + (f.fed?.Count ?? 0);
                foreach (var o in aloft) if (!o.doomed) up++;
                up += Belled;
                if (Stop.Fast && up > FastMost || wave > 0 && (up > Math.Max(Few, Stop.Fast ? came * 2 / 3 : came / 2) || Waves == 0 || Time - last < (Stop.Fast ? FastLeast : Least))) return;
                came = up;
                foreach (var (_, many) in Stop.Waves[Waves]) came += many;
                Come(Stop.Waves[Waves++]);
                if (Waves - 1 == SackWave) { came++; SackComes(); }
                wave = Stop.Fast ? FastWave : WaveEvery;
                last = Time;
                help = Stop.HelpEvery;
                return;
            }
            if (Stop.Help == null || Boss == null || Boss.Down) return;
            help -= dt;
            if (help > 0 || Stop.HelpMost > 0 && Coats >= Stop.HelpMost) return;
            help = Stop.HelpMost > 0 ? Stop.HelpEvery : help + Stop.HelpEvery;
            Come(Stop.Help);
        }

        // Two by two, one further back on the road and one nearer: a crowd, not a queue.
        static readonly double[] Lanes = { -1.35, .6, -.5, 1, -.95, .1 };

        /// <summary>A wave comes running in from beyond the edge of the picture: the small ones in a pack, the big ones among them.</summary>
        void Come((int kind, int many)[] who)
        {
            if (Around) { Surround(who); return; }
            double from = Line + Edge;
            bool giant = false;
            int set = Foes.Count;
            // Behind every Toad run as many small ones as it swallows: they overtake it as it comes into the picture.
            int food = 0;
            foreach (var (kind, many) in who) food += RoadKits.Foes[kind].Gulps * many;
            int coats = 0;
            foreach (var (kind, many) in who)
            {
                var k = RoadKits.Foes[kind];
                bool big = k.HeavyEvery > 0;
                // The big ones come behind the small ones: those are there already when the first ring closes.
                double apart = k.Boss ? 0 : big ? 330 : k.Small ? Apart : 110, behind = big && !k.Boss ? 420 : 0;
                int first = random.Next(3) * 2, ahead = k.Small ? Math.Max(0, many - food) : many;
                // (Where they have coats, the first three raccoons of each lot come in one: three lots of three are three coats, one behind the other.)
                int dressed = Stop.Dresses(kind, many) ? RoadKits.Foes[RoadKits.Coat].Coat - 1 : 0;
                for (int i = 0; i < many - dressed; i++)
                {
                    var f = dressed > 0 && i == 0 ? Dressed() : Fresh(kind);
                    f.X = from + k.Wide + behind + ((k.Small ? i / 2 : i) + (random.NextDouble() - .5) * .3) * apart * Hurry;
                    f.Lane = k.Boss ? 0 : big ? (i % 2 == 0 ? -.25 : .3) : Lanes[(i + first) % Lanes.Length];
                    if (f.Stack > 1) Queues(f, coats++);
                    f.Cool = .1 + .3 * random.NextDouble();
                    f.Fast = (big ? 1 : .99 + .02 * random.NextDouble()) * (Stop.Fast ? FastFoes : 1);
                    if (i >= ahead) f.X = from + k.Wide + 420 + FoodAt(i - ahead) + 40 * random.NextDouble();
                    Foes.Add(f);
                    if (!k.Boss) continue;
                    Boss = f;
                    giant = true;
                }
            }
            Gathers(set);
            Events.Add(new RoadEvent(RoadCue.Wake, size: Waves, amount: giant ? 1 : 0));
        }

        /// <summary>One more of this kind, as strong as this fight's are.</summary>
        RoadUnit Fresh(int kind)
        {
            var k = RoadKits.Foes[kind];
            // The small ones stay so weak beside the heroes a fight is made for that one block of Fire's fells them, even two levels below.
            double strong = k.HeavyEvery > 0 ? Stop.Strong : Stop.Crowd, hp = Math.Round(k.Hp * strong);
            return new RoadUnit { Id = ids++, Kind = kind, Of = k, Wide = k.Wide, Hp = hp, MaxHp = hp, Might = k.Might * strong, Heavy = k.Heavy * strong, HeavyIn = k.Boss ? 4 : .2, ring = Around };
        }

        // --- Heroes ---

        void StepHero(RoadUnit h, double dt)
        {
            h.Walking = false;
            if (h.Down)
            {
                // Ram fell out there on the road: he slides back to his place while he goes down.
                if (h.Out != 0) h.Out = h.Out > 0 ? Math.Max(0, h.Out - 1800 * dt) : Math.Min(0, h.Out + 1800 * dt);
                return;
            }
            if (h != mosquito) h.Cool -= Hands(h) * dt;
            if (h.Doing != RoadAct.None)
            {
                h.T += dt;
                if (!h.Struck && h.T >= h.Wind)
                {
                    h.Struck = true;
                    OwnBlow(h);
                }
                if (h.Kind == Ram && h.Doing == RoadAct.Skill) { if (Other(h, h.Size)) h.Out = h.outFrom * (1 - Soft(h.T / h.Tail)); else StepCharge(h); }
                if (h.T >= h.Wind + h.Tail) { h.Doing = RoadAct.None; if (h.Leap == null) h.Out = 0; }
            }
            if (h == mosquito) Hunts(h, dt);
            else if (h.Doing == RoadAct.None && h.Cool <= 0 && h.Kit.Every > 0 && !Won && (!Yard || Sap > 0) && Own(h, h.Kit.Reach) is RoadUnit near)
            {
                Face(h, near.Gx, near.Gz);
                double quick = Sap > 0 ? .5 : Stop.Fast ? .75 : 1;
                Begin(h, RoadAct.Blow, (h.Kit.Shoots ? .18 : .22) * quick, .28 * quick);
                h.Cool = h.Kit.Every;
            }
            if (!Yard && !Around) Walk(h, dt);
        }

        static void Begin(RoadUnit u, RoadAct act, double wind, double tail)
        {
            u.Doing = act;
            u.T = 0;
            u.Wind = wind;
            u.Tail = tail;
            u.Struck = false;
            u.Size = 0;
        }

        void Walk(RoadUnit h, double dt)
        {
            var front = Front;
            double to, feet = Stop.Fast ? FastFeet : 1, pace = Pace * feet;
            if (h == front)
            {
                // He stands behind his wall, and he stands firm while somebody charges.
                if (h.Doing != RoadAct.None && !h.Kit.Shoots || h.Doing == RoadAct.Skill || Wall > 0 || Closing != null && Closing.Rams) return;
                var foe = Nearest(h.X + h.Wide, 1e9);
                // Nobody near: they run.
                if (!Won && (foe == null || foe.X - foe.Wide - h.X - h.Wide > 340)) pace = Run * feet;
                // The one in front goes up to them; a shooter left alone in front stops where he can shoot.
                to = foe != null ? foe.X - foe.Wide - h.Wide - (h.Kit.Shoots ? h.Kit.Reach - 30 : 26) : h.X + 1000;
                to = Math.Min(to, BeforeFire(h));
                if (to < h.X + 1) return;
            }
            else
            {
                // The ones behind keep up while they cast.
                int behind = 0;
                RoadUnit ahead = front;
                foreach (var o in Heroes) { if (o == h) break; if (!o.Down) { behind++; ahead = o; } }
                to = front.X - Gap * behind;
                if (ahead.X - h.X < Gap * .6)
                {
                    // One who had fallen stands before him again, right where he has closed up to: he makes room.
                    double back = Math.Min(Pace * feet * dt, h.X - ahead.X + Gap * .6);
                    h.X -= back;
                    h.Walked += back;
                    h.Walking = true;
                    return;
                }
                if (to - h.X < 1) return;
                pace = (to - h.X > 12 ? Run * 1.35 : front.Walking ? Run : Pace) * feet;
            }
            double step = Math.Min(to - h.X, pace * dt);
            h.X += step;
            h.Walked += step;
            h.Walking = step > 1e-6;
        }

        /// <summary>The monster nearest to `x` that still stands, at most `reach` px ahead.</summary>
        RoadUnit Nearest(double x, double reach)
        {
            if (Yard) reach = Math.Min(reach, YardSees);
            RoadUnit best = null;
            foreach (var f in Foes)
                if (!f.Down && f.Rolls <= 0 && f.X - f.Wide - x <= reach && (best == null || f.X - f.Wide < best.X - best.Wide)) best = f;
            return best;
        }

        /// <summary>All of them at most so far before the one in front, nearest first.</summary>
        List<RoadUnit> Within(double reach)
        {
            if (Yard) reach = Math.Min(reach, YardSees);
            double line = Line;
            var r = Foes.FindAll(f => !f.Down && f.X - f.Wide - line <= reach);
            r.Sort((a, b) => a.X.CompareTo(b.X));
            return r;
        }

        void OwnBlow(RoadUnit h)
        {
            if (h == mosquito) { Nip(h); return; }
            var t = Own(h, h.Kit.Reach + 60);
            if (t != null) Face(h, t.Gx, t.Gz);
            var at = t != null ? (x: t.Gx, z: t.Gz) : Ground(h.X + 100, h.Turn);
            Events.Add(new RoadEvent(RoadCue.Blow, h.Id, at.x, amount: Around && t != null ? t.Id : 0, z: at.z));
            if (t == null) return;
            if (h.Kind == Stone || h.Kind == Ram)
            {
                int n = 0;
                foreach (var f in Within(h.Kit.Reach + 30 + Hidden(t.Turn))) if (Along(f, t.Turn, 90) && n++ < 2) { Hurt(f, h.Might, h.Seat, 0); if (!f.Big) f.Shove += 16 / f.Of.Weight; }
            }
            else if (h.Kind == Fire) Lob(h, RoadLook.Spark, 0, Then(t, .3), .3, 60, h.Might, 62);
            else
            {
                double far = Math.Abs(t.X - h.X);
                if (h.Kind == Bow && Worthy() is var boards && boards.Count > 0) { Aside(h, boards[0]); return; }
                Lob(h, h.Kind == Thorn ? RoadLook.Spine : h.Kind == Frost ? RoadLook.Shard : h.Kind == Hyena ? RoadLook.Paste : h.Kind == Llama ? RoadLook.Spit : RoadLook.Arrow, 0, at, .14 + far / 1900, 20 + far * .06, h.Might, 0).aim = t;
            }
        }

        // --- What a block does ---

        void Skill(RoadUnit h, int size)
        {
            size = Counts(h, size);
            if (h.Kind == Ram && size < Round) { h.fury = size; h.furyAt = Time; }
            // In the moment of the press; what he was at is cut short. Only Ram on his way out owes something still: whom that block was to
            // reach, it strikes now.
            double runs = 0;
            if (h.Kind == Ram && h.Doing == RoadAct.Skill && h.T < h.Tail * .5 && !Other(h, h.Size)) { runs = h.outTo; Gore(h, h.X + h.Wide + h.outHits); }
            if (Around && h.Kind == Ram && h.Doing == RoadAct.Skill && h.Size == Round) Trample(h, 0);
            Begin(h, RoadAct.Skill, 0, size >= 3 ? .46 : .32);
            h.Struck = true;
            h.Size = size;
            h.Cool = Math.Max(h.Cool, .35);
            Events.Add(new RoadEvent(RoadCue.Act, h.Id, h.X + h.Wide, size, Off));
            Forks(h, size);
            if (h.Kind == Fire) Kindles(h);
            int n = size - 1;
            if (h.Kind == Stone)
            {
                // The wall breaks out of the road before them, and whoever stands there is thrown back.
                // One more while it stands makes it as thick as the two together. One that burst just now rolls off first.
                if (rolls && Wall <= 0) RollOff();
                alone = size == 1 && Wall <= 0;
                rolls = h.Pick == 2 && (size == 3 || rolls && Wall > 0);
                WallSize = Wall <= 0 || size == Round ? size : WallSize == Round ? Round : Math.Min(3, WallSize + size);
                wall = Math.Max(wall, WallTime[n]);
                Wall = Math.Max(Wall, wall);
                waits = Closing;
                wallSeat = h.Seat;
                if (h.Arm == 2 && size < Round) Toss(h, size);
                if (h.Arm == 3 && size < Round) Slaps(h, size);
                if (h.Arm == 1 && size < Round) Storm(h, size);
                else
                {
                    var near = Within(ShoveFar[n]);
                    double back = 60 + 50 * Math.Min(3, size);
                    foreach (var f in near) Throw(f, ShoveUp[n], back, h.Seat);
                    Yanks(near, ShoveUp[n], back, h.Seat);
                }
            }
            else if (h.Kind == Hyena) Paste(h, size);
            else if (h.Kind == Hare) Stamps(h, size);
            else if (h.Kind == Mosquito) Stings(h, size);
            else if (h.Kind == Llama) { if (h.Arm == 1 && size < Round) Throws(h, size); else Knits(h, size); }
            else if (Other(h, size)) UseOther(h, size);
            else if (h.Kind == Ram) Charge(h, size, runs);
            else if (h.Kind == Thorn) Roots(h, size);
            else if (h.Kind == Frost) Freeze(h, size);
            else if (h.Kind == Fire && size == Round && Around) Lob(h, RoadLook.Sun, Round, (Start, 0), SunTime, 230, h.Might * SunHits, 0);
            else if (h.Kind == Fire && size == Round)
            {
                // Over the middle of them all.
                double from = double.MaxValue, to = 0;
                foreach (var f in Seen()) { double x = Lead(f, SunTime); from = Math.Min(from, x); to = Math.Max(to, x); }
                if (to == 0) from = to = Line + 260;
                Lob(h, RoadLook.Sun, Round, ((from + to) * .5, 0), SunTime, 230, h.Might * SunHits, 0);
            }
            else if (h.Kind == Fire)
            {
                Burns(h, size);
                if (h.Pick == 1 && size == 1) again.Add((Time + TwinIn, h.Seat, 1));
                if (h.Pick == 2 && size > 1) again.Add((Time + OnceIn, h.Seat, size - 1));
            }
            else if (size == Round)
            {
                var big = Prey(size, 0, 0);
                if (big != null) Face(h, big.Gx, big.Gz);
                var at = big != null ? (big.Gx, big.Gz) : Ground(Line + 300, h.Turn);
                Lob(h, RoadLook.GreatArrow, Round, at, .10 + To(h, at) / 3600, 0, h.Might * GreatHits, 30).aim = big;
            }
            else if (h.Arm == 1)
            {
                Bolt(h, size);
                if (h.Pick == 2) again.Add((Time + TwinIn, h.Seat, size));
            }
            // (All of them to the hyena's dartboard, while one hangs there.)
            else if (Volley(h, size)) { }
            else if (h.Pick == 2) Rain(h, size);
            else
            {
                if (Around) h.Turn = Toward(h, size, -ArrowArc, Sight);
                for (int i = 0; i < Arrows[n]; i++)
                {
                    // One after the other, each at the one the arrows before it leave standing.
                    var t = Prey(size, i, h.Turn);
                    var at = t != null ? (t.Gx, t.Gz) : Ground(Line + 420, h.Turn);
                    double power = h.Might * ArrowHits;
                    var s = Lob(h, RoadLook.LongArrow, size, at, ByBow(h, at), i % 3 * 16 - (n > 0 ? 12 : 0), power, 0);
                    s.Wait = i * .055;
                    s.aim = t;
                    if (t != null) t.meant += power * Part(t, h.Seat);
                }
            }
        }

        /// <summary>Everybody who stands in the picture.</summary>
        List<RoadUnit> Seen() => Within(Sight);

        /// <summary>px from where he stands to that place.</summary>
        double To(RoadUnit h, (double x, double z) at) => Around ? Length(at.x - h.Gx, at.z - h.Gz) : Math.Abs(at.x - h.X);

        /// <summary>Seconds an arrow of Ranger's flies there, and one of his rain.</summary>
        double ByBow(RoadUnit h, (double x, double z) at) => .06 + To(h, at) / 3400;
        double ByRain(RoadUnit h, (double x, double z) at) => .26 + To(h, at) / 4200;

        /// <summary>Whom the arrows of a block go for: the one who draws back, if they can break his ring (a giant's only three joined), else
        /// the nearest big one the arrows in the air leave standing, else the nearest of the others. The great arrow goes through everybody
        /// to the one with the most health. `turn`: attacked from all sides, the side they are sent out to, as long as somebody stands there.</summary>
        RoadUnit Prey(int size, int arrow, double turn)
        {
            if (arrow == 0 && Closing != null && !Closing.Down && Breaks(Closing, size)) return Closing;
            RoadUnit best = null;
            var all = Seen();
            // Whoever flies to his end needs none any more.
            all.RemoveAll(f => f.doomed);
            if (size == Round)
            {
                foreach (var f in all) if (best == null || f.Hp > best.Hp) best = f;
                return best;
            }
            if (Around && all.Exists(f => f.Hp - f.meant > 0 && OnSide(f, turn, ArrowArc))) all.RemoveAll(f => !OnSide(f, turn, ArrowArc));
            // Nearest first, the strongest kind first. (And of its kind first who hangs on the llama's thread.)
            double Worth(RoadUnit f) => Rate(f, size) + (f.Tied != null ? .5 : 0);
            foreach (var f in all) if (f.Hp - f.meant > 0 && (best == null || Worth(f) > Worth(best))) best = f;
            return best ?? (all.Count > 0 ? all[0] : null);
        }

        /// <summary>A big one before one with some health before a small one; three joined look for a swollen Toad first of all.</summary>
        static int Rate(RoadUnit f, int size = 1) => size >= 3 && (f.Swollen || f.Stack > 1) ? 4 : f.Of.HeavyEvery > 0 ? 3 : f.Stack > 1 ? 2 : f.Of.Small ? 0 : 1;

        /// <summary>Where a ball so wide burns the most, `seconds` from now, on the ground.</summary>
        (double x, double z) Thickest(double wide, double seconds, double turn)
        {
            var all = Within(Sight - 60);
            var best = Ground(Line + 260, turn);
            double most = 0;
            foreach (var c in all)
            {
                double sum = 0, mid = 0, midZ = 0;
                var at = Then(c, seconds);
                foreach (var f in all)
                {
                    var (x, z) = Then(f, seconds);
                    if ((Around ? Length(x - at.x, z - at.z) : Math.Abs(x - at.x)) - f.Wide > wide) continue;
                    // A swollen Toad takes a whole crowd with it when the ball of three joined bursts it.
                    // (And whoever hangs on the llama's thread takes the others along.)
                    double much = f.Swollen && wide >= BallWide[2] ? 6 + f.fed.Count : f.Tied != null ? 1.5 : 1;
                    sum += much;
                    mid += much * x;
                    midZ += much * z;
                }
                if (sum > most) { most = sum; best = Outside((mid / sum, midZ / sum), wide, c.Turn); }
            }
            return best;
        }

        /// <summary>Whom this block's piece would hit if it were used now (their ids): also along the llama's thread, and with his scarf whom the other one hits who goes along.</summary>
        public List<int> Aim(int blockId)
        {
            int at = IndexOf(blockId);
            if (at < 0) return new List<int>();
            var (start, size) = PieceAt(at);
            var h = Heroes[Row[start].Seat];
            if (h.Down) return new List<int>();
            var hit = Strung(h, Row[start].Round ? Round : size);
            if (Scarf != null && h != llama) foreach (var f in Strung(Mate(h), Scarf.Size)) if (!hit.Contains(f)) hit.Add(f);
            return hit.ConvertAll(f => f.Id);
        }

        /// <summary>Whom a block of his this big would hit by itself.</summary>
        List<RoadUnit> Hits(RoadUnit h, int size)
        {
            size = Counts(h, size);
            var hit = new List<RoadUnit>();
            if (h.Kind == Stone) hit = size == Round || h.Arm == 0 ? Within(ShoveFar[size - 1]).FindAll(f => f.Rolls <= 0) : h.Arm == 1 ? Struck(size) : h.Arm == 2 ? Flips(size) : Skittles(size);
            else if (h.Kind == Hyena) hit = Mocking(h, size);
            else if (h.Kind == Hare) hit = Stamped(h, size);
            else if (h.Kind == Mosquito) hit = Pricked(h, size);
            else if (h.Kind == Llama) hit = Knitted(h, size);
            else if (Other(h, size)) hit = OtherAim(h, size);
            else if (h.Kind == Ram)
            {
                double turn = Runs(h, size);
                hit = Within(Storms(h, size, turn)).FindAll(f => f.Rolls <= 0 && (Along(f, turn, RamLane[size - 1]) || size == Round && Along(f, Math.PI, RamLane[size - 1])));
            }
            else if (h.Kind == Thorn || h.Kind == Frost) hit = Within(Gets(h.Kind, size));
            else if (h.Kind == Fire && size == Round) hit = Seen();
            else if (h.Kind == Fire && h.Arm == 1)
            {
                hit = Within(Around ? Sight : FlameFrom + FlameApart * Flames[size - 1]).FindAll(f => !Around || f.Rolls <= 0 && !f.doomed);
                if (hit.Count > Flames[size - 1]) hit.RemoveRange(Flames[size - 1], hit.Count - Flames[size - 1]);
            }
            else if (h.Kind == Fire)
            {
                var (x, z) = Thickest(BallWide[size - 1], BallTime[size - 1], h.Turn);
                double power = h.Might * BallHits[size - 1];
                hit = Foes.FindAll(f =>
                {
                    if (f.Down) return false;
                    var at = Then(f, BallTime[size - 1]);
                    return (Around ? Length(at.x - x, at.z - z) : Math.Abs(at.x - x)) - f.Wide <= BallWide[size - 1];
                });
                // And whom the bursts of the small ones that die in it reach, on and on.
                int ball = hit.Count;
                double far = PopFar(size);
                var left = Foes.FindAll(f => !f.Down && !hit.Contains(f));
                for (int i = 0; i < hit.Count && left.Count > 0; i++)
                {
                    var from = hit[i];
                    if (!from.Of.Small || from.Hp > (i < ball ? power : h.Might * PopHits)) continue;
                    for (int j = left.Count - 1; j >= 0; j--)
                    {
                        if (!Beside(left[j], from.Gx, from.Gz, far)) continue;
                        hit.Add(left[j]);
                        left.RemoveAt(j);
                    }
                }
            }
            else if (size == Round) { if (Prey(size, 0, 0) is RoadUnit big) hit.Add(big); }
            else if (h.Arm == 0 && Volleyed(h, size) is List<RoadUnit> darted) hit = darted;
            else if (h.Pick == 2 && h.Arm == 0) hit = Rained(size);
            else if (h.Arm == 1)
            {
                hit = Seen();
                double turn = Around ? BoltTurn(h, size) : 0;
                if (Around) hit.RemoveAll(f => f.Rolls > 0 || !Along(f, turn, BoltLane));
                if (hit.Count > BoltThrough[size - 1]) hit.RemoveRange(BoltThrough[size - 1], hit.Count - BoltThrough[size - 1]);
                foreach (var t in OnWay(turn)) foreach (var f in Foes) if (StaysBy(f, t, Math.Max(0, FarOff(t) - h.X - h.Wide) / BoltSpeed) && !hit.Contains(f)) hit.Add(f);
            }
            else
            {
                // Arrow by arrow, as they will fly; then as if nobody had looked.
                double power = h.Might * ArrowHits, turn = Toward(h, size, -ArrowArc, Sight);
                var were = new List<double>();
                for (int i = 0; i < Arrows[size - 1]; i++)
                {
                    if (!(Prey(size, i, turn) is RoadUnit t)) break;
                    if (!hit.Contains(t)) { hit.Add(t); were.Add(t.meant); }
                    t.meant += power * Part(t, h.Seat);
                }
                for (int i = 0; i < hit.Count; i++) hit[i].meant = were[i];
            }
            // (A wall is not aimed at anybody, and a flower's seed bursts nobody, however big it is. The hyena has asked already: Mocking. The llama's wool only stops a blow.)
            if (h.Kind == Stone ? h.Arm is 1 or 2 && size < Round : h.Kind == Llama ? Binds(h, size) : h.Kind != Hyena && (h.Kind != Thorn || !Other(h, size)))
            {
                // Whom the rod swings up does all of it where he comes down.
                var up = h.Kind == Frost && Other(h, size) && hit.Count > 0 && Lifts(hit[0], size) ? hit[0] : null;
                double x = up?.X ?? 0, turn = up?.Turn ?? 0;
                if (up != null) { var to = Down(up, size); if (Around) Place(up, to.x, to.z); else up.X = to.x; }
                Bangs(hit, size, h.Kind == Bow || h.Kind == Ram || h.Kind == Frost || h.Kind == Hare || h.Kind == Llama || Baits(h, size), Flight(h, size));
                if (up != null) { up.X = x; up.Turn = turn; }
            }
            // (And whom the chilli plants burn that he sets alight: that is no block, it bursts nobody.)
            if (h.Kind == Fire) Kindled(hit);
            return hit;
        }

        /// <summary>For the preview: how far on the ring will be when a block of his gets there, seconds. An arrow flies, Ram runs and the hare leaps; ice, rod and hook strike at once
        /// (and three joined break it whenever they come).</summary>
        double Flight(RoadUnit h, int size)
        {
            var f = Closing;
            if (f == null || size >= 3 || h.Kind != Bow && h.Kind != Ram && h.Kind != Hare || Other(h, size)) return 0;
            // One that charges comes towards it; in the roots it comes slower, and its ring closes slower with it.
            double slow = f.Rams ? Slow(f) : 1, comes = f.Rams ? f.run * slow : 0;
            if (h.Kind == Hare) return slow * LeapTime;
            if (h.Kind == Bow) return slow * (h.Arm == 1 ? Math.Max(0, f.X - f.Wide * .5 - h.X - h.Wide) / (BoltSpeed + comes) : h.Pick == 2 ? ByRain(h, (f.Gx, f.Gz)) : ByBow(h, (f.Gx, f.Gz)));
            // Half his time he runs out, fastest at the start (StepCharge).
            double half = RamTime[size - 1] * .5, far = Math.Max(1, Own(h) + Storms(h, size, Runs(h, size)) - h.Out), gap = f.X - f.Wide - h.X - h.Wide - h.Out;
            double b = 2 * far + comes * half, root = b * b - 4 * far * gap;
            return slow * Math.Max(0, (root < 0 ? half : half * Math.Min(1, (b - Math.Sqrt(root)) / (2 * far))) - 1 / 60.0);
        }

        /// <summary>A burst at this place reaches it.</summary>
        bool Beside(RoadUnit f, double x, double z, double far) => Between(f, x, z) - (f.Of.Small ? 0 : f.Wide * .6) <= far;

        /// <summary>A block this big, of one who can, breaks its ring. Once: of two arrows that land together the second finds it broken.</summary>
        static bool Breaks(RoadUnit f, int size) => f.Big && (!f.Of.Boss || size >= 3);

        /// <summary>This blow breaks its ring: asked right before it is dealt.</summary>
        bool Closes(RoadUnit f, int size)
        {
            if (f != Closing || f.Struck || !Breaks(f, size)) return false;
            // Even if it is the end of it: first it does what the knock makes it do.
            lasts = (f.Of.Blunder > 0 || f.Of.Hoops > 0) && Ripe(f, size) ? f : null;
            return true;
        }

        /// <summary>An arrow, a bolt, Ram himself or the hare is on the way to it and will break its ring. Not when a wall stands that holds the whole blow:
        /// what comes back from there is worth more.</summary>
        bool Comes(RoadUnit f)
        {
            if (Wall > 0 && Breaks(f, WallSize)) return false;
            if (Pounces(f)) return true;
            foreach (var s in Shots)
            {
                if (!Breaks(f, s.Size)) continue;
                if (s.fools == f) return true;
                if (s.aim == f && (s.Look == RoadLook.LongArrow || s.Look == RoadLook.RainArrow || s.Look == RoadLook.GreatArrow)) return true;
                if (s.Look != RoadLook.Bolt || s.hit.Contains(f.Id) || !Along(f, s.Turn, BoltLane)) continue;
                int before = 0;
                foreach (var o in Foes) if (o != f && !o.Down && !o.doomed && (Around ? o.Rolls <= 0 && Along(o, s.Turn, BoltLane) : o.X > s.X0) && o.X < f.X && !s.hit.Contains(o.Id)) before++;
                if (before < s.left) return true;
            }
            return Heroes.Exists(h => h.Kind == Ram && h.Doing == RoadAct.Skill && !Other(h, h.Size) && Breaks(f, h.Size) && Meets(h, f));
        }

        // --- Monsters: the small ones run up and bite, the big ones draw back for a heavy blow ---

        /// <summary>So far a heavy blow is raised when it begins to come down (RoadFoe shows it so).</summary>
        public const double Lunge = .94;

        void StepFoe(RoadUnit f, double dt)
        {
            f.Walking = false;
            f.creeps = 0;
            if (f.Down) return;
            if (f.Topples > 0) return;
            if (f.Rolls > 0) { Roll(f, dt); return; }
            if (Carried(f, dt)) return;
            Slide(f, dt);
            // Pressed flat it lies there, on the water too (RoadHare.cs); in ice nobody is flat.
            if (f.Flat > 0) { f.Flat = Math.Max(0, f.Flat - dt); return; }
            if (Paddles(f, dt)) return;
            if (Beats(f, dt)) return;
            if (LastBlow(f)) f.Ice = f.Nailed = 0;
            if (f.Air > 0) { f.Air = Math.Max(0, f.Air - dt); return; }
            if (f.Ice > 0) { f.Ice = Math.Max(0, f.Ice - dt); return; }
            if (f.Nailed > 0) { f.Nailed -= dt; return; }
            if (f.Hooded > 0) { f.Hooded = Math.Max(0, f.Hooded - dt); return; }
            if (Stumbles(f, dt)) return;
            if (Scratches(f, dt)) return;
            if (Helps(f, dt)) return;
            if (Wrongs(f, dt)) return;
            if (Fooled_(f, dt)) return;
            if (Waves_(f, dt)) return;
            if (Won || Lost)
            {
                // Nobody is left to strike: the blow it was in runs out, and no other begins.
                if (f.Doing == RoadAct.None) return;
                f.T += dt;
                if (f.T >= f.Wind) f.Struck = true;
                if (f.T >= f.Wind + f.Tail) { f.Doing = RoadAct.None; f.Big = f.Rams = false; }
                return;
            }
            var t = Around ? Nearby(f) : Front;
            if (t == null) return;
            f.Cool -= dt;
            double gap = Around ? f.X - f.Wide - Line : f.X - f.Wide - t.X - t.Wide;
            if (gap < f.Of.Far || f.queues) f.HeavyIn -= dt;
            if (f.Doing != RoadAct.None)
            {
                double was = f.T;
                if (f.Rams && !f.Struck)
                {
                    // The ring closes with the way it still has: shut when it is there.
                    double step = Math.Min(Math.Max(0, gap - f.Of.Reach - Hidden(f.Turn)), f.run * Slow(f) * dt);
                    f.X -= step;
                    f.Walked += step;
                    f.Walking = true;
                    f.T = Math.Max(f.T, f.Wind * (1 - Math.Max(0, gap - step - f.Of.Reach - Hidden(f.Turn)) / Math.Max(1, f.way)));
                }
                else f.T += dt;
                // What breaks its ring is on its way: pressed in time counts, not arrived in time. It strikes only if that misses. Until then it is held
                // where it is raised highest: come down any further it would be seen to strike, and nothing happen.
                if (!f.Struck && f.Big && f.T > f.Wind * Lunge && Comes(f)) { f.T = Math.Max(was, f.Wind * Lunge); return; }
                if (!f.Struck && f.T >= f.Wind - 1e-9)
                {
                    f.Struck = true;
                    if (f.Big) Smash(f);
                    else Bite(f, t, gap);
                }
                if (f.T >= f.Wind + f.Tail && f.Doing != RoadAct.None) { f.Doing = RoadAct.None; f.Big = f.Rams = false; }
                return;
            }
            // Whoever comes later stands a little behind the ones already there; a big one goes through them to the front.
            int before = 0, coats = 0;
            bool big = f.Of.HeavyEvery > 0;
            if (!Around) foreach (var o in Foes)
                if (o != f && !o.Down && o.Air <= 0 && o.Rolls <= 0 && big == o.Of.HeavyEvery > 0 && (o.X - o.Wide < f.X - f.Wide || o.X - o.Wide == f.X - f.Wide && o.Id < f.Id)) { before++; if (o.Of.Coat > 0) coats++; }
            if (f.Of.Charge > 0 && f.way == 0 && gap < (Around ? RingCharges : Charges))
            {
                // It has not charged yet: from where it comes into the picture, as soon as it is its turn. Until then it creeps nearer, and once it is near it walks up
                // to the others.
                double way = Math.Max(1, gap - f.Of.Reach - Hidden(f.Turn));
                if (f.from == 0) f.from = way;
                if (ItsTurn(f))
                {
                    f.way = way;
                    // From not far it comes slower: a ring always takes long enough to be answered, and as long as if it had not crept nearer meanwhile. If they
                    // stand before it already it draws back where it is.
                    double seconds = Math.Max(Shortest, Math.Max(way, Math.Min(f.from, way + f.crept)) / f.Of.Charge);
                    if (gap < HeavyFar) { Rear(f, Math.Max(f.Of.HeavyWind, seconds)); return; }
                    f.run = way / seconds;
                    Rear(f, seconds);
                    f.Rams = true;
                    return;
                }
                if (gap > HeavyFar) f.creeps = Creep * Math.Max(.35, Math.Min(1, gap / HeavyFar - 1));
            }
            double stop = Around ? Nears(f, big, dt, out before) : Sheltered(f, Keeps(big) + f.Of.Reach + (f.Of.Coat > 0 ? InQueue(before, coats) : Math.Min(before, 15) * (big ? f.Of.Room : Rank)));
            if (gap > stop)
            {
                f.Hurries = !f.Creeps && gap > (Around ? RingYonder : Yonder);
                double step = Math.Min(gap - stop, Feet(f) * Slow(f) * dt);
                f.X -= step;
                f.Walked += step;
                if (f.Creeps) f.crept += step;
                f.Walking = step > 1e-6;
            }
            // Two big ones never stand in each other: the later one makes room.
            else if ((big && before > 0 || f.gives) && stop - gap > 14) f.X += Math.Min(stop - gap, f.Of.Speed * (f.gives ? 1.2 : .6) * dt);
            else f.gives = false;
            // (The fifth big one and all after it stand so far back that they would never strike.)
            f.queues = big && before > 0 && gap >= f.Of.Far && gap - stop <= 14;
            if (big && f.HeavyIn <= 0 && (gap < f.Of.Far || f.queues) && !Eats(f) && ItsTurn(f)) { Rear(f, f.Of.HeavyWind); return; }
            // (On the heroes' page they bite only to show what comes of it. Whoever walks in a big one's lee has nobody before him to bite.)
            if (f.Herd != null && gap > f.Of.Reach + Biters * Rank || gap - stop > 14 || before >= Biters || coats >= CoatsBite && f.Of.Coat > 0 || f.Cool > 0 || f.Might <= 0 || Yard && (Skin <= 0 || !f.Of.Small)) return;
            Begin(f, RoadAct.Blow, f.Of.Wind, .3);
            f.Cool = f.Of.Every;
        }

        /// <summary>No ring closes, and the last one has been over for a while: the next may begin.</summary>
        bool Free => Closing == null && Time >= ring;

        /// <summary>It wants to draw back now. May it? As soon as the next ring may begin, and whoever has waited longest first. (Without that the two who stood before the
        /// three took every turn between them, and a third one far off never got his: the designer's "This guy stuck for some reason", 2026-12-26.)</summary>
        bool ItsTurn(RoadUnit f)
        {
            f.asked = ticks;
            if (f.wants < 0) f.wants = Time;
            if (!Free) return false;
            // (Who asked in this tick or the last one: whoever is frozen or in the air by now holds nobody up.)
            foreach (var o in Foes) if (o != f && !o.Down && o.asked >= ticks - 1 && o.wants < f.wants) return false;
            return true;
        }

        /// <summary>px a second it goes on its own feet now.</summary>
        static double Feet(RoadUnit f) => f.Creeps ? f.creeps : f.Of.Speed * f.Fast * (f.Hurries ? Hurry : 1);

        /// <summary>Its own small blow, at the one in front. The wall throws it back.</summary>
        void Bite(RoadUnit f, RoadUnit t, double gap)
        {
            Events.Add(new RoadEvent(RoadCue.Blow, f.Id, Around ? t.Gx : t.X, z: t.Gz));
            // Raised at one who has fallen since, or with the llama's hat over its eyes: it goes into the empty air.
            if (gap > Reaches(f) + 60 || t.Down) return;
            double hard = f.Might * Math.Max(1, f.Stack);
            if (f.Blind > 0) { if (llama != null) llama.Blocked += hard; return; }
            if (Wall <= 0 && Skin > 0)
            {
                // It bites into ice, and stands in it itself.
                f.Doing = RoadAct.None;
                f.Ice = f.IceOf = Math.Max(f.Ice, SkinIce * (f.Of.Boss ? IceGiant : 1));
                int by = Heroes.FindIndex(h => h.Kind == Frost);
                if (by >= 0) Heroes[by].Blocked += hard;
                Events.Add(new RoadEvent(RoadCue.Frozen, f.Id, f.X, 1, by: by));
                return;
            }
            if (Wall <= 0) { Take(t, f, hard, 0); return; }
            Heroes[wallSeat].Blocked += hard;
            Events.Add(new RoadEvent(RoadCue.Stopped, f.Id, t.X, 0, f.Might, wallSeat));
            if (f.Of.Boss) return;
            Hurt(f, f.Might * 2, wallSeat, 1);
            if (!f.Down) Throw(f, .4, 90);
        }

        /// <summary>A big one draws back: the ring round it closes in so many seconds, then the heavy blow falls.</summary>
        void Rear(RoadUnit f, double seconds)
        {
            f.HeavyIn = f.Of.HeavyEvery;
            f.wants = -1;
            f.Cool = seconds + 1.2;
            Begin(f, RoadAct.Blow, seconds, f.Of.Boss ? .55 : .4);
            f.Big = true;
            Closing = f;
            // (The Bogmother calls her small ones with it: RoadMother.cs.)
            if (f.Of.Tips > 0) help = 0;
            if (Answer() >= 0) NextBlock = Math.Min(NextBlock, .1);
            Events.Add(new RoadEvent(RoadCue.Rear, f.Id, f.X));
        }

        /// <summary>The heavy blow goes along the whole road and through all of them. A wall that stands holds it whole; the giant's only three
        /// joined do, each block less lets a third of it through. Up in the last moment it also sends the striker back.</summary>
        void Smash(RoadUnit f)
        {
            Smashes++;
            double held = Wall <= 0 ? 0 : f.Of.Boss ? Math.Min(1, WallSize / 3.0) : 1, all = 0;
            // The first one ever to come: any wall is in time, that is how he sees what it does.
            bool now = held > 0 && (wall > 0 || Smashes == 1);
            foreach (var h in Heroes)
            {
                if (h.Down) continue;
                all += f.Heavy;
                if (held < 1) Take(h, f, f.Heavy * (1 - held), 1);
            }
            Events.Add(new RoadEvent(RoadCue.Smash, f.Id, Line, amount: all * (1 - held)));
            // (A Boar the wall throws back rolls off with all that stick on it.)
            if (!(Spiky(f) && now && held >= 1)) Spits(f, held >= 1);
            if (held <= 0) return;
            Heroes[wallSeat].Blocked += all * held;
            if (held >= 1) { Walled++; Stops[Heroes[wallSeat].Kind]++; }
            // A giant's goes through one block: nothing comes back.
            if (now && alone && held >= 1) Returns(Heroes[wallSeat]);
            Events.Add(new RoadEvent(RoadCue.Stopped, f.Id, Line, 1, all * held, wallSeat));
            if (!now || held < 1)
            {
                // It held the blow, no more: it bursts under it.
                wall = Wall = 0;
                waits = null;
                Events.Add(new RoadEvent(RoadCue.Crumbled, x: Line));
            }
            // (The Mammoth's sneeze comes back from it over all of them, before it flies back itself: RoadSneeze.cs.)
            if (now && held >= 1 && f.Of.Sneezes) Blown(f, wallSeat);
            if (now && Heroes[wallSeat].Arm == 1) Thunder(f);
            else if (now) Back(f, held);
            // (The Bogmother it does not send back: she loses her balance. RoadMother.cs.)
            if (now && held >= 1) Tips(f, wallSeat);
            if (now && held >= 1) Cheers(f, wallSeat);
            if (held >= 1) Quake(f);
        }

        /// <summary>A hero loses this much to a monster.</summary>
        void Take(RoadUnit to, RoadUnit from, double amount, int heavy)
        {
            if (to.Down || Won || Safe) return;
            Took[from.Kind] += Math.Min(amount, to.Hp);
            Hurt(to, amount, -1, heavy);
        }

        /// <summary>The striker flies back low over the road and knocks down every small one he passes. The giant only feels it.</summary>
        void Back(RoadUnit f, double part)
        {
            double hits = Heroes[wallSeat].Might * (f.Of.Boss ? BackHits[0] * part : BackHits[WallSize - 1]);
            double part_ = Part(f, wallSeat);
            f.Ice = 0;
            Sent++;
            Events.Add(new RoadEvent(RoadCue.Sent, f.Id, f.X));
            if (f.Of.Boss) { Hurt(f, hits, wallSeat, 3); return; }
            // What it costs him is seen at once, but he only falls where he comes to lie.
            f.doomed = hits * part_ >= f.Hp;
            backing = true;
            Hurt(f, f.doomed ? (f.Hp - .5) / part_ : hits, wallSeat, 3, shown: hits * part_);
            backing = false;
            f.Doing = RoadAct.None;
            f.Big = f.Rams = false;
            f.Shove = f.Air = 0;
            if (Spiky(f)) Rolls_(f, wallSeat);
            else if (f.Of.Hoops > 0) Loops_(f, wallSeat);
            f.Rolls = f.rollOf > 0 ? f.rollOf : BackTime;
            f.Cool = 1;
            f.HeavyIn = Math.Max(f.HeavyIn, 1.5);
        }

        void Roll(RoadUnit f, double dt)
        {
            if (f.Hoop) { Laps(f, dt); return; }
            if (f.Puck) { Glides(f, dt); return; }
            f.Rolls = Math.Max(0, f.Rolls - dt);
            int by = f.rollBy >= 0 ? f.rollBy : wallSeat;
            // (Fooled by the hyena it runs, on its feet: RoadFace.cs.)
            bool runs = f.RunsBack;
            if (runs) { f.Fooled = f.Rolls; f.RunsBack = f.Rolls > 0; }
            // Fast at first, then he comes to lie.
            double step = BackSpeed * (.35 + .65 * f.Rolls / (f.rollOf > 0 ? f.rollOf : BackTime)) * dt, from = f.X - f.Wide - 10, to = f.X + f.Wide + step;
            f.X += step;
            if (Lost) return;
            bool ball = Spiky(f) && !runs && (f.fed?.Count ?? 0) < ClumpMost;
            foreach (var o in Foes)
            {
                if (o == f || o.Down || o.X < from || o.X > to || o.Rolls > 0 || !Along(o, f.Turn, f.Wide * .6)) continue;
                // (Those a Boar rolls over stick to it: RoadBoar.cs.)
                if (ball && Tasty(o)) continue;
                if (o.Of.Small) Hurt(o, o.Hp, by, 3);
                else if (!o.Of.Boss && !o.Big && o.Air <= 0) { Hurt(o, Heroes[by].Might * 2, by, 3); if (!o.Down) Throw(o, .5, 160); }
            }
            if (f.Rolls > 0) return;
            if (Spiky(f) && f.Swollen) Strews(f, by);
            if (f.doomed && !f.Down) Fall(f, by, 3);
            f.rollBy = -1;
            f.rollOf = 0;
        }

        // --- Blows ---

        public RoadUnit Unit(int id)
        {
            foreach (var h in Heroes) if (h.Id == id) return h;
            foreach (var f in Foes) if (f.Id == id) return f;
            foreach (var o in aloft) if (o.Id == id) return o;
            foreach (var b in Bells) foreach (var o in b.ins) if (o.Id == id) return o;
            return null;
        }

        /// <summary>`pulls`: which press of the fight this blow is what it does itself: that runs along the llama's thread (0: it does not).</summary>
        void Hurt(RoadUnit to, double amount, int by, int size, int link = 0, double shown = 0, bool burns = false, bool shard = false, int pulls = 0)
        {
            // Whoever flies to his end is out of it: an arrow on the way must not drop him where he is.
            if (to.Down || to.Aloft || amount <= 0 || (to.Rolls > 0 || to.Wrong > 0 || to.Topples > 0) && to.doomed) return;
            // (Who wears the hyena's face to its end falls when the brawl is over: only another block fells it before, not a blow they strike by themselves.)
            if (to.worn != null && to.doomed && size == 0 && by >= 0) return;
            if (pulls > 0 && to.Tied != null) Tugs(to, shown > 0 ? shown / (Tender(to, by, size) * Part(to, by)) : amount, by, size, pulls);
            amount *= Tender(to, by, size);
            bool dull = Shrugs(to, by);
            if (dull) amount *= Dulled;
            if (by >= 0)
            {
                Heroes[by].Dealt += Math.Min(amount, to.Hp);
                if (Heroes[by] != mosquito) to.lastBy = by;
                if (link == 0 && to.Foe) Sips(by);
            }
            to.Hp -= amount;
            Events.Add(new RoadEvent(RoadCue.Hurt, to.Id, to.X, size, shown > 0 ? shown : amount, by, stamps ? RoadLook.Stamp : peppers ? RoadLook.Pepper : RoadLook.Arrow, link > 0, dull));
            bool press = link == 0 && !shard && !seeds && !pricks && by >= 0;
            if (to.Foe && Knocks(to, by, size, press)) return;
            if (size >= 3 && press && to.Swollen) { Burst(to, by); return; }
            if (to.Hp <= 1e-6 && (to == lasts || to.Hoop || to.Wrong > 0 && !to.Blundered)) { to.Hp = .5; to.doomed = true; }
            if (to.Hp > 1e-6) { if (link == 0) Smoulders(to, by, size); return; }
            // A small one that dies in Fire's skill bursts in a moment (not in the fire the chilli plants spit: RoadChilli.cs).
            if (to.Foe && to.Of.Small && by >= 0 && size > 0 && size < Round && Heroes[by].Kind == Fire && !peppers && (!burns || PopFar(size) > PopWide)) pops.Add((Time + PopIn, to.Gx, to.Gz, link + 1, size, Heroes[by].Might * PopHits));
            if (to.Foe && !shard) Shatters(to, by, size);
            Fall(to, by, size);
        }

        void Fall(RoadUnit u, int by, int size)
        {
            u.Hp = 0;
            u.Down = true;
            u.fell = Time;
            u.Doing = RoadAct.None;
            u.Big = u.Rams = false;
            u.Rolls = 0;
            u.Puck = false;
            int leaves = 0;
            if (u.Foe)
            {
                leaves = u.Of.Paper;
                if (u.Of.Small) { leaves = (int)(scraps += Stop.Scraps); scraps -= leaves; }
                Paper += leaves;
                Fell++;
                Felled += u.Of.Share;
                Feeds(u, by);
                Spills(u);
            }
            Events.Add(new RoadEvent(RoadCue.Fall, u.Id, Around ? u.Gx : u.X, size, leaves, by, stamps ? RoadLook.Stamp : peppers ? RoadLook.Pepper : RoadLook.Arrow, z: u.Gz));
            if (u.Foe) { if (u.Sack) Drops(u); return; }
            // His blocks leave the row, and none of his comes any more.
            pack.RemoveAll(s => s == u.Seat);
            rounds.RemoveAll(s => s == u.Seat);
            var before = Sizes();
            Row.RemoveAll(b => b.Seat == u.Seat);
            Grown(before);
        }

        void StepPops()
        {
            // The ones it fells burst after it: the list grows while it is read.
            for (int i = 0; i < pops.Count; i++)
            {
                var (at, x, z, link, size, power) = pops[i];
                if (Time < at) continue;
                pops.RemoveAt(i--);
                Events.Add(new RoadEvent(RoadCue.Pop, x: x, size: link, z: z));
                int by = Heroes.FindIndex(h => h.Kind == Fire);
                // The small ones go up with it; a big one only feels it, or a crowd round him would be his end every time.
                double far = PopFar(size);
                foreach (var f in Foes.FindAll(f => !f.Down && Beside(f, x, z, far))) Hurt(f, f.Of.Small ? power : power * .5, by, size, link);
            }
        }

        /// <summary>Thrown up and back: it can do nothing until it is down again. The heavier, the less.</summary>
        void Throw(RoadUnit f, double seconds, double px, int by = -1)
        {
            // Whoever draws back stands firm: only an arrow breaks that.
            if (f.Big || f.Rolls > 0 || f.OnBack > 0) return;
            if (by >= 0) f.lastBy = by;
            Leave(f);
            f.Flat = f.Trip = 0;
            f.Nose = false;
            f.Shove += px / f.Of.Weight;
            f.Doing = RoadAct.None;
            f.Cool = Math.Max(f.Cool, .4);
            // (Three on each other's shoulders only stagger.)
            if (f.Stack > 1) return;
            if (f.Air <= 0) f.Air = f.AirOf = seconds / Math.Sqrt(f.Of.Weight);
        }

        static void Slide(RoadUnit u, double dt)
        {
            if (Math.Abs(u.Shove) < .5) { u.Shove = 0; return; }
            // In the air it goes as far as the flight takes.
            double go = u.Shove * (1 - Math.Exp(-dt * (u.Air > 0 ? 4.5 : 9)));
            u.X += go;
            u.Shove -= go;
        }

        // --- What flies ---

        /// <summary>Where it will be then: as far as it is still pushed until then (Slide), and as far as it walks.</summary>
        static double Lead(RoadUnit t, double seconds) => t.hook != null || t.line != null ? Ends(t, seconds) : t.X + t.Shove * (1 - Math.Exp(-seconds * (t.Air > 0 ? 4.5 : 9))) - (t.Air <= 0 && t.Walking ? (t.Rams ? t.run : Feet(t)) * seconds : 0);

        RoadShot Lob(RoadUnit h, RoadLook look, int size, (double x, double z) to, double seconds, double high, double power, double radius)
        {
            // Out of his hand: before him on the road, else on the side he faces.
            var from = Around ? (x: h.Gx + 40 * Math.Cos(h.Turn), z: h.Gz + 40 * Math.Sin(h.Turn)) : (x: h.X + h.Wide, z: 0);
            var s = new RoadShot
            {
                Id = ids++, By = h.Seat, Look = look, Size = size, X0 = from.x, Y0 = 100, Z0 = from.z, X = from.x, Y = 100, Z = from.z, X1 = to.x, Z1 = to.z, High = high, Time = seconds,
                Power = power, Radius = radius, Turn = h.Turn, press = h.press
            };
            Shots.Add(s);
            return s;
        }

        void StepShots(double dt)
        {
            for (int i = 0; i < Shots.Count; i++)
            {
                var s = Shots[i];
                if (s.Wait > 0) { s.Wait -= dt; continue; }
                bool seed = s.Look is RoadLook.Seed or RoadLook.Pepper, rain = s.Look == RoadLook.RainArrow, arrow = rain || s.Look == RoadLook.LongArrow, skill = arrow || s.Look == RoadLook.GreatArrow;
                if (s.Look == RoadLook.Face && !Wearable(s.aim) && !Onward(s)) { Shots.RemoveAt(i--); continue; }
                // (His box comes down behind the one who draws back, wherever that has got to.)
                if (s.Look == RoadLook.Box && s.fools != null && s.fools == Closing) (s.X1, s.Z1) = Ground(BehindHim(s.fools, 0), s.fools.Turn);
                if (s.aim?.Eaten is RoadUnit toad)
                {
                    // Swallowed before it was there: it goes into the Toad.
                    s.aim = toad;
                    if (arrow || seed) toad.meant += Feels(toad, s) * Part(toad, s.By);
                }
                if ((skill || seed || s.Look == RoadLook.Spike) && s.aim != null && (s.aim.Down || s.aim.doomed || s.aim.Aloft) && (rain || seed ? Rained(null) : Prey(s.Size, 1, s.Turn)) is RoadUnit next && next != s.aim)
                {
                    // The one it was meant for fell on the way, or was tossed up by the pan: on to the next, from where it is.
                    s.aim = next;
                    if (arrow || seed) next.meant += Feels(next, s) * Part(next, s.By);
                    s.X0 = s.X;
                    s.Y0 = s.Y;
                    s.Z0 = s.Z;
                    s.T = 0;
                    s.Time = .03 + Between(next, s.X, s.Z) / 2400;
                    s.High = 0;
                }
                if (s.Look == RoadLook.Plane && s.aim != null && (s.aim.Down || s.aim.doomed || s.aim.Aloft)) Flutters(s);
                if (s.board != null) (s.X1, s.Z1, s.Y1) = (s.board.X, s.board.Z, BoardHigh(s.board));
                if (s.aim != null && !s.aim.Down && !s.aim.Aloft)
                {
                    s.X1 = s.aim.Gx;
                    s.Z1 = s.aim.Gz;
                    s.Y1 = s.aim.High + s.aim.Of.Tall * .42;
                }
                s.T += dt;
                // (Fifteen steps of a sixtieth add up to a hair less than a quarter of a second: it lands with the fifteenth all the same, as the preview reckons.)
                double u = s.T >= s.Time - 1e-9 ? 1 : s.T / s.Time;
                s.X = s.X0 + (s.X1 - s.X0) * u;
                s.Z = s.Z0 + (s.Z1 - s.Z0) * u;
                s.Y = s.Y0 * (1 - u) + s.Y1 * u + s.High * 4 * u * (1 - u);
                if (s.Look == RoadLook.Bolt)
                {
                    // (It flies on as far as the hyena's dartboard, even if it has gone through all it can.)
                    bool spent = Through(s), ahead = Boarded(s);
                    if (spent && !ahead || u >= 1) Shots.RemoveAt(i--);
                    continue;
                }
                if (u < 1) continue;
                Shots.RemoveAt(i--);
                Events.Add(new RoadEvent(RoadCue.Land, s.Id, s.X1, s.Size, s.Y1, s.By, s.Look, z: s.Z1));
                if (s.Look == RoadLook.Face) { Pasted(s); continue; }
                if (s.Look == RoadLook.Box) { Opened(s); continue; }
                if (s.Look == RoadLook.Pepper) { Scorches(s); continue; }
                if (s.board != null) { Darted(s, s.board, s.Power); continue; }
                if (s.aim != null)
                {
                    if (arrow || seed) s.aim.meant = Math.Max(0, s.aim.meant - Feels(s.aim, s) * Part(s.aim, s.By));
                    if (s.aim.Aloft) continue;
                    bool breaks = skill && Closes(s.aim, s.Size);
                    seeds = seed;
                    // (Nobody has aimed a paper plane: whoever has begun to draw back meanwhile is left a little health, as with a chase.)
                    if (s.Look == RoadLook.Plane) Spares(s.aim, Feels(s.aim, s), s.By, s.Size);
                    else Hurt(s.aim, Feels(s.aim, s), s.By, s.Size, pulls: skill ? s.press : 0);
                    seeds = false;
                    if (breaks) Break(s.aim, s.By, s.Size);
                    if (skill) Nail(s.aim, s.By, s.Size);
                    if (skill) Sticks(s.aim, s.By, s.Look == RoadLook.GreatArrow ? QuillsIn : 1);
                    continue;
                }
                if (skill || s.Look == RoadLook.Spike) continue;
                var hit = s.Look == RoadLook.Sun ? Seen() : Foes.FindAll(f => !f.Down && Between(f, s.X1, s.Z1) - f.Wide <= s.Radius);
                double middle = Around ? Start + Length(s.X1 - Start, s.Z1) : s.X1;
                foreach (var f in hit)
                {
                    Hurt(f, s.Power, s.By, s.Size, pulls: s.press);
                    // Away from the middle of it.
                    if (!f.Down && s.Size > 1 && !f.Big) f.Shove += (f.X >= middle ? 30 : -12) * s.Size / f.Of.Weight;
                }
            }
        }

        /// <summary>Struck in the middle of it: the ring breaks and its heavy blow does not come.</summary>
        void Break(RoadUnit f, int by, int size)
        {
            bool ripe = Ripe(f, size), ran = f.Rams;
            if (ripe) Cheers(f, by);
            lasts = null;
            Broken++;
            Stops[Heroes[by].Kind]++;
            foreach (var h in Heroes) if (!h.Down) Heroes[by].Blocked += f.Heavy;
            f.Big = f.Rams = false;
            f.Doing = RoadAct.None;
            Events.Add(new RoadEvent(RoadCue.Broken, f.Id, f.X, by: by));
            // Three joined struck a Boar with its own on its back: it rolls already (RoadBoar.cs).
            if (f.Rolls > 0) return;
            if (ripe && !lifting && !f.Down)
            {
                if (Spiky(f)) { Bowls(f, by); return; }
                if (f.Of.Hoops > 0) { Loops(f, by); return; }
                if (f.Swollen) { Burst(f, by); return; }
            }
            Sheds(f, by);
            Topple(f, by);
            if (f.Down) return;
            bool wrong = ripe && Turns(f, by), over = !lifting && Tips(f, by);
            if (Heroes[by].Kind == Frost && Heroes[by].Fork == 1 && !LastBlow(f))
            {
                f.deep = true;
                f.Ice = f.IceOf = DeepTime * (f.Of.Boss ? IceGiant : 1);
                f.Flat = 0;
                Events.Add(new RoadEvent(RoadCue.Frozen, f.Id, f.X, 3, by: by));
            }
            // (With its helmet back to front it stays on its feet: it has something to do. RoadHelmet.cs. And who lies on her back lies there: RoadMother.cs.)
            // (Fooled by the hyena it turns to its own: RoadFace.cs.)
            else if (!wrong && !over && fooling != null) Fool(f, ran);
            else if (!wrong && !over) Throw(f, .45, f.Of.Boss ? 40 : 110);
            f.Cool = Math.Max(f.Cool, .9);
            f.HeavyIn = Math.Max(f.HeavyIn, f.Of.HeavyEvery * .7);
            // (For the mosquito: as long as it does nothing it cannot hit back. RoadMosquito.cs.)
            if (mosquito != null && Heroes[by] != mosquito) (f.Reels, f.reelBy) = (ReelTime, by);
        }
    }
}
