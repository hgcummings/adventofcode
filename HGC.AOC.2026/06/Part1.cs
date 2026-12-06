using System.ComponentModel;
using System.Runtime.InteropServices.JavaScript;
using System.Text.RegularExpressions;
using HGC.AOC.Common;

namespace HGC.AOC._2026._06;

public class Part1 : ISolution
{
    public object? Answer()
    {
        var unplaced = new Dictionary<int, List<int>>();
        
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

        grid[0, 0] = unplaced.First(n => n.Value.Count == 2).Key;
        unplaced.Remove(grid[0, 0]);
        grid[0, 1] = unplaced.First(n => n.Value.Count == 3 &&
                                         n.Value.Contains(grid[0, 0])).Key;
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

                unplaced.Remove(grid[x, y]);
            }

        }

        return grid[size / 2, size / 2];
    }
}