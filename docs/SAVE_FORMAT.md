# Save format

The rule for the Steam demo: a demo save carries into the full game, and an update never breaks a player's save.
This page says what is in a save and how it is kept safe. The checks are `npm run saves` (TypeScript) and
`SaveFormatTests` (Unity EditMode).

## What a save is

One JSON text: `{ "version": 25, "savedAt": <ms>, "player": { ... } }`. `player` is `PlayerData`
(`src/game/Player.ts`, `unity/Assets/Scripts/Rules/Player.cs`, the same shape in both).

- **Unity game:** PlayerPrefs key `drakepg.save` (`Game/Core/Saves.cs`). On Windows that is the registry:
  `HKCU\Software\drakepg\drakepg` for the built game, `HKCU\Software\Unity\UnityEditor\drakepg\drakepg` when played
  in the editor; in a web build, the browser's IndexedDB. Written by `SaveFile.Write`, read by `SaveFile.Read`
  (`Rules/SaveFile.cs`). Unity leaves empty fields out of the text (an empty `lastTown`, gear flags) but writes
  empty equipment slots as `null`.
- **Web game:** localStorage key in `SAVE_KEY` (`src/game/SaveSystem.ts`), with `null` for empty slots. Its saves can
  be exported and imported into Unity.
- **Loading** upgrades an old save step by step to today's version, then cleans it up: anything missing is filled
  in, and ids of items, rooms, quests and skills that no longer exist are dropped. Unity reads v15 to v25; older
  versions were only written by the web game, which upgrades them itself. A save from a newer version, or a broken
  or empty text, gives no hero; it never crashes the loader.

## Fields

