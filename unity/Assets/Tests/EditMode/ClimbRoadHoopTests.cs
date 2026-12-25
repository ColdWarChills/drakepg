using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The Lurker's trick (Rules/RoadHoop.cs, the designer's "do more of those", 2026-12-26): struck while its ring is gold, by three joined or by a wall in time it
    /// bites its own tail, rolls once right round the three (on the road back along it) and bowls over its own; struck earlier by less, the ring only breaks.</summary>
    public class ClimbRoadHoopTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;
        const double Tick = 1 / 60.0, Start = RoadFight.Start;

        static void Quiet(RoadFight f) { foreach (var h in f.Heroes) h.Cool = 999; }
        static void Run(RoadFight f, double seconds, Action each = null) { for (int i = 0; i < seconds * 60; i++) { Quiet(f); f.Step(Tick); each?.Invoke(); } }
        static int Seat(RoadFight f, int kind) => f.Heroes.FindIndex(h => h.Kind == kind);
        static int Lay(RoadFight f, int kind, int size)
        {
            f.Row.Clear();
            int id = 9000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < size; i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = Seat(f, kind) });
            return id;
        }
        static int Use(RoadFight f, int kind, int size) { int id = Lay(f, kind, size); Quiet(f); return f.Play(id); }

        static RoadFight Against(int[] team, bool around, int[] arms = null, int big = 1, int small = 24, int bandits = 0)
        {
            var steps = Enumerable.Repeat(8, MaskClimb.Kinds).ToArray();
            var who = new List<(int, int)> { (RoadKits.Tadpole, small), (RoadKits.Lurker, big) };
            if (bandits > 0) who.Add((RoadKits.Bandit, bandits));
            var f = new RoadFight(team.Select(RoadKits.Of).ToArray(), new RoadStop { Around = around, Waves = new[] { who.ToArray() } }, 3, steps) { Safe = true };
            if (arms != null) foreach (var h in f.Heroes) h.Arm = arms[Array.IndexOf(team, h.Kind)];
            Run(f, .3);
            return f;
        }

        /// <summary>Until its ring has so much left. The small ones that still stand are all round the three then, on the road in a row behind it, and nothing but its
        /// own trick fells them.</summary>
        static RoadUnit Rears(RoadFight f, double left)
        {
            RoadUnit k = null;
            for (int i = 0; i < 1800 && !(k != null && k.Big && k.Wind - k.T <= left); i++) { Quiet(f); f.Step(Tick); k = f.Closing; }
            Assert.IsTrue(k != null && k.Big && !k.Struck && k.Of.Hoops > 0, "it draws back");
            var own = f.Foes.Where(u => u != k && !u.Down && u.Of.HeavyEvery <= 0).ToList();
            foreach (var u in own) if (u.Of.Small) u.Hp = u.MaxHp = 1e6;
            for (int i = 0; i < own.Count; i++)
                if (f.Around) { own[i].X = Start + 190 + 40 * (i % 4); own[i].Turn = RoadFight.Turned(k.Turn + .35 + 5.6 * i / own.Count); }
                else own[i].X = k.X + 190 + 14 * i;
            f.Events.Clear();
            return k;
        }

        [Test]
        public void OnGoldItRollsRightRoundTheThreeAndBowlsThemOver([Values(Bow, Frost, Ram)] int kind)
        {
            var f = Against(new[] { Stone, kind, kind == Bow ? Fire : Bow }, true);
            var k = Rears(f, .4);
            double from = k.Turn, been = 0, last = k.Turn, near = 1e9, far = 0;
            Use(f, kind, 1);
            for (int i = 0; i < 60 && !k.Hoop; i++) { Quiet(f); f.Step(Tick); }
            Assert.IsTrue(k.Hoop && f.Hoops == 1, "it has its tail in its mouth");
            int stood = f.Foes.Count(u => u.Of.Small && !u.Down);
            Assert.Greater(stood, 12);
            Run(f, RoadFight.HoopLap + .05, () =>
            {
                been += RoadFight.Turned(k.Turn - last);
                last = k.Turn;
                if (k.Hoop && k.Hooped > .7) { near = Math.Min(near, k.X - Start); far = Math.Max(far, k.X - Start); }
            });
            Assert.IsFalse(k.Hoop);
            Assert.AreEqual(2 * Math.PI, Math.Abs(been), .15, "once right round");
            Assert.AreEqual(0, RoadFight.Turned(k.Turn - from), .1, "and there it is again");
            Assert.AreEqual(k.Of.Hoops, near, 2);
            Assert.AreEqual(k.Of.Hoops, far, 2);
            Assert.LessOrEqual(f.Foes.Count(u => u.Of.Small && !u.Down), stood / 6, "they lie there");
            Assert.AreEqual(0, f.Smashes);
            Assert.IsTrue(!k.Down && k.Daze > 0, "and it is dizzy");
            Run(f, RoadFight.HoopDizzy + .1);
            Assert.LessOrEqual(k.Daze, 0);
        }

        [Test]
        public void EarlierByLessTheRingOnlyBreaks([Values(true, false)] bool around)
        {
            var f = Against(new[] { Stone, Fire, Bow }, around);
            var k = Rears(f, 1);
            Use(f, Bow, 1);
            Run(f, 1);
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual(0, f.Hoops);
            Assert.IsTrue(!k.Hoop && k.Daze <= 0);
        }

        [Test]
        public void ThreeJoinedAlwaysSendItRound([Values(Bow, Frost, Ram)] int kind, [Values(true, false)] bool around)
        {
            var f = Against(new[] { Stone, kind, kind == Bow ? Fire : Bow }, around);
            // (Farther off Ram does not reach it on the deck: his block goes to where the most of them stand.)
            Rears(f, kind == Ram && around ? .6 : .9);
            Use(f, kind, 3);
            Run(f, 2.2);
            Assert.AreEqual(1, f.Hoops);
            Assert.AreEqual(0, f.Smashes);
        }

        [Test]
        public void AWallInTimeSendsItRoundToo([Values(1, 2, 3)] int size, [Values(true, false)] bool around)
        {
            var f = Against(new[] { Stone, Fire, Bow }, around);
            var k = Rears(f, .2);
            Use(f, Stone, size);
            int fell = f.Fell;
            Run(f, .5);
            Assert.AreEqual(1, f.Sent);
            Assert.AreEqual(1, f.Hoops);
            Assert.IsTrue(k.Hoop);
            Run(f, 1.4);
            Assert.GreaterOrEqual(f.Fell - fell, 10);
        }

        [Test]
        public void TheThunderHammerStrikesItWhereItIs()
        {
            var f = Against(new[] { Stone, Fire, Bow }, true, new[] { 1, 0, 0 });
            var k = Rears(f, .2);
            Use(f, Stone, 2);
            Run(f, .6);
            Assert.AreEqual(0, f.Hoops);
            Assert.IsFalse(k.Hoop);
        }

        [Test]
        public void OnTheRoadItRollsBackAlongIt()
        {
            var f = Against(new[] { Stone, Fire, Bow }, false, bandits: 1);
            var k = Rears(f, .4);
            var b = f.Foes.First(u => u.Kind == RoadKits.Bandit);
            b.X = k.X + 300;
            b.Hp = b.MaxHp;
            Use(f, Bow, 1);
            for (int i = 0; i < 60 && !k.Hoop; i++) { Quiet(f); f.Step(Tick); }
            Assert.IsTrue(k.Hoop);
            double from = k.X;
            Assert.Greater(f.Foes.Count(u => u.Of.Small && !u.Down), 12);
            Run(f, RoadFight.HoopRoad);
            Assert.IsFalse(k.Hoop);
            Assert.AreEqual(from + 640, k.X, 30);
            Assert.AreEqual(0, f.Foes.Count(u => u.Of.Small && !u.Down && u.X < k.X), "nobody stands before it");
            Assert.IsTrue(!b.Down && b.Hp < b.MaxHp * .6, "a middle-sized one is thrown and lives");
        }

        [Test]
        public void EvenFelledItRollsItsWholeWay([Values(true, false)] bool around, [Values(true, false)] bool meanwhile)
        {
            var f = Against(new[] { Stone, Fire, Bow }, around);
            var k = Rears(f, .4);
            if (!meanwhile) k.Hp = 1;
            Use(f, Bow, 1);
            for (int i = 0; i < 60 && !k.Hoop; i++) { Quiet(f); f.Step(Tick); }
            Assert.IsTrue(k.Hoop && !k.Down);
            // Whatever strikes it as it rolls only counts at the end.
            if (meanwhile) { k.Hp = 1; Use(f, Bow, 2); }
            double of = around ? RoadFight.HoopLap : RoadFight.HoopRoad;
            Run(f, of - .25);
            Assert.IsFalse(k.Down, "it is still on its way");
            if (!meanwhile) Assert.GreaterOrEqual(f.Fell, 8);
            Run(f, .5);
            if (!meanwhile) Assert.IsTrue(k.Down, "and there it falls");
            Assert.IsFalse(k.Hoop);
        }

        [Test]
        public void ThePreviewKnowsWhomItWouldBowlOver([Values(Bow, Frost, Ram)] int kind, [Values(true, false)] bool around)
        {
            var f = Against(new[] { Stone, kind, kind == Bow ? Fire : Bow }, around);
            var k = Rears(f, .35);
            int id = Lay(f, kind, 1);
            var shown = f.Aim(id).ToList();
            Assert.IsTrue(shown.Contains(k.Id));
            Assert.Greater(shown.Count, 12);
            var struck = new HashSet<int>();
            Quiet(f);
            f.Play(id);
            Run(f, 2.1, () => { foreach (var e in f.Events) if (e.Cue == RoadCue.Hurt) struck.Add(e.Who); f.Events.Clear(); });
            Assert.LessOrEqual(shown.Count(i => !struck.Contains(i)), shown.Count / 6, $"of {shown.Count} shown, {struck.Count} struck");
            Assert.LessOrEqual(struck.Count(i => !shown.Contains(i)), 5, $"{struck.Count} struck, {shown.Count} shown");
        }

        [Test]
        public void ThePreviewPromisesNoRoundToWhoeverBreaksNoRing([Values(Fire, Thorn)] int kind)
        {
            var f = Against(new[] { Stone, Fire, Thorn }, true);
            var k = Rears(f, .4);
            int id = Lay(f, kind, 1);
            var shown = f.Aim(id).ToList();
            var struck = new HashSet<int>();
            f.Events.Clear();
            Quiet(f);
            f.Play(id);
            Run(f, .9, () => { foreach (var e in f.Events) if (e.Cue == RoadCue.Hurt) struck.Add(e.Who); f.Events.Clear(); });
            Assert.AreEqual(0, f.Hoops);
            Assert.LessOrEqual(shown.Count(i => !struck.Contains(i)), 2, $"of {shown.Count} shown");
        }

        [Test]
        public void TwoOfTheRodSetItRollingWhereItComesDown([Values(.4, .9)] double left)
        {
            var f = Against(new[] { Stone, Frost, Bow }, true, new[] { 0, 1, 0 });
            var k = Rears(f, left);
            bool ripe = k.Wind - k.T <= RoadFight.Gold;
            Use(f, Frost, 2);
            Run(f, .1);
            Assert.IsTrue(k.Swung && !k.Hoop, "first it hangs on the line");
            Run(f, 2.4);
            Assert.AreEqual(1, f.Broken);
            Assert.AreEqual(ripe ? 1 : 0, f.Hoops);
        }

        [Test]
        public void NothingHoldsItOnItsWay()
        {
            var f = Against(new[] { Ram, Frost, Bow }, true, new[] { 1, 0, 0 });
            f.Heroes[Seat(f, Frost)].Fork = 1;
            f.Heroes[Seat(f, Bow)].Fork = 2;
            var k = Rears(f, .4);
            Use(f, Bow, 1);
            for (int i = 0; i < 60 && !k.Hoop; i++) { Quiet(f); f.Step(Tick); }
            Run(f, .2);
            Use(f, Frost, 3);
            Run(f, .1);
            Use(f, Ram, 3);
            Run(f, .1);
            Use(f, Bow, 3);
            Assert.IsTrue(k.Hoop && k.Ice <= 0 && k.Nailed <= 0 && k.Air <= 0 && !k.Dragged);
            Run(f, 1.1);
            Assert.IsFalse(k.Hoop);
        }

        [Test]
        public void ItsNextRingComesAsSoonAsAfterAnyThatWasBroken()
        {
            double Next(double left)
            {
                var f = Against(new[] { Stone, Fire, Bow }, true, small: 0);
                var k = Rears(f, left);
                k.Hp = k.MaxHp = 1e6;
                // (Broken at the same moment of its ring, once by one arrow on gold, once as before the trick was there.)
                Use(f, Bow, 1);
                double broken = -1;
                for (int i = 0; i < 900; i++)
                {
                    Quiet(f);
                    f.Step(Tick);
                    if (broken < 0 && f.Broken > 0) broken = f.Time;
                    if (broken >= 0 && k.Big) return f.Time - broken;
                }
                return 99;
            }
            double gold = Next(.45), early = Next(.75);
            Assert.AreEqual(early, gold, .8, $"{gold:0.00} s after a golden one, {early:0.00} s after another");
            Assert.Greater(gold, RoadFight.HoopLap + RoadFight.HoopDizzy, "it has come to itself");
        }

        [Test]
        public void AnotherOneThatDrawsBackIsOnlyStruck()
        {
            var f = Against(new[] { Stone, Fire, Bow }, true, big: 2);
            var k = Rears(f, .4);
            var o = f.Foes.First(u => u.Kind == RoadKits.Lurker && u != k);
            o.X = Start + 272;
            o.Turn = RoadFight.Turned(k.Turn + 2);
            double hp = o.Hp;
            Use(f, Bow, 1);
            Run(f, 1.8);
            Assert.AreEqual(1, f.Hoops);
            Assert.IsTrue(!o.Down && o.Hp < hp && o.Hp > hp * .7, "once");
        }
    }
}
