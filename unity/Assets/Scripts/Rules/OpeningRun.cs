using System;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>One repeatable fight per landscape. Each group must fall before the next can be hit.</summary>
    public sealed class OpeningRun
    {
        public readonly string Name, Art;
        public readonly uint Seed;
        readonly string[] enemies;
        public const int Pack = 3;
        public int Waves => enemies.Length / Pack;

        public static readonly OpeningRun Wood = new OpeningRun("Thornwood", "bg_wave_wood", 556,
            "thornback_boar", "mossling", "mossling",
            "bramble_bandit", "thornback_boar", "hedge_pixie",
            "barkshell_beetle", "bramble_bandit", "thornback_boar");
        public static readonly OpeningRun Bridge = new OpeningRun("The bridge", "bg_wave_bridge", 811,
            "bramble_bandit", "thornback_boar", "bramble_bandit",
            "ash_imp", "barkshell_beetle", "mossling",
            "hedge_troll", "ash_imp", "bramble_bandit");

        OpeningRun(string name, string art, uint seed, params string[] order)
        {
            Name = name;
            Art = art;
            Seed = seed;
            enemies = order;
        }

        public BlockFight Start()
        {
            var hero = BlockFight.Starter("mage");
            hero.Data.Equipment["weapon"] = hero.MakeGear("heartwood_staff");
            var book = BlockBooks.Find("mage", "frost");
            if (!BlockBooks.Owns(hero, book)) BlockBooks.State(hero).Found.Add(book.Id);
            if (!BlockBooks.Place(hero, book.Id, 3)) throw new InvalidOperationException(book.Id);
            hero.RestoreFull();
            // Tune a copy. Nothing on the player's map, including the monster database, changes.
            var chain = enemies.Select(id =>
            {
                var monster = Db.Monster(id).Clone();
                monster.Hp = Math.Round(monster.Hp * 2.4);
                return monster;
            }).ToArray();
            return new BlockFight(hero, BlockMain.Build(hero), chain,
                new Mulberry32(Seed), board: true, openingRun: this);
        }
    }
}
