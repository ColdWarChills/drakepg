using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>
    /// What happened during a turn, in order; the battle screen plays these back. One class for the TS union: `Kind`
    /// is hit, miss, heal, buff, status, immune, tick, expire, stunned, flee, defend, swap, windup, rage, boon, phase,
    /// shell, enrage, escape or defeated.
    /// </summary>
    public class BattleEvent
    {
        public string Kind;
        /// <summary>player or enemy: who acted (hit, miss, heal, buff).</summary>
        public string Source;
        /// <summary>Who it happened to (status, immune, tick, expire), or who (stunned, defeated: `Side`).</summary>
        public string Target, Side;
        public string Move, MoveId, DamageType, Element, Effect, Status, Text, Weapon;
        public double Damage, Hp, Mp, Heal, Bonus;
        public int Turns;
        public bool Crit, Absorbed, Success;
        public int? ShellLeft;
        public int Left;
        /// <summary>A block fight's line: the place of the monster it happened to (0 the one in front, 1 and 2 the ones behind it in sight).</summary>
        public int Place;
        /// <summary>The same combatant on its raise and each of its attacks, even for identical monsters.</summary>
        public BlockFight.Raised Ally;
        public int ShotSlot;
        /// <summary>heal: an item, which never ends the turn (Battle.ItemRest): the hero still acts. Not in ToString.</summary>
        public bool Free;
        /// <summary>hit: the status this hit fed on (the skill's SkillDef.Payoff fired, "COMBO!"); null when it didn't.</summary>
        public string Payoff;
        /// <summary>hit: the hero's first landed hit of the fight carried the opener perk's bonus.</summary>
        public bool Opener;
        /// <summary>hit: a crit on a Chilled foe with Frost's gift (the screen prints "Shatter"; SpellProgress.Hit). Not in ToString.</summary>
        public bool Shatter;
        /// <summary>boon: which paid MP back (comboMp: a perk's COMBO; weaponMp: a staff's or wand's landed Attack); its MP is Mp.</summary>
        public string Boon;

        /// <summary>A compact line for logs and the parity tests (the same text as scripts/golden.ts writes).</summary>
        public override string ToString()
        {
            string n(double v) => JsMath.Str(v);
            return Kind switch
            {
                "hit" => $"hit {Source} {MoveId} {n(Damage)}{(Crit ? " crit" : "")}{(Effect != null ? " " + Effect : "")}{(Absorbed ? " absorbed" : "")}{(ShellLeft.HasValue ? " shell" + ShellLeft : "")}{(Payoff != null ? " payoff " + Payoff : "")}{(Opener ? " opener" : "")}",
                "miss" => $"miss {Source} {MoveId}",
                "heal" => $"heal {Source} {MoveId} {n(Hp)} {n(Mp)}",
                "buff" => $"buff {Source} {MoveId}",
                "status" => $"status {Target} {Status} {Turns}",
                "immune" => $"immune {Target} {Status}",
                "tick" => $"tick {Target} {Status} {n(Damage)} {n(Heal)}{(Effect != null ? " " + Effect : "")}",
                "expire" => $"expire {Target} {Status}",
                "stunned" => $"stunned {Side}",
                "flee" => $"flee {(Success ? "ok" : "fail")}",
                "defend" => $"defend {n(Mp)}",
                "swap" => $"swap {Weapon}",
                "windup" => $"windup {Move}",
                "rage" => $"rage {n(Mp)}",
                "boon" => $"boon {Boon} {n(Mp)}",
                "phase" => $"phase {Element}",
                "shell" => $"shell {Left}",
                "enrage" => $"enrage {n(Bonus)}",
                "escape" => "escape",
                "defeated" => $"defeated {Side}",
                _ => Kind,
            };
        }
    }

    public class Enemy
    {
        public MonsterDef Def;
        public double Hp, MaxHp;
    }

    public class ActiveStatus
    {
        public StatusDef Def;
        public int Turns;
        public bool Fresh;
        public double Tick;
        public string Element;
        public bool Weak;
    }

    /// <summary>
    /// How a fight went, for the Defeated card: the biggest hit the hero took (and from what), and how the hero's hits
    /// met the enemy's resists. Counted as the fight runs (Battle.Recap); nothing here is saved.
    /// </summary>
    public class FightRecap
    {
        public double BiggestHit;
        public string BiggestMove;
        public bool BiggestCrit;
        /// <summary>The hero's hits that connected (attacks, procs and skills; not ticks).</summary>
        public int Hits;
        /// <summary>Element -> how many of the hero's hits it resisted, shrugged off or absorbed.</summary>
        public readonly Dictionary<string, int> Resisted = new Dictionary<string, int>();
        /// <summary>The hero's hits on a weak spot.</summary>
        public int WeakHits;

        public void Took(double damage, string move, bool crit)
        {
            if (damage <= BiggestHit) return;
            BiggestHit = damage;
            BiggestMove = move;
            BiggestCrit = crit;
        }

        public void Dealt(string element, string effect)
        {
            Hits++;
            if (effect == "weak") WeakHits++;
            else if (element != null && (effect == "resisted" || effect == "immune" || effect == "absorb"))
                Resisted[element] = (Resisted.TryGetValue(element, out var n) ? n : 0) + 1;
        }
    }

    /// <summary>One fight, a port of src/game/Battle.ts. Never touches Unity.</summary>
    public partial class Battle
    {
        public readonly Enemy Enemy;
        public readonly Player Player;
        /// <summary>player_turn, victory, defeat, fled or escaped.</summary>
        public string State = "player_turn";
        /// <summary>The lowest the monster's HP can be brought (0: it can die). The opening's stream raises it for one still past
        /// the right edge (BlockFight), so nothing dies unseen.</summary>
        public double Floor;
        public Rewards Rewards;
        public SpellProgress Spells { get; internal set; }

        public void EquipTurnBooks() => Spells = new SpellProgress(Player, BlockBooks.Kinds(Player));
        /// <summary>How the fight went (the Defeated card).</summary>
        public readonly FightRecap Recap = new FightRecap();
        public double RewardScale = 1;
        /// <summary>The gate guard's tutorial fight: a health potion drunk in it restores all HP and MP (BALANCE.tutorial). Set before the first turn.</summary>
        public bool Tutorial;
        /// <summary>A fight with no MP (a block fight): its drops leave out mana potions.</summary>
        public bool NoMana;
        public string ZoneId;
        /// <summary>
        /// The hero's turns every item rests after one is used (Balance.ItemRest; 0 = no rest). An item never ends the turn.
        /// Set before the first turn.
        /// </summary>
        public int ItemRest = Db.B.ItemRest;
        /// <summary>Hero turns until items can be used again, this one included (0 = ready). Counts down at the end of each hero turn.</summary>
        public int ItemRestLeft;
        /// <summary>Items used so far this fight.</summary>
        public int ItemsUsed;
        public MonsterAttack Charging;
        public MonsterAttack Intent;
        public int Turn;
        int picks;
        readonly HashSet<string> usedOnce = new HashSet<string>();
        double enrageShown;
        public int Shell;
        bool shellReformed;
        int enemyTurns;
        bool defending;
        /// <summary>
        /// The hero's first landed hit is spent (the opener boon applies to that hit only, with or without the perk; a dagger's
        /// opening Attack counts as one first hit, so both its strikes carry it).
        /// </summary>
        bool openerSpent;
        // Insertion order matters for the countdown, like a JS Map.
        readonly List<string> cooldownOrder = new List<string>();
        readonly Dictionary<string, int> cooldowns = new Dictionary<string, int>();
        readonly Dictionary<string, List<ActiveStatus>> effects = new Dictionary<string, List<ActiveStatus>>
        {
            ["player"] = new List<ActiveStatus>(), ["enemy"] = new List<ActiveStatus>(),
        };
        readonly IRng rng;

        static Balance B => Db.B;

        public Battle(Player player, MonsterDef monster, IRng rng = null)
        {
            Player = player;
            this.rng = rng ?? new SystemRng();
            Enemy = new Enemy { Def = monster, Hp = monster.Hp, MaxHp = monster.Hp };
            Shell = monster.Shell?.Hits ?? 0;
            foreach (var a in monster.Tower?.Starts ?? new List<Apply>()) PushApply(StartEvents, "enemy", a, monster.Element, "magic");
            Intent = PickIntent();
        }

        /// <summary>Statuses a tower twist put on either side before the first turn (for the battle log).</summary>
        public readonly List<BattleEvent> StartEvents = new List<BattleEvent>();

        public bool IsOver => State != "player_turn";

        public IReadOnlyList<ActiveStatus> Statuses(string side) => effects[side];

        public int CooldownLeft(string skillId) => cooldowns.TryGetValue(skillId, out var v) ? v : 0;

        public int? EscapeIn => Enemy.Def.EscapeAfter is int n && n > 0 ? Math.Max(0, n - enemyTurns) : (int?)null;

        public double ResistOf(string side, string element)
        {
            var b = side == "player" ? Player.Resists : (Enemy.Def.Resists ?? new Dictionary<string, double>());
            double r = Get(b, element) + Get(b, "all");
            foreach (var s in effects[side]) r += Get(s.Def.Resists, element) + Get(s.Def.Resists, "all");
            var max = side == "player" ? B.MaxPlayerResist : 200;
            return JsMath.Clamp(r, B.MinResist, max);
        }

        static double Get(Dictionary<string, double> d, string k) => d != null && k != null && d.TryGetValue(k, out var v) ? v : 0;

        // --- Player actions ---

        /// <summary>
        /// The plain Attack. The weapon's kind may change it (Items.AttackRule): a dagger strikes twice, each strike for a
        /// share of a hit and rolled on its own (hit, crit, defense, resist); a staff or wand gives MP back when it lands.
        /// The Attack counts once: the weapon's special is rolled once, after the strikes, if one landed, and the opener
        /// perk's first-hit bonus goes to every strike of the Attack that opens the fight (the whole Attack is the first hit).
        /// </summary>
        public List<BattleEvent> Attack()
        {
            if (IsOver) return new List<BattleEvent>();
            var p = Player;
            var events = new List<BattleEvent>();
            var rule = Items.AttackRule(p.Weapon);
            var strikes = rule?.Strikes ?? 1;
            var power = strikes > 1 ? rule.Share : 1;
            var opener = OpenerNow;
            bool landed = false, dealt = false;
            for (int i = 0; i < strikes && Enemy.Hp > 0; i++)
            {
                var hit = Strike("player", "Attack", "attack", p.WeaponDamageType, p.WeaponElement, power, 0, false, null, opener);
                events.Add(hit);
                if (hit.Kind != "hit") continue;
                landed = true;
                if (!hit.Absorbed && hit.Effect != "immune") dealt = true;
            }
            var proc = p.Weapon?.Proc;
            if (landed && proc != null && Enemy.Hp > 0 && rng.Chance(p.ProcChance))
            {
                var element = proc.Element ?? p.WeaponElement;
                for (int i = 0; i < (proc.Hits ?? 1) && proc.Power > 0 && Enemy.Hp > 0; i++)
                    events.Add(Strike("player", proc.Name, "proc", p.WeaponDamageType, element, proc.Power));
                if (proc.Power == 0) events.Add(new BattleEvent { Kind = "buff", Source = "player", Move = proc.Name, MoveId = "proc" });
                foreach (var a in proc.Applies ?? new List<Apply>()) PushApply(events, "player", a, element, p.WeaponDamageType);
                if (proc.Heal.HasValue && proc.Heal.Value != 0)
                    events.Add(new BattleEvent { Kind = "heal", Source = "player", Move = proc.Name, MoveId = "proc", Hp = p.Heal(JsMath.Round(p.MaxHp * proc.Heal.Value)) });
            }
            // A staff or wand: MP back when the Attack landed for damage (not on a miss or an absorbed hit; never above max MP).
            if (rule != null && rule.Mp > 0 && dealt)
            {
                var mp = p.RestoreMp(rule.Mp);
                if (mp > 0) events.Add(new BattleEvent { Kind = "boon", Boon = "weaponMp", Mp = mp });
            }
            return EndPlayerTurn(events);
        }

        public bool CanUseSkill(string skillId)
        {
            var skill = Db.Skill(skillId);
            if (skill.Kind == "flee" && !CanFlee) return false;
            return !IsOver && Player.IsCarried(skillId) && Player.Mp >= skill.MpCost && !cooldowns.ContainsKey(skillId);
        }

        /// <summary>A family skill with a weapon of its element: +Balance.Books.Match damage. For the skill buttons too.</summary>
        public bool Matched(SkillDef skill) => skill.Family != null && skill.Element != null && skill.Element == Player.WeaponElement;

        /// <summary>The element a skill hits with: its own, else the weapon's in hand (null = neutral).</summary>
        public string SkillElement(SkillDef skill) => skill.Element == null || skill.Element == "weapon" ? Player.WeaponElement : skill.Element;

        /// <summary>The damage type a skill hits with: its own, else the weapon's in hand.</summary>
        public string SkillDamageType(SkillDef skill) => skill.DamageType == null || skill.DamageType == "weapon" ? Player.WeaponDamageType : skill.DamageType;

        /// <summary>A damage skill's multiplier on a normal hit, with the weapon-match bonus.</summary>
        public double SkillPower(SkillDef skill) => skill.Power * (Matched(skill) ? 1 + B.Books.Match : 1);

        /// <summary>HP a heal skill restores before the cap at max HP.</summary>
        public double HealAmount(SkillDef skill) => JsMath.Round((Player.MaxHp * skill.Power + Player.Stats.Int) *
            (1 + Player.HealBonus + (Spells?.Bonus("heal") ?? 0)));

        /// <summary>MP a mana skill restores before the cap at max MP.</summary>
        public double ManaAmount(SkillDef skill) => JsMath.Round(Player.MaxMp * skill.Power);

        /// <summary>What one hit of a damage skill would do now: average roll, no crit, through the same math as a real hit.</summary>
        public class HitPreview
        {
            /// <summary>Damage of the first landed hit (or, when Absorbed, the HP it would give the monster before its cap).</summary>
            public double PerHit;
            public int Hits;
            public string Element, Effect;
            public bool Absorbed;
            /// <summary>The hits don't all do the same (a shell breaks partway through the skill).</summary>
            public bool Differ;
            /// <summary>All the hits together (0 when absorbed).</summary>
            public double Total;
        }

        /// <summary>
        /// The expected hits of a damage skill on the monster right now (null for other kinds): every hit landing, average
        /// roll, no crit. A shell is followed hit by hit as Strike counts it down, so hits after it breaks land unshielded.
        /// </summary>
        public HitPreview ExpectedSkillHit(SkillDef skill)
        {
            if (skill.Kind != "damage") return null;
            // A live status payoff counts on every hit, as Strike adds it.
            return PreviewHits(SkillDamageType(skill), SkillElement(skill), SkillPower(skill), skill.Hits ?? 1, skill.Blunt, SkillPayoff(skill)?.Bonus ?? 0);
        }

        /// <summary>
        /// The plain Attack's expected hit on the monster right now: the weapon's damage type and element, average roll,
        /// no crit, the hit landing (the weapon's on-hit effect is left out, like a crit). The same math as a real hit.
        /// </summary>
        public HitPreview ExpectedAttackHit()
        {
            // A dagger's strikes (Items.AttackRule): each its share of a hit; the total is what the HP bar's mark shows.
            var rule = Items.AttackRule(Player.Weapon);
            var strikes = rule?.Strikes ?? 1;
            // Half-size strikes round on each hit, so they are averaged over every roll (everyRoll), not at the average roll.
            // The Attack is one hit for the opener: an opening dagger Attack carries it on both strikes, as Attack does.
            return PreviewHits(Player.WeaponDamageType, Player.WeaponElement, strikes > 1 ? rule.Share : 1, strikes, false, 0, strikes > 1, true);
        }

        /// <summary>
        /// Expected hits of a move: every hit landing, average roll, no crit. A shell is followed hit by hit as Strike
        /// counts it down, so hits after it breaks land unshielded. `payoffBonus`: a live status payoff on every hit.
        /// `everyRoll`: each hit is the mean of the landed damage over every roll of the range (rounded per hit as Strike
        /// does), then rounded; the total is the rounded sum of those means (a dagger's small strikes).
        /// `oneHit`: the move counts as one hit for the opener (every hit keeps it: the plain Attack).
        /// </summary>
        HitPreview PreviewHits(string type, string element, double power, int hits, bool blunt, double payoffBonus, bool everyRoll = false, bool oneHit = false)
        {
            var range = RollOf("player");
            int lo = (int)range[0], hi = (int)range[1];
            var raw = RawHit("player", type, (lo + hi) / 2.0, power);
            var shell = Enemy.Def.Shell;
            var shellLeft = Shell;
            // The opener perk's bonus goes to the first hit that lands (Strike spends it the same way), or to every hit of a
            // move that counts as one hit (`oneHit`: a dagger's opening Attack).
            var opener = OpenerNow;
            double sum = 0;
            var preview = new HitPreview { Hits = hits, Element = element };
            for (int i = 0; i < preview.Hits; i++)
            {
                var land = Land("player", "enemy", type, element, raw, blunt, shellLeft, payoffBonus, opener);
                var mean = land.Final;
                if (everyRoll && hi >= lo)
                {
                    double all = 0;
                    for (int r = lo; r <= hi; r++) all += Land("player", "enemy", type, element, RawHit("player", type, r, power), blunt, shellLeft, payoffBonus, opener).Final;
                    mean = all / (hi - lo + 1);
                }
                var shown = JsMath.Round(mean);
                if (land.Spends && !oneHit) opener = 0;
                if (i == 0)
                {
                    preview.PerHit = shown;
                    preview.Effect = land.Effect;
                    preview.Absorbed = land.Absorbed;
                }
                else if (shown != preview.PerHit) preview.Differ = true;
                if (!land.Absorbed) sum += mean;
                // Strike's rule: a shielded, landed (not absorbed) hit of the shell's element takes one off.
                if (!land.Absorbed && land.Shielded && element == shell.Element) shellLeft--;
            }
            preview.Total = JsMath.Round(sum);
            return preview;
        }

        public List<BattleEvent> UseSkill(string skillId)
        {
            if (!CanUseSkill(skillId)) return new List<BattleEvent>();
            var skill = Db.Skill(skillId);
            var p = Player;
            p.SpendMp(skill.MpCost);
            p.Data.FreshSkills = p.Data.FreshSkills.Where(id => id != skill.Id).ToList();
            if (skill.Cooldown > 0) SetCooldown(skill.Id, skill.Cooldown + 1);

            var events = new List<BattleEvent>();
            var type = SkillDamageType(skill);
            var element = SkillElement(skill);
            bool landed = false;

            if (skill.Kind == "flee")
            {
                // Play Dead: a sure flee.
                State = "fled";
                return new List<BattleEvent> { new BattleEvent { Kind = "flee", Success = true } };
            }
            if (skill.Kind == "heal")
            {
                var amount = HealAmount(skill);
                events.Add(new BattleEvent { Kind = "heal", Source = "player", Move = skill.Name, MoveId = skill.Id, Hp = p.Heal(amount) });
            }
            else if (skill.Kind == "mana")
            {
                events.Add(new BattleEvent { Kind = "heal", Source = "player", Move = skill.Name, MoveId = skill.Id, Mp = p.RestoreMp(ManaAmount(skill)) });
            }
            else if (skill.Kind == "buff")
            {
                events.Add(new BattleEvent { Kind = "buff", Source = "player", Move = skill.Name, MoveId = skill.Id });
            }
            else
            {
                double dealt = 0;
                var power = SkillPower(skill);
                for (int i = 0; i < (skill.Hits ?? 1) && Enemy.Hp > 0; i++)
                {
                    var e = Strike("player", skill.Name, skill.Id, type, element, power, skill.CritBonus ?? 0, skill.Blunt, skill.Payoff);
                    events.Add(e);
                    if (e.Kind == "hit")
                    {
                        landed = true;
                        dealt += e.Damage;
                    }
                }
                if (skill.Lifesteal.HasValue && skill.Lifesteal.Value != 0 && dealt > 0)
                    events.Add(new BattleEvent { Kind = "heal", Source = "player", Move = skill.Name, MoveId = skill.Id, Hp = p.Heal(JsMath.Round(dealt * skill.Lifesteal.Value * (1 + p.HealBonus))) });
                // Momentum: a COMBO hit gives MP back, once per use however many hits fed on the status.
                if (p.ComboMp > 0 && events.Any(e => e.Kind == "hit" && e.Payoff != null))
                {
                    var mp = p.RestoreMp(p.ComboMp);
                    if (mp > 0) events.Add(new BattleEvent { Kind = "boon", Boon = "comboMp", Mp = mp });
                }
            }

            foreach (var a in skill.Applies ?? new List<Apply>())
            {
                if (!a.Self && (Enemy.Hp <= 0 || (skill.Kind == "damage" && !landed))) continue;
                PushApply(events, "player", a, element, type);
            }
            return EndPlayerTurn(events);
        }

        void SetCooldown(string id, int turns)
        {
            if (!cooldowns.ContainsKey(id)) cooldownOrder.Add(id);
            cooldowns[id] = turns;
        }

        /// <summary>False if the item is missing, would restore nothing (e.g. a health potion at full HP), or items are resting.</summary>
        public bool CanUseItem(string itemId)
        {
            var item = Db.Item(itemId);
            if (IsOver || NoItems || ItemRestLeft > 0 || item.Type != "consumable" || Player.CountItem(itemId) == 0) return false;
            var p = Player;
            return (item.Restore.Hp is double h && h != 0 && p.Hp < p.MaxHp) || (item.Restore.Mp is double m && m != 0 && p.Mp < p.MaxMp);
        }

        /// <summary>A tower floor's "No Potions" twist: no item can be used in this fight.</summary>
        public bool NoItems => Enemy.Def.Tower?.NoItems ?? false;

        /// <summary>
        /// Drink a potion. It never ends the turn (the hero then still acts; statuses, cooldowns and the monster's next move
        /// don't move); then every item rests ItemRest of the hero's turns, this one included. Refused while resting.
        /// </summary>
        public List<BattleEvent> UseItem(string itemId)
        {
            if (IsOver || NoItems || ItemRestLeft > 0) return new List<BattleEvent>();
            var item = Db.Item(itemId);
            var restored = Player.UseConsumable(itemId);
            if (restored == null) return new List<BattleEvent>();
            var (hpBack, mpBack) = restored.Value;
            if (Tutorial && item.Restore.Hp is double rh && rh != 0)
            {
                hpBack += Player.Heal(Player.MaxHp);
                mpBack += Player.RestoreMp(Player.MaxMp);
            }
            ItemsUsed++;
            ItemRestLeft = Math.Max(0, ItemRest);
            return new List<BattleEvent> { new BattleEvent { Kind = "heal", Source = "player", Move = item.Name, MoveId = item.Id, Hp = hpBack, Mp = mpBack, Free = true } };
        }

        public List<BattleEvent> Defend()
        {
            if (IsOver) return new List<BattleEvent>();
            defending = true;
            var mp = Player.RestoreMp(B.DefendMp);
            return EndPlayerTurn(new List<BattleEvent> { new BattleEvent { Kind = "defend", Mp = mp } });
        }

        public bool CanSwapWeapon => !IsOver && Player.Data.Equipment["spare"] != null;

        public List<BattleEvent> SwapWeapon()
        {
            if (!CanSwapWeapon) return new List<BattleEvent>();
            var p = Player;
            p.SwapWeapons();
            var element = p.WeaponElement;
            return EndPlayerTurn(new List<BattleEvent> { new BattleEvent { Kind = "swap", Weapon = p.Weapon?.Name ?? "bare hands", Element = element, Effect = EffectOn(element) } });
        }

        public string EffectOn(string element) => ElementMultiplier("enemy", element).effect;

        public string SkillEffect(SkillDef skill)
        {
            if (skill.Kind != "damage") return null;
            var element = SkillElement(skill);
            var effect = EffectOn(element);
            if (effect == "absorb" || effect == "immune") return effect;
            var weak = Enemy.Def.WeakTo ?? new WeakTo();
            if ((skill.Blunt && (weak.Blunt ?? 0) != 0) || ((weak.Poison ?? 0) != 0 && (skill.Applies?.Any(a => a.Status == "poison" && !a.Self) ?? false))) return "weak";
            return effect;
        }

        /// <summary>
        /// The skill's status payoff if the enemy carries that status right now, else null (for the skill buttons and
        /// bots). It doesn't look at the element: on an immune or absorbing enemy the hits still get no bonus.
        /// </summary>
        public Payoff SkillPayoff(SkillDef skill) =>
            skill.Payoff != null && effects["enemy"].Any(s => s.Def.Id == skill.Payoff.Status) ? skill.Payoff : null;

        /// <summary>
        /// The worn status rings' bonus against the enemy right now (Player.GearPayoff summed over the distinct statuses it
        /// carries), as a fraction. Every hero hit that deals damage gets it (Land adds it). For the skill buttons and bots too.
        /// </summary>
        public double GearPayoffNow()
        {
            double total = 0;
            foreach (var id in effects["enemy"].Select(s => s.Def.Id).Distinct()) total += Player.GearPayoff(id);
            return total;
        }

        /// <summary>
        /// The hero's perk payoff against the enemy right now (Player.PerkPayoff summed over the distinct statuses it
        /// carries), as a fraction. Like GearPayoffNow, every hero hit that deals damage gets it (Land adds it).
        /// </summary>
        public double BoonPayoffNow()
        {
            double total = 0;
            foreach (var id in effects["enemy"].Select(s => s.Def.Id).Distinct()) total += Player.PerkPayoff(id);
            return total;
        }

        /// <summary>The opener perk's bonus the hero's next landed hit would get: 0 once a hit has landed.</summary>
        public double OpenerNow => openerSpent ? 0 : Player.Opener;

        public bool CanFlee => !Enemy.Def.Boss;

        public double FleeChance
        {
            get
            {
                if (!CanFlee) return 0;
                var diff = Player.Stats.Dex - Enemy.Def.Stats.Dex;
                return JsMath.Clamp(B.BaseFleeChance + diff * 0.03, 0.2, 0.9);
            }
        }

        public List<BattleEvent> Flee()
        {
            if (IsOver || !CanFlee) return new List<BattleEvent>();
            if (rng.Chance(FleeChance))
            {
                State = "fled";
                return new List<BattleEvent> { new BattleEvent { Kind = "flee", Success = true } };
            }
            return EndPlayerTurn(new List<BattleEvent> { new BattleEvent { Kind = "flee", Success = false } });
        }

        // --- Turn flow ---

        List<BattleEvent> EndPlayerTurn(List<BattleEvent> events)
        {
            Turn += 1;
            if (CheckOver(events)) return events;
            EndTurn("player", events);
            for (int round = 0; round < 3; round++)
            {
                EnemyTurn(events);
                defending = false;
                if (CheckOver(events)) return events;
                StartTurn("player", events);
                if (CheckOver(events)) return events;
                if (!ConsumeStun("player", events)) break;
                EndTurn("player", events);
            }
            return events;
        }

        void EnemyTurn(List<BattleEvent> events)
        {
            StartTurn("enemy", events);
            if (Enemy.Hp <= 0) return;
            if (ConsumeStun("enemy", events))
            {
                if (Charging != null)
                {
                    Charging = null;
                    Intent = PickIntent();
                }
            }
            else if (Enemy.Def.EscapeAfter is int esc && esc > 0 && ++enemyTurns >= esc)
            {
                events.Add(new BattleEvent { Kind = "escape" });
                State = "escaped";
                return;
            }
            else
            {
                EnemyAction(events);
            }
            EndTurn("enemy", events);
        }

        void EnemyAction(List<BattleEvent> events)
        {
            var m = Enemy.Def;
            var bonus = Enrage;
            if (bonus > enrageShown)
            {
                enrageShown = bonus;
                events.Add(new BattleEvent { Kind = "enrage", Bonus = bonus });
            }
            MonsterAttack attack;
            if (Charging != null)
            {
                attack = Charging;
                Charging = null;
            }
            else
            {
                attack = Intent;
                if (attack.Windup != null)
                {
                    Charging = attack;
                    events.Add(new BattleEvent { Kind = "windup", Move = attack.Name, Text = attack.Windup });
                    return;
                }
            }
            Intent = PickIntent();
            var element = attack.Element ?? m.Element;
            if (attack.Heal.HasValue && attack.Heal.Value != 0)
            {
                events.Add(new BattleEvent { Kind = "heal", Source = "enemy", Move = attack.Name, MoveId = "enemy", Hp = HealSide("enemy", JsMath.Round(Enemy.MaxHp * attack.Heal.Value)) });
            }
            else if (attack.Power == 0)
            {
                events.Add(new BattleEvent { Kind = "buff", Source = "enemy", Move = attack.Name, MoveId = "enemy" });
            }
            else
            {
                var hit = Strike("enemy", attack.Name, "enemy", attack.DamageType, element, attack.Power);
                events.Add(hit);
                if (hit.Kind == "miss") return;
                DoRage(hit.Damage, events);
            }
            foreach (var a in attack.Applies ?? new List<Apply>()) PushApply(events, "enemy", a, element, attack.DamageType);
        }

        MonsterAttack PickIntent(bool count = true)
        {
            if (Charging != null) return Charging;
            var attacks = Enemy.Def.Attacks;
            int n = picks + 1;
            if (count) picks = n;
            var opener = n == 1 ? attacks.FirstOrDefault(a => a.Opener) : null;
            if (opener != null) return opener;
            var timed = attacks.FirstOrDefault(a => a.Every is int e && e != 0 && n % e == 0);
            if (timed != null) return timed;
            var hurt = attacks.FirstOrDefault(a => a.HpBelow is double hb && hb != 0 && !usedOnce.Contains(a.Name) && Enemy.Hp <= Enemy.MaxHp * hb);
            if (hurt != null)
            {
                usedOnce.Add(hurt.Name);
                return hurt;
            }
            var pool = attacks.Where(a => !a.Opener && !(a.Every is int e && e != 0) && !(a.HpBelow is double hb && hb != 0)).ToList();
            return rng.WeightedPick(pool.Count > 0 ? pool : attacks, a => a.Weight);
        }

        public double Enrage => EnrageAt(Turn);

        double EnrageAt(int turn) => Math.Max(0, turn - EnrageTurn + 1) * B.Enrage.Step;

        /// <summary>The turn the enemy starts to enrage: bosses later, a tower's Short Fuse sooner.</summary>
        public int EnrageTurn => Enemy.Def.Tower?.EnrageAt ?? (int)(Enemy.Def.Boss ? B.Enrage.BossTurns : B.Enrage.Turns);

        public int TurnsToEnrage => Math.Max(0, EnrageTurn - Turn);

        /// <summary>Rough damage of the enemy's next move (average roll, no crit, before Defend). Null if it doesn't hit.</summary>
        public double? IntentDamage()
        {
            var a = Intent;
            if (a.Power <= 0 || (a.Heal.HasValue && a.Heal.Value != 0)) return null;
            var element = a.Element ?? Enemy.Def.Element;
            var raw = BaseHit("enemy", a.DamageType) * a.Power;
            var mult = ElementMultiplier("player", element).mult;
            var enraged = (1 + EnrageAt(Turn + 1)) / (1 + Enrage);
            return Math.Max(1, JsMath.Round(ScaleHit("enemy", "player", Mitigate(raw, DefenseOf("player", a.DamageType)), mult) * enraged));
        }

        void StartTurn(string side, List<BattleEvent> events)
        {
            foreach (var s in effects[side].ToList())
            {
                if (s.Tick > 0)
                {
                    var (mult, effect) = ElementMultiplier(side, s.Element);
                    if (side == "enemy" && s.Def.Id == "burn" && s.Turns == 1) mult *= 1 + (Spells?.Bonus("blast") ?? 0);
                    if (mult < 0)
                    {
                        var heal = HealSide(side, Math.Max(1, JsMath.Round(s.Tick * -mult)));
                        events.Add(new BattleEvent { Kind = "tick", Target = side, Status = s.Def.Id, Damage = 0, Heal = heal, Element = s.Element, Effect = effect });
                    }
                    else
                    {
                        var damage = mult > 0 && !(Cheats.God && side == "player") ? Math.Max(1, JsMath.Round(s.Tick * mult)) : 0;
                        DamageSide(side, damage);
                        if (side == "player") Recap.Took(damage, s.Def.Name ?? s.Def.Id, false);
                        events.Add(new BattleEvent { Kind = "tick", Target = side, Status = s.Def.Id, Damage = damage, Heal = 0, Element = s.Element, Effect = s.Weak ? "weak" : effect });
                    }
                }
                if (s.Def.Regen.HasValue && s.Def.Regen.Value != 0)
                {
                    // Deep Breath: the hero's Regen heals more (the monster's never).
                    var heal = HealSide(side, JsMath.Round(MaxHpOf(side) * s.Def.Regen.Value * (side == "player" ? 1 + Player.HealBonus : 1)));
                    events.Add(new BattleEvent { Kind = "tick", Target = side, Status = s.Def.Id, Damage = 0, Heal = heal });
                }
                if (HpOf(side) <= 0) return;
            }
        }

        void EndTurn(string side, List<BattleEvent> events)
        {
            var list = effects[side];
            foreach (var s in list.ToList())
            {
                if (s.Fresh)
                {
                    s.Fresh = false;
                    continue;
                }
                s.Turns -= 1;
                if (s.Turns <= 0)
                {
                    list.Remove(s);
                    events.Add(new BattleEvent { Kind = "expire", Target = side, Status = s.Def.Id });
                }
            }
            if (side == "player")
            {
                foreach (var id in cooldownOrder.ToList())
                {
                    var left = cooldowns[id];
                    if (left <= 1)
                    {
                        cooldowns.Remove(id);
                        cooldownOrder.Remove(id);
                    }
                    else cooldowns[id] = left - 1;
                }
                if (ItemRestLeft > 0) ItemRestLeft--;
            }
        }

        bool ConsumeStun(string side, List<BattleEvent> events)
        {
            var list = effects[side];
            int i = list.FindIndex(s => s.Def.Stun);
            if (i < 0) return false;
            var stun = list[i];
            list.RemoveAt(i);
            events.Add(new BattleEvent { Kind = "stunned", Side = side });
            if (stun.Def.Freeze)
            {
                // Thawed: it can't be frozen again until it has acted once (lasts through its next turn).
                list.Add(new ActiveStatus { Def = Db.Status("thawed"), Turns = 1, Fresh = true, Tick = 0 });
                events.Add(new BattleEvent { Kind = "status", Target = side, Status = "thawed", Turns = 1 });
            }
            return true;
        }

        /// <summary>Freeze odds on the enemy right now, for a skill of this damage type and effect chance (0 while it's thawed).</summary>
        public double FreezeChance(string type, double baseChance)
        {
            if (effects["enemy"].Any(s => s.Def.Id == "thawed")) return 0;
            var f = B.Freeze;
            var raw = (baseChance + Player.StatFor(Player.Stats, type) * f.PerStat) * (1 - ResistOf("enemy", "ice") / 100);
            return JsMath.Clamp(raw, 0, f.Max);
        }

        bool CheckOver(List<BattleEvent> events)
        {
            if (State == "escaped") return true;
            CheckPhase(events);
            var grit = Player.Data.BossGrit;
            var id = Enemy.Def.Id;
            // Tower bosses are an exam: no grit either way.
            var gritBoss = Enemy.Def.Boss && Enemy.Def.Tower == null;
            // A simultaneous knockout is a loss, even if a different foe in the line is still alive.
            if (Enemy.Hp <= 0 && !Player.IsDead)
            {
                events.Add(new BattleEvent { Kind = "defeated", Side = "enemy" });
                State = "victory";
                Rewards = RollRewards();
                // A turn fight trains its three carried books here; a block fight trains when its whole line is won (BlockFight.Fell).
                if (!(rng is BlockDice)) Spells?.Award(Player, true);
                if (gritBoss) grit.Remove(id);
                return true;
            }
            if (Player.IsDead)
            {
                events.Add(new BattleEvent { Kind = "defeated", Side = "player" });
                State = "defeat";
                if (gritBoss) grit[id] = (grit.TryGetValue(id, out var g) ? g : 0) + 1;
                return true;
            }
            return false;
        }

        public double Grit
        {
            get
            {
                if (!Enemy.Def.Boss || Enemy.Def.Tower != null) return 0;
                var g = B.Grit;
                return Math.Min(g.Max, (Player.Data.BossGrit.TryGetValue(Enemy.Def.Id, out var n) ? n : 0) * g.Step);
            }
        }

        void DoRage(double damage, List<BattleEvent> events)
        {
            var gain = Player.ClassDef.MpOnHit ?? 0;
            if (gain <= 0 || damage <= 0 || Player.IsDead) return;
            var mp = Player.RestoreMp(gain);
            if (mp > 0) events.Add(new BattleEvent { Kind = "rage", Mp = mp });
        }

        internal void CheckPhase(List<BattleEvent> events)
        {
            var def = Enemy.Def;
            var hp = Enemy.Hp;
            var maxHp = Enemy.MaxHp;
            var shell = def.Shell;
            if (shell?.ReformAt is double ra && ra != 0 && !shellReformed && hp > 0 && hp <= maxHp * ra)
            {
                shellReformed = true;
                Shell = shell.Hits;
                var name = def.Name.StartsWith("The ") ? "the " + def.Name.Substring(4) : def.Name;
                events.Add(new BattleEvent { Kind = "shell", Left = shell.Hits, Text = $"The {shell.Name} grows back over {name}!" });
            }
            var phase = def.Phase;
            if (phase == null || hp <= 0 || hp > maxHp * phase.At) return;
            if (Charging != null)
            {
                var c = Charging.Clone();
                c.Element = Charging.Element ?? def.Element;
                Charging = c;
            }
            var next = def.Clone();
            next.Element = phase.Element;
            next.Resists = phase.Resists;
            next.Attacks = phase.Attacks ?? def.Attacks;
            next.Phase = null;
            Enemy.Def = next;
            Intent = PickIntent(false);
            events.Add(new BattleEvent { Kind = "phase", Text = phase.Text, Element = phase.Element });
        }

        // --- Statuses ---

        void PushApply(List<BattleEvent> events, string source, Apply a, string element, string type)
        {
            var target = a.Self ? source : Other(source);
            var def = Db.Status(a.Status);
            // Freeze: the odds grow with the stat and drop with Ice resist; a thawed target can't be frozen right away.
            if (def.Freeze && effects[target].Any(s => s.Def.Id == "thawed")) return;
            // The hero's perks work on what he puts on the enemy: more odds (not Freeze, which has its own rule), more turns, bigger ticks.
            var onEnemy = source == "player" && target == "enemy";
            var baseOdds = a.Chance ?? 1;
            var odds = def.Freeze && source == "player" ? FreezeChance(type, baseOdds) : onEnemy ?
                Math.Min(1, baseOdds + Player.ApplyBonus(def.Id) + (Spells?.Bonus("apply:" + def.Id) ?? 0)) : baseOdds;
            if (!rng.Chance(odds)) return;
            // Bosses that shrug off stuns shrug off Freeze too.
            var immune = Enemy.Def.Immune ?? new List<string>();
            if (target == "enemy" && (immune.Contains(def.Id) || (def.Stun && immune.Contains("stun"))))
            {
                events.Add(new BattleEvent { Kind = "immune", Target = target, Status = def.Id });
                return;
            }
            var weakPct = target == "enemy" && def.Id == "poison" ? (Enemy.Def.WeakTo?.Poison ?? 0) : 0;
            double extra = onEnemy && Spells != null ? Spells.Bonus("tick:" + def.Id) + Spells.Bonus("dots") +
                (def.Id == "burn" ? Spells.Bonus("fan") : 0) : 0;
            var tick = def.Dot != null ? Math.Max(1, JsMath.Round(BaseHit(source, type) * def.Dot.Power * (1 + weakPct / 100) * (onEnemy ? 1 + Player.DotBonus + extra : 1))) : 0;
            var turns = onEnemy ? a.Turns + (int)Player.TurnsBonus(def.Id) : a.Turns;
            var dotElement = def.Dot?.Element == "weapon" ? element : def.Dot?.Element;
            var fresh = target == source;
            var weak = weakPct > 0;
            var existing = effects[target].FirstOrDefault(s => s.Def.Id == def.Id);
            if (existing != null)
            {
                existing.Turns = Math.Max(existing.Turns, turns);
                existing.Tick = Math.Max(existing.Tick, tick);
                existing.Fresh = existing.Fresh || fresh;
                existing.Weak = existing.Weak || weak;
            }
            else
            {
                effects[target].Add(new ActiveStatus { Def = def, Turns = turns, Fresh = fresh, Tick = tick, Element = dotElement, Weak = weak });
            }
            events.Add(new BattleEvent { Kind = "status", Target = target, Status = def.Id, Turns = turns });
        }

        double Mod(string side, string key)
        {
            double total = 0;
            foreach (var s in effects[side]) total += s.Def.Mod(key);
            return total;
        }

        // --- Damage math ---

        static double Mitigate(double damage, double armor) => damage * (1 - armor / (armor + 30));

        Stats StatsOf(string side) => side == "player" ? Player.Stats : Enemy.Def.Stats;

        /// <summary>The stat a side's hit gains from: the hero's class stat whatever the type (one Power), a monster's by the hit's type.</summary>
        double HitStatOf(string side, string type) => side == "player" ? Player.HitStat(Player.Stats, Player.ClassDef) : Player.StatFor(StatsOf(side), type);

        double[] RollOf(string side)
        {
            if (side == "player") return Player.WeaponDamage;
            var m = Enemy.Def.Boss ? B.BossDamage : B.MobDamage;
            return new[] { JsMath.Round(Enemy.Def.Damage[0] * m), JsMath.Round(Enemy.Def.Damage[1] * m) };
        }

        double DefenseOf(string side, string type) => side == "player" ? Player.DefenseFor(type) : Enemy.Def.DefenseOf(type);

        double HpOf(string side) => side == "player" ? Player.Hp : Enemy.Hp;

        double MaxHpOf(string side) => side == "player" ? Player.MaxHp : Enemy.MaxHp;

        void DamageSide(string side, double amount)
        {
            if (side == "player") Player.TakeDamage(amount);
            else Enemy.Hp = Math.Max(Math.Max(0, Math.Min(Floor, Enemy.Hp)), Enemy.Hp - amount);
        }

        double HealSide(string side, double amount)
        {
            if (side == "player") return Player.Heal(amount);
            var before = Enemy.Hp;
            Enemy.Hp = Math.Min(Enemy.MaxHp, Enemy.Hp + amount);
            return Enemy.Hp - before;
        }

        double BaseHit(string side, string type)
        {
            var r = RollOf(side);
            return (r[0] + r[1]) / 2 + Math.Floor(HitStatOf(side, type) * B.StatDamageScale);
        }

        (double mult, string effect) ElementMultiplier(string target, string element)
        {
            if (element == null) return (1, null);
            var r = ResistOf(target, element);
            // Keep elemental weaknesses valuable without making anyone's saved build heal a Spire foe.
            if (target == "enemy" && Enemy.Def.Tower != null && rng is BlockDice)
                r = Math.Min(r, B.Tower.Hunt.ResistCap);
            string effect = r > 100 ? "absorb" : r == 100 ? "immune" : r >= 25 ? "resisted" : r <= -25 ? "weak" : null;
            return (1 - r / 100, effect);
        }

        double ScaleHit(string source, string target, double damage, double mult)
        {
            damage *= mult * Math.Max(0, 1 + Mod(source, "damageDealt")) * Math.Max(0, 1 + Mod(target, "damageTaken"));
            if (source == "player") damage *= (1 + Grit) * (1 + Player.DamageBonus);
            else damage *= 1 + Enrage;
            return damage;
        }

        /// <summary>A hit before armor: the roll plus the stat bonus, times the move's power.</summary>
        double RawHit(string source, string damageType, double roll, double power) =>
            (roll + Math.Floor(HitStatOf(source, damageType) * B.StatDamageScale)) * power;

        struct Landing
        {
            /// <summary>The damage dealt, or when Absorbed the HP given back to the target (before its cap).</summary>
            public double Final;
            public bool Absorbed, Shielded;
            /// <summary>A status payoff bonus was added (never on an absorbed or immune hit).</summary>
            public bool PaidOff;
            /// <summary>The opener perk's bonus was in this hit (the first landed hit of a fight, or a strike of the Attack that opened it).</summary>
            public bool Opened;
            /// <summary>A hero hit that deals damage (not absorbed, not immune): it uses up the opener, perk or not.</summary>
            public bool Spends;
            public string Effect;
        }

        /// <summary>
        /// What a rolled hit does on landing: armor, element, Blunt crush, statuses, grit and damage bonuses, Defend, the
        /// shell and the cheats. Changes nothing (Strike applies it), so the skill preview runs the very same math.
        /// </summary>
        /// <param name="shellLeft">The shell's hits left to use instead of the battle's (the preview walking a multi-hit skill).</param>
        /// <param name="payoffBonus">A live status payoff (0.4 = +40%), its own factor after the scaling; 0 = none.</param>
        /// <param name="opener">The opener perk's bonus this hit may carry (Strike passes OpenerNow); 0 = none.</param>
        Landing Land(string source, string target, string damageType, string element, double damage, bool blunt, int? shellLeft = null, double payoffBonus = 0, double opener = 0)
        {
            damage = Mitigate(damage, DefenseOf(target, damageType));
            var affinity = ElementMultiplier(target, element);
            var crush = blunt && target == "enemy" && affinity.mult > 0 ? (Enemy.Def.WeakTo?.Blunt ?? 0) / 100 : 0;
            var mult = affinity.mult * (1 + crush);
            var effect = crush > 0 && mult > 1 ? "weak" : affinity.effect;
            if (mult < 0)
                return new Landing { Final = Math.Max(1, JsMath.Round(ScaleHit(source, target, damage, -mult))), Absorbed = true, Effect = effect };
            damage = ScaleHit(source, target, damage, mult);
            // A status payoff: the hero's skill feeds on a status the enemy carries (never on an immune hit), and so do
            // status rings (GearPayoffNow), perks (BoonPayoffNow) and the opener perk's first hit (spent on the first hit that
            // lands for damage, perk or not; every strike of a dagger's opening Attack carries it). One factor after the scaling: they add, never multiply.
            var paidOff = payoffBonus != 0 && source == "player" && mult > 0;
            var gear = source == "player" && mult > 0 ? GearPayoffNow() : 0;
            var boon = source == "player" && mult > 0 ? BoonPayoffNow() : 0;
            var first = source == "player" && mult > 0 ? opener : 0;
            var bonus = (paidOff ? payoffBonus : 0) + gear + boon + first;
            if (bonus > 0) damage *= 1 + bonus;
            if (target == "player" && defending) damage *= B.DefendDamage;
            var shell = Enemy.Def.Shell;
            var shielded = target == "enemy" && shell != null && (shellLeft ?? Shell) > 0;
            if (shielded) damage *= 1 - shell.Reduction;

            double final = mult > 0 ? Math.Max(1, JsMath.Round(damage)) : 0;
            if (Cheats.God && target == "player") final = 0;
            if (Cheats.OneHit && target == "enemy") final = Math.Max(final, Enemy.Hp);
            return new Landing { Final = final, Shielded = shielded, PaidOff = paidOff, Opened = first > 0, Spends = source == "player" && mult > 0, Effect = effect };
        }

        /// <param name="opener">The opener bonus this hit may carry instead of OpenerNow (every strike of a dagger's opening Attack).</param>
        BattleEvent Strike(string source, string move, string moveId, string damageType, string element, double power, double critBonus = 0, bool blunt = false, Payoff payoff = null, double? opener = null, bool paid = false)
        {
            var target = Other(source);
            var atk = StatsOf(source);
            var def = StatsOf(target);
            BattleEvent Base(string kind) => new BattleEvent { Kind = kind, Source = source, Move = move, MoveId = moveId, DamageType = damageType, Element = element };

            var rolled = JsMath.Clamp(B.BaseHitChance + (atk.Dex - def.Dex) * B.HitPerDex, B.MinHitChance, B.MaxHitChance);
            var hitChance = JsMath.Clamp(rolled + Mod(source, "hitChance") - Mod(target, "evasion"), 0.05, B.MaxHitChance);
            if (!rng.Chance(hitChance)) return Base("miss");

            var range = RollOf(source);
            double damage = RawHit(source, damageType, rng.RandInt((int)range[0], (int)range[1]), power);

            var gearCrit = source == "player" ? Player.CritBonus + (Spells?.Bonus("precision") ?? 0) : 0;
            var critChance = B.BaseCritChance + atk.Dex * B.CritPerDex + Mod(source, "critChance") + critBonus + gearCrit;
            var crit = rng.Chance(critChance);
            if (crit) damage *= B.CritMultiplier;
            bool shatter = false;
            if (Spells != null) damage *= Spells.Hit(this, source == "player", element, crit, !openerSpent, out shatter);

            // Checked at each hit against the enemy's statuses right now (a multi-hit skill checks every hit).
            var fed = source == "player" && payoff != null && (paid || effects["enemy"].Any(s => s.Def.Id == payoff.Status)) ? payoff : null;
            var land = Land(source, target, damageType, element, damage, blunt, null, fed?.Bonus ?? 0, source == "player" ? (opener ?? OpenerNow) : 0);
            if (land.Spends) openerSpent = true;
            var effect = land.Effect;
            if (land.Absorbed)
            {
                var healed = HealSide(target, land.Final);
                if (source == "player") Recap.Dealt(element, "absorb");
                var ev = Base("hit");
                ev.Damage = healed;
                ev.Crit = crit;
                ev.Effect = effect;
                ev.Absorbed = true;
                return ev;
            }
            var shell = Enemy.Def.Shell;
            var shielded = land.Shielded;
            double final = land.Final;
            DamageSide(target, final);
            if (source == "player") Recap.Dealt(element, effect);
            else Recap.Took(final, move, crit);
            var result = Base("hit");
            result.Damage = final;
            result.Crit = crit;
            result.Effect = effect;
            if (land.PaidOff) result.Payoff = fed.Status;
            if (land.Opened) result.Opener = true;
            result.Shatter = shatter;
            if (shielded && element == shell.Element)
            {
                Shell--;
                result.ShellLeft = Shell;
            }
            return result;
        }

        // A mixed pack pays for the encounter that started it, whichever foe drops last.
        internal MonsterDef PackLeader;
        Rewards RollRewards()
        {
            var m = PackLeader ?? Enemy.Def;
            // Tower floors pay through the tower (first clears), not per fight.
            if (m.Tower != null) return new Rewards { Xp = 0, Gold = 0 };
            var source = m.Boss ? "boss" : m.Elite != null ? "elite" : m.ChestLoot ? "chest" : "mob";
            var materials = Features.On(Player, "materials");
            // Sigils only up to the rarest tier open yet; none before they unlock.
            var cap = Features.SigilCap(Player);
            var extras = cap != null;
            var xp = JsMath.Round(m.Xp * RewardScale * Cheats.Rates);
            double Gold() => JsMath.Round(rng.RandInt((int)m.Gold[0], (int)m.Gold[1]) * RewardScale * Cheats.Rates);
            if (m.Lucky)
            {
                // `{ xp, gold: gold(), items: ... }`: the gold roll comes before the Sigil roll.
                var luckyGold = Gold();
                var luckyItems = new List<ItemGrant>();
                if (m.Loot != null && rng.Chance(Cheats.Boosted(B.Lucky.SigilChance))) luckyItems.Add(Lucky.LuckySigil(m.Loot, rng, cap ?? "dawn"));
                return new Rewards { Xp = xp, Gold = luckyGold, Items = luckyItems };
            }
            // Like the TS filter chain: every drop's chance is rolled first, then the items are granted.
            var allowed = m.Drops.Where(d => materials || Db.Item(d.ItemId).Type != "material" || Quests.QuestWantsItem(Player, d.ItemId))
                .Where(d => !NoMana || !(Db.Item(d.ItemId).Type == "consumable" && (Db.Item(d.ItemId).Restore?.Mp ?? 0) > 0)).ToList();
            var dropped = allowed.Where(d => rng.Chance(Cheats.Boosted(d.Chance))).ToList();
            var items = new List<ItemGrant>();
            foreach (var d in dropped)
                for (int i = 0; i < (d.Qty ?? 1); i++) items.Add(Items.GrantFor(d.ItemId, rng, source, extras, cap));
            if (ZoneId != null) items.AddRange(Guild.HuntDrops(Player, ZoneId, rng));
            for (int i = 0; m.Loot != null && i < (m.IsHeroic ? B.Heroic.LootRolls : 1); i++)
            {
                var pity = Player.Data.LootPity;
                // A favoured slot only steers ordinary and Elite kills (not bosses, mimics or the Spire).
                var gear = Loot.RollLoot(m.Loot, source, rng, pity.TryGetValue(m.Loot, out var pm) ? pm : 0, extras, source == "mob" || source == "elite" ? m.Favours : null, cap);
                if (gear?.Tier == "rare") pity.Remove(m.Loot);
                else pity[m.Loot] = (pity.TryGetValue(m.Loot, out var pv) ? pv : 0) + 1;
                if (gear != null) items.Add(gear.Grant);
                var set = Db.LootTable(m.Loot).Set;
                if (set != null && (source == "elite" || source == "boss") && rng.Chance(Cheats.Boosted(B.SetDrop[source])))
                {
                    var pieces = Db.Set(set).Pieces;
                    items.Add(Items.GrantFor(pieces[rng.RandInt(0, pieces.Count - 1)], rng, source, extras, cap));
                }
            }
            // Skill books: Elites may drop their area's element books; the first Heroic win teaches a class skill.
            if (source == "elite" && m.Loot != null)
            {
                var book = Books.EliteBook(Player, m.Loot, rng);
                if (book != null) items.Add(new ItemGrant { ItemId = book });
            }
            var heroic = m.IsHeroic ? Books.HeroicBook(Player) : null;
            if (heroic != null) items.Add(new ItemGrant { ItemId = heroic });
            // A rare Anchor Stone (undoes a worse rework roll at the shop counter); none on the prologue road.
            if (Rework.AnchorCanDrop(ZoneId) && rng.Chance(Cheats.Boosted(B.Rework.AnchorDrop[source]))) items.Add(new ItemGrant { ItemId = Rework.AnchorStone });
            return new Rewards { Xp = xp, Gold = Gold(), Items = items };
        }

        static string Other(string side) => side == "player" ? "enemy" : "player";
    }
}
