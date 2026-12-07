using System;
using System.IO;
using System.Linq;
using Drakepg.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg.Tests
{
    /// <summary>
    /// The room's quick bar (his note 6, 2026-12-07; Ui/QuickBar.cs, RoomScreen): the default keys (Dash on Space, the
    /// three slots on 1-3), Space dashing only with nothing open and staying "yes" in windows, rebinding the dash, each
    /// slot running today's action, the counts and off states, and every action keeping a key after an old saved set.
    /// </summary>
    public class QuickBarTests
    {
        [OneTimeSetUp]
        public void Load()
        {
            Db.Load(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Data/game.json")));
            Cheats.Reset();
        }

        [SetUp]
        public void Fresh()
        {
            UiKeys.Clear();
            Controls.Read("");
        }

        [TearDown]
        public void Done()
        {
            UiKeys.Clear();
            Controls.Read("");
        }

        [Test]
        public void TheDefaultKeys()
        {
            Assert.AreEqual(Key.Space, Controls.KeyOf("dash"));
            Assert.AreEqual(Key.Digit1, Controls.KeyOf("potion"));
            Assert.AreEqual(Key.Digit2, Controls.KeyOf("mana"));
            Assert.AreEqual(Key.Digit3, Controls.KeyOf("recall"));
            Assert.AreEqual(Key.E, Controls.KeyOf("talk"), "E stays talk");
            Assert.IsTrue(Controls.IsDefault);
            CollectionAssert.AreEqual(new[] { "dash", "potion", "mana", "recall" }, QuickBar.Actions);
            foreach (var id in QuickBar.Actions)
                Assert.AreEqual(Controls.Where.Room, Controls.All.First(a => a.Id == id).Where, id + " is a room action");
            Assert.AreNotEqual(Key.LeftShift, Controls.KeyOf("dash"), "Shift no longer dashes");
            Assert.IsFalse(Controls.All.Any(a => (a.Where & Controls.Where.Room) != 0 && Controls.KeyOf(a.Id) == Key.Q), "Q does nothing in a room by default");
            AllKeyed("the defaults");
        }

        [Test]
        public void SpaceDashesOnlyWithNothingOpen()
        {
            Assert.IsTrue(RoomScreen.SpaceDashes(false), "nothing open: Space dashes");
            Assert.IsFalse(RoomScreen.SpaceDashes(true), "a window, talk, card or scene: Space is theirs");
            // Moved off Space in Options: Space talks again.
            Assert.IsNotNull(Controls.Bind("dash", Key.F, false));
            Assert.IsFalse(RoomScreen.SpaceDashes(false));
        }

        [Test]
        public void SpaceStillAnswersWindows()
        {
            // A talk's Next, a card's Read, the Recall question's Not now: the main button takes Space, so the room's key
            // code (which runs after UiKeys.Handle and stops when it took the press) never sees it.
            var window = new VisualElement();
            var next = UiKeys.Confirm(new UiButton(window, 100, 100, "Next", null));
            var (fire, took) = UiKeys.Decide(window, UiKeys.All, k => k == Key.Space, 5, 1);
            Assert.AreSame(next, fire?.Button);
            Assert.IsTrue(took);
            // Not now of the Recall question: Space and Esc both answer it.
            UiKeys.Clear();
            var ask = new VisualElement();
            var notNow = new UiButton(ask, 100, 100, "Not now", null);
            RoomScreen.RecallKeys(notNow);
            Assert.AreSame(notNow, UiKeys.Decide(ask, UiKeys.All, k => k == Key.Space, 5, 1).fire?.Button);
            Assert.AreSame(notNow, UiKeys.Decide(ask, UiKeys.All, k => k == Key.Escape, 5, 1).fire?.Button);
        }

        [Test]
        public void TheDashRebindsOffSpaceAndBack_NothingElseTakesSpace()
        {
            Assert.IsNull(Controls.WhyNot(Key.Space, "dash"));
            Assert.IsNotNull(Controls.WhyNot(Key.Space, "bag"));
            Assert.IsNull(Controls.Bind("bag", Key.Space, false), "Space is no other action's");
            Assert.AreEqual(Key.I, Controls.KeyOf("bag"));
            Assert.IsNotNull(Controls.Bind("dash", Key.LeftShift, false));
            Assert.AreEqual(Key.LeftShift, Controls.KeyOf("dash"));
            Assert.IsNotNull(Controls.Bind("dash", Key.Space, false));
            Assert.AreEqual(Key.Space, Controls.KeyOf("dash"));
            // Onto a taken key: the one that had it can't take Space, so it gets the first free key instead.
            var moved = Controls.Bind("dash", Key.Digit1, false);
            Assert.IsNotNull(moved, "the dash can take the potion's 1");
            CollectionAssert.AreEqual(new[] { "Health Potion" }, moved);
            Assert.AreEqual(Key.Digit1, Controls.KeyOf("dash"));
            Assert.AreEqual(Key.Digit4, Controls.KeyOf("potion"), "the potion takes the first free key, not Space");
            AllKeyed("after the swap");
        }

        [Test]
        public void OldSavedSetsLeaveEveryActionAKey()
        {
            foreach (var text in new[]
            {
                "", "dash=LeftShift", "dash=RightShift", "dash=Q", "potion=Q", "potion=R", "dash=Q;potion=R",
                "bag=LeftShift;map=Q", "talk=LeftShift;bag=RightShift;map=Tab", "character=Digit1;bag=Digit2;map=Digit3",
                "map=Digit1;spellbook=Digit2", "talk=Space", "dash=Escape", "nonsense", "bag=Q;map=LeftShift;character=Digit3",
            })
            {
                Controls.Read(text);
                AllKeyed(text);
            }
            // A set that held his three page keys on 1-3 keeps them: the slots move on, not back to the defaults.
            Controls.Read("character=Digit1;bag=Digit2;map=Digit3");
            Assert.AreEqual(Key.Digit1, Controls.KeyOf("character"));
            Assert.AreEqual(Key.Digit3, Controls.KeyOf("map"));
            Assert.AreEqual(Key.Space, Controls.KeyOf("dash"));
            Assert.AreEqual(Key.Digit4, Controls.KeyOf("potion"));
            Assert.AreEqual(Key.Digit5, Controls.KeyOf("mana"));
            Assert.AreEqual(Key.Digit6, Controls.KeyOf("recall"));
            // A dash he moved to Left Shift himself stays there.
            Controls.Read("dash=LeftShift");
            Assert.AreEqual(Key.LeftShift, Controls.KeyOf("dash"));
        }

        /// <summary>Every action has a key it may hold, and no two actions used in the same place share one.</summary>
        static void AllKeyed(string set)
        {
            foreach (var a in Controls.All)
            {
                var k = Controls.KeyOf(a.Id);
                Assert.AreNotEqual(Key.None, k, $"{set}: {a.Id} has a key");
                Assert.IsTrue(Controls.Allowed(k, a.Id), $"{set}: {a.Id} may hold {k}");
                foreach (var b in Controls.All)
                    if (a != b && (a.Where & b.Where) != 0)
                        Assert.AreNotEqual(k, Controls.KeyOf(b.Id), $"{set}: {a.Id} and {b.Id} share {k}");
            }
        }

        [Test]
        public void EachSlotRunsItsActionByKeyAndClick_TagsFollowTheKeys()
        {
            var calls = new int[4];
            var bar = new QuickBar(null, Enumerable.Range(0, 4).Select(i => (Action)(() => calls[i]++)).ToArray(), null);
            for (int i = 0; i < 4; i++)
            {
                bar.Use(i);
                bar.Slot(i).Click();
                Assert.AreEqual(2, calls[i], $"slot {i}: its key and its click run its own action");
            }
            CollectionAssert.AreEqual(new[] { "Space", "1", "2", "3" }, Enumerable.Range(0, 4).Select(bar.TagOf).ToArray());
            Controls.Bind("dash", Key.LeftShift, false);
            Controls.Bind("recall", Key.R, false);
            bar.RefreshKeys();
            Assert.AreEqual("Shift", bar.TagOf(0), "the tag follows the key bound");
            Assert.AreEqual("R", bar.TagOf(3));
            // An off slot ignores the click, but its key still runs (the action says why: "HP is full").
            bar.SetItem(1, 0, false);
            Assert.AreEqual("x0", bar.CountOf(1));
            Assert.IsFalse(bar.Slot(1).Enabled);
            bar.Slot(1).Click();
            Assert.AreEqual(2, calls[1], "an off slot's click does nothing");
            bar.Use(1);
            Assert.AreEqual(3, calls[1]);
        }

        /// <summary>Anything open hides the bar and refuses its four actions (RoomScreen.QuickBarOff, used by Shown, the slots and the dash).</summary>
        [Test]
        public void TheBarIsOffUnderAnythingOpen()
        {
            Assert.IsFalse(RoomScreen.QuickBarOff(false, false, false, false), "nothing open: the bar works");
            Assert.IsTrue(RoomScreen.QuickBarOff(true, false, false, false), "a window, talk or first-visit scene (ModalOpen)");
            Assert.IsTrue(RoomScreen.QuickBarOff(false, true, false, false), "leaving the room");
            Assert.IsTrue(RoomScreen.QuickBarOff(false, false, true, false), "a reward card");
            Assert.IsTrue(RoomScreen.QuickBarOff(false, false, false, true), "the note box");
        }

        /// <summary>A denied dash shakes the slot around its place in the row: two presses inside one shake end at rest.</summary>
        [Test]
        public void TwoDeniedDashesEndAtRest()
        {
            var bar = new QuickBar(null, new Action[4], null);
            var slot = bar.Slot(0);
            var rest = bar.DashRest;
            Assert.AreEqual(rest, slot.style.left.value.value);
            bar.Deny();
            Anim.Tick(0.05f);
            Assert.AreNotEqual(rest, slot.style.left.value.value, "mid-shake the slot is off its place");
            bar.Deny();
            for (int i = 0; i < 20; i++) Anim.Tick(0.05f);
            Assert.AreEqual(rest, slot.style.left.value.value, 1e-4, "back at rest after both shakes");
            bar.Deny();
            for (int i = 0; i < 20; i++) Anim.Tick(0.05f);
            Assert.AreEqual(rest, slot.style.left.value.value, 1e-4);
        }

        static Player Hero()
        {
            var p = Player.CreateNew("Bar", "warrior");
            DevTools.ApplyChapterStart(p, Db.Data.ChapterStarts.First(s => s.Chapter == 2));
            p.Data.Hp = p.MaxHp;
            p.Data.Mp = p.MaxMp;
            return p;
        }

        static void Set(Player p, string id, int qty)
        {
            p.Data.Inventory.RemoveAll(e => e.ItemId == id);
            if (qty > 0) p.Data.Inventory.Add(new InventoryEntry { ItemId = id, Qty = qty });
        }

        [Test]
        public void CountsAndOffStates()
        {
            var p = Hero();
            p.Data.Inventory.RemoveAll(e => (Db.Item(e.ItemId)?.Restore?.Hp ?? 0) > 0 || (Db.Item(e.ItemId)?.Restore?.Mp ?? 0) > 0);
            Set(p, "health_potion", 5);
            Set(p, "greater_health_potion", 2);
            Set(p, "mana_potion", 3);
            Set(p, Travel.RecallScroll, 4);
            p.Data.LastTown = "brindlemoor";

            // Full HP and MP: the potions are off, counted all kinds together; the scroll works away from its town.
            var s = RoomScreen.ItemSlots(p, "thornwood_path");
            Assert.AreEqual((7, false), s[0], "full HP: off");
            Assert.AreEqual((3, false), s[1], "full MP: off");
            Assert.AreEqual((4, true), s[2]);
            // Hurt: on.
            p.Data.Hp = p.MaxHp - 30;
            p.Data.Mp = p.MaxMp - 5;
            s = RoomScreen.ItemSlots(p, "thornwood_path");
            Assert.IsTrue(s[0].on && s[1].on);
            // In its own town the scroll is off.
            Assert.IsFalse(RoomScreen.ItemSlots(p, "brindlemoor")[2].on);
            // None left: x0 and off, hurt or not.
            Set(p, "health_potion", 0);
            Set(p, "greater_health_potion", 0);
            Set(p, "mana_potion", 0);
            Set(p, Travel.RecallScroll, 0);
            s = RoomScreen.ItemSlots(p, "thornwood_path");
            Assert.AreEqual((0, false), s[0]);
            Assert.AreEqual((0, false), s[1]);
            Assert.AreEqual((0, false), s[2]);
        }

        [Test]
        public void TheManaPotionPickFollowsTheHealthOnesRule()
        {
            var p = Hero();
            p.Data.Inventory.RemoveAll(e => (Db.Item(e.ItemId)?.Restore?.Mp ?? 0) > 0);
            Assert.IsNull(RoomScreen.RoomManaPotion(p), "none in the bag");
            Set(p, "health_potion", 3);
            Assert.IsNull(RoomScreen.RoomManaPotion(p), "health potions don't count");
            Set(p, "mana_potion", 2);
            Set(p, "greater_mana_potion", 1);
            p.Data.Mp = p.MaxMp - 10;
            Assert.AreEqual("mana_potion", RoomScreen.RoomManaPotion(p), "a scratch: the weakest");
            Assert.AreEqual("health_potion", RoomScreen.RoomPotion(p), "the health pick is unchanged");
        }

        [Test]
        public void TheDashSlotShowsItsCharges()
        {
            var d = new Dash(Db.B.Dash, false);
            Assert.AreEqual((true, 0f), QuickBar.DashLook(d), "full: on, no shade");
            for (int i = 0; i < d.Max; i++)
            {
                Assert.IsTrue(d.TryStart());
                d.Tick(Db.B.Dash.Seconds + Db.B.Dash.Gap);
            }
            var (on, shade) = QuickBar.DashLook(d);
            Assert.IsFalse(on, "no charge: off");
            Assert.AreEqual(1 - (float)d.Fill, shade, 1e-4f, "the shade is what is still to come back");
            Assert.Greater(shade, 0.5f, "a charge just spent: mostly shaded");
            d.Tick(0.5);
            Assert.Less(QuickBar.DashLook(d).shade, shade, "it draws back as the charge returns");
            d.Tick(Db.B.Dash.RechargeSeconds);
            Assert.AreEqual((true, 0f), QuickBar.DashLook(d), "back");
            // Free (no monster): never shaded.
            var free = new Dash(Db.B.Dash, true);
            free.TryStart();
            Assert.AreEqual(0f, QuickBar.DashLook(free).shade);
        }
    }
}
