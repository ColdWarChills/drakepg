using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Drakepg.Tests
{
    /// <summary>The way back between two fights (RoadBack.cs; 2027-01-02, the designer on the tree's page: "I missclicked on the tree, now don't know how to get back. I mean I do, but I had to think about it"):
    /// one press leads into a page, one press leads back to where that one was made, and the button says where that is.</summary>
    public class ClimbRoadBackTests
    {
        const int Frost = 5, Stone = 6, Ram = 8;

        static RoadSpot At(RoadPlace place) => new RoadSpot(place);
        static RoadSpot His(int kind, RoadLeaf leaf = RoadLeaf.Skill) => new RoadSpot(kind, leaf);

        [Test]
        public void TheTownHasNoWayBackAndEveryOtherPageHasOne()
        {
            Assert.IsTrue(new RoadTrail(RoadPlace.Town).Home);
            Assert.IsNull(new RoadTrail(RoadPlace.Town).Words);
            foreach (var place in new[] { RoadPlace.Heroes, RoadPlace.Shop, RoadPlace.Tree, RoadPlace.Fights })
            {
                // By a word on the strip, and straight from the board after a fight.
                var trail = new RoadTrail(place);
                Assert.AreEqual("to town", trail.Words);
                Assert.IsTrue(trail.Back().Is(At(RoadPlace.Town)));
                Assert.IsTrue(trail.Home);
            }
        }

        [Test]
        public void ItLeadsToWhereThePressWasMade()
        {
            // Pressed in the street: back to the street. (It led to the page of all heroes, whom he had not seen at all.)
            var trail = new RoadTrail(RoadPlace.Town);
            trail.To(His(Ram));
            Assert.AreEqual("to town", trail.Words);
            // Pressed among all of them: back to them, and then to the town.
            trail = new RoadTrail(RoadPlace.Heroes);
            trail.To(His(Ram, RoadLeaf.Weapons));
            Assert.AreEqual("to heroes", trail.Words);
            // His weapon sends him to the shop, and from there he is back at the same leaf.
            trail.To(At(RoadPlace.Shop));
            Assert.AreEqual("to Ram", trail.Words);
            var back = trail.Back();
            Assert.AreEqual((Ram, RoadLeaf.Weapons), (back.Hero, back.Leaf));
            Assert.AreEqual("to heroes", trail.Words);
            trail.Back();
            Assert.AreEqual("to town", trail.Words);
            // "Change team" on the map: back to the map.
            trail = new RoadTrail(RoadPlace.Fights);
            trail.To(At(RoadPlace.Heroes));
            Assert.AreEqual("to map", trail.Words);
        }

        [Test]
        public void AWordOnTheStripBeginsAnew()
        {
            var trail = new RoadTrail(RoadPlace.Heroes);
            trail.To(His(Ram));
            trail.To(At(RoadPlace.Shop));
            trail.Anew(RoadPlace.Fights);
            Assert.AreEqual("to town", trail.Words);
            trail.Anew(RoadPlace.Town);
            Assert.IsTrue(trail.Home);
        }

        [Test]
        public void TheNextHeroAndAnotherLeafAreNoStepDeeper()
        {
            var trail = new RoadTrail(RoadPlace.Heroes);
            trail.To(His(Ram));
            trail.Turn(His(Frost));
            trail.Turn(His(Frost, RoadLeaf.Talents));
            Assert.AreEqual("to heroes", trail.Words);
            trail.To(At(RoadPlace.Shop));
            Assert.AreEqual("to Frost", trail.Words);
            Assert.AreEqual(RoadLeaf.Talents, trail.Back().Leaf);
            // Bought, and shown to him: the shop is not on the way any more, or he would go to and fro between the two.
            trail.To(At(RoadPlace.Shop));
            trail.To(His(Frost));
            Assert.AreEqual("to heroes", trail.Words);
        }

        [Test]
        public void OnceSomebodyIsChosenItDoesNotLeadBackToTheTree()
        {
            // By the tree in the town.
            var trail = new RoadTrail(RoadPlace.Tree);
            trail.Turn(At(RoadPlace.Heroes));
            Assert.AreEqual("to town", trail.Words);
            // From his card among all heroes: he is there again.
            trail = new RoadTrail(RoadPlace.Heroes);
            trail.To(At(RoadPlace.Tree));
            Assert.AreEqual("to heroes", trail.Words);
            trail.Turn(At(RoadPlace.Heroes));
            Assert.AreEqual("to town", trail.Words);
            // From his own page: it leads back to him.
            trail = new RoadTrail(RoadPlace.Town);
            trail.To(His(Ram));
            trail.To(At(RoadPlace.Tree));
            trail.Turn(At(RoadPlace.Heroes));
            Assert.AreEqual("to Ram", trail.Words);
        }

        [Test]
        public void HoweverHeWandersNobodyIsLedInACircle([Values(1, 2, 3)] int seed)
        {
            var dice = new Random(seed);
            var all = Enum.GetValues(typeof(RoadPlace)).Cast<RoadPlace>().Select(At).Concat(RoadKits.All.Select(k => His(k.Kind))).ToList();
            var trail = new RoadTrail(RoadPlace.Town);
            for (int turn = 0; turn < 3000; turn++)
            {
                var to = all[dice.Next(all.Count)];
                int what = dice.Next(10);
                if (what < 6) trail.To(to);
                else if (what < 8 && !trail.Home) trail.Turn(to);
                else if (what < 9 && !trail.Home) trail.Back();
                else if (to.Hero < 0) trail.Anew(to.Place);
                if (turn % 7 > 0) continue;
                // From here "Back" again and again: he meets no page twice, and comes out in the town.
                var met = new List<RoadSpot> { trail.Now };
                while (!trail.Home)
                {
                    string said = trail.Words;
                    var at = trail.Back();
                    Assert.AreEqual(said, at.Words, "it leads where it says");
                    Assert.IsFalse(met.Any(m => m.Is(at)), at.Words + " twice");
                    met.Add(at);
                }
                Assert.IsTrue(trail.Now.Is(At(RoadPlace.Town)));
            }
        }

        /// <summary>It lies beside the banner and under the boards, and nothing of a page lies there.</summary>
        [Test]
        public void NothingLiesWhereItIs()
        {
            Assert.AreEqual(868, RoadBack.X);
            Assert.GreaterOrEqual(RoadGo.X - RoadBack.X - RoadBack.W, 12);
            Assert.AreEqual((RoadGo.Y, RoadGo.H), (RoadBack.Y, RoadBack.H));
            Assert.Less(62 + RoadTitle.BoardH, RoadBack.Y);
            for (int i = 0; i < RoadKits.All.Length; i++) Assert.LessOrEqual(RoadShopPage.CardAt(i).x + RoadShopPage.CardW, RoadBack.X - 12);
            Assert.Less(RoadHeroesPage.HomeY + RoadHeroesPage.HomeH, RoadBack.Y);
        }

        /// <summary>"Recruit" stands on the strip as long as somebody can still come; once all ten are here it is gone and "Map" is in its place. And "Back" is there on every page but the town.</summary>
        [Test]
        public void TheStripLeadsToTheTreeOnlyWhileSomebodyCanCome()
        {
            // (Its words are Unity's own things: only in the editor.)
            Assert.IsNotEmpty(UnityEngine.Application.unityVersion);
            var g = new RoadGains { Fights = 5, Home = 9999 };
            g.Mend();
            var went = new List<RoadPlace>();
            var on = new VisualElement();
            var trail = new RoadTrail(RoadPlace.Town);
            var dock = new RoadDock(on, g, RoadPlace.Town, () => true, went.Add, () => { }, () => { }, trail, () => { });
            bool Seen(string id) => on.Q(id).style.display != DisplayStyle.None;
            float Left(string id) => on.Q(id).style.left.value.value;
            Assert.IsTrue(Seen("road-tree"));
            Assert.Greater(Left("road-earlier"), Left("road-tree"));
            Assert.IsFalse(Seen("road-return"), "in the town there is nothing to go back to");
            dock.Press(RoadPlace.Tree);
            CollectionAssert.AreEqual(new[] { RoadPlace.Tree }, went);
            trail.Anew(RoadPlace.Tree);
            dock.At = RoadPlace.Tree;
            Assert.IsTrue(Seen("road-return"));
            Assert.IsTrue(on.Q("road-return").Query<Label>().ToList().Any(l => l.text == "to town"));
            while (g.Open && g.Take(g.Offered[0])) { }
            Assert.AreEqual(0, g.Away.Count);
            trail.Turn(At(RoadPlace.Heroes));
            dock.At = RoadPlace.Heroes;
            Assert.IsFalse(Seen("road-tree"));
            Assert.AreEqual(Left("road-tree"), Left("road-earlier"), "no gap where it was");
            went.Clear();
            dock.Press(RoadPlace.Tree);
            CollectionAssert.IsEmpty(went);
            dock.Press(RoadPlace.Fights);
            CollectionAssert.AreEqual(new[] { RoadPlace.Fights }, went);
        }
    }
}
