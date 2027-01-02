using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>What the hyena and the hare show on the heroes' page (Screens/RoadHeroes.cs), played with the page's own beats and the fight's own rules: it has to happen, and where it is seen.</summary>
    public class ClimbRoadYardTests
    {
        const int Hyena = RoadFight.Hyena, Hare = RoadFight.Hare, Mosquito = RoadFight.Mosquito, Llama = RoadFight.Llama, Frost = 5;
        const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public;
        /// <summary>Where he stands on the page, how near it is seen, where the left board ends and where the right one begins.</summary>
        const double Feet = 412, Near = 1.3, Left = 296, Board = 868;
        static double Seen(double x) => Feet + (x - RoadFight.Start) * Near;

        /// <summary>One thing that happened: so many seconds after its beginning, where on the page, to which monster, and whether that one lay there then, flat or for good.</summary>
        struct Thing { public RoadEvent Of; public double At, X; public RoadUnit Foe; public bool Lies; }

        /// <summary>One time that he shows it.</summary>
        sealed class Shown
        {
            /// <summary>Where his face or his box landed, how many ran to each heap, and the blows of the fooled one: where, and on how many.</summary>
            public readonly List<double> Lands = new List<double>();
            public readonly List<int> Heaps = new List<int>();
            public readonly List<(double x, int many)> Blows = new List<(double, int)>();
            public bool Big;
            /// <summary>Everything, and what he himself (his number in the fight) did to the small ones who are seen beside the right board, from this second on.</summary>
            public readonly List<Thing> All = new List<Thing>();
            public int Seat;
            public List<Thing> Of(RoadCue cue) => All.FindAll(e => e.Of.Cue == cue);
            public List<Thing> Hit(double from = 0) => Of(RoadCue.Hurt).FindAll(e => e.Of.By == Seat && e.Foe != null && e.Foe.Of.Small && e.X < Board && e.At >= from);
        }

        static Array Script(int kind, int arm, int block, int card) => (Array)typeof(RoadHeroes).GetMethod("Script", Any).Invoke(null, new object[] { kind, arm, block, card });
        static T Of<T>(object beat, string name) => (T)beat.GetType().GetField(name, Any).GetValue(beat);

        /// <summary>The hyena's.</summary>
        static List<Shown> Play(int arm, int block, int card, double seconds, int worn = 0) => Shows(Hyena, arm, block, card, seconds, worn);

        /// <summary>The page's own way through a show (RoadHeroes.StepShow), again and again as while the pointer stays. `worn`: the talent of his third level that he has.</summary>
        static List<Shown> Shows(int kind, int arm, int block, int card, double seconds, int worn = 0, int steps = 6)
        {
            var script = Script(kind, arm, block, card);
            T Of<T>(int i, string name) => ClimbRoadYardTests.Of<T>(script.GetValue(i), name);
            var f = RoadFight.ForYard();
            f.Enter(kind, steps, arm, 0);
            f.Full();
            var shown = new List<Shown>();
            const float dt = 1 / 60f;
            int beat = -1;
            float clock = 0, idle = 0;
            double from = 0;
            for (double t = 0; t < seconds; t += dt)
            {
                if (beat < 0)
                {
                    idle += dt;
                    bool ring = Of<bool>(0, "Ring");
                    if (idle >= .14f && (f.Ready(Math.Max(4, Of<int>(0, "Stand"))) || idle >= 4.5f) && (!ring || f.Closing != null || f.Rears()))
                    {
                        beat = ring ? 1 : 0;
                        clock = ring ? (float)f.Closing.T : 0;
                        f.Stands.Pick = card == 1 || card == 2 ? card : worn;
                        f.Stands.Fork = card > 2 ? card - 2 : 0;
                        shown.Add(new Shown { Seat = f.Stands.Seat });
                        from = t;
                    }
                }
                if (beat >= 0)
                {
                    clock += dt;
                    for (; beat < script.Length && clock >= Of<float>(beat, "At"); beat++)
                    {
                        if (Of<bool>(beat, "Ring")) f.Rears();
                        if (Of<bool>(beat, "Stout")) f.Stout();
                        if (Of<int>(beat, "Cast") > 0) f.Cast(Of<int>(beat, "Cast"));
                        if (Of<int>(beat, "Come") > 0) f.Come(Of<int>(beat, "Come"));
                        if (Of<int>(beat, "Goes") > 0) f.Partner(Of<int>(beat, "Goes"));
                    }
                    float since = beat < script.Length ? 0 : clock - Of<float>(script.Length - 1, "At");
                    bool brawls = f.Brawls.Count > 0 || f.Shots.Exists(s => s.Look == RoadLook.Face || s.Look == RoadLook.Box);
                    if (since >= 1.5f && (!brawls || since >= 6)) { beat = -1; idle = 0; }
                }
                f.Step(dt);
                foreach (var e in f.Events)
                {
                    if (shown.Count == 0) continue;
                    var now = shown[shown.Count - 1];
                    if (e.Cue == RoadCue.Faced || e.Cue == RoadCue.Boxed) now.Lands.Add(Seen(e.X));
                    if (e.Cue == RoadCue.Brawled) now.Heaps.Add((int)e.Amount);
                    if (e.Cue == RoadCue.Slaps) now.Blows.Add((Seen(e.X), e.Size));
                    var foe = f.Foes.Find(o => o.Id == e.Who);
                    now.All.Add(new Thing { Of = e, At = t - from, X = Seen(foe?.X ?? e.X), Foe = foe, Lies = foe != null && (foe.Down || foe.Flat > 0) });
                }
                if (shown.Count > 0 && f.Foes.Exists(o => o.Brawl > 0 && !o.Of.Small)) shown[shown.Count - 1].Big = true;
                f.Events.Clear();
            }
            // The last one may not be over yet.
            shown.RemoveAt(shown.Count - 1);
            Assert.GreaterOrEqual(shown.Count, 2, "He shows it again");
            return shown;
        }

        [Test]
        public void EveryBlockAndCardOfTheHyenaIsSeenBesideThePage([Values(0, 1)] int arm)
        {
            for (int block = 1; block <= RoadFight.Round; block++)
                foreach (var s in Play(arm, block, 0, 10))
                {
                    Assert.AreEqual(1, s.Lands.Count, $"Block {block}");
                    Assert.Less(s.Lands[0], Board, $"Block {block}");
                    Assert.GreaterOrEqual(s.Heaps.Sum(), 3, $"Block {block}");
                }
            foreach (var s in Play(arm, 0, 1, 10)) Assert.AreEqual(2, s.Lands.Count, "Two faces");
            foreach (var s in Play(arm, 0, 4, 10)) Assert.IsTrue(s.Big, "A big one beats along");
        }

        [Test]
        public void HisFaceJumpsOnToSomebodyBesideThePageNotBehindIt([Values(0, 1)] int arm)
        {
            foreach (var s in Play(arm, 0, 2, 12))
            {
                Assert.AreEqual(2, s.Lands.Count);
                Assert.Less(s.Lands[1], Board - 60);
                Assert.GreaterOrEqual(s.Heaps[1], 3);
            }
        }

        [Test]
        public void TheFooledOneStrikesThreeTimesAndEachTimeSomebodyIsThere([Values(0, 1)] int arm, [Values(0, 1, 2)] int worn)
        {
            foreach (var s in Play(arm, 0, 3, 14, worn))
            {
                Assert.AreEqual(3, s.Blows.Count);
                // (With two boxes most of those who are left are at the second one.)
                foreach (var (_, many) in s.Blows) Assert.GreaterOrEqual(many, arm == 1 && worn == 1 ? 1 : 3, string.Join(", ", s.Blows));
                // His box, and the first two blows are seen beside the right board. (The third may lie behind it: by then most of them only come.)
                Assert.Less(s.Lands[0], Board - 30);
                Assert.Less(s.Blows[0].x, Board);
                Assert.Less(s.Blows[1].x, Board, string.Join(", ", s.Blows));
            }
        }

        /// <summary>The hare: he comes down once (four times with his round block) where they stand, between the two boards, and whoever is under it lies there. A bigger block gets more of them,
        /// or more of them under the bell, which spills them in sight.</summary>
        [Test]
        public void EveryBlockOfTheHareComesDownOnThoseWhoStandThere([Values(0, 1)] int arm, [Values(0, 6, 9)] int steps)
        {
            int[] least = { 0, 6, 8, 9, 9 }, under = { 0, 2, 4, 7 };
            for (int block = 1; block <= RoadFight.Round; block++)
                foreach (var s in Shows(Hare, arm, block, 0, 10, 0, steps))
                {
                    string what = $"Block {block}";
                    bool round = block == RoadFight.Round, bell = arm == 1 && !round;
                    var down = s.Of(bell ? RoadCue.Rung : RoadCue.Stamped);
                    Assert.AreEqual(round ? 4 : 1, down.Count, what);
                    for (int i = 0; i < down.Count; i++)
                    {
                        Assert.AreEqual(block, down[i].Of.Size, what);
                        Assert.That(down[i].X, Is.InRange(i == 0 ? Feet + 60 : down[i - 1].X + 60, Board - 100), what);
                    }
                    Assert.Less(down[0].At, .4, "He does it at once");
                    var hit = s.Hit();
                    Assert.IsTrue(hit.Exists(e => e.Lies), what);
                    if (!bell)
                    {
                        Assert.GreaterOrEqual(hit.Count, least[block], what);
                        Assert.IsTrue(hit.TrueForAll(e => e.Lies), "Whoever is under it is flat, or gone");
                        continue;
                    }
                    Assert.AreEqual(under[block], down[0].Of.Amount, "So many run off with it");
                    var over = s.Of(RoadCue.Tipsover);
                    Assert.AreEqual(1, over.Count, what);
                    Assert.AreEqual(under[block], over[0].Of.Amount, "And they are spilled again");
                    Assert.That(over[0].X, Is.InRange(down[0].X + 150, Board - 60), what);
                    // Some it comes down on, some it runs over, and those who carried it.
                    Assert.GreaterOrEqual(hit.Count, 7, what);
                }
        }

        [Test]
        public void EveryCardOfTheHareIsSeenBesideThePage([Values(0, 1)] int arm, [Values(0, 1, 2)] int worn, [Values(6, 9)] int steps)
        {
            var lands = arm == 1 ? RoadCue.Rung : RoadCue.Stamped;
            // "Wide awake": Ranger's two have woken him, his ears are up, and his single one is as big as three.
            foreach (var s in Shows(Hare, arm, 0, 1, 14, 0, steps))
            {
                var down = s.Of(lands);
                Assert.AreEqual(2, down.Count);
                Assert.IsTrue(down[0].Of.By >= 0 && down[1].Of.By < 0, "First for Ranger, then by himself");
                Assert.AreEqual(3, down[1].Of.Size);
                Assert.IsTrue(s.Of(RoadCue.Act).Exists(e => e.Of.Who == s.All.Find(o => o.Of.Cue == RoadCue.Woken).Of.Who && e.Of.By < 0 && e.Of.Size == 1), "It is a single one");
                Assert.GreaterOrEqual(s.Hit(down[1].At).Count, 6);
                Assert.Less(down[1].At, 2.7);
            }
            // "Paper planes": some fall under it, fly on and hit somebody who is seen. (A last one may come too late: the one it was for has fallen.)
            foreach (var s in Shows(Hare, arm, 0, 2, 14, 0, steps))
            {
                Assert.GreaterOrEqual(s.Of(RoadCue.Folded).Count, 5);
                var into = s.All.FindAll(e => e.Of.Cue == RoadCue.Hurt && e.Of.By == s.Seat && e.Of.Size == 0);
                Assert.GreaterOrEqual(into.Count, 4);
                Assert.IsTrue(into.TrueForAll(e => e.X < Board - 40), string.Join(" ", into.Select(e => e.X)));
                Assert.Less(into.Max(e => e.At), 1.2);
            }
            // "Well done": Ranger's one block breaks the ring while it is gold, the blow never comes, and the hare is on that one's head.
            foreach (var s in Shows(Hare, arm, 0, 3, 21, worn, steps))
            {
                var broken = s.Of(RoadCue.Broken);
                Assert.AreEqual(1, broken.Count);
                Assert.AreNotEqual(s.Seat, broken[0].Of.By);
                Assert.IsEmpty(s.Of(RoadCue.Smash));
                Assert.AreEqual(1, s.Of(RoadCue.Woken).Count);
                var down = s.Of(lands);
                Assert.AreEqual(1, down.Count);
                Assert.AreEqual(broken[0].X, down[0].X, 12, "On its head");
                Assert.Less(down[0].X, Board - 100);
                Assert.Less(down[0].At, 2);
                var struck = s.All.Find(e => e.Of.Cue == RoadCue.Hurt && e.Of.By == s.Seat && e.Foe == broken[0].Foe);
                Assert.AreEqual(down[0].At, struck.At, 1e-6);
                Assert.Greater(struck.Of.Amount, 2 * s.Hit().Max(e => e.Of.Amount));
            }
            // "Little ones": two of them come along, one on each side of him.
            foreach (var s in Shows(Hare, arm, 0, 4, 14, worn, steps))
            {
                var little = s.Of(RoadCue.Stamped).FindAll(e => e.Of.Look == RoadLook.Little);
                var own = s.All.FindAll(e => e.Of.Cue == lands && e.Of.Look != RoadLook.Little);
                Assert.AreEqual(2, little.Count);
                Assert.AreEqual(1, own.Count);
                Assert.Less(little[0].X, own[0].X);
                Assert.Greater(little[1].X, own[0].X);
                foreach (var l in little)
                {
                    // All of its stamp is seen, and it is nearer to us than his.
                    Assert.That(l.X, Is.InRange(Left + l.Of.Amount * Near, Board - l.Of.Amount * Near));
                    Assert.Greater(l.Of.Z, 0);
                    Assert.Less(l.At, .5);
                }
            }
        }

        [Test]
        public void TwoBlocksOfRangersWakeTheHareAsInAFight([Values(0, 1)] int arm)
        {
            foreach (var s in Shows(Hare, arm, 0, 0, 14))
            {
                var woken = s.Of(RoadCue.Woken);
                Assert.AreEqual(1, woken.Count);
                Assert.AreEqual(2, woken[0].Of.Size);
                // Ranger's arrows first, then he comes down on those they were about.
                var arrows = s.All.FindAll(e => e.Of.Cue == RoadCue.Hurt && e.Of.By == woken[0].Of.By);
                Assert.AreEqual(3, arrows.Count);
                Assert.IsTrue(arrows.TrueForAll(e => e.X < Board));
                var down = s.Of(arm == 1 ? RoadCue.Rung : RoadCue.Stamped);
                Assert.AreEqual(1, down.Count);
                Assert.AreEqual(woken[0].Of.By, down[0].Of.By);
                Assert.Greater(down[0].At, arrows.Max(e => e.At));
                Assert.Less(down[0].At, 1.5);
                Assert.Less(down[0].X, Board - 100);
                Assert.GreaterOrEqual(s.Hit(down[0].At).Count, 6);
            }
            var f = RoadFight.ForYard();
            f.Enter(Hare, 6, arm, 0);
            f.Full();
            void Go(double seconds) { for (int i = 0; i < seconds * 60; i++) f.Step(1 / 60.0); }
            Go(1.5);
            var ranger = f.Heroes.Find(h => h.Kind == RoadKits.Ranger.Kind);
            // A single one of his wakes nobody.
            f.Partner(1);
            Go(.6);
            Assert.IsTrue(f.Woken == 0 && f.Stands.Ears <= 0 && f.Stands.Leap == null);
            f.Partner(2);
            Assert.AreEqual(1, f.Woken);
            Assert.Greater(f.Stands.Ears, 0, "His ears are up in the same moment");
            // Nobody else stands there, and the arrows come from beyond the left edge of the picture.
            Assert.IsTrue(ranger.Down && f.Heroes.Count(h => !h.Down) == 1 && f.Stands.Kind == Hare);
            Assert.AreEqual(3, f.Shots.Count);
            Assert.IsTrue(f.Shots.TrueForAll(o => o.By == ranger.Seat && Seen(o.X0) < -100));
            Go(3);
            Assert.AreEqual(1, f.Chased);
            Assert.IsTrue(f.Stands.Leap == null && f.Stands.Ears <= 0, "Home, and asleep again");
        }

        /// <summary>The page's own logic without its pictures (RoadHeroes.StepShow): two of Ranger's come up and go off again and again as long as the pointer is on nothing.</summary>
        [Test]
        public void TheHareIsWokenAgainAndAgainUntilSomethingIsPointedAt([Values(0, 1)] int arm)
        {
            // (Never made whole, so nothing is to clear it away either: outside Unity that ends the whole run.)
            object Bare(Type t)
            {
                object o = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);
                GC.SuppressFinalize(o);
                return o;
            }
            void Set(object of, string name, object value) => of.GetType().GetField(name, Any).SetValue(of, value);
            var page = (RoadHeroes)Bare(typeof(RoadHeroes));
            var f = RoadFight.ForYard();
            f.Enter(Hare, 6, arm, 0);
            f.Full();
            var gains = new RoadGains();
            gains.Holds[Hare] = arm;
            var mate = (RoadSkillSheet.Mate)Bare(typeof(RoadSkillSheet.Mate));
            var skills = Bare(typeof(RoadSkillSheet));
            Set(skills, "pops", new float[RoadFight.Round]);
            foreach (var (name, value) in new (string, object)[] { ("Fight", f), ("gains", gains), ("mate", mate), ("skills", skills), ("about", Hare), ("tries", -1), ("greets", .5f), ("time", 1f), ("InputEnabled", true) })
                Set(page, name, value);
            var step = typeof(RoadHeroes).GetMethod("StepShow", Any);
            var points = typeof(RoadHeroes).GetMethod("Points", Any);
            // When he was woken, and whether two blocks lay there before it.
            var woken = new List<double>();
            double now = 0;
            void Go(double seconds)
            {
                for (int i = 0; i < seconds * 60; i++, now += 1 / 60.0)
                {
                    int had = f.Woken;
                    bool lay = mate.Size == 2;
                    step.Invoke(page, new object[] { 1 / 60f });
                    if (f.Woken > had) { woken.Add(now); Assert.IsTrue(lay, "One sees them before they go off"); }
                    f.Step(1 / 60.0);
                }
            }
            Go(20);
            Assert.GreaterOrEqual(woken.Count, 4);
            Assert.Less(woken[0], 1.5, "The first time as soon as he stands there");
            for (int i = 1; i < woken.Count; i++) Assert.That(woken[i] - woken[i - 1], Is.InRange(3.5, 5.5));
            Assert.That(f.Chased, Is.InRange(woken.Count - 1, woken.Count), "And each time he goes there (the last time he may only be about to)");
            // The next two come up, and in that moment the pointer goes onto his single block: they are gone, and he does what is pointed at.
            for (int i = 0; i < 600 && mate.Size > 0; i++) Go(1 / 60.0);
            for (int i = 0; i < 600 && mate.Size == 0; i++) Go(1 / 60.0);
            Assert.AreEqual(2, mate.Size);
            int were = f.Woken;
            points.Invoke(page, new object[] { 1, 0 });
            Assert.AreEqual(0, mate.Size);
            f.Events.Clear();
            Go(8);
            Assert.AreEqual(were, f.Woken);
            Assert.GreaterOrEqual(f.Events.Count(e => e.Cue == RoadCue.Act && e.Who == f.Stands.Id && e.Size == 1), 3);
            // Off it again: he sleeps for a while, and then they come once more.
            points.Invoke(page, new object[] { 0, 0 });
            Go(8);
            Assert.Greater(f.Woken, were);
            // The menu lies over it, just as the next two are about to come: nothing goes off under it, and once it is shut he goes on.
            for (int i = 0; i < 600 && mate.Size == 0; i++) Go(1 / 60.0);
            for (int i = 0; i < 600 && mate.Size > 0; i++) Go(1 / 60.0);
            Go(3);
            were = f.Woken;
            // (On the page they are gone by now: Mate.Step.)
            mate.Hide();
            Set(page, "menu", Bare(typeof(RoadMenu)));
            Go(8);
            Assert.AreEqual(were, f.Woken);
            Assert.AreEqual(0, mate.Size);
            Set(page, "menu", null);
            Go(4);
            Assert.AreEqual(were + 1, f.Woken);
        }

        /// <summary>Another one's blocks are there only for who needs them: Ranger's for the hare, Frost's for the mosquito (the four blocks are shown without them), and for everything the llama
        /// does, whose thread is good for nothing by itself; and the other one's beside the first three of a weapon that is made for two.</summary>
        [Test]
        public void NobodyElseIsShownWithAnothersBlocks()
        {
            foreach (var kit in RoadKits.All)
                for (int arm = 0; arm < 4; arm++)
                    for (int n = 0; n < 8; n++)
                    {
                        // The four blocks, then the four cards.
                        var script = Script(kit.Kind, arm, n < 4 ? n + 1 : 0, n < 4 ? 0 : n - 3);
                        bool his = kit.Kind == Hare && (n == 4 || n == 6) || kit.Kind == Mosquito && n >= 4 && n != 6 || kit.Kind == Llama || RoadFinds.Of(kit.Kind, arm) != null && n < 3;
                        Assert.AreEqual(his, script.Cast<object>().Any(b => Of<int>(b, "Goes") > 0), $"{kit.Kind}, {arm}, {n}");
                    }
        }

        // --- The mosquito ---

        [Test]
        public void EveryBlockOfTheMosquitoFellsMoreThanTheOneBefore([Values(0, 6, 9)] int steps)
        {
            int before = 0;
            for (int block = 1; block <= 3; block++)
            {
                int least = 99;
                foreach (var s in Shows(Mosquito, 0, block, 0, 10, 0, steps))
                {
                    var stings = s.Of(RoadCue.Stung).FindAll(e => e.Of.Size > 0);
                    Assert.AreEqual(RoadFight.Pricks(block, 0), stings.Count, "The number under the block");
                    Assert.AreEqual(0, stings.Min(e => e.At), .02, "At once");
                    Assert.Less(stings.Max(e => e.At), .5);
                    Assert.IsTrue(stings.TrueForAll(e => e.X > Feet && e.X < Board), $"Block {block} is seen beside the page");
                    var fell = s.Of(RoadCue.Fall).FindAll(e => e.At < .55);
                    least = Math.Min(least, fell.Count);
                }
                Assert.Greater(least, before, $"Block {block}");
                before = least;
            }
            foreach (var s in Shows(Mosquito, 0, RoadFight.Round, 0, 12, 0, steps)) Assert.GreaterOrEqual(s.Of(RoadCue.Fall).Count(e => e.At < 1.05), 10, "The swarm gets them all");
        }

        [Test]
        public void TheStrawIsAboutTheBigOne([Values(0, 6, 9)] int steps)
        {
            for (int block = 1; block <= 3; block++)
                foreach (var s in Shows(Mosquito, 1, block, 0, 10, 0, steps))
                {
                    var gulps = s.Of(RoadCue.Stung).FindAll(e => e.Of.Size > 0);
                    Assert.AreEqual(RoadFight.Pricks(block, 1), gulps.Count, "The number under the block");
                    // (Shown a few times running it is empty at last: what is left of that block goes on to the next one.)
                    Assert.IsTrue(gulps.TrueForAll(e => e.Of.Look == RoadLook.Straw && e.X < Board - 60), $"Block {block}");
                    Assert.IsTrue(!gulps[0].Foe.Of.Small && (gulps[0].Foe.Down || gulps.TrueForAll(e => e.Foe == gulps[0].Foe)), $"Block {block}");
                }
        }

        /// <summary>Why one takes him along: Frost's one block holds them, and a single one of his empties them all; the straw drinks the big one dry.</summary>
        [Test]
        public void HeGreetsWithFrostsIceAndItIsEverybody([Values(0, 1)] int arm, [Values(0, 6, 9)] int steps)
        {
            foreach (var s in Shows(Mosquito, arm, 0, 0, 14, 0, steps))
            {
                var ice = s.Of(RoadCue.Frozen);
                Assert.GreaterOrEqual(ice.Count, 9);
                var feast = s.Of(RoadCue.Feast);
                Assert.AreEqual(1, feast.Count);
                Assert.Greater(feast[0].At, ice.Max(e => e.At));
                Assert.Less(feast[0].At, 1.1);
                Assert.GreaterOrEqual(s.Of(RoadCue.Stung).Count(e => e.Of.Size > 0 && e.X < Board), arm == 1 ? 14 : 9, "Beside the page, not behind it");
                var fell = s.Of(RoadCue.Fall).FindAll(e => e.At >= feast[0].At && e.At < feast[0].At + .75);
                if (arm == 0) Assert.GreaterOrEqual(fell.Count, 8, "All the small ones");
                else Assert.IsTrue(fell.Exists(e => !e.Foe.Of.Small), "The big one is empty");
                Assert.IsTrue(s.Of(RoadCue.Fed).Exists(e => e.Of.Amount > 0), "And one reads how much he has drunk");
            }
        }

        [Test]
        public void EveryCardOfTheMosquitoIsSeenBesideThePage([Values(0, 1)] int arm, [Values(0, 1, 2)] int worn, [Values(6, 9)] int steps)
        {
            double Ice(Shown s, bool sore) => s.All.FindAll(e => e.Of.Cue == RoadCue.Hurt && e.Of.By >= 0 && e.Of.By != s.Seat && e.Of.Size > 0).Select(e => e.Of.Amount).DefaultIfEmpty(0).Aggregate(sore ? Math.Max : (Func<double, double, double>)Math.Min);
            // "Itch": first he, then Frost, whose block takes twice as much where he has stung.
            foreach (var s in Shows(Mosquito, arm, 0, 1, 12, 0, steps))
            {
                // (One may have fallen of its sting.)
                Assert.GreaterOrEqual(s.Of(RoadCue.Itchy).Count, arm == 1 ? 1 : 4);
                Assert.IsTrue(s.Of(RoadCue.Itchy).TrueForAll(e => e.X < Board));
                Assert.AreEqual(2 * Ice(s, false), Ice(s, true), 1e-6);
            }
            // "Still thirsty": many more than the number under the block, and more of them fall than were held.
            foreach (var s in Shows(Mosquito, arm, 0, 2, 12, 0, steps))
            {
                int size = arm == 1 ? 3 : 2, held = arm == 1 ? 0 : (int)s.Of(RoadCue.Feast).Sum(e => e.Of.Amount);
                Assert.GreaterOrEqual(s.Of(RoadCue.Stung).Count(e => e.Of.Size > 0) - held, RoadFight.Pricks(size, arm) + (arm == 1 ? 3 : 6));
            }
            // "Slap": the ring is gold, it hits itself, and its blow never comes.
            foreach (var s in Shows(Mosquito, arm, 0, 3, 14, worn, steps))
            {
                Assert.AreEqual(1, s.Of(RoadCue.Slapped).Count);
                Assert.Less(s.Of(RoadCue.Slapped)[0].X, Board - 60);
                Assert.IsEmpty(s.Of(RoadCue.Smash));
            }
            // "Drinks for all": after his two joined ones Frost's block gives health as well.
            foreach (var s in Shows(Mosquito, arm, 0, 4, 12, worn, steps))
            {
                var treat = s.Of(RoadCue.Treat);
                Assert.AreEqual(1, treat.Count);
                var ice = s.Of(RoadCue.Frozen);
                Assert.IsTrue(ice.TrueForAll(e => e.At > treat[0].At && e.At < treat[0].At + treat[0].Of.Amount));
                Assert.GreaterOrEqual(ice.Count, 4);
                Assert.IsTrue(s.Of(RoadCue.Fed).Exists(e => e.Of.Size == 0 && e.At > ice[0].At), "A green number for what Frost has drunk");
            }
        }

        // --- The llama ---

        /// <summary>He ties so many of them, they stand there with their hats on for a moment, and then one arrow of Ranger's fells all of the small ones.</summary>
        [Test]
        public void EveryBlockOfTheLlamaTiesThemAndOneArrowIsForAllOfThem([Values(0, 1, 2, 3)] int block, [Values(0, 6, 9)] int steps)
        {
            foreach (var s in Shows(Llama, 0, block, 0, 16, 0, steps))
            {
                var hats = s.Of(RoadCue.Tied).FindAll(e => e.At < .02);
                Assert.That(hats.Count, Is.InRange(Math.Min(RoadFight.Ties(block > 0 ? block : 2), 10), RoadFight.Ties(block > 0 ? block : 2)), "The number under the block, or as many as there are");
                Assert.GreaterOrEqual(hats.Count(e => e.X < Board), 7, "Beside the page");
                Assert.IsTrue(hats.Exists(e => !e.Foe.Of.Small), "The big one too");
                var pulls = s.Of(RoadCue.Tugged);
                Assert.IsNotEmpty(pulls);
                Assert.That(pulls[0].At, Is.InRange(1.15, 1.45), "Not before one has seen the hats");
                Assert.GreaterOrEqual(pulls[0].Of.Amount, 6, "All the others feel it");
                Assert.Less(pulls[0].X, Board - 60, "One sees who is struck");
                Assert.IsEmpty(s.Of(RoadCue.Fall).FindAll(e => e.At < pulls[0].At - .1), "Nobody falls before that");
                Assert.GreaterOrEqual(s.Of(RoadCue.Fall).Count(e => e.At >= pulls[0].At - .1 && e.At < pulls[0].At + .1), 7, "And then all at once");
                Assert.AreEqual(1, s.Of(RoadCue.Torn).Count);
            }
        }

        [Test]
        public void TheGreatThreadHoldsTwoArrowsAndWhoeverComes([Values(0, 1)] int arm, [Values(0, 9)] int steps)
        {
            foreach (var s in Shows(Llama, arm, RoadFight.Round, 0, 26, 0, steps))
            {
                Assert.AreEqual(2, s.Of(RoadCue.Shorn).Count, "His wool is off, and on again");
                Assert.IsTrue(s.Of(RoadCue.Tied).Exists(e => e.At > 1.2), "Whoever comes later has a hat as well");
                var pulls = s.Of(RoadCue.Tugged);
                Assert.IsTrue(pulls.Exists(e => e.At < 2.2) && pulls.Exists(e => e.At > 3.2), "Both arrows go to all of them");
            }
        }

        [Test]
        public void EveryCardOfTheNeedleIsSeenBesideThePage([Values(0, 1, 2)] int worn, [Values(6, 9)] int steps)
        {
            // "Tight knot": at the arrow they fall on their noses, and lie there: it does not fell them.
            foreach (var s in Shows(Llama, 0, 0, 1, 14, 0, steps))
            {
                var noses = s.Of(RoadCue.Tripped).FindAll(e => e.Of.Size == 1);
                Assert.GreaterOrEqual(noses.Count(e => e.X < Board), 6);
                Assert.Greater(noses[0].At, 1.1);
            }
            // "Double thread": two arrows, and it holds the first.
            foreach (var s in Shows(Llama, 0, 0, 2, 16, 0, steps))
            {
                var pulls = s.Of(RoadCue.Tugged);
                Assert.IsTrue(pulls.Exists(e => e.At < 1.5) && pulls.Exists(e => e.At > 2.1), string.Join(", ", pulls.Select(e => e.At)));
                Assert.AreEqual(1, s.Of(RoadCue.Torn).Count);
                Assert.Greater(s.Of(RoadCue.Torn)[0].At, 2.2);
            }
            Forks(0, worn, steps);
        }

        static void Forks(int arm, int worn, int steps)
        {
            // "Tied hands": the ring is broken, one sees the wool, and its blow never comes.
            foreach (var s in Shows(Llama, arm, 0, 3, 14, worn, steps))
            {
                Assert.AreEqual(1, s.Of(RoadCue.Bound).Count);
                Assert.Less(s.Of(RoadCue.Bound)[0].X, Board - 60);
                Assert.IsEmpty(s.Of(RoadCue.Smash));
            }
            // "Over the eyes": for a good while before anybody pulls.
            foreach (var s in Shows(Llama, arm, 0, 4, 18, worn, steps))
            {
                var blind = s.Of(RoadCue.Blinded);
                Assert.GreaterOrEqual(blind.Count(e => e.X < Board), 7);
                Assert.IsEmpty(s.Of(RoadCue.Fall).FindAll(e => e.At < 2.3));
            }
        }

        /// <summary>With his scarf Ranger's block goes off, and Fire's goes along, as big as the scarf's was.</summary>
        [Test]
        public void TheScarfDragsFireAlong([Values(0, 1, 2)] int worn, [Values(0, 6, 9)] int steps)
        {
            var f = RoadFight.ForYard();
            int fire = f.Heroes.Find(h => h.Kind == 1).Seat, bow = f.Heroes.Find(h => h.Kind == 0).Seat;
            for (int block = 0; block <= 4; block++)
            {
                if (block == 4 && steps < 6) continue;
                // (Four: "Double thread", dragged along twice.)
                foreach (var s in block < 4 ? Shows(Llama, 1, block, 0, 14, 0, steps) : Shows(Llama, 1, 0, 2, 16, 0, steps))
                {
                    var drags = s.Of(RoadCue.Dragged);
                    Assert.AreEqual(block < 4 ? 1 : 2, drags.Count, $"Block {block}");
                    Assert.AreEqual(block == 0 || block == 4 ? 2 : block, drags[0].Of.Size, $"Block {block}");
                    Assert.AreEqual(bow, drags[0].Of.By);
                    var burns = s.Of(RoadCue.Hurt).FindAll(e => e.Of.By == fire && e.Of.Size > 0 && e.At < drags[0].At + 1.2);
                    Assert.GreaterOrEqual(burns.Count(e => e.X < Board), 2, $"Block {block}");
                    Assert.Greater(burns.Min(e => e.At), drags[0].At);
                }
            }
            if (steps >= 6) Forks(1, worn, steps);
        }

        [Test]
        public void WhoStandsTooNearStepsBackForANewWeapon([Values(0, 2)] int arm)
        {
            var f = RoadFight.ForYard();
            f.Enter(Hyena, 6, 1, 0);        // his box: they stand right before him
            f.Full();
            double Nearest() => f.Foes.Where(m => !m.Down).Min(m => m.X);
            for (int i = 0; i < 60; i++) f.Step(1 / 60.0);
            double near = Nearest();
            f.Enter(Hyena, 6, arm, 0);
            int ready = -1;
            for (int i = 0; i < 90; i++)
            {
                f.Step(1 / 60.0);
                if (ready < 0 && Nearest() > near + 40 && f.Ready(4)) ready = i;
            }
            Assert.Greater(Nearest(), near + 40, "they have not made room");
            Assert.That(ready, Is.InRange(0, 80), "it can be shown soon");
        }

        [Test]
        public void HeIsAboutAsTallAsTheOthersInANarrowFrame()
        {
            // As wide as he is high (scripts/climb_measure.py: 213 px and 196, his feet 85 from the left), in a frame of the end of the climb (Ui/RoadSummit.cs).
            const float w = 126, h = 150, wide = 213 * .75f + 14, feet = 196 * .75f + 7;
            var (k, left) = RoadTownThing.Fits(Hyena, wide, feet, w, h);
            Assert.GreaterOrEqual(196 * .75f * k, 128);
            // His brush ends within the frame, and no more than a third of his tail lies beyond it.
            Assert.LessOrEqual(left + wide * k, w * .5f + 5);
            Assert.Less(-w * .5f - 4 - left, 68 * .75f * k / 3 + 7);
            // The others are fitted into it whole, their middle in its middle; and so is he where there is room.
            var (ram, at) = RoadTownThing.Fits(8, 185 * .75f + 14, 201 * .75f + 7, w, h);
            Assert.AreEqual(w / (185 * .75f + 14), ram, 1e-4f);
            Assert.AreEqual(-w * .5f, at, 1e-3f);
            var (card, side) = RoadTownThing.Fits(Hyena, 213 * .88f + 14, 196 * .88f + 7, 222, 176);
            Assert.AreEqual(176 / (196 * .88f + 9), card, 1e-4f);
            Assert.AreEqual(-(213 * .88f + 14) * card * .5f, side, 1e-3f);
        }

        [Test]
        public void WhereHeAloneCanBreakTheGiantsRingTheSignShowsHisThree([Values(Hyena, RoadFight.Hare)] int who)
        {
            var team = new[] { RoadKits.Thorn, RoadKits.Fire, System.Array.Find(RoadKits.All, k => k.Kind == who) };
            var f = new RoadFight(team, new RoadStop { Waves = new[] { new[] { (RoadKits.Tadpole, 9), (RoadKits.Thornheart, 1) } } }, 3) { Safe = true };
            void Go(double seconds) { for (int i = 0; i < seconds * 60; i++) { foreach (var h in f.Heroes) h.Cool = 999; f.Step(1 / 60.0); } }
            for (int i = 0; i < 40 && f.Closing == null; i++) Go(.5);
            Assert.IsTrue(f.Closing != null && f.Closing.Of.Boss);
            f.Row.Clear();
            for (int i = 0; i < 3; i++) f.Row.Add(new RoadBlock { Id = 9000 + i, Seat = f.Heroes.Find(h => h.Kind == who).Seat });
            Assert.IsTrue(RoadNeed.Lies(f, who));
            f.Play(9000);
            Go(.6);
            Assert.AreEqual(1, f.Broken);
            var may = (int[])typeof(RoadScreen).GetField("Holders", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            // These two come last: with one of the others there nothing changes.
            CollectionAssert.AreEqual(new[] { 6, 8, 5, 0, Hyena, RoadFight.Hare }, may);
        }
    }
}
