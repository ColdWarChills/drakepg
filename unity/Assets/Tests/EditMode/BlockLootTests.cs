using System.Collections.Generic;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Drakepg.Tests
{
    /// <summary>Job 2 of step 1 (docs/LOOP_STEP1.md): the found kinds, Specials, weapons and charms, their rules and the chests.</summary>
    public sealed class BlockLootTests
    {
        sealed class Dice : IRng
        {
            public readonly Queue<double> Script = new Queue<double>();
            public double Next() => Script.Count > 0 ? Script.Dequeue() : .5;
        }

        string json;
        [OneTimeSetUp] public void Load() => json = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json"));
        [SetUp] public void Reset() { Db.Load(json); Cheats.Reset(); }
        [OneTimeTearDown] public void Restore() => Db.Load(json);

        static BlockData Data => Db.Data.Blocks;

        static BlockFight Fight(string cls, BlockLoadout l, IRng dice = null, params string[] monsters)
        {
            if (monsters.Length == 0) monsters = new[] { "mossling", "mossling" };
            var b = BlockBuild.Of(cls, l);
            var f = new BlockFight(BlockFight.Starter(cls, b), b, monsters.Select(Db.Monster).ToList(), dice ?? new Dice());
            f.Enemy.MaxHp = f.Enemy.Hp = 100000;
            return f;
        }

        static BlockLoadout With(string cls, System.Action<BlockLoadout> change)
        {
            var l = Data.Classes[cls].Start.Clone();
            change(l);
            return l;
        }

        static void Set(BlockFight f, params int[] slots)
        {
            var row = (List<int>)f.Row;
            row.Clear();
            row.AddRange(slots);
        }

        static void Put(BlockFight f, string side, string status) =>
            ((List<ActiveStatus>)f.Battle.Statuses(side)).Add(new ActiveStatus { Def = Db.Status(status), Turns = 3 });

        static double Hit(BlockFight f) => f.Events.Where(e => e.Kind == "hit" && e.Source == "player").Sum(e => e.Damage);

        // Expose (-25 resist) does nothing to a hit with no element: the warrior's and rogue's block hits and every swing.
        // The block fight gives it its own line (Takes 25% more damage) for those hits; elemental hits keep the resist rule.
        [Test] public void ExposeNeedsItsBlockLineForHitsWithNoElement()
        {
            double Triple(string cls, bool expose, bool line)
            {
                Db.Load(json);
                if (!line) Data.Statuses.Remove("expose");
                var f = Fight(cls, Data.Classes[cls].Start);
                if (expose) Put(f, "enemy", "expose");
                Set(f, 1, 1, 1);
                Assert.IsTrue(f.Play(0));
                return Hit(f);
            }
            foreach (var cls in new[] { "warrior", "rogue" })
            {
                double plain = Triple(cls, false, false);
                Assert.Greater(plain, 10);
                Assert.AreEqual(plain, Triple(cls, true, false), cls + ": the story's Expose changes nothing here");
                Assert.AreEqual(plain * 1.25, Triple(cls, true, true), 1.01, cls + ": the block line adds 25%");
            }
            // The mage's Fire has an element: the story's -25 resist already reaches it, the block line adds nothing more.
            double fire = Triple("mage", false, true);
            double exposed = Triple("mage", true, true);
            Assert.AreEqual(exposed, Triple("mage", true, false));
            Assert.Greater(exposed, fire);
        }

        // Marked (Death Mark) and Shock (Spark) raise damage taken: they work here for the rogue's and the mage's hits.
        [Test] public void MarkedAndShockRaiseTheHitsHere()
        {
            double Triple(string cls, string status)
            {
                var f = Fight(cls, Data.Classes[cls].Start);
                if (status != null) Put(f, "enemy", status);
                Set(f, 2, 2, 2);
                Assert.IsTrue(f.Play(0));
                return Hit(f);
            }
            Assert.AreEqual(Triple("rogue", null) * 1.3, Triple("rogue", "marked"), 1.01);
            Assert.AreEqual(Triple("mage", null) * 1.15, Triple("mage", "shock"), 1.01);
        }

        // The good bot's rules for found things, read from data (none of them touches a starting build).
        [Test] public void GoodBotReadsFoundThingsFromTheirData()
        {
            BlockFight Ready(BlockLoadout l, params int[] row)
            {
                var f = Fight("warrior", l);
                f.Advance(.5, false);
                f.Lock = 0;
                Set(f, row);
                return f;
            }
            // A weapon that rewards runs of 2: its pairs go at once (the sword's wait).
            var axe = Ready(With("warrior", l => l.Weapon = "axe"), 1, 1, 2, 3);
            new BlockBot(BlockBot.Style.Good, 1).Act(axe);
            Assert.AreEqual(1, axe.Runs[2]);
            var sword = Ready(Data.Classes["warrior"].Start, 1, 1, 2, 3);
            new BlockBot(BlockBot.Style.Good, 1).Act(sword);
            Assert.AreEqual(0, sword.Runs[2]);
            // A kind that pushes the cast back is played on a cast about to land, before Defend.
            var bash = Ready(With("warrior", l => l.Kinds[1] = "bash"), 2, 2, 1, 3);
            Assert.Greater(bash.Battle.Intent.Power, 0);
            bash.Cast = bash.CastTime - 1;
            new BlockBot(BlockBot.Style.Good, 1).Act(bash);
            Assert.AreEqual(1, bash.Runs[2]);
            Assert.AreEqual(0, bash.Defends);
            Assert.IsTrue(bash.Events.Any(e => e.Kind == "delay"));
            // A Special stronger on a hurt foe waits for half HP.
            var wb = Ready(With("warrior", l => l.Special = "warbreaker"), 3);
            wb.Pocket[0] = 1; wb.Pocket[1] = 3; wb.Pocket[2] = 1;
            var bot = new BlockBot(BlockBot.Style.Good, 1);
            bot.Act(wb);
            Assert.AreEqual(0, wb.Specials);
            wb.Enemy.Hp = wb.Enemy.MaxHp / 2;
            bot.Act(wb);
            Assert.AreEqual(1, wb.Specials);
            // A heal that only heals (with Regen) is not spent at high HP.
            var band = Fight("rogue", With("rogue", l => l.Kinds[2] = "bandage"));
            band.Advance(.5, false);
            band.Lock = 0;
            band.Hero.Data.Hp = band.Hero.MaxHp;
            Set(band, 3, 3, 3);
            new BlockBot(BlockBot.Style.Good, 1).Act(band);
            Assert.AreEqual(0, band.Runs[3]);
            band.Hero.Data.Hp = band.Hero.MaxHp / 2;
            band.PotionRest = 99;                         // no potion in between
            new BlockBot(BlockBot.Style.Good, 1).Act(band);
            Assert.AreEqual(1, band.Runs[3]);
        }

        [Test] public void ChillSlowsTheCastAndStillLowersHitChance()
        {
            var f = Fight("mage", Data.Classes["mage"].Start);
            Assert.AreEqual(1, f.CastSpeed);
            double until = f.UntilHit;
            Put(f, "enemy", "chill");
            Assert.AreEqual(.8, f.CastSpeed, 1e-9);
            Assert.AreEqual(until / .8, f.UntilHit, 1e-9);
            StringAssert.Contains("20% slower", Data.Statuses["chill"].Text);
            StringAssert.Contains("15% less", Data.Statuses["chill"].Text);
            // The story's -15% hit chance still reaches the cast: a roll that lands without Chill misses with it.
            var b = Db.B;
            double chance = System.Math.Min(b.MaxHitChance, System.Math.Max(b.MinHitChance,
                b.BaseHitChance + (f.Enemy.Def.Stats.Dex - f.Hero.Stats.Dex) * b.HitPerDex));
            bool Lands(bool chill)
            {
                var dice = new Dice();
                var g = Fight("mage", Data.Classes["mage"].Start, dice);
                g.Hero.Data.Hp = g.Hero.MaxHp;
                if (chill) Put(g, "enemy", "chill");
                g.Advance(g.UntilHit - .05, false);
                g.Swing = 0;                          // no swing draws dice in the window
                dice.Script.Enqueue(chance - .07);    // the next intent (if it draws)
                dice.Script.Enqueue(chance - .07);    // the hit roll
                g.Advance(.2, false);
                return g.Events.Any(e => e.Source == "enemy" && e.Kind == "hit");
            }
            Assert.IsTrue(Lands(false));
            Assert.IsFalse(Lands(true));
        }

        [Test] public void FrostChillsOnARunAndTheCastSlows()
        {
            var f = Fight("mage", With("mage", l => l.Kinds[1] = "frost"));
            Set(f, 2, 2, 2);
            Assert.IsTrue(f.Play(0));
            Assert.IsTrue(f.Battle.Statuses("enemy").Any(s => s.Def.Id == "chill"));
            Assert.AreEqual(.8, f.CastSpeed, 1e-9);
            Assert.AreEqual("ice", f.Events.First(e => e.Kind == "hit").Element);
        }

        [Test] public void RegenTicksInTheBlockFightAndBandageMayBePlayedDuringAWalkIn()
        {
            var f = Fight("rogue", With("rogue", l => l.Kinds[2] = "bandage"));
            f.Hero.Data.Hp = 20;
            Set(f, 3, 3, 3);
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(20 + JsMath.Round(f.Hero.MaxHp * .16 * (1 + Data.Flow)), f.Hero.Hp, 1);
            Assert.IsTrue(f.Battle.Statuses("player").Any(s => s.Def.Id == "regen"));
            double hp = f.Hero.Hp;
            f.Advance(Data.Turn + .01, false);
            var tick = f.Events.Single(e => e.Kind == "tick" && e.Status == "regen");
            Assert.AreEqual(JsMath.Round(f.Hero.MaxHp * .08), tick.Heal);
            f.Advance(3 * Data.Turn, false);
            Assert.AreEqual(2, f.Events.Count(e => e.Kind == "tick" && e.Status == "regen"));   // 3 turns: 3 ticks, then gone
            Assert.IsFalse(f.Battle.Statuses("player").Any(s => s.Def.Id == "regen"));

            Assert.IsTrue(Data.Classes["rogue"].Kind("bandage").Harmless);
            var g = Fight("rogue", With("rogue", l => l.Kinds[2] = "bandage"));
            g.Enemy.Hp = 0;
            g.Advance(.05, false);
            Assert.IsTrue(g.Walking);
            Set(g, 1, 3, 3);
            Assert.IsFalse(g.CanPlay(0));
            Assert.IsTrue(g.Play(1));
        }

        [Test] public void HitsInSeveralPartsStopWhenTheFoeFalls()
        {
            var f = Fight("mage", With("mage", l => l.Kinds[0] = "spark"));
            Set(f, 1, 1, 1);
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(4, f.Events.Count(e => e.Kind == "hit" && e.Source == "player"));
            Assert.IsTrue(f.Events.All(e => e.Kind != "hit" || e.Element == "energy"));
            var g = Fight("rogue", With("rogue", l => l.Kinds[1] = "knives"));
            g.Enemy.Hp = 1;
            Set(g, 2, 2, 2);
            Assert.IsTrue(g.Play(0));
            Assert.AreEqual(1, g.Events.Count(e => e.Kind == "hit" && e.Source == "player"));
            Assert.AreEqual(1, g.Beaten);
        }

        [Test] public void BashPushesTheCastBack()
        {
            var f = Fight("warrior", With("warrior", l => l.Kinds[1] = "bash"));
            f.Advance(3, false);
            Set(f, 2, 2, 2, 2);
            double until = f.UntilHit;
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(until + 3.5, f.UntilHit, 1e-9);
            Assert.AreEqual(3.5, f.Events.Single(e => e.Kind == "delay").Bonus);
            f.Advance(.5, false);
            Set(f, 2, 1);
            until = f.UntilHit;
            Assert.IsTrue(f.Play(0));                        // a single: no push
            Assert.AreEqual(until, f.UntilHit, 1e-9);
            Assert.IsFalse(f.Events.Any(e => e.Kind == "delay"));
            // Blunt: the Ash Imp (weak to Blunt) takes 50% more than from the same run of Strike.
            double Ash(string kind)
            {
                var g = Fight("warrior", With("warrior", l => l.Kinds[1] = kind), null, "ash_imp");
                Set(g, 2, 2, 2);
                g.Play(0);
                return Hit(g);
            }
            Assert.AreEqual(Ash("sunder") * 1.5, Ash("bash"), 1.01);
        }

        [Test] public void KnivesBringTheNextBlockSooner()
        {
            var f = Fight("rogue", With("rogue", l => l.Kinds[1] = "knives"));
            Set(f, 2, 2, 2, 2, 2);
            double drop = f.Drop;
            Assert.IsTrue(f.Play(0));
            Assert.AreEqual(drop + .8, f.Drop, 1e-9);
            Assert.AreEqual(5, f.Events.Count(e => e.Kind == "hit" && e.Source == "player"));
            f.Advance(.45, false);
            drop = f.Drop;
            Assert.IsTrue(f.Play(0));                        // a pair: no haste of its own (the dagger's single haste is not a pair's)
            Assert.AreEqual(drop, f.Drop, 1e-9);
        }

        [Test] public void MeteorGivesFocusBack()
        {
            var f = Fight("mage", With("mage", l => l.Special = "meteor"));
            f.Focus = .5;
            f.Toggle();
            Set(f, 1, 2, 3);
            Assert.IsTrue(f.Fire());
            Assert.AreEqual(.5 + Data.Refund + 1, f.Focus, 1e-9);
            Assert.AreEqual(1, f.Events.Single(e => e.Kind == "focus").Bonus);
            Assert.IsTrue(f.Battle.Statuses("enemy").Any(s => s.Def.Id == "burn"));
        }

        [Test] public void WarbreakerHitsHarderOnAHurtFoe()
        {
            double Fire(bool hurt)
            {
                var f = Fight("warrior", With("warrior", l => l.Special = "warbreaker"));
                if (hurt) f.Enemy.Hp = f.Enemy.MaxHp / 2;
                f.Toggle();
                Set(f, 1, 3, 1);
                Assert.IsTrue(f.Fire());
                Assert.AreEqual(hurt ? .35 : 0, f.Events.Single(e => e.Kind == "special").Bonus);
                return Hit(f);
            }
            Assert.AreEqual(Fire(false) * 1.35, Fire(true), 1.01);
        }

        [Test] public void WandDropsTwoBlocksOnASpecial()
        {
            var f = Fight("mage", With("mage", l => l.Weapon = "wand"));
            Set(f, 1, 2, 1);
            f.Pocket[0] = 1; f.Pocket[1] = 2; f.Pocket[2] = 1;
            Assert.IsTrue(f.Fire());
            Assert.AreEqual(5, f.Row.Count);
            Assert.AreEqual(2, f.Events.Single(e => e.Kind == "burst").Left);
            var staff = Fight("mage", Data.Classes["mage"].Start);
            Set(staff, 1, 2, 1);
            staff.Pocket[0] = 1; staff.Pocket[1] = 2; staff.Pocket[2] = 1;
            Assert.IsTrue(staff.Fire());
            Assert.AreEqual(3, staff.Row.Count);
        }

        [Test] public void AxeAndWandHitLikeTheStartingWeapons()
        {
            foreach (var (cls, start, found) in new[] { ("warrior", "sword", "axe"), ("mage", "staff", "wand") })
            {
                var c = Data.Classes[cls];
                var a = BlockFight.Starter(cls, BlockBuild.Of(cls, c.Start));
                var b = BlockFight.Starter(cls, BlockBuild.Of(cls, With(cls, l => l.Weapon = found)));
                Assert.AreEqual(c.Weapon(found).Item, b.Data.Equipment["weapon"].ItemId);
                CollectionAssert.AreEqual(a.WeaponDamage, b.WeaponDamage, cls);
                Assert.AreEqual(a.WeaponDamageType, b.WeaponDamageType);
                Assert.IsNull(b.WeaponElement);
                double perSecond(BlockWeapon w) => w.Power * w.Strikes / w.Swing;
                Assert.AreEqual(perSecond(c.Weapon(start)), perSecond(c.Weapon(found)), .002, cls);
            }
            // The axe: a run of exactly 2 hits 20% harder.
            double Pair(string weapon)
            {
                var f = Fight("warrior", With("warrior", l => l.Weapon = weapon));
                Set(f, 1, 1);
                f.Play(0);
                return Hit(f);
            }
            Assert.AreEqual(Pair("sword") * 1.2, Pair("axe"), 1.01);
        }

        [Test] public void EchoMakesTheNextBlockTheSameKindAndKeepsTheBag()
        {
            var dice = new Mulberry32(21);
            var f = Fight("warrior", With("warrior", l => l.Charms.Add("echo_stone")), dice);
            var drawn = f.Row.ToList();
            drawn.Add(f.Next);
            for (int i = 0; i < 12; i++)
            {
                f.Hero.Data.Hp = f.Hero.MaxHp;
                f.Cast = 0;
                f.Drop = 0;
                f.Lock = 0;
                f.Events.Clear();
                int k = i % 3 + 1, j = (i + 1) % 3 + 1;
                Set(f, k, k, k, j, j, j);
                Assert.IsTrue(f.Play(0));
                Assert.AreEqual(k, f.Next);
                Assert.AreEqual(k, f.Events.Single(e => e.Kind == "echo").Left);
                if (i % 2 == 0)
                {
                    f.Advance(.45, false);                 // a second run of 3 before the drop: the echo changes, no block returns twice
                    Assert.IsTrue(f.Play(0));
                    Assert.AreEqual(j, f.Next);
                }
                f.Drop = f.DropTime - .01;
                f.Advance(.05, false);                      // the echo drops
            }
            drawn.RemoveAt(drawn.Count - 1);                // the Next that was replaced went back in the bag
            for (int n = 0; drawn.Count < 27; n++)
            {
                f.Hero.Data.Hp = f.Hero.MaxHp;
                f.Cast = 0;
                drawn.Add(f.Next);
                f.Advance(f.DropTime, false);
            }
            for (int i = 0; i < 3; i++)
                CollectionAssert.AreEquivalent(new[] { 1, 1, 1, 2, 2, 2, 3, 3, 3 }, drawn.Skip(i * 9).Take(9), "bag " + i);
            // Without the stone nothing echoes.
            var g = Fight("warrior", Data.Classes["warrior"].Start);
            Set(g, 2, 2, 2);
            g.Play(0);
            Assert.IsFalse(g.Events.Any(e => e.Kind == "echo"));
        }

        [Test] public void PouchAndHornChangeTheBagAndTheOpening()
        {
            var pouch = BlockBuild.Of("rogue", With("rogue", l => l.Charms.Add("heavy_pouch")));
            CollectionAssert.AreEqual(new[] { 4, 3, 2 }, pouch.Bag);
            var horn = BlockBuild.Of("rogue", With("rogue", l => l.Charms.Add("scouts_horn")));
            Assert.AreEqual(2, horn.Extra);
            var f = new BlockFight(BlockFight.Starter("rogue"), horn, new[] { Db.Monster("mossling") }, new Dice());
            Assert.AreEqual(Data.Opening + 2, f.Row.Count);
            Assert.IsTrue(BlockBuild.Of("rogue", With("rogue", l => l.Charms.Add("echo_stone"))).Has("echo"));
        }

        [Test] public void ContentIsCompleteAndVisible()
        {
            string icons = Path.Combine(Application.dataPath, "Resources/UiIcons");
            bool Icon(string key) => key != null && File.Exists(Path.Combine(icons, key + ".png"));
            void Line(string what, string text)
            {
                Assert.IsFalse(string.IsNullOrEmpty(text), what + ": no text");
                Assert.LessOrEqual(text.Length, 60, what + ": " + text);
            }
            foreach (var pair in Data.Classes)
            {
                var c = pair.Value;
                foreach (var k in c.Kinds) { Assert.IsTrue(Icon(k.Icon), k.Id + " icon " + k.Icon); Line(k.Id, k.Text); Assert.IsNotNull(k.Dye, k.Id); }
                foreach (var k in c.Specials) { Assert.IsTrue(Icon(k.Icon), k.Id + " icon " + k.Icon); Line(k.Id, k.Text); }
                foreach (var w in c.Weapons)
                {
                    Assert.IsTrue(Icon(w.Icon), w.Id + " icon " + w.Icon);
                    Line(w.Id, w.Text);
                    Assert.IsNotNull(Db.Item(w.Item), w.Id);
                }
                Assert.AreEqual(c.Kinds.Count, c.Kinds.Select(k => k.Dye).Distinct().Count(), pair.Key + ": two kinds share a colour");
                Assert.AreEqual(c.Kinds.Count, c.Kinds.Select(k => k.Icon).Distinct().Count(), pair.Key + ": two kinds share an icon");
                foreach (var s in c.Specials)
                    for (int i = 0; i < 2; i++) Assert.AreNotEqual(s.Pattern[i], s.Pattern[i + 1], s.Id + ": a pattern with a pair in it");
            }
            Assert.AreNotEqual(Data.Classes["warrior"].Kind("guard").Icon, Data.Classes["warrior"].Kind("bash").Icon);
            foreach (var c in Data.Charms) { Assert.IsTrue(Icon(c.Icon), c.Id + " icon " + c.Icon); Line(c.Id, c.Text); }
            foreach (var s in Data.Statuses) { Line(s.Key, s.Value.Text); Assert.IsNotNull(Db.Status(s.Key)); }
            // The found weapons' items are in no shop, loot table or drop: the story never gives them.
            foreach (var id in new[] { "briar_axe", "briar_wand" })
            {
                string needle = "\"" + id + "\"";
                int count = json.Split(new[] { needle }, System.StringSplitOptions.None).Length - 1;
                Assert.AreEqual(2, count, id + ": the item and the block weapon name it, nothing else");
            }
        }

        [Test] public void ChestsGiveEachClassItsListsInOrder()
        {
            var expect = new Dictionary<string, string[][]>
            {
                ["warrior"] = new[] { new[] { "kind:sunder", "charm:heavy_pouch", "charm:scouts_horn" },
                    new[] { "weapon:axe", "special:warbreaker", "kind:bash", "charm:echo_stone" } },
                ["mage"] = new[] { new[] { "kind:frost", "charm:heavy_pouch", "charm:scouts_horn" },
                    new[] { "weapon:wand", "special:meteor", "kind:spark", "charm:echo_stone" } },
                ["rogue"] = new[] { new[] { "kind:bandage", "charm:heavy_pouch", "charm:scouts_horn" },
                    new[] { "kind:knives", "special:death_mark", "kind:expose", "charm:echo_stone" } },
            };
            foreach (var pair in expect)
            {
                var s = new BlockSession(pair.Key);
                for (int tier = 1; tier <= 2; tier++)
                {
                    var got = new List<string>();
                    for (var d = s.ChestFor(tier); d != null; d = s.ChestFor(tier))
                    {
                        got.Add(d.ToString());
                        Assert.IsTrue(s.Give(d));
                    }
                    CollectionAssert.AreEqual(pair.Value[tier - 1], got, pair.Key + " tier " + tier);
                }
            }
        }

        // A good bot plays laps from the first one until both chests are done, wearing each new thing as it comes.
        [Test] public void AWholeSessionEmptiesBothChests()
        {
            foreach (var cls in Data.Classes.Keys)
            {
                var s = new BlockSession(cls);
                var prizes = new List<string>();
                for (int lap = 0; lap < 20 && (s.ChestFor(1) != null || s.ChestFor(2) != null); lap++)
                {
                    int tier = s.ChestFor(1) != null ? 1 : 2;
                    var r = BlockBot.PlayRoad(s, "thornwood", tier, BlockBot.Style.Good, (uint)(500 + lap * 37));
                    if (r.Prize == null) continue;
                    prizes.Add(r.Prize.ToString());
                    // Wear it: a kind in the slot of the same index as its place in the list, the rest as it comes.
                    var l = s.Loadout.Clone();
                    var d = r.Prize;
                    if (d.Type == "kind") l.Kinds[2] = d.Id;
                    else if (d.Type == "special") l.Special = d.Id;
                    else if (d.Type == "weapon") l.Weapon = d.Id;
                    else { if (l.Charms.Count == 2) l.Charms.RemoveAt(0); l.Charms.Add(d.Id); }
                    Assert.IsTrue(s.SetBuild(l), cls + " " + d + ": " + s.Check(l));
                }
                var c = Data.Classes[cls];
                CollectionAssert.AreEqual(c.Chests.SelectMany(x => x).Select(x => x.ToString()), prizes, cls);
                Assert.IsNull(s.ChestFor(1));
                Assert.IsNull(s.ChestFor(2));
                var last = BlockBot.PlayRoad(s, "thornwood", 2, BlockBot.Style.Good, 9);
                if (last.Stage == "won") Assert.IsNull(last.Prize);
            }
        }

        // Every drop of the bot table plays a whole road with both bots (the bots know nothing by name).
        [Test] public void BotsPlayEveryDrop()
        {
            foreach (var cls in Data.Classes.Keys)
                foreach (var (label, build) in BlockDrops.Variants(cls))
                    foreach (var style in new[] { BlockBot.Style.Good, BlockBot.Style.Plain })
                    {
                        var s = BlockBot.Session(cls, "thornwood", 2, build);
                        var r = BlockBot.PlayRoad(s, "thornwood", 2, style, 77);
                        Assert.IsTrue(r.Over, cls + " " + label);
                        Assert.Greater(r.Fights.Sum(f => f.Runs[1] + f.Runs[2] + f.Runs[3]), 0, cls + " " + label);
                    }
        }
    }
}
