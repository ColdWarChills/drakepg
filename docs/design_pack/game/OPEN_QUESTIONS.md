# Open questions

Last checked: 2026-12-15 against commit 9d9185e3. When the game changes, change this file.

These run most important first. Every call here is the designer's (taste and direction); an outside view helps him make it. "Bots" are scripted players used to measure fights. The plain bot plays blocks as they come; the good bot plans its plays.

1. **How do lit, glowing effects still read as paper?**
   Known: a shader Fireball is in the game behind an off switch. The designer's word: "much better than previously" but "still needs more papery feel". It costs about 0.85 to 2.4 ms a frame on his PC. There are seven untried directions, and "matte world, glowing power" (only skills and loot glow) is unanswered. Files: `docs/FX_LAB_REVIEW_BRIEF.md`; `docs/PLANS.md`, "Effects made the way rustlab makes them".
2. **Do the weapon combos make a new weapon change which block he saves?**
   Known: nine rules, built 2026-12-15. The good bot found Briar Fang's rule in 42 of 45 fights and the plain bot in none; the good bot never tried Squall Stave's. No play feedback is in the repo yet. Files: `docs/IMPROVEMENTS_2026-10.md`, "Weapon combos"; `docs/PLANS.md`, "Equipment playtest".
3. **How much should an everyday fight ask of the player's hands?**
   Known: a bot that never presses would fall by the third or fourth monster of a chain (worked out on the first build, 2026-12-12). The three answers on the table (weak monsters fall to the weapon alone, a relaxed setting, an Auto button) are undecided. In the designer's market data, idle games lean to flops. File: `docs/PLANS.md`, "Hands in a farmed fight".
4. **Should every boss blow be defendable?**
   Known: Defend rests 6 s and a boss casts every 7.6 s, so every blow can be caught. On the first build the good bot won 90 to 99% even with no rest refund. Files: `src/data/blocks.ts`; `docs/PLANS.md`, "Claude's check of that build" (2026-12-12).
5. **Pocket or Board for the Special?**
   Known: both are in the game, Pocket by default. No bot measures Board, so only play can tell. File: `docs/PLANS.md`, "Claude's check of that build" (2026-12-12).
6. **Should the classes differ this much?**
   Known: against the Thornheart at level 5 the plain bot wins about 51% as warrior, 72% as rogue and 94% as mage. The warrior also takes longest per monster. File: `docs/IMPROVEMENTS_2026-10.md`, "Any class, any weapon kind".
7. **Do the Spire's walls at floors 20 and 28 stay?**
   Known: the plain bot with starting books stalls there (warrior and mage most). The good bot clears every floor. File: `docs/PLANS.md`, "Spire follow-up".
8. **What keeps him playing for weeks?**
   Known: the designer wants weeks to months of farming, with "complete" meaning max level and the last boss. Its length follows the genre (a hero who stays, grinding and builds) and is not set. One idea: a ladder of harder tiers on each road. Files: `docs/PLANS.md`, "Why go again" and "Length".
9. **Price and demo.**
   Known: price open at $9.99 to $12.99. The proposed demo is the first road to the Thornheart, with a save that carries over. Five strangers would play before a Steam page. File: `docs/PLANS.md`, "He stated the goal" and "The shape of the whole game".
10. **Do books stay with their class, or can any class read any book?**
    Known: today books are class-only. The plan is a shared shelf first; any class reading any book comes later, since each book needs a move per class. Files: `docs/PLANS.md`, "Books and weapons as the collection" (pick e); `docs/research/2026-12-13_books_and_stats_gpt.md`.
