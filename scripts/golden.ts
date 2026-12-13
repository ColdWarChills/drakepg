/**
 * Golden results for the Unity port's parity tests (docs/UNITY_PORT.md, step 3): seeded fights, loot and Guild
 * boards played by the TypeScript rules, written to JSON. The C# port must reproduce every line exactly
 * (unity/Assets/Tests/EditMode/ParityTests.cs). Run `npm run golden` after changing rules or data, then the tests.
 */
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname } from 'node:path';
import { db } from '../src/data/db';
import type { ClassId, MonsterDef } from '../src/data/types';
import { Battle, type BattleEvent } from '../src/game/Battle';
import { CLASSES } from '../src/data/classes';
import { CHAPTER_STARTS, applyChapterStart } from '../src/game/cheats';
import { makeElite } from '../src/game/Elites';
import { refreshBoard, takeHunt } from '../src/game/Guild';
import { makeHeroic } from '../src/game/Heroic';
import { grantFor } from '../src/game/Items';
import { rollLoot } from '../src/game/Loot';
import { makeImpling } from '../src/game/Lucky';
import { rollChestLoot } from '../src/game/Chests';
import { hone, reinforce } from '../src/game/Forge';
import { Player } from '../src/game/Player';
import { anchor, ANCHOR_STONE, canAnchor, rework, reworkPrice } from '../src/game/Rework';
import { seeded, type Rng } from '../src/game/rng';
import { buyFromVendor, clearFloor, floorMonster, lastFloor } from '../src/game/Tower';

const OUT = process.argv[2] ?? 'unity/Assets/Tests/EditMode/golden.json';
const SEEDS = 12;

function n(v: number): string {
  return String(v);
}

/** The same text as BattleEvent.ToString() in C#. */
export function eventText(e: BattleEvent): string {
  switch (e.kind) {
    case 'hit':
      return `hit ${e.source} ${e.moveId} ${n(e.damage)}${e.crit ? ' crit' : ''}${e.effect ? ` ${e.effect}` : ''}${e.absorbed ? ' absorbed' : ''}${e.shellLeft !== undefined ? ` shell${e.shellLeft}` : ''}${e.payoff ? ` payoff ${e.payoff}` : ''}${e.opener ? ' opener' : ''}`;
    case 'miss':
      return `miss ${e.source} ${e.moveId}`;
    case 'heal':
      return `heal ${e.source} ${e.moveId} ${n(e.hp)} ${n(e.mp)}`;
    case 'buff':
      return `buff ${e.source} ${e.moveId}`;
    case 'status':
      return `status ${e.target} ${e.status} ${e.turns}`;
    case 'immune':
      return `immune ${e.target} ${e.status}`;
    case 'tick':
      return `tick ${e.target} ${e.status} ${n(e.damage)} ${n(e.heal)}${e.effect ? ` ${e.effect}` : ''}`;
    case 'expire':
      return `expire ${e.target} ${e.status}`;
    case 'stunned':
      return `stunned ${e.side}`;
    case 'flee':
      return `flee ${e.success ? 'ok' : 'fail'}`;
    case 'defend':
      return `defend ${n(e.mp)}`;
    case 'swap':
      return `swap ${e.weapon}`;
    case 'windup':
      return `windup ${e.move}`;
    case 'rage':
      return `rage ${n(e.mp)}`;
    case 'boon':
      return `boon ${e.boon} ${n(e.mp)}`;
    case 'phase':
      return `phase ${e.element}`;
    case 'shell':
      return `shell ${e.left}`;
    case 'enrage':
      return `enrage ${n(e.bonus)}`;
    case 'escape':
      return 'escape';
    case 'defeated':
      return `defeated ${e.side}`;
  }
}

/** A plain policy both sides can follow: potion when low, Defend against a wind-up, best ready damage skill, else Attack. */
function act(b: Battle, turn: number): { action: string; events: BattleEvent[] } {
  const p = b.player;
  const potion = ['superior_health_potion', 'greater_health_potion', 'health_potion'].find((id) => b.canUseItem(id));
  if (p.hp < p.maxHp * 0.35 && potion) return { action: `item ${potion}`, events: b.useItem(potion) };
  if (b.charging) return { action: 'defend', events: b.defend() };
  if (turn % 7 === 6 && b.canFlee && !b.enemy.def.boss && b.enemy.def.lucky) return { action: 'flee', events: b.flee() };
  const skills = p.carriedSkills.filter((s) => b.canUseSkill(s.id));
  const heal = skills.find((s) => s.kind === 'heal');
  if (heal && p.hp < p.maxHp * 0.5) return { action: `skill ${heal.id}`, events: b.useSkill(heal.id) };
  const dmg = skills.filter((s) => s.kind !== 'heal');
  if (dmg.length && turn % 3 !== 2) {
    const s = dmg[turn % dmg.length];
    return { action: `skill ${s.id}`, events: b.useSkill(s.id) };
  }
  return { action: 'attack', events: b.attack() };
}

