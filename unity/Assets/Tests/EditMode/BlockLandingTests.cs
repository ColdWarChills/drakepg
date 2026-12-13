using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Drakepg.Tests
{
    /// <summary>The block stage's blows in flight (BlockEffects' Landings): a monster's fall waits for them, never forever.</summary>
    public sealed class BlockLandingTests
    {
        [SetUp] public void Clear()
        {
            Anim.TimeScale = Anim.Speed = 1;
            Anim.Tick(10);
        }

        [Test] public void ThrowingLandingStillCountsDown()
        {
            var l = new Landings();
            bool fell = false;
            var a = l.Launch(() => throw new InvalidOperationException("a broken impact"));
            var b = l.Launch(() => { });
            l.Then(() => fell = true, 5);
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: a broken impact");
            a();
            Assert.AreEqual(1, l.Count);
            Assert.IsFalse(fell, "one blow is still out");
            b();
            Assert.AreEqual(0, l.Count);
            Assert.IsTrue(fell, "the fall went on once both landed");
            b();
            Assert.AreEqual(0, l.Count, "a landing runs once");
        }

        [Test] public void FallNeverWaitsPastItsCeiling()
        {
            var l = new Landings();
            bool fell = false, lost = false, drawn = false;
            var land = l.Launch(() => drawn = true, () => lost = true);
            l.Then(() => fell = true, .3f);
            LogAssert.Expect(LogType.Warning, "drakepg: 1 blow(s) never landed; the fall went on without them");
            Anim.Tick(.2f);
            Assert.IsFalse(fell);
            Anim.Tick(.15f);
            Assert.IsTrue(fell, "the ceiling let the fall go on");
            Assert.IsTrue(lost, "the lost blow let its held damage go");
            land();
            Assert.IsFalse(drawn, "a blow given up draws nothing when it turns up late");
        }

        [Test] public void NothingInFlightFallsAtOnce()
        {
            var l = new Landings();
            bool fell = false;
            l.Then(() => fell = true, 1);
            Assert.IsTrue(fell);
        }
    }
}