| Field | What it holds | Added | An older save gets |
|---|---|---|---|
| name | hero's name | 1 | |
| level, xp | level and XP toward the next | 1 | |
| gold | gold | 1 | v17 and older: plus 30 per roll stone in the bag |
| baseStats | STR, INT, DEX, END before gear | 1 | |
| hp, mp | current HP and MP | 1 | clamped to the max |
| equipment | worn gear by slot (see slots below) | 1 | missing slots empty |
| inventory | stacks: potions, scrolls, books, materials | 1 | v17 and older: roll stones removed (paid back) |
| location | room and x, y where the hero stands | 2 | an unknown room: the town start |
| classId | warrior, mage or rogue | 3 | |
| statPoints | unspent stat points | 3 | |
| quests | story quests: active or done, with a count | 3 | |
| gear | gear in the bag, each with its own rolls | 4 | |
| nextUid | counter for new gear ids | 4 | raised above every id in use |
| lootPity | kills since the last rare drop, per loot table | 7 | counters for tables that no longer exist are dropped |
| bossGrit | losses to each boss | 8 | |
| seen | announced unlocks and skills (`skill:<id>`, `feature:<id>`) | 9 | |
| freshSkills | skills tagged NEW in battle | 9 | |
| loadout | skills carried into battle | 10 | the default pick |
| visited | rooms been to (the map) | 12 | |
| lastTown | where a Recall Scroll goes | 12 | |
| guardsBeaten | gate guards beaten for good | 14 | |
| guild | Guild rank, points, board, hunts taken, hunts done | 15 | |
| learned | skills learned from books (since v23 the level skills too, read from their level books) | 16 | v15: every skill the old level lists had taught by the hero's level, minus the 6 levels still teach; v22: the level skills its level had taught, put in front |
| bookPity | Elite kills toward a skill book, per loot table | 16 | empty |
| tower | the Spire: best floor and marks | 17 | floor 0, no marks |
| bank | rows bought, stored gear, stored stacks | 21 | an empty bank |
| perks | perks picked at level-ups | 22 | none (the picker offers them) |
| prizes | one-time finds already taken | 22 | none |
| bookWait | won fights still to go before the next level book is handed over (0: none) | 23 | 0 |
| blocks | the block fight's books: `found` (kept from picks of three), `kinds` (slots 1-3, empty: the class's start), `special` (none: the class's start); `progress` (25): each book's won fights and chosen path | 24 | none found, the class's start; v23's `block:<kind>` prize key becomes the build; v24: every book at level 1, no path |

**Equipment slots:** weapon (1), helm, body, gloves, boots, necklace, ring1, ring2 (11; `armor` became `body`),
spare (13), offhand (19), legs (20). A missing slot loads empty.

**A gear piece:** uid, itemId, rolls (4: whole percents per line), locked, isNew (4), sigil, mods (5), plus (6),
reworks (18). Lines the item can no longer have are dropped on load.

**Inside other fields:** guild hunts `{ key, count }`; tower `{ best, marks }`; bank `{ rows, gear, items }`; blocks progress `{ <book id>: { wins, path } }` (no path: none chosen); quests
`{ status, count }`; stacks `{ itemId, qty }`; location `{ roomId, x, y }`.

## Versions

| Version | What changed | What loading an older save does |
|---|---|---|
| 1-14 | web game only (see `migrate()` in SaveSystem.ts) | web upgrades them; Unity refuses them |
| 15 | the Adventurers' Guild (`guild`) | web: rank from how far the story got |
| 16 | skill books (`learned`, `bookPity`) | old level-list skills become learned, nobody loses one |
| 17 | the Spire (`tower`) | an empty tower |
| 18 | roll stones gone, gear reworked for gold (`Gear.reworks`) | every stone in the bag paid back at 30 gold |
| 19 | two hands (`equipment.offhand`) | the weapon stays the main hand, off hand empty |
| 20 | a legs slot (`equipment.legs`) | legs empty |
| 21 | the Bank (`bank`) | an empty bank |
| 22 | level-up perks (`perks`) and one-time finds (`prizes`) | both empty |
| 23 | level skills come as books, one at a time (`bookWait`) | every level skill its level had taught goes into `learned` (same skills, same loadout, no book handed over for them); no wait |
| 24 | the block fight's books (`blocks`, Rules/BlockBooks.cs), C# only | the `block:frost` / `block:bash` / `block:knives` prize key (one choice per class) becomes the build when he knows its skill; every `block:` key goes |
| 25 | spell levels (`blocks.progress`, Rules/SpellProgress.cs), C# only | every book at level 1 with no path; a record of a book he doesn't own, with no wins, or with a path it can't have yet is dropped |

## Not in the save

- **Device settings** (per machine, PlayerPrefs, not the hero): story text, mute, volume, menu-sound volume, battle
  speed, screen shake, flashes, paper hero, paper hits, key bindings.
- **The play session's memory of rooms:** which monsters are dead, chests opened, campfires used. Only the hero's
  room and spot are saved; monsters wander back next session.

## Rules

- **Changing `PlayerData`** (or gear, guild, tower, bank) means, all in one change:
  bump the version in both loaders (`SAVE_VERSION` in `src/config.ts`, then `npm run export-data`); give old saves
  the field in both (`migrate`/`sanitize` in SaveSystem.ts, `Read`/`Sanitize` in SaveFile.cs); add the field to
  `unity/Assets/Tests/EditMode/Saves/fields.json` and to this page; keep a save of the new version
  (`SaveFormatTests.WriteKeptSave()`, run once in Unity after the bump: it writes `Saves/v<new>.json` from
  `BuildHero` and never overwrites one); then `npm run saves -- --update` and read the diff.
  - The old version's save is already kept (it was the new one at the last bump). `BuildHero` must grow with every
    new field, so each kept save holds what it can.
  - If the old version's kept save lacks what the new upgrade step acts on, make a better old save from history and
    put it in place of that version's file (the tests pick up one `v<N>.json` per version): `git archive <last commit
    of that version> src scripts tsconfig.json | tar -x -C <scratch>`, write a small script there that builds a hero
    with that version's own rules and writes `JSON.stringify({ version, savedAt, player })`, bundle it with
    `npx rolldown <script> -p node -f esm -o <out>.mjs` from the repo folder, run it. That is how v15-v21 were made;
    the script used is kept as `scripts/old_save_gen.ts` (on `claude/unity-port`), to copy into that old tree.
- **A new flag** (a hidden room found, a secret opened, a prize taken) is a new key in `prizes` or `visited`, not a
  new field.
- **From the demo on, no field is renamed or removed:** a demo save carries into the full game. Ids in data (items,
  rooms, quests, skills, loot tables) are part of the save too: renaming one drops it from every save that holds it.
- **Kept saves are frozen.** `Saves/v15.json ... v23.json` are real saves in the shape each version wrote (v15-v21
  made by that version's own code from git history, v19 and v21 in Unity's form; v22 and v23 by `SaveFile.Write`). Never
  edit or regenerate one, except to replace a too-thin one as above.

## Checks

**From v24 on the save is C# only** (the rules are, since 2026-12-13; `src/game` is frozen). `npm run saves` and
the TypeScript loader stop at v23: they fail on `blocks` and are not updated. `SaveFormatTests` compares the kept saves
v15-v23 with the TypeScript loader's expected heroes plus the C#-only steps (`PlacedLikeCSharp`: stat points placed,
books cleaned); v24 and later have no expected hero and are covered by the read-back, nothing-lost and field-list tests.
A new version's kept save comes from `SaveFormatTests.WriteKeptSave` (v24's was written headless from the same
`BuildHero` through `SaveFile.Write`).

- `npm run saves` (`scripts/saves.ts`): every kept save through the TypeScript loader. Checks that nothing the
  player owns is lost (name, level, XP, gold, every gear piece with its rolls, bag, bank, quests, Guild, map, Spire,
  learned skills), that the hero equals `Saves/expected/v<N>.json`, that today's save reads back the same, that bad
  files give nothing, and that `fields.json` matches `PlayerData` and the kept saves.
- Unity, EditMode, class `SaveFormatTests`: the same checks through the C# loader, against the same expected heroes,
  so the two loaders are proven to agree. It also fails when a saved type gains, loses or renames a field without
  `fields.json`, and when the save version is newer than the newest kept save.
- When game data or a save rule changes on purpose, the expected heroes may change: `npm run saves -- --update`,
  read the diff, run the Unity test.