function heroFor(cls: ClassId, chapter: number): Player {
  const p = Player.createNew('Golden', cls);
  const start = CHAPTER_STARTS.find((s) => s.chapter === chapter)!;
  if (chapter > 1) applyChapterStart(p, start);
  // Every system open, so Sigils, materials and Elites drop the way they do late in the game.
  for (const f of ['materials', 'sigils', 'sigils_dusk', 'sigils_eclipse', 'elites', 'chests']) {
    const { unlockedBy: unlock, unlockedByVisit: rooms } = db.feature(f);
    if (unlock && !p.data.quests[unlock]) p.data.quests[unlock] = { status: 'done', count: 0 };
    if (rooms?.length && !p.data.visited.includes(rooms[0])) p.data.visited.push(rooms[0]);
  }
  return p;
}

interface FightCase {
  name: string;
  cls: ClassId;
  chapter: number;
  monster: () => MonsterDef;
  zoneId?: string;
  /** Skills learned from books and carried (with the class's first heal): the families, Freeze, Wards, Meditate, Play Dead. */
  books?: string[];
  /** Rings worn in ring1, ring2 (their Power roll 0-100): status rings (`AccessoryDef.payoff`). */
  rings?: { id: string; power: number }[];
  /** Perks the hero holds (`PlayerData.perks`, set as they are: the level of the pair is not checked). */
  perks?: string[];
  /** Named finds worn (`AccessoryDef.boons`) in the slot given, at their Power roll 0-100; put on after the rings, before the perks. */
  worn?: { id: string; power: number; slot: 'ring1' | 'ring2' | 'necklace' }[];
  /** Named finds only carried in the bag: they must change nothing. */
  bag?: string[];
  /** Fights (seeds 1..n) of this case; default `SEEDS`. */
  seeds?: number;
}

const CH1 = ['burrow_rat', 'mossling', 'thornback_boar', 'ash_imp', 'bramble_bandit', 'barkshell_beetle', 'thornheart', 'millstone_crab', 'dusk_wraith', 'hedge_troll'];
const CH2 = ['mire_toad', 'spark_wisp', 'bog_lurker', 'sunken_revenant', 'stormscale_drakeling', 'bogmother', 'stormcoil'];
const CH3 = ['drift_wolf', 'crag_ram', 'gust_sprite', 'rime_acolyte', 'glacier_golem', 'ember_salamander', 'vent_wyrmling', 'old_snowmaw', 'frostbinder'];

