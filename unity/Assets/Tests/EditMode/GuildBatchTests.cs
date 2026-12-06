using System.IO;
using System.Linq;
using Drakepg.Rules;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// "Hand in all" and the one payout card (his playtest notes 9 and 17, 2026-12-06): a batch's totals equal the sum of
    /// what each hunt pays and what the hero gets (XP, gold, rank points; testing rates at 1). guild_batch_cases.json is
    /// written by the TypeScript rules (scripts/guild_batch_check.ts); the C# rules must give the same answers.
    /// </summary>
    public class GuildBatchTests
    {
        static JArray cases;

        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            cases = JArray.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Tests/EditMode/guild_batch_cases.json")));
            Cheats.Reset();
        }

        /// <summary>XP earned so far, counting the levels (Data.Xp is only what's into the current level).</summary>
        static double TotalXp(Player p)
        {
            var sum = p.Data.Xp;
            for (int l = 1; l < p.Level; l++) sum += Player.XpToNext(l);
            return sum;
        }

        static Player Hero(int rank, int points, string[] keys)
        {
            var p = Player.CreateNew("Batch", "warrior");
            p.Data.Guild.Rank = rank;
            p.Data.Guild.Points = points;
            p.Data.Guild.Hunts.Clear();
            foreach (var key in keys)
            {
                var h = Guild.HuntDef(key);
                if (h.Kind == "gather") p.AddItem(h.ItemId, h.Count);
                p.Data.Guild.Hunts.Add(new HuntState { Key = key, Count = h.Kind == "gather" ? 0 : h.Count });
            }
            return p;
        }

        [Test]
        public void BatchTotalsEqualWhatTheHeroGetsAndMatchTheTypeScriptRules()
        {
            Assert.AreEqual(1, Cheats.Rates, "testing rates at 1");
            Assert.Greater(cases.Count, 3);
            foreach (JObject c in cases)
            {
                var name = (string)c["name"];
                var keys = c["keys"].Select(k => (string)k).ToArray();
                var p = Hero((int)c["rank"], (int)c["points"], keys);
                double xp0 = TotalXp(p), gold0 = p.Data.Gold;
                int level0 = p.Level, rank0 = p.Data.Guild.Rank;
                var batch = (bool)c["all"] ? Guild.TurnInAll(p, new SystemRng()) : Guild.TurnInMany(p, keys, new SystemRng());
                Assert.IsNotNull(batch, name);

                // The rows add up to the card's totals, each row pays its own hunt, its points as its chip said at the press.
                Assert.AreEqual(keys.Length, batch.Hunts.Count, name + ": hunts handed in");
                Assert.AreEqual(batch.Hunts.Sum(h => h.HuntXp), batch.Xp, name + ": XP rows");
                Assert.AreEqual(batch.Hunts.Sum(h => h.HuntGold), batch.Gold, name + ": gold rows");
                Assert.AreEqual(batch.Hunts.Sum(h => h.Points), batch.Points, name + ": point rows");
                foreach (var h in batch.Hunts)
                {
                    Assert.AreEqual(h.Hunt.Xp, h.HuntXp, name + " " + h.Hunt.Key);
                    Assert.AreEqual(h.Hunt.Gold, h.HuntGold, name + " " + h.Hunt.Key);
                    Assert.AreEqual(Guild.HuntPointsAt(rank0, h.Hunt), h.Points, name + " " + h.Hunt.Key + ": points as the chip said");
                }

                // What the hero got equals the card: XP, gold (the hunts' plus any promotion's), levels, rank and points.
                Assert.AreEqual(batch.Xp, TotalXp(p) - xp0, name + ": hero XP");
                Assert.AreEqual(batch.Gold + batch.PromotionGold, p.Data.Gold - gold0, name + ": hero gold");
                Assert.AreEqual(batch.LevelsGained, p.Level - level0, name + ": levels");
                Assert.AreEqual(rank0, batch.RankBefore, name);
                Assert.AreEqual(0, p.Data.Guild.Hunts.Count, name + ": no hunts left");

                // The same answers as the TypeScript rules.
                var rows = (JArray)c["rows"];
                for (int i = 0; i < rows.Count; i++)
                {
                    Assert.AreEqual((string)rows[i]["key"], batch.Hunts[i].Hunt.Key, name + ": row order");
                    Assert.AreEqual((double)rows[i]["xp"], batch.Hunts[i].HuntXp, name);
                    Assert.AreEqual((double)rows[i]["gold"], batch.Hunts[i].HuntGold, name);
                    Assert.AreEqual((int)rows[i]["points"], batch.Hunts[i].Points, name);
                }
                Assert.AreEqual((double)c["xp"], batch.Xp, name);
                Assert.AreEqual((double)c["gold"], batch.Gold, name);
                Assert.AreEqual((int)c["earned"], batch.Points, name);
                CollectionAssert.AreEqual(c["promotions"].Select(r => (string)r).ToArray(), batch.Promotions.Select(r => r.Rank).ToArray(), name);
                Assert.AreEqual((double)c["promotionGold"], batch.PromotionGold, name);
                Assert.AreEqual((int)c["levelsGained"], batch.LevelsGained, name);
                Assert.AreEqual((int)c["rankAfter"], p.Data.Guild.Rank, name);
                Assert.AreEqual((int)c["pointsAfter"], p.Data.Guild.Points, name);
            }
        }

        [Test]
        public void HandInAllLeavesHuntsInProgress()
        {
            var p = Hero(0, 0, new[] { "elite:mossling", "kill:thornback_boar" });
            p.Data.Guild.Hunts.Add(new HuntState { Key = "kill:mossling", Count = 2 });
            CollectionAssert.AreEqual(new[] { "elite:mossling", "kill:thornback_boar" }, Guild.ReadyKeys(p));
            var batch = Guild.TurnInAll(p, new SystemRng());
            Assert.AreEqual(2, batch.Hunts.Count);
            Assert.AreEqual(new[] { "kill:mossling" }, p.Data.Guild.Hunts.Select(h => h.Key).ToArray(), "the hunt in progress stays");
            Assert.IsNull(Guild.TurnInAll(p, new SystemRng()), "nothing finished: nothing handed in");
        }

        [Test]
        public void OneHuntInABatchPaysAsTheSingleHandIn()
        {
            var a = Hero(0, 2, new[] { "elite:mossling" });
            var b = Hero(0, 2, new[] { "elite:mossling" });
            var single = Guild.TurnIn(a, "elite:mossling", new SystemRng());
            var batch = Guild.TurnInMany(b, new[] { "elite:mossling" }, new SystemRng());
            Assert.AreEqual(single.HuntXp, batch.Xp);
            Assert.AreEqual(single.HuntGold, batch.Gold);
            Assert.AreEqual(single.Points, batch.Points);
            Assert.AreEqual(a.Data.Gold, b.Data.Gold);
            Assert.AreEqual(a.Data.Guild.Rank, b.Data.Guild.Rank);
            Assert.AreEqual(a.Data.Guild.Points, b.Data.Guild.Points);
        }
    }
}
