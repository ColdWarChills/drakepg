/**
 * Headless balance check: plays thousands of battles with a simple AI and prints win rates.
 * Each cell also runs a random-button bot ("rnd"): if it does nearly as well as the smart AI, choices don't matter there.
 * Run with `npm run sim` (optionally `npm run sim -- 2000` for more battles per matchup, and
 * `npm run sim -- 400 stormcoil` to print only the tables whose title or monsters mention a word).
 * `SIM_DUAL=1 npm run sim`: every hero whose weapon is one-handed wears a second one like it in the off hand (to weigh
 * two weapons against a two-handed one, `BALANCE.hands`).
 * `SIM_MONSTERS=bogmother,stormcoil npm run sim`: only the rows whose label mentions one of these words (Heroic and
 * tower rows included), and none of the reports: a tuning run in seconds. The numbers jitter a little against a full
 * run, since each table's dice are shared by its rows.
 * `SIM_CELL_SEED=1 npm run sim`: every cell of the tables gets its own dice (a seed from its row and class), so a rule
 * that changes one class's fights leaves the other columns byte for byte the same (to prove it, compare two runs).
 * `SIM_NO_WEAPON_RULES=1 npm run sim`: the plain Attack as before the weapon rules (`BALANCE.weaponAttack`): a dagger
 * strikes once, a staff or wand gives no MP. `npm run sim -- 400 "weapon attack"`: only the weapon rules' report.
 */
import { BALANCE } from '../src/config';
import { db, validateData } from '../src/data/db';
import { MONSTERS } from '../src/data/monsters';
import { ELEMENTS } from '../src/data/elements';
import type { AccessoryDef, ClassId, Element, MonsterDef, SkillDef, StatKey, WeaponDef } from '../src/data/types';
import { EQUIPMENT } from '../src/data/equipment';
import { Battle, type BattleEvent } from '../src/game/Battle';
import { eliteAllowed, makeElite } from '../src/game/Elites';
import { makeHeroic } from '../src/game/Heroic';
import { makeImpling } from '../src/game/Lucky';
import { LOOT_TIERS, rollLoot, rollLootTier, tierOdds, type LootSource } from '../src/game/Loot';
import { LOOT_TABLES } from '../src/data/loot';
import { rollGear, twoHanded, type GearDef, type SigilTier } from '../src/game/Items';
import { Player, xpToNext } from '../src/game/Player';
import { seeded, type Rng } from '../src/game/rng';
import { boonLine } from '../src/game/Perks';
import { flightOf, floorMonster } from '../src/game/Tower';
import { learnBooks, pickLoadout, skillValueVs } from './bookplay';
import { learnLevelSkills } from '../src/game/Books';

const RUNS = Number(process.argv[2] ?? 400);
const ONLY = process.argv[3]?.toLowerCase();
const DUAL = !!process.env.SIM_DUAL;
const MONSTER_FILTER = process.env.SIM_MONSTERS?.toLowerCase().split(',').map((s) => s.trim()).filter(Boolean);
// SIM_HERO_PERKS="biting_cold,lingering_frost": every hero of the custom tables (`fights()`: Status rings, Perks ...)
// also carries these perks, where its class has them. For reading a ring or a skill together with perks.
const HERO_PERKS = (process.env.SIM_HERO_PERKS ?? '').split(',').map((s) => s.trim()).filter(Boolean);
const CELL_SEED = !!process.env.SIM_CELL_SEED;
// SIM_SEED=777: the tables' dice start elsewhere (default 12345), to measure how far two runs differ by noise alone.
const BASE_SEED = Number(process.env.SIM_SEED ?? 12345);
if (process.env.SIM_NO_WEAPON_RULES) {
  BALANCE.weaponAttack.dagger.strikes = 1;
  BALANCE.weaponAttack.rodMp = 0;
  console.log('SIM_NO_WEAPON_RULES: a dagger strikes once, a staff or wand gives no MP');
}

// SIM_SET="twin_cut.payoff=0.5,frost_lance.chance=0.5,cinder_ring.payoff=0.25": try a payoff bonus (a skill's, or a
// status ring's on a plain ring), or the chance of a skill's first status, for this run only (a sizing run; the data
// stays as it is). A perk's number too: "first_blood.bonus=0.3,keen_edge.add=0.08,momentum.mp=5" (the field of its boon), and a
// named find's: "thornbite_charm.bonus=0.3,echo_pendant.mp=8".
for (const part of (process.env.SIM_SET ?? '').split(',').map((s) => s.trim()).filter(Boolean)) {
  const m = /^(\w+)\.(payoff|chance|bonus|add|mp|pct)=([\d.]+)$/.exec(part);
  if (!m) throw new Error(`SIM_SET: can't read "${part}"`);
  if (db.hasPerk(m[1])) {
    const boon = db.perk(m[1]).boon as unknown as Record<string, unknown>;
    if (typeof boon[m[2]] !== 'number') throw new Error(`SIM_SET: perk ${m[1]} has no ${m[2]}`);
    boon[m[2]] = Number(m[3]);
    console.log(`SIM_SET ${part}`);
    continue;
  }
  // A named find's boon (an item with exactly one boon): "thornbite_charm.bonus=0.3", "echo_pendant.mp=8" (the field of its boon).
  if (!db.hasSkill(m[1]) && db.hasItem(m[1])) {
    const item = db.item(m[1]);
    if (item.type === 'accessory' && item.boons?.length === 1) {
      const boon = item.boons[0] as unknown as Record<string, unknown>;
      if (typeof boon[m[2]] !== 'number') throw new Error(`SIM_SET: ${m[1]}'s boon has no ${m[2]}`);
      boon[m[2]] = Number(m[3]);
      console.log(`SIM_SET ${part}`);
      continue;
    }
  }
  if (!db.hasSkill(m[1]) && m[2] === 'payoff') {
    const ring = db.item(m[1]);
    if (ring.type !== 'accessory' || !ring.payoff) throw new Error(`SIM_SET: ${m[1]} has no payoff`);
    ring.payoff.bonus = Number(m[3]);
    console.log(`SIM_SET ${part}`);
    continue;
  }
  const skill = db.skill(m[1]);
  if (m[2] === 'payoff') skill.payoff!.bonus = Number(m[3]);
  else if (Number(m[3]) >= 1) delete skill.applies![0].chance;
  else skill.applies![0].chance = Number(m[3]);
  console.log(`SIM_SET ${part}`);
}

/** Where free stat points go, repeating. */
const STAT_PLAN: Record<ClassId, StatKey[]> = {
  warrior: ['str', 'str', 'end'],
  mage: ['int', 'int', 'end'],
  rogue: ['dex', 'dex', 'str'],
};

interface Loadout {
  label: string;
  weapon: Record<ClassId, string>;
  /** Body armor; null = none (a new hero before the road drops one). */
  armor: Record<ClassId, string | null>;
  /** Roll quality of every line, 0-100. Shop gear is 0. */
  quality?: number;
  /** Sigil on every piece (no mods: this measures the base boost). */
  sigil?: SigilTier;
  /** Worn instead of the body armor's shop helm/gloves/boots (`KITS`): set pieces, rings, necklaces. */
  kit?: Record<ClassId, string[]>;
  /** Skills carried on top of the class heal (the newest others fill the rest), e.g. a Mage's Fire spells for Old Snowmaw. */
  carry?: Partial<Record<ClassId, string[]>>;
  /** A second weapon in the spare slot (same roll quality): the AI swaps to it when it lands clearly better. */
  spare?: Record<ClassId, string>;
  /**
   * Only this many of the helm/gloves/legs/boots pieces carry `quality` (dropped gear); the rest are shop gear at 0%.
   * Unset: every piece carries it.
   */
  rolledKit?: number;
}

const STARTER: Loadout = {
  label: 'starter',
  weapon: { warrior: 'training_sword', mage: 'worn_staff', rogue: 'rusty_dagger' },
  armor: { warrior: 'travel_garb', mage: 'novice_robe', rogue: 'travel_garb' },
};
/** A new hero on the road: the class weapon, no armor yet. */
const BARE: Loadout = { label: 'bare', weapon: STARTER.weapon, armor: { warrior: null, mage: null, rogue: null } };
const SHOP: Loadout = {
  label: 'shop',
  weapon: { warrior: 'iron_sword', mage: 'oak_staff', rogue: 'hunting_knife' },
  armor: { warrior: 'leather_armor', mage: 'apprentice_robe', rogue: 'leather_armor' },
};
const FIRE: Loadout = {
  label: 'fire',
  weapon: { warrior: 'emberbrand', mage: 'ember_wand', rogue: 'cinder_fang' },
  armor: SHOP.armor,
};
/** Best possible rolls: the top of the power range drops can give. */
const SHOP_100: Loadout = { ...SHOP, label: 'shop100', quality: 100 };
const FIRE_100: Loadout = { ...FIRE, label: 'fire100', quality: 100 };
/** Sigil gear at a middling roll, and the very best a drop can be. */
const SHOP_DAWN: Loadout = { ...SHOP, label: 'dawn50', quality: 50, sigil: 'dawn' };
const SHOP_ECLIPSE: Loadout = { ...SHOP, label: 'ecl50', quality: 50, sigil: 'eclipse' };
const SHOP_ECLIPSE_100: Loadout = { ...SHOP, label: 'ecl100', quality: 100, sigil: 'eclipse' };
/** What a player likely carries into Chapter 2: the Thornheart's weapon (Earth, neutral in the fen). */
const HEART: Loadout = {
  label: 'heart',
  weapon: { warrior: 'thornheart_blade', mage: 'heartwood_staff', rogue: 'briar_fang' },
  armor: SHOP.armor,
};
/** Reedwatch shop gear (tier 2), and the fen drops of each element. */
const SHOP2: Loadout = {
  label: 'shop2',
  weapon: { warrior: 'steel_broadsword', mage: 'yew_staff', rogue: 'fenwatch_stiletto' },
  armor: { warrior: 'scale_mail', mage: 'reedweave_robe', rogue: 'scale_mail' },
};
const WATER2: Loadout = { label: 'water2', weapon: { warrior: 'tidebreaker', mage: 'tidecaller_rod', rogue: 'brinefang' }, armor: SHOP2.armor };
const ENERGY2: Loadout = { label: 'energy2', weapon: { warrior: 'stormcleaver', mage: 'sparkglass_wand', rogue: 'sparkfang' }, armor: SHOP2.armor };
const SHOP2_100: Loadout = { ...SHOP2, label: 'shop2_100', quality: 100 };
const GREATER = 'greater_health_potion';
/** What a player likely carries into Chapter 3: the Stormcoil's quest weapon (tier 3 Energy). */
const STORM: Loadout = {
  label: 'storm',
  weapon: { warrior: 'thunderhead_maul', mage: 'stormcoil_scepter', rogue: 'coilfang' },
  armor: SHOP2.armor,
};
/** Hearthold shop gear (tier 3), and the Chapter 3 drops of each element. */
const SHOP3: Loadout = {
  label: 'shop3',
  weapon: { warrior: 'tempered_longsword', mage: 'larchwood_staff', rogue: 'ridgerunner_kris' },
  armor: { warrior: 'ridgeplate', mage: 'fleecewool_robe', rogue: 'ridgeplate' },
};
const ICE3: Loadout = { label: 'ice3', weapon: { warrior: 'frostbite', mage: 'hoarfrost_staff', rogue: 'icicle_kris' }, armor: SHOP3.armor };
/** Fire weapons, and the Mage carries its Fire spells (what you'd bring to Old Snowmaw's Frost Shell). */
const FIRE3: Loadout = {
  label: 'fire3',
  weapon: { warrior: 'hearthfire_blade', mage: 'kindling_rod', rogue: 'salamander_kris' },
  armor: SHOP3.armor,
  carry: { mage: ['meteor', 'ember_bolt'] },
};
const EARTH3: Loadout = { ...HEART, label: 'heart3', armor: SHOP3.armor };
/** Both halves of a two-form boss: a weapon for each form, swapped mid-fight. */
const WATER2_SWAP: Loadout = { ...WATER2, label: 'w2+e2', spare: ENERGY2.weapon };
const FIRE3_SWAP: Loadout = { ...FIRE3, label: 'f3+h3', spare: HEART.weapon };
const SUPERIOR = 'superior_health_potion';

/** Helm, gloves and boots worn with each shop body armor (the same tier, heavy or light). Starter armor has none. */
const KITS: Record<string, string[]> = {
  leather_armor: ['leather_cap', 'leather_gloves', 'leather_leggings', 'leather_boots'],
  apprentice_robe: ['apprentice_hood', 'apprentice_wraps', 'apprentice_trousers', 'apprentice_slippers'],
  scale_mail: ['scale_coif', 'scale_gauntlets', 'scale_leggings', 'scale_boots'],
  reedweave_robe: ['reedweave_hood', 'reedweave_wraps', 'reedweave_trousers', 'reedweave_slippers'],
  ridgeplate: ['ridgeplate_helm', 'ridgeplate_gauntlets', 'ridgeplate_legguards', 'ridgeplate_boots'],
  fleecewool_robe: ['fleecewool_hood', 'fleecewool_mittens', 'fleecewool_leggings', 'fleecewool_boots'],
};

/** A hero who left some elements at home: no carried skill of these elements (`keepClass`: the class's level skills stay). */
interface Strip {
  elements: Element[];
  keepClass?: boolean;
}

/** `pickLoadout` ranked without the stripped elements' skills, so the free slots fill with the next best ones. */
function pickWithout(p: Player, m: MonsterDef, strip: Strip): string[] {
  const own = new Set(p.classDef.skills.map((s) => s.skillId));
  const allowed = (s: SkillDef) => !s.element || s.element === 'weapon' || !strip.elements.includes(s.element) || (strip.keepClass && own.has(s.id));
  const known = p.knownSkills.filter(allowed);
  const heal = known.filter((s) => s.kind === 'heal').sort((a, b) => b.power - a.power)[0];
  const damage = known
    .filter((s) => s.kind === 'damage')
    .sort((a, b) => skillValueVs(p, b, m) - skillValueVs(p, a, m))
    .map((s) => s.id);
  return [...(heal ? [heal.id] : []), ...damage].slice(0, BALANCE.skillSlots);
}

