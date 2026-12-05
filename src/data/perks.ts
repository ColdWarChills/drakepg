import type { PerkDef } from './types';

/**
 * Level-up perks (`ClassDef.perks` names the pairs): each carries one boon, a small rule the hero's numbers read through
 * `Player` (a ring may carry one later). Sizes set with `npm run sim -- 400 perks` (2026-12-06).
 */
export const PERKS: PerkDef[] = [
  { id: 'first_blood', name: 'First Blood', boon: { kind: 'opener', bonus: 0.4 } },
  { id: 'deep_breath', name: 'Deep Breath', boon: { kind: 'heal', bonus: 0.3 } },
  { id: 'keen_edge', name: 'Keen Edge', boon: { kind: 'crit', add: 0.12 } },
  { id: 'momentum', name: 'Momentum', boon: { kind: 'comboMp', mp: 6 } },
  { id: 'bulwark', name: 'Bulwark', boon: { kind: 'hpPct', pct: 0.15 } },
  { id: 'armor_breaker', name: 'Armor Breaker', boon: { kind: 'statusTurns', status: 'expose', add: 2 } },
  { id: 'biting_cold', name: 'Biting Cold', boon: { kind: 'applyChance', status: 'chill', add: 0.25 } },
  { id: 'lingering_frost', name: 'Lingering Frost', boon: { kind: 'statusTurns', status: 'chill', add: 1 } },
  { id: 'toxic', name: 'Toxic', boon: { kind: 'dot', bonus: 0.3 } },
  { id: 'opportunist', name: 'Opportunist', boon: { kind: 'payoff', status: 'poison', bonus: 0.15 } },
];
