using System;
using System.Collections.Generic;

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

        public BlockFight Start()
        {
            var hero = BlockFight.Starter("mage");
            hero.Data.Equipment["weapon"] = hero.MakeGear("heartwood_staff");
            var book = BlockBooks.Find("mage", "frost");
            if (!BlockBooks.Owns(hero, book)) BlockBooks.State(hero).Found.Add(book.Id);
            if (!BlockBooks.Place(hero, book.Id, 3)) throw new InvalidOperationException(book.Id);
            hero.RestoreFull();
            var roster = Roster();
            var chain = roster.ConvertAll(x => x.Def);
            return new BlockFight(hero, BlockMain.Build(hero), chain, new Mulberry32(Seed), board: true, openingRun: this, spawns: roster);
        }
    }
}
