using System.Collections.Immutable;
using System.Diagnostics;
using System.Drawing;
using HGC.AOC.Common;

namespace HGC.AOC._2026._09;

public class Part2 : ISolution
{
    const bool SaveVisualisation = false;
    readonly Stopwatch stopwatch = new();
    readonly List<FailedAttempt> failedAttempts = [];
    ProgressReporter Progress;
    int UndefinedCount;

    public object? Answer(ProgressReporter progress)
    {
        Progress = progress;
        stopwatch.Restart();
        failedAttempts.Clear();
        var board = this.ReadInputLines()
            .Select(line =>
            {
                var row = new BoardRow(line.Length, stopwatch);
                for (var i = 0; i < line.Length; ++i)
                {
                    row[i] = line[i];
                }

                return row;
            }).ToList();
        var parsedAt = stopwatch.ElapsedTicks;

        UndefinedCount = board.Sum(r => r.CountIf('.'));
        Expand(board, CompleteConstrained);
        var expandedAt = stopwatch.ElapsedTicks;

        var undefinedPoints = new HashSet<Point>();

        for (var y = 0; y < board.Count; ++y)
        {
            for (var x = 0; x < board[y].Count; ++x)
            {
                if (board[y][x] == '.')
                {
                    undefinedPoints.Add(new Point(x, y));
                }
            }
        }
        
        var regions = new List<HashSet<Point>>();
        while (undefinedPoints.Count > 0)
        {
            var region = new HashSet<Point>();
            var seed = undefinedPoints.First();
            undefinedPoints.Remove(seed);
            var frontier = new List<Point> { seed };
            while (frontier.Count > 0)
            {
                var newFrontier = new List<Point>();
                foreach (var point in frontier)
                {
                    region.Add(point);
                    foreach (var neighbour in GetNeighbours(point, board))
                    {
                        if (undefinedPoints.Contains(neighbour))
                        {
                            undefinedPoints.Remove(neighbour);
                            newFrontier.Add(neighbour);
                        }
                    }
                }

                frontier = newFrontier;
            }
            

            regions.Add(region);
        }
        
        var regionEnumerations = new List<RegionEnumeration>();
        var regionCompletions =
            regions.Select(r =>
                {
                    var startedAt = stopwatch.ElapsedTicks;
                    var completions = Completions(r, board, ImmutableDictionary<Point, char>.Empty).ToList();
                    regionEnumerations.Add(new RegionEnumeration(startedAt, stopwatch.ElapsedTicks, r));
                    return completions;
                })
                .OrderBy(c => c.Count).ToList();
        
        var enumeratedAt = stopwatch.ElapsedTicks;
        
        for (var maxLength = 16; regionCompletions.Any(c => c.Count > 1); maxLength *= 2)
        {
            for (var i = 0; i < regionCompletions.Count; ++i)
            {
                var currentCompletions = regionCompletions[i].Count;
                if (currentCompletions == 1)
                {
                    continue;
                }

                regionCompletions[i] =
                    regionCompletions[i].Where(c => !CausesLoop(c, board, maxLength)).ToList();
                if (regionCompletions[i].Count == 1)
                {
                    foreach (var entry in regionCompletions[i][0])
                    {
                        board[entry.Key.Y][entry.Key.X] = entry.Value;
                    }
                    var defined = UndefinedCount - board.Sum(r => r.CountIf('.'));
                    Progress.Report(defined.ToString(), defined, UndefinedCount);
                }
            }
            
        }

        if (SaveVisualisation)
        {
            var solvedAt = stopwatch.ElapsedTicks;
            Visualisation.Save(board, regionEnumerations, failedAttempts,
            [
                ("PARSE INPUT", parsedAt, SlowdownFactor: 2700, PauseAfter: true),
                ("COMPLETE CONSTRAINED CELLS", expandedAt, SlowdownFactor: 900, PauseAfter: true),
                ("ENUMERATE OPTIONS TO COMPLETE EACH REGION", enumeratedAt, SlowdownFactor: 33, PauseAfter: false),
                ("ELIMINATE OPTIONS CAUSING LOOPS", solvedAt, SlowdownFactor: 100, PauseAfter: false)
            ]);
        }

        return PrintTime(board);
    }

