using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// Small screen faults fixed together (2026-12-07): a row made clickable with PanelKit.OnClick clicks like every
    /// button (Sfx.Press), and a bare chapter start (Books.LearnLevelSkills) carries the level skills it learns while a
    /// battle slot is free.
    /// </summary>
    public class ScreenFaultTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        /// <summary>Sounds asked for so far (Sfx's own count; in the editor nothing plays, but every ask is counted).</summary>
        static int Asks => (int)typeof(Sfx).GetField("asks", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);

        [Test]
        public void AnOnClickRowClicksLikeAButton()
        {
            var ran = false;
            var before = Asks;
            PanelKit.Clicked(null, () => ran = true);
            Assert.IsTrue(ran, "the row's action runs");
            Assert.AreEqual(before + 1, Asks, "and the click sounds (one ask)");
            // An action with a sound of its own plays only that one, as Sfx.Press does for every button.
            before = Asks;
            PanelKit.Clicked(null, () => Sfx.Play("coin"));
            Assert.AreEqual(before + 1, Asks, "its own sound, no click on top");
        }

        [Test]
        public void LearnedLevelSkillsAreCarriedWhileASlotIsFree()
        {
            foreach (var cls in Db.Data.Classes)
            {
                var p = Player.CreateNew("Carry", cls.Id);
                while (p.Level < 10) p.AddXp(Player.XpToNext(p.Level));
                Books.LearnLevelSkills(p);
                var learned = cls.Skills.Where(s => s.Level > 1).Select(s => s.SkillId).ToList();
                Assert.IsTrue(learned.All(p.KnowsSkill), $"{cls.Id}: all learned");
                var expected = Mathf.Min(Db.B.SkillSlots, 1 + learned.Count);
                Assert.AreEqual(expected, p.Data.Loadout.Count, $"{cls.Id}: slots filled up to the limit");
                Assert.IsTrue(p.Data.Loadout.All(p.KnowsSkill), $"{cls.Id}: only known skills carried");
                Assert.AreEqual(p.Data.Loadout.Count, p.Data.Loadout.Distinct().Count(), $"{cls.Id}: none twice");
            }
            // Slots the player already filled stay as they are: a later learn pushes nothing out.
            var p2 = Player.CreateNew("Full", "rogue");
            while (p2.Level < 10) p2.AddXp(Player.XpToNext(p2.Level));
            Books.LearnLevelSkills(p2, 3);
            var before = new List<string>(p2.Data.Loadout);
            while (p2.Data.Loadout.Count < Db.B.SkillSlots) p2.Data.Loadout.Add("filler_" + p2.Data.Loadout.Count);
            var filled = new List<string>(p2.Data.Loadout);
            Books.LearnLevelSkills(p2);
            CollectionAssert.AreEqual(filled, p2.Data.Loadout, "full slots: nothing added, nothing pushed out");
            Assert.IsTrue(before.Count > 1, "the first learn carried something");
        }
    }
}
