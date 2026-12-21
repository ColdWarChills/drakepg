/**
 * Writes the game's content for the Unity game: every data table, BALANCE and the
 * world constants, as one JSON file the C# side loads (`Drakepg.Rules.Db`). Content stays written once, in
 * src/data/; run `npm run export-data` after changing it.
 */
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname } from 'node:path';
import { BALANCE, SAVE_VERSION } from '../src/config';
import { BLOCKS } from '../src/data/blocks';
import { CLASSES, LONG_ROD, READY_POSE } from '../src/data/classes';
import { RECIPES } from '../src/data/crafting';
import { DOLL } from '../src/data/doll';
import { validateData } from '../src/data/db';
import { DAMAGE_TYPE_LABELS, ELEMENT_COLORS, ELEMENT_LABELS, ELEMENT_TEXT, ELEMENTS, NEUTRAL_COLORS, OPPOSITE } from '../src/data/elements';
import { ELITE_AFFIXES } from '../src/data/elites';
import { FEATURES } from '../src/data/features';
import { PROMOTIONS } from '../src/data/guild';
import { ITEMS } from '../src/data/items';
import { LOOT_TABLES } from '../src/data/loot';
import { MAP_AREAS } from '../src/data/map';
import { MONSTERS } from '../src/data/monsters';
import { PERKS } from '../src/data/perks';
import { QUESTS } from '../src/data/quests';
import { SETS } from '../src/data/sets';
import { SKILLS } from '../src/data/skills';
import { STATUSES } from '../src/data/statuses';
import { FLIGHTS, FLOORS, MILESTONES, TWISTS, VENDOR } from '../src/data/tower';
import { INN_SPAWN, ROOMS, START, TOWN_START, ZONES } from '../src/data/world';
import type { ClassId } from '../src/data/types';

/**
 * Start a new character at the beginning of a later chapter, for testing it without replaying the earlier ones:
 * level, stat points spent, the earlier quests done, and the gear and potions you'd likely have by then.
 */
interface ChapterStart {
  chapter: number;
  level: number;
  /** Last quest of the chapter before (marked done with everything it requires). */
  after?: string;
  weapon?: Record<ClassId, string>;
  armor?: Record<ClassId, string>;
  /** Helm, gloves and boots worn too. */
  kit?: Record<ClassId, string[]>;
  potions?: [string, number][];
  gold?: number;
}

const CHAPTER_STARTS: ChapterStart[] = [
  { chapter: 1, level: 1 },
  {
    chapter: 2,
    level: 6,
    after: 'heart_of_thorns',
    weapon: { warrior: 'thornheart_blade', mage: 'heartwood_staff', rogue: 'briar_fang' },
    armor: { warrior: 'leather_armor', mage: 'apprentice_robe', rogue: 'leather_armor' },
    kit: {
      warrior: ['leather_cap', 'leather_gloves', 'leather_leggings', 'leather_boots'],
      mage: ['apprentice_hood', 'apprentice_wraps', 'apprentice_trousers', 'apprentice_slippers'],
      rogue: ['leather_cap', 'leather_gloves', 'leather_leggings', 'leather_boots'],
    },
    potions: [['health_potion', 5], ['mana_potion', 3]],
    gold: 300,
  },
  {
    chapter: 3,
    level: 10,
    after: 'eye_of_the_storm',
    weapon: { warrior: 'thunderhead_maul', mage: 'stormcoil_scepter', rogue: 'coilfang' },
    armor: { warrior: 'scale_mail', mage: 'reedweave_robe', rogue: 'scale_mail' },
    kit: {
      warrior: ['scale_coif', 'scale_gauntlets', 'scale_leggings', 'scale_boots'],
      mage: ['reedweave_hood', 'reedweave_wraps', 'reedweave_trousers', 'reedweave_slippers'],
      rogue: ['scale_coif', 'scale_gauntlets', 'scale_leggings', 'scale_boots'],
    },
    potions: [['greater_health_potion', 5], ['greater_mana_potion', 3]],
    gold: 800,
  },
];

const OUT = process.argv[2] ?? 'unity/Assets/Resources/Data/game.json';

validateData();

const data = {
  saveVersion: SAVE_VERSION,
  balance: BALANCE,
  elements: ELEMENTS,
  elementLabels: ELEMENT_LABELS,
  opposite: OPPOSITE,
  elementColors: ELEMENT_COLORS,
  neutralColors: NEUTRAL_COLORS,
  elementText: ELEMENT_TEXT,
  damageTypeLabels: DAMAGE_TYPE_LABELS,
  start: START,
  townStart: TOWN_START,
  innSpawn: INN_SPAWN,
  classes: CLASSES,
  readyPose: READY_POSE,
  longRod: LONG_ROD,
  items: ITEMS,
  skills: SKILLS,
  statuses: STATUSES,
  monsters: MONSTERS,
  zones: ZONES,
  rooms: ROOMS,
  quests: QUESTS,
  affixes: ELITE_AFFIXES,
  recipes: RECIPES,
  lootTables: LOOT_TABLES,
  features: FEATURES,
  sets: SETS,
  perks: PERKS,
  mapAreas: MAP_AREAS,
  promotions: PROMOTIONS,
  chapterStarts: CHAPTER_STARTS,
  twists: TWISTS,
  floors: FLOORS,
  flights: FLIGHTS,
  vendor: VENDOR,
  milestones: MILESTONES,
  doll: DOLL,
  blocks: BLOCKS,
};

mkdirSync(dirname(OUT), { recursive: true });
writeFileSync(OUT, JSON.stringify(data, null, 1));
const counts = Object.entries(data)
  .filter(([, v]) => Array.isArray(v))
  .map(([k, v]) => `${k} ${(v as unknown[]).length}`)
  .join(', ');
console.log(`${OUT}: ${counts}`);
