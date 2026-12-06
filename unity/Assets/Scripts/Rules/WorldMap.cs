using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    public class MapNode
    {
        public RoomDef Room;
        public int X, Y;
        public bool Visited, Here;
        /// <summary>The level the room's area starts at when that is far above the hero's (Travel.DangerLevel), else 0.</summary>
        public int Danger;
        /// <summary>town, boss, campfire.</summary>
        public List<string> Icons = new List<string>();
        /// <summary>"!", "?", "target" or null.</summary>
        public string Quest;
    }

    public class MapLink
    {
        public MapNode A, B;
        public bool Open;
    }

    public class MapStub
    {
        public MapNode From;
        /// <summary>The room it leads to.</summary>
        public string To;
        public string Side, Label;
        public MapAreaDef Area;
        public bool Open;
        /// <summary>That room's danger level (Travel.DangerLevel), else 0.</summary>
        public int Danger;
    }

    /// <summary>What a map is opened for (a hunt, a quest, a person to see): its words and the rooms that count as there.</summary>
    public class MapGoal
    {
        public string Label;
        public Func<RoomDef, bool> IsTarget;

        /// <summary>A hunt: where its monsters roam; once done, any Guild Clerk.</summary>
        public static MapGoal ForHunt(Hunt h, bool ready = false) => ready
            ? new MapGoal { Label = "Hand in", IsTarget = r => r.Npcs.Any(n => n.Role.Kind == "guild") }
            : new MapGoal { Label = Guild.Goal(h), IsTarget = r => WorldMap.HuntRoom(h, r) };

        /// <summary>A story quest: where its monster is (its boss room, or rooms whose monsters include it); once done, its giver.</summary>
        public static MapGoal ForQuest(QuestDef quest, string status)
        {
            if (status == "ready") return Person(quest.Giver, Quests.GiverName(quest));
            var id = quest.Objective.MonsterId;
            return new MapGoal
            {
                Label = quest.Name,
                IsTarget = r => id != null && (r.Boss?.MonsterId == id || ((r.MonsterCount ?? 0) != 0 && r.ZoneId != null && Db.Zone(r.ZoneId).Encounters.Any(e => e.MonsterId == id))),
            };
        }

        /// <summary>The room a person stands in.</summary>
        public static MapGoal Person(string npcId, string label) => new MapGoal { Label = label, IsTarget = r => r.Npcs.Any(n => n.Id == npcId) };

        /// <summary>One room.</summary>
        public static MapGoal Room(string roomId, string label) => new MapGoal { Label = label, IsTarget = r => r.Id == roomId };
    }

    /// <summary>
    /// The way from the hero's room to a goal (WorldMap.FindWay): the rooms walked through, counted in rooms. Found when the
    /// room it leads to has been visited; else it ends at the last visited room on the way (`Stop`), with `Next` the room past it.
    /// </summary>
    public class MapWay
    {
        /// <summary>From the hero's room (first) to the target when found, else to `Stop`.</summary>
        public List<string> Rooms = new List<string>();
        /// <summary>The visited room the way leads to; null when not found yet.</summary>
        public string Target;
        /// <summary>Not found: the last visited room on the way (the map's arrow), and the room past it.</summary>
        public string Stop, Next;
        /// <summary>The way runs through an exit that is shut for now (a guard, a boss not beaten).</summary>
        public bool Shut;
        /// <summary>The whole way from here, past what is known (the exit to take from here is its second room).</summary>
        public List<string> Full = new List<string>();

        public bool Found => Target != null;
        /// <summary>Rooms from here to the target (0: you are in it); -1 when not found.</summary>
        public int Steps => Found ? Rooms.Count - 1 : -1;
        /// <summary>The room to walk into next from here, or null (already there, or no way).</summary>
        public string FirstStep => Full.Count > 1 ? Full[1] : null;
        /// <summary>The map page to open on: the target's, else the stop's.</summary>
        public string Page => WorldMap.AreaOf(Found ? Target : Stop).Id;
    }

    public class AreaMap
    {
        public MapAreaDef Area;
        public List<MapNode> Nodes = new List<MapNode>();
        public List<MapLink> Links = new List<MapLink>();
        public List<MapStub> Stubs = new List<MapStub>();
        public int MinX, MaxX, MinY, MaxY;
    }

    /// <summary>What the map shows, a port of src/game/WorldMap.ts.</summary>
    public static class WorldMap
    {
        static bool ExitVisible(Player player, RoomExit exit)
        {
            if (exit.Side != "back" && exit.Side != "down") return true;
            return !Travel.ExitHidden(player, exit);
        }

        static HashSet<string> ShownRooms(Player player, string here)
        {
            var visited = new HashSet<string>(player.Data.Visited) { here };
            var shown = new HashSet<string>(visited);
            foreach (var id in visited)
            {
                if (!Db.HasRoom(id)) continue;
                foreach (var exit in Db.Room(id).Exits) if (ExitVisible(player, exit)) shown.Add(exit.To);
            }
            return shown;
        }

        static string QuestMark(Player player, RoomDef room, MapGoal focus)
        {
            // One goal's map: only its rooms are marked.
            if (focus != null) return focus.IsTarget(room) ? "target" : null;
            var npcs = new HashSet<string>(room.Npcs.Select(n => n.Id));
            if (room.Npcs.Any(n => n.Role.Kind == "guild") && Guild.AnyHuntReady(player)) return "?";
            string mark = null;
            foreach (var quest in Db.Quests())
            {
                var status = Quests.Status(player, quest);
                if (npcs.Contains(quest.Giver) && status == "ready") return "?";
                if (npcs.Contains(quest.Giver) && status == "available") mark = "!";
                if (mark != null || status != "active" || quest.Objective.Kind != "kill" || quest.Objective.MonsterId == null) continue;
                var id = quest.Objective.MonsterId;
                var here = room.Boss?.MonsterId == id || ((room.MonsterCount ?? 0) != 0 && room.ZoneId != null && Db.Zone(room.ZoneId).Encounters.Any(e => e.MonsterId == id));
                if (here) mark = "target";
            }
            if (mark != null || (room.MonsterCount ?? 0) == 0 || room.ZoneId == null) return mark;
            var (monsters, zones) = Guild.HuntTargets(player);
            var zone = Db.Zone(room.ZoneId);
            if (zones.Contains(zone.Id) || zone.Encounters.Any(e => monsters.Contains(e.MonsterId))) return "target";
            return mark;
        }

        /// <summary>A room where this hunt can be done: its monster lives there (any monster in its zone, for a gather hunt).</summary>
        public static bool HuntRoom(Hunt h, RoomDef room)
        {
            if ((room.MonsterCount ?? 0) == 0 || room.ZoneId == null) return false;
            return h.Kind == "gather" ? room.ZoneId == h.ZoneId : Db.Zone(room.ZoneId).Encounters.Any(e => e.MonsterId == h.MonsterId);
        }

        /// <summary>
        /// Shortest ways from `here` over exits that are there (not hidden) and, with `openOnly`, open (Travel.ExitOpen):
        /// each reached room's previous room on its shortest way, in the order reached (breadth first, exits in data order).
        /// </summary>
        static (List<string> order, Dictionary<string, string> from) Spread(Player player, string here, bool openOnly)
        {
            var from = new Dictionary<string, string> { [here] = null };
            var order = new List<string> { here };
            for (int i = 0; i < order.Count; i++)
            {
                var room = Db.Room(order[i]);
                foreach (var exit in room.Exits)
                {
                    if (from.ContainsKey(exit.To) || !Db.HasRoom(exit.To) || Travel.ExitHidden(player, exit)) continue;
                    if (openOnly && !Travel.ExitOpen(player, room, exit)) continue;
                    from[exit.To] = room.Id;
                    order.Add(exit.To);
                }
            }
            return (order, from);
        }

        static List<string> PathTo(Dictionary<string, string> from, string to)
        {
            var path = new List<string>();
            for (var id = to; id != null; id = from[id]) path.Add(id);
            path.Reverse();
            return path;
        }

        /// <summary>
        /// The way from `here` to the goal, counted in rooms, over exits the hero may use (Travel.ExitOpen). A target room the
        /// hero has been to wins over a nearer one never seen. Not been to any: the way to the nearest stops at the last visited
        /// room on it. No open way at all: the way through shut exits, flagged `Shut`, stopping before the first shut one.
        /// Null when no room counts.
        /// </summary>
        public static MapWay FindWay(Player player, string here, MapGoal goal)
        {
            var visited = new HashSet<string>(player.Data.Visited) { here };
            var (order, from) = Spread(player, here, true);
            var hits = order.Where(id => goal.IsTarget(Db.Room(id))).ToList();
            var known = hits.FirstOrDefault(visited.Contains);
            if (known != null)
            {
                var path = PathTo(from, known);
                return new MapWay { Rooms = path, Full = path, Target = known };
            }
            var shut = false;
            var to = hits.FirstOrDefault();
            if (to == null)
            {
                (order, from) = Spread(player, here, false);
                to = order.FirstOrDefault(id => goal.IsTarget(Db.Room(id)));
                if (to == null) return null;
                shut = true;
            }
            var full = PathTo(from, to);
            // How far the way is known: up to the last visited room, and never past a shut exit.
            var stop = 0;
            for (int i = 0; i < full.Count; i++)
            {
                if (i > 0 && shut)
                {
                    var prev = Db.Room(full[i - 1]);
                    if (!prev.Exits.Any(e => e.To == full[i] && Travel.ExitOpen(player, prev, e))) break;
                }
                if (visited.Contains(full[i])) stop = i;
            }
            return new MapWay { Rooms = full.Take(stop + 1).ToList(), Full = full, Stop = full[stop], Next = stop + 1 < full.Count ? full[stop + 1] : null, Shut = shut };
        }

        /// <summary>
        /// The goal a room's exits point toward (the gold mark on the way's exit): the first story quest on the tracker, else the
        /// first hunt, else the next story boss (unless a Guild rank is in its way), else the seller to stock up at. Null with nothing to do.
        /// </summary>
        public static MapGoal Tracked(Player player)
        {
            var quests = Quests.Active(player);
            if (quests.Count > 0) return MapGoal.ForQuest(quests[0].quest, quests[0].status);
            var hunts = Guild.ActiveHunts(player);
            if (hunts.Count > 0) return MapGoal.ForHunt(hunts[0].Hunt, hunts[0].Ready);
            if (player.Data.LastTown != null && Quests.WaitingOnRank(player) == null && Quests.NextBoss(player) is var next && next != null)
                return MapGoal.Room(next.Value.room.Id, next.Value.monster.Name);
            var prep = Quests.Prep(player);
            return prep != null ? MapGoal.Person(prep.NpcId, prep.NpcName) : null;
        }

        static string Rooms(int n) => n == 1 ? "1 room" : $"{n} rooms";

        /// <summary>Where the goal is, for the map's footer: "Elite Mossling: Thornwood Path, 2 rooms from here".</summary>
        public static string WayLine(MapWay way, MapGoal goal) => $"{goal.Label}: {WayShort(way, true)}";

        /// <summary>
        /// Where, in a few words: "Thornwood Path, 2 rooms" (`fromHere` adds "from here"), "Thornwood Path, you are here",
        /// "past Brindlemoor, not found yet", "past Bog Hollow, the way is shut for now", "not found yet".
        /// </summary>
        public static string WayShort(MapWay way, bool fromHere = false)
        {
            if (way == null) return "not found yet";
            if (way.Found) return way.Steps == 0 ? $"{Db.Room(way.Target).Name}, you are here" : $"{Db.Room(way.Target).Name}, {Rooms(way.Steps)}{(fromHere ? " from here" : "")}";
            return $"past {Db.Room(way.Stop).Name}, {(way.Shut ? "the way is shut for now" : "not found yet")}";
        }

        public static List<MapAreaDef> KnownAreas(Player player, string here)
        {
            var visited = new HashSet<string>(player.Data.Visited) { here };
            return Db.Data.MapAreas.Where(a => Db.Data.Rooms.Any(r => r.Map.Area == a.Id && visited.Contains(r.Id))).ToList();
        }

        public static MapAreaDef AreaOf(string roomId)
        {
            var id = Db.Room(roomId).Map.Area;
            return Db.Data.MapAreas.First(a => a.Id == id);
        }

        /// <summary>One area's map; with `focus`, only that goal's rooms are marked.</summary>
        public static AreaMap Build(Player player, string areaId, string here, MapGoal focus = null)
        {
            var area = Db.Data.MapAreas.First(a => a.Id == areaId);
            var rooms = Db.Data.Rooms.Where(r => r.Map.Area == areaId).ToList();
            var shown = ShownRooms(player, here);
            var visited = new HashSet<string>(player.Data.Visited) { here };
            var map = new AreaMap { Area = area };
            foreach (var room in rooms.Where(r => shown.Contains(r.Id)))
            {
                var known = visited.Contains(room.Id);
                var node = new MapNode { Room = room, X = room.Map.X, Y = room.Map.Y, Visited = known, Here = room.Id == here, Quest = QuestMark(player, room, focus), Danger = Travel.DangerLevel(player, room.Id) };
                if (known && room.Town != null) node.Icons.Add("town");
                if (known && room.Boss != null) node.Icons.Add("boss");
                if (known && room.Campfire != null) node.Icons.Add("campfire");
                map.Nodes.Add(node);
            }
            var byId = map.Nodes.ToDictionary(n => n.Room.Id);
            var linked = new HashSet<string>();
            foreach (var node in map.Nodes)
            {
                if (!node.Visited) continue;
                foreach (var exit in node.Room.Exits)
                {
                    if (!ExitVisible(player, exit)) continue;
                    var open = Travel.ExitOpen(player, node.Room, exit);
                    var target = Db.Room(exit.To);
                    if (target.Map.Area != areaId)
                    {
                        map.Stubs.Add(new MapStub
                        {
                            From = node, To = target.Id, Side = exit.Side, Label = visited.Contains(target.Id) ? target.Name : "?", Area = AreaOf(target.Id), Open = open,
                            Danger = Travel.DangerLevel(player, target.Id),
                        });
                        continue;
                    }
                    if (!byId.TryGetValue(exit.To, out var other)) continue;
                    var key = string.CompareOrdinal(node.Room.Id, exit.To) < 0 ? node.Room.Id + "|" + exit.To : exit.To + "|" + node.Room.Id;
                    if (linked.Contains(key)) continue;
                    linked.Add(key);
                    map.Links.Add(new MapLink { A = node, B = other, Open = open });
                }
            }
            map.MinX = rooms.Min(r => r.Map.X);
            map.MaxX = rooms.Max(r => r.Map.X);
            map.MinY = rooms.Min(r => r.Map.Y);
            map.MaxY = rooms.Max(r => r.Map.Y);
            return map;
        }
    }
}
