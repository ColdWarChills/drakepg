// The block fight (docs/LOOP_STEP1.md). Rules: unity/Assets/Scripts/Rules/BlockFight.cs, BlockRoad.cs.
// Slots are numbered from 1, just like the recipes. Every kind, Special, weapon and charm has an `id`;
// `icon` is a UiIcons key, `text` one effect line for the page, `dye` a kind's tile colour (0xRRGGBB).
const hit = [0.26, 0.63, 1.15];
const light = [0.18, 0.44, 0.82];
const normal = [0, 0.5, 1];
const sneaky = [0.25, 0.65, 1];
const payoff = { status: 'poison', bonus: 0.5 };
export const BLOCKS = {
  potion: 'health_potion', potionRest: 14,
  // The feed: 9 slots, a block every 1.5 s (1.3 s in a boss's second half), 6 to start.
  slots: 9, opening: 6, drop: 1.5, fastDrop: 1.3, fastCast: 1.2, quickCast: 4.9,
  turn: 5.2, hands: 0.45, focus: 3, slow: 0.2, refill: 0.45, unlock: 0.35,
  refund: 0.8, flow: 0.15, pocketRest: 12, defend: 1.2, rest: 6, cleanRest: 2,
  cleanFocus: 0.6, shield: 2.2, guardTime: 7.6, haste: 0.55,
  // The next monster of a chain walks in for this long; blocks of each slot in the bag (a charm may change it).
  walkIn: 1.2, bag: [3, 3, 3],
  // The hero's knob: a scale on the damage of every run and Special.
  play: 1,
  // Cast times: `cast` for an ordinary move, `moves` by name. A fight with a `room` is one of the menu's single fights.
  fights: {
    thornback_boar: { room: 'thornwood_path', cast: 7.2 },
    thornheart: { room: 'thornheart_hollow', cast: 7.6, moves: { 'Root Crush': 4.9, 'Bark Hide': 4.9 } },
    mossling: { cast: 7.2, moves: { 'Spore Burst': 6.5, 'Spore Puff': 7.6 } },
    bramble_bandit: { cast: 7.2, moves: { 'Dirty Trick': 7.9, Slash: 7.9 } },
    ash_imp: { cast: 7.2, moves: { Claw: 6.8, 'Cinder Spit': 7.9 } },
    barkshell_beetle: { cast: 7.2, moves: { Ram: 7.9 } },
  },
  classes: {
    warrior: {
      points: { str: 6 },
      kinds: [
        { id: 'strike', name: 'Strike', icon: 'skill_heavy_strike', dye: 0xf3a168, text: '',
          power: hit, status: 'shock', turns: [2, 2, 2], odds: normal },
        { id: 'guard', name: 'Guard', icon: 'skill_shield_bash', dye: 0x86c8dd, text: '',
          power: light, guard: [0.65, 0.48, 0.35], status: 'weaken', turns: [2, 2, 2], odds: [0, 0, 1] },
        { id: 'shout', name: 'Shout', icon: 'skill_war_cry', dye: 0xffd66b, text: '',
          status: 'war_cry', self: true, turns: [1, 2, 4], heal: [0, 0, 0.25] },
      ],
      specials: [{ id: 'breaker', name: 'Breaker', text: '', pattern: [3, 1, 2], power: [1.48], shield: true }],
      weapons: [{ id: 'sword', name: 'Sword', item: 'training_sword', text: '', swing: 2.3, power: 0.26, run: 3, bonus: 0.15 }],
      start: { kinds: ['strike', 'guard', 'shout'], special: 'breaker', weapon: 'sword', charms: [] },
      // What the chest of tier I and tier II gives, in order (job 2 fills them): { type: kind|special|weapon|charm, id }.
      chests: [[], []],
    },
    mage: {
      points: {},
      kinds: [
        { id: 'fire', name: 'Fire', icon: 'skill_ember_bolt', dye: 0xff9164, text: '',
          power: hit, element: 'fire', status: 'burn', turns: [3, 3, 3], odds: normal },
        { id: 'wind', name: 'Wind', icon: 'skill_gale', dye: 0x76d9cb, text: '',
          power: hit, element: 'wind', status: 'weaken', turns: [2, 2, 2], odds: normal },
        { id: 'support', name: 'Support', icon: 'skill_mend', dye: 0xffd978, text: '',
          heal: [0.08, 0.21, 0.42], shield: true },
      ],
      specials: [{ id: 'firestorm', name: 'Firestorm', text: '', pattern: [1, 2, 1], power: [1.6], element: 'fire',
        status: 'burn', turns: [3], extra: { status: 'weaken', turns: 2 } }],
      weapons: [{ id: 'staff', name: 'Staff', item: 'worn_staff', text: '', swing: 2.4, power: 0.27, boltHaste: true }],
      start: { kinds: ['fire', 'wind', 'support'], special: 'firestorm', weapon: 'staff', charms: [] },
      chests: [[], []],
    },
    rogue: {
      points: { dex: 2, end: 3 },
      kinds: [
        { id: 'poison', name: 'Poison', icon: 'skill_envenom', dye: 0xadd96b, text: '',
          power: light, status: 'poison', turns: [3, 3, 3], odds: sneaky },
        { id: 'cut', name: 'Cut', icon: 'skill_twin_cut', dye: 0xfe9f7e, text: '', power: hit, payoff },
        { id: 'trick', name: 'Trick', icon: 'skill_smoke_bomb', dye: 0xcbb0ee, text: '',
          power: light, status: 'evasive', self: true, turns: [1, 2, 3], odds: sneaky },
      ],
      specials: [{ id: 'ambush', name: 'Ambush', text: '', pattern: [1, 2, 3], power: [1.32], payoff, status: 'poison', turns: [3] }],
      weapons: [{ id: 'dagger', name: 'Dagger', item: 'rusty_dagger', text: '', swing: 2.1, strikes: 2, power: 0.15, singleHaste: true }],
      start: { kinds: ['poison', 'cut', 'trick'], special: 'ambush', weapon: 'dagger', charms: [] },
      chests: [[], []],
    },
  },
  // Block-only items, shared by every class (job 2 adds them): { id, name, icon, text, bag?: [n1, n2, n3], extra?: n, rule?: 'echo' }.
  charms: [],
  roads: {
    thornwood: {
      name: 'Thornwood', potions: 3,
      stops: [
        { name: 'Thornwood Path', room: 'thornwood_path', monsters: ['mossling', 'thornback_boar', 'mossling'] },
        { name: 'Deep Thornwood', room: 'thornwood_deep', monsters: ['bramble_bandit', 'ash_imp', 'barkshell_beetle'] },
      ],
      camp: { name: 'Briar Wall', room: 'briar_wall' },
      // Each tier: every monster moved `level` levels up the Spire's curve, its HP x `hp`, with the twists; then the end fight.
      tiers: [
        { level: 0, hp: 1.15, twists: [],
          end: { name: 'Thornheart Hollow', room: 'thornheart_hollow', monsters: ['thornback_boar'], elite: 'hulking' } },
        { level: 2, hp: 0.6, twists: ['fury'],
          end: { name: 'Thornheart Hollow', room: 'thornheart_hollow', monsters: ['thornheart'] } },
      ],
    },
  },
};
