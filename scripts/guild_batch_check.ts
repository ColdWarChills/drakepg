/**
 * The Guild's batch hand-in (src/game/Guild.ts: turnInHunts / turnInAllHunts) through the TypeScript side, run like the
 * other headless checks:
 *   npx rolldown scripts/guild_batch_check.ts -p node -f esm -o .sim/guild_batch_check.mjs && node .sim/guild_batch_check.mjs
 * Each case checks that the payout card's totals equal what the hero gets (XP, gold, rank points; testing rates at 1)
 * and is written to unity/Assets/Tests/EditMode/guild_batch_cases.json, which the Unity test (GuildBatchTests.cs) runs
 * through the C# rules, so the two rule sets cannot drift apart.
 */
import { writeFileSync } from 'node:fs';
import { cheats } from '../src/game/cheats';
import { huntDef, huntPointsAt, pointsToNext, rankId, turnInAllHunts, turnInHunts } from '../src/game/Guild';
import { Player, xpToNext } from '../src/game/Player';

const OUT = 'unity/Assets/Tests/EditMode/guild_batch_cases.json';

interface Case {
  name: string;
  rank: number;
  points: number;
  keys: string[];
  /** Hand them in with "Hand in all" (every finished hunt) instead of by key. */
  all?: boolean;
}

const CASES: Case[] = [
  { name: 'one hunt', rank: 0, points: 0, keys: ['kill:thornback_boar'] },
  // Three at E with no rank gained: 1 + 1 + 0 of 4.
  { name: 'three, no rank', rank: 1, points: 0, keys: ['elite:mossling', 'elite:thornback_boar', 'gather:thornwood'], all: true },
  // The corner: the second hunt fills F's bar, the third still pays its F chip (1, not 0 at E).
  { name: 'three, ranks up mid-batch', rank: 0, points: 0, keys: ['elite:mossling', 'elite:thornback_boar', 'kill:mossling'], all: true },
  // Two ranks in one batch: 2 + 3 + 3 = 8 points, F (3) then E (4), 1 left at D.
  { name: 'two ranks at once', rank: 0, points: 2, keys: ['kill:mire_toad', 'kill:spark_wisp'] },
];

/** XP earned so far, counting the levels (data.xp is only what's into the current level). */
function totalXp(p: Player): number {
  let sum = p.data.xp;
  for (let l = 1; l < p.level; l++) sum += xpToNext(l);
  return sum;
}

function hero(c: Case): Player {
  const p = Player.createNew('Batch', 'warrior');
  p.data.guild.rank = c.rank;
  p.data.guild.points = c.points;
  p.data.guild.hunts = c.keys.map((key) => {
    const h = huntDef(key)!;
    if (h.kind === 'gather') p.addItem(h.itemId!, h.count);
    return { key, count: h.kind === 'gather' ? 0 : h.count };
  });
  return p;
}

cheats.rates = 1;
const failures: string[] = [];
const results: Record<string, unknown>[] = [];
for (const c of CASES) {
  const p = hero(c);
  const before = { xp: totalXp(p), gold: p.data.gold, level: p.level, rank: p.data.guild.rank, points: p.data.guild.points };
  const batch = c.all ? turnInAllHunts(p) : turnInHunts(p, c.keys);
  if (!batch) {
    failures.push(`${c.name}: nothing handed in`);
    continue;
  }
  const fail = (what: string) => failures.push(`${c.name}: ${what}`);
  if (batch.hunts.length !== c.keys.length) fail(`${batch.hunts.length} hunts handed in, want ${c.keys.length}`);
  // The rows add up to the totals.
  const sum = (f: (h: (typeof batch.hunts)[number]) => number) => batch.hunts.reduce((a, h) => a + f(h), 0);
  if (sum((h) => h.huntXp) !== batch.xp) fail('XP rows do not add up');
  if (sum((h) => h.huntGold) !== batch.gold) fail('gold rows do not add up');
  if (sum((h) => h.points) !== batch.points) fail('point rows do not add up');
  // Each row pays its own XP and gold, and the points its chip showed at the press.
  for (const h of batch.hunts) {
    if (h.huntXp !== h.hunt.xp || h.huntGold !== h.hunt.gold) fail(`${h.hunt.key} paid ${h.huntXp} XP ${h.huntGold} g, want ${h.hunt.xp} / ${h.hunt.gold}`);
    if (h.points !== huntPointsAt(before.rank, h.hunt)) fail(`${h.hunt.key} paid ${h.points} pts, its chip said ${huntPointsAt(before.rank, h.hunt)}`);
  }
  // What the hero got equals the card.
  if (totalXp(p) - before.xp !== batch.xp) fail(`hero XP +${totalXp(p) - before.xp}, card +${batch.xp}`);
  if (p.data.gold - before.gold !== batch.gold + batch.promotionGold) fail(`hero gold +${p.data.gold - before.gold}, card +${batch.gold} + ${batch.promotionGold}`);
  if (p.level - before.level !== batch.levelsGained) fail(`levels +${p.level - before.level}, card +${batch.levelsGained}`);
  // Rank points: before + earned, less each promotion's cost, is where the bar ends.
  let rank = before.rank;
  let points = before.points + batch.points;
  const ranks: string[] = [];
  while (points >= pointsToNext(rank) && pointsToNext(rank) > 0) {
    points -= pointsToNext(rank);
    rank += 1;
    ranks.push(rankId(rank));
  }
  if (p.data.guild.rank !== rank || p.data.guild.points !== points) fail(`rank ${p.data.guild.rank}/${p.data.guild.points}, want ${rank}/${points}`);
  if (ranks.join() !== batch.promotions.join()) fail(`promotions ${batch.promotions.join()}, want ${ranks.join()}`);
  if (p.data.guild.hunts.length !== 0) fail('hunts left after the hand-in');
  results.push({
    name: c.name, rank: c.rank, points: c.points, keys: c.keys, all: !!c.all,
    rows: batch.hunts.map((h) => ({ key: h.hunt.key, xp: h.huntXp, gold: h.huntGold, points: h.points })),
    xp: batch.xp, gold: batch.gold, earned: batch.points, promotions: batch.promotions, promotionGold: batch.promotionGold,
    levelsGained: batch.levelsGained, rankAfter: p.data.guild.rank, pointsAfter: p.data.guild.points,
  });
  console.log(`${c.name.padEnd(28)} +${batch.xp} XP +${batch.gold} g +${batch.points} pts ${batch.promotions.join('') || '-'} (+${batch.promotionGold} g) Lv +${batch.levelsGained} -> rank ${rankId(p.data.guild.rank)} ${p.data.guild.points}`);
}

writeFileSync(OUT, JSON.stringify(results, null, 2) + '\n');
console.log(`${results.length} results written to ${OUT}`);
if (failures.length) {
  console.log(`FAILED:\n  ${failures.join('\n  ')}`);
  process.exit(1);
}
console.log('all guild batch checks pass');
