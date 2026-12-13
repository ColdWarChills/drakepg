using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>A story boss on the Guild's Bosses page.</summary>
    public class BossRow
    {
        public string QuestId, RoomId;
        /// <summary>The boss that stands in its room for this hero (Travel.RoomBoss).</summary>
        public MonsterDef Monster;
        /// <summary>The room's name and its land (the map page it sits on).</summary>
        public string Room, Land;
        /// <summary>Its quest's objective met: the same test that opens the road past its room (Quests.Beaten).</summary>
        public bool Beaten;
        /// <summary>The hero has met it: beaten, or walked into its room. Until then the Bosses page shows a dark silhouette.</summary>
        public bool Seen;
    }

    /// <summary>The Spire's line on the Bosses page: highest floor cleared of all of them.</summary>
    public class SpireRow
    {
        public int Best, Last;
        public string Room, Land;
        public bool Done => Best >= Last;
    }

    /// <summary>
    /// The Guild clerk's Bosses page (pure: GuildPanel only draws it). Every story boss (a room's boss with a quest; the
    /// road's gate guard is not one), lowest level first, all shown from the start; it only reads the save.
    /// </summary>
    public static class BossBoard
    {
        public static string Land(RoomDef room)
        {
            var area = room.Map?.Area;
            return Db.Data.MapAreas.FirstOrDefault(a => a.Id == area)?.Name ?? "";
        }

        public static List<BossRow> Rows(Player player) =>
            Db.Data.Rooms
                .Where(r => r.Boss?.QuestId != null)
                .Select(r => new BossRow
                {
                    QuestId = r.Boss.QuestId,
                    RoomId = r.Id,
                    Monster = Db.Monster(Travel.RoomBoss(player, r) ?? r.Boss.MonsterId),
                    Room = r.Name,
                    Land = Land(r),
                    Beaten = Quests.Beaten(player, r.Boss.QuestId),
                    Seen = Quests.Beaten(player, r.Boss.QuestId) || player.Data.Visited.Contains(r.Id),
                })
                .OrderBy(row => row.Monster.Level) // stable: equal levels keep the data's order
                .ToList();

        public static SpireRow Spire(Player player)
        {
            var room = Db.Data.Rooms.FirstOrDefault(r => r.Npcs != null && r.Npcs.Any(n => n.Role?.Kind == "tower"));
            return new SpireRow
            {
                Best = player.Data.Tower.Best,
                Last = Tower.LastFloor,
                Room = room?.Name ?? "",
                Land = room != null ? Land(room) : "",
            };
        }
    }
}