/**
 * A hero at `level` in this gear. Books: what a player could have read by then (`learnBooks`; before a boss, not that
 * boss's own books), then the class heal and the best damage skills against the monster. `noBooks`: level skills only.
 */
function makePlayer(
  classId: ClassId,
  level: number,
  gear: Loadout,
  potions: number,
  potion: string,
  monster: MonsterDef,
  noBooks = false,
  strip?: Strip,
  lv1Only = false,
): Player {
  const p = Player.createNew('Sim', classId);
  while (p.level < level) p.addXp(xpToNext(p.level));
  // Level skills come as books (save v23): the sim reads each at once (no wait). `lv1Only`: a hero who read none.
  if (!lv1Only) learnLevelSkills(p);
  if (!noBooks && !lv1Only) learnBooks(p, monster.boss ? Math.min(level, monster.level - 1) : level);
  // Carry the loadout's picks first (with the class heal), or the best pick against this monster.
  const picks = gear.carry?.[classId] ?? [];
  const usual = strip ? pickWithout(p, monster, strip) : pickLoadout(p, monster);
  const heal = usual.filter((id) => db.skill(id).kind === 'heal');
  p.data.loadout = [...heal, ...picks.filter((id) => p.knowsSkill(id)), ...usual.filter((id) => !heal.includes(id) && !picks.includes(id))].slice(0, BALANCE.skillSlots);
  const plan = STAT_PLAN[classId];
  for (let i = 0; p.data.statPoints > 0; i++) p.spendStatPoint(plan[i % plan.length]);
  p.data.inventory = [];
  const armor = gear.armor[classId];
  const worn = [gear.weapon[classId], ...(armor ? [armor, ...(gear.kit?.[classId] ?? KITS[armor] ?? [])] : [])];
  worn.forEach((id, i) => {
    // `rolledKit`: weapon, body and the first few kit pieces are dropped gear, the rest shop gear at 0%.
    const quality = gear.rolledKit !== undefined && i >= 2 + gear.rolledKit ? 0 : (gear.quality ?? 0);
    const piece = p.makeGear(id, { rolls: rollGear(db.item(id) as GearDef, undefined, quality, gear.sigil), sigil: gear.sigil });
    p.data.gear.push(piece);
    p.equip(piece.uid);
  });
  if (DUAL && !twoHanded(db.item(gear.weapon[classId]) as WeaponDef)) {
    const id = gear.weapon[classId];
    const piece = p.makeGear(id, { rolls: rollGear(db.item(id) as GearDef, undefined, gear.quality ?? 0, gear.sigil), sigil: gear.sigil });
    p.data.gear.push(piece);
    p.equip(piece.uid, 'offhand');
  }
  const spare = gear.spare?.[classId];
  if (spare) {
    const piece = p.makeGear(spare, { rolls: rollGear(db.item(spare) as GearDef, undefined, gear.quality ?? 0, gear.sigil), sigil: gear.sigil });
    p.data.gear.push(piece);
    p.equip(piece.uid, 'spare');
  }
  p.data.gear = [];
  if (potions > 0) p.addItem(potion, potions);
  p.restoreFull();
  return p;
}

/** Rough value of a damage skill against this enemy right now (a Blunt weak spot and a live status payoff included). */
function skillValue(b: Battle, s: SkillDef): number {
  const p = b.player;
  const element = !s.element || s.element === 'weapon' ? p.weaponElement : s.element;
  const mult = element ? 1 - b.resistOf('enemy', element) / 100 : 1;
  const crush = s.blunt ? 1 + (b.enemy.def.weakTo?.blunt ?? 0) / 100 : 1;
  const payoff = 1 + (b.skillPayoff(s)?.bonus ?? 0);
  return s.power * (s.hits ?? 1) * mult * crush * payoff;
}

const BUFFS = new Set(['war_cry', 'iron_skin', 'stone_skin', 'smoke_bomb']);

/** Rough value of a basic attack with this damage range and element against the enemy right now. */
function weaponValue(b: Battle, range: [number, number], element: Element | undefined): number {
  const mult = element ? 1 - b.resistOf('enemy', element) / 100 : 1;
  return ((range[0] + range[1]) / 2) * mult;
}

/**
 * Pick and perform one action. `careful`: never heal into a shown wind-up that could kill (a crit included); Defend it.
 * `keep`: after bracing, healing, a swap and buffs, put `keep.status` back on with `keep.setup` whenever it is off.
 */
function act(b: Battle, careful = false, keep?: { status: string; setup: string }): void {
  const p = b.player;
  const skills = p.carriedSkills.filter((s) => b.canUseSkill(s.id));
  const heal = skills.find((s) => s.kind === 'heal');
  const hpPct = p.hp / p.maxHp;
  const enemyHasStatus = (id: string) => b.statuses('enemy').some((s) => s.def.id === id);
  const selfHasStatus = (id: string) => b.statuses('player').some((s) => s.def.id === id);

  // Items ready and a potion is worth it (`drinkPotion`): drink, then still act this turn (an item never ends it).
  if (drinkPotion(b)) return act(b, careful, keep);

  // The enemy's next move is shown: brace for a wound-up blow.
  if (b.charging) {
    const lethal = careful && (b.intentDamage() ?? 0) * BALANCE.critMultiplier >= p.hp;
    if (heal && hpPct < 0.6 && !lethal) return void b.useSkill(heal.id);
    return void b.defend();
  }
  if (hpPct < 0.35 && heal) return void b.useSkill(heal.id);
  // The spare weapon lands clearly better (the boss changed form): swap, it costs the turn.
  const spareRange = p.spareAttackRange;
  if (b.canSwapWeapon && spareRange && weaponValue(b, spareRange, p.spareWeapon?.element) > 1.3 * weaponValue(b, p.attackRange, p.weaponElement)) {
    return void b.swapWeapon();
  }
  const enemyHpPct = b.enemy.hp / b.enemy.maxHp;
  const longFight = b.enemy.maxHp > p.maxHp;
  for (const s of skills) {
    if (s.kind === 'buff' && longFight && enemyHpPct > 0.4 && BUFFS.has(s.id) && !selfHasStatus(s.applies![0].status)) return void b.useSkill(s.id);
  }
  // Keep a status up (the Status rings table only): put it back on whenever the enemy lacks it and the skill is ready.
  // Looks at no ring, so builds that differ only in rings play the same turns on the same dice.
  if (keep && !enemyHasStatus(keep.status) && !b.enemy.def.immune?.includes(keep.status) && b.canUseSkill(keep.setup)) return void b.useSkill(keep.setup);
  // Keep enough MP for one heal.
  const reserve = heal ? 0 : (p.carriedSkills.find((s) => s.kind === 'heal')?.mpCost ?? 0);
  // Set up a payoff: a carried skill that hits harder on a status the enemy lacks, ready now or next turn. Apply it first
  // when the two turns (setup, then the payoff with its bonus) are worth at least the two best usable skills (the best
  // twice if it has no cooldown; a missing one counts as an Attack, 1).
  for (const pay of p.carriedSkills) {
    const want = pay.payoff?.status;
    if (!want || enemyHasStatus(want) || b.cooldownLeft(pay.id) > 1) continue;
    const setup = skills.find((s) => s !== pay && p.mp - s.mpCost >= reserve && s.applies?.some((a) => !a.self && a.status === want && (a.chance ?? 1) >= 0.5));
    if (!setup) continue;
    const ranked = skills.filter((s) => s.kind === 'damage' && p.mp - s.mpCost >= reserve).sort((x, y) => skillValue(b, y) - skillValue(b, x));
    const b1 = ranked[0] ? skillValue(b, ranked[0]) : 1;
    const b2 = ranked[0]?.cooldown === 0 ? b1 : ranked[1] ? skillValue(b, ranked[1]) : 1;
    if (skillValue(b, setup) + skillValue(b, pay) * (1 + pay.payoff!.bonus) >= b1 + b2) return void b.useSkill(setup.id);
  }
  let best: SkillDef | null = null;
  let bestValue = 1.05;
  for (const s of skills) {
    if (s.kind !== 'damage' || p.mp - s.mpCost < reserve) continue;
    let value = skillValue(b, s);
    const debuff = s.applies?.find((a) => !a.self);
    // A damage-over-time debuff is worth more on a monster weak to it (Poison).
    const weakDot = debuff?.status === 'poison' ? 1 + (b.enemy.def.weakTo?.poison ?? 0) / 100 : 1;
    if (debuff && !enemyHasStatus(debuff.status) && enemyHpPct > 0.4) value += 0.8 * weakDot;
    if (value > bestValue) {
      best = s;
      bestValue = value;
    }
  }
  if (best) return void b.useSkill(best.id);
  b.attack();
}

/**
 * The bots' one potion policy (the same in unity/Assets/Editor/Playthrough.cs): items ready (not resting, `itemRest`),
 * and HP under 35% or the potion's whole heal fits (missing HP at least its size): drink the first potion in the bag.
 * It never ends the turn; the bot then picks its action as usual. SIM_DRINK=low: only under 35% (for comparing).
 */
const DRINK_LOW_ONLY = process.env.SIM_DRINK === 'low';
function drinkPotion(b: Battle): boolean {
  const p = b.player;
  const potion = p.data.inventory[0]?.itemId;
  if (!potion || !b.canUseItem(potion)) return false;
  const heal = db.item(potion).restore.hp ?? 0;
  const low = p.hp / p.maxHp < 0.35;
  const fits = !DRINK_LOW_ONLY && heal > 0 && p.maxHp - p.hp >= heal;
  if (!low && !fits) return false;
  b.useItem(potion);
  return !b.isOver;
}

/** A player mashing buttons: any ready action at random, but drinks a potion by the bots' policy. */
function actRandom(b: Battle, rng: Rng): void {
  const p = b.player;
  if (drinkPotion(b)) return actRandom(b, rng);
  const skills = p.carriedSkills.filter((s) => b.canUseSkill(s.id));
  const options = [() => b.attack(), () => b.defend(), ...skills.map((s) => () => b.useSkill(s.id))];
  if (b.canSwapWeapon) options.push(() => b.swapWeapon());
  options[Math.floor(rng.next() * options.length)]();
}

interface Result {
  wins: number;
  turns: number;
  hpLeft: number;
  potions: number;
}

function fight(row: Row, classId: ClassId, rng: Rng, random = false): Result {
  const { level, monster: monsterId, elite, gear, potions } = row;
  const potion = row.potion ?? 'health_potion';
  const res: Result = { wins: 0, turns: 0, hpLeft: 0, potions: 0 };
  const base = row.tower ? floorMonster(row.tower) : row.zone ? makeImpling(db.zone(row.zone)) : db.monster(monsterId);
  const monster = row.tower ? base : elite ? makeElite(base, elite) : row.heroic ? makeHeroic(base) : base;
  for (let i = 0; i < (row.runs ?? RUNS); i++) {
    const p = makePlayer(classId, level, gear, potions, potion, monster, row.noBooks, row.strip, row.lv1Only);
    if (row.losses) p.data.bossGrit[monster.id] = row.losses;
    const b = new Battle(p, monster, rng);
    if (row.rest !== undefined) b.itemRest = row.rest;
    let turns = 0;
    while (!b.isOver && turns < 60) {
      if (random) actRandom(b, rng);
      else act(b, row.careful);
      turns++;
    }
    if (b.state === 'victory') {
      res.wins++;
      res.hpLeft += p.hp / p.maxHp;
    }
    res.turns += turns;
    res.potions += potions - p.countItem(potion);
  }
  return res;
}

function pct(n: number): string {
  return `${Math.round(n * 100)}%`.padStart(5);
}

interface Row {
  monster: string;
  /** Elite affix id: fight the Elite version. */
  elite?: string;
  level: number;
  gear: Loadout;
  potions: number;
  /** Default health_potion. */
  potion?: string;
  /** Earlier losses to this boss (boss grit). */
  losses?: number;
  /** Fight the Heroic rematch. */
  heroic?: boolean;
  /** Lucky Impling of this zone (`monster` is just the label). */
  zone?: string;
  /** Level skills only, no books. */
  noBooks?: boolean;
  /** Only the class's level 1 skill: a hero who has read no book (not even the level books). */
  lv1Only?: boolean;
  /** A tower floor: its monster with the floor's level and twists (`monster` is just the label). */
  tower?: number;
  /** Leave these elements' skills at home (the boss's counter): an unprepared hero. */
  strip?: Strip;
  /** The bot never heals into a shown wind-up that could kill; it Defends instead (what a player reading the number does). */
  careful?: boolean;
  /** The hero's turns items rest after one is used, instead of `BALANCE.itemRest` (shown in the row's name). */
  rest?: number;
  /** Battles per cell instead of the run's (a table that needs less noise). */
  runs?: number;
}

function table(title: string, all: Row[]): void {
  const rows = MONSTER_FILTER ? all.filter((r) => MONSTER_FILTER.some((m) => r.monster.toLowerCase().includes(m))) : all;
  if (!rows.length) return;
  if (ONLY && !title.toLowerCase().includes(ONLY) && !rows.some((r) => r.monster.includes(ONLY))) return;
  const rng = seeded(BASE_SEED);
  console.log(`\n${title}`);
  console.log(`${'monster'.padEnd(20)} lv gear     | ` + ['warrior', 'mage', 'rogue'].map((c) => c.padEnd(40)).join(' | '));
  rows.forEach((row, rowIndex) => {
    const n = row.runs ?? RUNS;
    const cells = (['warrior', 'mage', 'rogue'] as ClassId[]).map((c, classIndex) => {
      const dice = CELL_SEED ? seeded(BASE_SEED + rowIndex * 101 + classIndex * 7) : rng;
      const r = fight(row, c, dice);
      const hp = r.wins ? r.hpLeft / r.wins : 0;
      const rnd = fight(row, c, dice, true);
      const rndHp = rnd.wins ? rnd.hpLeft / rnd.wins : 0;
      return `win${pct(r.wins / n)} hp${pct(hp)} t${(r.turns / n).toFixed(1).padStart(4)} pot${(r.potions / n).toFixed(1)} rnd${pct(rnd.wins / n)}${pct(rndHp)}`;
    });
    const base = row.zone ? `lucky@${row.zone}` : row.elite ? `${row.elite.slice(0, 4)}.${row.monster}` : row.losses ? `${row.monster} grit${row.losses}` : row.heroic ? `H.${row.monster}` : row.monster;
    const stripped = row.strip ? ` -${row.strip.elements.map((e) => e.slice(0, 2)).join('')}${row.strip.keepClass ? '+cls' : ''}` : '';
    const name = `${base}${row.noBooks ? ' -books' : ''}${row.lv1Only ? ' lv1sk' : ''}${stripped}${row.rest !== undefined ? ` p${row.potions}r${row.rest}` : ''}`;
    console.log(`${name.padEnd(20)} ${String(row.level).padStart(2)} ${row.gear.label.padEnd(8)} | ${cells.join(' | ')}`);
  });
}

