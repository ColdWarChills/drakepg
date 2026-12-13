using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg.Tests
{
    /// <summary>
    /// His second playtest's small fixes (2026-12-07): a button's area that feels the mouse stays where it rests (note 9),
    /// a heal's line is the heal the rule gives (note 11), the level-up page's numbers are the rules' (note 3).
    /// </summary>
    public class Notes2Tests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        static Player Hero(string cls, int chapter)
        {
            var p = Player.CreateNew("Notes", cls);
            if (chapter > 1) DevTools.ApplyChapterStart(p, Db.Data.ChapterStarts.First(s => s.Chapter == chapter));
            return p;
        }

        // --- Note 9: the area that feels the mouse ---

        /// <summary>An element's transform as UI Toolkit builds it: T(layout + translate + origin) R S T(-origin).</summary>
        static Matrix4x4 Local(Vector2 pos, Vector2 size, Vector2 translate, float rotate, float scale)
        {
            var o = size / 2;
            return Matrix4x4.TRS(new Vector3(pos.x + translate.x + o.x, pos.y + translate.y + o.y, 0), Quaternion.Euler(0, 0, rotate), new Vector3(scale, scale, 1))
                * Matrix4x4.Translate(new Vector3(-o.x, -o.y, 0));
        }

        static Vector2 Translate(VisualElement e) => new Vector2(e.style.translate.value.x.value, e.style.translate.value.y.value);
        static float Scale(VisualElement e) => e.style.scale.keyword == StyleKeyword.Undefined ? e.style.scale.value.value.x : 1;
        static float Rotate(VisualElement e) => e.style.rotate.keyword == StyleKeyword.Undefined ? e.style.rotate.value.angle.ToDegrees() : 0;

        /// <summary>Whether `p` (in the parent's px) is inside the area `m` maps the w x h box to.</summary>
        static bool Inside(Matrix4x4 m, Vector2 size, Vector2 p)
        {
            var local = m.inverse.MultiplyPoint3x4(new Vector3(p.x, p.y, 0));
            return local.x >= 0 && local.y >= 0 && local.x < size.x && local.y < size.y;
        }

        static void SetState(VisualElement button, bool hover, bool down)
        {
            var t = button.GetType();
            t.GetField("hover", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(button, hover);
            t.GetField("down", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(button, down);
            t.GetMethod("Paint", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(button, null);
        }

        /// <summary>
        /// A mouse resting just inside each of a button's four edges, frame after frame: UI Toolkit picks by the moved shapes,
        /// so the button is under the mouse when the mouse is in its own (moved) box or in its still child's. Hovered once,
        /// it must stay hovered (it flipped every frame or two at the bottom edge before, his note 9), and the still child must
        /// cover exactly the resting box in every state (lifted, pressed and shrunk, turned).
        /// </summary>
        [Test]
        public void TheMouseAreaStaysWhereTheButtonRests()
        {
            var size = new Vector2(220, 60);
            var pos = new Vector2(320, 220);
            var buttons = new (VisualElement button, float rest)[]
            {
                (new UiButton(null, pos.x + size.x / 2, pos.y + size.y / 2, "Close", () => { }, size.x, size.y), 0),
                (new FeltButton(null, pos.x + size.x / 2, pos.y + size.y / 2, "Mend", () => { }, size.x, size.y, rotate: 3), 3),
            };
            foreach (var (button, rest) in buttons)
            {
                var still = button.Q<StillHit>();
                Assert.IsNotNull(still, button.GetType().Name + " has its still area");
                var resting = Local(pos, size, Vector2.zero, rest, 1);
                foreach (var (hover, down) in new[] { (true, false), (true, true), (false, true), (false, false) })
                {
                    SetState(button, hover, down);
                    var owner = Local(pos, size, Translate(button), Rotate(button), Scale(button));
                    var child = owner * Local(Vector2.zero, size, Translate(still), Rotate(still), Scale(still));
                    foreach (var corner in new[] { Vector2.zero, new Vector2(size.x, 0), size, new Vector2(0, size.y) })
                    {
                        Vector2 a = child.MultiplyPoint3x4(corner), b = resting.MultiplyPoint3x4(corner);
                        Assert.Less((a - b).magnitude, 0.01f, $"{button.GetType().Name} hover={hover} down={down}: corner {corner} at {a}, resting {b}");
                    }
                }

                // The four edges, a pixel in, in the resting box's own frame.
                var edges = new[] { new Vector2(size.x / 2, 1), new Vector2(size.x / 2, size.y - 1), new Vector2(1, size.y / 2), new Vector2(size.x - 1, size.y / 2) };
                foreach (var e in edges)
                {
                    var p = (Vector2)resting.MultiplyPoint3x4(e);
                    // Picked as UI Toolkit picks: the owner only while its own picking is on (`ownerPicks` forces the old way).
                    bool Under(bool hovered, bool withStill, bool ownerPicks = false)
                    {
                        SetState(button, hovered, false);
                        var owner = Local(pos, size, Translate(button), Rotate(button), Scale(button));
                        var child = owner * Local(Vector2.zero, size, Translate(still), Rotate(still), Scale(still));
                        var picks = ownerPicks || button.pickingMode == PickingMode.Position;
                        return picks && Inside(owner, size, p) || (withStill && Inside(child, size, p));
                    }
                    var states = new List<bool>();
                    var h = false;
                    for (int frame = 0; frame < 12; frame++) states.Add(h = Under(h, true));
                    Assert.IsTrue(states.All(s => s), $"{button.GetType().Name} at edge {e}: {string.Join("", states.Select(s => s ? "H" : "."))}");
                    // Without the still area the bottom edge flips (what he saw): the test would catch it coming back.
                    if (e.y > size.y - 2)
                    {
                        var old = new List<bool>();
                        h = false;
                        for (int frame = 0; frame < 6; frame++) old.Add(h = Under(h, false, true));
                        Assert.IsTrue(old.Contains(true) && old.Contains(false), $"{button.GetType().Name}: the old area flips at the bottom edge");
                    }
                }
                SetState(button, false, false);
            }
        }

        /// <summary>
        /// The lip above a hovered button's resting top edge (2-3 px it lifts into): the mouse there is not on the button.
        /// Picked at its lifted place, the button kept the hover there, and a press moved it down from under the mouse and
        /// lost the click. Only the still child feels the mouse, also after a tooltip (Tooltip.Attach turns picking on) and
        /// in every state.
        /// </summary>
        [Test]
        public void OnlyTheStillAreaFeelsTheMouse_TheLipAboveIsNotTheButton()
        {
            var size = new Vector2(220, 60);
            var pos = new Vector2(320, 220);
            var buttons = new VisualElement[]
            {
                new UiButton(null, pos.x + size.x / 2, pos.y + size.y / 2, "Close", () => { }, size.x, size.y),
                new FeltButton(null, pos.x + size.x / 2, pos.y + size.y / 2, "Mend", () => { }, size.x, size.y),
            };
            foreach (var button in buttons)
            {
                var name = button.GetType().Name;
                var still = button.Q<StillHit>();
                Tooltip.Attach(button, "Tip", "A line.");
                // The lip: 1 px above the resting top, in the middle.
                var lip = new Vector2(pos.x + size.x / 2, pos.y - 1);
                foreach (var (hover, down) in new[] { (false, false), (true, false), (true, true), (false, true) })
                {
                    SetState(button, hover, down);
                    Assert.AreEqual(PickingMode.Ignore, button.pickingMode, $"{name} hover={hover} down={down}: the button itself is not picked");
                    Assert.AreEqual(PickingMode.Position, still.pickingMode, $"{name}: its still area is");
                    var owner = Local(pos, size, Translate(button), Rotate(button), Scale(button));
                    var child = owner * Local(Vector2.zero, size, Translate(still), Rotate(still), Scale(still));
                    Assert.IsFalse(Inside(child, size, lip), $"{name} hover={hover} down={down}: the lip is outside the still area");
                    // What it was: hovered and lifted, the button's own box covered the lip.
                    if (hover && !down) Assert.IsTrue(Inside(owner, size, lip), $"{name}: lifted, its own box reaches the lip (the old fault)");
                }
                SetState(button, false, false);
            }
        }

        // --- Note 11: a heal says its heal ---

        [Test]
        public void TheHealLineIsTheHealTheRuleGives()
        {
            foreach (var hp in new[] { 1.0, 0.8, 1.0 / 0 })
            {
                var p = Hero("mage", 2);
                p.Data.Loadout = new List<string> { "mend" };
                var b = new Battle(p, Db.Monster("mossling"), new Mulberry32(5));
                p.Data.Hp = double.IsInfinity(hp) ? p.MaxHp : hp >= 1 ? 1 : Math.Round(p.MaxHp * hp);
                p.Data.Mp = p.MaxMp;
                var shown = BattleScreen.HealNow(b, Db.Skill("mend"));
                var word = BattleScreen.RestoreWord(shown, null);
                if (double.IsInfinity(hp))
                {
                    Assert.AreEqual("HP full", word);
                    continue;
                }
                var heal = b.UseSkill("mend").First(e => e.Kind == "heal");
                Assert.AreEqual(heal.Hp, shown, "the line's number is the heal");
                Assert.AreEqual($"+{JsMath.Str(heal.Hp)} HP", word);
            }
        }

        [Test]
        public void APotionRowSaysWhatItGives()
        {
            var p = Hero("warrior", 2);
            var potion = Db.Item("health_potion");
            p.AddItem("health_potion", 2);
            var b = new Battle(p, Db.Monster("mossling"), new Mulberry32(9));
            p.Data.Hp = p.MaxHp - 7;
            var (hp, mp) = BattleScreen.RestoreNow(p, potion);
            var drunk = b.UseItem("health_potion").First(e => e.Kind == "heal");
            Assert.AreEqual(drunk.Hp, hp, "capped as the potion heals");
            Assert.IsNull(mp);
            Assert.AreEqual("x2 · +7 HP", BattleScreen.ItemRowText(potion.Name, potion.Description, 2, false, false, hp, mp).sub);
            // At full HP it would give none.
            Assert.AreEqual("HP full", BattleScreen.RestoreWord(BattleScreen.RestoreNow(p, potion).hp, null));
        }

        // --- Note 3: the level-up page's numbers ---

        static Dictionary<string, double> BaseOf(Player p) => Stat.Keys.ToDictionary(k => k, k => p.Data.BaseStats[k]);

        [Test]
        public void TheLevelPageNumbersAreTheRules()
        {
            foreach (var cls in Db.Data.Classes.Select(c => c.Id))
            {
                var p = Hero(cls, 2);
                p.Data.StatPoints = 8;
                var before = HeroBefore.Of(p);
                var start = LevelUpPage.Numbers(p);
                var range = p.AttackRange;
                Assert.AreEqual($"{JsMath.Str(range[0])}–{JsMath.Str(range[1])}", start["attack"]);
                Assert.AreEqual(LevelUpPage.Pct(p.CritChance), start["crit"]);
                Assert.AreEqual(JsMath.Str(p.MaxHp), start["hp"]);
                Assert.AreEqual(JsMath.Str(p.MaxMp), start["mp"]);
                foreach (var stat in Stat.Keys)
                {
                    var baseStats = BaseOf(p);
                    var (hp, mp) = (p.Data.Hp, p.Data.Mp);
                    var hovered = LevelUpPage.NumbersWithPoint(p, stat);
                    CollectionAssert.AreEqual(baseStats, BaseOf(p), "the hover leaves the hero as he was");
                    Assert.AreEqual((hp, mp), (p.Data.Hp, p.Data.Mp));
                    var critBefore = p.CritChance;
                    var maxHp = p.MaxHp;
                    var maxMp = p.MaxMp;
                    Assert.IsTrue(p.SpendStatPoint(stat));
                    CollectionAssert.AreEqual(hovered, LevelUpPage.Numbers(p), $"{cls} {stat}: the hover shows what placing the point gives");
                    // The words under the button: each number is what the point gave.
                    var words = LevelUpPage.PointWords(p, stat) ?? "";
                    if (stat == Stat.Dex)
                    {
                        StringAssert.Contains($"+{LevelUpPage.Pct(p.CritChance - critBefore)} crit", words);
                        StringAssert.Contains($"+{LevelUpPage.Pct(Db.B.HitPerDex)} hit", words);
                        StringAssert.Contains($"+{LevelUpPage.Pct(Db.B.HitPerDex)} dodge", words);
                        Assert.AreEqual("+0.5% crit", $"+{LevelUpPage.Pct(Db.B.CritPerDex)} crit", "BALANCE.critPerDex as written");
                    }
                    if (stat == Stat.End) StringAssert.Contains($"+{JsMath.Str(p.MaxHp - maxHp)} max HP", words);
                    if (stat == Stat.Int) StringAssert.Contains($"+{JsMath.Str(p.MaxMp - maxMp)} max MP", words);
                    Assert.IsTrue(p.RefundStatPoint(stat));
                }
                // After points placed, the page's "from" is the hero before the card.
                p.SpendStatPoint(Stat.Dex);
                p.SpendStatPoint(p.ClassDef.MainStat);
                CollectionAssert.AreEqual(start, LevelUpPage.StartNumbers(p, before), cls + ": the numbers before the card");
            }
        }

        /// <summary>Hit and dodge per DEX point: BALANCE.hitPerDex (the battle's hit roll, both ways), still 1% a point.</summary>
        [Test]
        public void HitPerDexIsTheHitRollsStep()
        {
            Assert.AreEqual(0.01, Db.B.HitPerDex);
        }
    }
}