    bool CausesLoop(
        IDictionary<Point, char> completion,
        List<BoardRow> board,
        int maxLength)
    {
        var tested = new HashSet<(Point, Point)>();
        
        bool PathFormsLoop(Point curr, Point prev, ImmutableList<Point> visited)
        {
            if (visited.Count > maxLength)
            {
                return false;
            }

            if (!tested.Add((curr, prev)))
            {
                return false;
            }
            
            var value = completion.ContainsKey(curr) ? completion[curr] : board[curr.Y][curr.X];
            if (value == '.')
            {
                return false;
            }

            var next = GetNext(curr, prev, value);
            if (visited.Contains(next))
            {
                if (SaveVisualisation)
                {
                    // Don't count the cost of recording the attempt
                    stopwatch.Stop();
                    failedAttempts.Add(new FailedAttempt(
                        stopwatch.ElapsedTicks, completion, visited.Add(curr)));
                    stopwatch.Start();
                }
                return true;
            }
            return PathFormsLoop(next, curr, visited.Add(curr));
        }
        
        foreach (var cell in completion)
        {
            foreach (var direction in GetNext(cell.Key, cell.Value))
            {
                if (PathFormsLoop(
                        direction, 
                        cell.Key, 
                        new List<Point> { cell.Key }.ToImmutableList()))
                {
                    return true;
                }
            }
        }

        return false;
    }

    static IEnumerable<Point> GetNext(Point p, char c)
    {
        return c switch
        {
            '|' => [p with {Y = p.Y - 1}, p with { Y = p.Y + 1 }],
            '-' => [p with {X = p.X - 1}, p with { X = p.X + 1 }],
            'F' => [p with {X = p.X + 1}, p with { Y = p.Y + 1 }],
            '7' => [p with {X = p.X - 1}, p with { Y = p.Y + 1 }],
            'L' => [p with {X = p.X + 1}, p with { Y = p.Y - 1 }],
            'J' => [p with {X = p.X - 1}, p with { Y = p.Y - 1 }],
        };
    }
    
    static Point GetNext(Point p, Point last, char c)
    {
        return c switch
        {
            '|' => last.Y == p.Y - 1 ? p with { Y = p.Y + 1 } : p with { Y = p.Y - 1},
            '-' => last.X == p.X - 1 ? p with { X = p.X + 1 } : p with { X = p.X - 1},
            'F' => last.X == p.X + 1 ? p with { Y = p.Y + 1 } : p with { X = p.X + 1},
            '7' => last.X == p.X - 1 ? p with { Y = p.Y + 1 } : p with { X = p.X - 1},
            'L' => last.X == p.X + 1 ? p with { Y = p.Y - 1 } : p with { X = p.X + 1},
            'J' => last.X == p.X - 1 ? p with { Y = p.Y - 1 } : p with { X = p.X - 1},
        };
    }
    
    IEnumerable<Point> GetNeighbours(Point p, List<BoardRow> board)
    {
        if (p.Y > 0)
        {
            yield return p with { Y = p.Y - 1 };
        }

        if (p.X < board[p.Y].Count - 1)
        {
            yield return p with { X = p.X + 1 };
        }

        if (p.Y < board.Count - 1)
        {
            yield return p with { Y = p.Y + 1 };
        }
        
        if (p.X > 0)
        {
            yield return p with { X = p.X - 1 };
        }
    }

    IEnumerable<IDictionary<Point, char>> Completions(
        HashSet<Point> region,
        List<BoardRow> board,
        ImmutableDictionary<Point, char> partial)
    {
        if (partial.Count == region.Count)
        {
            yield return partial;
            yield break;
        }

        var point = region.First(p => !partial.ContainsKey(p));
        foreach (var option in PossibleValues(
                     point.X,
                     point.Y,
                     board[0].Count,
                     board.Count,
                     (lx, ly) => partial
                         .GetValueOrDefault(new Point(lx, ly), board[ly][lx])
                 ))
        {
            foreach (var completion in Completions(
                         region,
                         board,
                         partial.Add(point, option)))
            {
                yield return completion;
            }
        }
    }

