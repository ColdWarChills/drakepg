/**
 * Writes a kept save through an OLD version's own rules (how unity/Assets/Tests/EditMode/Saves/v15-v21.json were
 * made; the recipe is in docs/SAVE_FORMAT.md). It does not run from here: copy it into the scripts/ folder of a
 * `git archive` of the last commit where SAVE_VERSION was N and bundle it there, so every import below is that
 * version's code.
 * Usage: node gen.mjs <out.json> [--unity]   (--unity: the Unity writer's form, see the end)
 */
import { writeFileSync } from 'node:fs';
import { SAVE_VERSION } from '../src/config';
import { db } from '../src/data/db';
import { CHAPTER_STARTS, applyChapterStart } from '../src/game/cheats';
import { refreshBoard, takeHunt } from '../src/game/Guild';
import { isGearDef, modSlots, rollGear, rollMods } from '../src/game/Items';
import { Player, xpToNext } from '../src/game/Player';
import { seeded } from '../src/game/rng';

const V = SAVE_VERSION as number;
const out = process.argv[2];
const unityForm = process.argv.includes('--unity');

// Every random roll (chapter-start gear, boards) comes from one seed per version, so the file can be made again.
let s = 1000 + V;
Math.random = () => {
  s = (s * 1103515245 + 12345) % 2147483648;
  return s / 2147483648;
};
const rng = seeded(V * 7);

type Cls = 'warrior' | 'mage' | 'rogue';
const HEROES: Record<number, { name: string; cls: Cls; chapter: number; level: number }> = {
  15: { name: 'Wren', cls: 'mage', chapter: 3, level: 12 },
  16: { name: 'Sable', cls: 'rogue', chapter: 2, level: 8 },
  17: { name: 'Bram', cls: 'warrior', chapter: 2, level: 9 },
  18: { name: 'Ilse', cls: 'mage', chapter: 3, level: 13 },
  19: { name: 'Corin', cls: 'rogue', chapter: 3, level: 11 },
  20: { name: 'Hadda', cls: 'warrior', chapter: 3, level: 12 },
  21: { name: 'Mirel', cls: 'mage', chapter: 2, level: 7 },
};
const h = HEROES[V];
if (!h) throw new Error(`no hero for v${V}`);

const p = Player.createNew(h.name, h.cls);
const start = { ...CHAPTER_STARTS.find((c) => c.chapter === h.chapter)!, level: h.level };
applyChapterStart(p, start as never);
const d = p.data as unknown as Record<string, any>;

/** Gear with rolls (and optionally a Sigil and mods), into the bag. */
function bagGear(itemId: string, quality: number, extra: Record<string, unknown> = {}) {
  const def = db.item(itemId);
  if (!isGearDef(def)) throw new Error(`${itemId} is not gear at v${V}`);
  const sigil = extra.sigil as never;
  const traits: Record<string, unknown> = { rolls: rollGear(def, rng, quality, sigil), ...extra };
  // A Sigil's extra lines beyond the quality lines become mods, as the old grantFor did.
  if (sigil && modSlots(def, sigil)) traits.mods = rollMods(def, modSlots(def, sigil), rng);
  const g = p.makeGear(itemId, traits as never) as Record<string, unknown>;
  if (extra.plus) g.plus = extra.plus;
  if (extra.locked) g.locked = true;
  if (extra.isNew) g.isNew = true;
  if (extra.reworks) g.reworks = extra.reworks;
  p.data.gear.push(g as never);
  return g;
}
function wear(g: Record<string, unknown>, slot?: string) {
  p.equip(g.uid as string, slot as never);
}

// Per class: a spare weapon (the spare slot), a ring and a necklace worn, and a few pieces in the bag.
const KIT: Record<Cls, { spare: string; ring: string; neck: string; bag: string[]; sigil: string }> = {
  warrior: { spare: 'iron_sword', ring: 'copper_band', neck: 'oak_pendant', bag: ['leather_cap', 'fox_ring'], sigil: 'iron_sword' },
  mage: { spare: 'oak_staff', ring: 'moonstone_ring', neck: 'oak_pendant', bag: ['apprentice_hood', 'silver_band'], sigil: 'oak_staff' },
  rogue: { spare: 'rusty_dagger', ring: 'fox_ring', neck: 'oak_pendant', bag: ['leather_gloves', 'copper_band'], sigil: 'rusty_dagger' },
};
const kit = KIT[h.cls];
for (const id of [kit.spare, kit.ring, kit.neck, ...kit.bag, kit.sigil]) if (!db.hasItem(id)) throw new Error(`no ${id} at v${V}`);
wear(bagGear(kit.spare, 35), 'spare');
wear(bagGear(kit.ring, 72), 'ring1');
wear(bagGear(kit.neck, 48));
bagGear(kit.bag[0], 55, { plus: 2 });
bagGear(kit.bag[1], 81, { locked: true });
bagGear(kit.sigil, 64, { sigil: 'dusk', locked: true, isNew: true });
if (V >= 18) {
  // Reworked at a shop counter (Gear.reworks, v18).
  const worn = Object.values(p.data.equipment).find((g) => g && db.item(g.itemId).type === 'armor') as Record<string, unknown>;
  worn.reworks = 2;
}
if (V >= 19 && h.cls === 'rogue') {
  // A second dagger in the off hand (v19).
  wear(bagGear('rusty_dagger', 44), 'offhand');
}
if (V >= 20 && h.cls === 'warrior') {
  // Legs worn (v20).
  wear(bagGear('scale_leggings', 52), 'legs');
}

