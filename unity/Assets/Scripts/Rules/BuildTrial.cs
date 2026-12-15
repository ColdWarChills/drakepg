using System;
using System.Linq;

namespace Drakepg.Rules
{
    // A repeatable demonstration with the real gear, loadout and enemy. No Session,
    // map rewards or save calls. The opening is staged, then the normal bag takes over.
    public sealed class BuildTrial
    {
        public readonly string ClassId, ItemId;
        public readonly BlockMove Book;
        public readonly BlockLink Link;
        public readonly string Opener;
        readonly int[] blocks;

        public BuildTrial(string cls, string item)
        {
            ClassId = cls;
            ItemId = item;
            Book = BlockBooks.Find(cls, cls == "warrior" ? "bash" : cls == "mage" ? "frost" : "knives");
            Link = BlockLink.For(Db.Item(item));
            var shelf = Db.Data.Blocks.Classes[cls];
            var first = shelf.Kind(shelf.Start.Kinds[0]).Name;
            var second = shelf.Kind(shelf.Start.Kinds[1]).Name;
            string book = Book.Name;
            (blocks, Opener) = Link.Rule switch
            {
                "relay" => (new[] {1,1,1,3,2,2}, $"{first} x3, then {book}"),
                "root" => (new[] {1,1,3,2,1,2}, $"{first} x2, then {book}"),
                "pinch" => (new[] {1,3,1,2,1,2}, $"Play {book} between two {first} blocks"),
                "parry" => (new[] {1,3,2,1,2,1}, $"Defend just before impact, then {book}"),
                "arc" => (new[] {1,2,3,1,2,1}, $"{first}, then {second}, then {book}"),
                "shed" => (shelf.Special(shelf.Start.Special).Pattern.Concat(new[] {3,2,1}).ToArray(),
                    $"Fire {shelf.Special(shelf.Start.Special).Name}, then {book}"),
                "mirror" => (new[] {3,2,1,2,1,3}, $"Play {book} on the left edge"),
                "gale" => (new[] {1,1,2,2,3,1}, $"{first} x2, then {second} x2, then {book}"),
                "last" => (new[] {1,1,2,2,3,1}, $"Clear both pairs quickly, then {book}"),
                _ => throw new ArgumentException(item)
            };
        }

        public BlockFight Start()
        {
            var p = BlockFight.Starter(ClassId);
            p.Data.Equipment["weapon"] = p.MakeGear(ItemId);
            if (!BlockBooks.Owns(p, Book)) BlockBooks.State(p).Found.Add(Book.Id);
            if (!BlockBooks.Place(p, Book.Id, 3)) throw new InvalidOperationException(Book.Id);
            p.RestoreFull();
            var fight = new BlockFight(p, BlockMain.Build(p), new[] { Db.Monster("bog_lurker") },
                new Mulberry32(7181), Link.Rule == "shed", "bog_hollow");
            fight.DealTrial(blocks);
            // Give a first-time player enough time to read both pairs.
            if (Link.Rule == "last") fight.Drop = -fight.DropTime;
            return fight;
        }
    }

    public sealed partial class BlockFight
    {
        internal void DealTrial(int[] openingRow)
        {
            row.Clear();
            row.AddRange(openingRow);
        }
    }
}
