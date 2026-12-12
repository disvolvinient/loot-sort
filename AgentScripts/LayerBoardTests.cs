using System;
using System.Collections.Generic;
using System.Linq;
using LootSort;
using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

public static class LayerBoardTests
{
    public static string Run()
    {
        var table = AssetDatabase.LoadAssetAtPath<StageTable>("Assets/LootSort/Data/Stages.asset");
        var state = Random.state;
        var report = new List<string>();
        try
        {
            Random.InitState(351739);
            for (int stage = 1; stage <= table.stages.Length; stage++)
            {
                int steps = 0;
                for (int n = 0; n < 500; n++)
                {
                    var row = table.Get(stage);
                    var owned = table.catalog.Take(Math.Min(4 + stage, table.catalog.Length)).ToArray();
                    var required = n % 2 == 0 ? owned.Last() : null;
                    var board = BoardGenerator.Deal(table, stage, owned, required, row.counterMoves);
                    int capacity = row.shelves * 3;
                    void Check(bool valid, string message)
                    {
                        if (!valid) throw new Exception($"Stage {stage}, deal {n}: {message}");
                    }
                    Check(board.back.Length == capacity && board.front.Length == capacity + row.counter, "size");
                    Check(board.front.Take(capacity).Count(i => !i) == row.empty, "empty fronts");
                    Check(board.front.Skip(capacity).All(i => i), "counter");
                    Check(board.back.Count(i => i) == row.BackCount, "depth");
                    var items = board.front.Concat(board.back).Where(i => i).GroupBy(i => i).ToArray();
                    Check(items.Length == row.types && items.All(g => owned.Contains(g.Key) && g.Count() % 3 == 0), "pool");
                    Check(!required || board.front.Contains(required), "new stock");

                    // Replay the witness with independent FIFO slots and a global sale scan.
                    var cells = board.front.ToArray();
                    var rear = board.back.ToArray();
                    for (int i = 0; i < capacity; i++) Check(!rear[i] || cells[i], "hidden under empty");
                    bool Match(int i) => cells[i] && cells[i] == cells[i+1] && cells[i] == cells[i+2];
                    for (int i = 0; i < capacity; i += 3) Check(!Match(i), "initial match");
                    var moves = new List<(int from, int to)>();
                    Check(BoardSolution.TrySolve(board, moves, row.counterMoves), "no solution");
                    Check(moves.FindLastIndex(m => m.from >= capacity) < row.counterMoves, "counter deadline");
                    foreach (var move in moves)
                    {
                        Check(move.to < capacity && !cells[move.to] && cells[move.from], "illegal move");
                        cells[move.to] = cells[move.from];
                        cells[move.from] = null;
                        for (int i = 0; i < capacity; i += 3)
                            while (Match(i) || (!cells[i] && !cells[i+1] && !cells[i+2] &&
                                (rear[i] || rear[i+1] || rear[i+2])))
                            {
                                Array.Copy(rear, i, cells, i, 3);
                                Array.Clear(rear, i, 3);
                            }
                    }
                    Check(cells.All(c => !c) && rear.All(c => !c), "unsold");
                    steps += moves.Count;
                }
                report.Add($"S{stage}: 500 solved, {steps} moves");
            }
            return string.Join(" / ", report);
        }
        finally { Random.state = state; }
    }
}
