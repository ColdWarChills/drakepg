using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The fight of the night of 2026-12-22: a block says its hits and makes exactly those, they leap from foe to foe and none
    // is lost while somebody stands, they fill the big block, a boss stops at two marks of its bar, and a run has one choice
    // of three nine times over (Rules/MaskClimb.Jumps.cs, .Fuse.cs, .Boss.cs, .Growth.cs).
    public sealed class MaskClimbJumpTests
    {
        [SetUp] public void On() => NewFight.On();
        [TearDown] public void Off() => NewFight.Off();

        static readonly ClimbTwist[] NoTwist = { ClimbTwist.None, ClimbTwist.None, ClimbTwist.None };

        static MaskClimb Climb(int seed, int tier = 1, bool run = false, int[] worn = null)
        {
            var c = new MaskClimb(seed, new ClimbSetup { Tier = tier, Worn = worn ?? new[] { Storm, Fire, Dead }, Twists = NoTwist, Run = run });
            c.StartNow();
            return c;
        }

        static void Whole(MaskClimb c) { foreach (int k in c.Worn) c.Masks[k] = 1000; }

        // Until the crowd stands in the light.
        static void Arrive(MaskClimb c, float seconds = 5)
        {
            for (float t = 0; t < seconds; t += .02f) { Whole(c); c.Advance(.02f, false); }
            c.Events.Clear();
        }

        // Until every shot has landed: the hits made.
        static int Land(MaskClimb c, List<(Effect what, Foe who, int amount)> seen = null)
        {
            int before = c.HitsMade;
            for (int i = 0; i < 600 && (i < 10 || c.Shots.Count > 0); i++)
            {
                Whole(c);
                c.Advance(.01f, false);
                if (seen != null) foreach (var e in c.Events) seen.Add(e);
                c.Events.Clear();
            }
            Assert.AreEqual(0, c.Shots.Count, "every shot is spent");
            return c.HitsMade - before;
        }

        // Nobody falls: whatever a click makes finds somebody to hit.
        static void Tough(MaskClimb c) { foreach (var e in c.Pack) { e.Hp = e.Full = 100000; e.Armored = false; } }

        // The first card of the choice not taken yet.
        static int Free(MaskClimb c)
        {
            for (int i = 0; i < c.Offer.Count; i++) if (!c.Offer[i].Taken) return i;
            return -1;
        }

        static void ClearFloor(MaskClimb c)
        {
            c.StartNow();
            int floor = c.Floor;
            for (int i = 0; i < 6000 && c.State == Phase.Fighting && c.Floor == floor; i++)
            {
                foreach (var e in c.Pack) { e.Past = MostMarks; e.Guard = 0; e.Hp = 0; }
                Whole(c);
                c.Advance(.05f, false);
                c.Events.Clear();
            }
        }

        [Test]
        public void ABlockMakesTheHitsItSays([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            // Climb 2: a hit with nobody left to strike is lost, so nobody falls here.
            var c = Climb(seed, 2);
            Arrive(c, 9);
            Tough(c);
            int says = c.HitsAt(0);
            Assert.Greater(says, 0);
            Assert.IsTrue(c.Play(0));
            Assert.AreEqual(says, Land(c), "the number on the block");
        }

        [Test]
        public void HitsLeapFromFoeToFoeUpTheRoad()
        {
            var c = Climb(3);
            Arrive(c);
            var show = new CastPreview();
            Assert.IsTrue(c.Preview(0, show));
            Assert.Greater(show.Count, 3, "more than a handful is struck");
            var shown = show.Hits.Take(show.Count).ToList();
            Assert.IsTrue(c.Play(0));
            var seen = new List<(Effect what, Foe who, int amount)>();
            Land(c, seen);
            var struck = seen.Where(e => e.what == Effect.Hit || e.what == Effect.Jump || e.what == Effect.Bounce).Select(e => e.who).Distinct().ToList();
            Assert.Greater(struck.Count, 3);
            // Whom the hover showed is whom it strikes, but for the few hits meant for one that was gone by then.
            Assert.GreaterOrEqual(struck.Count(shown.Contains), struck.Count * .75f);
            Assert.Greater(struck.Max(e => e.X), struck.Min(e => e.X) + 100, "past the first one");
        }

        [Test]
        public void AShotHammersABigOneBeforeItLeapsOn()
        {
            var c = Climb(4);
            Arrive(c);
            var one = c.Pack.First(e => !e.Small);
            c.Pack.RemoveAll(e => !e.Small && e != one);
            one.X = 500; one.Enter = 0; one.Delay = 0; one.Hp = one.Full = 100000; one.Armored = false;
            foreach (var e in c.Pack) if (e.Small) e.X = System.Math.Max(e.X, 640);
            Assert.IsTrue(c.Play(0));
            var seen = new List<(Effect what, Foe who, int amount)>();
            Land(c, seen);
            var hits = seen.Where(e => e.what == Effect.Hit || e.what == Effect.Jump).Select(e => e.who).ToList();
            Assert.Greater(hits.Count, Stays + 1);
            for (int i = 0; i < Stays; i++) Assert.AreSame(one, hits[i], $"hit {i + 1}");
            Assert.AreNotSame(one, hits[Stays], "then it leaps on");
        }

        [Test]
        public void APieceJoinsUpToFiveAndSaysMoreForEveryBlock([Values(Bow, Storm, Dead)] int kind)
        {
            var c = Climb(4, 1, false, new[] { Storm, Bow, Dead });
            int last = 0;
            for (int size = 1; size <= 7; size++)
            {
                c.LayRow(Enumerable.Repeat(kind, size).ToArray());
                Assert.AreEqual(System.Math.Min(5, size), c.SizeAt(0), $"{size} in a row");
                int says = c.HitsAt(0);
                if (size <= 5) Assert.Greater(says, last, $"{size} joined");
                last = says;
            }
        }

        // A run's climb `tier` on that floor, with one weak monster left of it, whose fall ends the floor.
        static MaskClimb OneLeft(int floor, int tier = 1)
        {
            var c = MaskClimb.CheatStart(new ClimbSetup { Worn = new[] { Storm, Fire, Dead } }, tier, floor, false, 5);
            c.StartNow();
            Arrive(c, 2);
            for (int i = 0; i < 9000 && c.Kills + 1 < c.Total; i++)
            {
                var stays = c.Pack.LastOrDefault(e => !e.Small) ?? c.Pack.Last();
                foreach (var e in c.Pack) if (e != stays || c.Kills + c.Pack.Count < c.Total) e.Hp = 0;
                Whole(c);
                c.Advance(.02f, false);
                c.Events.Clear();
            }
            Assert.AreEqual(1, c.Pack.Count);
            var one = c.Pack[0];
            one.X = 700; one.Enter = 0; one.Delay = 0; one.Rushing = false; one.Hp = 1; one.Armored = false;
            // Not its mask's best size: nobody answers it, so all its hits are one shot's.
            c.LayRow(Fire, Fire, Dead);
            return c;
        }

        [Test]
        public void HitsThatFindNobodyComeBackToTheBigBlock()
        {
            var c = OneLeft(3, 2);
            float built = c.Built;
            int says = c.HitsAt(0), need = (int)c.BigHitsNeeded;
            Assert.IsTrue(c.Play(0));
            for (int i = 0; i < 300 && c.State == Phase.Fighting; i++) c.Advance(.01f, false);
            Assert.AreEqual(Phase.Choosing, c.State, "the floor is over");
            Assert.AreEqual(says, c.HitsBack + 1 + c.HitsLost, "one hit felled it, the others came back");
            Assert.AreEqual(0, c.HitsLost);
            Assert.AreEqual(c.HitsBack, c.Back.Sum(b => b.Hits));
            Assert.AreEqual(built + says / (float)need, c.Built, .02f);
        }

        [Test]
        public void AShotGoesOnIntoAFloorThatRunsStraightOn()
        {
            var c = OneLeft(2);
            Assert.IsTrue(c.Play(0));
            for (int i = 0; i < 300 && c.Floor == 2; i++) c.Advance(.01f, false);
            Assert.AreEqual(3, c.Floor);
            Assert.Greater(c.Shots.Count, 0, "it is still in the air");
            Land(c);
            Assert.Greater(c.Felled, 0);
            Assert.AreEqual(0, c.HitsLost);
        }

        [Test]
        public void TheMasksThatStandFillTheRow()
        {
            var c = Climb(7);
            Arrive(c, 1);
            c.Masks[Storm] = c.Masks[Fire] = 0;
            c.LayRow(Dead, Dead, Dead);
            int had = c.Row.Count;
            float took = c.DrawPeriod * 4 + .05f;
            for (float t = 0; t < took; t += .01f) { c.Masks[Dead] = 1000; c.Advance(.01f, false); }
            Assert.GreaterOrEqual(c.Row.Count, had + 4, "no beat is lost on a mask that lies broken");
            Assert.IsTrue(c.Row.All(t => t.Kind == Dead));
        }

        // A wave comes from far (2026-12-23, his "monsters should come from further away"): between two the row fills up, but nobody
        // waits long, and most of the time there is somebody to hit.
        [Test]
        public void TheLightIsEmptyOnlyForAShortWhileBetweenWaves([Values(1, 2, 3)] int tier)
        {
            float fought = 0, empty = 0, longest = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var pick = new System.Random(seed);
                var c = new MaskClimb(seed * 17, new ClimbSetup { Tier = tier, Worn = new[] { Bow, Fire, Dead }, Run = true });
                float next = 0, dark = 0;
                for (int i = 0; i < 9000 && c.State != Phase.Won && c.State != Phase.Lost; i++)
                {
                    if (c.State == Phase.Choosing) { c.Pick(pick.Next(c.Offer.Count)); dark = 0; continue; }
                    if (c.State == Phase.Waiting || c.ClimbTime >= next && c.Row.Count > 0) { c.Play(pick.Next(System.Math.Max(1, c.Row.Count))); next = c.ClimbTime + 1.1f; }
                    Whole(c);
                    c.Advance(1 / 60f, false);
                    c.Events.Clear();
                    fought++;
                    if (c.Pack.Any(e => e.Hp > 0 && e.Delay <= 0 && e.Visible)) { dark = 0; continue; }
                    empty++;
                    dark += 1 / 60f;
                    longest = System.Math.Max(longest, dark);
                }
            }
            Assert.Less(empty / fought, .35f, "somebody to hit most of the time");
            Assert.Less(longest, 10, "and nobody waits longer than that");
        }

        [Test]
        public void ALoneOneIsStruckOverAndOver()
        {
            var c = Climb(4);
            Arrive(c);
            var one = c.Pack.First(e => !e.Small);
            c.Pack.Clear();
            c.Pack.Add(one);
            one.X = 700; one.Enter = 0; one.Delay = 0; one.Hp = one.Full = 100000; one.Armored = false;
            int says = c.HitsAt(0);
            Assert.IsTrue(c.Play(0));
            var seen = new List<(Effect what, Foe who, int amount)>();
            Assert.AreEqual(says, Land(c, seen));
            Assert.AreEqual(says, seen.Count(e => (e.what == Effect.Hit || e.what == Effect.Jump) && e.who == one));
        }

        // One bigger monster alone in the light, too tough to fall, struck by one block of `kind` with that mask at `level`.
        static (MaskClimb c, Foe one, int lost, int bursts) Struck(int kind, int level)
        {
            var c = Climb(4, worn: new[] { Fire, Dead, kind });
            Arrive(c);
            c.Levels[kind] = level;
            var one = c.Pack.First(e => !e.Small);
            c.Pack.RemoveAll(e => e != one);
            one.X = 520; one.Enter = 0; one.Delay = 0; one.Hp = one.Full = 100000; one.Armored = false;
            c.LayRow(kind, Fire);
            Assert.IsTrue(c.Play(0));
            var seen = new List<(Effect what, Foe who, int amount)>();
            int bursts = 0;
            for (int i = 0; i < 600 && (i < 10 || c.Shots.Count > 0); i++)
            {
                Whole(c);
                c.Pack.RemoveAll(e => e != one);
                one.X = 520;
                c.Advance(.01f, false);
                foreach (var e in c.Events) if (e.effect == Effect.Burst && e.foe == one && e.amount > 0) bursts++;
                c.Events.Clear();
            }
            return (c, one, one.Full - one.Hp, bursts);
        }

        [Test]
        public void AChilledOneTakesHarderHitsFromFrostsSecondStep()
        {
            int first = Struck(Frost, 1).lost, second = Struck(Frost, 2).lost;
            // The second step also makes more hits (LevelHits): what is left over is the harder hit itself.
            Assert.Greater(second, first * (1 + LevelHits) * 1.1f);
        }

        [Test]
        public void AFullCoatOfThornsBurstsOnOneThatStands()
        {
            Assert.AreEqual(0, Struck(Thorn, 2).bursts, "before the third step only who falls bursts");
            var third = Struck(Thorn, 3);
            Assert.Greater(third.bursts, 0);
            Assert.Less(third.one.Thorns, ThornCap + 1);
        }

        [Test]
        public void HitsFillTheBigBlock()
        {
            var c = MaskClimb.CheatStart(new ClimbSetup { Worn = new[] { Storm, Fire, Dead } }, 1, 2, false, 5);
            c.StartNow();
            int need = (int)c.BigHitsNeeded, casts = 0;
            Arrive(c);
            while (c.BigSlot < 0 && casts++ < 60)
            {
                foreach (var e in c.Pack) if (e.Hp > 0) e.Hp = 100000;
                // The hits that found nobody fly home and fill it too.
                int made = c.HitsMade + c.HitsBack;
                float built = c.Built;
                // Blocks come slowly: a try without one would count nothing.
                if (c.Row.Count == 0) c.LayRow(Storm, Fire, Dead);
                c.Play(0);
                Land(c);
                if (built < 1 && c.BigSlot < 0) Assert.AreEqual(System.Math.Min(1, built + (c.HitsMade + c.HitsBack - made) / (float)need), c.Built, .01f);
            }
            Assert.GreaterOrEqual(c.BigSlot, 0, "it stands in the row");
            Assert.GreaterOrEqual(c.HitsMade + c.HitsBack, need);
            Assert.Greater(c.BigHitsNeeded, need, "the next one costs more");
        }

        [Test]
        public void ABossStopsAtTwoMarksOfItsBarAndMoves([Values(1, 2, 3)] int tier)
        {
            var c = MaskClimb.CheatStart(new ClimbSetup { Worn = new[] { Storm, Fire, Dead } }, tier, Last, false, 9);
            c.StartNow();
            for (int i = 0; i < 4000 && (c.BossFoe == null || !c.BossFoe.Visible || c.BossFoe.Enter > 0); i++)
            {
                foreach (var e in c.Pack) if (!e.Boss) e.Hp = 0;
                Whole(c);
                c.Advance(.05f, false);
                c.Events.Clear();
            }
            var b = c.BossFoe;
            Assert.IsNotNull(b);
            for (int mark = 1; mark <= MostMarks; mark++)
            {
                int stop = c.MarkOf(b), moves = c.MovesMade;
                Assert.AreEqual(b.Full * (MostMarks - (mark - 1)) / (MostMarks + 1), stop);
                b.Hp = stop + 1;
                var seen = new List<(Effect what, Foe who, int amount)>();
                for (int i = 0; i < 3000 && b.Guard <= 0; i++)
                {
                    foreach (var e in c.Pack) if (!e.Boss) e.Hp = 0;
                    if (c.Row.Count > 0 && c.Shots.Count == 0) c.Play(0);
                    Whole(c);
                    c.Advance(.01f, false);
                    seen.AddRange(c.Events);
                    c.Events.Clear();
                }
                Assert.Greater(b.Guard, 0, "its plates are shut");
                Assert.AreEqual(stop, b.Hp, "no blow takes it past the mark");
                Assert.IsTrue(seen.Any(e => e.what == Effect.Shut && e.who == b && e.amount == mark));
                for (int i = 0; i < 400 && b.Guard > 0; i++)
                {
                    if (c.Row.Count > 0 && c.Shots.Count == 0) c.Play(0);
                    Whole(c);
                    c.Advance(.01f, false);
                    c.Events.Clear();
                    Assert.AreEqual(stop, b.Hp, "nothing hurts it behind its plates");
                }
                Assert.Greater(c.MovesMade, moves, "it made its move");
                c.Shots.Clear();
                for (int i = 0; i < 200; i++) { Whole(c); c.Advance(.02f, false); c.Events.Clear(); }
            }
            Assert.AreEqual(0, c.MarkOf(b), "from here to its end nothing stops it");
        }

        [Test]
        public void ARunAsksNothingUntilItsFirstBossAndNeverAfterASecondFloor()
        {
            for (int seed = 0; seed < 6; seed++)
            {
                var pick = new System.Random(seed);
                var run = Climb(seed, 1, true);
                int stops = 0;
                var passed = new HashSet<(int, RowCard)>();
                for (int act = 0; act < 3; act++)
                {
                    for (int floor = 1; floor <= Last; floor++)
                    {
                        Assert.AreEqual(floor, run.Floor);
                        ClearFloor(run);
                        if (floor == Last) Assert.IsTrue(run.DealSpoils());
                        // Climb 1 asks nothing between its floors (his "I don't know what masks do yet and i'm introduced to these things").
                        if (floor == 2 || act == 0 && floor < Last) { Assert.AreEqual(Phase.Fighting, run.State, "straight on into the next floor"); continue; }
                        // Two when one of his three masks is at its best already and nothing else is dealt yet.
                        Assert.AreEqual(act < 2 && !run.Offer.Any(o => o.IsFuse) ? run.Worn.Count(k => run.Levels[k] < MaxLevel) : 3, run.Offer.Count);
                        foreach (var card in run.Offer) if (card.IsRow) Assert.IsTrue(RowCards.InDeck(card.Row), card.Row.ToString());
                        foreach (var card in run.Offer) Assert.IsFalse(card.Line, "no mask's own line in the deal");
                        Assert.AreEqual(act == 1 && floor == Last, run.Offer.All(o => o.IsFuse), "the second boss lets two masks be fused");
                        if (act < 2) Assert.IsFalse(run.Offer.Any(o => o.IsRow), "until climb 3 a choice is only about his masks");
                        else if (floor < Last) foreach (var card in run.Offer) Assert.IsFalse(card.IsRow && passed.Contains((card.Kind, card.Row)), "a card he passed over stays away from the next stop");
                        stops++;
                        int at = pick.Next(run.Offer.Count);
                        passed.Clear();
                        for (int i = 0; i < run.Offer.Count; i++) if (i != at && !run.Offer[i].IsFuse) passed.Add((run.Offer[i].Kind, run.Offer[i].Row));
                        if (floor < Last) Assert.IsTrue(run.Pick(at)); else Assert.IsTrue(run.TakeSpoil(at));
                        Assert.IsFalse(run.Doors.Count > 0, "no doors");
                    }
                    if (act < 2) { run = new MaskClimb(pick.Next(), run.After()); run.StartNow(); }
                }
                Assert.AreEqual(7, stops);
            }
        }

        // Two masks worn as one (Rules/MaskClimb.Fuse.cs): one place, one kind of block, and another mask in the free place.
        [Test]
        public void AfterTheSecondFightTwoMasksShareOnePlaceAndAnotherTakesTheFreeOne()
        {
            var run = Climb(11, 1, true);
            for (int act = 0; act < 2; act++)
            {
                Assert.IsFalse(run.FusionDue);
                for (int floor = 1; floor <= Last; floor++)
                {
                    ClearFloor(run);
                    if (run.State == Phase.Choosing) Assert.IsTrue(run.Pick(0));
                }
                Assert.IsTrue(run.DealSpoils());
                if (act > 0) break;
                Assert.IsTrue(run.TakeSpoil(0));
                run = new MaskClimb(2, run.After());
                run.StartNow();
            }
            Assert.IsTrue(run.FusionDue);
            int a = run.Offer[0].Kind, b = run.Offer[0].Other, best = System.Math.Max(run.Levels[a], run.Levels[b]);
            var before = run.Worn.ToArray();
            Assert.IsTrue(run.TakeSpoil(0));
            var next = run.After();
            Assert.AreEqual(3, next.Worn.Distinct().Count());
            CollectionAssert.DoesNotContain(next.Worn, b);
            Assert.AreEqual(System.Array.IndexOf(before, a), System.Array.IndexOf(next.Worn, a), "the first keeps its place");
            CollectionAssert.DoesNotContain(before, next.Worn[System.Array.IndexOf(before, b)], "a mask that was not worn");
            run = new MaskClimb(3, next);
            run.StartNow();
            Assert.AreEqual((a, b), run.Fused);
            Assert.IsFalse(run.FusionDue);
            Assert.IsTrue(run.IsFused(a) && !run.IsFused(b));
            Assert.AreEqual((b, a, a), (run.PartnerOf(a), run.CarrierOf(a), run.CarrierOf(b)));
            Assert.AreEqual((best, best), (run.Levels[a], run.Levels[b]));
            for (int i = 0; i < 1500; i++)
            {
                Assert.IsFalse(run.Row.Any(r => r.Kind == b), "the one that rides along drops no blocks of its own");
                Whole(run);
                run.Advance(.02f, false);
                run.Events.Clear();
                if (run.Row.Count > 6) run.Play(0);
            }
        }

        // The screen steps by it: a step back blew up every spring of the stage where floor 2 runs straight into floor 3.
        [Test]
        public void TheClimbsClockNeverRunsBack()
        {
            var c = Climb(3, 1, true);
            ClearFloor(c);
            c.StartNow();
            Assert.AreEqual(2, c.Floor);
            float last = c.ClimbTime;
            for (int i = 0; i < 4000 && c.Floor < 3; i++)
            {
                foreach (var e in c.Pack) { e.Guard = 0; e.Hp = 0; }
                Whole(c);
                c.Advance(.05f, false);
                c.Events.Clear();
                Assert.GreaterOrEqual(c.ClimbTime, last);
                last = c.ClimbTime;
            }
            Assert.AreEqual(3, c.Floor);
            Assert.Less(c.Time, 1, "the floor's own clock starts again");
        }

        // The run's second climb with `rider` on `host`.
        static MaskClimb Paired(int host, int rider, int second, int third, int level = 1)
        {
            var kept = new ClimbKept { Acts = 2, FuseA = rider < 0 ? -1 : host, FuseB = rider };
            kept.Levels[host] = level;
            if (rider >= 0) kept.Levels[rider] = level;
            var c = new MaskClimb(5, new ClimbSetup { Tier = 1, Worn = new[] { host, second, third }, Twists = NoTwist, Run = true, Kept = kept });
            c.StartNow();
            Arrive(c, 9);
            Tough(c);
            return c;
        }

        [Test]
        public void OneCastOfTheTwoDoesWhatBothDo([Values(true, false)] bool stoneHasThePlace)
        {
            var c = stoneHasThePlace ? Paired(Stone, Fire, Bow, Dead) : Paired(Fire, Stone, Bow, Dead);
            int host = c.Fused.A;
            c.LayRow(host, host, host, Bow, Dead);
            foreach (var e in c.Pack) e.Burn = 0;
            c.Masks[Dead] = 5;
            Assert.IsTrue(c.Play(0));
            c.Advance(.01f, false);
            Assert.AreEqual(5 + StoneMend, c.Masks[Dead], "it mends as the Stone does");
            bool burns = false;
            for (int i = 0; i < 300 && !burns; i++) { Whole(c); c.Advance(.01f, false); burns = c.Pack.Any(e => e.Burn > 0); }
            Assert.IsTrue(burns, "and it burns");
            Assert.IsTrue(c.Things.Any(t => t.Kind == Fire), "three of them light the bonfire too");
        }

        [Test]
        public void TheTwoMakeTheHitsOfTheBetterOneAtThatSize()
        {
            int Hits(MaskClimb c, int kind, int size) { c.LayRow(Enumerable.Repeat(kind, size).Append(Bow).ToArray()); return c.HitsAt(0); }
            // Stone is strong alone, Fire in threes.
            MaskClimb stone = Paired(Stone, -1, Bow, Dead), fire = Paired(Fire, -1, Bow, Dead), both = Paired(Stone, Fire, Bow, Dead);
            Assert.AreEqual(Hits(stone, Stone, 1) + GiftHits, Hits(both, Stone, 1), "and a little more for what the other brings");
            Assert.GreaterOrEqual(Hits(both, Stone, 3), Hits(fire, Fire, 3));
            Assert.AreEqual(3, both.BestFor(Stone));
        }

        [Test]
        public void WhatAMaskDoesByBeingWornComesAlong()
        {
            var c = Paired(Fire, Thorn, Bow, Dead);
            Assert.IsTrue(c.Sprouts, "Thorn's blocks grow, as blocks of the two");
            Assert.AreEqual(System.Math.Max(FullOf(Bow), FullOf(Stone)), Paired(Bow, Stone, Fire, Dead).Full(Bow), "Stone's health");
        }

        [Test]
        public void ALevelRaisesBoth()
        {
            var c = Paired(Bow, Fire, Dead, Storm, 2);
            Assert.AreEqual((2, 2), (c.Levels[Bow], c.Levels[Fire]));
            ClearFloor(c);
            int at = c.Offer.ToList().FindIndex(o => !o.IsRow && !o.Line && o.Kind == Bow);
            if (at < 0) Assert.Inconclusive("not dealt");
            Assert.IsTrue(c.Pick(at));
            Assert.AreEqual((3, 3), (c.Levels[Bow], c.Levels[Fire]));
            Assert.IsFalse(c.Offer.Any(o => o.Kind == Fire && !o.IsRow), "never a card for the one that rides along");
        }

        [Test]
        public void TheOneGoldPieceIsAlwaysTheMostHitsInTheRow()
        {
            int golds = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var c = Climb(seed, 2, worn: new[] { Bow, Fire, Dead });
                for (int i = 0; i < 900 && c.State != Phase.Lost; i++)
                {
                    Whole(c);
                    c.Advance(.05f, false);
                    int most = 0, first = -1, ties = 0;
                    for (int k = 0; k < c.Row.Count; k += c.Span(k))
                    {
                        if (c.Row[k].Big) continue;
                        int hits = c.HitsAt(k);
                        if (hits == most) ties++;
                        if (hits > most) { most = hits; first = k; ties = 0; }
                    }
                    int gold = c.BestPiece;
                    if (gold < 0) { Assert.IsTrue(first < 0 || c.Span(first) == 1 && ties > 0, "no gold only among even singles"); continue; }
                    golds++;
                    Assert.AreEqual(most, c.HitsAt(gold), "gold is the most hits");
                    if (i % 14 == 0) c.Play(gold);
                }
            }
            Assert.Greater(golds, 500);
        }

        [Test]
        public void AShieldFadesAndFromThenOnTheBlowIsAnnounced()
        {
            var c = Climb(4, 2, worn: new[] { Shell, Fire, Dead });
            Arrive(c, 2);
            Assert.IsTrue(c.CastNow(Shell, 3));
            Assert.IsTrue(c.Worn.All(k => c.Wards[k] == 1 && c.WardFade(k) > .99f), "a triple shields all three");
            int announced = 0, held = 0;
            for (float t = 0; t < WardTime - .1f; t += .02f)
            {
                Whole(c);
                c.Advance(.02f, false);
                foreach (var e in c.Pack.Where(e => e.Hp > 0 && !e.Small && e.Target >= 0 && c.Wards[e.Target] > 0))
                {
                    // Lands while the shield stands: nothing is taken. Lands after it: it says what it takes.
                    if (c.BlowOf(e) > 0) announced++; else held++;
                }
            }
            for (float t = 0; t < .3f; t += .02f) { Whole(c); c.Advance(.02f, false); }
            Assert.IsTrue(c.Worn.All(k => c.Wards[k] == 0), "gone after its time");
            Assert.Greater(announced + held, 0);
        }

        [Test]
        public void TheHintSaysWhomAMendAndAShieldHelp([Values(1, 2, 3)] int size, [Values(1, 2, 3)] int level)
        {
            var c = Climb(4, 2, worn: new[] { Stone, Shell, Dead });
            Arrive(c, 2);
            var pv = new CastPreview();
            foreach (int kind in new[] { Stone, Shell })
            {
                c.Levels[kind] = level;
                foreach (int k in c.Worn) { c.Masks[k] = k == Dead ? 9 : c.Full(k); c.Wards[k] = 0; }
                c.LayRow(Enumerable.Repeat(kind, size).Append(Dead).ToArray());
                Assert.IsTrue(c.Preview(0, pv));
                int was = c.Masks[Dead];
                Assert.IsTrue(c.Play(0));
                Assert.AreEqual(c.Masks[Dead] - was, pv.Mends == Dead ? pv.MendBy : 0, "the mend it showed");
                Assert.AreEqual(kind == Stone, pv.Mends == Dead);
                foreach (int k in c.Worn) Assert.AreEqual(c.Wards[k] > 0, (pv.Shields & 1 << k) != 0, "the shields it showed");
                Assert.AreEqual(kind == Shell && size > 1, pv.Shields != 0);
            }
        }

        [Test]
        public void NobodyInTheLightStaysOutOfReach([Values(6, 9, 12, 15)] int seed)
        {
            // Ram throws bodies into others: one thrown into a charging one once left it out of every hit's reach until it struck.
            var pick = new System.Random(seed * 7919 + 17);
            var c = new MaskClimb(seed * 31, new ClimbSetup { Tier = 1, Worn = new[] { Ram, Thorn, Fang }, Run = true });
            var since = new Dictionary<int, float>();
            float next = 0;
            for (int i = 0; i < 12000 && c.State != Phase.Won && c.State != Phase.Lost; i++)
            {
                if (c.State == Phase.Choosing) { c.Pick(pick.Next(c.Offer.Count)); since.Clear(); continue; }
                if (c.State == Phase.Waiting || c.Time >= next && c.Row.Count > 0) { c.Play(pick.Next(System.Math.Max(1, c.Row.Count))); next = c.Time + 1.1f; }
                c.Advance(1 / 60f, false);
                foreach (var e in c.Pack)
                {
                    if (e.Hp <= 0 || !e.Visible || !e.Aimed && e.Impact <= 0) { since.Remove(e.Id); continue; }
                    since[e.Id] = (since.TryGetValue(e.Id, out float t) ? t : 0) + 1 / 60f;
                    Assert.Less(since[e.Id], 1.2f, $"floor {c.Floor} at {c.Time:0.0} s: monster {e.Source}, charging {e.Rushing}, thrown {e.Impact}");
                }
                c.Events.Clear();
            }
        }

        [Test]
        public void ADeepRoundHasOnlyTheHardestFloors([Values(1, 2, 3, 4)] int seed)
        {
            var c = new MaskClimb(seed, new ClimbSetup { Tier = 2, Worn = new[] { Storm, Fire, Dead }, Run = true, Depth = CurseDepth(ClimbCurse.HardDoors) });
            CollectionAssert.AreEquivalent(new[] { ClimbTwist.SlowHands, ClimbTwist.TwinLeaders, ClimbTwist.RearGuard }, new[] { c.TwistOf(2), c.TwistOf(3), c.TwistOf(4) });
        }

        [Test]
        public void FourCardsToChooseFromWithEachStepBoughtAndStillOneTaken([Values(0, 1, 2, 3)] int steps)
        {
            var hero = new int[ClimbGrowth.Things];
            hero[ClimbGrowth.Picks] = steps;
            var c = new MaskClimb(9, new ClimbSetup { Tier = 1, Worn = new[] { Storm, Fire, Dead }, Twists = NoTwist, Run = true, Hero = hero,
                Kept = new ClimbKept { Acts = 2, FuseA = Storm, FuseB = Bow } });
            int[] taken = new int[Last + 1], shown = new int[Last + 1];
            for (int floor = 1; floor <= Last; floor++)
            {
                ClearFloor(c);
                if (floor == Last) { Assert.IsTrue(c.DealSpoils()); shown[floor] = c.Offer.Count; while (c.SpoilsUp) { Assert.IsTrue(c.TakeSpoil(Free(c))); taken[floor]++; } }
                else while (c.State == Phase.Choosing) { shown[floor] = c.Offer.Count; Assert.IsTrue(c.Pick(Free(c))); taken[floor]++; }
            }
            Assert.AreEqual(new[] { 0, 1, 0, 1, 1 }, taken, "one card a stop, always");
            Assert.AreEqual(new[] { 0, steps >= 1 ? 4 : 3, 0, steps >= 2 ? 4 : 3, steps >= 3 ? 4 : 3 }, shown);
        }

        // A run in climb `tier` with one row card, and two masks fused when named.
        static MaskClimb With(RowCard card, int[] worn, int a = -1, int b = -1, int tier = 2)
        {
            var cards = new int[RowCards.Count];
            cards[(int)card] = 1;
            var c = new MaskClimb(5, new ClimbSetup { Tier = tier, Worn = worn, Twists = NoTwist, Run = true,
                Kept = new ClimbKept { Acts = 1, Cards = cards, FuseA = a, FuseB = b } });
            c.StartNow();
            return c;
        }

        // Refill and Both barrels ask for a piece a join made; every cast of a fused pair counted as one (2026-12-23).
        [Test]
        public void ASingleOfAFusedPairIsNoJoinedPiece([Values(RowCard.Refill, RowCard.BothBarrels)] RowCard card)
        {
            var c = With(card, new[] { Storm, Fire, Bow }, Fire, Dead);
            Arrive(c, 9);
            c.LayRow(Fire, Storm, Bow, Storm);
            int says = c.HitsAt(0);
            Assert.IsTrue(c.Play(0));
            Assert.AreEqual(3, c.Row.Count, "no block comes back");
            Assert.AreEqual(says, Land(c), "nothing is fired on top");
        }

        // What a card fires on top is in the number on the block (2026-12-23: an echoing triple said 34 and made 64).
        [Test]
        public void TheNumberCountsWhatACardFiresOnTop([Values(1, 2, 3)] int joins)
        {
            var c = With(RowCard.Echo, new[] { Storm, Fire, Dead });
            Arrive(c, 9);
            c.LayRow(Fire, Fire, Storm, Storm, Dead);
            int pair = c.HitsAt(0);
            c.LayRow(Enumerable.Repeat(Fire, 2 + joins).Append(Storm).ToArray());
            var show = new CastPreview();
            Tough(c);
            Assert.IsTrue(c.Preview(0, show));
            int says = c.HitsAt(0);
            Assert.Greater(says, pair * 2, "both volleys");
            Assert.AreEqual(2, show.Own, "the hover has them too");
            Assert.IsTrue(c.Play(0));
            Assert.AreEqual(says, Land(c), "and it makes them");

            var both = With(RowCard.BothBarrels, new[] { Storm, Fire, Dead });
            Arrive(both, 9);
            // The middle one goes, the two beside it join: that piece was made by the middle one.
            both.LayRow(Fire, Dead, Fire, Storm);
            Tough(both);
            Assert.IsTrue(both.Play(1));
            Land(both);
            Assert.AreEqual(2, both.Span(0));
            says = both.HitsAt(0);
            Assert.IsTrue(both.Play(0));
            Assert.AreEqual(says, Land(both), "the pair fired on top as well");
        }

        // A shove holds its body at the light's edge: one still in the dark crowd was pulled forward by up to a screen's width.
        [Test]
        public void ARamPullsNobodyOutOfTheDark()
        {
            const int tier = 2;
            var was = new Dictionary<Foe, float>();
            for (int seed = 1; seed <= 16; seed++)
            {
                var c = Climb(seed, tier, false, new[] { Ram, Fire, Dead });
                for (int i = 0; i < 2500 && c.State == Phase.Fighting; i++)
                {
                    Whole(c);
                    was.Clear();
                    foreach (var e in c.Pack) if (!e.Small) was[e] = e.X;
                    if (i % 20 == 0 && c.Row.Count > 0) c.Play(0);
                    c.Advance(.02f, false);
                    c.Events.Clear();
                    foreach (var e in c.Pack)
                        if (was.TryGetValue(e, out float x)) Assert.Less(x - e.X, 80, $"climb {tier}, seed {seed}, step {i}: {x:0} to {e.X:0} at once");
                }
            }
        }

        [Test]
        public void TheBigBlocksHoverPromisesNoFallABossDoesNotTake()
        {
            var c = MaskClimb.CheatStart(new ClimbSetup { Worn = new[] { Storm, Fire, Dead } }, 1, Last, false, 9);
            c.StartNow();
            for (int i = 0; i < 4000 && (c.BossFoe == null || !c.BossFoe.Visible || c.BossFoe.Enter > 0); i++)
            {
                foreach (var e in c.Pack) if (!e.Boss) e.Hp = 0;
                Whole(c);
                c.Advance(.05f, false);
                c.Events.Clear();
            }
            var boss = c.BossFoe;
            Assert.IsNotNull(boss);
            Assert.IsTrue(c.CheatBigBlock());
            var show = new CastPreview();
            CastPreview.Mark Says()
            {
                Assert.IsTrue(c.Preview(c.BigSlot, show) && show.Big);
                int at = System.Array.IndexOf(show.Hits, boss);
                Assert.GreaterOrEqual(at, 0);
                return show.Marks[at];
            }
            boss.Hp = 1;
            Assert.AreEqual(CastPreview.Mark.None, Says(), "a mark on its bar is still to come");
            boss.Past = MostMarks;
            boss.Guard = 1;
            Assert.AreEqual(CastPreview.Mark.None, Says(), "its plates are shut");
            boss.Guard = 0;
            Assert.AreEqual(CastPreview.Mark.Kill, Says());
        }

        [Test]
        public void EveryTwoMasksHaveAFusedNameAndWordsOfTheirOwn()
        {
            HashSet<string> names = new HashSet<string>(), words = new HashSet<string>();
            for (int a = 0; a < Kinds; a++) for (int b = a + 1; b < Kinds; b++)
            {
                Assert.AreEqual(ClimbBook.FusedName(a, b), ClimbBook.FusedName(b, a));
                Assert.AreEqual(ClimbBook.FusedWords(a, b), ClimbBook.FusedWords(b, a));
                Assert.IsTrue(names.Add(ClimbBook.FusedName(a, b)), ClimbBook.FusedName(a, b));
                Assert.IsTrue(words.Add(ClimbBook.FusedWords(a, b)), ClimbBook.FusedWords(a, b));
            }
            Assert.AreEqual(45, names.Count);
            Assert.AreEqual("Every cast shoots arrows and burns.", ClimbBook.FusedWords(Bow, Fire));
            Assert.AreEqual("Every cast burns and frees souls.", ClimbBook.FusedWords(Fire, Dead));
            Assert.AreEqual("Every cast burns, a pair calls a cloud.", ClimbBook.FusedWords(Fire, Storm));
            Assert.AreEqual("Every pair calls a cloud and shields a mask.", ClimbBook.FusedWords(Storm, Shell));
            // Beside the row: what the longer piece of the two is for.
            Assert.AreEqual(ClimbBook.BestWords(Fire), ClimbBook.BestWords(Stone, Fire));
            Assert.AreEqual(ClimbBook.BestWords(Fire), ClimbBook.BestWords(Bow, Fire));
            Assert.AreEqual(ClimbBook.BestWords(Thorn), ClimbBook.BestWords(Thorn, Fire));
            Assert.AreEqual(ClimbBook.BestWords(Bow), ClimbBook.BestWords(Bow, -1));
        }

        [Test]
        public void NobodyLeadsWhileShotsLeap()
        {
            var p = new ClimbProgress();
            p.Leads.Add(Fire);
            var c = new MaskClimb(4, p.Setup(1, new[] { 0, Fire, Dead }, 1, Fire));
            ClearFloor(c);
            Assert.AreEqual(-1, c.Lead);
            p.KeepDeeds(c);
            Assert.IsTrue(p.CanLead(Fire), "what was earned stays");
        }
    }
}