    bool Expand(List<BoardRow> board, Func<List<BoardRow>, int, int, bool> updateCell)
    {
        bool updated;
        bool anyUpdated = false;
        do
        {
            updated = false;
            for (var y = 0; y < board.Count; ++y)
            {
                for (var x = 0; x < board[0].Count; ++x)
                {
                    if (board[y][x] != '.')
                    {
                        continue;
                    }
                    updated |= updateCell(board, x, y);
                }
            }

            anyUpdated |= updated;
            var defined = UndefinedCount - board.Sum(r => r.CountIf('.'));
            Progress.Report(defined.ToString(), defined, UndefinedCount);
        } while (updated);

        return anyUpdated;
    }
    
    bool CompleteConstrained(List<BoardRow> board, int x, int y)
    {
        var candidates = PossibleValues(x, y, board);
        if (candidates.Length > 1)
        {
            return false;
        }

        board[y][x] = candidates.Single();
        return true;
    }

    static readonly char[][] PossibleValuesLookup = ToBitwiseLookup("|-F7LJ");

    static char[][] ToBitwiseLookup(string possibleValues)
    {
        var lookup = new char[2 << possibleValues.Length][];
        for (var i = 0; i < 1 << possibleValues.Length; ++i)
        {
            var item = new List<char>();
            for (var j = 0; j < possibleValues.Length; ++j)
            {
                if ((i & (1 << j)) != 0)
                {
                    item.Add(possibleValues[j]);
                }
            }

            lookup[i] = item.ToArray();
        }

        return lookup;
    }

    char[] PossibleValues(
        int x, int y, List<BoardRow> board)
    {
        return PossibleValues(
            x,
            y,
            board[0].Count,
            board.Count,
            (lx, ly) => board[ly][lx]);
    }

    char[] PossibleValues(
        int x, int y, int w, int h, Func<int, int, char> getAt)
    {
        byte possibleValuesMask = 0b111111;
        
        if (x == 0 || "#|7J".Contains(getAt(x - 1, y))) {
            possibleValuesMask &= 0b010101;
        }
        if (x > 0 && "-FL".Contains(getAt(x - 1, y)))
        {
            possibleValuesMask &= 0b101010;
        }
        
        if (x == w - 1 || "#|FL".Contains(getAt(x + 1, y)))
        {
            possibleValuesMask &= 0b101001;
        }
        
        if (x < w - 1 && "-J7".Contains(getAt(x + 1, y)))
        {
            possibleValuesMask &= 0b010110;
        }
        
        if (y == 0 || "#-JL".Contains(getAt(x, y - 1)))
        {
            possibleValuesMask &= 0b001110;
        }
        if (y > 0 && "|F7".Contains(getAt(x, y - 1)))
        {
            possibleValuesMask &= 0b110001;
        }
        
        if (y == h - 1 || "#-F7".Contains(getAt(x, y + 1)))
        {
            possibleValuesMask &= 0b110010;
        }
        
        if (y < h - 1 && "|JL".Contains(getAt(x, y + 1)))
        {
            possibleValuesMask &= 0b001101;
        }

        return PossibleValuesLookup[possibleValuesMask];
    }

    long PrintTime(List<BoardRow> board)
    {
        long total = 0;
        for (var y = 0; y < board.Count; ++y)
        {
            for (var x = 0; x < board[y].Count; ++x)
            {
                var positionFactor = 1 + (1 * y) + (1000 * x);
                total += positionFactor * board[y][x] switch
                {
                    '|' => 2,
                    '-' => 3,
                    'F' => 5,
                    '7' => 7,
                    'L' => 11,
                    'J' => 13,
                    _ => 0
                };
            }
        }

        return total;
    }

    internal record RegionEnumeration(
        long StartedAt, long CompletedAt, IReadOnlyCollection<Point> Region);

    internal record FailedAttempt(
        long Timestamp, IDictionary<Point, char> Completion, IReadOnlyCollection<Point> Visited);

    internal class BoardRow(int length, Stopwatch stopwatch)
    {
        readonly char[] values = new char[length];
        readonly long[] timestamps = new long[length];

        public char this[int i]
        {
            get => values[i];
            set {
                values[i] = value;
                timestamps[i] = stopwatch.ElapsedTicks;
            }
        }

        public long GetTimestamp(int i) => timestamps[i];

        public int CountIf(char value)
        {
            return values.Count(c => c == value);
        }
        
        public int Count => length;
    }
}
