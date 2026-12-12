using System;
using System.Linq;
using Random = UnityEngine.Random;

namespace LootSort
{
    public static class BoardGenerator
    {
        public const int ShelfSize = 3;

        public sealed class Board
        {
            public readonly LootItem[] front, back;

            public Board(int capacity, int counter)
            {
                front = new LootItem[capacity + counter];
                back = new LootItem[capacity];
            }
        }

        public static Board Deal(StageTable table, int number,
            System.Collections.Generic.IEnumerable<LootItem> inventory = null, LootItem required = null,
            int counterMoves = 0)
        {
            var row = table.Get(number);
            var owned = (inventory ?? table.catalog.Where(i => i && i.available)).Where(i => i).Distinct().ToArray();
            int kinds = Math.Min(row.types, owned.Length);
            int capacity = row.shelves * ShelfSize;
            int visible = capacity - row.empty + row.counter;
            if (kinds < 1 || visible % ShelfSize != 0 || visible < kinds * ShelfSize ||
                row.empty < 1 || row.empty > capacity || row.counter < 0 ||
                (kinds == 1 && row.empty < row.shelves))
                throw new InvalidOperationException("Invalid Loot Sort stage or available catalog.");

            Shuffle(owned, owned.Length);
            if (required)
            {
                int index = Array.IndexOf(owned, required);
                if (index < 0) throw new InvalidOperationException("Required stock is not owned.");
                Swap(owned, 0, index);
            }

            // Start each plane in complete sale groups, then scramble their positions.
            var board = new Board(capacity, row.counter);
            var pool = new LootItem[visible];
            var hidden = new LootItem[row.BackCount];
            var positions = Enumerable.Range(0, capacity).ToArray();
            for (int i = 0; i < visible + hidden.Length; i += ShelfSize)
            {
                int group = i / ShelfSize;
                var item = owned[group < kinds ? group : Random.Range(0, kinds)];
                for (int j = 0; j < ShelfSize; j++)
                    if (i < visible) pool[i + j] = item;
                    else hidden[i - visible + j] = item;
            }

            for (int attempt = 0; attempt < 128; attempt++)
            {
                if (attempt >= 64 && counterMoves > 0 && row.counter % ShelfSize == 0)
                {
                    // Tight custom budgets can require selling directly from the counter.
                    for (int i = 0; i < visible; i++)
                        pool[i] = owned[(i / ShelfSize) % kinds];
                    Shuffle(pool, row.counter);
                }
                else Shuffle(pool, visible);
                Array.Clear(board.front, 0, capacity);
                Array.Copy(pool, row.counter, board.front, 0, capacity - row.empty);
                Array.Copy(pool, 0, board.front, capacity, row.counter);
                // After repeated failures reserve an empty work shelf.
                Shuffle(board.front, attempt < 12 || row.empty < ShelfSize ? capacity : capacity - ShelfSize);
                if (HasTriple(board.front, capacity)) continue;

                Array.Clear(board.back, 0, capacity);
                Shuffle(positions, capacity);
                Shuffle(hidden, hidden.Length);
                int n = 0;
                foreach (int slot in positions)
                    if (n < hidden.Length && board.front[slot]) board.back[slot] = hidden[n++];

                // Even a deliberately impossible test budget must allow the board to open.
                int limit = counterMoves > 0 ? Math.Max(row.counter, counterMoves) : 0;
                if (BoardSolution.TrySolve(board, counterMoves: limit)) return board;
            }
            throw new InvalidOperationException("No solvable deal for this stage configuration.");
        }

        static bool HasTriple(LootItem[] board, int capacity)
        {
            for (int i = 0; i < capacity; i += ShelfSize)
                if (board[i] && board[i] == board[i + 1] && board[i] == board[i + 2])
                    return true;
            return false;
        }

        static void Shuffle<T>(T[] items, int length)
        {
            for (int i = length - 1; i > 0; i--)
                Swap(items, i, Random.Range(0, i + 1));
        }

        static void Swap<T>(T[] items, int a, int b)
        {
            (items[a], items[b]) = (items[b], items[a]);
        }
    }
}