const cases: FightCase[] = [];
for (const cls of ['warrior', 'mage', 'rogue'] as ClassId[]) {
  for (const id of CH1) cases.push({ name: id, cls, chapter: 1, monster: () => db.monster(id), zoneId: 'thornwood' });
  for (const id of CH2) cases.push({ name: id, cls, chapter: 2, monster: () => db.monster(id), zoneId: 'fen' });
  for (const id of CH3) cases.push({ name: id, cls, chapter: 3, monster: () => db.monster(id), zoneId: 'frostfang' });
  cases.push({ name: 'elite mire_toad', cls, chapter: 2, monster: () => makeElite(db.monster('mire_toad'), db.affixes()[1].id) });
  cases.push({ name: 'elite drift_wolf', cls, chapter: 3, monster: () => makeElite(db.monster('drift_wolf'), db.affixes()[3].id) });
  cases.push({ name: 'heroic thornheart', cls, chapter: 2, monster: () => makeHeroic(db.monster('thornheart')) });
  cases.push({ name: 'heroic stormcoil', cls, chapter: 3, monster: () => makeHeroic(db.monster('stormcoil')) });
  cases.push({ name: 'impling fen', cls, chapter: 2, monster: () => makeImpling(db.zone('fen')) });
  // Skill books (docs/BUILD_VARIETY_SPEC.md): Freeze on a monster weak to Ice, one that resists it, a boss that ignores it.
  const family = db.class(cls).family;
  for (const id of ['ember_salamander', 'glacier_golem', 'old_snowmaw', 'drift_wolf']) {
    cases.push({ name: `books ${id}`, cls, chapter: 3, monster: () => db.monster(id), zoneId: 'frostfang', books: [`ice_${family}`, `fire_${family}`, 'ice_ward', 'meditate'] });
  }
  cases.push({ name: 'books mire_toad', cls, chapter: 2, monster: () => db.monster('mire_toad'), zoneId: 'fen', books: [`water_${family}`, 'play_dead'] });
  // The tower (docs/TOWER_SPEC.md): every kind of twist, Heroic bosses moved up.
  for (const n of [2, 6, 8, 9, 10, 12, 15, 17, 19, 24, 29, 30]) cases.push({ name: `tower ${n}`, cls, chapter: n <= 10 ? 2 : 3, monster: () => floorMonster(n) });
  // The class's gate guard on the prologue road (no Anchor Stone roll there).
  const guard = db.room('road_gate').boss!.byClass![cls]!;
  cases.push({ name: `road ${guard}`, cls, chapter: 1, monster: () => db.monster(guard), zoneId: 'road' });
}
// A status payoff: Gas Shot poisons, then Twin Cut hits the poisoned monster harder.
cases.push({ name: 'books sunken_revenant', cls: 'rogue', chapter: 2, monster: () => db.monster('sunken_revenant'), zoneId: 'fen', books: ['gas_shot', 'twin_cut'] });
// Status rings: each ring with a skill that puts its status on, two of one ring, a ring with a Power roll, and a ring
// whose status a skill's own payoff also feeds on (Twin Cut on Poison + Viper Ring: the two add on the same hit).
const ringCase = (monster: string, cls: ClassId, books: string[], rings: { id: string; power: number }[]): FightCase => ({
  name: `books ${monster}`,
  cls,
  chapter: 2,
  monster: () => db.monster(monster),
  zoneId: 'fen',
  books,
  rings,
});
cases.push(ringCase('thornheart', 'warrior', ['fire_strike'], [{ id: 'cinder_ring', power: 0 }]));
cases.push(ringCase('bog_lurker', 'rogue', ['gas_shot'], [{ id: 'viper_ring', power: 0 }]));
cases.push(ringCase('spark_wisp', 'warrior', ['sunder'], [{ id: 'hunters_signet', power: 0 }]));
cases.push(ringCase('mire_toad', 'mage', ['frost_lance'], [{ id: 'shiver_ring', power: 0 }]));
cases.push(ringCase('sunken_revenant', 'warrior', ['sunder'], [{ id: 'hunters_signet', power: 0 }, { id: 'hunters_signet', power: 0 }]));
cases.push(ringCase('bog_lurker', 'mage', ['frost_lance'], [{ id: 'shiver_ring', power: 80 }]));
cases.push(ringCase('sunken_revenant', 'rogue', ['gas_shot', 'twin_cut'], [{ id: 'viper_ring', power: 0 }]));