// Bag stacks.
p.addItem('scrap', 6);
p.addItem('health_potion', 2);
if (V <= 17) {
  // Roll stones (gone in v18: paid back at 30 gold each).
  p.addItem('stone_of_might', 3);
  p.addItem('stone_of_vigor', 2);
}
if (V >= 16 && db.hasItem('book_envenom') && h.cls === 'rogue') p.addItem('book_envenom', 1);

// Money, XP, vitals (well under max so tuning does not clamp them), points.
d.gold = 640 + V;
d.xp = Math.floor(xpToNext(p.level) / 2);
d.statPoints = 2;
p.restoreFull();
d.hp = Math.max(1, Math.floor(p.maxHp * 0.6));
d.mp = Math.floor(p.maxMp * 0.5);

// Story: the chapter start finished the chain before it; the next quest is under way.
const next = h.chapter === 3 ? 'cold_scale' : 'rising_waters';
d.quests[next] = { status: 'active', count: 1 };

// Where the hero has been.
const ROUTE = ['road_cart', 'road_mill', 'road_gate', 'brindlemoor', 'thornwood_path', 'hunters_camp', 'fallen_oak', 'thornheart_hollow', 'fen_road', 'reedwatch', 'sunken_causeway'];
const ROUTE3 = ['eel_pools', 'bog_hollow', 'stormlit_flats', 'drowned_shrine', 'frostfang_pass', 'hearthold', 'windscour_ridge'];
d.visited = [...ROUTE, ...(h.chapter === 3 ? ROUTE3 : [])].filter((id) => db.hasRoom(id));
if (V >= 17 && db.hasRoom('spire_foot')) d.visited.push('spire_foot');
d.lastTown = h.chapter === 3 ? 'hearthold' : 'reedwatch';
d.location = { roomId: h.chapter === 3 ? 'windscour_ridge' : 'sunken_causeway', x: 612, y: 548 };
d.guardsBeaten = ['road_gate'];

// Loot luck and boss losses.
d.lootPity = { fen: 7, thornwood: 3 };
if (V <= 19) d.lootPity[h.cls === 'mage' ? 'gate_robe' : 'gate_garb'] = 2; // these tables were renamed later
d.bossGrit = { bogmother: 1 };

// The Guild: rank, points, a board and one hunt under way.
d.guild.rank = h.chapter === 3 ? 2 : 1;
d.guild.points = 1;
d.guild.done = 4 + V % 3;
refreshBoard(p, rng);
if (d.guild.board.length) {
  takeHunt(p, d.guild.board[0]);
  if (d.guild.hunts[0]) d.guild.hunts[0].count = 1;
}

// Skills: announced (no popups on load) and carried.
const known = p.knownSkills.map((sk) => sk.id);
d.seen = [...known.map((id) => `skill:${id}`), 'feature:guild'];
d.freshSkills = [];
d.loadout = known.slice(0, 5);

if (V >= 16) {
  // A skill book read (learned) and a few Elite kills toward the next book.
  const book = { warrior: 'shield_bash', mage: 'meteor', rogue: 'shadowstep' }[h.cls];
  if (!d.learned.includes(book)) d.learned.push(book);
  d.seen.push(`skill:${book}`);
  d.bookPity = { fen: 2 };
}
if (V >= 17) d.tower = { best: 4 + (V - 17), marks: 35 + V };
if (V >= 21) {
  d.bank.rows = 1;
  d.bank.gear.push(p.data.gear.shift());
  d.bank.items.push({ itemId: 'health_potion', qty: 2 });
  p.data.inventory = p.data.inventory.filter((e) => e.itemId !== 'health_potion' || (e.qty -= 2) > 0);
}

const file = { version: SAVE_VERSION, savedAt: Date.UTC(2026, 9, 1) + V * 86400000, player: p.data };
// Unity's SaveFile.Write (Newtonsoft, NullValueHandling.Ignore) leaves out null fields but keeps null dictionary
// values, so empty equipment slots stay `null` and a null lastTown or gear flag is left out.
const equipment = p.data.equipment;
const text = JSON.stringify(file, unityForm ? function (this: unknown, _k: string, v: unknown) { return v === null && this !== equipment ? undefined : v; } : undefined, 2);
writeFileSync(out, text + '\n');
console.log(`v${V}: ${h.name} the ${h.cls}, level ${p.level}, gear ${p.data.gear.length} in bag, ${unityForm ? 'Unity form' : 'web form'} -> ${out}`);
