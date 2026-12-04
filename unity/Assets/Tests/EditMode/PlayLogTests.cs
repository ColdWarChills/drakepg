using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The play record's pure parts (Game/Core/PlayLogText.cs): lines, the note's tail, the file cap.</summary>
    public class PlayLogTests
    {
        [Test]
        public void LineHasTimeAndEventFirstThenFieldsInOrder()
        {
            var line = new PlayLogText.Line(12.3456, "gold").Add("d", -25).Add("total", 1075.5).Add("src", "shop_buy").Add("cheats", false).ToString();
            Assert.AreEqual("{\"t\":12.35,\"e\":\"gold\",\"d\":-25,\"total\":1075.5,\"src\":\"shop_buy\",\"cheats\":false}", line);
        }

        [Test]
        public void NumbersIgnoreACommaDecimalLocale()
        {
            var was = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("lt-LT");
                var line = new PlayLogText.Line(1.5, "room").Add("s", 2.25).Add("hp", 1234567).ToString();
                Assert.AreEqual("{\"t\":1.5,\"e\":\"room\",\"s\":2.25,\"hp\":1234567}", line);
                Assert.AreEqual("0", PlayLogText.Num(double.NaN));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = was;
            }
        }

        [Test]
        public void StringsAreEscaped()
        {
            Assert.AreEqual("\"a \\\"b\\\" c\\\\d\\n\\t\\u0001 Ąčė ✦\"", PlayLogText.Str("a \"b\" c\\d\n\t\u0001 Ąčė ✦"));
            var line = new PlayLogText.Line(0, "note").Add("text", (string)null).Add("room", "inn").ToString();
            Assert.AreEqual("{\"t\":0,\"e\":\"note\",\"text\":null,\"room\":\"inn\"}", line);
        }

        [Test]
        public void MapsAreSortedAndListsKeepOrder()
        {
            var line = new PlayLogText.Line(3, "fight_end")
                .Add("used", new Dictionary<string, int> { ["skill:heavy_strike"] = 2, ["attack"] = 3 })
                .Add("drops", new List<string> { "potion_small", "iron_sword" }).ToString();
            Assert.AreEqual("{\"t\":3,\"e\":\"fight_end\",\"used\":{\"attack\":3,\"skill:heavy_strike\":2},\"drops\":[\"potion_small\",\"iron_sword\"]}", line);
        }

        [Test]
        public void TailKeepsTheLastSeconds()
        {
            var lines = new List<(double, string)> { (10, "a"), (49.9, "b"), (50, "c"), (95, "d"), (110, "e") };
            CollectionAssert.AreEqual(new[] { "c", "d", "e" }, PlayLogText.Tail(lines, 110, 60));
            CollectionAssert.AreEqual(new string[0], PlayLogText.Tail(new List<(double, string)>(), 5, 60));
        }

        [Test]
        public void CapDeletesTheOldestSessionFilesOnlyOurs()
        {
            var names = new List<string>();
            for (int i = 0; i < 53; i++) names.Add($"20261129-{100000 + i:000000}.jsonl");
            names.Add("20261129-100005-2.jsonl");
            names.Add("readme.txt");
            names.Add("summary.jsonl");
            var gone = PlayLogText.PastCap(names, 50, false);
            CollectionAssert.AreEquivalent(new[] { "20261129-100000.jsonl", "20261129-100001.jsonl", "20261129-100002.jsonl", "20261129-100003.jsonl" }, gone);
            Assert.AreEqual(0, PlayLogText.PastCap(new[] { "20261129-100000.jsonl" }, 50, false).Count);
        }

        [Test]
        public void CapNeverPushesOutPlayedSessionsWithDrivenOnes()
        {
            var names = new List<string>();
            for (int i = 0; i < 60; i++) names.Add($"20261204-{100000 + i:000000}.jsonl");
            // The two oldest were played by a person; the rest were driven by editor checks.
            var played = new HashSet<string> { "20261204-100000.jsonl", "20261204-100001.jsonl" };
            var gone = PlayLogText.PastCap(names, n => !played.Contains(n), 50, 1000);
            Assert.AreEqual(8, gone.Count);
            CollectionAssert.DoesNotContain(gone, "20261204-100000.jsonl");
            CollectionAssert.DoesNotContain(gone, "20261204-100001.jsonl");
            CollectionAssert.Contains(gone, "20261204-100002.jsonl");
            // Played sessions have their own cap.
            CollectionAssert.AreEqual(new[] { "20261204-100000.jsonl" }, PlayLogText.PastCap(played, n => false, 50, 1));
        }

        [Test]
        public void DrivenIsReadFromTheSessionLineOrADrivenLine()
        {
            Assert.IsTrue(PlayLogText.IsDriven(new[] { "{\"t\":1,\"e\":\"session\",\"hero\":\"A\",\"driven\":true}" }));
            Assert.IsTrue(PlayLogText.IsDriven(new[] { "{\"t\":1,\"e\":\"session\",\"driven\":false}", "{\"t\":3,\"e\":\"driven\"}" }));
            Assert.IsFalse(PlayLogText.IsDriven(new[] { "{\"t\":1,\"e\":\"session\",\"driven\":false}", "{\"t\":2,\"e\":\"note\",\"text\":\"driven\"}" }));
        }

        [Test]
        public void ErrorPlaceSkipsTheLogger()
        {
            var stack = "UnityEngine.Debug:LogError (object)\nDrakepg.PlayLog:OnLog (string)\nDrakepg.BattleScreen:Finish () (at Assets/Scripts/Game/Screens/BattleScreen.cs:3190)\n";
            Assert.AreEqual("Drakepg.BattleScreen:Finish () (at Assets/Scripts/Game/Screens/BattleScreen.cs:3190)", PlayLogText.FirstFrame(stack));
            Assert.IsNull(PlayLogText.FirstFrame(""));
            Assert.AreEqual("abcd...", PlayLogText.Cut("abcdefghij", 7));
        }

        [Test]
        public void CapOrdersNotesByNumberWithinASession()
        {
            var names = new List<string> { "20261129-100000_9", "20261129-100000_10", "20261129-100000_2", "20261128-235959_40", "other" };
            CollectionAssert.AreEqual(new[] { "20261129-100000_2", "20261128-235959_40" }, PlayLogText.PastCap(names, 2, true));
        }

        [Test]
        public void CapKeepsTheNewestOfSessionsStartedInTheSameSecond()
        {
            // Same second: the plain name came first, then -2, -3 ... -10 (numbers, not letters).
            var names = new[] { "20261129-100000-10.jsonl", "20261129-100000.jsonl", "20261129-100000-2.jsonl", "20261129-100000-3.jsonl", "20261128-235959-9.jsonl" };
            CollectionAssert.AreEqual(new[] { "20261129-100000-2.jsonl", "20261129-100000.jsonl", "20261128-235959-9.jsonl" }, PlayLogText.PastCap(names, 2, false));
            Assert.AreEqual((stamp: "20261129-100000", run: 1L, note: 0L), PlayLogText.Age("20261129-100000.jsonl", false));
            Assert.AreEqual((stamp: "20261129-100000", run: 10L, note: 0L), PlayLogText.Age("20261129-100000-10.jsonl", false));
            Assert.IsNull(PlayLogText.Age("summary.jsonl", false));
        }

        [Test]
        public void CapOrdersNotesBySessionRunThenNumber()
        {
            var names = new[] { "20261129-100000-2_1", "20261129-100000_7", "20261129-100000-10_1", "20261129-100000-2_10", "20261129-100000-2_9" };
            CollectionAssert.AreEqual(new[] { "20261129-100000-2_9", "20261129-100000-2_1", "20261129-100000_7" }, PlayLogText.PastCap(names, 2, true));
            // A number too big to read sorts as the plain run, and never breaks the pruning.
            Assert.AreEqual(1L, PlayLogText.Age("20261129-100000-99999999999999999999.jsonl", false).Value.run);
        }

        [Test]
        public void SessionNameSortsByTime()
        {
            Assert.AreEqual("20261129-090503", PlayLogText.SessionName(new DateTime(2026, 11, 29, 9, 5, 3)));
            Assert.IsTrue(PlayLogText.IsSessionFile("20261129-090503.jsonl"));
            Assert.IsFalse(PlayLogText.IsSessionFile("20261129-090503.json"));
            Assert.IsTrue(PlayLogText.IsNoteFolder("20261129-090503_12"));
        }
    }
}
