using System;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // One page for every owned block, including books on the shelf.
    public static class SpellPanel
    {
        static readonly Color green = Design.Hex(0x356246);
        static readonly Color rule = Design.Hex(0xc9ae7b);
        static readonly Color tint = Design.Hex(0xebe4c5);

        static string Detail(string id, SpellGift gift)
        {
            if (id == "fire" && gift.Effect == "tick:burn") return "Burning foes explode on death and hit the pack.";
            if (id == "wind" && gift.Effect == "element:wind") return "Burn and Chill on the front spread to another foe.";
            if (gift.Effect == "fan") return "Burn spreads through the whole pack.";
            if (id == "wind" && gift.Effect == "resist:chill")
                return $"Wind spends Chill to delay the front cast by {SpellProgress.Data.GaleDelay:0.#} s.";
            return "";
        }

        public static string Hover(Player player, string id)
        {
            var lesson = SpellProgress.Data.Books[id];
            var r = SpellProgress.Record(player, id);
            int level = SpellProgress.Level(r.Wins);
            var active = lesson.Paths.FirstOrDefault(g => g.Effect == r.Path);
            string extra = Detail(id, lesson.Passive);
            string line = $"Lv {level}   ·   {lesson.Passive.Describe(level)}";
            if (extra != "") line += "\n" + extra;
            if (active != null) line += "\n" + active.Describe(level) + " " + Detail(id, active);
            else if (level >= SpellProgress.Data.PathLevel) line += "\nChoose a path in town.";
            return line.TrimEnd();
        }

        public static void Open(Player player, string selected, Action back)
        {
            const float width = 1050, height = 608;
            var modal = new UiModal(width, height, "Spell paths", back, log: "spell_paths");
            var owned = Db.Data.Blocks.Classes[player.Data.ClassId].Kinds.Where(m => BlockBooks.Owns(player,m)).ToList();
            var slots = BlockBooks.Kinds(player);
            void Draw(string id)
            {
                modal.Clear();
                var c = modal.Content;
                var data = SpellProgress.Data;
                var book = owned.First(m => m.Id == id);
                var lesson = data.Books[id];
                var record = SpellProgress.Record(player,id);
                int level = SpellProgress.Level(record.Wins);
                bool unlocked = level >= data.PathLevel;
                bool town = SpellProgress.InTown(player);
                int slot = slots.IndexOf(id);
                bool full = level == SpellProgress.MaxLevel;
                Ui.Text(c,40,67,"YOUR BOOKS",15,Felt.Gold,true);
                Ui.Rect(c,289,68,1,468,rule);
                for (int i=0; i<owned.Count; i++)
                {
                    var item = owned[i];
                    int rank = SpellProgress.Level(player,item.Id);
                    bool chosen = id == item.Id;
                    bool ready = rank >= data.PathLevel && SpellProgress.Record(player,item.Id).Path == null;
                    var tab = Ui.Rect(c,32,98+i*49,239,44,chosen ? green : Design.Hex(0xe9d9b8),5,0,null,true);
                    tab.name = "paths " + item.Id;
                    BookCovers.Cover(tab,10,5,34,item,83+i);
                    Ui.Text(tab,46,22,item.Name,17,chosen ? Felt.Paper : Felt.Text,true,0,.5f);
                    Ui.Text(tab,226,22,(ready ? "•  " : "") + $"Lv {rank}",15,chosen ? Felt.Paper : Felt.Gold,true,1,.5f);
                    tab.RegisterCallback<PointerUpEvent>(ev =>
                    {
                        ev.StopPropagation();
                        if (!modal.Closed) Draw(item.Id);
                    });
                }

                BookCovers.Cover(c,322,76,151,book);
                var title = Ui.Text(c,456,72,book.Name,31,Felt.Text,true);
                Fonts.Title(title);
                Ui.Text(c,1007,95,slot < 0 ? "On the shelf" : $"Equipped   ·   Slot {slot+1}",16,
                    slot < 0 ? Felt.TextDim : green,true,1,.5f);
                Ui.Text(c,456,128,full ? $"Level {level}   ·   Mastered" : $"Level {level}   ·   {record.Wins} / {data.Wins[level]} wins",18,Felt.Gold,true);
                for (int i=0;i<SpellProgress.MaxLevel;i++)
                {
                    float band = 544f / SpellProgress.MaxLevel;
                    Ui.Rect(c,456+i*band,161,band-5,8,i < level ? green : rule,3);
                }
                Ui.Text(c,456,187,book.Text,16,Felt.Text,false,0,0,550);
                Ui.Rect(c,321,245,688,86,Design.Hex(0xf0dfbb),6);
                Ui.Text(c,340,260,"While equipped",16,Felt.Gold,true);
                Ui.Text(c,340,288,lesson.Passive.Describe(level),17,Felt.Text,true);
                string detail = Detail(id,lesson.Passive);
                if (detail != "") Ui.Text(c,722,260,detail,16,Felt.Text,false,0,0,266);
                Ui.Text(c,322,349,!unlocked ? $"Paths open at level {data.PathLevel}." :
                    town ? "Choose one path. Switch freely in town." : "Return to town to change your path.",18,Felt.Text,true);

                foreach (var gift in lesson.Paths)
                {
                    bool current = gift.Effect == record.Path;
                    float x = gift == lesson.Paths[0] ? 321 : 674;
                    var card = Ui.Rect(c,x,385,335,150,current ? tint : Felt.Paper,7,current ? 3 : 1,current ? green : rule);
                    Ui.Text(card,17,14,gift.Describe(Math.Max(level,data.PathLevel)),17,Felt.Text,true,0,0,303);
                    string more = Detail(id,gift);
                    if (more != "") Ui.Text(card,17,57,more,15,Felt.TextDim,false,0,0,302);
                    if (current || !town || !unlocked)
                        Ui.Text(card,167,122,current ? "Selected" : unlocked ? "Choose in town" : $"Level {data.PathLevel}",
                            17,current ? green : Felt.TextDim,true,.5f,.5f);
                    else
                    {
                        var button = new UiButton(card,167,120,"Choose",() =>
                        {
                            string previous = record.Path;
                            if (!SpellProgress.Choose(player,id,gift.Effect)) return;
                            if (!Saves.Save(player))
                            {
                                record.Path = previous;
                                Ui.Toast("Could not save your choice.", Palette.TextBad);
                            }
                            else Sfx.Menu("page");
                            Draw(id);
                        },163,38,17);
                        button.name = "choose " + gift.Effect;
                    }
                }
                new UiButton(c,151,561,"Back to books",modal.CloseAsX,219,43,17);
                Ui.Text(c,322,566,"Use a block in a win to train it once. Turn battles train all three equipped books.",16,Felt.TextDim,false,0,.5f,690);
            }
            Draw(selected);
        }
    }
}
