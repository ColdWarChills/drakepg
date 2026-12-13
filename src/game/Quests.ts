import { db } from '../data/db';
import type { MonsterDef, QuestDef, SkillDef } from '../data/types';
import { ROOMS } from '../data/world';
import { bookId } from './Books';
import { cheats } from './cheats';
import { hasRank } from './Guild';
import { grantFor } from './Items';
import type { Player, Rewards } from './Player';

/**
 * - locked: prerequisite not done yet
 * - rank: prerequisite done, but the Adventurers' Guild hasn't ranked you high enough yet
 * - available: can be accepted from the giver
 * - active: accepted, objective not met
 * - ready: objective met, turn in at the giver
 * - done: turned in
 */
export type QuestStatus = 'locked' | 'rank' | 'available' | 'active' | 'ready' | 'done';

/** How far along the objective is: kills counted so far, or items of the kind in the bag (capped at the target). */
export function questProgress(player: Player, quest: QuestDef): number {
  const o = quest.objective;
  if (o.kind === 'collect') return Math.min(o.count, player.countItem(o.itemId));
  return player.data.quests[quest.id]?.count ?? 0;
}

export function questStatus(player: Player, quest: QuestDef): QuestStatus {
  const state = player.data.quests[quest.id];
  if (state?.status === 'done') return 'done';
  if (state?.status === 'active') return questProgress(player, quest) >= quest.objective.count ? 'ready' : 'active';
  if (quest.requires && !questBeaten(player, quest.requires)) return 'locked';
  if (quest.requiresRank && !hasRank(player, quest.requiresRank)) return 'rank';
  return 'available';
}

/**
 * Its objective is met (turned in or not): what a boss quest opens (features, Spire flights, the way on past the boss,
 * the errand after it) opens on the kill, not at the giver.
 */
export function questBeaten(player: Player, questId: string): boolean {
  const state = player.data.quests[questId];
  if (state?.status === 'done') return true;
  return state?.status === 'active' && questProgress(player, db.quest(questId)) >= db.quest(questId).objective.count;
}

/** A story boss's quest: a room's boss stands for it. Its boss is there from the start, and killing it counts without taking the quest. */
export function isBossQuest(quest: QuestDef): boolean {
  return ROOMS.some((r) => r.boss?.questId === quest.id);
}

/** Accepted or finished: used for exits and bosses that open once a quest starts. */
export function questStarted(player: Player, questId: string): boolean {
  return player.data.quests[questId] !== undefined;
}

/** True while killing this monster would count for a quest: an active one, or a story boss's quest nobody has taken yet. */
export function questNeedsKill(player: Player, monsterId: string): boolean {
  return db.quests().some((q) => {
    if (q.objective.kind !== 'kill' || q.objective.monsterId !== monsterId) return false;
    const status = questStatus(player, q);
    return status === 'active' || (status === 'available' && isBossQuest(q));
  });
}

/** True while an active quest asks you to bring this item (so it drops even if its kind is still locked). */
export function questWantsItem(player: Player, itemId: string): boolean {
  return db.quests().some((q) => q.objective.kind === 'collect' && q.objective.itemId === itemId && questStatus(player, q) === 'active');
}

/** True while an active quest wants any Elite (they spawn more often then). */
export function questWantsElite(player: Player): boolean {
  return db.quests().some((q) => q.objective.kind === 'kill' && q.objective.elite && !q.objective.monsterId && questStatus(player, q) === 'active');
}

/** Does killing this monster count for the quest? Elites keep their base monster's id. */
function objectiveMatches(quest: QuestDef, monster: MonsterDef): boolean {
  const o = quest.objective;
  if (o.kind !== 'kill') return false;
  return (!o.monsterId || o.monsterId === monster.id) && (!o.elite || monster.elite !== undefined);
}

export function questDone(player: Player, questId: string): boolean {
  return player.data.quests[questId]?.status === 'done';
}

/** How strong the quest's foe is (0 if it names none): a giver offers the lowest first. */
function questLevel(quest: QuestDef): number {
  const o = quest.objective;
  return o.kind === 'kill' && o.monsterId ? db.monster(o.monsterId).level : 0;
}

/**
 * The quest this NPC has something to say about, most urgent first: ready > available > active > waiting on a rank.
 * With several of one kind (boss quests are all open at once), the one with the lowest-level foe.
 */
export function questForNpc(player: Player, npcId: string): { quest: QuestDef; status: QuestStatus } | null {
  const mine = db
    .quests()
    .filter((q) => q.giver === npcId)
    .map((quest) => ({ quest, status: questStatus(player, quest) }))
    .sort((a, b) => questLevel(a.quest) - questLevel(b.quest));
  for (const wanted of ['ready', 'available', 'active', 'rank'] as const) {
    const hit = mine.find((q) => q.status === wanted);
    if (hit) return hit;
  }
  return null;
}

