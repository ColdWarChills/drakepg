/**
 * Level skills arrive as books, one at a time (save v23; src/game/Books.ts): the TypeScript rules checked. The same cases
 * as Unity's LevelBookTests.cs. Run: npx rolldown scripts/level_books_check.ts -p node -f esm -o .sim/level_books_check.mjs
 * && node .sim/level_books_check.mjs
 */
import { BALANCE, SAVE_VERSION } from '../src/config';
import { db } from '../src/data/db';
import type { ClassId } from '../src/data/types';
import { canRead, fightOver, handOverLevelBook, learnLevelSkills, levelBookDue, readBook, spellbook } from '../src/game/Books';
import { applyChapterStart, CHAPTER_STARTS } from '../src/game/cheats';
import { Player, xpToNext } from '../src/game/Player';
import { readSave } from '../src/game/SaveSystem';

const failures: string[] = [];
let checks = 0;
function check(ok: boolean, what: string): void {
  checks++;
  if (!ok) failures.push(what);
}

function hero(cls: ClassId, level: number): Player {
  const p = Player.createNew('Check', cls);
  while (p.level < level) p.addXp(xpToNext(p.level));
  return p;
}
const ids = (p: Player) => p.knownSkills.map((s) => s.id);
const book = (id: string) => `book_${id}`;
const wins = (p: Player, n: number) => {
  for (let i = 0; i < n; i++) fightOver(p, 'victory');
};

// A new hero of each class knows one skill, and no book is due at level 1.
for (const cls of ['warrior', 'mage', 'rogue'] as ClassId[]) {
  const p = Player.createNew('Check', cls);
  check(ids(p).length === 1, `${cls}: a new hero knows ${ids(p).join(', ')}`);
  check(handOverLevelBook(p) === null, `${cls}: a book at level 1`);
}

// Reaching a level hands over one book; reading it teaches the skill.
{
  const p = hero('warrior', 2);
  check(ids(p).join() === 'heavy_strike', `warrior L2 knows ${ids(p)} before the book`);
  const s = handOverLevelBook(p);
  check(s?.id === 'second_wind' && p.countItem(book('second_wind')) === 1, `warrior L2 hand-over: ${s?.id}`);
  check(handOverLevelBook(p) === null, 'a second book while one is unread');
  check(readBook(p, book('second_wind')) === 'ok' && p.knowsSkill('second_wind'), 'reading the level book');
  check(p.data.bookWait === BALANCE.books.levelWait, `bookWait after the read: ${p.data.bookWait}`);
}

// Two skills due at the same level come one after the other, with the wait between; it counts won fights only.
for (const cls of ['mage', 'rogue'] as ClassId[]) {
  const p = hero(cls, 2);
  const [first, second] = db.class(cls).skills.filter((s) => s.level === 2).map((s) => s.skillId);
  check(handOverLevelBook(p)?.id === first, `${cls}: first L2 book`);
  readBook(p, book(first));
  for (const state of ['defeat', 'fled', 'escaped']) fightOver(p, state);
  check(p.data.bookWait === BALANCE.books.levelWait, `${cls}: a loss, flight or escape counted toward the wait`);
  wins(p, BALANCE.books.levelWait - 1);
  check(levelBookDue(p) === null, `${cls}: second book before the wait is over`);
  wins(p, 1);
  check(handOverLevelBook(p)?.id === second, `${cls}: second L2 book after ${BALANCE.books.levelWait} wins`);
}

