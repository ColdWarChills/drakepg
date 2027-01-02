using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The raccoon with the sack and the three weapons he drops, each made for two heroes (Rules/RoadFinds.cs, RoadStick.cs, RoadChilli.cs, RoadBoard.cs; the designer's "if you think
    /// we should build all three now lets do it", 2027-01-02).</summary>
    public class ClimbRoadFindTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8, Hyena = 10, Hare = 11, Mosquito = 12;
        const double Tick = 1 / 60.0, Start = RoadFight.Start;

        static void Quiet(RoadFight f) { foreach (var h in f.Heroes) h.Cool = 999; }
        static void Run(RoadFight f, double seconds, Action each = null) { for (int i = 0; i < seconds * 60; i++) { Quiet(f); f.Step(Tick); each?.Invoke(); } }
        static RoadUnit Who(RoadFight f, int kind) => f.Heroes.Find(h => h.Kind == kind);
        static int Lay(RoadFight f, int kind, int size)
        {
            f.Row.Clear();
            int id = 9000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < (size == 4 ? 1 : size); i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = Who(f, kind).Seat, Round = size == 4 });
            return id;
        }
        static void Use(RoadFight f, int kind, int size) { int id = Lay(f, kind, size); Quiet(f); Assert.AreEqual(size, f.Play(id)); }
        static int[] Each(int value) => Enumerable.Repeat(value, RoadKits.Kinds).ToArray();
        static int[] Of(params (int kind, int value)[] some) { var r = new int[RoadKits.Kinds]; foreach (var (k, v) in some) r[k] = v; return r; }
        /// <summary>Everybody with the weapon that was found for him.</summary>
        static int[] Founds() => Of(RoadFinds.All.Select(f => (f.Kind, f.Arm)).ToArray());

        /// <summary>These alone, all of them there but far off; each test puts them where it wants them.</summary>
        static RoadFight Against(int[] team, int[] arms, bool around = false, int[] picks = null, params (int kind, int many)[] who)
        {
            var f = new RoadFight(team.Select(RoadKits.Of).ToArray(), new RoadStop { Around = around, Waves = new[] { who } }, 3, Each(6), arms, picks: picks) { Safe = true };
            Run(f, .3);
            foreach (var u in f.Foes) { u.X = 1e5 + 400 * u.Id; u.HeavyIn = 99; u.way = 1; u.lick = 99; }
            return f;
        }
        static double Edge(RoadFight f) => f.Around ? Start + RoadFight.Hold : f.Front.X + f.Front.Wide;
        static RoadUnit Put(RoadFight f, RoadUnit u, double far, double turn = 0) { u.X = Edge(f) + far; u.Turn = turn; u.Air = u.Shove = 0; u.Cool = 99; u.Fast = 0; u.Walking = false; return u; }
        static RoadUnit Freeze(RoadUnit u) { u.Ice = u.IceOf = 9; return u; }
        static RoadUnit Tough(RoadUnit u) { u.Hp = u.MaxHp = 1e6; return u; }
        static List<RoadUnit> Small(RoadFight f) => f.Foes.Where(u => !u.Down && u.Of.Small).ToList();
        static RoadUnit Big(RoadFight f) => f.Foes.First(u => !u.Down && u.Of.HeavyEvery > 0);
        static List<RoadEvent> Told(RoadFight f, double seconds, Action each = null)
        {
            var all = new List<RoadEvent>();
            f.Events.Clear();
            Run(f, seconds, () => { all.AddRange(f.Events); f.Events.Clear(); each?.Invoke(); });
            return all;
        }
        /// <summary>The same, with what has happened in this moment already.</summary>
        static List<RoadEvent> After(RoadFight f, double seconds)
        {
            var now = f.Events.ToList();
            now.AddRange(Told(f, seconds));
            return now;
        }
        /// <summary>His block, used now, and everything that comes of it.</summary>
        static List<RoadEvent> Uses(RoadFight f, int kind, int size, double seconds)
        {
            f.Events.Clear();
            Use(f, kind, size);
            return After(f, seconds);
        }
        static List<int> Hit(RoadFight f, List<RoadEvent> told, int kind) => told.Where(e => e.Cue == RoadCue.Hurt && e.By == Who(f, kind).Seat && e.Size > 0).Select(e => e.Who).Distinct().ToList();
        static void Strike(RoadFight f, RoadUnit to, double amount, int by, int size)
        {
            var hurt = typeof(RoadFight).GetMethod("Hurt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var all = hurt.GetParameters().Select(p => p.HasDefaultValue ? p.DefaultValue : null).ToArray();
            (all[0], all[1], all[2], all[3]) = (to, amount, by, size);
            hurt.Invoke(f, all);
        }
        static void Rears(RoadFight f, RoadUnit u, double left)
        {
            u.HeavyIn = 0;
            for (int i = 0; i < 1200 && !(u.Big && u.Wind - u.T <= left); i++) { Quiet(f); f.Step(Tick); foreach (var o in f.Foes) if (o != u) o.HeavyIn = 99; }
            Assert.IsTrue(u.Big && !u.Struck && f.Closing == u, "it draws back");
        }

        // --- When he comes, and what stays ---

        static RoadGains Gains(params int[] owned)
        {
            var g = new RoadGains();
            foreach (int k in owned) g.Has[k] = 1;
            g.Mend();
            return g;
        }
        static RoadGains All() => Gains(RoadKits.Guests.Select(k => k.Kind).ToArray());
        /// <summary>A fight he walks through; `falls`: they fell him, and the weapon lies there.</summary>
        static RoadFight Fought(RoadGains g, bool falls)
        {
            var f = new RoadFight(g.Three(), new RoadStop { Waves = new[] { new[] { (RoadKits.Sprout, 1) }, new[] { (RoadKits.Sprout, 1) } } }, 5, find: g.Sack) { Safe = true };
            for (int i = 0; i < 60 * 20 && !f.Foes.Exists(u => u.Sack) && f.Loot >= 0; i++) { f.Step(Tick); foreach (var u in f.Foes.ToList()) if (!u.Down && !u.Sack) Strike(f, u, 1e6, 0, 0); }
            if (falls && f.Loot >= 0) Strike(f, f.Foes.Find(u => u.Sack), 1e6, 0, 0);
            return f;
        }

        [Test]
        public void TheyAreKeptByTheirNumbers()
        {
            // The numbers stand in the progress file: never another order.
            CollectionAssert.AreEqual(new[] { (0, Stone, Frost, 3), (1, Thorn, Fire, 2), (2, Hyena, Bow, 2) }, RoadFinds.All.Select(f => (f.Number, f.Kind, f.With, f.Arm)));
            // None of them is one that is sold.
            foreach (var f in RoadFinds.All) Assert.AreEqual(RoadKits.Of(f.Kind).Arms, f.Arm);
        }

        [Test]
        public void HeComesForTwoWhoAreThereAndFirstForThoseWhoGo()
        {
            Assert.AreEqual(-1, Gains().Sack, "with the first three none of them has both");
            Assert.AreEqual(RoadFinds.Stick, Gains(Frost).Sack);
            Assert.AreEqual(RoadFinds.Chilli, Gains(Thorn).Sack);
            Assert.AreEqual(RoadFinds.Darts, Gains(Hyena).Sack);
            var g = All();
            Assert.AreEqual(RoadFinds.Stick, g.Sack);
            g.Team = new[] { Hare, Hyena, Mosquito };
            g.Mend();
            Assert.AreEqual(RoadFinds.Darts, g.Sack);
            g.Team = new[] { Thorn, Fire, Hyena };
            g.Mend();
            Assert.AreEqual(RoadFinds.Chilli, g.Sack, "both go");
        }

        [Test]
        public void EveryThirdFightAndEachOnlyOnce()
        {
            var g = All();
            var came = new List<int>();
            for (int i = 0; i < 12; i++)
            {
                int sack = g.Sack;
                came.Add(sack);
                // (Asked again it is the same one: leaving the fight changes nothing.)
                Assert.AreEqual(sack, g.Sack);
                g.Bank(Fought(g, true), 0);
                if (sack >= 0) Assert.IsTrue(g.HasFind(sack));
            }
            CollectionAssert.AreEqual(new[] { 0, -1, -1, 1, -1, -1, 2, -1, -1, -1, -1, -1 }, came);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, g.Found);
        }

        [Test]
        public void IfHeGetsAwayHeComesAgainTheNextTime()
        {
            var g = All();
            var f = Fought(g, false);
            Assert.IsNull(f.Found);
            g.Bank(f, 0);
            CollectionAssert.IsEmpty(g.Found);
            Assert.AreEqual(RoadFinds.Stick, g.Sack);
        }

        [Test]
        public void WhatIsFoundCanBeHeldAndStays()
        {
            var g = All();
            Assert.IsFalse(g.Hold(Hyena, 2));
            g.Take(RoadFinds.All[RoadFinds.Darts]);
            Assert.AreEqual(0, g.Holds[Hyena], "not his yet");
            g.Found = new[] { 2 };
            g.Take(RoadFinds.All[RoadFinds.Darts]);
            Assert.AreEqual(2, g.Holds[Hyena]);
            g.Mend();
            Assert.AreEqual(2, g.Holds[Hyena]);
            // (Not what lies between: that one is for sale.)
            Assert.IsFalse(g.Hold(Hyena, 1));
            Assert.IsTrue(g.Hold(Hyena, 0));
            Assert.IsTrue(g.Hold(Hyena, 2));
            // What cannot be is put right.
            g.Found = new[] { 2, 2, 9, -1 };
            g.Since = -4;
            g.Mend();
            CollectionAssert.AreEqual(new[] { 2 }, g.Found);
            Assert.AreEqual(0, g.Since);
            g.Found = null;
            g.Mend();
            Assert.AreEqual(0, g.Holds[Hyena], "a weapon he never found");
        }

        [Test]
        public void AFileFromBeforeHasHimComeAtOnce()
        {
            var g = JsonConvert.DeserializeObject<RoadGains>("{\"Paper\":1200,\"Fights\":31,\"Won\":6,\"Climb\":2,\"Has\":[0,0,0,1,0,1,0,0,1,0,1,1,1,1],\"Team\":[11,10,12],\"Rest\":[6,1,0,8,5,3,13],\"Arms\":[0,0,0,0,0,0,1,0,0,0,0,1,1,0],\"Holds\":[0,0,0,0,0,0,1,0,0,0,0,1,1,0]}");
            g.Mend();
            CollectionAssert.AreEqual(new[] { 11, 10, 12 }, g.Team);
            CollectionAssert.IsEmpty(g.Found);
            Assert.AreEqual(RoadFinds.Darts, g.Sack);
            Assert.AreEqual(1, g.Holds[Hare]);
        }

        /// <summary>In every fight of every climb he comes once, in its middle, falls like everybody else, and the fight ends as it does without him.</summary>
        [Test]
        public void HeComesAndFallsInEveryFight([Values(0, 1, 2, 3, 4, 5, 6, 7, 8, 9)] int fight, [Values(0, 2)] int climb)
        {
            var g = All();
            g.Climb = climb;
            g.Won = 10;
            g.Mend();
            var stop = g.Stop(fight);
            // (Strong enough to win by pressing whatever lies there.)
            var f = new RoadFight(g.Three(), stop, 7, Each(40), find: g.Sack) { Safe = true };
            int came = 0, wave = -1;
            var seen = new HashSet<int>();
            var told = new List<RoadEvent>();
            for (int n = 0; n < 400 * 60 && !f.Won; n++)
            {
                f.Step(Tick);
                foreach (var u in f.Foes) if (u.Sack && seen.Add(u.Id)) { came++; wave = f.Waves - 1; }
                told.AddRange(f.Events.Where(e => e.Cue == RoadCue.Dropped));
                f.Events.Clear();
                if (n % 20 == 0 && f.Row.Count > 0) f.Play(f.Row[0].Id);
            }
            Assert.IsTrue(f.Won);
            Assert.AreEqual((1, f.SackWave), (came, wave));
            Assert.Greater(wave, 0);
            Assert.AreEqual(1, told.Count);
            Assert.AreEqual(RoadFinds.All[RoadFinds.Stick], f.Found);
            if (stop.Help == null) Assert.AreEqual(f.Many, f.Fell);
        }

        // --- Stone's hockey stick, with Frost ---

        static readonly int[] Rink = { Stone, Frost, Bow };

        [Test]
        public void WithNobodyFrozenItIsTheHammer([Values(1, 2, 3, 4)] int size, [Values(false, true)] bool around)
        {
            List<string> Goes(int arm)
            {
                var f = Against(Rink, Of((Stone, arm)), around, null, (RoadKits.Tadpole, 12), (RoadKits.Bandit, 3));
                for (int i = 0; i < 15; i++) Put(f, f.Foes[i], 30 + 40 * i, i);
                return Uses(f, Stone, size, 1).Select(e => $"{e.Cue} {e.Who} {e.X:0.0} {e.Amount:0.0}").Append(string.Join(" ", f.Foes.Select(u => u.X.ToString("0.0")))).ToList();
            }
            CollectionAssert.AreEqual(Goes(0), Goes(3));
        }

        [Test]
        public void WhoeverIsFrozenSlidesThroughTheOthers([Values(1, 2, 3)] int size)
        {
            var f = Against(Rink, Founds(), false, null, (RoadKits.Bandit, 1), (RoadKits.Tadpole, 6), (RoadKits.Mossling, 1));
            var puck = Tough(Freeze(Put(f, f.Foes.Find(u => u.Kind == RoadKits.Bandit), 40)));
            var s = Small(f);
            for (int i = 0; i < 6; i++) Put(f, s[i], 120 + 90 * i);
            var big = Tough(Put(f, Big(f), 180));
            double from = puck.X, way = new[] { 233, 310, 388 }[size - 1];
            var told = Uses(f, Stone, size, .7);
            Assert.AreEqual(1, told.Count(e => e.Cue == RoadCue.Pucked && e.Who == puck.Id));
            Assert.AreEqual(from + way, puck.X, 14, "so far it slides");
            Assert.Greater(puck.Ice, 0, "and it is still in its ice");
            Assert.IsFalse(puck.Puck || puck.Rolls > 0);
            for (int i = 0; i < 6; i++) Assert.AreEqual(120 + 90 * i <= 40 + way + puck.Wide, s[i].Down, $"the one {120 + 90 * i} px off");
            Assert.AreEqual(1, told.Count(e => e.Cue == RoadCue.Hurt && e.Who == big.Id), "each is struck once");
            Assert.IsTrue(told.Where(e => e.Cue == RoadCue.Hurt).All(e => e.By == Who(f, Stone).Seat && e.Size == size));
        }

        [Test]
        public void TheMoreAreJoinedTheMoreSlide()
        {
            for (int size = 1; size <= 3; size++)
            {
                var f = Against(Rink, Founds(), false, null, (RoadKits.Bandit, 10));
                for (int i = 0; i < 10; i++) Tough(Freeze(Put(f, f.Foes[i], 40 + 60 * i)));
                Assert.AreEqual(RoadFight.Count(Stone, size, 3), Uses(f, Stone, size, .7).Count(e => e.Cue == RoadCue.Pucked));
                Assert.IsTrue(f.Foes.All(u => u.Rolls <= 0 && !u.Puck));
            }
        }

        [Test]
        public void WhomTheBlowFellsFallsWhereItComesToLie()
        {
            var f = Against(Rink, Founds(), false, null, (RoadKits.Tadpole, 2));
            var s = Small(f);
            var puck = Freeze(Put(f, s[0], 30));
            Put(f, s[1], 1e4);
            double from = puck.X;
            Use(f, Stone, 1);
            Assert.IsTrue(puck.doomed && !puck.Down && puck.Puck);
            var told = Told(f, .6);
            Assert.IsTrue(puck.Down);
            Assert.AreEqual(from + 233, told.Single(e => e.Cue == RoadCue.Fall).X, 14);
        }

        // (A crocodile put its tail in its mouth and came down far behind the three, and the small ones stuck on the boar's back: a fresh reader, 2027-01-02.)
        [Test]
        public void WhoeverHasATrickOfItsOwnSlidesLikeTheOthers([Values(RoadKits.Boar, RoadKits.Toad, RoadKits.Lurker, RoadKits.Revenant, RoadKits.Mammoth)] int kind, [Values(1, 2, 3)] int size,
            [Values(false, true)] bool around)
        {
            var f = Against(Rink, Founds(), around, null, (kind, 1), (RoadKits.Tadpole, 8));
            if (!around) Run(f, 6);
            double turn = around ? .4 : 0, way = new[] { 233, 310, 388 }[size - 1];
            var u = Tough(Freeze(Put(f, f.Foes.Find(o => o.Kind == kind), 110, turn)));
            var s = Small(f);
            for (int i = 0; i < 8; i++) Put(f, s[i], 250 + 30 * i, turn);
            double from = u.X;
            Lay(f, Stone, size);
            var aim = f.Aim(f.Row[0].Id);
            var shown = s.Where(o => aim.Contains(o.Id)).ToList();
            Assert.Greater(shown.Count, 2);
            Assert.AreEqual(1, Uses(f, Stone, size, .7).Count(e => e.Cue == RoadCue.Pucked && e.Who == u.Id));
            Assert.AreEqual(from + way, u.X, 14, "so far it slides");
            Assert.AreEqual(turn, u.Turn, 1e-9);
            Assert.IsFalse(u.Puck || u.Hoop || u.Rolls > 0 || u.Daze > 0);
            Assert.AreEqual(0, u.Spiked, "nobody sticks to it");
            CollectionAssert.AreEquivalent(shown, s.Where(o => o.Down));
        }

        [Test]
        public void ABigOneThatFallsByItFallsWhereItComesToLie([Values(RoadKits.Boar, RoadKits.Toad, RoadKits.Lurker, RoadKits.Revenant, RoadKits.Mammoth)] int kind, [Values(false, true)] bool around)
        {
            var f = Against(Rink, Founds(), around, null, (kind, 1));
            if (!around) Run(f, 6);
            var u = Freeze(Put(f, f.Foes[0], 110, around ? .4 : 0));
            u.Hp = 5;
            double from = u.X;
            Use(f, Stone, 3);
            Assert.IsTrue(u.doomed && !u.Down && u.Puck);
            var told = Told(f, .7);
            Assert.IsTrue(u.Down);
            Assert.AreEqual(from + 388, u.X, 14, "in front of the three");
            Assert.AreEqual(1, told.Count(e => e.Cue == RoadCue.Fall && e.Who == u.Id));
            Assert.IsTrue(f.Won);
        }

        [Test]
        public void WhoeverSlidesComesToLieInALostFightToo()
        {
            var f = Against(Rink, Founds(), false, null, (RoadKits.Bandit, 2));
            f.Safe = false;
            var u = Tough(Freeze(Put(f, f.Foes[0], 120)));
            Use(f, Stone, 3);
            Run(f, .1);
            Assert.IsTrue(u.Puck);
            foreach (var h in f.Heroes) { h.Hp = 0; h.Down = true; }
            Run(f, 1);
            Assert.IsTrue(f.Lost);
            Assert.IsFalse(u.Puck || u.Rolls > 0);
        }

        [Test]
        public void AGiantOnlyFeelsIt()
        {
            var f = Against(Rink, Founds(), false, null, (RoadKits.Thornheart, 1));
            var g = Tough(Freeze(Put(f, f.Foes[0], 30)));
            double x = g.X, hp = g.Hp;
            CollectionAssert.DoesNotContain(Uses(f, Stone, 3, .6).Select(e => e.Cue), RoadCue.Pucked);
            // (His wall pushes it back a little, as with the hammer.)
            Assert.AreEqual(x, g.X, 40);
            Assert.AreEqual(hp - 2 * 12 * Who(f, Stone).Might, g.Hp, 1e-3);
        }

        // --- Thorn's chilli seeds, with Fire ---

        static readonly int[] Garden = { Stone, Thorn, Fire };

        [Test]
        public void WithoutFireTheyAreTheFlowersOfTheSeedBag([Values(1, 2, 3, 4)] int size, [Values(false, true)] bool around)
        {
            List<string> Goes(int arm)
            {
                var f = Against(new[] { Stone, Thorn, Bow }, Of((Thorn, arm)), around, null, (RoadKits.Tadpole, 20));
                for (int i = 0; i < 20; i++) Put(f, f.Foes[i], 200 + 20 * i, i);
                return Uses(f, Thorn, size, 6).Select(e => $"{e.Cue} {e.Who} {e.X:0.0} {e.Amount:0.0}").ToList();
            }
            CollectionAssert.AreEqual(Goes(1), Goes(2));
        }

        [Test]
        public void EveryBlockOfFiresSetsThemAllAlight([Values(1, 2, 3, 4)] int fire, [Values(1, 2, 3)] int size, [Values(false, true)] bool around)
        {
            var f = Against(Garden, Founds(), around, null, (RoadKits.Bandit, 12));
            for (int i = 0; i < 12; i++) Tough(Put(f, f.Foes[i], 300 + 20 * i, .5 * i));
            Use(f, Thorn, size);
            Run(f, .5);
            f.Events.Clear();
            Use(f, Fire, fire);
            Assert.AreEqual(size, f.Events.Count(e => e.Cue == RoadCue.Lit));
            Assert.AreEqual(size, f.Shots.Count(s => s.Look == RoadLook.Pepper), "each spits in the same moment");
            Assert.IsTrue(f.Flowers.All(w => w.Lit));
            var told = Told(f, 2);
            Assert.AreEqual(3 * size, told.Count(e => e.Cue == RoadCue.Land && e.Look == RoadLook.Pepper) + f.Shots.Count(s => s.Look == RoadLook.Pepper), .01 + size);
            // They burn no longer if he does it again, and after five seconds they are gone.
            f.Events.Clear();
            Use(f, Fire, 1);
            Assert.AreEqual(0, f.Events.Count(e => e.Cue == RoadCue.Lit));
            Run(f, 3.2);
            Assert.AreEqual(0, f.Flowers.Count);
        }

        [Test]
        public void FireFirstSetsNothingAlight()
        {
            var f = Against(Garden, Founds(), false, null, (RoadKits.Tadpole, 12));
            for (int i = 0; i < 12; i++) Tough(Put(f, f.Foes[i], 300 + 20 * i));
            Use(f, Fire, 2);
            Use(f, Thorn, 2);
            Assert.AreEqual(0, Told(f, 6).Count(e => e.Cue == RoadCue.Lit));
        }

        [Test]
        public void TheirFireBurstsNobody([Values(0, 1, 2)] int talent)
        {
            var f = new RoadFight(Garden.Select(RoadKits.Of).ToArray(), new RoadStop { Waves = new[] { new[] { (RoadKits.Tadpole, 14) } } }, 3, Each(6), Founds(), forks: Of((Fire, talent))) { Safe = true };
            Run(f, .3);
            foreach (var u in f.Foes) { u.X = 1e5 + 400 * u.Id; u.HeavyIn = 99; u.way = 1; }
            Use(f, Thorn, 3);
            Run(f, 1.5);
            // Fire's own ball finds nobody: they only come now, farther apart than a common burst reaches and nearer than a wide one.
            Use(f, Fire, 1);
            Run(f, 1.2);
            for (int i = 0; i < f.Foes.Count; i++) { var u = Put(f, f.Foes[i], 330 + 62 * i); u.Hp = u.MaxHp = 1; }
            var told = Told(f, 1.7);
            Assert.Greater(told.Count(e => e.Cue == RoadCue.Fall), 0);
            Assert.AreEqual(0, told.Count(e => e.Cue == RoadCue.Pop));
        }

        [Test]
        public void TheirFireIsNoSingleBlockOfFires([Values(0, 1, 2)] int talent, [Values(0, 1, 2)] int where)
        {
            // A big one on the road and on the round deck, and three raccoons in a coat, who only come on the road.
            bool around = where == 1, coat = where == 2;
            int kind = coat ? RoadKits.Coat : RoadKits.Mossling;
            var f = new RoadFight(Garden.Select(RoadKits.Of).ToArray(), new RoadStop { Around = around, Coat = coat, Waves = new[] { new[] { (coat ? RoadKits.Bandit : kind, coat ? 3 : 1) } } }, 3, Each(6), Founds(),
                forks: Of((Fire, talent))) { Safe = true };
            Run(f, .3);
            var u = f.Foes.Single();
            Assert.AreEqual(kind, u.Kind);
            u.X = 1e5;
            u.HeavyIn = 99;
            u.way = 1;
            Use(f, Thorn, 1);
            Run(f, 1.5);
            // Fire's own ball finds nobody: it only comes now, and only the plant's fire strikes it.
            Use(f, Fire, 1);
            Run(f, 1.2);
            Tough(Put(f, u, 330));
            var told = Told(f, 1.7, () => Assert.AreEqual(0, u.Embers));
            Assert.Greater(told.Count(e => e.Cue == RoadCue.Hurt && e.Who == u.Id && e.Look == RoadLook.Pepper), 0);
            // A single block of Fire's own does set it on fire, with the first of the two talents.
            Use(f, Fire, 1);
            double most = 0;
            Told(f, 1, () => most = Math.Max(most, u.Embers));
            Assert.AreEqual(talent == 1, most > 0);
        }

        [Test]
        public void OneBallOfFireFellsASmallOne([Values(0, 4, 9)] int level)
        {
            // In the fight that is made for this level.
            var stop = RoadKits.Road[level];
            var f = new RoadFight(Garden.Select(RoadKits.Of).ToArray(), new RoadStop { Crowd = stop.Crowd, Waves = new[] { new[] { (RoadKits.Tadpole, 1) } } }, 3, Each(level), Founds()) { Safe = true };
            Run(f, .3);
            var s = Put(f, f.Foes[0], 300);
            Use(f, Thorn, 1);
            Use(f, Fire, 1);
            f.Shots.RemoveAll(o => o.Look == RoadLook.FireBall || o.Look == RoadLook.Seed);
            Told(f, .4);
            Assert.IsTrue(s.Down);
        }

        // --- The hyena's dartboard, with Ranger ---

        static readonly int[] Range = { Stone, Hyena, Bow };

        /// <summary>A crowd round one of them, and the board on him.</summary>
        static RoadFight Hung(bool around = false, int pick = 0, int bow = 0, int size = 2, int[] team = null, int small = 14, bool leaps = false)
        {
            var f = Against(team ?? Range, Of((Hyena, 2), (Bow, bow)), around, Of((Bow, pick), (Hyena, leaps ? 2 : 0)), (RoadKits.Bandit, small));
            for (int i = 0; i < small; i++) Tough(Put(f, f.Foes[i], 230 + 12 * (i % 7), .5 + .05 * (i % 3)));
            Use(f, Hyena, size);
            for (int i = 0; i < 90 && f.Boards.Count == 0; i++) Run(f, Tick);
            Assert.AreEqual(1, f.Boards.Count);
            Run(f, .3);
            return f;
        }

        [Test]
        public void TheBoardIsHisFaceAndStaysWhenTheyHaveDone([Values(1, 2, 3)] int size)
        {
            var with = Hung(size: size);
            var wears = with.Unit(with.Boards[0].On);
            Assert.Greater(wears.Faced, 0);
            while (with.Brawls.Count > 0) Run(with, Tick);
            Run(with, .1);
            Assert.AreEqual(1, with.Boards.Count);
            Run(with, 5);
            Assert.AreEqual(0, with.Boards.Count, "five seconds more");
            // Without Ranger it comes off with the brawl.
            var without = Hung(size: size, team: new[] { Stone, Hyena, Fire });
            while (without.Brawls.Count > 0) Run(without, Tick);
            Run(without, .1);
            Assert.AreEqual(0, without.Boards.Count);
        }

        [Test]
        public void WithHisSecondTalentTheBoardLeapsOnWithTheFace()
        {
            var f = Hung(leaps: true);
            int first = f.Boards[0].Id;
            while (f.Brawls.Count > 0) { Run(f, Tick); Assert.LessOrEqual(f.Boards.Count, 1); }
            for (int i = 0; i < 90 && f.Brawls.Count == 0; i++) { Run(f, Tick); Assert.LessOrEqual(f.Boards.Count, 1); }
            Assert.AreNotEqual(first, f.Boards.Single().Id);
        }

        [Test]
        public void TheRoundFaceIsNoBoard()
        {
            var f = Against(Range, Founds(), false, null, (RoadKits.Bandit, 12));
            for (int i = 0; i < 12; i++) Tough(Put(f, f.Foes[i], 230 + 12 * i));
            Use(f, Hyena, 4);
            Run(f, 1);
            Assert.Greater(f.Brawls.Count, 0);
            Assert.AreEqual(0, f.Boards.Count);
        }

        [Test]
        public void AllHisArrowsFlyThereAndOneBlockUsesItUp([Values(1, 2, 3)] int size, [Values(0, 2)] int pick, [Values(false, true)] bool around)
        {
            var f = Hung(around, pick);
            int id = Lay(f, Bow, size);
            var shown = f.Aim(id);
            f.Events.Clear();
            Quiet(f);
            f.Play(id);
            int arrows = f.Shots.Count;
            Assert.AreEqual(pick == 2 ? RoadFight.Rains(size) : RoadFight.Count(Bow, size, 0), arrows);
            Assert.IsTrue(f.Shots.All(s => s.board == f.Boards[0]));
            var told = Told(f, 1.2);
            Assert.AreEqual(arrows, told.Count(e => e.Cue == RoadCue.Pinned));
            Assert.AreEqual(1, told.Single(e => e.Cue == RoadCue.Unpinned).Amount, "his arrows broke it");
            CollectionAssert.IsSubsetOf(shown, Hit(f, told, Bow));
            Assert.Greater(shown.Count, 3, "a whole heap of them");
            Assert.AreEqual(0, f.Boards.Count);
            // The next block goes where it always goes.
            Use(f, Bow, size);
            Assert.IsTrue(f.Shots.Count > 0 && f.Shots.All(s => s.board == null));
        }

        [Test]
        public void HisCrossbowGoesThroughToItToo([Values(1, 2, 3)] int size, [Values(false, true)] bool around)
        {
            var f = Hung(around, 0, 1);
            int id = Lay(f, Bow, size);
            var shown = f.Aim(id);
            f.Events.Clear();
            Quiet(f);
            f.Play(id);
            var told = Told(f, .8);
            Assert.AreEqual(1, told.Count(e => e.Cue == RoadCue.Pinned));
            CollectionAssert.IsSubsetOf(shown, Hit(f, told, Bow));
            Assert.AreEqual((0, 0), (f.Boards.Count, f.Shots.Count));
        }

        [Test]
        public void WhatHeShootsByHimselfGoesThereToo()
        {
            var f = Hung();
            f.Events.Clear();
            Who(f, Bow).Cool = 0;
            for (int i = 0; i < 40; i++) f.Step(Tick);
            Assert.Greater(f.Events.Count(e => e.Cue == RoadCue.Pinned && e.Size == 0), 0);
            Assert.AreEqual(1, f.Boards.Count, "it uses nothing up");
        }

        [Test]
        public void TheRingIsBrokenAllTheSame([Values(1, 2)] int size, [Values(false, true)] bool around)
        {
            var f = Against(Range, Of((Hyena, 2)), around, null, (RoadKits.Bandit, 9), (RoadKits.Mossling, 1));
            for (int i = 0; i < 9; i++) Tough(Put(f, f.Foes[i], 330 + 12 * i));
            var big = Tough(Put(f, Big(f), 20, Math.PI));
            Use(f, Hyena, 2);
            for (int i = 0; i < 90 && f.Boards.Count == 0; i++) Run(f, Tick);
            Assert.AreNotEqual(big.Id, f.Boards[0].On);
            Rears(f, big, .9);
            Assert.AreEqual(1, f.Boards.Count, "it still hangs");
            int id = Lay(f, Bow, size);
            Assert.AreEqual(big.Id, f.Aim(id)[0]);
            f.Events.Clear();
            Quiet(f);
            f.Play(id);
            var told = Told(f, .6);
            Assert.AreEqual(1, told.Count(e => e.Cue == RoadCue.Broken && e.Who == big.Id));
            Assert.AreEqual(size == 1 ? 0 : 2, told.Count(e => e.Cue == RoadCue.Pinned), "only the others go to the board");
            Assert.AreEqual(size == 1 ? 1 : 0, f.Boards.Count);
        }

        [Test]
        public void WhereItsWearerFallsItStandsOnTheRoad()
        {
            var f = Hung();
            while (f.Brawls.Count > 0) Run(f, Tick);
            var w = f.Unit(f.Boards[0].On);
            double x = w.X;
            Strike(f, w, 1e9, 0, 1);
            Run(f, .1);
            Assert.AreEqual((1, 0), (f.Boards.Count, f.Boards[0].On));
            Assert.AreEqual(x, f.Boards[0].X, 3);
            Use(f, Bow, 1);
            Assert.IsNotNull(f.Shots[0].board);
        }

        [Test]
        public void WithNobodyNearItNoArrowIsLostOnIt()
        {
            var f = Hung();
            while (f.Brawls.Count > 0) Run(f, Tick);
            Strike(f, f.Unit(f.Boards[0].On), 1e9, 0, 1);
            foreach (var u in f.Foes) if (!u.Down) Put(f, u, 700);
            Run(f, .05);
            Use(f, Bow, 2);
            Assert.IsTrue(f.Shots.All(s => s.board == null && s.aim != null));
        }

        // --- All of it ---

        /// <summary>What is shown before a press is what it strikes, with the found weapons too, on the road and in the ring.</summary>
        [Test]
        public void WhatIsShownIsHit([Values(1, 2, 3)] int size, [Values(false, true)] bool around)
        {
            for (int seed = 0; seed < 12; seed++)
            {
                var r = new Random(seed);
                var f = Against(Rink, Founds(), around, null, (RoadKits.Bandit, 12), (RoadKits.Mossling, 2));
                foreach (var u in f.Foes) { Tough(Put(f, u, 20 + r.Next(620), r.NextDouble() * 6.28)); if (r.Next(3) == 0) Freeze(u); }
                int id = Lay(f, Stone, size);
                var shown = f.Aim(id);
                f.Events.Clear();
                Quiet(f);
                f.Play(id);
                var hit = f.Foes.Where(u => u.Air > 0).Select(u => u.Id).ToHashSet();
                hit.UnionWith(Hit(f, After(f, .7), Stone));
                CollectionAssert.AreEquivalent(shown, hit, $"the stick, {seed}");
            }
            for (int seed = 0; seed < 12; seed++)
            {
                var r = new Random(seed);
                var f = Against(Garden, Founds(), around, null, (RoadKits.Bandit, 14));
                foreach (var u in f.Foes) Tough(Put(f, u, 120 + r.Next(500), r.NextDouble() * 6.28));
                Use(f, Thorn, 1 + seed % 3);
                Run(f, .4);
                f.Shots.Clear();
                foreach (var u in f.Foes) u.meant = 0;
                int id = Lay(f, Fire, size);
                var shown = f.Aim(id);
                f.Events.Clear();
                Quiet(f);
                f.Play(id);
                var hit = Hit(f, After(f, .8), Fire);
                CollectionAssert.IsSubsetOf(shown, hit, $"the chilli plants, {seed}");
            }
        }

        /// <summary>Whole fights with the found weapons, whatever is pressed: nobody hangs in the air or slides for ever, no board stays, and everybody who came has fallen in the end.</summary>
        [Test]
        public void NothingHangs([Values(0, 1, 2, 3, 4, 5)] int part)
        {
            int pucks = 0, lit = 0, darts = 0;
            for (int seed = part * 100; seed < part * 100 + 14; seed++)
            {
                var r = new Random(seed);
                var pair = RoadFinds.All[seed % 3];
                var kinds = new[] { Stone, Fire, Bow, Ram, Frost, Thorn, Hyena, Hare, Mosquito }.Where(k => k != pair.Kind && k != pair.With).OrderBy(_ => r.Next()).Take(1).Append(pair.Kind).Append(pair.With).ToArray();
                int[] Any(Func<int> of) => Enumerable.Range(0, RoadKits.Kinds).Select(_ => of()).ToArray();
                var others = new[] { RoadKits.Toad, RoadKits.Boar, RoadKits.Revenant, RoadKits.Lurker, RoadKits.Mossling };
                bool ring = r.Next(3) == 0;
                var waves = Enumerable.Range(0, 5).Select(_ => new[] { (RoadKits.Tadpole, 16), (RoadKits.Bandit, 3), (others[r.Next(5)], 1 + r.Next(2)) }).ToList();
                if (!ring && r.Next(2) == 0) waves.Add(new[] { (r.Next(2) == 0 ? RoadKits.Bogmother : RoadKits.Thornheart, 1) });
                var stop = new RoadStop { Around = ring, Strong = 3, Crowd = 2, Coat = !ring, Fast = r.Next(4) == 0, Waves = waves.ToArray() };
                var f = new RoadFight(kinds.Select(RoadKits.Of).ToArray(), stop, seed, Each(8), Founds(), picks: Any(() => r.Next(3)), forks: Any(() => r.Next(3)), find: seed % 3) { Safe = r.Next(3) > 0 };
                var fell = new HashSet<int>();
                var since = new Dictionary<int, double>();
                double next = 0;
                for (int i = 0; i < 60 * 240 && !f.Won && !f.Lost; i++)
                {
                    if (f.Time >= next)
                    {
                        next = f.Time + .15 + r.NextDouble() * .8;
                        var hs = f.Heroes.Where(h => !h.Down).ToList();
                        int id = Lay(f, hs[r.Next(hs.Count)].Kind, r.Next(7) == 0 ? 4 : 1 + r.Next(3));
                        f.Aim(id);
                        f.Play(id);
                    }
                    f.Step(Tick);
                    foreach (var e in f.Events)
                    {
                        if (e.Cue == RoadCue.Fall && f.Heroes.All(h => h.Id != e.Who)) Assert.IsTrue(fell.Add(e.Who), $"{seed}: {e.Who} fell twice");
                        if (e.Cue == RoadCue.Pucked) pucks++;
                        if (e.Cue == RoadCue.Lit) lit++;
                        if (e.Cue == RoadCue.Pinned) darts++;
                        Assert.IsTrue(double.IsFinite(e.X) && double.IsFinite(e.Amount) && double.IsFinite(e.Z), $"{seed}: {e.Cue}");
                    }
                    f.Events.Clear();
                    foreach (var b in f.Boards) Assert.IsTrue(b.T < b.Time + 1.5 && b.flying >= 0, $"{seed}: a board that stays");
                    foreach (var u in f.Foes)
                    {
                        Assert.IsTrue(double.IsFinite(u.X) && double.IsFinite(u.Turn) && double.IsFinite(u.Hp), $"{seed}: numbers");
                        if (u.Puck) Assert.IsTrue(u.Rolls > 0, $"{seed}: a puck that lies still");
                        if (u.Down || u.doomed && u.Ice > 0 && !u.Puck) { since.Remove(u.Id); continue; }
                        if (u.doomed) { if (!since.TryGetValue(u.Id, out double at)) since[u.Id] = f.Time; else Assert.Less(f.Time - at, 4, $"{seed}: hangs doomed, kind {u.Kind}"); }
                    }
                }
                Assert.IsTrue(f.Won || f.Lost, $"{seed}: it does not end");
                Assert.AreEqual(fell.Count, f.Fell, $"{seed}");
                if (f.Won) { Assert.IsNotNull(f.Found, $"{seed}"); Assert.AreEqual(f.Many, f.Fell, $"{seed}"); }
            }
            Assert.IsTrue(pucks > 0 && lit > 0 && darts > 0, $"{pucks}, {lit}, {darts}");
        }
    }
}
