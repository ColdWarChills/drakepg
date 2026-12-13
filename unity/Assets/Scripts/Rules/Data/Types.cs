using System.Collections.Generic;
using Newtonsoft.Json;

// Content types, a port of src/data/types.ts. The JSON comes from `npm run export-data`; field names match the
// TypeScript ones (Newtonsoft matches them case-insensitively). TS unions are one class with every field optional.
// Ids, elements, damage types and slots stay strings, like in the TypeScript.
namespace Drakepg.Rules
{
    public static class Stat
    {
        public const string Str = "str", Int = "int", Dex = "dex", End = "end";
        public static readonly string[] Keys = { Str, Int, Dex, End };
    }

    /// <summary>STR, INT, DEX, END.</summary>
    public class Stats
    {
        public double Str, Int, Dex, End;

        public double this[string key]
        {
            get => key switch { Stat.Str => Str, Stat.Int => Int, Stat.Dex => Dex, _ => End };
            set
            {
                switch (key)
                {
                    case Stat.Str: Str = value; break;
                    case Stat.Int: Int = value; break;
                    case Stat.Dex: Dex = value; break;
                    default: End = value; break;
                }
            }
        }

        public Stats Clone() => (Stats)MemberwiseClone();
    }

    public class Apply
    {
        public string Status;
        public int Turns;
        public double? Chance;
        public bool Self;
    }

    /// <summary>A skill's status payoff (SkillDef.Payoff): Bonus more damage per hit while the enemy carries Status.</summary>
    public class Payoff
    {
        public string Status;
        public double Bonus;
    }

    public class DotDef
    {
        public double Power;
        /// <summary>An element, or "weapon" for the applier's weapon element.</summary>
        public string Element;
    }

    public class StatusDef
    {
        public string Id, Name, Description;
        public bool Harmful;
        public DotDef Dot;
        public double? Regen;
        public bool Stun;
        /// <summary>A stun from Ice (Balance.Freeze): odds grow with the applier's stat, drop with Ice resist; not on a thawed target.</summary>
        public bool Freeze;
        public double? DamageDealt, DamageTaken, HitChance, CritChance, Evasion;
        public Dictionary<string, double> Resists;
        public long? Tint;

        /// <summary>The battle modifier named like the TS key ('damageDealt', ...); 0 when missing.</summary>
        public double Mod(string key) => key switch
        {
            "damageDealt" => DamageDealt ?? 0,
            "damageTaken" => DamageTaken ?? 0,
            "hitChance" => HitChance ?? 0,
            "critChance" => CritChance ?? 0,
            _ => Evasion ?? 0,
        };
    }

    /// <summary>
    /// A hero picture's two fists, named by HIS sides (CLAUDE.md "Hard rules"). Hero pictures face right: his right arm is
    /// the near one. The weapon is only ever drawn in Right; Left holds the off-hand piece (the rogue's second dagger) or,
    /// with Cover, closes over a two-handed shaft.
    /// </summary>
    public class Hands
    {
        public Hand Right;
        public Hand Left;

        /// <summary>His fists in drawing order: Right (the weapon) first, then Left when given.</summary>
        public List<Hand> Fists()
        {
            var list = new List<Hand>();
            if (Right != null) list.Add(Right);
            if (Left != null) list.Add(Left);
            return list;
        }
    }

    public class Hand
    {
        public double X, Y, Angle;
        /// <summary>The fingers that wrap the handle, drawn over it; null: a circle of the fist covers the grip.</summary>
        public FingersArt Fingers;
        /// <summary>How far above the fist the weapon is drawn in front of the body, in 1x px; null: just past the guard. A two-handed hold across the chest gives the whole shaft.</summary>
        public double? Front;
        /// <summary>A second fist on the same weapon: it holds nothing itself, it is only drawn over the shaft.</summary>
        public bool Cover;
    }

    /// <summary>A sprite of the fingers around a grip, its top-left at (X, Y) on the bare art in 1x px.</summary>
    public class FingersArt
    {
        public string Art;
        public double X, Y;
    }

    public class BareLook
    {
        public string Art;
        public Hands Hands = new Hands();
        /// <summary>Key poses for the big skills: pose name -> his fists on `{Art}_{pose}` (drawn at Art's scale, feet on its baseline).</summary>
        public Dictionary<string, Hands> Poses;
    }

