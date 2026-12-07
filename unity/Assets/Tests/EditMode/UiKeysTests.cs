using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Drakepg.Tests
{
    /// <summary>
    /// A window's keys (Ui/UiKeys.cs): the main button on E / Space / Enter, Cancel on Esc; only the window on top
    /// listens; a press on the frame the button was made (the press that opened the window) or before its wait does
    /// nothing but is still taken, so it can't start anything else; a talk's main button; a row moved by the arrows.
    /// </summary>
    public class UiKeysTests
    {
        [SetUp]
        public void Fresh()
        {
            UiKeys.Clear();
            Controls.Read("");
        }

        [TearDown]
        public void Done() => UiKeys.Clear();

        static UiButton Button(VisualElement parent, string text, System.Action run) => new UiButton(parent, 100, 100, text, run);

        static System.Func<Key, bool> Down(params Key[] keys) => k => keys.Contains(k);

        [Test]
        public void TheMainButtonAnswersToEAndSpaceAndEnter_EscToCancel()
        {
            var window = new VisualElement();
            var fight = UiKeys.Confirm(Button(window, "Fight", null));
            var notYet = UiKeys.Cancel(Button(window, "Not yet", null));
            foreach (var k in new[] { Key.E, Key.Space, Key.Enter, Key.NumpadEnter })
                Assert.AreSame(fight, UiKeys.Decide(window, UiKeys.All, Down(k), 5, 1).fire?.Button, k.ToString());
            Assert.AreSame(notYet, UiKeys.Decide(window, UiKeys.All, Down(Key.Escape), 5, 1).fire?.Button);
            Assert.AreEqual("E", fight.KeyTagText, "the key is drawn on the button");
            Assert.AreEqual("Esc", notYet.KeyTagText);
            var (none, took) = UiKeys.Decide(window, UiKeys.All, Down(Key.X), 5, 1);
            Assert.IsNull(none);
            Assert.IsFalse(took, "a key no button has is left to the screen");
        }

        [Test]
        public void ThePressThatOpenedTheWindowDoesNothingButIsTaken()
        {
            var window = new VisualElement();
            UiKeys.Confirm(Button(window, "Browse wares", null));
            // Made on frame 0 (edit mode): E on frame 0 is the press that opened the talk.
            var (fire, took) = UiKeys.Decide(window, UiKeys.All, Down(Key.E), 0, 1);
            Assert.IsNull(fire, "not pressed by the press that opened it");
            Assert.IsTrue(took, "and not passed on (no second talk)");
            Assert.IsNotNull(UiKeys.Decide(window, UiKeys.All, Down(Key.E), 1, 1).fire, "the next press works");
        }

        [Test]
        public void ACardWaitsBeforeItsKeyWorks()
        {
            var window = new VisualElement();
            UiKeys.Confirm(Button(window, "Read", null), 0.25f);
            var (early, took) = UiKeys.Decide(window, UiKeys.All, Down(Key.Space), 3, 0.2f);
            Assert.IsNull(early);
            Assert.IsTrue(took);
            Assert.IsNotNull(UiKeys.Decide(window, UiKeys.All, Down(Key.Space), 3, 0.26f).fire);
        }

        [Test]
        public void OnlyTheWindowOnTopListens()
        {
            var screen = new VisualElement();
            var shop = new VisualElement();
            var ask = new VisualElement();
            screen.Add(shop);
            screen.Add(ask);
            var buy = UiKeys.Confirm(Button(shop, "Buy", null));
            var sell = UiKeys.Confirm(Button(ask, "Sell", null));
            Assert.AreSame(sell, UiKeys.Decide(ask, UiKeys.All, Down(Key.E), 5, 1).fire.Button);
            Assert.AreSame(buy, UiKeys.Decide(shop, UiKeys.All, Down(Key.E), 5, 1).fire.Button);
            // A page redrawn: its old buttons are off the window, so they never answer again.
            buy.RemoveFromHierarchy();
            Assert.IsNull(UiKeys.Decide(shop, UiKeys.All, Down(Key.E), 5, 1).fire);
        }

        [Test]
        public void AButtonThatIsOffTakesTheKeyAndDoesNothing()
        {
            var window = new VisualElement();
            UiKeys.Confirm(Button(window, "Take a perk", null).SetEnabled(false));
            var (fire, took) = UiKeys.Decide(window, UiKeys.All, Down(Key.Enter), 5, 1);
            Assert.IsNull(fire);
            Assert.IsTrue(took);
        }

        [Test]
        public void AFixedKeyIsLeftOffWhenTheWindowUsesItAlready()
        {
            var window = new VisualElement();
            Controls.Read("bag=Q");
            var quit = UiKeys.Fixed(Button(window, "Save and quit", null), Key.Q, live: new[] { "character", "bag", "spellbook", "map" });
            Assert.IsNull(quit.KeyTagText, "Q is the bag's key now: no tag");
            Assert.IsNull(UiKeys.Decide(window, UiKeys.All, Down(Key.Q), 5, 1).fire, "and no key");
            Controls.Read("");
            var quit2 = UiKeys.Fixed(Button(window, "Save and quit", null), Key.Q, live: new[] { "character", "bag", "spellbook", "map" });
            Assert.AreEqual("Q", quit2.KeyTagText);
            Assert.AreSame(quit2, UiKeys.Decide(window, UiKeys.All, Down(Key.Q), 5, 1).fire.Button);
            // A confirm key is never given away as a fixed letter.
            Assert.IsNull(UiKeys.Fixed(Button(window, "New character", null), Key.E).KeyTagText);
        }

        [Test]
        public void ATalksMainButton()
        {
            // An earlier page: Next.
            Assert.AreEqual(0, Dialogue.MainButton(new[] { true }, false));
            // Shopkeeper: Browse wares, Goodbye.
            Assert.AreEqual(0, Dialogue.MainButton(new[] { true, true }, true));
            // Innkeeper already rested: Rest is off, so Goodbye.
            Assert.AreEqual(1, Dialogue.MainButton(new[] { false, true }, true));
            // A plain talk: Goodbye.
            Assert.AreEqual(0, Dialogue.MainButton(new[] { true }, true));
        }

        [Test]
        public void ARowMovesWithTheArrowsPastButtonsThatAreOff()
        {
            var screen = new VisualElement();
            var newGame = Button(screen, "New Game", null);
            var cont = Button(screen, "Continue", null).SetEnabled(false);
            var options = Button(screen, "Options", null);
            var row = UiKeys.MakeRow(new List<UiButton> { newGame, cont, options }, 1);
            Assert.AreEqual(0, row.Picked, "Continue is off: the pick starts on the first that can be pressed");
            Assert.IsTrue(newGame.Picked);
            Assert.AreEqual("E", newGame.KeyTagText);
            Assert.AreEqual((0, false), UiKeys.DecideRow(screen, row, Down(Key.Enter), 0), "the row's first frame: taken, not pressed");
            Assert.AreEqual((2, false), UiKeys.DecideRow(screen, row, Down(Key.DownArrow), 1));
            row.Pick(2);
            Assert.IsNull(newGame.KeyTagText, "the key's tag moves with the pick");
            Assert.AreEqual((2, false), UiKeys.DecideRow(screen, row, Down(Key.S), 1), "an end stays put; S walks down too");
            Assert.AreEqual((0, false), UiKeys.DecideRow(screen, row, Down(Key.W), 1));
            Assert.AreEqual((2, true), UiKeys.DecideRow(screen, row, Down(Key.Space), 1));
            Assert.IsNull(UiKeys.DecideRow(new VisualElement(), row, Down(Key.Space), 1), "a window over the row: it hears nothing");
        }

        [Test]
        public void TheCoachsTownsArePickedByNumberAndRiddenByTheMainKey()
        {
            var window = new VisualElement();
            var near = Button(window, "Ride", null);
            var shut = Button(window, "Ride", null).SetEnabled(false);
            var far = Button(window, "Ride", null);
            var row = UiKeys.MakeRow(new List<UiButton> { near, shut, far }, 0, across: true, digits: true);
            Assert.AreEqual(0, row.Picked);
            Assert.AreEqual("3", far.KeyTagText, "each town's number is drawn on its Ride");
            Assert.IsNull(shut.KeyTagText, "not on a town that can't be ridden to");
            Assert.AreEqual((2, false), UiKeys.DecideRow(window, row, Down(Key.Digit3), 1), "a number only picks: nothing is paid");
            Assert.AreEqual((0, false), UiKeys.DecideRow(window, row, Down(Key.Digit2), 1), "a shut town can't be picked");
            Assert.AreEqual((2, false), UiKeys.DecideRow(window, row, Down(Key.RightArrow), 1));
            Assert.AreEqual((0, true), UiKeys.DecideRow(window, row, Down(Key.E), 1));
        }

        [Test]
        public void TextStaysClearOfTheKeyTagsBelowIt()
        {
            // A talk: buttons' top at 220, the tag 9 above it at 211; text must end 14 above that.
            Assert.AreEqual(0, UiModal.PushFor(108, 220), "a one-line talk keeps its card");
            Assert.AreEqual(0, UiModal.PushFor(197, 220), "text ending exactly 14 above the tag: nothing moves");
            Assert.AreEqual(20, UiModal.PushFor(217, 220), "the four-line quest talk: the buttons go down 20");
            // Asked again with the buttons already moved: nothing more (sizing twice does not grow twice).
            Assert.AreEqual(0, UiModal.PushFor(217, 240));
            var p = UiModal.PushFor(217, 220);
            Assert.AreEqual(UiModal.TextGap, 220 + p - UiButton.TagRise - 217, 0.001f, "moved: the tag's top is a clear gap under the text");
        }

        [Test]
        public void TheClassPageBeginsOnTheMainKeyAndGoesBackOnEsc()
        {
            var page = new VisualElement();
            var begin = Button(page, "Begin Adventure", null);
            var back = Button(page, "Back", null);
            CreateScreen.ClassStepKeys(begin, back);
            foreach (var k in new[] { Key.E, Key.Space, Key.Enter })
                Assert.AreSame(begin, UiKeys.Decide(page, UiKeys.All, Down(k), 5, 1).fire?.Button, k.ToString());
            Assert.AreSame(back, UiKeys.Decide(page, UiKeys.All, Down(Key.Escape), 5, 1).fire?.Button);
            Assert.AreEqual("E", begin.KeyTagText, "the key is drawn on Begin Adventure");
            Assert.AreEqual("Esc", back.KeyTagText);
            Assert.IsFalse(UiKeys.Decide(page, UiKeys.All, Down(Key.Digit2), 5, 1).took, "the class keys 1-3 stay the page's own");
        }

        [Test]
        public void AKeyPressGoesTheMousesWay()
        {
            var window = new VisualElement();
            var runs = 0;
            var b = UiKeys.Confirm(Button(window, "Rest", () => runs++));
            UiKeys.Decide(window, UiKeys.All, Down(Key.E), 5, 1).fire.Button.Press();
            Assert.AreEqual(1, runs);
            b.SetEnabled(false);
            b.Press();
            Assert.AreEqual(1, runs, "a button that is off does nothing, by key as by mouse");
        }
    }
}
