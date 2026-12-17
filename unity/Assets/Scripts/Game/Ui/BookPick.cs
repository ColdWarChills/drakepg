using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>One earned book, optionally equipped straight away. Its prize key stays until the choice saves.</summary>
    public static class BookPick
    {
        /// <summary>
        /// Where a fight's end is handled: a pick when one is due (a won block fight against an Elite, or a story boss's
        /// first defeat: `firstDefeat`), then `next`; else `next` at once. The pick is owed and saved before it shows.
        /// </summary>
        public static void After(Player hero, MonsterDef monster, string roomId, bool blocks, bool firstDefeat, Action next)
        {
            if (!blocks || !BlockBooks.PickDue(monster, roomId, firstDefeat))
            {
                next();
                return;
            }
            var key = BlockBooks.Owe(hero, BlockBooks.PickGold(monster));
            Saves.Save(hero);
            Offer(hero, key, next);
        }

        /// <summary>
        /// An owed pick (its Prizes key, BlockBooks.Owe): up to three books, or, with none left in the pool, its gold at
        /// once; settled (the key gone) and saved when a book is kept or the gold given, then `next`.
        /// </summary>
        public static void Offer(Player hero, string key, Action next)
        {
            var books = BlockBooks.Roll(hero, Dice.Rng);
            if (books.Count == 0)
            {
                var gold = BlockBooks.GiveGold(hero, BlockBooks.OwedGold(key));
                BlockBooks.Paid(hero, key);
                Saves.Save(hero);
                Ui.Toast($"You have every book: +{PanelKit.Num(gold)} gold.", Felt.Gold);
                next();
                return;
            }
            Open(hero, books, key, next);
        }

        /// <summary>Show all offers face up. Looking at a book never spends the reward.</summary>
        public static UiModal Open(Player hero, List<BlockMove> books, string key, Action next)
        {
            const float w = 980, h = 618;
            var modal = new UiModal(w,h,"Choose a book",null,closeButton:false,log:"book pick");
            var c = modal.Content;
            bool kept = false;
            void Keep(BlockMove book, int slot)
            {
                if (kept || modal.Closed) return;
                if (!BlockChoicePanel.SaveChange(hero,()=>BlockBooks.Learn(hero,key,book.Id,slot))) return;
                kept = true;
                Sfx.Play("levelup");
                Ui.Toast(slot == 0 ? $"Learned {book.Name}. Equip it in Spellbooks ({Controls.Label("spellbook")})." :
                    $"Learned and equipped {book.Name}.",Felt.Gold);
                modal.Close(next);
            }

            void Place(BlockMove book)
            {
                modal.Clear();
                modal.OnEscape = () => { Compare(); return true; };
                bool spell = book.Pattern == null;
                var build = BlockMain.Build(hero);
                var strip = Ui.Rect(c,42,66,w-84,176,Design.Hex(0x22463e),10);
                strip.AddToClassList(FeltPass.Keep);
                SpellArt.Volume(strip,36,10,153,book,spell ? 1 : 0);
                Fonts.Title(Ui.Text(strip,186,18,book.Name,35,Felt.Cream,true));
                Fonts.Bold(Ui.Text(strip,187,68,book.Job,19,Design.Hex(0xffda84),true));
                Ui.Text(strip,187,107,book.Guide,19,Felt.Cream,false,0,0,650);
                Fonts.Title(Ui.Text(c,w/2,275,spell ? "Which spell should it replace?" : "Change your Special?",24,Felt.Text,true,.5f,.5f));
                Ui.Text(c,w/2,313,"The old book stays yours at its current level.",17,Felt.TextDim,false,.5f,.5f);
                var slots = spell ? build.Kinds : new[] { build.Special };
                for(int i=0;i<slots.Length;i++)
                {
                    int slot = spell ? i+1 : 4;
                    var item = slots[i];
                    float cx = w/2 + (i-(slots.Length-1)*.5f)*296;
                    var tile = Ui.Rect(c,cx-138,347,276,127,Design.Hex(0xf0dfbb),8,1,Design.Hex(0xc9ae7b));
                    SpellArt.Volume(tile,12,16,92,item,spell ? SpellProgress.Level(hero,item.Id) : 0);
                    Fonts.Bold(Ui.Text(tile,92,19,item.Name,20,Felt.Text,true));
                    Ui.Text(tile,92,48,item.Job,16,Felt.TextDim);
                    new UiButton(tile,172,91,spell ? $"Use slot {slot}" : "Equip Special",()=>Keep(book,slot),155,40,17,color:Felt.Leaf).name="learn slot "+slot;
                }
                new UiButton(c,224,550,"Compare again",Compare,224,48,18).name="compare books";
                new UiButton(c,667,550,"Learn without equipping",()=>Keep(book,0),314,48,18).name="keep "+book.Id;
            }

            void Compare()
            {
                modal.Clear();
                modal.OnEscape = () => true;
                Ui.Text(c,w/2,74,books.Count > 1 ? "Learn one now. The others can turn up again." : "One book remains.",18,Felt.TextDim,false,.5f,.5f);
                for(int i=0;i<books.Count;i++)
                {
                    var book = books[i];
                    bool spell = book.Pattern == null;
                    float cx = w/2 + (i-(books.Count-1)*.5f)*304;
                    var card = Ui.Rect(c,cx-143,110,286,457,Design.Hex(0xf2e5c4),9,1,Design.Hex(0xbfa271));
                    card.name = "pick " + i;
                    card.AddToClassList(FeltPass.Keep);
                    Fonts.Bold(Ui.Text(card,143,26,spell ? "SPELL   ·   LEVEL 1" : "SPECIAL",15,Felt.Gold,true,.5f,.5f));
                    var cover = SpellArt.Volume(card,143-88*BookCovers.Aspect,49,176,book,spell ? 1 : 0);
                    cover.pickingMode = PickingMode.Ignore;
                    Fonts.Title(Ui.Text(card,143,253,book.Name,26,Felt.Text,true,.5f,.5f));
                    Fonts.Bold(Ui.Text(card,143,286,book.Job,18,Design.Hex(0x305b42),true,.5f,.5f));
                    Ui.Text(card,20,311,book.Guide,16,Felt.Text,false,0,0,246,align:TextAnchor.UpperCenter);
                    BlockChoicePanel.Press(card,()=>Place(book));
                    new UiButton(card,143,410,"Choose",()=>Place(book),191,47,19,color:Felt.Leaf).name="select "+book.Id;
                }
                Ui.Text(c,w/2,588,"Spells appear in your row. Match a pattern to cast a Special.",16,Felt.TextDim,false,.5f,.5f);
            }
            Compare();
            return modal;
        }

        /// <summary>
        /// A block hero's level book card (docs/BOOKS_SPEC.md 6; RoomScreen.OfferLevelBook): the block book it gives, as
        /// the books page draws it (its cover, its name, one line), what it plays well with and a Special that comes with
        /// it; no MP, cooldown or turns. Read (`read`: learns the skill, so the book is his) or Later (`later`, also the X
        /// and Esc: the book waits in the bag). The caller closes the card with the one it runs.
        /// </summary>
        public static UiModal LevelCard(Player hero, SkillDef skill, BlockMove book, Action read, Action later)
        {
            const float w = 620, h = 520, coverH = 200;
            var modal = new UiModal(w, h, "New book", later, log: "level_book");
            var c = modal.Content;
            float cw = coverH * BookCovers.Aspect;
            var cover = SpellArt.Volume(c, (w - cw) / 2, 64, coverH, book, book.Pattern == null ? 1 : 0);
            var name = Ui.Text(c, w / 2, 64 + coverH + 22, book.Name, 26, Felt.Text, true, .5f, .5f);
            Fonts.Title(name);
            Tooltip.Attach(cover, book.Name, book.Text);
            float y = 64 + coverH + 44;
            Ui.Text(c, 40, y, book.Guide, 17, Felt.Text, false, 0, 0, w - 80, align: TextAnchor.UpperCenter);
            y += 46;
            var cls = hero.Data.ClassId;
            var pals = BlockBooks.PlaysWellWith(cls, book);
            if (pals.Count > 0)
            {
                var list = pals.Count == 1 ? pals[0] : string.Join(", ", pals.Take(pals.Count - 1)) + " and " + pals[pals.Count - 1];
                Ui.Text(c, 40, y, $"Plays well with {list}.", 16, Felt.Gold, true, 0, 0, w - 80, align: TextAnchor.UpperCenter);
                y += 28;
            }
            var with = BlockBooks.All(cls).FirstOrDefault(b => b.With == book.Id);
            if (with != null) Ui.Text(c, 40, y, $"The {with.Name} Special comes with it.", 16, Felt.TextDim, false, 0, 0, w - 80, align: TextAnchor.UpperCenter);
            Ui.Text(c, w / 2, h - 92, $"From the {skill.Name} book.", 14, Felt.TextDim, false, .5f, .5f);
            UiKeys.Confirm(new UiButton(c, w / 2 - 110, h - 46, "Read", () => modal.Close(read), 190, 50), 0.25f);
            UiKeys.Cancel(new UiButton(c, w / 2 + 110, h - 46, "Later", () => modal.Close(later), 160, 44, 18));
            return modal;
        }
    }
}