// Level-up perks (src/data/perks.ts): every perk with each class that has it, on a fen monster with the class's kit of
// skills (a setup, a payoff, a lifesteal or multi-hit one: the books) and on a frostfang monster with the natural
// loadout, 3 fights each; then mixes of perks, rings and skills, 2 fights each. Every boon kind fires in some of them
// (the summary after the fights counts where a perk changed the log).
const PERK_KIT: Record<ClassId, string[]> = {
  warrior: ['sunder', 'skull_splitter', 'bloodlust'],
  mage: ['frost_lance', 'spark_chain', 'ember_bolt'],
  rogue: ['gas_shot', 'twin_cut', 'flurry'],
};
const PERK_FEN = ['bog_lurker', 'sunken_revenant', 'mire_toad'];
const PERK_FROST = ['drift_wolf', 'crag_ram', 'rime_acolyte'];
// Named the way the C# parity test finds the monster: "books <id>" (any book kit), the plain id, "tower <n>".
const perkCase = (monster: string, cls: ClassId, perks: string[], opts: Partial<FightCase> = {}): FightCase => ({
  name: opts.books ? `books ${monster}` : monster,
  cls,
  chapter: 2,
  monster: () => db.monster(monster),
  zoneId: 'fen',
  perks,
  seeds: 2,
  ...opts,
});
{
  let i = 0;
  for (const c of CLASSES) {
    for (const perk of c.perks.flatMap((pair) => pair.options)) {
      const fen = PERK_FEN[i % PERK_FEN.length];
      const frost = PERK_FROST[i % PERK_FROST.length];
      i++;
      cases.push(perkCase(fen, c.id, [perk], { books: PERK_KIT[c.id], seeds: 3 }));
      cases.push(perkCase(frost, c.id, [perk], { chapter: 3, zoneId: 'frostfang', seeds: 3 }));
    }
  }
}
// Opportunist with a Viper Ring and Twin Cut on a poisoned target: the perk, the ring and the skill's own payoff add on one hit.
cases.push(perkCase('sunken_revenant', 'rogue', ['opportunist'], { books: ['gas_shot', 'twin_cut'], rings: [{ id: 'viper_ring', power: 0 }] }));
cases.push(perkCase('bog_lurker', 'rogue', ['opportunist', 'toxic'], { books: ['gas_shot', 'twin_cut'], rings: [{ id: 'viper_ring', power: 60 }] }));
// Armor Breaker: Sunder puts Expose on for 4 turns, then Skull Splitter feeds on it.
cases.push(perkCase('bogmother', 'warrior', ['armor_breaker'], { books: ['sunder', 'skull_splitter'] }));
// Momentum on a COMBO hit: a boss, the setup first, then the payoff.
cases.push(perkCase('stormcoil', 'warrior', ['momentum'], { books: ['sunder', 'skull_splitter'] }));
cases.push(perkCase('stormcoil', 'mage', ['momentum', 'lingering_frost'], { books: ['frost_lance', 'spark_chain'] }));
// First Blood opening with a multi-hit skill: only its first hit carries the bonus.
cases.push(perkCase('mire_toad', 'warrior', ['first_blood'], { books: ['cleave', 'sunder'] }));
cases.push(perkCase('mire_toad', 'mage', ['first_blood'], { books: ['spark_chain', 'frost_lance'] }));
cases.push(perkCase('mire_toad', 'rogue', ['first_blood'], { books: ['flurry', 'gas_shot'] }));
// Deep Breath where the hero needs to heal: a long boss fight, with Bloodlust's lifesteal and with Bandage's Regen.
cases.push(perkCase('bogmother', 'warrior', ['deep_breath'], { books: ['bloodlust', 'sunder'] }));
cases.push(perkCase('stormcoil', 'rogue', ['deep_breath'], { books: ['bandage', 'twin_cut', 'gas_shot'] }));
// Toxic with Gas Shot; Biting Cold and Lingering Frost with Frost Lance, then Spark Chain.
cases.push(perkCase('bog_lurker', 'rogue', ['toxic'], { books: ['gas_shot', 'envenom'] }));
cases.push(perkCase('mire_toad', 'mage', ['biting_cold', 'lingering_frost'], { books: ['frost_lance', 'spark_chain'] }));
// All three picks of a class together (one set of first options, one of the second), and a perk hero in the Spire.
for (const c of CLASSES) {
  cases.push(perkCase('sunken_revenant', c.id, c.perks.map((pair) => pair.options[0]), { books: PERK_KIT[c.id] }));
  cases.push(perkCase('rime_acolyte', c.id, c.perks.map((pair) => pair.options[1]), { chapter: 3, zoneId: 'frostfang', books: PERK_KIT[c.id] }));
}
cases.push(perkCase('stormcoil', 'warrior', ['first_blood', 'armor_breaker', 'bulwark'], { name: 'tower 17', chapter: 3, monster: () => floorMonster(17), zoneId: undefined }));

