/**
 * Playtest step 4, the fight, through the TypeScript rules (src/game/Battle.ts), run like the other headless checks:
 *   npx rolldown scripts/fight_check.ts -p node -f esm -o .sim/fight_check.mjs && node .sim/fight_check.mjs
 * 1. The potion rule (`Battle.itemRest`, `BALANCE.itemRest`): every item keeps the turn (nothing ticks: turn
 *    count, statuses, cooldowns, the monster's next move), the first, second and third in one fight; then items rest:
 *    refused while resting, back on exactly turn T + rest, a turn lost to a stun counts; rest 0 = no rest; a new fight
 *    starts with items ready; a tower "No Potions" floor refuses.
 * 2. The Attack preview (`expectedAttackHit`) against the mean of real landed, non-crit Attacks over many seeds.
 * Each preview case is written to unity/Assets/Tests/EditMode/attack_preview_cases.json; the Unity test
 * (FightStep4Tests.cs) checks the C# preview gives the very same number and repeats both checks in C#.
 */
import { writeFileSync } from 'node:fs';
import { BALANCE } from '../src/config';
import { db } from '../src/data/db';
import type { ClassId } from '../src/data/types';
import { Battle } from '../src/game/Battle';
import { CHAPTER_STARTS, applyChapterStart } from '../src/game/cheats';
import { Player } from '../src/game/Player';
import { seeded } from '../src/game/rng';
import { floorMonster } from '../src/game/Tower';

const OUT = 'unity/Assets/Tests/EditMode/attack_preview_cases.json';

function check(ok: boolean, what: string): void {
  if (!ok) throw new Error(`FAILED: ${what}`);
  console.log(`ok   ${what}`);
}

function hero(cls: ClassId, chapter: number, weapon?: string, perks?: string[]): Player {
  const p = Player.createNew('Check', cls);
  if (chapter > 1) applyChapterStart(p, CHAPTER_STARTS.find((s) => s.chapter === chapter)!);
  if (weapon) {
    const g = p.makeGear(weapon);
    p.data.gear.push(g);
    p.equip(g.uid);
  }
  if (perks) {
    p.data.perks = [...perks];
    p.restoreFull();
  }
  return p;
}

