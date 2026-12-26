using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    // The Lurker's trick (Rules/RoadHoop.cs) among everything else there is: what other blocks do while it rolls, what the preview says of it, and whole fights
    // in which nothing may hang.
    public class ClimbRoadHoopMoreTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;
        const double Tick = 1 / 60.0, Start = RoadFight.Start;
        static void Quiet(RoadFight f) { foreach (var h in f.Heroes) h.Cool = 999; }
        static void Run(RoadFight f, double seconds, Action each = null) { for (int i = 0; i < seconds * 60; i++) { Quiet(f); f.Step(Tick); each?.Invoke(); } }
        static int Seat(RoadFight f, int kind) => f.Heroes.FindIndex(h => h.Kind == kind);
        static int Lay(RoadFight f, int kind, int size, bool round = false)
        {
            f.Row.Clear();
            int id = 9000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < size; i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = Seat(f, kind), Round = round });
            return id;
        }
        static RoadFight Against(int[] team, bool around, int[] arms = null, int small = 24, int big = RoadKits.Lurker)
        {
            var steps = Enumerable.Repeat(8, MaskClimb.Kinds).ToArray();
            var who = new List<(int, int)> { (RoadKits.Tadpole, small), (big, 1) };
            var f = new RoadFight(team.Select(RoadKits.Of).ToArray(), new RoadStop { Around = around, Waves = new[] { who.ToArray() } }, 3, steps) { Safe = true };
            if (arms != null) foreach (var h in f.Heroes) h.Arm = arms[Array.IndexOf(team, h.Kind)];
            Run(f, .3);
            return f;
        }
        static RoadUnit Rears(RoadFight f, double left)
        {
            RoadUnit k = null;
            for (int i = 0; i < 1800 && !(k != null && k.Big && k.Wind - k.T <= left); i++) { Quiet(f); f.Step(Tick); k = f.Closing; }
            Assert.IsTrue(k != null && k.Big);
            k.Hp = k.MaxHp = 1e6;
            return k;
        }
        /// <summary>It rolls (or, the same moment without it, does not), and four small ones stand together on another side: how many of them the block strikes.</summary>
        static (int four, bool wheel, bool shown) With(int kind, int arm, int size, bool rolling, double after = .5, int pack = 4)
        {
            var f = Against(new[] { Stone, Frost, kind == Frost ? Bow : kind }, true);
            var k = Rears(f, .4);
            foreach (var u in f.Foes) if (u != k) u.X = 1e5;
            Quiet(f); f.Play(Lay(f, Frost, 1));
            Assert.IsTrue(k.Hoop);
            Run(f, after);
            if (!rolling) k.X = 1e5;
            f.Heroes[Seat(f, kind)].Arm = arm;
            int n = 0;
            var four = new HashSet<int>();
            foreach (var u in f.Foes)
            {
                if (u == k || u.Down) continue;
                u.X = 1e5;
                if (n >= pack) continue;
                n++;
                four.Add(u.Id);
                u.Air = u.Ice = u.Shove = 0;
                u.Hp = u.MaxHp = 1e6;
                // Behind it on its way: it has passed there.
                u.X = Start + 190 + 10 * n;
                u.Turn = RoadFight.Turned(k.hoopWay > 0 ? k.Turn - 1.5 : k.Turn + 1.5);
            }
            Assert.AreEqual(pack, n);
            int id = Lay(f, kind, size), seat = Seat(f, kind);
            bool shown = f.Aim(id).Contains(k.Id), wheel = false;
            var struck = new HashSet<int>();
            f.Events.Clear();
            Quiet(f); f.Play(id);
            for (int i = 0; i < 30; i++)
            {
                foreach (var e in f.Events) if (e.Cue == RoadCue.Hurt && e.By == seat) { if (four.Contains(e.Who)) struck.Add(e.Who); wheel |= e.Who == k.Id; }
                f.Events.Clear();
                Quiet(f); f.Step(Tick);
            }
            return (struck.Count, wheel, shown);
        }

        [Test] public void RamGoesWhereHeCanStrikeSomebody([Values(0, 1)] int arm, [Values(1, 2, 3)] int size)
        {
            var without = With(Ram, arm, size, false);
            Assert.AreEqual(4, without.four, "without a wheel");
            var with = With(Ram, arm, size, true);
            Assert.AreEqual(4, with.four, $"with a wheel rolling; the wheel shown {with.shown}, struck {with.wheel}");
        }

        [Test] public void TheBoltGoesWhereItCanStrikeSomebody([Values(2, 3)] int size)
        {
            Assert.AreEqual(4, With(Bow, 1, size, false).four, "without a wheel");
            Assert.AreEqual(4, With(Bow, 1, size, true).four, "with a wheel rolling");
        }

        /// <summary>It rolls, for so many seconds more, and four small ones are near it: whatever block has it light up strikes it too (4 = a round one). Of the rod the
        /// other way round as well: it strikes nobody it does not show.</summary>
        [Test] public void WhatIsShownOnTheWheelStrikesIt([Values(true, false)] bool around, [Values(1, 2, 3, 4)] int size)
        {
            var said = "";
            foreach (var (kind, arm) in new[] { (Bow, 0), (Bow, 1), (Fire, 0), (Fire, 1), (Thorn, 0), (Frost, 0), (Frost, 1), (Ram, 0), (Ram, 1), (Stone, 0), (Stone, 1), (Stone, 2) })
                foreach (double left in new[] { .9, .7, .5, .4, .36, .3, .2, .1, .03 })
                {
                    var f = Against(new[] { Stone, Frost, kind == Frost || kind == Stone ? Bow : kind }, around);
                    var k = Rears(f, .4);
                    foreach (var u in f.Foes) if (u != k) u.X = 1e5;
                    Quiet(f); f.Play(Lay(f, Frost, 1));
                    Run(f, .05);
                    Assert.IsTrue(k.Hoop);
                    if (k.Rolls < left) continue;
                    while (k.Rolls > left) Run(f, Tick);
                    f.Heroes[Seat(f, kind)].Arm = arm;
                    int n = 0;
                    foreach (var u in f.Foes)
                    {
                        if (u == k || u.Down) continue;
                        u.X = 1e5;
                        if (++n > 4) continue;
                        u.Air = u.Ice = u.Shove = 0;
                        u.Hp = u.MaxHp = 1e6;
                        u.X = (around ? k.X : f.Heroes[0].X) + 130 + 20 * n;
                        u.Turn = around ? RoadFight.Turned(k.Turn + .05 * n) : 0;
                    }
                    int id = Lay(f, kind, size == 4 ? 1 : size, size == 4), seat = Seat(f, kind);
                    bool shown = f.Aim(id).Contains(k.Id), struck = false;
                    f.Events.Clear();
                    Quiet(f); f.Play(id);
                    // (Flames of the lantern wait on the ground.)
                    for (int i = 0; i < (arm == 1 && kind == Fire ? 420 : 40) && !struck; i++)
                    {
                        struck = f.Events.Any(e => e.Cue == RoadCue.Hurt && e.By == seat && e.Who == k.Id);
                        f.Events.Clear();
                        Quiet(f); f.Step(Tick);
                    }
                    if (shown && !struck || kind == Frost && arm == 1 && struck && !shown) said += $" [kind {kind} arm {arm}, {left} to roll: shown {shown}, struck {struck}]";
                }
            Assert.IsEmpty(said);
        }

        /// <summary>Attacked from all sides, a row of them stands on one side and the wheel rolls through the bolt's way: it takes nobody's place.</summary>
        [Test] public void TheBoltStrikesAllItShows([Values(1, 2)] int size)
        {
            var said = "";
            for (double off = -.9; off < .95; off += .1)
            {
                var f = Against(new[] { Stone, Frost, Bow }, true);
                var k = Rears(f, .4);
                foreach (var u in f.Foes) if (u != k) u.X = 1e5;
                Quiet(f); f.Play(Lay(f, Frost, 1));
                Run(f, .5);
                Assert.IsTrue(k.Hoop);
                f.Heroes[Seat(f, Bow)].Arm = 1;
                int n = 0, want = size == 1 ? 3 : 7;
                foreach (var u in f.Foes)
                {
                    if (u == k || u.Down) continue;
                    u.X = 1e5;
                    if (++n > want) continue;
                    u.Air = u.Ice = u.Shove = 0;
                    u.Hp = u.MaxHp = 1e6;
                    u.X = Start + 470 + 12 * n;
                    u.Turn = RoadFight.Turned(k.Turn + off);
                }
                int id = Lay(f, Bow, size), seat = Seat(f, Bow);
                var shown = f.Aim(id);
                f.Events.Clear();
                Quiet(f); f.Play(id);
                var struck = new HashSet<int>();
                Run(f, .7, () => { foreach (var e in f.Events) if (e.Cue == RoadCue.Hurt && e.By == seat) struck.Add(e.Who); f.Events.Clear(); });
                Assert.AreEqual(want, shown.Count, $"{off:0.0}: shown");
                if (shown.Any(x => !struck.Contains(x))) said += $" [{off:0.0}: {shown.Count(x => !struck.Contains(x))} shown and not struck, the wheel {struck.Contains(k.Id)}]";
            }
            Assert.IsEmpty(said);
        }

        /// <summary>Its ring is about to turn gold, as it stands right before them or while it charges, through roots too: that its trick will go against its own is
        /// shown only if it will, whoever breaks the ring.</summary>
        [TestCase(RoadKits.Lurker, false, false)]
        [TestCase(RoadKits.Lurker, true, false)]
        [TestCase(RoadKits.Lurker, true, true)]
        [TestCase(RoadKits.Boar, false, false)]
        [TestCase(RoadKits.Boar, true, false)]
        [TestCase(RoadKits.Boar, true, true)]
        [TestCase(RoadKits.Revenant, false, false)]
        public void TheTrickIsShownOnlyIfItComes(int big, bool rams, bool roots)
        {
            var said = "";
            foreach (bool around in new[] { false, true })
            foreach (var (kind, arm, pick) in new[] { (Bow, 0, 0), (Bow, 1, 0), (Bow, 0, 2), (Ram, 0, 0), (Ram, 1, 0) })
                foreach (int size in new[] { 1, 2 })
                {
                    int lies = 0, came = 0;
                    for (double left = .40; left < 1; left += Tick)
                    {
                        var f = Against(new[] { Stone, Frost, kind }, around, null, 12, big);
                        RoadUnit k = null;
                        for (int i = 0; i < 3600 && !(k != null && k.Big && k.Rams == rams && k.Wind - k.T <= left); i++)
                        {
                            if (roots && f.Beds.Count == 0) f.Beds.Add(new RoadPatch { Size = 1, X0 = Start - 200, X1 = Start + 2000, Left = 99, Of = 99 });
                            Quiet(f); f.Step(Tick);
                            f.Row.Clear();
                            foreach (var u in f.Foes) u.Hp = u.MaxHp = 1e6;
                            k = f.Closing;
                        }
                        Assert.IsTrue(k != null && k.Big && k.Rams == rams);
                        var h = f.Heroes[Seat(f, kind)];
                        h.Arm = arm;
                        h.Pick = pick;
                        int n = 0;
                        foreach (var u in f.Foes)
                        {
                            if (u == k) continue;
                            u.Air = u.Ice = u.Shove = 0;
                            u.X = 1e5;
                            if (++n > 3) continue;
                            // On its way as a wheel, or behind the helmet, or before the spikes.
                            u.X = big != RoadKits.Lurker ? k.X + 60 + 10 * n : around ? Start + 262 + n : k.X + 580 + 5 * n;
                            u.Turn = !around ? 0 : big != RoadKits.Lurker ? k.Turn : RoadFight.Turned(k.Turn + 1.5);
                        }
                        int id = Lay(f, kind, size), shown = f.Aim(id).Count;
                        double t = k.T;
                        k.T = k.Wind - 5;
                        int plain = f.Aim(id).Count;
                        k.T = t;
                        Quiet(f); f.Play(id);
                        Run(f, 1.5);
                        if (f.Hoops + f.Blunders + f.Bowled > 0) came++;
                        else if (shown > plain) lies++;
                    }
                    Assert.Greater(came, 0, $"kind {kind} arm {arm} pick {pick} size {size}");
                    if (lies > 0) said += $" [around {around} kind {kind} arm {arm} pick {pick} size {size}: {lies} times shown, not done]";
                }
            Assert.IsEmpty(said);
        }

        /// <summary>Just before the ring is gold: his rod strikes at once, so nobody but the Lurker is shown; once it is gold all are who will be bowled over.</summary>
        [Test] public void TheRodShowsTheRoundOnlyIfThereIsOne([Values(.65, .55, .45)] double left)
        {
            var f = Against(new[] { Stone, Frost, Bow }, true, new[] { 0, 1, 0 });
            Rears(f, left);
            foreach (var u in f.Foes) if (!u.Big) { u.X = Start + 260; u.Hp = u.MaxHp = 1e6; }
            int id = Lay(f, Frost, 1), shown = f.Aim(id).Count;
            Quiet(f); f.Play(id);
            Run(f, .3);
            Assert.AreEqual(left < .5 ? 1 : 0, f.Hoops);
            if (f.Hoops == 0) Assert.AreEqual(1, shown); else Assert.Greater(shown, 5);
        }

        /// <summary>Blocks at random, everything there is, whole fights: nothing hangs, is lost or counted twice.</summary>
        [Test] public void NothingHangs([Values(0, 1, 2, 3, 4, 5)] int part)
        {
            int hoops = 0, rolls = 0;
            for (int seed = part * 1000; seed < part * 1000 + 24; seed++)
            {
                var r = new Random(seed);
                var kinds = new[] { Stone, Fire, Bow, Ram, Frost, Thorn }.OrderBy(_ => r.Next()).Take(3).ToArray();
                if (!kinds.Any(x => x == Bow || x == Ram || x == Frost)) kinds[0] = Frost;
                int[] All(Func<int> of) => Enumerable.Range(0, MaskClimb.Kinds).Select(_ => of()).ToArray();
                bool ring = r.Next(3) > 0;
                var others = new[] { RoadKits.Toad, RoadKits.Boar, RoadKits.Revenant, RoadKits.Lurker, RoadKits.Bandit, RoadKits.Mossling };
                var waves = Enumerable.Range(0, 5).Select(_ => new[] { (RoadKits.Tadpole, 16), (RoadKits.Lurker, 1 + r.Next(3)), (others[r.Next(6)], 1 + r.Next(3)) }).ToList();
                if (!ring && r.Next(2) == 0) waves.Add(new[] { (RoadKits.Bogmother, 1) });
                var stop = new RoadStop { Around = ring, Strong = 3, Crowd = 2, Coat = !ring, Fast = r.Next(4) == 0, Waves = waves.ToArray(), Help = new[] { (RoadKits.Tadpole, 8) } };
                var f = new RoadFight(kinds.Select(RoadKits.Of).ToArray(), stop, seed, All(() => 8), All(() => r.Next(3)), picks: All(() => r.Next(3)), forks: All(() => r.Next(3))) { Safe = r.Next(3) > 0 };
                var fell = new HashSet<int>();
                var since = new Dictionary<int, double>();
                double next = 0;
                for (int i = 0; i < 60 * 240 && !f.Won && !f.Lost; i++)
                {
                    if (f.Time >= next)
                    {
                        next = f.Time + .15 + r.NextDouble() * .8;
                        var c = f.Closing;
                        int size = 1 + r.Next(3);
                        if (f.Row.Count > 0 && r.Next(3) > 0) { var b = f.Row[r.Next(f.Row.Count)]; f.Aim(b.Id); f.Play(b.Id); }
                        else { var hs = f.Heroes.Where(h => !h.Down).ToList(); var h = hs[r.Next(hs.Count)]; int id = Lay(f, h.Kind, size, r.Next(6) == 0); f.Aim(id); f.Play(id); }
                    }
                    f.Step(Tick);
                    foreach (var e in f.Events)
                    {
                        if (e.Cue == RoadCue.Fall && f.Heroes.All(h => h.Id != e.Who)) Assert.IsTrue(fell.Add(e.Who), $"{seed}: {e.Who} fell twice");
                        if (e.Cue == RoadCue.Hoop) hoops++;
                        Assert.IsTrue(double.IsFinite(e.X) && double.IsFinite(e.Amount) && double.IsFinite(e.Z), $"{seed}: {e.Cue}");
                    }
                    f.Events.Clear();
                    foreach (var u in f.Foes)
                    {
                        Assert.IsTrue(double.IsFinite(u.X) && double.IsFinite(u.Turn) && double.IsFinite(u.Hp) && double.IsFinite(u.Walked), $"{seed}: numbers");
                        if (!u.Down && u.Of.Hoops > 0 && u.Hp <= .5 + 1e-9 && u.doomed) { if (!since.TryGetValue(u.Id, out double at)) since[u.Id] = f.Time; else Assert.Less(f.Time - at, 1.6, $"{seed}: hangs doomed"); }
                        if (u.Hoop) { rolls++; Assert.IsTrue(u.Ice <= 0 && u.Air <= 0 && u.Nailed <= 0 && u.Daze <= 0 && !u.Dragged && !u.Swung && !u.Big && u.Doing == RoadAct.None, $"{seed}: held ice {u.Ice} air {u.Air} nailed {u.Nailed} daze {u.Daze} {u.Dragged} {u.Swung} {u.Big} {u.Doing}"); }
                    }
                }
                Assert.AreEqual(fell.Count, f.Fell, $"{seed}: counted");
                if (f.Won && f.Boss == null) Assert.AreEqual(f.Many, f.Fell, $"{seed}: the bar");
                Assert.IsTrue(f.Won || f.Lost, $"{seed}: never ends; {f.Foes.Count(u => !u.Down)} stand: " + string.Join(", ", f.Foes.Where(u => !u.Down).Select(u => $"{u.Kind} x{u.X:0} hp{u.Hp:0.0} rolls{u.Rolls} way ice{u.Ice} daze{u.Daze} {u.Doing}")));
            }
            Assert.Greater(hoops, 10);
        }
    }
}