// Warrior's Lv 3 and Lv 4 no longer land together; an unread book (bag or bank) blocks the next.
{
  const p = hero('warrior', 4);
  learnLevelSkills(p, 2);
  check(handOverLevelBook(p)?.id === 'war_cry', 'warrior L4: War Cry first');
  wins(p, 10);
  check(levelBookDue(p) === null, 'unread War Cry in the bag lets the next through');
  p.removeItem(book('war_cry'));
  p.data.bank.items.push({ itemId: book('war_cry'), qty: 1 });
  check(levelBookDue(p) === null, 'unread War Cry in the bank lets the next through');
  check(spellbook(p).find((e) => e.skill.id === 'war_cry')!.sources[0].includes('bank'), 'spellbook hint for a banked level book');
  p.data.bank.items = [];
  p.addItem(book('war_cry'));
  readBook(p, book('war_cry'));
  check(spellbook(p).find((e) => e.skill.id === 'skull_splitter')!.sources[0].includes('more won fight'), 'spellbook hint while waiting');
  wins(p, BALANCE.books.levelWait);
  check(handOverLevelBook(p)?.id === 'skull_splitter', 'Skull Splitter after the wait');
  check(spellbook(p).find((e) => e.skill.id === 'skull_splitter')!.sources[0].includes('in your bag'), 'spellbook hint for a held level book');
  check(spellbook(p).find((e) => e.skill.id === 'sunder')!.sources[0] === 'Level 6', 'the hint for a later level skill says its level');
}

// A level book cannot be sold; another class can't read it.
{
  const p = hero('warrior', 2);
  handOverLevelBook(p);
  const gold = p.gold;
  check(p.sellItem(book('second_wind')) === 0 && p.countItem(book('second_wind')) === 1 && p.gold === gold, 'a level book was sold');
}

// An old (v22) save keeps every skill its level had taught, the same loadout, and gets no book for them.
{
  const old = hero('mage', 3);
  // What a v22 hero looked like: level skills known by level, `learned` only the books read.
  const data: Record<string, unknown> = JSON.parse(JSON.stringify(old.data));
  delete data.bookWait;
  data.learned = ['fire_bolt'];
  data.loadout = ['light_bolt', 'ember_bolt', 'mend', 'frost_lance', 'fire_bolt'];
  data.seen = (data.loadout as string[]).map((id) => `skill:${id}`);
  const back = readSave(JSON.stringify({ version: 22, savedAt: 0, player: data }));
  check(!!back, 'v22 save did not load');
  if (back) {
    const p = new Player(back);
    check(ids(p).join() === 'light_bolt,ember_bolt,mend,frost_lance,fire_bolt', `v22 mage L3 knows ${ids(p)}`);
    check(p.data.loadout.join() === (data.loadout as string[]).join(), `v22 loadout ${p.data.loadout}`);
    check(levelBookDue(p) === null, 'v22 hero gets a book for a skill it knows');
    check(SAVE_VERSION === 23, `SAVE_VERSION ${SAVE_VERSION}`);
  }
}

// A chapter start has read the level books; a book can't be read twice.
{
  const p = Player.createNew('Check', 'rogue');
  applyChapterStart(p, CHAPTER_STARTS.find((s) => s.chapter === 3)!);
  for (const s of db.class('rogue').skills) if (s.level <= p.level) check(p.knowsSkill(s.skillId), `chapter 3 rogue lacks ${s.skillId}`);
  check(canRead(p, db.skill('flurry')) === 'known', 'a known level skill reads as known');
}

// A level book reads only from its skill's level: one below says 'level', at it 'ok'.
for (const c of ['warrior', 'mage', 'rogue'] as ClassId[]) {
  for (const s of db.class(c).skills.filter((s) => s.level > 1)) {
    check(canRead(hero(c, s.level - 1), db.skill(s.skillId)) === 'level', `${c} ${s.skillId} readable below level ${s.level}`);
    check(canRead(hero(c, s.level), db.skill(s.skillId)) === 'ok', `${c} ${s.skillId} not readable at level ${s.level}`);
  }
}

if (failures.length) {
  console.log(`level books: ${failures.length} of ${checks} checks failed`);
  for (const f of failures) console.log(`  - ${f}`);
  process.exit(1);
}
console.log(`level books: ${checks} checks passed`);
