// The block fight (docs/LOOP_STEP1.md). Rules: unity/Assets/Scripts/Rules/BlockFight.cs, BlockRoad.cs.
// Slots are numbered from 1, just like the recipes. Every kind, Special, weapon and charm has an `id`;
// The book shows its short job and a plain guide. Text keeps combat details for hover.
// The legacy tile uses icon. The battle background takes its colour from dye (0xRRGGBB).
// A kind's or Special's `book` is the skill whose book gives it in the main game (Rules/BlockBooks.cs): known skill,
// owned book. A level book, a story boss's sure book, a Guild rank's or the first Heroic win's (docs/BOOKS_SPEC.md).
const hit = [0.26, 0.63, 1.15];
const light = [0.18, 0.44, 0.82];
const normal = [0, 0.5, 1];
const sneaky = [0.25, 0.65, 1];
const payoff = { status: 'poison', bonus: 0.5 };
// The found kinds' numbers (runs of 1 / 2 / 3), from the step 1 brief.
const chip = [0.24, 0.58, 1.05];
const sure = [0, 0.5, 1];
// Job 2b: every run brings the next block sooner (Spark, Knives); Breaker and Warbreaker pay off on Expose.
const rush = [0.3, 0.5, 0.8];
const exposed = { status: 'expose', bonus: 0.5 };
// The mage's loop: Frost sets Chill, Wind pays on it; Wind sets Weaken, Fire pays on it; Fire sets Burn, Frost pays on it.
const loop = 0.5;
// The warrior's loop: Strike sets Shock, Guard pays on it; Guard's run of 3 sets Weaken, Strike pays on it.
const warloop = 0.5;
// Each generated kind has a passive and a choice of two additional effects.
// A path belongs to the spell, even after it moves to a different slot.
// `detail`: the sentence the spell page prints under a gift that does more than its number (the mage's three books).
type Gift = { effect: string; value: number; text: string; detail?: string };
const gift = (effect: string, value: number, text: string, detail?: string): Gift =>
  detail ? { effect, value, text, detail } : { effect, value, text };
const told = (g: Gift, detail: string): Gift => ({ ...g, detail });
// A book with a behaviour of its own: `first` is its level 1 line, `grows` the training numbers that grow with its level.
const lesson = (passive: Gift, left: Gift, right: Gift, own?: { first: string; grows: string[] }) =>
  ({ passive, paths: [left, right], ...own });
