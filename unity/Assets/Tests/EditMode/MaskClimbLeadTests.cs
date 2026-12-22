using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The leaders: each way changes what the row does, the ways are earned by deeds, and what is earned is kept.
    public sealed class MaskClimbLeadTests
    {
        // Tests of one thing at a time turn the packs and the march in the dark off (Crowd.Off, MaskClimbCrowdTests.cs).
        [TearDown] public void CrowdAgain() => Crowd.On();

        static readonly ClimbTwist[] NoTwist = { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None, ClimbTwist.None };

        // Climb 1 with `lead` first in the row, past the waiting start; its monsters are far away and cannot fall by chance.
        static MaskClimb Led(int lead, params int[] with)
        {
            var two = with.Length == 2 ? with : new[] { Bow, Fire, Dead }.Where(k => k != lead).Take(2).ToArray();
            var c = new MaskClimb(3, new ClimbSetup { Tier = 1, Worn = new[] { lead, two[0], two[1] }, Lead = lead, Twists = NoTwist });
            Assert.AreEqual(lead, c.Lead);
            c.LayRow(c.Worn.ToArray());
            if (c.State == Phase.Waiting) { c.Play(0); c.Advance(.01f, false); }
            foreach (var e in c.Pack) { e.Hp = e.Full = 100000; }
            return c;
        }

        static int[] Row(MaskClimb c) => c.Row.Select(t => t.Kind).ToArray();

        [Test]
        public void NoLeaderIsThePlainRow()
        {
            var c = new MaskClimb(3, new ClimbSetup { Tier = 1, Worn = new[] { Bow, Fire, Dead }, Twists = NoTwist });
            Assert.AreEqual(-1, c.Lead);
            Assert.AreEqual(3, c.PieceCap);
            // One that is not worn does not lead.
            Assert.AreEqual(-1, new MaskClimb(3, new ClimbSetup { Tier = 1, Worn = new[] { Bow, Fire, Dead }, Lead = Storm, Twists = NoTwist }).Lead);
        }

        [Test]
        public void LongDrawJoinsFive()
        {
            var c = Led(Bow);
            c.LayRow(Bow, Bow, Bow, Bow, Bow, Fire);
            Assert.AreEqual(LongCap, c.Span(0));
            Assert.Less(c.LeadTimes(5, 1), 1, "a single is weak");
            Assert.AreEqual(1, c.LeadTimes(0, 5));
            c.Play(0);
            CollectionAssert.AreEqual(new[] { Fire }, Row(c));
        }

        [Test]
        public void TheFuseSetsOffEveryPieceToTheRight()
        {
            var c = Led(Fire);
            c.LayRow(Dead, Bow, Bow, Fire, Bow);
            int casts = c.Casts.Sum();
            c.Play(1);
            Assert.IsTrue(c.Fusing);
            Assert.AreEqual(1 + 2 * FuseStep, c.LeadTimes(1, 1), .001f, "two blocks burnt: the next piece is two steps hotter");
            for (int i = 0; i < 400 && c.Fusing; i++) c.Advance(.01f, false);
            Assert.AreEqual(casts + 3, c.Casts.Sum(), "the pair, then Fire, then the last Ranger");
            Assert.AreEqual(Dead, c.Row[0].Kind, "what stood left of the cast stays");
            // Unless a lit block slides up against its own mask: then the joined piece goes off whole.
            c.LayRow(Dead, Bow, Bow, Fire, Dead);
            c.Play(1);
            for (int i = 0; i < 400 && c.Fusing; i++) c.Advance(.01f, false);
            Assert.IsFalse(c.Row.Any(t => t.Kind == Dead));
        }

        [Test]
        public void AFallenMonsterDropsTheLastMask()
        {
            Crowd.Off();
            var c = Led(Dead);
            c.LayRow(Bow, Fire);
            c.Play(0);
            Assert.AreEqual(Bow, c.LastCast);
            var e = c.Pack[0];
            int owed = c.Owed, had = c.Row.Count(t => t.Kind == Bow);
            e.Hp = 0;
            for (int i = 0; i < 60; i++) c.Advance(.02f, false);
            Assert.Greater(c.Row.Count(t => t.Kind == Bow) + c.Owed, had + owed);
        }

        [Test]
        public void TheGardenGrowsItsOldestPiece()
        {
            var c = Led(Thorn);
            c.LayRow(Fire, Bow);
            for (int i = 0; i < 400 && c.Span(0) < 3; i++) c.Advance(.01f, false);
            Assert.AreEqual(3, c.Span(0), "the first piece grew to three");
            Assert.AreEqual(Fire, c.Row[0].Kind);
        }

        [Test]
        public void StormMovesABlockAndACastGivesAMove()
        {
            var c = Led(Storm);
            c.LayRow(Storm, Fire, Bow, Storm);
            int moves = c.MovesLeft;
            Assert.IsTrue(c.MoveBlock(3, 1));
            CollectionAssert.AreEqual(new[] { Storm, Storm, Fire, Bow }, Row(c));
            Assert.AreEqual(2, c.Span(0));
            Assert.AreEqual(moves - 1, c.MovesLeft);
            c.Play(0);
            Assert.AreEqual(moves, c.MovesLeft);
            Assert.IsFalse(Led(Fire).MoveBlock(0, 1), "only under Storm");
        }

        [Test]
        public void FrostKeepsWhatIsJoined()
        {
            var c = Led(Frost);
            c.LayRow(Frost, Frost, Fire);
            c.Play(0);
            CollectionAssert.AreEqual(new[] { Frost, Frost, Fire }, Row(c));
            Assert.Greater(c.Row[0].Ice, 0);
            // The single beside it breaks the ice.
            c.Play(2);
            Assert.AreEqual(0, c.Row[0].Ice);
            Assert.AreEqual(2, c.Span(0));
        }

        [Test]
        public void AThreeStandsGuardForShell()
        {
            var c = Led(Shell);
            c.LayRow(Fire, Bow, Bow, Bow);
            Assert.AreEqual(1, c.GuardAt);
            c.LayRow(Fire, Bow, Bow);
            Assert.AreEqual(-1, c.GuardAt);
        }

        [Test]
        public void TheBeatClimbsOnChangingMasks()
        {
            var c = Led(Ram);
            c.LayRow(Bow, Fire, Ram, Ram, Fire);
            c.Play(0);
            c.Play(0);
            int beat = c.Beat;
            c.Play(0);
            Assert.AreEqual(beat + 1, c.Beat);
            Assert.Greater(c.LeadTimes(0, 1), 1);
            c.Advance(BeatHold + .1f, false);
            Assert.AreEqual(0, c.Beat, "it does not hold for ever");
        }

        [Test]
        public void ThePackReachesOverOneBlock()
        {
            var c = Led(Fang);
            c.LayRow(Fang, Fire, Fang, Bow, Fang);
            Assert.AreEqual(3, c.SizeAt(0));
            c.Play(0);
            CollectionAssert.AreEqual(new[] { Fire, Bow }, Row(c));
        }

        [Test]
        public void ThePackCastsTheThreeItShows()
        {
            var c = Led(Fang, Bow, Fire);
            c.LayRow(Bow, Bow, Bow, Bow, Fire);
            Assert.AreEqual(3, c.SizeAt(3));
            var shown = new CastPreview();
            c.Preview(3, shown);
            int threes = c.Casts[3];
            c.Play(3);
            Assert.AreEqual(3, shown.Size);
            Assert.AreEqual(threes + 1, c.Casts[3], "the fourth of four takes the two beside it, as the row outlined");
            CollectionAssert.AreEqual(new[] { Bow, Fire }, Row(c));
        }

        [Test]
        public void AFuseTakesAPieceWholeFromItsFirstBlock()
        {
            var c = Led(Fire);
            c.LayRow(Dead, Bow, Bow, Fire, Bow);
            c.Play(3);
            c.FuseCasts.Clear();
            for (int i = 0; i < 100 && c.FuseCasts.Count == 0; i++) c.Advance(.01f, false);
            Assert.AreEqual((1, 3), (c.FuseCasts[0].Start, c.FuseCasts[0].Size), "two unlit ones joined it from the left");
            Assert.AreEqual(Dead, c.Row[0].Kind);
        }

        [Test]
        public void StormGainsNothingFromMovingABlockPastItsOwn()
        {
            var c = Led(Storm);
            c.LayRow(Bow, Bow, Fire, Storm);
            int moves = c.MovesLeft;
            Assert.IsFalse(c.MoveBlock(0, 1));
            Assert.AreEqual(moves, c.MovesLeft);
            Assert.AreEqual(0, c.LinksOf(0, 2));
        }

        // The boss floor before its boss is there: once its ice rule thawed Frost's own pieces every tick, a free cast each time.
        [Test]
        public void FrostKeepsItsIceOnTheBossFloor()
        {
            var c = new MaskClimb(5, new ClimbSetup { Tier = 1, Worn = new[] { Frost, Fire, Bow }, Lead = Frost, Twists = NoTwist });
            for (int i = 0; i < 400000 && !(c.Floor == Last && c.State == Phase.Fighting && c.Break <= 0 && c.Pack.Count > 0); i++)
            {
                foreach (int k in c.Worn) c.Masks[k] = 100;
                if (c.State == Phase.Choosing) { c.Choose(Fire); continue; }
                if (i % 60 == 0 && c.Row.Count > 0) c.Play(System.Math.Max(0, c.Row.ToList().FindIndex(t => t.Ice <= 0)));
                c.Advance(.005f, false);
            }
            Assert.AreEqual(Last, c.Floor);
            Assert.IsNull(c.BossFoe);
            c.LayRow(Frost, Frost, Fire, Bow);
            Assert.IsTrue(c.Play(0));
            c.Advance(.05f, false);
            Assert.Greater(c.Row[0].Ice, 0);
            Assert.IsFalse(c.Play(0), "it is frozen, not free");
        }

        [Test]
        public void APieceFrostKeepsHitsHarderEachTime()
        {
            var c = Led(Frost, Bow, Fire);
            c.LayRow(Bow, Bow, Fire, Frost);
            Assert.AreEqual(1, c.LeadTimes(0, 2));
            for (int cast = 1; cast <= ColdTop + 2; cast++)
            {
                Assert.IsTrue(c.Play(0));
                Assert.AreEqual(1 + ColdStep * System.Math.Min(ColdTop, cast), c.LeadTimes(0, 2), .001f);
                for (int i = 0; i < 800 && c.Row[0].Ice > 0; i++)
                {
                    // No mask breaks meanwhile: its blocks would leave the row.
                    foreach (int k in c.Worn) c.Masks[k] = 100;
                    c.Advance(.01f, false);
                }
                Assert.AreEqual(2, c.Span(0));
            }
        }

        [Test]
        public void TheShownCastCountsTheIceItBreaks()
        {
            var c = Led(Frost, Bow, Fire);
            c.LayRow(Bow, Bow, Fire, Bow, Bow, Frost);
            c.Play(0);
            c.Play(3);
            var shown = new CastPreview();
            c.Preview(2, shown);
            int shots = c.Shots.Count;
            Assert.Greater(c.Row[0].Ice, 0, "looking breaks no ice");
            c.Play(2);
            Assert.AreEqual(shown.Reach, c.Shots[shots].Left);
            Assert.IsTrue(c.LastJoined);
            CollectionAssert.AreEqual(new[] { Bow, Bow, Bow, Bow, Frost }, Row(c));
        }

        [Test]
        public void AWayToldInTheFightIsKeptWhenTheClimbIsLeft()
        {
            var p = new ClimbProgress();
            var c = new MaskClimb(4, p.Setup(1, new[] { Bow, Fire, Dead }));
            c.Deeds[Bow] = ClimbLeads.DeedAt[Bow];
            c.Deeds[Fire] = 4;
            Assert.AreEqual(ClimbLeads.DeedAt[Bow], p.DeedsNow(c, Bow));
            p.KeepDeeds(c);
            Assert.IsTrue(p.CanLead(Bow));
            c.Deeds[Fire] = 6;
            Assert.AreEqual(6, p.DeedsNow(c, Fire));
            var r = new ClimbReward();
            p.CountDeeds(c, r);
            Assert.AreEqual(6, p.Deeds[Fire], "nothing counted twice, nothing lost");
            CollectionAssert.AreEqual(new[] { Bow }, r.Leads, "its page still comes at the end");
            Assert.AreEqual(0, r.DeedsWere[0], "the bar fills from where the climb began");
        }

        [Test]
        public void DeedsEarnTheWayOnceAndItMayLead()
        {
            var p = new ClimbProgress();
            Assert.IsFalse(p.CanLead(Bow));
            Assert.AreEqual(-1, p.Setup(1, new[] { Bow, Fire, Dead }, 1, Bow).Lead, "not earned yet");
            var c = new MaskClimb(4, p.Setup(1, new[] { Bow, Fire, Dead }));
            c.Deeds[Bow] = ClimbLeads.DeedAt[Bow] - 1;
            c.Deeds[Fire] = 5;
            var r = new ClimbReward();
            p.CountDeeds(c, r);
            Assert.IsNull(r.Leads);
            Assert.AreEqual(5, p.Deeds[Fire]);
            p.CountDeeds(c, new ClimbReward());
            Assert.AreEqual(5, p.Deeds[Fire], "a climb counts once");
            var d = new MaskClimb(5, p.Setup(1, new[] { Bow, Fire, Dead }));
            d.Deeds[Bow] = 3;
            r = new ClimbReward();
            p.CountDeeds(d, r);
            CollectionAssert.AreEqual(new[] { Bow }, r.Leads);
            Assert.IsTrue(p.CanLead(Bow));
            var led = p.Setup(1, new[] { Bow, Fire, Dead }, 1, Bow);
            Assert.AreEqual(Bow, led.Lead);
            Assert.IsTrue(p.Allowed(led));
            Assert.AreEqual(-1, p.Setup(1, new[] { Stone, Fire, Dead }, 1, Bow).Lead, "only a worn mask leads");
        }

        [Test]
        public void EveryWayHasItsWordsAndDeed()
        {
            Assert.AreEqual(Kinds, ClimbLeads.Names.Length);
            Assert.AreEqual(Kinds, ClimbLeads.DeedAt.Length);
            Assert.AreEqual(Kinds, ClimbLeads.Names.Distinct().Count());
            for (int k = 0; k < Kinds; k++)
            {
                Assert.IsNotEmpty(ClimbLeads.Words(k));
                StringAssert.Contains(ClimbLeads.DeedAt[k].ToString(), ClimbLeads.DeedWords(k));
            }
        }
    }
}
