# The rules of the game, for his notes (begun 2026-12-23)

One page where the designer reads every rule of the new game in one line and writes a note under it. Nothing here is decided until he says so on the page. Three sessions write the rules, one builds the page, the main session builds the fight and later takes his notes into `docs/PLANS.md`.

## His words, the test for every rule

- "feels like we would solve most of the issues if we followed crusaders quest and build form it. There I had a reason to farm, to progress, heroes felt unique, they attacked, they were unique and team building was fun. There were worse heroes and there were better heroes. Currently we just have tower defense, which was not what we were going for at all. Over blocks there are random numbers which I don't understand. At some point blocks started fusing for no apparent reason, more than 3 blocks became a thing at some point."
- "have you made subsessions that do game design rules? anything that we farm? how do we progress? interactions of masks."
- "nothing works out and most of it is bloat" (the same day): fewer rules, each one clear.
- The special block: on 2026-12-22 "cq doesnt give a special block"; on 2026-12-23 he pointed it out himself ("each hero has a unique skill which appears as a block once enough of blocks ahs been cast, they do not stack or connect with others") and likes it. The newer word counts, and his video shows it: the round ones.

## Fixed

- Crusaders Quest's fight and loop is the base. Ours differs only where he asked for it or where a PC game sold once on Steam ($12.99) must: no paid draws, no ads, no energy, nothing that waits for the clock or the next day.
- The heroes are the masks. They float, go right along one road and attack by themselves; the blocks in one row are their skills. Neighbours of the same mask join, three at most. Nothing is written on a block, nothing fuses, no sign shows the best click.
- Played with the mouse (keys 1 to 9 too). Nothing slows or freezes by itself.
- No reward that is only "+x%": getting stronger is something he sees in the fight.
- He skips text: a rule must show itself in the fight or on one screen. No story text.
- Original names only, nothing from Crusaders Quest or any other game.

## The first fight (cut down on 2026-12-23, 20:10; this is what can be played)

- **Why it was cut:** "but the game is not fun, why are you setting so many things when the core is boring and overcomplicated from the get go" (20:05). So every rule here has to be worth learning, or it goes.
- Three masks go right along one road and strike by themselves: Stone in front, Fire, Ranger behind. Four groups of monsters, then a giant, under a minute. Monsters walk up and strike, nothing else.
- **Each mask has one skill. Two and three joined blocks are the same skill, only bigger.**
  - **Stone** strikes the ground: spikes burst out of the road, those before him are hurt and fly up. Two: farther and higher. Three: everybody in the picture.
  - **Fire** throws a ball that bursts in the thickest bunch. Big, bigger, biggest.
  - **Ranger** shoots through the whole line. One arrow, three, nine.
- Seven blocks from the first second, then one about every second, nine places in the row, half of the blocks belong to the leader (now Fire).
- **Out, and not to be brought back in a rule:** Stone's slab, the wall of fire, the hail, tipping a boss over, anything one has to count or remember. (One mask helping after another one's three was cut too; his video of Crusaders Quest shows it as what makes a team, so it is a rule on the page again, for after the first fight.)
- Seven more masks are painted: Necro, Thorn, Storm, Frost, Shell, Ram, Fang. Pictures: `src/assets/art/climb_mask_<name>@2x.webp` (ranger, fire, necro, thorn, storm, frost, stone, shell, ram, fang).

## What one collects

**Masks, nothing else.** One you do not have yet joins you; one you have makes that hero a star stronger. Heroes get levels by fighting, as in the guide the designer attached (a strong one takes a weak one along). No coins, no shop, no second good.

## Who writes what

| File | Holds | Its word counts for |
| --- | --- | --- |
| `masks.json` | the ten masks, how they work together, teams, worse and better | what a mask does |
| `progress.json` | levels, stars, the road of stages, what opens when | what things cost, when they open |
| `farming.json` | what falls where, why one goes back, how a new hero is won | what falls and how much |
| `index.html` and its server | the page | how it looks |
| `notes.json` | his notes | only the page writes it, nobody else ever |

Write a first version early, so the page has something to show, then make it better. Before the last version read the other two files; where two disagree, the file in the table above wins and the other changes.

## Format of the three files

```json
{
  "part": "farming",
  "title": "What we farm",
  "line": "The part in one line",
  "rules": [
    {
      "id": "farm-boss-joins",
      "title": "Short, says the rule itself",
      "rule": "One or two plain lines.",
      "example": "One case with real numbers or names.",
      "from": "his words | Crusaders Quest | <another game> | our idea",
      "when": "first | next | later",
      "table": { "head": ["Stage", "Falls there"], "rows": [["1", "Stone's mask"]] }
    }
  ],
  "ask": [ { "id": "farm-ask-1", "question": "One question he can answer in a word", "pick": "our pick and why, one line" } ]
}
```

- `id` never changes once written: his notes hang on it. `table` only where it says more than a line.
- At most four rules a part, the most important first, at most one question a part. `when`: first = belongs into the first version he plays with it, next = right after, later = can wait.
- `masks.json` also has `"masks": [ { "id": "mask-stone", "name": "Stone", "art": "stone", "place": "front", "grade": "...", "job": "...", "self": "...", "one": "...", "two": "...", "three": "..." } ]` and `"teams": [ { "id": "team-...", "masks": ["stone","fire","ranger"], "why": "one line" } ]`.
- Everyday English, short sentences, no names made up in a chat, short hyphens. Say honestly in `from` what is ours.