/** Favoured slots (`MonsterDef.favours`): per monster, the share of its gear drops in its slot, with and without the favour. */
function favourReport(): void {
  const kind = (id: string): string => {
    const d = db.item(id);
    return d.type === 'weapon' ? 'weapon' : d.type === 'armor' ? (d.slot ?? 'body') : d.type === 'accessory' ? d.slot : '';
  };
  const N = 100000;
  console.log(`\nFavoured slot: share of gear drops in the slot, favoured vs plain (${N / 1000}k kills each, favour ${BALANCE.loot.favour * 100}%). gear = drops per kill`);
  const head = (src: string) => `${src}: gear fav plain, share fav plain, per tier holding the slot`;
  console.log(`${'monster'.padEnd(20)} ${'slot'.padEnd(8)} | ${head('mob').padEnd(52)} | ${head('elite')}`);
  for (const m of MONSTERS) {
    if (!m.favours || !m.loot) continue;
    const cells = (['mob', 'elite'] as LootSource[]).map((source) => {
      const fav = seeded(31), plain = seeded(31);
      let gear = 0, hit = 0, plainGear = 0, plainHit = 0;
      const per: Partial<Record<string, [number, number]>> = {};
      for (let i = 0; i < N; i++) {
        const g = rollLoot(m.loot!, source, fav, 0, true, m.favours);
        const p = rollLoot(m.loot!, source, plain, 0, true);
        if (p) plainGear++;
        if (p && kind(p.grant.itemId) === m.favours) plainHit++;
        if (!g) continue;
        gear++;
        const inSlot = kind(g.grant.itemId) === m.favours;
        if (inSlot) hit++;
        if (db.lootTable(m.loot!).tiers[g.tier].some((e) => kind(e.itemId) === m.favours)) {
          const t = (per[g.tier] ??= [0, 0]);
          t[1]++;
          if (inSlot) t[0]++;
        }
      }
      const tiers = LOOT_TIERS.filter((t) => per[t]).map((t) => `${t[0]}${pct(per[t]![0] / per[t]![1])}`).join(' ');
      return `${(gear / N).toFixed(3)} ${(plainGear / N).toFixed(3)}${pct(hit / Math.max(1, gear))}${pct(plainHit / Math.max(1, plainGear))}  ${tiers}`.padEnd(52);
    });
    console.log(`${m.id.padEnd(20)} ${m.favours.padEnd(8)} | ${cells.join(' | ')}`);
  }
}

validateData();
console.log(`${RUNS} battles per cell. win = win rate, hp = HP left after a win, t = turns, pot = potions used, rnd = random-button bot's win rate and HP left.`);
console.log(`Elements: ${ELEMENTS.join(', ')}`);

/** Gear drop odds per kill: exact cascade math, checked against 100k simulated rolls. */
function lootReport(): void {
  console.log('\nGear loot per kill (cascade: rare, then uncommon, then common). sim = 100k rolls; "1 in" = kills per rare');
  console.log(`${'table'.padEnd(10)} ${'source'.padEnd(6)} | ${LOOT_TIERS.map((t) => t.padEnd(9)).join(' ')} none      | sim rare | 1 in`);
  const rng = seeded(777);
  for (const table of LOOT_TABLES) {
    for (const source of ['mob', 'elite', 'boss'] as LootSource[]) {
      const odds = tierOdds(table.id, source);
      let rare = 0;
      for (let i = 0; i < 100000; i++) if (rollLootTier(table.id, source, rng) === 'rare') rare++;
      const cells = [...LOOT_TIERS, 'none' as const].map((t) => `${(odds[t] * 100).toFixed(2).padStart(6)}%  `).join(' ');
      const oneIn = odds.rare > 0 ? Math.round(1 / odds.rare) : '-';
      console.log(`${table.id.padEnd(10)} ${source.padEnd(6)} | ${cells}| ${(rare / 1000).toFixed(2).padStart(6)}%| ${oneIn}`);
    }
  }

  // Bad-luck protection: normal kills until the first Rare, 20k players each.
  const streaks = (pity: boolean) => {
    const kills: number[] = [];
    for (let p = 0; p < 20000; p++) {
      let n = 1;
      while (rollLootTier('thornwood', 'mob', rng, pity ? n - 1 : 0) !== 'rare') n++;
      kills.push(n);
    }
    kills.sort((a, b) => a - b);
    const at = (q: number) => kills[Math.floor(q * (kills.length - 1))];
    return `average ${Math.round(kills.reduce((a, b) => a + b, 0) / kills.length)}, half by ${at(0.5)}, 90% by ${at(0.9)}, unluckiest 1% past ${at(0.99)}`;
  };
  console.log(`Normal kills to the first Rare, no protection:   ${streaks(false)}`);
  console.log(`Normal kills to the first Rare, with protection: ${streaks(true)}  (after ${BALANCE.loot.pityAfter} dry kills +${BALANCE.loot.pityStep * 100}% per kill, max +${BALANCE.loot.pityMax * 100}%)`);
}
if (!ONLY && !MONSTER_FILTER) lootReport();
if (!ONLY && !MONSTER_FILTER) favourReport();

table('Prologue road (should take about 2 turns and cost a few HP)', [
  { monster: 'burrow_rat', level: 1, gear: STARTER, potions: 0 },
  { monster: 'dew_slug', level: 1, gear: STARTER, potions: 0 },
  { monster: 'hedge_pixie', level: 1, gear: STARTER, potions: 0 },
]);

table('Prologue gate guards (2 potions): each is weak to one class\'s first skill; the other columns show a hero without that weak spot', [
  { monster: 'millstone_crab', level: 1, gear: BARE, potions: 2 },
  { monster: 'millstone_crab', level: 1, gear: STARTER, potions: 2 },
  { monster: 'dusk_wraith', level: 1, gear: BARE, potions: 2 },
  { monster: 'dusk_wraith', level: 1, gear: STARTER, potions: 2 },
  { monster: 'hedge_troll', level: 1, gear: BARE, potions: 2 },
  { monster: 'hedge_troll', level: 1, gear: STARTER, potions: 2 },
  { monster: 'hedge_troll', level: 2, gear: BARE, potions: 2 },
]);

table('Chapter 1 trash (full HP each fight, 1 potion)', [
  { monster: 'mossling', level: 1, gear: STARTER, potions: 1 },
  { monster: 'thornback_boar', level: 1, gear: STARTER, potions: 1 },
  { monster: 'thornback_boar', level: 2, gear: STARTER, potions: 1 },
  { monster: 'bramble_bandit', level: 3, gear: STARTER, potions: 1 },
  { monster: 'bramble_bandit', level: 3, gear: SHOP, potions: 1 },
]);

table('Chapter 1 tough monsters (full HP, 1 potion): the counter should matter', [
  { monster: 'ash_imp', level: 1, gear: STARTER, potions: 1 },
  { monster: 'ash_imp', level: 3, gear: STARTER, potions: 1 },
  { monster: 'ash_imp', level: 3, gear: SHOP, potions: 1 },
  { monster: 'barkshell_beetle', level: 4, gear: SHOP, potions: 1 },
  { monster: 'barkshell_beetle', level: 4, gear: FIRE, potions: 1 },
  { monster: 'barkshell_beetle', level: 5, gear: SHOP, potions: 1 },
]);

table('Thornheart (boss, 3 potions)', [
  { monster: 'thornheart', level: 4, gear: SHOP, potions: 3 },
  { monster: 'thornheart', level: 5, gear: STARTER, potions: 3 },
  { monster: 'thornheart', level: 5, gear: SHOP, potions: 3 },
  { monster: 'thornheart', level: 5, gear: FIRE, potions: 3 },
  { monster: 'thornheart', level: 6, gear: SHOP, potions: 3 },
  { monster: 'thornheart', level: 4, gear: SHOP_100, potions: 3 },
  { monster: 'thornheart', level: 5, gear: SHOP_100, potions: 3 },
  { monster: 'thornheart', level: 5, gear: FIRE_100, potions: 3 },
  { monster: 'thornheart', level: 5, gear: SHOP_DAWN, potions: 3 },
  { monster: 'thornheart', level: 5, gear: SHOP_ECLIPSE, potions: 3 },
  { monster: 'thornheart', level: 5, gear: SHOP_ECLIPSE_100, potions: 3 },
]);

table('Boss grit: losses before this try (+5% damage each, max +25%), 3 potions', [
  { monster: 'thornheart', level: 4, gear: STARTER, potions: 3 },
  { monster: 'thornheart', level: 4, gear: STARTER, potions: 3, losses: 3 },
  { monster: 'thornheart', level: 4, gear: STARTER, potions: 3, losses: 5 },
  { monster: 'stormcoil', level: 9, gear: SHOP2, potions: 3, potion: GREATER },
  { monster: 'stormcoil', level: 9, gear: SHOP2, potions: 3, potion: GREATER, losses: 5 },
]);

table('Chapter 1 Elites (2 potions)', [
  { monster: 'mossling', elite: 'venomous', level: 2, gear: STARTER, potions: 2 },
  { monster: 'thornback_boar', elite: 'hulking', level: 3, gear: STARTER, potions: 2 },
  { monster: 'ash_imp', elite: 'frenzied', level: 3, gear: STARTER, potions: 2 },
  { monster: 'bramble_bandit', elite: 'hulking', level: 4, gear: SHOP, potions: 2 },
  { monster: 'bramble_bandit', elite: 'frenzied', level: 4, gear: SHOP, potions: 2 },
  { monster: 'bramble_bandit', elite: 'warded', level: 4, gear: SHOP, potions: 2 },
  { monster: 'bramble_bandit', elite: 'venomous', level: 4, gear: SHOP, potions: 2 },
  { monster: 'bramble_bandit', elite: 'ironhide', level: 4, gear: SHOP, potions: 2 },
]);

// The Elite gate (src/game/Elites.ts eliteAllowed): an Elite is never above the hero, Tough or not. A Lv 2 hero out of
// Brindlemoor no longer meets a Lv 3 Elite boar (2026-12-07); the first row is what the gate now prevents.
for (const [monster, level, allowed] of [
  ['thornback_boar', 2, false],
  ['thornback_boar', 3, true],
  ['mossling', 2, true],
  ['ash_imp', 3, false],
  ['ash_imp', 4, true],
] as [string, number, boolean][]) {
  if (eliteAllowed(db.monster(monster), level) !== allowed) throw new Error(`Elite gate: ${monster} at hero Lv ${level} should be ${allowed ? 'allowed' : 'blocked'}`);
}
// Full HP on entry. Rows without a p/r tag carry 2 potions (what a new hero starts with); `lv1sk`: only the Lv 1 skill
// (a fresh Lv 2 hero whose Lv 2 book has not been handed over yet); `p0`: no potions left; `r3`: the item rest.
const REST = BALANCE.itemRest;
table('Elite gate: a new hero (starting gear) vs a Frenzied Thornback Boar (base Lv 2, Elite Lv 3)', [
  { monster: 'thornback_boar', elite: 'frenzied', level: 2, gear: STARTER, potions: 2 },
  { monster: 'thornback_boar', elite: 'frenzied', level: 3, gear: STARTER, potions: 2 },
  { monster: 'thornback_boar', elite: 'frenzied', level: 2, gear: BARE, potions: 2 },
  { monster: 'thornback_boar', elite: 'frenzied', level: 3, gear: BARE, potions: 2 },
  { monster: 'thornback_boar', elite: 'frenzied', level: 2, gear: STARTER, potions: 0, rest: REST },
  { monster: 'thornback_boar', elite: 'frenzied', level: 3, gear: STARTER, potions: 0, rest: REST },
  { monster: 'thornback_boar', elite: 'frenzied', level: 2, gear: STARTER, potions: 2, lv1Only: true, rest: REST },
  { monster: 'thornback_boar', elite: 'frenzied', level: 2, gear: STARTER, potions: 0, lv1Only: true, rest: REST },
  { monster: 'thornback_boar', elite: 'frenzied', level: 3, gear: STARTER, potions: 0, lv1Only: true, rest: REST },
]);

table('Chapter 2 trash (full HP each fight, 1 potion)', [
  { monster: 'mire_toad', level: 6, gear: HEART, potions: 1, potion: GREATER },
  { monster: 'mire_toad', level: 6, gear: SHOP2, potions: 1, potion: GREATER },
  { monster: 'spark_wisp', level: 7, gear: HEART, potions: 1, potion: GREATER },
  { monster: 'spark_wisp', level: 7, gear: SHOP2, potions: 1, potion: GREATER },
  { monster: 'spark_wisp', level: 7, gear: WATER2, potions: 1, potion: GREATER },
  { monster: 'bog_lurker', level: 7, gear: SHOP2, potions: 1, potion: GREATER },
  { monster: 'bog_lurker', level: 7, gear: ENERGY2, potions: 1, potion: GREATER },
  { monster: 'sunken_revenant', level: 8, gear: SHOP2, potions: 1, potion: GREATER },
  { monster: 'stormscale_drakeling', level: 9, gear: SHOP2, potions: 1, potion: GREATER },
  { monster: 'stormscale_drakeling', level: 9, gear: WATER2, potions: 1, potion: GREATER },
  { monster: 'volt_eel', level: 8, gear: SHOP2, potions: 1, potion: GREATER },
  { monster: 'volt_eel', level: 8, gear: ENERGY2, potions: 1, potion: GREATER },
  { monster: 'volt_eel', level: 8, gear: HEART, potions: 1, potion: GREATER },
]);

