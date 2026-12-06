using System.IO;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>The room dash (Rules/Dash.cs, BALANCE.dash): two charges among monsters, the refill, free rooms, the switch.</summary>
    public class DashTests
    {
        DashTuning t;

        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            t = Db.B.Dash;
        }

        /// <summary>Play time in small steps, as frames would pass it.</summary>
        static void Run(Dash d, double seconds)
        {
            const double step = 1 / 60.0;
            for (double s = 0; s < seconds - 1e-9; s += step) d.Tick(System.Math.Min(step, seconds - s));
        }

        [Test]
        public void NumbersComeFromBalance()
        {
            Assert.IsNotNull(t, "BALANCE.dash is in game.json");
            Assert.AreEqual(200, t.Distance);
            Assert.AreEqual(0.2, t.Seconds, 1e-9);
            Assert.AreEqual(0.15, t.Gap, 1e-9);
            Assert.AreEqual(2, t.Charges);
            Assert.AreEqual(3, t.RechargeSeconds, 1e-9);
        }

        [Test]
        public void TwoChargesThenNothing()
        {
            var d = new Dash(t, false);
            Assert.AreEqual(2, d.Charges);
            Assert.IsTrue(d.TryStart());
            Assert.IsTrue(d.Bursting);
            Assert.IsFalse(d.TryStart(), "no second burst mid-burst");
            Run(d, t.Seconds + t.Gap + 0.01);
            Assert.IsTrue(d.TryStart());
            Assert.AreEqual(0, d.Charges);
            Run(d, t.Seconds + t.Gap + 0.01);
            Assert.IsFalse(d.TryStart(), "the third press does nothing");
            Assert.AreEqual(0, d.Charges);
        }

        [Test]
        public void ChargesComeBackOneAtATime()
        {
            var d = new Dash(t, false);
            d.TryStart();
            Run(d, t.Seconds + t.Gap + 0.01);
            d.TryStart();
            // the first was spent 0.36 s before the second: its refill started then
            Run(d, t.RechargeSeconds - 0.5);
            Assert.AreEqual(0, d.Charges);
            Assert.That(d.Fill, Is.GreaterThan(0.7).And.LessThan(1));
            Run(d, 0.6);
            Assert.AreEqual(1, d.Charges, "one back after the recharge time");
            // 0.46 s into the next one: it carries on from the moment the first came back
            Assert.That(d.Fill, Is.LessThan(0.2), "the next one starts from empty");
            Run(d, t.RechargeSeconds - 0.7);
            Assert.AreEqual(1, d.Charges, "not both at once");
            Run(d, 0.4);
            Assert.AreEqual(2, d.Charges);
            Assert.AreEqual(0, d.Fill);
        }

        [Test]
        public void FreeRoomSpamsWithASmallGap()
        {
            var d = new Dash(t, true);
            for (int i = 0; i < 10; i++)
            {
                Assert.IsTrue(d.TryStart(), "burst " + i);
                Run(d, t.Seconds);
                Assert.IsFalse(d.Bursting);
                Assert.IsFalse(d.TryStart(), "the gap holds the next one");
                Run(d, t.Gap + 0.01);
            }
            Assert.AreEqual(2, d.Charges, "nothing spent");
            Assert.AreEqual(0, d.Fill);
        }

        [Test]
        public void BurstProgressRunsZeroToOne()
        {
            var d = new Dash(t, true);
            Assert.AreEqual(1, d.Progress);
            d.TryStart();
            Assert.AreEqual(0, d.Progress, 1e-9);
            d.Tick(t.Seconds / 2);
            Assert.AreEqual(0.5, d.Progress, 1e-9);
            d.Tick(t.Seconds);
            Assert.AreEqual(1, d.Progress);
            Assert.IsFalse(d.Bursting);
        }

        [Test]
        public void StopEndsTheBurstAndKeepsTheGap()
        {
            var d = new Dash(t, true);
            d.TryStart();
            d.Tick(0.05);
            d.Stop();
            Assert.IsFalse(d.Bursting);
            Assert.IsFalse(d.TryStart(), "the gap still holds");
            Run(d, t.Gap + 0.01);
            Assert.IsTrue(d.TryStart());
        }

        [Test]
        public void LastMonsterGoneMakesTheRoomFree()
        {
            var d = new Dash(t, false);
            d.TryStart();
            Run(d, 0.4);
            d.TryStart();
            Run(d, 0.4);
            Assert.IsFalse(d.TryStart());
            d.SetFree(true);
            Assert.IsTrue(d.Free);
            Assert.IsTrue(d.TryStart(), "free at once");
            Run(d, 0.4);
            Assert.IsTrue(d.TryStart());
        }

        [Test]
        public void MonsterArrivingInAFreeRoomFindsFullCharges()
        {
            var d = new Dash(t, true);
            d.TryStart();
            Run(d, 0.4);
            d.SetFree(false);
            Assert.IsFalse(d.Free);
            Assert.AreEqual(2, d.Charges);
            Assert.IsTrue(d.TryStart());
            Assert.AreEqual(1, d.Charges);
        }

        [Test]
        public void EnteringARoomFillsTheCharges()
        {
            var d = new Dash(t, false);
            d.TryStart();
            Run(d, 0.4);
            d.TryStart();
            d.Enter(false);
            Assert.AreEqual(2, d.Charges);
            Assert.IsFalse(d.Bursting);
            Assert.IsTrue(d.Ready);
        }
    }
}
