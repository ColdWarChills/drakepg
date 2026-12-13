using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>
    /// A real-time block fight against a chain of monsters, with its own hero, two clocks and no session, reward or save
    /// dependencies. Slots are 1..3. Positions in the row and pocket are zero-based. Consume events before the next Advance.
    /// Inside a chain the row, pocket, HP, Focus, rests, the hero's statuses and his swing carry from one monster to the
    /// next; a dead monster's statuses go with it. The next monster walks in for BlockData.WalkIn seconds: blocks keep
    /// dropping, kinds with no attack can be played, attacks, Specials and the weapon wait, its first cast starts on arrival.
    /// </summary>
    public sealed class BlockFight
    {
        /// <summary>The fight with the monster in front (a new Battle for each monster of the chain; the Player is the same).</summary>
        public Battle Battle { get; private set; }
        public Player Hero => Battle.Player;
        public Enemy Enemy => Battle.Enemy;
        /// <summary>The whole chain is beaten.</summary>
        public bool Won => Beaten == Chain.Count;
        public bool Over => Won || Hero.IsDead;
        public readonly BlockData Rules = Db.Data.Blocks;
        /// <summary>The build in play.</summary>
        public readonly BlockBuild Kit;
        /// <summary>The cast times of the monster in front (its own, or the rule for a monster with none: BlockData.EncounterOf).</summary>
        public BlockEncounter Encounter => Rules.EncounterOf(Enemy.Def);
        /// <summary>The room the fight is drawn in.</summary>
        public readonly string Room;
        /// <summary>The monsters, in order. Chain[Beaten] is the one in front (or walking in) until the chain is won.</summary>
        public readonly IReadOnlyList<MonsterDef> Chain;
        /// <summary>Monsters of the chain killed so far.</summary>
        public int Beaten { get; private set; }
        /// <summary>The monster after the one in front, or null.</summary>
        public MonsterDef After => Beaten + 1 < Chain.Count ? Chain[Beaten + 1] : null;
        /// <summary>Seconds left of the walk-in (0 = the monster is here).</summary>
        public double WalkIn { get; private set; }
        public bool Walking => WalkIn > 0;
        /// <summary>Real seconds each beaten monster took, from its arrival to its death (walk-in left out).</summary>
        public readonly List<double> MonsterSeconds = new List<double>();
        public readonly int[] Pocket = new int[3];
        public readonly int[] Runs = new int[4];
        public int Specials, Stored, Discarded, Lost, Defends, Clean, Crushes, Blocked, Casts, Next, Drunk;
        public bool Board { get; private set; }
        public bool Slowed { get; private set; }
        public bool Exhausted { get; private set; }
        public bool SecondHalf { get; private set; }
        public double Real, Time, SlowTime, Focus, Lock, Drop, Swing, Cast, Rest, Cover, Shield, Guard, GuardFactor,
            PotionRest, PocketRest;
        public double DropTime => SecondHalf ? Rules.FastDrop : Rules.Drop;
        /// <summary>How fast the cast fills: a boss's second half, and statuses with a block-fight Cast (Chill: 20% slower).</summary>
        public double CastSpeed => (SecondHalf ? Rules.FastCast : 1) * Math.Max(.1, 1 + BlockMod("enemy", s => s.Cast));
        /// <summary>The sum of a block-fight status number over the statuses a side carries.</summary>
        public double BlockMod(string side, Func<BlockStatus, double> pick)
        {
            double total = 0;
            foreach (var s in Battle.Statuses(side))
                if (Rules.Statuses != null && Rules.Statuses.TryGetValue(s.Def.Id, out var b)) total += pick(b);
            return total;
        }
        // A hit with no element on the enemy deals more while it carries a status with a block-fight Taken (Expose).
        double Plain(string element) => (element ?? Hero.WeaponElement) == null ? 1 + BlockMod("enemy", s => s.Taken) : 1;
        /// <summary>Seconds until the monster's cast lands (a walk-in counts).</summary>
        public double UntilHit => (CastTime - Cast) / CastSpeed + WalkIn;
        public double CastTime { get; private set; }
        public bool Heavy => Battle.Intent.Windup != null;
        public bool Ready => !Over && Lock <= 0;
        public bool Armed => Board ? Match >= 0 : Pocket[0] != 0 && !Wrong(0) && Pocket[1] != 0 && !Wrong(1)
            && Pocket[2] != 0 && !Wrong(2);
        /// <summary>Healing potions in his bag (every consumable that restores HP).</summary>
        public int Potions => Hero.Data.Inventory.Where(e => Heals(e.ItemId)).Sum(e => e.Qty);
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
        // The first monster's arrival waits for the first Advance (it clears Events); the next one's twist statuses wait for its arrival.
        bool opening = true;
        List<(string side, ActiveStatus status)> held;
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
            bool board = false, string room = null)
        {
            if (chain == null || chain.Count == 0) throw new ArgumentException("A block fight needs a monster");
            Board = board;
            rng = rolls ?? new SystemRng();
            Kit = build;
            Chain = chain;
            Room = room ?? (Rules.Fights.TryGetValue(chain[0].Id, out var e) ? e.Room : null);
            var slots = new List<int>();
            for (int s = 0; s < 3; s++)
                for (int n = 0; n < build.Bag[s]; n++) slots.Add(s + 1);
            bag = slots.ToArray();
            Battle = new Battle(hero, chain[0], new BlockDice(rng));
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
        public bool CanPlay(int index) => Ready && index >= 0 && index < row.Count && (!Walking || Kit.Kinds[row[index] - 1].Harmless);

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
            Lock = Rules.Hands;
            return true;
        }

        public bool Discard(int slot)
        {
            if (!Ready || Board || slot < 0 || slot >= Pocket.Length || !Wrong(slot)) return false;
            Pocket[slot] = 0;
            Discarded++;
            Lock = Rules.Hands;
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
            int kind = row[start];
            var move = Kit.Kinds[kind - 1];
            row.RemoveRange(start, size);
            Runs[size]++;
            if (size == 1 && Kit.Weapon.SingleHaste) Drop += Rules.Haste;
            Resolve(move, size, false);
            // Echo: after a run of 3 the next block to drop is the same kind (the block it replaces goes back in the bag).
            if (size == 3 && Kit.Has("echo") && !Over)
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

        void Resolve(BlockMove move, int size, bool special)
        {
            Lock = Rules.Hands;
            int n = size - 1;
            bool big = special || size == 3;
            bool flow = big && !Slowed;
            var w = Kit.Weapon;
            double scale = (flow ? 1 + Rules.Flow : 1) * (w.Run > 0 && size == w.Run && !special ? 1 + w.Bonus : 1);
            if (big) Refund(Rules.Refund);
            // Harder against an enemy at half HP or less (Bonus on the event says it was).
            bool low = move.Low > 0 && Enemy.Hp <= Enemy.MaxHp / 2;
            Events.Add(new BattleEvent { Kind = special ? "special" : "run", Move = move.Name, MoveId = move.Id, Left = size, Success = flow,
                Bonus = low ? move.Low : 0 });
            if (move.Power != null)
            {
                int hits = move.Hits?[n] ?? 1;
                double power = move.Power[n] * scale * Rules.Play * (low ? 1 + move.Low : 1);
                for (int i = 0; i < hits && Enemy.Hp > 0; i++)
                    Events.Add(Battle.BlockStrike(move.Name, move.Element, power * Plain(move.Element), Fed(move), false, move.Blunt));
            }
            if (move.Heal != null && move.Heal[n] > 0) Heal(JsMath.Round(Hero.MaxHp * move.Heal[n] * scale), move.Name);
            if (move.Guard != null) { Guard = Rules.GuardTime; GuardFactor = move.Guard[n]; }
            if (big && move.Shield) Shield = Rules.Shield;
            int first = Events.Count;
            if (move.Status != null && (move.Odds == null || move.Odds[n] > 0))
                Battle.BlockApply(Events, new Apply { Status = move.Status, Self = move.Self, Turns = move.Turns[n],
                    Chance = move.Odds?[n] }, move.Element);
            if (move.Extra != null) Battle.BlockApply(Events, move.Extra, move.Element);
            Track(first);
            if (move.Delay != null && move.Delay[n] > 0 && Enemy.Hp > 0 && !Walking)
            {
                // The cast is pushed back: its bar may sit below empty until the pushed seconds have passed.
                Cast -= move.Delay[n] * CastSpeed;
                Events.Add(new BattleEvent { Kind = "delay", Move = move.Name, MoveId = move.Id, Bonus = move.Delay[n] });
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
            Phase();
            Fell();
        }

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
            Lock = Rules.Hands;
            Defends++;
            Events.Add(new BattleEvent { Kind = "defend" });
            return true;
        }

        public bool Potion()
        {
            string id = PotionId;
            if (Over || PotionRest > 0 || Hero.Hp >= Hero.MaxHp || !Hero.RemoveItem(id)) return false;
            PotionRest = Rules.PotionRest;
            Drunk++;
            Heal(Db.Item(id).Restore.Hp.Value, "Potion");
            return true;
        }

        void Heal(double amount, string name) => Events.Add(new BattleEvent
            { Kind = "heal", Source = "player", Move = name, Hp = Hero.Heal(amount) });

        void Refund(double seconds) => Focus = Math.Min(Rules.Focus, Focus + seconds);

        void StartCast()
        {
            var move = Battle.Intent;
            CastTime = Encounter.Moves.TryGetValue(move.Name, out double time) ? time :
                Heavy || move.Power == 0 ? Rules.QuickCast : Encounter.Cast;
        }

        void FinishCast()
        {
            Cast -= CastTime;
            Casts++;
            var move = Battle.Intent;
            bool clean = move.Power > 0 && Cover > 0;
            int first = Events.Count;
            var result = Battle.BlockCast(Events, Cover > 0 || Shield > 0, Guard > 0 ? GuardFactor : 1);
            if (move.Name == "Root Crush") { Crushes++; if (clean || Shield > 0) Blocked++; }
            if (result.Kind == "hit") Guard = 0;
            if (clean)
            {
                Clean++;
                Rest = Math.Max(0, Rest - Rules.CleanRest);
                Refund(Rules.CleanFocus);
                Events.Add(new BattleEvent { Kind = "clean" });
            }
            Track(first);
            StartCast();
        }

        // The monster in front is down: count it, drop its statuses, and bring on the next (or the chain is won).
        bool Fell()
        {
            if (Won || Enemy.Hp > 0) return false;
            MonsterSeconds.Add(Real - arrivedReal);
            Beaten++;
            clocks.RemoveAll(c => c.Side == "enemy");
            if (Won)
            {
                Events.Add(new BattleEvent { Kind = "won", Move = Enemy.Def.Name, MoveId = Enemy.Def.Id });
                return true;
            }
            var old = Battle;
            var next = Chain[Beaten];
            Battle = new Battle(old.Player, next, new BlockDice(rng));
            held = Battle.BlockHold();
            Battle.BlockCarry(old);
            SecondHalf = false;
            WalkIn = Rules.WalkIn;
            Cast = 0;
            StartCast();
            Events.Add(new BattleEvent { Kind = "next", Move = next.Name, MoveId = next.Id, Left = Chain.Count - Beaten });
            if (!Walking) Arrive(true);
            return true;
        }

        // The monster in front starts: its clock, and its starting statuses (a twist's) timed from now.
        void Arrive(bool shown)
        {
            arrivedReal = Real;
            arrivedTime = Time;
            if (shown) Events.Add(ArriveEvent());
            if (held != null) Battle.BlockRestore(held);
            held = null;
            int first = Events.Count;
            Events.AddRange(Battle.StartEvents);
            Track(first);
        }

        BattleEvent ArriveEvent() => new BattleEvent { Kind = "arrive", Move = Enemy.Def.Name, MoveId = Enemy.Def.Id,
            Left = Chain.Count - Beaten };

        sealed class Clock
        {
            public string Side;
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
                var clock = clocks.Find(c => c.Side == e.Target && c.Status.Def.Id == e.Status);
                if (clock == null)
                {
                    var statuses = Battle.Statuses(e.Target);
                    clock = new Clock { Side = e.Target, Next = Time + Rules.Turn };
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
            for (int i = clocks.Count - 1; i >= 0; i--)
            {
                var c = clocks[i];
                if (Time + Epsilon >= c.Next)
                {
                    c.Next += Rules.Turn;
                    if (c.Status.Tick > 0)
                        Events.Add(Battle.BlockTick(c.Side, c.Status, c.Side == "enemy" && c.Status.Element == null ? Plain(null) : 1));
                    if ((c.Status.Def.Regen ?? 0) != 0) Events.Add(Battle.BlockRegen(c.Side, c.Status));
                    if (Over || Enemy.Hp <= 0) return;
                }
                if (Time + Epsilon < c.End) continue;
                Battle.BlockExpire(c.Side, c.Status);
                clocks.RemoveAt(i);
            }
        }

        void Phase()
        {
            if (SecondHalf || !Enemy.Def.Boss || Enemy.Hp > Enemy.MaxHp / 2 || Enemy.Hp <= 0 || Over || Walking) return;
            SecondHalf = true;
            Events.Add(new BattleEvent { Kind = "phase" });
        }

        static double Down(double timer, double dt) => timer <= dt + Epsilon ? 0 : timer - dt;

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
                    for (int i = 0; i < Kit.Strikes && !Over && Enemy.Hp > 0; i++)
                    {
                        var e = Battle.BlockStrike(Hero.Weapon?.Name ?? Kit.Weapon.Name, null, Kit.Power * Plain(null), null, true);
                        Events.Add(e);
                        if (Kit.Weapon.BoltHaste && e.Kind == "hit") Drop += Rules.Haste;
                    }
                }
                if (Over) return;
                Fell();
                if (Over) return;
                Phase();
            }
            Drop += dt;
            if (Drop + Epsilon >= DropTime)
            {
                Drop -= DropTime;
                DropBlock();
            }
            if (!Walking)
            {
                Cast += dt * CastSpeed;
                if (Cast + Epsilon >= CastTime) FinishCast();
                Fell();
            }
            Cover = Down(Cover, dt);
            Guard = Down(Guard, dt);
            Shield = Down(Shield, dt);
        }
    }
}