table('Chapter 2 Elites (2 potions)', [
  { monster: 'mire_toad', elite: 'hulking', level: 7, gear: SHOP2, potions: 2, potion: GREATER },
  { monster: 'spark_wisp', elite: 'warded', level: 8, gear: SHOP2, potions: 2, potion: GREATER },
  { monster: 'bog_lurker', elite: 'frenzied', level: 8, gear: SHOP2, potions: 2, potion: GREATER },
  { monster: 'stormscale_drakeling', elite: 'ironhide', level: 10, gear: SHOP2, potions: 2, potion: GREATER },
]);

table('Bogmother (mini-boss, 3 potions)', [
  { monster: 'bogmother', level: 7, gear: SHOP2, potions: 3, potion: GREATER },
  { monster: 'bogmother', level: 8, gear: HEART, potions: 3, potion: GREATER },
  { monster: 'bogmother', level: 8, gear: SHOP2, potions: 3, potion: GREATER },
  { monster: 'bogmother', level: 8, gear: ENERGY2, potions: 3, potion: GREATER },
  { monster: 'bogmother', level: 9, gear: SHOP2, potions: 3, potion: GREATER },
]);

table('Stormcoil (boss, changes Energy -> Water at half HP, 3 potions)', [
  { monster: 'stormcoil', level: 9, gear: SHOP2, potions: 3, potion: GREATER },
  { monster: 'stormcoil', level: 10, gear: HEART, potions: 3, potion: GREATER },
  { monster: 'stormcoil', level: 10, gear: SHOP2, potions: 3, potion: GREATER },
  { monster: 'stormcoil', level: 10, gear: WATER2, potions: 3, potion: GREATER },
  { monster: 'stormcoil', level: 10, gear: ENERGY2, potions: 3, potion: GREATER },
  { monster: 'stormcoil', level: 10, gear: WATER2_SWAP, potions: 3, potion: GREATER },
  { monster: 'stormcoil', level: 11, gear: SHOP2, potions: 3, potion: GREATER },
  { monster: 'stormcoil', level: 10, gear: SHOP2_100, potions: 3, potion: GREATER },
]);

/**
 * Farmed for the Fen bosses: the counter weapon and the Reedwatch body armor as drops at 50%, three of the four kit
 * pieces dropped at 50% too (the last is shop gear), and the books. The Stormcoil's holds the Water weapon with the
 * Energy one in the spare slot for its Water form, and carries both family skills.
 * The target tables use the `careful` bot (Defends a shown hit that could kill instead of healing into it).
 */
// The Mage keeps a dropped Yew Staff: the one-handed Sparkglass Wand hits softer, and its Energy comes from the books.
const FARM_BOG: Loadout = { ...ENERGY2, weapon: { ...ENERGY2.weapon, mage: 'yew_staff' }, label: 'farm2', quality: 50, rolledKit: 3 };
/** Packed for both of the Stormcoil's forms: a Water and an Energy skill (the bot otherwise ranks for the first form only). */
const TIDE_CARRY: Loadout['carry'] = { warrior: ['water_strike', 'energy_strike'], mage: ['water_bolt', 'energy_bolt'], rogue: ['water_knives', 'energy_knives'] };
const SHOP2_TIDE: Loadout = { ...SHOP2, label: 'shop2we', carry: TIDE_CARRY };
// The Mage's spare is the Yew Staff (its Energy wand hits softer), for when the Water rod is resisted.
const FARM_STORM: Loadout = { ...WATER2_SWAP, spare: { ...ENERGY2.weapon, mage: 'yew_staff' }, label: 'farm2we', quality: 50, rolledKit: 3, carry: TIDE_CARRY };
/** Unprepared: everything a player could have, minus the counter element's skills (`+cls`: the class's own level skills kept). */
const NO_ENERGY: Strip = { elements: ['energy'] };
const NO_ENERGY_CLS: Strip = { elements: ['energy'], keepClass: true };
const NO_TIDE: Strip = { elements: ['water', 'energy'] };
const NO_TIDE_CLS: Strip = { elements: ['water', 'energy'], keepClass: true };
const bogPrep = { monster: 'bogmother', potions: 3, potion: GREATER, careful: true };
const stormPrep = { monster: 'stormcoil', potions: 3, potion: GREATER, careful: true };
table('Bogmother preparation targets (3 potions): no Energy <=25%, shop gear + Energy books 45-65%, farmed 80-90%, two levels up without Energy <50%', [
  { ...bogPrep, level: 8, gear: SHOP2, strip: NO_ENERGY },
  { ...bogPrep, level: 8, gear: SHOP2, strip: NO_ENERGY_CLS },
  { ...bogPrep, level: 8, gear: SHOP2, strip: NO_ENERGY, noBooks: true },
  { ...bogPrep, level: 8, gear: SHOP2 },
  { ...bogPrep, level: 8, gear: ENERGY2 },
  { ...bogPrep, level: 8, gear: FARM_BOG },
  { ...bogPrep, level: 10, gear: SHOP2, strip: NO_ENERGY },
  { ...bogPrep, level: 8, gear: SHOP2_100 },
  { ...bogPrep, level: 6, gear: FARM_BOG },
  { ...bogPrep, level: 8, gear: SHOP2, strip: NO_ENERGY, losses: 3 },
  { ...bogPrep, level: 8, gear: SHOP2, losses: 3 },
]);
table('Stormcoil preparation targets (3 potions): no Water/Energy <=25%, shop gear + books 45-65%, farmed 80-90%, two levels up without them <50%', [
  { ...stormPrep, level: 10, gear: SHOP2, strip: NO_TIDE },
  { ...stormPrep, level: 10, gear: SHOP2, strip: NO_TIDE_CLS },
  { ...stormPrep, level: 10, gear: SHOP2, strip: NO_TIDE, noBooks: true },
  { ...stormPrep, level: 10, gear: SHOP2 },
  { ...stormPrep, level: 10, gear: SHOP2_TIDE },
  { ...stormPrep, level: 10, gear: WATER2 },
  { ...stormPrep, level: 10, gear: WATER2_SWAP },
  { ...stormPrep, level: 10, gear: FARM_STORM },
  { ...stormPrep, level: 12, gear: SHOP2, strip: NO_TIDE },
  { ...stormPrep, level: 10, gear: SHOP2_100 },
  { ...stormPrep, level: 8, gear: FARM_STORM },
  { ...stormPrep, level: 10, gear: SHOP2, strip: NO_TIDE, losses: 3 },
  { ...stormPrep, level: 10, gear: SHOP2_TIDE, losses: 3 },
]);

table('Chapter 3 trash (full HP each fight, 1 potion)', [
  { monster: 'drift_wolf', level: 10, gear: STORM, potions: 1, potion: GREATER },
  { monster: 'drift_wolf', level: 10, gear: SHOP3, potions: 1, potion: SUPERIOR },
  { monster: 'crag_ram', level: 10, gear: SHOP3, potions: 1, potion: SUPERIOR },
  { monster: 'gust_sprite', level: 11, gear: SHOP3, potions: 1, potion: SUPERIOR },
  { monster: 'gust_sprite', level: 11, gear: EARTH3, potions: 1, potion: SUPERIOR },
  { monster: 'rime_acolyte', level: 12, gear: SHOP3, potions: 1, potion: SUPERIOR },
  { monster: 'rime_acolyte', level: 12, gear: FIRE3, potions: 1, potion: SUPERIOR },
  { monster: 'ember_salamander', level: 12, gear: SHOP3, potions: 1, potion: SUPERIOR },
  { monster: 'ember_salamander', level: 12, gear: ICE3, potions: 1, potion: SUPERIOR },
]);

table('Chapter 3 tough monsters (full HP, 1 potion): the counter should matter', [
  { monster: 'glacier_golem', level: 12, gear: SHOP3, potions: 1, potion: SUPERIOR },
  { monster: 'glacier_golem', level: 12, gear: FIRE3, potions: 1, potion: SUPERIOR },
  { monster: 'glacier_golem', level: 12, gear: STORM, potions: 1, potion: SUPERIOR },
  { monster: 'vent_wyrmling', level: 13, gear: SHOP3, potions: 1, potion: SUPERIOR },
  { monster: 'vent_wyrmling', level: 13, gear: ICE3, potions: 1, potion: SUPERIOR },
]);

table('Old Snowmaw (mini-boss, Frost Shell: 3 Fire hits, grows back at 50%, 3 potions)', [
  { monster: 'old_snowmaw', level: 12, gear: SHOP3, potions: 3, potion: SUPERIOR },
  { monster: 'old_snowmaw', level: 12, gear: STORM, potions: 3, potion: SUPERIOR },
  { monster: 'old_snowmaw', level: 12, gear: FIRE3, potions: 3, potion: SUPERIOR },
  { monster: 'old_snowmaw', level: 13, gear: SHOP3, potions: 3, potion: SUPERIOR },
]);

table('The Frostbinder (boss, Ice -> Wind at half HP, 3 potions)', [
  { monster: 'frostbinder', level: 13, gear: SHOP3, potions: 3, potion: SUPERIOR },
  { monster: 'frostbinder', level: 14, gear: SHOP3, potions: 3, potion: SUPERIOR },
  { monster: 'frostbinder', level: 14, gear: FIRE3, potions: 3, potion: SUPERIOR },
  { monster: 'frostbinder', level: 14, gear: EARTH3, potions: 3, potion: SUPERIOR },
  { monster: 'frostbinder', level: 14, gear: FIRE3_SWAP, potions: 3, potion: SUPERIOR },
  { monster: 'frostbinder', level: 14, gear: STORM, potions: 3, potion: SUPERIOR },
  { monster: 'frostbinder', level: 15, gear: SHOP3, potions: 3, potion: SUPERIOR },
  // Where the pace bot usually meets her (Rank C at 3 points).
  { monster: 'frostbinder', level: 16, gear: SHOP3, potions: 3, potion: SUPERIOR },
]);

table('Heroic rematches (3 potions, a few levels past the chapter)', [
  { monster: 'thornheart', level: 7, gear: FIRE, potions: 3, heroic: true },
  { monster: 'bogmother', level: 10, gear: SHOP2, potions: 3, potion: GREATER, heroic: true },
  { monster: 'stormcoil', level: 12, gear: STORM, potions: 3, potion: GREATER, heroic: true },
  { monster: 'old_snowmaw', level: 14, gear: FIRE3, potions: 3, potion: SUPERIOR, heroic: true },
  { monster: 'frostbinder', level: 16, gear: FIRE3, potions: 3, potion: SUPERIOR, heroic: true },
]);

table('Lucky Impling (sized to its area, runs away on its 3rd turn): win = caught', [
  { monster: 'lucky', zone: 'thornwood', level: 1, gear: STARTER, potions: 0 },
  { monster: 'lucky', zone: 'thornwood', level: 3, gear: STARTER, potions: 0 },
  { monster: 'lucky', zone: 'thornwood_deep', level: 4, gear: SHOP, potions: 0 },
  { monster: 'lucky', zone: 'fen', level: 6, gear: HEART, potions: 0 },
  { monster: 'lucky', zone: 'causeway', level: 8, gear: SHOP2, potions: 0 },
  { monster: 'lucky', zone: 'frostfang', level: 10, gear: SHOP3, potions: 0 },
  { monster: 'lucky', zone: 'windscour', level: 12, gear: SHOP3, potions: 0 },
  { monster: 'lucky', zone: 'steamvent', level: 12, gear: SHOP3, potions: 0 },
]);

/** A full set plus the area's class ring (and necklace where the set has none). */
const setKit = (set: string[], rings: Record<ClassId, string>, necklace?: string): Record<ClassId, string[]> => ({
  warrior: [...set, rings.warrior, ...(necklace ? [necklace] : [])],
  mage: [...set, rings.mage, ...(necklace ? [necklace] : [])],
  rogue: [...set, rings.rogue, ...(necklace ? [necklace] : [])],
});
const THORN_SET: Loadout = {
  ...SHOP,
  label: 'thornset',
  kit: setKit(['thornwarden_helm', 'thornwarden_gloves', 'thornwarden_leggings', 'thornwarden_boots', 'thornwarden_band'], { warrior: 'copper_band', mage: 'moonstone_ring', rogue: 'fox_ring' }, 'oak_pendant'),
};
const STORM_SET: Loadout = {
  ...SHOP2,
  label: 'stormset',
  kit: setKit(['stormwatch_helm', 'stormwatch_gloves', 'stormwatch_leggings', 'stormwatch_boots', 'stormwatch_amulet'], { warrior: 'silver_band', mage: 'tidepearl_ring', rogue: 'eelskin_ring' }),
};
const FROST_SET: Loadout = {
  ...SHOP3,
  label: 'frostset',
  kit: setKit(['frostward_helm', 'frostward_gloves', 'frostward_legguards', 'frostward_boots', 'frostward_ring'], { warrior: 'gold_band', mage: 'rimeglass_ring', rogue: 'wolfclaw_ring' }, 'hearthstone_pendant'),
};

table('Sets and jewelry: shop weapon and body, the area set (4 pieces) and jewelry, 0% rolls (3 potions for bosses)', [
  { monster: 'bramble_bandit', level: 3, gear: SHOP, potions: 1 },
  { monster: 'bramble_bandit', level: 3, gear: THORN_SET, potions: 1 },
  { monster: 'thornheart', level: 5, gear: SHOP, potions: 3 },
  { monster: 'thornheart', level: 5, gear: THORN_SET, potions: 3 },
  { monster: 'sunken_revenant', level: 8, gear: SHOP2, potions: 1, potion: GREATER },
  { monster: 'sunken_revenant', level: 8, gear: STORM_SET, potions: 1, potion: GREATER },
  { monster: 'stormcoil', level: 10, gear: SHOP2, potions: 3, potion: GREATER },
  { monster: 'stormcoil', level: 10, gear: STORM_SET, potions: 3, potion: GREATER },
  { monster: 'rime_acolyte', level: 12, gear: SHOP3, potions: 1, potion: SUPERIOR },
  { monster: 'rime_acolyte', level: 12, gear: FROST_SET, potions: 1, potion: SUPERIOR },
  { monster: 'frostbinder', level: 14, gear: SHOP3, potions: 3, potion: SUPERIOR },
  { monster: 'frostbinder', level: 14, gear: FROST_SET, potions: 3, potion: SUPERIOR },
]);

