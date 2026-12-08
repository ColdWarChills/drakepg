using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// The spellbook's slots (his note 10, 2026-12-07; Ui/SpellbookPanel.cs): the slots are the fight's row in its order, a
    /// known skill goes into a free slot at once, two clicks swap (by the mouse and by the keys, which walk the same cells
    /// and press the same click), a full row trades a slot's skill down, nothing known is ever lost, and the card's numbers
    /// are the fight's rules'.
    /// </summary>
    public class SpellbookTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        /// <summary>A Lv 6 mage who knows eight skills and carries five (the designer's picture of 2026-12-07).</summary>
        static Player Mage()
        {
            var p = Player.CreateNew("Book", "mage");
            DevTools.ApplyChapterStart(p, Db.Data.ChapterStarts.First(s => s.Chapter == 2));
            p.Data.Learned = new List<string> { "ember_bolt", "mend", "frost_lance", "spark_chain", "earth_bolt", "play_dead", "meditate" };
            p.Data.Loadout = new List<string> { "light_bolt", "mend", "frost_lance", "play_dead", "earth_bolt" };
            return p;
        }

        static List<string> Known(Player p) => p.KnownSkills.Select(s => s.Id).OrderBy(x => x).ToList();

        static int IndexOf(Player p, string skillId) => SpellbookPanel.Cells(p).FindIndex(c => c.SkillId == skillId);

        static string Click(Player p, string held, string skillId) => SpellbookPanel.Act(p, held, SpellbookPanel.Cells(p)[IndexOf(p, skillId)]).held;

        static string ClickCell(Player p, string held, int index) => SpellbookPanel.Act(p, held, SpellbookPanel.Cells(p)[index]).held;

        static List<string> Row(Player p) => SpellbookPanel.Cells(p).Where(c => c.Slot).Select(c => c.SkillId).ToList();

        [Test]
        public void TheSlotsAreTheFightsRowInItsOrder()
        {
            var p = Mage();
            var cells = SpellbookPanel.Cells(p);
            Assert.AreEqual(Db.B.SkillSlots, cells.Count(c => c.Slot));
            CollectionAssert.AreEqual(p.CarriedSkills.Select(s => s.Id).ToList(), Row(p).Where(id => id != null).ToList());
            // The known ones at home: every known skill not carried, once.
            var home = cells.Where(c => !c.Slot).Select(c => c.SkillId).ToList();
            CollectionAssert.AreEquivalent(p.KnownSkills.Where(s => !p.IsCarried(s.Id)).Select(s => s.Id), home);
        }

        [Test]
        public void ASwapByClicksGivesTheRulesLoadout()
        {
            var p = Mage();
            var known = Known(p);
            // A full row: a click on a known skill picks it up (nothing moves yet), a click on Mend's slot puts it there.
            var held = Click(p, null, "spark_chain");
            Assert.AreEqual("spark_chain", held);
            CollectionAssert.AreEqual(new[] { "light_bolt", "mend", "frost_lance", "play_dead", "earth_bolt" }, p.Data.Loadout);
            Assert.AreEqual("Put Spark Chain here", SpellbookPanel.ActionLabel(p, held, SpellbookPanel.Cells(p)[IndexOf(p, "mend")]));
            held = Click(p, held, "mend");
            Assert.IsNull(held);
            CollectionAssert.AreEqual(new[] { "light_bolt", "spark_chain", "frost_lance", "play_dead", "earth_bolt" }, p.Data.Loadout);
            Assert.IsFalse(p.IsCarried("mend"));
            Assert.IsTrue(SpellbookPanel.Cells(p).Any(c => !c.Slot && c.SkillId == "mend"), "Mend went down to Known");
            // Reorder: a carried skill, then another slot: the two trade places, and the fight's order follows.
            held = Click(p, null, "earth_bolt");
            Assert.AreEqual("Swap with Earth Bolt", SpellbookPanel.ActionLabel(p, held, SpellbookPanel.Cells(p)[0]));
            held = ClickCell(p, held, 0);
            Assert.IsNull(held);
            CollectionAssert.AreEqual(new[] { "earth_bolt", "spark_chain", "frost_lance", "play_dead", "light_bolt" }, p.Data.Loadout);
            CollectionAssert.AreEqual(p.Data.Loadout, p.CarriedSkills.Select(s => s.Id).ToList(), "the fight's buttons in the slots' order");
            // A carried skill in hand, then a known one: they trade places (the known one takes its slot).
            held = Click(p, null, "frost_lance");
            held = Click(p, held, "meditate");
            CollectionAssert.AreEqual(new[] { "earth_bolt", "spark_chain", "meditate", "play_dead", "light_bolt" }, p.Data.Loadout);
            // The same skill twice: dropped, nothing moves.
            held = Click(p, null, "spark_chain");
            held = Click(p, held, "spark_chain");
            Assert.IsNull(held);
            Assert.AreEqual(Db.B.SkillSlots, p.Data.Loadout.Count);
            CollectionAssert.AreEqual(known, Known(p), "nothing known is lost");
            Assert.AreEqual(p.KnownSkills.Count, SpellbookPanel.Cells(p).Count(c => c.SkillId != null), "every known skill has one cell");
        }

        [Test]
        public void AFreeSlotTakesAKnownSkillAtOnce()
        {
            var p = Mage();
            Assert.IsTrue(SpellbookPanel.PutAway(p, "mend"));
            Assert.AreEqual(Db.B.SkillSlots - 1, p.CarriedSkills.Count);
            Assert.IsNull(Row(p).Last(), "the free slot is the last");
            Assert.AreEqual("Carry", SpellbookPanel.ActionLabel(p, null, SpellbookPanel.Cells(p)[IndexOf(p, "meditate")]));
            var (held, changed) = SpellbookPanel.Act(p, null, SpellbookPanel.Cells(p)[IndexOf(p, "meditate")]);
            Assert.IsNull(held);
            Assert.IsTrue(changed);
            Assert.AreEqual("meditate", Row(p).Last());
            // Full again: a known skill is picked up, not carried; an empty slot with nothing in hand does nothing.
            Assert.AreEqual("Pick up", SpellbookPanel.ActionLabel(p, null, SpellbookPanel.Cells(p)[IndexOf(p, "mend")]));
            // A carried skill moved into a free slot goes last.
            SpellbookPanel.PutAway(p, "light_bolt");
            var free = SpellbookPanel.Cells(p).FindIndex(c => c.Slot && c.SkillId == null);
            Assert.IsNull(SpellbookPanel.ActionLabel(p, null, SpellbookPanel.Cells(p)[free]));
            Assert.AreEqual(((string)null, false), SpellbookPanel.Act(p, null, SpellbookPanel.Cells(p)[free]));
            var hand = Click(p, null, "frost_lance");
            Assert.AreEqual("Move Frost Lance here", SpellbookPanel.ActionLabel(p, hand, SpellbookPanel.Cells(p)[free]));
            ClickCell(p, hand, free);
            Assert.AreEqual("frost_lance", p.Data.Loadout.Last());
            Assert.AreEqual(8, p.KnownSkills.Count);
        }

        /// <summary>The keys walk the same cells (UiKeys.GridStep over five columns) and E presses the same click.</summary>
        [Test]
        public void ASwapByKeysGivesTheSameLoadout()
        {
            var byKeys = Mage();
            var byMouse = Mage();
            int Step(Player p, int at, int dx, int dy) => UiKeys.GridStep(at, SpellbookPanel.Cells(p).Count, SpellbookPanel.Cols, dx, dy);
            // Down from the first slot: the first known skill (Staff Bolt? whatever is first at home); right once more.
            var at = Step(byKeys, -1, 1, 0);
            Assert.AreEqual(0, at, "the first arrow starts on the first slot");
            at = Step(byKeys, at, 0, 1);
            at = Step(byKeys, at, 1, 0);
            var pickedId = SpellbookPanel.Cells(byKeys)[at].SkillId;
            Assert.IsFalse(SpellbookPanel.Cells(byKeys)[at].Slot);
            var held = ClickCell(byKeys, null, at);
            Assert.AreEqual(pickedId, held);
            // Up to the slots' row (the second slot), E.
            at = Step(byKeys, at, 0, -1);
            Assert.AreEqual(1, at);
            held = ClickCell(byKeys, held, at);
            // The mouse: the same two clicks.
            var h = Click(byMouse, null, pickedId);
            ClickCell(byMouse, h, 1);
            CollectionAssert.AreEqual(byMouse.Data.Loadout, byKeys.Data.Loadout);
            Assert.AreEqual(pickedId, byKeys.Data.Loadout[1]);
        }

        [Test]
        public void TheCardsNumbersAreTheFights()
        {
            var p = Mage();
            var mend = Db.Skill("mend");
            var monster = Db.Data.Monsters.First(m => m.Tower == null);
            var b = new Battle(p, monster);
            // Hurt by more than the heal: the fight's button shows the whole heal, as the slot and the card do.
            p.Data.Hp = 1;
            var fight = BattleScreen.RestoreWord(BattleScreen.HealNow(b, mend), null);
            StringAssert.Contains(fight, SkillUi.SlotSub(p, mend));
            Assert.Contains($"heals {JsMath.Str(b.HealAmount(mend))} HP", SkillUi.CardNumbers(p, mend));
            // The probe changes nothing on the hero.
            var hp = p.Hp;
            var mp = p.Mp;
            SkillUi.Probe(p);
            Assert.AreEqual(hp, p.Hp);
            Assert.AreEqual(mp, p.Mp);
            // A status's odds on the enemy as the fight's hover writes them (perks added).
            var bolt = Db.Skill("frost_lance");
            foreach (var a in bolt.Applies ?? new List<Apply>())
            {
                var def = Db.Status(a.Status);
                var chance = def.Freeze || a.Self ? a.Chance ?? 1 : System.Math.Min(1, (a.Chance ?? 1) + p.ApplyBonus(def.Id));
                Assert.Contains($"{def.Name}{(a.Self ? " on you" : "")}{(chance < 1 ? $" {JsMath.Round(chance * 100)}%" : "")}", SkillUi.CardNumbers(p, bolt));
            }
            // The weapon match, as the fight's button counts it.
            foreach (var s in p.KnownSkills)
            {
                Assert.AreEqual(b.Matched(s) && s.Kind == "damage", SkillUi.CardNumbers(p, s).Any(l => l.EndsWith("with your weapon")), s.Id);
                Assert.AreEqual(b.Matched(s), SkillUi.SlotSub(p, s).EndsWith($" · +{JsMath.Round(Db.B.Books.Match * 100)}%"), s.Id + " on its slot");
            }
            // The slot's color is the fight button's.
            foreach (var s in p.KnownSkills) Assert.AreEqual(SkillUi.FightColor(s, p), SkillUi.FightColor(s, b.Player));
        }

        [Test]
        public void AHeroWithTwoSkillsHasFreeSlotsAndNothingAtHome()
        {
            var p = Player.CreateNew("Two", "warrior");
            p.Data.Learned = new List<string> { "second_wind" };
            p.Data.Loadout = p.DefaultLoadout();
            var cells = SpellbookPanel.Cells(p);
            Assert.AreEqual(2, cells.Count(c => c.Slot && c.SkillId != null));
            Assert.AreEqual(Db.B.SkillSlots - 2, cells.Count(c => c.Slot && c.SkillId == null));
            Assert.AreEqual(0, cells.Count(c => !c.Slot));
        }

        /// <summary>
        /// A level skill's hint line (HintLines): its state line starts with a capital on every system locale (a Turkish
        /// one made "its" into a dotted "İts"), and a source that is only the "Level N: " head gives no second line, no throw.
        /// </summary>
        [Test]
        public void HintLinesSameOnEveryLocaleAndNeverThrow()
        {
            var skill = Db.Skill(Player.CreateNew("Hint", "warrior").ClassDef.Skills.First(s => s.Level > 1).SkillId);
            Books.Entry Entry(string src) => new Books.Entry { Skill = skill, Group = "level", Level = 3, Sources = new List<string> { src } };
            var was = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("tr-TR");
                var lines = SpellbookPanel.HintLines(Entry("Level 3: its book is in your bag"));
                Assert.AreEqual(2, lines.Count);
                Assert.AreEqual("· Its book is in your bag", lines[1]);
                List<string> bare = null;
                Assert.DoesNotThrow(() => bare = SpellbookPanel.HintLines(Entry("Level 3: ")), "a source that is only the head");
                Assert.AreEqual(1, bare.Count);
                Assert.AreEqual(1, SpellbookPanel.HintLines(Entry("Level 4: other")).Count, "another level's line is not this one's");
            }
            finally
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = was;
            }
        }
    }
}
