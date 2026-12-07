using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>
    /// Playtest step 4, the fight: the free item (Battle.FreeItems: the fight's first item keeps the turn), the Attack
    /// preview (Battle.ExpectedAttackHit) against the TypeScript one (attack_preview_cases.json, written by
    /// scripts/fight_check.ts) and against real attacks, the room potion button's pick (RoomScreen.RoomPotion), and the
    /// potion key fitting into a key set saved before it (Controls.Read).
    /// </summary>
    public class FightStep4Tests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        [TearDown]
        public void Keys() => Controls.Load();

        static Player Hero(string cls, int chapter, string weapon = null, IEnumerable<string> perks = null)
        {
            var p = Player.CreateNew("Check", cls);
            if (chapter > 1) DevTools.ApplyChapterStart(p, Db.Data.ChapterStarts.First(s => s.Chapter == chapter));
            if (weapon != null)
            {
                var g = p.MakeGear(weapon);
                p.Data.Gear.Add(g);
                Assert.IsTrue(p.Equip(g.Uid), "equip " + weapon);
            }
            if (perks != null)
            {
                p.Data.Perks = perks.ToList();
                p.RestoreFull();
            }
            return p;
        }

        // --- The free item ---

        [Test]
        public void FirstPotionKeepsTheTurnAndNothingTicks()
        {
            int done = 0;
            for (uint seed = 1; seed <= 200 && done < 20; seed++)
            {
                // The chapter-2 warrior as a player has him, made like the class pick makes him (CreateScreen: the chapter
                // start, then his skills seen and carried): his own skills and loadout, Sunder among them.
                var p = Hero("warrior", 2);
                Features.MarkSkillsSeen(p, false);
                Assert.IsTrue(p.KnowsSkill("sunder") && p.Data.Loadout.Contains("sunder"), "the chapter-2 warrior knows and carries Sunder");
                p.Data.Inventory.Clear();
                p.AddItem("health_potion", 3);
                p.RestoreFull();
                var b = new Battle(p, Db.Monster("bogmother"), new Mulberry32(seed)) { FreeItems = 1 };
                b.Enemy.Hp = b.Enemy.MaxHp = 1e6;
                b.UseSkill("sunder");
                var expose = b.Statuses("enemy").FirstOrDefault(s => s.Def.Id == "expose");
                if (b.IsOver || expose == null) continue;
                p.Data.Hp = Math.Max(1, Math.Round(p.MaxHp * 0.3));
                var turn = b.Turn;
                var exposeTurns = expose.Turns;
                var cooldown = b.CooldownLeft("sunder");
                var intent = b.Intent;
                var enemyHp = b.Enemy.Hp;
                var hp = p.Hp;
                Assert.AreEqual(1, b.FreeItemsLeft);

                var first = b.UseItem("health_potion");
                Assert.AreEqual(1, first.Count, "one event");
                Assert.AreEqual("heal", first[0].Kind);
                Assert.IsTrue(first[0].Free, "marked free");
                Assert.AreEqual("player_turn", b.State);
                Assert.AreEqual(turn, b.Turn, "no turn passed");
                Assert.AreEqual(exposeTurns, expose.Turns, "statuses didn't tick");
                Assert.AreEqual(cooldown, b.CooldownLeft("sunder"), "cooldowns didn't tick");
                Assert.AreSame(intent, b.Intent, "the monster's next move stays");
                Assert.AreEqual(enemyHp, b.Enemy.Hp);
                Assert.Greater(p.Hp, hp);
                Assert.AreEqual(2, p.CountItem("health_potion"));
                Assert.AreEqual(0, b.FreeItemsLeft);
                Assert.AreEqual((1, 1), (b.ItemsUsed, b.FreeItemsUsed));

                p.Data.Hp = Math.Max(1, Math.Round(p.MaxHp * 0.3));
                var second = b.UseItem("health_potion");
                Assert.IsFalse(second[0].Free, "the second is not free");
                Assert.Greater(second.Count, 1, "the monster answered");
                Assert.AreEqual(turn + 1, b.Turn);
                Assert.AreEqual((2, 1), (b.ItemsUsed, b.FreeItemsUsed));
                done++;
            }
            Assert.GreaterOrEqual(done, 10, "seeds checked");
        }

        [Test]
        public void NumberZeroIsTheOldRule()
        {
            var p = Hero("mage", 1);
            p.AddItem("health_potion", 2);
            var b = new Battle(p, Db.Monster("mossling"), new Mulberry32(7)) { FreeItems = 0 };
            p.Data.Hp = 5;
            Assert.AreEqual(0, b.FreeItemsLeft);
            var e = b.UseItem("health_potion");
            Assert.AreEqual(1, b.Turn);
            Assert.Greater(e.Count, 1);
            Assert.IsFalse(e[0].Free);
        }

        [Test]
        public void TheNextFightHasItsFreeOneAgain()
        {
            var p = Hero("rogue", 1);
            p.AddItem("health_potion", 3);
            var b = new Battle(p, Db.Monster("mossling"), new Mulberry32(9)) { FreeItems = 1 };
            p.Data.Hp = 5;
            b.UseItem("health_potion");
            Assert.AreEqual(0, b.FreeItemsLeft);
            Assert.AreEqual(1, new Battle(p, Db.Monster("mossling"), new Mulberry32(10)) { FreeItems = 1 }.FreeItemsLeft);
            // The game's own number, as exported.
            Assert.AreEqual(Db.B.FreeItems, new Battle(p, Db.Monster("mossling"), new Mulberry32(11)).FreeItems);
        }

        [Test]
        public void NoPotionsFloorStillRefuses()
        {
            var p = Hero("warrior", 2);
            p.AddItem("health_potion", 2);
            var b = new Battle(p, Tower.FloorMonster(8), new Mulberry32(11)) { FreeItems = 1 };
            p.Data.Hp = 5;
            var held = p.CountItem("health_potion");
            Assert.IsTrue(b.NoItems);
            Assert.IsFalse(b.CanUseItem("health_potion"));
            Assert.AreEqual(0, b.UseItem("health_potion").Count);
            Assert.AreEqual(0, b.FreeItemsLeft, "no Free tag there");
            Assert.AreEqual(held, p.CountItem("health_potion"));
            Assert.AreEqual(0, b.Turn);
        }

        // --- The Attack preview ---

        [Test]
        public void AttackPreviewMatchesTypeScriptAndRealHits()
        {
            var cases = JArray.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Tests/EditMode/attack_preview_cases.json")));
            Assert.GreaterOrEqual(cases.Count, 8);
            foreach (JObject c in cases)
            {
                var name = (string)c["name"];
                var perks = c["perks"]?.ToObject<List<string>>();
                Player Make() => Hero((string)c["cls"], (int)c["chapter"], (string)c["weapon"], perks);
                Battle.HitPreview preview = null;
                double real = 0;
                int n = 0;
                for (uint seed = 1; seed <= 3000; seed++)
                {
                    var b = new Battle(Make(), Db.Monster((string)c["monster"]), new Mulberry32(seed));
                    b.Enemy.Hp = b.Enemy.MaxHp = 1e7;
                    var exp = b.ExpectedAttackHit();
                    preview ??= exp;
                    var hit = b.Attack().FirstOrDefault(e => e.Kind == "hit" && e.Source == "player" && e.MoveId == "attack");
                    if (hit == null || hit.Crit || hit.Absorbed) continue;
                    real += hit.Damage;
                    n++;
                }
                Assert.AreEqual((double)c["perHit"], preview.PerHit, name + ": per hit as in TypeScript");
                Assert.AreEqual((double)c["total"], preview.Total, name + ": total as in TypeScript");
                Assert.AreEqual((bool)c["absorbed"], preview.Absorbed, name + ": absorbed");
                Assert.AreEqual((string)c["effect"], preview.Effect, name + ": effect");
                Assert.AreEqual((string)c["element"], preview.Element, name + ": element");
                if (preview.Absorbed) continue;
                var mean = real / Math.Max(1, n);
                Debug.Log($"{name}: preview {preview.PerHit}, real {mean:0.00} over {n} hits (TypeScript {(double)c["real"]:0.00})");
                Assert.Greater(n, 1000, name + ": clean hits");
                Assert.AreEqual(preview.PerHit, mean, 0.75, name + ": real mean");
            }
        }

        // --- The room potion button's pick ---

        [Test]
        public void RoomPotionTakesTheStrongestThatFitsElseTheWeakest()
        {
            var p = Hero("warrior", 3);
            p.Data.Inventory.Clear();
            Assert.IsNull(RoomScreen.RoomPotion(p), "none in the bag");
            p.AddItem("mana_potion", 2);
            Assert.IsNull(RoomScreen.RoomPotion(p), "mana potions don't count");
            p.AddItem("health_potion", 2);
            p.AddItem("greater_health_potion", 1);
            p.AddItem("superior_health_potion", 1);
            Assert.Greater(p.MaxHp, 200, "a hero big enough for the cases");
            void Missing(double hp, string want)
            {
                p.Data.Hp = p.MaxHp - hp;
                Assert.AreEqual(want, RoomScreen.RoomPotion(p), $"{hp} HP missing");
            }
            Missing(20, "health_potion");
            Missing(40, "health_potion");
            Missing(99, "health_potion");
            Missing(100, "greater_health_potion");
            Missing(179, "greater_health_potion");
            Missing(190, "superior_health_potion");
            p.Data.Inventory.RemoveAll(e => e.ItemId == "health_potion");
            Missing(20, "greater_health_potion");
        }

        // --- The potion key in an old saved key set ---

        [Test]
        public void PotionKeyFitsAnOldSavedKeySet()
        {
            Controls.Read("");
            Assert.AreEqual("Q", Controls.KeyId("potion"));
            Assert.AreEqual("LeftShift", Controls.KeyId("dash"));

            // Saved before the potion key: map on Q keeps Q, the potion moves to a free key.
            Controls.Read("map=Q");
            Assert.AreEqual("Q", Controls.KeyId("map"));
            Assert.AreEqual("R", Controls.KeyId("potion"));

            // Saved before the dash: the dash moves first (as before), then the potion.
            Controls.Read("bag=LeftShift;map=Q");
            Assert.AreEqual("LeftShift", Controls.KeyId("bag"));
            Assert.AreEqual("Q", Controls.KeyId("map"));
            Assert.AreEqual("RightShift", Controls.KeyId("dash"));
            Assert.AreEqual("R", Controls.KeyId("potion"));

            // A dash that fell back to Q keeps Q; the potion takes the next free key.
            Controls.Read("talk=LeftShift;bag=RightShift;map=Tab");
            Assert.AreEqual("Q", Controls.KeyId("dash"));
            Assert.AreEqual("R", Controls.KeyId("potion"));

            // A saved potion key is kept.
            Controls.Read("potion=F");
            Assert.AreEqual("F", Controls.KeyId("potion"));
            Assert.AreEqual("LeftShift", Controls.KeyId("dash"));
        }
    }
}