/** The Frost set with a Fire weapon: what you'd bring to Old Snowmaw. */
const FROST_SET_FIRE: Loadout = { ...FROST_SET, label: 'frostfire', weapon: FIRE3.weapon, carry: FIRE3.carry };
table('Heroic rematches with the area set and jewelry (3 potions): the challenge for farmed gear', [
  { monster: 'thornheart', heroic: true, level: 7, gear: THORN_SET, potions: 3 },
  { monster: 'bogmother', heroic: true, level: 10, gear: STORM_SET, potions: 3, potion: GREATER },
  { monster: 'stormcoil', heroic: true, level: 12, gear: STORM_SET, potions: 3, potion: GREATER },
  { monster: 'old_snowmaw', heroic: true, level: 14, gear: FROST_SET_FIRE, potions: 3, potion: SUPERIOR },
  { monster: 'frostbinder', heroic: true, level: 16, gear: FROST_SET, potions: 3, potion: SUPERIOR },
]);

// --- Build variety (docs/BUILD_VARIETY_SPEC.md) ---

// The tower (docs/TOWER_SPEC.md): every floor with the gear a careful player has when its flight opens (that chapter's
// shop gear, lines rerolled to 75%) and with farmed gear a level later (the area set and jewelry, Dawn Sigils, 75%).
const TOWER_KITS: { flight: string; level: number; open: Loadout; farm: Loadout; potion: string }[] = [
  { flight: 'thornwood', level: 6, open: { ...SHOP, label: 'open', quality: 75 }, farm: { ...THORN_SET, label: 'farm', quality: 75, sigil: 'dawn' }, potion: 'health_potion' },
  { flight: 'fen', level: 11, open: { ...SHOP2, label: 'open', quality: 75 }, farm: { ...STORM_SET, label: 'farm', quality: 75, sigil: 'dawn' }, potion: GREATER },
  { flight: 'frostfang', level: 16, open: { ...SHOP3, label: 'open', quality: 75 }, farm: { ...FROST_SET, label: 'farm', quality: 75, sigil: 'dawn' }, potion: SUPERIOR },
];
table(
  'Tower floors (fresh HP, 3 potions): open = shop gear at 75% when the flight opens, farm = area set, jewelry, Dawn Sigils, 75%, a level later',
  db.floors().flatMap((f) => {
    const k = TOWER_KITS.find((x) => x.flight === flightOf(f.floor).id)!;
    const label = `F${f.floor} ${f.monsterId}`.slice(0, 20);
    return [
      { monster: label, tower: f.floor, level: k.level, gear: k.open, potions: 3, potion: k.potion },
      { monster: label, tower: f.floor, level: k.level + 1, gear: k.farm, potions: 3, potion: k.potion },
    ];
  }),
);

table('Story bosses: level skills only (-books) vs the books a player could have read before the boss (3 potions)', [
  { monster: 'thornheart', level: 5, gear: SHOP, potions: 3, noBooks: true },
  { monster: 'thornheart', level: 5, gear: SHOP, potions: 3 },
  { monster: 'bogmother', level: 8, gear: SHOP2, potions: 3, potion: GREATER, noBooks: true },
  { monster: 'bogmother', level: 8, gear: SHOP2, potions: 3, potion: GREATER },
  { monster: 'stormcoil', level: 10, gear: SHOP2, potions: 3, potion: GREATER, noBooks: true },
  { monster: 'stormcoil', level: 10, gear: SHOP2, potions: 3, potion: GREATER },
  { monster: 'old_snowmaw', level: 13, gear: SHOP3, potions: 3, potion: SUPERIOR, noBooks: true },
  { monster: 'old_snowmaw', level: 13, gear: SHOP3, potions: 3, potion: SUPERIOR },
  { monster: 'frostbinder', level: 15, gear: SHOP3, potions: 3, potion: SUPERIOR, noBooks: true },
  { monster: 'frostbinder', level: 15, gear: SHOP3, potions: 3, potion: SUPERIOR },
]);

/** Each chapter's monsters at the level and shop gear a player has there (the last ones are its bosses). */
const CHAPTERS: { name: string; level: number; gear: Loadout; potion: string; monsters: string[] }[] = [
  { name: 'Ch1', level: 5, gear: SHOP, potion: 'health_potion', monsters: ['mossling', 'thornback_boar', 'ash_imp', 'barkshell_beetle', 'bramble_bandit', 'thornheart'] },
  { name: 'Ch2', level: 10, gear: SHOP2, potion: GREATER, monsters: ['bog_lurker', 'mire_toad', 'spark_wisp', 'stormscale_drakeling', 'sunken_revenant', 'volt_eel', 'bogmother', 'stormcoil'] },
  { name: 'Ch3', level: 15, gear: SHOP3, potion: SUPERIOR, monsters: ['crag_ram', 'drift_wolf', 'ember_salamander', 'glacier_golem', 'gust_sprite', 'rime_acolyte', 'vent_wyrmling', 'old_snowmaw', 'frostbinder'] },
];

/**
 * Fights with a custom hero; `uses` counts skill uses by id, `fed.n` the hits of skill `fed.id` a status payoff fired on,
 * `on` the hero's landed hits (`all`) and those that landed while the enemy carried `on.status` (`on`), and the MP the
 * Momentum perk gave back (`mp`, counted when it is set).
 */
function fights(
  make: () => Player,
  monster: MonsterDef,
  potions: number,
  potion: string,
  rng: Rng,
  runs: number,
  uses?: Map<string, number>,
  carried?: Map<string, number>,
  fed?: { id: string; n: number },
  on?: { status: string; on: number; all: number; mp?: number },
  keep?: { status: string; setup: string },
): Result {
  const res: Result = { wins: 0, turns: 0, hpLeft: 0, potions: 0 };
  for (let i = 0; i < runs; i++) {
    const p = make();
    const extra = HERO_PERKS.filter((id) => p.classDef.perks.some((pair) => pair.options.includes(id)));
    if (extra.length) {
      p.data.perks = [...new Set([...p.data.perks, ...extra])];
      p.restoreFull();
    }
    if (potions > 0) p.addItem(potion, potions);
    for (const id of p.data.loadout) carried?.set(id, (carried.get(id) ?? 0) + 1);
    const b = new Battle(p, monster, rng);
    if (on) {
      // The status as it stands before the action: the action's statuses land after its hits.
      const count = (run: () => BattleEvent[]): BattleEvent[] => {
        const has = b.statuses('enemy').some((s) => s.def.id === on.status);
        const events = run();
        const hits = events.filter((e) => e.kind === 'hit' && e.source === 'player' && !e.absorbed).length;
        on.all += hits;
        if (has) on.on += hits;
        // A perk's or a worn piece's COMBO MP only (a staff's Attack MP is the weapon's, not theirs).
        if (on.mp !== undefined) for (const e of events) if (e.kind === 'boon' && e.boon === 'comboMp') on.mp += e.mp;
        return events;
      };
      const attack = b.attack.bind(b);
      const skill = b.useSkill.bind(b);
      b.attack = () => count(attack);
      b.useSkill = (id: string) => count(() => skill(id));
    }
    if (uses || fed) {
      const use = b.useSkill.bind(b);
      b.useSkill = (id: string) => {
        uses?.set(id, (uses.get(id) ?? 0) + 1);
        const events = use(id);
        if (fed) fed.n += events.filter((e) => e.kind === 'hit' && e.payoff && e.moveId === fed.id).length;
        return events;
      };
    }
    let turns = 0;
    while (!b.isOver && turns < 60) {
      act(b, false, keep);
      turns++;
    }
    if (b.state === 'victory') {
      res.wins++;
      res.hpLeft += p.hp / p.maxHp;
    }
    res.turns += turns;
  }
  return res;
}

/**
 * Skill use per class with books: how often each known skill is carried (the bot carries the heal and the best
 * damage skills per monster) and used, over every chapter's monsters. Never carried = dead (or only a utility skill the
 * bot doesn't use: Wards, Play Dead, Meditate, buffs); carried everywhere = maybe too strong.
 */
function skillUseReport(): void {
  if (MONSTER_FILTER || (ONLY && !'variety skill use'.includes(ONLY))) return;
  const rng = seeded(4242);
  const runs = Math.max(40, Math.round(RUNS / 8));
  console.log(`\nSkill use with books (${runs} fights per monster, chapters 1-3 at their shop gear): carried % of fights, uses per fight`);
  for (const classId of ['warrior', 'mage', 'rogue'] as ClassId[]) {
    const uses = new Map<string, number>();
    const carried = new Map<string, number>();
    let total = 0;
    const known = new Set<string>();
    for (const ch of CHAPTERS) {
      for (const id of ch.monsters) {
        const m = db.monster(id);
        const make = () => {
          const p = makePlayer(classId, ch.level, ch.gear, 0, ch.potion, m);
          p.knownSkills.forEach((s) => known.add(s.id));
          return p;
        };
        fights(make, m, 1, ch.potion, rng, runs, uses, carried);
        total += runs;
      }
    }
    const rows = [...known].map((id) => ({ id, c: (carried.get(id) ?? 0) / total, u: (uses.get(id) ?? 0) / total }));
    rows.sort((a, b) => b.c - a.c);
    const flag = (r: { c: number }) => (r.c === 0 ? ' never' : r.c > 0.9 ? ' always' : '');
    console.log(`  ${classId.padEnd(8)} ${rows.map((r) => `${r.id} ${Math.round(r.c * 100)}%/${r.u.toFixed(1)}${flag(r)}`).join(', ')}`);
  }
}

/**
 * Element families against each chapter: the hero knows its level skills plus one element's family skill (carried
 * with the heal and the best others). Average win rate and turns over the chapter's monsters; "-" = no family skill.
 * One element on top in every chapter would mean it's best everywhere.
 */
function elementReport(): void {
  if (MONSTER_FILTER || (ONLY && !'variety element'.includes(ONLY))) return;
  const rng = seeded(4343);
  const runs = Math.max(40, Math.round(RUNS / 8));
  console.log(`\nElement families per chapter (${runs} fights per monster, 1 potion): avg win% / turns; best element marked *`);
  for (const classId of ['warrior', 'mage', 'rogue'] as ClassId[]) {
    const family = db.class(classId).family;
    const line: string[] = [];
    for (const ch of CHAPTERS) {
      const cells: { label: string; win: number; turns: number }[] = [];
      for (const element of [undefined, ...ELEMENTS]) {
        let win = 0;
        let turns = 0;
        for (const id of ch.monsters) {
          const m = db.monster(id);
          const make = () => {
            const p = makePlayer(classId, ch.level, ch.gear, 0, ch.potion, m, true);
            const skillId = element ? `${element}_${family}` : null;
            if (skillId && !p.knowsSkill(skillId)) p.data.learned.push(skillId);
            p.data.loadout = pickLoadout(p, m);
            if (skillId && !p.data.loadout.includes(skillId)) p.data.loadout[p.data.loadout.length - 1] = skillId;
            return p;
          };
          const r = fights(make, m, 1, ch.potion, rng, runs);
          win += r.wins / runs;
          turns += r.turns / runs;
        }
        cells.push({ label: element ?? '-', win: win / ch.monsters.length, turns: turns / ch.monsters.length });
      }
      const best = Math.max(...cells.slice(1).map((c) => c.win));
      line.push(`${ch.name}: ${cells.map((c) => `${c.label.slice(0, 3)} ${Math.round(c.win * 100)}/${c.turns.toFixed(1)}${c.label !== '-' && c.win === best ? '*' : ''}`).join(' ')}`);
    }
    console.log(`  ${classId}\n    ${line.join('\n    ')}`);
  }
}

/**
 * Status payoffs (`SkillDef.payoff`): a hero carrying a pair (the setup that puts the status on, the skill that pays
 * off on it) against the bot's usual skills, with the bonus at 0, half, as designed and half again. Each pair fights
 * its level band's ordinary monsters, then its bosses (`CHAPTERS`, Tough ones left out): ordinary fights are over in a
 * few turns, so a pair shows on the bosses. "usual" already holds the level-skill pairs at their designed bonus, so
 * for those read x0 against x1. Cells: mean win% / turns over those monsters; fed = payoff hits per fight at x1.
 */
const PAIRS: { cls: ClassId; setup: string; payoff: string; level: number; weapon?: string }[] = [
  { cls: 'warrior', setup: 'sunder', payoff: 'skull_splitter', level: 8 },
  { cls: 'warrior', setup: 'sunder', payoff: 'bloodlust', level: 10 },
  { cls: 'warrior', setup: 'earthshaker', payoff: 'titans_wrath', level: 20 },
  { cls: 'mage', setup: 'frost_lance', payoff: 'spark_chain', level: 8 },
  { cls: 'mage', setup: 'frost_lance', payoff: 'meteor', level: 8 },
  { cls: 'mage', setup: 'shadow_hex', payoff: 'sunburst', level: 8 },
  { cls: 'rogue', setup: 'gas_shot', payoff: 'twin_cut', level: 4 },
  { cls: 'rogue', setup: 'hemorrhage', payoff: 'fan_of_knives', level: 12 },
  { cls: 'rogue', setup: 'expose_weakness', payoff: 'assassinate', level: 5 },
];

function payoffPairsReport(): void {
  if (MONSTER_FILTER || (ONLY && !'payoff pairs'.includes(ONLY))) return;
  for (const bosses of [false, true]) payoffPairsTable(bosses);
}