// --- 1. The potion rule ---
{
  const REST = 3;
  // A warrior with Sunder (Expose on the monster, a cooldown) on the Bogmother: Sunder first, then a potion every time
  // items are back. Each potion keeps the turn and nothing ticks; then the items rest REST of his turns.
  let done = 0;
  for (let seed = 1; seed <= 200 && done < 20; seed++) {
    const p = hero('warrior', 2);
    p.data.learned = ['sunder'];
    p.data.loadout = ['sunder'];
    p.data.inventory = [];
    p.addItem('health_potion', 3);
    p.restoreFull();
    const b = new Battle(p, db.monster('bogmother'), seeded(seed));
    b.itemRest = REST;
    b.enemy.hp = b.enemy.maxHp = 1e6;
    b.useSkill('sunder');
    const expose = b.statuses('enemy').find((s) => s.def.id === 'expose');
    if (b.isOver || !expose) continue;
    let ok = true;
    for (let k = 1; k <= 3 && ok; k++) {
      p.data.hp = Math.max(1, Math.round(p.maxHp * 0.3));
      const before = { turn: b.turn, expose: expose.turns, cooldown: b.cooldownLeft('sunder'), intent: b.intent, enemyHp: b.enemy.hp, potions: p.countItem('health_potion'), hp: p.hp };
      check(b.itemRestLeft === 0 && b.canUseItem('health_potion'), `seed ${seed}: items ready before potion ${k}`);
      const e = b.useItem('health_potion');
      check(e.length === 1 && e[0].kind === 'heal' && e[0].free === true, `seed ${seed}: potion ${k} is one heal event that keeps the turn`);
      check(b.state === 'player_turn' && b.turn === before.turn, `seed ${seed}: potion ${k}: the turn goes on (turn ${b.turn})`);
      check(expose.turns === before.expose && b.cooldownLeft('sunder') === before.cooldown, `seed ${seed}: potion ${k}: statuses and cooldowns didn't tick`);
      check(b.intent === before.intent && b.enemy.hp === before.enemyHp, `seed ${seed}: potion ${k}: the monster didn't act or pick a new move`);
      check(p.hp > before.hp && p.countItem('health_potion') === before.potions - 1 && b.itemsUsed === k, `seed ${seed}: potion ${k} healed and is used up`);
      check(b.itemRestLeft === REST && !b.canUseItem('health_potion') && b.useItem('health_potion').length === 0, `seed ${seed}: potion ${k}: items rest ${REST}, a second drink is refused`);
      // He still acts this turn; then the rest counts down once per turn of his, and items are back on turn T + REST.
      const drunkOn = b.turn;
      for (let t = 0; t < REST; t++) {
        p.data.hp = p.maxHp;
        b.defend();
        if (b.isOver) break;
        const left = REST - (b.turn - drunkOn);
        if (b.itemRestLeft !== left) ok = false;
        p.data.hp = Math.max(1, Math.round(p.maxHp * 0.3));
        const can = b.canUseItem('health_potion');
        if (left > 0 ? can : p.countItem('health_potion') > 0 && !can) ok = false;
      }
      if (b.isOver) {
        ok = false;
        break;
      }
      check(ok && b.turn === drunkOn + REST && b.itemRestLeft === 0, `seed ${seed}: potion ${k}: back on turn ${drunkOn} + ${REST}`);
    }
    if (!ok) continue;
    done++;
  }
  check(done >= 10, `potion rule checked on ${done} seeds`);

  // A lost turn (stun) counts: drunk on turn 0 with rest 2, his turn 1 is lost to a stun, and items are back on turn 2.
  {
    const p = hero('mage', 1);
    p.addItem('health_potion', 3);
    const b = new Battle(p, db.monster('mossling'), seeded(21));
    b.itemRest = 2;
    b.enemy.hp = b.enemy.maxHp = 1e6;
    p.data.hp = 5;
    b.useItem('health_potion');
    check(b.itemRestLeft === 2, 'stun: rest 2 after the drink');
    // Put a stun on the hero (2 turns: the end of this one counts one off): his next turn is lost, and it counts as one
    // of the rest's turns.
    (b.statuses('player') as { def: unknown; turns: number; fresh: boolean; tick: number }[]).push({ def: db.status('stun'), turns: 2, fresh: false, tick: 0 });
    p.data.hp = p.maxHp;
    const turn = b.turn;
    const ev = b.defend();
    check(ev.some((e) => e.kind === 'stunned' && e.side === 'player'), 'stun: his next turn was lost');
    check(b.turn === turn + 1 && b.itemRestLeft === 0 && b.canUseItem('health_potion') === p.hp < p.maxHp, 'stun: the lost turn counted, items are back');
  }

  // Rest 0: no rest (for tests): two potions in one turn, neither ends it.
  const p0 = hero('mage', 1);
  p0.addItem('health_potion', 2);
  const b0 = new Battle(p0, db.monster('mossling'), seeded(7));
  b0.itemRest = 0;
  p0.data.hp = 5;
  const e0 = b0.useItem('health_potion');
  p0.data.hp = 5;
  const e1 = b0.useItem('health_potion');
  check(b0.turn === 0 && e0.length === 1 && e1.length === 1 && b0.itemsUsed === 2 && b0.itemRestLeft === 0, 'rest 0: two potions in one turn, the turn goes on');

  // The rest is per fight: a new fight starts with items ready, and with the game's own number.
  const p1 = hero('rogue', 1);
  p1.addItem('health_potion', 3);
  const b1 = new Battle(p1, db.monster('mossling'), seeded(9));
  p1.data.hp = 5;
  b1.useItem('health_potion');
  check(b1.itemRestLeft === BALANCE.itemRest, `first fight: items rest ${BALANCE.itemRest} (BALANCE.itemRest)`);
  const b2 = new Battle(p1, db.monster('mossling'), seeded(10));
  check(b2.itemRestLeft === 0 && b2.itemRest === BALANCE.itemRest, 'next fight: items ready again');

  // A tower floor with No Potions refuses every item.
  const pt = hero('warrior', 2);
  pt.addItem('health_potion', 2);
  const bt = new Battle(pt, floorMonster(8), seeded(11));
  pt.data.hp = 5;
  const held = pt.countItem('health_potion');
  check(bt.enemy.def.tower?.noItems === true, 'floor 8 has No Potions');
  check(!bt.canUseItem('health_potion') && bt.useItem('health_potion').length === 0 && bt.itemRestLeft === 0, 'No Potions: refused');
  check(pt.countItem('health_potion') === held && bt.turn === 0, 'No Potions: nothing drunk, no turn spent');
}

