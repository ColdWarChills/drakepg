using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Drakepg.Rules
{
    /// <summary>
    /// Save files, the JSON half of src/game/SaveSystem.ts (where they are stored is up to the game: a file in Unity).
    /// The format is the web version's: `{ version, savedAt, player }`, so a web save (version 15) loads here.
    /// </summary>
    public static class SaveFile
    {
        class File
        {
            public int Version;
            public double SavedAt;
            public PlayerData Player;
        }

        public static string Write(Player player)
        {
            var file = new File { Version = Db.Data.SaveVersion, SavedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Player = player.Data };
            return JsonConvert.SerializeObject(file, Json.Settings);
        }

        /// <summary>A player from save text, cleaned up; null if it can't be read (or is from a newer version).</summary>
        public static Player Read(string json)
        {
            try
            {
                var file = JsonConvert.DeserializeObject<File>(json, Json.Settings);
                if (file?.Player == null) return null;
                // Older formats were only ever written by the web version, which upgrades them on load first.
                if (file.Version > Db.Data.SaveVersion || file.Version < 15) return null;
                if (file.Version < 16) MigrateToBooks(file.Player);
                if (file.Version < 18) RefundStones(file.Player);
                // v19 -> v20 (the legs slot): Sanitize gives every save the slots it lacks, empty.
                // v20 -> v21 (the Bank): Sanitize gives every save without a bank an empty one.
                // v21 -> v22 (perks, prizes): Sanitize gives every save without them empty lists.
                if (file.Version < 23) MigrateToLevelBooks(file.Player);
                if (file.Version < 24) BlockBooks.MoveOldKey(file.Player);
                // v24 -> v25 (spell levels, `blocks.progress`): Sanitize gives every book level 1 and no path.
                return new Player(Sanitize(file.Player));
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The level lists before skill books (save v15 and older): what an old character already knows.</summary>
        static readonly Dictionary<string, (string id, int level)[]> OldLevelSkills = new Dictionary<string, (string, int)[]>
        {
            ["warrior"] = new[] { ("heavy_strike", 1), ("second_wind", 2), ("war_cry", 3), ("skull_splitter", 4), ("shield_bash", 6), ("sunder", 8), ("iron_skin", 10), ("cleave", 12), ("bloodlust", 14), ("earthshaker", 16), ("rallying_roar", 18), ("titans_wrath", 20) },
            ["mage"] = new[] { ("light_bolt", 1), ("mend", 2), ("ember_bolt", 2), ("frost_lance", 3), ("meteor", 5), ("spark_chain", 6), ("stone_skin", 8), ("gale", 10), ("tidal_wave", 12), ("sunburst", 14), ("shadow_hex", 16), ("thunderstorm", 18), ("cataclysm", 20) },
            ["rogue"] = new[] { ("gas_shot", 1), ("twin_cut", 2), ("bandage", 2), ("flurry", 3), ("envenom", 4), ("assassinate", 5), ("smoke_bomb", 7), ("expose_weakness", 9), ("shadowstep", 11), ("fan_of_knives", 13), ("hemorrhage", 15), ("death_mark", 18), ("thousand_cuts", 20) },
        };

        /// <summary>
        /// v15 -> v16 (like SaveSystem.ts): levels now teach 6 skills per class and the rest are books. Nobody loses a
        /// skill: every skill the old level lists had taught by the hero's level is learned.
        /// </summary>
        static void MigrateToBooks(PlayerData p)
        {
            if (p.ClassId == null || !OldLevelSkills.TryGetValue(p.ClassId, out var old) || !Db.HasClass(p.ClassId)) return;
            var levelSkills = new HashSet<string>(Db.Class(p.ClassId).Skills.Select(s => s.SkillId));
            p.Learned = old.Where(o => o.level <= Math.Max(1, p.Level) && !levelSkills.Contains(o.id)).Select(o => o.id).ToList();
            p.BookPity = new Dictionary<string, double>();
        }

        /// <summary>
        /// v22 -> v23 (like SaveSystem.ts): a level brings its skill's book, not the skill. Nobody loses a skill: every
        /// level skill the hero's level had taught (above level 1) goes into Learned, in the class's order and ahead of the
        /// books read, so the known skills, their order and the loadout stay the same. No book is held back (BookWait 0).
        /// </summary>
        static void MigrateToLevelBooks(PlayerData p)
        {
            // A missing or unknown class loads as a Warrior (Sanitize), so its level list is the Warrior's.
            var classId = Db.HasClass(p.ClassId) ? p.ClassId : "warrior";
            var taught = Db.Class(classId).Skills.Where(s => s.Level > 1 && s.Level <= p.Level).Select(s => s.SkillId).ToList();
            p.Learned = taught.Concat((p.Learned ?? new List<string>()).Where(id => !taught.Contains(id))).ToList();
            p.BookWait = 0;
        }

        /// <summary>The roll stones of save v17 and older, paid back at their shop price.</summary>
        static readonly string[] OldStones = { "stone_of_might", "stone_of_precision", "stone_of_warding", "stone_of_vigor" };
        const double OldStonePrice = 30;

        /// <summary>
        /// v17 -> v18 (like SaveSystem.ts): roll stones are gone (gear is reworked for gold at the shop counter), so each
        /// stone in the bag is paid back at its old price.
        /// </summary>
        static void RefundStones(PlayerData p)
        {
            if (p.Inventory == null) return;
            var stones = p.Inventory.Where(e => e != null && OldStones.Contains(e.ItemId)).Sum(e => Math.Max(0, e.Qty));
            p.Inventory = p.Inventory.Where(e => e == null || !OldStones.Contains(e.ItemId)).ToList();
            p.Gold = (Finite(p.Gold) ? p.Gold : 0) + stones * OldStonePrice;
        }

        static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        static Gear SanitizeGear(Gear raw, string slot = null)
        {
            if (raw?.ItemId == null || !Db.HasItem(raw.ItemId) || raw.Uid == null) return null;
            var def = Db.Item(raw.ItemId);
            if (!def.IsGear || (slot != null && !Items.FitsSlot(def, slot))) return null;
            var gear = new Gear { Uid = raw.Uid, ItemId = raw.ItemId };
            Items.SanitizeTraits(def, raw, gear);
            if (raw.Locked == true) gear.Locked = true;
            if (raw.IsNew == true) gear.IsNew = true;
            if (raw.Reworks >= 1) gear.Reworks = Math.Min(1000, raw.Reworks.Value);
            return gear;
        }

        /// <summary>
        /// The perks a hero of this class and level can hold: an option of one of the class's pairs whose level is reached,
        /// at most one per pair (the first listed wins). Anything else is dropped (sanitizePerks in SaveSystem.ts).
        /// </summary>
        static List<string> SanitizePerks(List<string> raw, string classId, int level)
        {
            var output = new List<string>();
            var pairs = Db.Class(classId).Perks;
            var taken = new HashSet<int>();
            foreach (var id in raw ?? new List<string>())
            {
                if (id == null) continue;
                var at = pairs.FindIndex(p => p.Level <= level && p.Options.Contains(id));
                if (at < 0 || taken.Contains(at)) continue;
                taken.Add(at);
                output.Add(id);
            }
            return output;
        }

        /// <summary>Fill missing fields and drop references to things that no longer exist (sanitize() in SaveSystem.ts).</summary>
        public static PlayerData Sanitize(PlayerData raw)
        {
            var classId = Db.HasClass(raw.ClassId) ? raw.ClassId : "warrior";
            var fresh = Player.CreateNew("Hero", classId).Data;

            var baseStats = fresh.BaseStats.Clone();
            if (raw.BaseStats != null) foreach (var key in Stat.Keys) if (Finite(raw.BaseStats[key])) baseStats[key] = raw.BaseStats[key];

            var equipment = Player.EmptyEquipment();
            var seen = new HashSet<string>();
            foreach (var slot in Items.AllSlots)
            {
                Gear g = null;
                if (raw.Equipment != null && raw.Equipment.TryGetValue(slot, out var r)) g = SanitizeGear(r, slot);
                if (g != null && !seen.Contains(g.Uid))
                {
                    equipment[slot] = g;
                    seen.Add(g.Uid);
                }
            }
            var gear = new List<Gear>();
            foreach (var g in raw.Gear ?? new List<Gear>())
            {
                var clean = SanitizeGear(g);
                if (clean != null && !seen.Contains(clean.Uid))
                {
                    seen.Add(clean.Uid);
                    gear.Add(clean);
                }
            }
            // v20 -> v21: the Bank. A save without one gets it empty; banked gear counts for the uids below.
            var bank = Bank.Sanitize(raw.Bank, seen, g => SanitizeGear(g));
            int highest = 0;
            foreach (var uid in seen) if (uid.Length > 1 && int.TryParse(uid.Substring(1), out var n)) highest = Math.Max(highest, n);

            var quests = new Dictionary<string, QuestState>();
            foreach (var kv in raw.Quests ?? new Dictionary<string, QuestState>())
            {
                if (kv.Value == null || !Db.Quests().Any(d => d.Id == kv.Key)) continue;
                if (kv.Value.Status != "active" && kv.Value.Status != "done") continue;
                quests[kv.Key] = new QuestState { Status = kv.Value.Status, Count = Math.Max(0, kv.Value.Count) };
            }

            var data = new PlayerData
            {
                Name = string.IsNullOrEmpty(raw.Name) ? fresh.Name : raw.Name,
                Level = Math.Max(1, raw.Level),
                Xp = Math.Max(0, Finite(raw.Xp) ? raw.Xp : 0),
                Gold = Math.Max(0, Math.Floor(Finite(raw.Gold) ? raw.Gold : fresh.Gold)),
                BaseStats = baseStats,
                Hp = Finite(raw.Hp) ? raw.Hp : 1,
                Mp = Finite(raw.Mp) ? raw.Mp : 0,
                Equipment = equipment,
                Inventory = (raw.Inventory ?? new List<InventoryEntry>())
                    .Where(e => e != null && Db.HasItem(e.ItemId) && !Db.Item(e.ItemId).IsGear && e.Qty > 0)
                    .Select(e => new InventoryEntry { ItemId = e.ItemId, Qty = e.Qty }).ToList(),
                Gear = gear,
                NextUid = Math.Max(highest + 1, Math.Max(1, raw.NextUid)),
                Location = raw.Location != null && Db.HasRoom(raw.Location.RoomId) ? raw.Location.Clone() : Db.Data.TownStart.Clone(),
                ClassId = classId,
                StatPoints = Math.Max(0, raw.StatPoints),
                Quests = quests,
                LootPity = (raw.LootPity ?? new Dictionary<string, double>()).Where(kv => Db.HasLootTable(kv.Key) && Finite(kv.Value) && kv.Value > 0).ToDictionary(kv => kv.Key, kv => Math.Floor(kv.Value)),
                BossGrit = (raw.BossGrit ?? new Dictionary<string, double>()).Where(kv => Db.HasMonster(kv.Key) && Db.Monster(kv.Key).Boss && Finite(kv.Value) && kv.Value > 0).ToDictionary(kv => kv.Key, kv => Math.Floor(kv.Value)),
                Seen = (raw.Seen ?? new List<string>()).Where(s => s != null).ToList(),
                FreshSkills = (raw.FreshSkills ?? new List<string>()).Where(Db.HasSkill).ToList(),
                Loadout = new List<string>(),
                Visited = (raw.Visited ?? new List<string>()).Where(Db.HasRoom).Distinct().ToList(),
                LastTown = raw.LastTown != null && Db.HasRoom(raw.LastTown) && Db.Room(raw.LastTown).Town != null ? raw.LastTown : null,
                GuardsBeaten = (raw.GuardsBeaten ?? new List<string>()).Where(Db.HasRoom).Distinct().ToList(),
                Guild = Guild.Sanitize(raw.Guild),
                Learned = (raw.Learned ?? new List<string>()).Where(id => Db.HasSkill(id) && Books.ReadableBy(Db.Skill(id), classId)).Distinct().ToList(),
                BookPity = (raw.BookPity ?? new Dictionary<string, double>()).Where(kv => Db.HasLootTable(kv.Key) && Finite(kv.Value) && kv.Value > 0).ToDictionary(kv => kv.Key, kv => Math.Floor(kv.Value)),
                // v16 -> v17: the tower starts empty.
                Tower = new TowerState { Best = Math.Max(0, Math.Min(Tower.LastFloor, raw.Tower?.Best ?? 0)), Marks = Math.Max(0, raw.Tower?.Marks ?? 0) },
                Bank = bank,
                // v21 -> v22: no perks, no prizes taken yet.
                Prizes = (raw.Prizes ?? new List<string>()).Where(id => id != null).Distinct().ToList(),
                BookWait = Math.Max(0, Math.Min(Db.B.Books.LevelWait, raw.BookWait)),
            };
            data.Perks = SanitizePerks(raw.Perks, classId, data.Level);

            var player = new Player(data);
            var known = new HashSet<string>(player.KnownSkills.Select(s => s.Id));
            data.Loadout = raw.Loadout != null
                ? raw.Loadout.Where(known.Contains).Distinct().Take(Db.B.SkillSlots).ToList()
                : player.DefaultLoadout();
            foreach (var s in player.KnownSkills) if (!data.Seen.Contains("skill:" + s.Id)) player.CarryNew(s.Id);
            // v23 -> v24: his books for the block fight (an old save: none found, the class's start; Read moved the old choice in).
            data.Blocks = BlockBooks.Sanitize(raw.Blocks, player);
            player.PlaceStatPoints(); // points left unplaced before 2026-12-13 go by the class's list; hand-placed ones stay
            player.ClampVitals();
            if (player.Hp <= 0) player.RestoreFull();
            return player.Data;
        }
    }
}