// Named finds (the six one-of-a-kind rings and necklaces, `AccessoryDef.boons`): each with a class and skills that make
// it fire, a piece together with a perk of the same kind, one at Power 100, and pieces that only sit in the bag (they must
// change nothing). 2 fights each (3 with Stormcaller's Loop, whose odds are chancy). Appended last: the cases above keep their place and their dice.
const named = (monster: string, cls: ClassId, worn: NonNullable<FightCase['worn']>, opts: Partial<FightCase> = {}): FightCase => ({
  name: opts.books ? `books ${monster}` : monster,
  cls,
  chapter: 2,
  monster: () => db.monster(monster),
  zoneId: 'fen',
  worn,
  seeds: worn.some((w) => w.id === 'stormcallers_loop') ? 3 : 2,
  ...opts,
});
const worn = (id: string, slot: 'ring1' | 'ring2' | 'necklace', power = 0) => ({ id, power, slot });
const FROSTFANG = { chapter: 3, zoneId: 'frostfang' };
// Thornbite Charm (the first hit of a fight +): each class, and with First Blood (they add).
cases.push(named('mire_toad', 'warrior', [worn('thornbite_charm', 'necklace')]));
cases.push(named('mire_toad', 'mage', [worn('thornbite_charm', 'necklace')], { books: ['spark_chain', 'frost_lance'] }));
cases.push(named('bog_lurker', 'rogue', [worn('thornbite_charm', 'necklace')], { books: ['flurry', 'gas_shot'] }));
cases.push(named('mire_toad', 'warrior', [worn('thornbite_charm', 'necklace')], { books: ['cleave', 'sunder'], perks: ['first_blood'] }));
cases.push(named('mire_toad', 'rogue', [worn('thornbite_charm', 'necklace', 100)], { books: ['flurry', 'gas_shot'], perks: ['first_blood'] }));
// Leech Pearl (heals and lifesteal +): Bloodlust's lifesteal, Bandage's Regen, the class heal; with Deep Breath.
cases.push(named('bogmother', 'warrior', [worn('leech_pearl', 'ring1')], { books: ['bloodlust', 'sunder'] }));
cases.push(named('stormcoil', 'rogue', [worn('leech_pearl', 'ring1')], { books: ['bandage', 'twin_cut', 'gas_shot'] }));
cases.push(named('stormcoil', 'mage', [worn('leech_pearl', 'ring2')], { books: ['frost_lance', 'spark_chain'] }));
cases.push(named('bogmother', 'warrior', [worn('leech_pearl', 'ring1', 100)], { books: ['bloodlust', 'sunder'], perks: ['deep_breath'] }));
// Vent-Glass Pendant (every status the hero puts on lasts a turn longer): Sunder's Expose, Frost Lance's Chill, Gas Shot's Poison; with Armor Breaker.
cases.push(named('bogmother', 'warrior', [worn('ventglass_pendant', 'necklace')], { books: ['sunder', 'skull_splitter'] }));
cases.push(named('bogmother', 'mage', [worn('ventglass_pendant', 'necklace')], { books: ['frost_lance', 'spark_chain'] }));
cases.push(named('bog_lurker', 'rogue', [worn('ventglass_pendant', 'necklace', 100)], { books: ['gas_shot', 'twin_cut'] }));
cases.push(named('bogmother', 'warrior', [worn('ventglass_pendant', 'necklace')], { books: ['sunder', 'skull_splitter'], perks: ['armor_breaker'] }));
// Blightthorn Ring (ticks of damage over time +): Gas Shot's Poison with Toxic, Fire Bolt's and Fire Strike's Burn.
cases.push(named('bog_lurker', 'rogue', [worn('blightthorn_ring', 'ring1')], { books: ['gas_shot', 'envenom'] }));
cases.push(named('bog_lurker', 'rogue', [worn('blightthorn_ring', 'ring1')], { books: ['gas_shot', 'envenom'], perks: ['toxic'] }));
cases.push(named('bogmother', 'mage', [worn('blightthorn_ring', 'ring2', 100)], { books: ['fire_bolt', 'frost_lance'] }));
cases.push(named('bogmother', 'warrior', [worn('blightthorn_ring', 'ring1')], { books: ['fire_strike'] }));
// Stormcaller's Loop (+ to the odds of every status the hero puts on): the chancy statuses of Frost Lance, Fire Strike and Fire Knives, on
// bosses where there are many rolls; with Biting Cold.
cases.push(named('bogmother', 'mage', [worn('stormcallers_loop', 'ring1')], { books: ['frost_lance', 'spark_chain'] }));
cases.push(named('bogmother', 'warrior', [worn('stormcallers_loop', 'ring1', 100)], { books: ['fire_strike', 'heavy_strike'], seeds: 4 }));
cases.push(named('mire_toad', 'mage', [worn('stormcallers_loop', 'ring1', 100)], { books: ['frost_lance', 'spark_chain'], perks: ['biting_cold'] }));
cases.push(named('bogmother', 'rogue', [worn('stormcallers_loop', 'ring2')], { books: ['fire_knives', 'twin_cut'] }));
// Echo Pendant (a COMBO hit gives MP back): the setup first, then the payoff; with Momentum.
cases.push(named('stormcoil', 'warrior', [worn('echo_pendant', 'necklace')], { books: ['sunder', 'skull_splitter'] }));
cases.push(named('stormcoil', 'mage', [worn('echo_pendant', 'necklace')], { books: ['frost_lance', 'spark_chain'] }));
cases.push(named('sunken_revenant', 'rogue', [worn('echo_pendant', 'necklace')], { books: ['gas_shot', 'twin_cut'] }));
cases.push(named('stormcoil', 'warrior', [worn('echo_pendant', 'necklace', 100)], { books: ['sunder', 'skull_splitter'], perks: ['momentum'] }));
// Several together, a frostfang fight and a tower floor.
cases.push(named('sunken_revenant', 'rogue', [worn('thornbite_charm', 'necklace'), worn('blightthorn_ring', 'ring1'), worn('stormcallers_loop', 'ring2')], { books: ['gas_shot', 'twin_cut'] }));
cases.push(named('rime_acolyte', 'mage', [worn('ventglass_pendant', 'necklace'), worn('stormcallers_loop', 'ring1')], { ...FROSTFANG, books: ['frost_lance', 'spark_chain'] }));
cases.push(named('drift_wolf', 'warrior', [worn('leech_pearl', 'ring1'), worn('echo_pendant', 'necklace')], { ...FROSTFANG, books: ['sunder', 'skull_splitter', 'bloodlust'] }));
cases.push(named('stormcoil', 'mage', [worn('stormcallers_loop', 'ring1')], { name: 'tower 17', monster: () => floorMonster(17), zoneId: undefined, chapter: 3, books: ['frost_lance', 'spark_chain'] }));
// In the bag only: the same fights as without them (checked below).
cases.push(named('bogmother', 'warrior', [], { books: ['sunder', 'skull_splitter'], bag: ['echo_pendant', 'thornbite_charm', 'stormcallers_loop'] }));
cases.push(named('mire_toad', 'mage', [], { books: ['frost_lance', 'spark_chain'], bag: ['leech_pearl', 'blightthorn_ring', 'ventglass_pendant'], perks: ['biting_cold'] }));

