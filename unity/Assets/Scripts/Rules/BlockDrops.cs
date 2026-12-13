using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Drakepg.Rules
{
    /// <summary>
    /// The bot table for every drop (docs/LOOP_STEP1.md, "the rule for every drop"): the class's starting build against the
    /// starting build with one chest drop in, read from the chest lists. A kind is tried in each of the three slots, a
    /// Special or weapon replaces the starting one, a charm is added. Same seeds for every row.
    /// </summary>
    public static class BlockDrops
    {
        /// <summary>One measured row: averages a road over its roads.</summary>
        public sealed class Row
        {
            public string Class, Label;
            public int Tier;
            public BlockBot.Style Style;
            /// <summary>Won% roads won; Mon s a stop monster from arrival to death; End s the end fight's monster; HPe the
            /// hero's HP at the end of the end fight (roads that got there); Pots potions drunk; R1..R3 runs played; Spec
            /// Specials; Fight s real seconds of fighting a road (walk-ins in); Def Defends; Casts monster casts that went off; Slow seconds of slowed time; Lost blocks lost; Hurt monsters a road that stepped into the front hurt; Fell monsters a
            /// road that fell on the way (behind the front).</summary>
            public double Won, Fight, Mon, End, HpEnd, Pots, R1, R2, R3, Spec, Def, Casts, Slow, Lost, Hurt, Fell;
        }

        /// <summary>The starting build first, then one variant per drop (three for a kind), with a label each.</summary>
        public static List<(string label, BlockLoadout build)> Variants(string cls)
        {
            var c = Db.Data.Blocks.Classes[cls];
            var list = new List<(string, BlockLoadout)> { ("start", c.Start.Clone()) };
            foreach (var chest in c.Chests)
                foreach (var d in chest)
                {
                    if (d.Type == "kind")
                        for (int slot = 0; slot < 3; slot++)
                        {
                            var l = c.Start.Clone();
                            l.Kinds[slot] = d.Id;
                            list.Add(($"kind:{d.Id}@{slot + 1}", l));
                        }
                    else
                    {
                        var l = c.Start.Clone();
                        if (d.Type == "special") l.Special = d.Id;
                        else if (d.Type == "weapon") l.Weapon = d.Id;
                        else l.Charms.Add(d.Id);
                        list.Add((d.ToString(), l));
                    }
                }
            return list;
        }

        /// <summary>
        /// The class's starting kinds in each of the six slot orders, without and with a charm (the Heavy Pouch's point is that
        /// he re-slots his kinds): labels "order:abc" and "charm:id/abc", where abc names the start's slots in their new places
        /// (312: slot 1 holds the start's third kind, slot 2 its first, slot 3 its second). The start is "order:123".
        /// </summary>
        public static List<(string label, BlockLoadout build)> Orders(string cls, string charm = "heavy_pouch")
        {
            var c = Db.Data.Blocks.Classes[cls];
            var list = new List<(string, BlockLoadout)>();
            foreach (var o in new[] { "123", "132", "213", "231", "312", "321" })
                foreach (bool with in new[] { false, true })
                {
                    var l = c.Start.Clone();
                    l.Kinds = o.Select(ch => c.Start.Kinds[ch - '1']).ToList();
                    if (with) l.Charms.Add(charm);
                    list.Add((with ? $"charm:{charm}/{o}" : $"order:{o}", l));
                }
            return list;
        }

        public static Row Measure(string cls, string label, BlockLoadout build, int tier, BlockBot.Style style, int roads,
            uint seedBase = 30000, string road = "thornwood")
        {
            var def = Db.Data.Blocks.Roads[road];
            var row = new Row { Class = cls, Label = label, Tier = tier, Style = style };
            var mon = new List<double>();
            var end = new List<double>();
            var hpEnd = new List<double>();
            for (uint i = 0; i < roads; i++)
            {
                var s = BlockBot.Session(cls, road, tier, build);
                var r = BlockBot.PlayRoad(s, road, tier, style, seedBase + i * 37);
                if (r.Stage == "won") row.Won++;
                row.Fight += r.Fights.Sum(f => f.Real);
                if (r.StopHp.Count > def.Stops.Count) hpEnd.Add(r.StopHp[def.Stops.Count]);
                for (int k = 0; k < r.Fights.Count; k++)
                {
                    var f = r.Fights[k];
                    (k < def.Stops.Count ? mon : end).AddRange(f.MonsterSeconds);
                    row.Pots += f.Drunk;
                    row.R1 += f.Runs[1];
                    row.R2 += f.Runs[2];
                    row.R3 += f.Runs[3];
                    row.Spec += f.Specials;
                    row.Def += f.Defends;
                    row.Casts += f.Casts;
                    row.Slow += f.SlowTime;
                    row.Lost += f.Lost;
                    row.Hurt += f.ArrivedHurt;
                    row.Fell += f.FellOnWay;
                }
            }
            row.Won = 100 * row.Won / roads;
            row.Fight /= roads; row.Pots /= roads; row.R1 /= roads; row.R2 /= roads; row.R3 /= roads; row.Spec /= roads; row.Def /= roads;
            row.Casts /= roads; row.Slow /= roads; row.Lost /= roads; row.Hurt /= roads; row.Fell /= roads;
            row.Mon = mon.Count > 0 ? mon.Average() : double.NaN;
            row.End = end.Count > 0 ? end.Average() : double.NaN;
            row.HpEnd = hpEnd.Count > 0 ? hpEnd.Average() : double.NaN;
            return row;
        }

        /// <summary>
        /// The table, for one class or all (null), tiers 1 and 2 (or one), the good and plain bots (or one). csv: a header
        /// line and comma-separated rows for scripts; else aligned text. orders: the Heavy Pouch at each slot order (Orders)
        /// instead of the chest drops.
        /// </summary>
        public static string Report(string onlyClass = null, int onlyTier = 0, string onlyBot = null, int roads = 200,
            uint seedBase = 30000, bool csv = false, string onlyLabel = null, bool orders = false)
        {
            var text = new StringBuilder();
            const string head = "class,build,tier,bot,won,fight_s,mon_s,end_s,hp_end,pots,r1,r2,r3,spec,def,casts,slow_s,lost,hurt,fell";
            text.Append(csv ? head : "Class    Build                 T Bot     Won%  Mon s  End s   HPe  Pots    R1    R2    R3  Spec   Def Casts Slow s  Lost  Hurt  Fell")
                .Append('\n');
            string F(double v, string f) => double.IsNaN(v) ? "-" : v.ToString(f, CultureInfo.InvariantCulture);
            foreach (string cls in Db.Data.Blocks.Classes.Keys)
            {
                if (onlyClass != null && cls != onlyClass) continue;
                foreach (var (label, build) in orders ? Orders(cls).Prepend(("start", Db.Data.Blocks.Classes[cls].Start.Clone())) : Variants(cls))
                {
                    if (onlyLabel != null && label != "start" && !label.StartsWith(onlyLabel)) continue;
                    for (int tier = 1; tier <= 2; tier++)
                    {
                        if (onlyTier != 0 && tier != onlyTier) continue;
                        foreach (var style in new[] { BlockBot.Style.Good, BlockBot.Style.Plain })
                        {
                            if (onlyBot != null && !string.Equals(style.ToString(), onlyBot, StringComparison.OrdinalIgnoreCase)) continue;
                            var r = Measure(cls, label, build, tier, style, roads, seedBase);
                            if (csv)
                                text.Append(string.Join(",", cls, label, tier, style, F(r.Won, "F1"), F(r.Fight, "F2"), F(r.Mon, "F2"), F(r.End, "F2"),
                                    F(r.HpEnd, "F1"), F(r.Pots, "F2"), F(r.R1, "F2"), F(r.R2, "F2"), F(r.R3, "F2"), F(r.Spec, "F2"),
                                    F(r.Def, "F2"), F(r.Casts, "F2"), F(r.Slow, "F2"), F(r.Lost, "F2"), F(r.Hurt, "F2"), F(r.Fell, "F2"))).Append('\n');
                            else
                                text.AppendFormat(CultureInfo.InvariantCulture,
                                    "{0,-8} {1,-21} {2} {3,-6} {4,5} {5,6} {6,6} {7,5} {8,5} {9,5} {10,5} {11,5} {12,5} {13,5} {14,5} {15,6} {16,5} {17,5} {18,5}\n",
                                    cls, label, tier, style, F(r.Won, "F1"), F(r.Mon, "F1"), F(r.End, "F1"), F(r.HpEnd, "F0"),
                                    F(r.Pots, "F2"), F(r.R1, "F1"), F(r.R2, "F1"), F(r.R3, "F1"), F(r.Spec, "F1"), F(r.Def, "F1"),
                                    F(r.Casts, "F1"), F(r.Slow, "F1"), F(r.Lost, "F1"), F(r.Hurt, "F1"), F(r.Fell, "F1"));
                        }
                    }
                }
            }
            return text.ToString();
        }
    }
}
