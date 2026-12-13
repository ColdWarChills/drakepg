using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// "Where do I go" (his playtest notes 7, 8, 10, 16; 2026-12-06): the way from the hero's room to a hunt or a quest, the
    /// page the map opens on, the tracked goal and the map's danger marks. way_cases.json is written by the TypeScript rules
    /// (scripts/way_check.ts); the C# rules must give the same answers.
    /// </summary>
    public class WayTests
    {
        static JArray cases;

        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            cases = JArray.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Tests/EditMode/way_cases.json")));
            Cheats.Reset();
        }

        /// <summary>A level 2 warrior who walked the prologue road into Brindlemoor (gate guard beaten), plus `more` rooms.</summary>
        static Player Hero(params string[] more)
        {
            var p = Player.CreateNew("Way", "warrior");
            foreach (var id in new[] { "road_cart", "road_mill", "road_gate", "brindlemoor", "thornwood_path" }.Concat(more)) Travel.VisitRoom(p, id);
            p.Data.GuardsBeaten.Add("road_gate");
            p.AddXp(60);
            return p;
        }

        static Player Setup(string name)
        {
            switch (name)
            {
                case "base": return Hero();
                case "oak": return Hero("fallen_oak");
                case "fen2": return Hero("fen_road", "reedwatch");
                case "bog": return Hero("fen_road", "reedwatch", "sunken_causeway", "whispering_reeds", "stilt_village", "bog_hollow");
                case "gate":
                    var p = Player.CreateNew("Way", "warrior");
                    foreach (var id in new[] { "road_cart", "road_mill", "road_gate" }) Travel.VisitRoom(p, id);
                    return p;
            }
            throw new System.Exception("no setup " + name);
        }

        static MapGoal Goal(string key)
        {
            if (key.StartsWith("hunt:")) return MapGoal.ForHunt(Guild.HuntDef(key.Substring(5)));
            if (key.StartsWith("room:")) return MapGoal.Room(key.Substring(5), Db.Room(key.Substring(5)).Name);
            var ids = key.Substring(6).Split(',');
            return new MapGoal { Label = "Either", IsTarget = r => ids.Contains(r.Id) };
        }

        [Test]
        public void EveryCaseMatchesTypeScript()
        {
            var n = 0;
            foreach (var c in cases.Cast<JObject>().Where(c => c["setup"] != null))
            {
                var name = (string)c["name"];
                var p = Setup((string)c["setup"]);
                var goal = Goal((string)c["goal"]);
                var way = WorldMap.FindWay(p, (string)c["here"], goal);
                Assert.IsNotNull(way, name);
                Assert.AreEqual((string)c["page"], way.Page, name + ": page");
                Assert.AreEqual((string)c["target"], way.Target, name + ": target");
                Assert.AreEqual((string)c["stop"], way.Stop, name + ": stop");
                Assert.AreEqual((string)c["next"], way.Next, name + ": next");
                Assert.AreEqual((int)c["steps"], way.Steps, name + ": steps");
                Assert.AreEqual((bool)c["shut"], way.Shut, name + ": shut");
                Assert.AreEqual((string)c["first"], way.FirstStep, name + ": first step");
                CollectionAssert.AreEqual(c["rooms"].Select(t => (string)t).ToList(), way.Rooms, name + ": rooms");
                CollectionAssert.AreEqual(c["full"].Select(t => (string)t).ToList(), way.Full, name + ": full way");
                Assert.AreEqual((string)c["line"], WorldMap.WayLine(way, goal), name + ": line");
                n++;
            }
            Assert.GreaterOrEqual(n, 9);
        }

        [Test]
        public void TargetOnThisPage()
        {
            var way = WorldMap.FindWay(Hero("fallen_oak"), "brindlemoor", MapGoal.Room("fallen_oak", "Fallen Oak"));
            Assert.AreEqual("fallen_oak", way.Target);
            Assert.AreEqual(2, way.Steps);
            Assert.AreEqual("thornwood", way.Page);
            Assert.AreEqual("thornwood_path", way.FirstStep);
            Assert.AreEqual("Fallen Oak: Fallen Oak, 2 rooms from here", WorldMap.WayLine(way, MapGoal.Room("fallen_oak", "Fallen Oak")));
            Assert.AreEqual("Fallen Oak, 2 rooms", WorldMap.WayShort(way));
        }

        [Test]
        public void TargetOnAnotherPage()
        {
            var way = WorldMap.FindWay(Hero("fen_road", "reedwatch"), "reedwatch", MapGoal.ForHunt(Guild.HuntDef("kill:mossling")));
            Assert.AreEqual("thornwood_path", way.Target);
            Assert.AreEqual(3, way.Steps);
            Assert.AreEqual("thornwood", way.Page, "the page that holds the target, not the one the hero is on");
            Assert.AreEqual("fen_road", way.FirstStep);
        }

        /// <summary>His note 16: the Bog Lilies hunt seen from Brindlemoor by a hero who has not been to the Fen.</summary>
        [Test]
        public void TargetNotKnownYet()
        {
            var p = Hero();
            var goal = MapGoal.ForHunt(Guild.HuntDef("gather:fen"));
            var way = WorldMap.FindWay(p, "brindlemoor", goal);
            Assert.IsFalse(way.Found);
            Assert.AreEqual("brindlemoor", way.Stop);
            Assert.AreEqual("fen_road", way.Next);
            Assert.AreEqual("thornwood", way.Page, "opens where the hero knows the way, not on a page he has never seen");
            Assert.AreEqual("Bog Lilies: past Brindlemoor, not found yet", WorldMap.WayLine(way, goal));
            // A goal two pages away still points at the right door out of town.
            var coins = WorldMap.FindWay(p, "thornwood_path", MapGoal.ForHunt(Guild.HuntDef("gather:causeway")));
            Assert.AreEqual("brindlemoor", coins.Stop);
            Assert.AreEqual("brindlemoor", coins.FirstStep);
        }

        [Test]
        public void TargetBehindAShutExit()
        {
            var p = Setup("bog");
            var goal = MapGoal.Room("stormlit_flats", "Stormlit Flats");
            var way = WorldMap.FindWay(p, "bog_hollow", goal);
            Assert.IsTrue(way.Shut);
            Assert.AreEqual("bog_hollow", way.Stop);
            Assert.AreEqual("Stormlit Flats: past Bog Hollow, the way is shut for now", WorldMap.WayLine(way, goal));
            // Once the Bogmother is down the way is open and found by walking.
            p.Data.Visited.Add("stormlit_flats");
            var bog = Db.Room("bog_hollow");
            p.Data.Quests[bog.Boss.QuestId] = new QuestState { Status = "done", Count = 1 };
            way = WorldMap.FindWay(p, "bog_hollow", goal);
            Assert.IsFalse(way.Shut);
            Assert.AreEqual(1, way.Steps);
        }

        [Test]
        public void HeroAlreadyInTheTargetRoom()
        {
            var goal = MapGoal.ForHunt(Guild.HuntDef("kill:mossling"));
            var way = WorldMap.FindWay(Hero(), "thornwood_path", goal);
            Assert.AreEqual(0, way.Steps);
            Assert.IsNull(way.FirstStep, "no exit is marked when the goal is in this room");
            Assert.AreEqual("Mosslings: Thornwood Path, you are here", WorldMap.WayLine(way, goal));
        }

        [Test]
        public void TheStoryQuestLeadsTheExitMarks()
        {
            var p = Hero();
            p.Data.Guild.Hunts.Add(new HuntState { Key = "elite:mossling" });
            Assert.AreEqual("Elite Mossling", WorldMap.Tracked(p).Label, "a hunt alone");
            Quests.Accept(p, Db.Quest("heart_of_thorns"));
            var goal = WorldMap.Tracked(p);
            Assert.AreEqual("Heart of Thorns", goal.Label, "the story quest first");
            var way = WorldMap.FindWay(p, "brindlemoor", goal);
            Assert.AreEqual("thornwood_path", way.FirstStep);
            var c = cases.Cast<JObject>().First(x => (string)x["name"] == "tracked");
            Assert.AreEqual((string)c["label"], goal.Label);
            Assert.AreEqual((string)c["line"], WorldMap.WayLine(way, goal));
        }

        [Test]
        public void DangerMarksOnTheMapAtLevelTwo()
        {
            var p = Hero();
            Assert.AreEqual(2, p.Level);
            var map = WorldMap.Build(p, "thornwood", "brindlemoor");
            var marks = new Dictionary<string, int>();
            foreach (var s in map.Stubs.Where(s => s.Danger > 0)) marks[s.To] = s.Danger;
            foreach (var n in map.Nodes.Where(n => n.Danger > 0)) marks[n.Room.Id] = n.Danger;
            var c = cases.Cast<JObject>().First(x => (string)x["name"] == "danger");
            CollectionAssert.AreEquivalent(((JObject)c["marks"]).Properties().ToDictionary(x => x.Name, x => (int)x.Value), marks);
            Assert.AreEqual(6, marks["fen_road"]);
            Assert.AreEqual(10, marks["frostfang_pass"]);
        }

        [Test]
        public void FocusedMapMarksOnlyTheGoalsRooms()
        {
            var p = Hero();
            p.Data.Guild.Hunts.Add(new HuntState { Key = "kill:mossling" });
            var map = WorldMap.Build(p, "thornwood", "brindlemoor", MapGoal.Room("thornwood_path", "Thornwood Path"));
            CollectionAssert.AreEqual(new[] { "thornwood_path" }, map.Nodes.Where(n => n.Quest == "target").Select(n => n.Room.Id).ToList());
        }

        /// <summary>His note 5: a sure chest in the second Thornwood room, with nothing named in it (taken once: the room's chest key).</summary>
        [Test]
        public void FallenOakHasAFirstChest()
        {
            var chest = Db.Room("fallen_oak").Chest;
            Assert.IsNotNull(chest);
            Assert.IsNull(chest.Prize);
            Assert.IsNull(chest.Book);
        }

        /// <summary>
        /// In every room no exit's arrow sits on another exit's name (RoomScreen.ExitBoxes): Brindlemoor's Frostfang arrow
        /// once covered the Thornwood name.
        /// </summary>
        [Test]
        public void NoExitArrowSitsOnAnotherExitsName()
        {
            foreach (var room in Db.Data.Rooms)
            {
                var top = (float)room.Walk[0];
                var bottom = (float)room.Walk[1];
                var width = (float)(room.Width ?? Design.Width);
                var boxes = room.Exits.Select(e => (exit: e, b: RoomScreen.ExitBoxes(e, top, bottom, width))).ToList();
                foreach (var a in boxes)
                    foreach (var n in boxes)
                        if (a.exit != n.exit)
                            Assert.IsFalse(a.b[0].Overlaps(n.b[1]), $"{room.Id}: the {a.exit.Label} arrow sits on the {n.exit.Label} name");
            }
        }
    }
}
