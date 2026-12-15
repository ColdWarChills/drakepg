using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    // One weapon, one rule. Only actual row plays feed sequences. An empowered single
    // uses the triple's move (including statuses and interrupts), never its physical cost,
    // a second link or the bag's triple echo. No combo state follows the hero home.
    public sealed partial class BlockFight
    {
        public readonly BlockLink Link;
        public int LinksUsed { get; private set; }
        public int Weaves { get; private set; }
        int lastKind, previousKind;
        bool saved;

        // Only called at a run start. UI and execution share this exact pre-removal test.
        bool Lights(int i)
        {
            if (Link == null || i < 0 || i >= row.Count || Run(i) != 1) return false;
            int k = row[i];
            switch (Link.Rule)
            {
                case "relay": return lastKind != 0 && k != lastKind;
                case "root": return lastKind != 0 && i == 0 && k != lastKind;
                case "pinch": return i > 0 && i + 1 < row.Count && row[i - 1] == row[i + 1];
                case "parry": case "shed": case "gale": case "last": return saved;
                case "arc": return previousKind != 0 && k != previousKind && k != lastKind;
                case "mirror": return row.Count >= 4 && (i == 0 || i == row.Count - 1) && row[0] == row[row.Count - 1];
                default: return false;
            }
        }

        public int LitSlots
        {
            get
            {
                int bits = 0;
                if (Link != null)
                    for (int i = 0; i < row.Count; i += Run(i))
                        if (Lights(i)) bits |= 1 << i;
                return bits;
            }
        }

        public string LinkHint
        {
            get
            {
                if (Link == null) return "";
                if (saved) return "Next single fires as a triple";
                if (lastKind == 0) return Link.Text;
                var name = Kit.Kinds[lastKind - 1].Name;
                switch (Link.Rule)
                {
                    case "relay": return $"Play a single other than {name}";
                    case "root": return $"Left edge • Play a single other than {name}";
                    case "arc": return previousKind == 0 ? $"1/3 • Play a different single after {name}" :
                        $"2/3 • Play one {Kit.Kinds[5 - lastKind - previousKind].Name}";
                    case "gale": return $"1/2 • Play a different pair after {name}";
                    default: return Link.Text;
                }
            }
        }

        void OnSpecial()
        {
            if (Link?.Rule == "shed") saved = true;
            if (Link?.Rule == "arc" || Link?.Rule == "gale") previousKind = lastKind = 0;
        }

        void NotePlay(int k, int n, bool linked)
        {
            if (Link == null) return;
            if (linked)
            {
                LinksUsed++;
                previousKind = lastKind = 0;
                saved = false;
                Events.Add(new BattleEvent { Kind = "link", Move = Link.Name, MoveId = Kit.Kinds[k - 1].Id });
                return;
            }
            switch (Link.Rule)
            {
                case "relay": if (n == 3) lastKind = k; break;
                case "root": if (n == 2) lastKind = k; break;
                case "arc":
                    previousKind = n == 1 && k != lastKind ? lastKind : 0;
                    lastKind = n == 1 ? k : 0;
                    break;
                case "gale":
                    if (n == 2 && lastKind != 0 && lastKind != k) saved = true;
                    lastKind = n == 2 && !saved ? k : 0;
                    break;
            }
        }

        // Check before book effects add or regroup blocks. A lone tap that
        // happens to leave two blocks must not renew this charge.
        void CheckRemainder(int n)
        {
            if (Link?.Rule == "last" && n >= 2 && row.Count == 2 && row[0] != row[1])
                saved = true;
        }

        // Book effects work with ordinary gear too. Extra blocks come from outside the
        // draw bag. Grouping keeps the order of the first occurrence of each kind.
        void Weave(BlockMove move, int kind)
        {
            string label;
            switch (move.Weave)
            {
                case "copy":
                    if (row.Count == 0 || row.Count >= Rules.Slots) return;
                    row.Insert(0, row[0]);
                    label = "+" + Kit.Kinds[row[0] - 1].Name;
                    break;
                case "sort":
                    var groups = new List<int>(row.Count);
                    foreach (var k in row)
                        if (!groups.Contains(k))
                            foreach (var b in row) if (b == k) groups.Add(k);
                    if (groups.SequenceEqual(row)) return;
                    row.Clear();
                    row.AddRange(groups);
                    label = "Row grouped";
                    break;
                case "deal":
                    int before = row.Count;
                    for (int k = 1; k <= 3 && row.Count < Rules.Slots; k++)
                        if (k != kind) row.Add(k);
                    if (row.Count == before) return;
                    label = $"+{row.Count - before} blocks";
                    break;
                default: return;
            }
            Weaves++;
            Events.Add(new BattleEvent { Kind = "weave", Move = label, MoveId = move.Id });
        }
    }
}
