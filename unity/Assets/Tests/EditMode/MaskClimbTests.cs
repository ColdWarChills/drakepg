using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    public sealed class MaskClimbTests
    {
        [Test]
        public void FirstClickEmpowersTheJoinedArrowsAndStartsTime()
        {
            var c = new MaskClimb(12);
            c.Advance(10, false);
            Assert.AreEqual(0, c.Time);
            Assert.IsFalse(c.Defend());
            Assert.IsTrue(c.Play(2));
            Assert.AreEqual(3,c.Span(0));
            Assert.IsTrue(c.Play(1));
            var volley = c.Shots.Last();
            Assert.IsTrue(Has(volley.Effects, Fire));
            Assert.IsTrue(Has(volley.Effects, Bow));
            Assert.AreEqual(3,volley.Size);
            Assert.AreEqual(1,c.Joined);
            c.Advance(.4f,false);
            Assert.Greater(c.Kills,0);
            Assert.AreEqual(0,c.Row[0].Gift);
        }

        [Test]
        public void TimedGuardThrowsTheAttackerIntoItsNeighbour()
        {
            var c = new MaskClimb(18);
            c.Play(0);
            for (int i=0;i<200 && (c.Attacker?.Winding??0)<1;i++) c.Advance(.05f,false);
            Assert.IsTrue(c.Defend());
            Assert.IsFalse(c.Defend());
            c.Advance(.8f,false);
            Assert.AreEqual(1,c.Parries);
            Assert.AreEqual(100,c.Health);
            Assert.IsTrue(c.Events.Any(e=>e.effect==Effect.Bump));
        }

        [Test]
        public void SlowTimeRunsOutAndIdlePlayLoses()
        {
            var c = new MaskClimb(1);
            c.Play(0);
            c.Advance(2,true);
            Assert.AreEqual(.5f,c.Time,.01f);
            c.Advance(1.5f,true);
            Assert.IsFalse(c.Slowing);
            c.Advance(60,false);
            Assert.AreEqual(Phase.Lost,c.State);
            Assert.IsFalse(c.Choose(Bow));
            Assert.IsFalse(c.Play(0));
        }

        [TestCase(Bow)]
        [TestCase(Fire)]
        [TestCase(Dead)]
        public void ChoiceOnlyOnceBetweenFloorsAndNeverPersists(int path)
        {
            var c = new MaskClimb(7);
            for (int floor=1; floor<=Last; floor++)
            {
                Assert.AreEqual(floor,c.Levels[path]);
                Assert.IsFalse(c.Choose(path));
                for (int i=0; i<1800 && (c.State==Phase.Fighting || c.State==Phase.Waiting); i++)
                {
                    if (i%12==0 && c.Row.Count>0)
                    {
                        int pick=0;
                        for(int k=0;k<c.Row.Count;k+=c.Span(k))
                            if (c.Bridges(k,c.Span(k))) { pick=k; break; }
                        c.Play(pick);
                    }
                    if (c.Attacker?.Winding>1) c.Defend();
                    c.Advance(.05f,false);
                    c.Events.Clear();
                }
                Assert.AreEqual(c.Total,c.Kills);
                if (floor<Last)
                {
                    Assert.AreEqual(Phase.Choosing,c.State);
                    Assert.IsTrue(c.Choose(path));
                    Assert.AreEqual(Phase.Waiting,c.State);
                    Assert.IsEmpty(c.Allies);
                    Assert.IsEmpty(c.Shots);
                }
            }
            Assert.AreEqual(Phase.Won,c.State);
            Assert.AreEqual(1,new MaskClimb(7).Levels[path]);
        }
    }
}