function payoffPairsTable(bosses: boolean): void {
  console.log(`\nPayoff pairs, ${bosses ? 'bosses (3 potions)' : 'ordinary monsters (1 potion)'}, ${RUNS} fights per monster: win% / turns`);
  console.log(`${'setup -> payoff'.padEnd(38)} lv | ${['usual', 'pair x0', 'pair x0.5', 'pair x1', 'pair x1.5'].map((c) => c.padEnd(12)).join(' | ')} | fed`);
  for (const pair of PAIRS) {
    const ch = CHAPTERS[pair.level <= 5 ? 0 : pair.level <= 10 ? 1 : 2];
    const gear: Loadout = pair.weapon ? { ...ch.gear, weapon: { ...ch.gear.weapon, [pair.cls]: pair.weapon } } : ch.gear;
    const monsters = ch.monsters.map((id) => db.monster(id)).filter((m) => !m.tough && !!m.boss === bosses);
    const def = db.skill(pair.payoff).payoff!;
    const bonus = def.bonus;
    const carry = pair.weapon ? [pair.payoff] : [pair.setup, pair.payoff];
    let fedPerFight = 0;
    const cell = (forced: boolean, scale: number): string => {
      const rng = seeded(5150);
      const fed = { id: pair.payoff, n: 0 };
      let win = 0;
      let turns = 0;
      def.bonus = bonus * scale;
      try {
        for (const m of monsters) {
          const make = () => {
            const p = makePlayer(pair.cls, pair.level, gear, 0, ch.potion, m);
            if (!forced) return p;
            for (const id of carry) if (!p.knowsSkill(id)) p.data.learned.push(id);
            const heal = p.data.loadout.filter((id) => db.skill(id).kind === 'heal');
            p.data.loadout = [...heal, ...carry, ...p.data.loadout.filter((id) => !heal.includes(id) && !carry.includes(id))].slice(0, BALANCE.skillSlots);
            return p;
          };
          const r = fights(make, m, m.boss ? 3 : 1, ch.potion, rng, RUNS, undefined, undefined, fed);
          win += r.wins / RUNS;
          turns += r.turns / RUNS;
        }
      } finally {
        def.bonus = bonus;
      }
      if (forced && scale === 1) fedPerFight = fed.n / (RUNS * monsters.length);
      return `${pct(win / monsters.length)} / ${(turns / monsters.length).toFixed(1).padStart(4)}`;
    };
    const cells = [cell(false, 1), cell(true, 0), cell(true, 0.5), cell(true, 1), cell(true, 1.5)];
    console.log(`${`${pair.cls} ${pair.setup} -> ${pair.payoff}`.padEnd(38)} ${String(pair.level).padStart(2)} | ${cells.map((c) => c.padEnd(12)).join(' | ')} | ${fedPerFight.toFixed(2)}`);
  }
}

/**
 * Status rings (`AccessoryDef.payoff`): for each ring, each class with a skill that puts its status on (a skill that
 * class knows at Ch2's level, books as `makePlayer` learns them). Columns (win% / turns): (a) the usual build and bot
 * with two of the class's tier-2 stat ring (the sim's heroes wear no rings elsewhere); (s) the setup skill carried, two
 * stat rings, played with the keep-it-up rule (`act`'s `keep`: put the status back on whenever it is off); (c) (s) with
 * one status ring in place of one stat ring; (d) (s) with two status rings. The rule looks at no ring, so (s), (c) and
 * (d) play the same turns on the same dice until a fight ends sooner: the ring's own worth is (c) or (d) against (s),
 * the whole build's is (c) or (d) against (a). "on" = the share of the hero's landed hits that landed while the status
 * was on, in (c). Bosses are fought at the level and gear of the standard boss rows (the books rows).
 */
const STAT_RING: Record<ClassId, string> = { warrior: 'silver_band', mage: 'tidepearl_ring', rogue: 'eelskin_ring' };

interface RingRow {
  cls: ClassId;
  ring: string;
  status: string;
  setup: string;
}

/** One monster of a Status rings table, with the hero's level and gear for it. */
interface RingFoe {
  m: MonsterDef;
  level: number;
  gear: Loadout;
}

function ringRows(level: number): RingRow[] {
  const rings = EQUIPMENT.filter((i): i is AccessoryDef => i.type === 'accessory' && !!i.payoff);
  const rows: RingRow[] = [];
  for (const ring of rings) {
    const status = ring.payoff!.status;
    for (const cls of ['warrior', 'mage', 'rogue'] as ClassId[]) {
      const p = Player.createNew('Sim', cls);
      while (p.level < level) p.addXp(xpToNext(p.level));
      learnLevelSkills(p);
      learnBooks(p, level);
      for (const s of p.knownSkills) if (s.applies?.some((a) => !a.self && a.status === status)) rows.push({ cls, ring: ring.id, status, setup: s.id });
    }
  }
  return rows;
}

function statusRingsReport(): void {
  if (MONSTER_FILTER || (ONLY && !'status rings'.includes(ONLY))) return;
  const [ch2, ch3] = [CHAPTERS[1], CHAPTERS[2]];
  const rows = ringRows(ch2.level);
  console.log(`\nStatus rings: ${rows.map((r) => `${r.ring} ${r.cls} ${r.setup}`).join(', ')}`);
  // The standard boss rows' level and gear (the books rows).
  const boss = (id: string, level: number, gear: Loadout): RingFoe => ({ m: db.monster(id), level, gear });
  const ordinary = ch2.monsters.map((id) => db.monster(id)).filter((m) => !m.tough && !m.boss).map((m) => ({ m, level: ch2.level, gear: ch2.gear }));
  statusRingsTable('Ch2 bosses, 3 potions', rows, [boss('bogmother', 8, SHOP2), boss('stormcoil', 10, SHOP2)], ch2.potion, 3);
  statusRingsTable('Ch3 bosses, tier-2 rings, 3 potions', rows, [boss('old_snowmaw', 13, SHOP3), boss('frostbinder', 15, SHOP3)], ch3.potion, 3);
  statusRingsTable('Ch2 ordinary monsters, 1 potion', rows, ordinary, ch2.potion, 1);
}

function statusRingsTable(title: string, rows: RingRow[], foes: RingFoe[], potion: string, potions: number): void {
  const who = foes.map((f) => `${f.m.id} L${f.level} ${f.gear.label}`).join(', ');
  console.log(`\nStatus rings, ${title}, ${RUNS} fights per monster (${who}): win% / turns`);
  console.log(`${'ring  class  setup'.padEnd(44)} | ${['(a) usual', '(s) setup', '(c) 1 ring', '(d) 2 rings'].map((c) => c.padEnd(12)).join(' | ')} |  on`);
  for (const row of rows) {
    const stat = STAT_RING[row.cls];
    const keep = { status: row.status, setup: row.setup };
    let onShare = 0;
    const cell = (rings: string[], setup: boolean, measure = false): string => {
      const rng = seeded(7300);
      const tally = { status: row.status, on: 0, all: 0 };
      let win = 0;
      let turns = 0;
      for (const f of foes) {
        const armor = f.gear.armor[row.cls]!;
        const gear: Loadout = { ...f.gear, kit: { warrior: [], mage: [], rogue: [], [row.cls]: [...KITS[armor], ...rings] } };
        const make = () => {
          const p = makePlayer(row.cls, f.level, gear, 0, potion, f.m);
          if (!setup) return p;
          if (!p.knowsSkill(row.setup)) p.data.learned.push(row.setup);
          const heal = p.data.loadout.filter((id) => db.skill(id).kind === 'heal');
          p.data.loadout = [...heal, row.setup, ...p.data.loadout.filter((id) => !heal.includes(id) && id !== row.setup)].slice(0, BALANCE.skillSlots);
          return p;
        };
        const r = fights(make, f.m, potions, potion, rng, RUNS, undefined, undefined, undefined, measure ? tally : undefined, setup ? keep : undefined);
        win += r.wins / RUNS;
        turns += r.turns / RUNS;
      }
      if (measure) onShare = tally.all ? tally.on / tally.all : 0;
      return `${pct(win / foes.length)} / ${(turns / foes.length).toFixed(1).padStart(4)}`;
    };
    const cells = [cell([stat, stat], false), cell([stat, stat], true), cell([stat, row.ring], true, true), cell([row.ring, row.ring], true)];
    console.log(`${`${row.ring} ${row.cls} ${row.setup}`.padEnd(44)} | ${cells.map((c) => c.padEnd(12)).join(' | ')} | ${pct(onShare)}`);
  }
}

payoffPairsReport();
statusRingsReport();
skillUseReport();
elementReport();

/**
 * `npm run sim -- 400 baseline`: every monster against a reference hero of its own level in the region's shop gear at
 * 0% (docs/BALANCE_SPEC.md, step 1). Per class: hits to kill (the hero's turns to win) and turns to die (max HP over
 * the damage taken per turn, no potions); "ref" is the mean of the three classes, "gap" the slowest class over the fastest.
 */
function baselineReport(): void {
  if (ONLY !== 'baseline') return;
  const classes: ClassId[] = ['warrior', 'mage', 'rogue'];
  const gearFor = (level: number): Loadout => (level <= 2 ? STARTER : level <= 5 ? SHOP : level <= 9 ? SHOP2 : SHOP3);
  const tier = (armor: number): string => (armor <= 6 ? 'L' : armor <= 14 ? 'M' : 'H');
  console.log('\nBaseline: a hero of the monster\'s level, shop gear at 0%, smart AI, no potions');
  console.log(`${'monster'.padEnd(22)} lv kind  def   | hits to kill W / M / R   ref  gap | turns to die W / M / R   ref | win W/M/R | flags`);
  const rng = seeded(4321);
  const byKind: Record<string, { htk: number[]; ttd: number[] }> = {};
  for (const m of MONSTERS) {
    if (m.id === 'lucky_impling' || m.id === 'mimic') continue;
    const htk: number[] = [];
    const ttd: number[] = [];
    const win: number[] = [];
    for (const c of classes) {
      let turns = 0;
      let wins = 0;
      let lost = 0;
      let enemyTurns = 0;
      for (let i = 0; i < RUNS; i++) {
        const p = makePlayer(c, m.level, gearFor(m.level), 0, 'health_potion', m);
        const b = new Battle(p, m, rng);
        let t = 0;
        let hpBefore = p.hp;
        while (!b.isOver && t < 60) {
          act(b);
          t++;
          // Only what was lost counts (a heal in between would hide damage).
          if (p.hp < hpBefore) lost += hpBefore - p.hp;
          hpBefore = p.hp;
        }
        enemyTurns += t;
        if (b.state === 'victory') {
          wins++;
          turns += t;
        }
      }
      const maxHp = makePlayer(c, m.level, gearFor(m.level), 0, 'health_potion', m).maxHp;
      htk.push(wins ? turns / wins : 99);
      ttd.push(lost > 0 ? maxHp / (lost / enemyTurns) : 99);
      win.push(wins / RUNS);
    }
    const mean = (a: number[]) => a.reduce((x, y) => x + y, 0) / a.length;
    const ref = mean(htk);
    const gap = Math.max(...htk) / Math.min(...htk);
    const refDie = mean(ttd);
    const kind = m.boss ? 'boss' : m.tough ? 'tough' : 'norm';
    const d = m.defense;
    const resists = Object.values(m.resists ?? {});
    const flags = [
      !m.boss && ref > 6 ? 'slow kill' : '',
      !m.boss && ref < 2 ? 'dies at once' : '',
      gap >= 1.5 ? 'class gap' : '',
      refDie < 5 ? 'deadly' : '',
      resists.some((r) => r >= 100) ? 'immune' : resists.some((r) => r >= 75) ? 'resist 75+' : '',
      Math.min(...win) < 0.8 && !m.boss ? 'a class under 80%' : '',
    ].filter(Boolean);
    (byKind[kind] ??= { htk: [], ttd: [] }).htk.push(ref);
    byKind[kind].ttd.push(Math.min(refDie, 60));
    const f = (n: number) => (n >= 99 ? '  -' : n.toFixed(1)).padStart(5);
    console.log(
      `${m.id.padEnd(22)} ${String(m.level).padStart(2)} ${kind.padEnd(5)} ${tier(d.melee)}${tier(d.pierce)}${tier(d.magic)}   | ${htk.map(f).join(' ')}  ${f(ref)} ${gap.toFixed(2).padStart(5)} | ` +
        `${ttd.map(f).join(' ')}  ${f(refDie)} | ${win.map((w) => String(Math.round(w * 100)).padStart(3)).join(' ')} | ${flags.join(', ')}`,
    );
  }
  const median = (a: number[]) => [...a].sort((x, y) => x - y)[Math.floor(a.length / 2)];
  console.log('\nMedians by kind (what a fitted table would start from):');
  for (const [kind, v] of Object.entries(byKind)) console.log(`  ${kind.padEnd(5)} hits to kill ${median(v.htk).toFixed(1)}, turns to die ${median(v.ttd).toFixed(1)} (${v.htk.length} monsters)`);
}

baselineReport();

/**
 * Level-up perks (src/data/perks.ts): for each class and each of its three pairs, the pair's first option (a) and second
 * (b) against no perk (n), the hero carrying only that one perk (picked outright, whatever its level). Foes: the story
 * bosses whose standard-row hero level (the "Story bosses" table) is at least the pair's level, one row each, and the
 * ordinary monsters (no Tough, no boss) of every chapter whose row level (`CHAPTERS`) is at least the pair's, one
 * averaged row per chapter. All three columns of a row play the same: the standard bot, but when either option is tied to
 * a status (payoff, apply chance, turns, damage over time, Momentum) the class's keep-it-up rule for that status, with
 * the class's level skill that puts it on carried. Momentum needs the class's level skill with a payoff too, which the
 * bot only carries when it picks it for the fight (the Rogue's Twin Cut almost never: Momentum reads 0): with
 * `SIM_PERKS_PAYOFF=1` that skill is carried in every column of a Momentum pair and the "All three" block. `extra`: the
 * share of the hero's hits that landed with the status on, per tied option; Momentum: MP given back per fight.
 * "All three" at the level-12 rows: none / the three first options / the three second options.
 */
const PERK_PAYOFF = !!process.env.SIM_PERKS_PAYOFF;
const PERK_CLASS: Record<ClassId, { status: string; setup: string; payoff: string }> = {
  warrior: { status: 'expose', setup: 'sunder', payoff: 'skull_splitter' },
  mage: { status: 'chill', setup: 'frost_lance', payoff: 'spark_chain' },
  rogue: { status: 'poison', setup: 'gas_shot', payoff: 'twin_cut' },
};