    public class Look
    {
        public string Shape;
        public long Color, Accent;
        public double Scale = 1;
        [JsonConverter(typeof(OneOrManyConverter<string>))] public List<string> Art;
        [JsonConverter(typeof(OneOrManyConverter<BareLook>))] public List<BareLook> Bare;
        /// <summary>What spills when it's hit (null: red liquid blood).</summary>
        public Blood Blood;

        public Look Clone()
        {
            var c = (Look)MemberwiseClone();
            if (Art != null) c.Art = new List<string>(Art);
            if (Bare != null) c.Bare = new List<BareLook>(Bare);
            return c;
        }
    }

    /// <summary>A monster's blood: "liquid" (drops, splats, pools), "chips" (stone, bark, shell, wood) or "wisps" (a spirit's essence).</summary>
    public class Blood
    {
        public string Kind = "liquid";
        public long Color;
    }

    public class SkillDef
    {
        public string Id, Name, Description;
        /// <summary>A build tip ("+20% with a Fire weapon."), shown after the description outside battle; null = none.</summary>
        public string Tip;
        /// <summary>The description with its build tip, for the Spellbook and other places outside battle.</summary>
        public string FullDescription => Tip != null ? $"{Description} {Tip}" : Description;
        public double MpCost;
        public int Cooldown;
        /// <summary>damage, heal, buff, mana (restore Power of max MP) or flee (a sure flee).</summary>
        public string Kind;
        /// <summary>Skill books (docs/BUILD_VARIETY_SPEC.md): only this class can read its book; null = any class.</summary>
        public string ClassId;
        /// <summary>Level needed to read its book.</summary>
        public int? ReadLevel;
        /// <summary>Element family shape (strike, knives, bolt): fixed element, +Balance.Books.Match with a weapon of it.</summary>
        public string Family;
        public string DamageType, Element;
        public double Power;
        public int? Hits;
        public double? CritBonus, Lifesteal;
        public bool Blunt;
        /// <summary>Damage skills: each hit deals Bonus more (0.4 = +40%) while the target carries Status. Named on the skill, "COMBO!" on the hit.</summary>
        public Payoff Payoff;
        public List<Apply> Applies;
        public string Fx;
        /// <summary>A top skill: the hero takes drawn key poses for its charge-up and blow (BareLook.Poses).</summary>
        public bool Epic;
    }

    public class ClassSkill
    {
        public string SkillId;
        public int Level;
    }

    /// <summary>
    /// One small rule a perk carries (BoonDef in types.ts, one flat class here): Kind is payoff (Status, Bonus), applyChance
    /// (Status, Add), statusTurns (Status, Add), dot (Bonus), crit (Add), comboMp (Mp), opener (Bonus), heal (Bonus) or
    /// hpPct (Pct). Status may be "any" for applyChance and statusTurns (every status the hero puts on the enemy). Sizes are fractions: 0.25 = 25%.
    /// </summary>
    public class BoonDef
    {
        public string Kind, Status;
        public double Bonus, Add, Mp, Pct;
    }

    /// <summary>A level-up perk: carries exactly one boon (src/data/perks.ts).</summary>
    public class PerkDef
    {
        public string Id, Name;
        public BoonDef Boon;
    }

    /// <summary>At Level the hero picks one of two perks (and may swap to the other later).</summary>
    public class PerkPair
    {
        public int Level;
        public List<string> Options = new List<string>();
    }

    public class ClassDef
    {
        public string Id, Name, Tagline;
        public Stats Stats;
        public Dictionary<string, double> Growth = new Dictionary<string, double>();
        /// <summary>The stat its points are best placed in (the "Recommended" mark on the level-up card and Character panel).</summary>
        public string MainStat;
        /// <summary>Where each level's stat points go, in turn: placed at once on level up (Player.PlaceStatPoints), never by hand.</summary>
        public List<string> StatPlan = new List<string>();
        public string Weapon, Armor;
        public List<ClassSkill> Skills = new List<ClassSkill>();
        /// <summary>Class skills learned from books, in spellbook order.</summary>
        public List<string> Books = new List<string>();
        /// <summary>Its element family's shape (strike, knives, bolt).</summary>
        public string Family;
        /// <summary>A skill whose book the first Heroic win gives.</summary>
        public string HeroicBook;
        public double? MpOnHit;
        /// <summary>Level-up perks: at each pair's level the hero picks one of its two (Perks.cs).</summary>
        public List<PerkPair> Perks = new List<PerkPair>();
        public Look Look;
    }

