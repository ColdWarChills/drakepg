using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The Revenant's trick (Rules/RoadHelmet.cs, the designer's "do more of those", 2026-12-25): struck while its ring is gold, or by three joined, its helmet
    /// sits back to front and its blow comes down on its own; struck earlier by less, the ring only breaks. The Toad has the same golden moment.</summary>
    public class ClimbRoadHelmetTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;
        const double Tick = 1 / 60.0;

        static void Quiet(RoadFight f) { foreach (var h in f.Heroes) h.Cool = 999; }
        static void Run(RoadFight f, double seconds) { for (int i = 0; i < seconds * 60; i++) { Quiet(f); f.Step(Tick); } }
        static int Use(RoadFight f, int seat, int size)
        {
            f.Row.Clear();
            int id = 9000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < size; i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = seat });
            Quiet(f);
            return f.Play(id);
        }

        static RoadFight Against(int[] team, int level = 9, bool around = false, int[] arms = null, int big = RoadKits.Revenant, int small = 16)
        {
            var steps = Enumerable.Repeat(level - 1, RoadKits.Kinds).ToArray();
            var f = new RoadFight(team.Select(RoadKits.Of).ToArray(), new RoadStop { Around = around, Waves = new[] { new[] { (RoadKits.Tadpole, small), (big, 1), (RoadKits.Bandit, 1) } } }, 3, steps) { Safe = true };
            for (int i = 0; i < f.Heroes.Count; i++) if (arms != null) f.Heroes[i].Arm = arms[i];
            Run(f, .3);
            return f;
        }

        /// <summary>Until its ring has so much left; five of its own stand behind it then.</summary>
        static RoadUnit Rears(RoadFight f, double left, int behind = 5)
        {
            var k = f.Foes.First(u => u.Of.HeavyEvery > 0);
            for (int i = 0; i < 1500 && !(k.Big && k.Wind - k.T <= left); i++) { Quiet(f); f.Step(Tick); }
            Assert.IsTrue(k.Big && !k.Struck, "it draws back");
            int n = 0;
            foreach (var u in f.Foes.Where(u => u.Of.Small && !u.Down).Take(behind)) { u.X = k.X + 190 + 40 * n++; u.Turn = k.Turn; }
            return k;
        }

        [Test]
        public void OnGoldItStrikesItsOwn()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var k = Rears(f, .45);
            Use(f, 2, 1);
            Run(f, .4);
            Assert.AreEqual(1, f.Broken);
            Assert.Greater(k.Wrong, 0, "its helmet sits back to front");
            Assert.AreEqual(0, f.Blunders);
            int fell = f.Fell;
            Run(f, .5);
            Assert.AreEqual(1, f.Blunders);
            Assert.GreaterOrEqual(f.Fell - fell, 5);
            Assert.AreEqual(0, f.Smashes, "and not the three");
            Run(f, 1.2);
            Assert.AreEqual(0, k.Wrong);
            Assert.IsFalse(k.Down);
        }

        [Test]
        public void EarlierOneArrowOnlyBreaksTheRing()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var k = Rears(f, 1.1);
            Use(f, 2, 1);
            Run(f, 1.5);
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual(0, f.Blunders);
            Assert.AreEqual(0, k.Wrong);
        }

        [Test]
        public void ThreeJoinedAlwaysTurnIt([Values(Bow, Frost, Ram)] int kind)
        {
            var f = Against(new[] { Stone, kind, kind == Bow ? Fire : Bow });
            Rears(f, 1.1);
            Use(f, f.Heroes.FindIndex(h => h.Kind == kind), 3);
            // In Frost's ice it stands with it, and strikes once it is out.
            Run(f, kind == Frost ? 5 : 2);
            Assert.AreEqual(1, f.Blunders);
            Assert.AreEqual(0, f.Smashes);
        }

        [Test]
        public void EvenFelledItStrikesFirst()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var k = Rears(f, .45);
            k.Hp = 1;
            Use(f, 2, 1);
            Run(f, .45);
            Assert.IsTrue(!k.Down && k.Wrong > 0, "it is still on its feet");
            int fell = f.Fell;
            Run(f, .8);
            Assert.AreEqual(1, f.Blunders);
            Assert.IsTrue(k.Down, "and then it falls");
            Assert.GreaterOrEqual(f.Fell - fell, 6);
        }

        /// <summary>Its end is sure, only its own blow is still to come: however often they freeze it, it strikes and falls. (Ice upon ice kept it standing there for half a minute, untouchable.)</summary>
        [Test]
        public void NoIceHoldsUpItsLastBlow([Values(1, 2, 3)] int size, [Values(0, 1)] int arm)
        {
            var f = Against(new[] { Frost, Fire, Bow }, arms: new[] { arm, 0, 0 });
            var k = Rears(f, .45, 0);
            foreach (var u in f.Foes.Where(u => u != k)) u.X = k.X + 200;
            k.Hp = 1;
            Use(f, 2, 1);
            for (int i = 0; i < 60 && k.Wrong <= 0; i++) Run(f, Tick);
            Assert.IsTrue(k.Wrong > 0 && !k.Down, "its end is sure, its blow is still to come");
            for (int i = 0; i < 6 && !k.Down; i++) { Use(f, 0, size); Run(f, .25); }
            Assert.IsTrue(k.Down);
            Assert.AreEqual(1, f.Blunders);
        }

        [Test]
        public void TheTalentsOnABrokenRingStillWork()
        {
            var f = Against(new[] { Stone, Frost, Bow });
            f.Heroes[1].Fork = 1;
            f.Heroes[2].Fork = 1;
            var k = Rears(f, .4);
            Use(f, 2, 1);
            Run(f, .35);
            Assert.IsTrue(f.Broken == 1 && k.Wrong > 0);
            Assert.IsTrue(f.Foes.Any(u => u.Of.Small && u.Down) || f.Fell > 0, "Ranger's ring throws those round it over");
            f = Against(new[] { Stone, Frost, Bow });
            f.Heroes[1].Fork = 1;
            k = Rears(f, .4);
            Use(f, 1, 1);
            Run(f, .2);
            Assert.IsTrue(k.Ice > 0 && k.Wrong > 0, "it stands in deep ice, the helmet askew");
        }

        [Test]
        public void AWallInTimeSendsItBackAsBefore()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var k = Rears(f, .25);
            Use(f, 0, 1);
            Run(f, .5);
            Assert.AreEqual(1, f.Sent);
            Assert.AreEqual(0, f.Blunders);
            Assert.AreEqual(0, k.Wrong);
        }

        [Test]
        public void FromAllSidesItStrikesOutwards()
        {
            var f = Against(new[] { Frost, Thorn, Bow }, around: true);
            var k = Rears(f, .45);
            Use(f, 2, 1);
            int fell = f.Fell;
            Run(f, 1);
            Assert.AreEqual(1, f.Blunders);
            Assert.GreaterOrEqual(f.Fell - fell, 5);
        }

        [Test]
        public void ThePreviewKnowsWhomItWouldStrike()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var k = Rears(f, .4);
            var behind = f.Foes.Where(u => u.Of.Small && !u.Down && u.X > k.X + 20 && u.X < k.X + 400).Select(u => u.Id).ToList();
            f.Row.Clear();
            f.Row.Add(new RoadBlock { Id = 9500, Seat = 2 });
            var hit = f.Aim(9500);
            Assert.IsTrue(hit.Contains(k.Id));
            CollectionAssert.IsSubsetOf(behind, hit.ToList());
        }

        [Test]
        public void NailedDownItStillStrikesAtOnce([Values(2, 3)] int size)
        {
            var f = Against(new[] { Stone, Fire, Bow });
            f.Heroes[2].Fork = 2;
            var k = Rears(f, .45);
            Use(f, 2, size);
            double from = -1, blow = -1;
            for (int i = 0; i < 400 && blow < 0; i++) { Quiet(f); f.Step(Tick); if (from < 0 && k.Wrong > 0) from = f.Time; if (f.Blunders > 0) blow = f.Time; }
            Assert.Less(blow - from, .7);
        }

        [Test]
        public void TheHookPilesThemUpBehindIt([Values(1, 2, 3)] int size)
        {
            var f = Against(new[] { Ram, Fire, Bow }, arms: new[] { 1, 0, 0 });
            var k = Rears(f, .45, 12);
            // The drowned are strong: only so are these left for its blow.
            double at = k.X;
            int behind = f.Foes.Count(u => u.Of.Small && !u.Down && u.X > k.X && u.X < k.X + 300);
            Assert.Greater(behind, 2);
            Use(f, 0, size);
            int fell = f.Fell;
            Run(f, .7);
            Assert.AreEqual(1, f.Blunders, "it strikes at once, not after it was dragged and dazed");
            Assert.AreEqual(at, k.X, 40, "where it stood");
            Assert.GreaterOrEqual(f.Fell - fell, size == 3 ? 12 : behind);
        }

        [Test]
        public void ThePreviewPromisesNothingForWhoeverBreaksNoRing([Values(Fire, Thorn)] int kind, [Values(1, 3)] int size, [Values(RoadKits.Revenant, RoadKits.Bogmother)] int big)
        {
            var f = Against(new[] { Stone, Fire, Thorn }, 10, big: big, small: 24);
            var k = Rears(f, .4, 0);
            // Far enough behind it that only its own trick reaches them.
            int n = 0;
            foreach (var u in f.Foes.Where(u => u != k && !u.Down)) u.X = k.X + (big == RoadKits.Revenant ? 330 : 460) + 60 * n++;
            f.Row.Clear();
            for (int i = 0; i < size; i++) f.Row.Add(new RoadBlock { Id = 9500 + i, Seat = f.Heroes.FindIndex(h => h.Kind == kind) });
            var shown = f.Aim(9500);
            f.Events.Clear();
            f.Play(9500);
            Run(f, .9);
            var struck = f.Events.Where(e => e.Cue == RoadCue.Hurt).Select(e => e.Who).Distinct().ToList();
            Assert.AreEqual(0, f.Broken);
            // (Fire's ball flies, and the small ones it fells burst one after the other: they walk on meanwhile, and one or two get away.)
            Assert.LessOrEqual(shown.Count(id => !struck.Contains(id)), kind == Fire ? 2 : 0, $"of {shown.Count} shown");
        }

        [Test]
        public void ThePreviewKnowsThatAGoldenToadBursts([Values(Bow, Fire)] int kind)
        {
            var f = Against(new[] { Stone, Fire, Bow }, 7, big: RoadKits.Toad, small: 24);
            var t = f.Foes.First(u => u.Of.Gulps > 0);
            for (int i = 0; i < 1800 && !(t.Big && t.Wind - t.T <= .4); i++) { Quiet(f); f.Step(Tick); }
            Assert.IsTrue(t.Big && t.Belly > 0);
            int n = 0;
            foreach (var u in f.Foes.Where(u => u.Of.Small && !u.Down)) u.X = t.X + 60 + 4 * n++;
            f.Row.Clear();
            f.Row.Add(new RoadBlock { Id = 9500, Seat = f.Heroes.FindIndex(h => h.Kind == kind) });
            if (kind == Bow) Assert.GreaterOrEqual(f.Aim(9500).Count, n, "all round it");
            else Assert.IsFalse(f.Aim(9500).Count > n + 2);
        }

        [Test]
        public void TwoOfTheRodBurstAGoldenToadWhereItComesDown()
        {
            var f = Against(new[] { Stone, Frost, Bow }, 7, arms: new[] { 0, 1, 0 }, big: RoadKits.Toad);
            var t = f.Foes.First(u => u.Of.Gulps > 0);
            for (int i = 0; i < 1800 && !(t.Big && t.Wind - t.T <= .4); i++) { Quiet(f); f.Step(Tick); }
            Assert.IsTrue(t.Big && t.Belly > 0);
            Use(f, 1, 2);
            Run(f, 1);
            Assert.AreEqual(1, f.Bursts);
            Assert.AreEqual(0, t.Belly);
        }

        [Test]
        public void ASingleArrowOnGoldBurstsAFullToad()
        {
            var f = Against(new[] { Stone, Fire, Bow }, 7, big: RoadKits.Toad);
            var t = f.Foes.First(u => u.Of.Gulps > 0);
            for (int i = 0; i < 1800 && !(t.Big && t.Wind - t.T <= .45); i++) { Quiet(f); f.Step(Tick); }
            Assert.IsTrue(t.Big && t.Belly > 0, "full, and about to spit");
            Use(f, 2, 1);
            Run(f, .4);
            Assert.AreEqual(1, f.Bursts);
            Assert.AreEqual(0, f.Smashes);
        }
    }
}
