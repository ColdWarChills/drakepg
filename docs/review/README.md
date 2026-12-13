# The Review page

The designer's page for the work's results: every change is an entry he can Like, Dislike and write a note on, in the codex (`review.bat`, or `codex.bat` and the Review tab; dev server only). His reactions are saved here at once, so every chat reads them.

## Who writes what

| File or folder | Written by | Committed |
| :-- | :-- | :-- |
| `entries/<id>.json` | chats and workers, with `scripts/review_add.py` | yes |
| `replies/<id>.json` | chats, with `scripts/review_add.py --reply` | yes |
| `notes.json` | only the page: his words | yes, see below |
| `media/<entry id>/...` | the script copies pictures and clips in | no (git-ignored; the page is local) |

One file an entry, one file a reply, so chats on different branches never collide in a merge. The dev server reads the folders on every request: no rebuild, no restart, the page picks a new entry up within 30 seconds (or when its window gets focus).

**`notes.json` is his. Never edit it.** At the start of a chat read it: `general` is his preferences, `reactions` is a Like (1) or Dislike (-1) and a note on an entry, card or table row, by id. A chat that finds `notes.json` changed (`git status`) commits exactly that one file with the message "His review notes" and pushes it, like the codex notes. Answer him with a reply, not by editing his file.

## Adding an entry

Never write the JSON by hand. Run the script by its absolute path from any worktree; the entry always lands in the main checkout, where the page reads it. It prints the new id.

```
python C:\Users\Epic\Desktop\dragonfab\scripts\review_add.py --job "the loop: job 2" --kind skills --state built ^
    --title "What the Mage finds" --line "One honest line." ^
    --picture C:\shots\old.png:Before --picture C:\shots\new.png:After
```

| Option | What it does |
| :-- | :-- |
| `--title`, `--line` | the title and Claude's one honest line (blank line = new paragraph) |
| `--job` | the job it belongs to, shown by the date |
| `--kind` | `visuals`, `balance`, `skills`, `tests` or `decision` (default `decision`) |
| `--state` | `planned` (not built yet), `provisional` (numbers will change), `built`, `played` |
| `--picture path[:label]` | a picture, shown large, click for full size; repeatable, two are shown side by side with their labels |
| `--clip path` | an mp4 or webm with controls |
| `--table file.md` | the first markdown table in the file; every row gets Like, Dislike and a note |
| `--row-ids [cols]` | how rows get their ids: bare = the first cell (the first two cells when it repeats); `"Class,Tier"` = those columns; a column named `id` is the id and is not shown |
| `--cards file.json` | a JSON list of cards (below) |
| `--reply ID "text"` | a reply of Claude's to an entry, card or row id, or `general` for his general box (stands alone) |
| `--at 2026-12-12T22:31:00` | the time of the entry (default: now) |

A card is `{ "name", "line", "numbers", "icon", "group", "tag", "state" }`: `numbers` is a list of short strings (or `{ "label": value }`), `icon` is a `UiIcons` key (`skill_sunder`) or an art key (`wpn_stormcleaver`), `group` is a heading to gather cards under (a class), `tag` a small label beside the name (Kind, Special, Weapon), `state` the same four words as an entry's, shown only when it differs from the entry's. Ids are made for you.

## The formats

`entries/<id>.json`, id = date and time + title (`2026-12-12_2231_the-loop`), so the folder sorts by itself:

```
{ "id", "at": "2026-12-12T22:31:00", "job", "kind", "title", "line", "state",
  "pictures": [{ "src": "<entry id>/file.png", "label" }],
  "clip": "<entry id>/file.mp4",
  "table": { "columns": [..], "rows": [{ "id": "<entry id>#<row>", "cells": [..] }] },
  "cards": [{ "id": "<entry id>#<card>", "name", "line", "numbers", "icon", "group", "tag", "state" }] }
```

`replies/<id>.json`: `{ "id", "at", "to", "text" }`, `to` = the id of the entry, card or row it answers.

`notes.json` (his, written by the page): `{ "general": "", "seen": "<newest entry time he was shown>", "reactions": { "<entry, card or row id>": { "like": 1, "note": "", "at": "" } } }`.

Entry, card and row ids are what his reactions hang on: never rename or reuse one. A picture or clip missing from `media/` shows a plain placeholder with its name.

## A chat that opens the page itself

Opening the Review tab (in a preview, to check an entry) moves `seen` in `notes.json` forward, and then nothing is "New" for the designer. After such a check put `seen` back to what it was (only that field, and only if he has written nothing since), or his "New since your last visit" filter lies.
