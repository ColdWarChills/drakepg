using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>
    /// The design knobs, `BALANCE` in src/config.ts, loaded from the exported JSON (so they are tuned in one place).
    /// Odds tables keyed by tier or source stay dictionaries, like the TypeScript records.
    /// </summary>
    public class Balance
    {
        public bool RestoreAfterBattle;
        public double InnCost, StartingRecallScrolls;
        public CoachTuning Coach;
        /// <summary>A lost fight (Travel.DeathOf): the share of the gold he carries it takes, rounded down.</summary>
        public DeathTuning Death;
        public HandsTuning Hands;
        public WeaponAttackTuning WeaponAttack;
        /// <summary>Hit chance per point of DEX over the defender (both ways: hit and dodge); BALANCE.hitPerDex.</summary>
        public double HitPerDex;
        public double BaseHitChance, MinHitChance, MaxHitChance;
        public double BaseCritChance, CritPerDex, CritMultiplier;
        public double StatDamageScale, BaseFleeChance;
        public int MaxLevel, SkillSlots, StatPointsPerLevel;
        public BookTuning Books;
        public Dictionary<string, FamilyTuning> Families;
        public WardTuning Ward;
        public FreezeTuning Freeze;
        public TowerTuning Tower;
        public ReworkTuning Rework;
        public BankTuning Bank;
        public StatResetTuning StatReset;
        public double DefendDamage, DefendMp, MaxPlayerResist, MinResist;
        /// <summary>An item never ends the turn; then every item rests this many of the hero's turns (0 = no rest, tests only).</summary>
        public int ItemRest;

        public Dictionary<string, double> GearRolls;
        public Dictionary<string, double> ArmorHpShare;
        public Dictionary<string, double> SetDrop;
        public double RollCurve;
        public int BagSlots;
        public double SellRate, SellGradeBonus;
        public Dictionary<string, SigilTuning> Sigils;
        public LootTuning Loot;
        public Dictionary<string, Dictionary<string, double>> SigilChance;
        public int[] ModifierSlots;
        public Dictionary<string, double[]> ModRanges;
        public ForgeTuning Forge;
        public double MobDamage, BossDamage;
        public EnrageTuning Enrage;
        public GritTuning Grit;
        public double BossRepeatRewards;
        public HeroicTuning Heroic;
        public EliteTuning Elite;
        public LuckyTuning Lucky;
        public Dictionary<string, double> DropReveal;
        public GuildTuning Guild;
        public TutorialTuning Tutorial;
        public DangerTuning Danger;
        public double RespawnSeconds;
        public ChestTuning Chest;
        public double WalkSpeed, MonsterWanderSpeed, MonsterChaseSpeed, MonsterAggroRange, FleeGraceSeconds;
        public DashTuning Dash;
    }

    /// <summary>The dash in rooms (Rules/Dash.cs): burst length and time, the gap between bursts, charges where monsters are.</summary>
    public class DashTuning
    {
        public double Distance, Seconds, Gap, RechargeSeconds;
        public int Charges;
    }

    /// <summary>Taking back every placed stat point (Player.ResetStatPoints) costs GoldPerLevelSq x level x level gold.</summary>
    public class StatResetTuning
    {
        public double GoldPerLevelSq;
    }

    /// <summary>
    /// The two hands (Items.Hands). A second one-handed weapon in the off hand adds `OffhandDamage` of its damage; a
    /// weapon that needs both hands hits for `TwoHandedDamage` of its damage.
    /// </summary>
    public class HandsTuning
    {
        public double OffhandDamage, TwoHandedDamage;
    }

    /// <summary>
    /// What the weapon's kind does to the plain Attack (Items.AttackRule): a dagger strikes `Dagger.Strikes` times, each for
    /// `Dagger.Share` of a hit; a staff or wand gives back `RodMp` MP when the Attack lands.
    /// </summary>
    public class WeaponAttackTuning
    {
        public DaggerAttackTuning Dagger;
        public double RodMp;
    }

    public class DaggerAttackTuning
    {
        public int Strikes;
        public double Share;
    }

    public class DeathTuning
    {
        public double GoldLoss;
    }

    /// <summary>Town drivers (Travel.CoachStops): gold per room on the shortest road between two towns.</summary>
    public class CoachTuning
    {
        public double FarePerRoom;
    }

    /// <summary>Skill books (docs/BUILD_VARIETY_SPEC.md).</summary>
    public class BookTuning
    {
        /// <summary>Level an element's books need.</summary>
        public Dictionary<string, int> Levels;
        public double Price, Match;
        public BookDropTuning Drop;
        /// <summary>Won fights after reading a level skill's book before the next one is handed over (Books.HandOverLevelBook).</summary>
        public int LevelWait;
    }

    public class BookDropTuning
    {
        public double Chance;
        public int SureAfter;
    }

    public class FamilyTuning
    {
        public double Power, MpCost, Chance;
        public int Hits, Cooldown;
    }

    public class WardTuning
    {
        public double Resist, MpCost;
        public int Turns, Cooldown;
    }

    public class FreezeTuning
    {
        public double PerStat, Max;
    }

    /// <summary>The tower (BALANCE.tower): the level curve, twist numbers and first-clear pay.</summary>
    public class TowerTuning
    {
        public TowerCurve Curve;
        public double DefensePerLevel;
        public int ShortFuse;
        public VeilTuning Veil;
        public ShellTuning Shell;
        public MilestoneTuning Milestone;
        public HuntTuning Hunt;
    }

    public class HuntTuning
    {
        public double ResistCap, XpShare, GoldPerLevel, RepeatShare, MilestoneBoost, Featured, FeaturedMilestone, Uncommon, StudyShare;
    }

    /// <summary>The Bank (BALANCE.bank): rows as wide as the bag grid, the free rows, the most rows, and the gold for a row (rowPrice x rowGrowth per row already bought).</summary>
    public class BankTuning
    {
        public int Cols, FreeRows, MaxRows;
        public double RowPrice, RowGrowth;
    }

    /// <summary>Rework at the shop counter (BALANCE.rework): base gold x tier, x growth per earlier rework; the Anchor Stone's drop chance by kind of monster.</summary>
    public class ReworkTuning
    {
        public double Base, Growth;
        public Dictionary<string, double> AnchorDrop;
    }

    public class TowerCurve
    {
        public double[] Hp, Damage;
    }

    public class VeilTuning
    {
        public double Up, Down;
    }

    public class ShellTuning
    {
        public int Hits;
        public double Reduction, ReformAt;
    }

    public class MilestoneTuning
    {
        public int Fifth, Tenth;
    }

    public class SigilTuning
    {
        public double Boost, Sell;
        public int Lines;
    }

    public class LootTuning
    {
        public Dictionary<string, double> Mob, Elite, Boss, Chest;
        public Dictionary<string, Dictionary<string, double>> TableMob;
        public double PityAfter, PityStep, PityMax;
        /// <summary>A favoured slot's chance to narrow a gear pick to that slot's pieces (not a drop chance).</summary>
        public double Favour;

        /// <summary>`BALANCE.loot[source]`.</summary>
        public Dictionary<string, double> For(string source) => source switch
        {
            "elite" => Elite,
            "boss" => Boss,
            "chest" => Chest,
            _ => Mob,
        };
    }

    public class ForgeTuning
    {
        public double CraftFloor, PlusPower;
        public int MaxPlus, ReinforceRiskFrom;
        public double[] ReinforceChance;
        public int[] HoneGain;
        public double HoneDriftChance;
        public int[] HoneDrift;
    }

    public class TutorialTuning
    {
        public double PotionBelow;
    }

    public class DangerTuning
    {
        public int Gap;
    }

    public class EnrageTuning
    {
        public int Turns, BossTurns, Warn;
        public double Step;
    }

    public class GritTuning
    {
        public double Step, Max;
    }

    public class HeroicTuning
    {
        public int Levels, LootRolls;
        public double Damage, Rewards;
    }

    public class EliteTuning
    {
        public double Chance, QuestChance, Hp, Damage, Rewards, Size;
        public int MaxPerRoom, Levels;
    }

    public class LuckyTuning
    {
        public double Chance, RunSpeed, Hp, Dex, Damage, Xp, Gold, SigilChance;
        public int EscapeAfter;
        public Dictionary<string, double> SigilTiers;
    }

    public class RankTuning
    {
        public string Id;
        public int MinLevel, ToNext;
    }

    public class GuildTuning
    {
        public List<RankTuning> Ranks;
        public int Reach, BoardSize, MaxActive, Kills, ToughKills, Gather, EliteKills;
        public double GatherChance, EliteChance, Xp, Gold;
    }

    public class ChestTuning
    {
        public double Chance, MimicChance;
    }
}