/** The story bosses at their standard rows (the "Story bosses" table, with books). */
const PERK_BOSSES: { id: string; level: number; gear: Loadout; potion: string }[] = [
  { id: 'thornheart', level: 5, gear: SHOP, potion: 'health_potion' },
  { id: 'bogmother', level: 8, gear: SHOP2, potion: GREATER },
  { id: 'stormcoil', level: 10, gear: SHOP2, potion: GREATER },
  { id: 'old_snowmaw', level: 13, gear: SHOP3, potion: SUPERIOR },
  { id: 'frostbinder', level: 15, gear: SHOP3, potion: SUPERIOR },
];

interface PerkFoe {
  label: string;
  monsters: MonsterDef[];
  level: number;
  gear: Loadout;
  potion: string;
  potions: number;
}

function perkFoes(minLevel: number): PerkFoe[] {
  const bosses = PERK_BOSSES.filter((b) => b.level >= minLevel).map((b) => ({ label: b.id, monsters: [db.monster(b.id)], level: b.level, gear: b.gear, potion: b.potion, potions: 3 }));
  const chapters = CHAPTERS.filter((ch) => ch.level >= minLevel).map((ch) => {
    const monsters = ch.monsters.map((id) => db.monster(id)).filter((m) => !m.tough && !m.boss);
    return { label: `${ch.name} ordinary x${monsters.length}`, monsters, level: ch.level, gear: ch.gear, potion: ch.potion, potions: 1 };
  });
  return [...bosses, ...chapters];
}

/** A perk's boon has a status (or damage over time, or Momentum): the keep-it-up rule goes with it. */
function perkTied(id: string): boolean {
  const k = db.perk(id).boon.kind;
  return k === 'payoff' || k === 'applyChance' || k === 'statusTurns' || k === 'dot' || k === 'comboMp';
}

function perksReport(): void {
  if (MONSTER_FILTER || (ONLY && !'perks'.includes(ONLY))) return;
  console.log(`\nPerks (src/data/perks.ts), ${RUNS} fights per monster: win% / turns. The hero carries only the perk(s) named; (n) none.`);
  console.log('Bosses at their standard-row level and gear with 3 potions; ordinary monsters per chapter row with 1 potion, averaged. Tied pairs: the keep-it-up rule on all three columns.');
  for (const cls of ['warrior', 'mage', 'rogue'] as ClassId[]) {
    const keep = PERK_CLASS[cls];
    for (const pair of db.class(cls).perks) {
      const [a, b] = pair.options;
      const tied = perkTied(a) || perkTied(b);
      for (const id of pair.options) {
        const boon = db.perk(id).boon;
        if ('status' in boon && boon.status !== keep.status) throw new Error(`Perks table: ${id} wants ${boon.status}, the ${cls} keeps ${keep.status}`);
      }
      const momentum = pair.options.some((id) => db.perk(id).boon.kind === 'comboMp');
      const play = tied ? `keep ${keep.status} up with ${keep.setup}${momentum && PERK_PAYOFF ? ` (${keep.payoff} carried too)` : ''}` : 'standard bot';
      console.log(`\n${cls} L${pair.level}: (a) ${a}  (b) ${b}  [${play}]`);
      console.log(`${'foe'.padEnd(28)} lv gear  | ${['(n) none', '(a)', '(b)'].map((c) => c.padEnd(12)).join(' | ')} | extra: ${[tied ? `${keep.status} on the hits` : '', momentum ? 'MP given back per fight' : ''].filter(Boolean).join(', ')}`);
      for (const foe of perkFoes(pair.level)) {
        const cells = [undefined, [a], [b]].map((perks) => perkCell(cls, foe, perks, tied ? { ...keep, carryPayoff: momentum && PERK_PAYOFF } : undefined));
        const extra = [a, b]
          .map((id, i) => {
            const c = cells[i + 1];
            const kind = db.perk(id).boon.kind;
            return kind === 'comboMp' ? `${'ab'[i]} mp ${c.mp.toFixed(2)}` : perkTied(id) ? `${'ab'[i]} on ${pct(c.share).trim()}` : '';
          })
          .filter(Boolean)
          .join('  ');
        console.log(`${foe.label.padEnd(28)} ${String(foe.level).padStart(2)} ${foe.gear.label.padEnd(5)} | ${cells.map((c) => c.text.padEnd(12)).join(' | ')} | ${extra}`);
      }
    }
    // All three at once, at the level-12 rows.
    const last = db.class(cls).perks[2];
    const firsts = db.class(cls).perks.map((p) => p.options[0]);
    const seconds = db.class(cls).perks.map((p) => p.options[1]);
    console.log(`\n${cls} all three: (a) ${firsts.join(' + ')}  (b) ${seconds.join(' + ')}  [keep ${keep.status} up with ${keep.setup}${PERK_PAYOFF ? `, ${keep.payoff} carried too` : ''}]`);
    console.log(`${'foe'.padEnd(28)} lv gear  | ${['(n) none', '(a)', '(b)'].map((c) => c.padEnd(12)).join(' | ')} | extra`);
    for (const foe of perkFoes(last.level)) {
      const cells = [undefined, firsts, seconds].map((perks) => perkCell(cls, foe, perks, { ...keep, carryPayoff: PERK_PAYOFF }));
      const extra = [firsts, seconds]
        .map((ids, i) => `${'ab'[i]} on ${pct(cells[i + 1].share).trim()}${ids.some((id) => db.perk(id).boon.kind === 'comboMp') ? ` mp ${cells[i + 1].mp.toFixed(2)}` : ''}`)
        .join('  ');
      console.log(`${foe.label.padEnd(28)} ${String(foe.level).padStart(2)} ${foe.gear.label.padEnd(5)} | ${cells.map((c) => c.text.padEnd(12)).join(' | ')} | ${extra}`);
    }
  }
}

/** One cell of the Perks table: the hero carrying `perks` (none = no perk) against a foe's monsters. */
function perkCell(
  cls: ClassId,
  foe: PerkFoe,
  perks: string[] | undefined,
  keep?: { status: string; setup: string; payoff: string; carryPayoff: boolean },
): { text: string; share: number; mp: number } {
  const rng = seeded(7400);
  const tally = { status: keep?.status ?? '', on: 0, all: 0, mp: 0 };
  let win = 0;
  let turns = 0;
  for (const m of foe.monsters) {
    const make = () => {
      const p = makePlayer(cls, foe.level, foe.gear, 0, foe.potion, m);
      if (keep) {
        const carry = [keep.setup, ...(keep.carryPayoff ? [keep.payoff] : [])];
        for (const id of carry) if (!p.knowsSkill(id)) p.data.learned.push(id);
        const heal = p.data.loadout.filter((id) => db.skill(id).kind === 'heal');
        p.data.loadout = [...heal, ...carry, ...p.data.loadout.filter((id) => !heal.includes(id) && !carry.includes(id))].slice(0, BALANCE.skillSlots);
      }
      if (perks) {
        p.data.perks = [...perks];
        p.restoreFull();
      }
      return p;
    };
    const r = fights(make, m, foe.potions, foe.potion, rng, RUNS, undefined, undefined, undefined, keep ? tally : undefined, keep ? { status: keep.status, setup: keep.setup } : undefined);
    win += r.wins / RUNS;
    turns += r.turns / RUNS;
  }
  const n = foe.monsters.length;
  return { text: `${pct(win / n)} / ${(turns / n).toFixed(1).padStart(4)}`, share: tally.all ? tally.on / tally.all : 0, mp: tally.mp / (RUNS * n) };
}

perksReport();

/**
 * Named finds (`AccessoryDef.boons`, src/data/equipment.ts): for each piece and each class, the standard rows' hero wearing
 * the piece in place of the standard ring (second ring) or necklace of its slot, (a), against the same hero with the
 * standard piece, (n): two stat rings and the tier's necklace, 0% rolls, the piece at Power 0. Both columns play the same
 * bot and the same dice; a piece tied to a status gets the class's keep-it-up rule (as the Perks table does): damage over
 * time -> the class's level skill that puts one on (the Rogue's Gas Shot; the Warrior and the Mage have none: the standard
 * bot), turns of every status -> the class's status, odds of every status -> a skill the class could know at that level
 * (level skills, then books) whose status has a chance below 1 (named in the class line), Echo Pendant -> the class's status with its payoff skill carried too (it needs a COMBO to fire). Against the
 * chapter the piece comes from and the next one (a tier-3 piece has no next one): each boss of the chapter one row (the
 * standard boss rows' level and gear, 3 potions), its ordinary monsters one averaged row (1 potion). "on" = the share of
 * the hero's hits that landed with the status on, in (a); "mp" = Echo's MP given back per fight.
 */
const NAMED_FINDS = ['thornbite_charm', 'blightthorn_ring', 'leech_pearl', 'stormcallers_loop', 'ventglass_pendant', 'echo_pendant'];
/** The standard rows' jewelry by tier: the class's stat ring (two worn) and the necklace. */
const STAT_RING_TIER: Record<number, Record<ClassId, string>> = {
  1: { warrior: 'copper_band', mage: 'moonstone_ring', rogue: 'fox_ring' },
  2: { warrior: 'silver_band', mage: 'tidepearl_ring', rogue: 'eelskin_ring' },
  3: { warrior: 'gold_band', mage: 'rimeglass_ring', rogue: 'wolfclaw_ring' },
};
const NECKLACE_TIER: Record<number, string> = { 1: 'oak_pendant', 2: 'stormglass_amulet', 3: 'hearthstone_pendant' };

/** The keep-it-up rule a named find's class cell plays with (none: the standard bot). */
function findKeep(id: string, cls: ClassId, level: number): { status: string; setup: string; payoff?: string } | undefined {
  const boon = db.item(id).boons![0];
  if (boon.kind === 'statusTurns' || boon.kind === 'comboMp') {
    const { status, setup, payoff } = PERK_CLASS[cls];
    return { status, setup, ...(boon.kind === 'comboMp' ? { payoff } : {}) };
  }
  if (boon.kind !== 'dot' && boon.kind !== 'applyChance') return undefined;
  // Damage over time: one of the class's level skills (a setup the class always has). Odds of every status: any skill the
  // hero could know at that level (level skills first, then the books `learnBooks` reads) whose status has a chance below 1,
  // a plain status before a stun or freeze (bosses shrug those off).
  const p = Player.createNew('Sim', cls);
  while (p.level < level) p.addXp(xpToNext(p.level));
  learnLevelSkills(p);
  learnBooks(p, level);
  const levelSkills = new Set(db.class(cls).skills.filter((s) => s.level <= level).map((s) => s.skillId));
  const chancy = (s: SkillDef) =>
    s.applies?.find((a) => !a.self && (boon.kind === 'dot' ? !!db.status(a.status).dot && (a.chance ?? 1) >= 0.5 : (a.chance ?? 1) < 1));
  const found = p.knownSkills.filter((s) => (boon.kind === 'dot' ? levelSkills.has(s.id) : true) && chancy(s));
  const pick = found.find((s) => !db.status(chancy(s)!.status).stun && !db.status(chancy(s)!.status).freeze) ?? found[0];
  return pick ? { status: chancy(pick)!.status, setup: pick.id } : undefined;
}

function namedFoes(chapter: number): PerkFoe[] {
  const ch = CHAPTERS[chapter];
  const bosses = PERK_BOSSES.filter((b) => ch.monsters.includes(b.id)).map((b) => ({ label: b.id, monsters: [db.monster(b.id)], level: b.level, gear: b.gear, potion: b.potion, potions: 3 }));
  const monsters = ch.monsters.map((id) => db.monster(id)).filter((m) => !m.tough && !m.boss);
  return [...bosses, { label: `${ch.name} ordinary x${monsters.length}`, monsters, level: ch.level, gear: ch.gear, potion: ch.potion, potions: 1 }];
}

/** One cell of the Named finds table: the hero in `worn` jewelry (after the kit) against a foe's monsters. */
function findCell(cls: ClassId, foe: PerkFoe, worn: string[], keep?: { status: string; setup: string; payoff?: string }, countMp = false): { text: string; share: number; mp: number } {
  const rng = seeded(7500);
  const tally = { status: keep?.status ?? '', on: 0, all: 0, mp: 0 };
  let win = 0;
  let turns = 0;
  for (const m of foe.monsters) {
    const armor = foe.gear.armor[cls]!;
    const gear: Loadout = { ...foe.gear, kit: { warrior: [], mage: [], rogue: [], [cls]: [...KITS[armor], ...worn] } };
    const make = () => {
      const p = makePlayer(cls, foe.level, gear, 0, foe.potion, m);
      if (keep) {
        const carry = [keep.setup, ...(keep.payoff ? [keep.payoff] : [])];
        for (const id of carry) if (!p.knowsSkill(id)) p.data.learned.push(id);
        const heal = p.data.loadout.filter((id) => db.skill(id).kind === 'heal');
        p.data.loadout = [...heal, ...carry, ...p.data.loadout.filter((id) => !heal.includes(id) && !carry.includes(id))].slice(0, BALANCE.skillSlots);
      }
      return p;
    };
    const r = fights(make, m, foe.potions, foe.potion, rng, RUNS, undefined, undefined, undefined, keep || countMp ? tally : undefined, keep ? { status: keep.status, setup: keep.setup } : undefined);
    win += r.wins / RUNS;
    turns += r.turns / RUNS;
  }
  const n = foe.monsters.length;
  return { text: `${pct(win / n)} / ${(turns / n).toFixed(1).padStart(4)}`, share: tally.all ? tally.on / tally.all : 0, mp: tally.mp / (RUNS * n) };
}

