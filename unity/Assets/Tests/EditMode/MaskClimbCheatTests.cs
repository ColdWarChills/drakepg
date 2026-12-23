using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The designer's cheats (Rules/MaskClimb.Cheats.cs, Game/Screens/ClimbStoreCheats.cs): a start at any floor, no damage,
    // and his progress file, which a cheated climb never touches and "My save back" puts back byte for byte.
    public class MaskClimbCheatTests
    {
        string folder, file;

        [SetUp]
        public void OwnFile()
        {
            NewFight.On();
            folder = Path.Combine(Path.GetTempPath(), "climb-cheats-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            file = Path.Combine(folder, "progress.json");
            ClimbStore.Use(file);
        }

        [TearDown]
        public void RealFileAgain()
        {
            NewFight.Off();
            ClimbStore.Fight = null;
            ClimbStore.Use(null);
            Directory.Delete(folder, true);
        }

        static ClimbSetup First() => new ClimbProgress().Setup(1, new[] { Storm, Dead, Bow });
        static MaskClimb At(int tier, int floor, bool everything = false, int seed = 7) => MaskClimb.CheatStart(First(), tier, floor, everything, seed);

        static void Step(MaskClimb c, float seconds = .1f) { c.StartNow(); c.Advance(seconds, false); c.Events.Clear(); }

        [Test]
        public void TheFirstPlayIsTheFightUntilAClimbHasEnded()
        {
            Assert.IsTrue(ClimbStore.NeverClimbed, "a new file");
            var c = new MaskClimb(3, ClimbStore.NewRun(ClimbStore.LastSetup.Worn, 1));
            Assert.IsTrue(c.Lesson, "and it is the gentle one");
            ClimbStore.Progress.Earned = 1;
            Assert.IsFalse(ClimbStore.NeverClimbed, "paid once: the city");
        }

        [Test]
        public void EveryPlaceStartsAtItsFloorWithWholeMasks([Values(1, 2, 3)] int tier, [Values(1, 2, 3, 4)] int floor, [Values] bool everything)
        {
            for (int seed = 0; seed < 12; seed++)
            {
                var c = At(tier, floor, everything, seed);
                Assert.AreEqual(tier, c.Tier);
                Assert.AreEqual(floor, c.Floor);
                Assert.AreEqual(1, c.Depth);
                Assert.AreEqual(tier - 1, c.ActsDone);
                Assert.IsTrue(c.State == Phase.Fighting || c.State == Phase.Waiting, c.State.ToString());
                Assert.AreEqual(c.FullHealth, c.Health);
                CollectionAssert.AreEqual(new[] { Storm, Dead, Bow }, c.Worn);
                Assert.IsTrue(c.Cheated);
                Assert.IsEmpty(c.FloorsDone, "nobody played the floors before it");
                int found = c.CardsTaken + c.Worn.Sum(k => c.Levels[k] - 1);
                if (everything)
                {
                    foreach (int k in c.Worn) Assert.AreEqual(MaxLevel, c.Levels[k]);
                    for (int i = 0; i < RowCards.Count; i++) Assert.AreEqual(RowCards.RanksOf((RowCard)i), c.RankOf((RowCard)i));
                }
                else if (tier == 1 && floor == 1) Assert.AreEqual(0, found);
                Step(c, 1);
                Assert.Greater(c.Pack.Count, 0);
            }
        }

        [Test]
        public void ALaterStartHasFoundWhatTheDealsGive()
        {
            var c = At(3, 4);
            Assert.GreaterOrEqual(c.CardsTaken + c.Worn.Sum(k => c.Levels[k] - 1 + (c.HasLine(k) ? 1 : 0)), 6, "seven choices came before it, one of them the fusion");
            Assert.IsTrue(c.Fused.A >= 0);
        }

        [Test]
        public void NoDamageCostsNothing()
        {
            var hit = At(3, 3);
            for (int i = 0; i < 2000 && hit.State == Phase.Fighting; i++) Step(hit);
            Assert.AreEqual(Phase.Lost, hit.State, "left alone it is lost");
            var c = At(3, 3);
            c.NoDamage = true;
            for (int i = 0; i < 2000; i++) Step(c);
            Assert.AreEqual(Phase.Fighting, c.State);
            Assert.AreEqual(c.FullHealth, c.Health);
            Assert.Greater(c.SwingsLanded + c.Bumps, 10, "it was struck all the while");
        }

        [Test]
        public void AHardChargeCostsAThirdOfAMaskInEveryClimbAndTheClimbStillCounts([Values(2, 3)] int tier)
        {
            var c = new MaskClimb(11, new ClimbSetup { Tier = tier, Worn = new[] { Bow, Fire, Dead }, Run = true });
            Foe rush = null;
            for (int i = 0; i < 4000 && rush == null; i++)
            {
                c.StartNow();
                foreach (int k in c.Worn) c.Masks[k] = c.Full(k);
                c.Advance(.02f, false);
                c.Events.Clear();
                rush = c.Pack.Find(e => e.Hp > 0 && e.Rushing && e.Winding > 0 && e.Target >= 0 && !e.Boss);
            }
            Assert.IsNotNull(rush, "a charge comes");
            int soft = c.BlowOf(rush);
            try
            {
                HardCharges = true;
                int hard = c.BlowOf(rush);
                Assert.LessOrEqual(soft, 8);
                Assert.That(hard, Is.InRange(MaskFull / 5, MaskFull * 2 / 3), "the red on the bar, before it lands");
                Assert.IsFalse(c.Cheated);
            }
            finally { HardCharges = false; }
            Assert.AreEqual(soft, c.BlowOf(rush), "off again: as it ships");
        }

        [Test]
        public void ClearingAFloorWinsItTheNormalWay()
        {
            var c = At(2, 3);
            Assert.IsTrue(c.CheatClearFloor());
            Step(c);
            Assert.AreEqual(Phase.Choosing, c.State);
            Assert.AreEqual(3, c.Offer.Count);
            var boss = At(2, 4);
            boss.CheatClearFloor();
            for (int i = 0; i < 20 && boss.State == Phase.Fighting; i++) Step(boss);
            Assert.AreEqual(Phase.Won, boss.State);
            Assert.IsTrue(boss.DealSpoils());
        }

        [Test]
        public void ABigBlockAndALoss()
        {
            var c = At(1, 3);
            Assert.IsTrue(c.CheatBigBlock());
            Assert.GreaterOrEqual(c.BigSlot, 0);
            Assert.IsFalse(c.CheatBigBlock(), "one at a time");
            Assert.IsTrue(c.Play(c.BigSlot));
            c.NoDamage = true;
            Assert.IsTrue(c.CheatLose());
            Step(c);
            Assert.AreEqual(Phase.Lost, c.State);
            Assert.AreEqual(3, c.Breaks.Count);
        }

        [Test]
        public void ACheatedClimbPaysAndKeepsNothing()
        {
            ClimbStore.Progress.Ink = 40;
            ClimbStore.Remember(ClimbStore.LastSetup);
            var was = File.ReadAllBytes(file);
            var won = At(1, 4);
            ClimbStore.Fight = won;
            won.CheatClearFloor();
            for (int i = 0; i < 20 && won.State == Phase.Fighting; i++) Step(won);
            ClimbStore.Learn(ClimbLesson.Chain);
            Assert.IsTrue(ClimbStore.Learned(ClimbLesson.Chain), "its cue does not come again in this fight");
            ClimbStore.SaveLearned();
            ClimbStore.KeepDeeds(won);
            var reward = ClimbStore.Finish(won);
            Assert.IsTrue(reward.Won);
            Assert.AreEqual(0, reward.Ink);
            Assert.AreEqual(-1, reward.Mask);
            won.DealSpoils();
            while (won.SpoilsUp) won.TakeSpoil(Enumerable.Range(0, won.Offer.Count).First(i => !won.Offer[i].Taken));
            var next = won.After();
            ClimbStore.KeepRun(next);
            var second = new MaskClimb(5, next);
            Assert.IsTrue(second.Cheated, "nor does the climb after it count");
            ClimbStore.Fight = second;
            second.CheatLose();
            Step(second);
            ClimbStore.Finish(second);
            Assert.AreEqual(0, ClimbStore.LossInk(second));
            var given = At(2, 3);
            ClimbStore.GiveUp(given);
            ClimbStore.Fight = null;
            CollectionAssert.AreEqual(was, File.ReadAllBytes(file));
            Assert.AreEqual(40, ClimbStore.Progress.Ink);
            Assert.IsFalse(ClimbStore.RunGoesOn);
            Assert.IsFalse(ClimbStore.Learned(ClimbLesson.Chain));
            StringAssert.Contains("\"cheat\":true", PlayLog.ClimbStartLine(second, 1));
            StringAssert.Contains("\"cheat\":true", PlayLog.ClimbEndLine(second, "lost", 0, 1));
            StringAssert.Contains("\"cheat\":false", PlayLog.ClimbStartLine(new MaskClimb(1, First()), 1));
        }

        [Test]
        public void HisSaveComesBackByteForByte()
        {
            ClimbStore.Progress.Ink = 123;
            ClimbStore.Remember(ClimbStore.LastSetup);
            // Not as the game would write it: the bytes come back, not only what they say.
            File.AppendAllText(file, "\n   \n");
            var was = File.ReadAllBytes(file);
            ClimbStore.Use(file);
            Assert.IsFalse(ClimbStore.CanPutBack);
            Assert.IsTrue(ClimbStore.CheatInk(500));
            Assert.AreEqual(623, ClimbStore.Progress.Ink);
            Assert.IsTrue(ClimbStore.CheatOpenAll());
            Assert.IsTrue(ClimbStore.CheatOpenDepths());
            for (int t = 1; t <= 3; t++) Assert.AreEqual(ClimbGrowth.MaxDepth, ClimbStore.Progress.MaxDepth(t));
            Assert.IsTrue(ClimbStore.CheatNewPlayer());
            Assert.IsFalse(File.Exists(file));
            Assert.AreEqual(0, ClimbStore.Progress.Ink);
            CollectionAssert.AreEqual(was, File.ReadAllBytes(ClimbStore.BeforeCheats), "later cheats never write over it");
            Assert.IsTrue(ClimbStore.PutBack());
            CollectionAssert.AreEqual(was, File.ReadAllBytes(file));
            Assert.AreEqual(123, ClimbStore.Progress.Ink);
            Assert.IsFalse(ClimbStore.CanPutBack);
            // And once more, from the start.
            ClimbStore.CheatInk(500);
            ClimbStore.PutBack();
            CollectionAssert.AreEqual(was, File.ReadAllBytes(file));
        }

        [Test]
        public void ACopyFromAnotherSessionIsNeverWrittenOver()
        {
            var real = System.Text.Encoding.UTF8.GetBytes("his real progress");
            File.WriteAllBytes(ClimbStore.BeforeCheats, real);
            ClimbStore.Remember(ClimbStore.LastSetup);
            Assert.IsTrue(ClimbStore.CheatInk(500));
            CollectionAssert.AreEqual(real, File.ReadAllBytes(ClimbStore.BeforeCheats));
            Assert.AreEqual(2, Directory.GetFiles(folder, "*before-cheats*").Length, "this session's own copy lies beside it");
        }

        [Test]
        public void NoFileAtAllComesBackAsNone()
        {
            Assert.IsTrue(ClimbStore.CheatInk(500));
            Assert.IsTrue(File.Exists(file));
            Assert.IsTrue(ClimbStore.PutBack());
            Assert.IsFalse(File.Exists(file));
        }

        [Test]
        public void WhenTheCopyFailsTheCheatDoesNothing()
        {
            ClimbStore.Progress.Ink = 9;
            ClimbStore.Remember(ClimbStore.LastSetup);
            var was = File.ReadAllBytes(file);
            // A folder in the copy's way.
            Directory.CreateDirectory(ClimbStore.BeforeCheats + ".part");
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            Assert.IsFalse(ClimbStore.CheatNewPlayer());
            CollectionAssert.AreEqual(was, File.ReadAllBytes(file));
            Assert.AreEqual(9, ClimbStore.Progress.Ink);
        }
    }
}
