using System.IO;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The new-hero screen's "Start at" picker is a cheat: without cheats a new hero starts in chapter 1 on the prologue
    /// road whatever was picked; with them (cheat menu or backtick, until reload) the pick counts.
    /// </summary>
    public class StartPickerTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        [TearDown]
        public void ResetCheats() => Cheats.Reset();

        [Test]
        public void WithoutCheatsEveryPickStartsOnTheRoad()
        {
            Assert.IsFalse(Cheats.Unlocked);
            foreach (var s in Db.Data.ChapterStarts) Assert.AreEqual(1, Cheats.StartChapter(s.Chapter), $"picked Ch {s.Chapter}");
            Assert.AreEqual("road", Db.Room(Db.Data.Start.RoomId).ZoneId, "chapter 1 begins on the prologue road");
        }

        [Test]
        public void WithCheatsThePickCountsUntilReset()
        {
            Cheats.Unlocked = true;
            foreach (var s in Db.Data.ChapterStarts) Assert.AreEqual(s.Chapter, Cheats.StartChapter(s.Chapter));
            Cheats.Reset();
            Assert.IsFalse(Cheats.Unlocked);
            Assert.AreEqual(1, Cheats.StartChapter(3));
        }
    }
}