/** The next story quest, if all that stands in its way is a Guild rank. For the tracker and the giver. */
export function questWaitingOnRank(player: Player): QuestDef | null {
  return db.quests().find((q) => questStatus(player, q) === 'rank') ?? null;
}

/** The story boss to go for next: the lowest-level one not beaten yet (for the tracker). Null once all are down. */
export function nextBoss(player: Player): { quest: QuestDef; monster: MonsterDef; roomId: string } | null {
  const left = db
    .quests()
    .filter((q) => isBossQuest(q) && !questBeaten(player, q.id))
    .sort((a, b) => questLevel(a) - questLevel(b));
  if (left.length === 0) return null;
  const quest = left[0];
  const room = ROOMS.find((r) => r.boss?.questId === quest.id)!;
  return { quest, monster: db.monster(room.boss!.monsterId), roomId: room.id };
}

/** What the hero still has to stock up on (`QuestDef.prep`): the first open quest's with fewer of the item than it asks. Null when nothing is owed. */
export function questPrep(player: Player): { itemId: string; have: number; need: number; npcId: string; roomId: string } | null {
  for (const q of db.quests()) {
    if (!q.prep) continue;
    const status = questStatus(player, q);
    if (status !== 'available' && status !== 'active') continue;
    const have = player.countItem(q.prep.itemId);
    if (have >= q.prep.count) continue;
    const room = ROOMS.find((r) => r.npcs?.some((n) => n.id === q.prep!.npcId));
    if (!room) continue;
    return { itemId: q.prep.itemId, have, need: q.prep.count, npcId: q.prep.npcId, roomId: room.id };
  }
  return null;
}

/** Quests in progress, for the on-screen tracker. */
export function activeQuests(player: Player): { quest: QuestDef; status: QuestStatus; count: number }[] {
  return db
    .quests()
    .map((quest) => ({ quest, status: questStatus(player, quest), count: questProgress(player, quest) }))
    .filter((q) => q.status === 'active' || q.status === 'ready');
}

export function acceptQuest(player: Player, quest: QuestDef): void {
  if (questStatus(player, quest) !== 'available') return;
  player.data.quests[quest.id] = { status: 'active', count: 0 };
}

export interface QuestProgress {
  quest: QuestDef;
  count: number;
  target: number;
}

/**
 * Count a defeated monster toward every active quest that wants it. A story boss beaten before its quest was taken
 * starts and finishes that quest in one go (its reward waits at the giver); a Heroic rematch never does.
 */
export function recordKill(player: Player, monster: MonsterDef): QuestProgress[] {
  const updates: QuestProgress[] = [];
  for (const quest of db.quests()) {
    if (!monster.isHeroic && isBossQuest(quest) && objectiveMatches(quest, monster) && questStatus(player, quest) === 'available') {
      player.data.quests[quest.id] = { status: 'active', count: 0 };
    }
    const state = player.data.quests[quest.id];
    if (state?.status !== 'active' || !objectiveMatches(quest, monster)) continue;
    if (state.count >= quest.objective.count) continue;
    state.count += 1;
    updates.push({ quest, count: state.count, target: quest.objective.count });
  }
  return updates;
}

export interface TurnInResult {
  rewards: Rewards;
  levelsGained: number;
  newSkills: SkillDef[];
}

export function turnInQuest(player: Player, quest: QuestDef): TurnInResult | null {
  if (questStatus(player, quest) !== 'ready') return null;
  const o = quest.objective;
  if (o.kind === 'collect' && !player.removeItem(o.itemId, o.count)) return null;
  player.data.quests[quest.id] = { status: 'done', count: o.count };
  const classItem = quest.rewards.classItems?.[player.data.classId];
  // Story bosses teach every class a skill: its book.
  const classBook = quest.rewards.classBooks?.[player.data.classId];
  const rewards: Rewards = {
    // Testing rates (`cheats.rates`) multiply XP and gold.
    xp: quest.rewards.xp * cheats.rates,
    gold: quest.rewards.gold * cheats.rates,
    items: [...(quest.rewards.items ?? []), ...(classItem ? [classItem] : []), ...(classBook ? [bookId(classBook)] : [])].map((id) => grantFor(id)),
  };
  const levelBefore = player.level;
  // Quest rewards may overflow a full bag rather than be lost.
  const levelsGained = player.grantRewards(rewards, true).levels;
  return { rewards, levelsGained, newSkills: player.skillsLearnedSince(levelBefore) };
}