const opening = gift('opening', .2, 'Stronger first hit on each foe');
const finish = gift('finish', .12, 'More damage below half enemy HP');
const heal = gift('heal', .18, 'More healing from spells');
const guard = gift('guard', .06, 'Less damage from enemy hits');
const critical = gift('critical', .12, 'Harder critical hits');
const precision = gift('precision', .04, 'Extra critical chance');
const rally = gift('rally', .14, 'More damage below half your HP');
const dots = gift('dots', .18, 'Stronger damage over time');
const vs = (status: string, name: string) => gift('vs:' + status, .15, 'More damage against ' + name + ' foes');
const resist = (status: string, name: string) => gift('resist:' + status, .16, 'Less damage from ' + name + ' foes');
const apply = (status: string, name: string) => gift('apply:' + status, .12, 'Extra chance to apply ' + name);
const element = (id: string, name: string) => gift('element:' + id, .12, 'Stronger ' + name + ' hits');
const galeDelay = .9;
const spread = [1, 1, 2, 2, 3];
const training = {
  // A book's level comes from won fights it was played in (a turn fight trains all three carried).
  wins: [0, 1, 4, 10, 20], scale: [1, 1.15, 1.3, 1.45, 1.6], pathLevel: 2,
  // A block technique unlocks at 3. At 5 the second line adds to it. Keep each line short for the town page.
  techniqueLevel: 3,
  techniques: {
    support:     { learn: 'Excess healing guards the next hit', master: 'Support clears one harmful effect', value: .65, combo: 'Play Support at full HP before a heavy hit.' },
    spark:       { learn: 'Spark Shocks Burning or Chilled foes', master: 'Shock delays the front cast by 0.6s', value: .6, combo: 'Open with Frost or Fire. Follow with Spark for Shock.' },
    shadow_hex:  { learn: 'Hex drains HP from a rotting foe', master: 'Rot also Weakens on a Hex hit', value: .04, combo: 'Land Rot with a run, then use singles to heal.' },
    sunburst:    { learn: 'While Keen, Sunburst Marks its foe', master: 'Hit a Mark to draw the next slot', combo: 'At mastery, put the block you want after Sunburst.' },
    strike:      { learn: 'Strike Weakens Shocked foes', master: 'Hitting Weakened foes adds Shock', combo: 'Let Guard Shock an attacker, then hit it with Strike.' },
    guard:       { learn: 'A guarded hit Shocks its attacker', master: 'It also shortens Defend rest by 2s', value: 2, combo: 'Take a hit with Guard. Strike the Shocked foe.' },
    shout:       { learn: 'Join a match to the leftmost block', master: 'Gather up to three matching blocks', combo: 'Leave two Strikes apart. Shout can join them.' },
    sunder:      { learn: 'Carry Expose to one more foe', master: 'Carry Expose to the whole line', combo: 'Expose the pack before a Strike through the line.' },
    bash:        { learn: 'Guarded Bash readies a weapon hit', master: 'Iron Skin also triggers it', combo: 'Use Guard, then Bash before the next hit lands.' },
    rend:        { learn: 'Rend makes Bleed tick at once', master: 'Rend always Bleeds Exposed foes', combo: 'Try Sunder, then Rend. Repeat Rend while Bleed lasts.' },
    iron_skin:   { learn: 'Hardening clears Weaken and Blind', master: 'Also guard the next hit', value: .5, combo: 'Save a pair to clear Blind before spending a big run.' },
    rally:       { learn: 'Roar during War Cry adds Regen', master: 'It also readies Defend', combo: 'Use Shout, then Rallying Roar before War Cry ends.' },
    poison:      { learn: 'Poison jumps on death to one foe', master: 'It jumps to all surviving foes', combo: 'Finish a Poisoned foe. Cut the next one for a tick.' },
    cut:         { learn: 'Cut triggers a Poison tick', master: 'Cut Poisons Exposed foes first', combo: 'Poison first. Each Cut triggers an extra tick.' },
    trick:       { learn: 'Evade a hit to draw a block', master: 'Also Blind the attacker', combo: 'Leave space in the row before using Trick.' },
    bandage:     { learn: 'Bandage Regen cuts potion rest by 4s', master: 'Singles also grant Regen', value: 4, combo: 'Drink a potion, then use a Bandage pair.' },
    knives:      { learn: 'Critical knives cause Bleed', master: 'Marked foes always Bleed', combo: 'Try a critical hit with Knives, then Hemorrhage.' },
    expose:      { learn: 'Expose Marks an Exposed target', master: 'Poisoned foes always get Expose', combo: 'Mark with an Expose triple, then use Hemorrhage.' },
    hemorrhage:  { learn: 'Hit a Bleeding foe to drain HP', master: 'Also spread Bleed to one more foe', value: .04, combo: 'Follow a Bleed from Knives with Hemorrhage to heal.' },
    assassinate: { learn: 'A kill copies the leftmost block', master: 'Also Mark the next living foe', combo: 'Leave two Knives on the left. Kill for the third.' },
    sand_toss:   { learn: 'Sand always Blinds Poisoned foes', master: 'Sand also Exposes Blind foes', combo: 'Poison a group first. Sand Toss can Blind them all.' },
  },
  // The mage's behaviours grow with their own book's level (index = level - 1; a single number: the level it starts).
  // Fire: an explosion's share of a normal hit, and from `ignite` it sets Burn (1 turn) on every foe it hits that has none.
  // Wind: how many more foes a fresh Burn or Chill on the front is carried to. Frost: from `frostbite` a Chilled foe that
  // dies Chills the next living foe (1 turn).
  burst: [.42, .46, .52, .58, .66], ignite: 3, spread, frostbite: 3, spreadTurns: 1, galeDelay,
  // Short lines for a book's five levels (SpellProgress.Steps); {0} is the number at that level.
  words: {
    path: 'Choose a path', burst: 'Explosion {0} of a hit', ignite: 'Explosions set Burn',
    spread: 'Spreads to {0} more foes', frostbite: 'Dying Chilled foes chill the next',
  },
  books: {
    fire: lesson(gift('tick:burn', .25, 'Stronger Burn ticks', 'Burning foes explode on death and hit the pack.'),
      gift('blast', .45, 'Stronger explosions and final Burn tick'), vs('burn', 'burning'),
      { first: 'Burning foes explode on death', grows: ['burst', 'ignite'] }),
    wind: lesson(told(element('wind', 'Wind'), 'Burn and Chill on the front spread to more foes.'),
      gift('fan', .20, 'Stronger Burn ticks', 'Burn spreads through the whole pack.'),
      told(resist('chill', 'chilled'), `Wind spends Chill to delay the front cast by ${galeDelay} s.`),
      { first: `Burn and Chill spread to ${spread[0]} more foe`, grows: ['spread'] }),
    frost: lesson(gift('coldCrit', .4, 'Harder crits on Chilled foes', 'A crit on a Chilled foe Shatters.'),
      apply('chill', 'Chill'), vs('chill', 'chilled'),
      { first: 'Crits on Chilled foes Shatter', grows: ['frostbite'] }),
    support: lesson(heal, guard, rally),
    spark: lesson(element('energy', 'Energy'), precision, opening),
    shadow_hex: lesson(gift('tick:shadow_rot', .3, 'Stronger Shadow Rot ticks'), vs('shadow_rot', 'rotting'), resist('shadow_rot', 'rotting')),
    sunburst: lesson(precision, critical, element('light', 'Light')),
    strike: lesson(vs('shock', 'shocked'), opening, apply('shock', 'Shock')),
    guard: lesson(resist('weaken', 'weakened'), guard, vs('weaken', 'weakened')),
    shout: lesson(opening, rally, critical),
    sunder: lesson(vs('expose', 'exposed'), finish, resist('expose', 'exposed')),
    bash: lesson(guard, opening, precision),
    rend: lesson(gift('tick:bleed', .25, 'Stronger Bleed ticks'), vs('bleed', 'bleeding'), finish),
    iron_skin: lesson(gift('ward', .14, 'Less damage below half your HP'), heal, rally),
    rally: lesson(rally, heal, guard),
    poison: lesson(gift('tick:poison', .25, 'Stronger Poison ticks'), vs('poison', 'poisoned'), apply('poison', 'Poison')),
    cut: lesson(vs('poison', 'poisoned'), finish, critical),
    trick: lesson(critical, guard, precision),
    bandage: lesson(heal, gift('ward', .14, 'Less damage below half your HP'), dots),
    knives: lesson(precision, vs('bleed', 'bleeding'), opening),
    expose: lesson(vs('expose', 'exposed'), precision, resist('expose', 'exposed')),
    hemorrhage: lesson(dots, vs('bleed', 'bleeding'), rally),
    assassinate: lesson(finish, vs('marked', 'marked'), critical),
    sand_toss: lesson(resist('blind', 'blinded'), vs('blind', 'blinded'), guard),
  },
};
export const BLOCKS = {
  training,
  // Seconds on the fight clock. A full company keeps its places until the last attack.
  necromancy: {
    item: 'necromancer_staff', limit: 2, strikes: 3, first: 1.95, stagger: .45, interval: 1.8, power: .65,
    call: .28, ready: 1.48, maxStrikes: 4, sweep: 1.35,
  },
  // The slot determines the shot. Its book still resolves and trains on the same play.
  ranger: {
    weapon: { id: 'bow', name: 'Bow', item: 'ranger_bow', icon: 'arrow', reach: 'near',
      text: 'Mark a tough foe, pierce the line or spend marks on extra arrows.', swing: 2.4, power: .22 },
    marks: 3,
    shots: [
      { name: 'Mark', text: 'Mark the healthiest foe once per block.', power: [.20, .36, .55] },
      { name: 'Pierce', text: 'Shoot through two foes, three or the whole line.', power: [.29, .45, .68], targets: [2,3,5] },
      { name: 'Volley', text: 'One arrow per block, plus one per mark. Spends marks.', power: [.32, .32, .32] },
    ],
  },
  // Main-hand relics. A gold single resolves at full strength but costs one physical block.
  // BlockFight.Links checks the row *before* removal. Hints also appear on the loot card.
  links: {
    thornheart_blade:  { rule: 'relay', name: 'Relay', text: 'Play a triple. Your next single of another kind fires as a triple.' },
    heartwood_staff:   { rule: 'root', name: 'Deep Roots', text: 'Play a pair. A different single at the left edge fires as a triple.' },
    briar_fang:        { rule: 'pinch', name: 'Pincer', text: 'A single between two matching neighbours fires as a triple.' },
    thunderhead_maul:  { rule: 'parry', name: 'Reprisal', text: 'Time a clean Defend. Your next single fires as a triple.' },
    stormcoil_scepter: { rule: 'arc', name: 'Circuit', text: 'Play three different singles in a row. The third fires as a triple.' },
    coilfang:          { rule: 'shed', name: 'Shed Skin', text: 'Use a Special. Your next single fires as a triple.' },
    whiteout:          { rule: 'mirror', name: 'Mirror', text: 'With 4+ blocks and matching ends, an edge single fires as a triple.' },
    squall_stave:      { rule: 'gale', name: 'Crosswind', text: 'Play two different pairs in a row. Your next single fires as a triple.' },
    galecutter:        { rule: 'last', name: 'Last Word', text: 'Leave two different blocks after a pair or triple. Next single fires as a triple.' },
  },
  potion: 'health_potion', potionRest: 14,
  // The pick of three when the hero owns every book it could offer: the monster's own gold once more, times this
  // (the middle of its range; an Elite's is already x3): about 15 for a chapter 1 Elite, 70 for the Thornheart
  // (Rules/BlockBooks.cs PickGold).
  pickGold: 1,
  // The feed: 9 slots, a block every 1.5 s (1.3 s in a boss's second half), 6 to start.
  slots: 9, opening: 6, drop: 1.5, fastDrop: 1.3, fastCast: 1.2, quickCast: 4.9,
  turn: 5.2, hands: 0.45, focus: 3, slow: 0.2, refill: 0.45, unlock: 0.35,
  refund: 0.8, flow: 0.15, pocketRest: 12, defend: 1.2, rest: 6, cleanRest: 2,
  cleanFocus: 0.6, shield: 2.2, guardTime: 7.6, haste: 0.55,
  // The next monster of a line walks in for this long; blocks of each slot in the bag (a charm may change it).
  walkIn: 1.2, bag: [3, 3, 3],
  // The line of monsters (Rules/BlockFight.cs): the one in front fights, `sight` more stand in sight behind it, the rest
  // wait past the edge. A move's `reach` says who its hits land on: near (the one in front, the default), through (every
  // one in sight, `reach.through` of the hit by place: 100% / 60% / 35%) or far (a kind's run of 1 / 2 / 3 by `reach.far`,
  // a Special by `reach.farSpecial`). A status the move sets goes on every monster it hits, at its odds. A weapon swing is
  // one block: through reaches like a kind, far only the one in front.
  sight: 2,
  reach: { through: [1, 0.6, 0.35], far: [[1], [1, 0.5], [1, 0.5, 0.5]], farSpecial: [1, 1, 1] },
  // The hero's knob: a scale on the damage of every run and Special.
  play: 1,
  // What a status does in the block fight beside its story meaning (its line is shown where the fight shows statuses).
  // cast: the carrier's cast runs this much faster (-0.2 = 20% slower); taken: hits and ticks with no element deal this
  // much more to it (Expose's -25 resist reaches only hits with an element, and most block hits have none).
  statuses: {
    // Job 2b: 45% (was 20%; 35% cut monster casts a minute by 13%, short of the 15% asked), so Frost changes how often
    // the foe gets its cast off.
    chill: { text: 'Casts 45% slower and hits 15% less often.', cast: -0.45 },
    expose: { text: 'Takes 25% more damage.', taken: 0.25 },
  },
  // A monster with no entry in `fights` (the main game's every other monster) casts an ordinary move in `defaultCast`
  // seconds, a boss in `bossCast`; a wind-up or a move with no power is quick (`quickCast`), as for every monster.
  defaultCast: 7.2, bossCast: 7.6,
  // The main game's map fights, by kind: a scale on the monster's HP and damage in a block fight only (the turn-based
  // fight and the road test keep the monster's own). `guard` is a road's gate guard; an Elite keeps its monster's kind.
  main: {
    // Tuned on chapter 1 (scripts/blockrun mode=main, art/tests/loop/main/chapter1_bots.md): an everyday fight 6-14 s
    // for a good player, a Tough above it, the guard as it is, the Thornheart a real wall for a plain one.
    // `each`, `most`: the line an everyday or Tough fight brings, copies of the monster sharing its HP, about `each` HP
    // a monster, at most `most` (Rules/BlockMain.cs Line; a boss, an Elite and a mimic come alone). The line pays the
    // monster's own reward once. 45 (art/tests/loop/line): the road's rats come alone, Thornwood's monsters in twos,
    // the deeper ones in twos and threes; the plain bot spends 4-8 s a monster (the mage on the Ash Imp 12) and each fight
    // stays within 15% of its time as one monster (the gaps of the walk-ins included).
    normal: { hp: 2, damage: 1, each: 45, most: 4 },
    tough: { hp: 1.5, damage: 1, each: 45, most: 4 },
    guard: { hp: 1, damage: 1 },
    boss: { hp: 2, damage: 1.65 },
  },
  // The Spire's floors (Rules/BlockMain.cs Floor), by flight: a scale on the floor monster's HP and damage on top of `main`'s
  // numbers for its kind, block fights only (the turn-based floors keep BALANCE.tower's). A floor brings its one monster.
  // `rise`: the damage scale grows by this much a floor above the flight's first. `boss`: the Heroic boss floors' scale,
  // in place of their flight's (no rise).
  // Tuned 2026-12-14 (scripts/blockrun mode=tower, art/tests/loop/spire): each class as the flight opens, the best build he
  // owns for each floor, the plain bot, aiming at TOWER_SPEC's bands (a flight's floors 1-4 90%+, 5-8 55-85%, 9 30-60%,
  // its boss 20-45%). Less HP and more damage than the map (the spec: hard from damage, not HP): a floor is 20-130 s.
  tower: {
    thornwood: { hp: 0.7, damage: 1.75, rise: 0.04 },
    fen: { hp: 0.7, damage: 1.9, rise: 0 },
    frostfang: { hp: 0.7, damage: 1.3, rise: 0 },
    boss: { hp: 1, damage: 0.95 },
    // Relative to the flight or boss. Budget for shells, healing and potion bans.
    floor_7:  { hp: 0.92, damage: 1.10 },
    floor_8:  { hp: 0.90, damage: 0.81 },
    floor_9:  { hp: 0.87, damage: 1.04 },
    floor_10: { hp: 0.72, damage: 0.83 },
    floor_15: { hp: 0.50, damage: 0.50 },
    floor_17: { hp: 0.74, damage: 0.92 },
    floor_19: { hp: 0.89, damage: 1.05 },
    floor_20: { hp: 0.62, damage: 0.80 },
    floor_23: { hp: 0.64, damage: 1.21 },
    floor_24: { hp: 0.80, damage: 1.10 },
    floor_25: { hp: 0.71, damage: 1.04 },
    floor_26: { hp: 0.78, damage: 1.42 },
    floor_27: { hp: 0.79, damage: 0.98 },
    floor_28: { hp: 0.60, damage: 0.80 },
    floor_30: { hp: 0.51, damage: 0.65 },
  },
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
      // hits: one number on the class's own kinds' and Specials' hits (BlockClass.Hits), set with the weapon kinds above so the
      // class's own weapon wins the Thornheart as before.
      hits: 0.8,
      points: { str: 6 },
      kinds: [
        { id: 'strike', name: 'Strike', job: 'Cut through a line', guide: 'Cut through the line. Shock makes your next hits stronger.', icon: 'skill_heavy_strike', dye: 0xf3a168, text: 'Through. Runs may Shock; harder on a Weakened foe.', reach: 'through',
          power: hit, status: 'shock', turns: [2, 2, 2], odds: normal,
          payoff: { status: 'weaken', bonus: warloop } },
        { id: 'guard', name: 'Guard', job: 'Soften a hit', guide: 'Soften the next blow. A triple also weakens the enemy.', icon: 'skill_iron_skin', dye: 0x86c8dd, text: 'Near. Softens a blow; a run of 3 Weakens; harder if Shocked.', reach: 'near',
          power: light, guard: [0.65, 0.48, 0.35], status: 'weaken', turns: [2, 2, 2], odds: [0, 0, 1],
          payoff: { status: 'shock', bonus: warloop } },
        { id: 'shout', name: 'Shout', job: 'Hit harder', guide: 'Make your attacks stronger. A triple also heals you.', icon: 'skill_war_cry', dye: 0xffd66b, text: 'You hit 30% harder; a run of 3 heals you too.',
          status: 'war_cry', self: true, turns: [1, 2, 4], heal: [0, 0, 0.25] },
        { id: 'sunder', name: 'Sunder', job: 'Open their guard', guide: 'Expose the front enemy with a triple so hits hurt more.', book: 'sunder', icon: 'skill_sunder', dye: 0xe57fa8, text: 'Near. A run of 2 may Expose the foe, a run of 3 always does.', reach: 'near',
          power: chip, status: 'expose', turns: [3, 3, 3], odds: sure },
        { id: 'bash', name: 'Bash', job: 'Delay attacks', guide: 'A pair delays an attack. A triple copies the leftmost block.', book: 'shield_bash', icon: 'skill_shield_bash', dye: 0x9d8fd8, weave: 'copy', text: 'Near, Blunt. Delay on runs. x3 copies the leftmost block.', reach: 'near',
          // Job 5: its own hits, chip x0.9 (was chip): with chip the plain bot won the tier II road 16 points more than the start.
          power: [0.22, 0.52, 0.95], blunt: true, delay: [0, 1.5, 3.5] },
        // Batch 1 of docs/BOOKS_SPEC.md (pick of three only for now). Rend: Strike's numbers, Bleed in place of Shock.
        { id: 'rend', name: 'Rend', job: 'Cause Bleed', guide: 'Make enemies bleed with a triple. Hit Exposed foes harder.', icon: 'bk_rend', dye: 0xf6c7b6, text: 'Near. Runs may Bleed the foe; harder on an Exposed foe.', reach: 'near',
          power: hit, status: 'bleed', turns: [3, 3, 3], odds: normal, payoff: { status: 'expose', bonus: 0.5 } },
        // Iron Skin: Trick's hits, the hero takes 40% less while it lasts. Bots (chapter 1, in Shout's slot, 200 fights): Trick's
        // turns and odds won the plain bot's Thornheart 18-21 points more than the start; 1 / 1 / 2 turns and no single-block
        // chance keep it within 3.
        { id: 'iron_skin', name: 'Iron Skin', job: 'Reduce damage', guide: 'Use a triple to harden your armor and take less damage.', book: 'iron_skin', icon: 'bk_iron_skin', dye: 0xd6a77a, text: 'Near. Runs of 2 or 3 harden you; harder on a Weakened foe.', reach: 'near',
          power: light, status: 'iron_skin', self: true, turns: [1, 1, 2], odds: [0, 0.65, 1], payoff: { status: 'weaken', bonus: 0.5 } },
        // Batch 2: a small heal, and a run of 2 or 3 drops 1 or 2 blocks of the first kind (`bring`). Bots (chapter 1, in
        // Shout's slot, 200 fights): with Bandage's heals and Regen the plain bot won the Thornheart 50 points more than the
        // start; no Regen and 2 / 5 / 8% keep it within 8.
        { id: 'rally', name: 'Rallying Roar', job: 'Heal and draw', guide: 'Heal yourself. A pair or triple also deals your first spell.', book: 'rallying_roar', icon: 'skill_rallying_roar', dye: 0x9fd88a,
          text: 'Heals a little; runs of 2-3 drop 1-2 of your first kind.',
          heal: [0.02, 0.05, 0.08], bring: [0, 1, 2] },
      ],
      specials: [
        // Both warrior Specials pay off on Expose (Sunder sets it up), like Ambush on Poison.
        { id: 'breaker', name: 'Breaker', job: 'Strike and shield', guide: 'Shield yourself and land a heavy blow on an Exposed foe.', icon: 'skill_skull_splitter', text: 'Near. A big hit and a short shield; 50% harder if Exposed.', reach: 'near', pattern: [3, 1, 2], power: [1.48], shield: true,
          payoff: exposed },
        { id: 'warbreaker', name: 'Warbreaker', job: 'Finish the weak', guide: 'Hit harder when the front foe has half its health or less.', icon: 'skill_titans_wrath', text: 'Through. A big hit: 35% harder at half HP, 50% if Exposed.', reach: 'through',
          pattern: [1, 3, 1], power: [1.65], low: 0.35, payoff: exposed },
        // Batch 2: Breaker's hit, Blunt, down the line; Weakens them, the front one's cast back 2 s (Death Mark's). The list's
        // earth is dropped: the Thornheart resists earth 75 and the plain bot won it 18-20 points less than with Breaker.
        // Plain at 1.48 it won 11 more at level 5; 1.4 keeps it within 6.
        { id: 'earthshaker', name: 'Earthshaker', job: 'Stall the line', guide: 'Weaken the line and push back the front attack.', book: 'earthshaker', icon: 'skill_earthshaker', text: 'Through, Blunt. Weakens them; the cast back 2 s.', reach: 'through',
          pattern: [2, 1, 2], power: [1.4], blunt: true, status: 'weaken', turns: [2], delay: [2],
          payoff: { status: 'chill', bonus: 0.5 } },
      ],
      weapons: [
        // Weapon kinds even (any class holds any kind, 2026-12-13): powers set by the bots against the Thornheart so no kind
        // beats a class's own weapon by more than 10 points and none falls more than about 17 below it (art/tests/loop/even).
        { id: 'sword', name: 'Sword', item: 'training_sword', icon: 'sword', text: 'Swings go through. A run of 3 hits 15% harder.', reach: 'through', swing: 2.3, power: 0.36, run: 3, bonus: 0.15 },
        // Slower, heavier swings. Its item has the sword's damage roll.
        { id: 'axe', name: 'Axe', item: 'briar_axe', icon: 'claw', text: 'Near. Slow, heavy swings. A run of 2 hits 50% harder.', reach: 'near', swing: 3.0, power: 0.38, run: 2, bonus: 0.5 },
        // BOOKS_SPEC section 4: the axe's rhythm, Blunt; Bash's push on a run of 3, on the weapon.
        { id: 'maul', name: 'Maul', item: 'iron_maul', icon: 'skill_heavy_strike', text: 'Near, Blunt. A run of 3 also pushes the cast back 1 s.', reach: 'near',
          // Power by the bots against the Thornheart (2026-12-14): with it no class is 10 points above its own weapon or 17 below.
          swing: 3.0, power: 0.475, blunt: true, delay: 1 },
      ],
      start: { kinds: ['strike', 'guard', 'shout'], special: 'breaker', weapon: 'sword', charms: [] },
      // What the chest of tier I and tier II gives, in order: { type: kind|special|weapon|charm, id }.
      chests: [
        [{ type: 'kind', id: 'bash' }, { type: 'charm', id: 'heavy_pouch' }, { type: 'charm', id: 'scouts_horn' }],
        [{ type: 'weapon', id: 'axe' }, { type: 'special', id: 'warbreaker' }, { type: 'kind', id: 'sunder' }, { type: 'charm', id: 'echo_stone' }],
      ],
    },
    mage: {
      hits: 1.07,
      points: {},
      kinds: [
        { id: 'fire', name: 'Fire', job: 'Burn enemies', guide: 'Burn foes with a triple. Burning foes explode when they die.', icon: 'skill_ember_bolt', dye: 0xff9164, text: 'Fire, far. Runs may Burn; harder on a Weakened foe.', reach: 'far',
          power: hit, element: 'fire', status: 'burn', turns: [3, 3, 3], odds: normal,
          payoff: { status: 'weaken', bonus: loop } },
        { id: 'wind', name: 'Wind', job: 'Weaken a line', guide: 'Hit the whole line. A triple weakens enemy attacks.', icon: 'skill_gale', dye: 0x76d9cb, text: 'Wind, through. Runs may Weaken; harder on a Chilled foe.', reach: 'through',
          power: hit, element: 'wind', status: 'weaken', turns: [2, 2, 2], odds: normal,
          payoff: { status: 'chill', bonus: loop } },
        { id: 'support', name: 'Support', job: 'Heal and shield', guide: 'Heal yourself. Play three together for a shield too.', icon: 'skill_mend', dye: 0xffd978, text: 'Heals you; a run of 3 also shields you.',
          heal: [0.08, 0.21, 0.42], shield: true },
        { id: 'frost', name: 'Frost', job: 'Slow attacks', guide: 'Slow enemy attacks with Chill. A triple groups your blocks.', book: 'frost_lance', icon: 'skill_frost_lance', dye: 0x9cc4ff, weave: 'sort', text: 'Ice, far. May Chill. Hits harder on Burn. x3 groups blocks.', reach: 'far',
          // Job 2b: hits x0.75 (was 0.26 / 0.63 / 1.1) for the stronger Chill: the plain bot's tier II road stays near the start's.
          power: [0.2, 0.47, 0.83], element: 'ice', status: 'chill', turns: [2, 2, 2], odds: sure,
          payoff: { status: 'burn', bonus: loop } },
        { id: 'spark', name: 'Spark', job: 'Draw faster', guide: 'Fire bolts down the line and get your next block sooner.', book: 'spark_chain', icon: 'skill_spark_chain', dye: 0xc8a2ff, text: 'Energy, through, 2 to 4 hits; the next block comes sooner.', reach: 'through',
          power: [0.13, 0.21, 0.29], hits: [2, 3, 4], element: 'energy', haste: rush },
        // Batch 1: Fire's numbers in dark, Shadow Rot in place of Burn.
        { id: 'shadow_hex', name: 'Shadow Hex', job: 'Lower resistance', guide: 'A triple inflicts Rot, dealing damage and lowering resistance.', book: 'shadow_hex', icon: 'bk_shadow_hex', dye: 0xc9b8e8, text: 'Dark, far. Runs may rot the foe; harder on a Weakened foe.', reach: 'far',
          power: hit, element: 'dark', status: 'shadow_rot', turns: [3, 3, 3], odds: normal, payoff: { status: 'weaken', bonus: 0.5 } },
        // Batch 2: Fire's numbers in light; Keen (+25% crit) on himself; after a run of 3 the next block is a Sunburst (`echo`).
        { id: 'sunburst', name: 'Sunburst', job: 'More critical hits', guide: 'A triple raises critical chance and draws Sunburst next.', book: 'sunburst', icon: 'skill_sunburst', dye: 0xe8a33a, text: 'Light, near. May make you Keen; a run of 3 brings another.', reach: 'near',
          power: hit, element: 'light', status: 'focus', self: true, turns: [2, 2, 2], odds: normal, echo: true,
          payoff: { status: 'shadow_rot', bonus: 0.5 } },
      ],
      specials: [
        { id: 'firestorm', name: 'Firestorm', job: 'Burn and weaken', guide: 'Burn the whole line and weaken enemy attacks.', icon: 'skill_cataclysm', text: 'Through. A fire hit that Burns and Weakens the foe.', reach: 'through', pattern: [1, 2, 1], power: [1.6], element: 'fire',
          status: 'burn', turns: [3], extra: { status: 'weaken', turns: 2 } },
        // Firestorm's ice twin (same numbers): owned with Frost (`with`), never offered alone (Rules/BlockBooks.cs). In no chest.
        { id: 'icestorm', name: 'Icestorm', job: 'Slow and weaken', guide: 'Slow the whole line and weaken enemy attacks.', icon: 'el_ice', text: 'Through. An ice hit that Chills and Weakens the foe.', reach: 'through', pattern: [1, 2, 1], power: [1.6], element: 'ice',
          with: 'frost',
          status: 'chill', turns: [3], extra: { status: 'weaken', turns: 2 } },
        { id: 'meteor', name: 'Meteor', job: 'Refill Focus', guide: 'Burn the front enemy and recover Focus for slow motion.', book: 'meteor', icon: 'skill_meteor', text: 'Near. A big fire hit that Burns, and 1 s of Focus back.', reach: 'near', pattern: [1, 2, 3], power: [1.85], element: 'fire',
          status: 'burn', turns: [3], focus: [1] },
        // Batch 1: Firestorm's hit in water, Support's run-of-2 heal, then Regen.
        { id: 'tidal_wave', name: 'Tidal Wave', job: 'Heal over time', guide: 'Heal now and over time. Hit Burning enemies harder.', book: 'tidal_wave', icon: 'bk_tidal_wave', text: 'Water, through. Heals you, adds Regen; harder if Burning.', reach: 'through',
          pattern: [2, 3, 2], power: [1.6], element: 'water', heal: [0.21], status: 'regen', self: true, turns: [2],
          payoff: { status: 'burn', bonus: 0.5 } },
        // Batch 2: four bolts of energy down the line; Shock. Meteor's 1.85 as 4 x 0.46 won the Thornheart 11 points less
        // than Firestorm at level 4 (200 fights); 4 x 0.5 keeps it within 6.
        { id: 'thunderstorm', name: 'Thunderstorm', job: 'Shock the line', guide: 'Shock the line with four bolts. Chilled foes take bigger hits.', book: 'thunderstorm', icon: 'skill_thunderstorm', text: 'Energy, through. Four bolts that Shock; harder if Chilled.', reach: 'through',
          pattern: [2, 1, 2], power: [0.5], hits: [4], element: 'energy', status: 'shock', turns: [2],
          payoff: { status: 'chill', bonus: 0.5 } },
      ],
      weapons: [
        { id: 'staff', name: 'Staff', item: 'worn_staff', icon: 'spark', text: 'Near. A bolt that lands brings the next block sooner.', reach: 'near', swing: 2.4, power: 0.22, boltHaste: true },
        // Quick, light bolts. Its item has the staff's damage in one hand.
        { id: 'wand', name: 'Wand', item: 'briar_wand', icon: 'star', text: 'Near. Quick bolts. A Special drops 2 of your first kind.', reach: 'near', swing: 1.5, power: 0.175, burst: 2 },
        // BOOKS_SPEC section 4: the staff's rhythm; Meteor's Focus back on a run of 3 or a Special, on the weapon.
        { id: 'orb', name: 'Orb', item: 'glass_orb', icon: 'status_focus', text: 'Near. A run of 3 or a Special gives 0.5 s of Focus back.', reach: 'near',
          // Power by the bots (2026-12-14): the staff's bolt haste is worth far more than the Orb's Focus, so its bolts are heavier.
          swing: 2.4, power: 0.385, focus: 0.5 },
      ],
      start: { kinds: ['fire', 'wind', 'support'], special: 'firestorm', weapon: 'staff', charms: [] },
      chests: [
        [{ type: 'kind', id: 'frost' }, { type: 'charm', id: 'heavy_pouch' }, { type: 'charm', id: 'scouts_horn' }],
        [{ type: 'weapon', id: 'wand' }, { type: 'special', id: 'meteor' }, { type: 'kind', id: 'spark' }, { type: 'charm', id: 'echo_stone' }],
      ],
    },
    rogue: {
      hits: 1.26,
      points: { dex: 2, end: 3 },
      kinds: [
        { id: 'poison', name: 'Poison', job: 'Poison enemies', guide: 'A triple poisons up to three foes for damage over time.', icon: 'skill_envenom', dye: 0xadd96b, text: 'Far. A light hit that may Poison; a run of 3 always does.', reach: 'far',
          power: light, status: 'poison', turns: [3, 3, 3], odds: sneaky },
        { id: 'cut', name: 'Cut', job: 'Punish Poison', guide: 'Use after Poison or Expose to hit the front enemy harder.', icon: 'skill_twin_cut', dye: 0xfe9f7e, text: 'Near. Hits 50% harder on a Poisoned or Exposed foe.', reach: 'near', power: hit, payoff, also: ['expose'] },
        { id: 'trick', name: 'Trick', job: 'Evade hits', guide: 'A triple helps you dodge incoming attacks for longer.', icon: 'skill_smoke_bomb', dye: 0xcbb0ee, text: 'Near. A light hit that may make you Evasive.', reach: 'near',
          power: light, status: 'evasive', self: true, turns: [1, 2, 3], odds: sneaky },
        { id: 'bandage', name: 'Bandage', job: 'Heal over time', guide: 'Heal now. A pair or triple keeps healing you over time.', book: 'bandage', icon: 'skill_bandage', dye: 0xf0e4c8, text: 'Heals you; a run of 2 or 3 adds Regen.',
          // The brief's 7 / 15 / 24% won the plain bot's tier II road 82% against the start's 40%: brought near (job 2).
          heal: [0.05, 0.1, 0.16], status: 'regen', self: true, turns: [0, 2, 3], odds: [0, 1, 1] },
        { id: 'knives', name: 'Knives', job: 'Hit many times', guide: 'Throw several blades. A triple also draws both other spells.', book: 'fan_of_knives', icon: 'skill_fan_of_knives', dye: 0x93aec4, weave: 'deal', text: 'Through. 2–5 hits, faster draw. x3 adds both other kinds.', reach: 'through',
          power: [0.13, 0.21, 0.23], hits: [2, 3, 5], haste: rush },
        { id: 'expose', name: 'Expose', job: 'Amplify damage', guide: 'Set up bigger hits on one foe. A triple guarantees Expose.', book: 'expose_weakness', icon: 'skill_expose_weakness', dye: 0xffbd45, text: 'Near. A run of 2 may Expose the foe, a run of 3 always does.', reach: 'near',
          power: [0.22, 0.52, 0.98], status: 'expose', turns: [3, 3, 3], odds: [0, 0.6, 1] },
        // Batch 1: Poison's numbers, Bleed in place of Poison.
        { id: 'hemorrhage', name: 'Hemorrhage', job: 'Cause Bleed', guide: 'You can cause Bleed. Hit a Marked foe harder.', book: 'hemorrhage', icon: 'bk_hemorrhage', dye: 0xe8c8d8, text: 'Near. A light hit that may Bleed; harder on a Marked foe.', reach: 'near',
          power: light, status: 'bleed', turns: [3, 3, 3], odds: sneaky, payoff: { status: 'marked', bonus: 0.5 } },
        // Batch 1: Strike's numbers, Marked in place of Shock. Bots (chapter 1, in Cut's slot): Strike's hits won the plain
        // bot's Thornheart 15 points more than the start; Sunder's (chip) keep it within 10.
        { id: 'assassinate', name: 'Assassinate', job: 'Punish Bleed', guide: 'Hit Bleeding enemies harder. A triple marks the target.', book: 'assassinate', icon: 'bk_assassinate', dye: 0xf2dca0, text: 'Near. Runs may Mark the foe; harder on a Bleeding foe.', reach: 'near',
          power: chip, status: 'marked', turns: [2, 2, 2], odds: normal, payoff: { status: 'bleed', bonus: 0.5 } },
        // Batch 2: Trick's numbers, but the Blind goes on the foes down the line, 10.4 / 10.4 / 15.6 s (Trick's 5.2 s for a
        // run of 1 won the Thornheart 10 points less than Trick at level 4). From a pick only.
        { id: 'sand_toss', name: 'Sand Toss', job: 'Blind the line', guide: 'Sand can blind a whole line. Hit Poisoned foes harder.', icon: 'bk_sand_toss', dye: 0xc9a66b, text: 'Through. A light spray that may Blind; harder if Poisoned.', reach: 'through',
          power: light, status: 'blind', turns: [2, 2, 3], odds: sneaky, payoff },
      ],
      specials: [
        { id: 'ambush', name: 'Ambush', job: 'Exploit Poison', guide: 'Hit harder after Poison, then poison the enemy again.', icon: 'skill_assassinate', text: 'Near. Hits harder on a Poisoned foe, then Poisons it.', reach: 'near', pattern: [1, 2, 3], power: [1.32], payoff, status: 'poison', turns: [3] },
        { id: 'death_mark', name: 'Death Mark', job: 'Mark and delay', guide: 'Delay the front attack and mark the foe for bigger hits.', book: 'death_mark', icon: 'skill_death_mark', text: 'Near. A big hit; Marks the foe and pushes its cast back 2 s.', reach: 'near', pattern: [1, 3, 1], power: [1.5],
          status: 'marked', turns: [4], delay: [2] },
        // Batch 2: a dark hit; Evasive, and the next 2 blocks drop at once (`pull`). Death Mark's 1.5 won the Thornheart
        // 14-17 points more than Ambush (the pull is worth a lot); 1.0 keeps it within 9.
        { id: 'shadowstep', name: 'Shadowstep', job: 'Evade and draw', guide: 'Dodge more attacks and draw two blocks immediately.', book: 'shadowstep', icon: 'skill_shadowstep', text: 'Dark, near. Evasive; the next 2 blocks drop now.', reach: 'near',
          pattern: [2, 1, 2], power: [1.0], element: 'dark', status: 'evasive', self: true, turns: [2], pull: [2],
          payoff: { status: 'marked', bonus: 0.5 } },
      ],
      weapons: [{ id: 'dagger', name: 'Dagger', item: 'rusty_dagger', icon: 'fast', text: 'Through. Two strikes; a single block brings the next sooner.', reach: 'through', swing: 2.1, strikes: 2, power: 0.08, singleHaste: true },
        // BOOKS_SPEC section 4: the dagger's rhythm, thrown (its single-block haste is worth more than Poison, so its strikes are lighter). status / odds / turns: a dart that lands may set the status (rolled per dart).
        { id: 'darts', name: 'Darts', item: 'darts', icon: 'arrow', text: 'Far. Two darts; one that lands may Poison (25%).', reach: 'far',
          swing: 2.1, strikes: 2, power: 0.15, status: 'poison', odds: 0.25, turns: 3 },
      ],
      start: { kinds: ['poison', 'cut', 'trick'], special: 'ambush', weapon: 'dagger', charms: [] },
      // Tier II brings Darts, the rogue's second weapon kind (BOOKS_SPEC section 4; Knives stood in before and is now a book only).
      chests: [
        [{ type: 'kind', id: 'bandage' }, { type: 'charm', id: 'heavy_pouch' }, { type: 'charm', id: 'scouts_horn' }],
        [{ type: 'weapon', id: 'darts' }, { type: 'special', id: 'death_mark' }, { type: 'kind', id: 'expose' }, { type: 'charm', id: 'echo_stone' }],
      ],
    },
  },
  // Block-only items, shared by every class: { id, name, icon, text, bag?: [n1, n2, n3], extra?: n, rule?: 'echo' }.
  // extra: that many blocks of slot 1 end every stop's opening, from outside the bag, in place of that many drawn ones
  // (job 5: the opening keeps its count; on top of it the warrior's plain bot won the tier II road 21 points more).
  charms: [
    // Job 5: 4 / 3 / 2 was tried and dropped (it kept little of the play change and the mage was still over); the plain bot's numbers stay as measured.
    { id: 'heavy_pouch', name: 'Heavy Pouch', icon: 'bag', text: 'The bag holds 5 of your first kind and 1 of your third.', bag: [5, 3, 1] },
    { id: 'scouts_horn', name: "Scout's Horn", icon: 'more', text: 'Every stop opens with a pair of your first kind.', extra: 2 },
    { id: 'echo_stone', name: 'Echo Stone', icon: 'mark', text: 'After a run of 3, the next block is the same kind.', rule: 'echo' },
  ],
  // Paper defeats, visual only. Seconds, hole radius as a fraction of the shorter side,
  // and forward travel in design pixels. The smaller pieces clear the next body's path sooner.
  defeat: { cut: 0.46, tear: 0.53, smallTime: 0.76, hole: 0.24, smallHole: 0.31, throwPx: 184, smallThrowPx: 114 },
  // The opening (Rules/OpeningRun.cs): two stages the game starts in, played by a fixed mage (Heartwood Staff; Fire, Wind,
  // Frost). Not the line rules above: monsters stream in. Each sets out far past the right edge and is in the line (hit by
  // through and far shots, by place) from then on; the line holds at most `cap` (the front one and those on the way). The
  // next sets out `every` s after the last group began, `packGap` s after the one before it in a pack, and at once while
  // fewer than `least` are alive. Each starts its own cast on departure and keeps it when the front changes.
  // The opening and the mage's later block fights share a draw clock. Spending the last tile keeps its place.
  // `drop`: seconds per tile. `counter`: bonus tiles for a timed Defend against a pack.
  // `small`: a small one is drawn this size and hits this hard (`smallHit`). Each stage: `cast` scales
  // every cast time; `start` monsters are in the line at the start; `hand` the first six blocks; `roster` in order, a `big`
  // one with its `hp`, or a pack of `small` ones with theirs (`hps`). The fixed seed makes Retry deal the same fight.
  stream: {
    drop: 0.5, counter: 2, cap: 5, least: 3, every: 1.65, packGap: 0.32, small: 0.88, smallHit: 0.5,
    // Seconds between the first swings of identical monsters setting out together, and time to reach the hero.
    stagger: 0.19, approach: 1.85,
    // After the opening, a regular encounter here is a patrol (Rules/BlockMain.cs Start): the met monster, its HP x `hp`,
    // the only one that pays, and the zone's own monsters in `waves`. The first wave walks in with it; each later one sets
    // out `every` s after the wave before it (at once if the line is empty; never more than `cap` in the line).
    // `followerHp` scales the followers' HP, `cast` every cast time. `leaderHp`: a met monster's own scale (the Ash Imp
    // shrugs off Fire, so at 2.5 it took the plain bot 11 s alone; the aim is at most about 8 s a monster).
    patrols: {
      thornwood: { hp: 2.5, followerHp: 1.8, cast: .72, every: 4,
        waves: [['mossling', 'mossling'], ['thornback_boar', 'mossling', 'mossling'], ['thornback_boar', 'mossling', 'thornback_boar', 'mossling']] },
      thornwood_deep: { hp: 2.5, leaderHp: { ash_imp: 1.5 }, followerHp: 1, cast: .85, every: 4,
        waves: [['bramble_bandit', 'ash_imp'], ['barkshell_beetle', 'bramble_bandit', 'thornback_boar'], ['ash_imp', 'bramble_bandit']] },
      bramble_hideout: { hp: 2.5, followerHp: 1.15, cast: .7, every: 4,
        waves: [['bramble_bandit', 'thornback_boar'], ['bramble_bandit', 'bramble_bandit', 'thornback_boar'], ['bramble_bandit', 'thornback_boar', 'bramble_bandit']] },
    },
    // The quick feed (a block every `drop` s, every map fight once Thornwood is cleared) makes a story boss much shorter
    // than the slow feed it was set for: there its HP and damage are scaled again (BlockMain.Start). Warrior and rogue
    // fight on the slow feed and never see it.
    // Set by the bots 2026-12-16 (OpeningReport.Thornheart): the route mage wins the Thornheart about 80% at level 4 (bridge
    // skipped), 93% at level 5, a 40 s fight (the slow feed's rates were about 70 / 95).
    // `eliteHp`: an Elite there leads its zone's patrol (alone where there is none) at its HP and damage times these, its HP
    // also times its monster's `leaderHp` share (the Ash Imp 1.5 / 2.5). x9 / 1.5 made the Elite a sponge (2026-12-16).
    fast: { bossHp: 4.5, bossDamage: 1, eliteHp: 3, eliteDamage: 1.25 },
    // Staff wind-up on a quick follow-up, as a fraction of the full animation.
    quickGather: 0.42,
    // The camera shows more road while the HUD stays at full size. Keep the mage and road at these screen coordinates.
    zoom: 0.76, heroX: 202, floorY: 480,
    // Start the pack at these screen positions. Reinforcement, contact and knockback distances are on the road.
    startX: 910, startGap: 112, beyond: 142, contact: 151, push: 335,
    // Nothing dies unseen: one that set out less than `unseen` s ago (still past the right edge) can be hurt, never below
    // `floor` HP; it walks in hurt. At most `bigs` big ones stand in the line at once (so the whole line fits on screen).
    // A small one casts in `smallCast` of the time. A healthy big one never holds the next pack back.
    spare: true, floor: 1, unseen: 0.5, bigs: 2, smallCast: 0.6,
    reach: { through: [1, 0.6, 0.35, 0.25, 0.2], far: [[1], [1, 0.5], [1, 0.5, 0.5]], farSpecial: [1, 1, 1, 1, 1] },
    // The first mage is level 1. The bridge follows the XP from a first Thornwood clear (level 3, books at 2).
    // `cast` and `hit` set by the bots 2026-12-16 (OpeningReport.Stages): Thornwood about 99% for the plain bot with 60% HP
    // left and hit in nearly every run; the bridge about 90% with half his HP left.
    stages: {
      wood: {
        name: 'Thornwood', art: 'bg_wave_wood', seed: 556, cast: 0.62, hit: 0.78, start: 3, hand: [1, 1, 2, 1, 3, 2],
        roster: [
          { small: ['hedge_pixie', 'hedge_pixie', 'hedge_pixie'], hps: [9, 12, 14] },
          { big: 'thornback_boar', hp: 150 },
          { small: ['mossling', 'mossling', 'mossling'], hps: [18, 18, 18] },
          { big: 'bramble_bandit', hp: 165 },
          { small: ['hedge_pixie', 'mossling', 'hedge_pixie'], hps: [14, 18, 14] },
          { big: 'barkshell_beetle', hp: 175 },
          { small: ['mossling', 'hedge_pixie', 'mossling', 'hedge_pixie'], hps: [30, 24, 30, 24] },
          { big: 'thornback_boar', hp: 185 },
          { big: 'bramble_bandit', hp: 200 },
        ],
      },
      bridge: {
        name: 'The bridge', art: 'bg_wave_bridge', seed: 811, cast: 0.65, hit: 1.1, start: 3, hand: [1, 1, 2, 1, 3, 2],
        roster: [
          { small: ['hedge_pixie', 'hedge_pixie', 'mossling'], hps: [14, 14, 18] },
          { big: 'bramble_bandit', hp: 215 },
          { small: ['ash_imp', 'ash_imp', 'ash_imp'], hps: [15, 15, 15] },
          { big: 'thornback_boar', hp: 230 },
          { small: ['mossling', 'hedge_pixie', 'mossling'], hps: [44, 30, 44] },
          { big: 'barkshell_beetle', hp: 245 },
          { small: ['ash_imp', 'hedge_pixie', 'ash_imp', 'mossling'], hps: [34, 34, 34, 46] },
          { big: 'hedge_troll', hp: 275 },
          { big: 'bramble_bandit', hp: 265 },
        ],
      },
    },
  },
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