    public class ProcDef
    {
        public string Name;
        public double Chance, Power;
        public int? Hits;
        public string Element;
        public List<Apply> Applies;
        public double? Heal;
    }

    public class Restore
    {
        public double? Hp, Mp;
    }

    /// <summary>
    /// Every item kind in one class (weapon, armor, accessory, consumable, material, scroll, book); `Type` says which.
    /// </summary>
    public class ItemDef
    {
        public string Id, Name, Description, Type;
        public double Price;
        public long? IconColor;
        public int Tier;
        // weapon
        public double[] Damage;
        public string DamageType, Element;
        public Dictionary<string, double> Stats;
        public ProcDef Proc;
        public string Art;
        public double? Grip, Size;
        /// <summary>sword, axe, hammer, dagger, staff or wand: how it's swung in battle.</summary>
        public string Kind;
        /// <summary>Needs both hands, so nothing goes in the off hand. Default: staffs and hammers (Items.TwoHanded).</summary>
        public bool? TwoHanded;
        // armor (slot: body/helm/gloves/legs/boots) and accessory (slot: ring/necklace)
        public string Slot;
        public Dictionary<string, double> Defense;
        public Dictionary<string, double> Resists;
        public string Set;
        public Dictionary<string, Hands> Hands;
        /// <summary>The paper hero's kit its pieces wear (DollDef.Kits; null: kit a). A stand-in until the gear art plan.</summary>
        public string Kit;
        // accessory
        public double? Hp, Mp, Crit;
        /// <summary>The hero's hits deal Bonus more (0.15 = +15% on a plain ring, raised by Power) while the target carries Status.</summary>
        public Payoff Payoff;
        /// <summary>Small rules the piece gives while worn (named finds: no stats, only the boon). Percent boons grow with Power; whole-number ones don't.</summary>
        public List<BoonDef> Boons;
        // consumable
        public Restore Restore;
        // scroll
        public string Effect;
        // book: the skill it teaches
        public string SkillId;

        public bool IsWeapon => Type == "weapon";
        public bool IsArmor => Type == "armor";
        public bool IsAccessory => Type == "accessory";
        public bool IsGear => IsWeapon || IsArmor || IsAccessory;
        public double StatOf(string key) => Stats != null && Stats.TryGetValue(key, out var v) ? v : 0;
    }

    public class SetBonus
    {
        public int Pieces;
        public Dictionary<string, double> Stats;
        public double? HpPct, Crit, DamagePct, DefensePct;
        public Dictionary<string, double> Resists;
    }

    public class SetDef
    {
        public string Id, Name;
        public List<string> Pieces = new List<string>();
        public List<SetBonus> Bonuses = new List<SetBonus>();
    }

    public class ItemQty
    {
        public string ItemId;
        public int Qty;
    }

    public class RecipeDef
    {
        public string Id, Result;
        public List<ItemQty> Materials = new List<ItemQty>();
        public double Gold;
    }

    public class MonsterAttack
    {
        public string Name, DamageType, Element;
        public double Power, Weight;
        public string Windup;
        public List<Apply> Applies;
        public double? Heal;
        public bool Opener;
        public int? Every;
        public double? HpBelow;

        public MonsterAttack Clone() => (MonsterAttack)MemberwiseClone();
    }

    public class Drop
    {
        public string ItemId;
        public double Chance;
        public int? Qty;
    }

    public class WeakTo
    {
        public double? Blunt, Poison;
    }

    public class EliteInfo
    {
        public string Affix;
    }

    public class MonsterPhase
    {
        public double At;
        public string Text, Element;
        public Dictionary<string, double> Resists;
        public List<MonsterAttack> Attacks;
    }

    /// <summary>What a tower floor changes about its fight (src/data/types.ts `TowerFight`).</summary>
    public class TowerFight
    {
        public int Floor;
        public List<string> Twists = new List<string>();
        public int? EnrageAt;
        public bool NoItems;
        /// <summary>Statuses at the start: `Self` on the monster, else on the hero.</summary>
        public List<Apply> Starts;
    }