// --- 2. The Attack preview ---
interface PreviewCase {
  name: string;
  cls: ClassId;
  chapter: number;
  weapon?: string;
  perks?: string[];
  monster: string;
  /** The TypeScript preview's numbers at the fight's start. */
  perHit: number;
  total: number;
  effect: string | null;
  absorbed: boolean;
  element: string | null;
  /** Mean of real landed non-crit first Attacks (TypeScript), over `hits` of them; null when absorbed. */
  real: number | null;
  hits: number;
}

const CASES: Omit<PreviewCase, 'perHit' | 'total' | 'effect' | 'absorbed' | 'element' | 'real' | 'hits'>[] = [
  { name: 'warrior, starter sword, mossling', cls: 'warrior', chapter: 1, monster: 'mossling' },
  { name: 'mage, Ember Wand, mossling (weak to Fire)', cls: 'mage', chapter: 2, weapon: 'ember_wand', monster: 'mossling' },
  { name: 'mage, Ember Wand, mire toad (resists Fire)', cls: 'mage', chapter: 2, weapon: 'ember_wand', monster: 'mire_toad' },
  { name: 'mage, Ember Wand, ash imp (immune to Fire)', cls: 'mage', chapter: 2, weapon: 'ember_wand', monster: 'ash_imp' },
  { name: 'mage, Ember Wand, ember salamander (absorbs Fire)', cls: 'mage', chapter: 2, weapon: 'ember_wand', monster: 'ember_salamander' },
  { name: 'warrior, millstone crab (armored)', cls: 'warrior', chapter: 2, monster: 'millstone_crab' },
  { name: 'rogue, drift wolf', cls: 'rogue', chapter: 3, monster: 'drift_wolf' },
  { name: 'rogue, Cinder Fang, Old Snowmaw (Frost Shell)', cls: 'rogue', chapter: 3, weapon: 'cinder_fang', monster: 'old_snowmaw' },
  { name: 'warrior, First Blood, mire toad (first hit bonus)', cls: 'warrior', chapter: 2, perks: ['first_blood'], monster: 'mire_toad' },
  { name: 'mage, frostbinder', cls: 'mage', chapter: 3, monster: 'frostbinder' },
];

const out: PreviewCase[] = [];
for (const c of CASES) {
  let real = 0;
  let n = 0;
  let preview = null as ReturnType<Battle['expectedAttackHit']> | null;
  for (let seed = 1; seed <= 3000; seed++) {
    const p = hero(c.cls, c.chapter, c.weapon, c.perks);
    const b = new Battle(p, db.monster(c.monster), seeded(seed));
    b.enemy.hp = b.enemy.maxHp = 1e7;
    const exp = b.expectedAttackHit();
    if (!preview) preview = exp;
    if (exp.perHit !== preview.perHit) throw new Error(`${c.name}: the preview moved between fresh fights`);
    const hit = b.attack().find((e) => e.kind === 'hit' && e.source === 'player' && e.moveId === 'attack');
    if (!hit || hit.kind !== 'hit' || hit.crit || hit.absorbed) continue;
    real += hit.damage;
    n++;
  }
  const pv = preview!;
  const mean = pv.absorbed ? null : real / Math.max(1, n);
  if (mean !== null) {
    check(n > 1000, `${c.name}: ${n} clean hits`);
    check(Math.abs(mean - pv.perHit) <= 0.75, `${c.name}: preview ${pv.perHit}, real mean ${mean.toFixed(2)}`);
  } else check(pv.total === 0, `${c.name}: absorbed, preview total 0`);
  out.push({ ...c, perHit: pv.perHit, total: pv.total, effect: pv.effect ?? null, absorbed: pv.absorbed, element: pv.element ?? null, real: mean, hits: n });
}
// The immune case reads 0, the absorbing one says so, the weak one says weak.
check(out[3].perHit === 0 && out[3].effect === 'immune', 'immune: 0 dmg');
check(out[4].absorbed, 'absorbing monster: absorbed');
check(out[1].effect === 'weak' && out[1].perHit > out[0].perHit / 2, 'weak spot: said');

writeFileSync(OUT, JSON.stringify(out, null, 1));
console.log(`${OUT}: ${out.length} preview cases`);
