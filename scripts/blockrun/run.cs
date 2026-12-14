// The headless block-fight runner: the C# rules' bots outside the Unity editor (build: scripts/blockrun/build.ps1).
// run.exe <game.json> [key=value ...]
//   mode=road (default) | fights | drops | main | smoke | tower
//   mode=tower: the Spire's floors as block fights; flight=1|2|3 (omit = all), search=N (try every build he owns N fights a floor
//            first; prints "pick" lines), picks=<file> (carry those builds), goodbot=0 (plain bot only), tower.<flight|boss>.<hp|damage|rise>=x
//     smoke: BlockMainBots.Smoke, every way into a map block fight run to its end once
//     main: BlockMainBots.Report, chapter 1 of the main game (fights=100 a row, drink=0.4: bots drink below 40% HP,
//           cast.<monster>=s: that monster's ordinary cast; defaultcast= bosscast= the rule for monsters without numbers;
//           main.<kind>.hp= main.<kind>.damage=: the map scales by kind, normal tough guard boss;
//           main.<kind>.each= main.<kind>.most=: the line a fight of that kind brings, about `each` HP a monster, at most `most`;
//           sight=n: monsters in sight behind the one in front)
//     road: BlockBot.RoadReport; fights: the old single-fight table (BlockBot.Report);
//     drops: BlockDrops.Report, the starting build against it with each chest drop in (csv=1 for scripts, only=<label prefix>;
//            orders=1: the Heavy Pouch at each slot order of the starting kinds, with and without it, instead)
//   class=warrior|mage|rogue  tier=1|2  bot=idle|plain|good  roads=200  seed=30000  road=thornwood   (omit = all)
//   kinds=a,b,c  special=id  weapon=id  charms=a,b      the build (needs class=; the rest stays the class's start); mode=main: books only
//   wield=<weapon kind>  wielditem=<item id>          mode=main: every hero swings that kind's way with his own item / holds that item
//   hits.<class>=x                                     the class's number on its own kinds' and Specials' hits
//   w.<weapon id>.<number field>=value                 a block weapon's own numbers, e.g. w.darts.odds=0.2 w.staff.power=0.25
//   <any number field of BlockData>=value             e.g. drop=1.5 slots=9 play=1.1
//   tier<N>.level=n  tier<N>.hp=x                      a tier's level shift and HP scale
using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Drakepg.Rules;