    /// <summary>A tower twist (src/data/tower.ts): one rule on top of a floor's monster.</summary>
    public class TwistDef
    {
        public string Id, Name, Text, Affix, Veil;
        /// <summary>UI icon (scripts/ui_icons.py); the star when missing.</summary>
        public string Icon;
        public bool Unshakable, ShortFuse, NoItems;
        public TwistShell Shell;
        public List<Apply> Starts;
    }

    public class TwistShell
    {
        public string Element;
        public int Hits;
    }

    public class FloorDef
    {
        public int Floor;
        public string MonsterId;
        public int Level;
        public List<string> Twists = new List<string>();
        public bool Heroic;
    }

    /// <summary>What a 5th or 10th floor's first clear also pays (MILESTONES in src/data/tower.ts): a named piece (ItemId) or Anchor Stones.</summary>
    public class MilestoneDef
    {
        public int Floor;
        public string ItemId;
        public int? Anchors;
    }

    public class FlightDef
    {
        public string Id, Name, OpensAfter, LootTable, Sigil;
        public int First, Last, Marks;
        /// <summary>Battle background of its floors (a hall inside the Spire), then the area's as a fallback.</summary>
        [JsonConverter(typeof(OneOrManyConverter<string>))] public List<string> Background;
    }

    public class VendorDef
    {
        public int MinFloor;
        /// <summary>set, cache or books.</summary>
        public string Kind;
        public string Set, LootTable, Sigil;
        public List<string> Elements;
        public int Marks;
        public double Gold;
    }

    public class MonsterShell
    {
        public string Name, Element;
        public int Hits;
        public double Reduction;
        public double? ReformAt;
    }

    public class HeroicDef
    {
        public string Text;
        public List<MonsterAttack> Attacks = new List<MonsterAttack>();
    }

    public class MonsterDef
    {
        public string Id, Name;
        public int Level;
        public Look Look;
        public double Hp;
        public Stats Stats;
        public double[] Damage;
        public string Element;
        public Dictionary<string, double> Defense = new Dictionary<string, double>();
        public Dictionary<string, double> Resists;
        public WeakTo WeakTo;
        public List<string> Immune;
        public List<MonsterAttack> Attacks = new List<MonsterAttack>();
        public double Xp;
        public double[] Gold;
        public List<Drop> Drops = new List<Drop>();
        public string Loot;
        /// <summary>The gear slot kind its ordinary and Elite kills drop more often (`Loot.RollLoot`): weapon, an armor slot, ring or necklace.</summary>
        public string Favours;
        public bool Boss, Tough, ChestLoot, Lucky;
        public int? EscapeAfter;
        public EliteInfo Elite;
        public MonsterPhase Phase;
        public MonsterShell Shell;
        public string Trait;
        public HeroicDef Heroic;
        public bool IsHeroic;
        /// <summary>Only on tower floor copies made by `Tower.FloorMonster`.</summary>
        public TowerFight Tower;

        /// <summary>A shallow copy, like `{ ...def }`.</summary>
        public MonsterDef Clone() => (MonsterDef)MemberwiseClone();

        public double DefenseOf(string type) => Defense != null && Defense.TryGetValue(type, out var v) ? v : 0;
    }

    public class LootEntry
    {
        public string ItemId;
        public double? Weight;
    }

    public class LootTableDef
    {
        public string Id;
        public Dictionary<string, List<LootEntry>> Tiers = new Dictionary<string, List<LootEntry>>();
        public string Set;
        /// <summary>Elites here may drop the family books and Wards of these elements.</summary>
        public List<string> Books;
    }

    public class EliteAffixDef
    {
        public string Id, Name, Description;
        public double? Hp, Damage, Defense;
        public Dictionary<string, double> Resists;
        public List<Apply> Applies;
    }

    public class Backdrop
    {
        public string Kind;
        public double? Shade;
    }

    public class Encounter
    {
        public string MonsterId;
        public double Weight;
    }

    public class ZoneDef
    {
        public string Id, Name;
        public int[] RecommendedLevel;
        [JsonConverter(typeof(OneOrManyConverter<string>))] public List<string> Background;
        public Backdrop Backdrop;
        public List<Encounter> Encounters = new List<Encounter>();
        public string Gather;
    }

