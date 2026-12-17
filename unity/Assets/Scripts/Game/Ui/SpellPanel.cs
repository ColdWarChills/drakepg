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

        // The gift's sentence from the data (blocks.ts training: `detail`), empty when it only has its number.
        static string Detail(string id, SpellGift gift) => gift.Detail ?? "";

        public static string Hover(Player player, string id)
        {
            var lesson = SpellProgress.Data.Books[id];
            var r = SpellProgress.Record(player, id);
            int level = SpellProgress.Level(r.Wins);
            var active = lesson.Paths.FirstOrDefault(g => g.Effect == r.Path);
            string extra = Detail(id, lesson.Passive);
            string line = $"Lv {level}   ·   {lesson.Passive.Describe(level)}";
            if (extra != "") line += "\n" + extra;
            if (SpellProgress.Data.Techniques.TryGetValue(id, out var technique))
            {
                line += level >= SpellProgress.Data.TechniqueLevel ? "\n" + technique.Learn
                    : $"\nAt level {SpellProgress.Data.TechniqueLevel}   ·   {technique.Learn}";
                if (level == SpellProgress.MaxLevel) line += "\n" + technique.Master;
            }
            if (active != null) line += "\n" + active.Describe(level) + " " + Detail(id, active);
            else if (level >= SpellProgress.Data.PathLevel) line += "\nChoose a path in town.";
            return line.TrimEnd();
        }

        /// <summary>Wins still needed for the next level (0 at the top level).</summary>
        static int MoreWins(int wins)
        {
            int level = SpellProgress.Level(wins);
            return level >= SpellProgress.MaxLevel ? 0 : SpellProgress.Data.Wins[level] - wins;
        }

        static string Wins(int n) => n == 1 ? "1 more win" : $"{n} more wins";

        /// <summary>Text placed in the flow of a column (no position of its own).</summary>
        static Label Flow(VisualElement parent, string text, float size, Color color, bool bold, float below)
        {
            var l = Ui.Text(parent, 0, 0, text, size, color, bold, 0, 0, parent.style.width.value.value);
            l.style.position = Position.Relative;
            l.style.left = l.style.top = StyleKeyword.Auto;
            l.style.marginBottom = below;
            if (bold) Fonts.Bold(l);
            return l;
        }

        static VisualElement Column(VisualElement parent, float x, float y, float w)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(e, x, y);
            e.style.width = w;
            e.style.flexDirection = FlexDirection.Column;
            parent.Add(e);
            return e;
        }

        /// <summary>
        /// The five levels left to right: a numbered mark each (reached ones filled, the current one ringed), the wins toward
        /// the next one on the line between them, and under each mark what that level gives (SpellProgress.Steps).
        /// </summary>
        static void Track(VisualElement c, float x, float y, float w, string[] steps, int level, int wins)
        {
            int max = SpellProgress.MaxLevel;
            float col = w / max;
            const float mark = 34, ring = 42, line = 6;
            for (int i = 0; i < max; i++)
            {
                float cx = x + col * (i + .5f);
                bool reached = i < level, current = i == level - 1;
                if (i < max - 1)
                {
                    // The line to the next mark: full once reached, part full toward the next level.
                    float from = cx + mark / 2 + 4, to = cx + col - mark / 2 - 4;
                    var track = Ui.Rect(c, from, y - line / 2, to - from, line, rule, 3);
                    float part = i < level - 1 ? 1 : 0;
                    if (current)
                    {
                        var w0 = SpellProgress.Data.Wins;
                        part = (wins - w0[i]) / (float)(w0[i + 1] - w0[i]);
                        Fonts.Bold(Ui.Text(c, (from + to) / 2, y - 15, Wins(MoreWins(wins)), 15, Felt.Gold, true, .5f, .5f));
                    }
                    if (part > 0) Ui.Rect(track, 0, 0, (to - from) * part, line, green, 3);
                }
                if (current) Ui.Rect(c, cx - ring / 2, y - ring / 2, ring, ring, Felt.Paper, ring / 2, 3, Design.Hex(0xc9a227));
                Ui.Rect(c, cx - mark / 2, y - mark / 2, mark, mark, reached ? green : Felt.Paper, mark / 2, reached ? 0 : 2, rule);
                Fonts.Bold(Ui.Text(c, cx, y, (i + 1).ToString(), 17, reached ? Felt.Cream : Felt.TextDim, true, .5f, .5f));
                string text = i < steps.Length ? steps[i] : "";
                var words = Ui.Text(c, cx - col / 2 + 1, y + 28, text, 14, reached ? Felt.Text : Felt.TextDim, current, 0, 0, col - 2,
                    align: TextAnchor.UpperCenter);
                if (current) Fonts.Bold(words);
            }
        }

        public static void Open(Player player, string selected, Action back)
        {
            const float width = 1050, height = 650;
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
                Ui.Rect(c,289,68,1,height-150,rule);
                for (int i=0; i<owned.Count; i++)
                {
                    var item = owned[i];
                    int rank = SpellProgress.Level(player,item.Id);
                    bool chosen = id == item.Id;
                    bool ready = rank >= data.PathLevel && SpellProgress.Record(player,item.Id).Path == null;
                    var tab = Ui.Rect(c,32,98+i*49,239,44,chosen ? green : Design.Hex(0xe9d9b8),5,0,null,true);
                    tab.name = "paths " + item.Id;
                    // The open book's tab stays green (the felt pass would press it into the paper).
                    if (chosen) tab.AddToClassList(FeltPass.Keep);
                    SpellArt.Volume(tab,10,5,34,item,0).pickingMode = PickingMode.Ignore;
                    Ui.Text(tab,46,22,item.Name,17,chosen ? Felt.Paper : Felt.Text,true,0,.5f);
                    Ui.Text(tab,226,22,(ready ? "•  " : "") + $"Lv {rank}",15,chosen ? Felt.Paper : Felt.Gold,true,1,.5f);
                    tab.RegisterCallback<PointerUpEvent>(ev =>
                    {
                        ev.StopPropagation();
                        if (!modal.Closed) Draw(item.Id);
                    });
                }

                // The right side keeps its own colors (the felt pass would turn the green marks and their cream numbers to ink).
                var r = new VisualElement { pickingMode = PickingMode.Ignore };
                Ui.Place(r, 0, 0);
                Ui.Size(r, width, height);
                r.AddToClassList(FeltPass.Keep);
                c.Add(r);

                // Who it is: cover, name, where it is, what it does, its level.
                SpellArt.Volume(r,322,64,92,book,level).pickingMode = PickingMode.Ignore;
                Fonts.Title(Ui.Text(r,406,58,book.Name,31,Felt.Text,true));
                Fonts.Bold(Ui.Text(r,1007,78,slot < 0 ? "On the shelf" : $"Equipped   ·   Slot {slot+1}",16,
                    slot < 0 ? Felt.TextDim : green,true,1,.5f));
                var head = Column(r,406,104,600);
                Flow(head,book.Guide,16,Felt.Text,false,6);
                Flow(head,full ? $"Level {level}   ·   Mastered" : $"Level {level}   ·   {Wins(MoreWins(record.Wins))} to level {level+1}",17,Felt.Gold,true,0);

                // What each level gives.
                Track(r,322,200,686,SpellProgress.Steps(player.Data.ClassId,id),level,record.Wins);

                // Show one playable combination next to the passive, even for a book on the shelf.
                bool hasCombo = data.Techniques.TryGetValue(id, out var technique);
                string plain = hasCombo ? technique.Combo : lesson.Passive.Detail ?? lesson.First;
                Ui.Rect(r,321,298,688,plain != null ? 78 : 58,Design.Hex(0xf0dfbb),6);
                var always = Column(r,340,307,650);
                Flow(always,hasCombo ? $"Block combo   ·   Level {data.TechniqueLevel}+" : "While equipped",14,Felt.Gold,true,3);
                if (plain != null) Flow(always,plain,18,Felt.Text,true,3);
                Flow(always,lesson.Passive.Describe(level),plain != null ? 15 : 18,plain != null ? Felt.TextDim : Felt.Text,plain == null,0);

                // The two paths.
                Fonts.Bold(Ui.Text(r,322,398,"Paths",16,Felt.Gold,true,0,.5f));
                Ui.Text(r,380,398,!unlocked ? $"Open at level {data.PathLevel}." :
                    town ? "Choose one. Switch freely in town." : record.Path == null ? "Choose one in town." : "Change it in town.",16,Felt.TextDim,false,0,.5f);
                foreach (var gift in lesson.Paths)
                {
                    bool current = gift.Effect == record.Path;
                    float x = gift == lesson.Paths[0] ? 321 : 674;
                    var card = Ui.Rect(r,x,420,335,140,current ? tint : Felt.Paper,7,current ? 3 : 1.5f,current ? green : rule);
                    if (!unlocked) card.style.opacity = .55f;
                    // Inside the border: a thicker one (the chosen card) must not move the words.
                    var words = Column(card,current ? 16.5f : 18,current ? 12.5f : 14,299);
                    Flow(words,gift.Describe(Math.Max(level,data.PathLevel)),18,Felt.Text,true,6);
                    string more = Detail(id,gift);
                    if (more != "") Flow(words,more,15,Felt.TextDim,false,0);
                    if (current || !town || !unlocked)
                        Fonts.Bold(Ui.Text(card,167,114,current ? "✔  Chosen" : unlocked ? "Choose in town" : $"Opens at level {data.PathLevel}",
                            17,current ? green : Felt.TextDim,true,.5f,.5f));
                    else
                    {
                        var button = new UiButton(card,167,104,"Choose",() =>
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
                new UiButton(c,151,height-46,"Back to spells",modal.CloseAsX,219,43,17);
                Ui.Text(c,322,height-46,"Use a block in a win to train it once. Turn battles train all three equipped books.",16,Felt.TextDim,false,0,.5f,690);
            }
            Draw(selected);
        }
    }
}
