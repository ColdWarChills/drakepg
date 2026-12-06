/**
 * Playtest step 4, the fight, through the TypeScript rules (src/game/Battle.ts), run like the other headless checks:
 *   npx rolldown scripts/fight_check.ts -p node -f esm -o .sim/fight_check.mjs && node .sim/fight_check.mjs
 * 1. The free item (`Battle.freeItems`, `BALANCE.freeItems`): the fight's first item keeps the turn (nothing ticks: turn
 *    count, statuses, cooldowns, the monster's next move), the second costs it, 0 is the old rule, a new fight starts
 *    with a free one again, a tower "No Potions" floor refuses.
 * 2. The Attack preview (`expectedAttackHit`) against the mean of real landed, non-crit Attacks over many seeds.
 * Each preview case is written to unity/Assets/Tests/EditMode/attack_preview_cases.json; the Unity test
 * (FightStep4Tests.cs) checks the C# preview gives the very same number and repeats both checks in C#.
 */
import { writeFileSync } from 'node:fs';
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

// --- 1. The free item ---
{
  // A warrior with Sunder (Expose on the monster, a cooldown) on the Bogmother: Sunder first, then the potions.
  let done = 0;
  for (let seed = 1; seed <= 200 && done < 20; seed++) {
    const p = hero('warrior', 2);
    p.data.learned = ['sunder'];
    p.data.loadout = ['sunder'];
    p.data.inventory = [];
    p.addItem('health_potion', 3);
    p.restoreFull();
    const b = new Battle(p, db.monster('bogmother'), seeded(seed));
    b.freeItems = 1;
    b.enemy.hp = b.enemy.maxHp = 1e6;
    b.useSkill('sunder');
    const expose = b.statuses('enemy').find((s) => s.def.id === 'expose');
    if (b.isOver || !expose) continue;
    p.data.hp = Math.max(1, Math.round(p.maxHp * 0.3));
    const before = { turn: b.turn, expose: expose.turns, cooldown: b.cooldownLeft('sunder'), intent: b.intent, enemyHp: b.enemy.hp, potions: p.countItem('health_potion'), hp: p.hp };
    check(b.freeItemsLeft === 1, `seed ${seed}: one free item before any is used`);
    const first = b.useItem('health_potion');
    check(first.length === 1 && first[0].kind === 'heal' && first[0].free === true, `seed ${seed}: the first potion is one free heal event`);
    check(b.state === 'player_turn' && b.turn === before.turn, `seed ${seed}: the turn goes on (turn ${b.turn})`);
    check(expose.turns === before.expose && b.cooldownLeft('sunder') === before.cooldown, `seed ${seed}: statuses and cooldowns didn't tick`);
    check(b.intent === before.intent && b.enemy.hp === before.enemyHp, `seed ${seed}: the monster didn't act or pick a new move`);
    check(p.hp > before.hp && p.countItem('health_potion') === before.potions - 1, `seed ${seed}: the potion healed and is used up`);
    check(b.freeItemsLeft === 0 && b.itemsUsed === 1 && b.freeItemsUsed === 1, `seed ${seed}: the free one is spent`);
    p.data.hp = Math.max(1, Math.round(p.maxHp * 0.3));
    const second = b.useItem('health_potion');
    check(second[0].kind === 'heal' && !(second[0] as { free?: true }).free && second.length > 1, `seed ${seed}: the second potion costs the turn (${second.length} events)`);
    check(b.turn === before.turn + 1 && b.itemsUsed === 2 && b.freeItemsUsed === 1, `seed ${seed}: the turn count moved once`);
    done++;
  }
  check(done >= 10, `free item checked on ${done} seeds`);

  // Number 0: today's rule, the first potion already costs the turn.
  const p0 = hero('mage', 1);
  p0.addItem('health_potion', 2);
  const b0 = new Battle(p0, db.monster('mossling'), seeded(7));
  b0.freeItems = 0;
  p0.data.hp = 5;
  check(b0.freeItemsLeft === 0, 'number 0: no free item');
  const e0 = b0.useItem('health_potion');
  check(b0.turn === 1 && e0.length > 1 && !(e0[0] as { free?: true }).free, 'number 0: the first potion ends the turn');

  // The count is per fight: the next fight has its free item again.
  const p1 = hero('rogue', 1);
  p1.addItem('health_potion', 3);
  const b1 = new Battle(p1, db.monster('mossling'), seeded(9));
  b1.freeItems = 1;
  p1.data.hp = 5;
  b1.useItem('health_potion');
  check(b1.freeItemsLeft === 0, 'first fight: the free one is spent');
  const b2 = new Battle(p1, db.monster('mossling'), seeded(10));
  b2.freeItems = 1;
  check(b2.freeItemsLeft === 1, 'next fight: a free one again');

  // A tower floor with No Potions refuses every item, free or not.
  const pt = hero('warrior', 2);
  pt.addItem('health_potion', 2);
  const bt = new Battle(pt, floorMonster(8), seeded(11));
  bt.freeItems = 1;
  pt.data.hp = 5;
  const held = pt.countItem('health_potion');
  check(bt.enemy.def.tower?.noItems === true, 'floor 8 has No Potions');
  check(!bt.canUseItem('health_potion') && bt.useItem('health_potion').length === 0 && bt.freeItemsLeft === 0, 'No Potions: refused, no free tag');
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
