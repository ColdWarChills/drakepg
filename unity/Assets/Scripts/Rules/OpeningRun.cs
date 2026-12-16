using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>
    /// One repeatable stage of the opening: a stream of monsters (src/data/blocks.ts `stream`, BlockData.Stream) against a fixed
    /// mage. The two objects stay the same for the whole run (the screen keys on them); their numbers are read from the data
    /// at Start, so a reloaded Db is always the one used.
    /// </summary>
    public sealed class OpeningRun
    {
        public readonly string Key;
        public static readonly OpeningRun Wood = new OpeningRun("wood");
        public static readonly OpeningRun Bridge = new OpeningRun("bridge");

        OpeningRun(string key) => Key = key;

        public BlockStream Stream => Db.Data.Blocks.Stream;
        public BlockStreamStage Def => Stream.Stages[Key];
        public string Name => Def.Name;
        public string Art => Def.Art;
        public uint Seed => Def.Seed;

        /// <summary>One monster of the roster as it sets out: a small one or not, and its seconds after the one before it.</summary>
        public sealed class Spawn
        {
            public MonsterDef Def;
            public bool Small;
            /// <summary>Seconds after the one before it sets out (its pack's gap, or the stream's Every for a new group).</summary>
            public double Gap;
            public double CastScale = 1;
            /// <summary>Its place in the roster (0 the first).</summary>
            public int Index;
        }

        /// <summary>The roster as monsters, tuned copies (nothing in the monster database changes): HP from the data, a small one's blow lighter.</summary>
        public List<Spawn> Roster()
        {
            var s = Stream;
            var list = new List<Spawn>();
            foreach (var g in Def.Roster)
            {
                if (g.Big != null)
                {
                    var m = Db.Monster(g.Big).Clone();
                    m.Hp = g.Hp;
                    m.Attacks = Scaled(m.Attacks, Def.Hit);
                    list.Add(new Spawn { Def = m, Gap = g.Gap ?? s.Every, Index = list.Count });
                    continue;
                }
                for (int i = 0; i < g.Small.Count; i++)
                {
                    var m = Db.Monster(g.Small[i]).Clone();
                    m.Hp = g.Hps[i];
                    // a light blow
                    m.Attacks = Scaled(m.Attacks, s.SmallHit);
                    list.Add(new Spawn { Def = m, Small = true, Gap = i == 0 ? g.Gap ?? s.Every : s.PackGap, Index = list.Count });
                }
            }
            return list;
        }

        // New copies with their power scaled (a clone of a monster is memberwise: the list would be shared).
        static List<MonsterAttack> Scaled(List<MonsterAttack> attacks, double scale) => attacks.ConvertAll(x =>
        {
            var c = x.Clone();
            c.Power *= scale;
            return c;
        });

        public static Player NewMage()
        {
            var hero = Player.CreateNew(Db.Class("mage").Name, "mage");
            hero.Data.Equipment["body"] = hero.MakeGear(hero.ClassDef.Armor);
            hero.Data.Equipment["weapon"] = hero.MakeGear("heartwood_staff");
            var book = BlockBooks.Find("mage", "frost");
            if (!BlockBooks.Owns(hero, book)) BlockBooks.State(hero).Found.Add(book.Id);
            if (!BlockBooks.Place(hero, book.Id, 3)) throw new InvalidOperationException(book.Id);
            hero.RestoreFull();
            return hero;
        }

        public bool Cleared(Player hero) => hero.Data.Prizes.Contains("opening:" + Key);

        // A stage runs on a copy. Town equipment and choices travel with the player, damage and
        // potion use stay in the attempt. A retry can never roll a save back.
        public BlockFight Start(Player player = null)
        {
            if (player != null && this == Bridge && !Wood.Cleared(player))
                throw new InvalidOperationException("Clear Thornwood first.");
            var hero = player == null ? NewMage() : SaveFile.Read(SaveFile.Write(player));
            // A standalone bridge preview starts at the same level as a first clear of the woods.
            if (player == null && this == Bridge) hero.AddXp(Wood.Roster().Sum(s => s.Def.Xp));
            hero.RestoreFull();
            var roster = Roster();
            var chain = roster.ConvertAll(x => x.Def);
            return new BlockFight(hero, BlockMain.Build(hero), chain, new Mulberry32(Seed), board: true, openingRun: this, spawns: roster);
        }

        // A roster pays its monsters' XP and midpoint gold once. Use the same owed pick as a map boss
        // so closing the game between the win and the book selection loses nothing.
        public (double xp, double gold, int levels, bool book) Collect(Player hero, BlockFight fight)
        {
            if (fight.RunStage != this || !fight.Won || Cleared(hero) || (this == Bridge && !Wood.Cleared(hero)))
                return default;
            hero.Data.Prizes.Add("opening:" + Key);
            fight.Battle.Spells?.Award(hero);
            double xp = fight.Chain.Sum(m => m.Xp);
            double gold = JsMath.Round(fight.Chain.Sum(m => (m.Gold[0] + m.Gold[1]) / 2));
            int levels = hero.AddXp(xp);
            bool book = BlockBooks.Offered(hero).Count > 0;
            double fallback = BlockBooks.PickGold(fight.Chain.Last());
            if (book) BlockBooks.Owe(hero, fallback);
            else gold += fallback;
            hero.Data.Gold += gold;
            if (this == Wood)
            {
                hero.Data.Location = Db.Data.TownStart.Clone();
                hero.Data.LastTown = hero.Data.Location.RoomId;
                // The first book comes from the clear. Space the free level books as in town.
                hero.Data.BookWait = Db.B.Books.LevelWait;
            }
            else Books.WonFight(hero);
            hero.RestoreFull();
            return (xp, gold, levels, book);
        }
    }
}
