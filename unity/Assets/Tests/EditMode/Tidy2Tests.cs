using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// Small wordings (2026-12-08 tidy-up): a skill's cooldown says "turns" like the Items button, a dagger's Attack hover
    /// uses the card's "2 strikes", "an Ice weapon", the level page's words break only between their parts, and the
    /// rematch card's Heroic line keeps its last two words together.
    /// </summary>
    public class Tidy2Tests
    {
        [OneTimeSetUp]
        public void Load() => Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));

        [Test]
        public void ReadyInCountsTurns()
        {
            Assert.AreEqual("Ready in 3 turns", BattleScreen.ReadyIn(3));
            Assert.AreEqual("Ready in 1 turn", BattleScreen.ReadyIn(1));
            Assert.AreEqual(BattleScreen.ReadyIn(2), BattleScreen.ItemsButtonText(2, 3, false, false).sub, "the Items button and a skill say it the same way");
        }

        [Test]
        public void DaggerHoverUsesTheCardsWords()
        {
            var dagger = Db.Data.Items.First(i => i.IsWeapon && Db.WeaponKind(i) == "dagger");
            var rule = Items.AttackRule(dagger);
            Assert.AreEqual(rule.Short, BattleScreen.StrikesWords(dagger, rule.Strikes));
            Assert.AreEqual($"{rule.Strikes} strikes", BattleScreen.StrikesWords(dagger, rule.Strikes));
            StringAssert.DoesNotContain("quick", BattleScreen.StrikesWords(dagger, rule.Strikes));
        }

        [Test]
        public void SkillTipsUseAnBeforeAVowel()
        {
            var bad = Db.Data.Skills.Where(s => s.Tip != null && Regex.IsMatch(s.Tip, @"\ba [AEIOU]")).Select(s => s.Id).ToList();
            Assert.IsEmpty(bad, "a/an in skill tips");
            var badBooks = Db.Data.Items.Where(i => i.Description != null && Regex.IsMatch(i.Description, @"\ba [AEIOU]\w* weapon")).Select(i => i.Id).ToList();
            Assert.IsEmpty(badBooks, "a/an in book texts");
            StringAssert.Contains("with an Ice weapon", Db.Skill("ice_strike").Tip);
            StringAssert.Contains("with a Fire weapon", Db.Skill("fire_strike").Tip);
        }

        [Test]
        public void PointWordsBreakOnlyBetweenParts()
        {
            Assert.AreEqual("+1% hit, +0.5% crit, +1% dodge", LevelUpPage.KeepParts("+1% hit, +0.5% crit, +1% dodge"));
            Assert.AreEqual("+4 max HP", LevelUpPage.KeepParts("+4 max HP"));
            Assert.IsNull(LevelUpPage.KeepParts(null));
        }

        [Test]
        public void HeroicLineKeepsItsLastWordsTogether()
        {
            var thornheart = Db.Monster("thornheart");
            var line = RoomScreen.HeroicLine(Db.B.Heroic, thornheart.Heroic.Text);
            StringAssert.StartsWith($"Heroic: +{Db.B.Heroic.Levels} levels, ", line);
            StringAssert.EndsWith("at once).", line);
            Assert.AreEqual(line.Replace(' ', ' '),
                $"Heroic: +{Db.B.Heroic.Levels} levels, +{System.Math.Round((Db.B.Heroic.Damage - 1) * 100)}% damage and a new move (Seed Burst every 4th move: Spores and Poison at once).");
        }
    }
}
