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
    /// Playtest step 4, the fight: the potion rule (Battle.ItemRest: an item never ends the turn, then items rest), the Attack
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

        // --- The potion rule: an item never ends the turn, then items rest (Battle.ItemRest) ---

        [Test]
        public void EveryPotionKeepsTheTurnThenItemsRest()
        {
            const int rest = 3;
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
                var b = new Battle(p, Db.Monster("bogmother"), new Mulberry32(seed)) { ItemRest = rest };
                b.Enemy.Hp = b.Enemy.MaxHp = 1e6;
                b.UseSkill("sunder");
                var expose = b.Statuses("enemy").FirstOrDefault(s => s.Def.Id == "expose");
                if (b.IsOver || expose == null) continue;
                // The first, second and third potion of one fight: each keeps the turn, nothing ticks.
                for (int k = 1; k <= 3; k++)
                {
                    p.Data.Hp = Math.Max(1, Math.Round(p.MaxHp * 0.3));
                    var turn = b.Turn;
                    var exposeTurns = expose.Turns;
                    var cooldown = b.CooldownLeft("sunder");
                    var intent = b.Intent;
                    var enemyHp = b.Enemy.Hp;
                    var hp = p.Hp;
                    Assert.AreEqual(0, b.ItemRestLeft, $"potion {k}: items ready");
                    Assert.IsTrue(b.CanUseItem("health_potion"));

                    var e = b.UseItem("health_potion");
                    Assert.AreEqual(1, e.Count, $"potion {k}: one event");
                    Assert.AreEqual("heal", e[0].Kind);
                    Assert.IsTrue(e[0].Free, $"potion {k}: marked as keeping the turn");
                    Assert.AreEqual("player_turn", b.State);
                    Assert.AreEqual(turn, b.Turn, $"potion {k}: no turn passed");
                    Assert.AreEqual(exposeTurns, expose.Turns, $"potion {k}: statuses didn't tick");
                    Assert.AreEqual(cooldown, b.CooldownLeft("sunder"), $"potion {k}: cooldowns didn't tick");
                    Assert.AreSame(intent, b.Intent, $"potion {k}: the monster's next move stays");
                    Assert.AreEqual(enemyHp, b.Enemy.Hp);
                    Assert.Greater(p.Hp, hp);
                    Assert.AreEqual(3 - k, p.CountItem("health_potion"));
                    Assert.AreEqual(k, b.ItemsUsed);

                    // Then the items rest: refused this turn and the next rest - 1, back on exactly turn T + rest.
                    Assert.AreEqual(rest, b.ItemRestLeft, $"potion {k}: items rest {rest}");
                    Assert.IsFalse(b.CanUseItem("health_potion"));
                    Assert.AreEqual(0, b.UseItem("health_potion").Count, "a second drink is refused while resting");
                    Assert.AreEqual(3 - k, p.CountItem("health_potion"), "nothing drunk while resting");
                    var drunkOn = b.Turn;
                    for (int t = 1; t <= rest; t++)
                    {
                        p.Data.Hp = p.MaxHp;
                        b.Defend();
                        Assert.IsFalse(b.IsOver);
                        Assert.AreEqual(drunkOn + t, b.Turn);
                        Assert.AreEqual(rest - t, b.ItemRestLeft, $"potion {k}: turn {drunkOn + t}");
                        p.Data.Hp = Math.Max(1, Math.Round(p.MaxHp * 0.3));
                        if (t < rest) Assert.IsFalse(b.CanUseItem("health_potion"), $"potion {k}: still resting on turn {drunkOn + t}");
                        else if (k < 3) Assert.IsTrue(b.CanUseItem("health_potion"), $"potion {k}: back on turn {drunkOn} + {rest}");
                    }
                }
                done++;
            }
            Assert.GreaterOrEqual(done, 10, "seeds checked");
        }

        [Test]
        public void ATurnLostToAStunCountsForTheRest()
        {
            var p = Hero("mage", 1);
            p.AddItem("health_potion", 3);
            var b = new Battle(p, Db.Monster("mossling"), new Mulberry32(21)) { ItemRest = 2 };
            b.Enemy.Hp = b.Enemy.MaxHp = 1e6;
            p.Data.Hp = 5;
            b.UseItem("health_potion");
            Assert.AreEqual(2, b.ItemRestLeft);
            // A stun on the hero (2 turns: the end of this turn counts one off): his next turn is lost.
            ((List<ActiveStatus>)b.Statuses("player")).Add(new ActiveStatus { Def = Db.Status("stun"), Turns = 2, Fresh = false, Tick = 0 });
            p.Data.Hp = p.MaxHp;
            var turn = b.Turn;
            var events = b.Defend();
            Assert.IsTrue(events.Any(e => e.Kind == "stunned" && e.Side == "player"), "his next turn was lost");
            Assert.AreEqual(turn + 1, b.Turn, "one turn of his own played");
            Assert.AreEqual(0, b.ItemRestLeft, "the lost turn counted: items are back");
            p.Data.Hp = 5;
            Assert.IsTrue(b.CanUseItem("health_potion"));
        }

        [Test]
        public void RestZeroIsNoRest()
        {
            var p = Hero("mage", 1);
            p.AddItem("health_potion", 2);
            var b = new Battle(p, Db.Monster("mossling"), new Mulberry32(7)) { ItemRest = 0 };
            p.Data.Hp = 5;
            Assert.AreEqual(1, b.UseItem("health_potion").Count);
            p.Data.Hp = 5;
            Assert.AreEqual(1, b.UseItem("health_potion").Count, "a second potion the same turn");
            Assert.AreEqual(0, b.Turn);
            Assert.AreEqual(0, b.ItemRestLeft);
            Assert.AreEqual(2, b.ItemsUsed);
        }

        [Test]
        public void TheNextFightStartsWithItemsReady()
        {
            var p = Hero("rogue", 1);
            p.AddItem("health_potion", 3);
            var b = new Battle(p, Db.Monster("mossling"), new Mulberry32(9));
            p.Data.Hp = 5;
            b.UseItem("health_potion");
            // The game's own number, as exported.
            Assert.AreEqual(Db.B.ItemRest, b.ItemRestLeft);
            Assert.Greater(Db.B.ItemRest, 0);
            var next = new Battle(p, Db.Monster("mossling"), new Mulberry32(10));
            Assert.AreEqual(0, next.ItemRestLeft);
            Assert.AreEqual(Db.B.ItemRest, next.ItemRest);
        }

        [Test]
        public void NoPotionsFloorStillRefuses()
        {
            var p = Hero("warrior", 2);
            p.AddItem("health_potion", 2);
            var b = new Battle(p, Tower.FloorMonster(8), new Mulberry32(11));
            p.Data.Hp = 5;
            var held = p.CountItem("health_potion");
            Assert.IsTrue(b.NoItems);
            Assert.IsFalse(b.CanUseItem("health_potion"));
            Assert.AreEqual(0, b.UseItem("health_potion").Count);
            Assert.AreEqual(0, b.ItemRestLeft, "no rest there");
            Assert.AreEqual(held, p.CountItem("health_potion"));
            Assert.AreEqual(0, b.Turn);
            // Its Items button opens as before (the rows are off and say why) and says no rule.
            Assert.AreEqual(((string)null, (string)null, true), BattleScreen.ItemsButtonText(b.ItemRestLeft, b.ItemRest, b.NoItems, false));
        }

        [Test]
        public void TheItemsButtonCountsTheRuleRest()
        {
            var p = Hero("warrior", 2);
            p.Data.Inventory.Clear();
            p.AddItem("health_potion", 2);
            var b = new Battle(p, Db.Monster("mossling"), new Mulberry32(5));
            b.Enemy.Hp = b.Enemy.MaxHp = 1e6;
            var rule = $"A potion keeps your turn. Then potions rest {Db.B.ItemRest} turns.";
            (string sub, string hover, bool on) Now() => BattleScreen.ItemsButtonText(b.ItemRestLeft, b.ItemRest, b.NoItems, false);
            Assert.AreEqual(((string)null, rule, true), Now(), "ready: as before, no Free");
            p.Data.Hp = 5;
            b.UseItem("health_potion");
            for (int left = Db.B.ItemRest; left > 0; left--)
            {
                Assert.AreEqual(left, b.ItemRestLeft);
                Assert.AreEqual(($"Ready in {left} turn{(left == 1 ? "" : "s")}", rule, false), Now(), "resting: off, counting down its turns");
                p.Data.Hp = p.MaxHp;
                b.Defend();
            }
            Assert.AreEqual(((string)null, rule, true), Now(), "ready again");
            // The gate lesson's ask, only while items are ready.
            Assert.AreEqual("Drink a potion!", BattleScreen.ItemsButtonText(0, 3, false, true).sub);
            // The rest's words (tidy 2026-12-08): turns, one or more.
            Assert.AreEqual("Ready in 2 turns", BattleScreen.ItemsButtonText(2, 3, false, false).sub);
            Assert.AreEqual("Ready in 1 turn", BattleScreen.ItemsButtonText(1, 3, false, false).sub);
            Assert.AreEqual("A potion keeps your turn. Then potions rest 1 turn.", BattleScreen.ItemRuleLine(1));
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

        // --- The quick bar's keys in an old saved key set (dash on Space, the three slots on 1-3 since 2026-12-07) ---

        [Test]
        public void QuickBarKeysFitAnOldSavedKeySet()
        {
            Controls.Read("");
            Assert.AreEqual("Space", Controls.KeyId("dash"));
            Assert.AreEqual("Digit1", Controls.KeyId("potion"));
            Assert.AreEqual("Digit2", Controls.KeyId("mana"));
            Assert.AreEqual("Digit3", Controls.KeyId("recall"));

            // A set that put a page on the number row keeps it; the slots take the next free keys, each its own.
            Controls.Read("map=Digit1");
            Assert.AreEqual("Digit1", Controls.KeyId("map"));
            Assert.AreEqual("Digit2", Controls.KeyId("potion"));
            Assert.AreEqual("Digit3", Controls.KeyId("mana"));
            Assert.AreEqual("Digit4", Controls.KeyId("recall"));

            // The old Shift and Q habits of a saved set: no clash any more, the defaults hold.
            Controls.Read("bag=LeftShift;map=Q");
            Assert.AreEqual("LeftShift", Controls.KeyId("bag"));
            Assert.AreEqual("Q", Controls.KeyId("map"));
            Assert.AreEqual("Space", Controls.KeyId("dash"));
            Assert.AreEqual("Digit1", Controls.KeyId("potion"));

            // Keys he chose are kept.
            Controls.Read("dash=Q;potion=F");
            Assert.AreEqual("Q", Controls.KeyId("dash"));
            Assert.AreEqual("F", Controls.KeyId("potion"));
            Controls.Read("");
        }
    }
}
