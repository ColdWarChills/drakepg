using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg.Tests
{
    // The team answers a gold piece (2026-12-22, Rules/MaskClimb.Team.cs).
    public sealed class MaskClimbTeamTests
    {
        static MaskClimb With(params int[] worn)
        {
            var c = new MaskClimb(5, new ClimbSetup { Tier = 1, Worn = worn, Run = true });
            c.StartNow();
            for (int i = 0; i < 400 && c.Attacker?.Visible != true; i++) c.Advance(.02f, false);
            c.Events.Clear();
            return c;
        }

        static int[] Answering(MaskClimb c, float seconds = .6f)
        {
            for (float t = 0; t < seconds; t += .02f) c.Advance(.02f, false);
            return c.Events.Where(e => e.effect == Effect.Answer).Select(e => e.amount).ToArray();
        }

        [Test]
        public void AThreeMakesTheOtherTwoActInTurn()
        {
            var c = With(Bow, Fire, Dead);
            Assert.IsTrue(c.CastNow(Fire, 3));
            CollectionAssert.AreEqual(new[] { Dead, Bow }, Answering(c));
            Assert.AreEqual(2, c.Answered);
            // An answer is no cast and no link.
            Assert.AreEqual(1, c.Casts.Sum());
            Assert.AreEqual(0, c.LinksCast);
        }

        [Test]
        public void OnlyAPieceOfItsMasksBestSizeCallsTheOthers()
        {
            // The gold edge and the call are one rule: threes for Ranger, pairs for Frost, never for the singles masks.
            for (int k = 0; k < Kinds; k++)
                for (int size = 1; size <= 3; size++)
                {
                    var c = With(k, k == Bow ? Fire : Bow, k == Thorn ? Fire : Thorn);
                    c.CastNow(k, size);
                    bool calls = BestOf[k] > 1 && size >= BestOf[k];
                    Assert.AreEqual(calls, GoldPiece(k, size), $"{ClimbBook.MaskNames[k]} x{size}: gold");
                    Assert.AreEqual(calls ? 2 : 0, Answering(c).Length, $"{ClimbBook.MaskNames[k]} x{size}: answers");
                }
        }

        [Test]
        public void AFirstClimbsLessonFloorHasNoAnswers()
        {
            var c = new MaskClimb(5, new ClimbSetup { Tier = 1, Worn = new[] { Bow, Fire, Dead }, Run = true, Lessons = true });
            c.StartNow();
            Assert.IsFalse(c.CallsTeam(Fire, 3));
        }

        [Test]
        public void ABrokenMaskDoesNotAnswer()
        {
            var c = With(Bow, Fire, Dead);
            c.Masks[Dead] = 0;
            c.CastNow(Fire, 3);
            CollectionAssert.AreEqual(new[] { Bow }, Answering(c));
        }

        [Test]
        public void StoneMendsAndShellWardsTheWeakest()
        {
            var c = With(Fire, Stone, Shell);
            c.Masks[Fire] = 10;
            c.CastNow(Fire, 3);
            Answering(c, .5f);
            Assert.AreEqual(10 + AnswerMend, c.Masks[Fire]);
            Assert.AreEqual(1, c.Wards[Fire]);
        }

        [Test]
        public void EveryMaskAnswersWithoutAMonsterInSight()
        {
            for (int k = 0; k < Kinds; k++)
            {
                int caster = k == Bow ? Fire : Bow, third = k == Dead || caster == Dead ? Thorn : Dead;
                var c = With(caster, k, third);
                c.Pack.Clear();
                Assert.IsTrue(c.CastNow(caster, 3), ClimbBook.MaskNames[k]);
                Assert.DoesNotThrow(() => Answering(c), ClimbBook.MaskNames[k]);
                Assert.IsNotEmpty(ClimbBook.AnswerWords(k));
            }
        }

        [Test]
        public void InRealFightsEachHelperStrikesTheOneItWasShownOn()
        {
            // The mark before the click against what the helper then does: whole climbs, his own masks and others.
            int asked = 0, wrong = 0, gone = 0;
            var p = new CastPreview();
            foreach (var worn in new[] { new[] { Frost, Dead, Shell }, new[] { Bow, Fire, Dead }, new[] { Storm, Fang, Ram }, new[] { Thorn, Frost, Storm }, new[] { Stone, Bow, Shell } })
                foreach (int seed in new[] { 1, 4 })
                {
                    var c = new MaskClimb(seed, new ClimbSetup { Tier = 2, Worn = worn, Run = true }) { TwoSided = seed == 4 };
                    c.StartNow();
                    float next = 0;
                    for (int n = 0; n < 30000 && c.State != Phase.Lost && c.State != Phase.Won; n++)
                    {
                        foreach (int k in c.Worn) c.Masks[k] = Math.Max(20, c.Full(k) - k);
                        if (c.State == Phase.Choosing) { if (c.Doors.Count > 0) c.PickDoor(0); else c.Choose(c.Worn[n % 3]); next = 0; continue; }
                        int slot = -1;
                        for (int k = 0; k < c.Row.Count; k += c.Span(k)) if (c.CallsTeam(c.Row[k].Kind, c.Span(k)) && c.Row[k].Ice <= 0) slot = k;
                        if (slot < 0 && c.Row.Count >= Slots - 1) slot = 0;
                        if (c.Time >= next && slot >= 0 && c.Attacker?.Visible == true && c.Preview(slot, p) && c.Play(slot))
                        {
                            next = c.Time + 1.3f;
                            var shown = Enumerable.Range(0, p.Helpers).Select(h => (kind: p.HelperKind[h], foe: p.Helper[h], mask: p.HelperMask[h])).ToList();
                            c.Events.Clear();
                            var shots = new List<Shot>();
                            var bolts = new List<Foe>();
                            var helped = new List<(Effect, int)>();
                            // Until every helper's shot has come and gone (a far one flies for over a second).
                            for (int i = 0; i < 400 && c.State == Phase.Fighting && (i < 120 || c.Shots.Any(s => s.Answer)); i++)
                            {
                                c.Advance(.005f, false);
                                foreach (var s in c.Shots) if (s.Answer && !shots.Contains(s)) shots.Add(s);
                                int answer = -1;
                                foreach (var ev in c.Events)
                                {
                                    if (ev.effect == Effect.Answer) answer = ev.amount;
                                    if (ev.effect == Effect.Bolt && answer == Storm) { bolts.Add(ev.foe); answer = -1; }
                                    if (ev.effect == Effect.Mend || ev.effect == Effect.Ward) helped.Add((ev.effect, ev.amount % 16));
                                }
                                c.Events.Clear();
                            }
                            if (c.State != Phase.Fighting) continue;
                            foreach (var (kind, foe, mask) in shown)
                            {
                                asked++;
                                bool same = mask >= 0 ? helped.Contains((kind == Stone ? Effect.Mend : Effect.Ward, mask)) || kind == Stone && c.Masks[mask] == c.Full(mask) :
                                    foe == null || kind == Shell || (kind == Storm ? bolts.Contains(foe) : shots.Any(s => s.Kind == kind && s.Struck.Contains(foe.Id)));
                                if (same) continue;
                                // It fell to something else first: a burn, a soul, a crash.
                                if (foe != null && foe.Hp <= 0) { gone++; TestContext.WriteLine($"{string.Join("/", worn)} seed {seed}: gone, {ClimbBook.MaskNames[kind]} after a {ClimbBook.MaskNames[p.Kind]} of {p.Size}, hits {p.Count}, full {foe.Full}"); continue; }
                                wrong++;
                                TestContext.WriteLine($"{string.Join("/", worn)} seed {seed}: {ClimbBook.MaskNames[kind]} shown on {(foe != null ? "#" + foe.Id + " x " + foe.X.ToString("0") + " hp " + foe.Hp : "mask " + mask)}, did not");
                            }
                            continue;
                        }
                        c.Advance(.01f, false);
                        c.Events.Clear();
                    }
                }
            TestContext.WriteLine($"helpers: {asked} shown, {wrong} elsewhere, {gone} gone before the shot came");
            Assert.Greater(asked, 200);
            Assert.LessOrEqual(wrong, asked / 50, $"{wrong} of {asked} helpers did otherwise than shown");
            Assert.LessOrEqual(gone, asked / 8, $"{gone} of {asked} helpers' monsters were gone already");
        }

        [Test]
        public void TheRecordNamesWhatWasTaken()
        {
            var c = With(Bow, Fire, Dead);
            for (int i = 0; i < 4000 && c.State == Phase.Fighting; i++)
            {
                foreach (var e in c.Pack) e.Hp = 0;
                c.Advance(.05f, false);
            }
            for (int i = 0; i < 9 && c.Doors.Count == 0; i++) c.Pick(i % c.Offer.Count);
            Assert.IsTrue(c.PickDoor(1));
            StringAssert.StartsWith("hard door", c.Taken.Last());
            Assert.GreaterOrEqual(c.Taken.Count, 2);
        }
    }
}