class Run
{
    static int Main(string[] a)
    {
        if (a.Length < 1) { Console.Error.WriteLine("usage: run.exe <game.json> [key=value ...]"); return 2; }
        Db.Load(System.IO.File.ReadAllText(a[0]));
        var b = Db.Data.Blocks;
        string mode = "road", cls = null, bot = null, road = "thornwood";
        int tier = 0, roads = 200, fights = 100;
        double drink = 0;
        int flight = 0, search = 0;
        uint seed = 30000;
        string kinds = null, special = null, weapon = null, charms = null, only = null;
        bool csv = false, orders = false;
        // Tier overrides wait for the loop's end, so they hit the road named anywhere on the line.
        var tierSets = new System.Collections.Generic.List<(string key, string value)>();
        for (int i = 1; i < a.Length; i++)
        {
            int eq = a[i].IndexOf('=');
            if (eq < 0) throw new Exception("expected key=value: " + a[i]);
            string key = a[i].Substring(0, eq), value = a[i].Substring(eq + 1);
            switch (key)
            {
                case "mode": mode = value; break;
                case "class": cls = value; break;
                case "tier": tier = int.Parse(value); break;
                case "bot": bot = value; break;
                case "roads": roads = int.Parse(value); break;
                case "seed": seed = uint.Parse(value); break;
                case "road": road = value; break;
                case "kinds": kinds = value; break;
                case "special": special = value; break;
                case "weapon": weapon = value; break;
                case "charms": charms = value; break;
                case "csv": csv = value == "1" || value == "true"; break;
                case "only": only = value; break;
                case "orders": orders = value == "1" || value == "true"; break;
                case "fights": fights = int.Parse(value); break;
                case "flight": flight = int.Parse(value); break;
                case "search": search = int.Parse(value); break;
                case "goodbot": BlockMainBots.TowerGood = value != "0"; break;
                case "drink": drink = Num(value); break;
                case "wield": BlockMainBots.Wield = value; break;
                case "wielditem": BlockMainBots.WieldItem = value; break;
                default:
                    if (key.StartsWith("main."))
                    {
                        var part = key.Split('.');
                        if (!b.Main.TryGetValue(part[1], out var sc)) b.Main[part[1]] = sc = new BlockScale();
                        if (part[2] == "hp") sc.Hp = Num(value);
                        else if (part[2] == "damage") sc.Damage = Num(value);
                        else if (part[2] == "each") sc.Each = Num(value);
                        else if (part[2] == "most") sc.Most = (int)Num(value);
                        else throw new Exception("unknown " + key);
                        break;
                    }
                    if (key.StartsWith("tower."))
                    {
                        // tower.<flight id|boss>.<hp|damage|rise>=x: the Spire's block numbers (BlockData.Tower).
                        var part = key.Split('.');
                        if (!b.Tower.TryGetValue(part[1], out var ts)) b.Tower[part[1]] = ts = new BlockScale();
                        if (part[2] == "hp") ts.Hp = Num(value);
                        else if (part[2] == "damage") ts.Damage = Num(value);
                        else if (part[2] == "rise") ts.Rise = Num(value);
                        else throw new Exception("unknown " + key);
                        break;
                    }
                    if (key.StartsWith("picks"))
                    {
                        // picks=<file>: the builds the Spire bots carry, a line "pick <class> <floor> <k1,k2,k3> <special>" each (mode=tower search= prints them).
                        foreach (var line in System.IO.File.ReadAllLines(value))
                        {
                            var p = line.Trim().Split(' ');
                            if (p.Length != 5 || p[0] != "pick") continue;
                            var l = b.Classes[p[1]].Start.Clone();
                            l.Kinds = p[3].Split(',').ToList();
                            l.Special = p[4];
                            BlockMainBots.Picks[(p[1], int.Parse(p[2]))] = l;
                        }
                        break;
                    }
                    if (key.StartsWith("hits."))
                    {
                        // hits.<class>=x: the class's number on its own hits (BlockClass.Hits).
                        b.Classes[key.Substring(5)].Hits = Num(value);
                        break;
                    }
                    if (key.StartsWith("w."))
                    {
                        // w.<weapon id>.<number field>=value: a block weapon's own numbers (swing, power, strikes, odds ...).
                        var part = key.Split('.');
                        var wpn = b.Classes.Values.SelectMany(c => c.Weapons).FirstOrDefault(x => x.Id == part[1]) ?? throw new Exception("unknown weapon " + part[1]);
                        var wf = typeof(BlockWeapon).GetFields().FirstOrDefault(x => string.Equals(x.Name, part[2], StringComparison.OrdinalIgnoreCase)) ?? throw new Exception("unknown " + key);
                        if (wf.FieldType == typeof(int)) wf.SetValue(wpn, (int)Num(value));
                        else if (wf.FieldType == typeof(double)) wf.SetValue(wpn, Num(value));
                        else throw new Exception("not a number field: " + key);
                        break;
                    }
                    if (key.StartsWith("cast."))
                    {
                        string id = key.Substring(5);
                        if (!b.Fights.TryGetValue(id, out var enc)) b.Fights[id] = enc = new BlockEncounter();
                        enc.Cast = Num(value);
                        break;
                    }
                    if (key.StartsWith("tier") && key.Contains("."))
                    {
                        tierSets.Add((key, value));
                        break;
                    }
                    var f = typeof(BlockData).GetFields().FirstOrDefault(x => string.Equals(x.Name, key, StringComparison.OrdinalIgnoreCase));
                    if (f == null) throw new Exception("unknown " + key);
                    if (f.FieldType == typeof(int)) f.SetValue(b, (int)Num(value));
                    else if (f.FieldType == typeof(double)) f.SetValue(b, Num(value));
                    else throw new Exception("not a number field: " + key);
                    break;
            }
        }
        foreach (var (key, value) in tierSets)
        {
            var t = b.Roads[road].Tiers[int.Parse(key.Substring(4, key.IndexOf('.') - 4)) - 1];
            string part = key.Substring(key.IndexOf('.') + 1);
            if (part == "level") t.Level = int.Parse(value);
            else if (part == "hp") t.Hp = Num(value);
            else throw new Exception("unknown " + key);
        }
        BlockLoadout build = null;
        if (kinds != null || special != null || weapon != null || charms != null)
        {
            if (cls == null) throw new Exception("a build needs class=");
            build = b.Classes[cls].Start.Clone();
            if (kinds != null) build.Kinds = kinds.Split(',').ToList();
            if (special != null) build.Special = special;
            if (weapon != null) build.Weapon = weapon;
            if (charms != null) build.Charms = charms.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }
        // mode=main: the class's heroes carry this build (its books counted as found).
        if (build != null) BlockMainBots.Books = new System.Collections.Generic.Dictionary<string, BlockLoadout> { [cls] = build };
        Console.Write(mode == "smoke" ? BlockMainBots.Smoke()
            : mode == "main" ? BlockMainBots.Report(fights, seed == 30000 ? 40000 : seed, cls, drink)
            : mode == "tower" ? BlockMainBots.TowerReport(fights, seed == 30000 ? 50000 : seed, cls, flight, search)
            : mode == "fights" ? BlockBot.Report(roads)
            : mode == "drops" ? BlockDrops.Report(cls, tier, bot, roads, seed, csv, only, orders)
            : BlockBot.RoadReport(roads, road, cls, tier, bot, build, seed));
        return 0;
    }

    static double Num(string s) => double.Parse(s, CultureInfo.InvariantCulture);
}
