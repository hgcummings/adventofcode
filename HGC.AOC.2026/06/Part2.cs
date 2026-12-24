using HGC.AOC.Common;

namespace HGC.AOC._2026._06;

public class Part2 : ISolution
{
    ProgressReporter Progress;
    public object? Answer(ProgressReporter progress)
    {
        Progress = progress;
        for (var corner = 0; corner < 4; ++corner)
        {
            for (var flip = 0; flip < 2; ++flip)
            {
                var result = Attempt(corner, flip);
                if (result != null)
                {
                    return result;
                }
            }
        }

        return null;
    }

    public string? Attempt(int cornerIndex, int flip)
    {
        var unplaced = new Dictionary<int, List<int>>();
        int x1 = 0, y1 = 0, x2 = 0, y2 = 0, x3 = 0, y3 = 0, x2026 = 0, y2026 = 0;
        
        foreach (var line in this.ReadInputLines())
        {
            var parts = line.Split('-');
            var source = Int32.Parse(parts[0]);
            if (!unplaced.ContainsKey(source))
            {
                unplaced[source] = [];
            }
            var dests = parts[1].Split(',').Select(Int32.Parse);
            foreach (var dest in dests)
            {
                if (!unplaced.ContainsKey(dest))
                {
                    unplaced[dest] = [];
                }
                unplaced[source].Add(dest);
                unplaced[dest].Add(source);
            }
        }

        var size = (int)Math.Sqrt(unplaced.Count);
        var grid = new int[size,size];
        grid[0, 0] = unplaced.Where(n => n.Value.Count == 2).ElementAt(cornerIndex).Key;
        unplaced.Remove(grid[0, 0]);
        grid[0, 1] = unplaced.Where(n => n.Value.Count == 3 &&
                                         n.Value.Contains(grid[0, 0])).ElementAt(flip).Key;
        unplaced.Remove(grid[0, 1]);
        grid[1, 0] = unplaced.Single(n => n.Value.Count == 3 &&
                                         n.Value.Contains(grid[0, 0])).Key;
        unplaced.Remove(grid[1, 0]);
            
        for (var x = 0; x < size; ++x)
        {
            for (var y = 0; y < size; ++y)
            {
                if (grid[x, y] != 0)
                {
                    continue;
                }

                if (x == 0)
                {
                    var candidates = unplaced.Where(
                        n => n.Value.Count < 4 &&
                             n.Value.Contains(grid[x, y - 1])).ToList();
                    
                    grid[x, y] = candidates.Single().Key;
                }
                else if (y == 0 || y == size - 1)
                {
                    grid[x, y] = unplaced.Single(
                        n => n.Value.Count < 4 &&
                             n.Value.Contains(grid[x - 1, y])).Key;
                }
                else
                {
                    grid[x, y] = unplaced.Single(
                        n => n.Value.Count > 2 &&
                             n.Value.Contains(grid[x - 1, y]) &&
                             n.Value.Contains(grid[x, y - 1])).Key;
                }

                if (grid[x, y] == 1)
                {
                    x1 = x;
                    y1 = y;
                }

                if (grid[x, y] == 2)
                {
                    x2 = x;
                    y2 = y;
                }

                if (grid[x, y] == 3)
                {
                    x3 = x;
                    y3 = y;
                }

                if (grid[x, y] == 2026)
                {
                    x2026 = x;
                    y2026 = y;
                }

                Progress.Report(unplaced.Count.ToString(), x * (y + 1), size * size * 8);
                unplaced.Remove(grid[x, y]);
            }

        }

        if (x2 - x1 == 29 - 47 && x3 - x1 == 56 - 47 && y2 - y1 == 59 - 30 && y3 - y1 == 35 - 30)
        {
            return $"{x2026 + 47 - x1},{y2026 + 30 - y1}";
        }

        return null;
    }
}