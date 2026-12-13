using System.Collections.Generic;

namespace LootSort
{
    // Construct a witness, not an exhaustive search. Discard deals without a witness.
    public sealed class BoardSolution
    {
        readonly LootItem[] front, back;
        readonly List<(int from, int to)> moves;
        int Capacity => back.Length;

        BoardSolution(BoardGenerator.Board board, List<(int, int)> trace)
        {
            front = (LootItem[])board.front.Clone();
            back = (LootItem[])board.back.Clone();
            moves = trace;
        }

        int steps, budget;
        public static bool TrySolve(BoardGenerator.Board board, List<(int from, int to)> trace = null, int counterMoves = 0)
        {
            trace?.Clear();
            return new BoardSolution(board, trace) { budget = counterMoves }.Solve();
        }

        bool Solve()
        {
            for (int step = 0; step < 2 * (front.Length + Capacity); step++)
            {
                int empty = 0;
                for (int i = 0; i < Capacity; i++) if (!front[i]) empty++;
                if (empty == Capacity && System.Array.TrueForAll(front, item => !item))
                    return System.Array.TrueForAll(back, item => !item);
                if (empty == 0) return false;

                if (empty < 3)
                {
                    if (!CompletePartial()) return false;
                    continue;
                }

                // Prioritize covered shelves, then counter throughput and short moves.
                int row = -1, best = -1, counterTake = 0;
                LootItem triple = null;
                for (int i = 0; i < front.Length; i++)
                {
                    var item = front[i];
                    if (!item || System.Array.IndexOf(front, item) != i || !Available(item)) continue;
                    int counter = 0;
                    for (int j = Capacity; j < front.Length; j++)
                        if (front[j] == item) counter++;
                    for (int r = 0; r < Capacity; r += 3)
                    {
                        int coverage = 0, keep = 0, remove = 0;
                        for (int j = r; j < r + 3; j++)
                        {
                            if (back[j]) coverage++;
                            if (front[j] == item) keep++;
                            else if (front[j]) remove++;
                        }
                        // A sale frees only the cells that have no rear item.
                        // Keep an anchor item to avoid revealing a new row while preparing a sale.
                        if (coverage > 0 && keep == 0) continue;
                        int take = System.Math.Min(System.Math.Min(3 - keep, counter), empty - coverage);
                        if (take < 3 - keep && take < counter)
                        {
                            int visible = 0;
                            for (int j = 0; j < Capacity; j++) if (front[j] == item) visible++;
                            if (visible + take < 3) continue;
                        }
                        int score = (coverage > 0 ? 100 : 0) + coverage + 6 - remove + keep;
                        if (budget > 0)
                        {
                            score += take * 8;
                            // A ready counter triple costs exactly three moves and leaves this row reusable.
                            if (take == 3 && coverage == 0 && remove == 0) score += 200;
                        }
                        if (score <= best) continue;
                        best = score;
                        counterTake = take;
                        row = r;
                        triple = item;
                    }
                }
                if (!triple) return false;
                for (int i = row; i < row + 3; i++)
                    if (front[i] && front[i] != triple)
                        for (int j = 0; j < Capacity; j++)
                            if (j / 3 != row / 3 && !front[j]) { Move(i, j); break; }
                int needed = 0;
                for (int i = row; i < row + 3; i++) if (!front[i]) needed++;
                for (int i = row; i < row + 3 && needed > 0; i++)
                    if (!front[i])
                    {
                        if (!Fill(i, triple, counterTake-- > 0)) return false;
                        needed--;
                    }
            }
            return false;
        }

        bool Available(LootItem item)
        {
            int count = 0;
            foreach (var value in front)
                if (value == item && ++count == 3) return true;
            return false;
        }

        bool CompletePartial()
        {
            for (int row = 0; row < Capacity; row += 3)
            {
                LootItem item = null;
                bool mixed = false;
                for (int i = row; i < row + 3; i++)
                {
                    if (!front[i]) continue;
                    if (item && item != front[i]) mixed = true;
                    item = front[i];
                }
                if (!item || mixed || !Available(item)) continue;
                int vacancies = 0;
                for (int i = row; i < row + 3; i++)
                    if (!front[i]) vacancies++;
                for (int i = row; i < row + 3 && vacancies > 0; i++)
                {
                    if (front[i]) continue;
                    if (!Fill(i, item)) return false;
                    vacancies--;
                }
                return true;
            }
            return false;
        }

        bool Fill(int target, LootItem item, bool useCounter = true)
        {
            if (useCounter)
                for (int i = Capacity; i < front.Length; i++)
                    if (front[i] == item)
                    {
                        if (budget > 0 && steps >= budget) return false;
                        Move(i, target);
                        return true;
                    }
            // Prefer a source whose last front item is not covering another layer.
            int fallback = -1;
            for (int i = 0; i < Capacity; i++)
                if (i / 3 != target / 3 && front[i] == item)
                {
                    int row = i / 3 * 3;
                    if ((back[row] || back[row+1] || back[row+2]) &&
                        !front[row+(i+1)%3] && !front[row+(i+2)%3])
                    {
                        fallback = i;
                        continue;
                    }
                    Move(i, target);
                    return true;
                }
            if (fallback < 0) return false;
            Move(fallback, target);
            return true;
        }

        void Move(int source, int target)
        {
            moves?.Add((source, target));
            steps++;
            front[target] = front[source];
            front[source] = null;
            Sell(target / 3 * 3);
            if (source >= Capacity) return;
            int row = source / 3 * 3;
            if (front[row] || front[row + 1] || front[row + 2]) return;
            for (int i = row; i < row + 3; i++) Pop(i);
            Sell(row);
        }

        void Pop(int i)
        {
            front[i] = i < Capacity ? back[i] : null;
            if (i < Capacity) back[i] = null;
        }

        void Sell(int row)
        {
            while (front[row] && front[row] == front[row + 1] && front[row] == front[row + 2])
                for (int i = row; i < row + 3; i++) Pop(i);
        }
    }
}
