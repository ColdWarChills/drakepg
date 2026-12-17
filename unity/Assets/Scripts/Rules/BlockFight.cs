using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>
    /// A real-time block fight against a line of monsters, with its own hero, two clocks and no session, reward or save
    /// dependencies. Slots are 1..3. Positions in the row and pocket are zero-based. Consume events before the next Advance.
    /// The line walks in from the right: the one in front fights (its cast, its blows), the next BlockData.Sight stand in
    /// sight behind it, alive, with their own HP and statuses, and the rest wait past the edge. A hit reaches those behind
    /// by its move's reach (BlockMove.Reach, BlockData.Reach); status ticks run on every monster in sight. One behind that
    /// falls counts as beaten at once and the line closes up. When the one in front falls the line steps up: the next walks
    /// in for BlockData.WalkIn seconds (blocks keep dropping, kinds with no attack can be played, attacks, Specials and the
    /// weapon wait, its first cast starts on arrival) and one more comes into sight. The row, pocket, HP, Focus, rests, the
    /// hero's statuses and his swing carry through the whole line. Each monster in sight has its own Battle (Line); the
    /// hero's statuses are one list shared by them all. Events carry the Place of the monster they happened to.
    /// </summary>
    public sealed partial class BlockFight
    {
        /// <summary>The fight with the monster in front (Line[0]; each monster of the line has its own Battle, the Player is the same).</summary>
        public Battle Battle { get; private set; }
        public Player Hero => Battle.Player;
        public Enemy Enemy => Battle.Enemy;
        /// <summary>The whole chain is beaten.</summary>
        public bool Won => Beaten == Chain.Count;
        public bool Over => Won || Hero.IsDead;
        public readonly BlockData Rules = Db.Data.Blocks;
        /// <summary>The build in play.</summary>
        public readonly BlockBuild Kit;
        /// <summary>The opening's stage (null in every other fight): its monsters stream in (BlockData.Stream, OpeningRun).</summary>
        public readonly OpeningRun RunStage;
        public BlockStream Stream => FastHand ? Rules.Stream : null;
        public bool Crowd => Spawns != null;
        public readonly bool FastHand;
        public int InitialCount => RunStage?.Def.Start ?? 1;
        /// <summary>Individually timed monsters of a stage or a pack on the map.</summary>
        public readonly IReadOnlyList<OpeningRun.Spawn> Spawns;
        readonly Dictionary<MonsterDef, OpeningRun.Spawn> spawnOf = new Dictionary<MonsterDef, OpeningRun.Spawn>();
        /// <summary>The opening: one of the small ones (drawn smaller, a light blow).</summary>
        public bool IsSmall(MonsterDef def) => def != null && spawnOf.TryGetValue(def, out var s) && s.Small;
        /// <summary>How big a monster is drawn: a small one of the opening Stream.Small, every other 1.</summary>
        public double SizeOf(MonsterDef def) => IsSmall(def) ? Stream.Small : 1;
        /// <summary>Its place in the Chain (the opening's roster), -1 if none.</summary>
        public int IndexOf(MonsterDef def) => spawnOf.TryGetValue(def, out var s) ? s.Index : -1;
        /// <summary>Seconds until the next monster sets out (the opening; it may wait for room in the line).</summary>
        public double SetOutIn => setOut;
        double setOut;
        /// <summary>
        /// Every monster killed, in order: its place in the Chain, what dealt the killing damage ("1", "2", "3": a played run
        /// of that size, "gold": a single that fired as a triple, "special", "swing", "tick"), and how many plays, swings or
        /// ticks hurt it in all (1: it fell to the first thing that touched it).
        /// </summary>
        /// <summary>Every kill: roster index, what did it, how many plays touched it, when, its place (0 the front), whether it was on screen.</summary>
        public readonly List<(int index, string cause, int touches, double real, int place, bool seen)> Kills = new List<(int, string, int, double, int, bool)>();
        readonly Dictionary<Battle, int> touches = new Dictionary<Battle, int>();
        string cause = "tick";
        /// <summary>The cast times of the monster in front (its own, or the rule for a monster with none: BlockData.EncounterOf).</summary>
        public BlockEncounter Encounter => Rules.EncounterOf(Enemy.Def);
        /// <summary>The room the fight is drawn in.</summary>
        public readonly string Room;
        /// <summary>The monsters of the line, in the order they come.</summary>
        public readonly IReadOnlyList<MonsterDef> Chain;
        /// <summary>Monsters of the line killed so far (in front or on the way).</summary>
        public int Beaten { get; private set; }
        /// <summary>The fights with the monsters in sight, the one in front first (Line[0] == Battle). Only living ones.</summary>
        public IReadOnlyList<Battle> Line => line;
        /// <summary>The monsters in sight as the screen reads them, the one in front first.</summary>
        public List<LineFoe> InSight => line.Select((b, i) => new LineFoe(b, i)).ToList();
        /// <summary>Monsters still waiting past the edge.</summary>
        public int Waiting => Chain.Count - nextIn;
        /// <summary>The monster after the one in front (the next in sight, else the next to come), or null.</summary>
        public MonsterDef After => line.Count > 1 ? line[1].Enemy.Def : nextIn < Chain.Count ? Chain[nextIn] : null;
        /// <summary>Monsters that stepped into the front already hurt (HP below max), and ones that fell before reaching it.</summary>
        public int ArrivedHurt, FellOnWay;
        /// <summary>Seconds left of the walk-in (0 = the monster is here).</summary>
        public double WalkIn { get; private set; }
        public double WalkDuration { get; private set; }
        public bool Walking => WalkIn > 0;
        /// <summary>Real seconds each beaten monster took, from its arrival to its death (walk-in left out).</summary>
        public readonly List<double> MonsterSeconds = new List<double>();
        public readonly int[] Pocket = new int[3];
        public readonly int[] Runs = new int[4];
        // Exact run start for the row animation, even if the same kind occurs twice.
        public int LastPlayedSlot { get; private set; }
        public int Specials, Stored, Discarded, Lost, Defends, Clean, Crushes, Blocked, Casts, Next, Drunk;
        public bool Board { get; private set; }
        public bool Slowed { get; private set; }
        public bool Exhausted { get; private set; }
        public bool SecondHalf { get; private set; }
        public double Real, Time, SlowTime, Focus, Lock, Drop, Swing, Cast, Rest, Cover, Shield, Guard, GuardFactor,
            PotionRest, PocketRest;
        public double DropTime => FastHand ? Stream.Drop : SecondHalf ? Rules.FastDrop : Rules.Drop;
        /// <summary>How fast the cast fills: a boss's second half, and statuses with a block-fight Cast (Chill: 20% slower).</summary>
        public double CastSpeed => (SecondHalf ? Rules.FastCast : 1) * Math.Max(.1, 1 + BlockMod("enemy", s => s.Cast));
        /// <summary>The sum of a block-fight status number over the statuses a side carries (the enemy side: the one in front).</summary>
        public double BlockMod(string side, Func<BlockStatus, double> pick) => BlockMod(Battle, side, pick);
        double BlockMod(Battle b, string side, Func<BlockStatus, double> pick)
        {
            double total = 0;
            foreach (var s in b.Statuses(side))
                if (Rules.Statuses != null && Rules.Statuses.TryGetValue(s.Def.Id, out var x)) total += pick(x);
            return total;
        }
        // A hit with no element on a monster deals more while it carries a status with a block-fight Taken (Expose).
        double Plain(Battle b, string element) => (element ?? Hero.WeaponElement) == null ? 1 + BlockMod(b, "enemy", s => s.Taken) : 1;
        /// <summary>Seconds until the monster's cast lands (a walk-in counts).</summary>
        public double UntilHit => (CastTime - Cast) / CastSpeed + WalkIn;
        public double CastTime { get; private set; }
        public bool Healing => Enemy.Def.Tower != null && Battle.Intent.Heal > 0;
        public bool Heavy => Battle.Intent.Windup != null;
        public bool Ready => !Over && Lock <= 0;
        public bool Armed => Board ? Match >= 0 : Pocket[0] != 0 && !Wrong(0) && Pocket[1] != 0 && !Wrong(1)
            && Pocket[2] != 0 && !Wrong(2);
        /// <summary>Healing potions in his bag (every consumable that restores HP).</summary>
        /// <summary>Potions he can drink here: none on a floor with items off (the Spire's No Potions).</summary>
        public int Potions => Battle.NoItems ? 0 : Hero.Data.Inventory.Where(e => Heals(e.ItemId)).Sum(e => e.Qty);
        /// <summary>The potion the button drinks: the block data's potion while he has one, else the smallest healing potion he has.</summary>
        public string PotionId => Hero.CountItem(Rules.Potion) > 0 ? Rules.Potion
            : Hero.Data.Inventory.Where(e => e.Qty > 0 && Heals(e.ItemId)).OrderBy(e => Db.Item(e.ItemId).Restore.Hp.Value)
                .Select(e => e.ItemId).FirstOrDefault() ?? Rules.Potion;
        /// <summary>HP the next potion gives back.</summary>
        public double PotionHeal => Db.Item(PotionId).Restore?.Hp ?? 0;
        static bool Heals(string itemId)
        {
            var def = Db.Item(itemId);
            return def.Type == "consumable" && (def.Restore?.Hp ?? 0) > 0;
        }
        public IReadOnlyList<int> Row => row;
        public readonly List<BattleEvent> Events = new List<BattleEvent>();
        readonly List<int> row = new List<int>();
        readonly int[] bag;
        readonly IRng rng;
        int left;
        // Next came from the bag (an echo's block did not: it goes back only once).
        bool drawn;
        double arrivedReal, arrivedTime;
        // The first monster's arrival waits for the first Advance (it clears Events); the others' twist statuses wait for their arrival in front.
        bool opening = true;
        readonly Dictionary<Battle, List<(string side, ActiveStatus status)>> held = new Dictionary<Battle, List<(string, ActiveStatus)>>();
        readonly List<Battle> line = new List<Battle>();
        // The Chain index of the next monster to come into sight.
        int nextIn;
        const double Epsilon = 1e-8;

        /// <summary>A level 5 hero of the class with the class's armor, three potions and full HP; the build's weapon in hand.</summary>
        public static Player Starter(string id, BlockBuild build = null)
        {
            var data = Db.Data.Blocks;
            var p = Player.CreateNew(Db.Class(id).Name, id);
            while (p.Level < 5) p.AddXp(p.XpNeeded);
            p.UnplaceStatPoints(); // this test hero keeps its own hand-placed points (BlockData points), not the class's list
            foreach (var pair in data.Classes[id].Points)
                for (int n = 0; n < pair.Value; n++) p.SpendStatPoint(pair.Key);
            p.Data.Equipment["body"] = p.MakeGear(p.ClassDef.Armor);
            string item = build?.Weapon.Item;
            if (item != null && p.Data.Equipment["weapon"]?.ItemId != item) p.Data.Equipment["weapon"] = p.MakeGear(item);
            p.AddItem(data.Potion, 3 - p.CountItem(data.Potion));
            p.RestoreFull();
            return p;
        }

        /// <summary>One monster, the class's starting build, a fresh Starter hero (the menu's single fights).</summary>
        public BlockFight(string hero, string monster, bool board = false, IRng rolls = null)
            : this(Starter(hero), BlockBuild.Start(hero), new[] { Db.Monster(monster) }, rolls, board) { }

        /// <summary>A chain of monsters fought one after another by this hero (HP and potions are on the Player).</summary>
        public BlockFight(Player hero, BlockBuild build, IReadOnlyList<MonsterDef> chain, IRng rolls = null,
            bool board = false, string room = null, OpeningRun openingRun = null, IReadOnlyList<OpeningRun.Spawn> spawns = null,
            bool campaign = false)
        {
            if (chain == null || chain.Count == 0) throw new ArgumentException("A block fight needs a monster");
            Board = board;
            RunStage = openingRun;
            Spawns = spawns;
            FastHand = Crowd || OpeningRun.Wood.Cleared(hero);
            if (spawns != null) foreach (var s in spawns) spawnOf[s.Def] = s;
            rng = rolls ?? new SystemRng();
            Kit = build;
            Link = BlockLink.For(hero.Weapon);
            if (WeaponRoles.Current(hero) == WeaponRole.Necromancer) staff = Rules.Necromancy;
            Chain = chain;
            Room = room ?? (Rules.Fights.TryGetValue(chain[0].Id, out var e) ? e.Room : null);
            var slots = new List<int>();
            for (int s = 0; s < 3; s++)
                for (int n = 0; n < build.Bag[s]; n++) slots.Add(s + 1);
            bag = slots.ToArray();
            Battle = new Battle(hero, chain[0], new BlockDice(rng));
            if (campaign || openingRun != null) Battle.Spells = new SpellProgress(hero, build.Kinds.Select(m => m.Id));
            line.Add(Battle);
            nextIn = 1;
            if (!Crowd) Fill(false);
            else
            {
                JoinStream(Battle, 0);
                while (line.Count < Math.Min(Stream.Cap, InitialCount) && nextIn < Chain.Count) SetOut(false);
                setOut = nextIn < Chain.Count ? GapBefore(nextIn) : 0;
            }
            Focus = Rules.Focus;
            StartCast();
            Arrive(false);
            Events.Clear();
            // A charm's extra opening blocks are of the first kind, from outside the bag, and take the place of that many
            // drawn ones at the end of the opening (job 5: the opening keeps its count).
            int count = Math.Min(Rules.Slots, Rules.Opening), extra = Math.Min(build.Extra, count);
            for (int i = 0; i < count - extra; i++) row.Add(Draw());
            Next = Draw();
            for (int i = 0; i < extra; i++) row.Add(1);
            // The opening's first hand is in its data (Retry deals the same).
            var hand = RunStage?.Def.Hand;
            if (hand != null && hand.Length > 0)
            {
                row.Clear();
                row.AddRange(hand.Take(Rules.Slots));
            }
        }

        int Draw()
        {
            drawn = true;
            if (left == 0) left = bag.Length;
            int k = rng.RandInt(0, --left);
            (bag[k], bag[left]) = (bag[left], bag[k]);
            return bag[left];
        }

        public int Run(int start)
        {
            int n = 1;
            while (n < 3 && start + n < row.Count && row[start] == row[start + n]) n++;
            return n;
        }

        public int Match
        {
            get
            {
                var p = Kit.Special.Pattern;
                for (int i = 0; i <= row.Count - 3; i++)
                    if (row[i] == p[0] && row[i + 1] == p[1] && row[i + 2] == p[2]) return i;
                return -1;
            }
        }

        public bool Wrong(int i) => Pocket[i] != 0 && Pocket[i] != Kit.Special.Pattern[i];
        public int Socket(int kind)
        {
            int free = -1;
            for (int i = 0; i < 3; i++)
            {
                if (Pocket[i] != 0) continue;
                if (Kit.Special.Pattern[i] == kind) return i;
                if (free < 0) free = i;
            }
            return free;
        }

        /// <summary>The group the block at this index belongs to may be played now (a walk-in allows only kinds with no attack).</summary>
        public bool CanPlay(int index) => Ready && index >= 0 && index < row.Count && (!Walking || (!Kit.Ranger && Kit.Kinds[row[index] - 1].Harmless));

        // A live switch keeps committed blocks and the pocket's own cooldown.
        public void Toggle() { if (!Over) Board = !Board; }

        public bool Store(int index)
        {
            if (!Ready || Board || PocketRest > 0 || index < 0 || index >= row.Count) return false;
            int socket = Socket(row[index]);
            if (socket < 0) return false;
            Pocket[socket] = row[index];
            row.RemoveAt(index);
            Stored++;
            Lock = FastHand ? 0 : Rules.Hands;
            return true;
        }

        public bool Discard(int slot)
        {
            if (!Ready || Board || slot < 0 || slot >= Pocket.Length || !Wrong(slot)) return false;
            Pocket[slot] = 0;
            Discarded++;
            Lock = FastHand ? 0 : Rules.Hands;
            return true;
        }

        public bool Fire()
        {
            if (!Ready || !Armed || (Walking && !Kit.Special.Harmless)) return false;
            if (Board) row.RemoveRange(Match, 3);
            else
            {
                Array.Clear(Pocket, 0, 3);
                PocketRest = Rules.PocketRest;
            }
            Specials++;
            cause = "special";
            OnSpecial();
            Resolve(Kit.Special, 1, true);
            // The weapon's burst: a Special drops blocks of the first kind at once (from outside the bag; a full row loses them).
            if (Kit.Weapon.Burst > 0 && !Over)
            {
                for (int i = 0; i < Kit.Weapon.Burst; i++)
                    if (row.Count < Rules.Slots) row.Add(1);
                    else { Lost++; Events.Add(new BattleEvent { Kind = "full" }); }
                Events.Add(new BattleEvent { Kind = "burst", Move = Kit.Weapon.Name, MoveId = Kit.Kinds[0].Id, Left = Kit.Weapon.Burst });
            }
            return true;
        }

        public bool Play(int index)
        {
            if (!CanPlay(index)) return false;
            int start = 0;
            while (start + Run(start) <= index) start += Run(start);
            int size = Run(start);
            LastPlayedSlot = start;
            int kind = row[start];
            var move = Kit.Kinds[kind - 1];
            bool linked = size == 1 && Lights(start);
            NotePlay(kind, size, linked);
            cause = linked ? "gold" : size.ToString();
            row.RemoveRange(start, size);
            CheckRemainder(size);
            Runs[size]++;
            if (size == 1 && Kit.Weapon.SingleHaste) Drop += Rules.Haste;
            Resolve(move, linked ? 3 : size, false, kind);
            if (!Over && staff != null) Command(size);
            if (!Over && (linked || size == 3)) Weave(move, kind);
            // Echo (the charm, or a book's own): after a run of 3 the next block to drop is the same kind (the block it replaces goes back in the bag).
            if (size == 3 && (Kit.Has("echo") || move.Echo) && !Over)
            {
                if (drawn) left++;
                drawn = false;
                Next = kind;
                Events.Add(new BattleEvent { Kind = "echo", Move = move.Name, MoveId = move.Id, Left = Next });
            }
            return true;
        }

        // A block drops into the row (or is lost to a full row), and the next is drawn.
        void DropBlock()
        {
            if (row.Count < Rules.Slots) row.Add(Next);
            else { Lost++; Events.Add(new BattleEvent { Kind = "full" }); }
            Next = Draw();
        }

        void Resolve(BlockMove move, int size, bool special, int slot = 0)
        {
            // Presses can overlap. Spending the last tile leaves the draw clock alone.
            Lock = FastHand ? 0 : Rules.Hands;
            int n = size - 1;
            if (!special) Battle.Spells?.Used(move.Id);
            int start = Events.Count;
            bool big = special || size == 3;
            bool flow = big && !Slowed;
            var w = Kit.Weapon;
            double scale = (flow ? 1 + Rules.Flow : 1) * (w.Run > 0 && size == w.Run && !special ? 1 + w.Bonus : 1);
            if (big) Refund(Rules.Refund);
            // Harder against an enemy at half HP or less (Bonus on the event says it was). The one in front decides it.
            bool low = move.Low > 0 && Enemy.Hp <= Enemy.MaxHp / 2;
            Events.Add(new BattleEvent { Kind = special ? "special" : "run", Move = move.Name, MoveId = move.Id, Left = size, Success = flow,
                Bonus = low ? move.Low : 0 });
            var targets = Targets(move.Reach, size, special);
            Unseen();
            if (move.Power != null)
            {
                int hits = move.Hits?[n] ?? 1;
                double power = move.Power[n] * Kit.Hits * scale * Rules.Play * (low ? 1 + move.Low : 1);
                for (int i = 0; i < hits && Enemy.Hp > 0; i++)
                {
                    // The payoff is the one in front's: a hit on one behind gets it while the one in front carries the status.
                    var fed = Fed(move);
                    bool paid = fed != null && Battle.Statuses("enemy").Any(s => s.Def.Id == fed.Status);
                    foreach (var (b, place, share) in targets)
                    {
                        if (place > 0 && b.Enemy.Hp <= 0) continue;
                        double before = b.Enemy.Hp;
                        var e = b.BlockStrike(move.Name, move.Element, power * share * Plain(b, move.Element),
                            place == 0 ? fed : paid ? fed : null, false, move.Blunt, place > 0 && paid);
                        Spared(b, e, before);
                        // One crack on the first hit of a big play. Matching elements already chip on every hit in Strike.
                        if (big && i == 0 && b.Shell > 0 && e.Kind == "hit" && !e.Absorbed && !e.ShellLeft.HasValue)
                            e.ShellLeft = --b.Shell;
                        e.Place = place;
                        Events.Add(e);
                        if (e.Damage > 0) touched.Add(b);
                    }
                }
            }
            foreach (var b in touched) touches[b] = (touches.TryGetValue(b, out int tn) ? tn : 0) + 1;
            touched.Clear();
            bool overflow = false;
            if (move.Heal != null && move.Heal[n] > 0)
            {
                double amount = JsMath.Round(Hero.MaxHp * move.Heal[n] * scale * (1 + Hero.HealBonus + (Battle.Spells?.Bonus("heal") ?? 0)));
                overflow = Hero.Hp + amount > Hero.MaxHp;
                Heal(amount, move.Name);
            }
            if (move.Guard != null) { Guard = Rules.GuardTime; GuardFactor = move.Guard[n]; }
            if (big && move.Shield) Shield = Rules.Shield;
            int first = Events.Count;
            // A status for the foe goes on every monster the move reaches, each rolled at its odds; one on himself once.
            if (move.Status != null && (move.Odds == null || move.Odds[n] > 0))
                Apply(targets, new Apply { Status = move.Status, Self = move.Self, Turns = move.Turns[n], Chance = move.Odds?[n] }, move.Element);
            if (move.Extra != null) Apply(targets, move.Extra, move.Element);
            WindEffects(move, first);
            if (!special) Techniques(move, start, first, overflow);
            Track(first);
            if (move.Delay != null && move.Delay[n] > 0 && Enemy.Hp > 0 && !Walking && Unshaken(move.Name, move.Id))
            {
                // The cast is pushed back: its bar may sit below empty until the pushed seconds have passed.
                Cast -= move.Delay[n] * CastSpeed;
                Events.Add(new BattleEvent { Kind = "delay", Move = move.Name, MoveId = move.Id, Bonus = move.Delay[n] });
            }
            // The weapon's own push (the Maul): a run of 3 of any kind pushes the cast back too.
            if (w.Delay > 0 && !special && size == 3 && Enemy.Hp > 0 && !Walking && Unshaken(w.Name, w.Id))
            {
                Cast -= w.Delay * CastSpeed;
                Events.Add(new BattleEvent { Kind = "delay", Move = w.Name, MoveId = w.Id, Bonus = w.Delay });
            }
            // The weapon's own Focus (the Orb): a run of 3 or a Special gives some back.
            if (w.Focus > 0 && big)
            {
                Refund(w.Focus);
                Events.Add(new BattleEvent { Kind = "focus", Move = w.Name, MoveId = w.Id, Bonus = w.Focus });
            }
            if (move.Haste != null && move.Haste[n] > 0)
            {
                Drop += move.Haste[n];
                Events.Add(new BattleEvent { Kind = "haste", Move = move.Name, MoveId = move.Id, Bonus = move.Haste[n] });
            }
            if (move.Focus != null && move.Focus[n] > 0)
            {
                Refund(move.Focus[n]);
                Events.Add(new BattleEvent { Kind = "focus", Move = move.Name, MoveId = move.Id, Bonus = move.Focus[n] });
            }
            // Rallying Roar: blocks of the first kind drop at once, from outside the bag (the wand's burst, on a book).
            if (move.Bring != null && move.Bring[n] > 0 && !Over)
            {
                for (int i = 0; i < move.Bring[n]; i++)
                    if (row.Count < Rules.Slots) row.Add(1);
                    else { Lost++; Events.Add(new BattleEvent { Kind = "full" }); }
                Events.Add(new BattleEvent { Kind = "burst", Move = move.Name, MoveId = Kit.Kinds[0].Id, Left = move.Bring[n] });
            }
            // Shadowstep: the next blocks from the bag drop at once (the drop timer keeps its count).
            if (move.Pull != null && move.Pull[n] > 0 && !Over)
            {
                for (int i = 0; i < move.Pull[n]; i++) DropBlock();
                Events.Add(new BattleEvent { Kind = "pull", Move = move.Name, MoveId = move.Id, Left = move.Pull[n] });
            }
            if (big && Healing && Enemy.Hp > 0)
            {
                Events.Add(new BattleEvent { Kind = "interrupt", Move = Battle.Intent.Name });
                Battle.BreakHeal();
                Cast = 0;
                StartCast();
            }
            if (Kit.Ranger && !special) Shoot(slot, size);
            Phase();
            Fell();
        }

        readonly HashSet<Battle> touched = new HashSet<Battle>();

        void Apply(List<(Battle b, int place, double share)> targets, Apply status, string element)
        {
            if (status.Self)
            {
                Battle.BlockApply(Events, status, element);
                return;
            }
            foreach (var (b, place, _) in targets)
            {
                if (place > 0 && b.Enemy.Hp <= 0) continue;
                int from = Events.Count;
                b.BlockApply(Events, status, element);
                for (int i = from; i < Events.Count; i++) Events[i].Place = place;
            }
        }

        /// <summary>
        /// The monsters a hit of this reach lands on now, with the share of the hit each takes: near the one in front;
        /// through every one in sight, BlockData.Reach.Through by place; far a kind's run by its size, a Special all in sight
        /// (Reach.Far, Reach.FarSpecial). A swing is one block (size 1).
        /// </summary>
        public List<(Battle b, int place, double share)> Targets(string reach, int size, bool special)
        {
            var list = new List<(Battle, int, double)> { (Battle, 0, 1.0) };
            var r = Crowd ? Stream.Reach : Rules.Reach;
            double[] shares = reach == "through" ? r.Through
                : reach == "far" ? (special ? r.FarSpecial : r.Far[Math.Max(1, Math.Min(size, r.Far.Length)) - 1]) : null;
            if (shares == null) return list;
            for (int p = 1; p < line.Count && p < shares.Length; p++)
                if (shares[p] > 0) list.Add((line[p], p, shares[p]));
            return list;
        }

        /// <summary>How many monsters a play of this move would land on now (a kind's run of `size`, or the Special).</summary>
        public int Reached(BlockMove move, int size, bool special) =>
            move?.Power == null && (move?.Status == null || move.Self) ? 0 : Targets(move.Reach, size, special).Count(t => t.b.Enemy.Hp > 0);

        // The Payoff a hit feeds on: the move's own, or the first of its Also statuses the foe carries now (with the same bonus).
        Payoff Fed(BlockMove move)
        {
            var own = move.Payoff;
            if (own == null || move.Also == null) return own;
            var on = Battle.Statuses("enemy");
            foreach (var s in on) if (s.Def.Id == own.Status) return own;
            foreach (string id in move.Also)
                foreach (var s in on)
                    if (s.Def.Id == id) return new Payoff { Status = id, Bonus = own.Bonus };
            return own;
        }

        /// <summary>
        /// The payoff `move` (a kind or the Special) would get if it hit right now: its own status or one of its Also
        /// statuses is on the foe in front. Null when none is, when it has no payoff or no hit, or while no foe is here.
        /// </summary>
        public Payoff PaysNow(BlockMove move)
        {
            if (move?.Payoff == null || move.Power == null || Walking || Enemy.Hp <= 0) return null;
            var on = Battle.Statuses("enemy");
            foreach (var s in on) if (s.Def.Id == move.Payoff.Status) return move.Payoff;
            if (move.Also != null)
                foreach (string id in move.Also)
                    foreach (var s in on)
                        if (s.Def.Id == id) return new Payoff { Status = id, Bonus = move.Payoff.Bonus };
            return null;
        }

        /// <summary>The hover line of a kind that pays now ("Hits 50% harder: the foe is Poisoned"), or null.</summary>
        public string PaysNowLine(BlockMove move)
        {
            var p = PaysNow(move);
            return p == null ? null : $"Hits {p.Bonus * 100:0}% harder: the foe is {FoeIs(p.Status)}";
        }

        static string FoeIs(string status) => status switch
        {
            "poison" => "Poisoned",
            "expose" => "Exposed",
            "chill" => "Chilled",
            "weaken" => "Weakened",
            "burn" => "Burning",
            "marked" => "Marked",
            "shock" => "Shocked",
            "bleed" => "Bleeding",
            "stun" => "Stunned",
            "freeze" => "Frozen",
            _ => Db.Status(status).Name,
        };

        public bool Defend()
        {
            if (!Ready || Rest > 0) return false;
            Rest = Rules.Rest;
            Cover = Rules.Defend;
            Lock = FastHand ? 0 : Rules.Hands;
            counterDealt = false;
            Defends++;
            Events.Add(new BattleEvent { Kind = "defend" });
            return true;
        }

        public bool Potion()
        {
            string id = PotionId;
            if (Over || Battle.NoItems || PotionRest > 0 || Hero.Hp >= Hero.MaxHp || !Hero.RemoveItem(id)) return false;
            PotionRest = Rules.PotionRest;
            Drunk++;
            Heal(Db.Item(id).Restore.Hp.Value, "Potion");
            return true;
        }

        void Heal(double amount, string name) => Events.Add(new BattleEvent
            { Kind = "heal", Source = "player", Move = name, Hp = Hero.Heal(amount) });

        /// <summary>
        /// A push on the cast may land: false on a Spire floor with the Unshakable twist (its turn-based meaning, no stun or
        /// Freeze, has nothing to hold in a block fight: here nothing pushes its cast back); it says so ("steady"). A monster
        /// immune to stun on a map (the guards, the bosses) still has its cast pushed back.
        /// </summary>
        bool Unshaken(string name, string id)
        {
            if (!(Enemy.Def.Tower?.Twists.Any(t => Db.Twist(t).Unshakable) ?? false)) return true;
            Events.Add(new BattleEvent { Kind = "steady", Move = name, MoveId = id });
            return false;
        }

        void Refund(double seconds) => Focus = Math.Min(Rules.Focus, Focus + seconds);

        double CastLength(Battle b)
        {
            var move = b.Intent;
            var def = b.Enemy.Def;
            var encounter = Rules.EncounterOf(def);
            double duration = def.Tower != null && move.Heal > 0 ? encounter.Cast :
                encounter.Moves.TryGetValue(move.Name, out double time) ? time :
                move.Windup != null || move.Power == 0 ? Rules.QuickCast : encounter.Cast;
            if (RunStage != null) return duration * RunStage.Def.Cast * (IsSmall(def) ? Stream.SmallCast : 1);
            return spawnOf.TryGetValue(def, out var spawn) ? duration * spawn.CastScale : duration;
        }

        void StartCast() => CastTime = CastLength(Battle);

        // The front uses Cast and CastTime as usual, including moves that delay or interrupt it.
        // A follower owns its clock from departure. Promotion transfers it without a fresh wind-up.
        sealed class AttackClock
        {
            public double Cast, Period, Walk;
        }
        readonly Dictionary<Battle, AttackClock> attacks = new Dictionary<Battle, AttackClock>();
        bool counterDealt;

        void JoinStream(Battle b, int together)
        {
            attacks[b] = new AttackClock { Cast = -together * Stream.Stagger, Period = CastLength(b) };
        }

        public double SpeedOf(Battle b) => b == Battle ? CastSpeed : Math.Max(.1, 1 + BlockMod(b, "enemy", s => s.Cast));
        public double PeriodOf(Battle b) => b == Battle ? CastTime : attacks[b].Period;
        public double CastOf(Battle b) => b == Battle ? Cast : attacks[b].Cast;
        public double SecondsTo(Battle b) => b == Battle ? UntilHit : (PeriodOf(b) - CastOf(b)) / SpeedOf(b);
        public double ApproachOf(Battle b) => attacks.TryGetValue(b, out var a) ? a.Walk : 1;

        // The next damaging attack sets the Defend cue, even if the front is slower or buffing.
        public Battle NextAttacker
        {
            get
            {
                if (!Crowd || Over) return Battle;
                Battle soonest = null;
                double seconds = double.PositiveInfinity;
                foreach (var b in line)
                {
                    if (b.Intent.Power <= 0 || !OnScreen(b)) continue;
                    double due = SecondsTo(b);
                    if (due < seconds) { seconds = due; soonest = b; }
                }
                return soonest ?? Battle;
            }
        }

        void AdvanceAttack(Battle b, int place, double dt)
        {
            double elapsed = dt * SpeedOf(b);
            double period = PeriodOf(b);
            double progress = CastOf(b) + elapsed;
            if (Crowd)
            {
                var a = attacks[b];
                a.Walk = Math.Min(1, a.Walk + elapsed / Math.Min(Stream.Approach, period));
                if (progress + Epsilon >= period && !OnScreen(b)) progress = 0;
            }
            bool due = progress + Epsilon >= period;
            if (due) progress -= period;
            if (place == 0) Cast = progress;
            else attacks[b].Cast = progress;
            if (!due) return;
            Casts++;
            var move = b.Intent;
            bool clean = move.Power > 0 && Cover > 0;
            int first = Events.Count;
            var result = b.BlockCast(Events, Cover > 0 || Shield > 0, Guard > 0 ? GuardFactor : 1);
            for (int j = first; j < Events.Count; j++) Events[j].Place = place;
            ReactToAttack(result, place);
            if (move.Name == "Root Crush") { Crushes++; if (clean || Shield > 0) Blocked++; }
            if (result.Kind == "hit") Guard = 0;
            if (clean && Crowd)
            {
                attacks[b].Walk = 0;
                Events.Add(new BattleEvent { Kind = "repel", Place = place });
            }
            if (clean && (!Crowd || !counterDealt))
            {
                counterDealt = true;
                Clean++;
                if (Link?.Rule == "parry") saved = true;
                Rest = Math.Max(0, Rest - Rules.CleanRest);
                Refund(Rules.CleanFocus);
                Events.Add(new BattleEvent { Kind = "clean" });
                if (Crowd)
                {
                    int extra = Math.Min(Stream.Counter, Rules.Slots - row.Count);
                    for (int i = 0; i < extra; i++) DropBlock();
                    if (extra > 0) Events.Add(new BattleEvent { Kind = "counter", Left = extra });
                }
            }
            Track(first);
            if (place == 0) StartCast();
            else attacks[b].Period = CastLength(b);
        }

        // Monsters come into sight from past the edge until BlockData.Sight stand behind the one in front. Each gets its own
        // Battle with the hero's statuses shared and the map fight's settings; its twist statuses wait for its arrival in front.
        void Fill(bool shown)
        {
            while (line.Count < 1 + Math.Max(0, Rules.Sight) && nextIn < Chain.Count) SetOut(shown);
        }

        // The next monster of the Chain joins the line at its back (the opening: it sets out, far past the right edge).
        void SetOut(bool shown)
        {
            var def = Chain[nextIn++];
            var b = new Battle(Hero, def, new BlockDice(rng))
                { ZoneId = Battle.ZoneId, RewardScale = Battle.RewardScale, Tutorial = Battle.Tutorial, NoMana = Battle.NoMana };
            held[b] = b.BlockHold();
            b.BlockShare(Battle);
            b.Spells = Battle.Spells;
            b.PackLeader = Battle.PackLeader;
            line.Add(b);
            // The opening: one setting out once the fight runs is past the right edge for Stream.Unseen s (the start's line
            // stands on screen from the first frame).
            if (Crowd)
            {
                int together = opening ? line.Count - 1 : outAt.Values.Count(t => t == Time);
                JoinStream(b, together);
                if (!opening) outAt[b] = Time;
            }
            if (shown) Events.Add(new BattleEvent { Kind = "sight", Place = line.Count - 1, Move = def.Name, MoveId = def.Id,
                Left = Chain.Count - Beaten });
            if (Crowd) setOut = nextIn < Chain.Count ? GapBefore(nextIn) : 0;
        }

        readonly Dictionary<Battle, double> outAt = new Dictionary<Battle, double>();

        /// <summary>Whether this one of the line can be seen: the start's line, or one that set out at least
        /// Stream.Unseen s ago (before that it is past the right edge). Always true outside the opening.</summary>
        public bool OnScreen(Battle b) => !Crowd || (Seen != null ? Seen(b) : OnClock(b));

        /// <summary>The clock's word on OnScreen (no view, or one the view has not drawn): set out Stream.Unseen s ago.</summary>
        public bool OnClock(Battle b) => !outAt.TryGetValue(b, out double t) || Time - t + Epsilon >= Stream.Unseen;

        /// <summary>
        /// Whether the screen shows this one of the line (set by the fight's view, which knows where each is drawn): when
        /// set it decides OnScreen in place of the Stream.Unseen clock, so nothing drawn past the edge can be killed.
        /// </summary>
        public Func<Battle, bool> Seen;

        /// <summary>Seconds since this one set out (the view times its walk past the edge by it); large for the start's line.</summary>
        public double OutFor(Battle b) => outAt.TryGetValue(b, out double t) ? Time - t : 99;

        // Nothing dies unseen: one still past the edge cannot be brought below Stream.Floor.
        void Unseen()
        {
            if (!Crowd || !Stream.Spare) return;
            foreach (var b in line) b.Floor = OnScreen(b) ? 0 : Stream.Floor;
        }

        // A hit on one held up by its floor says what it took, not the whole blow.
        static void Spared(Battle b, BattleEvent e, double before)
        {
            if (b.Floor > 0 && e != null && e.Damage > before - b.Enemy.Hp) e.Damage = Math.Max(0, before - b.Enemy.Hp);
        }

        double GapBefore(int index) => Spawns != null && index < Spawns.Count ? Spawns[index].Gap : Stream.Every;

        // The opening's clock: the next sets out when its gap has passed and the line has room, at once while fewer than
        // Least are alive.
        void StreamOn(double dt)
        {
            setOut = Math.Max(0, setOut - dt);
            while (nextIn < Chain.Count && line.Count < Stream.Cap && (setOut <= Epsilon || (RunStage != null && line.Count < Stream.Least))
                   && (Spawns == null || IsSmall(Chain[nextIn]) || line.Count(b => !IsSmall(b.Enemy.Def)) < Stream.Bigs))
                SetOut(true);
        }

        void Killed(Battle b)
        {
            if (MarkedTarget == b) MarkedTarget = null;
            if (staff != null) Raise(b);
            Kills.Add((IndexOf(b.Enemy.Def), cause, touches.TryGetValue(b, out int t) ? t : 0, Real, Math.Max(0, line.IndexOf(b)), OnScreen(b)));
            touches.Remove(b);
            outAt.Remove(b);
            attacks.Remove(b);
        }

        // Monsters down: one behind the front counts as beaten at once and the line closes up ("fell", at its place); the one
        // in front is counted and dropped with its statuses, the line steps up and the next walks in ("next"), or the line is won.
        bool Fell()
        {
            // Both sides can fall in one step. Do not advance the line or pay a win after the hero falls.
            if (Over) return false;
            Deaths();
            bool any = false;
            for (int i = line.Count - 1; i >= 1; i--)
            {
                var b = line[i];
                if (b.Enemy.Hp > 0) continue;
                Beaten++;
                FellOnWay++;
                Killed(b);
                clocks.RemoveAll(c => c.Owner == b);
                held.Remove(b);
                line.RemoveAt(i);
                Events.Add(new BattleEvent { Kind = "fell", Place = i, Move = b.Enemy.Def.Name, MoveId = b.Enemy.Def.Id,
                    Left = Chain.Count - Beaten });
                any = true;
            }
            if (Enemy.Hp > 0)
            {
                if (any && !Crowd) Fill(true);
                return any;
            }
            MonsterSeconds.Add(Real - arrivedReal);
            Beaten++;
            Killed(Battle);
            var old = Battle;
            clocks.RemoveAll(c => c.Owner == old);
            if (Won)
            {
                raised.Clear();
                // The books train once, when the whole line is down (a stage's hero is a copy: OpeningRun.Collect pays the real one).
                if (RunStage == null) Battle.Spells?.Award(Hero);
                Events.Add(new BattleEvent { Kind = "won", Move = Enemy.Def.Name, MoveId = Enemy.Def.Id });
                return true;
            }
            line.RemoveAt(0);
            if (Crowd)
            {
                // The opening: the next one is already on its way and takes the front where it stands (one sets out at once
                // when none is). Its walk and attack continue from where they were.
                if (line.Count == 0) SetOut(true);
                Battle = line[0];
                SecondHalf = false;
                WalkIn = WalkDuration = 0;
                Cast = attacks[Battle].Cast;
                CastTime = attacks[Battle].Period;
                Events.Add(new BattleEvent { Kind = "next", Move = Enemy.Def.Name, MoveId = Enemy.Def.Id, Left = Chain.Count - Beaten });
                Arrive(true);
                return true;
            }
            Fill(true);
            Battle = line[0];
            SecondHalf = false;
            WalkIn = WalkDuration = Rules.WalkIn;
            Cast = 0;
            StartCast();
            Events.Add(new BattleEvent { Kind = "next", Move = Enemy.Def.Name, MoveId = Enemy.Def.Id, Left = Chain.Count - Beaten });
            if (!Walking) Arrive(true);
            return true;
        }

        // Start tracking time in front and any held twist statuses. Stream attackers keep their own clocks.
        void Arrive(bool shown)
        {
            arrivedReal = Real;
            arrivedTime = Time;
            if (shown)
            {
                Events.Add(ArriveEvent());
                if (Enemy.Hp < Enemy.MaxHp) ArrivedHurt++;
            }
            if (held.TryGetValue(Battle, out var h))
            {
                Battle.BlockRestore(h);
                held.Remove(Battle);
            }
            int first = Events.Count;
            Events.AddRange(Battle.StartEvents);
            Track(first);
        }

        BattleEvent ArriveEvent() => new BattleEvent { Kind = "arrive", Move = Enemy.Def.Name, MoveId = Enemy.Def.Id,
            Left = Chain.Count - Beaten };

        sealed class Clock
        {
            public string Side;
            /// <summary>The monster's fight it ticks on (an enemy-side status), null for the hero's.</summary>
            public Battle Owner;
            public ActiveStatus Status;
            public double End, Next;
        }
        readonly List<Clock> clocks = new List<Clock>();

        void Track(int first)
        {
            for (int i = first; i < Events.Count; i++)
            {
                var e = Events[i];
                if (e.Kind != "status") continue;
                var owner = e.Target == "enemy" ? line[Math.Min(e.Place, line.Count - 1)] : null;
                var clock = clocks.Find(c => c.Side == e.Target && c.Owner == owner && c.Status.Def.Id == e.Status);
                if (clock == null)
                {
                    var statuses = (owner ?? Battle).Statuses(e.Target);
                    clock = new Clock { Side = e.Target, Owner = owner, Next = Time + Rules.Turn };
                    foreach (var s in statuses) if (s.Def.Id == e.Status) clock.Status = s;
                    clocks.Add(clock);
                }
                clock.End = Math.Max(clock.End, Time + e.Turns * Rules.Turn);
            }
        }

        public double Remaining(ActiveStatus status)
        {
            foreach (var c in clocks) if (c.Status == status) return c.End - Time;
            return 0;
        }

        void Statuses()
        {
            // Every monster in sight ticks on its own statuses; one that is down waits for Fell to take its clocks.
            for (int i = clocks.Count - 1; i >= 0; i--)
            {
                var c = clocks[i];
                var b = c.Owner ?? Battle;
                if (c.Owner != null && b.Enemy.Hp <= 0) continue;
                if (Time + Epsilon >= c.Next)
                {
                    c.Next += Rules.Turn;
                    int place = c.Owner == null ? 0 : Math.Max(0, line.IndexOf(b));
                    if (c.Status.Tick > 0)
                    {
                        cause = "tick";
                        double before = b.Enemy.Hp;
                        double scale = c.Side == "enemy" && c.Status.Element == null ? Plain(b, null) : 1;
                        if (c.Side == "enemy" && c.Status.Def.Id == "burn" && c.Next > c.End + Epsilon)
                            scale *= 1 + (b.Spells?.Bonus("blast") ?? 0);
                        var e = b.BlockTick(c.Side, c.Status, scale);
                        if (c.Side == "enemy") Spared(b, e, before);
                        e.Place = place;
                        Events.Add(e);
                        if (c.Side == "enemy" && e.Damage > 0) touches[b] = (touches.TryGetValue(b, out int tn) ? tn : 0) + 1;
                    }
                    if ((c.Status.Def.Regen ?? 0) != 0)
                    {
                        var e = b.BlockRegen(c.Side, c.Status);
                        e.Place = place;
                        Events.Add(e);
                    }
                    if (Over) return;
                    if (c.Owner != null && b.Enemy.Hp <= 0) continue;
                }
                if (Time + Epsilon < c.End) continue;
                b.BlockExpire(c.Side, c.Status);
                clocks.RemoveAt(i);
            }
        }

        void Phase()
        {
            if (Enemy.Hp <= 0 || Over || Walking) return;
            if (Enemy.Def.Tower != null && (Enemy.Def.Phase != null || Enemy.Def.Shell != null))
            {
                var old = Enemy.Def;
                Battle.CheckPhase(Events);
                if (old != Enemy.Def)
                {
                    // Show the new tell for its full duration, even when the previous cast was almost finished.
                    Cast = 0;
                    StartCast();
                    if (Enemy.Def.Boss) SecondHalf = true;
                    return;
                }
            }
            if (SecondHalf || !Enemy.Def.Boss || Enemy.Hp > Enemy.MaxHp / 2) return;
            SecondHalf = true;
            Events.Add(new BattleEvent { Kind = "phase" });
        }

        static double Down(double timer, double dt) => timer <= dt + Epsilon ? 0 : timer - dt;

        void ShowFollowers()
        {
            for (int p = 1; p < line.Count; p++)
                Events.Add(new BattleEvent { Kind = "sight", Place = p, Move = line[p].Enemy.Def.Name,
                    MoveId = line[p].Enemy.Def.Id, Left = Chain.Count - Beaten });
        }

        public List<BattleEvent> Advance(double realSeconds, bool slowHeld)
        {
            Events.Clear();
            if (opening)
            {
                // The first monster is here: say so, with the statuses a twist gave it (timed from the fight's start).
                opening = false;
                if (Beaten == 0)
                {
                    Events.Add(ArriveEvent());
                    Events.AddRange(Battle.StartEvents);
                    ShowFollowers();
                }
            }
            while (realSeconds > Epsilon && !Over)
            {
                double dt = Math.Min(1.0 / 60, realSeconds);
                if (Focus + Epsilon >= Rules.Unlock) Exhausted = false;
                Slowed = slowHeld && !Exhausted && Focus > 0;
                if (Slowed)
                {
                    dt = Math.Min(dt, Focus);
                    SlowTime += dt;
                    Focus = Down(Focus, dt);
                    if (Focus == 0) Exhausted = true;
                }
                else Refund(dt * Rules.Refill);
                Real += dt;
                realSeconds -= dt;
                Lock = Down(Lock, dt);
                Step(Slowed ? dt * Rules.Slow : dt);
                if (Exhausted) Slowed = false;
            }
            return Events;
        }

        void Step(double dt)
        {
            Time += dt;
            if (Crowd) StreamOn(dt);
            Unseen();
            if (Marks > 0) AcquireMark();
            if (Walking)
            {
                WalkIn = Down(WalkIn, dt);
                if (!Walking) Arrive(true);
            }
            if (!Walking)
            {
                int turn = (int)((Time - arrivedTime + Epsilon) / Rules.Turn);
                if (turn != Battle.Turn && turn >= Battle.EnrageTurn) Events.Add(new BattleEvent { Kind = "enrage" });
                Battle.Turn = turn;
            }
            Rest = Down(Rest, dt);
            PotionRest = Down(PotionRest, dt);
            PocketRest = Down(PocketRest, dt);
            Statuses();
            if (Over) return;
            Fell();
            if (Over) return;
            if (!Walking)
            {
                Swing += dt;
                if (Swing + Epsilon >= Kit.Swing)
                {
                    Swing -= Kit.Swing;
                    cause = "swing";
                    var w = Kit.Weapon;
                    for (int i = 0; i < Kit.Strikes && !Over && Enemy.Hp > 0; i++)
                        foreach (var (b, place, share) in Targets(w.Reach, w.Reach == "far" ? 2 : 1, false))
                        {
                            if (place > 0 && b.Enemy.Hp <= 0) continue;
                            double before = b.Enemy.Hp;
                            var e = b.BlockStrike(Hero.Weapon?.Name ?? w.Name, null, Kit.Power * share * Plain(b, null), null, true, w.Blunt);
                            Spared(b, e, before);
                            e.Place = place;
                            Events.Add(e);
                            if (e.Damage > 0) touches[b] = (touches.TryGetValue(b, out int tn) ? tn : 0) + 1;
                            if (place == 0 && w.BoltHaste && e.Kind == "hit") Drop += Rules.Haste;
                            // The weapon's own status (Darts: Poison), rolled for each strike that lands, on the monster it hit.
                            if (w.Status != null && e.Kind == "hit" && b.Enemy.Hp > 0)
                                Apply(new List<(Battle, int, double)> { (b, place, share) },
                                    new Apply { Status = w.Status, Turns = w.Turns, Chance = w.Odds }, null);
                        }
                }
                if (Over) return;
                Fell();
                if (Over) return;
                Phase();
            }
            if (raised.Count > 0 && !Over)
            {
                AdvanceRaised();
                if (Over) return;
            }
            Drop += dt;
            if (Drop + Epsilon >= DropTime)
            {
                Drop -= DropTime;
                DropBlock();
            }
            if (!Walking)
            {
                int attackers = !Crowd ? 1 : line.Count;
                for (int i = 0; i < attackers && !Over; i++) AdvanceAttack(line[i], i, dt);
                Fell();
            }
            Cover = Down(Cover, dt);
            Guard = Down(Guard, dt);
            Shield = Down(Shield, dt);
        }
    }

    /// <summary>A monster in sight in a block fight's line, as the screen reads it (BlockFight.InSight).</summary>
    public sealed class LineFoe
    {
        /// <summary>Its own fight (the hero is shared).</summary>
        public readonly Battle Battle;
        /// <summary>0 the one in front, then 1, 2 behind it.</summary>
        public readonly int Place;
        public MonsterDef Def => Battle.Enemy.Def;
        public double Hp => Battle.Enemy.Hp;
        public double MaxHp => Battle.Enemy.MaxHp;
        public IReadOnlyList<ActiveStatus> Statuses => Battle.Statuses("enemy");

        public LineFoe(Battle battle, int place)
        {
            Battle = battle;
            Place = place;
        }
    }
}
