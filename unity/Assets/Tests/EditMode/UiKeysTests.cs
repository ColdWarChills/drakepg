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
        public void TheBoardsNumberTakesThatNotice_HandInKeepsE()
        {
            var board = new VisualElement();
            var handIn = UiKeys.Confirm(Button(board, "Hand in", null));
            var takes = new List<UiButton> { Button(board, "Take", null), Button(board, "Take", null), Button(board, "Take", null) };
            GuildPanel.TakeKeys(takes);
            Assert.AreEqual("1", takes[0].KeyTagText, "each notice's number is drawn on its Take");
            Assert.AreEqual("3", takes[2].KeyTagText);
            Assert.AreSame(takes[1], UiKeys.Decide(board, UiKeys.All, Down(Key.Digit2), 5, 1).fire?.Button, "2 takes the second notice");
            Assert.AreSame(takes[2], UiKeys.Decide(board, UiKeys.All, Down(Key.Digit3), 5, 1).fire?.Button);
            Assert.AreSame(handIn, UiKeys.Decide(board, UiKeys.All, Down(Key.E), 5, 1).fire?.Button, "E stays Hand in");
            Assert.IsNull(UiKeys.Decide(new VisualElement(), UiKeys.All, Down(Key.Digit1), 5, 1).fire, "a window over the board: its numbers do nothing");
            // Three hunts taken: every Take is off and gets no number.
            UiKeys.Clear();
            var full = new List<UiButton> { Button(board, "Take", null).SetEnabled(false) };
            GuildPanel.TakeKeys(full);
            Assert.IsNull(full[0].KeyTagText);
            Assert.IsFalse(UiKeys.Decide(board, UiKeys.All, Down(Key.Digit1), 5, 1).took);
        }

        [Test]
        public void TheArrowsMoveThePickOverTheFilledCells()
        {
            // 8 filled cells, 6 across: row 0 = 0..5, row 1 = 6, 7.
            Assert.AreEqual(0, UiKeys.GridStep(-1, 8, 6, 1, 0), "nothing picked: the first arrow picks the first cell");
            Assert.AreEqual(0, UiKeys.GridStep(-1, 8, 6, 0, -1));
            Assert.AreEqual(4, UiKeys.GridStep(3, 8, 6, 1, 0));
            Assert.AreEqual(2, UiKeys.GridStep(3, 8, 6, -1, 0));
            Assert.AreEqual(0, UiKeys.GridStep(0, 8, 6, -1, 0), "the first cell stays put");
            Assert.AreEqual(7, UiKeys.GridStep(7, 8, 6, 1, 0), "no step onto an empty cell");
            Assert.AreEqual(7, UiKeys.GridStep(1, 8, 6, 0, 1), "down onto a part-filled row: its last filled cell");
            Assert.AreEqual(6, UiKeys.GridStep(0, 8, 6, 0, 1));
            Assert.AreEqual(1, UiKeys.GridStep(7, 8, 6, 0, -1));
            Assert.AreEqual(7, UiKeys.GridStep(7, 8, 6, 0, 1), "no row below: stays");
            Assert.AreEqual(3, UiKeys.GridStep(3, 4, 6, 0, 1), "one row only: down stays");
            Assert.AreEqual(-1, UiKeys.GridStep(-1, 0, 6, 1, 0), "an empty grid picks nothing");
            // Past a page (30 cells) the pick carries on to the next page.
            Assert.AreEqual(30, UiKeys.GridStep(29, 35, 6, 1, 0));
            Assert.AreEqual(31, UiKeys.GridStep(25, 35, 6, 0, 1));
        }

        [Test]
        public void TheGridListensOnlyOnTopAndTabStepsTheTabs()
        {
            var screen = new VisualElement();
            var bag = new VisualElement();
            var ask = new VisualElement();
            screen.Add(bag);
            screen.Add(ask);
            var picked = -1;
            var grid = UiKeys.MakeGrid(bag, 6, () => 8, () => picked, i => picked = i, d => { });
            Assert.AreEqual((0, 0), UiKeys.DecideGrid(bag, grid, Down(Key.RightArrow), false, 1), "the first arrow picks the first cell");
            Assert.AreEqual((-1, 0), UiKeys.DecideGrid(bag, grid, Down(Key.RightArrow), false, 0), "the press that opened it: taken, nothing moves");
            picked = 1;
            Assert.AreEqual((7, 0), UiKeys.DecideGrid(bag, grid, Down(Key.S), false, 1), "S walks down too");
            Assert.AreEqual((1, 1), UiKeys.DecideGrid(bag, grid, Down(Key.Tab), false, 1));
            Assert.AreEqual((1, -1), UiKeys.DecideGrid(bag, grid, Down(Key.Tab), true, 1), "Shift+Tab back");
            Assert.IsNull(UiKeys.DecideGrid(ask, grid, Down(Key.DownArrow), false, 1), "the sell question on top: the bag hears nothing");
            Assert.IsNull(UiKeys.DecideGrid(bag, grid, Down(Key.E), false, 1), "E is left to the card's button");
            // Tab given to the bag in Options: in the bag it closes the bag, so it steps no tabs there.
            Controls.Read("bag=Tab");
            Assert.IsFalse(UiKeys.TabFree("bag"));
            var noTab = UiKeys.MakeGrid(bag, 6, () => 8, () => picked, i => picked = i, d => { }, "bag");
            Assert.IsNull(UiKeys.DecideGrid(bag, noTab, Down(Key.Tab), false, 1));
            Controls.Read("");
            Assert.IsTrue(UiKeys.TabFree("bag"));
        }

        [Test]
        public void TheCardsMainButtonIsTheFirstButLockAndOnlyForThePickedCell()
        {
            Assert.AreEqual(0, InventoryPanel.CardKey(new[] { "Equip", "Off hand", "As spare", "Lock" }, true, false));
            Assert.AreEqual(0, InventoryPanel.CardKey(new[] { "Read" }, true, false));
            Assert.AreEqual(0, InventoryPanel.CardKey(new[] { "Buy 15 g" }, true, false));
            Assert.AreEqual(-1, InventoryPanel.CardKey(new[] { "Lock" }, true, false), "the Rework tab's card: Lock is no main button");
            Assert.AreEqual(-1, InventoryPanel.CardKey(new[] { "Equip", "Lock" }, false, false), "a hovered cell or a worn piece: no key");
            Assert.AreEqual(-1, InventoryPanel.CardKey(new[] { "Sell", "Lock" }, true, true), "a sale that always asks stays the mouse's");
        }

        [Test]
        public void TheMenuPagesQuitStaysOffTheQuickBarsKeys()
        {
            // The defaults: the potion is on 1, Quit has Q.
            Controls.Read("");
            var page = new VisualElement();
            var options = Button(page, "Options", null);
            var quit = Button(page, "Save and quit to title", null);
            HubPanel.MenuKeys(Button(page, "Save", null), options, quit);
            Assert.AreEqual("Q", quit.KeyTagText);
            Assert.AreSame(quit, UiKeys.Decide(page, UiKeys.All, Down(Key.Q), 5, 1).fire?.Button);
            Assert.AreEqual("O", options.KeyTagText, "Options keeps O");
            // A quick bar slot moved onto Q in Options: Quit has no key and no tag (Esc then Q out of a room's habit).
            foreach (var slot in new[] { "potion", "mana", "recall", "dash" })
            {
                UiKeys.Clear();
                Controls.Read(slot + "=Q");
                var page2 = new VisualElement();
                var quit2 = Button(page2, "Save and quit to title", null);
                HubPanel.MenuKeys(Button(page2, "Save", null), Button(page2, "Options", null), quit2);
                Assert.IsNull(quit2.KeyTagText, slot + " on Q: Quit has no key");
                Assert.IsFalse(UiKeys.Decide(page2, UiKeys.All, Down(Key.Q), 5, 1).took, slot + " on Q: Q does nothing on the Menu page");
            }
            Controls.Read("");
        }

        [Test]
        public void AnArrowStartsOnThePageShown()
        {
            var bag = new VisualElement();
            var picked = -1;
            var page = 1;
            var grid = UiKeys.MakeGrid(bag, 6, () => 40, () => picked, i => picked = i, d => { });
            grid.PageStart = () => page * 30;
            grid.PageSize = 30;
            Assert.AreEqual((30, 0), UiKeys.DecideGrid(bag, grid, Down(Key.RightArrow), false, 1), "page 2, nothing picked: the first arrow picks cell 30");
            picked = 3;
            Assert.AreEqual((30, 0), UiKeys.DecideGrid(bag, grid, Down(Key.DownArrow), false, 1), "the pick on page 1, page 2 shown: starts on page 2");
            picked = 33;
            Assert.AreEqual((34, 0), UiKeys.DecideGrid(bag, grid, Down(Key.RightArrow), false, 1), "a pick on the page shown steps as before");
            page = 0;
            picked = 29;
            Assert.AreEqual((30, 0), UiKeys.DecideGrid(bag, grid, Down(Key.RightArrow), false, 1), "stepping off the page's end still carries on to the next");
            picked = -1;
            Assert.AreEqual((0, 0), UiKeys.DecideGrid(bag, grid, Down(Key.RightArrow), false, 1), "page 1, nothing picked: cell 0");
        }

        [Test]
        public void TheRecallQuestionsNotNowAnswersTheKeys_ReadItIsTheMouses()
        {
            var window = new VisualElement();
            var read = Button(window, "Read it", null);
            var notNow = Button(window, "Not now", null);
            RoomScreen.RecallKeys(notNow);
            foreach (var k in new[] { Key.E, Key.Space, Key.Enter, Key.Escape })
                Assert.AreSame(notNow, UiKeys.Decide(window, UiKeys.All, Down(k), 5, 1).fire?.Button, k.ToString());
            Assert.AreEqual("E", notNow.KeyTagText, "the key is drawn on Not now");
            Assert.IsNull(read.KeyTagText, "Read it spends a scroll: no key");
            Assert.IsFalse(UiKeys.All.Any(b => b.Button == read));
        }

        [Test]
        public void ANoPotionsFloorsItemRowsSaySo()
        {
            var (sub, hover) = BattleScreen.ItemRowText("Health Potion", "Heals.", 3, false, true);
            Assert.AreEqual("No potions on this floor", sub);
            Assert.AreEqual("Health Potion: No potions on this floor.", hover);
            StringAssert.DoesNotContain("Ends", sub + hover);
            // Any other fight: what it holds and gives, no turn word (every item keeps the turn).
            Assert.AreEqual(("x3", "Health Potion: Heals."), BattleScreen.ItemRowText("Health Potion", "Heals.", 3, false, false));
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
