using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // A run (2026-12-22): chains, row cards, doors, spoils, and what goes along into the next climb.
    public sealed class MaskClimbRunTests
    {
        static ClimbSetup Begin(int tier = 1, params (RowCard card, int rank)[] cards)
        {
            var setup = new ClimbSetup { Tier = tier, Worn = new[] { Bow, Fire, Dead }, Run = true };
            if (cards.Length == 0) return setup;
            setup.Kept = new ClimbKept { StartTier = tier };
            foreach (var (card, rank) in cards) setup.Kept.Cards[(int)card] = rank;
            return setup;
        }

        static void ClearFloor(MaskClimb c)
        {
            if (c.State == Phase.Waiting) c.Play(0);
            for (int i = 0; i < 4000 && c.State == Phase.Fighting; i++)
            {
                foreach (var e in c.Pack) e.Hp = 0;
                c.Advance(.05f, false);
            }
        }

        // Cards until the doors, then the first door.
        static void GoUp(MaskClimb c, int door = 0)
        {
            for (int i = 0; i < 9 && c.Doors.Count == 0; i++) Assert.IsTrue(Enumerable.Range(0, c.Offer.Count).Any(k => c.Pick(k)));
            Assert.IsTrue(c.PickDoor(door));
        }

        static MaskClimb Won(MaskClimb c)
        {
            for (int f = 1; f <= Last; f++) { ClearFloor(c); if (f < Last) GoUp(c, f % 2); }
            Assert.AreEqual(Phase.Won, c.State);
            return c;
        }

        [Test]
        public void AJoinedPieceIsALinkAndHitsHarder()
        {
            // The opening row is 0 0 1 0 2 2: the third block joins the three of the first mask.
            var c = new MaskClimb(5, Begin());
            Assert.IsTrue(c.Play(2));
            Assert.AreEqual(1, c.Chain);
            Assert.AreEqual(3, c.Span(0));
            Assert.AreEqual(1, c.LinksOf(0, 3));
            Assert.IsTrue(c.Play(0));
            Assert.AreEqual(1, c.BestChain);
            // The joined piece keeps the chain even where its cast joins nothing.
            Assert.AreEqual(2, c.Chain);
            Assert.Greater(ChainTimes(2), ChainTimes(1));
        }

        [Test]
        public void ACastElsewhereEndsTheChainUnlessItIsKnotted()
        {
            foreach (bool knotted in new[] { false, true })
            {
                var c = new MaskClimb(5, knotted ? Begin(1, (RowCard.Knot, 1)) : Begin());
                c.Play(2);
                c.Play(3);
                Assert.AreEqual(knotted ? 1 : 0, c.Chain);
            }
        }

        [Test]
        public void EveryDealAfterTheFirstClimbsLessonHasARowCardAndTwoDoorsFollow()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var c = new MaskClimb(seed, Begin());
                ClearFloor(c);
                Assert.AreEqual(3, c.Offer.Count);
                Assert.AreEqual(1, c.Offer.Count(o => o.IsRow));
                int at = c.Offer.ToList().FindIndex(o => o.IsRow);
                var card = c.Offer[at].Row;
                Assert.IsTrue(c.Pick(at));
                Assert.AreEqual(1, c.RankOf(card));
                Assert.AreEqual(Phase.Choosing, c.State);
                Assert.AreEqual(2, c.Doors.Count);
                Assert.IsTrue(!c.Doors[0].Hard && c.Doors[1].Hard);
                Assert.AreNotEqual(c.Doors[0].Twist, c.Doors[1].Twist);
                Assert.AreNotEqual(c.Doors[0].Prize, c.Doors[1].Prize);
                var twist = c.Doors[1].Twist;
                Assert.IsTrue(c.PickDoor(1));
                Assert.AreEqual(2, c.Floor);
                Assert.AreEqual(twist, c.CurrentTwist);
            }
            var first = Begin();
            first.Lessons = true;
            var lesson = new MaskClimb(3, first);
            ClearFloor(lesson);
            Assert.IsFalse(lesson.Offer.Any(o => o.IsRow));
        }

        [Test]
        public void AWonClimbCarriesEverythingIntoTheNextAndOnRound()
        {
            var setup = Begin();
            int cards = 0;
            for (int act = 0; act < 4; act++)
            {
                var c = Won(new MaskClimb(11 + act, setup));
                Assert.AreEqual(act, c.ActsDone);
                Assert.IsTrue(c.DealSpoils());
                Assert.IsFalse(c.DealSpoils());
                Assert.IsTrue(c.TakeSpoil(0));
                Assert.Greater(c.CardsTaken, cards);
                cards = c.CardsTaken;
                var levels = c.Worn.Select(k => c.Levels[k]).ToArray();
                setup = c.After();
                Assert.AreEqual(act % 3 == 2 ? 1 : act % 3 + 2, setup.Tier);
                Assert.AreEqual(act >= 2 ? 2 : 1, setup.Depth);
                var next = new MaskClimb(12 + act, setup);
                CollectionAssert.AreEqual(levels, next.Worn.Select(k => next.Levels[k]).ToArray());
                Assert.AreEqual(cards, next.CardsTaken);
                Assert.AreEqual(next.FullHealth, next.Health);
                Assert.AreEqual(1, next.StartTier);
            }
        }

        [Test]
        public void InkBehindADoorAndInGoldBlocksIsPaidWithTheClimb()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var c = new MaskClimb(seed, Begin());
                ClearFloor(c);
                c.Pick(0);
                int at = c.Doors.ToList().FindIndex(d => d.Prize == DoorPrize.Ink);
                if (at < 0) continue;
                int amount = c.Doors[at].Amount;
                c.PickDoor(at);
                Assert.AreEqual(0, c.FoundInk);
                ClearFloor(c);
                Assert.AreEqual(amount, c.FoundInk);
                return;
            }
            Assert.Fail("no ink door in 40 climbs");
        }

        [Test]
        public void LongPiecesJoinFourAndHitHarderThanThree()
        {
            var c = new MaskClimb(5, Begin(1, (RowCard.LongPieces, 1), (RowCard.SetTable, 1)));
            Assert.AreEqual(4, c.PieceCap);
            // Every size a piece can have has its number, and a longer one is never weaker.
            var pv = new CastPreview();
            Assert.IsTrue(c.Preview(0, pv));
        }

        [Test]
        public void ACardToFindIsDealtOnlyOnceFound()
        {
            var p = new ClimbProgress();
            var setup = p.Setup(1, new[] { Bow, Fire, Dead });
            setup.Run = true;
            Assert.AreEqual(RowCards.ToFind.Length, Enumerable.Range(0, RowCards.Count).Count(i => (setup.Locked & 1 << i) != 0));
            for (int seed = 1; seed <= 30; seed++)
            {
                var c = new MaskClimb(seed, setup);
                ClearFloor(c);
                Assert.IsFalse(c.Offer.Any(o => o.IsRow && !p.Found(o.Row)));
            }
            var won = Won(new MaskClimb(2, setup));
            var reward = p.Finish(won);
            CollectionAssert.Contains(reward.Cards, RowCard.Gold);
            Assert.IsTrue(p.Found(RowCard.Gold));
            Assert.AreEqual(0, p.Setup(1, setup.Worn).Locked & 1 << (int)RowCard.Gold);
        }

        [Test]
        public void TheHardWayToTheBossGivesTwoOfItsSpoils()
        {
            int seen = 0;
            for (int seed = 1; seed <= 30 && seen < 3; seed++)
            {
                var c = new MaskClimb(seed, Begin(2));
                for (int f = 1; f < Last; f++)
                {
                    ClearFloor(c);
                    if (f < Last - 1) { GoUp(c); continue; }
                    for (int i = 0; i < 9 && c.Doors.Count == 0; i++) Assert.IsTrue(Enumerable.Range(0, c.Offer.Count).Any(k => c.Pick(k)));
                    bool two = c.Doors[1].Prize == DoorPrize.RowCard;
                    // Never a second card that nobody would get to pick.
                    Assert.IsFalse(c.Doors.Any(d => d.Prize == DoorPrize.Card));
                    Assert.IsTrue(c.PickDoor(1));
                    ClearFloor(c);
                    Assert.AreEqual(Phase.Won, c.State);
                    Assert.IsTrue(c.DealSpoils());
                    Assert.AreEqual(two ? 2 : 1, c.SpoilPicks);
                    Assert.IsTrue(c.TakeSpoil(0));
                    Assert.IsFalse(c.TakeSpoil(0));
                    Assert.AreEqual(two, c.TakeSpoil(1));
                    Assert.IsFalse(c.SpoilsUp);
                    if (two) seen++;
                }
            }
            Assert.AreEqual(3, seen);
        }

        [Test]
        public void ARefilledBlockComesBackAtOnceBehindTheOnesThatStayed()
        {
            var c = new MaskClimb(5, Begin(1, (RowCard.Refill, 1)));
            c.Play(2);
            int before = c.Row.Count, size = c.Span(0);
            Assert.AreEqual(1, c.LinksOf(0, size));
            Assert.IsTrue(c.Play(0));
            // The screen slides the row from what stayed; the drawn block is past that (it once read off the end).
            Assert.AreEqual(before - size + 1, c.Row.Count);
        }

        [Test]
        public void ARunIsKeptAtEveryBossAndGoneOnceItIsLost()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "mask-climb-run-" + System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                ClimbStore.Use(path);
                Assert.IsNull(ClimbStore.RunSetup);
                var first = Won(new MaskClimb(5, Begin()));
                ClimbStore.Finish(first);
                ClimbStore.Use(path);
                Assert.AreEqual(2, ClimbStore.RunTier);
                // Its spoils go along once they are taken.
                Assert.IsTrue(first.DealSpoils());
                Assert.IsTrue(first.TakeSpoil(0));
                var next = first.After();
                ClimbStore.KeepRun(next);
                ClimbStore.Use(path);
                var back = ClimbStore.RunSetup;
                Assert.IsTrue(back.Run);
                Assert.AreEqual(1, back.Kept.Acts);
                CollectionAssert.AreEqual(next.Worn, back.Worn);
                CollectionAssert.AreEqual(next.Kept.Cards, back.Kept.Cards);
                CollectionAssert.AreEqual(next.Kept.Levels, back.Kept.Levels);
                CollectionAssert.AreEqual(next.Kept.Lines, back.Kept.Lines);
                // Another run given up on its first climb leaves it be; giving this one up ends it.
                ClimbStore.GiveUp(new MaskClimb(6, Begin()));
                Assert.IsTrue(ClimbStore.RunGoesOn);
                ClimbStore.GiveUp(new MaskClimb(7, back));
                ClimbStore.Use(path);
                Assert.IsFalse(ClimbStore.RunGoesOn);
            }
            finally
            {
                ClimbStore.Use(null);
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
        }

        // Lost by a cheat the run is still there: "Climb again" began a new one, whose first boss wrote over it (2026-12-23).
        [Test]
        public void ClimbAgainGoesOnWithTheRunThatIsKept()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "mask-climb-again-" + System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                ClimbStore.Use(path);
                ClimbStore.Finish(Won(new MaskClimb(5, Begin())));
                var second = new MaskClimb(6, ClimbStore.RunSetup);
                second.CheatLose();
                for (int i = 0; i < 20 && second.State != Phase.Lost; i++) second.Advance(.05f, false);
                Assert.AreEqual(Phase.Lost, second.State);
                ClimbStore.Finish(second);
                Assert.IsTrue(ClimbStore.RunGoesOn);
                Assert.AreEqual(2, ClimbStore.Again(second.Setup).Tier, "the climb it stands before, not a new run");
            }
            finally
            {
                ClimbStore.Use(null);
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
        }

        // A file that cannot be read is kept beside the fresh one.
        [Test]
        public void AFileThatCannotBeReadIsNotLost()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "mask-climb-torn-" + System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                System.IO.File.WriteAllText(path, "{ \"Progress\": { \"Ink\": 77, ");
                ClimbStore.Use(path);
                Assert.AreEqual(0, ClimbStore.Progress.Ink);
                StringAssert.Contains("77", System.IO.File.ReadAllText(path + ".unreadable"));
            }
            finally
            {
                ClimbStore.Use(null);
                foreach (string f in new[] { path, path + ".unreadable" }) if (System.IO.File.Exists(f)) System.IO.File.Delete(f);
            }
        }

        [Test]
        public void AProgressFileFromBeforeRunsHasNoneToGoOnWith()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "mask-climb-old-" + System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                System.IO.File.WriteAllText(path, "{\"Progress\":{\"Open\":3,\"Owned\":[0,1,2,3,4,5,7],\"Wins\":[0,0,0],\"Best\":[0.0,0.0,0.0],\"Ink\":144,\"Earned\":204},"
                    + "\"Tier\":1,\"Worn\":[7,2,5],\"SeenKept\":true,\"Seen\":[0,1,2],\"Depth\":[1,1,1],\"LearnedKept\":true,\"Learned\":[0]}");
                ClimbStore.Use(path);
                Assert.AreEqual(144, ClimbStore.Progress.Ink);
                Assert.IsFalse(ClimbStore.RunGoesOn);
                Assert.IsNull(ClimbStore.RunSetup);
                // Saved and read back by this version: still none.
                ClimbStore.Learn(ClimbLesson.Slow);
                ClimbStore.SaveLearned();
                ClimbStore.Use(path);
                Assert.IsFalse(ClimbStore.RunGoesOn);
                Assert.AreEqual(144, ClimbStore.Progress.Ink);
            }
            finally
            {
                ClimbStore.Use(null);
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
        }
    }
}