    public class NpcRole
    {
        /// <summary>talk, shop, inn, forge or guild.</summary>
        public string Kind;
        public List<string> Stock;
        /// <summary>Shops: also the family books and Wards of these elements (the ones your class can read).</summary>
        public List<string> Books;
        public List<string> Recipes;
    }

    public class NpcDef
    {
        public string Id, Name, Title;
        public double X, Y;
        public Look Look;
        public NpcRole Role;
        public string Feature;
        public List<string> Dialogue = new List<string>();
    }

    public class RoomExit
    {
        /// <summary>left, right, back or down.</summary>
        public string Side;
        public double? X;
        public string Frame;
        public string To, Label;
        public string RequiresQuest;
        /// <summary>Not there at all (not drawn, not on the map) until this system opens, e.g. the Spire's door.</summary>
        public string RequiresFeature;
        public bool Guarded;
        public string Blocker;
    }

    public class Spot
    {
        public double X, Y;
    }

    /// <summary>A side room's sure chest; `Book`: a skill whose book it also holds until you know or hold it; `Prize`: a one-of-a-kind piece (an item id), once per hero.</summary>
    public class RoomChest : Spot
    {
        public string Book, Prize;
    }

    public class RoomBoss
    {
        public string MonsterId;
        public Dictionary<string, string> ByClass;
        public double X, Y;
        public string QuestId, Intro;
    }

    /// <summary>The paper hero (src/data/doll.ts): stiff pieces turned about their pins, each wearing its slot's kit.</summary>
    public class DollDef
    {
        public List<string> Kits = new List<string>();
        public List<DollPieceDef> Pieces = new List<DollPieceDef>();
        /// <summary>Per weapon kind: how its art sits in the near fist in place of the kit's sword.</summary>
        public Dictionary<string, DollHeld> Held = new Dictionary<string, DollHeld>();
        /// <summary>The class page's stance tries per class id (try A, try B); read only while CreateScreen.StanceTry is on.</summary>
        public Dictionary<string, List<DollStance>> Stances = new Dictionary<string, List<DollStance>>();
    }

    /// <summary>A class page stance try (src/data/doll.ts DollStance): idle's legs scaled by `Stride`, pieces in `Dirs`
    /// turned to a direction of their own (degrees, 0 forward, 90 up), the weapon square across the near fist turned by
    /// `Grip`, and a second one across the far fist by `OffGrip` (null: none).</summary>
    public class DollStance
    {
        public string Idea;
        public double? Stride, Grip, OffGrip;
        public Dictionary<string, double> Dirs = new Dictionary<string, double>();
    }

    /// <summary>A weapon kind in the paper hero's fist: an extra turn (degrees, + counterclockwise facing right) and a
    /// factor on the item's own size (null: 1).</summary>
    public class DollHeld
    {
        public double Turn;
        public double? Size;
        /// <summary>The stance tries only: this kind's grip turn per try instead of the stance's own (null: the stance's).</summary>
        public List<double> Tries;
    }

    /// <summary>One piece: its drawing's size, pin and axis tip, where it hangs on its parent (px, y down), drawing order,
    /// slot, the slot whose worn piece dresses it instead (`Over`: the thighs' leg armor), and for a worn extra with no
    /// moves of its own (the robe's skirt) how it swings (`Sway`; null: a piece of the baked moves).</summary>
    public class DollPieceDef
    {
        public string Name, Parent, Slot, Over, Top;
        public double[] Size, Pin, Tip, At; public double Cut;
        public int Order;
        public DollSway Sway;
    }

    /// <summary>A worn extra's swing: its parent's turn plus `Share` x the mean turn of the `With` pieces away from the
    /// parent's (0 in the rest pose: it hangs as drawn). Its drawing is optional per kit.</summary>
    public class DollSway
    {
        public List<string> With = new List<string>();
        public double Share;
    }

    public class Location
    {
        public string RoomId;
        public double X, Y;

        public Location Clone() => (Location)MemberwiseClone();
    }

    public class MapSpot
    {
        public string Area;
        public int X, Y;
    }

