using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>A fight with its own hero, two clocks and no session, reward or save dependencies.
    /// Slots are 1..3. Positions in the row and pocket are zero-based. Consume events before the next Advance.</summary>
    public sealed class BlockFight
    {
        public readonly Battle Battle;
        public Player Hero => Battle.Player;
        public Enemy Enemy => Battle.Enemy;
        public bool Won => Enemy.Hp <= 0;
        public bool Over => Won || Hero.IsDead;
        public readonly BlockData Rules = Db.Data.Blocks;
        public readonly BlockKit Kit;
        public readonly BlockEncounter Encounter;
        public readonly int[] Pocket = new int[3];
        public readonly int[] Runs = new int[4];
        public int Specials, Stored, Discarded, Lost, Defends, Clean, Crushes, Blocked, Casts, Next;
        public bool Board { get; private set; }
        public bool Slowed { get; private set; }
        public bool Exhausted { get; private set; }
        public bool SecondHalf { get; private set; }
        public double Real, Time, SlowTime, Focus, Lock, Drop, Swing, Cast, Rest, Cover, Shield, Guard, GuardFactor,
            PotionRest, PocketRest;
        public double DropTime => SecondHalf ? Rules.FastDrop : Rules.Drop;
        public double CastSpeed => SecondHalf ? Rules.FastCast : 1;
        public double UntilHit => (CastTime - Cast) / CastSpeed;
        public double CastTime { get; private set; }
        public bool Heavy => Battle.Intent.Windup != null;
        public bool Ready => !Over && Lock <= 0;
        public bool Armed => Board ? Match >= 0 : Pocket[0] != 0 && !Wrong(0) && Pocket[1] != 0 && !Wrong(1)
            && Pocket[2] != 0 && !Wrong(2);
        public int Potions => Hero.CountItem(Rules.Potion);
        public IReadOnlyList<int> Row => row;
        public readonly List<BattleEvent> Events = new List<BattleEvent>();
        readonly List<int> row = new List<int>();
        readonly int[] bag = { 1, 1, 1, 2, 2, 2, 3, 3, 3 };
        readonly IRng rng;
        int left;
        const double Epsilon = 1e-8;

        public static Player Starter(string id)
        {
            var data = Db.Data.Blocks;
            var p = Player.CreateNew(Db.Class(id).Name, id);
            while (p.Level < 5) p.AddXp(p.XpNeeded);
            foreach (var pair in data.Classes[id].Points)
                for (int n = 0; n < pair.Value; n++) p.SpendStatPoint(pair.Key);
            p.Data.Equipment["body"] = p.MakeGear(p.ClassDef.Armor);
            p.AddItem(data.Potion, 3 - p.CountItem(data.Potion));
            p.RestoreFull();
            return p;
        }

        public BlockFight(string hero, string monster, bool board = false, IRng rolls = null)
        {
            Board = board;
            rng = rolls ?? new SystemRng();
            Kit = Rules.Classes[hero];
            Encounter = Rules.Fights[monster];
            Battle = new Battle(Starter(hero), Db.Monster(monster), new BlockDice(rng));
            Focus = Rules.Focus;
            StartCast();
            for (int i = 0; i < Rules.Opening; i++) row.Add(Draw());
            Next = Draw();
        }

        int Draw()
        {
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
            if (!Ready || !Armed) return false;
            if (Board) row.RemoveRange(Match, 3);
            else
            {
                Array.Clear(Pocket, 0, 3);
                PocketRest = Rules.PocketRest;
            }
            Specials++;
            Resolve(Kit.Special, 1, true);
            return true;
        }

        public bool Play(int index)
        {
            if (!Ready || index < 0 || index >= row.Count) return false;
            int start = 0;
            while (start + Run(start) <= index) start += Run(start);
            int size = Run(start);
            var move = Kit.Kinds[row[start] - 1];
            row.RemoveRange(start, size);
            Runs[size]++;
            if (size == 1 && Kit.SingleHaste) Drop += Rules.Haste;
            Resolve(move, size, false);
            return true;
        }

        void Resolve(BlockMove move, int size, bool special)
        {
            Lock = Rules.Hands;
            int n = size - 1;
            bool big = special || size == 3;
            bool flow = big && !Slowed;
            double scale = (flow ? 1 + Rules.Flow : 1) * (size == 3 ? 1 + Kit.Triple : 1);
            if (big) Refund(Rules.Refund);
            Events.Add(new BattleEvent { Kind = special ? "special" : "run", Move = move.Name, Left = size, Success = flow });
            if (move.Power != null)
                Events.Add(Battle.BlockStrike(move.Name, move.Element, move.Power[n] * scale, move.Payoff, false));
            if (move.Heal != null && move.Heal[n] > 0) Heal(JsMath.Round(Hero.MaxHp * move.Heal[n] * scale), move.Name);
            if (move.Guard != null) { Guard = Rules.GuardTime; GuardFactor = move.Guard[n]; }
            if (big && move.Shield) Shield = Rules.Shield;
            int first = Events.Count;
            if (move.Status != null && (move.Odds == null || move.Odds[n] > 0))
                Battle.BlockApply(Events, new Apply { Status = move.Status, Self = move.Self, Turns = move.Turns[n],
                    Chance = move.Odds?[n] }, move.Element);
            if (move.Extra != null) Battle.BlockApply(Events, move.Extra, move.Element);
            Track(first);
            Phase();
        }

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
            if (Over || PotionRest > 0 || Hero.Hp >= Hero.MaxHp || !Hero.RemoveItem(Rules.Potion)) return false;
            PotionRest = Rules.PotionRest;
            Heal(Db.Item(Rules.Potion).Restore.Hp.Value, "Potion");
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
                    if (c.Status.Tick > 0) Events.Add(Battle.BlockTick(c.Side, c.Status));
                    if (Over) return;
                }
                if (Time + Epsilon < c.End) continue;
                Battle.BlockExpire(c.Side, c.Status);
                clocks.RemoveAt(i);
            }
        }

        void Phase()
        {
            if (SecondHalf || !Enemy.Def.Boss || Enemy.Hp > Enemy.MaxHp / 2 || Over) return;
            SecondHalf = true;
            Events.Add(new BattleEvent { Kind = "phase" });
        }

        static double Down(double timer, double dt) => timer <= dt + Epsilon ? 0 : timer - dt;

        public List<BattleEvent> Advance(double realSeconds, bool slowHeld)
        {
            Events.Clear();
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
            int turn = (int)((Time + Epsilon) / Rules.Turn);
            if (turn != Battle.Turn && turn >= Battle.EnrageTurn) Events.Add(new BattleEvent { Kind = "enrage" });
            Battle.Turn = turn;
            Rest = Down(Rest, dt);
            PotionRest = Down(PotionRest, dt);
            PocketRest = Down(PocketRest, dt);
            Statuses();
            if (Over) return;
            Swing += dt;
            if (Swing + Epsilon >= Kit.Swing)
            {
                Swing -= Kit.Swing;
                for (int i = 0; i < Kit.Strikes && !Over; i++)
                {
                    var e = Battle.BlockStrike(Hero.Weapon.Name, null, Kit.Power, null, true);
                    Events.Add(e);
                    if (Kit.BoltHaste && e.Kind == "hit") Drop += Rules.Haste;
                }
            }
            if (Over) return;
            Phase();
            Drop += dt;
            if (Drop + Epsilon >= DropTime)
            {
                Drop -= DropTime;
                if (row.Count < Rules.Slots) row.Add(Next);
                else { Lost++; Events.Add(new BattleEvent { Kind = "full" }); }
                Next = Draw();
            }
            Cast += dt * CastSpeed;
            if (Cast + Epsilon >= CastTime) FinishCast();
            Cover = Down(Cover, dt);
            Guard = Down(Guard, dt);
            Shield = Down(Shield, dt);
        }
    }
}
