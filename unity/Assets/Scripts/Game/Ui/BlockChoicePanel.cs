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
        const float W = 1180, H = 694, Right = 514, Wide = 626;
        const int PerPage = 3;
        static readonly Color pine = Design.Hex(0x23473e), gold = Design.Hex(0xffda84), mint = Design.Hex(0xcee1c5);
        static readonly Color green = Design.Hex(0x305b42), rule = Design.Hex(0xc9ae7b), pale = Design.Hex(0xf1dfbc);

        public static string PatternLine(BlockBuild b) => string.Join("  →  ", b.Special.Pattern.Select(n => b.BlockName(n)));

        public static UiModal Open(Player player, Action oldSkills, Action refreshGear = null)
        {
            string weaponUid = player.Data.Equipment["weapon"]?.Uid;
            var modal = new UiModal(W,H,"Spellbooks",() =>
            {
                if (weaponUid != player.Data.Equipment["weapon"]?.Uid) refreshGear?.Invoke();
            },log:"books");
            Draw(modal,player,oldSkills,0);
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

        static string RoleName(Player player, WeaponRole role) => role == WeaponRole.Original ? player.ClassDef.Name : role.ToString();

        static void Draw(UiModal modal, Player player, Action oldSkills, int slot, int page = 0, bool find = false)
        {
            if (modal.Closed) return;
            modal.Clear();
            var c = modal.Content;
            var build = BlockMain.Build(player);
            var active = WeaponRoles.Current(player);
            var cls = player.Data.ClassId;
            bool special = slot == 4;
            bool roles = slot == 0 && !find;
            bool town = SpellProgress.InTown(player);
            void Select(int target) => Draw(modal,player,oldSkills,target);
            void Show(int n, bool browse) => Draw(modal,player,oldSkills,slot,n,browse);
            void Paths(string id) => SpellPanel.Open(player,id,() => Select(slot));
            modal.OnEscape = () => { if (!find) return false; Select(slot); return true; };
            void Equip(BlockMove book)
            {
                if (modal.Closed || !SaveChange(player,() => special ?
                    BlockBooks.SetSpecial(player,book.Id) : BlockBooks.Place(player,book.Id,slot))) return;
                Sfx.Menu("page");
                Select(slot);
            }
            void Arm(WeaponRole role)
            {
                if (modal.Closed) return;
                string error = WeaponRoles.Equip(player,role,Saves.Save);
                if (error != null) { Ui.Toast(error,Palette.TextBad); return; }
                Sfx.Play("equip");
                Select(0);
            }

            // The left page is the build. Choosing any row changes just the right page.
            var board = Ui.Rect(c,32,63,450,553,pine,12);
            board.AddToClassList(FeltPass.Keep);
            VisualElement Card(int index, int y, int h)
            {
                bool on = index == slot && !find;
                var tile = Ui.Rect(board,14,y,422,h,on ? Design.Hex(0x406653) : Design.Hex(0x193b35),8,
                    on ? 3 : 1,on ? gold : Design.Hex(0x557868));
                tile.name = index == 0 ? "weapon" : index == 4 ? "slot special" : "slot " + index;
                Press(tile,() => Select(index));
                return tile;
            }
            var hand = Card(0,14,100);
            if (player.Weapon != null) ItemUi.DrawItemIcon(hand,52,49,82,player.Weapon);
            Fonts.Title(Ui.Text(hand,103,14,RoleName(player,active),27,gold,true));
            Ui.Text(hand,103,54,player.Weapon?.Name ?? "Empty hand",18,Felt.Cream,true);
            Ui.Text(hand,399,48,"Weapons ›",16,mint,true,1,.5f);

            Fonts.Bold(Ui.Text(board,25,137,"BLOCKS",15,gold,true,0,.5f));
            Ui.Text(board,422,137,"Select a slot to edit",15,mint,false,1,.5f);
            for (int i=0;i<3;i++)
            {
                int n = i + 1;
                var b = build.Kinds[i];
                var tile = Card(n,158 + 98*i,89);
                var volume = SpellArt.Volume(tile,15,7,74,b,SpellProgress.Level(player,b.Id));
                volume.pickingMode = PickingMode.Ignore;
                Ui.Text(tile,86,26,n.ToString(),17,mint,true,0,.5f);
                Fonts.Title(Ui.Text(tile,111,26,build.BlockName(n),22,Felt.Cream,true,0,.5f));
                string job = build.Ranger ? $"{b.Name}   ·   {b.Job}" : b.Job;
                Ui.Text(tile,86,59,job,16,mint,false,0,.5f);
                if (Ready(player,b)) Ui.Text(tile,401,26,"Path ready",15,gold,true,1,.5f);
                if (build.Ranger) SpellArt.Shot(tile,353,42,37,n);
            }

            var combo = Card(4,452,87);
            SpellArt.Volume(combo,15,7,72,build.Special,0).pickingMode = PickingMode.Ignore;
            Fonts.Title(Ui.Text(combo,86,26,build.Special.Name,22,Felt.Cream,true,0,.5f));
            Fonts.Bold(Ui.Text(combo,400,26,"SPECIAL",14,gold,true,1,.5f));
            Ui.Text(combo,86,58,PatternLine(build),15,mint,false,0,.5f,322).name = "block-combo";

            var pane = Ui.Rect(c,Right,63,Wide,553,Color.clear);
            pane.AddToClassList(FeltPass.Keep);
            new UiButton(c,115,650,"Turn skills",()=>modal.Close(oldSkills),161,43,17).name="turn skills";
            new UiButton(c,302,650,find ? "Back" : "Find books",()=>Show(0,!find),176,43,17).name="find books";
            new UiButton(c,1063,650,"Done",modal.CloseAsX,153,46,19,color:Felt.Leaf).name="done spells";

            if (roles)
            {
                Fonts.Title(Ui.Text(pane,0,1,"Choose your weapon",32,Felt.Text,true));
                Ui.Text(pane,0,52,town ? "Switch freely. Your books, paths and levels stay with you." :
                    "Return to town to change your weapon. You can edit books here.",18,green,true,0,0,Wide);
                int y = 100;
                foreach (var role in new[] { WeaponRole.Original, WeaponRole.Necromancer, WeaponRole.Ranger })
                {
                    bool on = active == role;
                    var item = WeaponRoles.Preview(player,role);
                    var card = Ui.Rect(pane,0,y,Wide,141,on ? Design.Hex(0xe4e4bc) : pale,9,on ? 2 : 1,on ? green : rule);
                    if (item != null) ItemUi.DrawItemIcon(card,61,65,112,item);
                    Fonts.Title(Ui.Text(card,122,10,RoleName(player,role),24,Felt.Text,true));
                    Ui.Text(card,123,43,item?.Name ?? "Equip a weapon from your bag",16,green,true);
                    string effect;
                    if (role == WeaponRole.Necromancer)
                        effect = "Raise up to two allies. One block calls a strike, two add an attack to each, three make both sweep the line.";
                    else if (role == WeaponRole.Ranger)
                        effect = "Each slot fires a shot with its spell. Mark the toughest foe, Pierce the line, then spend marks on a Volley.";
                    else
                    {
                        var link = BlockLink.For(item);
                        effect = link != null ? link.Name + "   ·   " + link.Text : item == null ?
                            "Your other weapons are in your bag." : BlockMain.WeaponFor(item,cls).Text;
                    }
                    Ui.Text(card,123,75,effect,17,Felt.Text,false,0,0,Wide-146);
                    if (on) Fonts.Bold(Ui.Text(card,Wide-24,33,"Equipped",17,green,true,1,.5f));
                    else if (WeaponRoles.Available(player,role))
                        new UiButton(card,Wide-81,35,role == WeaponRole.Original ? "Switch back" : "Equip",
                            ()=>Arm(role),132,42,17,color:Felt.Leaf).name = "role " + role;
                    else Ui.Text(card,Wide-24,33,town ? "Unavailable" : "Town only",16,Felt.TextDim,true,1,.5f);
                    y += 153;
                }
                return;
            }

            var selected = special ? build.Special : slot > 0 ? build.Kinds[slot-1] : null;
            var choices = find ? BlockBooks.All(cls).Where(b => !BlockBooks.Owns(player,b)).ToList()
                : BlockBooks.Replacements(player,slot);
            if (!find && !special) choices.AddRange(build.Kinds.Where(b=>b.Id != selected.Id));
            int pages = Math.Max(1,(choices.Count+PerPage-1)/PerPage);
            page = Mathf.Clamp(page,0,pages-1);
            if (find)
            {
                Fonts.Title(Ui.Text(pane,0,4,"Find books",32,Felt.Text,true));
                Ui.Text(pane,0,66,"Clear a stage for the first time, beat an Elite or defeat a new story boss to choose a book.",20,Felt.Text,false,0,0,Wide);
                Ui.Text(pane,0,139,"Some books come from levels and quests. Read them in your bag.",17,green,true,0,0,Wide);
                Fonts.Bold(Ui.Text(pane,Wide,24,$"{choices.Count} left",17,green,true,1,.5f));
            }
            else
            {
                var emblem = SpellArt.Emblem(pane,0,1,55,selected);
                emblem.pickingMode = PickingMode.Position;
                Tooltip.Attach(emblem,selected.Name,BookCovers.Hover(player,selected,true));
                Fonts.Title(Ui.Text(pane,68,1,selected.Name,29,Felt.Text,true));
                string caption = !special && build.Ranger ? build.Shot(slot).Name + "   ·   " + build.Shot(slot).Text : selected.Job;
                Fonts.Bold(Ui.Text(pane,68,44,caption,16,green,true));
                Ui.Text(pane,0,74,selected.Guide,18,Felt.Text,false,0,0,Wide);
                if (special)
                {
                    Fonts.Bold(Ui.Text(pane,0,136,"Match the blocks in this order",17,green,true));
                    Ui.Text(pane,0,167,PatternLine(build),18,Felt.Text,true,0,0,Wide);
                }
                else
                {
                    bool waiting = Ready(player,selected) && town;
                    new UiButton(pane,Wide-80,20,waiting ? "Choose path" : "Spell paths",()=>Paths(selected.Id),157,39,17,
                        color:waiting ? Felt.Leaf : (Color?)null).name="spell paths";
                    Progress(pane,player,selected);
                }
            }

            Ui.Rect(pane,0,218,Wide,1.5f,rule);
            string heading = find ? "Still to learn" : special ? "Change Special" : $"Choose a book for slot {slot}";
            Fonts.Title(Ui.Text(pane,0,248,heading,22,Felt.Text,true,0,.5f));
            if (pages>1)
            {
                new UiButton(pane,Wide-156,247,"Prev",()=>Show((page+pages-1)%pages,find),72,32,15).name="previous books";
                Ui.Text(pane,Wide-94,247,$"{page+1}/{pages}",15,Felt.TextDim,true,.5f,.5f);
                new UiButton(pane,Wide-35,247,"Next",()=>Show((page+1)%pages,find),70,32,15).name="more books";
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
                float body = find ? Wide-94 : Wide-234;
                Fonts.Bold(Ui.Text(row,80,11,book.Name,19,Felt.Text,true));
                string line = find ? BlockBooks.Source(player,book) : book.Guide;
                if (find) Ui.Text(row,Wide-13,22,book.Job,15,green,true,1,.5f);
                Ui.Text(row,80,38,line,15,Felt.TextDim,false,0,0,body);
                Tooltip.Attach(cover,book.Name,BookCovers.Hover(player,book,!find));
                if (find) continue;
                if (standard) Press(cover,()=>Paths(book.Id));
                int equipped = Array.FindIndex(build.Kinds,k=>k.Id == book.Id);
                string button = equipped >= 0 ? $"Swap slot {equipped+1}" : "Equip";
                new UiButton(row,Wide-79,42,button,()=>Equip(book),132,42,17,color:Felt.Leaf).name =
                    (equipped >= 0 ? "swap " : "equip ") + book.Id;
                if (Ready(player,book)) Ui.Text(row,Wide-158,21,"Path ready",14,green,true,1,.5f);
            }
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
