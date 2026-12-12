// The first playable block fight. Slots are numbered from 1, just like the recipes.
const hit = [0.26, 0.63, 1.15];
const light = [0.18, 0.44, 0.82];
const normal = [0, 0.5, 1];
const sneaky = [0.25, 0.65, 1];
const payoff = { status: 'poison', bonus: 0.5 };
export const BLOCKS = {
  potion: 'health_potion', potionRest: 14,
  slots: 6, opening: 4, drop: 3, fastDrop: 2.6, fastCast: 1.2, quickCast: 4.9,
  turn: 5.2, hands: 0.45, focus: 3, slow: 0.2, refill: 0.45, unlock: 0.35,
  refund: 0.8, flow: 0.15, pocketRest: 12, defend: 1.2, rest: 6, cleanRest: 2,
  cleanFocus: 0.6, shield: 2.2, guardTime: 7.6, haste: 0.55,
  fights: {
    thornback_boar: { room: 'thornwood_path', cast: 7.2 },
    thornheart: { room: 'thornheart_hollow', cast: 7.6, moves: { 'Root Crush': 4.9, 'Bark Hide': 4.9 } },
  },
  classes: {
    warrior: {
      points: { str: 6 }, swing: 2.3, power: 0.26, triple: 0.15,
      kinds: [
        { name: 'Strike', power: hit, status: 'shock', turns: [2, 2, 2], odds: normal },
        { name: 'Guard', power: light, guard: [0.65, 0.48, 0.35], status: 'weaken', turns: [2, 2, 2], odds: [0, 0, 1] },
        { name: 'Shout', status: 'war_cry', self: true, turns: [1, 2, 4], heal: [0, 0, 0.25] },
      ],
      special: { name: 'Breaker', pattern: [3, 1, 2], power: [1.48], shield: true },
    },
    mage: {
      points: {}, swing: 2.4, power: 0.27, boltHaste: true,
      kinds: [
        { name: 'Fire', power: hit, element: 'fire', status: 'burn', turns: [3, 3, 3], odds: normal },
        { name: 'Wind', power: hit, element: 'wind', status: 'weaken', turns: [2, 2, 2], odds: normal },
        { name: 'Support', heal: [0.08, 0.21, 0.42], shield: true },
      ],
      special: { name: 'Firestorm', pattern: [1, 2, 1], power: [1.6], element: 'fire', status: 'burn', turns: [3],
        extra: { status: 'weaken', turns: 2 } },
    },
    rogue: {
      points: { dex: 2, end: 3 }, swing: 2.1, strikes: 2, power: 0.15, singleHaste: true,
      kinds: [
        { name: 'Poison', power: light, status: 'poison', turns: [3, 3, 3], odds: sneaky },
        { name: 'Cut', power: hit, payoff },
        { name: 'Trick', power: light, status: 'evasive', self: true, turns: [1, 2, 3], odds: sneaky },
      ],
      special: { name: 'Ambush', pattern: [1, 2, 3], power: [1.32], payoff, status: 'poison', turns: [3] },
    },
  },
};
