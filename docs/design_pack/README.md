# drakepg design pack

Made 2026-12-15 for an outside reviewer (ChatGPT). It holds what a reviewer needs to judge the game's design: what the game is today, what the designer wants, what we learned, and a shelf of game design knowledge from books, articles and talks.

The repo's other documents are left out on purpose. Most of them describe the turn-based game from before 2026-12-12, or are working notes too long to hand over.

## Two kinds of files, two rules

| Folder | What it is | Rule |
| :-- | :-- | :-- |
| `game/` | Ours: the game today, the designer's taste, lessons, the market, open questions. | **Changes with the game. Review it and fix it.** |
| `fixed/` | Notes from books, articles and talks, with their links. The same for any game. | **Never edit. Not a word, not a link, not a file name.** |

Why the split: the knowledge in `fixed/` does not depend on our game, so it must stay the same whoever reads it. Everything in `game/` is true only until the game changes, so it has to stay easy to correct.

## `game/`: read in this order

| File | Holds |
| :-- | :-- |
| `GAME_TODAY.md` | What the game is now: the fight, classes, books and weapons, the loop, the look; what is built, decided or only proposed; where the long version of each part is. |
| `DESIGNER_TASTE.md` | What the designer wants and likes, in his own words with dates. |
| `LESSONS.md` | What was tried, what failed, what worked, and the rule we took from it. |
| `MARKET.md` | What we know about the market and how sure each fact is. |
| `OPEN_QUESTIONS.md` | The design calls that are open now, most important first. |

Every file starts with a "Last checked" line: the date and the commit it was checked against.

## `fixed/`: the shelf

- Start with `00-index.md`: which note to read for which problem, then one line per rule of thumb with the file that explains it, then the known gaps.
- `resource-index.md` lists what was read, what could not be fetched, and talks and books that are listed but were **not** read or watched.
- Each note tags its evidence: `[study]`, `[shipped game]`, `[article]`, `[interview]`, `[designer opinion]`, `[from memory]`, `[my read]`. Keep the tag when you use a point.
- **The book notes (Schell, Schreier, Sylvester's *Designing Games*) were written from memory, not from the books open on the desk.** Check before quoting them as the book's words.
- A link is a pointer to the source. Do not replace, shorten or "fix" one, even if it looks dead: say so in your answer instead.
- There are no PDF files in this pack. Where a source is a PDF, the note links to it.

To check nothing in `fixed/` was changed, run this inside `fixed/`:

```
sha256sum -c checksums.sha256
```

## What we ask of a reviewer

1. **Review `game/` against the repo and fix it.** Wrong, stale or unclear lines get corrected in place. The code is the truth for rules and numbers (`unity/Assets/Scripts/Rules/`, content in `src/data/`); `docs/PLANS.md` is the truth for what is decided. Update the "Last checked" line of each file you checked.
2. **Keep it short.** A file that grows past about 10 KB has stopped doing its job: cut the least useful lines, do not add a new file for every topic.
3. **Do not invent.** A rule, a number or a quote goes in only if you read it in the repo. Otherwise write "not checked". The designer's quotes stay exactly as he wrote them.
4. **Use `fixed/` to judge, not to decorate.** When you criticise the design, name the mechanism and the note it comes from, and apply it to what the game does today. Two or three points that fit beat a list of everything.
5. **A design idea is a proposal.** Taste and direction are the designer's call. Put ideas in your answer, or in `game/OPEN_QUESTIONS.md` marked as proposed by you with the date; do not write them into `GAME_TODAY.md` as if they were the game.
6. **Say what you changed**: file, what was wrong, where you checked it.

## Not in this pack

| Left out | Why | Where |
| :-- | :-- | :-- |
| The plans and the build log | 255 KB and 429 KB of working notes. | `docs/PLANS.md`, `docs/IMPROVEMENTS_2026-10.md` |
| Full specs of the books and the Spire | Long, and a few lines are behind the code; `GAME_TODAY.md` has the short version and says which. | `docs/BOOKS_SPEC.md`, `docs/TOWER_SPEC.md` |
| The first block fight's plan and results | From 2026-12-12; the row and its numbers have changed since. | `docs/BLOCKS_FIGHT_PLAN.md`, `docs/BLOCKS_FIGHT_RESULTS.md` |
| The read-me, the balance and build specs, the handoffs | They describe the turn-based game from before 2026-12-12, or a draft never built. | `README.md`, `docs/BALANCE_SPEC.md`, `docs/BUILD_VARIETY_SPEC.md`, `docs/HANDOFF_*.md` |
| The chapter 2 and 3 specs | Story and bosses hold; rooms, quests and fight rules do not. | `docs/CHAPTER2_SPEC.md`, `docs/CHAPTER3_SPEC.md` |
| The full market reports | Long, and partly written by another model without a re-count; `MARKET.md` says which numbers we trust. They are reference: read, do not edit. | `docs/MARKET_RULEBOOK.md`, `docs/research/` |
| The brief for the effects review | A task of its own, not design knowledge. | `docs/FX_LAB_REVIEW_BRIEF.md` |

## Limits

- Original names and art only. Nothing from Artix Entertainment games.
- No personal details about the designer in any file here.
- This pack is for reading and for fixing `game/`. It does not ask for changes to the game's code.
