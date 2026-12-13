import type { SetDef } from './types';

/**
 * Gear sets, one per chapter area (five pieces each: helm, gloves, legs, boots and a ring or necklace). Wear 2 or 4
 * different pieces of a set to turn its bonuses on (rules in
 * src/game/Sets.ts). Pieces drop from the area's Elites and bosses (`BALANCE.setDrop`, the loot table's `set`) and
 * Hulda crafts them. Items are in src/data/equipment.ts.
 */
export const SETS: SetDef[] = [
  // The first armor lines (Brindlemoor's shop and the Thornwood's common drops), a set from the first piece on (his note 8,
  // 2026-12-07): small bonuses, well under the chapter sets'. Warriors and rogues share the leather line, so its bonuses
  // help both; the mage's Apprentice line gives MP and spell power (INT), then damage.
  {
    id: 'leather',
    name: 'Leather',
    pieces: ['leather_armor', 'leather_cap', 'leather_gloves', 'leather_leggings', 'leather_boots'],
    bonuses: [
      { pieces: 2, hpPct: 4 },
      { pieces: 4, crit: 3 },
    ],
  },
  {
    id: 'apprentice',
    name: 'Apprentice',
    pieces: ['apprentice_robe', 'apprentice_hood', 'apprentice_wraps', 'apprentice_trousers', 'apprentice_slippers'],
    bonuses: [
      { pieces: 2, stats: { int: 2 } },
      { pieces: 4, damagePct: 4 },
    ],
  },
  {
    id: 'thornwarden',
    name: 'Thornwarden',
    pieces: ['thornwarden_helm', 'thornwarden_gloves', 'thornwarden_leggings', 'thornwarden_boots', 'thornwarden_band'],
    bonuses: [
      { pieces: 2, hpPct: 8 },
      { pieces: 4, damagePct: 8, resists: { earth: 15 } },
    ],
  },
  {
    id: 'stormwatch',
    name: 'Stormwatch',
    pieces: ['stormwatch_helm', 'stormwatch_gloves', 'stormwatch_leggings', 'stormwatch_boots', 'stormwatch_amulet'],
    bonuses: [
      { pieces: 2, resists: { water: 15, energy: 15 } },
      { pieces: 4, crit: 4, damagePct: 8 },
    ],
  },
  {
    id: 'frostward',
    name: 'Frostward',
    pieces: ['frostward_helm', 'frostward_gloves', 'frostward_legguards', 'frostward_boots', 'frostward_ring'],
    bonuses: [
      { pieces: 2, defensePct: 10, resists: { ice: 15 } },
      { pieces: 4, hpPct: 10, damagePct: 10 },
    ],
  },
];
