import type { FeatureDef } from './types';

/**
 * Systems that open up as the story goes, so the first hour stays simple. Each unlocks when its boss quest's objective
 * is met, on the kill (`unlockedBy`), or when the hero first walks into one of its rooms (`unlockedByVisit`), and is announced once with a
 * "New!" popup. The opening road has fights, elements, the shop and rolled gear only.
 */
export const FEATURES: FeatureDef[] = [
  // On reaching Brindlemoor (the end of the opening road). The later towns are listed too: a save from before the map
  // (v12) only remembers the town of the area it was in, and the road to them runs through Brindlemoor anyway.
  {
    id: 'elites',
    quiet: true,
    name: 'Elite monsters',
    text: 'Now and then a monster spawns as an Elite: bigger, glowing gold, with one affix. Tougher, but 3x XP and gold and a guaranteed piece of gear.',
    short: 'Tougher, 3x XP and gold, always drop gear.',
    unlockedByVisit: ['brindlemoor', 'reedwatch', 'hearthold'],
    picture: { art: 'news_elites' },
  },
  {
    id: 'chests',
    quiet: true,
    name: 'Treasure chests',
    text: 'Some monster rooms hide a chest. Walk into it for gold, materials and often gear.',
    short: 'Some monster rooms hide a chest.',
    unlockedByVisit: ['brindlemoor', 'reedwatch', 'hearthold'],
    picture: { art: 'news_chests' },
  },
  {
    id: 'bank',
    quiet: true,
    name: 'Bank',
    text: 'Your own storage, opened from the Menu in any town. Keep gear and items you are not carrying, and buy more rows for gold.',
    short: 'Store gear and items in any town.',
    unlockedByVisit: ['brindlemoor', 'reedwatch', 'hearthold'],
    picture: { items: ['iron_sword'] },
  },
  // After Chapter 1
  {
    id: 'weapon_swap',
    name: 'Spare weapon',
    text: 'Carry a second weapon in the Spare slot (Inventory) and swap to it mid-fight with Swap. It costs your turn, so bring one of the element your foe is weak to.',
    short: 'Swap to a second weapon mid-fight.',
    unlockedBy: 'heart_of_thorns',
    picture: { items: ['iron_sword', 'emberbrand'] },
  },
  {
    id: 'tower',
    name: 'The Spire',
    text: 'The Warden has opened the Spire behind Brindlemoor: floor after floor of hard fights, each with a twist. First clears pay marks for his wares.',
    short: 'Floor after floor of hard fights.',
    unlockedBy: 'heart_of_thorns',
    picture: { art: 'news_spire' },
  },
  {
    id: 'materials',
    name: 'Materials',
    text: 'Monsters now drop parts and elemental essences. They sit in their own pouch (Inventory, Materials tab). Keep them: they will matter soon.',
    unlockedBy: 'heart_of_thorns',
    // Off while crafting is: only quests that ask for a material make it drop.
    disabled: true,
  },
  // On reaching a second town
  {
    id: 'coach',
    name: 'Travel between towns',
    text: 'Every town has a driver now. Ride to any town you have walked into, for a few gold. Odo waits by his wagon on the square in Brindlemoor.',
    short: 'Ride to any town you have walked into.',
    unlockedByVisit: ['reedwatch', 'hearthold'],
    picture: { art: 'npc_odo' },
  },
  // After the Bogmother
  {
    id: 'mimics',
    name: 'Mimics',
    text: 'Some chests bite. Watch for one that breathes, or whose lid twitches when you come near.',
    short: 'Some chests bite.',
    unlockedBy: 'mother_of_the_mire',
    picture: { art: 'mon_mimic' },
  },
  // After Chapter 2
  {
    id: 'forge',
    name: "Hulda's forge",
    text: 'Hulda the smith has opened her forge in Brindlemoor: craft gear from materials, reinforce it up to +10, hone its quality and salvage what you do not need.',
    unlockedBy: 'eye_of_the_storm',
    // Crafting is off for now: gear gets stronger by reworking it at the shop counters instead (src/game/Rework.ts).
    disabled: true,
  },
  {
    id: 'sigils',
    name: 'Sigils',
    text: 'Dropped gear can now be a rare Sigil version: stronger, glowing, and with extra lines (Dawn +1, Dusk +2, Eclipse +3). Bosses drop them most.',
    short: 'Rare, stronger gear with extra lines.',
    unlockedBy: 'eye_of_the_storm',
    picture: { items: ['iron_sword'], sigil: 'dawn' },
  },
  // The last two bosses each open a rarer Sigil tier (until then a rarer roll falls to the best open tier).
  {
    id: 'sigils_dusk',
    name: 'Dusk Sigils',
    text: 'Dusk Sigils can drop: two extra lines.',
    short: 'Dusk Sigils can drop: two extra lines.',
    unlockedBy: 'the_old_one',
    picture: { items: ['iron_sword'], sigil: 'dusk' },
  },
  {
    id: 'sigils_eclipse',
    name: 'Eclipse Sigils',
    text: 'Eclipse Sigils can drop: three extra lines.',
    short: 'Eclipse Sigils can drop: three extra lines.',
    unlockedBy: 'the_frozen_roost',
    picture: { items: ['iron_sword'], sigil: 'eclipse' },
  },
];
