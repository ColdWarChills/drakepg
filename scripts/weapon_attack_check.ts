/**
 * The weapon's kind on the plain Attack (`BALANCE.weaponAttack`, `attackRule` in src/game/Items.ts), through the
 * TypeScript rules, run like the other headless checks:
 *   npx rolldown scripts/weapon_attack_check.ts -p node -f esm -o .sim/weapon_attack_check.mjs && node .sim/weapon_attack_check.mjs
 * A dagger's two strikes are each rolled (hit, crit, damage); its special fires at most once per Attack; a miss on one
 * strike still lets the other land; a staff's MP comes on a landed Attack only (not a miss, not absorbed, never above
 * max); the preview equals the mean of real Attacks; a sword (and a dagger with the rule off) is unchanged.
 * The C# twin is unity/Assets/Tests/EditMode/WeaponAttackTests.cs.
 */
import { BALANCE } from '../src/config';
import { db } from '../src/data/db';
import type { ClassId, MonsterDef } from '../src/data/types';
import { Battle, type BattleEvent } from '../src/game/Battle';
import { CHAPTER_STARTS, applyChapterStart } from '../src/game/cheats';
import { Player } from '../src/game/Player';
import { seeded } from '../src/game/rng';

function check(ok: boolean, what: string): void {
  if (!ok) throw new Error(`FAILED: ${what}`);
  console.log(`ok   ${what}`);
}

function hero(cls: ClassId, chapter: number, weapon?: string): Player {
  const p = Player.createNew('Check', cls);
  if (chapter > 1) applyChapterStart(p, CHAPTER_STARTS.find((s) => s.chapter === chapter)!);
  if (weapon) {
    const g = p.makeGear(weapon);
    p.data.gear.push(g);
    p.equip(g.uid);
  }
  p.restoreFull();
  return p;
}

function fight(p: Player, monster: string | MonsterDef, seed: number): Battle {
  const b = new Battle(p, typeof monster === 'string' ? db.monster(monster) : monster, seeded(seed));
  b.enemy.hp = b.enemy.maxHp = 1e7;
  return b;
}

/** The hero's own events of an Attack (the monster's reply cut off). */
function mine(events: BattleEvent[]): BattleEvent[] {
  const end = events.findIndex((e) => 'source' in e && e.source === 'enemy');
  return (end < 0 ? events : events.slice(0, end)).filter((e) => !('target' in e && e.target === 'player'));
}

const strikesOf = (events: BattleEvent[]) => events.filter((e) => (e.kind === 'hit' || e.kind === 'miss') && e.source === 'player' && e.moveId === 'attack');

// --- 1. A dagger: two strikes, each rolled ---
{
  check(BALANCE.weaponAttack.dagger.strikes === 2, 'a dagger strikes twice');
  let both = 0, missHit = 0, hitMiss = 0, oneCrit = 0, differ = 0;
  for (let seed = 1; seed <= 3000; seed++) {
    const b = fight(hero('rogue', 2), 'mire_toad', seed);
    const s = strikesOf(b.attack());
    if (s.length !== 2) throw new Error(`seed ${seed}: ${s.length} strikes`);
    const [a, c] = s;
    if (a.kind === 'hit' && c.kind === 'hit') {
      both++;
      if (a.crit !== c.crit) oneCrit++;
      if (!a.crit && !c.crit && a.damage !== c.damage) differ++;
    } else if (a.kind === 'miss' && c.kind === 'hit') missHit++;
    else if (a.kind === 'hit' && c.kind === 'miss') hitMiss++;
  }
  check(both > 2000, `both strikes land in ${both} of 3000`);
  check(missHit > 20 && hitMiss > 20, `a miss on one strike, the other lands: miss-hit ${missHit}, hit-miss ${hitMiss}`);
  check(oneCrit > 50, `crit rolled per strike: one of two crits in ${oneCrit} Attacks`);
  check(differ > 500, `damage rolled per strike: different non-crit strikes in ${differ} Attacks`);
}

// --- 2. The special: at most once per Attack ---
{
  const proc = db.item('cinder_fang');
  if (proc.type !== 'weapon' || !proc.proc) throw new Error('cinder_fang has no special');
  let fired = 0, landedAny = 0;
  for (let seed = 1; seed <= 3000; seed++) {
    const p = hero('rogue', 2, 'cinder_fang');
    const b = fight(p, 'mossling', seed);
    const events = mine(b.attack());
    const procs = events.filter((e) => 'moveId' in e && e.moveId === 'proc').length;
    const statuses = events.filter((e) => e.kind === 'status' && e.target === 'enemy').length;
    if (strikesOf(events).some((e) => e.kind === 'hit')) landedAny++;
    if (procs > 0) fired++;
    if (procs > (proc.proc.hits ?? 1) || statuses > (proc.proc.applies?.length ?? 0)) throw new Error(`seed ${seed}: the special fired ${procs} times, ${statuses} statuses`);
  }
  check(fired > 100, `Cinder Fang's ${proc.proc.name} fired in ${fired} Attacks, never more than once`);
  console.log(`     rate: ${(fired / landedAny * 100).toFixed(1)}% of Attacks that landed a strike (its chance per Attack, rolled once)`);
}

