import { CLASSES, PLANTED_REACH, weaponKind } from './classes';
import { RECIPES } from './crafting';
import { ELITE_AFFIXES } from './elites';
import { FEATURES } from './features';
import { PROMOTIONS } from './guild';
import { ITEMS } from './items';
import { LOOT_TABLES } from './loot';
import { MAP_AREAS } from './map';
import { MONSTERS } from './monsters';
import { PERKS } from './perks';
import { QUESTS } from './quests';
import { SETS } from './sets';
import { SKILLS } from './skills';
import { STATUSES } from './statuses';
import { FLIGHTS, FLOORS, MILESTONES, TWISTS, VENDOR } from './tower';
import { ROOMS, ZONES } from './world';
import type { Apply, BoonDef, ClassDef, ClassId, EliteAffixDef, FeatureDef, FlightDef, FloorDef, ItemDef, TwistDef, VendorDef, LootTableDef, MilestoneDef, MonsterDef, PerkDef, QuestDef, RecipeDef, RoomDef, SetDef, SkillDef, StatusDef, ZoneDef } from './types';

const GEAR_TYPES: ItemDef['type'][] = ['weapon', 'armor', 'accessory'];
const isGearType = (t: ItemDef['type']) => GEAR_TYPES.includes(t);

/** The gear slot kind a piece is for (`MonsterDef.favours`): weapon, an armor slot, ring or necklace. None for non-gear. */
export function gearKind(def: ItemDef): MonsterDef['favours'] {
  if (def.type === 'weapon') return 'weapon';
  if (def.type === 'armor') return def.slot ?? 'body';
  if (def.type === 'accessory') return def.slot;
  return undefined;
}

/** Build an id -> def lookup and fail loudly on duplicate ids. */
function index<T extends { id: string }>(kind: string, list: T[]): Map<string, T> {
  const map = new Map<string, T>();
  for (const entry of list) {
    if (map.has(entry.id)) throw new Error(`Duplicate ${kind} id: ${entry.id}`);
    map.set(entry.id, entry);
  }
  return map;
}

const items = index('item', ITEMS);
const skills = index('skill', SKILLS);
const monsters = index('monster', MONSTERS);
const zones = index('zone', ZONES);
const rooms = index('room', ROOMS);
const classes = index('class', CLASSES);
const quests = index('quest', QUESTS);
const statuses = index('status', STATUSES);
const affixes = index('elite affix', ELITE_AFFIXES);
const recipes = index('recipe', RECIPES);
const lootTables = index('loot table', LOOT_TABLES);
const features = index('feature', FEATURES);
const sets = index('set', SETS);
const twists = index('tower twist', TWISTS);
const perks = index('perk', PERKS);

function get<T>(kind: string, map: Map<string, T>, id: string): T {
  const def = map.get(id);
  if (!def) throw new Error(`Unknown ${kind} id: ${id}`);
  return def;
}

export const db = {
  item: (id: string): ItemDef => get('item', items, id),
  skill: (id: string): SkillDef => get('skill', skills, id),
  monster: (id: string): MonsterDef => get('monster', monsters, id),
  zone: (id: string): ZoneDef => get('zone', zones, id),
  room: (id: string): RoomDef => get('room', rooms, id),
  class: (id: ClassId): ClassDef => get('class', classes, id),
  quest: (id: string): QuestDef => get('quest', quests, id),
  status: (id: string): StatusDef => get('status', statuses, id),
  affix: (id: string): EliteAffixDef => get('elite affix', affixes, id),
  recipe: (id: string): RecipeDef => get('recipe', recipes, id),
  lootTable: (id: string): LootTableDef => get('loot table', lootTables, id),
  feature: (id: string): FeatureDef => get('feature', features, id),
  set: (id: string): SetDef => get('set', sets, id),
  perk: (id: string): PerkDef => get('perk', perks, id),
  features: (): readonly FeatureDef[] => FEATURES,
  affixes: (): readonly EliteAffixDef[] => ELITE_AFFIXES,
  perks: (): readonly PerkDef[] => PERKS,
  statuses: (): readonly StatusDef[] => STATUSES,
  hasPerk: (id: string) => perks.has(id),
  hasClass: (id: string) => classes.has(id),
  quests: (): readonly QuestDef[] => QUESTS,
  skills: (): readonly SkillDef[] => SKILLS,
  hasRoom: (id: string) => rooms.has(id),
  hasItem: (id: string) => items.has(id),
  hasMonster: (id: string) => monsters.has(id),
  hasLootTable: (id: string) => lootTables.has(id),
  hasSkill: (id: string) => skills.has(id),
  twist: (id: string): TwistDef => get('tower twist', twists, id),
  floors: (): readonly FloorDef[] => FLOORS,
  flights: (): readonly FlightDef[] => FLIGHTS,
  vendor: (): readonly VendorDef[] => VENDOR,
  milestones: (): readonly MilestoneDef[] => MILESTONES,
};

