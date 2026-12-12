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
                if (empty == Capacity && System.Array.TrueForAll(front, item => !item)) return true;
                if (empty == 0) return false;

                // A shallow row can always be evacuated when there are three vacancies.
                int row = -1;
                if (empty >= 3)
                {
                    for (int i = 0; i < Capacity; i += 3)
                    {
                        if (back[i] || back[i + 1] || back[i + 2]) continue;
                        row = i;
                        if (!front[i] && !front[i + 1] && !front[i + 2]) break;
                    }
                }
                if (row >= 0)
                {
                    for (int i = row; i < row + 3; i++)
                        if (front[i])
                            for (int j = 0; j < Capacity; j++)
                                if (j / 3 != row / 3 && !front[j]) { Move(i, j); break; }
                    // Prefer exposing buried stock before consuming the counter.
                    LootItem triple = null;
                    for (int i = 0; i < front.Length; i++)
                    {
                        if (!front[i] || !Available(front[i])) continue;
                        triple = front[i];
                        if (i < Capacity && back[i]) break;
                    }
                    if (budget > 0)
                        for (int i = Capacity; i < front.Length; i++)
                            if (front[i] && Available(front[i])) { triple = front[i]; break; }
                    if (!triple) return false;
                    for (int j = row; j < row + 3; j++)
                        if (!Fill(j, triple)) return false;
                }
                else if (!CompletePartial()) return false;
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

        bool Fill(int target, LootItem item)
        {
            if (budget > 0)
                for (int i = Capacity; i < front.Length; i++)
                    if (front[i] == item)
                    {
                        if (steps >= budget) return false;
                        Move(i, target);
                        return true;
                    }
            for (int i = 0; i < front.Length; i++)
                if (i / 3 != target / 3 && front[i] == item)
                {
                    Move(i, target);
                    return true;
                }
            return false;
        }

        void Move(int source, int target)
        {
            moves?.Add((source, target));
            steps++;
            front[target] = front[source];
            Pop(source);
            if (source < Capacity) Sell(source / 3 * 3);
            Sell(target / 3 * 3);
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
