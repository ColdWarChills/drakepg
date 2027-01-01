using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>The mosquito (Rules/RoadMosquito.cs, RoadStraw.cs; the designer's "one speedy hero, with life steal on hits", 2026-12-27): he lives on whoever cannot hit back.</summary>
    public class ClimbRoadMosquitoTests
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8, Hyena = 10, Hare = 11, Mosquito = 12;
        const double Tick = 1 / 60.0, Start = RoadFight.Start;

        /// <summary>(As if he were at it already: else he would rush to whoever is held.)</summary>
        static void Quiet(RoadFight f) { foreach (var h in f.Heroes) h.Cool = 999; f.feasts = true; }
        static void Run(RoadFight f, double seconds, Action each = null) { for (int i = 0; i < seconds * 60; i++) { Quiet(f); f.Step(Tick); each?.Invoke(); } }
        static RoadUnit Who(RoadFight f, int kind) => f.Heroes.Find(h => h.Kind == kind);
        static RoadUnit He(RoadFight f) => Who(f, Mosquito);
        static int Lay(RoadFight f, int kind, int size)
        {
            f.Row.Clear();
            int id = 90000 + (int)(f.Time * 100) * 10;
            for (int i = 0; i < (size == 4 ? 1 : size); i++) f.Row.Add(new RoadBlock { Id = id + i, Seat = Who(f, kind).Seat, Round = size == 4 });
            return id;
        }
        static void Use(RoadFight f, int size, int kind = Mosquito) { int id = Lay(f, kind, size); Quiet(f); Assert.AreEqual(size, f.Play(id)); }
        static int[] Each(int value) => Enumerable.Repeat(value, RoadKits.Kinds).ToArray();

        /// <summary>These alone, all of them there but far off; each test puts them where it wants them.</summary>
        static RoadFight Against(bool around = false, int level = 9, int[] team = null, int arm = 0, int pick = 0, int fork = 0, params (int kind, int many)[] who)
        {
            var f = new RoadFight((team ?? new[] { Stone, Frost, Mosquito }).Select(RoadKits.Of).ToArray(), new RoadStop { Around = around, Waves = new[] { who } }, 3, Each(level - 1)) { Safe = true };
            var h = He(f);
            h.Arm = arm;
            h.Pick = pick;
            h.Fork = fork;
            Run(f, .3);
            foreach (var u in f.Foes) { u.X = 1e5 + 400 * u.Id; u.HeavyIn = 99; u.way = 1; u.lick = 99; }
            f.Events.Clear();
            return f;
        }
        static double Edge(RoadFight f) => f.Around ? Start + RoadFight.Hold : f.Front.X + f.Front.Wide;
        /// <summary>It stands there, so far before the three.</summary>
        static RoadUnit Put(RoadFight f, RoadUnit u, double far, double turn = 0) { u.X = Edge(f) + far; u.Turn = turn; u.Air = u.Shove = 0; u.Cool = 99; u.Fast = 0; u.Walking = false; return u; }
        static List<RoadUnit> Small(RoadFight f) => f.Foes.Where(u => !u.Down && u.Of.Small).ToList();
        static RoadUnit Big(RoadFight f) => f.Foes.First(u => !u.Down && u.Of.HeavyEvery > 0);
        /// <summary>A crowd of small ones from there on, `apart` px between two.</summary>
        static List<RoadUnit> Crowd(RoadFight f, double from, double apart = 20)
        {
            var s = Small(f);
            for (int i = 0; i < s.Count; i++) Put(f, s[i], from + apart * i, f.Around ? i * Math.PI * 2 / s.Count : 0);
            return s;
        }
        /// <summary>Its ring closes, and so much of it is left.</summary>
        static void Rears(RoadFight f, RoadUnit u, double left)
        {
            u.HeavyIn = 0;
            for (int i = 0; i < 1200 && !(u.Big && u.Wind - u.T <= left); i++) { Quiet(f); f.Step(Tick); foreach (var o in f.Foes) if (o != u) o.HeavyIn = 99; }
            Assert.IsTrue(u.Big && !u.Struck && f.Closing == u, "it draws back");
        }
        /// <summary>Everything that happens in so many seconds.</summary>
        static List<RoadEvent> Told(RoadFight f, double seconds, Action each = null)
        {
            var all = new List<RoadEvent>(f.Events);
            f.Events.Clear();
            Run(f, seconds, () => { all.AddRange(f.Events); f.Events.Clear(); each?.Invoke(); });
            return all;
        }
        static List<RoadEvent> Stings(List<RoadEvent> all) => all.FindAll(e => e.Cue == RoadCue.Stung);
        static double Might(RoadFight f) => He(f).Might;
        static void Freeze(params RoadUnit[] some) { foreach (var u in some) u.Ice = u.IceOf = 3; }
        /// <summary>Nothing fells them.</summary>
        static void Tough(IEnumerable<RoadUnit> some) { foreach (var u in some) u.Hp = u.MaxHp = 1e6; }
        /// <summary>He strikes by himself for so long, the others rest. What happened.</summary>
        static List<RoadEvent> Alone(RoadFight f, double seconds, Action each = null)
        {
            var all = new List<RoadEvent>();
            foreach (var h in f.Heroes) h.Cool = h.Kind == Mosquito ? 0 : 999;
            f.feasts = false;
            f.Events.Clear();
            for (int i = 0; i < seconds * 60; i++)
            {
                foreach (var h in f.Heroes) if (h.Kind != Mosquito) h.Cool = 999;
                f.Step(Tick);
                all.AddRange(f.Events);
                f.Events.Clear();
                each?.Invoke();
            }
            return all;
        }

        // --- By himself ---

        [Test]
        public void HeStrikesTwiceAsOftenAsAnybodyElse()
        {
            foreach (var k in RoadKits.All) if (k.Kind != Mosquito && k.Every > 0) Assert.Less(RoadKits.Mosquito.Every, k.Every * .67, "kind " + k.Kind);
            var f = Against(who: (RoadKits.Mossling, 1));
            Tough(new[] { Put(f, Big(f), 40) });
            Assert.That(Stings(Alone(f, 4.5)).Count, Is.InRange(9, 11));
        }

        [Test]
        public void WhoeverCannotHitBackHeGoesForFirstAndTwiceAsFast()
        {
            var f = Against(who: new[] { (RoadKits.Mossling, 1), (RoadKits.Sprout, 4) });
            var big = Put(f, Big(f), 220);
            Tough(f.Foes);
            Crowd(f, 20);
            big.Ice = big.IceOf = 99;
            var all = Stings(Alone(f, 4.5));
            Assert.IsTrue(all.TrueForAll(e => e.Who == big.Id && e.Amount == 1), "four stand nearer, and only that one cannot hit back");
            Assert.That(all.Count, Is.InRange(18, 21));
            big.Ice = 0;
            Run(f, .5);
            all = Stings(Alone(f, 4.5));
            Assert.That(all.Count, Is.InRange(9, 11));
            Assert.IsTrue(all.TrueForAll(e => e.Who != big.Id && e.Amount == 0), "the nearest ones");
        }

        [Test]
        public void AsSoonAsSomebodyIsHeldHeIsThere()
        {
            // The shortest hold there is: Stone's single wall. The designer hardly ever presses a second block so soon after it, so he has to be there by himself.
            var f = Against(team: new[] { Stone, Thorn, Mosquito }, who: (RoadKits.Sprout, 5));
            Tough(Crowd(f, 20, 10));
            for (int wait = 0; wait < 27; wait += 3)
            {
                Alone(f, 1 + wait * Tick);
                Lay(f, Stone, 1);
                f.Play(f.Row[0].Id);
                double at = f.Time;
                int n = 0;
                for (int i = 0; i < 24; i++)
                {
                    foreach (var h in f.Heroes) if (h.Kind != Mosquito) h.Cool = 999;
                    f.Events.Clear();
                    f.Step(Tick);
                    n += Stings(f.Events).Count(e => e.Amount == 1);
                }
                Assert.GreaterOrEqual(n, 1, "pressed " + wait + " pictures later");
                foreach (var u in f.Foes) Put(f, u, 20 + 10 * (u.Id % 5));
            }
        }

        [Test]
        public void HeFliesFromOneToTheNextAndNeverTwiceIntoTheSame()
        {
            var f = Against(who: (RoadKits.Sprout, 5));
            Tough(Crowd(f, 20));
            var all = Stings(Alone(f, 3));
            for (int i = 1; i < all.Count; i++) Assert.AreNotEqual(all[i - 1].Who, all[i].Who);
            // He says beforehand where he goes, and is there in a blink.
            f.Events.Clear();
            var told = Alone(f, 2);
            foreach (var e in told.Where(e => e.Cue == RoadCue.Darts)) Assert.IsTrue(e.Amount > 0 && f.Unit((int)e.Amount) != null);
            Assert.That(told.Count(e => e.Cue == RoadCue.Darts) - Stings(told).Count, Is.InRange(-1, 1));
        }

        [Test]
        public void HoweverManyThingsMakeHimFasterHeNeverStingsMoreThanNineTimesASecond()
        {
            var f = new RoadFight(new[] { Stone, Thorn, Mosquito }.Select(RoadKits.Of).ToArray(), new RoadStop { Fast = true, Waves = new[] { new[] { (RoadKits.Mossling, 1) } } }, 3, Each(9), forks: Each(2)) { Safe = true };
            Run(f, .3);
            var big = Put(f, Big(f), 60);
            Tough(new[] { big });
            big.way = 1;
            Use(f, 3, Thorn);
            Assert.Greater(f.Sap, 3);
            big.Ice = big.IceOf = 99;
            Assert.That(Stings(Alone(f, 3)).Count, Is.InRange(20, 28));
        }

        // --- What he drinks ---

        [Test]
        public void EveryStingGivesHealthFirstToHimself()
        {
            var f = Against(who: (RoadKits.Mossling, 1));
            Tough(new[] { Put(f, Big(f), 40) });
            var h = He(f);
            h.Hp = 100;
            Who(f, Stone).Hp = 100;
            int n = Stings(Alone(f, 2)).Count;
            Assert.AreEqual(100 + n * h.Might * .75, h.Hp, 1e-6);
            Assert.AreEqual(h.Hp - 100, h.Healed, 1e-6, "and it is counted for the board");
            Assert.AreEqual((0.0, 100.0), (h.Carries, Who(f, Stone).Hp), "as long as he has need of it himself");
            // Out of one that cannot hit back twice as often.
            h.Hp = 100;
            Big(f).Ice = 99;
            int more = Stings(Alone(f, 2)).Count;
            Assert.Greater(more, 1.7 * n);
            Assert.AreEqual(100 + more * h.Might * .75, h.Hp, 1e-6);
        }

        [Test]
        public void WhatHeHasNoNeedOfGoesToWhoeverIsWorstOff()
        {
            var f = Against(who: (RoadKits.Mossling, 1));
            Tough(new[] { Put(f, Big(f), 40) });
            RoadUnit h = He(f), stone = Who(f, Stone), frost = Who(f, Frost);
            // Nobody has lost any: he fills himself up, so far and no farther.
            Alone(f, 20);
            Assert.AreEqual(h.CarriesMost, h.Carries, 1e-6);
            Assert.AreEqual((1.0, 0.0), (h.Full, f.Shared));
            Assert.AreEqual(h.MaxHp * .5, h.CarriesMost, 1e-6);
            double had = h.Carries;
            stone.Hp = stone.MaxHp * .5;
            frost.Hp = frost.MaxHp * .4;
            var fed = Alone(f, .1).FindAll(e => e.Cue == RoadCue.Fed);
            Assert.AreEqual(1, fed.Count);
            Assert.AreEqual(frost.Id, fed[0].Who, "the smallest share of his health left, however much that is");
            Assert.AreEqual(Math.Min(had, frost.MaxHp * .6), fed[0].Amount, h.Might * 1.6);
            Assert.AreEqual(frost.MaxHp * .4 + fed[0].Amount, frost.Hp, 1e-6);
            // In gulps, not in drops.
            var all = Alone(f, 6).FindAll(e => e.Cue == RoadCue.Fed);
            Assert.IsNotEmpty(all);
            foreach (var e in all) Assert.GreaterOrEqual(e.Amount, h.CarriesMost * .15 - 1e-6);
        }

        [Test]
        public void ABlockOfHisGivesAtOnceWhatItHasDrunk()
        {
            var f = Against(who: (RoadKits.Mossling, 1));
            Tough(new[] { Put(f, Big(f), 40) });
            var stone = Who(f, Stone);
            stone.Hp = stone.MaxHp * .3;
            Use(f, 3);
            var all = Told(f, .6);
            var fed = all.FindAll(e => e.Cue == RoadCue.Fed);
            Assert.AreEqual(1, fed.Count, "one gulp, one number");
            Assert.AreEqual((stone.Id, 3), (fed[0].Who, fed[0].Size));
            Assert.AreEqual(Math.Min(He(f).CarriesMost, 26 * Might(f) * .75), fed[0].Amount, 1e-6);
            // Hurt himself he keeps it, and it is told as one number too.
            var h = He(f);
            h.Hp = 10;
            Use(f, 2);
            fed = Told(f, .6).FindAll(e => e.Cue == RoadCue.Fed);
            Assert.AreEqual(1, fed.Count);
            Assert.AreEqual((h.Id, 2), (fed[0].Who, fed[0].Size));
            Assert.AreEqual(12 * Might(f) * .75, fed[0].Amount, 1e-6);
        }

        [Test]
        public void HealthNeverGoesOverWhatSomebodyHas()
        {
            var f = Against(who: (RoadKits.Sprout, 12));
            Crowd(f, 20);
            foreach (var h in f.Heroes) h.Hp = h.MaxHp - 1;
            Freeze(f.Foes.ToArray());
            Use(f, 3);
            Run(f, 2, () => { foreach (var h in f.Heroes) Assert.LessOrEqual(h.Hp, h.MaxHp + 1e-6); Assert.LessOrEqual(He(f).Carries, He(f).CarriesMost + 1e-6); });
        }

        // --- His block ---

        [Test]
        public void TheFirstStingLandsInTheMomentOfThePress([Values(1, 2, 3, 4)] int size, [Values(0, 1)] int arm)
        {
            var f = Against(arm: arm, who: (RoadKits.Sprout, 6));
            Tough(Crowd(f, 20));
            f.Events.Clear();
            Use(f, size);
            Assert.AreEqual(1, Stings(f.Events).Count);
            Assert.AreEqual(1, f.Events.Count(e => e.Cue == RoadCue.Flurry && e.Size == size));
        }

        [Test]
        public void WhoeverCannotHitBackIsFree([Values(1, 2, 3)] int size)
        {
            int many = new[] { 5, 12, 26 }[size - 1];
            Assert.AreEqual(many, RoadFight.Pricks(size, 0));
            // Twenty in the ice, ten on their feet.
            var f = Against(who: (RoadKits.Sprout, 30));
            foreach (var u in f.Foes) u.Hp = u.MaxHp = 5000;
            var all = Crowd(f, 20, 10);
            var ice = all.Where((u, i) => i % 3 != 1).ToArray();
            Freeze(ice);
            Use(f, size);
            var told = Told(f, 1);
            Assert.AreEqual(20, f.Fell, "every one of them, whatever the size of the block");
            Assert.IsTrue(ice.All(u => u.Down));
            Assert.AreEqual((20, 20 + many), (f.Emptied, Stings(told).Count), "and all his other stings on top");
            Assert.AreEqual((20 + many) * Might(f) * .75, f.Drunk, 1e-6);
            // The same crowd on its feet: nobody.
            f = Against(who: (RoadKits.Sprout, 30));
            foreach (var u in f.Foes) u.Hp = u.MaxHp = 5000;
            Crowd(f, 20, 10);
            Use(f, size);
            Assert.AreEqual(many, Stings(Told(f, 1)).Count);
            Assert.AreEqual(0, f.Fell);
        }

        [Test]
        public void HeFliesThroughThemOnce([Values(false, true)] bool around, [Values(1, 2, 3)] int size)
        {
            var f = Against(around, who: new[] { (RoadKits.Sprout, 12), (RoadKits.Mossling, 1) });
            var dice = new Random(size);
            Tough(f.Foes);
            foreach (var u in f.Foes) { Put(f, u, 20 + 300 * dice.NextDouble(), around ? dice.NextDouble() * 6.28 : 0); if (dice.Next(2) == 0) Freeze(u); }
            Use(f, size);
            var way = new List<int>();
            foreach (var e in Stings(Told(f, 1))) if (way.Count == 0 || way[way.Count - 1] != e.Who) way.Add(e.Who);
            Assert.AreEqual(way.Distinct().Count(), way.Count, "nobody twice");
            var units = way.Select(id => f.Foes.Find(u => u.Id == id) ?? f.Unit(id)).ToList();
            if (!around) { for (int i = 1; i < units.Count; i++) Assert.GreaterOrEqual(units[i].X - units[i].Wide, units[i - 1].X - units[i - 1].Wide - 30, "from the nearest to the farthest"); return; }
            double turned = 0;
            for (int i = 1; i < units.Count; i++) turned += (units[i].Turn - units[i - 1].Turn + Math.PI * 4) % (Math.PI * 2);
            Assert.LessOrEqual(turned, Math.PI * 2 + 1e-6, "once round");
        }

        [Test]
        public void EverybodyHasHisOwnWayToHoldThemForHim()
        {
            // Each as in a fight: the other one's block first, then his.
            void Holds(int kind, int arm, int size, double wait, string word, Action<RoadFight> before = null)
            {
                var f = Against(team: new[] { kind == Stone ? Thorn : Stone, kind, Mosquito }, who: (RoadKits.Sprout, 8));
                Who(f, kind).Arm = arm;
                foreach (var u in Crowd(f, 20, 8)) u.Hp = u.MaxHp = 3000;
                before?.Invoke(f);
                Use(f, size, kind);
                Run(f, wait);
                f.Events.Clear();
                Use(f, 2);
                var feast = f.Events.Find(e => e.Cue == RoadCue.Feast);
                Assert.AreEqual(RoadCue.Feast, feast.Cue, word);
                Assert.AreEqual(Who(f, kind).Seat, feast.By, word + ": whose doing it is");
                Assert.Greater(feast.Amount, 2, word);
                Run(f, .6);
                Assert.Greater(f.Fell, 2, word);
            }
            Holds(Frost, 0, 1, .1, "in ice");
            Holds(Stone, 0, 1, .1, "thrown up by the wall");
            Holds(Ram, 1, 3, .4, "dizzy from the hook");
            Holds(Hare, 0, 3, .45, "flat under the stamp");
            Holds(Hyena, 0, 3, 1.1, "busy with their own");
        }

        [Test]
        public void ABigOneThatCannotHitBackIsStungTwiceAsHard()
        {
            foreach (bool ice in new[] { false, true })
            {
                var f = Against(who: (RoadKits.Mossling, 1));
                var big = Put(f, Big(f), 40);
                Tough(new[] { big });
                Use(f, 2);
                Run(f, 1);
                double alone = 1e6 - big.Hp;
                Assert.AreEqual(12 * Might(f) * 1.5, alone, 1e-6);
                Tough(new[] { big });
                double drunk = f.Drunk;
                if (ice) big.Ice = big.IceOf = 3; else big.Nailed = 3;
                Use(f, 2);
                Run(f, 1);
                Assert.AreEqual(alone / 12 * 13 * 2, 1e6 - big.Hp, 1e-6, "one for nothing, and each twice as hard; in ice everybody hits twice as hard: not four times");
                Assert.AreEqual(13 * Might(f) * .75, f.Drunk - drunk, 1e-6);
            }
        }

        [Test]
        public void ARaccoonThatCannotHitBackIsEmptyAtThree()
        {
            var f = Against(who: (RoadKits.Bandit, 8));
            for (int i = 0; i < 8; i++) { Put(f, f.Foes[i], 20 + 20 * i); f.Foes[i].Hp = f.Foes[i].MaxHp = 5000; }
            Freeze(f.Foes.ToArray());
            Use(f, 1);
            Run(f, .5);
            Assert.AreEqual(2, f.Fell, "one for nothing in each, and his five: two of them");
            CollectionAssert.AreEqual(new[] { 1, 2, 2, 2, 2, 2 }, f.Foes.Where(u => !u.Down).Select(u => (int)Math.Round(u.Hp / 5000 * 3)).OrderBy(n => n));
            Use(f, 1);
            Run(f, .6);
            Assert.AreEqual(8, f.Fell, "and the next one gets them all");
        }

        [Test]
        public void WhoeverIsInTheHyenasHeapComesLast()
        {
            var f = Against(team: new[] { Stone, Hyena, Mosquito }, who: new[] { (RoadKits.Sprout, 8), (RoadKits.Mossling, 1) });
            foreach (var u in Crowd(f, 20, 8)) u.Hp = u.MaxHp = 3000;
            var big = Put(f, Big(f), 60);
            Tough(new[] { big });
            foreach (var u in Small(f)) u.Fast = 1;
            Use(f, 3, Hyena);
            Run(f, .2);
            Assert.IsTrue(big.Faced > 0 && f.Foes.Count(u => u.brawl != null) == 8, "they beat the big one up");
            f.Events.Clear();
            double hp = big.Hp;
            Use(f, 1);
            var all = Stings(Told(f, .3));
            Assert.IsTrue(all.Count == 6 && all.TrueForAll(e => e.Who == big.Id), "he helps them");
            Assert.Less(big.Hp, hp - 6 * 2 * 1.5 * Might(f) + 1e-6);
        }

        [Test]
        public void WhoeverHasJustBeenStoppedIsHisForAMoment([Values(RoadKits.Mossling, RoadKits.Thornheart)] int kind)
        {
            // Ranger stops the blow, then he drinks: every one who stops a blow is somebody he can live with, also before a giant.
            var f = Against(team: new[] { Stone, Bow, Mosquito }, who: (kind, 1));
            var big = Put(f, Big(f), 40);
            Tough(new[] { big });
            Rears(f, big, 1);
            Use(f, 3, Bow);
            for (int i = 0; i < 60 && f.Broken == 0; i++) Run(f, Tick);
            Assert.AreEqual(1, f.Broken);
            Run(f, .55);
            Assert.IsTrue(big.Air <= 0 && big.Reels > 0 && RoadFight.Helpless(big), "it stands again and reels");
            f.Events.Clear();
            Use(f, 2);
            Assert.AreEqual(Who(f, Bow).Seat, f.Events.Find(e => e.Cue == RoadCue.Feast).By);
            double hp = big.Hp;
            Run(f, .5);
            Assert.IsFalse(RoadFight.Helpless(big), "and not for long");
            // His own doing is nothing for him: a slap throws it back, and that is all.
            f = Against(fork: 1, who: (RoadKits.Mossling, 1));
            big = Put(f, Big(f), 40);
            Tough(new[] { big });
            Rears(f, big, .3);
            Use(f, 1);
            Run(f, .5);
            Assert.IsTrue(f.Broken == 1 && big.Reels <= 0 && !RoadFight.Helpless(big));
        }

        [Test]
        public void WhatIsHeldAsHePressesCountsForTheWholePress()
        {
            var f = Against(who: (RoadKits.Sprout, 20));
            foreach (var u in Crowd(f, 20, 10)) { u.Hp = u.MaxHp = 400; u.Ice = u.IceOf = .05; }
            Use(f, 3);
            Run(f, 1);
            Assert.AreEqual(20, f.Fell);
        }

        /// <summary>What lights up before a press is whom it stings: in crowds of every kind, held or not, with both weapons, both cards, on the road and from all sides.</summary>
        [Test]
        public void WhatLightsUpIsWhatItStings([Values(false, true)] bool around, [Values(0, 1)] int arm)
        {
            var dice = new Random(5);
            for (int n = 0; n < 120; n++)
            {
                var f = Against(around, arm: arm, pick: n % 3, who: new[] { (RoadKits.Sprout, 9), (RoadKits.Bandit, 3), (RoadKits.Mossling, 2) });
                foreach (var u in f.Foes)
                {
                    Put(f, u, 10 + 500 * dice.NextDouble(), around ? dice.NextDouble() * 6.28 : 0);
                    u.Hp = Math.Max(1, u.MaxHp * dice.NextDouble());
                    if (dice.Next(3) == 0) u.Ice = u.IceOf = 3;
                }
                int size = 1 + n % 4, id = Lay(f, Mosquito, size);
                var aim = f.Aim(id);
                f.Events.Clear();
                Quiet(f);
                f.Play(id);
                var hit = Stings(Told(f, 1.2)).Select(e => e.Who).Distinct().ToList();
                CollectionAssert.AreEquivalent(aim, hit, $"{n}: size {size}");
            }
        }

        /// <summary>Whom Ranger's arrows are on their way to has his one for nothing and no more: the others are for those who need them.</summary>
        [Test]
        public void HeLeavesWhomTheArrowsWillFell()
        {
            foreach (bool shot in new[] { false, true })
            {
                var f = Against(team: new[] { Stone, Bow, Mosquito }, who: new[] { (RoadKits.Mossling, 1), (RoadKits.Sprout, 12) });
                var big = Put(f, Big(f), 60);
                big.Ice = big.IceOf = 3;
                big.Hp = big.MaxHp * .6;
                foreach (var u in Crowd(f, 20)) u.Hp = u.MaxHp = 1;
                if (shot) big.meant = big.Hp + 1;
                Use(f, 1);
                var all = Stings(Told(f, .6));
                int own = all.Count(e => e.Who == big.Id);
                Assert.IsTrue(shot ? own == 1 : own > 2, $"shot {shot}: {own}");
            }
        }

        /// <summary>Whom he is on his way to is never one who is down already, and the sting lands on whom he has flown to.</summary>
        [Test]
        public void HeFliesToWhomHeStings([Values(false, true)] bool around, [Values(0, 1)] int arm, [Values(2, 3)] int size)
        {
            for (int seed = 0; seed < 12; seed++)
            {
                var dice = new Random(seed);
                var f = Against(around, arm: arm, who: new[] { (RoadKits.Sprout, 14), (RoadKits.Bandit, 4), (RoadKits.Mossling, 2) });
                foreach (var u in f.Foes) Put(f, u, 10 + 400 * dice.NextDouble(), around ? dice.NextDouble() * 6.28 : 0);
                Use(f, size);
                f.Events.Clear();
                var to = f.Flurries[0].Next;
                int all = 0;
                for (int i = 0; i < 60 && f.Flurries.Count > 0; i++)
                {
                    // Others fell some of them in the middle of it.
                    if (i % 5 == 3) { var some = f.Foes.FindAll(u => !u.Down && u.X < 1e4); if (some.Count > 1) some[dice.Next(some.Count)].Down = true; }
                    bool gone = to != null && to.Down;
                    Quiet(f);
                    f.Step(Tick);
                    var first = f.Events.Find(e => e.Cue == RoadCue.Stung);
                    if (first.Cue == RoadCue.Stung && first.Size > 0)
                    {
                        all++;
                        Assert.AreNotEqual(0, first.Block);
                        if (!gone) Assert.AreEqual(to?.Id, first.Who, $"seed {seed}, picture {i}");
                    }
                    f.Events.Clear();
                    to = f.Flurries.Count > 0 ? f.Flurries[0].Next : null;
                    if (to != null) Assert.IsFalse(to.Down);
                }
                Assert.Greater(all, 3);
            }
        }

        /// <summary>Whoever takes the place of one who fell meanwhile comes where he stands on the way: he flew to and fro between the nearest and the farthest.</summary>
        [Test]
        public void HeFliesOnceThroughThemAllWhateverTheOthersFell()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var dice = new Random(seed);
                var f = Against(who: new[] { (RoadKits.Sprout, 30), (RoadKits.Bandit, 3) });
                foreach (var u in f.Foes) Put(f, u, 10 + 700 * dice.NextDouble());
                foreach (var u in f.Foes) if (u.Of.Small) u.Hp = u.MaxHp = 60;
                Use(f, 3);
                var at = new List<double>();
                double least = 1e9, most = 0, way = 0;
                for (int i = 0; i < 60 && f.Flurries.Count > 0; i++)
                {
                    // Somebody else fells whom he is on his way to, again and again.
                    if (i % 6 == 4 && f.Flurries[0].Next is RoadUnit to) to.Down = true;
                    foreach (var e in Stings(f.Events)) if (f.Unit(e.Who) is RoadUnit u) at.Add(u.X);
                    f.Events.Clear();
                    Quiet(f);
                    f.Step(Tick);
                }
                for (int i = 0; i < at.Count; i++) { least = Math.Min(least, at[i]); most = Math.Max(most, at[i]); if (i > 0) way += Math.Abs(at[i] - at[i - 1]); }
                Assert.Greater(at.Count, 8);
                Assert.LessOrEqual(way, 2 * (most - least) + 80, $"seed {seed}: {string.Join(" ", at.Select(x => (int)(x - Edge(f))))}");
            }
        }

        [Test]
        public void HeBreaksNoRing([Values(1, 2, 3, 4)] int size, [Values(0, 1)] int arm)
        {
            var f = Against(arm: arm, who: (RoadKits.Mossling, 1));
            var big = Put(f, Big(f), 40);
            Tough(new[] { big });
            Rears(f, big, .3);
            Use(f, size);
            Run(f, .1);
            Assert.IsTrue(big.Big && f.Broken == 0);
        }

        [Test]
        public void WhoeverDrawsBackIsNoFeast()
        {
            var f = Against(who: (RoadKits.Mossling, 1));
            var big = Put(f, Big(f), 40);
            Tough(new[] { big });
            Rears(f, big, .3);
            Assert.IsFalse(RoadFight.Helpless(big));
            f.Events.Clear();
            Use(f, 3);
            Assert.IsFalse(f.Events.Exists(e => e.Cue == RoadCue.Feast));
        }

        [Test]
        public void ACoatLosesAsManyAsForAnybodyElse([Values(1, 2, 3)] int size, [Values(0, 1)] int arm)
        {
            var f = new RoadFight(new[] { Stone, Frost, Mosquito }.Select(RoadKits.Of).ToArray(), new RoadStop { Coat = true, Waves = new[] { new[] { (RoadKits.Bandit, 3) } } }, 3, Each(8), arms: Each(arm)) { Safe = true };
            Run(f, .3);
            var coat = Put(f, f.Foes[0], 40);
            coat.HeavyIn = 99;
            coat.way = 1;
            coat.Hp = coat.MaxHp = 1e5;
            Use(f, size);
            Run(f, .2);
            if (size == 3) { Assert.IsTrue(coat.Topples > 0 || coat.Down || coat.Stack < 3, "three joined topple it"); return; }
            Assert.AreEqual((3 - size) / 3.0, coat.Hp / coat.MaxHp, .02, "one for each block, and the rest of his stings only cost it health");
        }

        [Test]
        public void OutOfEveryCoatThatIsHeldHeTakesOneForNothing([Values(1, 2)] int size, [Values(false, true)] bool ice)
        {
            var f = new RoadFight(new[] { Stone, Frost, Mosquito }.Select(RoadKits.Of).ToArray(), new RoadStop { Named = 1, Coat = true, Waves = new[] { new[] { (RoadKits.Bandit, 3), (RoadKits.Bandit, 3), (RoadKits.Bandit, 3), (RoadKits.Bandit, 3) } } }, 3, Each(8)) { Safe = true };
            Run(f, .3);
            Assert.AreEqual(4, f.Foes.Count(u => u.Stack == 3));
            for (int i = 0; i < 4; i++) { var coat = Put(f, f.Foes[i], 40 + 90 * i); coat.HeavyIn = 99; coat.way = 1; coat.Hp = coat.MaxHp = 3e5; if (ice) Freeze(coat); }
            Use(f, size);
            Run(f, 1.2);
            Assert.AreEqual(ice ? 4 * size : size, f.Fell, "with a block of his alone he gets at one of them like anybody else");
        }

        [Test]
        public void ThreeJoinedBurstAFullToadOnce([Values(0, 1)] int arm)
        {
            var f = Against(arm: arm, who: new[] { (RoadKits.Toad, 1), (RoadKits.Tadpole, 9) });
            var toad = Big(f);
            Put(f, toad, 120);
            toad.lick = 0;
            var small = Small(f);
            for (int i = 0; i < small.Count; i++) Put(f, small[i], 60 + 10 * i);
            for (int i = 0; i < 1200 && !toad.Swollen; i++) { Quiet(f); f.Step(Tick); foreach (var u in f.Foes) if (u != toad) { u.Cool = 99; u.Fast = 0; } toad.HeavyIn = 99; }
            Assert.IsTrue(toad.Swollen);
            f.Events.Clear();
            Use(f, 3);
            Assert.AreEqual(1, Told(f, .7).Count(e => e.Cue == RoadCue.Burst));
        }

        [Test]
        public void HisRoundBlockGoesFourTimesThroughEverybody([Values(false, true)] bool around)
        {
            var f = Against(around, who: new[] { (RoadKits.Sprout, 10), (RoadKits.Mossling, 1) });
            Tough(f.Foes);
            Crowd(f, 20, 40);
            Put(f, Big(f), 300, 1);
            Use(f, 4);
            var all = Stings(Told(f, 1.2));
            Assert.AreEqual(44, all.Count);
            foreach (var u in f.Foes) Assert.AreEqual(4, all.Count(e => e.Who == u.Id));
            foreach (var u in f.Foes) Assert.AreEqual(4 * 5 * Might(f), 1e6 - u.Hp, 1e-6);
            Assert.AreEqual(44 * .75 * Might(f), f.Drunk, 1e-6);
        }

        [Test]
        public void IfOneFallsBeforeItsStingAnotherOneGetsIt()
        {
            var f = Against(who: (RoadKits.Sprout, 10));
            foreach (var u in Crowd(f, 20)) u.Hp = u.MaxHp = 400;
            Freeze(f.Foes.Skip(5).ToArray());
            var for_ = f.Foes[0];
            Use(f, 1);
            Assert.AreEqual(for_.Id, Stings(f.Events)[0].Who);
            // The others fell the one it was for, and three of those he would have had for nothing.
            foreach (var u in new[] { for_, f.Foes[6], f.Foes[7], f.Foes[8] }) { u.Hp = 0; u.Down = true; }
            Assert.AreEqual(5 + 2, Stings(Told(f, .5)).Count, "none of the five is lost, and those for nothing are for nobody else");
        }

        [Test]
        public void ItStingsAllAroundFromTheMiddle()
        {
            Assert.IsTrue(RoadFight.AllAround(Mosquito, 0, 0) && RoadFight.AllAround(Mosquito, 1, 0));
            var f = Against(true, who: (RoadKits.Sprout, 12));
            foreach (var u in Crowd(f, 40, 0)) { u.Hp = u.MaxHp = 400; u.Ice = u.IceOf = 3; }
            Use(f, 2);
            Run(f, 1);
            Assert.AreEqual(12, f.Fell);
        }

        // --- The straw ---

        [Test]
        public void WithTheStrawTheBiggestOneIsDrunk([Values(1, 2, 3)] int size)
        {
            var f = Against(arm: 1, who: new[] { (RoadKits.Sprout, 10), (RoadKits.Mossling, 2) });
            Crowd(f, 20);
            var big = f.Foes.Where(u => !u.Of.Small).ToList();
            Tough(big);
            Put(f, big[0], 200);
            Put(f, big[1], 300);
            Use(f, size);
            Assert.IsTrue(Stings(Told(f, 1)).TrueForAll(e => e.Who == big[0].Id && e.Look == RoadLook.Straw), "the nearer one of two");
            Assert.AreEqual(RoadFight.Pricks(size, 1) * RoadFight.Does(Mosquito, size, Might(f), 1), 1e6 - big[0].Hp, 1e-6);
            // One that cannot hit back comes first, however far behind, and is worth twice as much.
            Tough(big);
            big[1].Nailed = 2;
            double drunk = f.Drunk;
            Use(f, size);
            Assert.IsTrue(Stings(Told(f, 1)).TrueForAll(e => e.Who == big[1].Id));
            Assert.AreEqual(2 * RoadFight.Pricks(size, 1) * RoadFight.Does(Mosquito, size, Might(f), 1), 1e6 - big[1].Hp, 1e-6);
            Assert.AreEqual(RoadFight.Pricks(size, 1) * RoadFight.Gives(1, Might(f)), f.Drunk - drunk, 1e-6);
        }

        [Test]
        public void WhenItIsEmptyHeGoesOnWithTheNextOne()
        {
            var f = Against(arm: 1, who: new[] { (RoadKits.Sprout, 3), (RoadKits.Mossling, 2) });
            Crowd(f, 20);
            var big = f.Foes.Where(u => !u.Of.Small).ToList();
            Tough(big);
            Put(f, big[0], 200).Hp = RoadFight.Does(Mosquito, 3, Might(f), 1) * 3.5;
            Put(f, big[1], 300);
            Use(f, 3);
            var all = Stings(Told(f, 1));
            Assert.AreEqual(4, all.Count(e => e.Who == big[0].Id));
            Assert.AreEqual(10, all.Count(e => e.Who == big[1].Id));
            Assert.IsTrue(big[0].Down);
        }

        [Test]
        public void EachOfHisWeaponsIsTheBetterOneSomewhere()
        {
            // A crowd that is held: the rapier fells twice as many. One big one: the straw takes more from it.
            int Felled(int arm)
            {
                var f = Against(arm: arm, who: (RoadKits.Sprout, 30));
                foreach (var u in Crowd(f, 20, 10)) { u.Hp = u.MaxHp = 400; u.Ice = u.IceOf = 3; }
                Use(f, 3);
                Run(f, 1);
                return f.Fell;
            }
            Assert.GreaterOrEqual(Felled(0), 2 * Felled(1));
            Assert.Greater(RoadFight.Pricks(3, 1) * RoadFight.Does(Mosquito, 3, 1, 1), 1.2 * RoadFight.Pricks(3, 0) * RoadFight.Does(Mosquito, 3, 1));
        }

        // --- His cards ---

        [Test]
        public void ItchASingleBlockMakesFiveOfThemScratch([Values(0, 1)] int arm)
        {
            var f = Against(arm: arm, pick: 1, who: new[] { (RoadKits.Sprout, 8), (RoadKits.Mossling, 1) });
            Tough(f.Foes);
            Crowd(f, 20);
            var big = Put(f, Big(f), 60);
            int want = arm == 0 ? 5 : 1;
            Use(f, 1);
            Run(f, .4);
            var scratch = f.Foes.FindAll(u => u.Itches > 0);
            Assert.AreEqual(want, scratch.Count, "each at another one (with the straw he sits on one)");
            Assert.IsFalse(scratch.Exists(RoadFight.Helpless), "that is his own doing, and nothing for himself");
            f.Events.Clear();
            Use(f, 1);
            Assert.IsFalse(f.Events.Exists(e => e.Cue == RoadCue.Feast));
            Run(f, RoadFight.ItchTime + .3);
            Assert.IsFalse(f.Foes.Exists(u => !u.Down && u.Itches > 0));
            // Two joined have nothing of it.
            Tough(f.Foes);
            Use(f, 2);
            Run(f, .5);
            Assert.IsFalse(f.Foes.Exists(u => !u.Down && u.Itches > 0));
        }

        [Test]
        public void ABlockOfTheOthersHitsTwiceAsHardWhereItItches()
        {
            var f = Against(pick: 1, who: (RoadKits.Sprout, 12));
            Tough(Crowd(f, 20, 12));
            Use(f, 1);
            Run(f, .4);
            var scratch = f.Foes.FindAll(u => u.Itches > 0);
            Assert.AreEqual(5, scratch.Count);
            // By themselves they strike as ever, and so does he.
            var hit = Alone(f, .3).FindAll(e => e.Cue == RoadCue.Hurt);
            Assert.IsTrue(hit.TrueForAll(e => Math.Abs(e.Amount - Might(f)) < 1e-6));
            f.Events.Clear();
            Use(f, 1, Frost);
            hit = f.Events.FindAll(e => e.Cue == RoadCue.Hurt && e.By == Who(f, Frost).Seat);
            Assert.AreEqual(12, hit.Count);
            double alone = hit.Min(e => e.Amount);
            foreach (var e in hit) Assert.AreEqual(alone * (scratch.Exists(u => u.Id == e.Who) ? 2 : 1), e.Amount, 1e-6);
            // Never four times as hard: in ice it is twice already.
            f.Events.Clear();
            Use(f, 1, Frost);
            Assert.AreEqual(1, f.Events.FindAll(e => e.Cue == RoadCue.Hurt).Select(e => Math.Round(e.Amount, 6)).Distinct().Count());
        }

        [Test]
        public void WhoScratchesHimselfNeitherWalksNorBites()
        {
            var f = Against(pick: 1, who: (RoadKits.Sprout, 1));
            var one = Put(f, f.Foes[0], 300);
            Tough(new[] { one });
            Use(f, 1);
            Run(f, .1);
            one.Fast = 1;
            one.Cool = 0;
            double x = one.X;
            Run(f, .8, () => Assert.IsTrue(one.Doing == RoadAct.None && !one.Walking));
            Assert.AreEqual(x, one.X, 1);
            Run(f, .6);
            Assert.Less(one.X, x - 10, "and then on it goes");
        }

        [Test]
        public void NoGiantScratchesHimselfAndNobodyWhoDrawsBack()
        {
            var f = Against(pick: 1, who: (RoadKits.Thornheart, 1));
            Tough(f.Foes);
            Put(f, f.Foes[0], 60);
            Use(f, 1);
            Run(f, .3);
            Assert.AreEqual(0, f.Foes[0].Itches);
            f = Against(pick: 1, who: (RoadKits.Mossling, 1));
            Tough(f.Foes);
            var big = Put(f, f.Foes[0], 60);
            Rears(f, big, .8);
            Use(f, 1);
            Run(f, .2);
            Assert.IsTrue(big.Itches == 0 && big.Big);
        }

        [Test]
        public void StillThirstyEachOneHeEmptiesGivesOneStingMore()
        {
            foreach (int size in new[] { 1, 2, 3 })
            {
                int many = RoadFight.Pricks(size, 0);
                var f = Against(pick: 2, who: (RoadKits.Sprout, 60));
                foreach (var u in Crowd(f, 10, 5)) u.Hp = u.MaxHp = 1;
                Use(f, size);
                Run(f, 1.4);
                Assert.AreEqual(many * (size > 1 ? 2 : 1), f.Fell, "size " + size);
                // Those who are free are among them: the others get what they give.
                f = Against(pick: 2, who: (RoadKits.Sprout, 60));
                Tough(Crowd(f, 10, 5));
                Freeze(f.Foes.Take(4).ToArray());
                Use(f, size);
                Assert.AreEqual(4 + many + (size > 1 ? 4 : 0), Stings(Told(f, 1.4)).Count);
                Assert.AreEqual(4, f.Fell);
                // Nobody falls, nothing more of it.
                f = Against(pick: 2, who: (RoadKits.Sprout, 60));
                Tough(Crowd(f, 10, 5));
                Use(f, size);
                Assert.AreEqual(RoadFight.Pricks(size, 0), Stings(Told(f, 1.4)).Count);
            }
        }

        [Test]
        public void SlapABigOneHitsItselfWhileItsRingIsGold()
        {
            var f = Against(fork: 1, who: (RoadKits.Mossling, 1));
            var big = Put(f, Big(f), 40);
            Rears(f, big, .8);
            // Too early: only his stings.
            Use(f, 1);
            Run(f, .05);
            Assert.IsTrue(big.Big && f.Slapped == 0);
            big.Hp = big.MaxHp;
            for (int i = 0; i < 60 && big.Wind - big.T > .4; i++) { Quiet(f); f.Step(Tick); }
            f.Events.Clear();
            CollectionAssert.Contains(f.Aim(Lay(f, Mosquito, 1)), big.Id);
            Use(f, 1);
            Assert.AreEqual((1, 1), (f.Slapped, f.Broken));
            Assert.IsTrue(!big.Big && f.Events.Exists(e => e.Cue == RoadCue.Slapped && e.Who == big.Id));
            Assert.LessOrEqual(big.Hp, big.MaxHp * .75 + 1e-6);
            // Two joined are for something else, and a giant does not even notice him.
            f = Against(fork: 1, who: (RoadKits.Mossling, 1));
            big = Put(f, Big(f), 40);
            Rears(f, big, .3);
            Use(f, 2);
            Assert.AreEqual((0, 0), (f.Slapped, f.Broken));
            f = Against(fork: 1, who: (RoadKits.Thornheart, 1));
            big = Put(f, f.Foes[0], 40);
            Rears(f, big, .3);
            Use(f, 1);
            Assert.AreEqual((0, 0), (f.Slapped, f.Broken));
        }

        /// <summary>Reeling from its own slap it could not hit back, and all the stings went into it: none of the small ones that had lit up.</summary>
        [Test]
        public void SlapWhatLightsUpIsWhatItStings([Values(1, 4, 7, 10)] int level, [Values(0, 1, 2)] int pick)
        {
            var f = Against(level: level, pick: pick, fork: 1, who: new[] { (RoadKits.Mossling, 1), (RoadKits.Sprout, 8) });
            var big = Put(f, Big(f), 40);
            Rears(f, big, .3);
            Crowd(f, 20, 12);
            int id = Lay(f, Mosquito, 1);
            var aim = f.Aim(id);
            Assert.Greater(aim.Count, 1);
            f.Events.Clear();
            Quiet(f);
            f.Play(id);
            var all = Told(f, .6);
            Assert.AreEqual(1, f.Slapped);
            var hit = Stings(all).Select(e => e.Who).Concat(new[] { big.Id }).Distinct().ToList();
            CollectionAssert.AreEquivalent(aim, hit);
        }

        /// <summary>Whoever is about to strike its own does not scratch itself first: that blow comes as soon as without it.</summary>
        [Test]
        public void ItchNeverHoldsUpABlowAgainstItsOwn([Values(1, 0)] int fork)
        {
            double Falls(int pick)
            {
                var f = Against(pick: pick, fork: fork, who: new[] { (RoadKits.Revenant, 1), (RoadKits.Tadpole, 14) });
                var big = Put(f, Big(f), 40);
                Tough(f.Foes);
                Crowd(f, 60, 12);
                Rears(f, big, .3);
                if (fork != 1) { big.Big = big.Rams = false; big.Doing = RoadAct.None; big.Wrong = 1.35; }
                f.Events.Clear();
                Use(f, 1);
                var all = new List<RoadEvent>();
                double at = f.Time;
                for (int i = 0; i < 180; i++)
                {
                    all.AddRange(f.Events);
                    f.Events.Clear();
                    if (all.Exists(e => e.Cue == RoadCue.Blunder)) return f.Time - at;
                    Quiet(f);
                    f.Step(Tick);
                }
                return 99;
            }
            double without = Falls(0);
            Assert.Less(without, 1.2, "it strikes its own");
            Assert.AreEqual(without, Falls(1), .02);
        }

        [Test]
        public void SlapABlockOfHisIsDealtAsAnAnswer()
        {
            foreach (int fork in new[] { 0, 1 })
            {
                var f = Against(team: new[] { Fire, Thorn, Mosquito }, fork: fork, who: (RoadKits.Mossling, 1));
                var big = Put(f, Big(f), 40);
                Tough(new[] { big });
                // The next one that comes while its ring closes is his, every time.
                int his = 0;
                for (int n = 0; n < 8; n++)
                {
                    Rears(f, big, 1.15);
                    f.Row.Clear();
                    for (int i = 0; i < 66 && f.Row.Count == 0; i++) { Quiet(f); f.Step(Tick); }
                    if (f.Row.Count > 0 && f.Row[0].Seat == He(f).Seat) his++;
                    Run(f, 3, () => big.HeavyIn = 99);
                }
                Assert.AreEqual(fork == 1, his == 8, $"fork {fork}: {his}");
            }
        }

        [Test]
        public void DrinksForAllEveryHitOfAllThreeGivesHealth([Values(2, 3)] int size)
        {
            var f = Against(fork: 2, who: (RoadKits.Mossling, 1));
            var big = Put(f, Big(f), 40);
            Tough(new[] { big });
            var stone = Who(f, Stone);
            Use(f, size);
            Assert.AreEqual(RoadFight.Treats(size), f.Treat, .02);
            Run(f, .8);
            double had = stone.Hp = stone.MaxHp * .5, healed = He(f).Healed;
            He(f).Carries = 0;
            f.Events.Clear();
            // Stone strikes twice by himself.
            var all = new List<RoadEvent>();
            for (int i = 0; i < 90; i++) { foreach (var h in f.Heroes) if (h != stone) h.Cool = 999; if (i == 0) stone.Cool = 0; f.Step(Tick); all.AddRange(f.Events); f.Events.Clear(); }
            int hits = all.Count(e => e.Cue == RoadCue.Hurt && e.By == stone.Seat);
            Assert.Greater(hits, 0);
            Assert.AreEqual(had + hits * Might(f) * .75, stone.Hp, 1e-6);
            Assert.AreEqual(all.Where(e => e.Cue == RoadCue.Fed).Sum(e => e.Amount), He(f).Healed - healed, .5 * f.Heroes.Count, "counted for him, not for Stone");
            Assert.IsTrue(all.Exists(e => e.Cue == RoadCue.Fed && e.Who == stone.Id));
            // One joined has nothing of it, and it ends.
            Run(f, 6);
            Assert.AreEqual(0, f.Treat);
            Use(f, 1);
            Assert.AreEqual(0, f.Treat);
        }

        // --- And else ---

        [Test]
        public void WhereHeIsNewTheRowBeginsWithWhoeverHoldsThemForHim()
        {
            var f = new RoadFight(new[] { Stone, Frost, Mosquito }.Select(RoadKits.Of).ToArray(), RoadKits.Road[2], 4, Each(2), fresh: Mosquito);
            CollectionAssert.AreEqual(new[] { Frost, Mosquito, Mosquito }, f.Row.Take(3).Select(b => f.Heroes[b.Seat].Kind));
            f = new RoadFight(new[] { Fire, Bow, Mosquito }.Select(RoadKits.Of).ToArray(), RoadKits.Road[2], 4, Each(2), fresh: Mosquito);
            Assert.IsTrue(f.Row.Take(3).All(b => f.Heroes[b.Seat].Kind == Mosquito), "nobody holds them: three of his own");
        }

        [Test]
        public void WhenHeFallsNothingOfHisGoesOn()
        {
            var f = Against(who: (RoadKits.Mossling, 1));
            Tough(new[] { Put(f, Big(f), 40) });
            f.Safe = false;
            var h = He(f);
            h.Carries = 50;
            Use(f, 3);
            h.Down = true;
            f.Events.Clear();
            Assert.AreEqual(0, Stings(Told(f, 1)).Count);
            Assert.AreEqual((0.0, 0), (h.Carries, f.Flurries.Count));
        }

        /// <summary>He among any two others, in every fight, with whatever he may hold: it ends, nobody is lost on the way, and no health comes out of nothing.</summary>
        [Test]
        public void WithAnyTwoOthersEveryFightComesToAnEnd([Values(0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10)] int fight)
        {
            var others = RoadKits.All.Where(k => k.Kind != Mosquito).ToArray();
            int n = 0, drunk = 0;
            for (int i = 0; i < others.Length; i++)
                for (int j = i + 1; j < others.Length; j++)
                {
                    if (++n % 3 != fight % 3) continue;
                    int[] arms = Each(n % 2), picks = Each(n / 2 % 3), forks = Each((n + fight) % 3);
                    var f = new RoadFight(new[] { others[i], others[j], RoadKits.Mosquito }, RoadKits.At(fight), n, Each(Math.Min(9, fight + 1)), arms, picks: picks, forks: forks) { Safe = true };
                    var hand = new Random(n * 13 + fight);
                    double next = .5;
                    int fell = 0;
                    var h = He(f);
                    for (int s = 0; s < 60 * 150 && !f.Won; s++)
                    {
                        f.Step(Tick);
                        if (f.Time >= next && f.Row.Count > 0) { next = f.Time + .35 + hand.NextDouble() * .7; f.Play(f.Row[hand.Next(f.Row.Count)].Id); }
                        fell += f.Events.Count(e => e.Cue == RoadCue.Fall && f.Heroes.TrueForAll(o => o.Id != e.Who));
                        f.Events.Clear();
                        foreach (var o in f.Heroes) Assert.IsTrue(o.Hp <= o.MaxHp + 1e-6 && !double.IsNaN(o.Hp));
                        Assert.That(h.Carries, Is.InRange(0, h.CarriesMost + 1e-6));
                    }
                    Assert.IsTrue(f.Won, $"{others[i].Kind}, {others[j].Kind} in fight {fight + 1}");
                    Assert.AreEqual(f.Fell, fell, "each falls once");
                    if (f.Drunk > 0) drunk++;
                    Assert.LessOrEqual(f.Shared, f.Drunk + 1e-6);
                }
            Assert.Greater(drunk, 5);
        }
    }
}