/** Counters of a perk case (what its perks did), for the summary printed after the fights. */
interface Tally {
  ringHits: number;
  bothHits: number;
  perkHits: number;
  openers: number;
  boons: number;
  differs: number;
}

/**
 * One seeded fight of a case. `withPerks` false plays the same hero without its perks, on the same dice; `withPieces`
 * false without its named finds (worn and in the bag).
 */
function playFight(c: FightCase, seed: number, withPerks: boolean, tally?: Tally, withPieces = true) {
  const player = heroFor(c.cls, c.chapter);
  if (c.books) {
    player.data.learned = [...player.data.learned, ...c.books.filter((b) => !player.data.learned.includes(b))];
    const heal = player.classDef.skills.map((s) => db.skill(s.skillId)).find((s) => s.kind === 'heal')!;
    player.data.loadout = [heal.id, ...c.books];
  }
  (c.rings ?? []).forEach((r, i) => {
    const ring = player.makeGear(r.id, { rolls: { power: r.power } });
    player.data.gear.push(ring);
    player.equip(ring.uid, i === 0 ? 'ring1' : 'ring2');
  });
  // Named finds: worn ones in their slots, then the ones that stay in the bag.
  if (withPieces) {
    for (const w of c.worn ?? []) {
      const piece = player.makeGear(w.id, { rolls: { power: w.power } });
      player.data.gear.push(piece);
      player.equip(piece.uid, w.slot);
    }
    for (const id of c.bag ?? []) player.data.gear.push(player.makeGear(id));
  }
  // Perks go in last, then HP and MP are full again (Bulwark's extra HP).
  if (withPerks && c.perks) {
    player.data.perks = [...c.perks];
    player.restoreFull();
  }
  // A gather hunt in the fight's area, so hunt drops are covered too.
  const rng: Rng = seeded(seed * 7919 + c.name.length);
  const battle = new Battle(player, c.monster(), rng);
  if (c.zoneId) battle.zoneId = c.zoneId;
  const log: string[] = [`intent ${battle.intent.name}`];
  for (let turn = 0; !battle.isOver && turn < 80; turn++) {
    const live = battle.gearPayoffNow() > 0;
    const perkLive = battle.boonPayoffNow() > 0;
    const { action, events } = act(battle, turn);
    const heroHits = events.filter((e) => e.kind === 'hit' && e.source === 'player' && !e.absorbed && e.effect !== 'immune');
    if (tally) {
      if (live) tally.ringHits += heroHits.length;
      if (live) tally.bothHits += events.filter((e) => e.kind === 'hit' && e.source === 'player' && !!e.payoff).length;
      if (perkLive) tally.perkHits += heroHits.length;
      tally.openers += events.filter((e) => e.kind === 'hit' && !!e.opener).length;
      tally.boons += events.filter((e) => e.kind === 'boon').length;
    }
    log.push(`> ${action}`, ...events.map(eventText), `intent ${battle.intent.name} hp ${player.hp}/${battle.enemy.hp}`);
  }
  return { player, battle, log };
}

