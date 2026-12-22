using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The team answers a three (2026-12-22, Rules/MaskClimb.Team.cs).
    public sealed class MaskClimbTeamTests
    {
        static MaskClimb With(params int[] worn)
        {
            var c = new MaskClimb(5, new ClimbSetup { Tier = 1, Worn = worn, Run = true });
            c.StartNow();
            for (int i = 0; i < 400 && c.Attacker?.Visible != true; i++) c.Advance(.02f, false);
            c.Events.Clear();
            return c;
        }

        static int[] Answering(MaskClimb c, float seconds = .6f)
        {
            for (float t = 0; t < seconds; t += .02f) c.Advance(.02f, false);
            return c.Events.Where(e => e.effect == Effect.Answer).Select(e => e.amount).ToArray();
        }

        [Test]
        public void AThreeMakesTheOtherTwoActInTurn()
        {
            var c = With(Bow, Fire, Dead);
            Assert.IsTrue(c.CastNow(Fire, 3));
            CollectionAssert.AreEqual(new[] { Dead, Bow }, Answering(c));
            Assert.AreEqual(2, c.Answered);
            // An answer is no cast and no link.
            Assert.AreEqual(1, c.Casts.Sum());
            Assert.AreEqual(0, c.LinksCast);
        }

        [Test]
        public void OnesAndPairsCallNobody()
        {
            var c = With(Bow, Fire, Dead);
            c.CastNow(Fire, 1);
            c.CastNow(Bow, 2);
            Assert.IsEmpty(Answering(c));
        }

        [Test]
        public void ABrokenMaskDoesNotAnswer()
        {
            var c = With(Bow, Fire, Dead);
            c.Masks[Dead] = 0;
            c.CastNow(Fire, 3);
            CollectionAssert.AreEqual(new[] { Bow }, Answering(c));
        }

        [Test]
        public void StoneMendsAndShellWardsTheWeakest()
        {
            var c = With(Fire, Stone, Shell);
            c.Masks[Fire] = 10;
            c.CastNow(Fire, 3);
            Answering(c, .5f);
            Assert.AreEqual(10 + AnswerMend, c.Masks[Fire]);
            Assert.AreEqual(1, c.Wards[Fire]);
        }

        [Test]
        public void EveryMaskAnswersWithoutAMonsterInSight()
        {
            for (int k = 0; k < Kinds; k++)
            {
                int caster = k == Bow ? Fire : Bow, third = k == Dead || caster == Dead ? Thorn : Dead;
                var c = With(caster, k, third);
                c.Pack.Clear();
                Assert.IsTrue(c.CastNow(caster, 3), ClimbBook.MaskNames[k]);
                Assert.DoesNotThrow(() => Answering(c), ClimbBook.MaskNames[k]);
                Assert.IsNotEmpty(ClimbBook.AnswerWords(k));
            }
        }

        [Test]
        public void TheRecordNamesWhatWasTaken()
        {
            var c = With(Bow, Fire, Dead);
            for (int i = 0; i < 4000 && c.State == Phase.Fighting; i++)
            {
                foreach (var e in c.Pack) e.Hp = 0;
                c.Advance(.05f, false);
            }
            for (int i = 0; i < 9 && c.Doors.Count == 0; i++) c.Pick(i % c.Offer.Count);
            Assert.IsTrue(c.PickDoor(1));
            StringAssert.StartsWith("hard door", c.Taken.Last());
            Assert.GreaterOrEqual(c.Taken.Count, 2);
        }
    }
}
