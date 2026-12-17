using System;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // One slot at a time. The left page stays put while the right shows only compatible books.
    public static class BlockChoicePanel
    {
        const float W = 1180, H = 694, Right = 596, Wide = 544;
        const int PerPage = 3;
        static readonly Color pine = Design.Hex(0x23473e), gold = Design.Hex(0xffda84), mint = Design.Hex(0xcee1c5);
        static readonly Color green = Design.Hex(0x305b42), rule = Design.Hex(0xc9ae7b), pale = Design.Hex(0xf1dfbc);

        public static string PatternLine(BlockBuild b) => string.Join("  →  ", b.Special.Pattern.Select(n => b.Kinds[n - 1].Name));

        public static UiModal Open(Player player, Action oldSkills, Action refreshGear = null)
        {
            string weaponUid = player.Data.Equipment["weapon"]?.Uid;
            var modal = new UiModal(W,H,"Spellbooks",() =>
            {
                if (weaponUid != player.Data.Equipment["weapon"]?.Uid) refreshGear?.Invoke();
            },log:"books");
            int first = Array.FindIndex(BlockMain.Build(player).Kinds,b => Ready(player,b));
            Draw(modal,player,oldSkills,first < 0 ? 1 : first+1);
            return modal;
        }

        public static void SayIfBlock(Player player, SkillDef skill)
        {
            if (!BlockMode.Fights || skill == null) return;
            var kind = BlockBooks.GivenBy(player.Data.ClassId, skill.Id);
            if (kind != null) Ui.Toast($"Learned {kind.Name}. Open Spellbooks ({Controls.Label("spellbook")}) to equip it.", Palette.TextGold);
        }

        static bool Ready(Player p, BlockMove b) => b.Pattern == null &&
            SpellProgress.Level(p,b.Id) >= SpellProgress.Data.PathLevel && SpellProgress.Record(p,b.Id).Path == null;

        // Both an earned pick and a normal swap save once. A failed write must leave the same choices available.
        internal static bool SaveChange(Player p, Func<bool> change)
        {
            var saved = BlockBooks.State(p);
            var kinds = saved.Kinds;
            var special = saved.Special;
            var found = saved.Found.ToList();
            var prizes = p.Data.Prizes.ToList();
            if (!change()) return false;
            if (Saves.Save(p)) return true;
            saved.Kinds = kinds;
            saved.Special = special;
            saved.Found = found;
            p.Data.Prizes = prizes;
            Ui.Toast("Could not save your spellbooks. Try again.", Palette.TextBad);
            return false;
        }

        internal static void Press(VisualElement tile, Action action)
        {
            tile.pickingMode = PickingMode.Position;
            tile.RegisterCallback<PointerEnterEvent>(_ => tile.style.translate = new Translate(0,-3));
            tile.RegisterCallback<PointerLeaveEvent>(_ => tile.style.translate = new Translate(0,0));
            tile.RegisterCallback<PointerUpEvent>(ev =>
            {
                if (ev.button != 0 || GameRoot.I.Screen?.InputEnabled == false || tile.panel == null) return;
                ev.StopPropagation();
                Sfx.Menu("page");
                action();
            });
        }

        static void Draw(UiModal modal, Player player, Action oldSkills, int slot, int page = 0, bool find = false, string note = null)
        {
            if (modal.Closed) return;
            modal.Clear();
            var c = modal.Content;
            var build = BlockMain.Build(player);
            var cls = player.Data.ClassId;
            bool special = slot == 4;
            var selected = special ? build.Special : build.Kinds[slot-1];
            void Select(int target) => Draw(modal,player,oldSkills,target);
            void Show(int n, bool browse) => Draw(modal,player,oldSkills,slot,n,browse);
            void Paths(string id) => SpellPanel.Open(player,id,() => Select(slot));
            modal.OnEscape = () => { if (!find) return false; Select(slot); return true; };
            void Equip(BlockMove book, int target)
            {
                if (modal.Closed || !SaveChange(player,() => target == 4 ?
                    BlockBooks.SetSpecial(player,book.Id) : BlockBooks.Place(player,book.Id,target))) return;
                Sfx.Menu("page");
                Draw(modal,player,oldSkills,target,0,false,target == 4 ? $"{book.Name} is your Special." : $"{book.Name} equipped in slot {target}.");
            }

            var board = Ui.Rect(c,32,63,534,553,pine,12);
            board.AddToClassList(FeltPass.Keep);
            Ui.Rect(board,7,7,520,539,Color.clear,9,1,Design.Hex(0x729179));
            Fonts.Bold(Ui.Text(board,24,29,"EQUIPPED",16,gold,true,0,.5f));
            Ui.Text(board,510,29,note ?? "Select a slot to change it",16,note == null ? mint : gold,false,1,.5f);

            VisualElement Card(float x,float y,float width,float height,int index)
            {
                bool on = index == slot && !find;
                var tile = Ui.Rect(board,x,y,width,height,on ? Design.Hex(0x406653) : Design.Hex(0x193b35),7);
                Ui.Rect(tile,0,0,width,height,Color.clear,7,on ? 3 : 1,on ? gold : Design.Hex(0x557868));
                tile.name = index == 4 ? "slot special" : "slot " + index;
                Press(tile,() => Select(index));
                return tile;
            }
            for (int i=0;i<3;i++)
            {
                var book = build.Kinds[i];
                int level = SpellProgress.Level(player,book.Id);
                var tile = Card(20+168*i,52,157,236,i+1);
                bool ready = Ready(player,book);
                Fonts.Bold(Ui.Text(tile,78,20,ready ? $"{i+1}   ·   Path ready" : $"Slot {i+1}",15,ready ? gold : mint,true,.5f,.5f));
                var vol = SpellArt.Volume(tile,78-69*BookCovers.Aspect,36,138,book,level);
                vol.pickingMode = PickingMode.Ignore;
                Fonts.Title(Ui.Text(tile,78,191,book.Name,book.Name.Length>10?18:21,Felt.Cream,true,.5f,.5f));
                Ui.Text(tile,78,215,book.Job,15,mint,false,.5f,.5f);
            }

            var combo = Card(20,301,493,117,4);
            var finisher = build.Special;
            SpellArt.Volume(combo,16,13,90,finisher,0).pickingMode = PickingMode.Ignore;
            Fonts.Bold(Ui.Text(combo,100,16,"SPECIAL",14,gold,true));
            Fonts.Title(Ui.Text(combo,99,36,finisher.Name,24,Felt.Cream,true));
            var sequence = Ui.Text(combo,100,76,PatternLine(build),16,mint,true,0,0,380);
            sequence.name = "block-combo";
            for(int i=0;i<finisher.Pattern.Length;i++)
                SpellArt.Emblem(combo,323+51*i,22,43,build.Kinds[finisher.Pattern[i]-1]);

            var link = BlockLink.For(player.Weapon);
            string weapon = player.Weapon?.Name ?? build.Weapon.Name;
            var choice = NecromancerStaff.Choice(player);
            var staff = Db.Data.Blocks.Necromancy;
            bool raising = NecromancerStaff.Wielded(player);
            string title = link == null ? weapon : $"{weapon}   ·   {link.Name}";
            if (raising) ItemUi.DrawItemIcon(board,47,449,44,player.Weapon);
            Fonts.Bold(Ui.Text(board,raising ? 78 : 27,450,title,choice != null && title.Length > 27 ? 14 : 17,gold,true,0,.5f));
            if (choice != null)
            {
                var button = new UiButton(board,400,449,choice,() =>
                {
                    if (modal.Closed) return;
                    string error = NecromancerStaff.Switch(player,Saves.Save);
                    if (error != null) { Ui.Toast(error,Palette.TextBad); return; }
                    Sfx.Play("equip");
                    Draw(modal,player,oldSkills,slot,page,find,$"{player.Weapon.Name} equipped.");
                },224,36,16,color:Felt.Leaf);
                button.name = "swap staff";
                if (!raising) Tooltip.Attach(button,Db.Item(staff.Item).Name,
                    $"Raise up to {staff.Limit} fallen monsters in block fights. Each attacks {staff.Strikes} times.");
            }
            string effect = raising ? $"Raise up to {staff.Limit} fallen monsters. Each attacks {staff.Strikes} times." : link?.Text;
            Ui.Text(board,27,476,effect ?? build.Weapon.Text,17,Felt.Cream,false,0,0,480);
            if (effect != null) Ui.Text(board,27,512,build.Weapon.Text,15,mint,false,0,0,480);

            var pane = Ui.Rect(c,Right,63,Wide,553,Color.clear);
            pane.AddToClassList(FeltPass.Keep);
            var choices = find ? BlockBooks.All(cls).Where(b => !BlockBooks.Owns(player,b)).ToList()
                : BlockBooks.Replacements(player,slot);
            int pages = Math.Max(1,(choices.Count+PerPage-1)/PerPage);
            page = Mathf.Clamp(page,0,pages-1);
            if (find)
            {
                Fonts.Title(Ui.Text(pane,0,4,"Find books",32,Felt.Text,true));
                Ui.Text(pane,0,56,"Clear a stage for the first time, beat an Elite or defeat a new story boss to choose a book.",19,Felt.Text,false,0,0,Wide);
                Ui.Text(pane,0,139,"Some books also come from levels and quests. Read them in your bag.",17,green,true,0,0,Wide);
                Fonts.Bold(Ui.Text(pane,Wide,24,$"{choices.Count} left",17,green,true,1,.5f));
            }
            else
            {
                var emblem = SpellArt.Emblem(pane,0,0,56,selected);
                emblem.pickingMode = PickingMode.Position;
                Tooltip.Attach(emblem,selected.Name,BookCovers.Hover(player,selected,true));
                Fonts.Title(Ui.Text(pane,68,1,selected.Name,30,Felt.Text,true));
                Fonts.Bold(Ui.Text(pane,69,39,selected.Job,16,green,true));
                Ui.Text(pane,1,72,selected.Guide,18,Felt.Text,false,0,0,Wide-2);
                if (special)
                {
                    Fonts.Bold(Ui.Text(pane,0,136,"Match the spells in this order",17,green,true));
                    Ui.Text(pane,0,167,PatternLine(build),18,Felt.Text,true,0,0,Wide);
                }
                else
                {
                    bool waiting = Ready(player,selected) && SpellProgress.InTown(player);
                    new UiButton(pane,456,26,waiting ? "Choose path" : "Spell paths",()=>Paths(selected.Id),169,46,18,
                        color:waiting ? Felt.Leaf : (Color?)null).name="spell paths";
                    Progress(pane,player,selected);
                }
            }

            Ui.Rect(pane,0,219,Wide,1.5f,rule);
            string heading = find ? "Still to learn" : special ? "Change Special" : $"Replace {selected.Name}";
            Fonts.Title(Ui.Text(pane,0,248,heading,23,Felt.Text,true,0,.5f));
            if (pages>1)
            {
                new UiButton(pane,396,247,"Prev",()=>Show((page+pages-1)%pages,find),72,32,15).name="previous books";
                Ui.Text(pane,452,247,$"{page+1}/{pages}",15,Felt.TextDim,true,.5f,.5f);
                new UiButton(pane,509,247,"Next",()=>Show((page+1)%pages,find),70,32,15).name="more books";
            }
            if (choices.Count==0)
            {
                string message = find ? "You know every book for this class." : special ?
                    "You have one Special. Choose another when you earn a book." :
                    "All your spells are equipped. Pick a new book after a win or swap the order below.";
                Ui.Text(pane,0,291,message,18,Felt.TextDim,false,0,0,Wide);
            }
            int j=0;
            foreach (var book in choices.Skip(PerPage*page).Take(PerPage))
            {
                bool standard = book.Pattern == null;
                int level = !find && standard ? SpellProgress.Level(player,book.Id) : 0;
                var row = Ui.Rect(pane,0,276+93*j++,Wide,86,pale,6);
                row.name = "book " + book.Id;
                var cover = SpellArt.Volume(row,11,6,74,book,level);
                float body = find ? 448 : 327;
                Fonts.Bold(Ui.Text(row,80,11,book.Name,19,Felt.Text,true));
                string line = find ? BlockBooks.Source(player,book) : book.Guide;
                if (find) Ui.Text(row,Wide-13,22,book.Job,15,green,true,1,.5f);
                Ui.Text(row,80,38,line,15,Felt.TextDim,false,0,0,body);
                Tooltip.Attach(cover,book.Name,BookCovers.Hover(player,book,!find));
                if (find) continue;
                if (standard) Press(cover,()=>Paths(book.Id));
                new UiButton(row,475,42,"Equip",()=>Equip(book,slot),109,43,17,color:Felt.Leaf).name="equip "+book.Id;
                if (Ready(player,book)) Ui.Text(row,395,21,"Path ready",14,green,true,1,.5f);
            }
            // Reordering preserves the three books. Changing a slot also changes the Special's recipe.
            new UiButton(c,115,650,"Turn skills",()=>modal.Close(oldSkills),161,43,17).name="turn skills";
            new UiButton(c,302,650,find ? "Back to spells" : "Find books",()=>Show(0,!find),176,43,17).name="find books";
            if (!find && !special)
            {
                Ui.Text(c,428,650,"Swap with",16,Felt.TextDim,true,0,.5f);
                int col=0;
                for(int i=0;i<3;i++)
                {
                    if (i==slot-1) continue;
                    var other = build.Kinds[i];
                    new UiButton(c,609+168*col++,650,other.Name,()=>Equip(other,slot),152,41,16).name="swap "+other.Id;
                }
            }
            new UiButton(c,1063,650,"Done",modal.CloseAsX,153,46,19,color:Felt.Leaf).name="done spells";
        }

        static void Progress(VisualElement pane, Player p, BlockMove b)
        {
            var record = SpellProgress.Record(p,b.Id);
            int level = SpellProgress.Level(record.Wins);
            var data = SpellProgress.Data;
            bool full = level == SpellProgress.MaxLevel;
            int missing = full ? 0 : data.Wins[level]-record.Wins;
            var active = data.Books[b.Id].Paths.FirstOrDefault(path=>path.Effect==record.Path);
            string state = full ? "Mastered" : $"{missing} more {(missing == 1 ? "win" : "wins")} to level {level+1}";
            Fonts.Bold(Ui.Text(pane,1,127,$"Level {level}   ·   {state}",16,green,true));
            float fraction = full ? 1 : (float)(record.Wins-data.Wins[level-1])/(data.Wins[level]-data.Wins[level-1]);
            Ui.Rect(pane,0,156,Wide,7,rule,3);
            if (fraction > 0) Ui.Rect(pane,0,156,Wide*fraction,7,green,3);
            string info = !full ? $"Next   ·   {SpellProgress.Steps(p.Data.ClassId,b.Id)[level]}" :
                SpellProgress.Steps(p.Data.ClassId,b.Id).Last();
            Ui.Text(pane,0,175,info,16,Felt.Text,true,0,0,Wide);
            var path = active?.Describe(level) ?? (level >= data.PathLevel && !SpellProgress.InTown(p) ?
                "Choose a path in town" : full ? "Mastered" : $"Use {b.Name} in a win");
            Ui.Text(pane,Wide,137,path,15,Felt.TextDim,false,1,.5f);
        }
    }
}