const fights = [];
const perkTallies: { c: FightCase; tally: Tally }[] = [];
/** Named-find cases: in how many of their fights the pieces changed the log (the same hero without them, same dice). */
const pieceTallies: { c: FightCase; fights: number; differs: number }[] = [];
for (const c of cases) {
  const tally: Tally = { ringHits: 0, bothHits: 0, perkHits: 0, openers: 0, boons: 0, differs: 0 };
  const seeds = c.seeds ?? SEEDS;
  for (let seed = 1; seed <= seeds; seed++) {
    const { player, battle, log } = playFight(c, seed, true, tally);
    if (c.perks && JSON.stringify(playFight(c, seed, false).log) !== JSON.stringify(log)) tally.differs++;
    if (c.worn || c.bag) {
      const t = pieceTallies.find((e) => e.c === c) ?? pieceTallies[pieceTallies.push({ c, fights: 0, differs: 0 }) - 1];
      t.fights++;
      if (JSON.stringify(playFight(c, seed, true, undefined, false).log) !== JSON.stringify(log)) t.differs++;
    }
    fights.push({
      name: c.name,
      cls: c.cls,
      chapter: c.chapter,
      seed,
      zoneId: c.zoneId ?? null,
      log,
      state: battle.state,
      rewards: battle.rewards,
      pity: player.data.lootPity,
      bookPity: player.data.bookPity,
      books: c.books ?? null,
      ...(c.rings ? { rings: c.rings } : {}),
      ...(c.perks ? { perks: c.perks } : {}),
      ...(c.worn?.length ? { worn: c.worn } : {}),
      ...(c.bag ? { bag: c.bag } : {}),
    });
  }
  if (c.rings) console.log(`rings ${c.name} (${c.cls}, ${c.rings.map((r) => `${r.id}@${r.power}`).join(' + ')}): ${tally.ringHits} hero hits with a ring live (${tally.bothHits} also a skill payoff) over ${seeds} fights`);
  if (c.perks) perkTallies.push({ c, tally });
}
// Perks: where each boon kind changed a fight (the log differs from the same hero's without perks), and its own marks.
{
  const kinds = new Map<string, { cases: number; changed: number; fights: number }>();
  const total = { openers: 0, boons: 0, perkHits: 0 };
  for (const { c, tally } of perkTallies) {
    total.openers += tally.openers;
    total.boons += tally.boons;
    total.perkHits += tally.perkHits;
    if (c.perks!.length !== 1) continue;
    const k = db.perk(c.perks![0]).boon.kind;
    const e = kinds.get(k) ?? { cases: 0, changed: 0, fights: 0 };
    e.cases++;
    e.fights += c.seeds ?? SEEDS;
    e.changed += tally.differs;
    kinds.set(k, e);
  }
  console.log(`perks: ${perkTallies.length} cases, ${perkTallies.reduce((n, t) => n + (t.c.seeds ?? SEEDS), 0)} fights; opener hits ${total.openers}, boon events ${total.boons}, hero hits on a perk payoff ${total.perkHits}`);
  for (const [kind, e] of kinds) console.log(`perks ${kind.padEnd(12)} ${e.cases} single-perk cases: ${e.changed} of ${e.fights} fights differ from the same hero without it`);
}

// Named finds: each piece must change some fight of its own (the log differs from the same hero without it), and a piece
// that only sits in the bag must change none.
{
  const byPiece = new Map<string, { cases: number; changed: number; fights: number }>();
  for (const { c, fights: n, differs } of pieceTallies) {
    if (c.bag && !c.worn?.length) {
      if (differs !== 0) throw new Error(`Named finds: ${c.cls} ${c.name} with ${c.bag.join(', ')} in the bag changed ${differs} of ${n} fights`);
      continue;
    }
    // Only cases with one piece count (a perk beside it doesn't hide it: the comparison keeps the perk); the several-pieces cases are extra.
    if (c.worn?.length !== 1) continue;
    for (const w of c.worn) {
      const e = byPiece.get(w.id) ?? { cases: 0, changed: 0, fights: 0 };
      e.cases++;
      e.fights += n;
      e.changed += differs;
      byPiece.set(w.id, e);
    }
  }
  console.log(`named finds: ${pieceTallies.length} cases, ${pieceTallies.reduce((n, t) => n + t.fights, 0)} fights`);
  if (process.env.GOLDEN_VERBOSE) for (const { c, fights: n, differs } of pieceTallies) console.log(`  ${c.cls} ${c.name} [${(c.worn ?? []).map((w) => w.id).join('+')}${c.bag ? ` bag ${c.bag.join('+')}` : ''}]${c.perks ? ` perks ${c.perks.join('+')}` : ''}: ${differs}/${n}`);
  for (const id of ['thornbite_charm', 'leech_pearl', 'ventglass_pendant', 'blightthorn_ring', 'stormcallers_loop', 'echo_pendant']) {
    const e = byPiece.get(id);
    if (!e || e.changed === 0) throw new Error(`Named finds: ${id} changed no fight`);
    console.log(`named ${id.padEnd(18)} ${e.cases} cases: ${e.changed} of ${e.fights} fights differ from the same hero without it`);
  }
}

