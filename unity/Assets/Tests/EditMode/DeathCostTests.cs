using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Drakepg.Rules;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg.Tests
{
    /// <summary>
    /// A lost fight costs something (his note 7, 2026-12-07): he wakes by the nearest campfire he has found, rested, a
    /// tenth of his gold gone (Travel.DeathOf / Die). death_cases.json is written by the TypeScript rules
    /// (scripts/death_check.ts); the C# rules must give the same answers. Also the share's rounding, what Die does, the
    /// wake spot of every campfire room, the loss card's line and keys, and the bot losing by the same rule.
    /// </summary>
    public class DeathCostTests
    {
        static JObject file;

        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            file = JObject.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Tests/EditMode/death_cases.json")));
            Cheats.Reset();
            Controls.Read("");
        }

        [TearDown]
        public void Done() => UiKeys.Clear();

        /// <summary>A warrior who walked the setup's rooms in order (the last town walked into is the last town).</summary>
        static Player Hero(string setup, double gold)
        {
            var s = file["setups"][setup];
            var p = Player.CreateNew("Death", "warrior");
            foreach (var id in s["rooms"].Select(r => (string)r)) Travel.VisitRoom(p, id);
            if ((bool)s["gate"]) p.Data.GuardsBeaten.Add("road_gate");
            p.Data.Gold = gold;
            return p;
        }

        [Test]
        public void TheCSharpRuleWakesWhereTheTypeScriptOneDoes()
        {
            var cases = (JArray)file["cases"];
            Assert.That(cases.Count, Is.GreaterThanOrEqualTo(15));
            foreach (var c in cases)
            {
                var name = (string)c["name"];
                var p = Hero((string)c["setup"], (double)c["gold"]);
                var d = Travel.DeathOf(p, (string)c["room"], (string)c["monster"]);
                var want = c["want"];
                Assert.AreEqual((string)want["roomId"], d.RoomId, name);
                Assert.AreEqual((double)want["x"], d.X, 1e-9, name + " x");
                Assert.AreEqual((double)want["y"], d.Y, 1e-9, name + " y");
                Assert.AreEqual((bool)want["fire"], d.Fire, name + " fire");
                Assert.AreEqual((double)want["goldLost"], d.GoldLost, 1e-9, name + " gold");
            }
        }

        [Test]
        public void TheWakeRule()
        {
            // No fire found: the town he walked into, by the inn.
            var none = Travel.WakePlace(Hero("ch1", 50), "thornwood_deep");
            Assert.AreEqual(Db.Data.InnSpawn.RoomId, none.RoomId);
            Assert.AreEqual(Db.Data.InnSpawn.X, none.X);
            Assert.IsFalse(none.Fire);
            // Hunters' Camp found: there, though Briar Wall is nearer (not found yet); Brindlemoor is as far, the fire wins.
            Assert.AreEqual("hunters_camp", Travel.WakePlace(Hero("camp", 50), "thornwood_deep").RoomId);
            Assert.AreEqual("hunters_camp", Travel.WakePlace(Hero("camp", 50), "thornwood_path").RoomId);
            // Both found: the nearest.
            Assert.AreEqual("briar_wall", Travel.WakePlace(Hero("briar", 50), "thornwood_deep").RoomId);
            // A boss room: the fire by its door.
            Assert.AreEqual("briar_wall", Travel.WakePlace(Hero("briar", 50), "thornheart_hollow").RoomId);
            Assert.AreEqual("stilt_village", Travel.WakePlace(Hero("fen", 50), "bog_hollow").RoomId);
            // A town next door beats a fire three rooms back.
            var fen = Travel.WakePlace(Hero("fen", 50), "fen_road");
            Assert.AreEqual("reedwatch", fen.RoomId);
            Assert.IsFalse(fen.Fire);
            Assert.AreEqual("brindlemoor", Travel.WakePlace(Hero("camp", 50), "fen_road").RoomId);
            Assert.AreEqual("hearthold", Travel.WakePlace(Hero("north", 50), "frostfang_pass").RoomId);
            // The road: no fire or town behind the gate, the road's own wake place.
            Assert.AreEqual("road_cart", Travel.WakePlace(Hero("road", 50), "road_mill").RoomId);
        }

        [Test]
        public void TheGoldShareRoundsDown()
        {
            Assert.AreEqual(0.1, Db.B.Death.GoldLoss, 1e-12);
            foreach (var (gold, lost) in new[] { (0.0, 0.0), (9, 0), (10, 1), (30, 3), (70, 7), (109, 10), (-5, 0) })
                Assert.AreEqual(lost, Travel.DeathGoldLoss(gold), $"{gold} g");
            // The gate guard's lesson costs nothing; another monster in its room does.
            var p = Hero("road", 30);
            Assert.AreEqual(0, Travel.DeathOf(p, "road_gate", Travel.RoomBoss(p, Db.Room("road_gate"))).GoldLost);
            Assert.AreEqual(3, Travel.DeathOf(p, "road_gate", "mossling").GoldLost);
        }

        [Test]
        public void DieTakesTheGoldRestsAndSavesTheWakePlace()
        {
            var p = Hero("camp", 120);
            p.Data.Hp = 0;
            p.Data.Mp = 1;
            var d = Travel.Die(p, "thornwood_deep", "barkshell_beetle");
            Assert.AreEqual(12, d.GoldLost);
            Assert.AreEqual(108, p.Gold);
            Assert.AreEqual(p.MaxHp, p.Hp);
            Assert.AreEqual(p.MaxMp, p.Mp);
            Assert.AreEqual("hunters_camp", p.Data.Location.RoomId);
            Assert.AreEqual(d.X, p.Data.Location.X);
            Assert.AreEqual(d.Y, p.Data.Location.Y);
        }

        [Test]
        public void EveryCampfireRoomHasAWakeSpotBesideItsFire()
        {
            foreach (var r in Db.Data.Rooms.Where(r => r.Campfire != null))
            {
                var (x, y) = Travel.FireSpot(r);
                var w = r.Width ?? 1280;
                Assert.That(x, Is.InRange(60, w - 60), r.Id);
                Assert.That(y, Is.InRange(r.Walk[0], r.Walk[1]), r.Id);
                Assert.AreEqual(90, Math.Abs(x - r.Campfire.X), 1e-9, r.Id);
            }
            // Every town's wake spot is on its ground and clear of the people standing there (not on Ilsa).
            foreach (var r in Db.Data.Rooms.Where(r => r.Town != null))
            {
                var (x, y) = Travel.TownWakeSpot(r);
                Assert.That(y, Is.InRange(r.Walk[0], r.Walk[1]), r.Id);
                foreach (var n in r.Npcs ?? new System.Collections.Generic.List<NpcDef>())
                    Assert.That(Math.Abs(n.X - x), Is.GreaterThanOrEqualTo(90), $"{r.Id}: on {n.Id}");
            }
            // Every boss room but the gate guard's has a campfire room next door.
            var bare = Db.Data.Rooms.Where(r => r.Boss != null && !r.Exits.Any(e => Db.Room(e.To).Campfire != null)).Select(r => r.Id);
            CollectionAssert.AreEqual(new[] { "road_gate" }, bare);
        }

        [Test]
        public void TheLossCardSaysWhereAndWhatInFewWords()
        {
            Assert.AreEqual("You wake by the fire at Hunters' Camp. Lost 12 g.", ResultScreen.WakeLine("Hunters' Camp", true, 12));
            Assert.AreEqual("You wake by the fire at Hunters' Camp.", ResultScreen.WakeLine("Hunters' Camp", true, 0));
            Assert.AreEqual("You wake in Brindlemoor. Lost 5 g.", ResultScreen.WakeLine("Brindlemoor", false, 5));
            Assert.AreEqual("You wake in Brindlemoor.", ResultScreen.WakeLine("Brindlemoor", false, 0));
            // On the card the cost alone is in red; no gold, no red.
            var red = new Color(1, 0, 0);
            Assert.AreEqual($"You wake in Brindlemoor. {Ui.Colored("Lost 5 g.", red)}", ResultScreen.WakeLine("Brindlemoor", false, 5, red));
            Assert.AreEqual("You wake in Brindlemoor.", ResultScreen.WakeLine("Brindlemoor", false, 0, red));
        }

        [Test]
        public void WakeUpIsTheOneButtonOnEAndSpaceAndEnterAndEsc()
        {
            var card = new VisualElement();
            var b = ResultScreen.WakeButton(card, 640, 600, null);
            Assert.IsTrue(b.Query<Label>().ToList().Any(l => l.text == "Wake up"), "the button says Wake up");
            foreach (var k in new[] { Key.E, Key.Space, Key.Enter, Key.NumpadEnter, Key.Escape })
                Assert.AreSame(b, UiKeys.Decide(card, UiKeys.All, key => key == k, 5, 1).fire?.Button, k.ToString());
            Assert.AreEqual("E", b.KeyTagText, "the confirm key is drawn, Esc is not");
        }

        [Test]
        public void TheBotLosesByTheSameRule()
        {
            var bot = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Drakepg.EditorTools.Playthrough")).FirstOrDefault(t => t != null);
            Assert.IsNotNull(bot, "the bot (Editor/Playthrough.cs) is loaded");
            var wake = bot.GetMethod("WakeAfterLoss", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(wake, "Playthrough.WakeAfterLoss");
            var p = Hero("briar", 120);
            var want = Travel.DeathOf(p, "thornheart_hollow", "thornheart");
            p.Data.Hp = 0;
            var args = new object[] { p, "thornheart_hollow", "thornheart", null };
            var lost = (double)wake.Invoke(null, args);
            Assert.AreEqual(want.GoldLost, lost);
            Assert.AreEqual(want.RoomId, (string)args[3]);
            Assert.AreEqual(120 - want.GoldLost, p.Gold);
            Assert.AreEqual(p.MaxHp, p.Hp);
        }
    }
}
