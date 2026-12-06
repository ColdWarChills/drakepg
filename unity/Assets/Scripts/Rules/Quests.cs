using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>Story quests, a port of src/game/Quests.ts. Status: locked, rank, available, active, ready or done.</summary>
    public static class Quests
    {
        public static int Progress(Player player, QuestDef quest)
        {
            var o = quest.Objective;
            if (o.Kind == "collect") return System.Math.Min(o.Count, player.CountItem(o.ItemId));
            return player.Data.Quests.TryGetValue(quest.Id, out var s) ? s.Count : 0;
        }

        public static string Status(Player player, QuestDef quest)
        {
            player.Data.Quests.TryGetValue(quest.Id, out var state);
            if (state?.Status == "done") return "done";
            if (state?.Status == "active") return Progress(player, quest) >= quest.Objective.Count ? "ready" : "active";
            if (quest.Requires != null && !Beaten(player, quest.Requires)) return "locked";
            if (quest.RequiresRank != null && !Guild.HasRank(player, quest.RequiresRank)) return "rank";
            return "available";
        }

        public static bool Started(Player player, string questId) => player.Data.Quests.ContainsKey(questId);

        /// <summary>Its objective is met (turned in or not): what a boss quest opens (features, Spire flights, the way on, the errand after it) opens on the kill.</summary>
        public static bool Beaten(Player player, string questId)
        {
            if (!player.Data.Quests.TryGetValue(questId, out var state)) return false;
            if (state.Status == "done") return true;
            var quest = Db.Quest(questId);
            return state.Status == "active" && Progress(player, quest) >= quest.Objective.Count;
        }

        /// <summary>A story boss's quest: a room's boss stands for it. Its boss is there from the start, and killing it counts without taking the quest.</summary>
        public static bool IsBossQuest(QuestDef quest) => Db.Data.Rooms.Any(r => r.Boss?.QuestId == quest.Id);

        /// <summary>True while killing this monster would count for a quest: an active one, or a story boss's quest nobody has taken yet.</summary>
        public static bool NeedsKill(Player player, string monsterId) =>
            Db.Quests().Any(q =>
            {
                if (q.Objective.Kind != "kill" || q.Objective.MonsterId != monsterId) return false;
                var status = Status(player, q);
                return status == "active" || (status == "available" && IsBossQuest(q));
            });

        /// <summary>How strong the quest's foe is (0 if it names none): a giver offers the lowest first.</summary>
        static double Level(QuestDef quest) => quest.Objective.Kind == "kill" && quest.Objective.MonsterId != null ? Db.Monster(quest.Objective.MonsterId).Level : 0;

        /// <summary>The story boss to go for next: the lowest-level one not beaten yet (for the tracker). Null once all are down.</summary>
        public static (QuestDef quest, MonsterDef monster, RoomDef room)? NextBoss(Player player)
        {
            var quest = Db.Quests().Where(q => IsBossQuest(q) && !Beaten(player, q.Id)).OrderBy(Level).FirstOrDefault();
            if (quest == null) return null;
            var room = Db.Data.Rooms.First(r => r.Boss?.QuestId == quest.Id);
            return (quest, Db.Monster(room.Boss.MonsterId), room);
        }

        /// <summary>What the hero still has to stock up on (QuestDef.Prep): the first open quest's with fewer of the item than it asks. Null when nothing is owed.</summary>
        public class PrepNeed
        {
            public string ItemId, ItemName, NpcId, NpcName, Room;
            public int Have, Need;
        }

        public static PrepNeed Prep(Player player)
        {
            foreach (var q in Db.Quests())
            {
                if (q.Prep == null) continue;
                var status = Status(player, q);
                if (status != "available" && status != "active") continue;
                var have = player.CountItem(q.Prep.ItemId);
                if (have >= q.Prep.Count) continue;
                var room = Db.Data.Rooms.FirstOrDefault(r => r.Npcs != null && r.Npcs.Any(n => n.Id == q.Prep.NpcId));
                var npc = room?.Npcs.First(n => n.Id == q.Prep.NpcId);
                if (npc == null) continue;
                return new PrepNeed { ItemId = q.Prep.ItemId, ItemName = Db.Item(q.Prep.ItemId).Name, NpcId = npc.Id, NpcName = npc.Name, Room = room.Name, Have = have, Need = q.Prep.Count };
            }
            return null;
        }

        public static bool QuestWantsItem(Player player, string itemId) =>
            Db.Quests().Any(q => q.Objective.Kind == "collect" && q.Objective.ItemId == itemId && Status(player, q) == "active");

        public static bool WantsElite(Player player) =>
            Db.Quests().Any(q => q.Objective.Kind == "kill" && q.Objective.Elite && q.Objective.MonsterId == null && Status(player, q) == "active");

        static bool ObjectiveMatches(QuestDef quest, MonsterDef monster)
        {
            var o = quest.Objective;
            if (o.Kind != "kill") return false;
            return (o.MonsterId == null || o.MonsterId == monster.Id) && (!o.Elite || monster.Elite != null);
        }

        public static bool Done(Player player, string questId) => player.Data.Quests.TryGetValue(questId, out var s) && s.Status == "done";

        /// <summary>The room the quest's giver stands in (null if no room has them).</summary>
        public static RoomDef GiverRoom(QuestDef quest) => Db.Data.Rooms.FirstOrDefault(r => r.Npcs != null && r.Npcs.Any(n => n.Id == quest.Giver));

        public static string GiverName(QuestDef quest) =>
            GiverRoom(quest)?.Npcs.First(n => n.Id == quest.Giver).Name ?? "the quest giver";

        /// <summary>What beating this quest's boss opens: the road on past its room, the quest that needs it (who gives it when that is someone else, the Guild rank it needs), then the features it unlocks.</summary>
        public static List<string> Opens(QuestDef quest)
        {
            var room = Db.Data.Rooms.FirstOrDefault(r => r.Boss?.QuestId == quest.Id);
            var roads = room?.Exits.Where(e => e.Guarded).Select(e => $"the road to {Db.Room(e.To).Name}") ?? Enumerable.Empty<string>();
            return roads.Concat(Db.Quests().Where(q => q.Requires == quest.Id).Select(q => NextQuest(q, quest)))
                .Concat(Db.Data.Features.Where(f => f.UnlockedBy == quest.Id && !f.Disabled).Select(f => f.Name)).ToList();
        }

        static string NextQuest(QuestDef next, QuestDef done)
        {
            var notes = new List<string> { "new quest" };
            if (next.Giver != done.Giver)
            {
                var room = GiverRoom(next);
                notes.Add($"from {GiverName(next)}{(room != null ? $" in {room.Name}" : "")}");
            }
            if (next.RequiresRank != null) notes.Add($"Guild rank {next.RequiresRank}");
            return $"{next.Name} ({string.Join(", ", notes)})";
        }

        /// <summary>The quest this NPC has something to say about: ready > available > active > rank; with several of one kind, the lowest-level foe first.</summary>
        public static (QuestDef quest, string status)? ForNpc(Player player, string npcId)
        {
            var mine = Db.Quests().Where(q => q.Giver == npcId).OrderBy(Level).Select(q => (q, Status(player, q))).ToList();
            foreach (var wanted in new[] { "ready", "available", "active", "rank" })
                foreach (var hit in mine) if (hit.Item2 == wanted) return hit;
            return null;
        }

        public static QuestDef WaitingOnRank(Player player) => Db.Quests().FirstOrDefault(q => Status(player, q) == "rank");

        public static List<(QuestDef quest, string status, int count)> Active(Player player) =>
            Db.Quests().Select(q => (q, Status(player, q), Progress(player, q))).Where(x => x.Item2 == "active" || x.Item2 == "ready").ToList();

        public static void Accept(Player player, QuestDef quest)
        {
            if (Status(player, quest) != "available") return;
            player.Data.Quests[quest.Id] = new QuestState { Status = "active", Count = 0 };
        }

        public class Update
        {
            public QuestDef Quest;
            public int Count, Target;
        }

        /// <summary>Count a kill toward every active quest that wants it. A story boss beaten before its quest was taken starts and finishes that quest in one go (the reward waits at the giver); a Heroic rematch never does.</summary>
        public static List<Update> RecordKill(Player player, MonsterDef monster)
        {
            var updates = new List<Update>();
            foreach (var quest in Db.Quests())
            {
                if (!monster.IsHeroic && IsBossQuest(quest) && ObjectiveMatches(quest, monster) && Status(player, quest) == "available")
                    player.Data.Quests[quest.Id] = new QuestState { Status = "active", Count = 0 };
                if (!player.Data.Quests.TryGetValue(quest.Id, out var state) || state.Status != "active" || !ObjectiveMatches(quest, monster)) continue;
                if (state.Count >= quest.Objective.Count) continue;
                state.Count += 1;
                updates.Add(new Update { Quest = quest, Count = state.Count, Target = quest.Objective.Count });
            }
            return updates;
        }

        public class TurnInResult
        {
            public Rewards Rewards;
            public int LevelsGained;
            public List<SkillDef> NewSkills;
        }

        public static TurnInResult TurnIn(Player player, QuestDef quest, IRng rng)
        {
            if (Status(player, quest) != "ready") return null;
            var o = quest.Objective;
            if (o.Kind == "collect" && !player.RemoveItem(o.ItemId, o.Count)) return null;
            player.Data.Quests[quest.Id] = new QuestState { Status = "done", Count = o.Count };
            string classItem = null;
            quest.Rewards.ClassItems?.TryGetValue(player.Data.ClassId, out classItem);
            var ids = new List<string>(quest.Rewards.Items ?? new List<string>());
            if (classItem != null) ids.Add(classItem);
            // Story bosses teach every class a skill: its book.
            string classBook = null;
            quest.Rewards.ClassBooks?.TryGetValue(player.Data.ClassId, out classBook);
            if (classBook != null) ids.Add(Books.BookId(classBook));
            var rewards = new Rewards
            {
                Xp = quest.Rewards.Xp * Cheats.Rates,
                Gold = quest.Rewards.Gold * Cheats.Rates,
                Items = ids.Select(id => Items.GrantFor(id, rng)).ToList(),
            };
            var levelBefore = player.Level;
            var levels = player.GrantRewards(rewards, true).levels;
            return new TurnInResult { Rewards = rewards, LevelsGained = levels, NewSkills = player.SkillsLearnedSince(levelBefore) };
        }
    }

    /// <summary>Visited rooms, gate guards, the Recall Scroll and the town drivers, a port of src/game/Travel.ts.</summary>
    public static class Travel
    {
        public const string RecallScroll = "recall_scroll";

        public static bool VisitRoom(Player player, string roomId)
        {
            var first = !player.Data.Visited.Contains(roomId);
            if (first) player.Data.Visited.Add(roomId);
            if (Db.Room(roomId).Town != null) player.Data.LastTown = roomId;
            return first;
        }

        /// <summary>The boss standing in this room right now (the class's variant), or null. A quest boss is always there; a gate guard until beaten.</summary>
        public static string RoomBoss(Player player, RoomDef room)
        {
            var b = room.Boss;
            if (b == null) return null;
            if (b.QuestId == null && player.Data.GuardsBeaten.Contains(room.Id)) return null;
            return b.ByClass != null && b.ByClass.TryGetValue(player.Data.ClassId, out var id) ? id : b.MonsterId;
        }

        /// <summary>
        /// The lowest level the area behind a room recommends when that is `Balance.Danger.Gap` or more above the hero's (the exit's red
        /// mark), else 0. Rooms with no monsters of their own (towns, quiet rooms) are never dangerous.
        /// </summary>
        public static int DangerLevel(Player player, string roomId)
        {
            if (!Db.HasRoom(roomId)) return 0;
            var zoneId = Db.Room(roomId).ZoneId;
            if (zoneId == null) return 0;
            var low = Db.Zone(zoneId).RecommendedLevel[0];
            return low - player.Level >= Db.B.Danger.Gap ? low : 0;
        }

        public static bool IsGuard(RoomDef room) => room.Boss != null && room.Boss.QuestId == null;

        /// <summary>A way that isn't there yet: its quest can't be picked up, or its system hasn't opened (the Spire before its chapter).</summary>
        public static bool ExitHidden(Player player, RoomExit exit) =>
            (exit.RequiresFeature != null && !Features.On(player, exit.RequiresFeature)) ||
            (exit.RequiresQuest != null && Quests.Status(player, Db.Quest(exit.RequiresQuest)) == "locked");

        /// <summary>Its quest (if any) is accepted, and a guarded exit's boss is beaten: a gate guard gone, or a story boss killed once (it stays for rematches).</summary>
        public static bool ExitOpen(Player player, RoomDef room, RoomExit exit)
        {
            if (exit.RequiresFeature != null && !Features.On(player, exit.RequiresFeature)) return false;
            if (exit.RequiresQuest != null && !Quests.Started(player, exit.RequiresQuest)) return false;
            if (!exit.Guarded) return true;
            return room.Boss?.QuestId != null ? Quests.Beaten(player, room.Boss.QuestId) : RoomBoss(player, room) == null;
        }

        public static void RecordGuard(Player player, string roomId, string monsterId)
        {
            var room = Db.Room(roomId);
            if (IsGuard(room) && RoomBoss(player, room) == monsterId) player.Data.GuardsBeaten.Add(roomId);
        }

        public static RoomDef AreaTown(string areaId) => Db.Data.Rooms.FirstOrDefault(r => r.Map.Area == areaId && r.Town != null);

        /// <summary>Null reason = ok, and `town` is where it goes.</summary>
        public static (RoomDef town, string reason) RecallCheck(Player player, string hereRoomId)
        {
            if (player.CountItem(RecallScroll) <= 0) return (null, "No Recall Scrolls left. Town shops sell them.");
            var id = player.Data.LastTown;
            if (id == null) return (null, "You have not reached a town yet.");
            var town = Db.Room(id);
            if (id == hereRoomId) return (null, $"You are already in {town.Name}.");
            return (town, null);
        }

        public static Location UseRecall(Player player, string hereRoomId)
        {
            var (town, reason) = RecallCheck(player, hereRoomId);
            if (reason != null || !player.RemoveItem(RecallScroll)) return null;
            return new Location { RoomId = town.Id, X = town.Town.X, Y = town.Town.Y };
        }

        /// <summary>Rooms on the shortest road between two rooms, through any exit (locks don't count).</summary>
        public static double RoomsBetween(string fromId, string toId)
        {
            if (fromId == toId) return 0;
            var seen = new HashSet<string> { fromId };
            var frontier = new List<string> { fromId };
            for (var steps = 1; frontier.Count > 0; steps++)
            {
                var next = new List<string>();
                foreach (var id in frontier)
                {
                    foreach (var exit in Db.Room(id).Exits)
                    {
                        if (exit.To == toId) return steps;
                        if (seen.Add(exit.To)) next.Add(exit.To);
                    }
                }
                frontier = next;
            }
            return double.PositiveInfinity;
        }

        /// <summary>A town a driver can take you to, its fare from here, and why you can't go yet (null = you can).</summary>
        public class CoachStop
        {
            public RoomDef Town;
            public double Fare;
            public string Reason;
        }

        /// <summary>Every other town, nearest first, with its fare from the driver's town.</summary>
        public static List<CoachStop> CoachStops(Player player, string hereRoomId) =>
            Db.Data.Rooms.Where(r => r.Town != null && r.Id != hereRoomId)
                .Select(town => new CoachStop { Town = town, Fare = RoomsBetween(hereRoomId, town.Id) * Db.B.Coach.FarePerRoom })
                .OrderBy(s => s.Fare)
                .Select(s =>
                {
                    s.Reason = !player.Data.Visited.Contains(s.Town.Id) ? "Not reached yet" : player.Gold < s.Fare ? "Not enough gold" : null;
                    return s;
                })
                .ToList();

        /// <summary>Pay the fare: you get the landing spot in that town. Null if the ride isn't possible.</summary>
        public static Location Ride(Player player, string hereRoomId, string townId)
        {
            var stop = CoachStops(player, hereRoomId).FirstOrDefault(s => s.Town.Id == townId);
            if (stop == null || stop.Reason != null) return null;
            player.Data.Gold -= stop.Fare;
            return new Location { RoomId = stop.Town.Id, X = stop.Town.Town.X, Y = stop.Town.Town.Y };
        }
    }
}
