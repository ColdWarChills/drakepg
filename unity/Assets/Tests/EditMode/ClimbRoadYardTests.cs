using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Drakepg.Rules;
using NUnit.Framework;

namespace Drakepg.Tests
{
    /// <summary>What the hyena shows on the heroes' page (Screens/RoadHeroes.cs), played with the page's own beats and the fight's own rules: it has to happen, and where it is seen.</summary>
    public class ClimbRoadYardTests
    {
        const int Hyena = RoadFight.Hyena;
        /// <summary>Where he stands on the page, how near it is seen, and where the right board begins.</summary>
        const double Feet = 412, Near = 1.3, Board = 868;

        /// <summary>One time that he shows it.</summary>
        sealed class Shown
        {
            /// <summary>Where his face or his box landed, how many ran to each heap, and the blows of the fooled one: where, and on how many.</summary>
            public readonly List<double> Lands = new List<double>();
            public readonly List<int> Heaps = new List<int>();
            public readonly List<(double x, int many)> Blows = new List<(double, int)>();
            public bool Big;
        }

        /// <summary>The page's own way through a show (RoadHeroes.StepShow), again and again as while the pointer stays. `worn`: the talent of his third level that he has.</summary>
        static List<Shown> Play(int arm, int block, int card, double seconds, int worn = 0)
        {
            const BindingFlags all = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public;
            var script = (Array)typeof(RoadHeroes).GetMethod("Script", all).Invoke(null, new object[] { Hyena, arm, block, card });
            T Of<T>(int i, string name) { var b = script.GetValue(i); return (T)b.GetType().GetField(name, all).GetValue(b); }
            var f = RoadFight.ForYard();
            f.Enter(Hyena, 6, arm, 0);
            f.Full();
            double Seen(double x) => Feet + (x - RoadFight.Start) * Near;
            var shown = new List<Shown>();
            const float dt = 1 / 60f;
            int beat = -1;
            float clock = 0, idle = 0;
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
                        shown.Add(new Shown());
                    }
                }
                if (beat >= 0)
                {
                    clock += dt;
                    for (; beat < script.Length && clock >= Of<float>(beat, "At"); beat++)
                    {
                        if (Of<bool>(beat, "Ring")) f.Rears();
                        if (Of<int>(beat, "Cast") > 0) f.Cast(Of<int>(beat, "Cast"));
                        if (Of<int>(beat, "Come") > 0) f.Come(Of<int>(beat, "Come"));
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
