using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The three fights the third climb begins with (Rules/RoadClimbs.cs, Own; 2026-12-27, the designer's "Build them"): a crowd each that has a name, shown before
    /// he decides who goes.</summary>
    public class ClimbRoadOwnTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Hyena = 10;
        const double Tick = 1 / 60.0;
        static RoadStop Own(int fight, int climb = 2) => RoadClimbs.Stop(fight, climb);
        static RoadFight Of(RoadStop stop, int seed = 3, params int[] team) => new RoadFight(team.Length > 0 ? team.Select(RoadKits.Of).ToArray() : null, stop, seed, Enumerable.Repeat(9, RoadKits.Kinds).ToArray()) { Safe = true };
        static List<RoadUnit> Coats(RoadFight f) => f.Foes.Where(u => u.Kind == RoadKits.Coat && !u.Down && u.Topples <= 0).ToList();

        [Test]
        public void OnlyFromTheThirdClimbOn()
        {
            for (int climb = 0; climb < 6; climb++)
                for (int i = 0; i < 10; i++)
                {
                    var stop = Own(i, climb);
                    Assert.AreEqual(climb >= 2 && i < 3 ? i + 1 : 0, stop.Named, $"climb {climb + 1}, fight {i + 1}");
                    Assert.AreEqual(RoadKits.Road[i].Named, 0);
                    if (stop.Named == 0) continue;
                    Assert.AreEqual(RoadGains.Levels, stop.Level);
                    Assert.AreEqual(0, stop.Dull.Length, "nobody is resisted there: it is their crowd that asks");
                    Assert.Less(stop.Hard, 0);
                    Assert.IsFalse(stop.Fast);
                }
        }

        [Test]
        public void EachClimbTheyAreAsMuchHarderAsTheOthers()
        {
            for (int climb = 3; climb < 6; climb++)
                for (int i = 0; i < 3; i++)
                {
                    double more = (1 + .25 * (climb - 1)) / (1 + .25 * (climb - 2));
                    Assert.AreEqual(Own(i, climb - 1).Strong * more, Own(i, climb).Strong, 1e-6);
                    Assert.AreEqual(Own(i, climb - 1).Crowd * more, Own(i, climb).Crowd, 1e-6);
                }
            // Asked twice it is no harder: each time a copy, never the list itself.
            Assert.AreEqual(Own(0, 4).Strong, Own(0, 4).Strong, 1e-9);
            Assert.AreEqual(4.6, Own(0).Strong, 1e-9);
            Assert.AreNotSame(Own(0), Own(0));
        }

        [Test]
        public void ACoatForEveryThreeOfThem()
        {
            var f = Of(Own(0), 3, Stone, Fire, Bow);
            var brought = new List<int>();
            int seen = 0, waves = 0;
            for (int i = 0; i < 60 * 200 && !f.Won; i++)
            {
                f.Step(Tick);
                f.Events.Clear();
                if (i % 20 == 0 && f.Row.Count > 0) f.Play(f.Row[0].Id);
                if (f.Waves > waves) { waves = f.Waves; brought.Add(f.Foes.Skip(seen).Count(u => u.Kind == RoadKits.Coat)); }
                seen = f.Foes.Count;
            }
            Assert.IsTrue(f.Won);
            CollectionAssert.AreEqual(new[] { 2, 3, 3, 4, 4, 4, 5, 5, 5 }, brought);
            Assert.AreEqual(f.Many, f.Fell);
        }

        /// <summary>One behind the other like people in a queue: no two stand in one another, and none before the other's face.</summary>
        [Test]
        public void TheyStandInARowWithRoomBetweenThem([Values(1, 2, 3)] int seed)
        {
            var f = Of(new RoadStop { Coat = true, Waves = new[] { Own(0).Waves[8] } }, seed);
            for (int i = 0; i < 60 * 14; i++) { foreach (var h in f.Heroes) h.Cool = 9; f.Step(Tick); f.Events.Clear(); }
            var row = Coats(f).OrderBy(u => u.X).ToList();
            Assert.AreEqual(5, row.Count);
            for (int i = 1; i < row.Count; i++)
            {
                Assert.Greater(row[i].X - row[i - 1].X, 60, "room between them");
                Assert.Greater(System.Math.Abs(row[i].Lane - row[i - 1].Lane), .5, "a step further back or nearer than the one before it");
            }
            Assert.Less(row[4].X - row[0].X, 420, "and all of them are in the picture");
        }

        [Test]
        public void ThreeOfThemReachTheOneInFront()
        {
            var f = Of(new RoadStop { Coat = true, Waves = new[] { Own(0).Waves[8] } });
            var bit = new HashSet<int>();
            for (int i = 0; i < 60 * 20; i++)
            {
                foreach (var h in f.Heroes) h.Cool = 9;
                f.Step(Tick);
                f.Events.Clear();
                foreach (var u in Coats(f)) if (u.Doing == RoadAct.Blow) bit.Add(u.Id);
            }
            Assert.AreEqual(3, bit.Count);
        }

        /// <summary>The giant calls them one by one, and a wave can be a long one: also then no two stand in one another.</summary>
        [Test]
        public void WhoeverComesLaterFindsAPlaceOfItsOwn([Values(false, true)] bool called)
        {
            var stop = called ? new RoadStop { Coat = true, Help = Own(2).Help, HelpEvery = 1, HelpMost = 12, Waves = new[] { new[] { (RoadKits.Thornheart, 1) } } }
                : new RoadStop { Coat = true, Waves = new[] { Enumerable.Repeat((RoadKits.Bandit, 3), 12).ToArray() } };
            var f = Of(stop);
            for (int i = 0; i < 60 * 40; i++) { foreach (var h in f.Heroes) h.Cool = 9; f.Step(Tick); f.Events.Clear(); }
            var row = Coats(f).OrderBy(u => u.X).ToList();
            Assert.AreEqual(12, row.Count);
            for (int i = 1; i < row.Count; i++)
            {
                Assert.Greater(row[i].X - row[i - 1].X, 60, "room between them, the last ones too");
                Assert.Greater(System.Math.Abs(row[i].Lane - row[i - 1].Lane), .5, "a step further back or nearer than the one before it");
            }
            if (called) foreach (var u in row) Assert.Greater(u.Lane, f.Boss.Lane, "none behind the giant, where nobody would see it");
        }

        /// <summary>A wave comes while the last ones of the one before it are still on their way: they run into one another, and yet no two neighbours stand in one line.</summary>
        [Test]
        public void AWaveThatRunsIntoTheLastOneStandsApartToo([Values(3, 4)] int fell, [Range(.8, 2.6, .3)] double after)
        {
            var wave = Enumerable.Repeat((RoadKits.Bandit, 3), 5).ToArray();
            var f = Of(new RoadStop { Coat = true, Waves = new[] { wave, wave } });
            void Step() { foreach (var h in f.Heroes) h.Cool = 9; f.Step(Tick); f.Events.Clear(); }
            while (f.Waves == 0) Step();
            double came = f.Time;
            while (f.Time < came + after) Step();
            // The first ones fall early, so the next wave comes early.
            foreach (var u in Coats(f).OrderBy(u => u.X).Take(fell)) u.Down = true;
            for (int i = 0; i < 60 * 12 && f.Waves < 2; i++) Step();
            Assert.AreEqual(2, f.Waves);
            void Apart(string when)
            {
                var row = Coats(f).OrderBy(u => u.X).ToList();
                Assert.AreEqual(10 - fell, row.Count, when);
                for (int i = 1; i < row.Count; i++) Assert.Greater(System.Math.Abs(row[i].Lane - row[i - 1].Lane), .3, when + ": a step further back or nearer than the one before it");
            }
            Apart("as they come");
            for (int i = 0; i < 60 * 10; i++) Step();
            Apart("as they stand");
        }

        /// <summary>Nobody strikes from where he cannot reach: the third coat stands farther back than anybody else who strikes when raccoons run loose before it.</summary>
        [Test]
        public void EveryBlowOfTheirsReaches()
        {
            var f = new RoadFight(null, new RoadStop { Coat = true, Waves = new[] { new[] { (RoadKits.Bandit, 3), (RoadKits.Bandit, 3), (RoadKits.Bandit, 3), (RoadKits.Bandit, 2), (RoadKits.Bandit, 1) } } }, 3);
            foreach (var h in f.Heroes) h.Hp = h.MaxHp = 1e9;
            void Step() { foreach (var h in f.Heroes) h.Cool = 9; f.Step(Tick); }
            while (f.Foes.Count == 0) Step();
            var coats = Coats(f);
            Assert.AreEqual((3, 6), (coats.Count, f.Foes.Count));
            double line = f.Front.X + f.Front.Wide;
            foreach (var u in f.Foes) { u.X = line + (coats.Contains(u) ? 300 + 100 * coats.IndexOf(u) : 60); u.Cool = 0; }
            var last = coats[2];
            int blows = 0;
            for (int i = 0; i < 60 * 12; i++)
            {
                f.Events.Clear();
                double before = f.Took[RoadKits.Coat];
                foreach (var u in f.Foes) if (u != last) u.Cool = 9;
                Step();
                if (!f.Events.Any(e => e.Cue == RoadCue.Blow && e.Who == last.Id)) continue;
                blows++;
                Assert.Greater(last.X - last.Wide - f.Front.X - f.Front.Wide, 235, "it stands that far back");
                Assert.Greater(f.Took[RoadKits.Coat], before);
            }
            Assert.Greater(blows, 2);
        }

        /// <summary>Whoever stands at the head of the queue walks up to the three and never stops on the way.</summary>
        [Test]
        public void TheFirstInTheQueueNeverStandsStillFarOff([Values(20, 22, 30, 32)] int number)
        {
            var f = Of(Own(number % 10, number / 10), 2, Stone, Frost, Thorn);
            double still = 0, most = 0, was = 0;
            int who = -1;
            for (int i = 0; i < 60 * 240 && !f.Won; i++)
            {
                f.Step(Tick);
                f.Events.Clear();
                if (i % 60 == 0 && f.Row.Count > 0) f.Play(f.Row[i / 60 * 7 % f.Row.Count].Id);
                var first = f.Foes.Where(u => !u.Down && u.Eaten == null && u.Of.HeavyEvery <= 0).OrderBy(u => u.X - u.Wide).FirstOrDefault();
                bool stands = first != null && first.Of.Coat > 0 && first.Id == who && System.Math.Abs(first.X - was) < 1e-6 && first.Topples <= 0 && first.Ice <= 0 && first.Doing == RoadAct.None
                    && first.X - first.Wide - f.Front.X - f.Front.Wide > first.Of.Reach + 20;
                still = stands ? still + Tick : 0;
                most = System.Math.Max(most, still);
                (who, was) = first == null ? (-1, 0) : (first.Id, first.X);
            }
            Assert.IsTrue(f.Won);
            Assert.Less(most, .6);
        }

        [Test]
        public void TheGiantCallsUntilSoManyStandThere()
        {
            var f = Of(Own(2));
            int most = 0, came = 0;
            for (int i = 0; i < 60 * 60; i++)
            {
                foreach (var h in f.Heroes) h.Cool = 9;
                f.Step(Tick);
                f.Events.Clear();
                if (f.Boss == null) { came = f.Foes.Count(u => u.Kind == RoadKits.Coat); continue; }
                most = System.Math.Max(most, Coats(f).Count);
            }
            Assert.AreEqual(5, most);
            Assert.AreEqual(5, came, "two and three of them walk before him");
        }

        [Test]
        public void HeCallsAgainAsTheyFall()
        {
            var f = Of(Own(2), 3, Stone, Frost, Bow);
            for (int i = 0; i < 60 * 120 && f.Boss == null; i++) { f.Step(Tick); f.Events.Clear(); if (i % 20 == 0 && f.Row.Count > 0) f.Play(f.Row[0].Id); }
            Assert.IsNotNull(f.Boss);
            f.Boss.Hp = f.Boss.MaxHp = 1e9;
            int before = f.Foes.Count(u => u.Kind == RoadKits.Coat);
            for (int i = 0; i < 60 * 30; i++) { f.Step(Tick); f.Events.Clear(); if (i % 20 == 0 && f.Row.Count > 0) f.Play(f.Row[0].Id); }
            Assert.GreaterOrEqual(f.Foes.Count(u => u.Kind == RoadKits.Coat) - before, 6);
        }

        [Test]
        public void TheOldGiantsCallAsOftenAsBefore()
        {
            foreach (var stop in RoadKits.Road.Where(s => s.Help != null))
            {
                Assert.AreEqual(0, stop.HelpMost);
                var f = new RoadFight(null, new RoadStop { Face = stop.Face, Help = stop.Help, HelpEvery = stop.HelpEvery, Waves = new[] { stop.Waves[stop.Waves.Length - 1] } }, 3) { Safe = true };
                for (int i = 0; i < 60 && f.Boss == null; i++) f.Step(Tick);
                int each = stop.Help.Sum(h => h.many), had = f.Foes.Count;
                for (int i = 0; i < 60 * (stop.HelpEvery * 4 + .5); i++) { foreach (var h in f.Heroes) h.Cool = 9; f.Step(Tick); f.Events.Clear(); }
                Assert.AreEqual(4 * each, f.Foes.Count - had, "fight with the face " + stop.Face);
            }
        }

        [Test]
        public void TheyEndWhateverHappens([Values(20, 21, 22, 30, 31, 32)] int number)
        {
            for (int seed = 1; seed <= 2; seed++)
            {
                var f = Of(Own(number % 10, number / 10), seed, Stone, seed == 1 ? Hyena : Frost, Thorn);
                for (int i = 0; i < 60 * 240 && !f.Won; i++)
                {
                    f.Step(Tick);
                    f.Events.Clear();
                    if (i % 50 == 0 && f.Row.Count > 0) f.Play(f.Row[i / 50 * 7 % f.Row.Count].Id);
                }
                Assert.IsTrue(f.Won, "seed " + seed);
                Assert.IsTrue(f.Foes.TrueForAll(u => u.Down && u.Eaten == null));
                if (f.Boss == null) Assert.AreEqual(f.Many, f.Fell);
            }
        }

        /// <summary>The map says "about 109" before he goes: so much it is, and where a giant's helpers bring some of it never less (the longer he stands, the more of them come).</summary>
        [Test]
        public void TheMapSaysAboutWhatTheyPay([Values(0, 1, 2)] int fight)
        {
            var f = Of(Own(fight), 3, Stone, Frost, Thorn);
            for (int i = 0; i < 60 * 240 && !f.Won; i++)
            {
                f.Step(Tick);
                f.Events.Clear();
                if (i % 60 == 0 && f.Row.Count > 0) f.Play(f.Row[0].Id);
            }
            Assert.IsTrue(f.Won);
            if (fight < 2) Assert.AreEqual(RoadKits.Pays(Own(fight)), f.Paper, 1);
            else Assert.Greater(f.Paper, RoadKits.Pays(Own(fight)) - 25, $"after {f.Time:0} s");
        }

        [Test]
        public void WhoComesIsToldWithTheCoatsAndTheHelpers()
        {
            CollectionAssert.AreEqual(new[] { RoadKits.Bandit, RoadKits.Coat }, Own(0).Comes());
            CollectionAssert.AreEqual(new[] { RoadKits.Boar, RoadKits.Tadpole }, Own(1).Comes());
            CollectionAssert.AreEqual(new[] { RoadKits.Bandit, RoadKits.Thornheart, RoadKits.Coat }, Own(2).Comes());
        }

        [Test]
        public void WithAllTenWonTheNextClimbsFirstOneWaits()
        {
            var gains = new RoadGains { Climb = 1, Won = 10 };
            Assert.IsTrue(gains.Top);
            Assert.AreEqual(RoadClimbs.Coats, gains.Waiting.Named, "said wherever the next fight is said, before the climb is begun");
            Assert.IsTrue(gains.Again());
            Assert.AreEqual(RoadClimbs.Coats, gains.Waiting.Named);
            gains.Won = 1;
            Assert.AreEqual(RoadClimbs.Boars, gains.Waiting.Named);
            gains.Won = 3;
            Assert.AreEqual(0, gains.Waiting.Named);
            Assert.AreEqual(0, new RoadGains { Won = 10 }.Waiting.Named, "the second climb has none");
            Assert.AreEqual(RoadKits.Mammoth, new RoadGains { Won = 10, Beyond = 1 }.Waiting.Face, "all fights open: the mountain");
        }

        [Test]
        public void EachHasANameThatFitsOnTheBanner()
        {
            for (int i = 0; i < 10; i++)
            {
                string name = RoadCrowd.Name(Own(i));
                Assert.AreEqual(i < 3, name != null);
                Assert.IsNull(RoadCrowd.Name(RoadKits.Road[i]));
                if (name != null) Assert.LessOrEqual(name.Length, 20);
            }
            CollectionAssert.AreEqual(new[] { "Raccoons", "Boars", "Thornheart", "Boar" }, Enumerable.Range(0, 4).Select(i => RoadDock.Foe(Own(i))), "on the map's plates");
        }

        [Test]
        public void ADayGoesByOnTheWayToEachGiant()
        {
            var day = new[] { RoadStage.Hour.Morning, RoadStage.Hour.Noon, RoadStage.Hour.Late, RoadStage.Hour.Dusk, RoadStage.Hour.Night };
            for (int i = 0; i < 10; i++)
            {
                var stop = RoadKits.Road[i];
                Assert.AreEqual(stop.Around ? RoadStage.Hour.Late : day[i % 5], RoadStage.HourOf(i, stop), $"fight {i + 1}: the round deck was painted for the late sun and keeps it");
                Assert.AreEqual(RoadKits.Foes[stop.Face].Boss, RoadStage.HourOf(i, stop) == RoadStage.Hour.Night, $"fight {i + 1}: night is the giants' own");
            }
            CollectionAssert.AreEqual(new[] { RoadStage.Hour.Mist, RoadStage.Hour.Late, RoadStage.Hour.Night }, Enumerable.Range(0, 3).Select(i => RoadStage.HourOf(i, Own(i))), "the third climb's own crowds");
            Assert.AreEqual(RoadStage.Hour.Late, RoadStage.HourOf(10, RoadKits.At(10)), "the mountain has a sky of its own");
        }
    }
}
