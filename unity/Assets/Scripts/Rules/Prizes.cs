using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>
    /// Named finds, a port of src/game/Prizes.ts: one-of-a-kind rings and necklaces (items with Boons) taken once per hero.
    /// Three sit in side rooms' sure chests (RoomChest.Prize), three are the Spire's milestone prizes (Tower.ClearFloor).
    /// What has been taken is a list of keys in PlayerData.Prizes (save v22): "chest:roomId", "spire:floor".
    /// </summary>
    public static class Prizes
    {
        /// <summary>The key of a room's chest prize.</summary>
        public static string ChestKey(string roomId) => "chest:" + roomId;

        /// <summary>The key of a Spire floor's milestone prize.</summary>
        public static string SpireKey(int floor) => "spire:" + floor;

        /// <summary>Has this prize been taken?</summary>
        public static bool Taken(Player player, string key) => player.Data.Prizes.Contains(key);

        /// <summary>Record a prize as taken (once).</summary>
        public static void Take(Player player, string key)
        {
            if (!Taken(player, key)) player.Data.Prizes.Add(key);
        }

        /// <summary>The piece (an item id) the room's sure chest holds for this hero: its Chest.Prize until it is taken, else null (the twin of Books.ChestBook).</summary>
        public static string ChestPrize(Player player, RoomDef room)
        {
            var id = room.Chest?.Prize;
            return id != null && !Taken(player, ChestKey(room.Id)) ? id : null;
        }

        /// <summary>Record the room's chest prize as taken. The screen calls it only when the piece really went into the bag (player.Receive).</summary>
        public static void TakeChestPrize(Player player, RoomDef room)
        {
            if (room.Chest?.Prize != null) Take(player, ChestKey(room.Id));
        }
    }
}
