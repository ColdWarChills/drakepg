using System.IO;
using System.Linq;
using Drakepg.Rules;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The block fight's books as the hero's collection (BlockBooks, BlockMain.Build, save v24): a new hero fights with his
    /// class's start; the pool is his class's books he does not own (Icestorm never alone); a pick keeps one and the rest
    /// stay; any owned kind in any slot (swapping), any owned Special; the old save's one choice moved into the build;
    /// the build kept by the save and cleaned when broken.
    /// </summary>
    public sealed class BlockBooksTests
    {
        string json;

        [OneTimeSetUp] public void Load() => json = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json"));
        [SetUp] public void Reset() => Db.Load(json);
        [OneTimeTearDown] public void Restore() => Db.Load(json);

        static readonly string[] Classes = { "warrior", "mage", "rogue" };
        static string[] Ids(BlockBuild b) => b.Kinds.Select(k => k.Id).ToArray();
        static string[] Ids(System.Collections.Generic.IEnumerable<BlockMove> books) => books.Select(k => k.Id).OrderBy(x => x).ToArray();

        /// <summary>A v23 save of this hero: the version set back and the books field taken out, as v23 wrote it.</summary>
        static string AsV23(Player hero)
        {
            var file = JObject.Parse(SaveFile.Write(hero));
            file["version"] = 23;
            ((JObject)file["player"]).Remove("blocks");
            return file.ToString();
        }

        [Test] public void ANewHeroFightsWithHisClassStart()
        {
            foreach (var cls in Classes)
            {
                var hero = Player.CreateNew("Test", cls);
                var start = Db.Data.Blocks.Classes[cls].Start;
                var b = BlockMain.Build(hero);
                CollectionAssert.AreEqual(start.Kinds, Ids(b), cls);
                Assert.AreEqual(start.Special, b.Special.Id, cls);
                Assert.AreSame(BlockMain.WeaponFor(hero.Weapon, cls), b.Weapon, cls);
                CollectionAssert.IsEmpty(hero.Data.Blocks.Kinds, cls);
                Assert.IsNull(hero.Data.Blocks.Special, cls);
            }
        }

        [Test] public void ThePoolIsHisClassBooksHeDoesNotOwn()
        {
            var mage = Player.CreateNew("Test", "mage");
            CollectionAssert.AreEqual(new[] { "frost", "meteor", "shadow_hex", "spark", "sunburst", "thunderstorm", "tidal_wave" }, Ids(BlockBooks.Pool(mage)));
            Assert.IsFalse(BlockBooks.Owns(mage, "icestorm"));
            // The Frost Lance book read: Frost is his, and Icestorm with it; neither is offered.
            mage.Data.Learned.Add("frost_lance");
            Assert.IsTrue(BlockBooks.Owns(mage, "frost"));
            Assert.IsTrue(BlockBooks.Owns(mage, "icestorm"));
            CollectionAssert.AreEqual(new[] { "meteor", "shadow_hex", "spark", "sunburst", "thunderstorm", "tidal_wave" }, Ids(BlockBooks.Pool(mage)));
            Assert.AreSame(Db.Data.Blocks.Classes["mage"].Kind("frost"), BlockBooks.GivenBy("mage", "frost_lance"));
            Assert.IsNull(BlockBooks.GivenBy("mage", "light_bolt"));
            // No other class's book is ever in it.
            var warrior = Player.CreateNew("Test", "warrior");
            CollectionAssert.AreEqual(new[] { "bash", "earthshaker", "iron_skin", "rally", "rend", "sunder", "warbreaker" }, Ids(BlockBooks.Pool(warrior)));
            Assert.IsFalse(BlockBooks.Take(warrior, "frost"));
        }

        [Test] public void APickOffersThreeOrWhatIsLeftAndKeepsOne()
        {
            var rogue = Player.CreateNew("Test", "rogue");
            var rng = new Mulberry32(5);
            int pool = BlockBooks.Pool(rogue).Count;
            var three = BlockBooks.Roll(rogue, rng);
            Assert.AreEqual(3, three.Count);
            Assert.AreEqual(3, three.Select(b => b.Id).Distinct().Count());
            Assert.IsTrue(three.All(b => !BlockBooks.Owns(rogue, b)));
            Assert.IsTrue(BlockBooks.Take(rogue, three[0].Id));
            Assert.IsFalse(BlockBooks.Take(rogue, three[0].Id), "kept once");
            // The two left go back: the pool is one book smaller.
            Assert.AreEqual(pool - 1, BlockBooks.Pool(rogue).Count);
            CollectionAssert.Contains(BlockBooks.Pool(rogue).Select(b => b.Id).ToList(), three[1].Id);
            // (A pick offers only what no sure source of this chapter is about to give: BlockBooks.Offered.)
            foreach (var b in BlockBooks.Offered(rogue).Skip(1)) BlockBooks.Take(rogue, b.Id);
            Assert.AreEqual(1, BlockBooks.Roll(rogue, rng).Count, "fewer than three: what is left");
            BlockBooks.Take(rogue, BlockBooks.Offered(rogue)[0].Id);
            CollectionAssert.IsEmpty(BlockBooks.Roll(rogue, rng), "none left");
            var gold = rogue.Gold;
            Assert.AreEqual(10, BlockBooks.GiveGold(rogue, 10));
            Assert.Greater(rogue.Gold, gold);
        }

        // A chapter 1 mage's pick has three books to offer before the Thornheart falls (batch 2: Sunburst, the Bogmother's,
        // and Thunderstorm, Guild rank C's, are later sure sources, so not held back yet).
        [Test] public void AChapterOneMagesPickOffersThree()
        {
            var mage = Player.CreateNew("Test", "mage");
            var offered = Ids(BlockBooks.Offered(mage));
            Assert.GreaterOrEqual(offered.Length, 3);
            CollectionAssert.IsSubsetOf(new[] { "sunburst", "thunderstorm" }, offered);
            Assert.AreEqual(3, BlockBooks.Roll(mage, new Mulberry32(1)).Count);
        }

        [Test] public void APickIsDueAfterAnEliteOrAStoryBossOnly()
        {
            Assert.IsTrue(BlockBooks.PickDue(Monsters.MakeElite(Db.Monster("thornback_boar"), Db.Data.Affixes[0].Id), "thornwood_path", false));
            Assert.IsTrue(BlockBooks.PickDue(Db.Monster("thornheart"), "thornheart_hollow", true));
            Assert.IsFalse(BlockBooks.PickDue(Db.Monster("mossling"), "thornwood_path", false));
            var guard = Db.Room("road_gate").Boss.ByClass.Values.First();
            Assert.IsFalse(BlockBooks.PickDue(Db.Monster(guard), "road_gate", true), "a road's gate guard is no story boss");
        }

        [Test] public void AnyOwnedKindGoesInAnySlotAndAnyOwnedSpecial()
        {
            var mage = BlockMainBots.Hero("mage", 3, true, 0);
            Assert.IsFalse(BlockBooks.Place(mage, "spark", 1), "not his yet");
            Assert.IsFalse(BlockBooks.SetSpecial(mage, "meteor"), "not his yet");
            BlockBooks.Take(mage, "spark");
            BlockBooks.Take(mage, "meteor");
            Assert.IsTrue(BlockBooks.Place(mage, "spark", 2));
            CollectionAssert.AreEqual(new[] { "fire", "spark", "support" }, Ids(BlockMain.Build(mage)));
            // A kind already in another slot swaps with what was there.
            Assert.IsTrue(BlockBooks.Place(mage, "support", 2));
            CollectionAssert.AreEqual(new[] { "fire", "support", "spark" }, Ids(BlockMain.Build(mage)));
            Assert.IsFalse(BlockBooks.Place(mage, "fire", 4));
            Assert.IsFalse(BlockBooks.Place(mage, "meteor", 1), "a Special is not a block");
            Assert.IsFalse(BlockBooks.SetSpecial(mage, "fire"), "a block is not a Special");
            Assert.IsTrue(BlockBooks.SetSpecial(mage, "meteor"));
            var b = BlockMain.Build(mage);
            Assert.AreEqual("meteor", b.Special.Id);
            Assert.AreEqual("Fire  →  Support  →  Spark", BlockChoicePanel.PatternLine(b));
            // The class's own data is not touched, and another hero of the class keeps the start.
            CollectionAssert.AreEqual(new[] { "fire", "wind", "support" }, Db.Data.Blocks.Classes["mage"].Start.Kinds);
            CollectionAssert.AreEqual(new[] { "fire", "wind", "support" }, Ids(BlockMain.Build(Player.CreateNew("B", "mage"))));
            // A map fight starts with the build he set.
            var f = BlockMain.Start(mage, Db.Monster("ash_imp"), "thornwood_deep", "thornwood_deep", new Mulberry32(7), false, out _);
            CollectionAssert.AreEqual(new[] { "fire", "support", "spark" }, f.Kit.Kinds.Select(k => k.Id).ToArray());
            Assert.AreEqual("meteor", f.Kit.Special.Id);
        }

        [Test] public void TheOldChoiceMovesIntoTheBuild()
        {
            // v23 with "block:frost" and the Frost Lance book read: Frost in slot 1, Icestorm, the key gone.
            var mage = Player.CreateNew("Old", "mage");
            mage.Data.Learned.Add("frost_lance");
            mage.Data.Prizes.Add("block:frost");
            var back = SaveFile.Read(AsV23(mage));
            CollectionAssert.AreEqual(new[] { "frost", "wind", "support" }, Ids(BlockMain.Build(back)));
            Assert.AreEqual("icestorm", BlockMain.Build(back).Special.Id);
            Assert.IsFalse(back.Data.Prizes.Any(k => k.StartsWith("block:")));
            // The warrior's Bash and the rogue's Knives in slot 3.
            var warrior = Player.CreateNew("Old", "warrior");
            warrior.Data.Learned.Add("shield_bash");
            warrior.Data.Prizes.Add("block:bash");
            CollectionAssert.AreEqual(new[] { "strike", "guard", "bash" }, Ids(BlockMain.Build(SaveFile.Read(AsV23(warrior)))));
            var rogue = Player.CreateNew("Old", "rogue");
            rogue.Data.Learned.Add("fan_of_knives");
            rogue.Data.Prizes.Add("block:knives");
            CollectionAssert.AreEqual(new[] { "poison", "cut", "knives" }, Ids(BlockMain.Build(SaveFile.Read(AsV23(rogue)))));
            // The key without its skill counted for nothing and still does; a hero with the skill and no key keeps the start, owning it.
            var noSkill = Player.CreateNew("Old", "mage");
            noSkill.Data.Prizes.Add("block:frost");
            CollectionAssert.AreEqual(new[] { "fire", "wind", "support" }, Ids(BlockMain.Build(SaveFile.Read(AsV23(noSkill)))));
            var noKey = Player.CreateNew("Old", "mage");
            noKey.Data.Learned.Add("frost_lance");
            var loaded = SaveFile.Read(AsV23(noKey));
            CollectionAssert.AreEqual(new[] { "fire", "wind", "support" }, Ids(BlockMain.Build(loaded)));
            Assert.AreEqual("firestorm", BlockMain.Build(loaded).Special.Id);
            Assert.IsTrue(BlockBooks.Owns(loaded, "frost"));
        }

        [Test] public void TheSaveKeepsTheBooksAndCleansBrokenOnes()
        {
            var rogue = Player.CreateNew("Test", "rogue");
            BlockBooks.Take(rogue, "expose");
            BlockBooks.Take(rogue, "death_mark");
            BlockBooks.Place(rogue, "expose", 1);
            BlockBooks.SetSpecial(rogue, "death_mark");
            var back = SaveFile.Read(SaveFile.Write(rogue));
            CollectionAssert.AreEqual(new[] { "expose", "death_mark" }, back.Data.Blocks.Found);
            CollectionAssert.AreEqual(new[] { "expose", "cut", "trick" }, Ids(BlockMain.Build(back)));
            Assert.AreEqual("death_mark", BlockMain.Build(back).Special.Id);

            // Broken: another class's book, an unknown id, a start book, twice; a build with a book he does not own.
            var broken = Player.CreateNew("Broken", "rogue");
            broken.Data.Blocks = new BlockSave
            {
                Found = { "frost", "no_such_book", "poison", "expose", "expose" },
                Kinds = { "poison", "knives", "cut" },
                Special = "meteor",
            };
            var clean = SaveFile.Read(SaveFile.Write(broken));
            CollectionAssert.AreEqual(new[] { "expose" }, clean.Data.Blocks.Found);
            CollectionAssert.IsEmpty(clean.Data.Blocks.Kinds);
            Assert.IsNull(clean.Data.Blocks.Special);
            CollectionAssert.AreEqual(new[] { "poison", "cut", "trick" }, Ids(BlockMain.Build(clean)));
            // A build with a kind twice falls back to the start too.
            var twice = Player.CreateNew("Broken", "rogue");
            twice.Data.Blocks = new BlockSave { Kinds = { "cut", "cut", "poison" } };
            CollectionAssert.AreEqual(new[] { "poison", "cut", "trick" }, Ids(BlockMain.Build(SaveFile.Read(SaveFile.Write(twice)))));
        }
    }
}
