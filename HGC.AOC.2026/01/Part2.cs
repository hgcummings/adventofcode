using HGC.AOC.Common;

namespace HGC.AOC._2026._01;

public class Part2 : ISolution
{
    public object? Answer()
    {
        var tally = new Tally<long>();

        foreach (var line in this.ReadInputLines("input.txt"))
        {
            var value = long.Parse(line);
            tally.Increment(value);
        }

        return tally.Ranking.Reverse().Take(3).Product();
    }
}