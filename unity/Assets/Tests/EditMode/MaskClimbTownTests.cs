using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The town (Rules/ClimbTown.cs, MaskClimb.Town.cs): what lights a place, what each lit one shows next, and what the
    // printer, the fortune teller and the bell do in a climb.
    public class MaskClimbTownTests
    {
        static ClimbSetup Run(System.Action<ClimbSetup> with = null)
        {
            var s = new ClimbSetup { Tier = 1, Worn = new[] { Bow, Fire, Dead }, Run = true };
            with?.Invoke(s);
            return s;
        }

        static MaskClimb Lose(MaskClimb c) { for (int i = 0; i < 400 && c.State != Phase.Lost; i++) { c.StartNow(); if (c.State == Phase.Choosing) { if (c.Doors.Count > 0) c.PickDoor(0); else c.Pick(0); } c.Advance(1, false); } return c; }

        // Plays on whole masks, first piece each time, until the cards are up.
        static void ToCards(MaskClimb c)
        {
            for (int i = 0; i < 60000 && c.State != Phase.Choosing && c.State != Phase.Won; i++)
            {
                foreach (int k in c.Worn) c.Masks[k] = c.Full(k);
                c.StartNow();
                if (c.Row.Count > 0 && i % 4 == 0) c.Play(0);
                c.Advance(.05f, false);
                c.Events.Clear();
            }
            Assert.AreEqual(Phase.Choosing, c.State);
        }

        [Test]
        public void EveryPlaceCanBeReachedFromTheFirstThreeHouses()
        {
            var p = new ClimbProgress { Ink = 99999 };
            Assert.AreEqual(3, p.LitCount);
            Assert.IsTrue(p.Seen(ClimbTown.Clock), "the first thing to light is in sight");
            Assert.IsTrue(p.Seen(Thorn), "so is the first boss's mask");
            Assert.AreEqual(5, Enumerable.Range(0, ClimbTown.Places).Count(p.Seen), "the rest is dark");
            for (int round = 0; round < ClimbTown.Places; round++)
                for (int i = 0; i < ClimbTown.Places; i++)
                {
                    if (p.Lit(i) || !p.Seen(i)) continue;
                    if (ClimbTown.IsMask(i) && !ClimbGrowth.ForSale(i)) p.Owned.Add(i); // a boss gave it
                    else Assert.IsTrue(ClimbTown.IsMask(i) ? p.BuyMask(i) : ClimbTown.ThingOf(i) >= 0 ? p.HeroStep(ClimbTown.ThingOf(i)) : p.LightPlace(i), "place " + i);
                }
            Assert.AreEqual(ClimbTown.Places, p.LitCount);
        }

        [Test]
        public void ADarkPlaceIsNotForSaleUntilANeighbourIsLit()
        {
            var p = new ClimbProgress { Ink = 500 };
            Assert.AreEqual(0, p.PlacePrice(ClimbTown.Printer));
            Assert.IsFalse(p.LightPlace(ClimbTown.Printer));
            Assert.IsFalse(p.BuyMask(Stone));
            Assert.IsFalse(p.HeroStep(ClimbGrowth.Mending));
            Assert.AreEqual(500, p.Ink);
            Assert.IsTrue(p.HeroStep(ClimbGrowth.Slow));
            foreach (int i in new[] { Stone, Fang, ClimbTown.Mender, ClimbTown.Well }) Assert.IsTrue(p.Seen(i), "place " + i);
            Assert.IsFalse(p.Seen(ClimbTown.Printer));
            Assert.IsTrue(p.HeroStep(ClimbTown.ThingOf(ClimbTown.Well)));
            Assert.AreEqual(ClimbTown.PriceOf(ClimbTown.Printer), p.PlacePrice(ClimbTown.Printer));
            int before = p.Ink;
            Assert.IsTrue(p.LightPlace(ClimbTown.Printer));
            Assert.IsFalse(p.LightPlace(ClimbTown.Printer), "once");
            Assert.AreEqual(ClimbTown.FirstPlates.Length, p.PlateCount, "it comes with a few plates");
            foreach (var card in ClimbTown.FirstPlates) Assert.IsTrue(p.PickPrint((int)card) && p.Found(card));
            Assert.AreEqual(before - ClimbTown.PriceOf(ClimbTown.Printer), p.Ink);
        }

        [Test]
        public void AnOldSaveOpensWithWhatItOwnsLitAndNothingPicked()
        {
            // Kept before the town: no Town, Plates, Print, Toll or Far in the file.
            var p = JsonUtility.FromJson<ClimbProgress>("{\"Open\":3,\"Owned\":[0,1,2,3,4,5,7],\"Wins\":[0,0,0],\"Ink\":211,\"Hero\":[1,0,0,0]}");
            Assert.AreEqual(8, p.LitCount);
            foreach (int k in p.Owned) Assert.IsTrue(p.Lit(k));
            Assert.IsTrue(p.Lit(ClimbTown.Clock));
            Assert.AreEqual(-1, p.PrintNow);
            Assert.AreEqual(-1, p.TollNow);
            var s = p.Setup(1, new[] { 0, 1, 2 });
            Assert.AreEqual((-1, 0, -1), (s.Print, s.Redeals, s.Toll));
        }

        [Test]
        public void ALostRunLeavesItsCardsAsPlatesAndItsFloorsAsLamps()
        {
            var p = new ClimbProgress();
            var c = new MaskClimb(5, Run(s => s.Kept = new ClimbKept { Cards = Rank(RowCard.LongPieces) }));
            ToCards(c);
            p.Finish(Lose(c));
            Assert.IsTrue(p.HasPlate(RowCard.LongPieces));
            Assert.GreaterOrEqual(p.PlateCount, 1);
            Assert.AreEqual(1, p.Far[0], "one floor cleared");
            // A shorter climb after it takes no lamp away.
            p.Finish(Lose(new MaskClimb(6, Run())));
            Assert.AreEqual(1, p.Far[0]);
        }

        [Test]
        public void TheFarthestRunIsCountedInFloorsOfTheTwelve()
        {
            var p = new ClimbProgress();
            Assert.AreEqual(0, p.Farthest(), "no run yet: no mark on the line");
            p.Far = new[] { 3, 0, 0 };
            Assert.AreEqual(3, p.Farthest());
            p.Far = new[] { 4, 0, 0 };
            Assert.AreEqual(4, p.Farthest(), "the first boss fell, climb 2 not a floor in");
            p.Far = new[] { 4, 1, 0 };
            Assert.AreEqual(5, p.Farthest());
            p.Far = new[] { 4, 4, 4 };
            Assert.AreEqual(12, p.Farthest());
            p.Far = null;
            Assert.AreEqual(0, p.Farthest(), "a file from before it");
        }

        static int[] Rank(RowCard card) { var r = new int[RowCards.Count]; r[(int)card] = 1; return r; }

        [Test]
        public void ThePrintedCardIsThereFromTheFirstFloorOfARunOnly()
        {
            var p = new ClimbProgress { Plates = 1 << (int)RowCard.LongPieces };
            Assert.IsFalse(p.PickPrint((int)RowCard.LongPieces), "no printer yet");
            p.Town.Add(ClimbTown.Printer);
            Assert.IsFalse(p.PickPrint((int)RowCard.Gold), "never carried");
            Assert.IsTrue(p.PickPrint((int)RowCard.LongPieces));
            var s = p.Setup(1, new[] { 0, 1, 2 });
            s.Run = true;
            var c = new MaskClimb(3, s);
            Assert.AreEqual(1, c.RankOf(RowCard.LongPieces));
            Assert.AreEqual((int)RowCard.LongPieces, c.Printed);
            // The next climb of the run carries it like any card, not a second one.
            s.Kept = new ClimbKept { Acts = 1, Cards = Rank(RowCard.LongPieces) };
            Assert.AreEqual(1, new MaskClimb(4, s).RankOf(RowCard.LongPieces));
            Assert.IsTrue(p.PickPrint(-1));
            Assert.AreEqual(-1, p.Setup(1, new[] { 0, 1, 2 }).Print);
            // The first climb's lessons have none of the town.
            var lesson = new MaskClimb(3, Run(x => { x.Lessons = true; x.Print = (int)RowCard.LongPieces; x.Redeals = 1; x.Toll = 0; }));
            Assert.AreEqual((0, 0, -1), (lesson.CardsTaken, lesson.Redeals, lesson.Toll));
        }

        [Test]
        public void TheFortuneTellerDealsOtherCardsOnce()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var c = new MaskClimb(seed, Run(s => s.Redeals = 1));
                Assert.IsFalse(c.CanRedeal, "nothing dealt yet");
                ToCards(c);
                Assert.IsTrue(c.CanRedeal);
                var was = c.Offer.ToArray();
                Assert.IsTrue(c.Redeal());
                Assert.AreEqual(was.Length, c.Offer.Count);
                Assert.IsTrue(c.Offer.Any(o => !was.Any(w => w.Kind == o.Kind && w.IsRow == o.IsRow && w.Line == o.Line && (!o.IsRow || w.Row == o.Row))), "seed " + seed);
                Assert.IsFalse(c.CanRedeal, "once a climb");
                Assert.IsFalse(c.Redeal());
                Assert.IsTrue(c.Pick(0));
            }
            var none = new MaskClimb(1, Run());
            ToCards(none);
            Assert.IsFalse(none.CanRedeal, "only with the fortune teller");
        }

        [Test]
        public void ABellCurseLiesOnTheRowAndPaysForIt()
        {
            for (int curse = 0; curse < ClimbTown.Tolls; curse++)
            {
                var c = new MaskClimb(2, Run(s => s.Toll = curse));
                Assert.IsTrue(c.Under((ClimbCurse)curse));
                Assert.Greater(ClimbTown.TollPay(curse), 1);
                Lose(c);
                Assert.AreEqual((int)System.Math.Round(ClimbGrowth.Pay(1, 1, c.WavesCleared, c.TwistsCleared, false, false) * ClimbTown.TollPay(curse)) + c.FoundInk, c.Pays(false, false));
                Assert.AreEqual(curse, c.Setup.Toll);
                // A depth that has the curse anyway pays nothing more for it.
                Assert.AreEqual(-1, new MaskClimb(2, Run(s => { s.Toll = curse; s.Depth = CurseDepth((ClimbCurse)curse); })).Toll);
            }
            Assert.AreEqual(1, ClimbTown.TollPay(-1));
            var p = new ClimbProgress();
            Assert.IsFalse(p.PickToll(0), "no bell yet");
            p.Town.Add(ClimbTown.Bell);
            Assert.IsTrue(p.PickToll(1));
            Assert.AreEqual(1, p.Setup(1, new[] { 0, 1, 2 }).Toll);
        }

        [Test]
        public void TheTownIsKeptInTheFile()
        {
            string path = Path.Combine(Path.GetTempPath(), "climb-town-test-" + System.Guid.NewGuid() + ".json");
            try
            {
                ClimbStore.Use(path);
                var p = ClimbStore.Progress;
                p.Ink = 500;
                p.Plates = 1 << (int)RowCard.Gold;
                Assert.IsTrue(ClimbStore.HeroStep(ClimbGrowth.Slow));
                Assert.IsTrue(ClimbStore.HeroStep(ClimbTown.ThingOf(ClimbTown.Well)));
                Assert.IsTrue(ClimbStore.LightPlace(ClimbTown.Printer));
                Assert.IsTrue(ClimbStore.PickPrint((int)RowCard.Gold));
                ClimbStore.Use(path);
                p = ClimbStore.Progress;
                CollectionAssert.AreEqual(new List<int> { ClimbTown.Printer }, p.Town);
                Assert.AreEqual((int)RowCard.Gold, p.PrintNow);
                Assert.IsTrue(p.Lit(ClimbTown.Well));
            }
            finally
            {
                ClimbStore.Use(null);
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