/** Catch broken cross-references (e.g. a drop pointing at a deleted item) at startup. */
export function validateData(): void {
  const checkApplies = (list: Apply[] | undefined) => list?.forEach((a) => db.status(a.status));
  for (const m of MONSTERS) {
    for (const d of m.drops) {
      const t = db.item(d.itemId).type;
      if (isGearType(t)) throw new Error(`Monster ${m.id}: gear ${d.itemId} belongs in a loot table, not drops`);
    }
    if (m.loot) db.lootTable(m.loot);
    if (m.favours) {
      const tiers = m.loot ? Object.values(db.lootTable(m.loot).tiers) : [];
      if (!tiers.some((list) => list.some((e) => gearKind(db.item(e.itemId)) === m.favours)))
        throw new Error(`Monster ${m.id}: favours ${m.favours} but its loot table has no piece for it`);
    }
    if (m.attacks.length === 0) throw new Error(`Monster ${m.id} has no attacks`);
    m.attacks.forEach((a) => checkApplies(a.applies));
    m.phase?.attacks?.forEach((a) => checkApplies(a.applies));
    m.immune?.forEach((id) => db.status(id));
  }
  for (const s of SKILLS) checkApplies(s.applies);
  for (const f of FEATURES) {
    if (!f.unlockedBy && !f.unlockedByVisit?.length) throw new Error(`Feature ${f.id} has no unlockedBy or unlockedByVisit`);
    if (f.unlockedBy) db.quest(f.unlockedBy);
    f.unlockedByVisit?.forEach((id) => db.room(id));
  }
  for (const table of LOOT_TABLES) {
    for (const entries of Object.values(table.tiers)) {
      for (const e of entries) {
        const t = db.item(e.itemId).type;
        if (!isGearType(t)) throw new Error(`Loot table ${table.id}: ${e.itemId} is not gear`);
      }
    }
    if (table.set) db.set(table.set);
  }
  for (const set of SETS) {
    for (const id of set.pieces) {
      const def = db.item(id);
      if ((def.type !== 'armor' && def.type !== 'accessory') || def.set !== set.id) throw new Error(`Set ${set.id}: ${id} must be armor or an accessory with set '${set.id}'`);
    }
  }
  for (const item of ITEMS) {
    if ((item.type === 'armor' || item.type === 'accessory') && item.set && !db.set(item.set).pieces.includes(item.id)) {
      throw new Error(`Item ${item.id}: not listed in its set ${item.set}`);
    }
  }
  for (const rec of RECIPES) {
    const result = db.item(rec.result);
    if (!isGearType(result.type)) throw new Error(`Recipe ${rec.id}: result must be gear`);
    rec.materials.forEach((m) => db.item(m.itemId));
  }
  for (const a of ELITE_AFFIXES) checkApplies(a.applies);
  for (const item of ITEMS) if (item.type === 'weapon') checkApplies(item.proc?.applies);
  // Every staff stands planted (the `staff_ready` stance), so its foot must reach the ground from the fist.
  for (const item of ITEMS) {
    if (item.type !== 'weapon' || weaponKind(item) !== 'staff') continue;
    const reach = (1 - (item.grip ?? 0.85)) * (item.size ?? 0.6);
    if (reach < PLANTED_REACH[0] || reach > PLANTED_REACH[1]) {
      throw new Error(`Item ${item.id}: a staff's foot must stand on the ground; (1 - grip) * size is ${reach.toFixed(3)}, want ${PLANTED_REACH[0]}-${PLANTED_REACH[1]}`);
    }
  }
  for (const z of ZONES) for (const e of z.encounters) db.monster(e.monsterId);
  const gatherItems = new Set<string>();
  for (const z of ZONES) {
    if (!z.gather) continue;
    if (db.item(z.gather).type !== 'material') throw new Error(`Zone ${z.id}: gather item ${z.gather} must be a material`);
    if (gatherItems.has(z.gather)) throw new Error(`Zone ${z.id}: gather item ${z.gather} is already another area's`);
    gatherItems.add(z.gather);
  }
  for (const p of Object.values(PROMOTIONS)) {
    [...(p?.items ?? []), ...Object.values(p?.classItems ?? {})].forEach((id) => db.item(id));
    Object.values(p?.classBooks ?? {}).forEach((id) => db.item(`book_${id}`));
  }
  for (const c of CLASSES) {
    db.item(c.weapon);
    const body = db.item(c.armor);
    if (body.type !== 'armor' || (body.slot ?? 'body') !== 'body') throw new Error(`Class ${c.id}: starting armor must be body armor`);
    c.skills.forEach((s) => db.skill(s.skillId));
    for (const id of c.books) if (db.skill(id).classId !== c.id) throw new Error(`Class ${c.id}: book ${id} needs classId '${c.id}'`);
    if (c.heroicBook) db.item(`book_${c.heroicBook}`);
    // Perk pairs: known perks, a perk in at most one pair of a class, one pair per level.
    const used = new Set<string>();
    const levels = new Set<number>();
    for (const pair of c.perks) {
      if (levels.has(pair.level)) throw new Error(`Class ${c.id}: two perk pairs at level ${pair.level}`);
      levels.add(pair.level);
      for (const id of pair.options) {
        db.perk(id);
        if (used.has(id)) throw new Error(`Class ${c.id}: perk ${id} is in more than one pair`);
        used.add(id);
      }
    }
  }
  // Boons (perks and worn pieces): a status must exist; 'any' (every status the hero puts on the enemy) only for the two kinds that read it.
  const checkBoon = (owner: string, boon: BoonDef) => {
    if (!('status' in boon)) return;
    if (boon.status === 'any') {
      if (boon.kind !== 'applyChance' && boon.kind !== 'statusTurns') throw new Error(`${owner}: a ${boon.kind} boon can't take status 'any'`);
    } else db.status(boon.status);
  };
  for (const perk of PERKS) checkBoon(`Perk ${perk.id}`, perk.boon);
  for (const item of ITEMS) if (item.type === 'accessory') for (const boon of item.boons ?? []) checkBoon(`Item ${item.id}`, boon);
  for (const m of MILESTONES) {
    if (!m.itemId === !m.anchors) throw new Error(`Spire milestone ${m.floor}: needs an itemId or anchors, not both`);
    if (m.floor < 1 || m.floor > FLOORS.length) throw new Error(`Spire milestone ${m.floor}: no such floor`);
    if (m.itemId && db.item(m.itemId).type !== 'accessory') throw new Error(`Spire milestone ${m.floor}: ${m.itemId} must be a ring or necklace`);
  }
  const npcIds = new Set(ROOMS.flatMap((r) => r.npcs.map((n) => n.id)));
  for (const q of QUESTS) {
    if (!npcIds.has(q.giver)) throw new Error(`Quest ${q.id}: unknown giver ${q.giver}`);
    if (q.requires) db.quest(q.requires);
    const o = q.objective;
    if (o.kind === 'collect') {
      const t = db.item(o.itemId).type;
      if (isGearType(t)) throw new Error(`Quest ${q.id}: collect quests take potions or materials, not gear`);
    } else if (o.monsterId) db.monster(o.monsterId);
    else if (!o.elite) throw new Error(`Quest ${q.id}: objective needs a monsterId or elite`);
    q.rewards.items?.forEach((id) => db.item(id));
    Object.values(q.rewards.classItems ?? {}).forEach((id) => db.item(id));
    for (const [cls, id] of Object.entries(q.rewards.classBooks ?? {})) {
      if (db.skill(id).classId !== cls) throw new Error(`Quest ${q.id}: ${cls} book ${id} belongs to another class`);
      db.item(`book_${id}`);
    }
  }
  const mapSpots = new Set<string>();
  for (const r of ROOMS) {
    if (r.zoneId) db.zone(r.zoneId);
    if (r.chest?.book) db.item(`book_${r.chest.book}`);
    if (r.chest?.prize && db.item(r.chest.prize).type !== 'accessory') throw new Error(`Room ${r.id}: chest prize ${r.chest.prize} must be a ring or necklace`);
    if (!MAP_AREAS.some((a) => a.id === r.map.area)) throw new Error(`Room ${r.id}: unknown map area ${r.map.area}`);
    const spot = `${r.map.area}:${r.map.x},${r.map.y}`;
    if (mapSpots.has(spot)) throw new Error(`Room ${r.id}: another room already sits at map spot ${spot}`);
    mapSpots.add(spot);
    if (r.boss) {
      db.monster(r.boss.monsterId);
      Object.values(r.boss.byClass ?? {}).forEach((id) => db.monster(id));
      if (r.boss.questId) db.quest(r.boss.questId);
    }
    for (const exit of r.exits) {
      db.room(exit.to);
      if (exit.guarded && !r.boss) throw new Error(`Room ${r.id}: guarded exit to ${exit.to} needs a boss in the room`);
      if ((exit.side === 'back' || exit.side === 'down') && exit.x === undefined) throw new Error(`Room ${r.id}: ${exit.side} exit to ${exit.to} needs an x`);
      if (exit.requiresQuest) db.quest(exit.requiresQuest);
    }
    for (const npc of r.npcs) {
      if (npc.role.kind === 'shop') npc.role.stock.forEach((id) => db.item(id));
      if (npc.role.kind === 'forge') npc.role.recipes.forEach((id) => db.recipe(id));
      if (npc.feature) db.feature(npc.feature);
    }
  }
  // The tower: floors 1..N in order, each in one flight, with known monsters and twists.
  FLOORS.forEach((f, i) => {
    if (f.floor !== i + 1) throw new Error(`Tower floor ${f.floor} is out of order (expected ${i + 1})`);
    db.monster(f.monsterId);
    f.twists.forEach((id) => db.twist(id));
    if (!FLIGHTS.some((fl) => f.floor >= fl.first && f.floor <= fl.last)) throw new Error(`Tower floor ${f.floor} is in no flight`);
  });
  for (const t of TWISTS) {
    if (t.affix) db.affix(t.affix);
    checkApplies(t.starts);
  }
  for (const fl of FLIGHTS) {
    db.quest(fl.opensAfter);
    db.lootTable(fl.lootTable);
  }
  for (const v of VENDOR) {
    if (v.set) db.set(v.set);
    if (v.lootTable) db.lootTable(v.lootTable);
  }
}