    public class InspectDef
    {
        public string Id, Label, Look;
        public double X, Y;
        /// <summary>For look "spot": how far above X/Y the thing stands in the room's picture (its glint and name go there).</summary>
        public double Rise;
        public List<string> Lines = new List<string>();
    }

    public class FirstVisit
    {
        public List<string> Lines = new List<string>();
        public double? PanTo;
    }

    /// <summary>One paper part of a room built from parts (design px; see ScenePart in types.ts).</summary>
    public class ScenePart
    {
        public string Art;
        public double? X, W, H, Speed;
        public double Y, Depth;
        public bool Front, Flip;
        /// <summary>spin, sway, drift or breathe.</summary>
        public string Move;
        /// <summary>Multiplies the picture's colours (hex), so one kit's pieces darken for dusk rooms.</summary>
        public long? Tint;
    }

    public class RoomDef
    {
        public string Id, Name;
        [JsonConverter(typeof(OneOrManyConverter<string>))] public List<string> Background;
        public Backdrop Backdrop;
        public double[] Walk;
        /// <summary>Design px across (null: one screen, 1280). A wider room scrolls: the view follows the hero.</summary>
        public double? Width;
        public List<RoomExit> Exits = new List<RoomExit>();
        public List<NpcDef> Npcs = new List<NpcDef>();
        public List<string> Ambient;
        /// <summary>The room built from paper parts instead of one background picture, back to front.</summary>
        public List<ScenePart> Scene;
        /// <summary>The room's light on everyone in it, multiplied onto their pictures (null: none).</summary>
        public long? Light;
        public string ZoneId;
        public int? MonsterCount;
        public RoomChest Chest;
        public RoomBoss Boss;
        public Location WakeAt;
        public Spot Town;
        public MapSpot Map;
        public Spot Campfire;
        public List<InspectDef> Inspect;
        public FirstVisit FirstVisit;
    }

    public class MapAreaDef
    {
        public string Id, Name;
    }

    public class FeatureDef
    {
        public string Id, Name, Text, UnlockedBy;
        /// <summary>Its hover line on the Menu page: the effect in a few words (enabled features only).</summary>
        public string Short;
        /// <summary>Walking into any of these rooms unlocks it (a feature has this or `UnlockedBy`).</summary>
        public List<string> UnlockedByVisit;
        public bool Disabled;
        /// <summary>On, but never announced with a "New!" card: met by playing, or explained by an info button where it lives (its `Text`).</summary>
        public bool Quiet;
        /// <summary>The picture on its "New!" card.</summary>
        public FeaturePicture Picture;
    }

    /// <summary>A "New!" card's picture: `Art` (a snapshot of the game or a figure), or `Items` (two with a swap arrow between), glowing as a `Sigil`.</summary>
    public class FeaturePicture
    {
        public string Art, Sigil;
        public List<string> Items;
    }

    public class QuestObjective
    {
        /// <summary>kill or collect.</summary>
        public string Kind;
        public string MonsterId;
        public bool Elite;
        public string ItemId;
        public int Count;
    }

    public class QuestRewards
    {
        public double Xp, Gold;
        public List<string> Items;
        public Dictionary<string, string> ClassItems;
        /// <summary>A skill whose book this class gets.</summary>
        public Dictionary<string, string> ClassBooks;
    }

    public class QuestDef
    {
        public string Id, Name, Giver, Requires, RequiresRank;
        public QuestObjective Objective;
        public string Goal;
        public List<string> Offer = new List<string>();
        public string Reminder;
        public List<string> Complete = new List<string>();
        public QuestRewards Rewards;
        public string EndsChapter;
        /// <summary>Get ready first: the hero is pointed at a seller until they carry this many (tracker line, seller's marker; counts itself done, nothing saved).</summary>
        public QuestPrep Prep;
    }

    public class QuestPrep
    {
        public string ItemId, NpcId;
        public int Count;
    }

    public class PromotionDef
    {
        public double Gold;
        public List<string> Items;
        public Dictionary<string, string> ClassItems;
        public Dictionary<string, string> ClassBooks;
    }

    public class ChapterStart
    {
        public int Chapter, Level;
        public string After;
        public Dictionary<string, string> Weapon, Armor;
        public Dictionary<string, List<string>> Kit;
        /// <summary>[itemId, qty] pairs.</summary>
        public List<object[]> Potions;
        public double? Gold;
    }
}
