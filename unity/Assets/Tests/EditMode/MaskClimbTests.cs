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
            Assert.Less(c.Health,MaxHealth);
            Assert.AreEqual(0,c.Smashes);
        }

        [Test]
        public void SameClicksKeepDamageAndLandingPointsAcrossFrameRates()
        {
            (int damage,float x)[] Replay(int rate)
            {
                var c = new MaskClimb(12);
                void Wait(float duration)
                {
                    int frames=(int)(duration*rate);
                    for(int i=0;i<frames;i++) c.Advance(1f/rate,false);
                    c.Advance(duration-frames/(float)rate,false);
                }
                c.Play(2);
                Wait(.76f);
                c.Play(0);
                // 4.39 s until 2026-12-21: the first smash's aimed shot now flies .08 s quicker (no hang), so the charge
                // comes .08 s sooner.
                Wait(4.31f);
                Assert.IsTrue(c.Attacker.InReach);
                c.Play(0);
                Wait(1.7f);
                Assert.AreEqual(8,c.Kills);
                return c.Events.Where(ev=>ev.effect==Effect.Crash).Select(ev=>(ev.amount,ev.foe.X)).ToArray();
            }
            var expected=Replay(60);
            Assert.AreEqual(8,expected.Length);
            foreach(int rate in new[]{24,30,50,75,90,120,144,165,240,360})
                CollectionAssert.AreEqual(expected,Replay(rate),$"{rate} Hz");
        }

        [Test]
        public void AChargeCanTurnOnlyTwoBodiesIntoAllies()
        {
            var c = new MaskClimb(12);
            c.Play(2);
            c.Advance(.76f,false);
            c.Play(0);
            // 4.39 s until 2026-12-21 (the aimed shot is .08 s quicker).
            c.Advance(4.31f,false);
            c.Events.Clear();
            Assert.IsTrue(c.Attacker.InReach);
            Assert.IsTrue(c.Play(0));
            c.Advance(1.7f,false);
            var fallen = c.Events.Where(ev=>ev.effect==Effect.Death).Select(ev=>ev.foe).ToArray();
            Assert.AreEqual(4,fallen.Length);
            Assert.AreEqual(2,c.Allies.Count);
            for (int i=0; i<2; i++)
            {
                Assert.AreSame(c.Allies[i],fallen[i].Raised);
                Assert.AreEqual(fallen[i].Source,c.Allies[i].Source);
            }
            Assert.IsNull(fallen[2].Raised);
            Assert.IsNull(fallen[3].Raised);
        }

        [Test]
        public void LastVolleyKeepsBothCastersAfterTheyLeaveTheFormation()
        {
            var c=new MaskClimb(12);
            c.Play(2);
            var first=new Ally { Source=2, Hits=1, Wait=.035f };
            var second=new Ally { Source=1, Hits=1, Wait=.035f };
            c.Allies.Add(first);
            c.Allies.Add(second);
            c.Advance(.05f,false);
            Assert.IsEmpty(c.Allies);
            var hero=c.Shots.Single(s=>s.Kind==Fire);
            Assert.IsNull(hero.Caster);
            var left=c.Shots.Single(s=>s.Caster==first);
            var right=c.Shots.Single(s=>s.Caster==second);
            Assert.AreEqual(275,left.From);
            Assert.AreEqual(320,right.From);
            Assert.Greater(left.Wait,0);
            Assert.AreEqual(left.Wait,right.Wait);
            c.Advance(.08f,false);
            Assert.Greater(left.X,left.From);
            Assert.AreEqual(45,right.X-left.X,.001);
            Assert.AreEqual(21,right.Power);
        }

        [Test]
        public void ChargeChecksTheClickEvenIfTheShotLandsInsideTheStrip()
        {
            var early = BoarWave();
            var timed = BoarWave();
            early.Advance(1.55f,false);
            Assert.IsFalse(early.Attacker.InReach);
            Assert.IsTrue(early.Play(0));
            early.Advance(1.5f,false);
            Assert.AreEqual(0,early.Reversals);
            Assert.Less(early.Health,MaxHealth);

            var boar=timed.Attacker;
            timed.Advance(2.01f,false);
            Assert.IsTrue(boar.InReach);
            Assert.IsTrue(timed.Play(0));
            Assert.IsFalse(boar.InReach);
            // A stray hit cannot steal the target between the player's click and the reversal.
            timed.Shots.Add(new Shot { X=boar.X-2, Speed=40, Power=999, Left=1 });
            timed.Advance(.22f,false);
            Assert.Greater(boar.Velocity,0);
            timed.Advance(1.25f,false);
            Assert.AreEqual(1,timed.Reversals);
            Assert.AreEqual(MaxHealth,timed.Health);
            Assert.AreEqual(8,timed.Kills);
        }

        static MaskClimb BoarWave(int seed=12, int groupSize=3)
        {
            var c=new MaskClimb(seed);
            c.Play(2);
            c.Advance(.76f,false);
            c.Play(0);
            for(int i=0;i<800 && c.Wave==1;i++) c.Advance(.005f,false);
            Assert.IsTrue(c.Attacker.Rushing);
            Assert.IsFalse(c.Attacker.CanLift);
            Assert.AreEqual(groupSize,c.Span(0));
            return c;
        }

        [Test]
        public void ADeepReversalCanClearTheWaveWithTheSamePair()
        {
            foreach (float precision in new[]{.02f,.95f})
            {
                var c=BoarWave(seed:2,groupSize:2);
                var e=c.Attacker;
                for(int i=0;i<500 && e.RushPrecision<precision;i++) c.Advance(.005f,false);
                Assert.IsTrue(e.InReach);
                Assert.AreEqual(2,c.Span(0));
                Assert.IsTrue(c.Play(0));
                c.Advance(1.5f,false);
                Assert.AreEqual(1,c.Reversals);
                Assert.AreEqual(MaxHealth,c.Health);
                Assert.AreEqual(precision<Perfect ? 7 : 8,c.Kills);
            }
        }

        [Test]
        public void GoldEndOfTheStripMatchesThePerfectReversal()
        {
            foreach (float precision in new[]{.02f,Perfect-.02f,Perfect+.02f,.95f})
            {
                var c=BoarWave();
                var e=c.Attacker;
                for (int i=0;i<1300 && e.RushPrecision<precision;i++) c.Advance(1f/600,false);
                Assert.IsTrue(e.InReach);
                Assert.AreEqual(precision>=Perfect,e.RushPrecision>=Perfect);
                Assert.IsTrue(c.Play(0));
                Assert.AreEqual(e.RushPrecision,c.Shots.Last().Precision);
                c.Advance(.16f,false);
                Assert.AreEqual(precision>=Perfect ? 1 : 0,c.Events.Single(ev=>ev.effect==Effect.Reverse).amount);
            }
        }

        [Test]
        public void AChargeBreaksThroughTheGuardAndHitsHarder()
        {
            var c=BoarWave();
            c.Advance(1.75f,false);
            Assert.IsTrue(c.Attacker.InReach);
            Assert.IsFalse(c.GuardWindow);
            Assert.IsFalse(c.Defend());
            Assert.AreEqual(0,c.Guard);
            c.Advance(.45f,false);
            Assert.AreEqual(0,c.Parries);
            Assert.AreEqual(0,c.Reversals);
            // 13 for a walking floor 1 hit, half again with the run-up.
            Assert.AreEqual(MaxHealth-19,c.Health);
            Assert.AreEqual(19,c.Events.Single(ev=>ev.effect==Effect.Hurt).amount);
        }

        [Test]
        public void AfterTheFirstWaveAChargerLeadsAndTheBossLeadsTheLast()
        {
            foreach (int floor in new[]{1,2,3,4})
            {
                var c=new MaskClimb(5);
                for (int f=1; f<floor; f++) ForceFloor(c);
                Assert.AreEqual(floor,c.Floor);
                Assert.IsFalse(c.Attacker.Rushing);
                c.Play(0);
                for (int wave=2; wave<=Waves; wave++)
                {
                    while (c.Wave<wave)
                    {
                        if (c.Break<=0) foreach (var e in c.Pack) e.Hp=0;
                        c.Advance(.05f,false);
                    }
                    Assert.AreEqual(!(floor==Last && wave==Waves),c.Attacker.Rushing,$"floor {floor} wave {wave}");
                    Assert.AreEqual(floor==Last && wave==Waves,c.Attacker.Boss);
                }
            }
        }

        static MaskClimb WindingUp(out Foe attacker)
        {
            var c = new MaskClimb(18);
            c.Play(0);
            for (int i=0;i<200 && (c.Attacker?.Winding??0)<1;i++) c.Advance(.05f,false);
            attacker = c.Attacker;
            Assert.GreaterOrEqual(attacker.Target,0);
            return c;
        }

        [Test]
        public void AnUnansweredSwingLandsOnTheMaskItAimsAt()
        {
            var c = WindingUp(out var e);
            int aim = e.Target;
            c.Advance(.8f,false);
            var hurt = c.Events.Single(ev=>ev.effect==Effect.Hurt);
            Assert.AreSame(e,hurt.foe);
            Assert.AreEqual(aim,e.LastHit);
            for (int k=Bow;k<=Dead;k++) Assert.AreEqual(k==aim ? MaskFull-hurt.amount : MaskFull,c.Masks[k]);
        }

        [Test]
        public void ABrokenMaskSendsNoBlocksUntilTheNextFloor()
        {
            var c = WindingUp(out var e);
            int aim = e.Target, next = (aim+1)%3;
            c.Masks[aim] = 5;
            c.Advance(.8f,false);
            // The swing breaks its mask and carries the rest into the next one.
            Assert.AreEqual(0,c.Masks[aim]);
            Assert.AreEqual(MaskFull-(13-5),c.Masks[next]);
            Assert.AreEqual(aim,c.Events.Single(ev=>ev.effect==Effect.Break).amount);
            Assert.AreEqual(next,e.Target);
            Assert.IsFalse(c.Row.Any(t=>t.Kind==aim));
            // Keep the other two standing while a dozen blocks are drawn.
            c.Masks[next] = c.Masks[(aim+2)%3] = 1000;
            bool cameUp = false;
            for (int i=0;i<400 && c.State==Phase.Fighting;i++)
            {
                if (i%8==0) c.Play(0);
                c.Advance(.05f,false);
                cameUp |= c.Next==aim;
                Assert.IsFalse(c.Row.Any(t=>t.Kind==aim));
            }
            Assert.IsTrue(cameUp);
            ForceFloor(c);
            Assert.AreEqual(Mend,c.Masks[aim]);
            Assert.IsFalse(c.Broken(aim));
        }

        [Test]
        public void TheClimbIsLostOnlyWhenAllThreeMasksBreak()
        {
            var c = WindingUp(out var e);
            c.Masks[Bow] = c.Masks[Fire] = c.Masks[Dead] = 6;
            c.Advance(.8f,false);
            Assert.AreEqual(Phase.Fighting,c.State);
            Assert.AreEqual(2,c.Events.Count(ev=>ev.effect==Effect.Break));
            Assert.AreEqual(18-13,c.Health);
            for (int i=0;i<200 && c.State==Phase.Fighting;i++) c.Advance(.05f,false);
            Assert.AreEqual(Phase.Lost,c.State);
            Assert.AreEqual(0,c.Health);
        }

        static void ForceFloor(MaskClimb c)
        {
            if (c.State==Phase.Waiting) c.Play(0);
            for (int i=0;i<4000 && c.State==Phase.Fighting;i++)
            {
                foreach (var e in c.Pack) e.Hp=0;
                c.Advance(.05f,false);
            }
            Assert.IsTrue(c.Choose(Bow));
        }

        // Pinned with the bots of 2026-12-19: the largest group every 200 ms, no block, no slow time. 2026-12-21: the swings
        // all go to the nearest standing mask (no more spread by monster), so seeds 3 and 8 break masks sooner and fall on
        // floor 2 (were floor 3).
        [TestCase(1,2,64)]
        [TestCase(2,2,64)]
        [TestCase(3,2,64)]
        [TestCase(4,2,64)]
        [TestCase(5,2,51)]
        [TestCase(6,2,83)]
        [TestCase(7,2,64)]
        [TestCase(8,2,64)]
        public void MashingTheLargestGroupDiesByTheThirdFloor(int seed, int diesOn, int firstFloorHealth)
        {
            var c=new MaskClimb(seed);
            float clock=0, next=0, dt=1f/60;
            int afterFirst=-1;
            for (int frame=0; frame<200000 && c.State!=Phase.Lost && c.State!=Phase.Won; frame++)
            {
                if (c.State==Phase.Choosing)
                {
                    if (c.Floor==1) afterFirst=c.Health;
                    c.Choose(c.Floor%3);
                    continue;
                }
                if (c.Attacker?.Visible==true && clock>=next-1e-4f)
                {
                    int pick=-1, best=0;
                    for (int k=0;k<c.Row.Count;k+=c.Span(k))
                        if (c.Span(k)>best) { best=c.Span(k); pick=k; }
                    c.Play(pick);
                    next=clock+.2f;
                }
                c.Advance(dt,false);
                c.Events.Clear();
                clock+=dt;
            }
            Assert.AreEqual(Phase.Lost,c.State);
            Assert.AreEqual(diesOn,c.Floor);
            Assert.AreEqual(firstFloorHealth,afterFirst);
        }

        [Test]
        public void HoldTheGuardCueUntilTheLiftedLeaderStartsComingDown()
        {
            var c=new MaskClimb(12);
            var e=c.Attacker;
            e.X=Front;
            e.Winding=1.1f;
            Assert.IsTrue(c.Play(2));
            Assert.IsTrue(c.LiftBeforeStrike);
            Assert.IsFalse(c.GuardWindow);
            c.Advance(.21f,false);
            Assert.IsTrue(e.Airborne);
            Assert.IsFalse(c.GuardWindow);
            for (int i=0;i<130 && !c.GuardWindow;i++)
            {
                Assert.IsTrue(e.Airborne);
                c.Advance(.01f,false);
            }
            Assert.IsTrue(e.LandingStrike);
            Assert.IsFalse(e.AtCrest);
            Assert.IsTrue(c.GuardWindow);
            Assert.IsTrue(c.Defend());
            Assert.IsFalse(c.GuardWindow);
            c.Advance(GuardTime,false);
            Assert.AreEqual(1,c.Parries);
        }

        [Test]
        public void AShortWindupDoesNotInviteAnEarlyBlockOnTheWayDown()
        {
            var c=new MaskClimb(12);
            c.Attacker.X=Front;
            c.Attacker.Winding=.32f;
            c.Play(2);
            c.Advance(.96f,false);
            Assert.IsTrue(c.Attacker.Airborne);
            Assert.IsFalse(c.Attacker.AtCrest);
            Assert.IsFalse(c.Attacker.LandingStrike);
            Assert.IsFalse(c.GuardWindow);
        }

        [Test]
        public void LiftWinsWhenShotAndSwingLandOnTheSameTick()
        {
            var c=new MaskClimb(12);
            c.Attacker.X=Front;
            c.Attacker.Winding=1.2574f;
            c.Play(2);
            Assert.IsTrue(c.LiftBeforeStrike);
            Assert.IsFalse(c.GuardWindow);
            c.Advance(.21f,false);
            Assert.IsTrue(c.Attacker.Airborne);
            Assert.AreEqual(MaxHealth,c.Health);
        }

        [Test]
        public void KeepTheGuardCueWhenTheSwingBeatsTheLauncher()
        {
            var c=new MaskClimb(12);
            c.Attacker.X=Front;
            c.Attacker.Winding=Windup-.14f;
            Assert.IsTrue(c.Play(2));
            Assert.IsTrue(c.Lifting);
            Assert.IsFalse(c.LiftBeforeStrike);
            Assert.IsTrue(c.GuardWindow);
            Assert.IsTrue(c.Defend());
            c.Advance(.15f,false);
            Assert.AreEqual(1,c.Parries);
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
            Assert.AreEqual(MaxHealth,c.Health);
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
            // Seed 3: the scripted player below clears the climb on every path.
            var c = new MaskClimb(3);
            for (int floor=1; floor<=Last; floor++)
            {
                Assert.AreEqual(floor,c.Levels[path]);
                Assert.IsFalse(c.Choose(path));
                for (int i=0; i<1800 && (c.State==Phase.Fighting || c.State==Phase.Waiting); i++)
                {
                    var e = c.Attacker;
                    if (e?.Rushing==true)
                    {
                        if (e.InReach && e.X<Front+90)
                        {
                            int group=-1;
                            for(int k=0;k<c.Row.Count;k+=c.Span(k))
                                if (c.Span(k)>1 && (group<0 || c.Span(k)>c.Span(group))) group=k;
                            if (group>=0) c.Play(group);
                            else c.Defend();
                        }
                    }
                    else if (i%12==0 && c.Row.Count>0)
                    {
                        int pick=0;
                        for(int k=0;k<c.Row.Count;k+=c.Span(k))
                            if (c.Bridges(k,c.Span(k))) { pick=k; break; }
                        c.Play(pick);
                    }
                    if (e?.Winding>1 && !e.Airborne && !e.Rushing) c.Defend();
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
            Assert.Greater(c.Reversals,0);
            Assert.AreEqual(1,new MaskClimb(3).Levels[path]);
        }
    }
}
