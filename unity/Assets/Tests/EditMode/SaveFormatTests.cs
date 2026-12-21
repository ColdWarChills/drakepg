using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Drakepg.Rules;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The save safety net (docs/SAVE_FORMAT.md). Saves/ keeps one save per version this game can read (v15.json ...),
    /// each in the shape that version wrote. Every one must load (SaveFile.Read), keep everything the player owns, and
    /// give exactly the hero in Saves/expected/ — the same file scripts/saves.ts (`npm run saves`) checks the TypeScript
    /// loader against. Saves/fields.json lists every saved field with the version that added it: changing PlayerData
    /// without it fails here. Never reads or writes PlayerPrefs.
    /// </summary>
    public class SaveFormatTests
    {
        static string Dir => Path.Combine(Application.dataPath, "Tests/EditMode/Saves");
        static JObject fields;

        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
            fields = JObject.Parse(File.ReadAllText(Path.Combine(Dir, "fields.json")));
        }

        /// <summary>The versions with a kept save, oldest first.</summary>
        public static IEnumerable<int> KeptVersions() =>
            Directory.GetFiles(Path.Combine(Application.dataPath, "Tests/EditMode/Saves"), "v*.json")
                .Select(f => Regex.Match(Path.GetFileName(f), @"^v(\d+)\.json$"))
                .Where(m => m.Success).Select(m => int.Parse(m.Groups[1].Value)).OrderBy(v => v);

        /// <summary>
        /// The kept versions the TypeScript loader made an expected hero for (Saves/expected/v&lt;N&gt;.json, v15 to v23).
        /// From v24 on (the block fight's books, 2026-12-13) the rules are C# only and src/game is frozen: no TypeScript
        /// expected hero; the C# loader's read-back, nothing-lost and field-list tests cover those versions.
        /// </summary>
        public static IEnumerable<int> ExpectedVersions() =>
            KeptVersions().Where(v => File.Exists(Path.Combine(Application.dataPath, "Tests/EditMode/Saves/expected", $"v{v}.json")));

        static string Text(int v) => File.ReadAllText(Path.Combine(Dir, $"v{v}.json"));
        static JObject Raw(int v) => (JObject)JObject.Parse(Text(v))["player"];
        static JObject AsJson(PlayerData data) => JObject.Parse(JsonConvert.SerializeObject(data, Json.Settings));

        /// <summary>
        /// The TypeScript loader's hero (Saves/expected, frozen TS rules) with the steps only C# takes since 2026-12-13:
        /// points left unplaced go by the class's list (Player.PlaceStatPoints in SaveFile.Sanitize), and the block fight's
        /// books (save v24, BlockBooks.Sanitize: an old save has none found and carries the class's start).
        /// </summary>
        static JObject PlacedLikeCSharp(JObject expected)
        {
            var data = JsonConvert.DeserializeObject<PlayerData>(expected.ToString(Formatting.None), Json.Settings);
            // The TypeScript loader leaves out the slots it never knew (offhand, legs): a Player needs every slot present.
            foreach (var slot in Items.AllSlots) if (!data.Equipment.ContainsKey(slot)) data.Equipment[slot] = null;
            var p = new Player(data);
            BlockBooks.MoveOldKey(p.Data);
            p.Data.Blocks = BlockBooks.Sanitize(p.Data.Blocks, p);
            p.PlaceStatPoints();
            p.ClampVitals();
            return AsJson(p.Data);
        }
        static Dictionary<string, int> Table(string name) => fields[name].ToObject<Dictionary<string, int>>();

        /// <summary>Nulls left out and keys sorted: the two loaders write the same hero in different forms.</summary>
        static JToken Normalize(JToken t)
        {
            switch (t)
            {
                case JObject o:
                    var n = new JObject();
                    foreach (var p in o.Properties().Where(p => p.Value.Type != JTokenType.Null).OrderBy(p => p.Name, StringComparer.Ordinal)) n[p.Name] = Normalize(p.Value);
                    return n;
                case JArray a:
                    return new JArray(a.Select(Normalize));
                default:
                    return t;
            }
        }

        /// <summary>Paths where two heroes differ: numbers compared as numbers (5 = 5.0), arrays in order.</summary>
        static List<string> Diff(JToken a, JToken b, string path = "", List<string> output = null)
        {
            output ??= new List<string>();
            if (output.Count >= 12) return output;
            if (a is JObject oa && b is JObject ob)
            {
                foreach (var k in oa.Properties().Select(p => p.Name).Union(ob.Properties().Select(p => p.Name)))
                    Diff(oa[k], ob[k], path == "" ? k : path + "." + k, output);
            }
            else if (a is JArray aa && b is JArray ab)
            {
                if (aa.Count != ab.Count) output.Add($"{path}: {aa.Count} entries vs {ab.Count}");
                for (int i = 0; i < Math.Min(aa.Count, ab.Count); i++) Diff(aa[i], ab[i], $"{path}[{i}]", output);
            }
            else if (a is JValue va && b is JValue vb && (va.Type == JTokenType.Integer || va.Type == JTokenType.Float) && (vb.Type == JTokenType.Integer || vb.Type == JTokenType.Float))
            {
                if (va.Value<double>() != vb.Value<double>()) output.Add($"{path}: {va} vs {vb}");
            }
            else if (!JToken.DeepEquals(a, b)) output.Add($"{path}: {a?.ToString(Formatting.None) ?? "missing"} vs {b?.ToString(Formatting.None) ?? "missing"}");
            return output;
        }

        [TestCaseSource(nameof(ExpectedVersions))]
        public void KeptSaveGivesTheExpectedHero(int v)
        {
            var player = SaveFile.Read(Text(v));
            Assert.IsNotNull(player, $"v{v}.json does not load");
            var expected = PlacedLikeCSharp(JObject.Parse(File.ReadAllText(Path.Combine(Dir, "expected", $"v{v}.json"))));
            var diff = Diff(Normalize(AsJson(player.Data)), Normalize(expected));
            Assert.IsEmpty(diff, $"v{v}: the loaded hero differs from Saves/expected/v{v}.json (C# loaded vs expected; the TypeScript loader made that file):\n  " +
                string.Join("\n  ", diff) + "\nIf game data or a save rule changed on purpose: npm run saves -- --update, read the diff, run this test again.");
        }

        static readonly string[] Stones = { "stone_of_might", "stone_of_precision", "stone_of_warding", "stone_of_vigor" };

        static void SameGear(JToken raw, Gear got, string what)
        {
            Assert.IsNotNull(got, $"{what} {raw["uid"]} {raw["itemId"]} is lost");
            var d = Diff(Normalize(raw), Normalize(JObject.Parse(JsonConvert.SerializeObject(got, Json.Settings))));
            Assert.IsEmpty(d, $"{what} {raw["uid"]} changed: " + string.Join("; ", d));
        }

        /// <summary>Plain checks that nothing a player owns is lost between the file and the loaded hero.</summary>
        [TestCaseSource(nameof(KeptVersions))]
        public void NothingThePlayerOwnsIsLost(int v)
        {
            var raw = Raw(v);
            var p = SaveFile.Read(Text(v));
            Assert.IsNotNull(p);
            var d = p.Data;
            Assert.AreEqual((string)raw["name"], d.Name, "name");
            Assert.AreEqual((int)raw["level"], d.Level, "level");
            Assert.AreEqual((double)raw["xp"], d.Xp, "xp");
            Assert.AreEqual((string)raw["classId"], d.ClassId, "class");
            var stones = v < 18 ? raw["inventory"].Where(e => Stones.Contains((string)e["itemId"])).Sum(e => (int)e["qty"]) : 0;
            Assert.AreEqual((double)raw["gold"] + stones * 30, d.Gold, $"gold: {raw["gold"]} plus {stones} roll stones paid back at 30");
            Assert.AreEqual((string)raw["location"]["roomId"], d.Location.RoomId, "where the hero stands");
            Assert.AreEqual((string)raw["lastTown"], d.LastTown, "last town");

            foreach (var slot in ((JObject)raw["equipment"]).Properties().Where(s => s.Value.Type != JTokenType.Null))
                SameGear(slot.Value, d.Equipment.TryGetValue(slot.Name, out var g) ? g : null, $"worn {slot.Name}");
            foreach (var g in raw["gear"]) SameGear(g, d.Gear.FirstOrDefault(x => x.Uid == (string)g["uid"]), "bag gear");
            foreach (var g in raw["bank"]?["gear"] ?? new JArray()) SameGear(g, d.Bank.Gear.FirstOrDefault(x => x.Uid == (string)g["uid"]), "bank gear");

            foreach (var e in raw["inventory"].Where(e => !Stones.Contains((string)e["itemId"])))
                Assert.AreEqual((int)e["qty"], d.Inventory.FirstOrDefault(x => x.ItemId == (string)e["itemId"])?.Qty, $"bag {e["itemId"]}");
            Assert.IsFalse(d.Inventory.Any(e => Stones.Contains(e.ItemId)), "roll stones left in the bag");
            foreach (var e in raw["bank"]?["items"] ?? new JArray())
                Assert.AreEqual((int)e["qty"], d.Bank.Items.FirstOrDefault(x => x.ItemId == (string)e["itemId"])?.Qty, $"bank {e["itemId"]}");
            if (raw["bank"] != null) Assert.AreEqual((int)raw["bank"]["rows"], d.Bank.Rows, "bank rows bought");

            foreach (var q in ((JObject)raw["quests"]).Properties())
                Assert.AreEqual((string)q.Value["status"], d.Quests.TryGetValue(q.Name, out var s) ? s.Status : null, $"quest {q.Name}");
            Assert.AreEqual((int)raw["guild"]["rank"], d.Guild.Rank, "guild rank");
            foreach (var h in raw["guild"]["hunts"])
                Assert.IsTrue(d.Guild.Hunts.Any(x => x.Key == (string)h["key"] && x.Count == (int)h["count"]), $"hunt {h["key"]} lost");
            foreach (var id in raw["visited"].Values<string>()) CollectionAssert.Contains(d.Visited, id, "visited rooms");
            foreach (var id in raw["guardsBeaten"].Values<string>()) CollectionAssert.Contains(d.GuardsBeaten, id, "gate guards beaten");
            if (v >= 17)
            {
                Assert.AreEqual((int)raw["tower"]["best"], d.Tower.Best, "Spire floor");
                Assert.AreEqual((int)raw["tower"]["marks"], d.Tower.Marks, "Spire marks");
            }

            var known = new HashSet<string>(p.KnownSkills.Select(s => s.Id));
            if (v >= 16)
                foreach (var id in raw["learned"].Values<string>()) Assert.IsTrue(known.Contains(id), $"learned skill {id} lost");
            else
            {
                // The old level lists, from git history (Saves/v15_level_skills.json), not from the loader.
                var old = (JObject)JObject.Parse(File.ReadAllText(Path.Combine(Dir, "v15_level_skills.json")))[(string)raw["classId"]];
                foreach (var s in old.Properties().Where(s => (int)s.Value <= d.Level))
                    Assert.IsTrue(known.Contains(s.Name), $"{s.Name} (taught at level {s.Value} before skill books) lost");
            }
            // v23: a level brings its book, not the skill. A hero from before keeps every level skill its level had taught,
            // the same skills carried in the same order, and no book is handed over for a skill it knows.
            if (v < 23)
            {
                foreach (var s in Db.Class((string)raw["classId"]).Skills.Where(s => s.Level <= d.Level))
                    Assert.IsTrue(known.Contains(s.SkillId), $"{s.SkillId} (level {s.Level} skill) lost");
                if (raw["loadout"] is JArray loadout) CollectionAssert.AreEqual(loadout.Values<string>().ToList(), d.Loadout, "loadout");
                Assert.AreEqual(0, d.BookWait, "bookWait");
                Assert.IsNull(Books.LevelBookDue(p), "a level book would be handed over for a skill the hero knows");
            }
            if (v >= 22)
            {
                CollectionAssert.IsSubsetOf(raw["perks"].Values<string>().ToList(), d.Perks, "perks");
                CollectionAssert.IsSubsetOf(raw["prizes"].Values<string>().ToList(), d.Prizes, "prizes taken");
            }
            if (v >= 24)
            {
                // The block fight's books: every one kept from a pick, and the build he set.
                CollectionAssert.AreEqual(raw["blocks"]["found"].Values<string>().ToList(), d.Blocks.Found, "books found");
                CollectionAssert.AreEqual(raw["blocks"]["kinds"].Values<string>().ToList(), d.Blocks.Kinds, "blocks carried");
                Assert.AreEqual((string)raw["blocks"]["special"], d.Blocks.Special, "Special carried");
            }
            // v25: each book's won fights and the path chosen for it.
            if (v >= 25)
                foreach (var spell in ((JObject)raw["blocks"]["progress"]).Properties())
                {
                    Assert.AreEqual((int)spell.Value["wins"], d.Blocks.Progress[spell.Name].Wins, $"{spell.Name} wins");
                    Assert.AreEqual((string)spell.Value["path"], d.Blocks.Progress[spell.Name].Path, $"{spell.Name} path");
                }
            else Assert.IsEmpty(d.Blocks.Progress, "a save from before spell levels: every book at level 1, no path");
        }

        /// <summary>fields.json against each kept save: no field in a file before its version, every later one filled on load.</summary>
        [TestCaseSource(nameof(KeptVersions))]
        public void FieldListAgreesWithKeptSave(int v)
        {
            var raw = Raw(v);
            var loaded = AsJson(SaveFile.Read(Text(v)).Data);
            foreach (var f in Table("playerData"))
            {
                if (f.Value > v)
                {
                    Assert.IsNull(raw[f.Key], $"v{v}.json has \"{f.Key}\", which fields.json says came in v{f.Value}");
                    Assert.IsNotNull(loaded[f.Key], $"v{v}: \"{f.Key}\" (v{f.Value}) is not filled on load");
                }
                else Assert.IsNotNull(raw[f.Key], $"v{v}.json lacks \"{f.Key}\", which fields.json says came in v{f.Value}");
            }
            foreach (var key in raw.Properties().Select(p => p.Name)) Assert.IsTrue(Table("playerData").ContainsKey(key), $"v{v}.json has \"{key}\", which is not in fields.json");
            foreach (var slot in ((JObject)raw["equipment"]).Properties().Select(p => p.Name))
                Assert.IsTrue(Table("equipmentSlots").TryGetValue(slot, out var at) && at <= v, $"v{v}.json has equipment slot \"{slot}\", not in fields.json for v{v}");

            var gear = ((JObject)raw["equipment"]).Properties().Select(p => p.Value).Where(t => t.Type != JTokenType.Null)
                .Concat(raw["gear"]).Concat(raw["bank"]?["gear"] ?? new JArray());
            var nested = new (string type, IEnumerable<JToken> objs)[]
            {
                ("gear", gear),
                ("mod", gear.SelectMany(g => g["mods"] ?? new JArray())),
                ("inventoryEntry", raw["inventory"].Concat(raw["bank"]?["items"] ?? new JArray())),
                ("questState", ((JObject)raw["quests"]).Properties().Select(p => p.Value)),
                ("guildState", new[] { raw["guild"] }),
                ("huntState", raw["guild"]["hunts"]),
                ("towerState", raw["tower"] != null ? new[] { raw["tower"] } : new JToken[0]),
                ("bankState", raw["bank"] != null ? new[] { raw["bank"] } : new JToken[0]),
                ("blockSave", raw["blocks"] != null ? new[] { raw["blocks"] } : new JToken[0]),
                ("spellRecord", raw["blocks"]?["progress"] is JObject spells ? spells.Properties().Select(p => p.Value) : new JToken[0]),
                ("location", new[] { raw["location"] }),
                ("stats", new[] { raw["baseStats"] }),
            };
            foreach (var (type, objs) in nested)
                foreach (var o in objs.OfType<JObject>())
                    foreach (var key in o.Properties().Select(p => p.Name))
                        Assert.IsTrue(Table(type).TryGetValue(key, out var at) && at <= v, $"v{v}.json: {type} key \"{key}\" not in fields.json for v{v}");
        }

        const string WhatToDo = "Changing a saved type means: bump the save version in both loaders (src/config.ts SAVE_VERSION, then npm run export-data), " +
            "give old saves the field in both (SaveSystem.ts migrate/sanitize, SaveFile.cs Read/Sanitize), add the field to Saves/fields.json and " +
            "docs/SAVE_FORMAT.md, keep a save of the new version (SaveFormatTests.WriteKeptSave after the bump; the old version's save is already kept), " +
            "then npm run saves -- --update. " +
            "From the demo on, never rename or remove a field: a demo save carries into the full game.";

        static List<string> JsonNames(Type t) =>
            ((JsonObjectContract)Json.Settings.ContractResolver.ResolveContract(t)).Properties.Where(p => !p.Ignored).Select(p => p.PropertyName).OrderBy(n => n, StringComparer.Ordinal).ToList();

        /// <summary>The lock: every saved type's fields (as written to JSON) against fields.json.</summary>
        [Test]
        public void SavedFieldsMatchTheFieldList()
        {
            var types = new (string name, Type type)[]
            {
                ("playerData", typeof(PlayerData)), ("gear", typeof(Gear)), ("mod", typeof(Mod)), ("stats", typeof(Stats)),
                ("inventoryEntry", typeof(InventoryEntry)), ("location", typeof(Location)), ("questState", typeof(QuestState)),
                ("guildState", typeof(GuildState)), ("huntState", typeof(HuntState)), ("towerState", typeof(TowerState)), ("bankState", typeof(BankState)),
                ("blockSave", typeof(BlockSave)), ("spellRecord", typeof(SpellRecord)),
            };
            foreach (var (name, type) in types)
            {
                var real = JsonNames(type);
                var listed = Table(name).Keys.OrderBy(n => n, StringComparer.Ordinal).ToList();
                var added = real.Except(listed).ToList();
                var gone = listed.Except(real).ToList();
                Assert.IsTrue(added.Count == 0 && gone.Count == 0,
                    $"{type.Name} changed without Saves/fields.json: added [{string.Join(", ", added)}], gone [{string.Join(", ", gone)}].\n{WhatToDo}");
            }
            var slots = Items.AllSlots.OrderBy(n => n, StringComparer.Ordinal).ToList();
            var listedSlots = Table("equipmentSlots").Keys.OrderBy(n => n, StringComparer.Ordinal).ToList();
            CollectionAssert.AreEqual(listedSlots, slots, $"equipment slots changed without Saves/fields.json.\n{WhatToDo}");
            foreach (var table in fields.Properties().Where(p => p.Value is JObject))
                foreach (var f in (JObject)table.Value)
                    Assert.That((int)f.Value, Is.InRange(1, Db.Data.SaveVersion), $"fields.json {table.Name}.{f.Key}: version {f.Value}");
        }

        /// <summary>A version bump needs a kept save of the new version (and so the old one stays kept).</summary>
        [Test]
        public void NewestKeptSaveIsTodaysVersion()
        {
            var newest = KeptVersions().Max();
            Assert.LessOrEqual(Db.Data.SaveVersion, newest,
                $"The save version is {Db.Data.SaveVersion} but the newest kept save is v{newest}. Keep a save of v{Db.Data.SaveVersion}: " +
                $"run SaveFormatTests.WriteKeptSave() (it writes Saves/v{Db.Data.SaveVersion}.json from today's code), then npm run saves -- --update.\n{WhatToDo}");
            Assert.AreEqual(Db.Data.SaveVersion, newest, $"kept save v{newest} is newer than this game's save version {Db.Data.SaveVersion}");
            for (int v = 15; v <= newest; v++) Assert.IsTrue(File.Exists(Path.Combine(Dir, $"v{v}.json")), $"no kept save of v{v}: every version the game reads needs one");
        }

        /// <summary>Today's version written and read back is the same hero (the kept save and one built just now).</summary>
        [Test]
        public void TodaysSaveWrittenAndReadBackIsTheSame()
        {
            var once = SaveFile.Read(Text(Db.Data.SaveVersion));
            Assert.IsNotNull(once);
            var twice = SaveFile.Read(SaveFile.Write(once));
            Assert.IsEmpty(Diff(Normalize(AsJson(once.Data)), Normalize(AsJson(twice.Data))), "kept save written and read back");

            var built = BuildHero();
            var back = SaveFile.Read(SaveFile.Write(built));
            Assert.IsNotNull(back);
            var d = Diff(Normalize(AsJson(built.Data)), Normalize(AsJson(back.Data)));
            Assert.IsEmpty(d, "a hero built by the rules, written and read back: " + string.Join("; ", d));
        }

        /// <summary>
        /// A messy save (Saves/messy_v23.json: the v23 kept save with a uid twice and unknown ids in every list) loads,
        /// keeps each uid once, drops every unknown id, and gives exactly the hero the TypeScript loader made of it
        /// (Saves/expected/messy_v23.json, written by scripts/saves.ts): the two loaders clean a save the same way.
        /// </summary>
        [Test]
        public void MessySaveGivesTheSameHero()
        {
            var player = SaveFile.Read(File.ReadAllText(Path.Combine(Dir, "messy_v23.json")));
            Assert.IsNotNull(player, "messy_v23.json does not load");
            var d = player.Data;
            var uids = d.Equipment.Values.Where(g => g != null).Select(g => g.Uid).Concat(d.Gear.Select(g => g.Uid)).Concat(d.Bank.Gear.Select(g => g.Uid)).ToList();
            CollectionAssert.AllItemsAreUnique(uids, "each uid once: " + string.Join(",", uids));
            var json = AsJson(d).ToString(Formatting.None);
            StringAssert.DoesNotContain("no_such_", json, "every unknown id dropped");
            var expected = PlacedLikeCSharp(JObject.Parse(File.ReadAllText(Path.Combine(Dir, "expected", "messy_v23.json"))));
            var diff = Diff(Normalize(AsJson(d)), Normalize(expected));
            Assert.IsEmpty(diff, "messy_v23: the C# loader cleans it unlike the TypeScript one (C# vs TS):\n  " + string.Join("\n  ", diff));
        }

        [Test]
        public void UnreadableSavesGiveNull()
        {
            var newer = JObject.Parse(Text(Db.Data.SaveVersion));
            newer["version"] = Db.Data.SaveVersion + 1;
            var older = JObject.Parse(Text(15));
            older["version"] = 14;
            var cases = new Dictionary<string, string>
            {
                ["empty"] = "",
                ["blank"] = "   ",
                ["broken"] = "{\"version\": 22, \"player\": {\"name\": \"Cut",
                ["not a save"] = "[1, 2, 3]",
                ["null"] = "null",
                ["no hero"] = "{\"version\": 22}",
                ["hero not an object"] = "{\"version\": 22, \"player\": 5}",
                ["newer version"] = newer.ToString(),
                ["web-only version (v14)"] = older.ToString(),
            };
            foreach (var c in cases)
            {
                Player got = null;
                Assert.DoesNotThrow(() => got = SaveFile.Read(c.Value), c.Key);
                Assert.IsNull(got, $"{c.Key} file gives a hero");
            }
        }

        /// <summary>
        /// A mid-game hero built through today's rules: chapter 3, rolled gear worn (both hands, legs, rings) and in the
        /// bag, a Sigil piece, a reworked piece, the Guild, the Spire, the bank, perks and prizes, books of the block fight.
        /// </summary>
        public static Player BuildHero()
        {
            var rng = new Mulberry32(22);
            var p = Player.CreateNew("Tamsin", "rogue");
            var start = Db.Data.ChapterStarts.First(s => s.Chapter == 3);
            DevTools.ApplyChapterStart(p, start);
            while (p.Level < 13) p.AddXp(Player.XpToNext(p.Level));
            Gear Bag(string id, double quality, string sigil = null)
            {
                var def = Db.Item(id);
                var traits = new GearTraits { Rolls = Items.RollGear(def, rng, quality, sigil), Sigil = sigil };
                if (sigil != null && Items.ModSlots(def, sigil) > 0) traits.Mods = Items.RollMods(def, Items.ModSlots(def, sigil), rng);
                var g = p.MakeGear(id, traits);
                p.Data.Gear.Add(g);
                return g;
            }
            p.Equip(Bag("rusty_dagger", 44).Uid, "offhand");
            p.Equip(Bag("scale_leggings", 52).Uid, "legs");
            p.Equip(Bag("fox_ring", 72).Uid, "ring1");
            p.Equip(Bag("moonstone_ring", 30).Uid, "ring2");
            p.Equip(Bag("oak_pendant", 48).Uid);
            p.Equip(Bag("iron_sword", 35).Uid, "spare");
            p.Data.Equipment["body"].Reworks = 3;
            Bag("leather_gloves", 55).Plus = 2;
            var sigilPiece = Bag("rusty_dagger", 64, "dusk");
            sigilPiece.Locked = true;
            sigilPiece.IsNew = true;
            Bag("copper_band", 81).Locked = true;
            var banked = Bag("leather_cap", 40);
            p.AddItem("scrap", 6);
            p.AddItem("book_envenom");
            p.AddItem("anchor_stone", 1);

            p.Data.Visited.AddRange(new[] { "road_cart", "road_mill", "road_gate", "brindlemoor", "spire_foot", "thornwood_path", "fen_road", "reedwatch", "eel_pools", "stormlit_flats", "frostfang_pass", "hearthold", "windscour_ridge" }.Where(id => !p.Data.Visited.Contains(id)));
            p.Data.LastTown = "hearthold";
            p.Data.Location = new Location { RoomId = "hearthold", X = 640, Y = 560 };
            p.Data.GuardsBeaten.Add("road_gate");
            p.Data.Quests["cold_scale"] = new QuestState { Status = "active", Count = 1 };
            p.Data.LootPity["frostfang"] = 5;
            p.Data.BookPity["fen"] = 2;
            p.Data.BossGrit["bogmother"] = 1;

            p.Data.Guild.Rank = 2;
            p.Data.Guild.Points = 1;
            p.Data.Guild.Done = 7;
            Guild.RefreshBoard(p, rng);
            if (p.Data.Guild.Board.Count > 0 && Guild.TakeHunt(p, p.Data.Guild.Board[0])) p.Data.Guild.Hunts[0].Count = 1;

            p.Data.Tower = new TowerState { Best = 9, Marks = 61 };
            p.Data.Gold = 2400;
            var refusal = Bank.BuyRow(p) ?? Bank.DepositGear(p, banked.Uid) ?? Bank.DepositItem(p, "health_potion", 2);
            if (refusal != null) throw new InvalidOperationException("bank: " + refusal);
            foreach (var pair in p.ClassDef.Perks.Where(x => x.Level <= p.Level)) Perks.Pick(p, pair.Options[0]);
            Prizes.Take(p, Prizes.ChestKey("hot_springs"));
            Prizes.Take(p, Prizes.SpireKey(5));

            // v23: the level books read by now, and two wins still to go before the next would be handed over.
            Books.LearnLevelSkills(p);
            p.Data.BookWait = 2;
            if (!p.Data.Learned.Contains("shadowstep")) p.Data.Learned.Add("shadowstep");
            var known = p.KnownSkills.Select(s => s.Id).ToList();
            p.Data.Seen = known.Select(id => "skill:" + id).Concat(new[] { "feature:guild", "feature:bank" }).ToList();
            p.Data.FreshSkills = new List<string>();
            p.Data.Loadout = known.Take(Db.B.SkillSlots).ToList();
            // v24: two books kept from picks of three, one of them in slot 3, the other the Special carried.
            BlockBooks.Take(p, "expose");
            BlockBooks.Take(p, "death_mark");
            BlockBooks.Place(p, "expose", 3);
            BlockBooks.SetSpecial(p, "death_mark");
            // v25: books trained by won fights, one with its path chosen in town (he stands in Hearthold).
            BlockBooks.State(p).Progress["poison"] = new SpellRecord { Wins = 5 };
            BlockBooks.State(p).Progress["expose"] = new SpellRecord { Wins = 1 };
            if (!SpellProgress.Choose(p, "poison", SpellProgress.Data.Books["poison"].Paths[1].Effect))
                throw new InvalidOperationException("spell path: not chosen");
            p.Data.Xp = Math.Floor(Player.XpToNext(p.Level) / 2);
            p.Data.StatPoints = 0; // since 2026-12-13 points place themselves (on level up and on load)
            p.RestoreFull();
            p.Data.Hp = Math.Floor(p.MaxHp * 0.6);
            p.Data.Mp = Math.Floor(p.MaxMp * 0.5);
            return p;
        }

        /// <summary>
        /// Writes Saves/v{today's version}.json from BuildHero through SaveFile.Write. Run it once per version, through
        /// the Unity MCP's execute_code (Type.GetType("Drakepg.Tests.SaveFormatTests, Drakepg.Tests.EditMode")), right
        /// after bumping the version. Never overwrites: a kept save is frozen once written.
        /// </summary>
        public static string WriteKeptSave()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
            var path = Path.Combine(Dir, $"v{Db.Data.SaveVersion}.json");
            if (File.Exists(path)) return $"{path} exists: kept saves are never rewritten";
            var text = JToken.Parse(SaveFile.Write(BuildHero()));
            text["savedAt"] = 1796000000000;
            File.WriteAllText(path, text.ToString(Formatting.Indented) + "\n");
            return "wrote " + path;
        }
    }
}
