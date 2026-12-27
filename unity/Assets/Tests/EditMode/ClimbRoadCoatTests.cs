using System;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The raccoons' trick (Rules/RoadCoat.cs, the designer's "do more of those", 2026-12-25): three Bandits in one long coat. A block knocks out the lowest,
    /// two joined knock out two, and three joined topple all of them on whoever stands behind.</summary>
    public class ClimbRoadCoatTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;
        const double Tick = 1 / 60.0;

        static void Quiet(RoadFight f) { foreach (var h in f.Heroes) h.Cool = 999; }
        static void Run(RoadFight f, double seconds) { for (int i = 0; i < seconds * 60; i++) { Quiet(f); f.Step(Tick); } }
        static int Use(RoadFight f, int kind, int size)
        {
            int seat = f.Heroes.FindIndex(h => h.Kind == kind);
            f.Row.Clear();
            int id = 9000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < size; i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = seat });
            Quiet(f);
            return f.Play(id);
        }

        /// <summary>A coat at the front, so many small ones and loose raccoons behind it, and they have all come up to the three.</summary>
        static RoadFight Against(int[] team, int small = 8, int loose = 1, int level = 1, int[] arms = null, double seconds = 7)
        {
            var steps = Enumerable.Repeat(level - 1, RoadKits.Kinds).ToArray();
            var f = new RoadFight(team.Select(RoadKits.Of).ToArray(), new RoadStop { Coat = true, Waves = new[] { new[] { (RoadKits.Bandit, 3 + loose), (RoadKits.Tadpole, small) } } }, 3, steps) { Safe = true };
            for (int i = 0; i < f.Heroes.Count; i++) if (arms != null) f.Heroes[i].Arm = arms[Array.IndexOf(team, f.Heroes[i].Kind)];
            Run(f, seconds);
            return f;
        }

        static RoadUnit Coat(RoadFight f) => f.Foes.First(u => u.Kind == RoadKits.Coat);

        /// <summary>The small ones stand in a row behind it.</summary>
        static void Behind(RoadFight f, RoadUnit coat, double from = 60, double apart = 30)
        {
            int n = 0;
            foreach (var u in f.Foes.Where(u => u.Of.Small && !u.Down)) u.X = coat.X + from + apart * n++;
        }

        [Test]
        public void ThreeOfThemComeInOneCoat()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var coat = Coat(f);
            Assert.AreEqual(3, coat.Stack);
            Assert.AreEqual(1, f.Foes.Count(u => u.Kind == RoadKits.Bandit), "the fourth is on his own");
            Assert.AreEqual(coat.Wears.Sum(o => o.MaxHp), coat.MaxHp, 1e-6, "the health of three");
            for (int i = 0; i < RoadKits.Road.Length; i++) Assert.AreEqual(i == 5, RoadKits.Road[i].Coat, "only in the sixth fight");
            Assert.IsTrue(RoadClimbs.Stop(5, 1).Coat, "and there again in the next climb");
            Assert.IsTrue(RoadClimbs.Stop(0, 2).Coat && RoadClimbs.Stop(2, 2).Coat, "the third one begins with whole rows of them");
        }

        [Test]
        public void OneBlockKnocksOutTheLowest()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var coat = Coat(f);
            foreach (var u in f.Foes.Where(u => u != coat)) u.X = coat.X + 700;
            int lowest = coat.Wears[0].Id;
            Use(f, Bow, 1);
            var told = new System.Collections.Generic.List<RoadEvent>();
            for (int i = 0; i < 40; i++) { Quiet(f); f.Step(Tick); told.AddRange(f.Events); }
            Assert.AreEqual(2, coat.Stack);
            Assert.AreEqual(1, f.Fell);
            Assert.IsTrue(told.Exists(e => e.Cue == RoadCue.Knocked && e.Amount == lowest && e.Size == 2), "the lowest was the one");
            Assert.IsFalse(coat.Down);
        }

        [Test]
        public void TwoJoinedKnockOutTwoAndTheLastStepsOut()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var coat = Coat(f);
            foreach (var u in f.Foes.Where(u => u != coat)) u.X = coat.X + 700;
            int last = coat.Wears[2].Id;
            Use(f, Bow, 2);
            Run(f, 1.4);
            Assert.IsTrue(coat.Down, "the coat is empty");
            Assert.AreEqual(2, f.Fell);
            var he = f.Unit(last);
            Assert.IsNotNull(he, "he is among them");
            Assert.IsFalse(he.Down);
            Assert.Greater(he.Hp, 0);
            Assert.AreEqual(0, f.Timbers);
        }

        [Test]
        public void ThreeJoinedToppleItOnThoseBehind()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var coat = Coat(f);
            var loose = f.Foes.First(u => u.Kind == RoadKits.Bandit);
            Behind(f, coat);
            loose.X = coat.X + 200;
            Use(f, Bow, 3);
            for (int i = 0; i < 90 && coat.Topples <= 0; i++) { Quiet(f); f.Step(Tick); }
            Assert.Greater(coat.Topples, 0, "it goes over");
            Assert.AreEqual(3, coat.Stack, "all of them");
            double hp = loose.Hp;
            Run(f, RoadFight.TopplesIn + .05);
            Assert.AreEqual(1, f.Timbers);
            Assert.IsTrue(coat.Down);
            Assert.IsTrue(f.Foes.Where(u => u.Of.Small).All(u => u.Down), "the small ones lay under it");
            Assert.Less(loose.Hp, hp);
            Assert.GreaterOrEqual(f.Fell, 8 + 3);
        }

        [Test]
        public void TheRodSwingsAllThreeAndTheyTopple()
        {
            var f = Against(new[] { Stone, Frost, Bow }, arms: new[] { 0, 1, 0 });
            var coat = Coat(f);
            Use(f, Frost, 1);
            Run(f, .3);
            Assert.IsNotNull(f.Lines.FirstOrDefault(), "it hangs on the line");
            Assert.AreEqual(coat, f.Lines[0].Of);
            Run(f, 2);
            Assert.AreEqual(1, f.Timbers);
            Assert.IsTrue(coat.Down);
        }

        [Test]
        public void ItsBiteIsAsHardAsThereAreInIt()
        {
            double Bitten(int stack)
            {
                var f = Against(new[] { Stone, Fire, Bow }, small: 0, loose: 0, seconds: .3);
                f.Safe = false;
                var coat = Coat(f);
                if (stack == 2) { coat.Hp = coat.MaxHp * 2 / 3; }
                for (int i = 0; i < 900; i++)
                {
                    Quiet(f);
                    f.Step(Tick);
                    if (f.Took[RoadKits.Coat] > 0) return f.Took[RoadKits.Coat];
                }
                return 0;
            }
            Assert.AreEqual(1.5, Bitten(3) / Bitten(2), 1e-6);
        }

        [Test]
        public void NothingThrowsItUp()
        {
            var f = Against(new[] { Stone, Ram, Bow });
            var coat = Coat(f);
            Use(f, Ram, 1);
            for (int i = 0; i < 90; i++) { Quiet(f); f.Step(Tick); Assert.IsTrue(coat.Air <= 0 || coat.Down); }
            Assert.IsTrue(coat.Stack == 2);
        }

        [Test]
        public void ThePreviewShowsOnWhomItFalls()
        {
            var f = Against(new[] { Stone, Fire, Bow });
            var coat = Coat(f);
            Behind(f, coat);
            int seat = f.Heroes.FindIndex(h => h.Kind == Bow);
            f.Row.Clear();
            for (int i = 0; i < 3; i++) f.Row.Add(new RoadBlock { Id = 9500 + i, Seat = seat });
            var three = f.Aim(9500);
            Assert.IsTrue(f.Foes.Where(u => u.Of.Small).All(u => three.Contains(u.Id)));
        }

        static System.Collections.Generic.List<int> Shown(RoadFight f, int kind, int size, out int id)
        {
            int seat = f.Heroes.FindIndex(h => h.Kind == kind);
            f.Row.Clear();
            for (int i = 0; i < size; i++) f.Row.Add(new RoadBlock { Id = 9500 + i, Seat = seat });
            id = 9500;
            return f.Aim(id);
        }

        [Test]
        public void ThePreviewOfTheRodIsWhereItComesDown()
        {
            var f = Against(new[] { Stone, Frost, Bow }, loose: 1, arms: new[] { 0, 1, 0 });
            var coat = Coat(f);
            // Three right behind it, and all the others far away: there it comes down.
            coat.X = f.Front.X + 200;
            int n = 0;
            foreach (var u in f.Foes.Where(u => u != coat)) u.X = coat.X + (n++ < 3 ? 150 + 20 * n : 700 + 10 * n);
            var near = f.Foes.Where(u => u != coat && u.X < coat.X + 300).Select(u => u.Id).ToList();
            var three = Shown(f, Frost, 3, out _);
            Assert.AreEqual(3, near.Count);
            Assert.IsFalse(near.Any(three.Contains), "not on those who stand behind it now");
            Assert.Greater(three.Count, 4);
            Assert.AreEqual(f.Front.X + 200, coat.X, 1e-9, "and it stands where it stood");
        }

        [Test]
        public void ASunflowersSeedTopplesNobody()
        {
            var f = Against(new[] { Stone, Thorn, Bow }, arms: new[] { 0, 1, 0 });
            Behind(f, Coat(f));
            Assert.LessOrEqual(Shown(f, Thorn, 3, out int id).Count, 3);
            f.Play(id);
            Run(f, 1);
            Assert.AreEqual(0, f.Timbers);
        }

        [Test]
        public void TheHookLeavesItWhereItFalls()
        {
            var f = Against(new[] { Ram, Fire, Bow }, arms: new[] { 1, 0, 0 });
            var coat = Coat(f);
            coat.X = f.Front.X + 700;
            Use(f, Ram, 3);
            double was = coat.X, most = 0;
            for (int i = 0; i < 40 && !coat.Down; i++) { Quiet(f); f.Step(Tick); most = Math.Max(most, Math.Abs(coat.X - was)); was = coat.X; }
            Assert.AreEqual(1, f.Timbers);
            Assert.Less(most, 30, "it does not leap to their feet as it falls");
        }

        [Test]
        public void NoIceRoundOneThatFallsOver()
        {
            var f = Against(new[] { Stone, Frost, Bow });
            var coat = Coat(f);
            f.Events.Clear();
            Use(f, Frost, 3);
            Assert.Greater(coat.Topples, 0);
            Assert.LessOrEqual(coat.Ice, 0);
            Assert.IsFalse(f.Events.Any(e => e.Cue == RoadCue.Frozen && e.Who == coat.Id));
        }

        [Test]
        public void TheLastOneIsAsFastAsTheOthers()
        {
            var steps = Enumerable.Repeat(5, RoadKits.Kinds).ToArray();
            var f = new RoadFight(new[] { Stone, Fire, Bow }.Select(RoadKits.Of).ToArray(), new RoadStop { Coat = true, Fast = true, Waves = new[] { new[] { (RoadKits.Bandit, 4) } } }, 3, steps) { Safe = true };
            Run(f, 5);
            var coat = Coat(f);
            foreach (var u in f.Foes) if (u != coat) u.X = coat.X + 500;
            coat.Hp = coat.MaxHp = 5000;
            Use(f, Bow, 2);
            Run(f, 1);
            var all = f.Foes.Where(u => u.Kind == RoadKits.Bandit && !u.Down).ToList();
            Assert.AreEqual(2, all.Count);
            Assert.IsTrue(all.All(u => u.Fast > 1.3), string.Join(" ", all.Select(u => u.Fast.ToString("0.00"))));
        }

        [Test]
        public void TheWholeSixthFightCountsThemAll()
        {
            var f = new RoadFight(new[] { Stone, Frost, Bow }.Select(RoadKits.Of).ToArray(), RoadKits.Road[5], 5, Enumerable.Repeat(9, RoadKits.Kinds).ToArray()) { Safe = true };
            int coats = 0;
            for (int i = 0; i < 60 * 120 && !f.Won; i++)
            {
                f.Step(Tick);
                if (i % 20 == 0 && f.Row.Count > 0) f.Play(f.Row[0].Id);
                coats += f.Events.Count(e => e.Cue == RoadCue.Undressed || e.Cue == RoadCue.Timber);
                f.Events.Clear();
            }
            Assert.IsTrue(f.Won);
            Assert.AreEqual(3, coats, "one in each wave that has raccoons");
            Assert.AreEqual(f.Many, f.Fell);
        }
    }
}
