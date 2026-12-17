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
            c.Advance(.85f,false);
            Assert.Greater(c.Kills,0);
            Assert.AreEqual(0,c.Row[0].Gift);
        }

        [Test]
        public void SameHandCanShootUnderOrThrowTheLeaderThroughTheWave()
        {
            var early = new MaskClimb(12);
            var timed = new MaskClimb(12);
            foreach (var c in new[]{early,timed})
            {
                c.Play(2);
                c.Advance(.42f,false);
                Assert.IsTrue(c.Attacker.Airborne);
                Assert.IsFalse(c.Attacker.AtCrest);
            }
            early.Play(0);
            early.Advance(.36f,false);
            timed.Advance(.36f,false);
            var leader = timed.Attacker;
            Assert.IsTrue(leader.AtCrest);
            Assert.Greater(leader.Height,100);
            timed.Play(0);
            Assert.AreSame(leader,timed.Shots.Last().Aim);
            Assert.IsFalse(leader.AtCrest);
            float start = leader.X;
            timed.Advance(.18f,false);
            Assert.Greater(leader.X,start);
            timed.Advance(1,false);
            early.Advance(1.18f,false);
            Assert.AreEqual(0,early.Smashes);
            Assert.AreEqual(0,early.Attacker.Id);
            Assert.AreEqual(1,timed.Smashes);
            Assert.AreEqual(4,timed.Kills);
            Assert.AreEqual(4,timed.Events.Count(e=>e.effect==Effect.Crash));
            Assert.IsTrue(timed.Events.Where(e=>e.effect==Effect.Death).All(e=>e.foe.Burn>0));
        }

        [Test]
        public void NearerThePeakMeansMoreDamageAndMoreTravel()
        {
            (int damage, float x) ThrowAt(float time)
            {
                var c = new MaskClimb(12);
                c.Play(2);
                c.Advance(time,false);
                Assert.IsTrue(c.Attacker.AtCrest);
                c.Play(0);
                c.Advance(1.3f,false);
                var hits = c.Events.Where(e=>e.effect==Effect.Crash).ToList();
                Assert.AreEqual(4,hits.Count);
                return (hits.First().amount,hits.Last().foe.X);
            }
            var good = ThrowAt(.56f);
            var perfect = ThrowAt(.75f);
            Assert.Greater(perfect.damage,good.damage);
            Assert.Greater(perfect.x,good.x);
        }

        [Test]
        public void LateGoldStillSlamsASolitaryHeavyTarget()
        {
            var c = new MaskClimb(12);
            c.Pack.RemoveRange(1,c.Pack.Count-1);
            var boss = c.Attacker;
            boss.Boss=true;
            boss.Mass=2.4f;
            boss.Full=boss.Hp=910;
            c.Play(2);
            for(int i=0;i<100 && (!boss.AtCrest || boss.Lift > -206);i++) c.Advance(.01f,false);
            Assert.IsTrue(boss.AtCrest);
            c.Play(0);
            c.Advance(.65f,false);
            Assert.AreEqual(1,c.Smashes);
            Assert.IsTrue(c.Events.Any(e=>e.effect==Effect.Crash && e.amount>=270));
            Assert.IsFalse(boss.Airborne);
            Assert.IsFalse(boss.CanLift);
            Assert.AreEqual(0,boss.Height);
        }

        [Test]
        public void WaveBreakDrawsTwiceAndCannotSpendMasksOrFocus()
        {
            var c = new MaskClimb(12);
            c.Play(2);
            c.Advance(.77f,false);
            c.Play(0);
            for(int i=0;i<200 && c.Break==0;i++) c.Advance(.01f,false);
            Assert.Greater(c.Break,1.5f);
            Assert.IsEmpty(c.Shots);
            Assert.IsFalse(c.Defend());
            Assert.IsFalse(c.Play(0));
            int count=c.Row.Count;
            c.Advance(c.Break-.02f,true);
            Assert.AreEqual(MaxFocus,c.Focus);
            Assert.IsFalse(c.Play(0));
            Assert.IsNull(c.Attacker);
            Assert.AreEqual(1,c.Wave);
            c.Advance(.04f,false);
            Assert.AreEqual(2,c.Wave);
            Assert.AreEqual(count+2,c.Row.Count);
            Assert.IsNotEmpty(c.Pack);
            Assert.IsTrue(c.Play(0));
        }

        [Test]
        public void UnfinishedLaunchDoesNotEraseAnIncomingHit()
        {
            var c = new MaskClimb(12);
            c.Play(0);
            while(c.Time<4 && c.Attacker.Winding<.75f) c.Advance(.02f,false);
            c.Play(0);
            c.Advance(.35f,false);
            Assert.IsTrue(c.Attacker.Airborne);
            Assert.Greater(c.Attacker.Winding,.75f);
            c.Advance(1.6f,false);
            Assert.Less(c.Health,100);
            Assert.AreEqual(0,c.Smashes);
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
                    if (c.Attacker?.Winding>1 && !c.Attacker.Airborne) c.Defend();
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
