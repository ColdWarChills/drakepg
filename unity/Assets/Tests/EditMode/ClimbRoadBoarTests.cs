using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The Boar's trick (Rules/RoadBoar.cs, his "frogs eating small frogs is super cool touch ... do more of those", 2026-12-25): it charges through its own
    /// small ones and they stick on its spikes; a wall in time or three joined roll it back over its crowd as one ball, anything else that stops it flings them
    /// off, not stopped it throws them at the three.</summary>
    public class ClimbRoadBoarTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;
        const double Tick = 1 / 60.0;
        static readonly int Spikes = RoadKits.Foes[RoadKits.Boar].Spikes;

        static void Quiet(RoadFight f) { foreach (var h in f.Heroes) h.Cool = 999; }
        static void Run(RoadFight f, double seconds) { for (int i = 0; i < seconds * 60; i++) { Quiet(f); f.Step(Tick); } }

        static RoadFight Against(int[] team, int level, int[] arms = null, int small = 24)
        {
            var steps = Enumerable.Repeat(level - 1, RoadKits.Kinds).ToArray();
            var f = new RoadFight(team.Select(RoadKits.Of).ToArray(), new RoadStop { Waves = new[] { new[] { (RoadKits.Sprout, small), (RoadKits.Boar, 1) } } }, 3, steps) { Safe = true };
            for (int i = 0; i < f.Heroes.Count; i++) if (arms != null) f.Heroes[i].Arm = arms[i];
            Run(f, .3);
            return f;
        }

        static RoadUnit Boar(RoadFight f) => f.Foes.First(u => u.Kind == RoadKits.Boar);

        /// <summary>On until so many stick on it, and it still runs.</summary>
        static RoadUnit Load(RoadFight f, int many = 4)
        {
            var b = Boar(f);
            for (int i = 0; i < 900 && b.Spiked < many; i++) { Quiet(f); f.Step(Tick); }
            Assert.GreaterOrEqual(b.Spiked, many, "it has picked some up on its way");
            Assert.IsTrue(b.Rams && !b.Struck, "it still runs");
            return b;
        }

        static int Use(RoadFight f, int seat, int size)
        {
            f.Row.Clear();
            int id = 9000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < size; i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = seat });
            Quiet(f);
            return f.Play(id);
        }

        [Test]
        public void ItPicksUpItsOwnAsItCharges()
        {
            var f = Against(new[] { Stone, Fire, Bow }, 4);
            int all = f.Foes.Count;
            var b = Load(f, Spikes);
            Run(f, .1);
            Assert.AreEqual(Spikes, b.Spiked, "no more than it has room for");
            Assert.AreEqual(all - Spikes, f.Foes.Count, "whoever sticks on it is not on the road");
            Assert.AreEqual(0, f.Fell, "nobody fell of it");
        }

        [Test]
        public void AWallInTimeRollsItBackOverItsCrowd()
        {
            var f = Against(new[] { Stone, Fire, Bow }, 4);
            var b = Load(f, Spikes);
            for (int i = 0; i < 300 && b.Wind - b.T > .25; i++) { Quiet(f); f.Step(Tick); }
            Use(f, 0, 1);
            double at = b.X;
            Run(f, .45);
            Assert.AreEqual(1, f.Bowled);
            Assert.Greater(b.Spiked, Spikes, "whoever it rolls over sticks to it too");
            int on = b.Spiked, fell = f.Fell;
            Run(f, .8);
            Assert.AreEqual(0, b.Spiked, "where it comes to lie it flies apart");
            Assert.GreaterOrEqual(f.Fell - fell, on);
            Assert.Greater(b.X, at + 250, "it is far up the road");
        }

        [Test]
        public void ThreeJoinedOfEachThrowItBack([Values(Bow, Fire, Frost, Ram, Thorn)] int kind)
        {
            var f = Against(new[] { Stone, kind, kind == Bow ? Fire : Bow }, 4);
            var b = Load(f);
            for (int i = 0; i < 300 && b.X - f.Front.X > 420; i++) { Quiet(f); f.Step(Tick); }
            int seat = f.Heroes.FindIndex(h => h.Kind == kind), fell = f.Fell;
            Use(f, seat, 3);
            Run(f, 1.6);
            Assert.AreEqual(1, f.Bowled);
            Assert.AreEqual(0, b.Spiked);
            Assert.GreaterOrEqual(f.Fell - fell, 4, "those on it are gone");
        }

        /// <summary>It has only begun to run, and three of them stood right before it.</summary>
        static RoadUnit Early(RoadFight f)
        {
            var b = Boar(f);
            for (int i = 0; i < 900 && !b.Rams; i++) { Quiet(f); f.Step(Tick); }
            foreach (var u in f.Foes.Where(u => u.Of.Small && !u.Down).Take(3)) u.X = b.X - 60;
            for (int i = 0; i < 20 && b.Spiked < 3; i++) { Quiet(f); f.Step(Tick); }
            Assert.GreaterOrEqual(b.Spiked, 3);
            Assert.Greater(b.Wind - b.T, RoadFight.Gold + .3, "its ring is far from gold");
            return b;
        }

        [Test]
        public void ASingleArrowFarFromGoldFlingsThemOff()
        {
            var f = Against(new[] { Stone, Fire, Bow }, 4);
            var b = Early(f);
            int on = b.Spiked, fell = f.Fell;
            Use(f, 2, 1);
            for (int i = 0; i < 60 && b.Rams; i++) { Quiet(f); f.Step(Tick); }
            Assert.AreEqual(0, f.Bowled);
            Assert.AreEqual(0, b.Spiked);
            Assert.GreaterOrEqual(f.Fell - fell, on);
        }

        [Test]
        public void ASingleArrowOnGoldRollsItBack()
        {
            var f = Against(new[] { Stone, Fire, Bow }, 4);
            var b = Load(f);
            for (int i = 0; i < 300 && b.Wind - b.T > RoadFight.Gold; i++) { Quiet(f); f.Step(Tick); }
            Use(f, 2, 1);
            Run(f, 1.6);
            Assert.AreEqual(1, f.Bowled);
            Assert.AreEqual(0, f.Smashes);
        }

        [Test]
        public void NotStoppedItThrowsThemAtTheThree()
        {
            var f = Against(new[] { Stone, Fire, Bow }, 4);
            var b = Load(f, Spikes);
            int spat = 0;
            for (int i = 0; i < 300 && spat == 0; i++) { Quiet(f); f.Events.Clear(); f.Step(Tick); spat = f.Events.Count(e => e.Cue == RoadCue.Spat); }
            Assert.AreEqual(Spikes, spat);
            f.Step(Tick);
            Assert.AreEqual(0, b.Spiked);
            Assert.AreEqual(0, f.Fell);
            Assert.GreaterOrEqual(f.Foes.Count(u => !u.Down && u.Of.Small && u.X - f.Front.X < 220), Spikes);
        }

        [Test]
        public void FelledByLessItDropsThemAlive()
        {
            var f = Against(new[] { Stone, Fire, Thorn }, 4);
            var b = Load(f);
            int small = f.Foes.Count(u => !u.Down && u.Of.Small) + b.Spiked;
            b.Hp = 1;
            // Fire's single ball does not stop it, but it is enough for the little that is left of it.
            f.Heroes[1].Might = 40;
            for (int i = 0; i < 300 && b.X - f.Front.X > 300; i++) { Quiet(f); f.Step(Tick); }
            typeof(RoadFight).GetMethod("Hurt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(f, new object[] { b, 50.0, 1, 1, 0, 0.0, false, false, 0 });
            Assert.IsTrue(b.Down);
            f.Step(Tick);
            Assert.AreEqual(0, f.Bowled);
            Assert.AreEqual(small, f.Foes.Count(u => !u.Down && u.Of.Small));
        }

        [Test]
        public void TheRodSwingsItUpWithAllOfThem()
        {
            var f = Against(new[] { Stone, Frost, Bow }, 4, new[] { 0, 1, 0 });
            var b = Load(f);
            int on = b.Spiked;
            Use(f, 1, 3);
            Run(f, .1);
            Assert.IsTrue(b.Swung && b.Spiked == on, "they hold on to it in the air");
            Run(f, 2);
            Assert.AreEqual(1, f.Bowled, "and it comes down as one ball");
            Assert.AreEqual(0, b.Spiked);
        }

        [Test]
        public void TwoOfTheRodRollItOnGoldAndElseFlingThemOff([Values(.4, .9)] double left)
        {
            var f = Against(new[] { Stone, Frost, Bow }, 4, new[] { 0, 1, 0 });
            var b = Load(f);
            b.Hp = b.MaxHp = 5000;
            for (int i = 0; i < 300 && b.Wind - b.T > left; i++) { Quiet(f); f.Step(Tick); }
            int on = b.Spiked;
            Assert.Greater(on, 0);
            Use(f, 1, 2);
            Run(f, .2);
            Assert.IsTrue(b.Swung && b.Spiked == on, "they hold on to it in the air");
            Run(f, 1.3);
            Assert.AreEqual(left < .5 ? 1 : 0, f.Bowled);
            Assert.AreEqual(0, b.Spiked, "nobody sticks on it any longer");
            Assert.AreEqual(0, f.Smashes);
        }

        [Test]
        public void ThePreviewOfTheRodIsWhereItRolls()
        {
            var f = Against(new[] { Stone, Frost, Bow }, 4, new[] { 0, 1, 0 });
            var b = Load(f);
            for (int i = 0; i < 300 && b.Wind - b.T > .4; i++) { Quiet(f); f.Step(Tick); }
            // The thick of them is far behind it: there it comes down, and from there it rolls.
            int n = 0;
            foreach (var u in f.Foes.Where(u => u.Of.Small && !u.Down)) u.X = b.X + 700 + 12 * n++;
            double at = b.X;
            f.Row.Clear();
            for (int i = 0; i < 2; i++) f.Row.Add(new RoadBlock { Id = 9500 + i, Seat = 1 });
            var two = f.Aim(9500);
            Assert.AreEqual(at, b.X, 1e-9, "it stands where it stood");
            Assert.Greater(two.Count, 8);
        }

        [Test]
        public void NailedDownItStillRolls([Values(2, 3)] int size)
        {
            var f = Against(new[] { Stone, Fire, Bow }, 6);
            f.Heroes[2].Fork = 2;
            var b = Load(f);
            for (int i = 0; i < 300 && b.Wind - b.T > .4; i++) { Quiet(f); f.Step(Tick); }
            Use(f, 2, size);
            for (int i = 0; i < 240; i++) { Quiet(f); f.Step(Tick); Assert.IsFalse(b.Rolls > 0 && b.Nailed > 0, "not with the arrows through its feet"); }
            Assert.AreEqual(1, f.Bowled);
        }

        [Test]
        public void TheHookRollsItBackToo([Values(1, 2, 3)] int size)
        {
            var f = Against(new[] { Ram, Fire, Bow }, 4, new[] { 1, 0, 0 });
            var b = Load(f);
            for (int i = 0; i < 300 && b.X - f.Front.X > 480; i++) { Quiet(f); f.Step(Tick); }
            Use(f, 0, size);
            Run(f, 2);
            Assert.AreEqual(1, f.Bowled, "it was gold as the hook came");
            Assert.Greater(b.X, f.Front.X + 300, "whoever rolls is not dragged along");
            Assert.AreEqual(0, b.Spiked);
        }

        [Test]
        public void ThePreviewKnowsWhomItRollsOver()
        {
            var f = Against(new[] { Stone, Fire, Bow }, 4);
            var b = Load(f);
            f.Row.Clear();
            for (int i = 0; i < 3; i++) f.Row.Add(new RoadBlock { Id = 9500 + i, Seat = 2 });
            var three = f.Aim(9500);
            Assert.IsTrue(three.Contains(b.Id));
            int behind = f.Foes.Count(u => !u.Down && u.Of.Small && u.X > b.X && u.X < b.X + 300);
            Assert.GreaterOrEqual(three.Count, 1 + System.Math.Min(behind, 8));
        }

        [Test]
        public void FightsWithBoarsEndWhateverHappensToThem([Values(3, 13, 15, 18)] int number)
        {
            for (int seed = 1; seed <= 2; seed++)
            {
                var steps = Enumerable.Repeat(6, RoadKits.Kinds).ToArray();
                var f = new RoadFight(null, RoadClimbs.Stop(number % 10, number / 10), seed, steps) { Safe = true };
                for (int i = 0; i < 60 * 180 && !f.Won; i++)
                {
                    f.Step(Tick);
                    f.Events.Clear();
                    if (i % 50 == 0 && f.Row.Count > 0) f.Play(f.Row[i / 50 * 7 % f.Row.Count].Id);
                }
                Assert.IsTrue(f.Won, "seed " + seed);
                Assert.IsTrue(f.Foes.TrueForAll(u => u.Down && u.Eaten == null));
                Assert.AreEqual(f.Many, f.Fell);
            }
        }
    }
}