// --- 3. A staff's MP: on a landed Attack only ---
{
  let given = 0, missed = 0;
  for (let seed = 1; seed <= 1000; seed++) {
    const p = hero('mage', 1);
    p.data.mp = 1;
    const b = fight(p, 'mossling', seed);
    const events = mine(b.attack());
    const s = strikesOf(events);
    const boons = events.filter((e) => e.kind === 'boon');
    if (s.length !== 1) throw new Error(`seed ${seed}: a staff struck ${s.length} times`);
    if (s[0].kind === 'hit') {
      if (boons.length !== 1 || boons[0].kind !== 'boon' || boons[0].boon !== 'weaponMp' || boons[0].mp !== BALANCE.weaponAttack.rodMp) throw new Error(`seed ${seed}: landed, no MP`);
      if (p.mp !== 1 + BALANCE.weaponAttack.rodMp) throw new Error(`seed ${seed}: MP ${p.mp}`);
      given++;
    } else {
      if (boons.length || p.mp !== 1) throw new Error(`seed ${seed}: a miss gave MP`);
      missed++;
    }
  }
  check(given > 800 && missed > 10, `staff: +${BALANCE.weaponAttack.rodMp} MP on ${given} landed Attacks, none on ${missed} misses`);
  // Full MP: nothing over max, no event.
  const full = hero('mage', 1);
  const bf = fight(full, 'mossling', 3);
  const ef = mine(bf.attack());
  check(!ef.some((e) => e.kind === 'boon') && full.mp === full.maxMp, 'staff at full MP: no MP over max, no event');
  // A wand absorbed by a Fire monster: no MP.
  let absorbed = 0;
  for (let seed = 1; seed <= 200; seed++) {
    const p = hero('mage', 2, 'ember_wand');
    p.data.mp = 1;
    const b = fight(p, 'ember_salamander', seed);
    const events = mine(b.attack());
    if (strikesOf(events).some((e) => e.kind === 'hit' && e.absorbed)) {
      absorbed++;
      if (events.some((e) => e.kind === 'boon')) throw new Error(`seed ${seed}: an absorbed hit gave MP`);
    }
  }
  check(absorbed > 100, `wand absorbed by the Ember Salamander: no MP in ${absorbed} Attacks`);
  // A sword gives none.
  const w = hero('warrior', 1);
  w.data.mp = 1;
  check(!mine(fight(w, 'mossling', 5).attack()).some((e) => e.kind === 'boon'), 'sword: no MP');
}

// --- 4. The preview equals the mean of real Attacks (a dagger) ---
for (const [name, cls, chapter, weapon, monster] of [
  ['rogue, starter dagger, mossling', 'rogue', 1, undefined, 'mossling'],
  ['rogue, drift wolf', 'rogue', 3, undefined, 'drift_wolf'],
  ['rogue, Cinder Fang, Old Snowmaw (Frost Shell)', 'rogue', 3, 'cinder_fang', 'old_snowmaw'],
] as [string, ClassId, number, string | undefined, string][]) {
  let preview = null as ReturnType<Battle['expectedAttackHit']> | null;
  let sum = 0, n = 0, strikeSum = 0, strikes = 0;
  for (let seed = 1; seed <= 4000; seed++) {
    const b = fight(hero(cls, chapter, weapon), monster, seed);
    preview ??= b.expectedAttackHit();
    const s = strikesOf(b.attack());
    for (const e of s) if (e.kind === 'hit' && !e.crit) {
      strikeSum += e.damage;
      strikes++;
    }
    if (s.length === 2 && s.every((e) => e.kind === 'hit' && !e.crit)) {
      sum += s.reduce((t, e) => t + (e.kind === 'hit' ? e.damage : 0), 0);
      n++;
    }
  }
  const pv = preview!;
  check(pv.hits === 2, `${name}: the preview shows 2 strikes`);
  check(Math.abs(sum / n - pv.total) <= 1, `${name}: preview total ${pv.total}, real mean of two landed strikes ${(sum / n).toFixed(2)} (${n})`);
  if (!pv.differ) check(Math.abs(strikeSum / strikes - pv.perHit) <= 0.75, `${name}: preview per strike ${pv.perHit}, real ${(strikeSum / strikes).toFixed(2)}`);
}