function namedFindsReport(): void {
  if (MONSTER_FILTER || (ONLY && !'named finds'.includes(ONLY))) return;
  console.log(`\nNamed finds (src/data/equipment.ts), ${RUNS} fights per monster: win% / turns. (n) the standard piece, (a) the named piece at Power 0 in its place.`);
  console.log('The standard hero wears two stat rings and the tier necklace (the row\'s chapter): a ring piece replaces the second ring, a necklace piece the necklace. Bosses at their standard-row level and gear with 3 potions;');
  console.log('ordinary monsters per chapter row with 1 potion, averaged. Status-tied pieces: the keep-it-up rule on both columns; "-" = the standard bot (the class has no such skill).');
  for (const id of NAMED_FINDS) {
    const def = db.item(id) as AccessoryDef;
    const boon = def.boons![0];
    const chapters = [def.tier - 1, def.tier].filter((i) => i < CHAPTERS.length);
    console.log(`\n${def.name} (${def.slot}, tier ${def.tier}): ${boonLine(boon)}`);
    for (const cls of ['warrior', 'mage', 'rogue'] as ClassId[]) {
      const keep = findKeep(id, cls, CHAPTERS[chapters[chapters.length - 1]].level);
      console.log(`${cls}: ${keep ? `keep ${keep.status} up with ${keep.setup}${keep.payoff ? ` (${keep.payoff} carried too)` : ''}` : 'standard bot'}`);
      console.log(`${'foe'.padEnd(28)} lv gear  | ${['(n) standard', '(a) named'].map((c) => c.padEnd(12)).join(' | ')} | extra`);
      for (const chapter of chapters) {
        const tier = chapter + 1;
        const ring = STAT_RING_TIER[tier][cls];
        const standard = [ring, ring, NECKLACE_TIER[tier]];
        const named = def.slot === 'ring' ? [ring, id, NECKLACE_TIER[tier]] : [ring, ring, id];
        for (const foe of namedFoes(chapter)) {
          const n = findCell(cls, foe, standard, keep);
          const a = findCell(cls, foe, named, keep, boon.kind === 'comboMp');
          const extra = [keep ? `on ${pct(a.share).trim()}` : '-', boon.kind === 'comboMp' ? `mp ${a.mp.toFixed(2)}` : ''].filter(Boolean).join(' ');
          console.log(`${foe.label.padEnd(28)} ${String(foe.level).padStart(2)} ${foe.gear.label.padEnd(5)} | ${[n, a].map((c) => c.text.padEnd(12)).join(' | ')} | ${extra}`);
        }
      }
    }
  }
}

namedFindsReport();

// The potion rule (2026-12-07, `BALANCE.itemRest`): an item never ends the turn, then items rest N hero turns. Every boss
// with 0, 1, 3 and 5 potions at each rest in SIM_RESTS (default: the game's own, e.g. SIM_RESTS=2,3,4,5,6 to choose
// it). 2000 fights per cell. The bots drink by `drinkPotion`. The rule before (the fight's first item free, every later
// one ending the turn) and how the rest was picked: art/tests/potion/sim_table.txt in the unity-port worktree.
const POTION_RESTS = (process.env.SIM_RESTS ?? String(BALANCE.itemRest)).split(',').map(Number);
const POTION_RUNS = Number(process.env.SIM_POTION_RUNS ?? 2000);
const POTION_BOSSES: Omit<Row, 'potions'>[] = [
  { monster: 'millstone_crab', level: 1, gear: STARTER },
  { monster: 'dusk_wraith', level: 1, gear: STARTER },
  { monster: 'hedge_troll', level: 1, gear: STARTER },
  // A Lv 4 hero on the Thornheart, as in the designer's own fight (mage Lv 4: 14 turns, 4 potions, 8 HP left).
  { monster: 'thornheart', level: 4, gear: SHOP },
  { monster: 'thornheart', level: 5, gear: SHOP },
  { monster: 'bogmother', level: 8, gear: SHOP2, potion: GREATER },
  { monster: 'stormcoil', level: 10, gear: SHOP2, potion: GREATER },
  { monster: 'old_snowmaw', level: 12, gear: SHOP3, potion: SUPERIOR },
  { monster: 'frostbinder', level: 14, gear: SHOP3, potion: SUPERIOR },
];
table(
  `Potion rule: each boss with 0, 1, 3, 5 potions; an item keeps the turn, then items rest rN turns (${POTION_RUNS} fights per cell)`,
  POTION_BOSSES.flatMap((boss) => [0, 1, 3, 5].flatMap((potions) => POTION_RESTS.map((rest) => ({ ...boss, potions, rest, runs: POTION_RUNS })))),
);

// Skills arrive as books, one at a time (save v23): a hero who reads none still has to win the early ordinary fights
// nearly always. Each class at levels 1-4 with ONLY its level 1 skill, against the ordinary (not Tough) monsters met at
// that level, and the gate guard (fought at level 1-2). No buff if a cell drops: report it.
table('Only the level 1 skill (no book read): ordinary monsters of levels 1-4 and the gate guards (full HP, 1 potion; guards 2)', [
  { monster: 'burrow_rat', level: 1, gear: STARTER, potions: 1, lv1Only: true },
  { monster: 'dew_slug', level: 1, gear: STARTER, potions: 1, lv1Only: true },
  { monster: 'hedge_pixie', level: 1, gear: STARTER, potions: 1, lv1Only: true },
  { monster: 'mossling', level: 1, gear: STARTER, potions: 1, lv1Only: true },
  { monster: 'millstone_crab', level: 1, gear: BARE, potions: 2, lv1Only: true },
  { monster: 'dusk_wraith', level: 1, gear: BARE, potions: 2, lv1Only: true },
  { monster: 'hedge_troll', level: 1, gear: BARE, potions: 2, lv1Only: true },
  { monster: 'hedge_troll', level: 2, gear: BARE, potions: 2, lv1Only: true },
  { monster: 'mossling', level: 2, gear: STARTER, potions: 1, lv1Only: true },
  { monster: 'thornback_boar', level: 2, gear: STARTER, potions: 1, lv1Only: true },
  { monster: 'thornback_boar', level: 3, gear: STARTER, potions: 1, lv1Only: true },
  { monster: 'bramble_bandit', level: 3, gear: STARTER, potions: 1, lv1Only: true },
  { monster: 'bramble_bandit', level: 3, gear: SHOP, potions: 1, lv1Only: true },
  { monster: 'thornback_boar', level: 4, gear: SHOP, potions: 1, lv1Only: true },
  { monster: 'bramble_bandit', level: 4, gear: STARTER, potions: 1, lv1Only: true },
  { monster: 'bramble_bandit', level: 4, gear: SHOP, potions: 1, lv1Only: true },
]);

// The weapon's kind on the plain Attack (`BALANCE.weaponAttack`, `attackRule` in src/game/Items.ts).
// 1. A dagger's strikes against a sword of the same tier: the same rogue holds each (the sword taken as a Pierce weapon,
//    so the same stat and the same defense count and only the weapon and the rule differ), the first Attack of a fresh
//    fight on a neutral dummy of the level's monster (no resists, huge HP), misses and crits counted. "1 hit": the same
//    dagger as one plain hit (the rule before). One dice stream per column, so the shares are compared on the same rolls.
// 2. A mage's casts per fight with the staff's or wand's MP back (2 MP) against none, in long fights at Lv 1, 5 and 10.
function weaponAttackReport(): void {
  if (MONSTER_FILTER || (ONLY && !'weapon attack'.includes(ONLY))) return;
  const ATTACKS = Math.max(4000, RUNS * 20);
  const shares = (process.env.SIM_DAGGER_SHARES ?? '0.48,0.5,0.55').split(',').map(Number);
  const saved = { ...BALANCE.weaponAttack.dagger, rodMp: BALANCE.weaponAttack.rodMp };
  const dummy = (id: string): MonsterDef => ({ ...db.monster(id), resists: {}, hp: 1e7 });
  const perAttack = (level: number, weaponId: string, monsterId: string, asSword: boolean): number => {
    const def = db.item(weaponId) as WeaponDef;
    const was = { damageType: def.damageType, kind: def.kind };
    if (asSword) Object.assign(def, { damageType: 'pierce', kind: 'sword' });
    const one: Loadout = { label: 'w', weapon: { warrior: weaponId, mage: weaponId, rogue: weaponId }, armor: { warrior: null, mage: null, rogue: null } };
    const m = dummy(monsterId);
    const p = makePlayer('rogue', level, one, 0, 'health_potion', m, true);
    const rng = seeded(2024);
    let total = 0;
    for (let i = 0; i < ATTACKS; i++) {
      p.restoreFull();
      const b = new Battle(p, m, rng);
      for (const e of b.attack()) if (e.kind === 'hit' && e.source === 'player' && e.moveId === 'attack' && !e.absorbed) total += e.damage;
    }
    Object.assign(def, was);
    return total / ATTACKS;
  };
  console.log(`\nWeapon attack 1: a dagger's Attack (${saved.strikes} strikes x share) against a sword of its tier, same rogue (sword as Pierce), ${ATTACKS} first Attacks on a neutral dummy; dmg per Attack, misses and crits in`);
  console.log(`${'pair'.padEnd(38)} lv | sword | dagger 1 hit  | ${shares.map((s) => `x${s}`.padEnd(14)).join(' | ')}`);
  const PAIRS: [string, string, number, string][] = [
    ['training_sword', 'rusty_dagger', 1, 'mossling'],
    ['training_sword', 'rusty_dagger', 3, 'thornback_boar'],
    ['iron_sword', 'hunting_knife', 3, 'thornback_boar'],
    ['iron_sword', 'hunting_knife', 5, 'bramble_bandit'],
    ['iron_sword', 'tusk_dagger', 5, 'bramble_bandit'],
    ['steel_broadsword', 'fenwatch_stiletto', 7, 'bog_lurker'],
    ['steel_broadsword', 'fenwatch_stiletto', 10, 'sunken_revenant'],
    ['tempered_longsword', 'ridgerunner_kris', 12, 'drift_wolf'],
    ['tempered_longsword', 'ridgerunner_kris', 15, 'crag_ram'],
  ];
  for (const [sword, dagger, level, monster] of PAIRS) {
    BALANCE.weaponAttack.dagger.strikes = saved.strikes;
    const s = perAttack(level, sword, monster, true);
    BALANCE.weaponAttack.dagger.strikes = 1;
    const one = perAttack(level, dagger, monster, false);
    BALANCE.weaponAttack.dagger.strikes = saved.strikes;
    const cells = shares.map((share) => {
      BALANCE.weaponAttack.dagger.share = share;
      const d = perAttack(level, dagger, monster, false);
      return `${d.toFixed(1).padStart(5)} ${pct(d / s)} ${(d / one - 1 >= 0 ? '+' : '') + Math.round((d / one - 1) * 100)}%`.padEnd(14);
    });
    BALANCE.weaponAttack.dagger.share = saved.share;
    console.log(`${`${sword} / ${dagger}`.padEnd(38)} ${String(level).padStart(2)} | ${s.toFixed(1).padStart(5)} | ${one.toFixed(1).padStart(5)} ${pct(one / s)} | ${cells.join(' | ')}`);
  }
  console.log('  (each share cell: dmg per Attack, against the sword, against the same dagger as one hit)');

  const RUNS_MP = Math.max(500, RUNS * 5);
  console.log(`\nWeapon attack 2: a mage's staff or wand gives ${saved.rodMp} MP back on a landed Attack: mp0 = none, mp${saved.rodMp} = the rule (${RUNS_MP} fights per cell, same dice)`);
  console.log(`${'monster'.padEnd(20)} lv gear     | arm  | win   turns casts attacks  MP back | cast share`);
  const MAGE_ROWS: Row[] = [
    { monster: 'hedge_troll', level: 1, gear: BARE, potions: 2 },
    { monster: 'millstone_crab', level: 1, gear: BARE, potions: 2 },
    { monster: 'mossling', level: 1, gear: STARTER, potions: 1 },
    { monster: 'thornback_boar', level: 3, gear: STARTER, potions: 1 },
    { monster: 'thornheart', level: 5, gear: SHOP, potions: 3 },
    { monster: 'bramble_bandit', level: 5, gear: SHOP, potions: 1 },
    { monster: 'bogmother', level: 8, gear: SHOP2, potions: 3, potion: GREATER },
    { monster: 'stormcoil', level: 10, gear: SHOP2, potions: 3, potion: GREATER },
    { monster: 'stormcoil', level: 10, gear: ENERGY2, potions: 3, potion: GREATER },
    { monster: 'sunken_revenant', level: 10, gear: SHOP2, potions: 1, potion: GREATER },
  ];
  for (const row of MAGE_ROWS) {
    for (const mp of [0, saved.rodMp]) {
      BALANCE.weaponAttack.rodMp = mp;
      const rng = seeded(9100);
      const m = db.monster(row.monster);
      let wins = 0, turns = 0, casts = 0, attacks = 0, back = 0;
      for (let i = 0; i < RUNS_MP; i++) {
        const p = makePlayer('mage', row.level, row.gear, row.potions, row.potion ?? 'health_potion', m);
        const b = new Battle(p, m, rng);
        const attack = b.attack.bind(b);
        const skill = b.useSkill.bind(b);
        b.attack = () => {
          attacks++;
          const events = attack();
          for (const e of events) if (e.kind === 'boon' && e.boon === 'weaponMp') back += e.mp;
          return events;
        };
        b.useSkill = (id: string) => {
          if (db.skill(id).kind === 'damage') casts++;
          return skill(id);
        };
        let t = 0;
        while (!b.isOver && t < 60) {
          act(b);
          t++;
        }
        if (b.state === 'victory') wins++;
        turns += t;
      }
      const n = RUNS_MP;
      const label = mp === 0 ? 'mp0 ' : `mp${mp} `;
      console.log(`${row.monster.padEnd(20)} ${String(row.level).padStart(2)} ${row.gear.label.padEnd(8)} | ${label} | ${pct(wins / n)} ${(turns / n).toFixed(1).padStart(5)} ${(casts / n).toFixed(2).padStart(5)} ${(attacks / n).toFixed(2).padStart(7)} ${(back / n).toFixed(1).padStart(8)} | ${pct(casts / Math.max(1, turns))}`);
    }
  }
  BALANCE.weaponAttack.rodMp = saved.rodMp;
  console.log('  (casts = damage skills used per fight; cast share = damage casts / turns)');
}
weaponAttackReport();