// Loot without a fight: drops, chests, the smith, the Guild board.
const extras: Record<string, unknown> = {};
{
  const rng = seeded(424242);
  extras.grants = ['thornheart_blade', 'scale_mail', 'tidepearl_ring', 'stormwatch_amulet', 'health_potion'].flatMap((id) =>
    ['mob', 'elite', 'boss', 'chest'].map((src) => grantFor(id, rng, src as 'mob')),
  );
  extras.chests = ['thornwood', 'fen', 'frostfang', 'windscour'].map((z) => rollChestLoot(db.zone(z), rng));
  const smith = heroFor('warrior', 3);
  smith.data.gold = 100000;
  smith.addItem('scrap', 200);
  smith.addItem('dust', 200);
  const gear = smith.data.equipment.weapon!;
  extras.forge = Array.from({ length: 12 }, (_, i) =>
    i % 2 === 0 ? reinforce(smith, gear, rng) : JSON.stringify(hone(smith, gear, i % 4 === 1 ? 'damage' : 'crit', rng)),
  );
  extras.forgeGear = gear;
  const guild = heroFor('rogue', 3);
  guild.data.visited = ['brindlemoor', 'thornwood_path', 'fallen_oak', 'reedwatch', 'fen_road', 'hearthold', 'frostfang_pass'];
  refreshBoard(guild, rng);
  const board1 = [...guild.data.guild.board];
  takeHunt(guild, board1[0]);
  takeHunt(guild, board1[2]);
  refreshBoard(guild, rng);
  extras.guild = { board1, board2: guild.data.guild.board, hunts: guild.data.guild.hunts };
  // The tower: first clears up the whole Spire, then the vendor.
  const climber = heroFor('mage', 3);
  climber.data.gold = 100000;
  const clears = [];
  for (let f = 1; f <= lastFloor(); f++) clears.push(clearFloor(climber, f, rng));
  const buys = ['set:thornwarden_helm', 'cache:thornwood', 'cache:frostfang', 'book:dark_bolt', 'set:frostward_ring', 'book:dark_bolt'].map((k) => buyFromVendor(climber, k, rng));
  extras.tower = { clears, buys, tower: climber.data.tower, gold: climber.data.gold, gear: climber.data.gear.slice(-7) };
  // Rework at the shop counter: the price rises per piece; two Anchor Stones undo worse rolls.
  const reworker = heroFor('warrior', 3);
  reworker.data.gold = 5000;
  reworker.addItem(ANCHOR_STONE, 2);
  const piece = reworker.data.equipment.weapon!;
  const steps = Array.from({ length: 8 }, (_, i) => {
    const key = i % 2 === 0 ? 'damage' : 'crit';
    const price = reworkPrice(piece);
    const r = rework(reworker, piece, key, rng);
    const anchored = !!r && canAnchor(reworker, r) && anchor(reworker, piece, key, r.before);
    return r ? { price, before: r.before, after: r.after, anchored } : { price };
  });
  extras.rework = { steps, gear: piece, gold: reworker.data.gold, anchors: reworker.countItem(ANCHOR_STONE) };
}
// Favoured slots (`MonsterDef.favours`, src/game/Loot.ts): gear rolls of favouring monsters, each case on its own seed.
// The last case favours weapons at boss odds, so a Rare (all weapons) still makes the favour call.
extras.favour = [
  ...['mossling', 'volt_eel', 'rime_acolyte', 'vent_wyrmling'].flatMap((id) =>
    (['mob', 'elite'] as const).map((source) => ({ table: db.monster(id).loot!, source, favours: db.monster(id).favours })),
  ),
  { table: 'fen', source: 'boss' as const, favours: 'weapon' as const },
].map((c, i) => {
  const rng = seeded(9100 + i);
  return { ...c, drops: Array.from({ length: 60 }, () => rollLoot(c.table, c.source, rng, 0, true, c.favours)) };
});

mkdirSync(dirname(OUT), { recursive: true });
writeFileSync(OUT, JSON.stringify({ fights, extras }));
console.log(`${OUT}: ${fights.length} fights, ${fights.reduce((s, f) => s + f.log.length, 0)} log lines`);