// --- 4b. First Blood (the opener): the dagger's opening Attack counts once, so both strikes carry it ---
{
  const firstAttack = (weapon: string | undefined, perk: boolean, strikes = BALANCE.weaponAttack.dagger.strikes) => {
    const saved = BALANCE.weaponAttack.dagger.strikes;
    BALANCE.weaponAttack.dagger.strikes = strikes;
    let sum = 0, both = 0, bothOpened = 0, preview = 0;
    for (let seed = 1; seed <= 4000; seed++) {
      const p = hero('rogue', 3, weapon);
      p.data.perks = perk ? ['first_blood'] : [];
      const b = fight(p, 'drift_wolf', seed);
      if (seed === 1) preview = b.expectedAttackHit().total;
      const s = strikesOf(b.attack());
      for (const e of s) if (e.kind === 'hit') sum += e.damage;
      if (s.length === 2 && s.every((e) => e.kind === 'hit')) {
        both++;
        if (s.every((e) => e.kind === 'hit' && e.opener)) bothOpened++;
      }
    }
    BALANCE.weaponAttack.dagger.strikes = saved;
    return { mean: sum / 4000, both, bothOpened, preview };
  };
  const plain = firstAttack(undefined, false);
  const opened = firstAttack(undefined, true);
  check(opened.both > 2000 && opened.bothOpened === opened.both, `First Blood: both strikes of the opening dagger Attack carry it (${opened.bothOpened} of ${opened.both})`);
  const gain = opened.mean / plain.mean - 1;
  check(Math.abs(gain - 0.4) < 0.03, `First Blood on the opening dagger Attack: +${(gain * 100).toFixed(1)}% (the perk's +40%, as for one hit)`);
  check(Math.abs(opened.preview / plain.preview - 1.4) < 0.06, `the preview shows it too: ${plain.preview} -> ${opened.preview}`);
  const one = firstAttack(undefined, true, 1);
  const oneBase = firstAttack(undefined, false, 1);
  check(Math.abs(one.mean / oneBase.mean - 1.4) < 0.03, `with the rule off (one strike) it is the same +${((one.mean / oneBase.mean - 1) * 100).toFixed(1)}%`);
}

// --- 5. A sword is unchanged; a dagger with the rule off is the old single hit ---
{
  const logs = (cls: ClassId, monster: string) => {
    const out: string[] = [];
    for (let seed = 1; seed <= 300; seed++) {
      const p = hero(cls, 2);
      p.data.mp = 0; // room for a staff's MP
      const b = new Battle(p, db.monster(monster), seeded(seed));
      for (let t = 0; t < 30 && !b.isOver; t++) out.push(...b.attack().map((e) => JSON.stringify(e)));
    }
    return out.join('|');
  };
  const sword = logs('warrior', 'bramble_bandit');
  const dagger = logs('rogue', 'bramble_bandit');
  const staff = logs('mage', 'bramble_bandit');
  const saved = { ...BALANCE.weaponAttack.dagger, rodMp: BALANCE.weaponAttack.rodMp };
  BALANCE.weaponAttack.dagger.strikes = 1;
  BALANCE.weaponAttack.rodMp = 0;
  const swordOff = logs('warrior', 'bramble_bandit');
  const daggerOff = logs('rogue', 'bramble_bandit');
  const staffOff = logs('mage', 'bramble_bandit');
  BALANCE.weaponAttack.dagger.strikes = saved.strikes;
  BALANCE.weaponAttack.rodMp = saved.rodMp;
  check(sword === swordOff, 'sword: 300 fights of Attacks the same with the weapon rules on and off');
  check(dagger !== daggerOff, 'dagger: the rule changes its fights');
  // Attacks only (no spell spends MP): the staff's fights are the same but for its MP events.
  const noMp = staff.split('|').filter((e) => !e.includes('"weaponMp"'));
  check(staff !== staffOff && noMp.join('|') === staffOff, 'staff: the same fights plus its MP events');
  // With the rule off a dagger's Attack is one strike again.
  BALANCE.weaponAttack.dagger.strikes = 1;
  const one = strikesOf(fight(hero('rogue', 2), 'mire_toad', 1).attack()).length;
  BALANCE.weaponAttack.dagger.strikes = saved.strikes;
  check(one === 1, 'dagger with strikes 1: one plain strike');
}
console.log('weapon attack checks done');
