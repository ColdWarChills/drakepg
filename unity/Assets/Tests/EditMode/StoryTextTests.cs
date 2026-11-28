using System.IO;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// Story text off (the default): a room's opening scene doesn't play. The visit still counts, so switching story text
    /// on later never replays it; on, it plays on the first visit only, as before.
    /// </summary>
    public class StoryTextTests
    {
        const string GateRoom = "road_gate";

        [OneTimeSetUp]
        public void Load() => Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));

        [Test]
        public void TheGateRoomHasAnOpeningScene() => Assert.IsNotNull(Db.Room(GateRoom).FirstVisit);

        [Test]
        public void StoryOffSkipsTheOpening()
        {
            var room = Db.Room(GateRoom);
            Assert.IsFalse(RoomScreen.PlaysOpening(true, room, "exit", false));
            Assert.IsFalse(RoomScreen.PlaysOpening(true, room, "spawn", false));
        }

        [Test]
        public void StoryOnPlaysItOnTheFirstVisitOnly()
        {
            var room = Db.Room(GateRoom);
            Assert.IsTrue(RoomScreen.PlaysOpening(true, room, "exit", true));
            Assert.IsFalse(RoomScreen.PlaysOpening(false, room, "exit", true), "a second visit");
            Assert.IsFalse(RoomScreen.PlaysOpening(true, room, "battle", true), "back from a fight");
            Assert.IsFalse(RoomScreen.PlaysOpening(true, Db.Room("road_mill"), "exit", true), "a room without one");
        }

        [Test]
        public void ASkippedOpeningIsNotReplayedWhenStoryTextIsSwitchedOn()
        {
            var player = Player.CreateNew("Hero", "warrior");
            var room = Db.Room(GateRoom);
            // Walked in with story text off: the visit counts, nothing plays.
            var first = Travel.VisitRoom(player, GateRoom);
            Assert.IsTrue(first);
            Assert.IsFalse(RoomScreen.PlaysOpening(first, room, "exit", false));
            // Story text on, walking in again: no longer a first visit.
            var again = Travel.VisitRoom(player, GateRoom);
            Assert.IsFalse(again);
            Assert.IsFalse(RoomScreen.PlaysOpening(again, room, "exit", true));
        }
    }
}
