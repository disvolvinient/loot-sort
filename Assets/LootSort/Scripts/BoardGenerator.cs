using System;
using System.Linq;
using Random = UnityEngine.Random;

namespace LootSort
{
    public static class BoardGenerator
    {
        public const int ShelfSize = 3;

        public static LootItem[] Deal(StageTable table, int number,
            System.Collections.Generic.IEnumerable<LootItem> inventory = null, LootItem required = null)
        {
            var row = table.Get(number);
            var owned = (inventory ?? table.catalog.Where(i => i && i.available)).Distinct().ToArray();
            int kinds = Math.Min(row.types, owned.Length);
            int capacity = row.shelves * ShelfSize;
            int count = capacity - row.empty + row.counter;
            if (kinds < 1 || count % ShelfSize != 0 || count < kinds * ShelfSize ||
                row.empty < 0 || row.empty > capacity || row.counter < 0 ||
                (kinds == 1 && row.empty < row.shelves))
                throw new InvalidOperationException("Invalid Loot Sort stage or available catalog.");

            Shuffle(owned, owned.Length);
            if (required)
            {
                int index = Array.IndexOf(owned, required);
                if (index < 0) throw new InvalidOperationException("Required stock is not owned.");
                Swap(owned, 0, index);
            }
            var board = new LootItem[capacity + row.counter];
            var pool = new LootItem[count];
            // Start with complete triples, including the stock reserved for the counter.
            for (int i = 0; i < count; i += ShelfSize)
            {
                int group = i / ShelfSize;
                var item = owned[group < kinds ? group : Random.Range(0, kinds)];
                for (int j = 0; j < ShelfSize; j++) pool[i + j] = item;
            }

            // Select the counter from occupied cells only. Keep all blanks on shelves.
            do
            {
                Shuffle(pool, count);
                Array.Clear(board, 0, capacity);
                Array.Copy(pool, row.counter, board, 0, capacity - row.empty);
                Array.Copy(pool, 0, board, capacity, row.counter);
                Shuffle(board, capacity);
            } while (HasTriple(board, capacity));
            return board;
        }

        static bool HasTriple(LootItem[] board, int capacity)
        {
            for (int i = 0; i < capacity; i += ShelfSize)
                if (board[i] && board[i] == board[i + 1] && board[i] == board[i + 2])
                    return true;
            return false;
        }

        static void Shuffle(LootItem[] items, int length)
        {
            for (int i = length - 1; i > 0; i--)
                Swap(items, i, Random.Range(0, i + 1));
        }

        static void Swap(LootItem[] items, int a, int b)
        {
            (items[a], items[b]) = (items[b], items[a]);
        }
    }
}
