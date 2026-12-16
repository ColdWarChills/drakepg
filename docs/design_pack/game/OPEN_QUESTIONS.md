# Design review and open calls

Last checked: 2026-12-16 with the level 1 opening and three-wave patrols. The original campaign review uses a9cdf32c.
The mage now reaches Brindlemoor from Thornwood. [Play the waves](PLAN.md#1-play-the-fixed-waves) from Boot.
Check whether a player can read the next attacker in the pile and explain a change of build before the bridge.
I ran both stages in Unity with scripted input. Voluntary retries, sales and returns are not checked.
These are risks in order. All picks are proposals. The designer decides.
[Direction](DESIGN.md) · [Play tests in order](PLAN.md) · [Fire review](../../FX_LAB_REVIEW_ANSWER.md).

## 1. The opening can sell the wrong fight

- A player can leave thinking the game is about clicking the longest group while the weapon does its work.
- A weapon can change which block you save. Practice shows it. New Game can miss it.
- `world.ts`, `monsters.ts` and `BlockMain.Line` give the Old Road solo pests and a solo guard. There is no rear kill to see.
- `loot.ts` gives the road starter gear and the guard a headpiece. Thornwood has rare combo weapons. The Thornheart quest turn-in gives one for sure.
- `BuildTrial.cs` deals different hands for Heartwood Staff and Briar Fang. Swapping them changes the puzzle too.
- I held the hand fixed. The staff lit Wind after a pair. With the dagger I played gold Wind first and got a Fire triple with a 50% bonus.
- The planning bot triggered Pincer in 42/45 fights. The plain bot never did. Both won with every build.
- That tests activation on one opponent. Human discovery and whether the choice matters are not checked.
- **Mechanism** · Informed, opponent-dependent choices, `fixed/balance-and-systems.md` [designer opinion].
- **Pick** · Let the player discover both solutions to the same hand, then take the winner into a fight where a rear kill prevents a blow.
- Sell that sequence in the clip. Watch for someone changing their mind before they click.

## 2. Reach matters least where the best rewards are

- Originally a normal map line split one monster into copies. In the first three patrol zones the mage now meets mixed waves.
- Before patrols the level 5 mage cleared two Mosslings in one second. Their first attack was due at 7.2 s.
- The same kit at level 1 did it too. Both checks used the rules, seed 7 and leftmost presses every quarter second.
- My pick is to compare both Wind paths in Deep Thornwood. Does one stop a blow that the other lets through?
- Rear HP and statuses matter, but the front's status decides the damage payoff even behind it. See `BlockFight.Resolve`.
- Elites now lead patrols there. Bosses and Spire floors are solo. Reach loses much of its value in those fights.
- A player who learned to line up three kills now needs a reason to hold the same blocks against one foe.
- A triple or Special already interrupts Spire heals. A damaging one can crack a shell.
- Root Crush asks for timing. Defend sits outside the row and can earn fresh blocks in a pack.
- **Mechanism** · Test a learned skill with a boss attack and teach the counter earlier, `fixed/combat-and-enemies.md` [designer opinion].
- **Pick** · Teach an interrupt on Thorn Charge. Let players save a triple for Root Crush or commit it early and time Defend.
- Keep ordinary farming light. Defer Auto and extra tiers. Watch for a move that wins without reading the row.

## 3. The first two hours can teach a move the player cannot make

- Class cards already show books. The row shows Next, groups, Pocket, Focus and Defend. The gate's old bank, chest and Elite announcements are quiet now.
- `BlockMapFight.cs:68–73` takes the guard's trait from `monsters.ts:71,94,117`.
- Heavy Strike, Light Bolt and Gas Shot are absent from the respective starting rows. Mage's starting books do not deal Light damage.
- `features.ts` still promises a turn-costing Swap after the Thornheart. The button belongs to `BattleScreen`, outside the block fight.
- **Mechanism** · Teach in context, `fixed/ux-onboarding.md` [article]. A wrong prompt punishes following directions.
- **Pick** · Teach one join on the road and one safe Defend at the guard. Bring practice to town and let a new book go straight into a slot.
- Watch a fresh save without coaching through two hours or an earlier quit. Track the first intentional setup and next chosen goal.
- Both December Windows playtests were turn-based. Time to the Thornheart in today's game is not checked.

## 4. A win pays, but a missed weapon can stay just as far away

- The Spire already previews the featured drop, lets you equip it on the result and offers Hunt again. See `TowerPanel` and `ResultScreen.Spire`.
- Floor 3 features Briar Fang. The guaranteed weapon choices on first clears of 5 and 10 are Heartwood Staff and Thornheart Blade.
- For a Mage hunting the dagger, more marks can buy gear or a cache. The Warden never sells that dagger directly.
- The later story bosses use turns. Passives and path bonuses carry over. The row and pack effects have no direct use there.
- **Mechanisms** · Self-set goals, `fixed/pincus-katkoff.md` [article], and repeated action with feedback, `fixed/narrative-and-content.md` [designer opinion].
- **Pick** · Pin the weapon and let marks finish a bad streak. Take it back to a boss that rewards the new play.
- Watch the long tail. At level 49 from zero XP, level 50 costs 17,150 XP. Floor 30 pays 827 plus 414 if training is chosen.
- That is 21 clears taking gear or 14 taking training every time, from that floor alone. This is arithmetic, not a time estimate.
- Basis in `Player.XpToNext`, `SpireHunt`, `config.ts` and `tower.ts`. Floor 30 is level 23. The highest floor level is 24 on 29.
- Bigger gaps need a payoff, `fixed/progression-and-economy.md` [designer opinion]. Prove another build changes play before adding more grind.

## The wider stage

- **Your proposal** · A fight stage 2–3× wider with waves walking right up to the hero.
- **Built since review** · Both stages scroll across two screens. The hero stands at x 220. The first attacker starts at x 910.
- Fire gets up to 0.105 s more travel from the staff. Minions use 88% scale. Up to five enemies can attack at once.
- **My pick** · Watch whether players see the rear kill and time Defend before changing the scale again.
- The strongest moment would be killing the Boar while it closes, then seeing the empty space where its attack would have been.
- I tried the older tier I Mage opening in Road test. Fire ×2 left the rear Mossling at 39 HP.
- Clearing Wind then playing Fire ×3 left it at 24 HP. Wind took the first point. Fire took the next 14.

### Campaign rules used for the comparison

- `BlockFight.cs:140–167,551–608,763–825` starts with a live front and up to two behind. The rest wait. One line pays once.
- Near hits front. Through hits 100/60/35%. Far hits front, adds half on the second at two and half on the third at three.
- These are places, independent of distance. Sending a target off camera still lets it get hit. Making it untargetable takes reach away.
- A rear death closes the line immediately. A front death starts a 1.2 s walk if anyone survives. The opening foe skips that walk.
- During the walk swings and casts wait. Attack runs and attacking Specials are blocked, including far shots.
- Draws, status ticks and rests continue. Pocket and harmless plays still work. A doubled walk spans a 1.5 s draw. A full row wastes it.
- Splitting the line into fresh fights would reset the row and weapon charge. Paying each group would also change farming.
- `blocks.ts` sets 7.2 s ordinary and 7.6 s boss casts by default. Named moves override them. Root Crush takes 4.9 s before modifiers.
- At half boss HP cast speed rises 20%. A full fast Root Crush takes about 4.08 s. A clean Defend cuts its 6 s rest by 2 s.
- A missed Defend or a late play can leave it unavailable. Catching every blow is not checked.
- Waiting to cast until contact delays danger. Letting only ranged attacks fire on approach gives them free damage. Several casters compete for one Defend.
- **Opening decision** · Each monster attacks on its own clock. A Defend can catch several blows together.

### What changes on screen

- `Design.cs` and `GameRoot.cs` fit a 1280×720 orthographic view. `BlockEffects` and `BlockReach` put the hero at x 280 or 500 and front at 760.
- The followers already scale to 80% and 60%. Gaps compress at the right edge. The current lunge is capped in `BlockMotion.cs`.
- Fitting 2× or 3× width at once halves or thirds body height, including the paper edges and sparks. The fixed HUD takes the same space.
- Following the shot can hide the hero or next target. Cast bar, tile flight and impact zoom have their own screen anchors.
- `BlockHits.cs:853–854` sets Fire's gather to 0.13/0.15/0.19 s and its flight to 0.222 s. `BlockEffects.cs:1195` gives a follow-on bolt 0.1 s.
- Wider spacing alone speeds up the picture. Closing distance shortens the visible path just when the hit should look strongest.
- Damage resolves on play. The HP bar waits for contact. Doubling the triple's flight puts contact at 0.19 + 2 × 0.222 = 0.634 s, past the 0.45 s action lock.
- A new move can start before the old hit reads. Moving damage to impact changes kills, interrupts and who gets to cast.
- **Next test** · [Step 2](PLAN.md#2-make-the-next-click-matter). Opening presses now overlap. Watch for missed warnings in a crowd.
- **Mechanism** · Telegraph the blow, `fixed/combat-and-enemies.md` [designer opinion]. Keep input immediate, `fixed/ux-onboarding.md` [article].

## Other open calls · My picks

- Keep Board for the fixed opening. Leave the campaign switch available. Board play by a new player is not checked.
- Keep class books for now. A shared shelf is a proposal in PLANS. Test the existing cross-class weapons first.
- Check Warrior timing before adjusting damage. The prior level 5 plain bot won 51% Warrior, 72% Rogue and 94% Mage against the Thornheart.
- Leave Spire 20 and 28 alone until a real attempt explains the loss. See PLANS, Spire follow-up.
- Keep glow local to the skill while testing Fire. The full look and a second batch are open.
- Test privately before a public demo. The proposed $9.99–$12.99 range is unverified for this fight.
- Bot sources in `IMPROVEMENTS_2026-10.md`, Any class, any weapon kind and Weapon combos. Bot runs not repeated here.
