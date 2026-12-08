using System.IO;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// Chapter 1 leftovers (2026-12-08, tidy 4): the shop's mark note keeps off the filter tabs and inside the window,
    /// a key held over from a fight does not use a quick bar slot, and the heal skills say they add INT.
    /// </summary>
    public class Tidy4Tests
    {
        [OneTimeSetUp]
        public void Load() => Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));

        const float Window = 1240;

        [Test]
        public void MarkNoteGoesAboveTheCellWhenThereIsRoom()
        {
            // A second-row cell (top 220): the note sits centred above it, 4 px clear.
            var cell = new Rect(668, 220, 80, 80);
            var at = InventoryPanel.MarkNoteSpot(cell, new Vector2(200, 30), Window);
            Assert.AreEqual(708 - 100, at.x, 0.01f);
            Assert.AreEqual(220 - 4 - 30, at.y, 0.01f);
        }

        [Test]
        public void MarkNoteOnTheTopRowGoesBelowTheCell()
        {
            // The top row (top 132): above it the note would reach into the tabs (bottom 116), so it goes under the cell.
            var cell = new Rect(668, 132, 80, 80);
            var at = InventoryPanel.MarkNoteSpot(cell, new Vector2(200, 30), Window);
            Assert.AreEqual(132 + 80 + 4, at.y, 0.01f);
            Assert.GreaterOrEqual(at.y, InventoryPanel.MarkTabsBottom);
        }

        [Test]
        public void MarkNoteStaysInsideTheWindow()
        {
            var right = InventoryPanel.MarkNoteSpot(new Rect(1180, 300, 50, 50), new Vector2(300, 30), Window);
            Assert.LessOrEqual(right.x + 300, Window);
            var left = InventoryPanel.MarkNoteSpot(new Rect(0, 300, 50, 50), new Vector2(300, 30), Window);
            Assert.GreaterOrEqual(left.x, 0);
        }

        [Test]
        public void KeyHeldOverFromAFightDoesNothing()
        {
            // Still down from the fight: never counts, however long.
            Assert.IsFalse(QuickBar.KeyAllowed(0, false));
            Assert.IsFalse(QuickBar.KeyAllowed(3, false));
            // Let go and pressed again within the half second: not yet.
            Assert.IsFalse(QuickBar.KeyAllowed(QuickBar.KeyCalm - 0.01, true));
            // Let go and pressed again after it: counts.
            Assert.IsTrue(QuickBar.KeyAllowed(QuickBar.KeyCalm, true));
            Assert.AreEqual(0.5f, QuickBar.KeyCalm);
        }

        [Test]
        public void QuickBarKeysWaitOnlyAfterAFight()
        {
            var bar = new QuickBar(null, new System.Action[4], null);
            // A room not entered from a fight: the keys work at once.
            Assert.IsTrue(bar.KeyLets(1, 0));
            bar.HoldKeys(10);
            bar.WatchKeys(i => i == 1); // key 1 still down, the others up
            Assert.IsFalse(bar.KeyLets(1, 11), "held over: no");
            Assert.IsFalse(bar.KeyLets(2, 10.2), "too soon: no");
            Assert.IsTrue(bar.KeyLets(2, 10.6), "let go, half a second on: yes");
            bar.WatchKeys(_ => false); // key 1 let go
            Assert.IsTrue(bar.KeyLets(1, 11), "let go and pressed again: yes");
        }

        [Test]
        public void HealSkillsSayTheyAddInt()
        {
            foreach (var id in new[] { "second_wind", "rallying_roar", "mend", "bandage", "field_dressing" })
            {
                var s = Db.Skill(id);
                Assert.AreEqual("heal", s.Kind, id);
                StringAssert.Contains("of max HP plus your INT", s.Description, id);
            }
        }
    }
}
